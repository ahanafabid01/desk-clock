# Rules

## Performance
1. No polling. One one-shot timer, aimed at the next second or minute boundary.
2. No timer at all while the clock is hidden or the display is off.
3. Seconds switched off (or the Words style) means one wake-up per minute.
4. The drawing surface is reused; it is rebuilt only when the size changes.
5. Animation frames are drawn only for 350 ms after a change. Continuous movement is opt-in.
6. Every GDI object, icon and menu that is created is released.

Budget: average CPU under 0.1 % (smooth movement excepted), Task Manager memory around 1 MB, exe under 100 KB.

## Code
1. `DeskClock.cs` is the clock, `Drawing.cs` all drawing, `MainWindow.*` the window, `Setup.cs` the installer, `Check.cs` the build check. No third-party packages.
2. Must compile with the `csc.exe` included in Windows (C# 5 syntax).
3. The clock process must never load WPF. Only `OpenMainWindow` may touch it.
4. New layout = one name in `Styles`, one size in `LogicalSize`, one `case` in `Paint`. New look = one line in `Looks`.
5. New font = one name in `Fonts` and one factor in `FontScale`.
6. Test with `build.cmd test`; it uses its own settings and never touches the real clock.
7. `build.cmd` runs the self-check first. A failed check means no exe.

## Behaviour
1. Never take keyboard focus from the app in use, except while the menu is open.
2. The clock never appears in the taskbar or Alt+Tab. The main window does, like any app.
3. The clock must always be reachable: if its monitor is gone, move it on-screen.
4. Follow the system's language, 12/24-hour default, accent colour and DPI.
5. Starting with Windows is off until the user turns it on.

## Measured (clock v1.3, window v1.4, Windows 11, 12 logical CPUs, share of the whole CPU)
| | Actual |
|---|---|
| Hidden, or seconds off | 0 % |
| Seconds on, no animation | about 0.02 % |
| Digit animation every second | about 0.07 % |
| Smooth movement (optional) | about 0.5 % |
| Memory in Task Manager, clock | 0.1–1.3 MB (was 2.5 MB and climbing) |
| Reserved (commit), clock | about 14 MB, mostly the .NET runtime; not held in RAM |
| Private memory, main window | about 60 MB, up to 105 MB after scrolling through all designs; only while open |
| CPU, main window visible | about 0.5 % with digit animation |
| Main window opens in | about 2 s, 3 s the first time |
| App / installer size | 85 KB / 115 KB |
