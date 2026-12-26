using System;
using System.Collections.Generic;
using System.Drawing.Imaging;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;
using PixelFormat = System.Drawing.Imaging.PixelFormat;

// The main window. Runs in its own process, so the clock process never loads WPF and
// closing the window gives all of its memory back.
static partial class DeskClock
{
    static Window win;
    static bool syncing;
    static readonly List<Action> syncers = new List<Action>();       // each refreshes one control from the settings

    static void OpenMainWindow()
    {
        bool first;
        using (new Mutex(true, @"Local\" + Id + ".MainWindow", out first))
        {
            if (!first)
            {
                AllowSetForegroundWindow(-1);
                Broadcast(SAY_ACTIVATE);
                return;
            }
            RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly; // a small window: saves 40 MB, opens just as fast
            using (System.IO.Stream xaml = Assembly.GetExecutingAssembly().GetManifestResourceStream("MainWindow.xaml"))
                win = (Window)XamlReader.Load(xaml);
            SetPalette();
            BuildPages();
            Sync();
            LoadWallpaper();

            DispatcherTimer clock = new DispatcherTimer(DispatcherPriority.Render);
            clock.Tick += delegate
            {
                bool hidden = win.WindowState == WindowState.Minimized;
                if (!hidden) DrawPreview();
                clock.Interval = TimeSpan.FromMilliseconds(hidden ? 1000 : NextDelay(DateTime.Now)); // same pace as the clock
            };
            clock.Start();
            win.SourceInitialized += delegate
            {
                IntPtr h = new WindowInteropHelper(win).Handle;
                HwndSource source = HwndSource.FromHwnd(h);
                source.CompositionTarget.BackgroundColor = ((SolidColorBrush)win.Resources["Page"]).Color; // no white flash
                PaintTitleBar();
                RestorePlace(h);
                source.AddHook(Listen);
            };
            win.Loaded += delegate
            {
                // The clock may have exited while this window was starting and couldn't hear it.
                if (FindWindow(ClassName, null) == IntPtr.Zero) { win.Close(); return; }
                win.Activate();
                Sync();                                              // the preview exists only now
                Part<Border>("Desktop").SizeChanged += delegate { FitWallpaper(); };
            };
            win.Closing += delegate { SavePlace(new WindowInteropHelper(win).Handle); };
            new Application().Run(win);
        }
    }

    static IntPtr Listen(IntPtr h, int msg, IntPtr w, IntPtr l, ref bool handled)
    {
        if (msg == WM_SETTINGCHANGE)                                 // light/dark, accent, contrast theme or wallpaper changed
            win.Dispatcher.BeginInvoke(DispatcherPriority.Background, (Action)(() => { SetPalette(); PaintTitleBar(); LoadWallpaper(); }));
        if ((uint)msg != sayMessage) return IntPtr.Zero;
        if ((int)w == SAY_CHANGED) Sync();
        else if ((int)w == SAY_EXITING) win.Close();
        else if ((int)w == SAY_ACTIVATE)
        {
            if (win.WindowState == WindowState.Minimized) win.WindowState = WindowState.Normal;
            win.Activate();
        }
        return IntPtr.Zero;
    }

    // Opens where, and as big as, it was last closed. Windows keeps the spot on a screen that still exists.
    static void SavePlace(IntPtr h)
    {
        byte[] place = new byte[44];                                 // WINDOWPLACEMENT
        place[0] = 44;
        if (GetWindowPlacement(h, place)) Registry.SetValue(Key, "Window", place, RegistryValueKind.Binary);
    }

    static void RestorePlace(IntPtr h)
    {
        byte[] place = Registry.GetValue(Key, "Window", null) as byte[];
        if (place == null || place.Length != 44 || place[0] != 44) return;
        place[4] = 0;                                                // flags
        if (place[8] != 3) place[8] = 1;                             // maximised stays maximised, anything else opens normally
        SetWindowPlacement(h, place);
    }

    static bool SystemUsesDark
    {
        get { return (Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1) as int? ?? 1) == 0; }
    }

    static void SetPalette()
    {
        bool dark = SystemUsesDark;
        System.Drawing.Color a = WindowsAccent(dark ? System.Drawing.Color.White : System.Drawing.Color.Black);
        Action<string, int, SolidColorBrush> set = (name, rgb, contrast) => win.Resources[name] = SystemParameters.HighContrast ? contrast : Solid(rgb);
        set("Page", dark ? 0x1C1C1D : 0xF6F6F7, SystemColors.WindowBrush);
        set("Surface", dark ? 0x262628 : 0xFFFFFF, SystemColors.WindowBrush);
        set("Raised", dark ? 0x303033 : 0xF0F0F1, SystemColors.WindowBrush);
        set("Hover", dark ? 0x3A3A3D : 0xE4E4E6, SystemColors.WindowBrush);
        set("Line", dark ? 0x38383B : 0xDCDCDF, SystemColors.WindowTextBrush);
        set("Ink", dark ? 0xEDEDED : 0x1A1A1A, SystemColors.WindowTextBrush);
        set("Dim", dark ? 0xA8A8AD : 0x5C5C61, SystemColors.WindowTextBrush);
        set("Backdrop", 0x5F676F, SystemColors.GrayTextBrush);       // mid tone: light and dark clocks both show up on it
        set("Accent", a.ToArgb(), SystemColors.HighlightBrush);
        set("OnAccent", 0.299 * a.R + 0.587 * a.G + 0.114 * a.B > 140 ? 0x111111 : 0xFFFFFF, SystemColors.HighlightTextBrush);
        int over = dark ? 0x26 : 0xFF;                               // a selected choice: the card with a hint of the accent
        Func<int, int> mix = c => (c * 20 + over * 80) / 100;
        set("Chosen", mix(a.R) << 16 | mix(a.G) << 8 | mix(a.B), SystemColors.WindowBrush);
    }

    // Makes the title bar part of the window (Windows 11; older versions ignore the colours).
    static void PaintTitleBar()
    {
        IntPtr h = new WindowInteropHelper(win).Handle;
        Func<string, int> color = name => { Color c = ((SolidColorBrush)win.Resources[name]).Color; return c.B << 16 | c.G << 8 | c.R; };
        int dark = SystemUsesDark ? 1 : 0, back = color("Page"), text = color("Ink");
        DwmSetWindowAttribute(h, 20, ref dark, 4);
        DwmSetWindowAttribute(h, 35, ref back, 4);
        DwmSetWindowAttribute(h, 36, ref text, 4);
    }

    // The preview sits on the user's own wallpaper. Decoded small, on another thread; without one, the desktop colour.
    static void LoadWallpaper()
    {
        string file = Registry.GetValue(@"HKEY_CURRENT_USER\Control Panel\Desktop", "WallPaper", null) as string;
        ThreadPool.QueueUserWorkItem(delegate
        {
            BitmapImage picture = null;
            try
            {
                if (!string.IsNullOrEmpty(file))
                    using (System.IO.Stream data = System.IO.File.OpenRead(file))
                    {
                        BitmapImage b = new BitmapImage();
                        b.BeginInit();
                        b.CacheOption = BitmapCacheOption.OnLoad; b.DecodePixelWidth = 1200; b.StreamSource = data;
                        b.EndInit();
                        b.Freeze();
                        picture = b;
                    }
            }
            catch (Exception) { }                                    // any unreadable picture just means no picture
            win.Dispatcher.BeginInvoke((Action)(() =>
            {
                wallpaper = picture;
                FitWallpaper();
            }), DispatcherPriority.Loaded);
        });
    }

    static BitmapSource wallpaper;

    // Scales the wallpaper to the preview once. Letting WPF scale it on every animation frame costs five times the CPU.
    static void FitWallpaper()
    {
        Border desk = Part<Border>("Desktop");
        if (desk == null || desk.ActualWidth == 0) return;
        if (wallpaper == null) { desk.Background = SystemColors.DesktopBrush; return; }
        double dpi = VisualTreeHelper.GetDpi(win).DpiScaleX;
        DrawingVisual scaled = new DrawingVisual();
        using (DrawingContext c = scaled.RenderOpen())
            c.DrawRectangle(new ImageBrush(wallpaper) { Stretch = Stretch.UniformToFill }, null, new Rect(0, 0, desk.ActualWidth, desk.ActualHeight));
        RenderTargetBitmap fitted = new RenderTargetBitmap((int)Math.Round(desk.ActualWidth * dpi), (int)Math.Round(desk.ActualHeight * dpi), 96 * dpi, 96 * dpi, PixelFormats.Pbgra32);
        fitted.Render(scaled);
        fitted.Freeze();
        desk.Background = new ImageBrush(fitted);
    }

    static SolidColorBrush Solid(int rgb) { return new SolidColorBrush(Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb)); }

    static T Find<T>(string name) where T : class { return (T)win.FindName(name); }

    // Every change takes one path: registry -> clock -> this window.
    static void Write(string name, int value) { Registry.SetValue(Key, name, value, RegistryValueKind.DWord); }

    static void Apply()
    {
        PostMessage(FindWindow(ClassName, null), WM_RELOAD, IntPtr.Zero, IntPtr.Zero);
        Sync();
    }

    static void Change(string name, int value) { Write(name, value); Apply(); }

    static void PickLook(Look l)
    {
        WearLook(l);
        ApplyLook();
    }

    static void PickDesign(int n)
    {
        WearDesign(n);
        Write("Style", style); Write("Font", font); Write("Effect", effectChoice);
        ApplyLook();
    }

    static void ApplyLook()
    {
        Write("TextColor", textRgb); Write("AccentColor", accentRgb); Write("BackColor", backRgb);
        Write("Background", background); Write("Theme", theme);
        Apply();
    }

    static void Sync()
    {
        Load();
        PickColors();
        syncing = true;
        foreach (Action s in syncers) s();
        syncing = false;
        TextBlock current = Part<TextBlock>("Current");
        if (current != null)
            current.Text = Faces[style].Name + ", " + (PresetSize < 0 ? PixelSize(96).Width + " \u00D7 " + PixelSize(96).Height : Sizes[PresetSize].ToLower());
        DrawPreview();
    }

    static void BuildPages()
    {
        BuildGallery();
        BuildLooks();
        foreach (string name in new[] { "DesignFilter", "DesignCards", "LookCards", "SizeChips", "FontChips", "BackgroundChips", "OpacityChips", "EffectChips" })
        {
            KeyboardNavigation.SetTabNavigation(Find<Panel>(name), KeyboardNavigationMode.Once); // Tab moves between groups, arrows inside one
            UniformGrid grid = Find<Panel>(name) as UniformGrid;
            if (grid != null) { grid.Columns = 4; grid.SizeChanged += delegate { grid.Columns = Math.Max(3, (int)(grid.ActualWidth / 176)); }; }
        }
        string[] effects = new string[Effects.Length + 1];
        effects[0] = "Made for the design";
        Effects.CopyTo(effects, 1);
        Chips("EffectChips", effects, () => effectChoice == Own ? 0 : effectChoice + 1, n => Change("Effect", n == 0 ? Own : n - 1));
        Switch("Smooth", () => smooth);
        Chips("SizeChips", Sizes, () => PresetSize, n => { Write("ScaleY", SizeScale[n]); Change("Scale", SizeScale[n]); });
        Chips("FontChips", Fonts, () => font, n => Change("Font", n));
        Chips("BackgroundChips", Backgrounds, () => background, n => Change("Background", n));
        Chips("OpacityChips", Opacities, () => opacity, n => Change("Opacity", n));
        for (int i = 1; i < Fonts.Length; i++) ((Control)Find<Panel>("FontChips").Children[i]).FontFamily = new FontFamily(Fonts[i]);

        Colour("TextColour", "TextColor", "text colour", () => textRgb, () => ink);
        Colour("AccentColour", "AccentColor", "accent colour", () => accentRgb, () => accent);
        Colour("BackColour", "BackColor", "background colour", () => backRgb, () => style == Flip ? tile : card);

        Switch("Seconds", () => seconds);
        Switch("ShowDate", () => showDate);
        Switch("H24", () => h24);
        Switch("Visible", () => visible);
        Switch("OnTop", () => onTop);
        Switch("Locked", () => locked);
        Switch("AutoStart", () => AutoStart, on => AutoStart = on);

        Find<Button>("ResetLook").Click += delegate
        {
            PickDesign(style);
        };
        Find<Button>("ResetPosition").Click += delegate { Write("X", Unset); Change("Y", Unset); };
        Find<Button>("Quit").Click += delegate
        {
            PostMessage(FindWindow(ClassName, null), WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
            win.Close();
        };
        Find<TextBlock>("Version").Text = "Version " + Assembly.GetExecutingAssembly().GetName().Version.ToString(2);
    }

    // Cards are made only when they are about to scroll into view.
    static void BuildGallery()
    {
        Panel cards = Find<Panel>("DesignCards");
        ScrollViewer scroll = Find<ScrollViewer>("DesignScroll");
        RadioButton[] made = new RadioButton[Faces.Count];
        // "All" takes one design from each kind in turn, so it starts with variety. The 15 oldest come last.
        int[] seen = new int[Kinds.Length], turn = new int[Faces.Count];
        for (int i = 0; i < turn.Length; i++) turn[i] = i <= SunArc ? 1000 + i : seen[Faces[i].Kind]++;
        List<int> shown = new List<int>();
        int filter = -1, next = 0;
        Find<TextBlock>("DesignTitle").Text = Faces.Count + " designs";

        Action choose = () =>
        {
            shown.Clear();
            for (int i = 0; i < made.Length; i++) if (filter < 0 || Faces[i].Kind == filter) shown.Add(i);
            shown.Sort((a, b) => turn[a] != turn[b] ? turn[a] - turn[b] : a - b);
            next = 0;
        };
        Action fill = () =>
        {
            if (next >= shown.Count || scroll.ViewportHeight == 0 || scroll.VerticalOffset + scroll.ViewportHeight * 2 < scroll.ExtentHeight) return;
            syncing = true;
            for (int k = 0; k < 8 && next < shown.Count; k++, next++)
            {
                int n = shown[next];
                if (made[n] == null) made[n] = Card(n, Plain, Faces[n].Name, "Designs", () => style == n, () => PickDesign(n));
                cards.Children.Add(made[n]);
            }
            syncing = false;                                         // the taller page raises ScrollChanged, which asks for more
        };
        scroll.ScrollChanged += delegate { win.Dispatcher.BeginInvoke(DispatcherPriority.Background, fill); };

        string[] filters = new string[Kinds.Length + 1];
        filters[0] = "All";
        Kinds.CopyTo(filters, 1);
        choose();
        Chips("DesignFilter", filters, () => filter + 1, n =>
        {
            filter = n - 1;
            choose();
            cards.Children.Clear();
            scroll.ScrollToTop();
            win.Dispatcher.BeginInvoke(DispatcherPriority.Background, fill);
        });
    }

    // The current design in every set of colours. Redrawn only while the page is open.
    static void BuildLooks()
    {
        Panel cards = Find<Panel>("LookCards");
        List<Look> looks = new List<Look>(Looks);
        looks.Insert(0, Plain);
        int drawn = -1;
        Action draw = () =>
        {
            if (!Find<TabItem>("Colours").IsSelected || drawn == style) return;
            drawn = style;
            for (int i = 0; i < looks.Count; i++) ((Image)((RadioButton)cards.Children[i]).Content).Source = Thumbnail(style, looks[i]);
        };
        foreach (Look l in looks)
        {
            Look look = l;
            cards.Children.Add(Card(-1, look, look.Name, "Looks", () => Wears(look), () => PickLook(look)));
        }
        syncers.Add(draw);
        Tabs.SelectionChanged += delegate { draw(); };
    }

    static RadioButton Card(int design, Look look, string name, string group, Func<bool> isOn, Action pick)
    {
        Image thumb = new Image { StretchDirection = StretchDirection.DownOnly, Source = design < 0 ? null : Thumbnail(design, look) };
        RadioButton card = Choice(null, "Card", thumb, name, isOn, pick);
        card.GroupName = group;
        card.Tag = name;
        card.IsChecked = isOn();
        return card;
    }

    static bool Wears(Look l) { return textRgb == l.Text && accentRgb == l.Accent && backRgb == l.Back && background == l.Strength && theme == 0; }

    static RadioButton Choice(Panel panel, string look, object content, string label, Func<bool> isOn, Action pick)
    {
        RadioButton b = new RadioButton { Content = content, Style = (Style)win.FindResource(look) };
        AutomationProperties.SetName(b, label);
        b.Checked += delegate { if (!syncing) pick(); };
        syncers.Add(() => b.IsChecked = isOn());
        if (panel == null) return b;
        b.GroupName = panel.Name;
        panel.Children.Add(b);
        return b;
    }

    static void Chips(string panel, string[] items, Func<int> current, Action<int> pick)
    {
        for (int i = 0; i < items.Length; i++)
        {
            int n = i;
            Choice(Find<Panel>(panel), "Chip", items[i], items[i], () => current() == n, () => pick(n));
        }
    }

    static void Switch(string name, Func<bool> get, Action<bool> set = null)
    {
        CheckBox c = Find<CheckBox>(name);
        RoutedEventHandler changed = delegate
        {
            if (syncing) return;
            if (set != null) set(c.IsChecked == true); else Write(name, c.IsChecked == true ? 1 : 0);
            Apply();
        };
        c.Checked += changed;
        c.Unchecked += changed;
        syncers.Add(() => c.IsChecked = get());
    }

    static void Colour(string panel, string setting, string label, Func<int> custom, Func<System.Drawing.Color> shown)
    {
        Border swatch = new Border { Width = 16, Height = 16, CornerRadius = new CornerRadius(4), BorderThickness = new Thickness(1), Margin = new Thickness(0, 0, 8, 0) };
        swatch.SetResourceReference(Border.BorderBrushProperty, "Dim");
        StackPanel face = new StackPanel { Orientation = Orientation.Horizontal };
        face.Children.Add(swatch);
        TextBlock code = new TextBlock();
        face.Children.Add(code);
        Button choose = new Button { Content = face, MinWidth = 112 }, clear = new Button { Content = "Use default" };
        AutomationProperties.SetName(choose, "Choose " + label);
        AutomationProperties.SetName(clear, "Use default " + label);
        choose.Click += delegate
        {
            int picked = PickColor(custom(), shown());
            if (picked != custom()) Change(setting, picked);
        };
        clear.Click += delegate { Change(setting, -1); };
        Panel p = Find<Panel>(panel);
        p.Children.Add(choose);
        p.Children.Add(clear);
        syncers.Add(() =>
        {
            swatch.Background = Solid(shown().ToArgb());
            code.Text = custom() < 0 ? "Default" : "#" + custom().ToString("X6");
            clear.Visibility = custom() < 0 ? Visibility.Collapsed : Visibility.Visible;
        });
    }

    static readonly int[] customColors = new int[16];

    // Windows' own colour picker. Returns the new 0xRRGGBB, or the old setting if cancelled.
    static int PickColor(int setting, System.Drawing.Color shown)
    {
        GCHandle swatches = GCHandle.Alloc(customColors, GCHandleType.Pinned);
        CHOOSECOLOR cc = new CHOOSECOLOR();
        cc.lStructSize = Marshal.SizeOf(typeof(CHOOSECOLOR));
        cc.hwndOwner = new WindowInteropHelper(win).Handle;
        cc.rgbResult = SwapRgb(shown.ToArgb() & 0xFFFFFF);
        cc.lpCustColors = swatches.AddrOfPinnedObject();
        cc.Flags = 3;                                                // CC_RGBINIT | CC_FULLOPEN
        try { return ChooseColor(ref cc) ? SwapRgb(cc.rgbResult) : setting; }
        finally { swatches.Free(); }
    }

    static void DrawPreview()
    {
        Image preview = Part<Image>("Preview");
        if (preview == null) return;                                 // template not applied yet
        motion = MotionAllowed();
        preview.Source = RenderAsShaped();
        preview.Opacity = Alpha[opacity] / 255.0;
    }

    // The user's own width and height, made smaller if the clock is bigger than the preview.
    static BitmapSource RenderAsShaped()
    {
        MeasureCanvas();
        return Render(Math.Min(Math.Min(scale, scaleY) / 1000.0, Math.Min(176 / H, 520 / W)), DateTime.Now);
    }

    static T Part<T>(string name) where T : class { return Tabs.Template.FindName(name, Tabs) as T; }

    static TabControl Tabs { get { return Find<TabControl>("Tabs"); } }

    static BitmapSource Thumbnail(int design, Look look)
    {
        bool keepTicks = ticks, keepFlows = flows;                   // they belong to the preview
        WearLook(look);
        style = design; font = 0; scale = scaleY = 1000;             // the natural shape
        try { PickColors(); MeasureCanvas(); return Render(Math.Min(0.7, Math.Min(88 / H, 150 / W)), new DateTime(2026, 1, 1, 10, 8, 36, 999)); }
        finally { Load(); PickColors(); ticks = keepTicks; flows = keepFlows; } // back to the user's own settings
    }

    // Draws a style with the clock's own code, so the preview always matches the desktop.
    static BitmapSource Render(double size, DateTime when)
    {
        double dpiScale = VisualTreeHelper.GetDpi(win).DpiScaleX, pixelsPerUnit = dpiScale * size;
        MeasureCanvas();
        using (System.Drawing.Bitmap b = new System.Drawing.Bitmap((int)Math.Ceiling(W * pixelsPerUnit), (int)Math.Ceiling(H * pixelsPerUnit), PixelFormat.Format32bppPArgb))
        using (g = System.Drawing.Graphics.FromImage(b))
        {
            SetQuality((float)pixelsPerUnit);
            Paint(when);
            g.Flush(System.Drawing.Drawing2D.FlushIntention.Sync);
            BitmapData d = b.LockBits(new System.Drawing.Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
            try { return BitmapSource.Create(b.Width, b.Height, 96 * dpiScale, 96 * dpiScale, PixelFormats.Pbgra32, null, d.Scan0, d.Stride * b.Height, d.Stride); }
            finally { b.UnlockBits(d); }
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    struct CHOOSECOLOR
    {
        public int lStructSize; public IntPtr hwndOwner, hInstance; public int rgbResult; public IntPtr lpCustColors;
        public int Flags; public IntPtr lCustData, lpfnHook, lpTemplateName;
    }
    [DllImport("comdlg32.dll", CharSet = CharSet.Unicode)] static extern bool ChooseColor(ref CHOOSECOLOR cc);
    [DllImport("user32.dll")] static extern bool GetWindowPlacement(IntPtr h, byte[] place);
    [DllImport("user32.dll")] static extern bool SetWindowPlacement(IntPtr h, byte[] place);
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int attribute, ref int value, int size);
    [DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(int pid);
}
