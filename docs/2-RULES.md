# Rules

## Performance
1. No polling. One one-shot timer, aimed at the next second or minute boundary.
2. No timer at all while the clock is hidden or the display is off.
3. Seconds switched off, or a design that does not use them, means one wake-up per minute.
4. The drawing surface is reused; it is rebuilt only when the size changes.
5. Animation frames are drawn only for 350 ms after a change. Continuous movement is opt-in.
6. Every GDI object, icon and menu that is created is released.

Budget: average CPU under 1 % for almost every design and never above 2 % (smooth movement excepted), Task Manager memory around 1 MB, exe under 500 KB.

## Code
1. `DeskClock.cs` is the clock, `Drawing.cs` colours, text and animation, `Kit.cs` the drawing toolbox, `Designs\` the designs, `MainWindow.*` the window, `Setup.cs` the installer, `Check.cs` the build check. No third-party packages.
2. Must compile with the `csc.exe` included in Windows (C# 5 syntax).
3. The clock process must never load WPF. Only `OpenMainWindow` may touch it.
4. New design = one `F(...)` call at the end of the last file in `src\Designs` (the saved setting is its place in the list), and the count in `Check.cs`. New colours = one line in `Looks`.
5. A design is a new idea, not a recolour: its own structure, lettering and material. It uses only fonts that come with
   Windows, no logos or characters from other products, and `W`, `H` or `Mid()` so it can be stretched.
6. New font = one name in `Fonts` and one factor in `FontScale`.
7. Test with `build.cmd test`; it uses its own settings and never touches the real clock.
8. `build.cmd` runs the self-check first. A failed check means no exe.

## Behaviour
1. Never take keyboard focus from the app in use, except while the menu is open.
2. The clock never appears in the taskbar or Alt+Tab. The main window does, like any app.
3. The clock must always be reachable: if its monitor is gone, move it on-screen.
4. Follow the system's language, 12/24-hour default, accent colour and DPI.
5. Starting with Windows is off until the user turns it on.

## Measured (v2.0, Windows 11, 12 logical CPUs, share of the whole CPU)
| | Actual |
|---|---|
| Hidden, or seconds off | 0 % |
| 11 designs across the groups, seconds on, own animation | 0 to 1.1 %, 0.25 % on average |
| Drawing one frame, all designs | 0.9 ms on average, 14 ms for the slowest |
| Memory in Task Manager, clock | 0.14–0.44 MB, 1.5 MB for a moment while drawing |
| Reserved (commit), clock | about 16 MB, mostly the .NET runtime; not held in RAM |
| Private memory, main window | about 55 MB, up to 95 MB after scrolling through all designs; only while open |
| CPU, main window visible | about 0.8 % |
| Main window opens in | about 2 s, 3 s the first time |
| App / installer size | 385 KB / 414 KB |
