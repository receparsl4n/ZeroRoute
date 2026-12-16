using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using System.Diagnostics;
using System.Text;
using ZeroRoute;
internal static partial class Tests
{
    private static byte[] Vector(byte[] body) => [(byte)(body.Length >> 8), (byte)body.Length, .. body];
    private static byte[] ClientHello()
    {
        byte[] names = Vector([0, .. Vector(Encoding.ASCII.GetBytes("example.org"))]);
        byte[] extensions = Vector([0, 0, .. Vector(names)]);
        byte[] hello = [3, 3, .. new byte[32], 0, 0, 2, 0x13, 1, 1, 0, .. extensions];
        byte[] record = [22, 3, 1, .. Vector([1, 0, .. Vector(hello)])];
        return record;
    }
    private static void ClientHellos()
    {
        var record = ClientHello();
        Verify(TlsRecord.Split(record, record.Length, "different.org", 1) == 0);
        for (int i = 0; i < record.Length; i++) Verify(TlsRecord.Split(record, i, "example.org", 1) == 0);
        foreach (int profile in new[] { 1, 2, 3 })
        {
            byte[] data = [.. record, .. new byte[5]];
            var offset = TlsRecord.Split(data, record.Length, "example.org", profile);
            Verify(offset > 5 && offset < record.Length);
            int n = TlsRecord.Frame(data, record.Length, offset);
            Verify(n == record.Length + 5);
            Verify(BinaryPrimitives.ReadUInt16BigEndian(data.AsSpan(3)) == offset - 5);
            Verify(BinaryPrimitives.ReadUInt16BigEndian(data.AsSpan(offset + 3)) == record.Length - offset);
            Verify(data[5..offset].Concat(data[(offset + 5)..]).SequenceEqual(record[5..]));
        }
        for (int i = 0; i < record.Length; i++)
        {
            var mutated = record.ToArray();
            mutated[i] ^= 0xff;
            int split = TlsRecord.Split(mutated, mutated.Length, "example.org", 1);
            Verify(split == 0 || split > 5 && split < record.Length);
        }
    }

    private static async Task Churn(CancellationToken ct)
    {
        using var proc = Process.GetCurrentProcess();
        var before = proc.HandleCount;
        for (int i = 0; i < 50; i++)
        {
            await using var relay = new Relay(new Settings());
            using var c = new TcpClient();
            await c.ConnectAsync(IPAddress.Loopback, relay.Port, ct);
            if (i == 0)
                Verify(Shield.Owner(((IPEndPoint)c.Client.LocalEndPoint!).Port, relay.Port) == proc.ProcessName);
            await c.GetStream().WriteAsync("CONNECT discord"u8.ToArray(), ct);
        }
        GC.Collect();
        GC.WaitForPendingFinalizers();
        proc.Refresh();
        var delta = proc.HandleCount - before;
        Console.WriteLine($"50 partial disconnects & restarts, handle delta {delta}");
        Verify(delta < 40);
    }
}
