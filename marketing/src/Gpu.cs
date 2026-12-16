using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Text;
using static System.Runtime.InteropServices.Marshal;

namespace Launch;

internal readonly record struct Tex(uint Id, double W, double H);
internal sealed unsafe class Gpu : IDisposable
{
    private const string GL = "opengl32.dll";
    [DllImport("user32")] static extern nint GetDC(nint window);
    [DllImport("user32")] static extern int ReleaseDC(nint window, nint dc);
    [DllImport("gdi32")] static extern int ChoosePixelFormat(nint dc, byte* pfd);
    [DllImport("gdi32")] static extern bool SetPixelFormat(nint dc, int format, byte* pfd);
    [DllImport(GL)] static extern nint wglCreateContext(nint dc);
    [DllImport(GL)] static extern bool wglMakeCurrent(nint dc, nint context);
    [DllImport(GL)] static extern bool wglDeleteContext(nint context);
    [DllImport(GL)] static extern nint wglGetProcAddress(string name);
    [DllImport(GL)] static extern nint glGetString(int type);
    [DllImport(GL)] static extern void glViewport(int x, int y, int w, int h);
    [DllImport(GL)] static extern void glBindTexture(int t, uint id);
    [DllImport(GL)] static extern void glGenTextures(int n, out uint t);
    [DllImport(GL)] static extern void glTexParameteri(int t, int key, int value);
    [DllImport(GL)] static extern void glTexImage2D(int t, int level, int fmt, int w, int h, int border, int type, int data, void* p);
    [DllImport(GL)] static extern void glEnable(int x);
    [DllImport(GL)] static extern void glDisable(int x);
    [DllImport(GL)] static extern void glBlendFunc(int a, int b);
    [DllImport(GL)] static extern void glBegin(int mode);
    [DllImport(GL)] static extern void glEnd();
    [DllImport(GL)] static extern void glTexCoord2f(float x, float y);
    [DllImport(GL)] static extern void glVertex3d(double x, double y, double z);
    [DllImport(GL)] static extern void glReadPixels(int x, int y, int w, int h, int type, int fmt, byte* dst);
    [DllImport(GL)] static extern void glScissor(int x, int y, int w, int h);

    static nint Proc(string name)
    {
        nint result = wglGetProcAddress("gl" + name);
        if (result == 0) throw new NotSupportedException(name + " needs a compatible OpenGL driver");
        return result;
    }

    static uint Link(string fragment)
    {
        uint prog = ((delegate* unmanaged<uint>)Proc("CreateProgram"))();
        var log = stackalloc byte[8192];
        int ok = 0;
        foreach (var pair in new[] { (0x8b31, "vertex"), (0x8b30, fragment) })
        {
            var sh = ((delegate* unmanaged<int, uint>)Proc("CreateShader"))(pair.Item1);
            fixed (byte* src = Encoding.ASCII.GetBytes(File.ReadAllText("src/" + pair.Item2 + ".glsl") + "\0"))
            {
                byte* p = src;
                ((delegate* unmanaged<uint, int, byte**, int*, void>)Proc("ShaderSource"))(sh, 1, &p, null);
            }
            ((delegate* unmanaged<uint, void>)Proc("CompileShader"))(sh);
            ((delegate* unmanaged<uint, int, int*, void>)Proc("GetShaderiv"))(sh, 0x8b81, &ok);
            if (ok == 0)
            {
                ((delegate* unmanaged<uint, int, int*, byte*, void>)Proc("GetShaderInfoLog"))(sh, 8192, null, log);
                throw new InvalidDataException(PtrToStringAnsi((nint)log));
            }
            ((delegate* unmanaged<uint, uint, void>)Proc("AttachShader"))(prog, sh);
            ((delegate* unmanaged<uint, void>)Proc("DeleteShader"))(sh);
        }
        ((delegate* unmanaged<uint, void>)Proc("LinkProgram"))(prog);
        ((delegate* unmanaged<uint, int, int*, void>)Proc("GetProgramiv"))(prog, 0x8b82, &ok);
        if (ok == 0)
        {
            ((delegate* unmanaged<uint, int, int*, byte*, void>)Proc("GetProgramInfoLog"))(prog, 8192, null, log);
            throw new InvalidDataException(PtrToStringAnsi((nint)log));
        }
        return prog;
    }

    private const int Texture = 3553, Fbo = 0x8d40;
    private readonly HwndSource window;
    private readonly nint dc, ctx;
    private readonly uint program, pack, screen, canvas, packed;
    private readonly delegate* unmanaged<uint, void> use;
    private readonly delegate* unmanaged<int, uint, void> bindFbo;
    private readonly delegate* unmanaged<int, float, float, float, float, void> uniform;
    public readonly int Width, Height;
    public readonly double W, H;
    private readonly Dictionary<(uint, string), int> uniforms = new();
    private uint active;

    public Gpu(int width, int height)
    {
        Width = width; Height = height;
        W = width > height ? 1920 : 1080; H = width > height ? 1080 : 1920;
        window = new HwndSource(new HwndSourceParameters("ZeroRoute offscreen compositing") { WindowStyle = 0, Width = 8, Height = 8 });
        dc = GetDC(window.Handle);
        var pfd = stackalloc byte[40];
        new Span<byte>(pfd, 40).Clear();
        pfd[0] = 40; pfd[2] = 1; pfd[4] = 0x25; pfd[9] = 32; pfd[11] = 16; pfd[13] = 8; pfd[16] = 8;
        if (!SetPixelFormat(dc, ChoosePixelFormat(dc, pfd), pfd) || !wglMakeCurrent(dc, ctx = wglCreateContext(dc)))
            throw new NotSupportedException("No OpenGL hardware context");
        Console.WriteLine("Renderer: " + PtrToStringAnsi(glGetString(0x1f01)) + " / " + PtrToStringAnsi(glGetString(0x1f02)));
        bindFbo = (delegate* unmanaged<int, uint, void>)Proc("BindFramebuffer");
        use = (delegate* unmanaged<uint, void>)Proc("UseProgram");
        uniform = (delegate* unmanaged<int, float, float, float, float, void>)Proc("Uniform4f");
        program = Link("composite");
        pack = Link("nv12");
        screen = Upload(Width, Height, null);
        canvas = Target(screen);
        packed = Target(Upload(Width / 4, Height * 3 / 2, null));
        glBlendFunc(1, 0x303); // premultiplied alpha
        glDisable(0x0bd0);
    }
    private uint Target(uint id)
    {
        uint name;
        ((delegate* unmanaged<int, uint*, void>)Proc("GenFramebuffers"))(1, &name);
        bindFbo(Fbo, name);
        ((delegate* unmanaged<int, int, int, uint, int, void>)Proc("FramebufferTexture2D"))(Fbo, 0x8ce0, Texture, id, 0);
        if (((delegate* unmanaged<int, int>)Proc("CheckFramebufferStatus"))(Fbo) != 0x8cd5) throw new InvalidOperationException();
        return name;
    }
    public uint Upload(int w, int h, byte[]? image)
    {
        glGenTextures(1, out uint id);
        glBindTexture(Texture, id);
        glTexParameteri(Texture, 0x2802, 0x812f); glTexParameteri(Texture, 0x2803, 0x812f);
        glTexParameteri(Texture, 0x2801, image == null ? 0x2601 : 0x2703);
        glTexParameteri(Texture, 0x2800, 0x2601);
        fixed (byte* p = image) glTexImage2D(Texture, 0, 0x8058, w, h, 0, 0x80e1, 0x1401, p);
        if (image != null) ((delegate* unmanaged<int, void>)Proc("GenerateMipmap"))(Texture);
        return id;
    }
    public void Uniform(string name, double x, double y = 0, double z = 0, double w = 0)
    {
        if (!uniforms.TryGetValue((active, name), out int loc))
        {
            fixed (byte* s = Encoding.ASCII.GetBytes(name + "\0"))
                loc = ((delegate* unmanaged<uint, byte*, int>)Proc("GetUniformLocation"))(active, s);
            uniforms[(active, name)] = loc;
        }
        uniform(loc, (float)x, (float)y, (float)z, (float)w);
    }
    public void Begin(double time)
    {
        bindFbo(Fbo, canvas); glViewport(0, 0, Width, Height); use(active = program); glEnable(0xbe2);
        Uniform("resolution", W, H, time, Width / W);
    }
    public void Clip(double x, double y, double width, double height)
    {
        double s = Width / W;
        glEnable(0xc11);
        glScissor((int)Round(x * s), (int)Round(y * s), Max(0, (int)Round(width * s)), Max(0, (int)Round(height * s)));
    }
    public static void Unclip() => glDisable(0xc11);
    // Pixel space has its origin at the first row read from the FBO.
    public void Quad(int mode, double x, double y, double width, double height, double alpha = 1, uint texture = 0,
        double yaw = 0, double roll = 0, double pitch = 0, double depth = 0)
    {
        if (alpha <= 0 || width <= 0 || height <= 0) return;
        glBindTexture(Texture, texture);
        Uniform("shape", mode, Min(1, alpha), width, height);
        double cy = Cos(yaw), sy = Sin(yaw), cr = Cos(roll), sr = Sin(roll), cp = Cos(pitch), sp = Sin(pitch);
        void V(int u, int v)
        {
            double a = (u - .5) * width, b = (v - .5) * height;
            double ax = a * cy + depth * sy, z = depth * cy - a * sy, ay = b * cp - z * sp;
            glTexCoord2f(u, v);
            glVertex3d(x + ax * cr - ay * sr, y + ax * sr + ay * cr, z * cp + b * sp);
        }
        glBegin(7); V(0, 0); V(1, 0); V(1, 1); V(0, 1); glEnd();
    }
    public void ReadNv12(byte[] bytes)
    {
        if (bytes.Length != Width * Height * 3 / 2) throw new ArgumentException();
        bindFbo(Fbo, packed); glViewport(0, 0, Width / 4, Height * 3 / 2);
        use(active = pack); glDisable(0xbe2);
        Uniform("resolution", W, H, Width, Height);
        Quad(0, W / 2, H / 2, W, H, 1, screen);
        fixed (byte* p = bytes) glReadPixels(0, 0, Width / 4, Height * 3 / 2, 0x1908, 0x1401, p);
    }
    public void Still(string file)
    {
        var b = new byte[Width * Height * 4];
        fixed (byte* p = b) glReadPixels(0, 0, Width, Height, 0x80e1, 0x1401, p);
        var bmp = BitmapSource.Create(Width, Height, 96, 96, PixelFormats.Bgr32, null, b, Width * 4);
        var png = new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(bmp));
        using var stream = File.Create(file);
        png.Save(stream);
    }
    public void Dispose()
    {
        wglMakeCurrent(0, 0); wglDeleteContext(ctx); ReleaseDC(window.Handle, dc); window.Dispose();
    }
}
