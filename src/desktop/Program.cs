using System.Windows;
using System.Runtime.CompilerServices;
[assembly: InternalsVisibleTo("Tests")]
namespace ZeroRoute;

internal static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        if (args is ["--worker", var name, var pid] && int.TryParse(pid, out int id))
            return Worker.Serve(name, id).GetAwaiter().GetResult();
        if (args is ["--self-test"]) return SelfTest.Run();
        if (args is ["--self-test-doh-idle"]) return SelfTest.Run(true);
        if (args.Length != 0 && args is not ["--silent"]) return 1;
        return RunDesktop(args);
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int RunDesktop(string[] args)
    {
        using var gate = new Mutex(true, @"Local\ZeroRoute.Desktop.46109", out bool first);
        if (!first)
        {
            try { using var evt = EventWaitHandle.OpenExisting(@"Local\ZeroRoute.Show.46109"); evt.Set(); }
            catch (WaitHandleCannotBeOpenedException) { }
            return 0;
        }
        using var show = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\ZeroRoute.Show.46109");
        var app = new Application();
        DiscordEndpoint.Current.Restore(null);
        var window = new MainWindow();
        var reg = ThreadPool.RegisterWaitForSingleObject(show, (_, _) => app.Dispatcher.InvokeAsync(window.Restore), null, -1, false);
        app.MainWindow = window;
        if (!args.Contains("--silent") && !window.Silent) window.Show();
        int result = app.Run();
        reg.Unregister(null);
        return result;
    }
}

