using System.Net.Http;
using ZeroRoute;
using System.Text.Json;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Runtime.CompilerServices;

internal static partial class Tests
{
    private static int count;
    static void Verify(bool ok, [CallerArgumentExpression(nameof(ok))] string? what = null)
    {
        if (!ok) throw new Exception(what);
        count++;
    }
    public static async Task<int> Run(string[] args)
    {
        if (args is ["--worker", var name, var pid]) return await Worker.Serve(name, int.Parse(pid));
        if (args is ["--client-check", "web" or "desktop", var file]) return await ClientSession(args[1] == "desktop", file);
        if (args is ["--series", var destination])
        {
            using var limit = new CancellationTokenSource(TimeSpan.FromMinutes(2));
            var pairs = new List<object>();
            for (int i = 0; i < 20; i++)
            {
                bool relayFirst = i % 2 != 0;
                pairs.Add(new { relayFirst, result = await Benchmark.Run(limit.Token, relayFirst) });
            }
            await File.WriteAllTextAsync(destination, JsonSerializer.Serialize(pairs, new JsonSerializerOptions { WriteIndented = true }));
            Console.WriteLine("20 local TLS pairs, alternating order, completed.");
            return 0;
        }
        if (args is ["--online"]) return await Online();
        if (args is ["--discord-doh"]) return await DiscordDoh();
        if (args is ["--parent"])
        {
            using var engine = new Worker();
            await engine.StartAsync(new Settings());
            Console.WriteLine(engine.Process.Id);
            await Task.Delay(20000);
            return 0;
        }
        DiscordStartupTests();
        await ResolverTests();
        Signatures();
        ClientHellos();
        Verify(InternetProbe.Summarize([], 10, 2) is { UnansweredPercent: 100, MeanMs: null });
        Verify(InternetProbe.Summarize([1, 4, 2], 4, 2) is { UnansweredPercent: 25, JitterMs: 2.5, P99Ms: 4 });
        var s = new Settings();
        Verify(s.Valid() && s.Allows("cdn.discordapp.com") && !s.Allows("evildiscord.com"));
        Verify(!s.Allows("discord.com.invalid"));
        Verify(Provider.Load().Length >= 7);
        Verify((s with { Mode = Mode.Discord, Domains = ["extra.test"] }).Allows("extra.test") == false);
        foreach (var x in new[] { "", "a.", ".org", "x.example:22", "127.0.0.1", "x.1 a", "x.-org", "a.b\r\n", "a.b/c", "*.test" })
            Verify(!Settings.ValidHost(x));
        foreach (var x in new[] { "127.0.0.1", "::ffff:127.0.0.1", "10.1.1.1", "0.0.0.0", "::1", "fe80::1", "172.16.1.1", "169.254.169.254", "fc00::1", "192.168.1.1", "100.64.0.1", "2001:db8::1" })
            Verify(!Relay.Public(IPAddress.Parse(x)));
        Verify(Relay.Public(IPAddress.Parse("2606:4700:4700::1111")) && Relay.Public(IPAddress.Parse("1.1.1.1")));
        Verify(Shield.Bypass(s, "CS2") && Shield.Bypass(s, null) && !Shield.Bypass(s, "msedge"));
        Verify(Shield.Bypass(s with { Exceptions = ["app"] }, "APP"));
        var policy = new Policy(s);
        Verify(policy.Select("discord.com") == 1);
        policy.Observe("discord.com", 1, false);
        Verify(policy.Select("discord.com") == 2);
        policy.Observe("discord.com", 2, false);
        Verify(policy.Select("discord.com") == 0);
        Verify(Benchmark.Quantile([1, 2, 3, 4], .95) == 4);
        foreach (var r in new[] { "CONNECT a.test:80 HTTP/1.1", "GET / HTTP/1.1", "CONNECT user@a.test:443 HTTP/1.1" })
            Verify(Relay.Target(r) == null);
        Verify(Relay.Target("CONNECT A.TEST:443 HTTP/1.1") == "a.test");
        var rng = new Random(21);
        var data = new byte[16400];
        for (int i = 0; i < 50000; i++)
        {
            int n = rng.Next(5, data.Length);
            rng.NextBytes(data.AsSpan(0, Math.Min(n, 512)));
            if (i % 2 == 0) { data[0] = 22; data[1] = 3; data[2] = 1; data[3] = (byte)((n - 5) >> 8); data[4] = (byte)(n - 5); data[5] = 1; }
            Verify(TlsRecord.Split(data, n, "discord.com", 1) == 0);
        }
        Console.WriteLine("Policy, IP filters, Rust boundary, regression & seeded fuzz: OK");
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        var ct = timeout.Token;
        using (var w = new Worker())
        {
            await w.StartAsync(s);
            using var http = new HttpClient(new HttpClientHandler { UseProxy = false });
            var state = w.State!;
            var uri = $"http://127.0.0.1:{state.Port}";
            var pac = await http.GetStringAsync(uri + state.Path, ct);
            Verify(pac.Contains("discord.com") && pac.Contains("DIRECT"));
            var tests = Enumerable.Range(0, 32).Select(async _ =>
            {
                using var c = new TcpClient();
                await c.ConnectAsync(IPAddress.Loopback, state.Port, ct);
                var st = c.GetStream();
                await st.WriteAsync("CONNECT localhost:443 HTTP/1.1\r\n\r\n"u8.ToArray(), ct);
                var response = new byte[12];
                await st.ReadExactlyAsync(response, ct);
                return Encoding.ASCII.GetString(response) == "HTTP/1.1 403";
            });
            Verify((await Task.WhenAll(tests)).All(x => x));
            await w.Poll();
            Verify(w.State!.Port == state.Port);
            Console.WriteLine("Real pipe, PAC, 32 concurrent denials: OK");
        }
        await Crash(ct);
        await Churn(ct);
        await ShieldSession(ct);
        var report = await Benchmark.Run(ct);
        Verify(report.Enabled.Responses == 100 && report.Enabled.FramingUs.HasValue);
        var json = JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true });
        Console.WriteLine(json);
        if (args.Length > 0) File.WriteAllText(args[0], json);
        Console.WriteLine($"PASS: {count} checks");
        return 0;
    }
}


