# Rotators

| Protocol | Rotators and interfaces | Default range |
|---|---|---|
| Prosistel | D controllers (azimuth only, ID A) and Combi-Track (az+el, ID A and B, tenths of a degree) | 0–360° |
| GS-232A / GS-232B | Yaesu GS-232, k3ng, ERC, many Arduino interfaces | 0–450° |
| SPID Rot2Prog / Rot1Prog | Alfa SPID | −180…540° |
| EasyComm I / II | SatNOGS and Arduino interfaces | 0–360° |
| DCU-1 / Rotor-EZ | Hy-Gain DCU-1, Rotor-EZ, RotorCard | 0–360° |
| rotctld | any rotator supported by Hamlib, also on another PC | read from the rotator |

The protocols are rewritten in C# from the [Hamlib](https://github.com/Hamlib/Hamlib) drivers.

**Command resolution**:
- one degree: GS-232, DCU-1, Prosistel D;
- a tenth of a degree: Prosistel Combi-Track, EasyComm and rotctld;
- SPID Rot2Prog: that of the controller (for example 0.5° or 0.1°).

For dishes choose a protocol with tenths and lower the "tracking threshold" (down to 0.1°). The default range is the one declared by the driver; with rotctld it is read from the configured rotator.

## Prosistel
- **Commands**: STX, ID, command, CR. 9600 baud, 8N1.
- **ID**: A for azimuth; for elevation B (Combi-Track) or E (separate D unit).
- **Multiplier**: 1 for D models, 10 for the Combi-Track.
- **STOP**: a special angle is sent. Hamlib uses 997; the driver comments also mention 977 (soft stop) and 999 (fast). Check your controller manual.

## If the port does not open
The program tells you why:
- **"already used by another program"**: close PstRotator, the logging software or Omni-Rig;
- **"does not exist"**: the COM number is wrong or the cable is disconnected.

## Reading and correction
- **Position polling**: how many milliseconds between controller queries (default 1000).
- **Azimuth correction**: added to the azimuth read. Useful if the rotator north is not true north.
- **Tracking threshold**: while tracking, the rotator moves only when the error exceeds this value, to save the motor.

## Prosistel with overlap

Prosistel controllers always read and accept 0…359° and choose the turn in the overlap zone themselves. In Settings › Rotator enter the overlap set in the controller menu: YA-ROT follows the passage through 0, shows the real range (for example 0…450°) and the OVERLAP box. With 0 the strip reminds you to set it.
