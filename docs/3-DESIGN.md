# Design

Quiet, legible, native. Segoe UI, one accent colour taken from Windows. Motion only when a digit changes.

## Layouts (15)
Glass, Minimal, Analog, Rings, Flip, Words, Orbit (time as planets), Bars, Binary, Dot matrix,
Segment (LED digits), Stack, Wave (liquid rises through the hour), Pill, Sun arc (progress of the day).

## Looks (24)
Colours, background strength and font chosen together: Midnight, Paper, Ember, Forest, Terminal,
Amber, Slate, Rose, Linen, Arctic, Blueprint, Newsprint, Carbon, Mint, Desert, Ocean, Plum, Gold,
Chalk, Sketch, Notebook, Ghost, Ink, Frost.

**Design = layout x look: 360 in total.** The build fails if a look with a solid background has text
contrast under 7:1 or accent contrast under 4:1.

## Animation
| Effect | When a digit changes |
|---|---|
| None | It just changes |
| Fade | Old and new cross-fade |
| Slide | New rises in, old leaves upwards |
| Drop | New falls in with a small bounce |
| Zoom | New grows in, old expands away |
| Flip | Old folds flat, new unfolds |

- Only the characters that changed move. Binary, Dot matrix and Segment always fade.
- *Smooth movement* makes hands, rings, planets, bars and waves glide continuously.
- Default is Slide, or Fade when Windows "Animation effects" is off. All pause in battery saver.

## Themes

| Token | Dark | Light |
|---|---|---|
| Card | `#121418` at 65 % | `#F8F8F6` at 75 % |
| Ink | `#FFFFFF` | `#181A1E` |
| Dim ink | ink at 70 % | ink at 70 % |
| Accent | Windows accent, mixed 35 % towards ink so it stays readable | same |

## Scale and opacity
- Sizes: Small 0.75×, Medium 1×, Large 1.4×, Extra large 2×, Huge 3×, multiplied by the monitor's DPI scale.
- Dragging the clock's edge gives any size from 0.4× to 6×, never larger than the screen. A side changes only the
  width or height, a corner scales the whole clock in its current shape, Esc cancels. Choosing a preset
  brings back the natural shape.
- A frame with corner handles appears while the mouse is over the clock, unless it is locked.
- Letters and dials are never stretched. Text and bars spread out, tiles and LED digits widen, round faces
  become rounded panels with the dial in the middle. `build\shapes.png` shows all of them.
- Opacity: 100, 85, 70 or 50 %, applied to the whole clock.

## Main window
Navigation on the left, live preview along the top, the selected page below. The preview shows the
clock, drawn by its own code at the chosen size, on the user's own wallpaper.

- One grey surface, title bar included; settings sit in cards one step lighter.
- The Windows accent marks only what is selected or on. Clock designs carry the colour.
- Follows Windows light/dark, accent, contrast themes and wallpaper, also while open.
- Spacing on a 4 px grid, controls 32 px high, icons from the Windows icon font.
- Selection is never colour alone: a border, a tick, or the word On/Off goes with it.

| Page | Contents |
|---|---|
| Designs | All 360 designs, filtered by layout |
| Layout | Changes the shape, keeps your colours and font |
| Animation | Digit effect, smooth movement |
| Appearance | Theme, size, font, colours, background strength, opacity, reset |
| Time and date | Seconds, date, 24-hour time |
| General | Show clock, start with Windows, always on top, lock, move to top right, exit |

Every control works from the keyboard and has a name for screen readers. Tab moves between groups,
arrow keys move inside one, Space selects.

## Appearance options
| Option | Choices |
|---|---|
| Text, accent and background colour | Any colour, using the Windows colour picker |
| Background strength | Default, Solid, 75, 50, 25 %, None. Does not fade the text |
| Font | Segoe UI, Bahnschrift, Consolas, Georgia, Impact, Trebuchet MS, Comic Sans MS, Segoe Print, Ink Free |
| Show date | On or off; Glass and Minimal get shorter without it |
| Reset to theme | Clears colours, font and background strength |

Custom colours override the theme. Choosing a theme brings back its text and background
colours but keeps a custom accent. Text shadows turn dark or light to suit the text colour.

## Menu (tray icon or right-click on the clock)
Dark on dark Windows. Open Desk Clock · Show/Hide · Layout · Size · Always on top · Lock in place · Exit
