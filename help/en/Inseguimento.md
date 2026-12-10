# Tracking: Moon, Sun, satellites, radio sources

In the **Tracking** box choose what to follow, then tick **"Track with the rotator"**.

- **Moon**: the ephemeris comes from YAEC (Meeus ch. 47, about 0.01° precision), with topocentric correction and refraction.
- **Sun**: Meeus ch. 25.
- **Radio sources**: Cas A, Cyg A, Tau A, Vir A, the galactic centre and the others in the YAEC table. The flux is indicative, computed at the working frequency.
- **Satellites**:
  - **Computation**: SGP4, with the SGP.NET library.
  - **Keplerian elements**: from the CelesTrak "amateur" group, downloaded again every 12 hours. The **TLE** button downloads them at once.
  - **Frequencies**: from the **SatNOGS** database, with downlink and uplink corrected for Doppler in real time.
  - **Pass**: next pass (start, maximum elevation, end) and ground track on the map.

## Without an elevation rotator
If the rotator has azimuth only, YA-ROT tracks anyway: it follows the azimuth and ignores elevation. This also applies to AirScout aircraft.

When the object is below the horizon, the rotator waits.
