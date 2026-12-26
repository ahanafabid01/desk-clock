using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using Microsoft.Win32;

[assembly: AssemblyTitle("Desk Clock")]
[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8")] // enables per-monitor DPI in the main window
[assembly: DefaultDllImportSearchPaths(DllImportSearchPath.System32)]

static partial class DeskClock
{
    // ---------------------------------------------------------------- settings
    static readonly string[] Sizes = { "Small", "Medium", "Large", "Extra large", "Huge" };
    static readonly int[] SizeScale = { 750, 1000, 1400, 2000, 3000 };   // thousandths; dragging an edge gives any size between
    const int MinScale = 400, MaxScale = 6000;
    static readonly string[] Opacities = { "100%", "85%", "70%", "50%" };
    static readonly byte[] Alpha = { 255, 217, 178, 128 };
    static readonly string[] Themes = { "Dark", "Light" };
    static readonly string[] Backgrounds = { "Default", "Solid", "75%", "50%", "25%", "None" };
    static readonly int[] BackAlpha = { -1, 255, 191, 128, 64, 0 };
    static readonly string[] Fonts = { "Original", "Bahnschrift", "Consolas", "Georgia", "Impact", "Trebuchet MS", "Comic Sans MS", "Segoe Print", "Ink Free" };
    static readonly float[] FontScale = { 1f, 0.95f, 0.85f, 0.88f, 0.95f, 0.95f, 0.85f, 0.75f, 0.8f }; // keeps each inside the layout

#if TEST
    const string Id = "DeskClockTest";                           // isolated from the real clock and its settings
#else
    const string Id = "DeskClock";
#endif
    const string Key = @"HKEY_CURRENT_USER\Software\" + Id;
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const int Unset = int.MinValue;

    static int style, scale, scaleY, opacity, theme, background, font, posX, posY;
    static int textRgb = -1, accentRgb = -1, backRgb = -1;       // 0xRRGGBB, or -1 to follow the theme
    static bool seconds, showDate = true, h24, onTop, locked, visible;

    static int Get(string name, int fallback, int min, int max)
    {
        int? v = Registry.GetValue(Key, name, null) as int?;
        return v.HasValue && v.Value >= min && v.Value <= max ? v.Value : fallback;
    }

    // "Animation effects" in Windows settings. When off, digits only fade until the user picks a design or an effect.
    static bool SystemAnimates
    {
        get
        {
            int on;
            return !SystemParametersInfo(0x1042, 0, out on, 0) || on != 0; // SPI_GETCLIENTAREAANIMATION
        }
    }

    [DllImport("user32.dll")] static extern bool SystemParametersInfo(uint action, uint p, out int value, uint flags);

    static void Load()
    {
        bool sys24 = DateTimeFormatInfo.CurrentInfo.ShortTimePattern.Contains("H");
        style = Get("Style", Glass, 0, Faces.Count - 1);
        scale = Get("Scale", SizeScale[Get("Size", 1, 0, Sizes.Length - 1)], MinScale, MaxScale); // "Size": before version 1.5
        scaleY = Get("ScaleY", scale, MinScale, MaxScale);
        opacity = Get("Opacity", 0, 0, Opacities.Length - 1);
        theme = Get("Theme", 0, 0, Themes.Length - 1);
        background = Get("Background", 0, 0, Backgrounds.Length - 1);
        effectChoice = Get("Effect", SystemAnimates ? Own : Fade, 0, Own);
        if (effectChoice >= Effects.Length) effectChoice = Own;
        smooth = Get("Smooth", 0, 0, 1) == 1;
        font = Get("Font", 0, 0, Fonts.Length - 1);
        textRgb = Get("TextColor", -1, 0, 0xFFFFFF);
        accentRgb = Get("AccentColor", -1, 0, 0xFFFFFF);
        backRgb = Get("BackColor", -1, 0, 0xFFFFFF);
        showDate = Get("ShowDate", 1, 0, 1) == 1;
        seconds = Get("Seconds", 1, 0, 1) == 1;
        h24 = Get("H24", sys24 ? 1 : 0, 0, 1) == 1;
        onTop = Get("OnTop", 0, 0, 1) == 1;
        locked = Get("Locked", 0, 0, 1) == 1;
        visible = Get("Visible", 1, 0, 1) == 1;
        posX = Get("X", Unset, -100000, 100000);
        posY = Get("Y", Unset, -100000, 100000);
    }

    static void Save()
    {
        Action<string, int> set = (n, v) => Registry.SetValue(Key, n, v, RegistryValueKind.DWord);
        set("Style", style); set("Scale", scale); set("ScaleY", scaleY); set("Opacity", opacity); set("Theme", theme);
        set("Background", background); set("Font", font); set("ShowDate", showDate ? 1 : 0);
        set("Effect", effectChoice); set("Smooth", smooth ? 1 : 0);
        set("TextColor", textRgb); set("AccentColor", accentRgb); set("BackColor", backRgb);
        set("Seconds", seconds ? 1 : 0); set("H24", h24 ? 1 : 0); set("OnTop", onTop ? 1 : 0);
        set("Locked", locked ? 1 : 0); set("Visible", visible ? 1 : 0);
        set("X", posX); set("Y", posY);
#if !CHECK
        Broadcast(SAY_CHANGED);
#endif
    }

    static string ExePath { get { return Assembly.GetExecutingAssembly().Location; } }

    static bool AutoStart
    {
        get
        {
            using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey))
                return k != null && (k.GetValue(Id) as string ?? "").StartsWith("\"" + ExePath + "\"", StringComparison.OrdinalIgnoreCase);
        }
        set
        {
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RunKey))
                if (value) k.SetValue(Id, "\"" + ExePath + "\" --tray"); else k.DeleteValue(Id, false);
        }
    }

    // ---------------------------------------------------------------- pure logic
    static readonly string[] HourNames = { "twelve", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten", "eleven" };
    static readonly string[] MinuteNames = { "", "five", "ten", "quarter", "twenty", "twenty-five", "half" };

    static string[] InWords(int hour, int minute)
    {
        int step = (minute + 2) / 5;                 // 0..12, nearest five minutes
        if (step > 6) hour++;
        string h = HourNames[hour % 12];
        if (step % 12 == 0) return new[] { h, "o'clock" };
        return step <= 6 ? new[] { MinuteNames[step], "past", h } : new[] { MinuteNames[12 - step], "to", h };
    }

    static int PresetSize { get { return scale == scaleY ? Array.IndexOf(SizeScale, scale) : -1; } }   // -1 for a size made by dragging

    static Size PixelSize(int dpi)
    {
        Size s = LogicalSize;
        double f = dpi / 96000.0;
        return new Size((int)Math.Ceiling(s.Width * scale * f), (int)Math.Ceiling(s.Height * scaleY * f));
    }

    // Which resize handle is under a point inside a w x h window: a Windows HT code, or 2 (HTCAPTION) to move.
    static int Handle(int x, int y, int w, int h, int dpi)
    {
        int edge = Math.Min(8 * dpi / 96, Math.Min(w, h) / 5), corner = 2 * edge;
        bool nearX = x < corner || x >= w - corner, nearY = y < corner || y >= h - corner;
        if (nearX && nearY) return (y < corner ? 13 : 16) + (x < corner ? 0 : 1);   // HTTOPLEFT, HTTOPRIGHT, HTBOTTOMLEFT, HTBOTTOMRIGHT
        return x < edge ? 10 : x >= w - edge ? 11 : y < edge ? 12 : y >= h - edge ? 15 : 2;
    }

    // Sets the scales for the rectangle the user is dragging and returns the rectangle that really fits.
    // A side changes only the width or only the height; a corner scales the whole clock in the shape it had (fromX, fromY).
    // side is Windows' WMSZ code: 1 left, 2 right, 3 top, 6 bottom, corners are the sums.
    static Rectangle Fit(Rectangle r, int side, int fromX, int fromY, Rectangle area, int dpi)
    {
        Size s = LogicalSize;
        double unit = dpi / 96000.0, x = r.Width / (s.Width * unit), y = r.Height / (s.Height * unit);
        double mostX = Math.Min(MaxScale, area.Width / (s.Width * unit)), mostY = Math.Min(MaxScale, area.Height / (s.Height * unit));
        if (side <= 2) scale = (int)Math.Max(MinScale, Math.Min(x, mostX));
        else if (side == 3 || side == 6) scaleY = (int)Math.Max(MinScale, Math.Min(y, mostY));
        else
        {
            double by = Math.Min(Math.Max(x / fromX, y / fromY), Math.Min(mostX / fromX, mostY / fromY));
            by = Math.Max(by, (double)MinScale / Math.Min(fromX, fromY));
            scale = (int)Math.Round(fromX * by); scaleY = (int)Math.Round(fromY * by);
        }
        Size to = PixelSize(dpi);
        bool left = side == 1 || side == 4 || side == 7, top = side >= 3 && side <= 5;
        return new Rectangle(left ? r.Right - to.Width : r.Left, top ? r.Bottom - to.Height : r.Top, to.Width, to.Height);
    }

    static Point ClampInto(Rectangle area, int x, int y, Size s)
    {
        return new Point(Math.Max(area.Left, Math.Min(x, area.Right - s.Width)),
                         Math.Max(area.Top, Math.Min(y, area.Bottom - s.Height)));
    }

#if !CHECK
    // ---------------------------------------------------------------- window
    const string ClassName = Id + "Window";
    const int WM_DESTROY = 0x02, WM_SETTINGCHANGE = 0x1A, WM_TIMECHANGE = 0x1E, WM_DISPLAYCHANGE = 0x7E,
              WM_NCHITTEST = 0x84, WM_NCLBUTTONDBLCLK = 0xA3, WM_NCRBUTTONUP = 0xA5, WM_TIMER = 0x113,
              WM_LBUTTONUP = 0x202, WM_RBUTTONUP = 0x205, WM_POWERBROADCAST = 0x218, WM_EXITSIZEMOVE = 0x232,
              WM_DPICHANGED = 0x2E0, WM_SIZE = 5, WM_GETMINMAXINFO = 0x24, WM_NCMOUSEMOVE = 0xA0, WM_SIZING = 0x214,
              WM_ENTERSIZEMOVE = 0x231, WM_NCMOUSELEAVE = 0x2A2, WM_TRAY = 0x8001, WM_RELOAD = 0x8002, WM_CLOSE = 0x10;
    const int SAY_ACTIVATE = 1, SAY_EXITING = 2, SAY_CHANGED = 3;  // clock -> main window
    const int WS_EX_TOPMOST = 8, WS_EX_TRANSPARENT = 0x20, WS_EX_TOOLWINDOW = 0x80, WS_EX_LAYERED = 0x80000, WS_EX_NOACTIVATE = 0x8000000;
    const uint SWP_NOSIZE = 1, SWP_NOMOVE = 2, SWP_NOZORDER = 4, SWP_NOACTIVATE = 16;
    static readonly IntPtr HWND_BOTTOM = (IntPtr)1, HWND_TOPMOST = (IntPtr)(-1), HWND_NOTOPMOST = (IntPtr)(-2);

    static IntPtr wnd, desktop, memDC, dib, oldBitmap;
    static Bitmap surface;
    static Size pixels;
    static int dpi = 96;
    static bool displayOn = true, raised, hot, dragging;             // hot: the mouse is over the clock, show the resize frame
    static int scaleBefore, scaleYBefore;
    static uint taskbarCreated;
    static NOTIFYICONDATA tray;
    static readonly WndProcDelegate wndProc = WndProc;           // static: must outlive the window
    static readonly WinEventDelegate onForeground = OnForeground;

    [STAThread]
    static int Main(string[] args)
    {
        bool first;
        using (new Mutex(true, @"Local\" + Id + ".SingleInstance", out first))
        {
            if (!first) { SpeedUpStart(); OpenMainWindow(); return 0; } // the clock is already running
            Load();
            Create();
            if (AutoStart) AutoStart = true;                         // refresh an entry written by version 1.0
            if (Array.IndexOf(args, "--tray") < 0) LaunchMainWindow();
            MSG m;
            while (GetMessage(out m, IntPtr.Zero, 0, 0) > 0) DispatchMessage(ref m);
        }
        return 0;
    }

    // Lets .NET remember which code the window needs and compile it on several cores next time.
    // Only a speed-up: if the folder can't be created, the window just opens more slowly.
    static void SpeedUpStart()
    {
        string dir = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Id);
        try { System.IO.Directory.CreateDirectory(dir); }
        catch (Exception e) { if (e is System.IO.IOException || e is UnauthorizedAccessException) return; throw; }
        System.Runtime.ProfileOptimization.SetProfileRoot(dir);
        System.Runtime.ProfileOptimization.StartProfile("startup.profile");
    }

    // A second copy of this exe sees that the clock is running and becomes the main window.
    static void LaunchMainWindow() { using (System.Diagnostics.Process.Start(ExePath)) { } }

    static readonly uint sayMessage = RegisterWindowMessage(Id + ".Say");

    static void Broadcast(int what) { PostMessage((IntPtr)0xFFFF, sayMessage, (IntPtr)what, IntPtr.Zero); }

    static void Create()
    {
        WNDCLASSEX wc = new WNDCLASSEX();
        wc.cbSize = Marshal.SizeOf(typeof(WNDCLASSEX));
        wc.lpfnWndProc = Marshal.GetFunctionPointerForDelegate(wndProc);
        wc.hInstance = GetModuleHandle(null);
        wc.hCursor = LoadCursor(IntPtr.Zero, (IntPtr)32512);
        wc.lpszClassName = ClassName;
        RegisterClassEx(ref wc);

        int ex = WS_EX_LAYERED | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE | (locked ? WS_EX_TRANSPARENT : 0);
        wnd = CreateWindowEx(ex, ClassName, "Desk Clock", unchecked((int)0x80000000),
            posX == Unset ? 0 : posX, posX == Unset ? 0 : posY, 1, 1, IntPtr.Zero, IntPtr.Zero, wc.hInstance, IntPtr.Zero);
        if (wnd == IntPtr.Zero) throw new System.ComponentModel.Win32Exception();
        dpi = GetDpiForWindow(wnd);

        taskbarCreated = RegisterWindowMessage("TaskbarCreated");
        tray.cbSize = Marshal.SizeOf(typeof(NOTIFYICONDATA));
        tray.hWnd = wnd; tray.uID = 1; tray.uFlags = 7; tray.uCallbackMessage = WM_TRAY; tray.szTip = "Desk Clock";
        using (Bitmap icon = DrawIcon(GetSystemMetrics(49))) tray.hIcon = icon.GetHicon(); // SM_CXSMICON
        Shell_NotifyIcon(0, ref tray);

        Guid displayState = new Guid("6fe69556-704a-47a0-8f24-c28d936fda47");
        RegisterPowerSettingNotification(wnd, ref displayState, 0);
        SetWinEventHook(3, 3, IntPtr.Zero, onForeground, 0, 0, 0);   // EVENT_SYSTEM_FOREGROUND, out of context

        Rebuild();
        Place();
        SetLevel(false);
        SetVisible(visible);
        ReleaseMemory();
    }

    // (Re)creates the drawing surface. Called only when style, size, theme or DPI changes.
    static void Rebuild()
    {
        FreeSurface();
        foreach (Font f in fonts.Values) f.Dispose();
        fonts.Clear();
        pixels = PixelSize(dpi);

        BITMAPINFO bi = new BITMAPINFO();
        bi.biSize = 40; bi.biWidth = pixels.Width; bi.biHeight = -pixels.Height; bi.biPlanes = 1; bi.biBitCount = 32;
        IntPtr bits;
        memDC = CreateCompatibleDC(IntPtr.Zero);
        dib = CreateDIBSection(memDC, ref bi, 0, out bits, IntPtr.Zero, 0);
        if (dib == IntPtr.Zero) throw new OutOfMemoryException("CreateDIBSection failed");
        oldBitmap = SelectObject(memDC, dib);
        surface = new Bitmap(pixels.Width, pixels.Height, pixels.Width * 4, PixelFormat.Format32bppPArgb, bits);
        g = Graphics.FromImage(surface);
        SetQuality(Math.Min(scale, scaleY) / 1000f * dpi / 96f);
        PickColors();
    }

    static void FreeSurface()
    {
        if (g == null) return;
        g.Dispose(); surface.Dispose();
        SelectObject(memDC, oldBitmap); DeleteObject(dib); DeleteDC(memDC);
        g = null;
    }

    // Animations pause in battery saver.
    static bool MotionAllowed()
    {
        POWERSTATUS power;
        return !GetSystemPowerStatus(out power) || power.BatterySaver != 1;
    }

    static void Tick()
    {
        KillTimer(wnd, (IntPtr)1);
        if (!visible || !displayOn) { ReleaseMemory(); return; }
        SYSTEMTIME st;
        GetLocalTime(out st);                                        // always follows time-zone changes
        DateTime now = new DateTime(st.Year, st.Month, st.Day, st.Hour, st.Minute, Math.Min((int)st.Second, 59), st.Milliseconds);
        motion = MotionAllowed();
        Paint(now);
        if (hot) DrawFrame(dpi / 96f, pixels);
        g.Flush(FlushIntention.Sync);
        POINT origin = new POINT();
        BLENDFUNCTION blend = new BLENDFUNCTION { SourceConstantAlpha = Alpha[opacity], AlphaFormat = 1 };
        SIZE sz = new SIZE { cx = pixels.Width, cy = pixels.Height };
        UpdateLayeredWindow(wnd, IntPtr.Zero, IntPtr.Zero, ref sz, memDC, ref origin, 0, ref blend, 2);
        int delay = NextDelay(now);
        SetTimer(wnd, (IntPtr)1, (uint)delay, IntPtr.Zero);
        // About to sleep: hand memory back. While frames are being drawn, only every few seconds.
        if (!dragging && delay > 100 || unchecked(Environment.TickCount - lastRelease) > 5000) ReleaseMemory();
    }

    static int lastRelease;

    // Gives pages .NET keeps between ticks back to Windows. The few needed next time return without disk access
    // unless the PC is short of memory.
    static void ReleaseMemory()
    {
        lastRelease = Environment.TickCount;
        SetProcessWorkingSetSize(GetCurrentProcess(), (IntPtr)(-1), (IntPtr)(-1));
    }

    // Moves the clock to its saved spot (or top right), always fully inside a monitor.
    static void Place()
    {
        bool unset = posX == Unset || posY == Unset;
        POINT p = new POINT { x = unset ? 0 : posX, y = unset ? 0 : posY };
        MONITORINFO mi = new MONITORINFO();
        mi.cbSize = Marshal.SizeOf(typeof(MONITORINFO));
        GetMonitorInfo(MonitorFromPoint(p, unset ? 1u : 2u), ref mi);
        Rectangle area = Rectangle.FromLTRB(mi.work.left, mi.work.top, mi.work.right, mi.work.bottom);
        int margin = 24 * dpi / 96;
        Point at = unset ? new Point(area.Right - pixels.Width - margin, area.Top + margin) : ClampInto(area, p.x, p.y, pixels);
        SetWindowPos(wnd, IntPtr.Zero, at.X, at.Y, 0, 0, SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE);
    }

    static void SetLevel(bool overDesktop)
    {
        raised = overDesktop;
        const uint keep = SWP_NOSIZE | SWP_NOMOVE | SWP_NOACTIVATE;
        if (onTop || overDesktop) { SetWindowPos(wnd, HWND_TOPMOST, 0, 0, 0, 0, keep); return; }
        SetWindowPos(wnd, HWND_NOTOPMOST, 0, 0, 0, 0, keep);
        SetWindowPos(wnd, HWND_BOTTOM, 0, 0, 0, 0, keep);
    }

    static void SetVisible(bool show)
    {
        visible = show;
        Tick();                                                      // paint before showing: no blank flash
        ShowWindow(wnd, show ? 4 : 0);                               // SW_SHOWNOACTIVATE / SW_HIDE
        if (show) SetLevel(raised);
    }

    // Show Desktop lifts the desktop above every normal window; follow it up, and drop back afterwards.
    static void OnForeground(IntPtr hook, uint ev, IntPtr h, int obj, int child, uint thread, uint time)
    {
        if (onTop || !visible || h == wnd) return;
        StringBuilder sb = new StringBuilder(64);
        GetClassName(h, sb, sb.Capacity);
        string cls = sb.ToString();
        if (cls == "Shell_TrayWnd") return;
        if (cls != "Progman" && cls != "WorkerW") { if (raised) SetLevel(false); return; }
        // Windows announces the desktop before it reorders the stack, so look again shortly after.
        // ponytail: no event fires if the desktop already had focus; hook EVENT_OBJECT_REORDER if that matters
        desktop = h;
        SetTimer(wnd, (IntPtr)2, 150, IntPtr.Zero);
    }

    static void RaiseIfBehindDesktop()
    {
        KillTimer(wnd, (IntPtr)2);
        if (onTop || !visible || GetForegroundWindow() != desktop) return;
        for (IntPtr above = wnd; !raised && above != IntPtr.Zero; above = GetWindow(above, 3)) // GW_HWNDPREV
            if (above == desktop) SetLevel(true);
    }

    // ---------------------------------------------------------------- menu
    static void AddGroup(IntPtr menu, string title, string[] items, int baseId, int current)
    {
        IntPtr sub = CreatePopupMenu();
        for (int i = 0; i < items.Length; i++) AppendMenu(sub, i == current ? 8u : 0u, (IntPtr)(baseId + i), items[i]);
        AppendMenu(menu, 0x10, sub, title);                          // MF_POPUP; destroyed with its parent
    }

    static void ShowMenu()
    {
        // ponytail: undocumented but long-stable way to get a dark menu on dark Windows; without it the menu is just light.
        try { SetPreferredAppMode(1); FlushMenuThemes(); } catch (EntryPointNotFoundException) { }
        IntPtr menu = CreatePopupMenu();
        Action<int, string, bool> item = (id, text, on) => AppendMenu(menu, on ? 8u : 0u, (IntPtr)id, text);
        Action line = () => AppendMenu(menu, 0x800, IntPtr.Zero, null);
        item(2, "&Open Desk Clock", false);
        SetMenuDefaultItem(menu, 2, 0);
        item(1, visible ? "&Hide clock" : "S&how clock", false);
        line();
        item(6, "&Next design", false);
        item(7, "&Surprise me", false);
        AddGroup(menu, "Si&ze", Sizes, 200, PresetSize);
        line();
        item(4, "&Always on top", onTop);
        item(5, "&Lock in place", locked);
        line();
        item(8, "E&xit", false);

        POINT p;
        GetCursorPos(out p);
        SetForegroundWindow(wnd);                                    // needed so the menu closes on an outside click
        int cmd = TrackPopupMenu(menu, 0x102, p.x, p.y, 0, wnd, IntPtr.Zero); // TPM_RETURNCMD | TPM_RIGHTBUTTON
        DestroyMenu(menu);
        if (cmd != 0) Run(cmd);
    }

    static void Run(int cmd)
    {
        if (cmd == 8) { DestroyWindow(wnd); return; }
        if (cmd == 1) { SetVisible(!visible); Save(); return; }
        if (cmd == 2) { LaunchMainWindow(); return; }
        if (cmd == 4) { onTop = !onTop; SetLevel(false); }
        else if (cmd == 5) { locked = !locked; ApplyLock(); }
        else if (cmd >= 200) scale = scaleY = SizeScale[cmd - 200];
        else if (cmd == 6) WearDesign((style + 1) % Faces.Count);
        else if (cmd == 7) WearDesign((style + new Random().Next(1, Faces.Count)) % Faces.Count);
        Save();
        Refresh();
    }

    static void ApplyLock()
    {
        int ex = GetWindowLong(wnd, -20);
        SetWindowLong(wnd, -20, locked ? ex | WS_EX_TRANSPARENT : ex & ~WS_EX_TRANSPARENT);
        if (locked) hot = false;
    }

    // The main window changed a setting.
    static void Reload()
    {
        Load();
        ApplyLock();
        Refresh();
        SetVisible(visible);
        SetLevel(false);
    }

    static void Refresh() { Rebuild(); Place(); Tick(); }

    static IntPtr WndProc(IntPtr h, uint msg, IntPtr w, IntPtr l)
    {
        switch (msg)
        {
            case WM_TIMER: if ((int)w == 2) RaiseIfBehindDesktop(); else Tick(); return IntPtr.Zero;
            case WM_NCHITTEST:                                       // Windows does the moving and resizing, cursors included
                RECT at;
                GetWindowRect(wnd, out at);
                return (IntPtr)Handle((short)((long)l & 0xFFFF) - at.left, (short)((long)l >> 16 & 0xFFFF) - at.top, at.right - at.left, at.bottom - at.top, dpi);
            case WM_NCMOUSEMOVE:
                if (hot) break;
                TRACKMOUSEEVENT track = new TRACKMOUSEEVENT { cbSize = Marshal.SizeOf(typeof(TRACKMOUSEEVENT)), dwFlags = 0x12, hwnd = wnd }; // TME_LEAVE | TME_NONCLIENT
                hot = TrackMouseEvent(ref track);
                Tick();
                break;
            case WM_NCMOUSELEAVE:
                if (!dragging) { hot = false; Tick(); }
                return IntPtr.Zero;
            case WM_GETMINMAXINFO:                                   // lift Windows' own limits; Fit has ours
                DefWindowProc(h, msg, w, l);
                Marshal.WriteInt32(l, 24, 1); Marshal.WriteInt32(l, 28, 1);
                Marshal.WriteInt32(l, 32, 32000); Marshal.WriteInt32(l, 36, 32000);
                return IntPtr.Zero;
            case WM_ENTERSIZEMOVE: dragging = true; scaleBefore = scale; scaleYBefore = scaleY; return IntPtr.Zero;
            case WM_SIZING:
                RECT to = (RECT)Marshal.PtrToStructure(l, typeof(RECT));
                MONITORINFO on = new MONITORINFO();
                on.cbSize = Marshal.SizeOf(typeof(MONITORINFO));
                GetMonitorInfo(MonitorFromWindow(wnd, 2), ref on);
                Rectangle fit = Fit(Rectangle.FromLTRB(to.left, to.top, to.right, to.bottom), (int)w, scaleBefore, scaleYBefore,
                    Rectangle.FromLTRB(on.work.left, on.work.top, on.work.right, on.work.bottom), dpi);
                Marshal.StructureToPtr(new RECT { left = fit.Left, top = fit.Top, right = fit.Right, bottom = fit.Bottom }, l, false);
                return (IntPtr)1;
            case WM_SIZE:
                Size now = new Size((int)((long)l & 0xFFFF), (int)((long)l >> 16 & 0xFFFF));
                if (!dragging || now == pixels) return IntPtr.Zero;
                if (now != PixelSize(dpi)) { scale = scaleBefore; scaleY = scaleYBefore; } // Esc: Windows put the old size back
                Rebuild();
                Tick();
                return IntPtr.Zero;
            case WM_NCLBUTTONDBLCLK: return IntPtr.Zero;
            case WM_NCRBUTTONUP: ShowMenu(); return IntPtr.Zero;
            case WM_EXITSIZEMOVE:
                dragging = hot = false;                              // the next mouse move turns the frame on again
                Tick();
                RECT r;
                GetWindowRect(wnd, out r);
                posX = r.left; posY = r.top;
                Save();
                SetLevel(raised);
                return IntPtr.Zero;
            case WM_TRAY:
                if ((int)l == WM_LBUTTONUP) Run(1);
                else if ((int)l == WM_RBUTTONUP) ShowMenu();
                return IntPtr.Zero;
            case WM_RELOAD: Reload(); return IntPtr.Zero;
            case WM_TIMECHANGE: Tick(); return IntPtr.Zero;
            case WM_DISPLAYCHANGE: Place(); return IntPtr.Zero;
            case WM_SETTINGCHANGE: PickColors(); Tick(); return IntPtr.Zero;
            case WM_DPICHANGED:
                dpi = (int)w & 0xFFFF;
                Rebuild();
                Tick();
                return IntPtr.Zero;
            case WM_POWERBROADCAST:
                if ((int)w == 0x8013) displayOn = Marshal.ReadByte(l, 20) != 0; // PBT_POWERSETTINGCHANGE: 0 = off
                Tick();
                return (IntPtr)1;
            case WM_DESTROY:
                Broadcast(SAY_EXITING);
                Shell_NotifyIcon(2, ref tray);
                DestroyIcon(tray.hIcon);
                FreeSurface();
                visible = false;
                PostQuitMessage(0);
                return IntPtr.Zero;
        }
        if (msg == taskbarCreated && msg != 0) Shell_NotifyIcon(0, ref tray);
        return DefWindowProc(h, msg, w, l);
    }

    // ---------------------------------------------------------------- Win32
    delegate IntPtr WndProcDelegate(IntPtr h, uint msg, IntPtr w, IntPtr l);
    delegate void WinEventDelegate(IntPtr hook, uint ev, IntPtr h, int obj, int child, uint thread, uint time);

    [StructLayout(LayoutKind.Sequential)] struct POINT { public int x, y; }
    [StructLayout(LayoutKind.Sequential)] struct SIZE { public int cx, cy; }
    [StructLayout(LayoutKind.Sequential)] struct RECT { public int left, top, right, bottom; }
    [StructLayout(LayoutKind.Sequential)] struct MSG { public IntPtr hwnd; public uint message; public IntPtr w, l; public uint time; public POINT pt; public uint extra; }
    [StructLayout(LayoutKind.Sequential)] struct TRACKMOUSEEVENT { public int cbSize, dwFlags; public IntPtr hwnd; public int hoverTime; }
    [StructLayout(LayoutKind.Sequential)] struct MONITORINFO { public int cbSize; public RECT monitor, work; public uint flags; }
    [StructLayout(LayoutKind.Sequential)] struct SYSTEMTIME { public ushort Year, Month, DayOfWeek, Day, Hour, Minute, Second, Milliseconds; }
    [StructLayout(LayoutKind.Sequential)] struct POWERSTATUS { public byte AcLine, BatteryFlag, BatteryPercent, BatterySaver; public int Life, FullLife; }
    [StructLayout(LayoutKind.Sequential)] struct BLENDFUNCTION { public byte BlendOp, BlendFlags, SourceConstantAlpha, AlphaFormat; }
    [StructLayout(LayoutKind.Sequential)]
    struct BITMAPINFO
    {
        public int biSize, biWidth, biHeight; public short biPlanes, biBitCount;
        public int biCompression, biSizeImage, biXPelsPerMeter, biYPelsPerMeter, biClrUsed, biClrImportant, color;
    }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct WNDCLASSEX
    {
        public int cbSize; public uint style; public IntPtr lpfnWndProc; public int cbClsExtra, cbWndExtra;
        public IntPtr hInstance, hIcon, hCursor, hbrBackground; public string lpszMenuName, lpszClassName; public IntPtr hIconSm;
    }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct NOTIFYICONDATA
    {
        public int cbSize; public IntPtr hWnd; public uint uID, uFlags, uCallbackMessage; public IntPtr hIcon;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string szTip;
        public uint dwState, dwStateMask;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string szInfo;
        public uint uVersion;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string szInfoTitle;
        public uint dwInfoFlags; public Guid guidItem; public IntPtr hBalloonIcon;
    }

    const string U = "user32.dll", G = "gdi32.dll", K = "kernel32.dll";
    [DllImport(U, CharSet = CharSet.Unicode)] static extern ushort RegisterClassEx(ref WNDCLASSEX c);
    [DllImport(U, CharSet = CharSet.Unicode, SetLastError = true)] static extern IntPtr CreateWindowEx(int ex, string cls, string name, int style, int x, int y, int w, int h, IntPtr parent, IntPtr menu, IntPtr inst, IntPtr param);
    [DllImport(U, CharSet = CharSet.Unicode)] static extern IntPtr DefWindowProc(IntPtr h, uint msg, IntPtr w, IntPtr l);
    [DllImport(U, CharSet = CharSet.Unicode)] static extern int GetMessage(out MSG m, IntPtr h, uint min, uint max);
    [DllImport(U, CharSet = CharSet.Unicode)] static extern IntPtr DispatchMessage(ref MSG m);
    [DllImport(U, CharSet = CharSet.Unicode)] static extern bool PostMessage(IntPtr h, uint msg, IntPtr w, IntPtr l);
    [DllImport(U, CharSet = CharSet.Unicode)] static extern IntPtr FindWindow(string cls, string name);
    [DllImport(U, CharSet = CharSet.Unicode)] static extern uint RegisterWindowMessage(string s);
    [DllImport(U, CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder s, int max);
    [DllImport("uxtheme.dll", EntryPoint = "#135")] static extern int SetPreferredAppMode(int mode); // 1 = follow Windows
    [DllImport("uxtheme.dll", EntryPoint = "#136")] static extern void FlushMenuThemes();
    [DllImport(U)] static extern bool TrackMouseEvent(ref TRACKMOUSEEVENT t);
    [DllImport(U)] static extern IntPtr MonitorFromWindow(IntPtr h, uint flags);
    [DllImport(U, CharSet = CharSet.Unicode)] static extern bool AppendMenu(IntPtr m, uint flags, IntPtr id, string text);
    [DllImport(U, CharSet = CharSet.Unicode)] static extern int GetWindowLong(IntPtr h, int i);
    [DllImport(U, CharSet = CharSet.Unicode)] static extern int SetWindowLong(IntPtr h, int i, int v);
    [DllImport(U, CharSet = CharSet.Unicode)] static extern bool GetMonitorInfo(IntPtr m, ref MONITORINFO mi);
    [DllImport(U, CharSet = CharSet.Unicode)] static extern IntPtr LoadCursor(IntPtr inst, IntPtr id);
    [DllImport(U)] static extern void PostQuitMessage(int code);
    [DllImport(U)] static extern bool DestroyWindow(IntPtr h);
    [DllImport(U)] static extern bool ShowWindow(IntPtr h, int cmd);
    [DllImport(U)] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int ht, uint flags);
    [DllImport(U)] static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport(U)] static extern IntPtr GetWindow(IntPtr h, uint cmd);
    [DllImport(U)] static extern int GetDpiForWindow(IntPtr h);
    [DllImport(U)] static extern int GetSystemMetrics(int i);
    [DllImport(U)] static extern IntPtr MonitorFromPoint(POINT p, uint flags);
    [DllImport(U)] static extern IntPtr SetTimer(IntPtr h, IntPtr id, uint ms, IntPtr proc);
    [DllImport(U)] static extern bool KillTimer(IntPtr h, IntPtr id);
    [DllImport(U)] static extern bool UpdateLayeredWindow(IntPtr h, IntPtr dst, IntPtr pos, ref SIZE size, IntPtr src, ref POINT origin, int key, ref BLENDFUNCTION blend, int flags);
    [DllImport(U)] static extern IntPtr CreatePopupMenu();
    [DllImport(U)] static extern bool DestroyMenu(IntPtr m);
    [DllImport(U)] static extern int TrackPopupMenu(IntPtr m, uint flags, int x, int y, int zero, IntPtr h, IntPtr rect);
    [DllImport(U)] static extern bool GetCursorPos(out POINT p);
    [DllImport(U)] static extern bool SetMenuDefaultItem(IntPtr m, uint item, uint byPosition);
    [DllImport(U)] static extern IntPtr GetForegroundWindow();
    [DllImport(U)] static extern bool SetForegroundWindow(IntPtr h);
    [DllImport(U)] static extern bool DestroyIcon(IntPtr i);
    [DllImport(U)] static extern IntPtr RegisterPowerSettingNotification(IntPtr h, ref Guid id, uint flags);
    [DllImport(U)] static extern IntPtr SetWinEventHook(uint min, uint max, IntPtr mod, WinEventDelegate proc, uint pid, uint tid, uint flags);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern bool Shell_NotifyIcon(uint msg, ref NOTIFYICONDATA d);
    [DllImport(G)] static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport(G)] static extern bool DeleteDC(IntPtr dc);
    [DllImport(G)] static extern IntPtr CreateDIBSection(IntPtr dc, ref BITMAPINFO bi, uint usage, out IntPtr bits, IntPtr section, uint offset);
    [DllImport(G)] static extern IntPtr SelectObject(IntPtr dc, IntPtr o);
    [DllImport(G)] static extern bool DeleteObject(IntPtr o);
    [DllImport(K, CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandle(string name);
    [DllImport(K)] static extern bool GetSystemPowerStatus(out POWERSTATUS s);
    [DllImport(K)] static extern void GetLocalTime(out SYSTEMTIME t);
    [DllImport(K)] static extern IntPtr GetCurrentProcess();
    [DllImport(K)] static extern bool SetProcessWorkingSetSize(IntPtr p, IntPtr min, IntPtr max);
#endif
}
