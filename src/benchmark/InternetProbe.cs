using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;

namespace ZeroRoute;

internal sealed record PingSeries(int Sent, int Received, double UnansweredPercent, double? MeanMs,
    double? MinMs, double? MaxMs, double? P95Ms, double? P99Ms, double? JitterMs, double DnsMs);

internal sealed record InternetReport(DateTimeOffset Utc, PingSeries Direct, PingSeries WithIdleRelay,
    string Scope = "ICMP outside the relay. Timeouts can reflect ICMP filtering. A single address is used for both series.");

internal static class InternetProbe
{
    public static PingSeries Summarize(List<long> replies, int sent, double dns)
    {
        int n = replies.Count;
        double missing = 100.0 * (sent - n) / sent;
        if (n == 0) return new(sent, n, missing, null, null, null, null, null, null, dns);
        var times = replies.Select(x => (double)x).Order().ToArray();
        double? jitter = n < 2 ? null : replies.Zip(replies.Skip(1), (x, y) => Math.Abs(x - y)).Average();
        return new(sent, n, missing, times.Average(), times[0], times[^1], Benchmark.Quantile(times, .95),
            Benchmark.Quantile(times, .99), jitter, dns);
    }

    public static async Task<InternetReport> Run(Settings settings, CancellationToken ct)
    {
        IPAddress? address = null;
        async Task<PingSeries> Measure()
        {
            var start = Stopwatch.GetTimestamp();
            var answers = await Dns.GetHostAddressesAsync("discord.com", ct);
            var dns = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            address ??= answers.FirstOrDefault(Relay.Public) ?? throw new IOException();
            var replies = new List<long>();
            using var ping = new Ping();
            for (int i = 0; i < 10; i++)
            {
                var response = await ping.SendPingAsync(address, TimeSpan.FromMilliseconds(900), cancellationToken: ct);
                if (response.Status == IPStatus.Success) replies.Add(response.RoundtripTime);
                await Task.Delay(250, ct);
            }
            return Summarize(replies, 10, dns);
        }
        var direct = await Measure();
        using var worker = new Worker();
        await worker.StartAsync(settings);
        var withRelay = await Measure();
        await worker.Poll();
        return new(DateTimeOffset.UtcNow, direct, withRelay);
    }
}
