using Microsoft.Win32;
using System.Windows;
using System.Windows.Controls;

namespace ZeroRoute;

internal sealed partial class MainWindow
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private static bool Startup()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey);
        return key?.GetValue("ZeroRoute") is string value && value == "\"" + Environment.ProcessPath + "\"";
    }
    private void FlipStartup()
    {
        bool on = Startup();
        using var key = Registry.CurrentUser.CreateSubKey(RunKey);
        if (on) key.DeleteValue("ZeroRoute", false);
        else key.SetValue("ZeroRoute", "\"" + Environment.ProcessPath + "\"");
        Draw();
    }
    private FrameworkElement Preferences()
    {
        var elements = Col(
            Section(L("Dil", "Language"), "Türkçe  /  English", Btn(config.English ? "Türkçe" : "English", () => Save(config with { English = !config.English }, false))),
            Section(L("Tema", "Theme"), config.Light ? L("Açık", "Light") : L("Koyu", "Dark"), Btn(config.Light ? L("Koyu tema", "Dark theme") : L("Açık tema", "Light theme"), () => Save(config with { Light = !config.Light }, false))),
            Section(L("Windows ile başlat", "Launch at sign-in"), L("Yalnızca mevcut kullanıcı için.", "Only for this user."), Switch(Startup(), FlipStartup)),
            Section(L("Sessiz başlat", "Start quietly"), L("Pencereyi açmadan tepside başlatır. Motor kapalı kalır.", "Starts in the tray. Engine stays off."), Switch(config.Silent, () => Save(config with { Silent = !config.Silent }, false))),
            Section(L("Sistem tepsisi", "System tray"), L("Çift tıklayarak geri dönün. Kapat düğmesi motoru durdurur.", "Double-click to restore. Closing the window stops the engine."), Btn(L("Gizle", "Hide"), Hide)));
        if (!Releases.Configured)
            elements.Children.Add(Section(L("Güncellemeler", "Updates"), L("Yayın deposu ve imza anahtarı tanımlanmadı. Otomatik kontrol kapalı.", "No release repository or signing key configured. Automatic checks are off.")));
        else
        {
            elements.Children.Add(Section(L("Başlangıçta kontrol et", "Check on startup"), "GitHub Releases", Switch(config.Updates, () => Save(config with { Updates = !config.Updates }, false))));
            elements.Children.Add(Section(L("Kanal", "Channel"), config.Beta ? "Beta" : "Stable", Row(Btn(config.Beta ? "Stable" : "Beta", () => Save(config with { Beta = !config.Beta }, false)), With(Btn(L("Kontrol et", "Check now"), () => Update(true)), 10))));
        }
        return elements;
    }
    private void CheckOnStartup() { if (config.Updates && Releases.Configured) Update(false); }
    private async void Update(bool manual)
    {
        try
        {
            var release = await Releases.Find(config.Beta, lifetime.Token);
            if (release == null)
            {
                if (manual) MessageBox.Show(this, L("Yeni sürüm bulunamadı.", "No new release found."), "ZeroRoute");
                return;
            }
            if (MessageBox.Show(this, release.Tag + "\n\n" + release.Notes + "\n\n" + L("Kurulum dosyası doğrulanıp kaydedilsin mi?", "Verify and save the installer?"), "ZeroRoute", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
            var file = new SaveFileDialog { FileName = release.FileName, Filter = "Installer|*.exe" };
            if (file.ShowDialog(this) != true) return;
            await Releases.Stage(release, file.FileName, lifetime.Token);
            MessageBox.Show(this, L("Yayın imzası ve özet doğrulandı. Kurulum dosyası kaydedildi.", "Release signature and hash verified. Installer saved."), "ZeroRoute");
        }
        catch (Exception) { if (!closing && manual) Error(L("Güncelleme alınamadı veya doğrulanamadı. Yeni bir dosya adı seçin ve bağlantınızı kontrol edin.", "Update unavailable or verification failed. Check connectivity and choose an unused file name.")); }
    }
    private FrameworkElement About() => Col(Box(Col(Txt("ZeroRoute", 30, Fg, true), With(Txt("No VPN. No Detours. Just Connection.", 18, Blue, true), 0, 4, 0, 16),
        Txt("v" + Releases.Version + "   ·   Windows x64   ·   MIT", 14, Muted))),
        With(Section(L("Gizlilik", "Privacy"), L("Telemetri yok. HTTPS içeriği çözülmez. Yapılandırma bu cihazda saklanır. Ağ testleri yalnızca talep edildiğinde başlar.",
            "No telemetry. HTTPS content stays encrypted. Settings remain on this device. Network probes are user-initiated.")), 0, 12),
        Section(L("Deneysel sürüm", "Experimental build"), L("DNS çözümlemesi tek başına erişimi garanti etmez. Discord, oyunlar ve servis sağlayıcıları için uyumluluk garantisi yoktur.",
            "Successful DNS resolution alone cannot guarantee access. Discord, game and ISP compatibility is unverified.")),
        Section(L("Katkıda bulunanlar", "Contributors"), "© 2026 ZeroRoute contributors   ·   Rust, .NET, WPF, Inno Setup"));
}
