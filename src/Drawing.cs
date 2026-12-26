using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using Microsoft.Win32;

// How a clock is drawn: colours, text, animation and the 15 classic designs. The other designs are in src\Designs. Shared by the clock, the main window and the build check.
static partial class DeskClock
{
    const int Glass = 0, Minimal = 1, Analog = 2, Rings = 3, Flip = 4, Words = 5,
              Orbit = 6, Bars = 7, Binary = 8, Matrix = 9, Segment = 10, Stack = 11, Wave = 12, Pill = 13, SunArc = 14;

    // A look is a set of colours that can be put on any design.
    struct Look
    {
        public string Name; public int Text, Accent, Back, Strength;
        public Look(string name, int text, int accent, int back, int strength)
        { Name = name; Text = text; Accent = accent; Back = back; Strength = strength; }
    }

    static readonly Look[] Looks =
    {
        new Look("Dark",      0xFFFFFF, 0x7AB8FF, 0x121418, 1), new Look("Light",     0x181A1E, 0x1668B8, 0xF8F8F6, 1),
        new Look("Midnight",  0xFFFFFF, 0x5AA9FF, 0x0F1B2D, 2), new Look("Paper",     0x2B2622, 0xB5432A, 0xF4EFE4, 1),
        new Look("Ember",     0xFFE3C2, 0xFF6B35, 0x2A1712, 1), new Look("Forest",    0xE6F0DC, 0x8BC34A, 0x17291C, 2),
        new Look("Terminal",  0x7CFF8A, 0xC8FFCE, 0x07120A, 1), new Look("Amber",     0xFFB52E, 0xFFE0A3, 0x1A1003, 1),
        new Look("Slate",     0xE8EDF2, 0x9FB4C7, 0x2C3640, 2), new Look("Rose",      0xFFF0F3, 0xFF7A9C, 0x4A1D2C, 2),
        new Look("Linen",     0x3A3A38, 0x5F7340, 0xEDE8DD, 1), new Look("Arctic",    0x123047, 0x1777B5, 0xE6F3FA, 2),
        new Look("Blueprint", 0xDCEBFF, 0xFFD54A, 0x163E73, 1), new Look("Newsprint", 0x111111, 0xC62828, 0xF2F0EA, 1),
        new Look("Carbon",    0xF2F2F2, 0xFF4B4B, 0x141414, 1), new Look("Mint",      0x0F3D33, 0x0C7F61, 0xDDF5EC, 1),
        new Look("Desert",    0x4A2C17, 0x94480A, 0xF0D9B5, 1), new Look("Ocean",     0xDFF9FF, 0x29C7D6, 0x08313F, 2),
        new Look("Plum",      0xF7E9FF, 0xE0A1FF, 0x34183F, 1), new Look("Gold",      0xF3D27A, 0xFFF1C4, 0x1C1810, 1),
        new Look("Chalk",     0xF5F5F0, 0xFFD180, 0x2F4A3E, 1), new Look("Sketch",    0x2E2E2E, 0x3366CC, 0xFFFFFF, 1),
        new Look("Notebook",  0x1D2B53, 0xD7263D, 0xFFFBEA, 1), new Look("Ghost",     0xFFFFFF, 0xFFFFFF, 0x000000, 5),
        new Look("Ink",       0x101010, 0x101010, 0xFFFFFF, 5), new Look("Frost",     0xFFFFFF, 0xBFE3FF, 0xFFFFFF, 4),
    };

    static readonly Look Plain = new Look("Original", -1, -1, -1, 0);  // the colours a design was made with

    static void WearLook(Look l) { textRgb = l.Text; accentRgb = l.Accent; backRgb = l.Back; background = l.Strength; theme = 0; }

    // A newly picked design starts out exactly as it was made. Someone who wants no animations keeps it that way.
    static void WearDesign(int n)
    {
        style = n;
        WearLook(Plain);
        font = 0;
        if (effectChoice != 0) effectChoice = Own;
    }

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
                default: return style > SunArc ? new Size(Faces[style].W, Faces[style].H) : new Size(200, 200);
            }
        }
    }

    // ---------------------------------------------------------------- animation
    static readonly string[] Effects = { "None", "Fade", "Slide", "Drop", "Zoom", "Flip", "Roll", "Spin", "Swing", "Bounce", "Wipe", "Ghost", "Glitch", "Type" };
    const int Fade = 1, Slide = 2, Drop = 3, Zoom = 4, Turn = 5, Roll = 6, Spin = 7, Swing = 8, Bounce = 9, Wipe = 10, Ghost = 11, Glitch = 12, Typed = 13;
    const int Own = 99;                                              // use the effect the design was made with
    const int Span = 350;                                            // ms an effect lasts after each change
    static int effect, effectChoice = Own;
    static bool smooth, motion = true;                               // motion: false in battery saver / reduced motion
    static float phase = 1, ease = 1;                                // 0 = just changed, 1 = settled

    static bool TicksEverySecond { get { return seconds && ticks; } }

    static bool Glides { get { return smooth && motion && seconds && flows; } }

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

    // The user's own choices first, then what the design was made with; the classic designs follow the dark or light theme.
    static void PickColors()
    {
        bool dark = theme == 0;
        Face f = Faces[style];
        ink = Rgb(255, textRgb >= 0 ? textRgb : f.Ink >= 0 ? f.Ink : dark ? 0xFFFFFF : 0x181A1E);
        dim = Color.FromArgb(178, ink);
        int strength = BackAlpha[background] >= 0 ? BackAlpha[background] : f.Alpha;
        int back = backRgb >= 0 ? backRgb : f.Back;
        card = Rgb(strength >= 0 ? strength : dark ? 166 : 191, back >= 0 ? back : dark ? 0x121418 : 0xF8F8F6);
        tile = Rgb(strength >= 0 ? strength : 255, back >= 0 ? back : dark ? 0x1C1E22 : 0xF6F6F3);
        accent = accentRgb >= 0 ? Rgb(255, accentRgb) : f.Accent >= 0 ? Rgb(255, f.Accent) : WindowsAccent(ink);
        effect = effectChoice == Own ? f.Effect : effectChoice;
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
        Font f;
        string id = face + px + "|" + font;
        if (fonts.TryGetValue(id, out f)) return f;
        FontStyle look = face.EndsWith("*") ? FontStyle.Bold : face.EndsWith("/") ? FontStyle.Italic : FontStyle.Regular;
        if (font > 0) { face = Fonts[font]; px *= FontScale[font]; }
        fonts[id] = f = new Font(face.TrimEnd('*', '/'), px, look, GraphicsUnit.Pixel);
        return f;
    }

    // Resize frame and corner handles, shown while the mouse is over the clock. Same thickness at every clock size,
    // light with a dark edge so it shows on any wallpaper.
    static void DrawFrame(float unit, Size size)
    {
        GraphicsState keep = g.Save();
        g.ResetTransform();
        g.PixelOffsetMode = PixelOffsetMode.Half;
        float knob = 8 * unit, half = knob / 2 + unit, w = size.Width - 2 * half, h = size.Height - 2 * half;
        using (Pen dark = new Pen(Color.FromArgb(120, 0, 0, 0), 3 * unit))
        using (Pen light = new Pen(Color.FromArgb(230, 255, 255, 255), unit))
        {
            g.DrawRectangle(dark, half, half, w, h);
            g.DrawRectangle(light, half, half, w, h);
            for (int i = 0; i < 4; i++)
            {
                RectangleF at = new RectangleF(half + (i & 1) * w - knob / 2, half + (i >> 1) * h - knob / 2, knob, knob);
                g.FillEllipse(Brushes.White, at);
                g.DrawEllipse(dark, at.X, at.Y, knob, knob);
                g.FillEllipse(Brushes.White, at);
            }
        }
        g.Restore(keep);
    }

    static float Width(string s, string face, float px) { return g.MeasureString(s, GetFont(face, px), PointF.Empty, typo).Width; }

    // Draws one line of text on a baseline. align: 0 left, 0.5 centre, 1 right.
    static void Text(string s, string face, float px, Color c, float x, float baseline, float align)
    {
        if (s == "") return;
        Font f = GetFont(face, px);
        if (align > 0) x -= Width(s, face, px) * align;
        float ascent = f.Size * f.FontFamily.GetCellAscent(f.Style) / f.FontFamily.GetEmHeight(f.Style);
        using (Brush b = new SolidBrush(c)) g.DrawString(s, f, b, x, baseline - ascent, typo);
    }

    static void ShadowText(string s, string face, float px, Color c, float x, float baseline, float align)
    {
        Color shadow = Faded(ink.GetBrightness() > 0.5f ? Color.Black : Color.White, c.A / 255f);
        Text(s, face, px, Faded(shadow, 0.16f), x, baseline + 3, align);
        Text(s, face, px, Faded(shadow, 0.43f), x, baseline + 1.2f, align);
        Text(s, face, px, c, x, baseline, align);
    }

    // A clock dragged wider or taller than its natural shape keeps its contents in proportion and spreads them over the
    // extra room: ex wide, ey high, in the layout's own units. W and H are the whole canvas.
    static float ex, ey, W, H, track;                                // track: extra space between letters

    static void MeasureCanvas()
    {
        Size s = LogicalSize;
        float unit = Math.Min(scale, scaleY);
        W = s.Width * (scale / unit); H = s.Height * (scaleY / unit);
        ex = W - s.Width; ey = H - s.Height;
    }

    static void Live(string s, string old, string face, float px, Color c, float x, float baseline, float align, bool shadow = false)
    {
        Run(s, old, t => Width(t, face, px), px, c, x, baseline, align, (part, col, at) => { if (shadow) ShadowText(part, face, px, col, at, baseline, 0); else Text(part, face, px, col, at, baseline, 0); });
    }

    // Text that animates from its old value: only the characters that changed move. one draws a piece of it at an x.
    static void Run(string s, string old, Func<string, float> width, float px, Color c, float x, float baseline, float align, Action<string, Color, float> one)
    {
        float space = track;
        Action<string, Color, float> draw = space == 0 ? one : (part, col, at) =>
        {
            for (int i = 0; i < part.Length; i++) one(part.Substring(i, 1), col, at + i * space + (i == 0 ? 0 : width(part.Substring(0, i))));
        };
        if (align > 0) x -= (width(s) + space * (s.Length - 1)) * align;
        if (phase >= 1 || s == old) { draw(s, c, x); return; }
        if (s.Length != old.Length) { Swap(s, old, width(s), px, c, x, baseline, draw); return; }
        for (int i = 0; i < s.Length; i++)
        {
            float at = i == 0 ? x : x + i * space + width(s.Substring(0, i));
            if (s[i] == old[i]) draw(s.Substring(i, 1), c, at);
            else Swap(s.Substring(i, 1), old.Substring(i, 1), width(s.Substring(i, 1)), px, c, at, baseline, draw);
        }
    }

    static void Swap(string now, string old, float wide, float px, Color c, float x, float baseline, Action<string, Color, float> draw)
    {
        float cx = x + wide / 2, cy = baseline - px * 0.36f;
        Action<string, float, float, float, float, float, float> turned = (s, alpha, dx, dy, sx, sy, turn) =>
        {
            if (alpha <= 0 || Math.Abs(sy) <= 0.01f || Math.Abs(sx) <= 0.01f || s == "") return;
            GraphicsState keep = g.Save();
            g.TranslateTransform(cx + dx, cy + dy);
            if (turn != 0) g.RotateTransform(turn);
            g.ScaleTransform(sx, sy);
            g.TranslateTransform(-cx, -cy);
            draw(s, Faded(c, Math.Min(1, alpha)), x);
            g.Restore(keep);
        };
        Action<string, float, float, float, float> put = (s, alpha, dy, sx, sy) => turned(s, alpha, 0, dy, sx, sy, 0);
        float gone = 1 - ease;
        switch (effect)
        {
            case Slide: put(old, gone, -0.45f * px * ease, 1, 1); put(now, ease, 0.45f * px * gone, 1, 1); break;
            case Drop:
                float u = phase - 1, bounce = 1 + 2.7f * u * u * u + 1.7f * u * u;      // ease-out with a small overshoot
                put(old, gone, 0.3f * px * ease, 1, 1); put(now, phase * 2, -0.5f * px * (1 - bounce), 1, 1); break;
            case Zoom: put(old, gone, 0, 1 + 0.5f * ease, 1 + 0.5f * ease); put(now, ease, 0, 0.5f + 0.5f * ease, 0.5f + 0.5f * ease); break;
            case Turn: if (phase < 0.5f) put(old, 1, 0, 1, 1 - 2 * phase); else put(now, 1, 0, 1, 2 * phase - 1); break;
            case Roll: put(old, 1, -0.4f * px * ease, 1, gone); put(now, 1, 0.4f * px * gone, 1, ease); break;
            case Spin: turned(old, gone, 0, 0, gone, gone, 200 * ease); turned(now, ease, 0, 0, ease, ease, -200 * gone); break;
            case Swing: put(old, 1 - phase * 3, 0, 1, 1); turned(now, phase * 3, 0, 0, 1, 1, 38 * (1 - phase) * (float)Math.Cos(phase * 9)); break;
            case Bounce: put(old, 1 - phase * 4, 0, 1, 1); float jelly = 0.45f * (1 - phase) * (float)Math.Cos(phase * 11); put(now, phase * 4, 0, 1 + jelly, 1 - jelly); break;
            case Ghost: put(old, gone * 0.7f, 0, 1, 1); for (int i = -1; i < 2; i++) turned(now, (i == 0 ? 1 : 0.45f) * ease, i * 0.5f * px * gone, 0, 1, 1, 0); break;
            case Typed: if (phase < 0.45f) { using (Brush b = new SolidBrush(c)) g.FillRectangle(b, x, baseline - px * 0.72f, wide * 0.85f, px * 0.74f); } else put(now, 1, 0, 1, 1); break;
            case Glitch:
                float jump = (float)Math.Sin(phase * 47) * px * 0.22f * (1 - phase);
                turned(phase < 0.3f ? old : now, 0.5f, -jump, 0, 1.15f, 1, 0); turned(now, 0.5f, jump, 0, 1, 0.8f, 0); put(now, phase * 2, 0, 1, 1); break;
            case Wipe:
                foreach (bool top in new[] { true, false })
                {
                    GraphicsState keep = g.Save();
                    float edge = baseline - px * 0.85f + px * 1.1f * ease;
                    g.SetClip(new RectangleF(x - px, top ? baseline - 2 * px : edge, wide + 2 * px, top ? edge - baseline + 2 * px : 2 * px), CombineMode.Intersect);
                    put(top ? now : old, 1, 0, 1, 1);
                    g.Restore(keep);
                }
                break;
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

    static void Card(float r) { RoundRect(card, 0, 0, W, H, r); }

    // Background of the round layouts: a disc, or a rounded panel when stretched. Then moves the 200x200 dial to its middle.
    static void RoundPanel()
    {
        RoundRect(card, 1, 1, W - 2, H - 2, Math.Min(W, H) / 2 - 1);
        g.TranslateTransform(ex / 2, ey / 2);
    }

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
        RoundRect(Color.FromArgb(40, ink), 62, y - 4, 168 + ex, 8, 4);
        float w = (float)((168 + ex) * fraction);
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

    static void SevenSegment(char now, char old, float x, float y, float k, Color c, float wider = 0, float taller = 0, int off = 20, LineCap cap = LineCap.Triangle, float thick = 7)
    {
        int on = now == ' ' ? 0 : Segments[now - '0'], was = old == ' ' ? 0 : Segments[old - '0'];
        float w = 34 * k + wider, h = 32 * k + taller, gap = 4.5f * k;
        float[][] s = { new[] { 0, 0, w, 0 }, new[] { w, 0, w, h }, new[] { w, h, w, 2 * h }, new[] { 0, 2 * h, w, 2 * h }, new[] { 0, h, 0, 2 * h }, new[] { 0, 0, 0, h }, new[] { 0, h, w, h } };
        for (int i = 0; i < 7; i++)
        {
            float gx = s[i][0] == s[i][2] ? 0 : gap, gy = gx == 0 ? gap : 0;
            Line(Lamp(c, off, (on >> i & 1) == 1, (was >> i & 1) == 1), thick * k, cap, x + s[i][0] + gx, y + s[i][1] + gy, x + s[i][2] - gx, y + s[i][3] - gy);
        }
    }

    // Liquid inside the face. turns is a whole number per minute so the wave has no seam.
    static void Liquid(Color c, double level, double sec, int turns, double shift)
    {
        float r = Math.Min(W, H) / 2 - 1, half = W / 2 - 1, tall = H / 2 - 1;
        List<PointF> top = new List<PointF>(), bottom = new List<PointF>();
        for (float x = -half; ; x = Math.Min(half, x + 3))
        {
            double over = Math.Max(0, Math.Abs(x) - (half - r));     // how far into the round end
            double edge = tall - r + Math.Sqrt(Math.Max(0, r * r - over * over));
            double y = tall - 2 * tall * level + 5 * Math.Sin(x * 0.045 + shift + sec * turns * Math.PI / 30);
            top.Add(new PointF(100 + x, 100 + (float)Math.Max(-edge, Math.Min(edge, y))));
            bottom.Add(new PointF(100 + x, 100 + (float)edge));
            if (x >= half) break;
        }
        bottom.Reverse();
        top.AddRange(bottom);
        using (Brush b = new SolidBrush(c)) g.FillPolygon(b, top.ToArray());
    }

    // The sun's path: an arch from left to right, up to the given part of the day.
    static PointF OnArch(double part) { double a = Math.PI * (1 + part); return new PointF(W / 2 + (82 + ex / 2) * (float)Math.Cos(a), 104 + ey + (82 + ey) * (float)Math.Sin(a)); }

    static void Arch(Color c, double part)
    {
        PointF[] line = new PointF[(int)(part * 60) + 2];
        for (int i = 0; i < line.Length; i++) line[i] = OnArch(part * i / (line.Length - 1));
        using (Pen p = new Pen(c, 6) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round }) g.DrawLines(p, line);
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
        MeasureCanvas();
        track = ox = oy = 0;
        ReadTime(t);
        GraphicsState whole = g.Save();
        using (origin = g.Transform) Faces[style].Draw();
        track = 0;
        g.Restore(whole);
    }

    static void Classics()
    {
        string[] names = { "Glass", "Minimal", "Analog", "Rings", "Flip", "Words", "Orbit", "Bars", "Binary", "Dot matrix", "Segment", "Stack", "Wave", "Pill", "Sun arc" };
        int[] kinds = { 0, 0, 1, 9, 3, 2, 6, 9, 11, 3, 3, 2, 5, 0, 5 }, effects = { Slide, Slide, 0, Fade, Turn, Ghost, Fade, Slide, 0, 0, 0, Roll, Bounce, Slide, Fade };
        for (int i = 0; i < names.Length; i++) { kind = kinds[i]; F(names[i], 0, 0, -1, -1, -1, Classic, -1, effects[i]); }
    }

    static void Classic()
    {
        float mid = ey / 2;                                          // moves one line of content to the middle of a taller clock
        DateTime t = now, was = t.AddSeconds(-1);                    // what the clock showed before this change
        string hh = DeskClock.hh.n, mm = DeskClock.mm.n, hh0 = DeskClock.hh.o, mm0 = DeskClock.mm.o, ss = secondsText.n, ss0 = secondsText.o;
        string time = DeskClock.time.n, time0 = DeskClock.time.o, date = DeskClock.date, shortDate = sdate;
        double sec = style == Words ? 0 : DeskClock.sec;             // asking for the seconds is what makes a design redraw every second
        const string Light = "Segoe UI Light", Semi = "Segoe UI Semibold", Normal = "Segoe UI";

        switch (style)
        {
            case Glass:
                Card(18);
                Live(time, time0, Light, 66, ink, 20, 72 + mid, 0);
                Text(half, Semi, 15, dim, W - 20, 42 + mid, 1);
                if (seconds) Live(ss, ss0, Normal, 24, accent, W - 20, 72 + mid, 1);
                if (showDate) Text(date, Normal, 15, dim, 22, 103 + mid, 0);
                break;

            case Minimal:
                float spread = Math.Min(ex, 24 * (time.Length - 1)), end = 224 + (ex + spread) / 2; // wider than that falls apart
                track = spread / (time.Length - 1);
                Live(time, time0, Semi, 76, ink, W / 2, 72 + mid, 0.5f, true);
                track = 0;
                ShadowText(half, Semi, 15, ink, end, 40 + mid, 0);
                if (seconds) Live(ss, ss0, Normal, 24, ink, end, 72 + mid, 0, true);
                if (showDate) ShadowText(date, Normal, 16, ink, W / 2, 100 + mid, 0.5f);
                break;

            case Analog:
                RoundPanel();
                for (int i = 0; i < 12; i++)
                    Radial(i % 3 == 0 ? ink : dim, i % 3 == 0 ? 3 : 1.5f, i * 30, i % 3 == 0 ? 80 : 85, 90);
                if (showDate) Text(t.Day.ToString(), Semi, 15, dim, 100, 152, 0.5f);
                Radial(ink, 6, hour * 30, 0, 48);
                Radial(ink, 4, min * 6, 0, 74);
                if (seconds) Radial(accent, 1.8f, sec * 6, -16, 82);
                Disc(seconds ? accent : ink, 100, 100, 5);
                break;

            case Rings:
                RoundPanel();
                if (seconds) Ring(accent, 91, sec / 60);
                Ring(ink, 80, min / 60);
                Ring(dim, 69, hour % 12 / 12);
                Live(time, time0, Semi, 34, ink, 100, 108, 0.5f);
                Text((shortDate + "  " + half).Trim(), Normal, 13, dim, 100, 129, 0.5f);
                break;

            case Flip:
                for (int i = 0; i < (seconds ? 3 : 2); i++)
                {
                    float wide = 96 + ex / (seconds ? 3 : 2), x = i * (wide + 8);
                    RoundRect(tile, x, 0, wide, H, 12);
                    Live(i == 0 ? hh : i == 1 ? mm : ss, i == 0 ? hh0 : i == 1 ? mm0 : ss0, Semi, 72, i == 2 ? accent : ink, x + wide / 2, 81 + mid, 0.5f);
                    if (i == 0) Text(half, Semi, 11, dim, x + 9, H - 8, 0);
                }
                g.CompositingMode = CompositingMode.SourceCopy;
                using (Brush cut = new SolidBrush(Color.FromArgb(2, 0, 0, 0))) g.FillRectangle(cut, 0, H / 2 - 1, W, 2);
                g.CompositingMode = CompositingMode.SourceOver;
                break;

            case Words:
                string[] lines = InWords(t.Hour, t.Minute), before = InWords(was.Hour, was.Minute);
                track = Math.Min(24, ex / 10);                                     // the longest word, twenty-five, has ten gaps
                for (int i = 0; i < lines.Length; i++)
                    Live(lines[i], i < before.Length ? before[i] : "", i == 1 ? Light : Semi, 44, ink, 4, 42 + ey / 6 + i * (46 + ey / 3), 0, true);
                break;

            case Orbit:
                RoundPanel();
                if (seconds) Planet(accent, 88, 5, sec / 60);
                Planet(ink, 71, 7, min / 60);
                Planet(dim, 53, 9, hour / 12);
                Live(time, time0, Semi, 27, ink, 100, 106, 0.5f);
                Text(half != "" ? half : shortDate, Normal, 11.5f, dim, 100, 123, 0.5f);
                break;

            case Bars:
                Card(18);
                float apart = ey / (seconds ? 3 : 2);
                Bar(hh, hh0, ink, 30 + apart / 2, (h24 ? hour / 24 : hour % 12 / 12));
                Text(half, Semi, 11, dim, W - 20, 21 + apart / 2, 1);
                Bar(mm, mm0, dim, 62 + apart * 1.5f, min / 60);
                if (seconds) Bar(ss, ss0, accent, 94 + apart * 2.5f, sec / 60);
                break;

            case Binary:
                Card(18);
                string figures = hh.PadLeft(2, '0') + mm + ss, figures0 = hh0.PadLeft(2, '0') + mm0 + ss0;
                for (int i = 0; i < (seconds ? 6 : 4); i++)
                {
                    float x = 28 + i * 28 + i / 2 * 12 + ex * (i + 0.5f) / (seconds ? 6 : 4);
                    for (int row = 0; row < 4; row++)
                        Disc(Lamp(i > 3 ? accent : ink, 34, (figures[i] - '0' >> 3 - row & 1) == 1, (figures0[i] - '0' >> 3 - row & 1) == 1), x, 24 + ey / 10 + row * (25 + ey / 5), 9);
                    Text(figures.Substring(i, 1), Normal, 13, dim, x, H - 12, 0.5f);
                }
                break;

            case Matrix:
                Card(12);
                float dx = Math.Min(13, 9 + ex / 24), dy = Math.Min(13, 9 + ey / 8); // dots move apart, but not so far that digits fall apart
                g.TranslateTransform((ex - (dx - 9) * 24) / 2, (ey - (dy - 9) * 8) / 2);
                string shown = hh.PadLeft(2) + mm, shown0 = hh0.PadLeft(2) + mm0;
                for (int i = 0; i < 4; i++)
                    for (int row = 0; row < 7; row++)
                        for (int col = 0; col < 5; col++)
                        {
                            Func<char, bool> lit = d => d != ' ' && (Dots5x7[d - '0'][row] >> 4 - col & 1) == 1;
                            Disc(Lamp(ink, 26, lit(shown[i]), lit(shown0[i])), 22.5f + (i * 6 + i / 2 * 2 + col) * dx, 22.5f + row * dy, 3.7f);
                        }
                Disc(ink, 22.5f + 12 * dx, 22.5f + 2 * dy, 3.7f);
                Disc(ink, 22.5f + 12 * dx, 22.5f + 4 * dy, 3.7f);
                if (seconds)
                    for (int i = 0; i < 25; i++) Disc(Lamp(accent, 26, i < t.Second * 25 / 59, i < was.Second * 25 / 59), 22.5f + i * dx, 26 + 8 * dy, 2.6f);
                break;

            case Segment:
                Card(12);
                string led = hh.PadLeft(2) + mm + ss, led0 = hh0.PadLeft(2) + mm0 + ss0;
                float[] at = { 22, 70, 132, 180 };
                float wider = ex / 4;
                for (int i = 0; i < 4; i++) SevenSegment(led[i], led0[i], at[i] + i * wider, 24, 1, ink, wider, ey / 2);
                Disc(ink, 118 + 2 * wider, 42 + ey / 4, 3.6f);
                Disc(ink, 118 + 2 * wider, 70 + ey * 3 / 4, 3.6f);
                if (seconds) for (int i = 0; i < 2; i++) SevenSegment(led[4 + i], led0[4 + i], 230 + ex + i * 21, 60 + ey, 0.42f, accent);
                Text(half, Semi, 13, dim, 230 + ex, 34, 0);
                break;

            case Stack:
                Card(20);
                g.TranslateTransform(ex / 2, mid);
                Live(hh, hh0, Semi, 98, ink, 130, 90, 1);
                Live(mm, mm0, Semi, 98, accent, 130, 174, 1);
                Text(half, Semi, 14, dim, 144, 33, 0);
                if (seconds) Live(ss, ss0, Normal, 22, ink, 144, 90, 0);
                if (showDate) { Text(t.ToString("ddd"), Normal, 14, dim, 144, 154, 0); Text(t.Day.ToString(), Semi, 18, ink, 144, 174, 0); }
                break;

            case Wave:
                RoundPanel();
                Liquid(Color.FromArgb(45, accent), min / 60, sec, 12, 2);
                Liquid(Color.FromArgb(70, accent), min / 60, sec, -9, 0);
                Live(time, time0, Semi, 48, ink, 100, 112, 0.5f, true);
                ShadowText((shortDate + "  " + half).Trim(), Normal, 14, ink, 100, 138, 0.5f);
                break;

            case Pill:
                Card(Math.Min(W, H) / 2);
                g.TranslateTransform(0, mid);
                Live(time, time0, Semi, 28, ink, 24, 38, 0);
                if (seconds) Live(ss, ss0, Normal, 17, accent, 104, 38, 0);
                Text(half, Semi, 11, dim, 130, 38, 0);
                if (showDate) Text(t.ToString("ddd, MMM d"), Normal, 14, dim, W - 22, 37, 1);
                break;

            case SunArc:
                Card(18);
                Arch(Color.FromArgb(44, ink), 1);
                Arch(accent, hour / 24);
                PointF sun = OnArch(hour / 24);
                Disc(accent, sun.X, sun.Y, 9);
                float low = ey * 0.8f;
                Live(time, time0, Semi, 40, ink, W / 2, 98 + low, 0.5f);
                if (seconds) Live(ss, ss0, Normal, 15, accent, W / 2, 58 + low, 0.5f);
                Text((shortDate + "  " + half).Trim(), Normal, 13, dim, W / 2, H - 15, 0.5f);
                break;
        }
    }
}
