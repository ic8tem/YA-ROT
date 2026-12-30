# Altri programmi: AirScout, FT8, log

![Impostazioni, UDP e FT8](immagini/17-impostazioni-udp-ft8.png)

| Programma | Porta | Cosa fa |
|---|---|---|
| **AirScout** | UDP 9872 | segue gli aerei per l'aircraft scatter, anche **senza rotore di elevazione** |
| **Win-Test** (anche AirScout in modo Win-Test) | UDP 9871 | SETAZIMUTH |
| **PstRotator UDP** (log, tracker, SatDump…) | UDP 12000 | `<PST><AZIMUTH>…</AZIMUTH></PST>`, ELEVATION, STOP, QRA; risponde ad AZ? ed EL? sulla porta 12001 |
| **N1MM Logger+** | UDP 12040 | messaggi del rotore (goazi, stop) |
| **WSJT-X, JTDX, MSHV** | UDP 2237 (spento di serie) | DX Call e DX Grid dal messaggio Status |
| **WSJT-X, JTDX, NBMODES-IC8TEM, MSHV** | file di stato | `wsjtx_status.txt` e `mshv_status.txt` |

## AirScout
In AirScout apri **Options › Track**:
1. come uscita UDP scegli **«AirScout»** (porta 9872) oppure **«Win-Test»** (porta 9871);
2. attiva il tracking.

AirScout manda anche l'azimut da solo, quindi YA-ROT gira l'antenna dietro all'aereo anche se non hai il modulo di elevazione.

## Programmi FT8
Quando in WSJT-X, JTDX, NBMODES-IC8TEM o MSHV fai doppio clic su una decodifica, il programma scrive nel suo file di stato il nominativo e il locatore del DX.
- YA-ROT legge il file ogni secondo, mostra la stazione in verde sulla mappa e, con **«Gira verso la stazione scelta»**, gira l'antenna. Settori vietati ed escursione restano rispettati.
- Se il locatore manca, lo cerca nel [[CALL3.TXT]].
- I file di WSJT-X, JTDX e NBMODES si trovano da soli nella cartella temporanea. Per **MSHV** aggiungi nelle impostazioni la cartella del suo `mshv_status.txt`.

**Segue FT8 / manuale.** Per passare al volo da un modo all'altro: pulsante **FT8** sulla striscia (verde ● = l'antenna segue la stazione scelta; grigio ✋ = manuale, i programmi aggiornano solo la mappa), casella nella finestra della mappa o tasto **F**.

**Solo su alcune bande.** In Impostazioni › Programmi FT8 › «Solo su queste bande» spunti le bande in cui l'antenna deve seguire i programmi (HF, 50, 70, 144, 432, 1296 MHz, 2,3 GHz e oltre). YA-ROT legge la frequenza della radio dai programmi; sulle altre bande l'antenna resta ferma e la mappa si aggiorna lo stesso. Nessuna spunta = tutte le bande.

L'ascolto UDP sulla porta 2237 è spento di serie, per non togliere i pacchetti ad altri programmi. Se lo accendi, puoi usare un indirizzo multicast come 224.0.0.1 per condividere la porta.

Con **«Accetta i comandi»** spento, YA-ROT mostra cosa arriva ma non muove l'antenna.

## Controllo esterno rotctld (Hamlib)

YA-ROT fa da server rotctld sulla porta TCP 4533 (Impostazioni › UDP e FT8): Gpredict, rotctl -m 2, SatDump, Log4OM, CQRLOG e gli altri programmi Hamlib leggono la posizione e comandano il rotore, qualunque esso sia. In Gpredict: Edit › Preferences › Interfaces › Rotators, host localhost, porta 4533. Comandi: p, P az el, S, K, M, _, \dump_state. Di serie accetta solo da questo PC; c'è l'opzione per la rete locale. Se anche il rotore è un rotctld sulla 4533 di questo PC, YA-ROT usa la 4534.

## PreviSat
PreviSat manda la posizione del satellite in UDP nel formato di PstRotator, insieme al nome del satellite e all'AOS: YA-ROT lo insegue sulla porta UDP di PstRotator (12000) e non si muove quando il satellite è sotto l'orizzonte.

## Più rotori da N1MM, Win-Test e AirScout
- **N1MM Logger+**: il campo `<rotor>nome</rotor>` sceglie il rotore con quel nome (il principale o uno dei rotori in più); con un nome sconosciuto vale il rotore scelto in «Comanda».
- **Win-Test e AirScout**: il numero del rotore `00` è quello scelto in «Comanda», `01`, `02`, `03` i rotori in più.

## Server per gli altri PC
Un rotctld per ogni rotore (4533, 4534, 4535, 4536), UDP compatibile PstRotator e pagina web: vedi [[Server e Raspberry|Server-e-Raspberry]].

## Copia da PstRotator
**Impostazioni › Stazione › Copia da PstRotator…** cerca `PstRotatorAz.ini` (cartella del programma, VirtualStore, AppData; su Linux anche Wine) e mostra cosa ha trovato: locatore, i 12 pulsanti preset (diventano memorie ★), la scheda relè KMTronic con indirizzo e nomi. Si copia solo quello che spunti.

## La mano vince per 60 s

Dopo un comando dato a mano (clic sulla mappa, frecce, pulsanti, memorie, città) i comandi dei programmi (WSJT-X, JTDX, MSHV, NBMODES, N1MM, Win-Test, AirScout…) vengono ignorati per 60 s; il registro scrive quanti secondi mancano. Lo STOP da un programma passa sempre. Inseguimenti, percorsi a tappe, parcheggio automatico e rotctld non contano come comandi a mano. Durante il minuto il pulsante FT8 della striscia mostra i secondi che mancano. Finito il minuto, se nel frattempo un programma aveva chiesto una stazione, YA-ROT non gira da solo ma la propone: «Vai su …?» nel riquadro «Da altri programmi» e «FT8 ↻» sulla striscia (tasto destro: no). Un nuovo comando a mano scarta la proposta.

## Senza clic (dalla 1.1)

L'attesa dopo un comando a mano si sceglie in Impostazioni › Programmi FT8 (di serie 60 s; 0 = i programmi comandano sempre). Con **«Finita l'attesa, gira da solo sull'ultima stazione scelta nei programmi»** (di serie acceso) YA-ROT va da solo sull'ultima stazione chiesta da NBMODES, JTDX, WSJT-X o MSHV, senza clic; spegnendola torna il pulsante «Vai su…?».

## Log4OM2, DXLab e gli altri log (dalla 1.4)

YA-ROT ascolta i pacchetti **PstRotator** sulla porta UDP **12000** e quelli di **N1MM** sulla **12040** (Impostazioni › UDP e FT8). Due cose devono essere uguali nei due programmi: l'**indirizzo** (`127.0.0.1` se il log è sullo stesso PC, altrimenti l'indirizzo del PC con YA-ROT) e la **porta**.

**Log4OM2** vuole **due** pagine; se ne manca una non succede niente:
1. *Software integration › Connections › UDP*: in «UDP OUTBOUND» aggiungi una connessione, porta `12000`, indirizzo `127.0.0.1` e **Service type: `PSTRotator`**. È il campo che si dimentica: di serie è un'altra cosa (per esempio `N1MM_CONTACT`, che manda solo i QSO registrati, mai la direzione). Spunta la connessione e premi «Save and apply».
2. *Software integration › Antenna rotator*: scegli **PSTRotator** e spunta **Send Azimuth**; salva.

**DXLab Commander**: Setup › Rotator, interfaccia PstRotator, indirizzo e porta come sopra.

**N1MM Logger+**: Config › Configure Ports… › Antenna/Rotator, rotore abilitato, porta `12040`.

Se il rotore non si muove:
1. nella barra di stato di YA-ROT, la porta UDP del log deve comparire senza errori;
2. indirizzo: `127.0.0.1` vale solo se i due programmi sono sullo stesso PC;
3. porta uguale nei due programmi;
4. nel log è scelto il formato giusto (in Log4OM2 il Service type `PSTRotator`);
5. il firewall di Windows lascia passare YA-ROT (Sicurezza di Windows › Firewall › App consentite, reti private e pubbliche);
6. al controllore del rotore deve parlare **solo** YA-ROT: il log parla a YA-ROT, mai direttamente al rotore.

## Riga di comando, script e Thetis (dalla 1.4)

Con YA-ROT già aperto, da un'altra finestra, da uno script o da una macro:

| Comando | Cosa fa |
|---|---|
| `YA-ROT --vai 270` | punta a 270° (se YA-ROT non è aperto lo apre e punta appena il rotore è collegato) |
| `YA-ROT --stop` | STOP |
| `YA-ROT --park` | va al parcheggio |
| `YA-ROT --chiudi` | ferma il rotore, salva e chiude YA-ROT senza domande |

Per un'altra istanza si aggiunge `--istanza N`. Valgono anche i nomi inglesi `--goto`, `--close`.

**Thetis** (e gli altri programmi che avviano e chiudono programmi esterni): YA-ROT è un solo programma, senza processi figli, quindi Thetis lo avvia e lo chiude senza problemi. Se vuoi che alla chiusura il rotore si fermi e le impostazioni si salvino in ordine, fai eseguire `YA-ROT --chiudi`.

## WRC Wi-Fi Rotor Controller (dalla 1.4)

Il **WRC Wi-Fi Rotor Controller** parla GS-232 via rete TCP sulla porta 23. In Impostazioni › Rotore il pulsante **WRC Wi-Fi Rotor Controller**, accanto al protocollo, imposta GS-232A, rete TCP e porta 23: resta da scrivere l'indirizzo IP del WRC. Come per tutti i controllori, deve essere solo YA-ROT a collegarsi al WRC; i log parlano a YA-ROT via UDP. Idee riprese dal programma di Jonny SM5TOG ([wrc-rotor-control](https://github.com/sm5tog/wrc-rotor-control)), senza copiarne il codice.

