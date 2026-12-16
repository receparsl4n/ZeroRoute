using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;
using System.Text.Json;
using ZeroRoute;

internal static partial class Tests
{
    // Interactive, explicitly selected field test. Never run as part of the offline suite.
    // The application owns the client window. This test never reads its content or closes it.
    private static async Task<int> ClientSession(bool desktop, string report)
    {
        var path = desktop ? Launch.Discord : Launch.Browser;
        if (path == null) { Console.Error.WriteLine("Client unavailable."); return 2; }
        string app = Path.GetFileNameWithoutExtension(path);
        if (desktop)
        {
            var processes = Process.GetProcessesByName(app);
            foreach (var p in processes) p.Dispose();
            if (processes.Length != 0) { Console.Error.WriteLine("Exit Discord normally first."); return 3; }
        }
        string end = report + ".stop";
        if (File.Exists(end)) throw new IOException("Use a fresh report path.");
        await using var file = new FileStream(report, FileMode.CreateNew, FileAccess.Write, FileShare.ReadWrite);
        await using var writer = new StreamWriter(file) { AutoFlush = true };
        var settings = new Settings { Profile = 3 }.ForDiscordSession();
        using var worker = new Worker();
        await worker.StartAsync(settings);
        var start = Stopwatch.StartNew();
        Console.WriteLine("Discord Only with Cloudflare. Close the test client before stopping the relay.");
        worker.OpenClient(desktop);
        int peak = 0;
        while (start.Elapsed < TimeSpan.FromMinutes(15) && !File.Exists(end))
        {
            await worker.Poll();
            var s = worker.State!;
            int peers = 0;
            foreach (var connection in IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpConnections())
            {
                if (connection.State != TcpState.Established || connection.RemoteEndPoint.Port != s.Port ||
                    !IPAddress.IsLoopback(connection.LocalEndPoint.Address) || !IPAddress.IsLoopback(connection.RemoteEndPoint.Address)) continue;
                if (string.Equals(Shield.Owner(connection.LocalEndPoint.Port, s.Port), app, StringComparison.OrdinalIgnoreCase)) peers++;
            }
            peak = Math.Max(peak, peers);
            await writer.WriteLineAsync(JsonSerializer.Serialize(new
            {
                ElapsedSeconds = (int)start.Elapsed.TotalSeconds,
                Client = app,
                EstablishedClientSockets = peers,
                s.Open,
                s.Changed,
                s.Errors,
                s.DnsFailures,
                Manifests = worker.Updates?.Manifests,
                Failures = worker.Updates?.Failures,
                LastCode = worker.Updates?.LastCode,
                IsRestored = worker.Updates?.IsRestored
            }));
            await Task.Delay(1000);
        }
        Console.WriteLine($"Peak client sockets {peak}, split records {worker.State!.Changed}, DNS failures {worker.State.DnsFailures}");
        bool startupOk = !desktop || worker.Updates is { Manifests: > 0, IsRestored: true, Failures: 0 };
        return peak > 0 && worker.State.Changed > 0 && startupOk ? 0 : 1;
    }
}
