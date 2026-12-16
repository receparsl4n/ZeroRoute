using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace ZeroRoute;

// A lease covers the startup property only. Never keep a copy of a Discord profile.
internal sealed class DiscordEndpoint(string settingsFile, string journal)
{
    private const string Key = "NEW_UPDATE_ENDPOINT";
    private static readonly UTF8Encoding Utf8 = new(false, true);
    internal static DiscordEndpoint Current => new(
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "discord", "settings.json"),
        Path.Combine(Settings.Folder, "discord-startup.txt"));

    private static bool Valid(string url) => Uri.TryCreate(url, UriKind.Absolute, out var u) &&
        u.Scheme == "http" && u.Host == "127.0.0.1" && u.Port > 1023 && u.AbsolutePath.Length == 69 &&
        u.AbsolutePath.StartsWith("/zr-", StringComparison.Ordinal) && u.AbsolutePath.EndsWith('/') &&
        u.AbsolutePath.AsSpan(4, 64).IndexOfAnyExcept("0123456789ABCDEF".AsSpan()) < 0 &&
        url == $"http://127.0.0.1:{u.Port}{u.AbsolutePath}";

    private T Exclusive<T>(Func<T> action)
    {
        using var gate = new Mutex(false, @"Local\ZeroRoute.DiscordStartup.46109");
        try { if (!gate.WaitOne(1800)) throw new IOException("Discord is busy."); }
        catch (AbandonedMutexException) { }
        try { return action(); }
        finally { gate.ReleaseMutex(); }
    }

    private (byte[] Raw, string Text, JsonObject Obj) Read()
    {
        var file = new FileInfo(settingsFile);
        if (!file.Exists || file.Length > 1048576 || file.LinkTarget != null || file.Directory?.LinkTarget != null)
            throw new IOException("Check Discord installation.");
        byte[] raw = File.ReadAllBytes(settingsFile);
        string text = Utf8.GetString(raw).TrimStart('\uFEFF');
        try
        {
            var obj = JsonNode.Parse(text) as JsonObject ?? throw new IOException("Invalid Discord settings.");
            _ = obj.Count;
            return (raw, text, obj);
        }
        catch (Exception e) when (e is JsonException or ArgumentException or InvalidOperationException)
        { throw new IOException("Unreadable Discord settings.", e); }
    }

    private void Replace(byte[] expected, string text)
    {
        string temp = settingsFile + ".zr-" + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var writer = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                if (expected.AsSpan().StartsWith(Encoding.UTF8.Preamble)) writer.Write(Encoding.UTF8.Preamble);
                writer.Write(Utf8.GetBytes(text));
                writer.Flush(true);
            }
            if (!File.ReadAllBytes(settingsFile).AsSpan().SequenceEqual(expected)) throw new IOException("Discord settings changed.");
            File.Replace(temp, settingsFile, null);
        }
        finally { File.Delete(temp); }
    }

    private static string Property(string endpoint) => $"\"{Key}\":\"{endpoint}\"";
    internal void Arm(string owner, string endpoint) => Exclusive(() =>
    {
        if (!Valid(endpoint) || string.IsNullOrEmpty(owner) || owner.Contains('\n')) throw new ArgumentException();
        if (File.Exists(journal)) throw new IOException("Another startup is active.");
        var (raw, text, obj) = Read();
        if (obj.Any(x => x.Key.Equals(Key, StringComparison.OrdinalIgnoreCase))) throw new InvalidOperationException("Existing Discord updater override.");
        var property = Property(endpoint) + (obj.Count > 0 ? "," : "");
        Directory.CreateDirectory(Path.GetDirectoryName(journal)!);
        using (var stream = new FileStream(journal, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            stream.Write(Utf8.GetBytes(owner + "\n" + endpoint));
            stream.Flush(true);
        }
        Replace(raw, text.Insert(text.IndexOf('{') + 1, property));
        return true;
    });

    internal bool Restore(string? owner)
    {
        if (!File.Exists(journal)) return true;
        try
        {
            return Exclusive(() =>
            {
                if (!File.Exists(journal)) return true;
                var info = new FileInfo(journal);
                if (info.Length > 512 || info.LinkTarget != null) return false;
                var record = File.ReadAllLines(journal);
                if (record.Length != 2 || !Valid(record[1])) return false;
                if (owner != null && record[0] != owner) return false;
                if (File.Exists(settingsFile))
                {
                    var (raw, text, obj) = Read();
                    if (obj[Key] is JsonValue v && v.TryGetValue<string>(out var current) && current == record[1])
                    {
                        var property = Property(current) + (obj.Count > 1 ? "," : "");
                        int start = text.IndexOf('{') + 1;
                        if (text.AsSpan(start).StartsWith(property, StringComparison.Ordinal))
                            text = text.Remove(start, property.Length);
                        else
                        {
                            obj.Remove(Key);
                            text = obj.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
                        }
                        Replace(raw, text);
                    }
                }
                File.Delete(journal);
                return true;
            });
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or JsonException or InvalidOperationException)
        { return false; }
    }
}
