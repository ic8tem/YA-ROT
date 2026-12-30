# Strisce e moduli

YA-ROT nasce per gli schermi piccoli. Dalla 1.0 ci sono **tre viste** (Impostazioni › Viste e moduli, o la prima configurazione):
- **fascia orizzontale e finestra con la mappa**;
- **fascia verticale e finestra con la mappa**;
- **solo la finestra con la mappa** (la fascia si apre comunque con il pulsante **Striscia** o il tasto M).

La mappa e la fascia si riducono a icona ognuna per conto suo. La × della fascia chiude solo la fascia; chiudendo la mappa con la fascia aperta YA-ROT chiede se chiudere tutto o solo la mappa. L'**opacità della fascia** (40…100 %) la rende semitrasparente sopra le altre finestre.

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
- **zone** di puntamento con il loro azimut, più «Altre zone…»; la pillola con la freccetta (per esempio **Zone ▾**) apre una tendina per scegliere cosa mostrare: **Zone**, **Città**, **Beacon** o **Relè**, e la finestra dei beacon. Con **Relè** (solo se i relè sono attivi) al posto di tutte le altre pillole compaiono i pulsanti dei relè KMTronic o Modbus, con numero e nome: verdi quando sono accesi, un clic li accende o li spegne;
- **inseguimento** e l'ultimo comando arrivato da AirScout o dai programmi FT8;
- **Mappa**, **Verticale**, **Impostazioni**, **⇅** (cambia bordo), **–** (riduce a icona solo la striscia, la mappa resta aperta) e **×** (chiude).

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

## Passi di un grado e inseguimento (dalla 1.0.9)

Accanto a −10 e +10 ci sono **−1** e **+1**, per antenne a lobo stretto e parabole: premuti di seguito si sommano anche mentre il rotore gira. Il pulsante **«☾ Insegui la Luna»** accende e spegne l'inseguimento con un clic; acceso diventa blu con azimut ed elevazione, e sul quadrante compare la linea blu verso l'oggetto.

## La vista si ricorda (dalla 1.4.1)

YA-ROT riparte come l'hai chiuso:
- **vista compatta**: se hai chiuso la mappa lasciando solo la striscia («Solo la mappa» alla chiusura), al prossimo avvio si apre solo la striscia; la mappa torna con il pulsante **Mappa**;
- **vista completa**: se chiudi con la mappa aperta, riparte con la mappa (e con la fascia a lato, se era aperta);
- se hai chiuso la fascia a lato con il pulsante **Striscia**, riparte con la sola mappa finché non la riapri.
