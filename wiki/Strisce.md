# Strisce e moduli

YA-ROT nasce per gli schermi piccoli. Con la vista a **striscia**, all'avvio (dalla 0.7.6) si aprono insieme la striscia e la finestra con la mappa grande; la mappa si può chiudere o ridurre a icona e si riapre con il pulsante **Mappa**.

## Striscia orizzontale
Alta 108 pixel, in basso (o in alto) sullo schermo: su un 1366×768 occupa il 14% dello schermo.

- **Misure**: trascina il bordo interno (altezza, da 80 a 260 px) o i bordi destro e sinistro (larghezza). Doppio clic su un bordo = misure di serie. Le misure si scrivono anche in Impostazioni › Viste e moduli.
- **Posizione**: trascina la striscia da un punto libero dove vuoi. Vicino al bordo alto o basso si aggancia, altrimenti resta dove la lasci.
- Se la striscia è più stretta del contenuto, il contenuto scorre di lato; i pulsanti Mappa, –, ?, Verticale, ⇅, Impostazioni e × restano sempre visibili a destra.
- **Tasto destro** sulla striscia: Mappa, Impostazioni, Aiuto, Misure di serie e **Chiudi YA-ROT**.

![Striscia orizzontale](immagini/06-striscia-orizzontale.png)

Da sinistra a destra:
- **orologio azimutale**: mappa stilizzata centrata sul tuo QTH, i lobi delle antenne, la direzione comandata;
- azimut dell'antenna scelta, destinazione, rotore e avviso **OVERLAP**;
- azimut a mano con **Vai**, **STOP**, **−10** e **+10**, e «Punta con»;
- **zone** di puntamento con il loro azimut, più «Altre zone…»;
- **inseguimento** e l'ultimo comando arrivato da AirScout o dai programmi FT8;
- **Mappa**, **Verticale**, **Impostazioni**, **⇅** (cambia bordo), **–** (riduce a icona; con la mappa a lato si riducono e tornano insieme) e **×** (chiude).

## Striscia verticale
Larga 200 pixel, a destra (o a sinistra): il 14,6% di un 1366×768. Le stesse cose una sotto l'altra, con un orologio più grande.

![Striscia verticale](immagini/06-striscia-verticale.png)

## L'orologio azimutale
- **Un clic** sull'orologio: l'antenna scelta punta in quella direzione.
- Passando con il mouse leggi azimut e distanza.
- **Rotellina**: cambia il raggio della mappa stilizzata, dal mondo intero fino a 200 km. La distanza scritta nell'orologio si può spegnere.

## Viste e moduli
In **Impostazioni › Viste e moduli** scegli la vista all'avvio e i bordi delle strisce.

![Viste e moduli](immagini/11-impostazioni-viste-moduli.png)

I **moduli** si spengono quando non servono: satelliti, Luna/Sole/radiosorgenti, propagazione, comandi UDP e FT8, orizzonte dal terreno. Quello che è spento non compare e non scarica niente da internet.

## Icona nell'area di notifica

YA-ROT mette un'icona con l'azimut nell'area di notifica di Windows, nell'area di stato di Linux o nella barra dei menu del Mac. Il colore dice lo stato: blu normale, arancio in overlap, rosso con un avviso, grigio con il rotore scollegato. Il clic porta davanti la finestra; il menu ha STOP, Park, ±10°, memorie, zone, beacon, inseguimento, striscia, mappa, impostazioni, log e Chiudi. L'azimut si legge anche sul pulsante della barra delle applicazioni. Si spegne in Impostazioni › Viste e moduli.

## Finestra a lato insieme alla mappa

Con la vista «Finestra con la mappa» si può tenere aperta anche la striscia (verticale o orizzontale) ancorata a un lato dello schermo: Impostazioni › Viste e moduli › «Con la mappa, anche la finestra a lato». Con «La finestra a lato si sposta liberamente» la striscia mantiene la sua misura ma si trascina dove vuoi, senza agganciarsi ai bordi.
