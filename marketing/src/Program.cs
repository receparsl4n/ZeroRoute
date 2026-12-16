using System.Diagnostics;
using System.Globalization;

namespace Launch;

internal static class Studio
{
    [STAThread]
    public static int Main(string[] args)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        Directory.CreateDirectory("work");
        Directory.CreateDirectory("out");
        if (args.Length < 5) throw new ArgumentException("still|render tr|en width height file [time or seconds] [film|logo|cover|preview]");
        string type = args[0], lang = args[1], path = args[4], cut = args.Length > 6 ? args[6] : "film";
        double duration = args.Length > 5 ? double.Parse(args[5]) : 40;
        using var gl = new Gpu(int.Parse(args[2]), int.Parse(args[3]));
        var film = new Film(gl, lang);
        if (type == "still" || type == "sheet")
        {
            double[] targets = type == "still" ? [duration] : [.8, 2.7, 4.45, 5.85, 7.9, 10.9, 12.65, 14.8, 16.9, 18.95, 21, 23.6, 25.8, 27.9, 29.55, 31.2, 33.5, 36.7, 39.1];
            foreach (var t in targets)
            {
                film.Paint(t, cut);
                gl.Still(type == "still" ? path : $"{path}-{t:00.00}.png");
            }
            return 0;
        }
        int fps = cut == "preview" ? 20 : 60;
        int frames = (int)Round(duration * fps);
        string music = cut == "logo" ? "work/logo.wav" : "work/music.wav";
        string audio = cut == "preview" || type == "speed" || type == "silent" ? "" : $"-i \"{music}\" -c:a aac -b:a 256k -ar 48000";
        string codec = Environment.GetEnvironmentVariable("ZR_ENCODER") == "cpu" ? "libx264 -crf 15 -preset fast" :
            "h264_nvenc -preset p5 -tune hq -rc vbr -cq 15 -b:v 0 -spatial-aq 1 -aq-strength 6";
        string output = type == "speed" ? "-f null -" : $"-movflags +faststart \"{path}\"";
        var psi = new ProcessStartInfo("ffmpeg", $"-v error -y -f rawvideo -pix_fmt nv12 -s {gl.Width}x{gl.Height} -r {fps} -i pipe:0 {audio} -c:v {codec} -pix_fmt {(codec.StartsWith("lib") ? "yuv420p" : "nv12")} -g {fps * 2} -profile:v high -color_range tv -colorspace bt709 -color_primaries bt709 -color_trc bt709 {output}")
        { RedirectStandardInput = true, CreateNoWindow = true, UseShellExecute = false };
        using var encoder = Process.Start(psi)!;
        var watch = Stopwatch.StartNew();
        var pipe = encoder.StandardInput.BaseStream;
        byte[][] buffers = [new byte[gl.Width * gl.Height * 3 / 2], new byte[gl.Width * gl.Height * 3 / 2]];
        Task writer = Task.CompletedTask;
        for (int i = 0; i < frames; i++)
        {
            film.Paint(i / (double)fps, cut);
            var b = buffers[i % 2];
            gl.ReadNv12(b);
            writer.GetAwaiter().GetResult();
            writer = Task.Run(() => pipe.Write(b));
            if (i % 300 == 299 || i == frames - 1)
                Console.WriteLine($"{path}  {i + 1}/{frames}  {(i + 1) / watch.Elapsed.TotalSeconds:F1} fps");
        }
        writer.GetAwaiter().GetResult();
        pipe.Close();
        encoder.WaitForExit();
        return encoder.ExitCode;
    }
}
