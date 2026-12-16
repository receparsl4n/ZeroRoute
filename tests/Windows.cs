using System.Diagnostics;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ZeroRoute;

internal static partial class Tests
{
    [STAThread]
    public static int Main(string[] args)
    {
        if (args is ["--footage", var path]) return Capture(path);
        if (args is ["--render", var folder])
        {
            Directory.CreateDirectory(folder);
            var app = new Application();
            foreach (var english in new[] { false, true })
            {
                var w = new MainWindow(new Settings { English = english, Light = english });
                for (int i = 0; i < 8; i++)
                {
                    w.Draw(i);
                    var root = (FrameworkElement)w.Content;
                    root.Measure(new Size(w.Width, w.Height));
                    root.Arrange(new Rect(0, 0, w.Width, w.Height));
                    root.UpdateLayout();
                    var bmp = new RenderTargetBitmap((int)w.Width, (int)w.Height, 96, 96, PixelFormats.Pbgra32);
                    bmp.Render(root);
                    var png = new PngBitmapEncoder();
                    png.Frames.Add(BitmapFrame.Create(bmp));
                    using var file = File.Create(Path.Combine(folder, (english ? "en" : "tr") + i + ".png"));
                    png.Save(file);
                }
            }
            app.Shutdown();
            return 0;
        }
        return Run(args).GetAwaiter().GetResult();
    }
    private static async Task<int> Online()
    {
        using var worker = new Worker();
        await worker.StartAsync(new Settings());
        foreach (var path in new[] { false, true })
        {
            Console.WriteLine(path ? "Relay" : "Direct");
            using var timeout = new CancellationTokenSource(15000);
            try
            {
                var r = await Benchmark.CheckDiscord(path ? worker.State : null, timeout.Token);
                Console.WriteLine($"discord.com/api/v10/gateway : HTTP {r.Code}, {r.Ms:F1} ms");
            }
            catch (Exception e) { Console.WriteLine(e.GetBaseException() is SocketException ex ? ex.SocketErrorCode : e.GetBaseException().GetType().Name); }
            await worker.Poll();
            Console.WriteLine($"Changed records {worker.State!.Changed}, errors {worker.State.Errors}");
        }
        foreach (bool via in new[] { false, true })
        {
            using var h = new System.Net.Http.SocketsHttpHandler { UseProxy = via, Proxy = new System.Net.WebProxy("127.0.0.1", worker.State!.Port), AllowAutoRedirect = false, UseCookies = false };
            using var http = new System.Net.Http.HttpClient(h) { Timeout = TimeSpan.FromSeconds(14) };
            try
            {
                using var response = await http.GetAsync("https://cdn.discordapp.com/", System.Net.Http.HttpCompletionOption.ResponseHeadersRead);
                Console.WriteLine($"CDN root, relay={via}, HTTP {(int)response.StatusCode}");
            }
            catch (Exception e) { Console.WriteLine($"CDN root, relay={via}, " + (e.GetBaseException() is SocketException ex ? ex.SocketErrorCode.ToString() : e.GetBaseException().GetType().Name)); }
            await worker.Poll();
            Console.WriteLine($"Changed records {worker.State!.Changed}, errors {worker.State.Errors}");
        }
        return 0;
    }
    private static void Signatures()
    {
        Verify(Releases.Rank("v1.0.0") is { Kind: 3 });
        Verify(Releases.Rank("v2.0.0-beta.4") is { Kind: 1, N: 4 });
        Verify(Releases.Rank("v1.0.0/../bad") == null);
        using var key = RSA.Create(3072);
        var expected = SHA256.HashData("fixture"u8);
        var sums = Encoding.UTF8.GetBytes(Convert.ToHexString(expected) + "  test.exe\n");
        var sig = key.SignData(sums, HashAlgorithmName.SHA256, RSASignaturePadding.Pss);
        Verify(Releases.VerifyManifest(key.ExportSubjectPublicKeyInfoPem(), "test.exe", sums, sig).SequenceEqual(expected));
        sums[0] ^= 1;
        try { Releases.VerifyManifest(key.ExportSubjectPublicKeyInfoPem(), "test.exe", sums, sig); Verify(false); }
        catch (CryptographicException) { Verify(true); }
    }
    private static async Task Crash(CancellationToken ct)
    {
        var psi = new ProcessStartInfo(Environment.ProcessPath!, "--parent") { UseShellExecute = false, RedirectStandardOutput = true, CreateNoWindow = true };
        using var parent = Process.Start(psi)!;
        var line = await parent.StandardOutput.ReadLineAsync(ct);
        using var child = Process.GetProcessById(int.Parse(line!));
        parent.Kill();
        await child.WaitForExitAsync(ct).WaitAsync(TimeSpan.FromSeconds(8), ct);
        Verify(child.HasExited);
        Console.WriteLine("Forced parent shutdown: worker exited");
    }
}
