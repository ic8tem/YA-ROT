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
