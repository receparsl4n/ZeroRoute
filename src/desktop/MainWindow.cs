using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shell;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

namespace ZeroRoute;

internal sealed partial class MainWindow : Window
{
    private Settings config;
    private Settings? quickStartBase;
    private TextBlock? desktopResult;
    private readonly Forms.NotifyIcon? tray;
    private readonly DispatcherTimer timer = new();
    private readonly CancellationTokenSource lifetime = new();
    private readonly Stopwatch session = new();
    private TimeSpan cpu;
    private long cpuTimestamp;
    private Worker? worker;
    private bool closing, busy, polling, checking, measuring;
    private int page;
    private TextBlock? ramText, cpuText, timeText, pingText, relayText;
    private string? latency, discordResult;
    private Report? report;
    public bool Silent => config.Silent;
    private bool Running => worker?.State != null;
    private readonly ScrollViewer body = new() { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };

    internal MainWindow(Settings? preview = null)
    {
        bool bad = false;
        config = preview ?? Settings.Load(out bad);
        Title = "ZeroRoute";
        Width = 1120; Height = 764; MinWidth = 940; MinHeight = 660;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        WindowStyle = WindowStyle.None;
        WindowChrome.SetWindowChrome(this, new WindowChrome { CaptionHeight = 0, ResizeBorderThickness = new(6), GlassFrameThickness = new(0), CornerRadius = new(0) });
        FontFamily = new FontFamily("Segoe UI");
        Icon = BitmapDecoder.Create(new Uri("pack://application:,,,/ZeroRoute;component/ZeroRoute.ico"), BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames.MaxBy(f => f.PixelWidth);
        UseLayoutRounding = true;
        TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
        if (preview == null)
        {
            tray = new Forms.NotifyIcon { Icon = System.Drawing.Icon.ExtractAssociatedIcon(Environment.ProcessPath!), Text = "ZeroRoute", Visible = true };
            tray.DoubleClick += (_, _) => Restore();
            timer.Tick += async (_, _) => await RefreshStats();
            timer.Start();
            if (bad) Loaded += (_, _) => Error(L("Ayar dosyası okunamadı. Varsayılanlar yüklendi.", "Invalid settings. Defaults loaded."));
            Loaded += (_, _) => CheckOnStartup();
        }
        Closed += (_, _) =>
        {
            closing = true; timer.Stop(); lifetime.Cancel(); worker?.Dispose();
            if (tray != null) { tray.Visible = false; tray.ContextMenuStrip?.Dispose(); tray.Dispose(); }
            Application.Current?.Shutdown();
        };
        Draw();
    }

    public void Restore()
    {
        Show();
        if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
        Activate();
    }

    private void Navigate(int value) { page = value; body.ScrollToTop(); Draw(); }
    private void Save(Settings value, bool affectsRelay = true)
    {
        if (busy) return;
        if (!value.Valid()) { Error(L("Geçersiz değer veya liste sınırı aşıldı.", "Invalid value or list limit exceeded.")); return; }
        var saved = quickStartBase?.SaveSessionChanges(config, value) ?? value;
        saved.Save();
        if (quickStartBase != null) quickStartBase = saved;
        config = value;
        if (Running && affectsRelay) Restart(); else Draw();
    }
    private async void Restart()
    {
        StopEngine(false);
        await StartEngine();
    }
    private async void Toggle()
    {
        if (probing) { Error(L("Ping testi bitene kadar bekleyin.", "Wait until the ping test finishes.")); return; }
        if (busy) return;
        if (worker != null) { StopEngine(); Draw(); } else await StartEngine();
    }
    private void StopEngine(bool endSession = true)
    {
        if (endSession && quickStartBase is { } oldSettings)
        {
            config = oldSettings;
            quickStartBase = null;
        }
        var old = worker;
        worker = null;
        old?.Dispose();
        session.Reset(); cpuTimestamp = 0;
        latency = discordResult = null;
    }
    private async Task StartEngine()
    {
        busy = true;
        Draw();
        try
        {
            worker = new Worker();
            await worker.StartAsync(config);
            session.Restart();
            discordResult = latency = null;
        }
        catch (Exception)
        {
            StopEngine();
            Error(L("Motor başlatılamadı. Uygulamanın tüm dosyalarının aynı klasörde olduğunu kontrol edin.", "Engine failed to start. Check that all application files are together."));
        }
        finally { busy = false; if (!closing) Draw(); }
    }

    private async Task RefreshStats()
    {
        var current = worker;
        if (!Running || polling || busy || current == null) return;
        polling = true;
        try
        {
            await current.Poll();
            if (worker != current || closing) return;
            var proc = current.Process;
            proc.Refresh();
            var cpuNow = proc.TotalProcessorTime;
            var now = Stopwatch.GetTimestamp();
            if (cpuText != null && cpuTimestamp != 0)
                cpuText.Text = $"{(cpuNow - cpu).TotalMilliseconds * 100 / Stopwatch.GetElapsedTime(cpuTimestamp, now).TotalMilliseconds / Environment.ProcessorCount:F1} %";
            cpu = cpuNow; cpuTimestamp = now;
            if (ramText != null) ramText.Text = $"{proc.WorkingSet64 / 1048576.0:F1} MiB";
            if (timeText != null) timeText.Text = session.Elapsed.ToString(@"hh\:mm\:ss");
            if (relayText != null) relayText.Text = Counters(current.State!);
            if (desktopResult != null) desktopResult.Text = DesktopStatus();
        }
        catch (Exception)
        {
            if (worker == current && !closing)
            {
                StopEngine(); Draw();
                Error(L("Motorla iletişim kesildi. Oturum durduruldu.", "Engine communication lost. Session stopped."));
            }
        }
        finally { polling = false; }
    }

    private string Counters(Status s) => L($"Açık bağlantı  {s.Open}     •     Bölünen kayıt  {s.Changed}     •     Hata  {s.Errors}",
        $"Open connections  {s.Open}     •     Split records  {s.Changed}     •     Errors  {s.Errors}") +
        (s.DnsFailures > 0 ? "     •     " + L("DNS hataları", "DNS failures") + "  " + s.DnsFailures : "") +
        (s.Last > 0 ? "     •     " + L("Son profil", "Last profile") + "  " + Strategies[s.Last - 1] : "");

    internal void Draw(int? target = null)
    {
        if (target.HasValue) page = target.Value;
        timer.Interval = TimeSpan.FromSeconds(config.Mode == Mode.Gaming ? 4 : 1);
        if (tray != null)
        {
            var pop = new Forms.ContextMenuStrip();
            pop.Items.Add(L("Göster", "Show"), null, (_, _) => Restore());
            pop.Items.Add(Running ? L("Durdur", "Stop") : L("Başlat", "Start"), null, (_, _) => Toggle());
            pop.Items.Add(L("Çıkış", "Quit"), null, (_, _) => Close());
            var previous = tray.ContextMenuStrip;
            tray.ContextMenuStrip = pop; previous?.Dispose();
        }
        Background = Bg;
        var nav = new DockPanel { Width = 222, Background = Menu };
        var logo = new Image { Source = Icon, Width = 41, Height = 41 };
        RenderOptions.SetBitmapScalingMode(logo, BitmapScalingMode.HighQuality);
        var wordmark = With(Row(logo, With(Txt("ZeroRoute", 23, Fg, true), 10)), 22, 25, 0, 36);
        DockPanel.SetDock(wordmark, Dock.Top);
        nav.Children.Add(wordmark);
        var links = Col();
        var bottom = Col();
        for (int i = 0; i < 8; i++)
        {
            int index = i;
            var color = page == i ? Blue : Muted;
            var b = Btn(Labels[i], () => Navigate(index), bare: true);
            b.HorizontalContentAlignment = HorizontalAlignment.Left;
            b.Content = Row(Glyph(i, color, 17), With(Txt(Labels[i], 14, color, true), 14));
            b.Height = 46;
            b.Background = page == i ? Active : Brushes.Transparent;
            (i < 6 ? links : bottom).Children.Add(With(b, 14, 0, 14, 5));
        }
        bottom.Children.Add(With(new Border { Height = 1, Background = BorderColor }, 24, 13, 24, 17));
        var version = Releases.Version.Split('-', 2);
        bottom.Children.Add(With(Pair(Txt("v" + version[0], 12, Muted, true), Pill(version.Length == 2 ? version[1].ToUpperInvariant() : "STABLE")), 29, 0, 24, 22));
        DockPanel.SetDock(bottom, Dock.Bottom);
        nav.Children.Add(bottom); nav.Children.Add(links);
        DockPanel.SetDock(nav, Dock.Left);
        var controls = Row(Small(15, L("Küçült", "Minimize"), () => WindowState = WindowState.Minimized),
            Small(16, L("Boyut değiştir", "Resize"), Maximize), Small(17, L("Kapat", "Close"), Close));
        var drag = new Border { Background = Brushes.Transparent, Height = 42, Child = With(Pair(new Border(), controls), 0, 0, 7) };
        drag.MouseLeftButtonDown += (_, e) => { if (e.ClickCount == 2) Maximize(); else if (e.LeftButton == MouseButtonState.Pressed) DragMove(); };
        DockPanel.SetDock(drag, Dock.Top);
        ramText = cpuText = timeText = pingText = relayText = desktopResult = null;
        var head = Pair(Txt(Labels[page], 28, Fg, true), Row(With(Glyph(2, Muted, 15), 0, 0, 8), Txt(config.DiscordDoh && Running ? "Discord DNS  ·  Cloudflare" : L("Sistem DNS", "System DNS"), 13, Muted, true)));
        var contents = page switch
        {
            0 => Home(),
            1 => Connection(),
            2 => Gaming(),
            3 => Apps(),
            4 => Profiles(),
            5 => Bench(),
            6 => Preferences(),
            _ => About()
        };
        body.Content = With(Col(With(head, 0, 2, 0, 22), contents), 34, 0, 34, 28);
        if (body.Parent is Panel old) old.Children.Remove(body);
        Content = Add(new DockPanel { Background = Bg }, nav, new Border { Width = 1, Background = BorderColor }, Add(new DockPanel(), drag, body));
    }

    private void Maximize() => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
}


