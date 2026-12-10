# Limits, overlap and horizon

## Rotation range
With **"Range from driver"** ticked, the protocol limits apply, as in Hamlib. If your rotator turns more or less (450, 500, 540°…), untick it and type the values.

## Overlap
If the rotator turns beyond 360°, the same direction can be reached in two ways, for example 30° and 390°.
- With **"Use overlap"** the program chooses the shortest turn from the current position, as long as it stays within the range and does not cross a forbidden sector.
- When the rotator is beyond 360° (or below 0°) the **OVERLAP** warning appears, on the map and in the *Antenna* box.

## Forbidden sectors
One per line, like `120-150 neighbour's roof`, in geographic degrees, clockwise. The antenna **does not point to or pass through** a forbidden sector: the command is refused and a red warning appears. This also applies to commands from AirScout, loggers and FT8 programs.

## Terrain horizon (optional, information only)
The **Compute from terrain** button downloads elevations from the **Copernicus DEM GLO-90** (ESA) via Open-Meteo within 50 km of your QTH and computes the horizon elevation every 2° of azimuth. It takes into account the antenna height above ground and standard refraction.

Where the horizon exceeds the chosen threshold, the map marks it in **orange** on the edge. The program warns you when you point there, but **does not stop you from turning**: you decide.
