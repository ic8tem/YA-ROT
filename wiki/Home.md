<p align="center"><img src="immagini/ya-rot.png" width="120"></p>

🌐 [[English|Home-en]] · [[Deutsch|Home-de]] · [[Français|Home-fr]] · [[Español|Home-es]]

<h1 align="center">YA-ROT</h1>
<p align="center"><b>Il rotore d'antenna, sempre sotto gli occhi.</b><br>
Una striscia sottile sul bordo dello schermo, una mappa azimutale quando serve.<br>
Windows (anche 7) · Linux · Raspberry · Mac — gratuito, GPL-3.0 — di Costantino IC8TEM</p>

<p align="center"><a href="https://github.com/ic8tem/YA-ROT/releases"><b>⬇ Scarica l'ultima versione</b></a></p>

![Striscia orizzontale](immagini/06-striscia-orizzontale.png)

| | |
|---|---|
| 🧭 **Striscia compatta** | Meno del 15% di uno schermo 1366×768, sempre in primo piano: WSJT-X e il log restano liberi. → [[Strisce e moduli|Strisce]] |
| 🖱️ **Clicca e gira** | Sull'orologio azimutale o sulla mappa: un clic e l'antenna punta lì. |
| 🌍 **Zone pronte** | Le aree più popolose del tuo continente e le grandi direzioni DX, dal cty.dat. → [[Zone]] |
| 📡 **Più antenne, un rotore** | Yagi e dipolo sullo stesso palo, ognuno con il suo offset e il suo lobo. → [[Antenne]] |
| 🌙 **Luna, Sole, satelliti** | Inseguimento anche senza rotore di elevazione, frequenze SatNOGS con Doppler. → [[Inseguimento]] |
| ✈️ **AirScout e FT8** | Gli aerei di AirScout e le stazioni scelte in WSJT-X, JTDX, MSHV, NBMODES. → [[Altri programmi|Altri-programmi]] |
| ⚠️ **Overlap e limiti** | Sa quanto gira il tuo rotore, ti avvisa in overlap, rispetta i settori vietati. → [[Limiti e overlap|Limiti-e-overlap]] |
| 🌐 **Propagazione** | MUF di KC2G e ovale aurorale NOAA sulla mappa. → [[Propagazione]] |
| 📡 **Beacon 50 MHz … 47 GHz** | Elenco IARU R1, soprattutto dai 1296 MHz in su: raggiungibili o dietro l'orizzonte, un clic punta. → [[Beacon]] |
| ★ **Memorie e tasti** | Memorie di puntamento, parcheggio automatico, taratura guidata, scorciatoie, temi notturni. → [[Memorie, parcheggio, tasti|Memorie]] |
| 🔌 **Scheda relè** | KMTronic 8/16 relè (rete o USB) e Modbus: antenne, settori, bande, blocco TX mentre gira. → [[Scheda relè|Rele]] |
| ❓ **Aiuto e PDF** | Il manuale è dentro il programma (F1) e si esporta in PDF. → [[Aiuto e manuale PDF|Aiuto]] |
| 🔁 **Più rotori** | Fino a 4, su porte diverse (seriale, rete TCP, Hamlib), insieme o uno alla volta, con scostamenti. → [[Rotori]] |
| 🖥️ **Server e Raspberry** | `YA-ROT --server` vicino alla torre: rotctld per ogni rotore, UDP, pagina web con password per il telefono. → [[Server e Raspberry|Server-e-Raspberry]] |
| ☄️ **Meteor scatter** | Punta sul punto caldo (HOT geometrico W8WN con quota dal radar di Collm, o tabella AMS). → [[Meteor scatter|Meteor-scatter]] |
| 📄 **Guide in PDF** | [Raspberry Pi come server dei rotori](https://github.com/ic8tem/YA-ROT/raw/main/docs/YA-ROT-Raspberry-server.pdf) · [Interfacce Arduino ed ESP32](https://github.com/ic8tem/YA-ROT/raw/main/docs/YA-ROT-Arduino-ESP32.pdf) |
| 🗣️ **37 lingue** | L'interfaccia parla la tua lingua: si sceglie in Impostazioni › Stazione. |

![Mappa continentale](immagini/01-mappa-continentale.png)

## Pagine
- [[Installazione]] · [[Primo avvio|Primo-avvio]] · [[Strisce e moduli|Strisce]]
- [[La mappa|Mappa]] · [[Zone]] · [[Antenne]] · [[Rotori]] · [[Limiti, overlap e orizzonte|Limiti-e-overlap]]
- [[Inseguimento]] · [[Propagazione]] · [[Altri programmi|Altri-programmi]] · [[Scheda relè|Rele]] · [[Aiuto e manuale PDF|Aiuto]] · [[CALL3.TXT]] · [[Dati e file|Dati-e-file]]
- [[Server e Raspberry|Server-e-Raspberry]] · [[Meteor scatter|Meteor-scatter]]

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
- **0.7.4** (in preparazione) · su Linux i pulsanti in alto della finestra con la mappa non rispondevano: la mappa e l'orologio azimutale si prendevano i clic di tutta la finestra, ora solo quelli dentro i loro confini; la barra di stato non resta più ferma su «Scarico le frequenze da SatNOGS…» ma dice quanti satelliti ha caricato; se le impostazioni non si possono salvare (per esempio programma in /opt senza permessi di scrittura) compare un avviso con il percorso e il motivo; a ogni modifica la CI su Linux clicca davvero con il mouse (xdotool) i pulsanti della finestra con la mappa e controlla nel registro che i clic arrivino.

Grazie Simona per l'aiuto.

<sub>Le immagini sono schermate vere di YA-ROT, compilato e avviato su Linux da GitHub a ogni modifica.</sub>
