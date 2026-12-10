# Dati e file

Tutto sta nella cartella **Dati** accanto al programma, **mai in AppData**. Su Mac sta accanto a YA-ROT.app.

| File | Contenuto |
|---|---|
| `YA-ROT.json` | impostazioni |
| `CALL3.TXT` | nominativi e locatori |
| `ne_50m_*.geojson`, `ne_10m_*.geojson` | coste, terre e confini (Natural Earth) |
| `satelliti.tle`, `satnogs_transmitters.json` | elementi kepleriani e frequenze dei satelliti |
| `orizzonte.txt` | orizzonte dal terreno |
| `registro.txt`, `errori.txt` | registro dei comandi e degli errori |

## Riconoscimenti
- Hamlib (protocolli dei rotori; driver Prosistel di IZ7CRX)
- SGP.NET (MIT)
- CelesTrak
- SatNOGS DB
- Natural Earth
- Copernicus DEM GLO-90 tramite Open-Meteo
- AirScout di DL2ALF (messaggi Win-Test)
- YAEC (Luna, Sole, radiosorgenti)
- YA-NEC (temi e stile)

## Più istanze sullo stesso PC
Puoi aprire YA-ROT più volte, per esempio una per il rotore dei 2 m e una per quello delle HF.
- Ogni istanza ha le sue impostazioni: `YA-ROT.json` per la prima, `YA-ROT-2.json`, `YA-ROT-3.json`… per le altre, e il suo `registro-2.txt`.
- Senza parametri si prende il primo numero libero. Per fissarlo crea un collegamento con `--istanza 2` (per esempio `YA-ROT.exe --istanza 2`). Su Mac: `open -n YA-ROT.app --args --istanza 2`.
- Una nuova istanza parte dalle impostazioni della prima, con le porte UDP spostate di 10 (12010, 12050, 9881, 9882), l'ascolto WSJT-X e la scheda relè spenti e senza collegarsi da sola al rotore: scegli in **Impostazioni › Rotore** il suo protocollo e la sua porta.
- Il numero compare nel titolo, per esempio **YA-ROT [2]**, e le strisce delle altre istanze si affiancano invece di sovrapporsi.
