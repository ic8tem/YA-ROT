# Beacon

YA-ROT mostra i beacon dell'elenco **IARU Regione 1**, da 50 MHz a 47 GHz, soprattutto quelli **dai 1296 MHz in su**. Un clic e l'antenna punta.

![Beacon](immagini/21-beacon.png)

## La finestra dei beacon
Si apre con **Beacon…** nella finestra con la mappa, con **…** nelle strisce o con il tasto **B**.
- **Mappa a sinistra**: i beacon colorati per banda. **Pallino pieno** = raggiungibile; **pallino vuoto** = dietro l'orizzonte del terreno (Copernicus DEM) o oltre la portata tipica della banda. L'orizzonte chiuso è in arancione sul bordo, il lobo dell'antenna in azzurro. La rotellina cambia il raggio; un clic su un beacon punta l'antenna.
- **Bande**: un pulsante per banda. Di serie sono accese 1296 MHz, 2,3, 3,4, 5,7, 10, 24 e 47 GHz.
- **Filtri**: «solo raggiungibili», «entro N km», ricerca per nominativo o locatore.
- **Elenco**: in ordine di distanza, con frequenza, locatore, km, azimut al decimo, elevazione dell'orizzonte in quella direzione e **Punta**. Sotto, la scheda del beacon scelto.

Con i locatori a 8 o 10 caratteri l'azimut è abbastanza preciso per una parabola.

## L'elenco
- **Aggiorna elenco** scarica l'elenco da iaru-r1-c5-beacons.org e lo salva in `Dati/beacon.txt`: poi funziona anche senza rete. Se il sito cambia indirizzo, lo scrivi in Impostazioni › Memorie e altro.
- **Importa file…** aggiunge beacon da un CSV, da un testo o da una pagina HTML salvata.
- I **beacon personali** stanno in `Dati/beacon-personali.csv`, una riga per beacon: `nominativo;MHz;locatore;note`.

Portata tipica usata per il pallino pieno: 50 MHz 900 km, 144 MHz 800 km, 432 MHz 650 km, 1296 MHz 500 km, 2,3 GHz 400 km, 3,4 GHz 350 km, 5,7 e 10 GHz 300 km, 24 GHz 150 km, 47 GHz 80 km.

## Nelle strisce
Sopra le zone ci sono i pulsanti **Zone** e **Beacon**. Con **Beacon** al posto delle zone compaiono i beacon raggiungibili delle bande scelte, con banda e azimut: un clic punta.
