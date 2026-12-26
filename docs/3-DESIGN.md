# Design

Every design is its own small object: a cassette, a compass, a lighthouse. The app around them is quiet and native.

## Designs (360)
| Group | Designs | For example |
|---|---|---|
| Digital | 30 | Half and half, Totem, Day line |
| Analog | 36 | Dress watch, Deep diver, Skeleton |
| Typography | 29 | Swiss poster, Ransom note, Storybook |
| Retro tech | 30 | Cassette, Nixie tubes, Departures board |
| Neon and light | 25 | Brick wall neon, Lava lamp, Lighthouse |
| Nature | 26 | Aquarium, Snow globe, Hot-air balloons |
| Space | 24 | Ringed planet, Constellation, Mars rover |
| Geometric | 26 | Primary blocks, Isometric cubes, Moire |
| Objects | 29 | Toaster, Boarding pass, Hourglass |
| Gauges | 24 | Speedometer, Radar, Water tank |
| Pixels and games | 23 | Platform hero, Dominoes, Chessboard |
| Clever | 30 | Word search, Twenty-four clocks, Abacus |
| Paper and craft | 28 | Knitted jumper, Embroidery hoop, Wax seal letter |

Each one has its own structure, lettering, material, colours and animation. "All" in the gallery takes one from each
group in turn. The 15 designs of version 1 are still there and keep their settings.

## Colours
"Original" is what a design was drawn with. 26 other sets can be put on any design: Dark, Light, Midnight, Paper, Ember,
Forest, Terminal, Amber, Slate, Rose, Linen, Arctic, Blueprint, Newsprint, Carbon, Mint, Desert, Ocean, Plum, Gold,
Chalk, Sketch, Notebook, Ghost, Ink, Frost. They change text, accent and background; details such as wood, sky or
metal stay. The build fails if a set with a solid background has text contrast under 7:1 or accent contrast under 4:1.

The 15 oldest designs use a dark or light card, white or near-black text and the Windows accent, mixed 35 % towards the
text colour so it stays readable.

## Animation
13 effects when a digit changes: Fade, Slide, Drop, Zoom, Flip, Roll, Spin, Swing, Bounce, Wipe, Ghost, Glitch, Type.
- Each design has the effect that suits it; one effect can also be chosen for all.
- Only the characters that changed move. Digits made of dots or segments fade.
- Water, snow, fish, gears, flames and the like move a step each second. *Smooth movement* makes them glide.
- With Windows "Animation effects" off, digits only fade until a design or an effect is picked. Someone who chose None
  keeps None. All pause in battery saver.

## Scale and opacity
- Sizes: Small 0.75×, Medium 1×, Large 1.4×, Extra large 2×, Huge 3×, multiplied by the monitor's DPI scale.
- Dragging the clock's edge gives any size from 0.4× to 6×, never larger than the screen. A side changes only the
  width or height, a corner scales the whole clock in its current shape, Esc cancels. Choosing a preset
  brings back the natural shape.
- A frame with corner handles appears while the mouse is over the clock, unless it is locked.
- Letters and dials are never stretched. Text and bars spread out, tiles and LED digits widen, round faces
  become rounded panels with the dial in the middle. `build\wide.png` and `build\tall.png` show all of them.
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
| Designs | All 360 designs, filtered by group. Picking one starts it with its own colours, lettering and animation |
| Colours | The current design in its own colours and 26 others |
| Animation | Digit effect, smooth movement |
| Appearance | Size, font, colours, background strength, opacity, reset |
| Time and date | Seconds, date, 24-hour time |
| General | Show clock, start with Windows, always on top, lock, move to top right, exit |

Every control works from the keyboard and has a name for screen readers. Tab moves between groups,
arrow keys move inside one, Space selects.

## Appearance options
| Option | Choices |
|---|---|
| Text, accent and background colour | Any colour, using the Windows colour picker |
| Background strength | Default, Solid, 75, 50, 25 %, None. Does not fade the text |
| Font | Original, Bahnschrift, Consolas, Georgia, Impact, Trebuchet MS, Comic Sans MS, Segoe Print, Ink Free |
| Show date | On or off; Glass and Minimal get shorter without it |
| Reset to the design's own look | Its own colours, font, background and animation |

Text shadows turn dark or light to suit the text colour.

## Menu (tray icon or right-click on the clock)
Dark on dark Windows. Open Desk Clock · Show/Hide · Next design · Surprise me · Size · Always on top · Lock in place · Exit
