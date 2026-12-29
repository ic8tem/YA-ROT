# La mappa

La mappa è **azimutale equidistante** e centrata sul tuo locatore. Ogni retta che parte dal centro è un cerchio massimo, cioè la direzione in cui punta l'antenna. La distanza dal centro è proporzionale ai chilometri.

## Due configurazioni generali
- **Continentale**: il raggio lo scegli tu (predefinito 3500 km) e lo cambi con la **rotellina** del mouse. Mostra la griglia dei **quadrati** (JN70) con le scritte e usa il dettaglio alto delle coste (Natural Earth 1:10M).
- **Mondiale**: tutto il mondo fino agli antipodi, con la griglia dei **campi** (JN).

![Mappa mondiale con la Luna](immagini/02-mappa-mondiale-luna.png)

## Eccentrica (1.2)
Con **Eccentrica** il centro della mappa non è più il tuo QTH ma un punto a scelta: per esempio da JN70CN83CL puoi mettere il centro in **JO70CL83CL** e vedere insieme il Mediterraneo, l'Europa centrale e la Scandinavia. Il centro si sceglie:
- scrivendo un **locatore** (o un nominativo, cercato nel file dei locatori) e premendo **Vai** o Invio;
- **trascinando** la mappa con il mouse;
- con **Su di me** (torna sul QTH) o **Centra sul lobo** (sposta il centro lungo la direzione dell'antenna).

La **rotellina** e i pulsanti **− +** cambiano il raggio. La stazione resta al suo posto sulla mappa e tutto ciò che parte da lei segue i veri cerchi massimi: il **lobo**, la linea dell'antenna, la direzione comandata, il percorso lungo, le linee verso le stazioni e i **cerchi di distanza** (che nella proiezione si deformano). Il bordo graduato, l'orizzonte e i fine corsa stanno su una **rosa attorno alla stazione**, orientata come le direzioni vere. Puntatore, clic, doppio clic e tasto destro danno sempre azimut e distanza dalla tua stazione; la crocetta rossa è il centro della mappa.

![Mappa eccentrica](immagini/35-mappa-eccentrica.png)

Le configurazioni si regolano in **Impostazioni › Mappe** (la eccentrica usa quella continentale): raggio, cerchi di distanza, griglia, scritte, confini, dettaglio, meridiani e paralleli.

![Impostazioni, mappe](immagini/15-impostazioni-mappe.png)

## Cosa c'è sulla mappa
- **Lobo dell'antenna**: lo spicchio azzurro. L'apertura la scegli nel riquadro *Lobo dell'antenna*; per una 10 elementi sui 2 m è circa 30–35°.
- **Linea arancione tratteggiata**: la direzione comandata.
- **Linea grigia**: la notte è ombreggiata, aggiornata ogni minuto.
- **Sole e Luna**: i punti sotto di loro, e una tacca sul bordo quando sono sopra il tuo orizzonte.
- **Settori vietati** in rosso; **orizzonte chiuso** in arancione sul bordo (vedi [[Limiti e overlap|Limiti-e-overlap]]).
- **Stazioni**: in rosso quella cercata o cliccata, in verde quella scelta nei programmi FT8.

## Mouse
- Muovendo il mouse leggi, in basso, locatore, distanza, azimut e orizzonte del punto.
- **Un clic** su un punto lo sceglie: nel riquadro *Cerca* compaiono km e azimut, anche quello del percorso lungo.
- **Doppio clic**: l'antenna gira verso quel punto.
- **Percorso lungo (LP)**: scelto un punto, sulla mappa compare la linea tratteggiata verso l'azimut opposto con il riquadro rosso **«LP 345°»**: un clic sul riquadro gira l'antenna sul percorso lungo. **Maiusc + doppio clic** su un punto fa lo stesso in un colpo solo. Resta anche il pulsante **Lungo** nella colonna a destra.

## Cronologia e percorsi a tappe
- **Cronologia**: le ultime 20 direzioni puntate, con il motivo e l'ora; un clic ci torna.
- **Percorsi a tappe**: in **Impostazioni › Memorie** una riga per percorso, `nome ; azimut/secondi, azimut/secondi, … ; ripeti` (per esempio `Giro d'ascolto ; 0/60, 90/60, 180/60, 270/60 ; ripeti`). Il rotore va a ogni direzione, aspetta di arrivare, resta i secondi indicati e passa alla successiva. Si avvia con ▶ nella colonna della mappa; ■ o STOP lo ferma.

## Rosa grande e tema notte
![Rosa grande](immagini/33-rosa-grande.png)

![Tema notte](immagini/32-tema-notte.png)

- **◎** apre la **rosa grande** a schermo intero: azimut con numeri grandi, direzione comandata, velocità e tempo d'arrivo, STOP; clic sulla rosa per puntare, Esc per uscire.
- **🌙** passa al **tema notte** (rosso su nero) e, premuto di nuovo, torna al tema di prima.
