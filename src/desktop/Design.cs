using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Markup;
using Path = System.Windows.Shapes.Path;

namespace ZeroRoute;

internal sealed partial class MainWindow
{
    private string L(string tr, string en) => config.English ? en : tr;
    private string[] Labels => [L("Ana Sayfa","Home"), L("Bağlantı","Connection"), "Gaming Shield", L("Uygulamalar","Applications"),
        L("DPI Profilleri","DPI Profiles"), "Benchmark", L("Ayarlar","Settings"), L("Hakkında","About")];
    private static readonly string[] Modes = ["Smart", "Gaming", "Performance", "Compatibility", "Custom", "Discord Only"];
    private string[] Strategies => [L("Dengeli", "Balanced"), L("Erken bölme", "Early split"), L("Başlık sonrası", "After header")];
    private static readonly string[] Paths = [
        "M3 10 L12 3 21 10 V21 H15 V14 H9 V21 H3Z",
        "M2 8 Q12 -1 22 8 M5 12 Q12 5 19 12 M8 16 Q12 12 16 16 M11 20 H13",
        "M12 2 L21 6 V12 Q20 19 12 22 Q4 19 3 12 V6Z M8 12 L11 15 16 9",
        "M3 3 H10 V10 H3Z M14 3 H21 V10 H14Z M3 14 H10 V21 H3Z M14 14 H21 V21 H14Z",
        "M3 6 H7 M11 6 H21 M3 18 H13 M17 18 H21 M7 3 H11 V9 H7Z M13 15 H17 V21 H13Z",
        "M4 20 V13 M12 20 V4 M20 20 V9",
        "M9 5 L10 2 H14 L15 5 18 6 21 6 22 10 20 12 22 15 20 19 16 18 14 22 H10 L8 18 4 19 2 15 4 12 2 10 3 6 6 6Z M16 12 A4 4 0 1 0 8 12 A4 4 0 1 0 16 12",
        "M22 12 A10 10 0 1 1 2 12 A10 10 0 1 1 22 12 M12 11 V17 M12 7 V7.3",
        "M12 2 V12 M6 5 A9 9 0 1 0 18 5",
        "M2 12 H6 L10 4 14 20 18 12 H22",
        "M5 5 H19 V19 H5Z M9 9 H15 V15 H9Z M9 2 V5 M15 2 V5 M9 19 V22 M15 19 V22 M2 9 H5 M2 15 H5 M19 9 H22 M19 15 H22",
        "M2 6 H22 V17 H15 V15 H10 V17 H2Z M6 10 V13 M10 10 V13 M14 10 V13 M18 10 V13 M4 19 H8 M17 19 H20",
        "M22 12 A10 10 0 1 1 2 12 A10 10 0 1 1 22 12 M12 6 V12 L16 14",
        "M3 5 H21 V17 H10 L5 21 V17 H3Z M8 11 H8.2 M12 11 H12.2 M16 11 H16.2",
        "M6 12 H18 M13 7 L18 12 13 17",
        "M5 12 H19", "M5 5 H19 V19 H5Z","M5 5 L19 19 M5 19 L19 5",
        "M12 3 V15 M7 10 L12 15 17 10 M4 16 V21 H20 V16"
    ];

    private static SolidColorBrush Ink(string hex)
    {
        var b = (SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;
        b.Freeze();
        return b;
    }
    private Brush C(string dark, string light) => Ink(config.Light ? light : dark);
    private Brush Bg => C("#0E1117", "#F4F6FA");
    private Brush Surface => C("#171B23", "#FFFFFF");
    private Brush Menu => C("#12161D", "#FFFFFF");
    private Brush BorderColor => C("#292F3A", "#DDE3EC");
    private Brush Fg => C("#F4F7FC", "#111D31");
    private Brush Muted => C("#A0ACBE", "#53647B");
    private Brush Blue => C("#65ABFF", "#155AC9");
    private Brush Good => C("#5AD7AD", "#08775C");
    private Brush Active => C("#192E4B", "#E7F0FF");
    private Brush Secondary => C("#242B37", "#E9EEF6");
    private static readonly Brush Primary = Ink("#1465E9");

    private static T With<T>(T value, double left = 0, double top = 0, double right = 0, double bottom = 0) where T : FrameworkElement
    {
        value.Margin = new(left, top, right, bottom);
        return value;
    }
    private static T Add<T>(T panel, params UIElement[] elements) where T : Panel
    {
        foreach (var e in elements) panel.Children.Add(e);
        return panel;
    }
    private static StackPanel Col(params UIElement[] items) => Add(new StackPanel(), items);
    private static StackPanel Row(params UIElement[] items) => Add(new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center }, items);
    private static DockPanel Pair(FrameworkElement left, FrameworkElement right)
    {
        DockPanel.SetDock(right, Dock.Right);
        right.VerticalAlignment = VerticalAlignment.Center;
        left.VerticalAlignment = VerticalAlignment.Center;
        return Add(new DockPanel(), right, left);
    }
    private TextBlock Txt(string text, double size = 14, Brush? color = null, bool bold = false) => new()
    {
        Text = text,
        FontSize = size,
        Foreground = color ?? Fg,
        FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal,
        TextWrapping = TextWrapping.Wrap,
        VerticalAlignment = VerticalAlignment.Center,
        LineHeight = size * 1.4
    };
    private Path Glyph(int index, Brush? color = null, double size = 18) => new()
    {
        Data = Geometry.Parse(Paths[index]),
        Stroke = color ?? Muted,
        StrokeThickness = Math.Max(1.5, size / 12),
        Stretch = Stretch.Uniform,
        Width = size,
        Height = size,
        StrokeStartLineCap = PenLineCap.Round,
        StrokeEndLineCap = PenLineCap.Round,
        StrokeLineJoin = PenLineJoin.Round,
        VerticalAlignment = VerticalAlignment.Center
    };
    private Border Box(UIElement child, int pad = 21, Brush? bg = null, int radius = 14, bool line = true) => new()
    {
        CornerRadius = new(radius),
        Background = bg ?? Surface,
        BorderBrush = BorderColor,
        BorderThickness = new(line ? 1 : 0),
        Child = child,
        Padding = new(pad)
    };
    private static readonly ControlTemplate ButtonTemplate = (ControlTemplate)XamlReader.Parse("""
        <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                         xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="Button">
          <Border x:Name="base" Background="{TemplateBinding Background}" CornerRadius="8"
                  Padding="{TemplateBinding Padding}" BorderThickness="1" BorderBrush="Transparent">
            <Grid>
              <Border x:Name="over" Margin="-5" CornerRadius="6"/>
              <ContentPresenter HorizontalAlignment="{TemplateBinding HorizontalContentAlignment}" VerticalAlignment="Center"/>
            </Grid>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property="IsMouseOver" Value="True"><Setter TargetName="over" Property="Background" Value="#197CAAFE"/></Trigger>
            <Trigger Property="IsKeyboardFocused" Value="True"><Setter TargetName="base" Property="BorderBrush" Value="#64A8FF"/></Trigger>
            <Trigger Property="IsPressed" Value="True"><Setter TargetName="base" Property="Opacity" Value="0.7"/></Trigger>
            <Trigger Property="IsEnabled" Value="False"><Setter TargetName="base" Property="Opacity" Value="0.48"/></Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
        """);
    private Button Btn(string name, Action action, bool primary = false, int icon = -1, bool bare = false)
    {
        var color = primary ? Brushes.White : Fg;
        var b = new Button
        {
            Template = ButtonTemplate,
            Cursor = Cursors.Hand,
            Background = primary ? Primary : bare ? Brushes.Transparent : Secondary,
            Padding = new(15, 9, 15, 9),
            HorizontalContentAlignment = HorizontalAlignment.Center,
            MinHeight = 37
        };
        var label = Txt(name, 14, color, true);
        b.Content = icon < 0 ? label : Row(With(Glyph(icon, color, 16), 0, 0, 9), label);
        AutomationProperties.SetName(b, name);
        b.Click += (_, _) => Guard(action);
        return b;
    }
    private void Guard(Action action)
    {
        try { action(); }
        catch (Exception e) when (e is IOException or InvalidOperationException or UnauthorizedAccessException or System.ComponentModel.Win32Exception or System.Security.SecurityException or ArgumentException or System.Net.Sockets.SocketException)
        { Error(L("İşlem tamamlanamadı. Dosya ve erişim izinlerini kontrol edin.", "Action failed. Check file and access permissions.")); }
    }
    private Button Small(int icon, string label, Action action)
    {
        var b = Btn(label, action, bare: true);
        b.Content = Glyph(icon, Muted, 14);
        b.ToolTip = label;
        b.Width = 40; b.Padding = new(6);
        return b;
    }
    private Border Pill(string name, Brush? color = null) => new()
    {
        CornerRadius = new(7),
        Padding = new(11, 5, 11, 5),
        Background = Active,
        Child = Txt(name, 12, color ?? Blue, true),
        HorizontalAlignment = HorizontalAlignment.Left,
        VerticalAlignment = VerticalAlignment.Center
    };
    private TextBox Input(string text, string label)
    {
        var box = new TextBox
        {
            Text = text,
            Background = Bg,
            Foreground = Fg,
            BorderBrush = BorderColor,
            BorderThickness = new(1),
            FontSize = 14,
            Padding = new(10, 9, 10, 9),
            CaretBrush = Blue,
            MaxLength = 253,
            VerticalContentAlignment = VerticalAlignment.Center
        };
        AutomationProperties.SetName(box, label);
        return box;
    }
    private FrameworkElement Section(string title, string description, FrameworkElement? control = null)
    {
        var label = Col(Txt(title, 16, Fg, true), With(Txt(description, 13, Muted), 0, 5));
        return With(Box(control == null ? label : Pair(label, With(control, 22))), 0, 0, 0, 12);
    }
    private Button Switch(bool on, Action click) => Btn(on ? L("Açık", "On") : L("Kapalı", "Off"), click, on);
    private void Error(string msg)
    {
        if (!closing) MessageBox.Show(this, msg, "ZeroRoute", MessageBoxButton.OK, MessageBoxImage.Warning);
    }
}

