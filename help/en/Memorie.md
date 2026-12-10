# Memories, parking, calibration, keys

## Pointing memories
In **Settings › Memories and more** write one memory per line, `name ; azimuth or locator`, for example `Repeater ; 95` or `IK0ABC ; JN61FW`. They appear as **★** buttons in the map and the strips, before the zones. Keys **1…9** recall the first nine.

## Automatic parking
- **After N minutes still** the antenna goes to the park position (not while tracking). 0 = never.
- **Park when YA-ROT closes**.

## Guided calibration
Open it with **Calibration…** or the **T** key.
1. **True north**: point the antenna at a known reference (Sun, Moon, a locator or a typed azimuth) and press **Compute**: the correction is true azimuth − read azimuth. **Apply** saves it.
2. **End stops**: check the real rotation range and, if needed, type it in the limits.
3. **Park**: «Use the current position».

## N1MM Logger+ both ways
N1MM commands YA-ROT on the port of Settings › UDP and FT8. With **Send the antenna position to N1MM Logger+** YA-ROT sends the azimuth back every second, like the N1MM rotor server (default 127.0.0.1, port 13010).

## Keyboard shortcuts
| Key | Action |
|---|---|
| Esc or Space | STOP |
| ← / → | −10° / +10° (with Shift ±1°) |
| P | park |
| A | next antenna on the rotator |
| 1…9 | memories (without memories: the zones) |
| B | beacons |
| T | calibration |
| M | map / strip |
| F1 | help |
| Ctrl+, | settings |

While typing in a field only Esc and F1 work.

## Night themes and 4K monitors
- **Settings › Station › Theme** has **Red night (shack)**, dark reds and amber on black, and **Dimmed night**, warm low-contrast greys.
- On the large map the text grows with the window; **Memories and more** adds a factor from 0.7 to 2.5.
- The **vertical strip** is adjustable like the horizontal one: width from the inner edge, height from the bottom edge, position by dragging the header (it snaps near the right and left edges).

## Memories from the window

The «★ +» button (on the map and strips) adds a memory with the point chosen on the map or, if there is none, the current azimuth. Right-click a memory: «Remove memory».
