<div align="center">

# Desk Clock

**A lightweight desktop clock for Windows with 360 designs.**

[![Build](https://github.com/ahanafabid01/desk-clock/actions/workflows/build.yml/badge.svg)](https://github.com/ahanafabid01/desk-clock/actions/workflows/build.yml)
[![Release](https://img.shields.io/github/v/release/ahanafabid01/desk-clock)](https://github.com/ahanafabid01/desk-clock/releases/latest)

[**Download the latest version**](https://github.com/ahanafabid01/desk-clock/releases/latest) · [Changelog](CHANGELOG.md) · [Report a problem](https://github.com/ahanafabid01/desk-clock/issues)

![Nine Desk Clock designs: digital, analog, LED, orbit, wave, flip, stacked, sun arc and pill](docs/images/hero.png)

</div>

## Features

- **360 designs:** 15 layouts in 24 looks, or your own colours, font and background.
- **Any size and shape:** drag a side to change the width or height, or a corner to scale the whole clock.
- **Animations:** digits can fade, slide, drop, zoom or flip, and clock hands can glide.
- **Stays out of the way:** lives in the system tray, can sit on the desktop or above other windows, and can be locked so clicks pass through it.
- **Light on your PC:** about 1 MB of memory in Task Manager and under 0.1 % CPU in normal use. [How it was measured](docs/2-RULES.md)
- **Private:** no network access, no administrator rights, no telemetry. [Security details](docs/5-SECURITY.md)

## Install

1. Download `DeskClockSetup.exe` from the [latest release](https://github.com/ahanafabid01/desk-clock/releases/latest).
2. Run it and choose **Install**.

Prefer not to install? Download `DeskClock.exe` and run it from any folder.

> [!NOTE]
> The files are not code-signed, so Windows may show "Windows protected your PC". Choose **More info**, then **Run anyway**.
> Each release lists SHA-256 checksums so you can check your download.

**Requires** 64-bit Windows 10 (version 1607 or later) or Windows 11. Tested on Windows 11.

**To remove it,** open Settings > Apps > Installed apps > Desk Clock > Uninstall.

## Use

| To | Do this |
|---|---|
| Open the settings | Start **Desk Clock**, or right-click the clock and choose **Open Desk Clock** |
| Move the clock | Drag its middle |
| Resize it | Drag a side or a corner. Esc cancels |
| Show or hide it | Click the tray icon |
| Install silently | `DeskClockSetup.exe /S` with an optional `/D=C:\Folder` |

![The settings window with a live preview and the design gallery](docs/images/settings.png)

![The same clock in its normal, wide and tall shapes](docs/images/resize.png)

<details>
<summary><b>See all 360 designs</b></summary>

![Every layout in every look](docs/images/designs.png)

</details>

## Build from source

You need nothing but Windows: the build uses the C# compiler that comes with it.

```bat
git clone https://github.com/ahanafabid01/desk-clock.git
cd desk-clock
build.cmd
```

This checks the logic, renders every design and creates `DeskClock.exe` and `DeskClockSetup.exe`.
`build.cmd test` makes separate test copies in `build\` that never touch your own clock or settings.

## Project structure

| Path | Contents |
|---|---|
| [`src/DeskClock.cs`](src/DeskClock.cs) | The clock: window, tray icon, settings |
| [`src/Drawing.cs`](src/Drawing.cs) | Layouts, looks and animations |
| [`src/MainWindow.cs`](src/MainWindow.cs), [`.xaml`](src/MainWindow.xaml) | The settings window |
| [`src/Setup.cs`](src/Setup.cs) | Installer and uninstaller |
| [`src/Check.cs`](src/Check.cs) | Checks that run on every build |
| [`docs/`](docs) | [Goals](docs/1-PROMPT.md), [rules](docs/2-RULES.md), [design](docs/3-DESIGN.md), [logic](docs/4-LOGIC.md) and [security](docs/5-SECURITY.md) |
| [`packaging/`](packaging) | Package definition |
