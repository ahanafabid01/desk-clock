using System;
using System.Drawing;
using System.Drawing.Drawing2D;

static partial class DeskClock
{
    static void Analogs()
    {
        kind = 1;
        Color gold = C(0xB8893B), lume = C(0xBFF5D0);
        F("Dress watch", 200, 200, 0x2A2522, 0x31487A, 0xF7F1E3, () =>
        {
            Dl(); OL(gold, 5, 0, 0, 95); OL(A(ink, 120), 0.8f, 0, 0, 84); Tk(60, 80, 84, 0.8f, ink); Nums(Roman, 68, "Times New Roman", 17, ink, true); T(dd, "Times New Roman", 13, ink, 0, 42);
            Hands(8, 46, 72, 6, accent); Sweep(18, 78, 1, accent); O(accent, 0, 0, 3.5f);
        });
        F("Deep diver", 200, 200, 0xF2F6F5, 0xFF7B1C, 0x0B1A2B, () =>
        {
            Pn(Rnd2); Mid(); At(100, 100); OL(C(0x14508C), 17, 0, 0, 90); Tk(60, 84, 95, 1.2f, A(ink, 170)); Poly(ink, -7, -96, 7, -96, 0, -84);
            for (int i = 1; i < 12; i++) if (i % 3 == 0) { At(100, 100, i * 30); R(lume, -3.5f, -74, 7, 18, 2); } else O(lume, 66 * Sin(i * 30), -66 * Cos(i * 30), 5.5f); At(100, 100); Poly(lume, -9, -76, 9, -76, 0, -58);
            Hands(3, 44, 70, 11, ink); Sweep(18, 74, 2, accent, 9); O(ink, 0, 0, 5);
        });
        F("Bauhaus", 200, 200, 0x1A1A1A, 0xD7261E, 0xFBFAF6, () => { Dl(); Tk(60, 86, 92, 0.8f, ink); Tk(12, 76, 92, 1.4f, ink); Nums(Arabic, 64, "Bahnschrift Light", 15, ink); Hands(0, 48, 78, 2.2f, ink); Sweep(24, 86, 1.1f, accent); O(accent, 0, 0, 3); });
        F("Platform", 200, 200, 0x111111, 0xE30613, 0xFFFFFF, () => { Dl(); OL(C(0xC9CDD2), 5, 0, 0, 96); Tk(60, 82, 88, 2.4f, ink, 5); Tk(12, 66, 88, 7, ink); Hd(aH, 18, 54, 12, ink, 6); Hd(aM, 18, 80, 9, ink, 6); Sweep(24, 62, 2.6f, accent); if (seconds) O(accent, 56 * Sin(aS), -56 * Cos(aS), 8.5f); });
        F("Pilot", 200, 200, 0xF3EFE2, 0xF3EFE2, 0x1D1F20, () =>
        {
            Dl(); OL(C(0x55595C), 4, 0, 0, 97); Tk(60, 86, 92, 1.5f, ink, 5); Tk(12, 80, 92, 3, ink); Poly(ink, -9, -80, 9, -80, 0, -64); O(ink, -13, -76, 2.4f); O(ink, 13, -76, 2.4f); Nums(". 1 2 3 4 5 6 7 8 9 10 11", 63, "Bahnschrift SemiBold", 24, ink); R(card, -8, -68, 16, 10);
            Poly(ink, -9, -80, 9, -80, 0, -64); Hands(3, 46, 74, 12, ink); Sweep(22, 80, 1.5f, accent);
        });
        F("Field", 200, 200, 0xE9E4CF, 0xE9A23B, 0x3E4632, () =>
        { Dl(); Tk(60, 88, 94, 1.2f, ink, 5); for (int i = 0; i < 12; i++) { At(100, 100, i * 30); Poly(accent, -4, -95, 4, -95, 0, -86); } At(100, 100); Nums(Arabic, 72, "Bahnschrift", 21, ink); Nums("24 13 14 15 16 17 18 19 20 21 22 23", 51, "Bahnschrift", 9.5f, A(ink, 180)); Hands(3, 44, 72, 8, ink); Sweep(18, 78, 1.4f, accent); O(ink, 0, 0, 4); });
        F("Chronograph", 200, 200, 0xF5F5F5, 0xE03A3E, 0x15181D, () =>
        {
            Dl(); OL(C(0xB9C0C7), 3, 0, 0, 97); Tk(60, 86, 92, 1, ink, 5); Tk(12, 78, 92, 3, ink);
            Action<float, float, double, int, Color> sub = (x, y, turn, n, c) => { At(100 + x, 100 + y); O(C(0x2B3038), 0, 0, 23); OL(A(ink, 90), 1, 0, 0, 23); Tk(n, 18, 22, 1, A(ink, 200)); Hd(turn, 5, 18, 2, c); O(c, 0, 0, 2.4f); };
            if (seconds) sub(-40, 0, aS, 12, accent); sub(40, 0, hour * 15, 24, ink); sub(0, 40, now.Day * 360.0 / 31, 31, ink); At(100, 100); Hands(6, 46, 74, 5, ink); O(accent, 0, 0, 4.5f);
        });
        F("Skeleton", 200, 200, 0xF4D58D, 0xF4D58D, 0x1B1714, () =>
        {
            Dl();
            Action<float, float, float, int, double, Color> gear = (x, y, r, n, turn, c) => { At(100 + x, 100 + y, turn); Tk(n, r - 1, r + 4, 3.4f, c); OL(c, 4, 0, 0, r - 2); for (int i = 0; i < 3; i++) { double a = i * 120; Ln(c, 3, 0, 0, (r - 3) * Sin(a), -(r - 3) * Cos(a)); } O(c, 0, 0, 5); O(C(0xC1272D), 0, 0, 2.4f); };
            gear(-26, 24, 34, 30, sec * 6, C(0x8A6B35)); gear(30, 32, 22, 20, -sec * 9 + 6, C(0xA9864A)); gear(16, -30, 28, 24, sec * 7.5, C(0x6F5A33)); gear(-32, -34, 15, 14, -sec * 12, C(0xB99A5B));
            At(100, 100); OL(C(0xC9A45C), 12, 0, 0, 90); Nums(Roman, 90, "Times New Roman*", 11, card, true); Hands(5, 48, 76, 7, ink);
        });
        F("Moonphase", 200, 200, 0xF2E9D8, 0xE8C872, 0x14224A, () =>
        {
            Dl(); OL(accent, 2, 0, 0, 95); Tk(12, 80, 90, 2, accent); Nums("12 . . 3 . . . . . 9 . .", 68, "Georgia", 18, ink, false, 3); R(card, -8, 60, 16, 14);
            double age = (now - new DateTime(2000, 1, 6, 18, 14, 0)).TotalDays % 29.530588 / 29.530588; O(C(0x070D22), 0, 40, 25); for (int i = 0; i < 9; i++) O(ink, Rnd(i) * 40 - 20, 24 + Rnd(i + 40) * 30, 0.9f);
            O(accent, 0, 40, 15); GraphicsState keep = g.Save(); using (GraphicsPath p = Box(-25, 15, 50, 50, 25)) g.SetClip(p, CombineMode.Intersect); O(C(0x070D22), (float)(age < 0.5 ? -age * 66 : 66 - age * 66), 40, 15.6f); g.Restore(keep); OL(accent, 1.5f, 0, 40, 25);
            Hands(8, 46, 72, 6, ink); Sweep(16, 78, 1.2f, accent); O(accent, 0, 0, 3.5f);
        });
        F("One hand", 200, 200, 0x2D2A26, 0xC8553D, 0xE8E4DA, () => { Dl(); Tk(144, 84, 90, 0.7f, ink, 12); Tk(24, 80, 90, 1, ink); Tk(12, 72, 90, 2.2f, ink); Nums(Arabic, 60, "Georgia", 17, ink); Hd(aH, 24, 86, 5, accent, 2); O(accent, 0, 0, 9); O(card, 0, 0, 3); T(info, "Georgia/", 11, dim, 0, 38); });
        F("Regulator", 200, 200, 0x20242A, 0x24569B, 0xEDEFF0, () =>
        {
            Dl(); Tk(60, 86, 94, 1, ink, 5); Tk(12, 82, 94, 2.4f, ink); At(100, 62); O(C(0xD8DCDE), 0, 0, 29); Nums(Arabic, 23, "Segoe UI", 7.5f, ink); Hd(aH, 5, 18, 4, accent, 8); O(accent, 0, 0, 2.5f);
            At(100, 142); O(C(0xD8DCDE), 0, 0, 24); Tk(12, 19, 23, 1, ink); if (seconds) { Hd(aS, 5, 19, 1.4f, accent); O(accent, 0, 0, 2.2f); } At(100, 100); Hd(aM, 20, 82, 6, accent, 8); O(accent, 0, 0, 5);
        });
        F("Wandering hours", 230, 160, 0xF6E7CB, 0xD4A24C, 0x3B1F2B, () =>
        {
            Pn(26); Mid(); At(115, 176); ArcF(accent, 1.5f, 0, 0, 136, -52, 104); for (int i = 0; i <= 12; i++) { double a = -45 + i * 7.5; Lf(ink, i % 3 == 0 ? 2.5f : 1, 136 * Sin(a), -136 * Cos(a), (i % 3 == 0 ? 146 : 142) * Sin(a), -(i % 3 == 0 ? 146 : 142) * Cos(a)); if (i % 3 == 0) Turned((i * 5).ToString(), "Georgia", 11, ink, 150 * Sin(a), -150 * Cos(a), a); }
            for (int k = -1; k <= 1; k++) { double a = -45 + min * 1.5 + k * 90; if (Math.Abs(a) > 62) continue; At(115, 176, a); O(k == 0 ? accent : A(accent, 90), 0, -104, 25); Poly(k == 0 ? accent : A(accent, 90), -6, -127, 6, -127, 0, -134); T(((now.Hour + k + 23) % 12 + 1).ToString(), "Georgia", 28, card, 0, -94); }
            At(115, 0); T(info, "Georgia/", 14, ink, 0, 132); if (seconds) for (int i = 0; i < 12; i++) O(i <= sn / 5 ? accent : A(ink, 60), -44 + i * 8, 106, 2);
        });
        F("Retrograde", 240, 150, 0xF7F7F2, 0xF25F5C, 0x247BA0, () =>
        {
            Pn(75); Mid(); At(120, 126); for (int i = 0; i <= 12; i++) { double a = -90 + i * 15; Turned(i == 0 ? "0" : i.ToString(), "Bahnschrift", 11, ink, 66 * Sin(a), -66 * Cos(a), a); } for (int i = 0; i <= 60; i++) { double a = -90 + i * 3; Lf(ink, i % 5 == 0 ? 2 : 0.8f, 88 * Sin(a), -88 * Cos(a), (i % 5 == 0 ? 98 : 94) * Sin(a), -(i % 5 == 0 ? 98 : 94) * Cos(a)); }
            Hd(-90 + hour % 12 * 15, 0, 58, 7, C(0xFFE066), 2); Hd(-90 + min * 3, 0, 86, 4, ink, 2); O(accent, 0, 0, 9); T(ss, "Bahnschrift", 11, ink, 0, 4);
        });
        F("Tank", 160, 210, 0x1F1B18, 0x27408B, 0xF5EFE0, () =>
        {
            R(gold, 0, 0, W, H, 14); R(card, 9, 9, W - 18, H - 18, 5); RL(ink, 0.8f, W / 2 - 34, H / 2 - 52, 68, 104); RL(ink, 0.8f, W / 2 - 39, H / 2 - 57, 78, 114); Mid(); float sx = (W - 60) / 2, sy = (H - 52) / 2; string[] n = Roman.Split(' ');
            for (int i = 0; i < 12; i++) { double a = i * 30; float k = 1 / Math.Max(Math.Abs(Sin(a)) / sx, Math.Abs(Cos(a)) / sy); At(80 + k * Sin(a), 105 - k * Cos(a), a); T(n[i], "Times New Roman*", 17, ink, 0, 6); }
            At(80, 105); Hands(3, 38, 58, 6, accent); O(accent, 0, 0, 3);
        });
        F("Single dot", 200, 200, 0xF2F2F2, 0xD9B45B, 0x0C0C0D, () => { Dl(); OG(C(0xF7E3A8), accent, 45, 0, -74, 11); Hands(6, 52, 80, 3.6f, ink); if (seconds) O(A(ink, 120), 90 * Sin(aS), -90 * Cos(aS), 2); O(ink, 0, 0, 4); });
        F("Mystery", 200, 200, 0xFFFFFF, 0xFFC857, 0xFFFFFF, () => { Dl(); OL(accent, 7, 0, 0, 94); OL(A(ink, 160), 1.5f, 0, 0, 86); Tk(12, 78, 86, 4, accent, 0, LineCap.Round); Hands(1, 44, 72, 15, ink); if (seconds) Star(accent, 78 * Sin(aS), -78 * Cos(aS), 7, 4); }, 26);
        F("Quarter giants", 200, 200, 0xFFF8F0, 0xF4A259, 0x5B2333, () => { Dl(); T("12", "Georgia*", 52, ink, 0, -44); T("6", "Georgia*", 52, ink, 0, 80); T("3", "Georgia*", 52, ink, 72, 16); T("9", "Georgia*", 52, ink, -72, 16); Hands(2, 46, 76, 9, accent); Sweep(14, 84, 1.4f, ink); O(ink, 0, 0, 5); });
        F("Half roman", 200, 200, 0xE9DAB7, 0xE9DAB7, 0x2E2A25, () => { Dl(); Tk(60, 90, 95, 1, ink, 5); Tk(12, 88, 95, 3, ink); Poly(ink, -9, -84, 9, -84, 0, -66); Nums(". I II . 4 5 . 7 8 . X XI", 70, "Georgia", 21, ink); foreach (int a in new[] { 90, 180, 270 }) { At(100, 100, a); R(ink, -4, -84, 8, 24); } At(100, 100); R(card, -7, -64, 14, 6); Hands(4, 48, 74, 6, ink); Sweep(18, 82, 1.2f, accent); });
        F("Diner", 200, 200, 0xB3001B, 0x111111, 0xFFFFFF, () => { R(ink, 0, 0, W, H, Rnd2); Mid(); At(100, 100); OL(C(0xE7E9EB), 5, 0, 0, 89); O(card, 0, 0, 86); Nums(Arabic, 68, "Arial Black", 21, accent); Hands(2, 44, 66, 9, accent); Sweep(18, 74, 2, ink); O(ink, 0, 0, 6); });
        F("Turning dial", 200, 200, 0x283618, 0xBC6C25, 0xFEFAE0, () => { Dl(); At(100, 100, -aH); Nums(Arabic, 72, "Segoe UI Semibold", 24, ink, true); Tk(48, 88, 94, 1.2f, A(ink, 150)); At(100, 100); Poly(accent, -9, -99, 9, -99, 0, -82); O(C(0x606C38), 0, 0, 44); T(mm, "Segoe UI Light", 46, card, 0, 16); T(info, "Segoe UI", 9.5f, card, 0, 31); });
        F("Disc hands", 200, 200, 0xFFFFFF, 0xFF7F51, 0x2D3047, () => { Dl(); O(C(0x419D78), 0, 0, 92); O(C(0x2D3047), 84 * Sin(aM), -84 * Cos(aM), 5); O(C(0xE0A458), 0, 0, 72); O(card, 60 * Sin(aH), -60 * Cos(aH), 7); O(card, 0, 0, 46); T(time, "Segoe UI Semibold", 27, ink, 0, 9); if (seconds) O(accent, 38 * Sin(aS), -38 * Cos(aS), 3.5f); });
        F("Sector dial", 200, 200, 0x2B2B2B, 0x8C2F39, 0xD9D4C7, () => { Dl(); O(C(0xEAE6DB), 0, 0, 76); O(card, 0, 0, 40); OL(ink, 1, 0, 0, 76); OL(ink, 1, 0, 0, 40); OL(ink, 1, 0, 0, 92); Tk(60, 88, 92, 1, ink); Tk(12, 40, 76, 1, ink); Nums(Arabic, 58, "Bahnschrift Light", 15, ink, false, 3); Hands(8, 38, 74, 6, ink); Sweep(18, 86, 1.1f, accent); O(ink, 0, 0, 3.5f); });
        F("Pocket watch", 200, 236, 0x1A1A1A, 0xB3201D, 0xFFFDF6, () =>
        {
            Mid(); At(100, 0); OL(gold, 6, 0, 17, 13); R(gold, -9, 24, 18, 16, 3); At(100, 136); OG(C(0xE7C77F), C(0x8F6521), 45, 0, 0, 99); O(card, 0, 0, 88); Tk(60, 82, 87, 1, ink); Nums(Arabic, 70, "Times New Roman*", 22, ink); T("12", "Times New Roman*", 22, accent, 0, -62);
            OL(ink, 0.8f, 0, 42, 18); Tk(12, 15, 18, 1, ink); At(100, 178); if (seconds) Hd(aS, 4, 15, 1.2f, ink); At(100, 136); Hands(4, 46, 74, 6, C(0x1D2F6F)); O(C(0x1D2F6F), 0, 0, 4);
        });
        F("World ring", 220, 220, 0xECF8F8, 0xF9C74F, 0x0A3D62, () =>
        {
            Dl(); At(110, 110); string[] city = { "London", "Paris", "Cairo", "Moscow", "Dubai", "Karachi", "Dhaka", "Bangkok", "Beijing", "Tokyo", "Sydney", "Noumea", "Auckland", "Midway", "Hawaii", "Alaska", "L.A.", "Denver", "Chicago", "New York", "Halifax", "Rio", "Azores", "Dakar" };
            double utc = now.ToUniversalTime().TimeOfDay.TotalHours; for (int i = 0; i < 24; i++) { double a = i * 15; bool on = (int)Math.Round((now - now.ToUniversalTime()).TotalHours + 24) % 24 == i; At(110, 110, a - 90); T(city[i], "Segoe UI", 9, on ? accent : A(ink, 190), 104, 3, 1); }
            At(110, 110); O(C(0x3C6E91), 0, 0, 62); Tk(12, 52, 58, 2.4f, ink); Hands(6, 32, 50, 4.5f, ink); Sweep(12, 54, 1.2f, accent); O(accent, 0, 0, 3.5f);
        });
        F("Carried minutes", 200, 200, 0x11151C, 0xD66853, 0xF0EFF4, () => { Dl(); Tk(60, 90, 94, 1, A(ink, 120)); Hd(aH, 0, 42, 9, ink); Hd(aM, 0, 52, 4, accent); O(ink, 0, 0, 7); O(accent, 70 * Sin(aM), -70 * Cos(aM), 21); T(mm, "Segoe UI Semibold", 22, card, 70 * Sin(aM), -70 * Cos(aM) + 8); if (seconds) O(ink, 92 * Sin(aS), -92 * Cos(aS), 3); });
        F("Number rings", 220, 220, 0xF8F9FA, 0xFFBE0B, 0x212529, () =>
        {
            Dl(); At(110, 110); for (int i = 0; i < 12; i++) { At(110, 110, i * 30 - aH + 90); T((i == 0 ? 12 : i).ToString(), "Bahnschrift", 21, i == (int)Math.Round(hour) % 12 ? ink : A(ink, 75), 0, -36); }
            for (int i = 0; i < 60; i += 5) { At(110, 110, (i - min) * 6 + 90); T(i.ToString("00"), "Bahnschrift", 17, A(ink, 90), 0, -72); } At(110, 110); R(accent, 34, -16, 78, 32, 8); T(hh, "Bahnschrift SemiBold", 22, card, 52, 8); T(mm, "Bahnschrift SemiBold", 22, card, 88, 8);
        }, 255, Roll);
        F("Compass", 200, 200, 0x3A2E1F, 0xB22222, 0xEBD9B4, () => { Dl(); OL(C(0x9C7A3C), 6, 0, 0, 96); for (int i = 0; i < 2; i++) for (int k = 0; k < 4; k++) { At(100, 100, k * 90 + i * 45); float r = i == 0 ? 62 : 40; Poly(A(ink, i == 0 ? 120 : 70), 0, -r, 8, -8, 0, 0); Poly(A(ink, 40), 0, -r, -8, -8, 0, 0); } At(100, 100); Tk(72, 84, 90, 0.9f, ink); Nums("XII III VI IX", 74, "Palatino Linotype*", 15, ink); Hd(aH, 40, 44, 16, ink, 1); Hd(aM, 0, 78, 9, accent, 1); O(C(0x9C7A3C), 0, 0, 6); });
        F("Atomic starburst", 220, 220, 0x2B2118, 0xD1495B, 0xEDAE49, () => { Mid(); for (int i = 0; i < 24; i++) { At(110, 110, i * 15); if (i % 2 == 0) { Ln(C(0x8D5B2C), 3, 0, -50, 0, -94); O(i % 4 == 0 ? accent : C(0x00798C), 0, -98, 9); } else Poly(C(0x8D5B2C), -4, -50, 4, -50, 0, -82); } At(110, 110); O(card, 0, 0, 54); OL(C(0x8D5B2C), 3, 0, 0, 54); Tk(12, 44, 49, 2, ink); Hands(1, 32, 46, 9, ink); Sweep(10, 46, 1.2f, accent); O(accent, 0, 0, 4); });
        F("Seventies cushion", 200, 190, 0xFFF3E0, 0xFFD23F, 0x9E2A2B, () => { Scene(62, C(0x540B0E), 6, () => { R(card, 0, 0, W, H); Mid(); At(100, 95); foreach (int i in new[] { 4, 3, 2, 1 }) R(Mix(C(0xE09F3E), card, i / 5.0), -24 * i, -22 * i, 48 * i, 44 * i, 20 + 8 * i); }); Mid(); At(100, 95); Tk(12, 72, 82, 7, ink, 0, LineCap.Round); Hands(0, 40, 62, 8, ink); Sweep(14, 68, 2.4f, accent); O(accent, 0, 0, 7); });
        F("Marble", 200, 200, 0x3A3A3A, 0xB8893B, 0xF4F2EF, () => { Scene(Rnd2, gold, 6, () => { R(card, 0, 0, W, H); for (int i = 0; i < 7; i++) { float y = i * 34 - 20; Curve(C(0x8E9299, 70 - i * 6), 1 + i % 3, -5, y, W * 0.3f, y + 40 * Rnd(i), W * 0.55f, y + 10 + 30 * Rnd(i + 5), W + 5, y + 70 * Rnd(i + 9)); Curve(C(0x8E9299, 22), 9, -5, y, W * 0.35f, y + 44 * Rnd(i), W + 5, y + 60 * Rnd(i + 9)); } }); Mid(); At(100, 100); Tk(12, 72, 84, 3, accent); Hands(1, 46, 72, 9, accent); Sweep(16, 80, 1.1f, ink); O(accent, 0, 0, 5); });
        F("Oak and brass", 200, 200, 0xF7E7C1, 0xE8B34B, 0x7A4A24, () => { Scene(Rnd2, C(0x4F2D14), 5, () => { R(card, 0, 0, W, H); for (int i = 0; i < 16; i++) { float y = i * H / 15; Curve(C(i % 2 == 0 ? 0x5E3717 : 0x96622F, 130), 1.5f + 2 * Rnd(i), -5, y, W * 0.3f, y + 5 * Rnd(i), W * 0.6f, y - 6 * Rnd(i + 3), W + 5, y + 3); } }); Mid(); At(100, 100); for (int i = 0; i < 12; i++) O(accent, 80 * Sin(i * 30), -80 * Cos(i * 30), i % 3 == 0 ? 6 : 3.4f); Hands(6, 48, 74, 6, accent); O(accent, 0, 0, 7); });
        F("Concrete", 200, 200, 0x2E3032, 0xE4572E, 0xA7ABAE, () => { Scene(12, C(0x8E9295), 3, () => { R(card, 0, 0, W, H); Specks(C(0x6E7376, 120), 160, 1.6f); Specks(C(0xD5D9DB, 120), 90, 1.4f, 700); }); Mid(); At(100, 100); foreach (string s in new[] { "12", "3", "6", "9" }) { float x = s == "3" ? 66 : s == "9" ? -66 : 0, y = s == "12" ? -52 : s == "6" ? 82 : 14; T(s, "Bahnschrift SemiBold", 42, C(0x8A8F92), x, y, 0.5f, Carved(C(0xD9DDDF), C(0x5E6366), 1.2f)); } Hands(6, 44, 72, 7, ink); Sweep(18, 76, 2, accent); O(ink, 0, 0, 7); });
        F("Day and night", 210, 210, 0xFFFFFF, 0xFFB703, 0x1B263B, () => { Dl(); At(105, 105); Pie(C(0x8ECAE6), 0, 0, 101, 90, 180); O(card, 0, 0, 62); Nums("24 1 2 3 4 5 6 7 8 9 10 11 12 13 14 15 16 17 18 19 20 21 22 23", 84, "Segoe UI Semibold", 12, C(0x0D1B2A), false, 2); R(card, -99, -9, 32, 9); R(card, 67, -9, 32, 9); for (int i = 0; i < 24; i += 2) if (i < 6 || i > 18) T(i == 0 ? "24" : i.ToString(), "Segoe UI Semibold", 12, ink, 84 * Sin(i * 15), -84 * Cos(i * 15) + 4.3f); O(accent, 52 * Sin(hour * 15), -52 * Cos(hour * 15), 8); T(time, "Segoe UI Light", 32, ink, 0, 11); });
        F("Carbon sport", 200, 200, 0xF5F5F5, 0xF5F749, 0x16181A, () => { Scene(Rnd2, C(0x3A3E42), 9, () => { using (Brush b = new HatchBrush(HatchStyle.LargeCheckerBoard, C(0x1F2225), card)) g.FillRectangle(b, 0, 0, W, H); }); Mid(); At(100, 100); Nums("60 5 10 15 20 25 30 35 40 45 50 55", 79, "Bahnschrift SemiBold", 12, accent, true); Tk(60, 60, 66, 1.4f, ink, 5); Tk(12, 54, 66, 4, ink); Hands(3, 40, 60, 9, ink); Sweep(18, 64, 2, accent, 7); O(accent, 0, 0, 5); T(sdate, "Bahnschrift", 11, A(ink, 200), 0, 36); });
        F("Bullseye", 200, 200, 0x0E0E0E, 0xE63946, 0xFFFFFF, () => { Dl(); O(ink, 0, 0, 80); O(card, 0, 0, 58); O(ink, 0, 0, 36); O(accent, 0, 0, 14); foreach (float[] h in new[] { new[] { (float)aH, 58f, 22f }, new[] { (float)aM, 80f, 22f } }) { At(100, 100, h[0]); R(accent, -4, -h[1], 8, h[2], 0); } At(100, 100); if (seconds) O(accent, 90 * Sin(aS), -90 * Cos(aS), 5); });
    }
}
