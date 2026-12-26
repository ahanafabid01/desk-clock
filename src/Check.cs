using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

// Build-time check: verifies the logic, renders every design to PNG and writes the app icon. Not in the shipped exe.
static partial class DeskClock
{
    static void Check(bool ok, string what)
    {
        if (ok) return;
        Console.Error.WriteLine("FAILED: " + what);
        Environment.Exit(1);
    }

    static double Luminance(int rgb)
    {
        Func<int, double> f = v => { double c = (v & 255) / 255.0; return c <= 0.03928 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4); };
        return 0.2126 * f(rgb >> 16) + 0.7152 * f(rgb >> 8) + 0.0722 * f(rgb);
    }

    static double Contrast(int a, int b)
    {
        double x = Luminance(a), y = Luminance(b);
        return (Math.Max(x, y) + 0.05) / (Math.Min(x, y) + 0.05);
    }

    static void Sheet(string file, int count, int columns, float scale, Func<int, DateTime> setup, int cell = 320, int cellHeight = 215)
    {
        int cw = (int)(cell * scale), ch = (int)(cellHeight * scale);
        using (Bitmap sheet = new Bitmap(columns * cw, (count + columns - 1) / columns * ch))
        using (Graphics page = Graphics.FromImage(sheet))
        {
            page.Clear(Color.FromArgb(0x56, 0x75, 0x8C));
            for (int i = 0; i < count; i++)
            {
                DateTime t = setup(i);
                PickColors();
                MeasureCanvas();
                using (Bitmap one = new Bitmap((int)Math.Ceiling(W * scale), (int)Math.Ceiling(H * scale), PixelFormat.Format32bppPArgb))
                {
                    using (g = Graphics.FromImage(one)) { SetQuality(scale); Paint(t); }
                    page.DrawImage(one, i % columns * cw + (cw - one.Width) / 2, i / columns * ch + (ch - one.Height) / 2, one.Width, one.Height);
                }
            }
            sheet.Save(file);
        }
    }

    static void WriteIco(string file)
    {
        int[] sizes = { 16, 24, 32, 48, 64, 256 };
        using (BinaryWriter w = new BinaryWriter(File.Create(file)))
        {
            w.Write((short)0); w.Write((short)1); w.Write((short)sizes.Length);
            int offset = 6 + 16 * sizes.Length;
            List<byte[]> images = new List<byte[]>();
            foreach (int n in sizes)
                using (Bitmap b = DrawIcon(n))
                using (MemoryStream png = new MemoryStream())
                {
                    b.Save(png, ImageFormat.Png);
                    images.Add(png.ToArray());
                    w.Write((byte)n); w.Write((byte)n); w.Write((short)0); w.Write((short)1); w.Write((short)32); // 256 is stored as 0
                    w.Write((int)png.Length); w.Write(offset);
                    offset += (int)png.Length;
                }
            foreach (byte[] i in images) w.Write(i);
        }
    }

    static void Try(DateTime t)
    {
        try { Paint(t); }
        catch (Exception e) { Check(false, Faces[style].Name + " at " + t.ToString("HH:mm:ss") + ", effect " + effect + ": " + e); }
    }

    const int Parts = 4;                                             // processes the slow part is shared between

    // Every design, in every colour set and halfway through every animation, draws without an error.
    static void DrawEverything(int part)
    {
        seconds = showDate = h24 = true;
        scale = scaleY = 1000;
        using (Bitmap b = new Bitmap(160, 110, PixelFormat.Format32bppPArgb))
        using (g = Graphics.FromImage(b))
        {
            SetQuality(0.4f);
            for (style = part; style < Faces.Count; style += Parts)
            {
                for (int k = 0; k < Math.Max(Looks.Length, Effects.Length); k++)
                {
                    WearLook(Looks[k % Looks.Length]); effectChoice = k % Effects.Length; font = k % Fonts.Length; smooth = k % 2 == 1;
                    PickColors(); Try(new DateTime(2026, 1, 1, k % 2 == 0 ? 0 : 13, 0, 0).AddMilliseconds(100));
                }
                WearDesign(style); effectChoice = Own; smooth = false; PickColors();
                for (int m = 0; m < 1440; m += 37) Try(new DateTime(2026, 5, 27, m / 60, m % 60, m % 60));   // all through a day, long date
            }
        }
    }

    static int Main(string[] args)
    {
        string dir = args[0];
        if (args.Length > 1) { DrawEverything(int.Parse(args[1])); return 0; }
        Process[] helpers = new Process[Parts];
        for (int i = 0; i < Parts; i++)
            helpers[i] = Process.Start(new ProcessStartInfo(ExePath, "\"" + dir + "\" " + i) { UseShellExecute = false });
        Func<int, int, string> w = (h, m) => string.Join(" ", InWords(h, m));
        Check(w(0, 0) == "twelve o'clock", "midnight");
        Check(w(16, 2) == "four o'clock" && w(16, 3) == "five past four", "rounding");
        Check(w(9, 30) == "half past nine" && w(9, 33) == "twenty-five to ten", "past/to switch");
        Check(w(9, 45) == "quarter to ten" && w(23, 58) == "twelve o'clock", "hour rollover");
        for (int m = 0; m < 1440; m++) Check(w(m / 60, m % 60).Trim() == w(m / 60, m % 60), "blank word");

        DateTime t = new DateTime(2026, 1, 1, 10, 8, 59).AddMilliseconds(900);
        Check(DelayToNextTick(t, true) == 115 && DelayToNextTick(t, false) == 115, "delay at boundary");
        Check(DelayToNextTick(t.Date, false) == 60015, "full-minute delay");

        style = Analog; seconds = true; effect = Slide;
        Check(NextDelay(t.Date) == 25 && NextDelay(t) == 115, "frames only while changing");
        effect = 0; Check(NextDelay(t.Date) == 1015, "no frames without an effect");
        effect = Slide; seconds = false; Check(NextDelay(t.Date.AddSeconds(5)) == 55015, "no frames mid-minute");
        seconds = smooth = true; Check(NextDelay(t) == 45, "smooth hands");
        motion = false; Check(NextDelay(t.Date) == 1015, "reduced motion stops everything");
        motion = true; smooth = false;
        phase = 0; ease = 0; Check(SecondsNow(t.Date) == 59, "second hand starts from the previous tick"); phase = ease = 1;

        Rectangle area = new Rectangle(-1920, 0, 1920, 1040);
        Check(ClampInto(area, 5000, 5000, new Size(200, 100)) == new Point(-200, 940), "clamp far");
        Check(ClampInto(area, -9999, -5, new Size(200, 100)) == new Point(-1920, 0), "clamp near");

        // Resizing: sides change one direction only, corners keep the shape, the opposite side holds still, limits hold.
        Rectangle screen = new Rectangle(0, 0, 1920, 1040);
        for (style = 0; style < Faces.Count; style++)
            for (int side = 1; side <= 8; side++)
            {
                Action reset = () => { scale = 1500; scaleY = 1000; };       // already wider than natural
                reset();
                bool left = side == 1 || side == 4 || side == 7, right = side == 2 || side == 5 || side == 8;
                bool top = side >= 3 && side <= 5, bottom = side >= 6, corner = (left || right) && (top || bottom);
                Size was = PixelSize(120);
                Rectangle from = new Rectangle(900, 400, was.Width, was.Height), pull = from;
                if (left) { pull.X -= 60; pull.Width += 60; }
                if (right) pull.Width += 60;
                if (top) { pull.Y -= 60; pull.Height += 60; }
                if (bottom) pull.Height += 60;
                Rectangle got = Fit(pull, side, 1500, 1000, screen, 120);
                Check(got.Size == PixelSize(120), "resize size " + side);
                if (corner) Check(scaleY > 1000 && Math.Abs(scale - 1.5 * scaleY) < 2, "corner keeps the shape " + side);
                else if (left || right) Check(scale > 1500 && scaleY == 1000, "side changes only the width " + side);
                else Check(scale == 1500 && scaleY > 1000, "side changes only the height " + side);
                Check(left ? got.Right == from.Right : got.Left == from.Left, "resize holds x " + side);
                Check(top ? got.Bottom == from.Bottom : got.Top == from.Top, "resize holds y " + side);
                reset();
                Fit(new Rectangle(900, 400, 1, 1), side, 1500, 1000, screen, 120);
                Check(scale >= MinScale && scaleY >= MinScale && (corner ? scaleY : left || right ? scale : scaleY) == MinScale, "resize minimum");
                reset();
                got = Fit(new Rectangle(0, 0, 9000, 9000), side, 1500, 1000, screen, 120);
                Check(scale <= MaxScale && scaleY <= MaxScale && got.Width <= 1922 && got.Height <= 1042, "resize maximum");
            }
        style = 0; scale = scaleY = 1000;
        Check(Handle(1, 1, 250, 124, 96) == 13 && Handle(249, 1, 250, 124, 96) == 14 && Handle(1, 123, 250, 124, 96) == 16 && Handle(249, 123, 250, 124, 96) == 17, "corner handles");
        Check(Handle(2, 60, 250, 124, 96) == 10 && Handle(248, 60, 250, 124, 96) == 11 && Handle(125, 2, 250, 124, 96) == 12 && Handle(125, 122, 250, 124, 96) == 15 && Handle(125, 60, 250, 124, 96) == 2, "edge handles");
        Check(SwapRgb(0x112233) == 0x332211 && SwapRgb(SwapRgb(0xABCDEF)) == 0xABCDEF, "colour order");

        HashSet<string> names = new HashSet<string>();
        foreach (Look l in Looks)
        {
            Check(names.Add(l.Name), "duplicate look " + l.Name);
            if (BackAlpha[l.Strength] < 191) continue;               // see-through looks depend on the wallpaper
            Check(Contrast(l.Text, l.Back) >= 7, l.Name + " text contrast");
            Check(Contrast(l.Accent, l.Back) >= 4, l.Name + " accent contrast");
        }

        using (Bitmap b = new Bitmap(1, 1))
        using (g = Graphics.FromImage(b))
            for (font = 0; font < Fonts.Length; font++)
                Check(Width("twenty-five", "Segoe UI Semibold", 44) <= 246, "longest word fits in " + Fonts[font]);
        font = 0;

        // designs.png: all of them. bare.png: 12-hour, without seconds and date. wide.png and tall.png: dragged out of shape.
        names.Clear();
        Check(Faces.Count == 360, "360 designs, not " + Faces.Count);
        foreach (Face f in Faces) Check(names.Add(f.Name) && f.Draw != null, "duplicate design " + f.Name);
        DateTime day = new DateTime(2026, 9, 23, 10, 28, 36, 999), night = new DateTime(2026, 9, 23, 20, 8, 59, 999), noon = new DateTime(2026, 9, 23, 12, 48, 36, 999);
        effectChoice = 0;
        Action<string, int, int, bool, DateTime> all = (file, sx, sy, full, at) =>
        {
            seconds = showDate = h24 = full; scale = sx; scaleY = sy;
            Sheet(Path.Combine(dir, file), Faces.Count, 15, 0.5f, i => { style = i; return at; }, sx > 1000 ? 520 : 340, sy > 1000 ? 380 : 240);
        };
        all("designs.png", 1000, 1000, true, day);
        all("bare.png", 1000, 1000, false, noon);
        all("wide.png", 1600, 1000, true, night);
        all("tall.png", 1000, 1500, true, night);
        scale = scaleY = 1000;

        // motion.png: one row per effect, time running left to right
        WearLook(Looks[0]); style = Glass; font = 0; smooth = false;
        Sheet(Path.Combine(dir, "motion.png"), 6 * (Effects.Length - 1), 6, 0.7f, i =>
        {
            effectChoice = 1 + i / 6;
            return new DateTime(2026, 9, 23, 10, 10, 0).AddMilliseconds(20 + i % 6 * 60);
        });
        foreach (Process p in helpers) { p.WaitForExit(); Check(p.ExitCode == 0, "drawing every design"); }
        WriteIco(Path.Combine(dir, "app.ico"));
        Console.WriteLine("All checks passed. " + Faces.Count + " designs rendered in " + dir);
        return 0;
    }
}
