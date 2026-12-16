using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace ZeroRoute;

internal enum Mode { Smart, Gaming, Performance, Compatibility, Custom, Discord }
internal record Provider(string Name, int Profile)
{
    public static Provider[] Load()
    {
        try
        {
            var data = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "providers.json"));
            return (JsonSerializer.Deserialize<Provider[]>(data) ?? [])
                .Where(p => p is { Profile: >= 1 and <= 3, Name.Length: > 0 and < 64 }).Take(64).ToArray();
        }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException) { return []; }
    }
}

internal sealed record Settings
{
    public bool English { get; init; }
    public bool Light { get; init; }
    public bool Silent { get; init; }
    public bool Updates { get; init; }
    public bool Beta { get; init; }
    public bool Shield { get; init; } = true;
    public bool DiscordDoh { get; init; }
    public Mode Mode { get; init; }
    public int Profile { get; init; } = 1;
    public string Provider { get; init; } = "";
    public string[] Domains { get; init; } = [];
    public string[] Exceptions { get; init; } = [];

    internal static readonly string[] Discord = ["discord.com", "discord.gg", "discordapp.com",
        "discordapp.net", "discord.media", "discordcdn.com", "discordstatus.com", "discord.gift"];
    internal string[] Scope => Mode == Mode.Discord ? Discord : Discord.Concat(Domains).Distinct().ToArray();
    internal bool Protect => Shield || Mode == Mode.Gaming;
    // The quick-launch preset is scoped to this engine session.
    internal Settings ForDiscordSession() => this with
    {
        Mode = Mode.Discord,
        DiscordDoh = true,
        Profile = 1,
        Provider = ""
    };

    internal Settings SaveSessionChanges(Settings active, Settings edited)
    {
        bool changedProfile = active.Profile != edited.Profile || active.Provider != edited.Provider;
        return edited with
        {
            Mode = edited.Mode == active.Mode ? Mode : edited.Mode,
            DiscordDoh = edited.DiscordDoh == active.DiscordDoh ? DiscordDoh : edited.DiscordDoh,
            Profile = changedProfile ? edited.Profile : Profile,
            Provider = changedProfile ? edited.Provider : Provider
        };
    }
    private static bool Matches(string host, string[] roots)
    {
        foreach (var root in roots)
        {
            int offset = host.Length - root.Length;
            if (offset >= 0 && (offset == 0 || host[offset - 1] == '.') && host.EndsWith(root, StringComparison.OrdinalIgnoreCase)) return true;
        }
        return false;
    }
    internal static bool IsDiscord(string host) => Matches(host, Discord);
    internal bool Allows(string host) => IsDiscord(host) || (Mode != Mode.Discord && Matches(host, Domains));
    internal static bool ValidHost(string? host) => host is { Length: >= 3 and <= 253 } && host.Contains('.')
        && !IPAddress.TryParse(host, out _) && host.Split('.').All(x => x.Length is >= 1 and <= 63 &&
           x[0] != '-' && x[^1] != '-' && x.All(c => char.IsAsciiLetterOrDigit(c) || c == '-'));

    internal bool Valid() => Enum.IsDefined(Mode) && Profile is >= 1 and <= 3 && Provider is { Length: <= 64 }
        && Domains is { Length: <= 64 } && Domains.All(x => ValidHost(x) && x == x.ToLowerInvariant())
        && Exceptions is { Length: <= 64 } && Exceptions.All(x => x != null &&
           Regex.IsMatch(x, @"\A[\p{L}0-9_ .-]{1,90}\z"));

    internal static string Folder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ZeroRoute");
    internal static string FilePath => Path.Combine(Folder, "settings.json");
    public static Settings Load(out bool error)
    {
        error = false;
        if (!File.Exists(FilePath)) return new();
        try
        {
            if (new FileInfo(FilePath).Length < 65536 && JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath)) is { } s && s.Valid())
                return s;
        }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException) { }
        error = true;
        return new();
    }
    public void Save()
    {
        if (!Valid()) throw new InvalidDataException();
        Directory.CreateDirectory(Folder);
        var temp = FilePath + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temp, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
            File.Move(temp, FilePath, true);
        }
        finally { File.Delete(temp); }
    }
}
