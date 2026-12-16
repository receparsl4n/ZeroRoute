using System.Text.Json;
using ZeroRoute;

internal static partial class Tests
{
    private static void DiscordStartupTests()
    {
        var saved = new Settings { Profile = 3, Provider = "example", Domains = ["extra.test"] };
        var quick = saved.ForDiscordSession();
        Verify(quick is { Mode: Mode.Discord, DiscordDoh: true, Profile: 1, Provider: "" });
        Verify(!quick.Allows("extra.test") && saved.Allows("extra.test"));
        Verify(saved.SaveSessionChanges(quick, quick with { Light = true }) == saved with { Light = true });
        Verify(saved.SaveSessionChanges(quick, quick with { Profile = 2 }) == saved with { Profile = 2, Provider = "" });
        Verify(saved.SaveSessionChanges(quick, quick) == saved);
        var retry = new Policy(quick with { Profile = 3 });
        retry.Observe("discord.com", 3, false);
        Verify(retry.Select("discord.com") == 1 && retry.Select("updates.discord.com") == 3);
        retry.Observe("discord.com", 1, true);
        Verify(retry.Select("discord.com") == 1);
        const string token = "/zr-a/";
        static Uri? Check(string route) => DiscordUpdates.Destination("GET " + token + route + " HTTP/1.1", token);
        foreach (var distribution in new[] { "app", "phoenix" })
        {
            string path = $"distributions/{distribution}/manifests/latest?platform=win&arch=x64";
            Verify(Check(path)?.AbsoluteUri == "https://updates.discord.com/" + path);
        }
        foreach (var bad in new[]{"", "http://example.org/","/example.org","distributions/app/manifests/../latest",
            "distributions/app/manifests/latest#bad","distributions/app/manifests/latest\\bad","distributions/app/manifests/latest?\r\nInjected","api/v10/gateway",
            "distributions/app/manifests/latest/extra","distributions/app/manifests/%6catest"})
            Verify(Check(bad) == null);
        Verify(DiscordUpdates.Destination("POST /zr-a/distributions/app/manifests/latest HTTP/1.1", token) == null);
        Verify(DiscordUpdates.Destination("GET /zr-b/distributions/app/manifests/latest HTTP/1.1", token) == null);
        var folder = Directory.CreateTempSubdirectory("ZeroRoute-fixture-");
        string path1 = Path.Combine(folder.FullName, "settings.json"), journal = Path.Combine(folder.FullName, "owner");
        string url = "http://127.0.0.1:54217/zr-" + new string('F', 64) + "/";
        var lease = new DiscordEndpoint(path1, journal);
        try
        {
            foreach (string initial in new[] { "{}", "{ \n  \"locale\": \"tr\", \"nested\": {\"theme\":\"dark\"}\n}" })
            {
                File.WriteAllText(path1, initial);
                lease.Arm("one", url);
                Verify(File.ReadAllText(path1).Contains(url) && !File.ReadAllText(journal).Contains("locale"));
                Verify(!lease.Restore("wrong") && File.ReadAllText(path1).Contains(url));
                Verify(lease.Restore("one") && File.ReadAllText(path1) == initial && !File.Exists(journal));
            }
            lease.Arm("one", url);
            File.WriteAllText(path1, JsonSerializer.Serialize(new { changed = 42, NEW_UPDATE_ENDPOINT = url }));
            Verify(lease.Restore(null) && File.ReadAllText(path1).Contains("42") && !File.ReadAllText(path1).Contains(url));
            lease.Arm("one", url);
            const string other = "{\"NEW_UPDATE_ENDPOINT\":\"https://example.org\"}";
            File.WriteAllText(path1, other);
            Verify(lease.Restore("one") && File.ReadAllText(path1) == other);
            try { lease.Arm("two", url); Verify(false); } catch (InvalidOperationException) { Verify(!File.Exists(journal)); }
            try { lease.Arm("two", "https://example.org"); Verify(false); } catch (ArgumentException) { Verify(true); }
            File.WriteAllText(path1, "{invalid");
            try { lease.Arm("two", url); Verify(false); } catch (IOException) { Verify(File.ReadAllText(path1) == "{invalid"); }
        }
        finally
        {
            File.Delete(path1); File.Delete(journal); folder.Delete();
        }
        Console.WriteLine("Discord startup: fixed HTTPS destinations, ownership and settings recovery OK");
    }
}
