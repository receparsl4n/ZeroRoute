using System.Diagnostics;
using System.Text.Json;
using System.Windows;

namespace ZeroRoute;

internal static class SelfTest
{
    // Offline package check. No registry writes, real app launch or network outside loopback.
    public static int Run(bool discordDoh = false)
    {
        try
        {
            var app = new Application();
            var settings = new Settings { DiscordDoh = discordDoh };
            var window = new MainWindow(settings);
            var root = (FrameworkElement)window.Content;
            root.Measure(new Size(1120, 764));
            root.Arrange(new Rect(0, 0, 1120, 764));
            root.UpdateLayout();
            if (Provider.Load().Length < 7) return 8;
            var result = Task.Run(() => MeasureWorker(settings)).GetAwaiter().GetResult();
            Console.WriteLine(JsonSerializer.Serialize(result));
            app.Shutdown();
            return 0;
        }
        catch (Exception e) { Console.Error.WriteLine(e.GetType().Name); return 9; }
    }

    private static async Task<object> MeasureWorker(Settings settings)
    {
        using var w = new Worker();
        var start = Stopwatch.GetTimestamp();
        await w.StartAsync(settings);
        var startup = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        var process = w.Process;
        var cpu = process.TotalProcessorTime;
        start = Stopwatch.GetTimestamp();
        for (int i = 0; i < 6; i++)
        {
            await Task.Delay(1000);
            await w.Poll();
        }
        process.Refresh();
        double elapsed = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        return new
        {
            settings.DiscordDoh,
            WorkerStartupMs = startup,
            IdleWindowMs = elapsed,
            IdleCpuPercent = (process.TotalProcessorTime - cpu).TotalMilliseconds * 100 / elapsed / Environment.ProcessorCount,
            WorkingSetMiB = process.WorkingSet64 / 1048576.0,
            PrivateMiB = process.PrivateMemorySize64 / 1048576.0
        };
    }
}
