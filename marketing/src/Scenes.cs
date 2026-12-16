namespace Launch;

internal sealed partial class Film
{
    void Pair(string[] words, double middle, double size, double time, double end, double max, double stagger = .34)
    {
        double step = size * 1.075;
        for (int i = 0; i < words.Length; i++)
        {
            double u = time - i * stagger;
            double y = middle + (i - (words.Length - 1) * .5) * step;
            double outP = B((time - end + .54) / .54);
            double drift = 1 + .04 * E(time / end) + .06 * outP;
            Text(words[i], X, y - 42 * outP, size * drift, i < words.Length / 2 ? White : Blue,
                (1 - outP) * Smooth(u / .36), .5, 1, -3.6, max, u / .78);
        }
    }

    void Open(double t)
    {
        double edge = E(t / .78);
        Bg(t, .80 * edge, .92, .31, -.12);
        bool v = portrait;
        string[] lines = v ? [L("İnternet", "Why limit"), L("deneyimin", "your internet"), L("neden", "experience"), L("kısıtlansın?", "?")] :
            [L("İnternet deneyimin", "Why limit your"), L("neden kısıtlansın?", "internet experience?")];
        if (v && lang == "en") lines = ["Why limit", "your", "internet", "experience?"];
        Pair(lines, Y - 10, v ? 144 : 151, t - .24, 4.44, W * (v ? .856 : .872), v ? .31 : .60);
        double line = E(t / 1.05) * (1 - B((t - 3.65) / .87));
        double markY = Y + (v ? 385 : 238);
        Box(X, markY, 540 * line, 2, Blue, .48 * line);
        Box(X - 270 * line + 540 * line * B((t - .22) / 3.96), markY, 12, 12, Blue, line, 6);
        Box(X, markY, 100 * line, 3, Blue, line);
        Box(X, Y, W, H, 0x040710, 1 - Smooth(t / .31));
    }

    void Brand(double t, bool logo = false)
    {
        double time = logo ? 5 + t : t;
        double local = time - 4.55;
        double join = B(local / 1.39);
        double shift = B((local - 1.54) / .98);
        double spin = 1.15 * (1 - join) + .10 * Sin((local - 1.35) * 1.8) * join * (1 - shift);
        double fade = logo ? 1 - Smooth((t - 5.14) / .8) : 1;
        Bg(time, Mix(.8, .42, shift), 1.2, .08, -.12);
        double logoY = Y - (portrait ? 211 : 125) * shift;
        double size = Mix(669, portrait ? 411 : 328, shift);
        Dial(X, logoY, size * 1.42 + 180 * (1 - join), join * (1 - .88 * shift));
        Mark(X, logoY, size, Smooth(local / .6), join, spin, -.31 * (1 - join), (local - 1.16) / 1.17);
        double ty = Y + (portrait ? 99 : 92), u = local - 1.91;
        if (logo) Text("ZeroRoute", X, ty, portrait ? 152 : 148, White, Smooth(u / .45), .5, 1, -3.4, W * .84, u / .7);
        else if (portrait)
        {
            string[] title = lang == "tr" ? ["ZeroRoute", "ile tanış."] : ["Meet", "ZeroRoute."];
            for (int i = 0; i < 2; i++) Text(title[i], X, ty - 31 + 138 * i, 140, i == 0 ? White : Blue, Smooth((u - i * .14) / .37), .5, 1, -3.2, W * .84, (u - i * .14) / .72);
        }
        else Text(L("ZeroRoute ile tanış.", "Meet ZeroRoute."), X, ty, 131, White, Smooth(u / .35), .5, 1, -3.4, 1640, u / .75);
        if (!logo)
            Label("WINDOWS    /    ALPHA", X, ty + (portrait ? 258 : 139), Smooth((u - .47) / .52), .5, Blue, portrait ? 30 : 23);
        if (logo) Box(X, Y, W, H, 0x050811, 1 - fade + 1 - Smooth(t / .42));
    }
    void Caption(string[] lines, double alpha, double time, double middle = 0, double size = 0)
    {
        double s = size > 0 ? size : portrait ? 92 : 85;
        double cy = middle > 0 ? middle : portrait ? 1350 : 945;
        for (int i = 0; i < lines.Length; i++)
            Text(lines[i], X, cy + (i - (lines.Length - 1) * .5) * s * 1.06, s,
                i == 0 ? White : Blue, alpha, .5, 1, -2.9, W * (portrait ? .83 : .88), (time - i * .09) / .53);
    }

    void Header(double time, double a)
    {
        if (!portrait) return;
        Mark(400, 280, 85, a, 1, 0, 0, time % 5 - .3);
        Text("ZeroRoute", 570, 280, 54, White, a, .5, 1, -1.8);
    }
    void Device(double t)
    {
        Bg(t, .36, .94, .32, .10);
        Header(t, 1);
        bool v = portrait;
        double move = B((t - 11.24) / .92), step = B((t - 12.93) / 1.13);
        double exit = B((t - 14.51) / .59);
        double click = 12.25;
        double l = move * (v ? Mix(748, 244, step) : 242);
        double top = move * 94;
        double cw = Mix(1120, v ? Mix(352, 478, step) : 860, move);
        double ch = Mix(764, 284, move);
        double width = Mix(v ? 966 : 1158, v ? 930 : 1650, move);
        double x = X - exit * W * 1.15;
        double y = v ? 814 : 453;
        double yaw = (1 - move) * Mix(.30, -.02, E((t - 9.86) / 1.8)) + exit * .32;
        double roll = (1 - move) * -.025 + exit * .051;
        double jolt = .025 * Exp(-Pow((t - click - .035) / .094, 2));
        width *= 1 - jolt;
        string frame = t < click ? "off" : t < click + activated ? "start" : "on";
        Panel(frame, x, y, width, 1 - exit, yaw, roll, .065 * (1 - move), l, top, cw, ch, (t - 9.9) * .98);
        double px = x + (925 - l - cw * .5) * width / cw;
        double py = y + (236 - top - ch * .5) * width / cw;
        double p = E((t - 11.80) / .45);
        double cursor = Show(t, 11.79, 12.87, .19);
        double burst = E((t - click) / .68);
        if (burst < 1 && t >= click) Dial(px, py, (v ? 420 : 284) * (1 + .50 * burst), 1 - burst);
        Draw(Icon("cursor"), px + 103 * (1 - p) + 15, py + 92 * (1 - p) + 22, 42 - 250 * jolt, cursor);
        if (t < 12.44) Caption([L("VPN yok.", "No VPN.")], Show(t, 9.9, 12.4), t - 10.02);
        else Caption(v ? [L("Uzak sunucu", "No remote"), L("yok.", "server.")] : [L("Uzak sunucu yok.", "No remote server.")], Show(t, 12.4, 14.94), t - 12.42);
    }
    void ModeView(double t)
    {
        bool v = portrait;
        if (t >= 15) { Bg(t, .37, .94, .32, .1); Header(t, 1); }
        double enter = B((t - 14.68) / .72);
        double focus = B((t - 16.12) / 1.00);
        double w = Mix(v ? 974 : 1334, v ? 932 : 1250, focus);
        double x = X + (1 - enter) * W * .91, y = v ? 875 : 457;
        double tilt = -.12 * (1 - enter) - .085 * Sin(focus * PI);
        Panel("mode", x, y, w, enter, tilt, -.017 * (1 - enter), 0,
            Mix(243, 674, focus), Mix(26, 387, focus), Mix(860, 414, focus), Mix(495, 118, focus), t - 15);
        if (t >= 15) Caption(v ? [L("IP değişikliği", "No IP"), L("yok.", "change.")] : [L("IP değişikliği yok.", "No IP change.")],
            Show(t, 14.99, 18.32), t - 15.04);
    }

    public void Paint(double t, string cut)
    {
        if (cut == "cover") { Cover(); return; }
        if (cut == "logo") { Brand(t, true); return; }
        if (cut == "preview") { Preview(t); return; }
        if (t < 4.55) Open(t);
        else if (t < 10) Brand(t);
        else if (t < 18)
        {
            if (t < 15) Device(t);
            if (t > 14.68) ModeView(t);
        }
        else if (t < 25) Gaming(t);
        else if (t < 32) Features(t);
        else End(t);
        Sweep(t - 10); Sweep(t - 18); Sweep(t - 25); Sweep(t - 32, .84);
    }
}

