# Data and files

Everything is in the **Dati** folder next to the program, **never in AppData**. On Mac it is next to YA-ROT.app.

| File | Content |
|---|---|
| `YA-ROT.json` | settings |
| `CALL3.TXT` | callsigns and locators |
| `ne_50m_*.geojson`, `ne_10m_*.geojson` | coastlines, land and borders (Natural Earth) |
| `satelliti.tle`, `satnogs_transmitters.json` | satellite Keplerian elements and frequencies |
| `orizzonte.txt` | terrain horizon |
| `registro.txt`, `errori.txt` | command and error log |

## Credits
- Hamlib (rotator protocols; Prosistel driver by IZ7CRX)
- SGP.NET (MIT)
- CelesTrak
- SatNOGS DB
- Natural Earth
- Copernicus DEM GLO-90 via Open-Meteo
- AirScout by DL2ALF (Win-Test messages)
- KMTronic (relay board protocol)
- YAEC (Moon, Sun, radio sources)
- YA-NEC (themes and style)

## Several instances on the same PC
You can open YA-ROT more than once, for example one for the 2 m rotator and one for the HF rotator.
- Each instance has its own settings: `YA-ROT.json` for the first, `YA-ROT-2.json`, `YA-ROT-3.json`… for the others, and its own `registro-2.txt`.
- Without parameters the first free number is taken. To fix it, create a shortcut with `--istanza 2` (for example `YA-ROT.exe --istanza 2`). On Mac: `open -n YA-ROT.app --args --istanza 2`.
- A new instance starts from the settings of the first one, with UDP ports moved by 10 (12010, 12050, 9881, 9882), WSJT-X listening and the relay board off, and without connecting to the rotator by itself: choose its protocol and port in **Settings › Rotator**.
- The number appears in the title, for example **YA-ROT [2]**, and the strips of the other instances sit side by side instead of overlapping.
