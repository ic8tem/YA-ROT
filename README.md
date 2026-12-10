# YA-ROT

Controllo del rotore d'antenna con mappa azimutale, per Windows (anche 7), Linux, Raspberry e Mac.
Di Costantino Cerrotta IC8TEM, licenza GPL-3.0-or-later.

## Cosa fa

- **Mappa azimutale equidistante** centrata sul tuo locatore, in due configurazioni generali: **continentale** (raggio a scelta, zoom con la rotellina, griglia dei quadrati) e **mondiale**. Mostra terre, coste e confini (Natural Earth), cerchi di distanza, la linea grigia, Sole e Luna, il lobo dell'antenna con l'apertura che scegli tu e la direzione comandata. Un clic su un punto ne dà locatore, distanza e azimut; con il doppio clic l'antenna gira.
- **Rotori**: Prosistel (D e Combi-Track), Yaesu GS-232A/B (anche k3ng, ERC e simili), SPID Rot1Prog/Rot2Prog, EasyComm I/II, Hy-Gain DCU-1 / Rotor-EZ, e qualsiasi rotore di Hamlib attraverso **rotctld**. I protocolli sono riscritti dai driver di Hamlib.
- **Escursione e overlap**: l'escursione predefinita è quella del driver (0–360°, 0–450°, −180…540°); con rotctld la legge dal rotore configurato. Si può anche scrivere a mano (450, 500, 540°…). Con l'overlap il programma sceglie il giro più corto e, quando il rotore è oltre i 360°, mostra l'avviso **OVERLAP**.
- **Settori vietati**: l'antenna non ci punta e non ci passa. Un comando che li richiede viene rifiutato con un avviso.
- **Orizzonte dal terreno** (facoltativo, solo informativo). Usa le quote del Copernicus DEM GLO-90 tramite Open-Meteo. Ti avvisa quando punti dove l'orizzonte è chiuso, ma non ti blocca.
- **Inseguimento** di Luna (effemeridi di YAEC), Sole, satelliti e radiosorgenti (tabella di YAEC).
  - I satelliti usano SGP4 (SGP.NET), con gli elementi kepleriani di CelesTrak aggiornati da soli e le frequenze di SatNOGS corrette per Doppler.
  - Senza rotore di elevazione l'inseguimento si fa in solo azimut.
- **Comandi da altri programmi**:
  - PstRotator UDP (porta 12000)
  - N1MM Logger+ (12040)
  - Win-Test (9871)
  - AirScout (9872): l'inseguimento degli aerei funziona anche senza elevazione
  - WSJT-X/JTDX/MSHV in UDP (2237)
  - i file di stato `wsjtx_status.txt` (WSJT-X, JTDX, NBMODES-IC8TEM) e `mshv_status.txt` (MSHV): quando scegli una stazione nel programma FT8, l'antenna gira verso di lei, se i limiti lo permettono.
- **CALL3.TXT**: ricerca nominativo → locatore e aggiornamento dalle stesse fonti di LIVETROPOVHF. Le voci a mano restano in cima.

## Compilare

Serve il [.NET 8 SDK](https://dotnet.microsoft.com/download).

- Windows 10/11: `compila.bat` (oppure `avvia.bat`, che compila al primo avvio)
- Windows 7/8: `compila_win7.bat`
- Linux, Raspberry, Mac: `./compila.sh`

Tutti i dati (impostazioni, mappe, CALL3.TXT, TLE, orizzonte, registro) stanno nella cartella `Dati` accanto al programma, mai in AppData.

## Parametri da riga di comando

`--help`, `--version`, `--view-cfg` (dove stanno impostazioni e log), `--force-setup` (riapre la prima configurazione), `--istanza N`.

## Riconoscimenti

- Protocolli dei rotori: [Hamlib](https://github.com/Hamlib/Hamlib) (driver Prosistel di IZ7CRX, gs232a, spid, easycomm, rotorez).
- Satelliti: [SGP.NET](https://github.com/parzivail/SGP.NET) (MIT), [CelesTrak](https://celestrak.org), [SatNOGS DB](https://db.satnogs.org).
- Mappe: [Natural Earth](https://www.naturalearthdata.com) (pubblico dominio).
- Quote: Copernicus DEM GLO-90 (© DLR e Airbus, fornito nell'ambito di Copernicus) tramite [Open-Meteo](https://open-meteo.com).
- Messaggi Win-Test/AirScout: [AirScout](https://github.com/dl2alf/AirScout) di DL2ALF.
- Luna, Sole e radiosorgenti: YAEC di IC8TEM.

## Ringraziamenti

- IU6PPX Cristian e IC8FAX Giacobbe per l'idea e la richiesta del programma.
- IK7FPV Pino e IK7IMK Nicola per i primi test.
- IU5HIU Simona per le prove su Linux.
