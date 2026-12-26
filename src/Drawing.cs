using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using Microsoft.Win32;

// Everything that draws: layouts, looks and animations. Shared by the clock, the main window and the build check.
static partial class DeskClock
{
    static readonly string[] Styles = { "Glass", "Minimal", "Analog", "Rings", "Flip", "Words",
        "Orbit", "Bars", "Binary", "Dot matrix", "Segment", "Stack", "Wave", "Pill", "Sun arc" };
    const int Glass = 0, Minimal = 1, Analog = 2, Rings = 3, Flip = 4, Words = 5,
              Orbit = 6, Bars = 7, Binary = 8, Matrix = 9, Segment = 10, Stack = 11, Wave = 12, Pill = 13, SunArc = 14;

    // A look is a set of colours, background strength and font. Design = layout x look.
    struct Look
    {
        public string Name; public int Text, Accent, Back, Strength, Font;
        public Look(string name, int text, int accent, int back, int strength, int font)
        { Name = name; Text = text; Accent = accent; Back = back; Strength = strength; Font = font; }
    }

    static readonly Look[] Looks =
    {
        new Look("Midnight",  0xFFFFFF, 0x5AA9FF, 0x0F1B2D, 2, 0), new Look("Paper",     0x2B2622, 0xB5432A, 0xF4EFE4, 1, 3),
        new Look("Ember",     0xFFE3C2, 0xFF6B35, 0x2A1712, 1, 1), new Look("Forest",    0xE6F0DC, 0x8BC34A, 0x17291C, 2, 5),
        new Look("Terminal",  0x7CFF8A, 0xC8FFCE, 0x07120A, 1, 2), new Look("Amber",     0xFFB52E, 0xFFE0A3, 0x1A1003, 1, 2),
        new Look("Slate",     0xE8EDF2, 0x9FB4C7, 0x2C3640, 2, 1), new Look("Rose",      0xFFF0F3, 0xFF7A9C, 0x4A1D2C, 2, 5),
        new Look("Linen",     0x3A3A38, 0x5F7340, 0xEDE8DD, 1, 0), new Look("Arctic",    0x123047, 0x1777B5, 0xE6F3FA, 2, 0),
        new Look("Blueprint", 0xDCEBFF, 0xFFD54A, 0x163E73, 1, 2), new Look("Newsprint", 0x111111, 0xC62828, 0xF2F0EA, 1, 3),
        new Look("Carbon",    0xF2F2F2, 0xFF4B4B, 0x141414, 1, 4), new Look("Mint",      0x0F3D33, 0x0C7F61, 0xDDF5EC, 1, 5),
        new Look("Desert",    0x4A2C17, 0x94480A, 0xF0D9B5, 1, 3), new Look("Ocean",     0xDFF9FF, 0x29C7D6, 0x08313F, 2, 1),
        new Look("Plum",      0xF7E9FF, 0xE0A1FF, 0x34183F, 1, 5), new Look("Gold",      0xF3D27A, 0xFFF1C4, 0x1C1810, 1, 3),
        new Look("Chalk",     0xF5F5F0, 0xFFD180, 0x2F4A3E, 1, 6), new Look("Sketch",    0x2E2E2E, 0x3366CC, 0xFFFFFF, 1, 8),
        new Look("Notebook",  0x1D2B53, 0xD7263D, 0xFFFBEA, 1, 7), new Look("Ghost",     0xFFFFFF, 0xFFFFFF, 0x000000, 5, 0),
        new Look("Ink",       0x101010, 0x101010, 0xFFFFFF, 5, 0), new Look("Frost",     0xFFFFFF, 0xBFE3FF, 0xFFFFFF, 4, 0),
    };

    static void WearLook(Look l) { textRgb = l.Text; accentRgb = l.Accent; backRgb = l.Back; background = l.Strength; font = l.Font; }

    static Size LogicalSize
    {
        get
        {
            switch (style)
            {
                case Glass: return new Size(250, showDate ? 124 : 96);
                case Minimal: return new Size(260, showDate ? 116 : 90);
                case Flip: return new Size(seconds ? 304 : 200, 110);
                case Words: return new Size(250, 150);
                case Bars: return new Size(250, seconds ? 124 : 92);
                case Binary: return new Size(seconds ? 220 : 152, 138);
                case Matrix: return new Size(262, seconds ? 117 : 99);
                case Segment: return new Size(seconds || !h24 ? 284 : 236, 112);
                case Stack: return new Size(196, 196);
                case Pill: return new Size(showDate ? 280 : !h24 ? 172 : seconds ? 148 : 120, 56);
                case SunArc: return new Size(240, 136);
                default: return new Size(200, 200);
            }
        }
    }

    // ---------------------------------------------------------------- animation
    static readonly string[] Effects = { "None", "Fade", "Slide", "Drop", "Zoom", "Flip" };
    const int Fade = 1, Slide = 2, Drop = 3, Zoom = 4, Turn = 5;
    const int Span = 350;                                            // ms an effect lasts after each change
    static int effect;
    static bool smooth, motion = true;                               // motion: false in battery saver / reduced motion
    static float phase = 1, ease = 1;                                // 0 = just changed, 1 = settled

    static bool TicksEverySecond { get { return seconds && style != Words; } }

    static bool Glides { get { return smooth && motion && seconds && (style == Analog || style == Rings || style == Orbit || style == Bars || style == Wave); } }

    static int DelayToNextTick(DateTime t, bool everySecond)
    {
        // +15 ms so the timer lands just after the boundary, not just before it
        return (everySecond ? 1000 : (60 - t.Second) * 1000) - t.Millisecond + 15;
    }

    // Frames are drawn only while something is moving; otherwise sleep until the display changes.
    static int NextDelay(DateTime t)
    {
        if (Glides) return 45;
        bool changing = TicksEverySecond || t.Second == 0;
        if (effect > 0 && motion && changing && t.Millisecond < Span) return 25;
        return DelayToNextTick(t, TicksEverySecond);
    }

    // Seconds including any movement between ticks.
    static double SecondsNow(DateTime t)
    {
        if (smooth && motion) return t.Second + t.Millisecond / 1000.0;
        return phase < 1 ? (t.Second + 59) % 60 + ease : t.Second;
    }

    // ---------------------------------------------------------------- colours and text
    static Graphics g;
    static Color ink, dim, card, tile, accent;
    static readonly Dictionary<string, Font> fonts = new Dictionary<string, Font>();
    static readonly StringFormat typo = new StringFormat(StringFormat.GenericTypographic)
        { FormatFlags = StringFormat.GenericTypographic.FormatFlags | StringFormatFlags.NoWrap };

    static int SwapRgb(int c) { return (c & 0xFF) << 16 | c & 0xFF00 | c >> 16 & 0xFF; } // RGB <-> Win32 BGR

    static Color Rgb(int alpha, int rgb) { return Color.FromArgb(alpha, Color.FromArgb(rgb)); }

    static Color Faded(Color c, float by) { return Color.FromArgb((int)(c.A * by), c); }

    static void PickColors()
    {
        bool dark = theme == 0;
        ink = Rgb(255, textRgb >= 0 ? textRgb : dark ? 0xFFFFFF : 0x181A1E);
        dim = Color.FromArgb(178, ink);
        int strength = BackAlpha[background];
        card = Rgb(strength >= 0 ? strength : dark ? 166 : 191, backRgb >= 0 ? backRgb : dark ? 0x121418 : 0xF8F8F6);
        tile = Rgb(strength >= 0 ? strength : 255, backRgb >= 0 ? backRgb : dark ? 0x1C1E22 : 0xF6F6F3);
        accent = accentRgb >= 0 ? Rgb(255, accentRgb) : WindowsAccent(ink);
    }

    // The Windows accent colour, mixed towards the text colour so it stays readable.
    static Color WindowsAccent(Color towards)
    {
        int abgr = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\Accent", "AccentColorMenu", null) as int? ?? 0xD47800;
        Func<int, int, int> mix = (a, b) => (a * 65 + b * 35) / 100;
        return Color.FromArgb(mix(abgr & 255, towards.R), mix(abgr >> 8 & 255, towards.G), mix(abgr >> 16 & 255, towards.B));
    }

    static void SetQuality(float scale)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.TextRenderingHint = TextRenderingHint.AntiAlias;
        g.ScaleTransform(scale, scale);
    }

    static Font GetFont(string face, float px)
    {
        if (font > 0) { face = Fonts[font]; px *= FontScale[font]; }
        Font f;
        string id = face + px;
        if (!fonts.TryGetValue(id, out f)) fonts[id] = f = new Font(face, px, FontStyle.Regular, GraphicsUnit.Pixel);
        return f;
    }

    static float Width(string s, string face, float px) { return g.MeasureString(s, GetFont(face, px), PointF.Empty, typo).Width; }

    // Draws one line of text on a baseline. align: 0 left, 0.5 centre, 1 right.
    static void Text(string s, string face, float px, Color c, float x, float baseline, float align)
    {
        if (s == "") return;
        Font f = GetFont(face, px);
        if (align > 0) x -= Width(s, face, px) * align;
        float ascent = f.Size * f.FontFamily.GetCellAscent(FontStyle.Regular) / f.FontFamily.GetEmHeight(FontStyle.Regular);
        using (Brush b = new SolidBrush(c)) g.DrawString(s, f, b, x, baseline - ascent, typo);
    }

    static void ShadowText(string s, string face, float px, Color c, float x, float baseline, float align)
    {
        Color shadow = Faded(ink.GetBrightness() > 0.5f ? Color.Black : Color.White, c.A / 255f);
        Text(s, face, px, Faded(shadow, 0.16f), x, baseline + 3, align);
        Text(s, face, px, Faded(shadow, 0.43f), x, baseline + 1.2f, align);
        Text(s, face, px, c, x, baseline, align);
    }

    // Text that animates from its old value: only the characters that changed move.
    static void Live(string s, string old, string face, float px, Color c, float x, float baseline, float align, bool shadow = false)
    {
        Action<string, Color, float> draw = (part, col, at) => { if (shadow) ShadowText(part, face, px, col, at, baseline, 0); else Text(part, face, px, col, at, baseline, 0); };
        x -= Width(s, face, px) * align;
        if (phase >= 1 || s == old) { draw(s, c, x); return; }
        if (s.Length != old.Length) { Swap(s, old, face, px, c, x, baseline, draw); return; }
        for (int i = 0; i < s.Length; i++)
        {
            float at = i == 0 ? x : x + Width(s.Substring(0, i), face, px);
            if (s[i] == old[i]) draw(s.Substring(i, 1), c, at);
            else Swap(s.Substring(i, 1), old.Substring(i, 1), face, px, c, at, baseline, draw);
        }
    }

    static void Swap(string now, string old, string face, float px, Color c, float x, float baseline, Action<string, Color, float> draw)
    {
        float cx = x + Width(now, face, px) / 2, cy = baseline - px * 0.36f;
        Action<string, float, float, float, float> put = (s, alpha, dy, sx, sy) =>
        {
            if (alpha <= 0 || sy <= 0.01f) return;
            GraphicsState keep = g.Save();
            g.TranslateTransform(cx, cy + dy);
            g.ScaleTransform(sx, sy);
            g.TranslateTransform(-cx, -cy);
            draw(s, Faded(c, Math.Min(1, alpha)), x);
            g.Restore(keep);
        };
        float gone = 1 - ease;
        switch (effect)
        {
            case Slide: put(old, gone, -0.45f * px * ease, 1, 1); put(now, ease, 0.45f * px * gone, 1, 1); break;
            case Drop:
                float u = phase - 1, bounce = 1 + 2.7f * u * u * u + 1.7f * u * u;      // ease-out with a small overshoot
                put(old, gone, 0.3f * px * ease, 1, 1); put(now, phase * 2, -0.5f * px * (1 - bounce), 1, 1); break;
            case Zoom: put(old, gone, 0, 1 + 0.5f * ease, 1 + 0.5f * ease); put(now, ease, 0, 0.5f + 0.5f * ease, 0.5f + 0.5f * ease); break;
            case Turn: if (phase < 0.5f) put(old, 1, 0, 1, 1 - 2 * phase); else put(now, 1, 0, 1, 2 * phase - 1); break;
            default: put(old, gone, 0, 1, 1); put(now, ease, 0, 1, 1); break;
        }
    }

    // ---------------------------------------------------------------- shapes
    static void RoundRect(Color fill, float x, float y, float w, float h, float r)
    {
        using (GraphicsPath p = new GraphicsPath())
        using (Brush b = new SolidBrush(fill))
        {
            p.AddArc(x, y, 2 * r, 2 * r, 180, 90);
            p.AddArc(x + w - 2 * r, y, 2 * r, 2 * r, 270, 90);
            p.AddArc(x + w - 2 * r, y + h - 2 * r, 2 * r, 2 * r, 0, 90);
            p.AddArc(x, y + h - 2 * r, 2 * r, 2 * r, 90, 90);
            p.CloseFigure();
            g.FillPath(b, p);
        }
    }

    static void Card(float r) { Size s = LogicalSize; RoundRect(card, 0, 0, s.Width, s.Height, r); }

    static void Disc(Color c, float cx, float cy, float r)
    {
        using (Brush b = new SolidBrush(c)) g.FillEllipse(b, cx - r, cy - r, 2 * r, 2 * r);
    }

    static void Line(Color c, float width, LineCap cap, float x1, float y1, float x2, float y2)
    {
        using (Pen p = new Pen(c, width) { StartCap = cap, EndCap = cap }) g.DrawLine(p, x1, y1, x2, y2);
    }

    static PointF OnDial(double degrees, float r)
    {
        double a = degrees * Math.PI / 180;
        return new PointF(100 + (float)Math.Sin(a) * r, 100 - (float)Math.Cos(a) * r);
    }

    // Radial line on the 200x200 dial, from radius r1 to r2 (r1 may be negative for a hand's tail).
    static void Radial(Color c, float width, double degrees, float r1, float r2)
    {
        PointF a = OnDial(degrees, r1), b = OnDial(degrees, r2);
        Line(c, width, LineCap.Round, a.X, a.Y, b.X, b.Y);
    }

    static void Arc(Color c, float width, float cx, float cy, float r, float start, float sweep)
    {
        if (sweep <= 0) return;
        using (Pen p = new Pen(c, width) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawArc(p, cx - r, cy - r, 2 * r, 2 * r, start, sweep);
    }

    static void Ring(Color c, float r, double fraction)
    {
        using (Pen p = new Pen(Color.FromArgb(36, ink), 7)) g.DrawEllipse(p, 100 - r, 100 - r, 2 * r, 2 * r);
        Arc(c, 7, 100, 100, r, -90, (float)(360 * fraction));
    }

    static void Planet(Color c, float orbit, float size, double turn)
    {
        using (Pen p = new Pen(Color.FromArgb(50, ink), 1.2f)) g.DrawEllipse(p, 100 - orbit, 100 - orbit, 2 * orbit, 2 * orbit);
        PointF at = OnDial(turn * 360, orbit);
        Disc(c, at.X, at.Y, size);
    }

    static void Bar(string now, string old, Color c, float y, double fraction)
    {
        Live(now, old, "Segoe UI Semibold", 22, ink, 20, y + 8, 0);
        RoundRect(Color.FromArgb(40, ink), 62, y - 4, 168, 8, 4);
        float w = (float)(168 * fraction);
        if (w >= 8) RoundRect(c, 62, y - 4, w, 8, 4); else if (w > 0) Disc(c, 66, y, 4);
    }

    // A lamp that is on, off, or fading between the two.
    static Color Lamp(Color c, int off, bool on, bool was) { return Color.FromArgb((int)(off + (255 - off) * (on == was ? (on ? 1 : 0) : on ? ease : 1 - ease)), c); }

    static readonly byte[][] Dots5x7 =
    {
        new byte[] { 14, 17, 19, 21, 25, 17, 14 }, new byte[] { 4, 12, 4, 4, 4, 4, 14 }, new byte[] { 14, 17, 1, 2, 4, 8, 31 },
        new byte[] { 31, 2, 4, 2, 1, 17, 14 }, new byte[] { 2, 6, 10, 18, 31, 2, 2 }, new byte[] { 31, 16, 30, 1, 1, 17, 14 },
        new byte[] { 6, 8, 16, 30, 17, 17, 14 }, new byte[] { 31, 1, 2, 4, 8, 8, 8 }, new byte[] { 14, 17, 17, 14, 17, 17, 14 },
        new byte[] { 14, 17, 17, 15, 1, 2, 12 },
    };
    static readonly int[] Segments = { 0x3F, 0x06, 0x5B, 0x4F, 0x66, 0x6D, 0x7D, 0x07, 0x7F, 0x6F };     // bits: top, then clockwise, then middle

    static void SevenSegment(char now, char old, float x, float y, float k, Color c)
    {
        int on = now == ' ' ? 0 : Segments[now - '0'], was = old == ' ' ? 0 : Segments[old - '0'];
        float w = 34 * k, h = 32 * k, gap = 4.5f * k;
        float[][] s = { new[] { 0, 0, w, 0 }, new[] { w, 0, w, h }, new[] { w, h, w, 2 * h }, new[] { 0, 2 * h, w, 2 * h }, new[] { 0, h, 0, 2 * h }, new[] { 0, 0, 0, h }, new[] { 0, h, w, h } };
        for (int i = 0; i < 7; i++)
        {
            float gx = s[i][0] == s[i][2] ? 0 : gap, gy = gx == 0 ? gap : 0;
            Line(Lamp(c, 20, (on >> i & 1) == 1, (was >> i & 1) == 1), 7 * k, LineCap.Triangle, x + s[i][0] + gx, y + s[i][1] + gy, x + s[i][2] - gx, y + s[i][3] - gy);
        }
    }

    // Liquid inside the disc. turns is a whole number per minute so the wave has no seam.
    static void Liquid(Color c, double level, double sec, int turns, double shift)
    {
        const float R = 99;
        List<PointF> top = new List<PointF>(), bottom = new List<PointF>();
        for (float x = -R; x <= R; x += 3)
        {
            double edge = Math.Sqrt(R * R - x * x);
            double y = R - 2 * R * level + 5 * Math.Sin(x * 0.045 + shift + sec * turns * Math.PI / 30);
            top.Add(new PointF(100 + x, 100 + (float)Math.Max(-edge, Math.Min(edge, y))));
            bottom.Add(new PointF(100 + x, 100 + (float)edge));
        }
        bottom.Reverse();
        top.AddRange(bottom);
        using (Brush b = new SolidBrush(c)) g.FillPolygon(b, top.ToArray());
    }

    // The app icon, used for the tray and (through the build) for the exe.
    static Bitmap DrawIcon(int n)
    {
        Bitmap b = new Bitmap(n, n);
        using (Graphics ig = Graphics.FromImage(b))
        using (Pen rim = new Pen(Color.White, n / 9f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
        using (Brush face = new SolidBrush(Color.FromArgb(28, 30, 34)))
        {
            ig.SmoothingMode = SmoothingMode.AntiAlias;
            float c = n / 2f, r = n * 0.42f;
            ig.FillEllipse(face, c - r, c - r, 2 * r, 2 * r);
            ig.DrawEllipse(rim, c - r, c - r, 2 * r, 2 * r);
            ig.DrawLines(rim, new[] { new PointF(c, c - r * 0.6f), new PointF(c, c), new PointF(c + r * 0.5f, c) });
        }
        return b;
    }

    // ---------------------------------------------------------------- the clock face
    static string Hour(DateTime t) { return h24 ? t.ToString("HH") : ((t.Hour + 11) % 12 + 1).ToString(); }

    static void Paint(DateTime t)
    {
        phase = effect > 0 && motion ? Math.Min(1f, t.Millisecond / (float)Span) : 1;
        ease = 1 - (1 - phase) * (1 - phase) * (1 - phase);
        // Alpha 2 is invisible, but lets the mouse grab the gaps between glyphs.
        g.Clear(Color.FromArgb(2, 0, 0, 0));

        DateTime was = t.AddSeconds(-1);                             // what the clock showed before this change
        string hh = Hour(t), mm = t.ToString("mm"), ss = t.ToString("ss");
        string hh0 = Hour(was), mm0 = was.ToString("mm"), ss0 = was.ToString("ss");
        string time = hh + ":" + mm, time0 = hh0 + ":" + mm0;
        string half = h24 ? "" : t.Hour < 12 ? "AM" : "PM";
        string date = t.ToString("dddd, ") + t.ToString("M"), shortDate = showDate ? t.ToString("ddd d") : "";
        double sec = SecondsNow(t), min = t.Minute + (seconds ? t.Second / 60.0 : 0), hour = t.Hour + t.Minute / 60.0;
        const string Light = "Segoe UI Light", Semi = "Segoe UI Semibold", Normal = "Segoe UI";

        switch (style)
        {
            case Glass:
                Card(18);
                Live(time, time0, Light, 66, ink, 20, 72, 0);
                Text(half, Semi, 15, dim, 230, 42, 1);
                if (seconds) Live(ss, ss0, Normal, 24, accent, 230, 72, 1);
                if (showDate) Text(date, Normal, 15, dim, 22, 103, 0);
                break;

            case Minimal:
                Live(time, time0, Semi, 76, ink, 130, 72, 0.5f, true);
                ShadowText(half, Semi, 15, ink, 224, 40, 0);
                if (seconds) Live(ss, ss0, Normal, 24, ink, 224, 72, 0, true);
                if (showDate) ShadowText(date, Normal, 16, ink, 130, 100, 0.5f);
                break;

            case Analog:
                Disc(card, 100, 100, 99);
                for (int i = 0; i < 12; i++)
                    Radial(i % 3 == 0 ? ink : dim, i % 3 == 0 ? 3 : 1.5f, i * 30, i % 3 == 0 ? 80 : 85, 90);
                if (showDate) Text(t.Day.ToString(), Semi, 15, dim, 100, 152, 0.5f);
                Radial(ink, 6, hour * 30, 0, 48);
                Radial(ink, 4, min * 6, 0, 74);
                if (seconds) Radial(accent, 1.8f, sec * 6, -16, 82);
                Disc(seconds ? accent : ink, 100, 100, 5);
                break;

            case Rings:
                Disc(card, 100, 100, 99);
                if (seconds) Ring(accent, 91, sec / 60);
                Ring(ink, 80, min / 60);
                Ring(dim, 69, hour % 12 / 12);
                Live(time, time0, Semi, 34, ink, 100, 108, 0.5f);
                Text((shortDate + "  " + half).Trim(), Normal, 13, dim, 100, 129, 0.5f);
                break;

            case Flip:
                for (int i = 0; i < (seconds ? 3 : 2); i++)
                {
                    float x = i * 104;
                    RoundRect(tile, x, 0, 96, 110, 12);
                    Live(i == 0 ? hh : i == 1 ? mm : ss, i == 0 ? hh0 : i == 1 ? mm0 : ss0, Semi, 72, i == 2 ? accent : ink, x + 48, 81, 0.5f);
                    if (i == 0) Text(half, Semi, 11, dim, x + 9, 102, 0);
                }
                g.CompositingMode = CompositingMode.SourceCopy;
                using (Brush cut = new SolidBrush(Color.FromArgb(2, 0, 0, 0))) g.FillRectangle(cut, 0, 54, 304, 2);
                g.CompositingMode = CompositingMode.SourceOver;
                break;

            case Words:
                string[] lines = InWords(t.Hour, t.Minute), before = InWords(was.Hour, was.Minute);
                for (int i = 0; i < lines.Length; i++)
                    Live(lines[i], i < before.Length ? before[i] : "", i == 1 ? Light : Semi, 44, ink, 4, 42 + i * 46, 0, true);
                break;

            case Orbit:
                Disc(card, 100, 100, 99);
                if (seconds) Planet(accent, 88, 5, sec / 60);
                Planet(ink, 71, 7, min / 60);
                Planet(dim, 53, 9, hour / 12);
                Live(time, time0, Semi, 27, ink, 100, 106, 0.5f);
                Text(half != "" ? half : shortDate, Normal, 11.5f, dim, 100, 123, 0.5f);
                break;

            case Bars:
                Card(18);
                Bar(hh, hh0, ink, 30, (h24 ? hour / 24 : hour % 12 / 12));
                Text(half, Semi, 11, dim, 230, 21, 1);
                Bar(mm, mm0, dim, 62, min / 60);
                if (seconds) Bar(ss, ss0, accent, 94, sec / 60);
                break;

            case Binary:
                Card(18);
                string digits = hh.PadLeft(2, '0') + mm + ss, digits0 = hh0.PadLeft(2, '0') + mm0 + ss0;
                for (int i = 0; i < (seconds ? 6 : 4); i++)
                {
                    float x = 28 + i * 28 + i / 2 * 12;
                    for (int row = 0; row < 4; row++)
                        Disc(Lamp(i > 3 ? accent : ink, 34, (digits[i] - '0' >> 3 - row & 1) == 1, (digits0[i] - '0' >> 3 - row & 1) == 1), x, 24 + row * 25, 9);
                    Text(digits.Substring(i, 1), Normal, 13, dim, x, 126, 0.5f);
                }
                break;

            case Matrix:
                Card(12);
                string shown = hh.PadLeft(2) + mm, shown0 = hh0.PadLeft(2) + mm0;
                for (int i = 0; i < 4; i++)
                    for (int row = 0; row < 7; row++)
                        for (int col = 0; col < 5; col++)
                        {
                            Func<char, bool> lit = d => d != ' ' && (Dots5x7[d - '0'][row] >> 4 - col & 1) == 1;
                            Disc(Lamp(ink, 26, lit(shown[i]), lit(shown0[i])), 22.5f + (i * 6 + i / 2 * 2 + col) * 9, 22.5f + row * 9, 3.7f);
                        }
                Disc(ink, 130.5f, 40.5f, 3.7f);
                Disc(ink, 130.5f, 58.5f, 3.7f);
                if (seconds)
                    for (int i = 0; i < 25; i++) Disc(Lamp(accent, 26, i < t.Second * 25 / 59, i < was.Second * 25 / 59), 22.5f + i * 9, 98, 2.6f);
                break;

            case Segment:
                Card(12);
                string led = hh.PadLeft(2) + mm + ss, led0 = hh0.PadLeft(2) + mm0 + ss0;
                float[] at = { 22, 70, 132, 180 };
                for (int i = 0; i < 4; i++) SevenSegment(led[i], led0[i], at[i], 24, 1, ink);
                Disc(ink, 118, 42, 3.6f);
                Disc(ink, 118, 70, 3.6f);
                if (seconds) for (int i = 0; i < 2; i++) SevenSegment(led[4 + i], led0[4 + i], 230 + i * 21, 60, 0.42f, accent);
                Text(half, Semi, 13, dim, 230, 34, 0);
                break;

            case Stack:
                Card(20);
                Live(hh, hh0, Semi, 98, ink, 130, 90, 1);
                Live(mm, mm0, Semi, 98, accent, 130, 174, 1);
                Text(half, Semi, 14, dim, 144, 33, 0);
                if (seconds) Live(ss, ss0, Normal, 22, ink, 144, 90, 0);
                if (showDate) { Text(t.ToString("ddd"), Normal, 14, dim, 144, 154, 0); Text(t.Day.ToString(), Semi, 18, ink, 144, 174, 0); }
                break;

            case Wave:
                Disc(card, 100, 100, 99);
                Liquid(Color.FromArgb(45, accent), min / 60, sec, 12, 2);
                Liquid(Color.FromArgb(70, accent), min / 60, sec, -9, 0);
                Live(time, time0, Semi, 48, ink, 100, 112, 0.5f, true);
                ShadowText((shortDate + "  " + half).Trim(), Normal, 14, ink, 100, 138, 0.5f);
                break;

            case Pill:
                Card(28);
                Live(time, time0, Semi, 28, ink, 24, 38, 0);
                if (seconds) Live(ss, ss0, Normal, 17, accent, 104, 38, 0);
                Text(half, Semi, 11, dim, 130, 38, 0);
                if (showDate) Text(t.ToString("ddd, MMM d"), Normal, 14, dim, 258, 37, 1);
                break;

            case SunArc:
                Card(18);
                float sweep = (float)(hour / 24 * 180);
                Arc(Color.FromArgb(44, ink), 6, 120, 104, 82, 180, 180);
                Arc(accent, 6, 120, 104, 82, 180, sweep);
                double sun = (180 + sweep) * Math.PI / 180;
                Disc(accent, 120 + 82 * (float)Math.Cos(sun), 104 + 82 * (float)Math.Sin(sun), 9);
                Live(time, time0, Semi, 40, ink, 120, 98, 0.5f);
                if (seconds) Live(ss, ss0, Normal, 15, accent, 120, 58, 0.5f);
                Text((shortDate + "  " + half).Trim(), Normal, 13, dim, 120, 121, 0.5f);
                break;
        }
    }
}
