using System;
using System.Collections.Generic;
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

    static void Sheet(string file, int count, int columns, float scale, Func<int, DateTime> setup)
    {
        int cw = (int)(320 * scale), ch = (int)(215 * scale);
        using (Bitmap sheet = new Bitmap(columns * cw, (count + columns - 1) / columns * ch))
        using (Graphics page = Graphics.FromImage(sheet))
        {
            page.Clear(Color.FromArgb(0x56, 0x75, 0x8C));
            for (int i = 0; i < count; i++)
            {
                DateTime t = setup(i);
                PickColors();
                Size s = LogicalSize;
                using (Bitmap one = new Bitmap((int)Math.Ceiling(s.Width * scale), (int)Math.Ceiling(s.Height * scale), PixelFormat.Format32bppPArgb))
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

    static int Main(string[] args)
    {
        string dir = args[0];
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

        // layouts.png: dark, light 12-hour, then without seconds and date
        DateTime day = new DateTime(2026, 9, 23, 10, 8, 36, 999), night = new DateTime(2026, 9, 23, 22, 48, 36, 999);
        Sheet(Path.Combine(dir, "layouts.png"), 3 * Styles.Length, 5, 1, i =>
        {
            int pass = i / Styles.Length;
            style = i % Styles.Length; theme = pass == 1 ? 1 : 0; h24 = pass != 1; seconds = showDate = pass != 2;
            return pass == 1 ? night : day;
        });
        // designs.png: one row per layout, one column per look
        seconds = showDate = h24 = true;
        Sheet(Path.Combine(dir, "designs.png"), Styles.Length * Looks.Length, Looks.Length, 0.5f, i =>
        {
            style = i / Looks.Length; WearLook(Looks[i % Looks.Length]);
            return night;
        });
        // motion.png: one row per effect, time running left to right
        WearLook(Looks[0]); style = Glass;
        Sheet(Path.Combine(dir, "motion.png"), 6 * (Effects.Length - 1), 6, 0.7f, i =>
        {
            effect = 1 + i / 6;
            return new DateTime(2026, 9, 23, 10, 10, 0).AddMilliseconds(20 + i % 6 * 60);
        });
        WriteIco(Path.Combine(dir, "app.ico"));
        Console.WriteLine("All checks passed. " + Styles.Length * Looks.Length + " designs rendered in " + dir);
        return 0;
    }
}
