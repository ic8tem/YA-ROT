# Dati e file

Tutto sta nella cartella **Dati** accanto al programma, **mai in AppData**. Su Mac sta accanto a YA-ROT.app.

| File | Contenuto |
|---|---|
| `YA-ROT.json` | impostazioni |
| `YA-ROT.json.bak` | copia di sicurezza dell'ultimo file buono delle impostazioni (dalla 1.0.6) |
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
- **Si avvia una sola istanza** (dalla 1.0.6): riaprendo YA-ROT mentre è già aperto non nasce una copia, torna davanti la finestra aperta. Un rotore indipendente si aggiunge con **Impostazioni › Rotore › Altri rotori › «Rotore indipendente in un'altra finestra»** (o con `--nuova-istanza`), che apre l'istanza col primo numero libero. Per aprire un'istanza precisa: `--istanza 2` (per esempio `YA-ROT.exe --istanza 2` in un collegamento sul desktop).
- **La prima istanza avvia le altre**: all'avvio cerca le istanze configurate, cioè `YA-ROT-2.json`, `YA-ROT-3.json`… con un rotore diverso da quello della prima (altro tipo, porta o indirizzo), e le fa partire se non sono già aperte. Le copie con lo stesso rotore della prima non partono, nemmeno aprendole con `--istanza N`: al loro posto si mostra la prima (dalla 1.0.7).
- Una nuova istanza parte dalle impostazioni della prima, con le porte UDP spostate di 10 (12010, 12050, 9881, 9882), l'ascolto WSJT-X e la scheda relè spenti e senza collegarsi da sola al rotore: scegli in **Impostazioni › Rotore** il suo protocollo e la sua porta.
- Il numero compare nel titolo, per esempio **YA-ROT [2]**, e le strisce delle altre istanze si affiancano invece di sovrapporsi.

## Se il file delle impostazioni si rovina

Dalla 1.0.6, a ogni salvataggio l'ultimo file buono diventa `YA-ROT.json.bak` e il nuovo prende il suo posto in un colpo solo. Se all'avvio `YA-ROT.json` è rovinato (crash o mancanza di corrente mentre si salvava), YA-ROT lo mette da parte come `YA-ROT.json.rovinato-<data>`, riparte dalla copia di sicurezza e lo dice con un avviso. Solo se manca anche la copia riparte dalle impostazioni di serie.
