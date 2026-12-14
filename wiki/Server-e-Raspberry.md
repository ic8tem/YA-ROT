# Server, Raspberry e controllo da altri PC

📄 Guide in PDF: [Raspberry Pi come server dei rotori](https://github.com/ic8tem/YA-ROT/raw/main/docs/YA-ROT-Raspberry-server.pdf) · [Interfacce Arduino ed ESP32 per i rotori](https://github.com/ic8tem/YA-ROT/raw/main/docs/YA-ROT-Arduino-ESP32.pdf) (con i progetti che le hanno ispirate).

Dalla 0.7.6 YA-ROT può comandare i rotori da un PC (o da un **Raspberry Pi**) acceso vicino alla torre e offrirli agli altri PC della stazione, al telefono e, con una password, anche da internet.

## Lo schema
```
 rotori ── seriale/USB/TCP ── Raspberry o PC «server» (YA-ROT --server)
                                   │  rotctld 4533 (R1), 4534, 4535, 4536 (rotori in più)
                                   │  UDP 12000 compatibile PstRotator, N1MM 12040, Win-Test/AirScout
                                   │  pagina web 8073 (con password)
           ┌───────────────────────┼───────────────────────┐
     PC della stazione       PC del contest           telefono / tablet
   YA-ROT «rotctld (Hamlib    N1MM, Log4OM,           browser: http://ip:8073/
   in rete)» → ip:4533         Gpredict, rotctl
```

## Due modi
1. **YA-ROT senza finestre** (consigliato): sul Raspberry si installa YA-ROT (pacchetto .deb arm64/armhf o archivio Raspberry Pi), lo si configura una volta con le finestre (anche via VNC) oppure si copia il file delle impostazioni esportato da un PC (**Impostazioni › Stazione › Esporta impostazioni…**), poi si avvia `YA-ROT --server`. Rotori in più, scostamenti, sicurezza, Prosistel letto dal documento ufficiale: tutto come nella versione con le finestre.
2. **Solo rotctld di Hamlib**: sul Raspberry gira `rotctld -m <modello> -r /dev/ttyUSB0 -t 4533`; nei PC YA-ROT usa il protocollo «rotctld (Hamlib in rete)» verso l'indirizzo del Raspberry. Più semplice, ma senza le funzioni di YA-ROT sul lato server (rotori in più, sicurezza, pagina web).

## Avvio automatico sul Raspberry (systemd)
Il file `installer/raspberry/ya-rot.service` è pronto:
```
sudo cp ya-rot.service /etc/systemd/system/
sudo systemctl daemon-reload
sudo systemctl enable --now ya-rot
journalctl -u ya-rot -f        # registro
```
Cambia `User=pi` con il tuo utente (deve essere nel gruppo `dialout` per le porte seriali). `systemctl stop ya-rot` ferma il server in ordine.

Parametri utili: `--web` accende la pagina web anche se è spenta nelle impostazioni, `--solo-locale` ascolta solo su questo PC, `--debug` mostra ogni byte scambiato con i controllori.

## Dai PC della stazione
- **YA-ROT**: protocollo «rotctld (Hamlib in rete)», indirizzo del Raspberry, porta 4533 per il rotore principale (o i rotori scelti in «Comanda»), 4534… per i rotori in più. Più PC possono collegarsi insieme.
- **N1MM, Log4OM, Gpredict, SatDump, CQRLOG**: rotore Hamlib «NET rotctl» (modello 2) verso le stesse porte, oppure UDP come con PstRotator.

## Pagina web
<img src="immagini/35-pagina-web.png" width="300" alt="Pagina web dal telefono">

**Impostazioni › UDP e FT8 › Pagina web**: dal telefono `http://indirizzo:8073/`. Con le finestre la pagina mostra la mappa azimutale (tocca per puntare: l'angolo dal centro è l'azimut); in modalità server una rosa dei venti. Vai, STOP, Park, scelta del rotore, posizione di tutti i rotori ogni secondo.

## Da internet
- Meglio una **VPN** (WireGuard, Tailscale): niente porte aperte sul router.
- Se apri la porta della pagina web sul router, metti **sempre una password** (il browser la chiede una volta). La pagina viaggia in chiaro (HTTP): non usare una password che usi altrove.
- rotctld e UDP non hanno password: lasciali alla rete di casa o alla VPN.
