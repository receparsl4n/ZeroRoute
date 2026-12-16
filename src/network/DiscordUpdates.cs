using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace ZeroRoute;

// Read-only transport for Discord's native startup check, which does not use the Electron PAC.
internal sealed class DiscordUpdates : IDisposable
{
    private readonly CancellationTokenSource shutdown = new();
    private readonly TcpListener server = new(IPAddress.Loopback, 0);
    private readonly SemaphoreSlim slots = new(4, 4);
    private readonly HttpClient client;
    private readonly string owner;
    private readonly DiscordEndpoint settings = DiscordEndpoint.Current;
    private readonly string prefix = "/zr-" + Convert.ToHexString(RandomNumberGenerator.GetBytes(32)) + "/";
    private readonly int port;
    private readonly Timer cleanup;
    private int good, failed, lastCode;
    internal int Manifests => Volatile.Read(ref good);
    internal int Failures => Volatile.Read(ref failed);
    internal int LastCode => Volatile.Read(ref lastCode);
    private volatile bool restored;
    internal bool IsRestored => restored;

    internal DiscordUpdates(Status target)
    {
        owner = target.Path;
        server.ExclusiveAddressUse = true;
        server.Start(8);
        port = ((IPEndPoint)server.LocalEndpoint).Port;
        client = new HttpClient(new SocketsHttpHandler
        {
            Proxy = new WebProxy("127.0.0.1", target.Port),
            UseProxy = true,
            AllowAutoRedirect = false,
            UseCookies = false,
            MaxConnectionsPerServer = 4,
            AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate | DecompressionMethods.Brotli
        })
        { Timeout = TimeSpan.FromSeconds(25), MaxResponseContentBufferSize = 8 * 1024 * 1024 };
        cleanup = new Timer(_ => Restore(), null, Timeout.Infinite, Timeout.Infinite);
        _ = Accept(shutdown.Token);
    }
    internal void Arm()
    {
        settings.Arm(owner, $"http://127.0.0.1:{port}{prefix}");
        cleanup.Change(TimeSpan.FromSeconds(60), TimeSpan.FromSeconds(2));
    }
    private void Restore()
    {
        if (!settings.Restore(owner)) return;
        restored = true;
        try { cleanup.Change(Timeout.Infinite, Timeout.Infinite); } catch (ObjectDisposedException) { }
    }

    internal static Uri? Destination(string request, string path)
    {
        string[] fields = request.Split(' ');
        if (fields.Length != 3 || fields[0] != "GET" || fields[2] is not ("HTTP/1.1" or "HTTP/1.0") ||
            !fields[1].StartsWith(path, StringComparison.Ordinal)) return null;
        string rest = fields[1][path.Length..];
        if (rest.Length > 4096 || rest.Any(c => c < '!' || c > '~' || c is '#' or '\\')) return null;
        var route = rest.Split('?', 2)[0];
        if (route is not ("distributions/app/manifests/latest" or "distributions/phoenix/manifests/latest")) return null;
        return Uri.TryCreate("https://updates.discord.com/" + rest, UriKind.Absolute, out var uri) && uri.AbsolutePath == "/" + route ? uri : null;
    }

    private async Task Accept(CancellationToken ct)
    {
        try
        {
            while (!ct.IsCancellationRequested)
            {
                var peer = await server.AcceptTcpClientAsync(ct).ConfigureAwait(false);
                if (!slots.Wait(0)) { peer.Dispose(); continue; }
                _ = Serve(peer, ct);
            }
        }
        catch (Exception e) when (ct.IsCancellationRequested && e is SocketException or OperationCanceledException or ObjectDisposedException) { }
    }

    private async Task Serve(TcpClient peer, CancellationToken stop)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(stop);
        timeout.CancelAfter(TimeSpan.FromSeconds(30));
        var ct = timeout.Token;
        using var socket = peer;
        bool responding = false;
        try
        {
            var stream = peer.GetStream();
            byte[] buffer = new byte[8192];
            int count = 0;
            while (count < buffer.Length)
            {
                int got = await stream.ReadAsync(buffer.AsMemory(count), ct);
                if (got == 0) return;
                count += got;
                if (buffer.AsSpan(0, count).IndexOf("\r\n\r\n"u8) >= 0) break;
            }
            int end = buffer.AsSpan(0, count).IndexOf("\r\n"u8);
            int source = ((IPEndPoint)peer.Client.RemoteEndPoint!).Port;
            if (end <= 0 || !buffer.AsSpan(0, count).EndsWith("\r\n\r\n"u8) ||
                Destination(Encoding.ASCII.GetString(buffer, 0, end), prefix) is not { } uri ||
                !string.Equals(Shield.Owner(source, port), "Discord", StringComparison.OrdinalIgnoreCase))
            {
                Interlocked.Increment(ref failed);
                await stream.WriteAsync("HTTP/1.1 403 Forbidden\r\nContent-Length: 0\r\nConnection: close\r\n\r\n"u8.ToArray(), ct);
                return;
            }
            using var reply = await client.GetAsync(uri, ct);
            Volatile.Write(ref lastCode, (int)reply.StatusCode);
            if (reply.StatusCode != HttpStatusCode.OK) throw new IOException();
            byte[] bytes = await reply.Content.ReadAsByteArrayAsync(ct);
            using var json = JsonDocument.Parse(bytes);
            if (json.RootElement.ValueKind != JsonValueKind.Object) throw new IOException();
            responding = true;
            await stream.WriteAsync(Encoding.ASCII.GetBytes($"HTTP/1.1 200 OK\r\nContent-Type: application/json\r\nCache-Control: no-store\r\nConnection: close\r\nContent-Length: {bytes.Length}\r\n\r\n"), ct);
            await stream.WriteAsync(bytes, ct);
            if (Interlocked.Increment(ref good) == 1) Restore();
        }
        catch (Exception e) when (e is IOException or SocketException or OperationCanceledException or ObjectDisposedException or
            InvalidOperationException or JsonException or HttpRequestException or ArgumentException)
        {
            if (stop.IsCancellationRequested) return;
            Interlocked.Increment(ref failed);
            if (!responding && !ct.IsCancellationRequested)
            {
                try { await peer.GetStream().WriteAsync("HTTP/1.1 502 Bad Gateway\r\nContent-Length: 0\r\nConnection: close\r\n\r\n"u8.ToArray(), ct); }
                catch (Exception ex) when (ex is IOException or InvalidOperationException or OperationCanceledException) { }
            }
        }
        finally { slots.Release(); }
    }

    public void Dispose()
    {
        cleanup.Dispose();
        settings.Restore(owner);
        shutdown.Cancel();
        server.Stop();
        client.Dispose();
        shutdown.Dispose();
    }
}
