using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Text.Json;

namespace ZeroRoute;

// Optional, scoped to one relay lifetime. Never forward custom domains to this service.
internal sealed class DiscordResolver : IDisposable
{
    private readonly HttpClient client;
    private readonly Dictionary<string, (long Until, IPAddress[] IPs)> cache = new(StringComparer.OrdinalIgnoreCase);
    private readonly SemaphoreSlim[] gates = Enumerable.Range(0, 8).Select(_ => new SemaphoreSlim(1, 1)).ToArray();
    internal readonly record struct Answer(IPAddress[] IPs, int Ttl);

    internal DiscordResolver(HttpMessageHandler? transport = null)
    {
        client = new HttpClient(transport ?? new SocketsHttpHandler
        {
            UseCookies = false,
            AllowAutoRedirect = false,
            UseProxy = false,
            MaxConnectionsPerServer = 8,
            PooledConnectionLifetime = TimeSpan.FromMinutes(5)
        })
        {
            BaseAddress = new Uri("https://cloudflare-dns.com/"),
            MaxResponseContentBufferSize = 65536,
            Timeout = TimeSpan.FromSeconds(5)
        };
        client.DefaultRequestHeaders.Accept.ParseAdd("application/dns-json");
    }

    private static string Name(JsonElement item, string field)
    {
        var value = item.GetProperty(field).GetString() ?? throw new InvalidDataException();
        if (value.EndsWith('.')) value = value[..^1];
        return Settings.ValidHost(value) ? value : throw new InvalidDataException();
    }

    internal static Answer Parse(byte[] bytes, string host, int kind)
    {
        using var doc = JsonDocument.Parse(bytes, new JsonDocumentOptions { MaxDepth = 8 });
        var root = doc.RootElement;
        var questions = root.GetProperty("Question");
        if (kind is not (1 or 28) || root.GetProperty("Status").GetInt32() != 0 ||
            root.GetProperty("TC").GetBoolean() || questions.GetArrayLength() != 1 ||
            questions[0].GetProperty("type").GetInt32() != kind ||
            !host.Equals(Name(questions[0], "name"), StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException();
        if (!root.TryGetProperty("Answer", out var records)) return new([], 0);
        if (records.GetArrayLength() > 128) throw new InvalidDataException();
        var ttl = 60;
        var aliases = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var addresses = new List<(string Owner, IPAddress IP)>();
        foreach (var rr in records.EnumerateArray())
        {
            int type = rr.GetProperty("type").GetInt32();
            if (type != 5 && type != kind) continue;
            string owner = Name(rr, "name");
            ttl = Math.Min(ttl, Math.Max(0, rr.GetProperty("TTL").GetInt32()));
            if (type == 5)
            {
                if (!aliases.TryAdd(owner, Name(rr, "data"))) throw new InvalidDataException();
                continue;
            }
            if (IPAddress.TryParse(rr.GetProperty("data").GetString(), out var ip) &&
                ip.AddressFamily == (kind == 1 ? AddressFamily.InterNetwork : AddressFamily.InterNetworkV6) &&
                (kind == 1 || ip.ScopeId == 0 && !ip.IsIPv4MappedToIPv6) && Relay.Public(ip)) addresses.Add((owner, ip));
        }
        var canonical = host;
        for (int steps = 0; aliases.TryGetValue(canonical, out var target); steps++)
        {
            if (steps >= 8) throw new InvalidDataException();
            canonical = target;
        }
        return new(addresses.Where(x => x.Owner.Equals(canonical, StringComparison.OrdinalIgnoreCase)).Select(x => x.IP).Distinct().ToArray(), ttl);
    }

    private async Task<Answer> Query(string host, int kind, CancellationToken ct)
    {
        try
        {
            string type = kind == 1 ? "A" : "AAAA";
            using var result = await client.GetAsync($"dns-query?name={host}&type={type}", ct);
            if (result.StatusCode != HttpStatusCode.OK ||
               result.Content.Headers.ContentType?.MediaType is not ("application/dns-json" or "application/json"))
                throw new InvalidDataException();
            return Parse(await result.Content.ReadAsByteArrayAsync(ct), host, kind);
        }
        catch (Exception e) when (e is HttpRequestException or JsonException or InvalidDataException or
            KeyNotFoundException or InvalidOperationException or FormatException or IOException or OperationCanceledException)
        {
            ct.ThrowIfCancellationRequested();
            return new([], 0);
        }
    }

    internal async Task<IPAddress[]> Resolve(string host, CancellationToken ct)
    {
        if (!Settings.ValidHost(host) || !Settings.IsDiscord(host)) throw new ArgumentException(nameof(host));
        var gate = gates[StringComparer.OrdinalIgnoreCase.GetHashCode(host) & 7];
        await gate.WaitAsync(ct);
        try
        {
            long now = Environment.TickCount64;
            lock (cache) if (cache.TryGetValue(host, out var hit) && now < hit.Until) return hit.IPs;
            var both = await Task.WhenAll(Query(host, 1, ct), Query(host, 28, ct));
            ct.ThrowIfCancellationRequested();
            var ips = both.SelectMany(a => a.IPs).ToArray();
            if (ips.Length == 0) throw new IOException("Discord DNS lookup failed");
            int ttl = both.Where(a => a.IPs.Length > 0).Min(a => a.Ttl);
            if (ttl > 0) lock (cache)
            {
                if (cache.Count >= 64) cache.Clear();
                cache[host] = (now + ttl * 1000L, ips);
            }
            return ips;
        }
        finally { gate.Release(); }
    }

    public void Dispose()
    {
        client.Dispose();
        foreach (var gate in gates) gate.Dispose();
    }
}
