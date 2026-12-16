using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Microsoft.Win32;
using System.Text.Json;

namespace ZeroRoute;

internal sealed partial class MainWindow
{
    private string RestartText => Running ? L(" Değişiklikler motoru yeniden başlatır. Açık tüneller kapanır.", " Changes restart the engine and close open tunnels.") : "";
    private FrameworkElement Connection()
    {
        string[] details = [
            L("Sonraki denemede alternatif bir profil dener.","Tries one alternate profile on the next connection."),
            L("Oyun istisnalarını zorlar. Daha seyrek ölçer.","Forces game exclusions and polls less often."),
            L("64 tünel ve daha küçük aktarım tamponları.","64 tunnels and smaller transfer buffers."),
            L("Yeni bağlantılarda üç profili sırayla dener.","Cycles through three profiles on new connections."),
            L("Seçilen profili sabit tutar.","Sticks to the selected profile."),
            L("Ek alan adlarını kapsam dışında tutar.","Excludes added domains from scope.")];
        var grid = new UniformGrid { Columns = 2 };
        for (int i = 0; i < Modes.Length; i++)
        {
            var m = (Mode)i;
            var selected = config.Mode == m;
            var b = Btn(Modes[i], () => Save(config with { Mode = m }));
            b.Height = 112;
            b.Background = selected ? Active : Surface;
            b.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            b.Content = Col(Pair(Txt(Modes[i], 17, selected ? Blue : Fg, true), Txt(selected ? "✓" : "", 16, Blue, true)), With(Txt(details[i], 13, Muted), 0, 6));
            grid.Children.Add(With(b, i % 2 == 1 ? 6 : 0, 0, i % 2 == 0 ? 6 : 0, 12));
        }
        var state = worker?.State;
        relayText = Txt(state == null ? L("Ölçüm için motoru etkinleştirin.", "Activate the engine to see counters.") : Counters(state), 14, Muted);
        return Col(With(Txt(L("Çalışma modu seçin.", "Choose a mode.") + RestartText, 14, Muted), 0, 0, 0, 17), grid,
            With(Box(Col(Txt(L("Oturum sayaçları", "Session counters"), 16, Fg, true), With(relayText, 0, 8))), 0, 2, 0, 12),
            Section(L("Discord için HTTPS üzerinden DNS", "DNS over HTTPS for Discord"),
                L("Motor yalnızca Discord sorgularını Cloudflare üzerinden çözer. Cloudflare alan adlarını ve genel IP adresinizi görür. Windows DNS ayarları değişmez.",
                "The engine sends only Discord lookups to Cloudflare. Cloudflare sees those names and your public IP. Windows DNS settings stay unchanged.") + RestartText,
                Switch(config.DiscordDoh, () => Save(config with { DiscordDoh = !config.DiscordDoh }))),
            Section(L("Kapsam", "Scope"), L("Yalnızca PAC ile açılan uygulamalarda HTTPS ve WSS. Sistem DNS’i, IP yönlendirmesi ve UDP değişmez.", "HTTPS and WSS in PAC-enabled apps only. System DNS, IP routes and UDP are untouched.")));
    }
    private FrameworkElement ListEditor(bool games)
    {
        var entries = games ? config.Exceptions : config.Domains;
        var title = games ? L("İşlem adı", "Process name") : L("Ek alan adı", "Additional domain");
        var box = Input("", title);
        void Set(string[] values) => Save(games ? config with { Exceptions = values } : config with { Domains = values });
        void Insert()
        {
            string name = box.Text.Trim().ToLowerInvariant();
            if (games && name.EndsWith(".exe", StringComparison.Ordinal)) name = name[..^4];
            if (name.Length == 0 || (!games && !Settings.ValidHost(name))) { Error(L("Örnekteki biçimi kullanın.", "Use the format shown in the example.")); return; }
            Set(entries.Append(name).Distinct(StringComparer.OrdinalIgnoreCase).ToArray());
        }
        box.KeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.Enter) Guard(Insert); };
        var list = Col(Txt(title, 16, Fg, true), With(Txt((games ? "game.exe" : "example.org") + RestartText, 13, Muted), 0, 4, 0, 12),
            Pair(box, With(Btn(L("Ekle", "Add"), Insert, true), 12)));
        foreach (var entry in entries)
            list.Children.Add(With(Pair(Txt(entry), Btn(L("Kaldır", "Remove"), () => Set(entries.Where(x => x != entry).ToArray()))), 0, 10));
        return Box(list);
    }
    private FrameworkElement Gaming()
    {
        var shield = Switch(config.Protect, () => Save(config with { Shield = !config.Shield }));
        shield.IsEnabled = config.Mode != Mode.Gaming;
        return Col(Section(L("Oyun istisnaları", "Game exclusions"),
            L("Eşleşen işlemde TLS kaydı bölünmez. UDP her zaman doğrudan gider. Gaming modunda koruma zorunludur.", "Matching processes skip TLS splitting. UDP always stays direct. Gaming mode enforces exclusions.") + RestartText, shield),
            Section(L("Yerleşik işlem adları", "Built-in process names"), string.Join("   ·   ", Shield.Games)),
            ListEditor(true),
            With(Txt(L("Kişisel istisnalar her modda geçerlidir. Oyun ve anti-cheat uyumluluğu doğrulanmadı.", "Personal exceptions always apply. Game and anti-cheat compatibility is unverified."), 13, Muted), 0, 16));
    }
    private bool DiscordIsClosed()
    {
        var ps = Process.GetProcessesByName("Discord");
        foreach (var p in ps) p.Dispose();
        if (ps.Length == 0) return true;
        Error(L("Önce Discord’u sistem tepsisinden tamamen kapatın.", "Quit Discord from the system tray first."));
        return false;
    }

    private void OpenClient(bool desktop, string host = "discord.com")
    {
        if (worker?.State == null || (desktop && !DiscordIsClosed())) return;
        try { worker.OpenClient(desktop, host); }
        catch (InvalidOperationException) { Error(L("Discord için başka bir güncelleme adresi etkin. Önce diğer yardımcıyı kapatın.", "Another Discord update address is configured. Close the other helper first.")); }
    }

    private FrameworkElement Apps()
    {
        var state = worker?.State;
        var buttons = Row();
        bool browser = Launch.Browser != null;
        bool desktop = false;
        try { desktop = Launch.Discord != null; } catch (IOException) { } catch (UnauthorizedAccessException) { }
        var web = Btn("Discord Web", () => OpenClient(false), true, 13);
        var app = Btn("Discord Desktop", () => OpenClient(true));
        web.IsEnabled = state != null && browser; app.IsEnabled = state != null && desktop;
        Add(buttons, web, With(app, 10));
        if (state == null) buttons.Children.Add(With(Btn(L("Etkinleştir", "Activate"), Toggle), 10));
        var msg = L("Motoru açıp buradan başlatın. Web için ayrı bir Edge veya Chrome penceresi açılır. Oturum bitince pencereyi kapatın.",
            "Activate and launch here. Web opens a separate Edge or Chrome window. Close it when finished.");
        if (!browser) msg += L(" Edge veya Chrome bulunamadı.", " No Edge or Chrome found.");
        if (!desktop) msg += L(" Discord Desktop bulunamadı.", " Desktop client not found.");
        var result = Col(Box(Col(Txt(L("Uygulama başlat", "Launch an application"), 17, Fg, true), With(Txt(msg, 14, Muted), 0, 7, 0, 16), buttons)),
            With(Section(L("Discord kapsamı", "Discord scope"), string.Join("   ·   ", Settings.Discord)), 0, 12, 0, 12));
        if (state != null)
        {
            var copy = Btn(L("PAC adresini kopyala", "Copy PAC URL"), () => Clipboard.SetText($"http://127.0.0.1:{state.Port}{state.Path}"));
            result.Children.Add(Section(L("Oturuma özel PAC", "Session PAC"), L("Uyumlu uygulamalar için. Motor yeniden başlayınca adres değişir.", "For compatible apps. The URL changes on engine restart."), copy));
        }
        if (config.Mode != Mode.Discord)
        {
            if (browser && state != null && config.Domains.Length > 0)
            {
                var links = new WrapPanel();
                foreach (var host in config.Domains) links.Children.Add(With(Btn(host, () => OpenClient(false, host)), 0, 0, 8, 10));
                result.Children.Add(links);
            }
            result.Children.Add(ListEditor(false));
        }
        result.Children.Add(With(Txt(L("Discord DNS açıkken ZeroRoute resmî güncelleme adresine bağlanır ve geçici başlangıç ayarını geri alır. Ses desteği doğrulanmadı.",
            "With Discord DNS on, ZeroRoute contacts the official updater and restores the temporary startup setting. Voice remains untested."), 13, Muted), 0, 15));
        return result;
    }
    private FrameworkElement Profiles()
    {
        var items = Col();
        string[] detail = [L("Alan adının ortasında", "At the midpoint of the host"), L("Alan adının ilk harfinden sonra", "After the first host character"), L("El sıkışma başlığından sonra", "After the handshake header")];
        for (int i = 0; i < 3; i++)
        {
            int id = i + 1;
            bool active = id == config.Profile;
            items.Children.Add(Section(Strategies[i], detail[i], Btn(active ? L("Seçili", "Selected") : L("Seç", "Select"), () => Save(config with { Profile = id, Provider = "" }), active)));
        }
        var tags = new WrapPanel();
        foreach (var p in Provider.Load()) tags.Children.Add(With(Btn(p.Name, () => Save(config with { Profile = p.Profile, Provider = p.Name }), config.Provider == p.Name), 0, 0, 8, 8));
        return Col(With(Txt(L("İlk TLS kaydı için bir başlangıç profili seçin.", "Select a starting profile for the first TLS record.") + RestartText, 14, Muted), 0, 0, 0, 18), items,
            Box(Col(Txt(L("Servis sağlayıcıları  ·  Deneysel", "Internet providers  ·  Experimental"), 17, Fg, true),
            With(Txt(L("Bu ön ayarlar henüz gerçek ağlarda doğrulanmadı. Hepsi aynı başlangıç profilini kullanır.", "These presets have not been validated on real networks. All currently use the same initial profile."), 14, Muted), 0, 7, 0, 15), tags)));
    }
    private async void Measure()
    {
        measuring = true; Draw();
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(lifetime.Token);
        timeout.CancelAfter(60000);
        try { report = await Task.Run(() => Benchmark.Run(timeout.Token)); }
        catch (Exception) { Error(L("Yerel TLS testi tamamlanamadı.", "Local TLS test could not finish.")); }
        finally { measuring = false; if (!closing) Draw(); }
    }
    private void Export(object data)
    {
        var dlg = new SaveFileDialog { Filter = "JSON|*.json", FileName = "ZeroRoute-benchmark.json" };
        if (dlg.ShowDialog(this) == true) File.WriteAllText(dlg.FileName, JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true }));
    }
    private FrameworkElement Bench()
    {
        var btn = Btn(measuring ? L("Ölçülüyor…", "Testing…") : L("Testi başlat", "Run test"), Measure, true);
        btn.IsEnabled = !measuring && !probing;
        var root = Col(Section(L("Yerel TLS karşılaştırması", "Local TLS comparison"),
            L("100 gidiş dönüş, iki yönde 8 MiB. CPU ve RAM test sürecinin tamamını içerir. İnternet hızını, paket kaybını ve FPS’yi ölçmez.",
            "100 round trips, 8 MiB each way. CPU and RAM cover the test process. Internet speed, packet loss and FPS are outside this test."), btn));
        if (report == null) return Add(root, InternetCard());
        var a = report.Direct; var b = report.Enabled;
        var table = Col(Pair(Txt(report.Utc.ToLocalTime().ToString("g"), 13, Muted), Btn(L("JSON kaydet", "Save JSON"), () => Export(report), false, 18)));
        void Line(string name, string v1, string v2, bool heading = false)
        {
            var cells = new UniformGrid { Columns = 3 };
            var ink = heading ? Blue : Fg;
            Add(cells, Txt(name, 14, heading ? Blue : Muted, heading), Txt(v1, 14, ink, true), Txt(v2, 14, ink, true));
            table.Children.Add(With(cells, 0, 10));
        }
        Line(L("Ölçüm", "Metric"), L("Doğrudan", "Direct"), L("Motor açık", "Engine on"), true);
        Line(L("Ortalama RTT (ms)", "Mean RTT (ms)"), $"{a.Average:F3}", $"{b.Average:F3}");
        var bars = new Grid();
        double max = Math.Max(.0001, Math.Max(a.Average, b.Average));
        foreach ((double val, Brush fill, int y) in new[] { (a.Average, Muted, 0), (b.Average, Blue, 11) })
        {
            var bar = new Border { Height = 7, Width = 360 * val / max, Background = fill, CornerRadius = new(3), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
            bars.Children.Add(With(bar, 0, y));
        }
        table.Children.Add(With(bars, 0, 9));
        Line("Min / Max (ms)", $"{a.Minimum:F3} / {a.Maximum:F3}", $"{b.Minimum:F3} / {b.Maximum:F3}");
        Line("P95 / P99 (ms)", $"{a.P95:F3} / {a.P99:F3}", $"{b.P95:F3} / {b.P99:F3}");
        Line("Jitter (ms)", $"{a.Jitter:F3}", $"{b.Jitter:F3}");
        Line(L("İndirme (Mbit/s)", "Download (Mbit/s)"), $"{a.DownloadMbps:F1}", $"{b.DownloadMbps:F1}");
        Line(L("Yükleme (Mbit/s)", "Upload (Mbit/s)"), $"{a.UploadMbps:F1}", $"{b.UploadMbps:F1}");
        Line("localhost DNS (ms)", $"{a.LocalDnsMs:F3}", $"{b.LocalDnsMs:F3}");
        Line("CPU (%)", $"{a.CpuPercent:F1}", $"{b.CpuPercent:F1}");
        Line("RAM (MiB)", $"{a.WorkingSetMiB:F1}", $"{b.WorkingSetMiB:F1}");
        Line(L("TLS kayıt işlemi (µs)", "TLS framing (µs)"), "—", $"{b.FramingUs:F1}");
        root.Children.Add(With(Box(table), 0, 0, 0, 12));
        root.Children.Add(InternetCard());
        return root;
    }
}
