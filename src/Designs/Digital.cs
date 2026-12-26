using System.Drawing;
using System.Drawing.Drawing2D;

static partial class DeskClock
{
    static void Digital()
    {
        kind = 0;
        F("Half and half", 260, 120, 0xF4F1EA, 0xE4572E, 0x17181C, () =>
        {
            Scene(20, card, 1.5f, () => { R(card, 0, 0, W, H); R(ink, W / 2, 0, W / 2, H); });
            T(hh, "Segoe UI Black", 76, ink, W / 4 + 2, H / 2 + 27); T(mm, "Segoe UI Black", 76, card, W * 3 / 4 - 2, H / 2 + 27);
            O(accent, W / 2, H / 2, 19); T(ss, "Segoe UI Semibold", 17, ink, W / 2, H / 2 + 6);
        });
        F("Cropped corner", 220, 160, 0xFFFFFF, 0xFFD166, 0x3A2E8C, () =>
        {
            Scene(24, card, 1.5f, () => { R(card, 0, 0, W, H); T(hh, "Segoe UI Black", 190, A(ink, 235), -12, H + 22, 0); });
            T(mm, "Segoe UI Light", 54, accent, W - 16, 52, 1); T(ss, "Segoe UI", 16, A(ink, 190), W - 18, 74, 1); T(info, "Segoe UI Semibold", 13, ink, W - 18, H - 16, 1);
        });
        F("Fine line", 280, 104, 0x1C2321, 0x2A9D8F, 0xF3F5F2, () =>
        {
            Pn(4); T(time, "Segoe UI Light", 60, ink, 22, H / 2 + 14, 0, null, 4); T(info, "Segoe UI", 13, dim, W - 22, H / 2 + 12, 1);
            R(A(ink, 28), 22, H - 22, W - 44, 2); R(accent, 22, H - 23, (float)((W - 44) * sec / 60), 4, 2);
        });
        F("Viewfinder", 260, 140, 0xFFFFFF, 0xFF3B30, 0x101214, () =>
        {
            Pn(6);
            foreach (int i in new[] { 0, 1, 2, 3 }) { float x = i % 2 == 0 ? 14 : W - 14, y = i < 2 ? 14 : H - 14, dx = i % 2 == 0 ? 26 : -26, dy = i < 2 ? 22 : -22; PolyL(ink, 2.4f, x + dx, y, x, y, x, y + dy); }
            Lf(A(ink, 70), 1, W / 2 - 9, H - 26, W / 2 + 9, H - 26); Lf(A(ink, 70), 1, W / 2, H - 35, W / 2, H - 17);
            T(time, "Bahnschrift SemiBold", 58, ink, W / 2, H / 2 + 18); if (seconds) O(sn % 2 == 0 ? accent : A(accent, 90), 32, 33, 4.5f);
            T(ss, "Consolas", 14, ink, 42, 38, 0); T(sdate, "Consolas", 13, dim, W - 28, 38, 1);
        });
        F("Slash", 200, 180, 0xF7F7FF, 0xFF4D6D, 0x14213D, () =>
        {
            Pn(26); Ln(accent, 7, W * 0.27f, H * 0.80f, W * 0.73f, H * 0.20f);
            T(hh, "Bahnschrift", 72, ink, 16, 76, 0); T(mm, "Bahnschrift", 72, ink, W - 16, H - 24, 1); T(ss, "Bahnschrift Light", 22, accent, W - 20, 36, 1); T(info, "Segoe UI", 12, dim, 20, H - 18, 0);
        });
        F("Sixty ticks", 300, 110, 0xE9F5F2, 0x5EEAD4, 0x0B2B2A, () =>
        {
            Pn(14); T(time, "Segoe UI Semilight", 54, ink, W / 2, H / 2 + 8);
            for (int i = 0; i < 60; i++) { bool on = seconds && i == sn; R(i <= sn && seconds ? accent : A(ink, 60), 18 + i * (W - 38) / 59f, H - 20 - (on ? 14 : i % 5 == 0 ? 8 : 4), 2, on ? 14 : i % 5 == 0 ? 8 : 4); }
            T(sdate, "Segoe UI", 12, dim, 18, 24, 0); T(half, "Segoe UI Semibold", 12, dim, W - 18, 24, 1);
        });
        F("Notch", 260, 116, 0x101010, 0xFFFFFF, 0xFFC93C, () =>
        {
            Pn(26); R(ink, W / 2 - 44, -14, 88, 40, 14); T(small, "Bahnschrift", 17, accent, W / 2, 19);
            T(hh, "Bahnschrift", 70, ink, W / 2 - 16, H / 2 + 38, 1); T(mm, "Bahnschrift", 70, ink, W / 2 + 16, H / 2 + 38, 0); R(ink, W / 2 - 5, H / 2 + 8, 10, 10); 
            T(ddd, "Segoe UI Semibold", 12, ink, 18, 24, 0); T(mdate, "Segoe UI Semibold", 12, ink, W - 18, 24, 1);
        });
        F("Tucked cards", 270, 110, 0xFFFFFF, 0xF72585, 0x3F37C9, () =>
        {
            float u = (W - 20) / 3;
            R(C(0x4CC9F0), u * 1.85f, 14, u * 1.15f + 20, H - 28, 18); R(accent, u * 0.95f, 7, u * 1.15f + 20, H - 14, 20); R(card, 0, 0, u * 1.15f + 6, H, 24);
            T(hh, "Segoe UI Black", 56, ink, u * 0.58f + 3, H / 2 + 20); T(mm, "Segoe UI Black", 48, ink, u * 1.62f + 12, H / 2 + 17); T(ss, "Segoe UI Black", 36, C(0x0B1957), u * 2.6f + 12, H / 2 + 13);
        });
        F("Staircase", 240, 170, 0xFFFFFF, 0xFFB703, 0x023047, () =>
        {
            float u = W / 4;
            for (int i = 0; i < 4; i++) { float top = H - 62 - i * (H - 116) / 4; R(Mix(card, C(0x219EBC), i / 3.0), i * u, top + 50 - 44, u + 0.5f, H - top - 6, 0); T(digits[i], "Segoe UI Semibold", 60, i < 2 ? ink : accent, i * u + u / 2, top); }
            T(info, "Segoe UI", 13, A(ink, 200), 12, H - 12, 0);
        }, 255, Bounce);
        F("Horizon type", 280, 120, 0xFF9F1C, 0x2EC4B6, 0x011627, () =>
        {
            Pn(18); T(time, "Segoe UI Black", 84, ink, W / 2, H / 2 + 31, 0.5f, Split(accent, 0.56)); R(card, 20, H / 2 + 3, W - 40, 3);
        });
        F("Frosted layers", 260, 150, 0xFFFFFF, 0xBDE0FE, 0x5E60CE, () =>
        {
            R(A(card, 70), 34, 0, W - 68, 60, 16); R(A(card, 130), 18, 14, W - 36, 80, 18); R(card, 0, 30, W, H - 30, 22);
            T(time, "Segoe UI", 62, ink, 22, H / 2 + 38, 0); T(ss, "Segoe UI Light", 26, accent, W - 20, H / 2 + 38, 1); T(date, "Segoe UI", 13, A(ink, 210), 25, H - 16, 0);
        });
        F("Big minute", 230, 170, 0x2B2D42, 0xEF233C, 0xEDF2F4, () =>
        {
            Pn(0); T(mm, "Bahnschrift Condensed", 190, ink, W - 12, H - 20, 1); T(hh, "Bahnschrift SemiBold", 44, accent, 14, 48, 0); R(accent, 16, 58, 34, 5); T(ss, "Bahnschrift Light", 22, ink, 16, 88, 0); T(ddd, "Bahnschrift", 15, dim, 16, H - 32, 0); T(mdate, "Bahnschrift", 15, dim, 16, H - 16, 0);
        });
        F("Totem", 84, 240, 0xFDFCDC, 0xF07167, 0x0081A7, () =>
        {
            Pn(42); float u = (H - 44) / 4;
            for (int i = 0; i < 4; i++) { if (i == 2) O(accent, W / 2, 22 + 2 * u, 4); T(digits[i], "Segoe UI Light", 56, ink, W / 2, 22 + u * i + u / 2 + 20); }
        }, 255, Roll);
        F("Filling up", 280, 110, 0x5B5F97, 0xFFC145, 0xFFFFFB, () =>
        {
            Pn(16); float w = Width(time.n, "Segoe UI Black", 88), x = W / 2 - w / 2, part = (float)(sec / 60) * w;
            T(time, "Segoe UI Black", 88, A(ink, 48), W / 2, H / 2 + 31);
            GraphicsState keep = g.Save(); g.SetClip(new RectangleF(0, 0, seconds ? x + part : W, H), CombineMode.Intersect); T(time, "Segoe UI Black", 88, ink, W / 2, H / 2 + 31); g.Restore(keep);
            if (seconds) R(accent, x + part - 1.5f, 12, 3, H - 24, 1.5f);
        });
        F("Day line", 300, 120, 0xF1FAEE, 0xE63946, 0x1D3557, () =>
        {
            Pn(18); float x = 24 + (float)(hour / 24) * (W - 48);
            Lf(A(ink, 90), 2, 24, H - 34, W - 24, H - 34); for (int i = 0; i <= 24; i += 3) { Lf(A(ink, 140), 1.5f, 24 + i * (W - 48) / 24, H - 38, 24 + i * (W - 48) / 24, H - 30); T(i.ToString(), "Segoe UI", 10, dim, 24 + i * (W - 48) / 24, H - 15); }
            float c = System.Math.Max(58, System.Math.Min(W - 58, x)); R(accent, c - 48, 14, 96, 42, 10); Poly(accent, x - 7, 55, x + 7, 55, x, H - 40); T(time, "Segoe UI Semibold", 31, ink, c, 46);
        });
        F("Side rail", 260, 130, 0x22223B, 0xF2E9E4, 0xC9ADA7, () =>
        {
            Pn(20); Scene(20, card, 1.5f, () => { R(card, 0, 0, W, H); R(ink, 0, 0, 44, H); }); Turned(day == "" ? half : day, "Segoe UI Semibold", 17, accent, 28, H / 2, -90);
            T(time, "Segoe UI Light", 66, ink, 60, H / 2 + 14, 0); T(ss, "Segoe UI Semibold", 15, ink, 64, H / 2 + 40, 0); T(mdate, "Segoe UI", 14, ink, W - 18, H / 2 + 40, 1);
        });
        F("Four rooms", 190, 190, 0xFFFFFF, 0xFFFFFF, 0x264653, () =>
        {
            int[] c = { 0x264653, 0x2A9D8F, 0xE76F51, 0xE9C46A }; float w = (W - 6) / 2, h = (H - 6) / 2;
            for (int i = 0; i < 4; i++) { float x = i % 2 * (w + 6), y = i / 2 * (h + 6); R(i == 0 ? card : C(c[i]), x, y, w, h, 20); T(digits[i], "Bahnschrift SemiBold", 74, i == 3 ? C(0x264653) : ink, x + w / 2, y + h / 2 + 26); }
        }, 255, Zoom);
        F("Week chips", 290, 124, 0xEDEDE9, 0x80ED99, 0x22577A, () =>
        {
            Pn(20); T(time, "Segoe UI Semibold", 52, ink, 20, 62, 0); T(ss, "Segoe UI", 20, accent, W - 20, 62, 1); T(half, "Segoe UI", 12, dim, W - 20, 34, 1);
            float u = (W - 34) / 7;
            for (int i = 0; i < 7; i++) { bool on = showDate && (int)now.DayOfWeek == (i + 1) % 7; R(on ? accent : A(ink, 30), 17 + i * u + 2, H - 44, u - 4, 26, 13); T("MTWTFSS".Substring(i, 1), "Segoe UI Semibold", 13, on ? card : dim, 17 + i * u + u / 2, H - 26); }
        });
        F("Solid and hollow", 280, 110, 0xFFFFFF, 0xFF6B6B, 0x0B0C10, () =>
        {
            Pn(12); T(hh, "Arial Black", 78, ink, W / 2 - 8, H / 2 + 28, 1); T(mm, "Arial Black", 78, accent, W / 2 + 8, H / 2 + 28, 0, Outline(1.8f));
        });
        F("Giant colon", 280, 120, 0x1B1B1E, 0xFB3640, 0xF5F3F4, () =>
        {
            Pn(60); float beat = seconds && sn % 2 == 0 ? 17 - 3 * ease : 14 + 3 * ease;
            O(accent, W / 2, H / 2 - 23, beat); O(ink, W / 2, H / 2 + 23, 31 - beat); T(hh, "Segoe UI Light", 74, ink, W / 2 - 34, H / 2 + 26, 1); T(mm, "Segoe UI Light", 74, ink, W / 2 + 34, H / 2 + 26, 0);
        });
        F("Soft aurora", 270, 130, 0xFFFFFF, 0xFFFFFF, 0x2D1E5F, () =>
        {
            Scene(24, C(0x6D4FC2), 1.5f, () => { R(card, 0, 0, W, H); Glow(C(0xFF5C8A, 230), W * 0.15f, H * 1.0f, 120); Glow(C(0x35D0FF, 210), W * 0.85f, 10, 120); Glow(C(0xFFB347, 170), W * 0.6f, H * 1.1f, 90); });
            T(time, "Segoe UI Semibold", 64, ink, W / 2, H / 2 + 18); T(date, "Segoe UI", 13, A(ink, 225), W / 2, H - 20);
        });
        F("Blinds", 280, 120, 0x0D1B2A, 0x778DA9, 0xE0E1DD, () =>
        {
            Pn(8); T(time, "Segoe UI Black", 92, ink, W / 2, H / 2 + 33, 0.5f, Striped(A(card, 0), 8, 90, 0.72)); 
        }, 255, Wipe);
        F("Overlapping bubbles", 290, 112, 0xFFFFFF, 0xFF006E, 0x3A86FF, () =>
        {
            int[] c = { 0x3A86FF, 0x8338EC, 0xFF006E, 0xFB5607 }; float u = (W - 104) / 3;
            for (int i = 0; i < 4; i++) O(C(c[i], 205), 52 + i * u, H / 2, 51); for (int i = 0; i < 4; i++) T(digits[i], "Segoe UI Semibold", 58, ink, 52 + i * u, H / 2 + 21);
        }, 255, Bounce);
        F("Ledger", 200, 170, 0x2F3E46, 0x52796F, 0xCAD2C5, () =>
        {
            Pn(10); V[] v = { hh, mm, ss }; string[] n = { "hours", "minutes", "seconds" }; float u = (H - 20) / 3;
            for (int i = 0; i < 3; i++) { float y = 10 + u * i; if (i > 0) R(A(ink, 70), 18, y, W - 36, 1); T(n[i], "Segoe UI", 14, accent, 18, y + u / 2 + 11, 0); T(v[i], "Segoe UI Semibold", 38, ink, W - 18, y + u / 2 + 14, 1); }
        });
        F("Ribbon bar", 320, 44, 0xFFFFFF, 0x06D6A0, 0x26233A, () =>
        {
            Pn(22); R(accent, 4, 4, 92, H - 8, 18); T(time, "Segoe UI Semibold", 23, card, 50, H / 2 + 8); T(date, "Segoe UI", 13, ink, 110, H / 2 + 5, 0); T(small, "Segoe UI", 15, accent, W - 18, H / 2 + 5, 1);
        });
        F("Off-stage ring", 250, 140, 0x31572C, 0xECF39E, 0x90A955, () =>
        {
            Scene(28, card, 1.5f, () => { R(card, 0, 0, W, H); OL(A(ink, 60), 26, W - 20, H - 8, 92); ArcF(accent, 26, W - 20, H - 8, 92, 180, min * 6); });
            T(time, "Segoe UI Semibold", 56, ink, 22, 66, 0); T(info, "Segoe UI", 14, ink, 25, 90, 0); T(ss, "Segoe UI Semibold", 24, ink, 25, H - 18, 0);
        });
        F("Date block", 280, 108, 0x353535, 0xD62828, 0xFFFFFF, () =>
        {
            Pn(16); R(accent, 0, 0, 96, H, 16); R(accent, 60, 0, 36, H); T(dd == "" ? half : dd, "Segoe UI Black", 52, card, 48, H / 2 + 20); T(mmm, "Segoe UI Semibold", 15, card, 48, H / 2 + 41); T(ddd, "Segoe UI Semibold", 14, card, 48, 25);
            T(time, "Segoe UI Light", 60, ink, 96 + (W - 96) / 2, H / 2 + 21);
        });
    }
}
