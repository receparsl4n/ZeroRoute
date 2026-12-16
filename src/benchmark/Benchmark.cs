using System.Net.Http;
using System.Diagnostics;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;


namespace ZeroRoute;

internal record Sample(double Average, double Minimum, double Maximum, double P95, double P99,
    double Jitter, double DownloadMbps, double UploadMbps, double LocalDnsMs,
    double CpuPercent, double WorkingSetMiB, double? FramingUs, int Responses);

internal record Report(DateTimeOffset Utc, Sample Direct, Sample Enabled,
    string Scope = "Local TLS echo only. 100 round trips, 8 MiB each way. CPU and working set include fixture and client. No Internet, ICMP loss or FPS measurement.");

internal static class Benchmark
{
    internal static double Quantile(double[] sorted, double q) =>
        sorted[Math.Clamp((int)Math.Ceiling(sorted.Length * q) - 1, 0, sorted.Length - 1)];

    private const int Blocks = 128, Size = 65536;
    private const string Host = "bench.invalid";

    public static async Task<Report> Run(CancellationToken ct, bool relayFirst = false)
    {
        // Ephemeral loopback endpoint, never installed in a Windows trust store.
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var req = new CertificateRequest("CN=" + Host, key, HashAlgorithmName.SHA256);
        var san = new SubjectAlternativeNameBuilder();
        san.AddDnsName(Host);
        req.CertificateExtensions.Add(san.Build());
        using var ephemeral = req.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-1), DateTimeOffset.UtcNow.AddHours(1));
        using var certificate = X509CertificateLoader.LoadPkcs12(ephemeral.Export(X509ContentType.Pkcs12), (string?)null);
        await Measure(false, certificate, ct); // warm both code paths
        await Measure(true, certificate, ct);
        var first = await Measure(relayFirst, certificate, ct);
        var second = await Measure(!relayFirst, certificate, ct);
        return relayFirst ? new(DateTimeOffset.UtcNow, second, first) : new(DateTimeOffset.UtcNow, first, second);
    }

    private static async Task<Sample> Measure(bool useRelay, X509Certificate2 cert, CancellationToken ct)
    {
        using var self = Process.GetCurrentProcess();
        var stopwatch = Stopwatch.StartNew();
        var cpu = self.TotalProcessorTime;
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start(1);
        int port = ((IPEndPoint)listener.LocalEndpoint).Port;
        async Task<TcpClient> Dial(string host, CancellationToken token)
        {
            if (host != Host) throw new IOException();
            var socket = new TcpClient { NoDelay = true };
            try { await socket.ConnectAsync(IPAddress.Loopback, port, token); return socket; }
            catch { socket.Dispose(); throw; }
        }
        await using var relay = useRelay ? new Relay(new Settings { Domains = [Host], Shield = false }, Dial) : null;
        var server = Echo(listener, cert, ct);
        using var client = new TcpClient { NoDelay = true };
        await client.ConnectAsync(IPAddress.Loopback, relay?.Port ?? port, ct);
        var stream = client.GetStream();
        if (relay != null)
        {
            await stream.WriteAsync("CONNECT bench.invalid:443 HTTP/1.1\r\nHost: bench.invalid:443\r\n\r\n"u8.ToArray(), ct);
            var expected = "HTTP/1.1 200 Connection Established\r\n\r\n"u8.ToArray();
            var reply = new byte[expected.Length];
            await stream.ReadExactlyAsync(reply, ct);
            if (!reply.SequenceEqual(expected)) throw new IOException();
        }
        using var ssl = new SslStream(stream, false, (_, remote, _, _) => remote != null && remote.Equals(cert));
        try { await ssl.AuthenticateAsClientAsync(new SslClientAuthenticationOptions { TargetHost = Host }, ct); }
        catch { client.Dispose(); await server; throw; }
        byte[] block = new byte[Size];
        double[] times = new double[100];
        for (int i = 0; i < times.Length; i++)
        {
            block[0] = (byte)i;
            var start = Stopwatch.GetTimestamp();
            await ssl.WriteAsync(block.AsMemory(0, 1), ct);
            await ssl.ReadExactlyAsync(block.AsMemory(0, 1), ct);
            times[i] = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            if (block[0] != i) throw new IOException();
        }
        var ts = Stopwatch.GetTimestamp();
        for (int i = 0; i < Blocks; i++) await ssl.WriteAsync(block, ct);
        await ssl.ReadExactlyAsync(block.AsMemory(0, 1), ct);
        double upload = 8.0 * Blocks * Size / Stopwatch.GetElapsedTime(ts).TotalMicroseconds;
        ts = Stopwatch.GetTimestamp();
        for (int i = 0; i < Blocks; i++) await ssl.ReadExactlyAsync(block, ct);
        double download = 8.0 * Blocks * Size / Stopwatch.GetElapsedTime(ts).TotalMicroseconds;
        await server;
        ts = Stopwatch.GetTimestamp();
        await Dns.GetHostAddressesAsync("localhost", ct);
        var dns = Stopwatch.GetElapsedTime(ts).TotalMilliseconds;
        double jitter = times.Zip(times.Skip(1), (x, y) => Math.Abs(x - y)).Average();
        Array.Sort(times);
        self.Refresh();
        var state = relay?.Snapshot();
        if (useRelay && state?.Changed != 1) throw new InvalidDataException("TLS framing was not observed");
        return new(times.Average(), times[0], times[^1], Quantile(times, .95), Quantile(times, .99), jitter,
            download, upload, dns, (self.TotalProcessorTime - cpu).TotalMilliseconds * 100 / stopwatch.Elapsed.TotalMilliseconds / Environment.ProcessorCount,
            self.WorkingSet64 / 1048576.0, state?.Micros, times.Length);
    }

    private static async Task Echo(TcpListener listener, X509Certificate2 cert, CancellationToken ct)
    {
        using var client = await listener.AcceptTcpClientAsync(ct);
        client.NoDelay = true;
        using var stream = new SslStream(client.GetStream());
        await stream.AuthenticateAsServerAsync(new SslServerAuthenticationOptions { ServerCertificate = cert }, ct);
        var block = new byte[Size];
        for (int i = 0; i < 100; i++)
        {
            await stream.ReadExactlyAsync(block.AsMemory(0, 1), ct);
            await stream.WriteAsync(block.AsMemory(0, 1), ct);
        }
        for (int i = 0; i < Blocks; i++) await stream.ReadExactlyAsync(block, ct);
        await stream.WriteAsync(block.AsMemory(0, 1), ct);
        for (int i = 0; i < Blocks; i++) await stream.WriteAsync(block, ct);
    }

    public static async Task<(int Code, double Ms)> CheckDiscord(Status? proxy, CancellationToken ct)
    {
        using var handler = new SocketsHttpHandler
        {
            AllowAutoRedirect = false,
            UseCookies = false,
            UseProxy = proxy != null,
            Proxy = proxy == null ? null : new WebProxy("127.0.0.1", proxy.Port)
        };
        using var client = new HttpClient(handler);
        var start = Stopwatch.GetTimestamp();
        using var response = await client.GetAsync("https://discord.com/api/v10/gateway", HttpCompletionOption.ResponseHeadersRead, ct);
        return ((int)response.StatusCode, Stopwatch.GetElapsedTime(start).TotalMilliseconds);
    }
}




