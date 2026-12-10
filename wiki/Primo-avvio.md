# Primo avvio

Alla prima apertura YA-ROT chiede i dati della stazione:

![Primo avvio](immagini/05-primo-avvio.png)

1. Scrivi il tuo **locatore**: bastano 6 caratteri, ma ne puoi scrivere fino a 10 (per esempio `JN70CN83CL`, precisione di circa 20 m). Con 10 caratteri le direzioni sono abbastanza precise anche per puntare un disco; azimut e distanze si leggono al decimo.
2. Il programma legge subito la **quota del suolo** al tuo QTH dal **Copernicus DEM GLO-90** e te la mostra, per esempio «23 m sul livello del mare».
3. Scrivi a che **altezza sul suolo** sta l'antenna. La quota dell'antenna sul mare, cioè suolo più antenna, serve per Luna e satelliti; l'altezza sul suolo serve per l'orizzonte dal terreno.
4. Premi **Fatto**. Puoi cambiare tutto in seguito da **Impostazioni › Stazione**, dove trovi anche il tema dei colori.

Poi, in **Impostazioni › Rotore**, scegli il protocollo e la porta COM (vedi [[Rotori]]) e premi **Collega** nella fascia in alto.

![Impostazioni, stazione](immagini/10-impostazioni-stazione.png)

Al primo avvio il programma scarica anche alcuni dati da internet: le coste e i confini (Natural Earth), gli elementi kepleriani e le frequenze dei satelliti. Poi lavora anche senza rete. Il CALL3.TXT invece si scarica solo quando premi **Aggiorna** (vedi [[CALL3.TXT]]).

## La finestra
- **In alto**: il nome del rotore collegato, la scelta tra mappa continentale e mondiale, Collega/Scollega e Impostazioni.
- **A sinistra**: la mappa.
- **A destra**, dall'alto in basso:
  - **Antenna**: azimut ed elevazione letti, il campo per scrivere un azimut, STOP, ±10° e Park;
  - **Lobo dell'antenna**: l'apertura a −3 dB;
  - **Cerca una stazione**: per nominativo o locatore;
  - **Inseguimento**;
  - **Da altri programmi**;
  - **Preset**;
  - **Sole e Luna**.
- **In basso**: l'ora UTC, gli ascolti UDP attivi e l'ultimo messaggio.

## Mappa e finestra a lato

Dopo le prime impostazioni si apre la finestra con la mappa; YA-ROT chiede poi se aggiungere la finestra ancorata a lato dello schermo (verticale o orizzontale) e se deve potersi spostare liberamente. Si cambia in ogni momento in Impostazioni › Viste e moduli.
