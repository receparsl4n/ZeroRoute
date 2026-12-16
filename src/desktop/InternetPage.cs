using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace ZeroRoute;

internal sealed partial class MainWindow
{
    private InternetReport? internet;
    private bool probing;
    private async void Probe()
    {
        if (Running || probing || busy || measuring) return;
        probing = true;
        Draw();
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(lifetime.Token);
        timeout.CancelAfter(45000);
        try { internet = await InternetProbe.Run(config, timeout.Token); }
        catch (Exception)
        {
            Error(L("DNS veya ICMP ölçümü tamamlanamadı. Önceki sonuçlar değişmedi.",
            "DNS or ICMP test could not finish. Previous results are unchanged."));
        }
        finally { probing = false; if (!closing) Draw(); }
    }

    private FrameworkElement InternetCard()
    {
        var button = Btn(probing ? L("Ölçülüyor…", "Testing…") : L("Ping testi", "Ping test"), Probe);
        button.IsEnabled = !(Running || busy || probing || measuring);
        var label = L("Sistem DNS ayarları kullanılır. discord.com için önce motor kapalıyken, sonra geçici motor açıkken 10’ar ICMP isteği gönderilir. ICMP tünelden geçmez. Yanıtsız istekler filtrelemeden kaynaklanabilir.",
            "Uses system DNS. Sends 10 ICMP requests to discord.com, then 10 with an idle temporary engine. ICMP stays outside the relay. Filtering may cause missing replies.");
        var stack = Col(Section(L("İnternet  ·  İsteğe bağlı", "Internet  ·  Optional"), label, button));
        if (internet is not { } data) return stack;
        var table = Col(Pair(Txt(data.Utc.ToLocalTime().ToString("g"), 13, Muted), Btn(L("JSON kaydet", "Save JSON"), () => Export(data), false, 18)));
        void Field(string name, string x, string y)
        {
            table.Children.Add(With(Add(new UniformGrid { Columns = 3 }, Txt(name, 14, Muted), Txt(x, 14, Fg, true), Txt(y, 14, Fg, true)), 0, 8));
        }
        var a = data.Direct;
        var b = data.WithIdleRelay;
        static string Ms(double? n) => n?.ToString("F1") ?? "—";
        Field("ICMP", L("Kapalı", "Off"), L("Motor açık", "Engine on"));
        Field(L("Yanıtsız (%)", "Unanswered (%)"), Ms(a.UnansweredPercent), Ms(b.UnansweredPercent));
        Field(L("Ortalama (ms)", "Mean (ms)"), Ms(a.MeanMs), Ms(b.MeanMs));
        Field("Min / Max (ms)", Ms(a.MinMs) + " / " + Ms(a.MaxMs), Ms(b.MinMs) + " / " + Ms(b.MaxMs));
        Field("P95 / P99 (ms)", Ms(a.P95Ms) + " / " + Ms(a.P99Ms), Ms(b.P95Ms) + " / " + Ms(b.P99Ms));
        Field("Jitter (ms)", Ms(a.JitterMs), Ms(b.JitterMs));
        Field("DNS (ms)", Ms(a.DnsMs), Ms(b.DnsMs));
        stack.Children.Add(Box(table));
        return stack;
    }
}
