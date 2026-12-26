# Logic

## Start-up
1. Take a per-session mutex. If the clock is already running, this copy becomes the main window.
2. Load settings from the registry; clamp every value to its valid range.
3. Create the layered window and the tray icon, draw once, start the timer.
4. Unless started with `--tray` (Start with Windows), launch a second copy: the main window.

## Two processes
```
main window --writes registry, posts WM_RELOAD--> clock re-reads and validates settings
clock --broadcasts "changed" / "exiting" / "activate"--> main window refreshes / closes / comes forward
```
Design cards are drawn just before they scroll into view, colour cards only while their page is open. The wallpaper is scaled once per window
size, not per frame. The window is drawn without the graphics card, which saves about 40 MB.

Closing the window ends only its process. Exiting the clock closes the window too.

## Tick
```
timer fires -> read local time -> paint into the reused bitmap
            -> UpdateLayeredWindow -> set a one-shot timer for the next boundary
```
After each update the clock returns unused memory to Windows (every 5 s while gliding), and also
when it is hidden or the display turns off.

While painting, a design that asks for the seconds sets a flag; one that never asks is drawn once a minute.
Each delay is computed from the current time, so error never accumulates.

## Events

| Event | Action |
|---|---|
| Hidden / display off | Stop the timer |
| Shown / display on / resume / clock or time zone changed | Redraw and restart the timer |
| Drag finished | Save position |
| Monitor added, removed or resized | Restore saved position, clamped on-screen |
| DPI changed | Rebuild the surface at the new scale |
| Explorer restarted | Add the tray icon again |
| Show Desktop (Win+D) | Raise the clock above the desktop; lower it when another app is used |

## Resizing the clock
Windows runs the drag: hit-testing names the side or corner, `WM_SIZING` is answered with the nearest
allowed rectangle, and each new size redraws the clock. Width and height are saved separately (`Scale`,
`ScaleY`, thousandths); content is drawn at the smaller one and spread over the rest. The main window saves
its own size and place in `Window` when it closes.

## Window level
- **Always on top on:** top-most.
- **Off:** bottom of the window stack, just above the desktop.

## Words
Minutes round to the nearest 5. Up to 30 is "past" this hour, above 30 is "to" the next.
Rounding up to 60 becomes the next hour's "o'clock".

## Animation
Stateless: the old value is simply the time one second ago, and progress is milliseconds since the
second began. Next wake-up: 45 ms if gliding, 25 ms during the first 350 ms after a change,
otherwise the next boundary.

## Installer
1. Default folder `%LOCALAPPDATA%\Programs\Desk Clock`; always a folder of its own.
2. Ask a running clock to exit, write the new exe beside the old one, then swap.
3. Create shortcuts, the optional start-up entry and the Installed apps entry.
4. Uninstall removes only what was installed. Settings go only if the box is ticked. The folder is
   deleted only if empty.

Silent: `DeskClockSetup.exe /S [/D=folder]`, `Uninstall.exe /uninstall /S`.

## Settings
`HKCU\Software\DeskClock`, all DWORD: `Style Scale ScaleY Opacity Theme Seconds H24 OnTop Locked
Visible X Y
Background Font ShowDate Effect Smooth TextColor AccentColor BackColor`. Colours are `0xRRGGBB`; -1 means "as the design was made". `Style` is a place in the list of designs, `Effect` 99 the design's own effect. Saved when changed, never on a tick.
