# Limiti, overlap e orizzonte

![Impostazioni, limiti e orizzonte](immagini/13-impostazioni-limiti-orizzonte.png)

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

Dove l'orizzonte supera la soglia scelta, la mappa lo segna in **arancione** sul bordo. Il programma ti avvisa quando punti lì, ma **non ti impedisce di girare**: decidi tu.
