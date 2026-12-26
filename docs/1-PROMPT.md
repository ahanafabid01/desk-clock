# Prompt

> Build **Desk Clock**, a tiny clock widget for Windows 10/11 only.
>
> **Look:** a borderless, per-pixel-transparent clock that sits on the desktop, with
> 360 individually drawn designs in 13 groups, each with its own idea, lettering, colours and
> animation, 26 colour sets that can be put on any of them,
> five sizes plus free resizing by dragging, adjustable opacity, and custom colours, font and background.
>
> **Application:** opening the exe shows a normal window (title bar, taskbar button, icon) with
> a sidebar, a live preview and every setting. Closing it leaves the clock running.
>
> **Behaviour:** the clock lives in the system tray with no taskbar button. Left-click the tray icon to
> show or hide the clock; right-click the icon or the clock for the menu. Drag to move.
> It can be locked (click-through), kept on top, or left on the desktop. It remembers
> everything between runs and can start with Windows.
>
> **Performance:** CPU and memory come first. No polling. Wake only when
> the displayed time changes, draw animation frames only while something moves, and not at all while hidden or while the screen is off.
>
> **Technology:** C# calling Win32 directly, built with the compiler that ships in Windows.
> The main window uses WPF, also part of Windows, in a separate short-lived process.
> No Electron or NuGet packages.
>
> **Installation:** one `DeskClockSetup.exe`: per-user, no admin, shortcuts, an entry in
> Installed apps, in-place updates and a clean uninstall.
>
> **Security:** no network, no admin rights, no telemetry, no personal data stored.
>
> Follow `2-RULES.md`, `3-DESIGN.md`, `4-LOGIC.md` and `5-SECURITY.md`.

## Why C# and Win32

| Option | Verdict |
|---|---|
| Electron / WebView | Ships or hosts a browser to draw a clock. Rejected. |
| WPF / WinForms for the clock | Keeps a UI framework in memory all day. Rejected. |
| WPF for the main window | **Chosen.** Good-looking and accessible; its memory is freed when the window closes. |
| C / C++ / Rust | Lowest possible memory, but needs a compiler this PC does not have. |
| **C# + raw Win32 for the clock** | **Chosen.** Compiler and runtime are already part of Windows. |
