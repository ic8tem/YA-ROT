# CALL3.TXT

CALL3.TXT links callsigns to locators. YA-ROT uses it in the search and for stations chosen in FT8 programs.

- **Update** downloads and merges the same sources as LIVETROPOVHF and MSHV-IC8TEM, in this order:
  1. CALL3.TXT from **WSJT-X Improved**;
  2. EME CALL3 from **W7GJ**;
  3. **JTDX grid_data.bin**.

  Then it adds the entries of the previous file that the sources lack. Timeouts are long, up to 5 minutes per source.
- **Manual entries**: type "CALLSIGN LOCATOR" in the search field (for example `IK0ABC JN61FW`) and press **Save**. Manual entries go at the top of the file, override the sources and survive updates.
- You can point to the **LIVETROPOVHF CALL3.TXT**. Its blocks of manual entries and cluster corrections are kept intact.
