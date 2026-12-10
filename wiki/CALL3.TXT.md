# CALL3.TXT

Il CALL3.TXT associa i nominativi ai locatori. YA-ROT lo usa nella ricerca e per le stazioni scelte nei programmi FT8.

![Impostazioni, dati](immagini/15-impostazioni-dati.png)

- **Aggiorna** scarica e unisce le stesse fonti di LIVETROPOVHF e MSHV-IC8TEM, in quest'ordine:
  1. CALL3.TXT di **WSJT-X Improved**;
  2. CALL3 EME di **W7GJ**;
  3. **grid_data.bin di JTDX**.

  Poi aggiunge le voci del file precedente che le fonti non hanno. I tempi di attesa sono lunghi, fino a 5 minuti per fonte.
- **Voci a mano**: scrivi nel campo di ricerca «NOMINATIVO LOCATORE» (per esempio `IK0ABC JN61FW`) e premi **Salva**. Le voci a mano vanno in cima al file, valgono sopra le fonti e restano agli aggiornamenti.
- Puoi indicare il **CALL3.TXT di LIVETROPOVHF**. I suoi blocchi di voci a mano e di correzioni dal cluster restano intatti.
