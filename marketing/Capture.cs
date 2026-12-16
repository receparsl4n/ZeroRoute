// Built into the offline test harness, never into ZeroRoute.exe.
using System.Diagnostics;
using System.Text.Json;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using ZeroRoute;

internal static partial class Tests
{
    private static IEnumerable<Button> Controls(DependencyObject current)
    {
        if (current is Button button) yield return button;
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(current); ++i)
            foreach (var child in Controls(VisualTreeHelper.GetChild(current, i))) yield return child;
    }

    private static int Capture(string destination)
    {
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        Directory.CreateDirectory(destination);
        app.Startup += async (_, _) =>
        {
            try
            {
                foreach (string language in new[] { "tr", "en" })
                {
                    bool en = language == "en";
                    // Preview settings do not read user settings or open a system tray item.
                    // The dashboard's real button starts a live worker and waits for named-pipe acknowledgement.
                    var w = new MainWindow(new Settings { English = en, Mode = Mode.Discord });
                    var sequence = new List<object>();
                    var clock = new Stopwatch();
                    FrameworkElement Layout()
                    {
                        var element = (FrameworkElement)w.Content;
                        element.Measure(new Size(w.Width, w.Height));
                        element.Arrange(new Rect(0, 0, w.Width, w.Height));
                        element.UpdateLayout();
                        return element;
                    }
                    Button? Find(string name) => Controls(Layout()).LastOrDefault(b => AutomationProperties.GetName(b) == name);
                    void Save(string state)
                    {
                        var at = clock.Elapsed.TotalMilliseconds;
                        var root = Layout();
                        const int scale = 3;
                        var raster = new RenderTargetBitmap((int)w.Width * scale, (int)w.Height * scale,
                            96 * scale, 96 * scale, PixelFormats.Pbgra32);
                        raster.Render(root);
                        string file = $"{language}-{state}.png";
                        using var stream = File.Create(Path.Combine(destination, file));
                        var enc = new PngBitmapEncoder();
                        enc.Frames.Add(BitmapFrame.Create(raster));
                        enc.Save(stream);
                        if (clock.IsRunning) sequence.Add(new { file, atMs = at });
                    }
                    w.Draw(1); Save("mode");
                    w.Draw(2); Save("shield");
                    w.Draw(4); Save("profiles");
                    w.Draw(0); Save("off");
                    var start = Find(en ? "Activate" : "Etkinleştir") ?? throw new InvalidDataException();
                    clock.Restart();
                    start.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Save("start");
                    Button? stop;
                    while ((stop = Find(en ? "Deactivate" : "Devre dışı bırak")) == null && clock.ElapsedMilliseconds < 9000)
                        await Task.Delay(16);
                    if (stop == null) throw new InvalidOperationException("No active dashboard");
                    Save("on");
                    await Task.Delay(1100);
                    stop.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    if (Find(en ? "Activate" : "Etkinleştir") == null) throw new InvalidDataException();
                    sequence.Add(new { file = language + "-off.png", atMs = clock.Elapsed.TotalMilliseconds });
                    File.WriteAllText(Path.Combine(destination, $"{language}-capture.json"),
                        JsonSerializer.Serialize(sequence, new JsonSerializerOptions { WriteIndented = true }));
                    Console.WriteLine($"{language}: real WPF views and activation recorded, engine stopped");
                }
                app.Shutdown(0);
            }
            catch (Exception e) { Console.Error.WriteLine(e); app.Shutdown(1); }
        };
        return app.Run();
    }
}
