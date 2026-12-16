namespace Launch;

internal sealed partial class Film
{
    void Gaming(double t)
    {
        bool v = portrait;
        double intro = E((t - 17.93) / .8);
        double swap = B((t - 20.11) / .68);
        double second = B((t - 22.22) / .88);
        Bg(t, .58 - swap * .24, 1.32, .08, -.20);
        double mid = v ? 803 : 440;
        if (swap < 1)
        {
            double radius = v ? 302 : 500;
            double y = mid - swap * 530;
            var rise = 1 - intro;
            double a = (1 - swap) * intro;
            for (int i = -1; i <= 1; i += 2)
            {
                double x = X + i * radius * intro;
                double bar = radius * .47 * intro;
                Box(X + i * radius * .55 * intro, y, bar, 2, Blue, a * .45);
                double r = 9 + 5 * Sin(t * 6.28);
                Box(X + i * (radius * .30 + bar * ((t - 18) % 1)), y, r, r, Blue, a, r * .5);
                Draw(Icon(i < 0 ? "message" : "game"), x, y, v ? 104 : 144, a, White, .14 * i * Sin(t * 1.8));
            }
            Dial(X, y, (v ? 350 : 530) + 46 * rise, a);
            Draw(Icon("shield"), X, y, (v ? 146 : 216) * (1 + .35 * rise), a, Blue, Sin((t - 18) * 3) * .20);
            Text("Gaming Shield", X, y - (v ? 339 : 283), v ? 92 : 89, White, a, .5, 1, -2.6, W * .84, (t - 18) / .61);
            Label("DISCORD ONLY     /     GAMING SHIELD", X, y + (v ? 267 : 278), a, .5, Steel, v ? 26 : 22);
            Caption([L("Bağlantı özgürlüğü.", "Freedom to connect.")], a, t - 18.33, v ? 1320 : 911);
        }
        if (swap > 0)
        {
            Header(t, swap);
            double x = X + W * .58 * (1 - swap);
            double y = (v ? 845 : 466) + 166 * (1 - swap);
            double w = Mix(v ? 960 : 1475, v ? 922 : 1550, second);
            double left = Mix(243, 247, second);
            double top = Mix(28, 202, second);
            Panel("shield", x, y, w, swap, .17 * (1 - swap) - .09 * Sin(second * PI), -.015 + .03 * second, 0,
                left, top, Mix(861, 844, second), Mix(475, 272, second), t - 20.42);
            if (t < 22.56)
                Caption(v ? [L("Performans", "Designed for"), L("odaklı mimari.", "performance.")] :
                    [L("Performans odaklı mimari.", "Designed for performance.")], Show(t, 20.30, 22.56), t - 20.34);
            else
                Caption(v ? [L("Oyuncular için", "Built for"), L("geliştirildi.", "gamers.")] :
                    [L("Oyuncular için geliştirildi.", "Built for gamers.")], Show(t, 22.55, 25.3), t - 22.59);
        }
    }
    void Features(double t)
    {
        bool v = portrait;
        Bg(t, .24, 1.24, v ? 0 : -.28, -.10);
        string[] names = [L("Smart Mode","Smart Mode"),"Gaming Shield",L("Discord Only modu","Discord Only Mode"),
            L("Uyarlanabilir DPI","Adaptive DPI Engine"),L("Sıfır telemetri","Zero Telemetry"),L("Açık kaynak","Open Source")];
        string[] icons = ["wave", "shield", "message", "layers", "lock", "code"];
        double k = 0;
        for (int j = 1; j <= 5; j++) k += B((t - (25.1 + j * 1.14) + .22) / .47);
        double ix = v ? X : 425, iy = v ? 627 : 535;
        Dial(ix, iy, v ? 605 : 623, .94);
        Dial(ix, iy, (v ? 637 : 665) + 10 * Cos(k * 2 * PI), .26);
        Label("ZEROROUTE    /    ALPHA", ix, iy - (v ? 345 : 355), .85, .5, Steel, v ? 28 : 21);
        double origin = v ? X : 838, mid = v ? 1161 : 535;
        for (int j = 0; j < 6; j++)
        {
            double d = j - k, delta = Abs(d);
            if (delta > 2.5) continue;
            double vis = Sat(1 - delta);
            if (vis > 0)
            {
                Draw(Icon(icons[j]), ix + 88 * d, iy, 227 + 36 * vis, vis, Blue, -d * 1.5, d * .13);
            }
            double h = v ? 154 : 163;
            double alpha = (.19 + .81 * vis) * (1 - Smooth((delta - 1.32) / 1.1));
            Text(names[j], origin, mid + h * d, v ? 69 + 18 * vis : 74 + 30 * vis, vis > .5 ? White : Steel, alpha, v ? .5 : 0, 1, -2.6, v ? 915 : 1002);
        }
        if (!v) Box(774, mid, 7, 97, Cobalt, 1, 3.5);
        else Box(X, mid + 76, 180, 5, Cobalt, 1, 2.5);
        double progress = Sat((t - 25) / 6.85);
        for (int j = 0; j < 6; j++)
        {
            double w = v ? 70 : 61;
            double xx = ix + (j - 2.5) * (w + 10);
            double yy = iy + (v ? 336 : 361);
            Box(xx, yy, w, 6, 0x2e425d, 1, 3);
            double fr = Sat(progress * 6 - j);
            Box(xx - (1 - fr) * w * .5, yy, w * fr, 6, Blue, 1, 3);
        }
    }
    void End(double t)
    {
        bool v = portrait;
        double join = B((t - 34.86) / 1.19);
        Bg(t, Mix(.54, .28, join), 1.18, .15, -.20);
        if (t < 35.6)
        {
            var words = v ? new[] { L("Tamamen", "Completely"), L("ücretsiz.", "free."), L("Tamamen", "Fully open"), L("açık kaynak.", "source.") } :
                [L("Tamamen ücretsiz.", "Completely free."), L("Tamamen açık kaynak.", "Fully open source.")];
            Pair(words, Y, v ? 137 : 135, t - 32, 3.54, W * (v ? .87 : .89), v ? .32 : .72);
        }
        if (t >= 34.86)
        {
            double r = Smooth((t - 35.22) / .66), s = B((t - 35.74) / .8);
            double y = Y - (v ? 266 : 212) * s;
            double size = Mix(435, v ? 432 : 294, s);
            Mark(X, y, size, r, join, .92 * (1 - join), -.15 * (1 - join), (t - 35.65) / 1.37);
            Text("ZeroRoute", X, Y + (v ? 18 : 8), v ? 165 : 152, White, s, .5, 1, -4.5, W * .86, (t - 35.83) / .65);
            double a = Smooth((t - 36.21) / .73);
            if (v)
            {
                Text("No VPN. No Detours.", X, Y + 183, 59, Steel, a, .5, 0, -1.3, 910, (t - 36.12) / .63);
                Text("Just Connection.", X, Y + 252, 59, White, a, .5, 0, -1.3, 910, (t - 36.27) / .63);
            }
            else Text("No VPN. No Detours. Just Connection.", X, Y + 151, 53, Steel, a, .5, 0, -1.3, 1590, (t - 36.12) / .76);
            Label("WINDOWS x64     /     ALPHA     /     MIT", X, Y + (v ? 425 : 310), Smooth((t - 36.80) / .62), .5, Blue, v ? 27 : 23);
            Box(X, Y, W, H, 0x040811, Smooth((t - 39.32) / .68));
        }
    }
    void Cover()
    {
        Bg(3.92, .55, .80, -.28, -.12);
        Panel("on", 1389, 550, 1016, 1, .255, -.035, .025, 0, 0, 1120, 764, 1.34);

        Mark(220, 319, 241);
        Text("ZeroRoute", 130, 517, 143, White, 1, 0, 1, -4, 638);
        Text("No VPN. No Detours.", 134, 652, 55, Steel, 1, 0, 0, -1.8);
        Text("Just Connection.", 134, 722, 55, Blue, 1, 0, 1, -1.8);
        Label("WINDOWS x64    /    ALPHA", 134, 825, .95, 0, Steel, 21);
    }
    void Preview(double t)
    {
        // An eight-second, seamless showcase of the captured app views.
        g.Begin(0);
        Box(X, Y, W, H, 0x090f19);
        double w = 1466;
        double timing = t % 8;
        string frame = timing < 1.03 ? "off" : timing < 1.03 + activated ? "start" : timing < 3 ? "on" : timing < 5 ? "mode" : timing < 7 ? "shield" : "off";
        double fade = 1;
        foreach (double b in new[] { 3, 5, 7 }) fade -= .93 * (1 - Smooth(Abs(timing - b) / .23));
        Panel(frame, X, Y, w, fade, 0, 0);
        double p = E((timing - .35) / .66);
        Draw(Icon("cursor"), X + (925 - 560) * w / 1120 + 19 + (1 - p) * 96, Y + (236 - 382) * w / 1120 + 22 + (1 - p) * 173, 47, Show(timing, .29, 1.84, .21));
    }
}
