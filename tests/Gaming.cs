using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using ZeroRoute;

internal static partial class Tests
{
    // Use the real process owner and actual loopback sockets on both sides of CONNECT.
    // Only the upstream destination is replaced with a private in-test receiver.
    private static async Task ShieldSession(CancellationToken ct)
    {
        using var process = Process.GetCurrentProcess();
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start(1);
        async Task<TcpClient> Dial(string host, CancellationToken token)
        {
            if (host != "example.org") throw new IOException();
            var socket = new TcpClient { NoDelay = true };
            try
            {
                await socket.ConnectAsync(IPAddress.Loopback, ((IPEndPoint)listener.LocalEndpoint).Port, token);
                return socket;
            }
            catch { socket.Dispose(); throw; }
        }
        foreach (bool excluded in new[] { false, true })
        {
            var settings = new Settings
            {
                Mode = Mode.Gaming,
                Shield = false,
                Domains = ["example.org"],
                Exceptions = excluded ? [process.ProcessName] : []
            };
            await using var relay = new Relay(settings, Dial);
            using var peer = new TcpClient { NoDelay = true };
            await peer.ConnectAsync(IPAddress.Loopback, relay.Port, ct);
            var stream = peer.GetStream();
            await stream.WriteAsync("CONNECT example.org:443 HTTP/1.1\r\n\r\n"u8.ToArray(), ct);
            using var upstream = await listener.AcceptTcpClientAsync(ct);
            var connected = "HTTP/1.1 200 Connection Established\r\n\r\n"u8.ToArray();
            var response = new byte[connected.Length];
            await stream.ReadExactlyAsync(response, ct);
            Verify(connected.SequenceEqual(response));
            var hello = ClientHello();
            var expected = new byte[hello.Length + (excluded ? 0 : 5)];
            hello.CopyTo(expected, 0);
            if (!excluded) TlsRecord.Frame(expected, hello.Length, TlsRecord.Split(hello, hello.Length, "example.org", 1));
            // Deliver a partial record header followed by the rest of the flight.
            await stream.WriteAsync(hello.AsMemory(0, 3), ct);
            await stream.WriteAsync(hello.AsMemory(3), ct);
            var got = new byte[expected.Length];
            await upstream.GetStream().ReadExactlyAsync(got, ct);
            Verify(got.SequenceEqual(expected));
            byte[] first = [22, 3, 3, 0, 1, 2];
            await upstream.GetStream().WriteAsync(first, ct);
            await stream.ReadExactlyAsync(response.AsMemory(0, first.Length), ct);
            Verify(first.SequenceEqual(response.Take(first.Length)));
            Verify(relay.Snapshot().Changed == (excluded ? 0 : 1));
        }
        Console.WriteLine("Gaming mode: real process exception, fragmented header and byte forwarding OK");
    }
}
