# Beacons

YA-ROT shows the beacons of the **IARU Region 1** list, from 50 MHz to 47 GHz, especially those **from 1296 MHz up**. One click and the antenna points.

## The beacon window
Open it with **Beacon…** in the map window, **…** in the strips or the **B** key.
- **Map on the left**: beacons coloured by band. **Filled dot** = reachable; **empty dot** = behind the terrain horizon (Copernicus DEM) or beyond the typical range of the band. The closed horizon is orange on the edge, the antenna lobe blue. The wheel changes the radius; a click on a beacon points the antenna.
- **Bands**: one button per band; by default 1296 MHz, 2.3, 3.4, 5.7, 10, 24 and 47 GHz are on.
- **Filters**: «only reachable», «within N km», search by callsign or locator.
- **List**: by distance, with frequency, locator, km, azimuth to a tenth, horizon elevation in that direction and **Point**. Below, the card of the chosen beacon.

With 8- or 10-character locators the azimuth is precise enough for a dish.

## The list
- **Update list** downloads it from iaru-r1-c5-beacons.org and saves it in `Dati/beacon.txt`, so it also works offline. If the site moves, type the new address in Settings › Memories and more.
- **Import file…** adds beacons from a CSV, a text or a saved HTML page.
- **Personal beacons** are in `Dati/beacon-personali.csv`, one per line: `callsign;MHz;locator;notes`.

Typical range used for the filled dot: 50 MHz 900 km, 144 MHz 800 km, 432 MHz 650 km, 1296 MHz 500 km, 2.3 GHz 400 km, 3.4 GHz 350 km, 5.7 and 10 GHz 300 km, 24 GHz 150 km, 47 GHz 80 km.

## In the strips
Above the zones there are **Zones** and **Beacon** buttons. With **Beacon** the reachable beacons of the chosen bands replace the zones, with band and azimuth: one click points.
