# Antennas on the rotator

You can have up to **4 antennas** on the same rotator: for example the 2 m yagi and a rotary dipole for another band, mounted at a different angle.

For each antenna in **Settings › Antennas**:
- **name** and **colour** (on the map and in the clock);
- **offset**: the angle by which the antenna is turned relative to the rotator direction, from **0 to 359°**;
- **lobe**: the −3 dB beamwidth;
- **bidirectional**: for a dipole the two opposite lobes are drawn.

## Point with
"Point with" chooses the antenna to aim. Zones, search, clock, map, AirScout and FT8 programs all aim **that antenna**.

Example: dipole with 120° offset, you want New York at 302°. The rotator goes to 302 − 120 = **182°**. The dipole is bidirectional, so 2° also works: YA-ROT chooses the closest solution that respects the rotation range and the forbidden sectors.

If a relay is assigned to an antenna (Settings › Relays), choosing the antenna also switches the coax.
