using System.Buffers;
using System.Buffers.Binary;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;


namespace ZeroRoute;

internal record Status(int Port, string Path, int Open, long Changed, long Errors, double? Micros, int Last, long DnsFailures = 0);

internal sealed class Relay : IAsyncDisposable
{
    private readonly TcpListener listener = new(IPAddress.Loopback, 0);
    private readonly Settings settings;
    private readonly Policy policy;
    private readonly CancellationTokenSource stop = new();
    private readonly SemaphoreSlim slots;
    private readonly Task accept;
    private readonly string path = "/" + Convert.ToHexString(RandomNumberGenerator.GetBytes(16)) + ".pac";
    private readonly Func<string, CancellationToken, Task<TcpClient>> dial;
    private readonly int limit;
    private long changed, errors, ticks, dnsFailures;
    private readonly Lazy<DiscordResolver>? discordDns;
    private int last;
    public int Port { get; }
    public Status Snapshot()
    {
        var n = Interlocked.Read(ref changed);
        return new(Port, path, limit - slots.CurrentCount, n, Interlocked.Read(ref errors),
            n == 0 ? null : Interlocked.Read(ref ticks) * 1e6 / Stopwatch.Frequency / n, Volatile.Read(ref last), Interlocked.Read(ref dnsFailures));
    }

    public Relay(Settings s, Func<string, CancellationToken, Task<TcpClient>>? testEndpoint = null)
    {
        if (!s.Valid()) throw new InvalidDataException();
        _ = TlsRecord.Split(new byte[9], 9, "test.invalid", 1);
        settings = s;
        policy = new(s);
        if (s.DiscordDoh && testEndpoint == null) discordDns = new(() => new DiscordResolver());
        dial = testEndpoint ?? ConnectPublic;
        limit = s.Mode == Mode.Performance ? 64 : 128;
        slots = new(limit, limit);
        listener.ExclusiveAddressUse = true;
        listener.Start(limit);
        Port = ((IPEndPoint)listener.LocalEndpoint).Port;
        accept = AcceptAsync(stop.Token);
    }

    internal static bool Public(IPAddress ip)
    {
        if (ip.IsIPv4MappedToIPv6) ip = ip.MapToIPv4();
        var b = ip.GetAddressBytes();
        if (b.Length == 16) return (b[0] & 0xe0) == 0x20 && !(b[0] == 0x20 &&
            (b[1] == 2 || b[1] == 1 && (b[2] == 0 || b[2] == 0xd && b[3] == 0xb8)));
        return b[0] is not (0 or 10 or 127) && b[0] < 224 &&
          !(b[0] == 169 && b[1] == 254 || b[0] == 100 && b[1] is >= 64 and <= 127 ||
            b[0] == 172 && b[1] is >= 16 and <= 31 || b[0] == 192 && (b[1] == 168 || b[1] == 0 && b[2] is 0 or 2 || b[1] == 88 && b[2] == 99) ||
            b[0] == 198 && (b[1] is 18 or 19 || b[1] == 51 && b[2] == 100) || b[0] == 203 && b[1] == 0 && b[2] == 113);
    }

    private async Task<TcpClient> ConnectPublic(string host, CancellationToken token)
    {
        IPAddress[] addresses;
        try
        {
            addresses = discordDns != null && Settings.IsDiscord(host)
                ? await discordDns.Value.Resolve(host, token)
                : (await Dns.GetHostAddressesAsync(host, token)).Where(Public).ToArray();
            if (addresses.Length == 0) throw new IOException();
        }
        catch (Exception e) when (e is IOException or SocketException or OperationCanceledException)
        {
            if (!stop.IsCancellationRequested) Interlocked.Increment(ref dnsFailures);
            throw;
        }
        var c = new TcpClient { NoDelay = true };
        try
        {
            await c.ConnectAsync(addresses, 443, token);
            return c;
        }
        catch { c.Dispose(); throw; }
    }

    internal string Pac()
    {
        // Settings.Valid permits only DNS label characters.
        var hosts = "[\"" + string.Join("\",\"", settings.Scope) + "\"]";
        return "function FindProxyForURL(url, host) {\n" +
            "  var roots = " + hosts + ";\n" +
            "  host = host.toLowerCase();\n" +
            "  if (/^(https|wss):/i.test(url)) for(var i=0;i<roots.length;i++) {\n" +
            "    if(host === roots[i] || dnsDomainIs(host, '.' + roots[i])) return 'PROXY 127.0.0.1:" + Port + "; DIRECT';\n" +
            "  }\n  return 'DIRECT';\n}\n";
    }

    internal static string? Target(string request)
    {
        var parts = request.Split(' ');
        if (parts.Length != 3 || parts[0] != "CONNECT" || parts[2] is not ("HTTP/1.0" or "HTTP/1.1")
            || !parts[1].EndsWith(":443", StringComparison.Ordinal)) return null;
        var host = parts[1][..^4].ToLowerInvariant();
        return Settings.ValidHost(host) ? host : null;
    }

    private async Task AcceptAsync(CancellationToken token)
    {
        try
        {
            while (!token.IsCancellationRequested)
            {
                var c = await listener.AcceptTcpClientAsync(token);
                if (!slots.Wait(0)) { c.Dispose(); continue; }
                _ = Handle(c, token);
            }
        }
        catch (Exception e) when (token.IsCancellationRequested && e is OperationCanceledException or SocketException or ObjectDisposedException) { }
    }

    private async Task Handle(TcpClient peer, CancellationToken token)
    {
        using (peer)
        using (var handshake = CancellationTokenSource.CreateLinkedTokenSource(token))
        {
            var ct = handshake.Token;
            handshake.CancelAfter(TimeSpan.FromSeconds(12));
            var b = ArrayPool<byte>.Shared.Rent(16394);
            bool tunnel = false;
            try
            {
                peer.NoDelay = true;
                var local = peer.GetStream();
                int n = 0;
                while (n < 8192)
                {
                    int got = await local.ReadAsync(b.AsMemory(n, 8192 - n), ct);
                    if (got == 0) return;
                    n += got;
                    if (b.AsSpan(0, n).IndexOf("\r\n\r\n"u8) >= 0) break;
                }
                if (!b.AsSpan(0, n).EndsWith("\r\n\r\n"u8)) return;
                var line = Encoding.ASCII.GetString(b, 0, b.AsSpan(0, n).IndexOf("\r\n"u8));
                if (line == $"GET {path} HTTP/1.1")
                {
                    var pac = Pac();
                    await local.WriteAsync(Encoding.ASCII.GetBytes($"HTTP/1.1 200 OK\r\nContent-Type: application/x-ns-proxy-autoconfig\r\nCache-Control: no-store\r\nConnection: close\r\nContent-Length: {pac.Length}\r\n\r\n{pac}"), ct);
                    return;
                }
                var host = Target(line);
                if (host == null || !settings.Allows(host))
                {
                    await local.WriteAsync("HTTP/1.1 403 Forbidden\r\nContent-Length: 0\r\n\r\n"u8.ToArray(), ct);
                    return;
                }
                int profile = policy.Select(host);
                if (settings.Protect || settings.Exceptions.Length > 0)
                {
                    var source = ((IPEndPoint)peer.Client.RemoteEndPoint!).Port;
                    if (Shield.Bypass(settings, Shield.Owner(source, Port))) profile = 0;
                }
                using var upstream = await dial(host, ct);
                var remote = upstream.GetStream();
                await local.WriteAsync("HTTP/1.1 200 Connection Established\r\n\r\n"u8.ToArray(), ct);
                tunnel = true;
                if (profile != 0)
                {
                    await local.ReadExactlyAsync(b.AsMemory(0, 5), ct);
                    int count = BinaryPrimitives.ReadUInt16BigEndian(b.AsSpan(3));
                    int length = 5;
                    if (b[0] == 22 && count is >= 4 and <= 16384)
                    {
                        await local.ReadExactlyAsync(b.AsMemory(5, count), ct);
                        length += count;
                    }
                    long started = Stopwatch.GetTimestamp();
                    int split = TlsRecord.Split(b, length, host, profile);
                    int size = TlsRecord.Frame(b, length, split);
                    if (split != 0)
                    {
                        Interlocked.Add(ref ticks, Stopwatch.GetTimestamp() - started);
                        Interlocked.Increment(ref changed);
                        Volatile.Write(ref last, profile);
                    }
                    await remote.WriteAsync(b.AsMemory(0, size), ct);
                    if (split != 0)
                    {
                        bool ok = false;
                        try
                        {
                            await remote.ReadExactlyAsync(b.AsMemory(0, 6), ct);
                            ok = b[0] == 22 && b[5] == 2;
                            await local.WriteAsync(b.AsMemory(0, 6), ct);
                        }
                        finally { if (!token.IsCancellationRequested) policy.Observe(host, profile, ok); }
                    }
                }
                handshake.CancelAfter(Timeout.Infinite);
                ArrayPool<byte>.Shared.Return(b, true);
                b = null!;
                int sizeHint = settings.Mode == Mode.Performance ? 8192 : 65536;
                var send = local.CopyToAsync(remote, sizeHint, ct);
                var receive = remote.CopyToAsync(local, sizeHint, ct);
                await Task.WhenAny(send, receive);
                await handshake.CancelAsync();
                await Task.WhenAll(send, receive);
            }
            catch (Exception e) when (e is IOException or SocketException or OperationCanceledException or ObjectDisposedException or ArgumentException)
            {
                if (!token.IsCancellationRequested && !(tunnel && e is OperationCanceledException && ct.IsCancellationRequested))
                    Interlocked.Increment(ref errors);
                if (!tunnel && !ct.IsCancellationRequested)
                {
                    try { await peer.GetStream().WriteAsync("HTTP/1.1 502 Bad Gateway\r\nContent-Length: 0\r\n\r\n"u8.ToArray(), ct); }
                    catch (Exception ex) when (ex is IOException or OperationCanceledException or InvalidOperationException) { }
                }
            }
            finally
            {
                if (b != null) ArrayPool<byte>.Shared.Return(b, true);
                slots.Release();
            }
        }
    }

    public async ValueTask DisposeAsync()
    {
        await stop.CancelAsync();
        listener.Stop();
        await accept;
        for (int i = 0; i < limit; i++) await slots.WaitAsync();
        if (discordDns is { IsValueCreated: true }) discordDns.Value.Dispose();
        slots.Dispose();
        stop.Dispose();
    }
}
