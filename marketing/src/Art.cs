using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Globalization;
using System.Text.Json;
using Path = System.IO.Path;

namespace Launch;

internal sealed partial class Film
{
    readonly Gpu g;
    readonly string lang;
    readonly double W, H, X, Y, activated;
    readonly bool portrait;
    readonly Dictionary<string, Tex> cache = new();
    readonly GlyphTypeface[] faces;
    const uint White = 0xf4f8ff, Blue = 0x51acff, Steel = 0xadc0da, Cobalt = 0x2474ff;
    public Film(Gpu gpu, string language)
    {
        g = gpu; lang = language; W = g.W; H = g.H; X = W * .5; Y = H * .5; portrait = H > W;
        faces = new[] { "Medium", "SemiBold", "Bold" }.Select(weight => new GlyphTypeface(
            new Uri(Path.GetFullPath($"assets/fonts/InterDisplay-{weight}.ttf")))).ToArray();
        using var info = JsonDocument.Parse(File.ReadAllText($"assets/app/{lang}-capture.json"));
        activated = info.RootElement[1].GetProperty("atMs").GetDouble() / 1000;
    }
    static double Sat(double v) => Clamp(v, 0, 1);
    static double Mix(double a, double b, double p) => a + (b - a) * p;
    static double Smooth(double t) { t = Sat(t); return t * t * (3 - 2 * t); }
    static double E(double t) => 1 - Pow(1 - Sat(t), 4);
    static double B(double t) { t = Sat(t); return t * t * t * (10 + t * (-15 + t * 6)); }
    static double Show(double t, double start, double end, double span = .32) => Smooth((t - start) / span) * Smooth((end - t) / span);
    string L(string tr, string en) => lang == "tr" ? tr : en;

    Tex Bitmap(BitmapSource bmp, double width, double height)
    {
        if (bmp.Format != PixelFormats.Pbgra32) bmp = new FormatConvertedBitmap(bmp, PixelFormats.Pbgra32, null, 0);
        byte[] pixels = new byte[bmp.PixelWidth * bmp.PixelHeight * 4];
        bmp.CopyPixels(pixels, bmp.PixelWidth * 4, 0);
        return new(g.Upload(bmp.PixelWidth, bmp.PixelHeight, pixels), width, height);
    }
    Tex App(string frame)
    {
        string key = lang + "-" + frame;
        if (cache.TryGetValue(key, out var old)) return old;
        using var file = File.OpenRead($"assets/app/{key}.png");
        var image = BitmapFrame.Create(file, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        return cache[key] = Bitmap(image, 1120, 764);
    }
    Tex Vector(Geometry outline, Brush? fill, Pen? stroke, double density = 2.9)
    {
        Rect b = outline.GetRenderBounds(stroke);
        b.Inflate(2, 2);
        double scale = Min(density, 5800 / b.Width);
        var drawing = new DrawingVisual();
        using (var dc = drawing.RenderOpen())
        {
            dc.PushTransform(new MatrixTransform(scale, 0, 0, scale, -b.X * scale, -b.Y * scale));
            dc.DrawGeometry(fill, stroke, outline);
        }
        var bmp = new RenderTargetBitmap((int)Ceiling(b.Width * scale), (int)Ceiling(b.Height * scale), 96, 96, PixelFormats.Pbgra32);
        bmp.Render(drawing);
        return Bitmap(bmp, bmp.PixelWidth / scale, bmp.PixelHeight / scale);
    }
    Tex Words(string label, int weight = 1, double tracking = -2.4)
    {
        string id = $"text-{weight}-{tracking}-{label}";
        if (cache.TryGetValue(id, out var old)) return old;
        var face = faces[weight];
        var group = new GeometryGroup { FillRule = FillRule.Nonzero };
        double x = 0;
        char last = ' ';
        foreach (char ch in label)
        {
            ushort code = face.CharacterToGlyphMap[ch];
            if (tracking < 1) x -= (last, ch) switch
            {
                ('T', 'e' or 'a' or 'o' or 'u' or 'r') => 6,
                ('Y', 'o' or 'a') => 6,
                ('V', 'P') => 0,
                ('R', 'o') => 1.2,
                ('r', '.') => 4,
                ('A', 'V') => 5,
                _ => 0
            };
            if (ch != ' ')
            {
                var path = face.GetGlyphOutline(code, 100, 100).Clone();
                path.Transform = new TranslateTransform(x, 0);
                group.Children.Add(path);
            }
            x += 100 * face.AdvanceWidths[code] + tracking;
            last = ch;
        }
        return cache[id] = Vector(group, Brushes.White, null, 3.5);
    }
    Tex Icon(string name)
    {
        if (cache.TryGetValue(name, out var old)) return old;
        string shape = name switch
        {
            "shield" => "M50 5 C61 13 77 18 87 19 L87 46 Q86 77 50 95 Q14 77 13 46 L13 19 Q34 16 50 5 Z M33 49 L45 61 68 37",
            "message" => "M24 13 H76 Q91 13 91 28 V61 Q91 76 76 76 H46 L23 91 V76 Q9 76 9 62 V28 Q9 13 24 13 Z M31 38 H69 M31 53 H55",
            "wave" => "M5 52 H25 L39 16 59 85 71 52 H95",
            "game" => "M27 24 Q50 29 73 24 C90 23 93 46 96 68 Q96 92 74 72 L65 63 H35 L26 72 Q4 92 4 68 C7 46 10 23 27 24 Z M21 45 H39 M30 36 V54 M66 50 H67 M77 39 H78",
            "lock" => "M27 40 V29 A23 23 0 0 1 73 29 V40 M23 40 H77 Q85 40 85 48 V82 Q85 90 77 90 H23 Q15 90 15 82 V48 Q15 40 23 40 M50 60 V70",
            "code" => "M30 24 L6 50 30 76 M70 24 L94 50 70 76 M60 12 L40 88",
            "layers" => "M5 30 L50 6 95 30 50 54 Z M5 50 L50 74 95 50 M5 70 L50 94 95 70",
            "cursor" => "M6 4 L21 85 38 64 56 93 69 85 51 56 79 52 Z",
            _ => throw new InvalidDataException()
        };
        var pen = new Pen(name == "cursor" ? Brushes.Black : Brushes.White, name == "cursor" ? 3 : 5.7)
        { LineJoin = PenLineJoin.Round, StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
        return cache[name] = Vector(Geometry.Parse(shape), name == "cursor" ? Brushes.White : null, pen, 6);
    }
    void Ink(uint rgb) => g.Uniform("tint", ((rgb >> 16) & 255) / 255.0, ((rgb >> 8) & 255) / 255.0, (rgb & 255) / 255.0);
    void Box(double x, double y, double w, double h, uint rgb, double a = 1, double r = 0, double border = 0, double roll = 0)
    {
        Ink(rgb); g.Uniform("options", r, border); g.Quad(3, x, y, w, h, a, roll: roll);
    }
    void Draw(Tex tex, double x, double y, double w, double alpha = 1, uint color = 0xffffff, double yaw = 0, double roll = 0, double pitch = 0)
    {
        Ink(color); g.Uniform("options", 0); g.Uniform("region", 0, 0, 1, 1);
        g.Quad(2, x, y, w, w * tex.H / tex.W, alpha, tex.Id, yaw, roll, pitch);
    }
    // Anchor 0 is left, 0.5 is centered. Sizes are em pixels in the reference composition.
    double Text(string line, double x, double y, double size, uint color = White, double alpha = 1,
        double anchor = .5, int weight = 1, double spacing = -2.4, double max = 9999, double rise = 1)
    {
        if (alpha <= 0 || rise <= 0) return 0;
        var glyph = Words(line, weight, spacing);
        double width = Min(max, glyph.W * size * .01), height = width * glyph.H / glyph.W;
        if (rise < 1) g.Clip(0, y - height * .52, W, height * 1.06);
        Draw(glyph, x + width * (.5 - anchor), y + (1 - E(rise)) * height * 1.12, width, alpha, color);
        if (rise < 1) Gpu.Unclip();
        return width;
    }
    void Label(string text, double x, double y, double alpha = 1, double anchor = .5, uint color = Steel, double size = 22)
        => Text(text, x, y, size, color, alpha, anchor, 1, 12);
    void Bg(double time, double light = 1, double blue = 1, double x = .24, double y = -.12)
    {
        g.Begin(time); g.Uniform("options", light, blue, x, y); g.Quad(0, X, Y, W, H);
    }
    void Dial(double x, double y, double size, double alpha = 1)
    {
        Ink(Blue); g.Quad(4, x, y, size, size, alpha);
    }
    void Panel(string frame, double x, double y, double width, double a, double yaw, double roll, double pitch = 0,
        double left = 0, double top = 0, double cw = 1120, double ch = 764, double glint = -1)
    {
        if (a <= 0) return;
        Tex tex = App(frame);
        double h = width * ch / cw, r = Min(34, width * .023);
        g.Quad(6, x, y + 32, width + 220, h + 220, a, 0, yaw, roll, pitch, -20);
        g.Uniform("options", r, 1.45, .09, glint);
        g.Uniform("region", left / 1120, top / 764, cw / 1120, ch / 764);
        Ink(0xffffff);
        g.Quad(2, x, y, width, h, a, tex.Id, yaw, roll, pitch);
    }
    void Mark(double x, double y, double size, double a = 1, double join = 1, double yaw = 0, double roll = 0, double glint = -2)
    {
        if (a <= 0 || size <= 0) return;
        for (int i = 0; i < 2; i++)
        {
            double d = i == 0 ? -1 : 1, dx = d * (1 - join) * size * .67, dy = d * (1 - join) * size * .44;
            double angle = yaw + d * (1 - join) * .95;
            int layers = Abs(angle) > .01 ? 10 : 0;
            for (int z = layers; z >= 0; z--)
            {
                g.Uniform("options", i, z == 0 ? 1 : .56 - .029 * z, i == 0 ? glint * 88 : 88 - glint * 88);
                g.Quad(1, x + dx, y + dy, size, size, z == 0 ? a : Pow(a, 9), 0, angle, roll, 0, -size * z * .0046);
            }
        }
    }
    void Sweep(double t, double duration = .68)
    {
        if (Abs(t) > duration * .5) return;
        g.Uniform("options", Smooth(t / duration + .5)); g.Quad(5, X, Y, W, H);
    }
}

