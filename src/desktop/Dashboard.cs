using System.Net.NetworkInformation;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Shapes;

namespace ZeroRoute;

internal sealed partial class MainWindow
{
    private FrameworkElement Power(string label)
    {
        var grid = new Grid { Width = 242, Height = 242 };
        foreach (int size in new[] { 236, 194, 156 })
        {
            var circle = new Ellipse { Width = size, Height = size, Stroke = C("#294367", "#C6DCF9"), StrokeThickness = 1.2 };
            if (size == 236) circle.StrokeDashArray = new() { 1.2, 5 };
            grid.Children.Add(circle);
        }
        var ticks = new Canvas { Width = 242, Height = 242 };
        for (int i = 0; i < 60; i++)
        {
            var color = i < 10 || i >= 50 ? Blue : C("#395883", "#ABC5E8");
            ticks.Children.Add(new Line { X1 = 121, Y1 = 29, X2 = 121, Y2 = i % 5 == 0 ? 39 : 34, Stroke = color, StrokeThickness = i % 5 == 0 ? 2 : 1.3, RenderTransform = new RotateTransform(i * 6, 121, 121) });
        }
        grid.Children.Add(ticks);
        var power = Btn(label, Toggle, bare: true);
        power.Width = 138; power.Height = 138; power.Padding = new(0);
        power.Content = Box(Glyph(8, Brushes.White, 50), 42, new LinearGradientBrush(
            Running ? Color.FromRgb(35, 189, 155) : Color.FromRgb(58, 149, 255),
            Running ? Color.FromRgb(4, 129, 109) : Color.FromRgb(18, 81, 224), 70), 69, false);
        power.ToolTip = label;
        power.IsEnabled = !busy;
        grid.Children.Add(power);
        return grid;
    }
    private string DesktopStatus()
    {
        if (discordResult != null) return discordResult;
        if (worker?.Updates is { } updates)
        {
            if (updates.Manifests > 0 && !updates.IsRestored) return L("Geçici ayar geri alınıyor…", "Restoring the startup setting…");
            if (updates.Failures > 0) return L("Güncelleme isteği başarısız", "An update request failed");
            if (updates.Manifests > 0) return L("Güncelleme bilgisi alındı", "Update information received");
            return L("Güncelleme kontrolü bekleniyor…", "Waiting for the update check…");
        }
        return Running ? L("Etkin motor üzerinden başlat", "Launch with the active engine") : "Discord Only  ·  Cloudflare DNS";
    }

    private async void QuickDiscord()
    {
        if (busy || probing || checking) return;
        bool ready = false;
        if (!DiscordIsClosed()) return;
        Guard(() => ready = Launch.Discord != null);
        if (!ready)
        {
            Error(L("Discord Desktop bulunamadı.", "Discord Desktop was not found."));
            return;
        }
        bool started = !Running;
        if (started)
        {
            quickStartBase = config;
            config = config.ForDiscordSession();
            await StartEngine();
        }
        if (closing || !Running) return;
        discordResult = null;
        Guard(() => OpenClient(true));
        if (started && worker?.Updates == null) StopEngine();
        Draw();
    }

    private FrameworkElement Home()
    {
        string label = Running ? L("Devre dışı bırak", "Deactivate") : L("Etkinleştir", "Activate");
        var action = Btn(label, Toggle, true);
        action.MinWidth = 148; action.Height = 43; action.IsEnabled = !busy;
        var advice = Running ? L("Kapsamdaki siteler için Uygulamalar’dan bir pencere açın.", "Open a window from Applications for sites in scope.") :
            L("Yalnızca seçtiğiniz uygulamalar ve alan adları için çalışır.", "Works only for selected applications and domains.");
        var indicator = Running ? Good : Muted;
        var text = Col(Row(new Ellipse { Fill = indicator, Height = 8, Width = 8 }, With(Txt(L("YEREL MOTOR", "LOCAL ENGINE"), 12, indicator, true), 9)),
            With(Txt(busy ? L("Başlatılıyor…", "Starting…") : Running ? L("Motor açık", "Engine on") : L("Motor kapalı", "Engine off"), 33, Fg, true), 0, 8, 0, 6),
            With(Txt(advice, 14, Muted), 0, 0, 0, 23),
            Row(action, With(Btn(Running ? L("Uygulamalar", "Applications") : L("Mod seç", "Select mode"), () => Navigate(Running ? 3 : 1)), 10)));
        var heroBg = new RadialGradientBrush(((SolidColorBrush)C("#15356B", "#CEE4FF")).Color, ((SolidColorBrush)C("#171E2A", "#F9FBFF")).Color);
        heroBg.Center = heroBg.GradientOrigin = new Point(.80, .5); heroBg.RadiusX = .49; heroBg.RadiusY = 1.32;
        var hero = Box(Pair(With(text, 30, 20, 10, 20), With(Power(label), 0, 9, 38, 9)), 0, heroBg, 18);
        var mode = Btn(L("Çalışma modu", "Operating mode"), () => Navigate(1), bare: true);
        mode.Content = Row(Glyph(4, Blue, 16), With(Txt(Modes[(int)config.Mode] + " " + L("modu", "mode"), 14, Fg, true), 10), With(Glyph(14, Muted, 14), 12));
        var profile = Btn(L("DPI profili", "DPI profile"), () => Navigate(4), bare: true);
        profile.Content = Row(Txt(L("Başlangıç profili", "Initial profile"), 13, Muted), With(Txt(Strategies[config.Profile - 1], 14, Fg, true), 10), With(Glyph(14, Muted, 14), 10));
        mode.HorizontalAlignment = HorizontalAlignment.Left;
        var strip = Box(Pair(mode, profile), 4);
        var stats = new UniformGrid { Columns = 4, Rows = 1 };
        Border Metric(int icon, string name, out TextBlock value, string initial = "—")
        {
            value = Txt(initial, 22, Fg, true);
            return Box(Col(Row(Glyph(icon, Blue, 16), With(Txt(name, 13, Muted, true), 10)), With(value, 0, 9)), 18);
        }
        stats.Children.Add(With(Metric(9, L("Ping", "Ping"), out pingText, latency ?? "—"), 0, 0, 9));
        stats.Children.Add(With(Metric(10, "CPU", out cpuText), 4, 0, 8));
        stats.Children.Add(With(Metric(11, "RAM", out ramText), 5, 0, 7));
        stats.Children.Add(With(Metric(12, L("Oturum", "Session"), out timeText, Running ? session.Elapsed.ToString(@"hh\:mm\:ss") : "—"), 6));
        var test = Btn(checking ? L("Ölçülüyor…", "Testing…") : L("Test et", "Test"), Check);
        test.IsEnabled = !checking && !busy;
        if (Running && config.DiscordDoh) test.ToolTip = L("Discord HTTPS testi Cloudflare DNS kullanır. ICMP ping gönderilmez.", "Uses Cloudflare DNS for the Discord HTTPS check. Skips ICMP ping.");
        var openDiscord = Btn(L("Discord’u aç", "Open Discord"), QuickDiscord, true);
        openDiscord.IsEnabled = !(busy || checking || probing);
        openDiscord.ToolTip = Running ? L("Mevcut oturum ayarlarını kullanır.", "Uses the current session settings.") :
            L("Bu oturumda Discord Only ve Cloudflare DNS kullanılır. Cloudflare Discord sorgularını ve genel IP adresinizi görür. Başlangıçta geçici güncelleme ayarı uygulanır.",
            "Uses Discord Only and Cloudflare DNS for this session. Cloudflare sees Discord lookups and your public IP. Applies a temporary startup setting.");
        desktopResult = Txt(DesktopStatus(), 13, Muted);
        var rows = Box(Col(Pair(Row(Glyph(13, Blue, 20), With(Col(Txt("Discord", 15, Fg, true), desktopResult), 14)), Row(test, With(openDiscord, 10))),
            With(new Border { Height = 1, Background = BorderColor }, 0, 15, 0, 15),
            Pair(Row(Glyph(2, Blue, 20), With(Col(Txt("Gaming Shield", 15, Fg, true), Txt(config.Protect ? L("Oyun istisnaları açık", "Game exclusions enabled") : L("Oyun istisnaları kapalı", "Game exclusions disabled"), 13, Muted)), 14)),
            Btn(L("Yönet", "Manage"), () => Navigate(2)))), 18);
        return Col(hero, With(strip, 0, 12), With(stats, 0, 15), With(rows, 0, 15));
    }
    private async void Check()
    {
        checking = true; Draw();
        var active = worker;
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(lifetime.Token);
        timeout.CancelAfter(12000);
        try
        {
            bool doh = active != null && config.DiscordDoh;
            if (!doh) await System.Net.Dns.GetHostAddressesAsync("discord.com", timeout.Token);
            var ping = doh ? Task.FromResult<string?>(null) : PingDiscord(timeout.Token);
            var result = await Benchmark.CheckDiscord(active?.State, timeout.Token);
            var measured = await ping;
            if (active == worker)
            {
                discordResult = $"HTTP {result.Code}  ·  {result.Ms:F0} ms  ·  " + (active == null ? L("Doğrudan", "Direct") : doh ? "Cloudflare DNS" : L("Motor", "Engine"));
                latency = measured;
            }
        }
        catch (System.Net.Sockets.SocketException) { if (active == worker) { discordResult = L("DNS hatası  ·  Bağlantı ayarlarını kontrol edin", "DNS failed  ·  Check Connection settings"); latency = null; } }
        catch (Exception) { if (active == worker) { discordResult = L("HTTPS yanıtı alınamadı", "No HTTPS response"); latency = null; } }
        finally { checking = false; if (!closing) Draw(); }
    }
    private static async Task<string?> PingDiscord(CancellationToken ct)
    {
        try
        {
            using var ping = new Ping();
            var r = await ping.SendPingAsync("discord.com", TimeSpan.FromSeconds(2), cancellationToken: ct);
            return r.Status == IPStatus.Success ? r.RoundtripTime + " ms" : null;
        }
        catch (Exception) { return null; }
    }
}

