using System.Diagnostics;

namespace ZeroRoute;

internal static class Launch
{
    private static readonly string[] Bases = [Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
        Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)];

    public static string? Browser => Bases.SelectMany(root => new[] { Path.Combine(root, @"Microsoft\Edge\Application\msedge.exe"),
        Path.Combine(root, @"Google\Chrome\Application\chrome.exe") }).FirstOrDefault(File.Exists);
    public static string? Discord
    {
        get
        {
            string root = Path.Combine(Bases[2], "Discord");
            if (!Directory.Exists(root)) return null;
            return Directory.EnumerateDirectories(root, "app-*").Where(x => Version.TryParse(Path.GetFileName(x)[4..], out _))
                .OrderByDescending(x => Version.Parse(Path.GetFileName(x)[4..])).Select(x => Path.Combine(x, "Discord.exe")).FirstOrDefault(File.Exists);
        }
    }

    public static void Open(Status s, bool desktop, string host = "discord.com")
    {
        var exe = (desktop ? Discord : Browser) ?? throw new FileNotFoundException();
        var start = new ProcessStartInfo(exe) { UseShellExecute = false };
        start.ArgumentList.Add($"--proxy-pac-url=http://127.0.0.1:{s.Port}{s.Path}");
        if (!desktop)
        {
            // An isolated browser context prevents an existing window from silently ignoring the PAC option.
            start.ArgumentList.Add("--user-data-dir=" + Path.Combine(Settings.Folder, "Browser"));
            start.ArgumentList.Add("--inprivate");
            start.ArgumentList.Add("--incognito");
            start.ArgumentList.Add("--no-first-run");
            start.ArgumentList.Add("https://" + host + (host == "discord.com" ? "/app" : "/"));
        }
        Process.Start(start)?.Dispose();
    }
}
