# First start

On first launch YA-ROT asks for your station data:

1. Type your **locator**: 6 characters are enough, but you can type up to 10 (for example `JN70CN83CL`, about 20 m precision). With 10 characters the directions are precise enough to point a dish; azimuth and distance are shown to a tenth.
2. The program immediately reads the **ground elevation** at your QTH from the **Copernicus DEM GLO-90** and shows it, for example "23 m above sea level".
3. Type the antenna **height above ground**. The antenna height above sea level (ground plus antenna) is used for the Moon and satellites; the height above ground is used for the terrain horizon.
4. Press **Done**. You can change everything later in **Settings › Station**, where you also find the colour theme and the language.

Then, in **Settings › Rotator**, choose the protocol and the COM port (see Rotators) and press **Connect** in the top bar.

On first start the program also downloads some data from the internet: coastlines and borders (Natural Earth), satellite Keplerian elements and frequencies. After that it also works offline. CALL3.TXT is downloaded only when you press **Update** (see CALL3.TXT).

## The window
- **Top**: the connected rotator, continental or world map, Connect/Disconnect, Settings and **?** (help).
- **Left**: the map.
- **Right**, from top to bottom:
  - **Antenna**: azimuth and elevation read back, a field to type an azimuth, STOP, ±10° and Park;
  - **Antenna lobe**: the −3 dB beamwidth;
  - **Find a station**: by callsign or locator;
  - **Tracking**;
  - **From other programs**;
  - **Zones** and **Relays**;
  - **Sun and Moon**.
- **Bottom**: UTC time, active UDP listeners and the last message.

## Map and side window

After the first settings the map window opens; YA-ROT then asks whether to add the window docked at the side of the screen (vertical or horizontal) and whether it should move freely. Change it at any time in Settings › Views and modules.
