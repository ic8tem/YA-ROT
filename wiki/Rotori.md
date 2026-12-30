# Rotori

![Impostazioni, rotore](immagini/14-impostazioni-rotore.png)

| Protocollo | Rotori e interfacce | Escursione predefinita |
|---|---|---|
| Prosistel | controllori D (solo azimut, ID A) e Combi-Track (az+el, ID A e B, decimi di grado) | 0–360° |
| GS-232A / GS-232B | Yaesu GS-232, k3ng, ERC, molte interfacce Arduino | 0–450° |
| SPID Rot2Prog / Rot1Prog | Alfa SPID | −180…540° |
| EasyComm I / II | interfacce SatNOGS e Arduino | 0–360° |
| DCU-1 / Rotor-EZ | Hy-Gain DCU-1, Rotor-EZ, RotorCard | 0–360° |
| rotctld | qualsiasi rotore supportato da Hamlib, anche su un altro PC | letta dal rotore |

I protocolli sono riscritti in C# dai driver di [Hamlib](https://github.com/Hamlib/Hamlib).

**Risoluzione dei comandi**:
- al grado: GS-232, DCU-1, Prosistel D;
- al decimo di grado: Prosistel Combi-Track, EasyComm e rotctld;
- SPID Rot2Prog: quella del controllore (per esempio 0,5° o 0,1°).

Per i dischi scegli un protocollo al decimo e abbassa lo «scarto per inseguire» (fino a 0,1°). L'escursione predefinita è quella dichiarata dal driver; con rotctld la legge dal rotore configurato.

## Prosistel
- **Comandi**: STX, ID, comando, CR. A 9600 baud, 8N1.
- **ID**: A per l'azimut; per l'elevazione B (Combi-Track) oppure E (unità D separata).
- **Moltiplicatore**: 1 per i modelli D, 10 per il Combi-Track.
- **STOP**: si manda un angolo speciale. Hamlib usa 997; i commenti del driver citano anche 977 (arresto dolce) e 999 (rapido). Controlla sul manuale del tuo controllore.

## Se la porta non si apre
Il programma ti dice il motivo:
- **«già usata da un altro programma»**: chiudi PstRotator, il software di log o Omni-Rig;
- **«non esiste»**: il numero della COM è sbagliato oppure il cavo è scollegato.


## Lettura e correzione
- **Lettura posizione**: ogni quanti millisecondi si interroga il controllore (predefinito 1000).
- **Nord del rotore › Correzione azimut del rotore** (riquadro in cima a Impostazioni › Rotore): si somma all'azimut letto. Serve se il nord del rotore non coincide con il nord vero. Esempio: il rotore legge 138° ma il beam guarda a 162° → correzione +24. Il pulsante **Taratura guidata…** la calcola puntando un riferimento noto (Sole, Luna, un locatore). Non usare per questo l'offset dell'antenna in «Antenne»: quello serve per due antenne puntate in direzioni diverse sullo stesso palo. Se hai una sola antenna con un offset e la correzione del rotore a 0, il riquadro propone **Sposta qui**, che porta il valore nella correzione e azzera l'offset dell'antenna.
- **Scarto per inseguire**: in inseguimento il rotore si muove solo quando lo scarto supera questo valore. Così non si consuma il motore.

## Overlap: dove sta e quanto vale

L'overlap è la parte di giro oltre i 360°: il rotore può arrivare a una stessa direzione in due modi. **Sta sempre dalla parte del fine corsa**: con il fine corsa a Nord l'overlap è a Nord, con il fine corsa a Sud («nord passante») è a Sud. YA-ROT lo usa per scegliere il giro più corto e mostra il riquadro **OVERLAP** quando il rotore è nella zona doppia.

| Rotore | Escursione | Overlap | Fonte |
|---|---|---|---|
| Yaesu G-450A/C, G-650, G-800, G-1000DXC, G-2800DXC, azimut del G-5500 | 450° | 90°, dalla parte del fine corsa (Nord o Sud, si sceglie in installazione), con LED OVERLAP | manuali Yaesu G-450ADC/CDC e G-1000DXC/G-2800DXC; manuale ARCO |
| Hy-Gain CD-44, HAM-IV, T2X, AR-40 | 360° (alcuni controllori fino a 400°) | nessuno o pochi gradi; di serie fine corsa a Sud, scala centrata a Nord | manuale HAM-IV; manuale ARCO |
| Create RC5, M2 OR2800 | 370…400° | 10…40° | manuale ARCO |
| SPID RAK/RAU/BIG-RAS | 360° (BIG con sensore reed 720°) | nessuno, salvo i limiti software del controllore | manuale ARCO |
| Prosistel | fino a 500° (potenziometro multigiro), 360° con sensore Hall | quello impostato nel controllore (LOWLIM…HILIM), dalla parte del fine corsa: nord-stop → a Nord, sud-stop → a Sud | documento CBOX, manuale ARCO |

**Yaesu (GS-232A/B).** In Impostazioni › Rotore scegli «Yaesu: overlap»: 90° (450° in tutto) per i modelli dei manuali; «Nessuno · 360°» se il tuo rotore o il controllore è limitato a un giro.

**Prosistel.** I controllori leggono e accettano sempre 0…359° e scelgono da soli il giro nella zona di overlap. Al collegamento YA-ROT legge dal controllore l'escursione (LOWLIM…HILIM) e il modo nord-stop/sud-stop e si regola da solo: con il **sud-stop** il giro va da Sud a Sud passando per il Nord (180…540°) e l'overlap continua oltre il Sud (540…540 + overlap); con il **nord-stop** il giro va da 0 a 360° e l'overlap è oltre il Nord. Se nelle impostazioni c'è il lato sbagliato, YA-ROT lo corregge e lo scrive nel registro.

## Più rotori insieme
Dalla 1.0, in **Impostazioni › Rotore › Altri rotori, mossi insieme al principale**, si aggiungono fino a **3 rotori in più**, ognuno sulla sua porta (seriale o rotctld) con protocollo, velocità, overlap Prosistel e correzione d'azimut propri.

- Ogni comando (clic sulla mappa, percorso lungo, zone, memorie, pulsanti rapidi, inseguimento, comandi UDP e rotctld, STOP, Collega/Scollega) va **a tutti insieme**, verso la stessa direzione; ognuno rispetta la sua escursione e i settori vietati.
- Sulla mappa ogni rotore in più ha la sua **lancetta colorata** con il nome (arancio, viola, azzurro); nella riga del rotore e nella striscia c'è l'azimut di ognuno («432 123°»).
- Se un rotore in più non può arrivare alla direzione voluta, il motivo va nel registro con il suo nome tra parentesi quadre.

## Collegamento via rete TCP
Dalla 1.0 ogni protocollo (Prosistel, GS-232A/B, SPID, EasyComm, DCU-1) funziona anche **via rete**: in **Collegamento** scegli «Rete TCP» e scrivi indirizzo e porta. Serve per:
- **ARCO** di microHAM in LAN (protocolli GS-232A, DCU-1/Rotor-EZ o SPID, porta scelta nel menu dell'ARCO);
- interfacce **ESP32/NodeMCU** che parlano GS-232 su TCP (per esempio quelle di DL2SBA o il G-1000DXC su ESP32);
- **ser2net** su un Raspberry e i convertitori seriale-Ethernet;
- il **kit Ethernet Prosistel** (USR-TCP232-T2): di serie indirizzo 192.168.0.7, porta **20108**, modo «TCP server».

## Libreria Hamlib (tutti i modelli)
Con il protocollo «Hamlib (libreria, tutti i modelli)» YA-ROT usa direttamente la libreria di Hamlib, senza rotctld: scegli il **modello** dall'elenco letto dalla libreria (lo stesso numero di `rotctl -m`), la porta o l'indirizzo e, se servono, i parametri in più (`nome=valore`, come `rotctl --set-conf`).
- **Windows**: `libhamlib-4.dll` nella cartella del programma o nella cartella di Hamlib (C:\Program Files\hamlib-…\bin). La DLL deve avere **la stessa architettura** di YA-ROT: a 32 bit con la versione x86, a 64 bit con la x64.
- **Linux**: pacchetto `libhamlib4` (o `libhamlib-utils`). **Mac**: Homebrew (`brew install hamlib`).
- Di serie **Hamlib 4**, la versione stabile; **Hamlib 5** (in sviluppo, `libhamlib-5.dll`) si usa solo se la scegli.

## Prosistel: quello che dice il documento ufficiale
Dal documento Prosistel «USB-RS232 philosophy» (controllore CBOX, firmware 3.22):
- **STOP**: `G977` arresto dolce (con la rampa PWM), `G999` arresto immediato. Il `997` usato da Hamlib non è un comando del controllore: il controllore risponde «errore» e non si ferma. YA-ROT manda 977 e, se il rotore resta in rotazione, subito 999.
- `S` spegne solo l'invio continuo della posizione (CPM): **non ferma il motore**.
- Al collegamento YA-ROT legge **firmware** (`V`) e **parametri** (`L`): dall'escursione assoluta (0…500) ricava l'**overlap** se non l'hai scritto, controlla nord-stop/sud-stop e adatta i tempi d'attesa al **ritardo d'inversione** (di serie 3 s, durante il quale il controllore non risponde).
- Per l'elevazione l'identificativo ufficiale è **E**; il Combi-Track (come in Hamlib) usa **B**.

### Parametri del controllore
![Parametri del controllore Prosistel](immagini/34-parametri-prosistel.png)

**Impostazioni › Rotore › Parametri del controllore…** (o tasto destro sulla fascia › Parametri Prosistel) legge e scrive nella memoria del controllore, come il programma «RotorVxxx» di Prosistel: MODE (nord/sud-stop), limiti assoluti, ritardo d'inversione, rampa PWM, ottimizzazione del percorso, ritardo della manopola, offset di posizione, controllo del senso di rotazione e tempo massimo. Prima di scrivere YA-ROT chiede conferma. Con il dip-switch 1 acceso, MODE, limiti e PWM li decide il dip-switch.

## Rotori in più: comandi separati e scostamento
![Più rotori](immagini/30-piu-rotori.png)

Ogni rotore in più ha uno **scostamento**: con «Comanda: Tutti insieme» va alla direzione comune più lo scostamento (180 = antenna rivolta all'indietro). Con «Comanda» nella finestra della mappa, nella fascia e nella pagina web scegli invece **un solo rotore**: così i rotori puntano direzioni diverse. Lo **STOP** ferma sempre tutti. Il nome del rotore principale (di serie R1) si cambia in **Impostazioni › Rotore**.

## Sicurezza della rotazione
In **Impostazioni › Memorie**: STOP se la posizione **non cambia per 10 s** dopo un comando (rotore bloccato, fine corsa, encoder o cavo), STOP se la rotazione **dura più di 120 s** senza arrivare, **conferma** per le rotazioni oltre 180° comandate a mano. YA-ROT conta anche le **ore di rotazione e i giri** del rotore principale, per la manutenzione.

## Velocità
Con il GS-232B YA-ROT sceglie da sé la velocità: lenta (X1) per gli spostamenti sotto i 20°, veloce (X4) per i grandi giri. Per tutti i rotori che leggono la posizione mostra la velocità misurata e il tempo d'arrivo.

## Rampa a tratti (dalla 1.1)

Grazie a Matteo IW5DHN per la richiesta della rampa con valori personalizzabili alla partenza e all'arrivo.

In Impostazioni › Rotore, **«Rampa: partenza e arrivo dolci»**: fermo → partenza 1 → partenza 2 → scorrimento al 100% → arrivo 2 → arrivo 1 → stop. Per ogni tratto si scrivono i secondi e la velocità in percentuale (per esempio partenza 1: 1 s al 50%, partenza 2: 1 s al 75%, arrivo 2: 2 s al 75%, arrivo 1: 1 s al 50%). I secondi dell'arrivo si contano sulla velocità piena, che YA-ROT misura e ricorda.

| Controllore | Rampa |
|---|---|
| Yaesu GS-232B | sì, con le quattro velocità X1…X4 (25, 50, 75, 100%): la percentuale va al gradino più vicino |
| rotctld (Hamlib) | sì, con «V SPEED», se il modello di Hamlib accetta la velocità; se no YA-ROT lo scrive nel registro e non la usa |
| Prosistel | la rampa è nei parametri del controllore (RAMP, PWM, MIN_ON_VALUE), finestra «Parametri del controllore» |
| GS-232A, SPID, EasyComm, DCU-1 | no: il protocollo non ha la velocità |

Con la rampa accesa, la «velocità automatica» del GS-232B non si usa.

## In quali bande gira ogni rotore (dalla 1.1.3)

Sulle bande basse, con le verticali, è inutile far girare la direttiva. Per ogni rotore (principale e rotori in più) si spuntano le bande in cui deve girare: **Impostazioni › Rotore › «In quali bande girano…»** (YA-ROT lo chiede anche al primo avvio, nel riquadro Antenna).

- Bande: 160, 80, 60, 40, 30, 20, 17, 15, 12, 10, 6, 4, 2 m, 70, 23, 13 e 3 cm; scelte rapide «HF alte (20–10 m)», «HF alte + 6 m», «VHF e su», «Solo 2 m», «Tutte».
- Nessuna banda spuntata = il rotore gira su tutte.
- La banda è quella della frequenza della radio (CAT, WSJT-X, JTDX, MSHV, NBMODES, N1MM…). Frequenza sconosciuta o fuori banda = il rotore gira.
- Sulle bande non scelte **i comandi dei programmi e gli inseguimenti** non muovono quel rotore (il registro scrive «banda 40 m: R1 non gira»); **i comandi dati a mano** (mappa, pulsanti, frecce, memorie) girano sempre.
- Con più rotori, i comandi «a tutti» muovono solo quelli della banda in uso.

È diverso da «Solo su queste bande» dei programmi FT8 (Altri programmi), che decide se seguire o no un programma: queste sono le bande di ciascun rotore.

## Rotore fermo lontano dal bersaglio (dalla 1.4)

In Impostazioni › Memorie e altro › **Sicurezza della rotazione**, «Prima dello STOP ripeti il comando (volte)», di serie 2: se dopo un comando il rotore resta fermo per i secondi indicati a più di 5° dal bersaglio (oppure è andato oltre), YA-ROT rimanda il comando; solo dopo l'ultimo tentativo arrivano lo STOP di sicurezza e l'allarme. Se si ferma a 5° o meno, YA-ROT lo considera arrivato: molti controllori hanno una loro tolleranza di qualche grado.

## Parcheggio e vento forte (dalla 1.4)

**Parcheggio**: in Impostazioni › Rotore, «Posizione di parcheggio» è un azimut qualsiasi; il pulsante **Dove punta ora** mette quello attuale. Vale per i pulsanti Park, il parcheggio automatico, la chiusura di YA-ROT e l'avviso di vento.

**Vento forte**: in Impostazioni › Memorie e altro › **Vento forte**, «Controlla il vento». Dal locatore della stazione YA-ROT chiede a Open-Meteo (gratuito, senza chiave) il vento attuale e quello delle prossime ore, ogni tanti minuti.
- **Avvisa e proponi il parcheggio sopra**: la velocità minima, in km/h, mi/h o nodi; si contano le raffiche o il vento medio.
- Sopra la soglia si apre l'avviso: bussola con la freccia del vento (la direzione **da cui** arriva) e tre scelte, ognuna con la direzione d'arrivo e i gradi che il rotore deve girare:
  - **Boom allineato al vento**: antenna verso il vento o 180° oltre;
  - **Boom al vento**: antenna a 90° o 270° dal vento;
  - **Parcheggio**: l'azimut scelto.
  Per le prime due YA-ROT prende sempre la direzione con meno gradi da girare, fine corsa e overlap compresi.
- **Tolleranza della direzione**: dopo una risposta, se il vento cambia direzione entro questi gradi non si muove nulla; oltre, l'avviso si ripete. Con «Avvisa di nuovo se il vento sale ancora di…» si ripete anche se il vento rinforza. Sotto l'85% della soglia si ricomincia da capo.
- **Ricordamelo tra 30 min**, **Non ora** (non chiede più finché il vento non cambia), **Gira sulla scelta**; con l'opzione apposita, se nessuno risponde entro 5 minuti YA-ROT gira da solo sulla proposta di serie.
- **Prova l'avviso** apre l'avviso subito, con l'ultima lettura o con dati di prova.

![Avviso di vento forte](immagini/36-vento-forte.png)

