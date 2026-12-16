using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using ZeroRoute;

internal static partial class Tests
{
    private sealed class FakeDns(Func<HttpRequestMessage, HttpResponseMessage> reply) : HttpMessageHandler
    {
        public int Calls;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            Interlocked.Increment(ref Calls);
            return Task.FromResult(reply(request));
        }
    }

    private static void RejectFrame(Action decode)
    {
        bool failed = false;
        try { decode(); }
        catch (Exception e) when (e is InvalidDataException or EndOfStreamException) { failed = true; }
        Verify(failed);
    }

    private static async Task ResolverTests()
    {
        var s = new Settings { Mode = Mode.Custom, Shield = false, Profile = 3, DiscordDoh = true, Domains = ["custom.test"], Exceptions = ["örnek"] };
        Verify(!new Settings().DiscordDoh);
        var config = ControlFrames.Encode(s);
        var decoded = ControlFrames.Config(config);
        Verify(decoded is { DiscordDoh: true, Shield: false, Mode: Mode.Custom, Profile: 3 } && decoded.Domains.SequenceEqual(s.Domains) && decoded.Exceptions.SequenceEqual(s.Exceptions));
        RejectFrame(() => ControlFrames.Config([.. config, 1]));
        RejectFrame(() => ControlFrames.Config(config[..^1]));
        var flags = (byte[])config.Clone(); flags[6] = 4;
        RejectFrame(() => ControlFrames.Config(flags));
        var state = new Status(80, "/" + Guid.NewGuid().ToString("N") + ".pac", 2, 3, 4, 5.12, 1, 2);
        Verify(ControlFrames.State(ControlFrames.Encode(state)) == state);
        RejectFrame(() => ControlFrames.State(ControlFrames.Encode(state with { Micros = double.NaN })));
        RejectFrame(() => ControlFrames.State(ControlFrames.Encode(state with { Path = "/untrusted.pac" })));
        const string host = "discord.com";
        const string ok = """{"Status":0,"TC":false,"Question":[{"name":"discord.com.","type":1}],"Answer":[{"name":"discord.com","type":5,"TTL":10,"data":"alias.test."},{"name":"alias.test.","type":1,"TTL":30,"data":"1.1.1.1"},{"name":"other.test","type":1,"TTL":10,"data":"8.8.8.8"}]}""";
        var parsed = DiscordResolver.Parse(Encoding.UTF8.GetBytes(ok), host, 1);
        Verify(parsed.Ttl == 10 && parsed.IPs.Length == 1 && parsed.IPs[0].Equals(IPAddress.Parse("1.1.1.1")));
        const string v6 = """{"Status":0,"TC":false,"Question":[{"name":"discord.com","type":28}],"Answer":[{"name":"discord.com","type":28,"TTL":600,"data":"2606:4700:4700::1111"}]}""";
        Verify(DiscordResolver.Parse(Encoding.UTF8.GetBytes(v6), host, 28) is { Ttl: 60, IPs.Length: 1 });
        static HttpResponseMessage Reply(string data) => new(HttpStatusCode.OK) { Content = new StringContent(data, Encoding.UTF8, "application/dns-json") };
        var transport = new FakeDns(request =>
        {
            Verify(request.RequestUri?.GetLeftPart(UriPartial.Path) == "https://cloudflare-dns.com/dns-query");
            Verify(request.Method == HttpMethod.Get && request.Headers.Accept.ToString() == "application/dns-json");
            return request.RequestUri!.Query == "?name=discord.com&type=A" ? Reply(ok) : new(HttpStatusCode.ServiceUnavailable);
        });
        using var resolver = new DiscordResolver(transport);
        foreach (string bad in new[] { "custom.test", "evildiscord.com", "discord.com.test", "a&x.discord.com", "127.0.0.1" })
        {
            bool blocked = false;
            try { await resolver.Resolve(bad, default); } catch (ArgumentException) { blocked = true; }
            Verify(blocked && transport.Calls == 0);
        }
        var group = await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => resolver.Resolve(host, default)));
        Verify(group.All(ips => ips.Length == 1) && transport.Calls == 2);
        using var cancelled = new CancellationTokenSource();
        cancelled.Cancel();
        try { await resolver.Resolve(host, cancelled.Token); Verify(false); } catch (OperationCanceledException) { Verify(transport.Calls == 2); }
        foreach (string data in new[]{"{","{}",ok.Replace("1.1.1.1","127.0.0.1"),ok.Replace("1.1.1.1","::1"),
            ok.Replace("alias.test","discord.com"),ok.Replace("discord.com","unrelated.test"),
            ok.Replace("false","true"),ok.Replace("Status\":0","Status\":3"),v6.Replace("2606:4700:4700::1111","::ffff:10.0.0.1")})
        {
            using var bad = new DiscordResolver(new FakeDns(_ => Reply(data)));
            bool failed = false;
            try { await bad.Resolve(host, default); } catch (IOException) { failed = true; }
            Verify(failed);
        }
        var stale = new FakeDns(_ => Reply(ok.Replace("TTL\":10", "TTL\":0")));
        using var noCache = new DiscordResolver(stale);
        await noCache.Resolve(host, default); await noCache.Resolve(host, default);
        Verify(stale.Calls == 4);
        Console.WriteLine("Control frames, opt-in DNS scope, cache, malformed and private answers: OK");
    }

    // Deliberately separate from CI. No login, redirects, cookies, direct retry or saved settings.
    private static async Task<int> DiscordDoh()
    {
        using var worker = new Worker();
        await worker.StartAsync(new Settings { Mode = Mode.Discord, DiscordDoh = true });
        using var client = new HttpClient(new SocketsHttpHandler
        {
            UseProxy = true,
            Proxy = new WebProxy("127.0.0.1", worker.State!.Port),
            UseCookies = false,
            AllowAutoRedirect = false
        })
        { Timeout = TimeSpan.FromSeconds(13), MaxResponseContentBufferSize = 65536 };
        bool passed = true;
        foreach (string url in new[] { "https://discord.com/api/v10/gateway", "https://cdn.discordapp.com/" })
        {
            bool cdn = url.Contains("cdn.");
            string result;
            var before = worker.State!;
            using var timeout = new CancellationTokenSource(13000);
            try
            {
                using var reply = await client.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
                result = $"HTTP {(int)reply.StatusCode}";
                if (!cdn)
                {
                    await reply.Content.LoadIntoBufferAsync(65536, timeout.Token);
                    using var doc = JsonDocument.Parse(await reply.Content.ReadAsByteArrayAsync(timeout.Token));
                    var valid = reply.StatusCode == HttpStatusCode.OK && doc.RootElement.TryGetProperty("url", out var value) &&
                        Uri.TryCreate(value.GetString(), UriKind.Absolute, out var gateway) && gateway.Scheme == "wss" && gateway.Host == "gateway.discord.gg";
                    result += " public_gateway_metadata=" + valid;
                    passed &= valid;
                }
            }
            catch (Exception e) when (e is HttpRequestException or OperationCanceledException or IOException or InvalidOperationException or JsonException)
            {
                result = e is HttpRequestException request ? request.HttpRequestError.ToString() : e.GetType().Name;
                passed = false;
            }
            await worker.Poll();
            var after = worker.State!;
            Console.WriteLine($"{(cdn ? "CDN root" : "Gateway endpoint")} {result}, DNS failures {after.DnsFailures - before.DnsFailures}, split records {after.Changed - before.Changed}, errors {after.Errors - before.Errors}");
        }
        return passed ? 0 : 1;
    }
}
