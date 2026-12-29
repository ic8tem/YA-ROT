# Limiti, overlap e orizzonte

![Impostazioni, limiti e orizzonte](immagini/16-impostazioni-limiti-orizzonte.png)

## Escursione del rotore
Con la spunta **«Escursione dal driver»** valgono i limiti del protocollo, come in Hamlib. Se il tuo rotore gira di più o di meno (450, 500, 540°…), togli la spunta e scrivi i valori a mano.

## Overlap
Se il rotore gira oltre i 360°, la stessa direzione si può raggiungere in due modi. Per esempio 30° e 390°.
- Con **«Usa l'overlap»** il programma sceglie il giro più corto dalla posizione attuale, purché resti dentro l'escursione e non attraversi un settore vietato.
- Quando il rotore è oltre i 360° (o sotto lo 0°) compare l'avviso **OVERLAP**, sia sulla mappa sia nel riquadro *Antenna*.

![Overlap](immagini/04-overlap.png)

## Settori vietati
Si scrivono uno per riga, come `120-150 tetto del vicino`, in gradi geografici e in senso orario. L'antenna **non punta e non passa** dentro un settore vietato: il comando viene rifiutato e compare un avviso rosso. Vale anche per i comandi che arrivano da AirScout, dai log e dai programmi FT8.

## Orizzonte dal terreno (facoltativo, solo informativo)
Il pulsante **Calcola dal terreno** scarica le quote del **Copernicus DEM GLO-90** (ESA) tramite Open-Meteo, entro 50 km dal tuo QTH, e calcola l'elevazione dell'orizzonte ogni 2° di azimut. Tiene conto dell'altezza dell'antenna sul suolo e della rifrazione standard.

Dalla 1.0.1 il terreno aiuta a capire le chiusure del rotore, ma **la scelta resta sempre tua**: nessuna di queste funzioni blocca l'antenna.

- **Fascia d'orizzonte** sul bordo della mappa, delle strisce e della rosa grande: **verde** dove l'orizzonte è aperto, **arancio** vicino alla soglia, **rosso** dove è chiuso. Dentro la fascia c'è il **fine corsa** (trattino rosso) e la **zona di overlap** (arco arancio), così vedi insieme fine corsa, overlap, settori vietati e chiusure del terreno. L'overlap si può nascondere (dalla 1.1.4 anche dal riquadro «Antenne sul rotore» della finestra principale, «Mostra l'overlap»): spariscono l'arco arancio, la scritta OVERLAP e il colore arancio, e resta un solo trattino rosso al polo del passaggio. Con l'overlap visibile i trattini rossi sono due, ai due fine corsa, agli estremi dell'arco.
- **Avviso al puntamento**: quando l'antenna va dove l'orizzonte supera la soglia, il registro e la riga dei comandi dicono per esempio «orizzonte 4,5° a 120° (ostacolo a 12 km)».
- **Meteor scatter**: l'elevazione del punto caldo si confronta con l'orizzonte in quella direzione. Se l'HOT scelto è coperto dal terreno e quello dall'altro lato no, YA-ROT lo scrive («HOT A coperto dal terreno…; HOT B libero…»), ma gira comunque sull'HOT che hai scelto tu.
- **Proponi settori dal terreno**: mette nella casella dei settori vietati i tratti dove il terreno supera la soglia, con la nota «terreno, orizzonte fino a …°». Controlli, togli quelli che non vuoi e salvi: **diventano vincolanti solo se li salvi**.

Il modello vede il terreno, non i palazzi e gli alberi vicini: per quelli scrivi i settori a mano.

## Collegamento perso e chiusura mentre il rotore gira

- Se il collegamento col rotore cade mentre gira (cavo, rete, controllore spento) e poi torna, YA-ROT **non riprende il comando**: manda lo STOP, così l'antenna resta dov'è, e avvisa con la direzione verso cui stava girando. Il comando lo ridai tu.
- Se chiudi YA-ROT mentre il rotore gira, YA-ROT chiede: **Ferma e chiudi**, **Lascia finire e chiudi** (il controllore completa il giro da solo) o **Annulla**. Con «Parcheggia alla chiusura» attivo vale il parcheggio e la domanda non compare.

## Prosistel: overlap simmetrico rispetto al polo del passaggio (dalla 1.1.4)

Appena il controllore dice se il rotore è **nord passante** (fine corsa a Sud) o **sud passante** (fine corsa a Nord), YA-ROT mette l'overlap **metà prima e metà dopo il polo del passaggio**:

| Rotore | Escursione | Zona di overlap |
|---|---|---|
| nord passante, overlap 135° | 112,5° … 607,5° | da 112,5° a 247,5°, centrata sul Sud |
| sud passante, overlap 135° | −67,5° … 427,5° | da 292,5° a 67,5°, centrata sul Nord |

Il giro lo decide comunque il controllore: YA-ROT gli manda sempre la direzione 0…359°.
