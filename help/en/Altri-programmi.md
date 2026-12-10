# Other programs: AirScout, FT8, loggers

| Program | Port | What it does |
|---|---|---|
| **AirScout** | UDP 9872 | follows aircraft for aircraft scatter, also **without an elevation rotator** |
| **Win-Test** (also AirScout in Win-Test mode) | UDP 9871 | SETAZIMUTH |
| **PstRotator UDP** (loggers, trackers, SatDump…) | UDP 12000 | `<PST><AZIMUTH>…</AZIMUTH></PST>`, ELEVATION, STOP, QRA; replies to AZ? and EL? on port 12001 |
| **N1MM Logger+** | UDP 12040 | rotator messages (goazi, stop) |
| **WSJT-X, JTDX, MSHV** | UDP 2237 (off by default) | DX Call, DX Grid and dial frequency from the Status message |
| **WSJT-X, JTDX, NBMODES-IC8TEM, MSHV** | status files | `wsjtx_status.txt` and `mshv_status.txt` |

## AirScout
In AirScout open **Options › Track**:
1. as UDP output choose **"AirScout"** (port 9872) or **"Win-Test"** (port 9871);
2. enable tracking.

AirScout also sends azimuth alone, so YA-ROT turns the antenna after the aircraft even without an elevation module.

## FT8 programs
When you double-click a decode in WSJT-X, JTDX, NBMODES-IC8TEM or MSHV, the program writes the DX callsign and locator to its status file.
- YA-ROT reads the file every second, shows the station in green on the map and, with **"Turn towards the chosen station"**, turns the antenna. Forbidden sectors and range are respected.
- If the locator is missing, it is looked up in CALL3.TXT.
- The frequency in the file selects the **band relays** (see Relay board).
- WSJT-X, JTDX and NBMODES files are found automatically in the temporary folder. For **MSHV** add the folder of its `mshv_status.txt` in the settings.

UDP listening on port 2237 is off by default, so as not to take packets away from other programs. If you switch it on, you can use a multicast address such as 224.0.0.1 to share the port.

With **"Accept commands"** off, YA-ROT shows what arrives but does not move the antenna.

## External control via rotctld (Hamlib)

YA-ROT acts as a rotctld server on TCP port 4533 (Settings › UDP and FT8): Gpredict, rotctl -m 2, SatDump, Log4OM, CQRLOG and other Hamlib programs read the position and command the rotator, whatever it is. In Gpredict: Edit › Preferences › Interfaces › Rotators, host localhost, port 4533. Commands: p, P az el, S, K, M, _, \dump_state. By default it accepts only this PC; there is an option for the local network. If the rotator itself is a rotctld on port 4533 of this PC, YA-ROT uses 4534.
