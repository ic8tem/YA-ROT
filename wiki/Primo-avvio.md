# Primo avvio

1. Apri **Impostazioni › Stazione**. Scrivi il tuo **locatore**: bastano 6 caratteri, ma ne puoi scrivere fino a 10 (per esempio `JN70CN83CL`, precisione di circa 20 m): con 10 caratteri le direzioni sono abbastanza precise anche per puntare un disco. Azimut e distanze si leggono al decimo. Poi l'altezza dell'antenna e il tema dei colori.
2. In **Impostazioni › Rotore** scegli il protocollo e la porta COM (vedi [[Rotori]]).
3. Premi **Salva**, poi **Collega** nella fascia in alto.

![Impostazioni, stazione](immagini/10-impostazioni-stazione.png)

Al primo avvio il programma scarica alcuni dati da internet: le coste e i confini (Natural Earth), gli elementi kepleriani e le frequenze dei satelliti. Poi lavora anche senza rete. Il CALL3.TXT invece si scarica solo quando premi **Aggiorna** (vedi [[CALL3.TXT]]).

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
