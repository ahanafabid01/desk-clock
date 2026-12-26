using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;

// The toolbox the designs in src\Designs are drawn with. Coordinates are in the design's own units.
static partial class DeskClock
{
    // ---------------------------------------------------------------- the list of designs
    static readonly string[] Kinds = { "Digital", "Analog", "Typography", "Retro tech", "Neon and light", "Nature", "Space",
        "Geometric", "Objects", "Gauges", "Pixels and games", "Clever", "Paper and craft" };

    class Face { public string Name; public int Kind, W, H, Ink, Accent, Back, Alpha, Effect; public Action Draw; }

    static int kind;
    static List<Face> faces;
    static List<Face> Faces
    {
        get
        {
            if (faces != null) return faces;
            faces = new List<Face>(360);
            Classics(); Digital(); Analogs(); Type(); Retro(); Neons(); Nature(); Space(); Geometric(); Objects(); Gauges(); Pixels(); Clever(); Craft();
            return faces;
        }
    }

    // Saved settings refer to a design by its place in the list, so new designs go at the end of the last kind.
    static void F(string name, int w, int h, int ink, int accent, int back, Action draw, int alpha = 255, int fx = -1)
    {
        faces.Add(new Face { Name = name, Kind = kind, W = w, H = h, Ink = ink, Accent = accent, Back = back, Alpha = alpha, Draw = draw,
            Effect = fx >= 0 ? fx : 1 + faces.Count * 5 % (Effects.Length - 1) });
    }

    // ---------------------------------------------------------------- the time, as designs see it
    // A value and what it was one second ago, so text can animate between the two.
    struct V
    {
        public string n, o;
        public V(string now, string old) { n = now; o = old; }
        public static implicit operator V(string s) { return new V(s, s); }
        public static V operator +(V a, V b) { return new V(a.n + b.n, a.o + b.o); }
        public V this[int i] { get { return i < n.Length ? new V(n.Substring(i, 1), i < o.Length ? o.Substring(i, 1) : "") : ""; } }
    }

    static DateTime now;
    static V hh, mm, time, digits, secondsText;                      // "9", "05", "9:05", "0905"
    static string half, day, ddd, dd, mon, mmm, date, sdate, mdate, info; // empty when the user hides the date or uses 24 hours
    static double secondsNow, min, hour;
    static bool ticks = true, flows = true;                          // whether the last drawing showed seconds, and moved with them

    static V ss { get { if (!seconds) return ""; ticks = true; return secondsText; } }
    static V small { get { return seconds ? ss : (V)half; } }        // seconds, or AM and PM when they are off
    static double sec { get { if (!seconds) return 0; ticks = flows = true; return secondsNow; } }
    static int sn { get { if (!seconds) return 0; ticks = true; return now.Second; } }
    static V clock { get { return seconds ? time + ":" + ss : time; } }
    static double aH { get { return hour * 30; } }
    static double aM { get { return min * 6; } }
    static double aS { get { return sec * 6; } }

    static void ReadTime(DateTime t)
    {
        DateTime was = t.AddSeconds(-1);
        now = t;
        hh = new V(Hour(t), Hour(was)); mm = new V(t.ToString("mm"), was.ToString("mm")); secondsText = new V(t.ToString("ss"), was.ToString("ss"));
        time = hh + ":" + mm;
        digits = new V(hh.n.PadLeft(2, '0'), hh.o.PadLeft(2, '0')) + mm;
        half = h24 ? "" : t.Hour < 12 ? "AM" : "PM";
        Func<string, string> d = f => showDate ? t.ToString(f) : "";
        day = d("dddd"); ddd = d("ddd"); dd = d("%d"); mon = d("MMMM"); mmm = d("MMM"); sdate = d("ddd d"); mdate = d("MMM d");
        date = showDate ? t.ToString("dddd, ") + t.ToString("M") : "";
        info = (sdate + "  " + half).Trim();
        secondsNow = SecondsNow(t); min = t.Minute + (seconds ? t.Second / 60.0 : 0); hour = t.Hour + t.Minute / 60.0;
        ticks = flows = false;
    }

    // ---------------------------------------------------------------- placing
    static Matrix origin;
    static float ox, oy;

    static void Mid() { ox = ex / 2; oy = ey / 2; At(0, 0); }        // from here on, draw in the middle of a stretched clock
    static void At(float x, float y, double turn = 0, float sx = 1, float sy = 1)
    {
        g.Transform = origin;
        g.TranslateTransform(ox + x, oy + y);
        if (turn != 0) g.RotateTransform((float)turn);
        if (sx != 1 || sy != 1) g.ScaleTransform(sx, sy);
    }
    static void Slant(float by) { using (Matrix m = new Matrix(1, 0, by, 1, 0, 0)) g.MultiplyTransform(m); }

    static float Rnd(int i) { double v = Math.Sin(i * 127.1 + 11.7) * 43758.5453; return (float)(v - Math.Floor(v)); } // always the same "random" number
    static float Sin(double degrees) { return (float)Math.Round(Math.Sin(degrees * Math.PI / 180), 6); } // rounded: GDI+ refuses a gradient a hair off vertical
    static float Cos(double degrees) { return (float)Math.Round(Math.Cos(degrees * Math.PI / 180), 6); }

    // ---------------------------------------------------------------- colour
    static Color C(int rgb, int a = 255) { return Color.FromArgb(a, rgb >> 16 & 255, rgb >> 8 & 255, rgb & 255); }
    static Color A(Color c, int a) { return Color.FromArgb(a * c.A / 255, c); }
    static Color Mix(Color a, Color b, double t)
    {
        Func<int, int, int> m = (x, y) => (int)(x + (y - x) * t);
        return Color.FromArgb(m(a.A, b.A), m(a.R, b.R), m(a.G, b.G), m(a.B, b.B));
    }
    static Color Hue(double degrees, double s = 0.75, double v = 1)
    {
        Func<double, int> f = n => { double k = (n + degrees / 60 + 600) % 6; return (int)(255 * (v - v * s * Math.Max(0, Math.Min(1, Math.Min(k, 4 - k))))); };
        return Color.FromArgb(f(5), f(3), f(1));
    }

    // ---------------------------------------------------------------- shapes
    static Pen Soft(Color c, float w) { return new Pen(c, w) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round }; }
    static PointF[] Points(float[] xy) { PointF[] p = new PointF[xy.Length / 2]; for (int i = 0; i < p.Length; i++) p[i] = new PointF(xy[2 * i], xy[2 * i + 1]); return p; }

    static GraphicsPath Box(float x, float y, float w, float h, float r)
    {
        GraphicsPath p = new GraphicsPath();
        r = Math.Min(r, Math.Min(w, h) / 2);
        if (r <= 0) { p.AddRectangle(new RectangleF(x, y, w, h)); return p; }
        p.AddArc(x, y, 2 * r, 2 * r, 180, 90); p.AddArc(x + w - 2 * r, y, 2 * r, 2 * r, 270, 90);
        p.AddArc(x + w - 2 * r, y + h - 2 * r, 2 * r, 2 * r, 0, 90); p.AddArc(x, y + h - 2 * r, 2 * r, 2 * r, 90, 90);
        p.CloseFigure();
        return p;
    }
    static void R(Color c, float x, float y, float w, float h, float r = 0)
    {
        if (w <= 0 || h <= 0) return;
        using (Brush b = new SolidBrush(c)) if (r <= 0) g.FillRectangle(b, x, y, w, h); else using (GraphicsPath p = Box(x, y, w, h, r)) g.FillPath(b, p);
    }
    static void RL(Color c, float line, float x, float y, float w, float h, float r = 0)
    {
        using (Pen q = new Pen(c, line)) using (GraphicsPath p = Box(x, y, w, h, r)) g.DrawPath(q, p);
    }
    static void RG(Color a, Color b, float angle, float x, float y, float w, float h, float r = 0)
    {
        if (w <= 0 || h <= 0) return;
        using (LinearGradientBrush q = new LinearGradientBrush(new RectangleF(x - 1, y - 1, w + 2, h + 2), a, b, angle)) using (GraphicsPath p = Box(x, y, w, h, r)) g.FillPath(q, p);
    }
    static void O(Color c, float x, float y, float r) { if (r > 0) Disc(c, x, y, r); }
    static void OE(Color c, float x, float y, float rx, float ry) { using (Brush b = new SolidBrush(c)) g.FillEllipse(b, x - rx, y - ry, 2 * rx, 2 * ry); }
    static void OL(Color c, float line, float x, float y, float r) { using (Pen p = new Pen(c, line)) g.DrawEllipse(p, x - r, y - r, 2 * r, 2 * r); }
    static void OEL(Color c, float line, float x, float y, float rx, float ry) { using (Pen p = new Pen(c, line)) g.DrawEllipse(p, x - rx, y - ry, 2 * rx, 2 * ry); }
    static void OG(Color a, Color b, float angle, float x, float y, float r) { RG(a, b, angle, x - r, y - r, 2 * r, 2 * r, r); }
    static void Glow(Color c, float x, float y, float r)             // fades to nothing at the edge
    {
        using (GraphicsPath p = new GraphicsPath())
        {
            p.AddEllipse(x - r, y - r, 2 * r, 2 * r);
            using (PathGradientBrush b = new PathGradientBrush(p)) { b.CenterColor = c; b.SurroundColors = new[] { A(c, 0) }; g.FillPath(b, p); }
        }
    }
    static void Ln(Color c, float w, float x1, float y1, float x2, float y2) { Line(c, w, LineCap.Round, x1, y1, x2, y2); }
    static void Lf(Color c, float w, float x1, float y1, float x2, float y2) { Line(c, w, LineCap.Flat, x1, y1, x2, y2); }
    static void Poly(Color c, params float[] xy) { using (Brush b = new SolidBrush(c)) g.FillPolygon(b, Points(xy)); }
    static void PolyL(Color c, float w, params float[] xy) { using (Pen p = Soft(c, w)) g.DrawLines(p, Points(xy)); }
    static void Curve(Color c, float w, params float[] xy) { using (Pen p = Soft(c, w)) g.DrawCurve(p, Points(xy)); }
    static void Blob(Color c, params float[] xy) { using (Brush b = new SolidBrush(c)) g.FillClosedCurve(b, Points(xy), FillMode.Winding, 0.5f); }
    static void Pie(Color c, float x, float y, float r, double from, double sweep) { if (sweep > 0) using (Brush b = new SolidBrush(c)) g.FillPie(b, x - r, y - r, 2 * r, 2 * r, (float)from - 90, (float)sweep); }
    static void ArcF(Color c, float w, float x, float y, float r, double from, double sweep) { if (sweep > 0) using (Pen p = new Pen(c, w)) g.DrawArc(p, x - r, y - r, 2 * r, 2 * r, (float)from - 90, (float)sweep); }
    static void Star(Color c, float x, float y, float r, int n = 5, float inner = 0.4f, double turn = 0)
    {
        float[] p = new float[4 * n];
        for (int i = 0; i < 2 * n; i++) { float a = i % 2 == 0 ? r : r * inner; p[2 * i] = x + a * Sin(turn + i * 180.0 / n); p[2 * i + 1] = y - a * Cos(turn + i * 180.0 / n); }
        Poly(c, p);
    }
    static float[] Ngon(float x, float y, float r, int n, double turn = 0)
    {
        float[] p = new float[2 * n];
        for (int i = 0; i < n; i++) { p[2 * i] = x + r * Sin(turn + i * 360.0 / n); p[2 * i + 1] = y - r * Cos(turn + i * 360.0 / n); }
        return p;
    }
    static void NgonL(Color c, float w, float x, float y, float r, int n, double turn = 0) { using (Pen p = new Pen(c, w) { LineJoin = LineJoin.Round }) g.DrawPolygon(p, Points(Ngon(x, y, r, n, turn))); }

    // ---------------------------------------------------------------- backgrounds
    static void Pn(float r) { R(card, 0, 0, W, H, r); }
    static void PnG(float r, Color a, Color b, float angle = 90) { RG(a, b, angle, 0, 0, W, H, r); }
    static void Rim(Color c, float w, float r) { RL(c, w, w / 2, w / 2, W - w, H - w, Math.Max(0, r - w / 2)); }

    // A picture inside a rounded panel. Clipping leaves rough edges, so the rim drawn on top is what makes it smooth.
    static void Scene(float r, Color rim, float w, Action art)
    {
        GraphicsState keep = g.Save();
        using (GraphicsPath p = Box(0.8f, 0.8f, W - 1.6f, H - 1.6f, r - 0.8f)) g.SetClip(p, CombineMode.Intersect);
        art();
        ox = oy = 0;
        g.Restore(keep);
        Rim(rim, w, r);
    }
    static float Rnd2 { get { return Math.Min(W, H) / 2; } }         // corner radius that makes a disc, or a capsule when stretched

    static void Stripes(Color c, float step, float w, float angle = 45)
    {
        GraphicsState keep = g.Save();
        float d = W + H;
        g.TranslateTransform(W / 2, H / 2); g.RotateTransform(angle);
        for (float x = -(float)Math.Ceiling(d / 2 / step) * step; x < d / 2; x += step) R(c, x, -d / 2, w, d);
        g.Restore(keep);
    }
    static void Grid(Color c, float step, float w) { for (float x = step; x < W; x += step) R(c, x, 0, w, H); for (float y = step; y < H; y += step) R(c, 0, y, W, w); }
    static void Dots(Color c, float step, float r) { int row = 0; for (float y = step / 2; y < H + r; y += step, row++) for (float x = row % 2 * step / 2; x < W + r; x += step) O(c, x, y, r); }
    static void Checks(Color c, float size) { for (int j = 0; j * size < H; j++) for (int i = j % 2; i * size < W; i += 2) R(c, i * size, j * size, size, size); }
    static void Rays(Color c, int n, float x, float y, double turn = 0) { float r = W + H; for (int i = 0; i < n; i++) Pie(c, x, y, r, turn + i * 360.0 / n, 180.0 / n); }
    static void Specks(Color c, int n, float r, int seed = 0) { for (int i = 0; i < n; i++) O(c, Rnd(seed + 3 * i) * W, Rnd(seed + 3 * i + 1) * H, r * (0.4f + 0.6f * Rnd(seed + 3 * i + 2))); }
    static void Hills(Color c, float baseY, float height, float length, double shift)
    {
        List<PointF> p = new List<PointF> { new PointF(-5, H + 5) };
        for (float x = -5; x <= W + 9; x += 4) p.Add(new PointF(x, baseY - height * (Sin(x * 360 / length + shift) + 0.5f * Sin(x * 780 / length + shift * 1.7))));
        p.Add(new PointF(W + 9, H + 5));
        using (Brush b = new SolidBrush(c)) g.FillPolygon(b, p.ToArray());
    }
    static void Peaks(Color c, float baseY, float height, float step, int seed)
    {
        List<PointF> p = new List<PointF> { new PointF(-5, H + 5) };
        for (int i = 0; i * step - 5 < W + step; i++) p.Add(new PointF(i * step - 5, baseY - (i % 2 == 0 ? 0.15f : 0.6f + 0.4f * Rnd(seed + i)) * height));
        p.Add(new PointF(p[p.Count - 1].X, H + 5));
        using (Brush b = new SolidBrush(c)) g.FillPolygon(b, p.ToArray());
    }

    // ---------------------------------------------------------------- lettering
    static float textTop, textSize;                                  // of the line being drawn, so a fill looks the same on every letter
    static Color Same(Color c, Color as_) { return Faded(c, as_.A / 255f); }

    // Text with a treatment. face: "Georgia", "Georgia*" bold, "Georgia/" italic. y is the baseline; align 0 left, 0.5 centre, 1 right.
    static void T(V s, string face, float px, Color c, float x, float y, float align = 0.5f, Action<GraphicsPath, Color> how = null, float gap = 0)
    {
        if (s.n == "") return;
        textTop = y - px * 0.74f; textSize = px * 0.76f;
        track = gap;
        if (how == null) Live(s.n, s.o, face, px, c, x, y, align);
        else Run(s.n, s.o, p => Width(p, face, px), px, c, x, y, align, (part, col, at) =>
        {
            using (GraphicsPath p = new GraphicsPath())
            {
                Font f = GetFont(face, px);
                float ascent = f.Size * f.FontFamily.GetCellAscent(f.Style) / f.FontFamily.GetEmHeight(f.Style);
                p.AddString(part, f.FontFamily, (int)f.Style, f.Size, new PointF(at, y - ascent), typo);
                how(p, col);
            }
        });
        track = 0;
    }
    static void Turned(V s, string face, float px, Color c, float x, float y, double turn, float align = 0.5f, Action<GraphicsPath, Color> how = null)
    {
        GraphicsState keep = g.Save();
        g.TranslateTransform(x, y); g.RotateTransform((float)turn);
        T(s, face, px, c, 0, 0, align, how);
        g.Restore(keep);
    }
    // Letters along a circle around (x, y); from is where the middle of the text sits, 0 = top.
    static void Around(string s, string face, float px, Color c, float x, float y, float r, double from, double spread = 0, bool inside = false)
    {
        double[] at = new double[s.Length]; double sum = 0;
        for (int i = 0; i < s.Length; i++) { double w = spread > 0 ? spread : Math.Max(px * 0.28f, Width(s.Substring(i, 1), face, px)) * 60 / r; at[i] = sum + w / 2; sum += w; }
        for (int i = 0; i < s.Length; i++)
        {
            double a = inside ? from + sum / 2 - at[i] : from - sum / 2 + at[i];
            Turned(s.Substring(i, 1), face, px, c, x + r * Sin(a), y - r * Cos(a), inside ? a + 180 : a);
        }
    }

    static void Fill(Brush b, GraphicsPath p) { using (b) g.FillPath(b, p); }
    static void Stroke(GraphicsPath p, Color c, float w) { using (Pen q = Soft(c, w)) g.DrawPath(q, p); }
    static void Moved(GraphicsPath p, float dx, float dy, Color c)
    {
        g.TranslateTransform(dx, dy); Fill(new SolidBrush(c), p); g.TranslateTransform(-dx, -dy);
    }
    static LinearGradientBrush Bands(Color a, Color b, float step, float angle, double part)
    {
        PointF from = new PointF(0, textTop), to = new PointF(step * Cos(angle), textTop + step * Sin(angle));
        float k = (float)part;
        return new LinearGradientBrush(from, to, a, b) { InterpolationColors = new ColorBlend { Colors = new[] { a, a, b, b }, Positions = new[] { 0, k, k + 0.001f, 1 } } };
    }

    static Action<GraphicsPath, Color> Outline(float w) { return (p, c) => Stroke(p, c, w); }
    static Action<GraphicsPath, Color> Neon(float w = 2) { return (p, c) => { Stroke(p, A(c, 16), w * 7); Stroke(p, A(c, 30), w * 4.2f); Stroke(p, A(c, 70), w * 2.2f); Stroke(p, c, w); Stroke(p, A(Mix(c, Color.White, 0.75), c.A), w * 0.4f); }; }
    static Action<GraphicsPath, Color> Lit(float w = 3) { return (p, c) => { Stroke(p, A(c, 22), w * 3); Stroke(p, A(c, 45), w * 1.5f); Fill(new SolidBrush(c), p); }; }
    static Action<GraphicsPath, Color> Deep(float dx, float dy, Color side, int n = 8)
    { return (p, c) => { for (int i = n; i > 0; i--) Moved(p, dx * i / n, dy * i / n, Same(side, c)); Fill(new SolidBrush(c), p); }; }
    static Action<GraphicsPath, Color> Shade(float dx, float dy, Color s) { return Deep(dx, dy, s, 1); }
    static Action<GraphicsPath, Color> Down(Color to) // vertical gradient
    { return (p, c) => { using (LinearGradientBrush b = new LinearGradientBrush(new PointF(0, textTop - 1), new PointF(0, textTop + textSize + 1), c, Same(to, c)) { WrapMode = WrapMode.TileFlipXY }) g.FillPath(b, p); }; }
    static Action<GraphicsPath, Color> Split(Color low, double at = 0.5) { return (p, c) => Fill(Bands(c, Same(low, c), textSize * 1.5f, 90, at / 1.5), p); }
    static Action<GraphicsPath, Color> Striped(Color other, float step = 6, float angle = 90, double part = 0.5) { return (p, c) => Fill(Bands(c, Same(other, c), step, angle, part), p); }
    static Action<GraphicsPath, Color> Hatched(HatchStyle h, Color back) { return (p, c) => Fill(new HatchBrush(h, c, Same(back, c)), p); }
    static Action<GraphicsPath, Color> Sticker(float w, Color edge) { return (p, c) => { Stroke(p, Same(edge, c), w); Fill(new SolidBrush(c), p); }; }
    static Action<GraphicsPath, Color> Inline(float w, Color line) { return (p, c) => { Fill(new SolidBrush(c), p); Stroke(p, Same(line, c), w); }; }
    static Action<GraphicsPath, Color> Carved(Color light, Color dark, float d = 1) { return (p, c) => { Moved(p, d, d, Same(light, c)); Moved(p, -d, -d, Same(dark, c)); Fill(new SolidBrush(c), p); }; }
    static Action<GraphicsPath, Color> Ghosts(Color a, Color b, float d) { return (p, c) => { Moved(p, -d, 0, Same(a, c)); Moved(p, d, 0, Same(b, c)); Fill(new SolidBrush(c), p); }; }
    static Action<GraphicsPath, Color> Metal(params Color[] stops)
    {
        return (p, c) =>
        {
            using (LinearGradientBrush b = new LinearGradientBrush(new PointF(0, textTop - 1), new PointF(0, textTop + textSize + 1), c, c) { WrapMode = WrapMode.TileFlipXY })
            {
                b.InterpolationColors = new ColorBlend { Colors = stops.Select(s => Same(s, c)).ToArray(), Positions = stops.Select((s, i) => i / (stops.Length - 1f)).ToArray() };
                g.FillPath(b, p);
            }
        };
    }
    static Action<GraphicsPath, Color> Cut(float dx, double at = 0.5) // the lower part slides sideways
    {
        return (p, c) =>
        {
            float y = textTop + textSize * (float)at;
            foreach (bool low in new[] { false, true })
            {
                GraphicsState keep = g.Save();
                g.SetClip(new RectangleF(-999, low ? y + 0.8f : -999, 2999, low ? 2999 : 999 + y - 0.8f), CombineMode.Intersect);
                Moved(p, low ? dx : -dx, 0, c);
                g.Restore(keep);
            }
        };
    }
    static Action<GraphicsPath, Color> Sketchy(float w = 1) { return (p, c) => { for (int i = 0; i < 3; i++) { g.TranslateTransform(Rnd(i) * 2 - 1, Rnd(i + 9) * 2 - 1); Stroke(p, A(c, 170), w); g.TranslateTransform(1 - Rnd(i) * 2, 1 - Rnd(i + 9) * 2); } }; }
    static Action<GraphicsPath, Color> Dashes(float w, params float[] pattern) { return (p, c) => { using (Pen q = new Pen(c, w) { DashPattern = pattern, DashCap = DashCap.Round }) g.DrawPath(q, p); }; }
    static Action<GraphicsPath, Color> Tubes(float w, params float[] bands) { return (p, c) => { using (Pen q = new Pen(c, w) { CompoundArray = bands, LineJoin = LineJoin.Round }) g.DrawPath(q, p); }; }
    static Action<GraphicsPath, Color> Both(Action<GraphicsPath, Color> under, Color c1, Action<GraphicsPath, Color> over) { return (p, c) => { under(p, Same(c1, c)); over(p, c); }; }
    static Action<GraphicsPath, Color> Beads(float step, Action<float, float, Color> bead)
    {
        return (p, c) =>
        {
            using (GraphicsPath flat = (GraphicsPath)p.Clone())
            {
                flat.Flatten(null, 0.2f);
                PointF[] q = flat.PathPoints; byte[] kinds = flat.PathTypes;
                float left = 0;
                for (int i = 0; i < q.Length; i++)
                {
                    if ((kinds[i] & 7) == 0) { bead(q[i].X, q[i].Y, c); left = step; continue; }
                    float dx = q[i].X - q[i - 1].X, dy = q[i].Y - q[i - 1].Y, len = (float)Math.Sqrt(dx * dx + dy * dy), at = left;
                    for (; at <= len; at += step) bead(q[i - 1].X + dx * at / len, q[i - 1].Y + dy * at / len, c);
                    left = at - len;
                }
            }
        };
    }

    // Digits made of single lines, for tubes, chalk, rope and the like. Box 1 wide, 2 high; o closed curve, ~ curve, - straight.
    static readonly string[] Strokes = { "o .5 0 .95 .45 1 1 .95 1.55 .5 2 .05 1.55 0 1 .05 .45", "- .15 .4 .6 0 .6 2", "~ 0 .55 .5 0 1 .55 .7 1.15 0 2;- 0 2 1 2",
        "~ .05 .3 .5 0 .92 .45 .4 .92;~ .4 .92 1 1.45 .5 2 0 1.7", "- .75 2 .75 0 0 1.4 1 1.4", "- .92 0 .15 0 .08 .9;~ .08 .9 .55 .72 1 1.35 .5 2 0 1.72",
        "~ .85 .02 .25 .6 0 1.4 .5 2 1 1.4 .5 .9 .04 1.25", "- 0 0 1 0 .35 2", "o .5 0 .9 .47 .5 .94 .1 .47;o .5 .94 1 1.47 .5 2 0 1.47", "~ .96 .75 .5 1.1 0 .6 .5 0 1 .6 .75 1.4 .15 1.98" };
    static readonly System.Globalization.CultureInfo Plainly = System.Globalization.CultureInfo.InvariantCulture;

    // Draws digits as lines, each w wide and h high, top left at (x, y).
    static void St(V s, float x, float y, float w, float h, float gap, Color c, Action<GraphicsPath, Color> how, float bend = 0.55f)
    {
        if (s.n == "") return;
        textTop = y; textSize = h;
        Func<string, float> wide = t => t.Sum(k => (k == ':' ? w * 0.3f : w) + gap);
        Run(s.n, s.o, wide, h * 1.35f, c, x, y + h, 0, (part, col, at) =>
        {
            foreach (char k in part)
            {
                using (GraphicsPath p = new GraphicsPath())
                {
                    if (k == ':') for (int i = 0; i < 2; i++) p.AddEllipse(at + w * 0.1f, y + h * (0.28f + 0.4f * i), w * 0.1f, w * 0.1f);
                    else if (k >= '0' && k <= '9')
                        foreach (string one in Strokes[k - '0'].Split(';'))
                        {
                            PointF[] q = Points(one.Substring(2).Split(' ').Select(v => float.Parse(v, Plainly)).ToArray());
                            for (int i = 0; i < q.Length; i++) q[i] = new PointF(at + q[i].X * w, y + q[i].Y * h / 2);
                            p.StartFigure();
                            if (one[0] == 'o') p.AddClosedCurve(q, bend); else if (one[0] == '~') p.AddCurve(q, bend); else p.AddLines(q);
                        }
                    how(p, col);
                }
                at += wide(k.ToString());
            }
        });
    }

    // Digits built from cells: 3x5 or 5x7. dot gets the middle of a cell and how lit it is, 0 to 1.
    static readonly int[] Dots3x5 = { 0x7B6F, 0x2C97, 0x73E7, 0x73CF, 0x5BC9, 0x79CF, 0x79EF, 0x7249, 0x7BEF, 0x7BCF };
    static float PxW(int chars, float cell, bool big = false) { return chars * (big ? 6 : 4) * cell - cell; }
    static void Px(V s, float x, float y, float cell, Action<float, float, float> dot, bool big = false)
    {
        int cols = big ? 5 : 3, rows = big ? 7 : 5;
        Func<string, int, int, int, bool> on = (t, i, r, k) =>
        {
            if (i >= t.Length || t[i] == ' ') return false;
            if (t[i] == ':') return k == cols / 2 && (r == (big ? 2 : 1) || r == (big ? 4 : 3));
            return big ? (Dots5x7[t[i] - '0'][r] >> 4 - k & 1) == 1 : (Dots3x5[t[i] - '0'] >> 14 - r * 3 - k & 1) == 1;
        };
        for (int i = 0; i < s.n.Length; i++)
            for (int r = 0; r < rows; r++)
                for (int k = 0; k < cols; k++)
                {
                    bool a = on(s.n, i, r, k), b = on(s.o, i, r, k);
                    dot(x + (i * (cols + 1) + k + 0.5f) * cell, y + (r + 0.5f) * cell, a == b ? (a ? 1 : 0) : a ? ease : 1 - ease);
                }
    }

    static void Sg(V s, float x, float y, float k, Color c, int off = 20, LineCap cap = LineCap.Triangle, float thick = 7)
    {
        for (int i = 0; i < s.n.Length; i++)
            if (s.n[i] == ':') { O(c, x + 2 * k, y + 20 * k, 3.6f * k); O(c, x + 2 * k, y + 46 * k, 3.6f * k); x += 16 * k; }
            else { SevenSegment(s.n[i], i < s.o.Length ? s.o[i] : ' ', x, y, k, c, 0, 0, off, cap, thick); x += 47 * k; }
    }

    // ---------------------------------------------------------------- dials, around (0, 0)
    static void Dl() { Pn(Rnd2); Mid(); At(100, 100); }             // a round panel, then the middle of a 200 x 200 dial
    const string Arabic = "12 1 2 3 4 5 6 7 8 9 10 11", Roman = "XII I II III IIII V VI VII VIII IX X XI";

    static void Tk(int n, float r1, float r2, float w, Color c, int skip = 0, LineCap cap = LineCap.Flat)
    { for (int i = 0; i < n; i++) if (skip == 0 || i % skip != 0) { double a = i * 360.0 / n; Line(c, w, cap, r1 * Sin(a), -r1 * Cos(a), r2 * Sin(a), -r2 * Cos(a)); } }

    static void Nums(string list, float r, string face, float px, Color c, bool turn = false, int skip = 0)
    {
        string[] n = list.Split(' ');
        for (int i = 0; i < n.Length; i++)
        {
            if (skip > 0 && i % skip != 0) continue;
            double a = i * 360.0 / n.Length;
            if (turn) Turned(n[i], face, px, c, (r - px * 0.36f) * Sin(a), -(r - px * 0.36f) * Cos(a), a);
            else T(n[i], face, px, c, r * Sin(a), -r * Cos(a) + px * 0.36f);
        }
    }

    // Hands: 0 rounded, 1 diamond, 2 taper, 3 sword, 4 with a ring, 5 outlined, 6 flat, 7 arrow, 8 leaf, 9 lollipop.
    static void Hd(double turn, float tail, float r, float w, Color c, int shape = 0)
    {
        GraphicsState keep = g.Save();
        g.RotateTransform((float)turn);
        float h = w / 2;
        switch (shape)
        {
            case 0: Ln(c, w, 0, tail, 0, -r); break;
            case 1: Poly(c, 0, tail, -h, 0, 0, -r, h, 0); break;
            case 2: Poly(c, -h, tail, -h * 0.3f, -r, h * 0.3f, -r, h, tail); break;
            case 3: Poly(c, -h * 0.5f, tail, -h, -r * 0.78f, 0, -r, h, -r * 0.78f, h * 0.5f, tail); break;
            case 4: Ln(c, w * 0.45f, 0, tail, 0, -r * 0.62f); OL(c, w * 0.4f, 0, -r * 0.72f, w * 1.15f); Poly(c, -w * 0.45f, -r * 0.72f - w * 1.2f, 0, -r, w * 0.45f, -r * 0.72f - w * 1.2f); break;
            case 5: RL(c, 1.6f, -h, -r, w, r - 8, h); Ln(c, 2, 0, tail, 0, -8); break;
            case 6: R(c, -h, -r, w, r + tail); break;
            case 7: Ln(c, w * 0.4f, 0, tail, 0, -r + w * 2); Poly(c, -w, -r + w * 2.2f, 0, -r, w, -r + w * 2.2f); break;
            case 8: Blob(c, 0, tail, -h, -r * 0.45f, 0, -r, h, -r * 0.45f); break;
            case 9: Ln(c, w, 0, tail, 0, -r); O(c, 0, -r * 0.7f, w * 2.2f); break;
        }
        g.Restore(keep);
    }
    static void Hands(int shape, float hourLen, float minuteLen, float w, Color c) { Hd(aH, 8, hourLen, w * 1.35f, c, shape); Hd(aM, 8, minuteLen, w, c, shape); }
    static void Sweep(float tail, float r, float w, Color c, int shape = 0) { if (seconds) Hd(aS, tail, r, w, c, shape); }
}
