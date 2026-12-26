using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("Desk Clock Setup")]
[assembly: AssemblyProduct("Desk Clock")]

// Per-user installer and uninstaller in one exe. The app is embedded as a resource.
//   DeskClockSetup.exe                     wizard
//   DeskClockSetup.exe /S [/D=folder]      silent install
//   Uninstall.exe /uninstall [/S]          a copy of this exe, placed in the install folder
static class Setup
{
#if TEST
    const string Id = "DeskClockTest", AppName = "Desk Clock Test";
#else
    const string Id = "DeskClock", AppName = "Desk Clock";
#endif
    const string ExeName = Id + ".exe", UninstallerName = "Uninstall.exe";
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const string AppsKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\" + Id;

    static string Self { get { return Assembly.GetExecutingAssembly().Location; } }
    static string Local { get { return Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData); } }
    static string StartLink { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), AppName + ".lnk"); } }
    static string DesktopLink { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), AppName + ".lnk"); } }
    static string Version { get { return Assembly.GetExecutingAssembly().GetName().Version.ToString(2); } }

    [STAThread]
    static int Main(string[] args)
    {
        bool silent = false, uninstall = false;
        string folder = null;
        foreach (string a in args)
        {
            if (a.Equals("/S", StringComparison.OrdinalIgnoreCase)) silent = true;
            else if (a.Equals("/uninstall", StringComparison.OrdinalIgnoreCase)) uninstall = true;
            else if (a.StartsWith("/D=", StringComparison.OrdinalIgnoreCase)) folder = a.Substring(3);
        }
        Application.EnableVisualStyles();
        try
        {
            if (uninstall && !silent) return RunUninstallWindow();
            if (uninstall) { Uninstall(false); DeleteSelfLater(); return 0; }
            if (!silent) { Application.Run(new Wizard()); return 0; }
            Install(OwnFolder(folder ?? PreviousFolder ?? DefaultFolder), File.Exists(DesktopLink), StartsWithWindows);
            return 0;
        }
        catch (Exception e)
        {
            if (!silent) MessageBox.Show(e.Message, AppName + " Setup", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 1;
        }
    }

    // ---------------------------------------------------------------- where
    static string DefaultFolder { get { return Path.Combine(Local, "Programs", AppName); } }

    static string PreviousFolder
    {
        get
        {
            string f = Registry.GetValue(@"HKEY_CURRENT_USER\" + AppsKey, "InstallLocation", null) as string;
            return f != null && File.Exists(Path.Combine(f, ExeName)) ? f : null;
        }
    }

    // Always install into a folder of our own, never loose among other files.
    static string OwnFolder(string chosen)
    {
        string f = Path.GetFullPath(chosen.Trim()).TrimEnd('\\');
        return Path.GetFileName(f).Equals(AppName, StringComparison.OrdinalIgnoreCase) ? f : Path.Combine(f, AppName);
    }

    static bool StartsWithWindows
    {
        get { using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey)) return k != null && k.GetValue(Id) != null; }
    }

    // ---------------------------------------------------------------- install
    static void Install(string dir, bool desktopShortcut, bool startWithWindows)
    {
        Directory.CreateDirectory(dir);
        CloseRunningClock();
        string exe = Path.Combine(dir, ExeName), uninstaller = Path.Combine(dir, UninstallerName);

        // Write beside the target, then swap, so a failure never leaves a half-written app.
        string temp = exe + ".new";
        using (Stream from = Assembly.GetExecutingAssembly().GetManifestResourceStream("app"))
        using (FileStream to = File.Create(temp)) from.CopyTo(to);
        try { WhenUnlocked(() => File.Delete(exe)); }
        catch { File.Delete(temp); throw; }
        File.Move(temp, exe);
        if (!Self.Equals(uninstaller, StringComparison.OrdinalIgnoreCase)) File.Copy(Self, uninstaller, true);

        Shortcut(StartLink, exe);
        if (desktopShortcut) Shortcut(DesktopLink, exe); else File.Delete(DesktopLink);

        using (RegistryKey run = Registry.CurrentUser.CreateSubKey(RunKey))
            if (startWithWindows) run.SetValue(Id, "\"" + exe + "\" --tray"); else run.DeleteValue(Id, false);

        using (RegistryKey k = Registry.CurrentUser.CreateSubKey(AppsKey))
        {
            k.SetValue("DisplayName", AppName);
            k.SetValue("DisplayVersion", Version);
            k.SetValue("Publisher", "Desk Clock");
            k.SetValue("DisplayIcon", exe);
            k.SetValue("InstallLocation", dir);
            k.SetValue("InstallDate", DateTime.Now.ToString("yyyyMMdd"));
            k.SetValue("UninstallString", "\"" + uninstaller + "\" /uninstall");
            k.SetValue("QuietUninstallString", "\"" + uninstaller + "\" /uninstall /S");
            k.SetValue("EstimatedSize", (int)((new FileInfo(exe).Length + new FileInfo(uninstaller).Length) / 1024), RegistryValueKind.DWord);
            k.SetValue("NoModify", 1, RegistryValueKind.DWord);
            k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
        }
    }

    static void Shortcut(string link, string target)
    {
        object shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell", true));
        try
        {
            object s = shell.GetType().InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { link });
            Action<string, string> set = (name, value) => s.GetType().InvokeMember(name, BindingFlags.SetProperty, null, s, new object[] { value });
            set("TargetPath", target);
            set("WorkingDirectory", Path.GetDirectoryName(target));
            set("Description", "Desktop clock");
            s.GetType().InvokeMember("Save", BindingFlags.InvokeMethod, null, s, null);
            Marshal.ReleaseComObject(s);
        }
        finally { Marshal.ReleaseComObject(shell); }
    }

    // Asks the clock to exit normally; it closes its own window too.
    static void CloseRunningClock()
    {
        for (int i = 0; i < 25; i++)
        {
            IntPtr h = FindWindow(Id + "Window", null);
            if (h == IntPtr.Zero) return;
            if (i == 0) PostMessage(h, 0x10, IntPtr.Zero, IntPtr.Zero);  // WM_CLOSE
            Thread.Sleep(200);
        }
        throw new IOException(AppName + " is still running. Exit it from its tray icon, then try again.");
    }

    static void WhenUnlocked(Action change)
    {
        for (int i = 0; ; i++)
        {
            try { change(); return; }
            catch (Exception e)
            {
                if (i == 75 || !(e is IOException || e is UnauthorizedAccessException)) throw;
                Thread.Sleep(200);
            }
        }
    }

    // ---------------------------------------------------------------- uninstall
    // Removes only what Install created. The folder goes only if nothing else is in it.
    static void Uninstall(bool removeSettings)
    {
        string dir = Path.GetDirectoryName(Self), exe = Path.Combine(dir, ExeName);
        if (!Path.GetFileName(Self).Equals(UninstallerName, StringComparison.OrdinalIgnoreCase) || PreviousFolder == null
            || !dir.Equals(PreviousFolder, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Run the uninstaller from the folder " + AppName + " is installed in.");
        CloseRunningClock();
        WhenUnlocked(() => File.Delete(exe));
        File.Delete(StartLink);
        File.Delete(DesktopLink);
        using (RegistryKey run = Registry.CurrentUser.CreateSubKey(RunKey)) run.DeleteValue(Id, false);
        Registry.CurrentUser.DeleteSubKeyTree(AppsKey, false);
        string cache = Path.Combine(Local, Id);
        if (Directory.Exists(cache))
        {
            File.Delete(Path.Combine(cache, "startup.profile"));
            if (Directory.GetFileSystemEntries(cache).Length == 0) Directory.Delete(cache);
        }
        if (removeSettings) Registry.CurrentUser.DeleteSubKeyTree(@"Software\" + Id, false);

    }

    // A running exe can't delete itself, so a hidden command does it a moment after we exit. Call last.
    static void DeleteSelfLater()
    {
        string dir = Path.GetDirectoryName(Self);
        ProcessStartInfo later = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "cmd.exe"),
            "/d /c \"for /l %i in (1,1,60) do @if exist \"%DESKCLOCK_EXE%\" (ping -n 1 -w 500 127.0.0.1 >nul & del \"%DESKCLOCK_EXE%\") & rmdir \"%DESKCLOCK_DIR%\"\"");
        later.EnvironmentVariables["DESKCLOCK_DIR"] = dir;
        later.EnvironmentVariables["DESKCLOCK_EXE"] = Self;
        later.UseShellExecute = false;
        later.CreateNoWindow = true;
        later.WorkingDirectory = Environment.SystemDirectory;
        Process.Start(later).Dispose();
    }

    static int RunUninstallWindow()
    {
        using (Form f = NewForm("Uninstall " + AppName, 210))
        {
            f.Controls.Add(Title("Uninstall " + AppName + "?"));
            f.Controls.Add(Body("The clock will close and be removed from this PC.", 62));
            CheckBox settings = Tick("Also delete my settings", 100, false);
            Button ok = Push("Uninstall", 268), cancel = Push("Cancel", 368);
            f.Controls.AddRange(new Control[] { settings, ok, cancel });
            ok.Top = cancel.Top = 210 - 48;
            f.AcceptButton = ok; f.CancelButton = cancel;
            ok.DialogResult = DialogResult.OK; cancel.DialogResult = DialogResult.Cancel;
            Finish(f);
            if (f.ShowDialog() != DialogResult.OK) return 2;
            Uninstall(settings.Checked);
        }
        MessageBox.Show(AppName + " was removed.", AppName, MessageBoxButtons.OK, MessageBoxIcon.Information);
        DeleteSelfLater();
        return 0;
    }

    // ---------------------------------------------------------------- windows
    static Form NewForm(string title, int height)
    {
        return new Form
        {
            Text = title, ClientSize = new Size(480, height), FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false,
            StartPosition = FormStartPosition.CenterScreen, BackColor = Color.White, ForeColor = Color.FromArgb(27, 27, 27),
            Font = new Font("Segoe UI", 9.75f), Icon = Icon.ExtractAssociatedIcon(Self),
            AutoScaleMode = AutoScaleMode.None,
        };
    }

    // Everything is laid out at 96 DPI; this scales the window and its controls once they are all added.
    static void Finish(Form f)
    {
        using (Graphics g = f.CreateGraphics()) f.Scale(new SizeF(g.DpiX / 96, g.DpiX / 96));
        int back = 0xFFFFFF, text = 0x1B1B1B;                        // title bar matches the window (Windows 11)
        DwmSetWindowAttribute(f.Handle, 35, ref back, 4);
        DwmSetWindowAttribute(f.Handle, 36, ref text, 4);
    }

    static Label Title(string text) { return new Label { Text = text, Font = new Font("Segoe UI Semibold", 15f), AutoSize = true, Location = new Point(22, 20) }; }
    static Label Body(string text, int y) { return new Label { Text = text, Location = new Point(24, y), Size = new Size(432, 40) }; }
    static CheckBox Tick(string text, int y, bool on) { return new CheckBox { Text = text, Checked = on, AutoSize = true, Location = new Point(27, y) }; }
    static Button Push(string text, int x) { return new Button { Text = text, Size = new Size(92, 30), Location = new Point(x, 0), UseVisualStyleBackColor = true }; }

    class Wizard : Form
    {
        readonly Label title = Title("Install " + AppName + " " + Version), body = Body("A desktop clock with 360 individually drawn designs. No administrator rights needed.", 60);
        readonly Label where = new Label { Text = "Install in", AutoSize = true, Location = new Point(24, 104) };
        readonly TextBox folder = new TextBox { Location = new Point(27, 126), Width = 330, AccessibleName = "Install folder" };
        readonly Button browse = new Button { Text = "Browse...", Location = new Point(366, 124), Size = new Size(92, 28), UseVisualStyleBackColor = true };
        readonly CheckBox desktop, startup, open;
        readonly Button go = Push("Install", 268), cancel = Push("Cancel", 368);
        string installed;

        public Wizard()
        {
            using (Form look = NewForm(AppName + " Setup", 300))
            {
                Text = look.Text; ClientSize = look.ClientSize; FormBorderStyle = look.FormBorderStyle; MaximizeBox = false; StartPosition = look.StartPosition;
                BackColor = look.BackColor; ForeColor = look.ForeColor; Font = (Font)look.Font.Clone(); Icon = (Icon)look.Icon.Clone();
            }
            AutoScaleMode = AutoScaleMode.None;
            string previous = PreviousFolder;
            if (previous != null) { title.Text = "Update " + AppName + " to " + Version; go.Text = "Update"; }
            folder.Text = previous ?? DefaultFolder;
            desktop = Tick("Add a desktop shortcut", 170, previous == null || File.Exists(DesktopLink));
            startup = Tick("Start the clock with Windows", 198, StartsWithWindows);
            open = Tick("Open " + AppName + " now", 104, true);
            open.Visible = false;
            go.Top = cancel.Top = 300 - 48;
            Controls.AddRange(new Control[] { title, body, where, folder, browse, desktop, startup, open, go, cancel });
            AcceptButton = go; CancelButton = cancel;
            ActiveControl = go;
            Finish(this);
            browse.Click += delegate
            {
                using (FolderBrowserDialog d = new FolderBrowserDialog { Description = "Choose where to install " + AppName })
                    if (d.ShowDialog(this) == DialogResult.OK) folder.Text = OwnFolder(d.SelectedPath);
            };
            cancel.Click += delegate { Close(); };
            go.Click += delegate { if (installed == null) Start(); else { if (open.Checked) Process.Start(installed).Dispose(); Close(); } };
        }

        void Start()
        {
            Cursor = Cursors.WaitCursor;
            go.Enabled = cancel.Enabled = false;
            try
            {
                string dir = OwnFolder(folder.Text);
                Install(dir, desktop.Checked, startup.Checked);
                installed = Path.Combine(dir, ExeName);
                title.Text = AppName + " is installed";
                body.Text = "Find it in the Start menu. Remove it in Settings > Apps.";
                foreach (Control c in new Control[] { where, folder, browse, desktop, startup, cancel }) c.Visible = false;
                open.Visible = true;
                go.Text = "Finish";
                go.Left = cancel.Left;
            }
            catch (Exception e)
            {
                MessageBox.Show(this, "Setup couldn't finish.\n\n" + e.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            Cursor = Cursors.Default;
            go.Enabled = cancel.Enabled = true;
            go.Focus();
        }
    }

    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int attribute, ref int value, int size);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindow(string cls, string name);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool PostMessage(IntPtr h, uint msg, IntPtr w, IntPtr l);
}
