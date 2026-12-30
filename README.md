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

## Schermate

| | |
|---|---|
| ![Più rotori insieme, ognuno con la sua lancetta](https://raw.githubusercontent.com/wiki/ic8tem/YA-ROT/immagini/30-piu-rotori.png) | ![Meteor scatter: punto caldo e percorso lungo](https://raw.githubusercontent.com/wiki/ic8tem/YA-ROT/immagini/31-meteor-scatter.png) |
| Più rotori: lancette colorate, «Comanda», scostamento 180° | Meteor scatter: punto caldo (MS HOT) e percorso lungo (LP) |
| ![Tema notte rosso su nero](https://raw.githubusercontent.com/wiki/ic8tem/YA-ROT/immagini/32-tema-notte.png) | ![Rosa grande a schermo intero](https://raw.githubusercontent.com/wiki/ic8tem/YA-ROT/immagini/33-rosa-grande.png) |
| Tema notte al volo (🌙) | Rosa grande a schermo intero (◎) |
| ![Parametri del controllore Prosistel](https://raw.githubusercontent.com/wiki/ic8tem/YA-ROT/immagini/34-parametri-prosistel.png) | ![Pagina web dal telefono](https://raw.githubusercontent.com/wiki/ic8tem/YA-ROT/immagini/35-pagina-web.png) |
| Parametri del controllore Prosistel | Pagina web dal telefono |

Le immagini sono schermate vere, fatte su Linux a ogni modifica.

## Novità della 1.0

- **Più rotori** (fino a 4) su porte diverse, mossi insieme o uno alla volta con «Comanda», ognuno con il suo scostamento e la sua lancetta colorata.
- **Server per la rete e per il Raspberry**: `YA-ROT --server` senza finestre, un rotctld per rotore, UDP compatibile PstRotator, **pagina web** con mappa e password per il telefono.
- **Rete TCP per tutti i protocolli** e **libreria Hamlib** (Hamlib 4 di serie, Hamlib 5 facoltativa).
- **Prosistel secondo il documento ufficiale**: STOP 977/999, lettura e scrittura dei parametri del controllore.
- **Meteor scatter**: puntamento sul punto caldo (HOT geometrico W8WN con quota dal radar di Collm, o tabella AMS).
- **Sicurezza** (STOP se il rotore non si muove o gira troppo a lungo), percorso lungo dalla mappa, percorsi a tappe, cronologia, rosa grande, tema notte, tre viste, avvio con il sistema operativo, importazione da PstRotator.
- Tutte le voci nuove tradotte nelle **37 lingue**. Note complete nella [pagina della release](https://github.com/ic8tem/YA-ROT/releases/latest).

## Guide in PDF

- [Raspberry Pi come server dei rotori](docs/YA-ROT-Raspberry-server.pdf): YA-ROT senza finestre o rotctld di Hamlib, servizio systemd, protocolli del server, più rotori, telefono, accesso da remoto con VPN, diagnostica.
- [Interfacce Arduino ed ESP32 per i rotori](docs/YA-ROT-Arduino-ESP32.pdf): ponte Prosistel in rete, interfaccia GS-232 per rotori senza seriale, rotctld su ESP32 — come è fatto un controllore, protocolli, lettura del potenziometro, comando dei motori, collaudo e impostazioni di YA-ROT.

Le due guide citano i progetti che le hanno ispirate (IW7DMH, SpMakris, janakj, DL2SBA, EA1NK, timbornemann, PianetaRadio, Stephaneshm, Libre Space Foundation, microHAM, PRO.SIS.TEL., Hamlib): nessun codice è stato copiato.

## Ringraziamenti

- IU6PPX Cristian e IC8FAX Giacobbe per l'idea e la richiesta del programma.
- IK7FPV Giuseppe (Pino) e IK7IMK Nicola per i primi test e per l'aiuto.
- IU5HIU Simona per le prove su Linux e per l'aiuto: grazie a lei YA-ROT ha l'elenco delle porte seriali che si aggiorna da solo, host e porta di rotctld nella prima configurazione, i parametri da riga di comando (--help, --version, --view-cfg, --force-setup), l'avviso quando le impostazioni non si possono salvare e la prova automatica con clic veri del mouse.
- IW5DHN Matteo per la rampa del rotore (partenza e arrivo dolci, a tratti) e per i passi di un grado.
- IZ7NLJ Fabio per le prove con la scheda relè KMTronic e con il Prosistel, e per la richiesta di rendere più visibile l'inseguimento della Luna.
- IK0XBX Francesco per le richieste realizzate nella 1.2.

## Le prove su Linux di IU5HIU Simona

Le prove di Simona su Arch Linux con KDE hanno portato queste modifiche:

- **0.7.1** · l'elenco delle porte seriali si aggiorna da solo e trova anche /dev/ttyUSB e /dev/ttyACM; se manca il permesso compare il suggerimento di aggiungere l'utente al gruppo `dialout`.
- **0.7.1** · nella prima configurazione, con il protocollo rotctld, si scelgono host e porta TCP.
- **0.7.2** · nella prima configurazione è tornata la scelta della vista; le finestre di dialogo vengono portate in primo piano; nelle impostazioni c'è «Rifai la prima configurazione…» e il percorso del file delle impostazioni.
- **0.7.3** · parametri da riga di comando: `--help`, `--version`, `--view-cfg` (dove sono impostazioni, registri e dati, con le porte seriali trovate) e `--force-setup` (riapre la prima configurazione).
- **0.7.4** · su Linux i pulsanti in alto della finestra con la mappa non rispondevano: la mappa e l'orologio azimutale si prendevano i clic di tutta la finestra, ora solo quelli dentro i loro confini; la barra di stato non resta più ferma su «Scarico le frequenze da SatNOGS…» ma dice quanti satelliti ha caricato; se le impostazioni non si possono salvare (per esempio programma in /opt senza permessi di scrittura) compare un avviso con il percorso e il motivo; a ogni modifica la CI su Linux clicca davvero con il mouse (xdotool) i pulsanti della finestra con la mappa e controlla nel registro che i clic arrivino.

Grazie Simona per l'aiuto.
