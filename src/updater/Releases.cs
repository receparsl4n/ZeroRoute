using System.Net.Http;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace ZeroRoute;

internal record Release(string Tag, string Notes)
{
    public string FileName => $"ZeroRoute-{Tag}-x64-Setup.exe";
}
internal static class Releases
{
    // Set these two values at build time only. Never accept a trust anchor from an update.
    internal static readonly string Repository = "";
    internal static readonly string PublicKeyPem = "";
    public static bool Configured => Regex.IsMatch(Repository, @"\A[A-Za-z0-9_-]+/[A-Za-z0-9_-]+\z") && PublicKeyPem.Length > 0;
    public static string Version => typeof(Releases).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion.Split('+')[0];

    internal static (int Major, int Minor, int Patch, int Kind, int N)? Rank(string tag)
    {
        var m = Regex.Match(tag, @"\Av([0-9]{1,6})\.([0-9]{1,6})\.([0-9]{1,6})(?:-(alpha|beta|rc)\.([0-9]{1,6}))?\z", RegexOptions.CultureInvariant);
        if (!m.Success) return null;
        int Number(int i) => int.TryParse(m.Groups[i].Value, out int n) ? n : 0;
        return (Number(1), Number(2), Number(3), m.Groups[4].Value switch { "alpha" => 0, "beta" => 1, "rc" => 2, _ => 3 }, Number(5));
    }
    private static HttpClient Client(long limit)
    {
        if (!Configured) throw new InvalidOperationException();
        var http = new HttpClient(new SocketsHttpHandler { UseCookies = false, UseProxy = false, MaxAutomaticRedirections = 3 })
        { MaxResponseContentBufferSize = limit, Timeout = TimeSpan.FromSeconds(90) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("ZeroRoute/" + Version);
        return http;
    }
    public static async Task<Release?> Find(bool beta, CancellationToken ct)
    {
        using var http = Client(4 * 1024 * 1024);
        using var data = JsonDocument.Parse(await http.GetByteArrayAsync($"https://api.github.com/repos/{Repository}/releases?per_page=30", ct));
        var best = Rank("v" + Version) ?? throw new InvalidDataException();
        Release? found = null;
        foreach (var entry in data.RootElement.EnumerateArray())
        {
            if (entry.GetProperty("draft").GetBoolean()) continue;
            var tag = entry.GetProperty("tag_name").GetString()!;
            if (Rank(tag) is not { } rank || rank.CompareTo(best) <= 0 || rank.Kind == 0) continue;
            if (!beta && (rank.Kind != 3 || entry.GetProperty("prerelease").GetBoolean())) continue;
            best = rank;
            var text = entry.TryGetProperty("body", out var body) ? body.GetString() ?? "" : "";
            found = new(tag, text[..Math.Min(text.Length, 700)]);
        }
        return found;
    }
    internal static byte[] VerifyManifest(string key, string file, byte[] sums, byte[] signature)
    {
        using var rsa = RSA.Create();
        rsa.ImportFromPem(key);
        if (rsa.KeySize < 3072 || !rsa.VerifyData(sums, signature, HashAlgorithmName.SHA256, RSASignaturePadding.Pss))
            throw new CryptographicException();
        string match = Encoding.UTF8.GetString(sums).Split('\n').Select(x => x.TrimEnd('\r'))
            .Single(x => x.Length == 66 + file.Length && x[64..] == "  " + file);
        return Convert.FromHexString(match[..64]);
    }
    public static async Task Stage(Release release, string destination, CancellationToken ct)
    {
        if (Rank(release.Tag) == null) throw new InvalidDataException();
        string prefix = $"https://github.com/{Repository}/releases/download/{release.Tag}/";
        using var http = Client(65536);
        var hash = VerifyManifest(PublicKeyPem, release.FileName, await http.GetByteArrayAsync(prefix + "SHA256SUMS.txt", ct),
            await http.GetByteArrayAsync(prefix + "SHA256SUMS.txt.sig", ct));
        using var transfer = Client(160 * 1024 * 1024);
        var bytes = await transfer.GetByteArrayAsync(prefix + release.FileName, ct);
        if (!CryptographicOperations.FixedTimeEquals(hash, SHA256.HashData(bytes))) throw new CryptographicException();
        var temp = destination + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try { await File.WriteAllBytesAsync(temp, bytes, ct); File.Move(temp, destination, false); }
        finally { File.Delete(temp); }
    }
}
