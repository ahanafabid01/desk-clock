# Security

## Guarantees
- **No network.** No sockets, update checks or telemetry.
- **No admin.** The manifest requests `asInvoker`; everything is per-user.
- **One file written by the app:** `%LOCALAPPDATA%\DeskClock\startup.profile`, made by .NET to open the main
  window faster. Settings are numbers in `HKCU\Software\DeskClock`.
- **Wallpaper:** the main window reads the current wallpaper picture to show it behind the preview. It is
  never copied, stored or sent.
- **No other personal data** read, stored or logged. No keyboard or mouse hooks.
- **No dependencies**, so no package supply chain.

## Threats and handling

| Risk | Handling |
|---|---|
| Tampered or corrupt settings | Type-checked and clamped; bad values fall back to defaults |
| DLL planting beside the exe | Native imports are restricted to `System32` |
| Unquoted start-up path | The Run entry is always written with quotes |
| Unwanted persistence | Start with Windows is off by default; the menu item removes the entry |
| Messages from other apps | Custom messages can only show/hide the clock, open its menu, make it re-read its validated settings, or refresh, raise or close the main window |

One event listener is used: Windows reports which window came to the foreground, and the app
reads only that window's class name, to handle Show Desktop. Nothing is stored.

## Known limits
- The exe is not code-signed, so SmartScreen may warn if it is copied to another PC.
- Any program running as the same user can change the same HKCU settings; Windows has no
  boundary there.

## Installer
- Per-user, no admin rights, downloads nothing; the app is embedded in the setup exe.
- The uninstaller refuses to run outside the installed folder and never deletes a folder that
  still contains other files.

## Remove completely
Settings > Apps > Installed apps > Desk Clock > Uninstall, and tick *Also delete my settings*.
If you only ran the portable exe: exit the clock, delete the exe, then delete
`HKCU\Software\DeskClock` and `%LOCALAPPDATA%\DeskClock`.
