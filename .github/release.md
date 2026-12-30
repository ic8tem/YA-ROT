**YA-ROT @VER@** - controllo del rotore d'antenna con mappa azimutale, a cura di Costantino IC8TEM.

**Novità della 1.4.1**:
- **la vista si ricorda**: chiuso in vista compatta (sola striscia, mappa chiusa) YA-ROT riparte compatto; chiuso con la mappa riparte completo; se avevi chiuso la fascia a lato con il pulsante Striscia, riparte senza. *The compact or full view is remembered.*
- **relè: gli 80 m sono 3.5** (non più 3; il vecchio 3 viene corretto da solo), come i 160 m sono 1.8.

**Novità della 1.4**:
- **vento forte**: dal QTH YA-ROT legge da Open-Meteo (senza chiave) il vento attuale e delle prossime ore. Sopra la velocità minima scelta (km/h, mi/h o nodi; raffiche o vento medio) compare un avviso con la bussola e tre scelte, ognuna con la direzione più vicina e i gradi da girare: **boom allineato al vento** (antenna verso il vento o 180° oltre), **boom al vento** (antenna a 90° o 270° dal vento) o **parcheggio**. Se il vento cambia direzione entro la tolleranza scelta non si muove nulla; oltre, l'avviso si ripete. Opzioni: proposta di serie, giro automatico dopo 5 minuti senza risposta, nuovo avviso se il vento sale ancora. Impostazioni › Memorie e altro › Vento forte. *New: strong-wind warning with boom aligned / across the wind or park, shortest turn.*
- **parcheggio a un azimut qualsiasi**, con il pulsante «Dove punta ora» (Impostazioni › Rotore).
- **riprova dopo uno stallo**: se dopo un comando il rotore resta fermo a più di 5° dal bersaglio (o è andato oltre), YA-ROT rimanda il comando, di serie fino a 2 volte, prima dello STOP di sicurezza (Impostazioni › Memorie e altro › Sicurezza della rotazione). Fermo a 5° o meno vale come arrivato, senza allarme. *New: the command is repeated when the rotator stalls short of the target.*
- **riga di comando**: con YA-ROT aperto, `YA-ROT --vai 270`, `--stop`, `--park` e `--chiudi` (ferma, salva e chiude senza domande) per script, macro e programmi come Thetis; `--istanza N` per le altre istanze. *New: --goto, --stop, --park, --close for the running YA-ROT.*
- **WRC Wi-Fi Rotor Controller**: pulsante accanto al protocollo che imposta GS-232A via rete TCP sulla porta 23.
- **guida per i log**: nella wiki (Altri programmi) Log4OM2 con il «Service type: PSTRotator» da non dimenticare, DXLab, N1MM e un elenco di controlli quando il rotore non si muove; Thetis e la riga di comando.
- idee riprese dal programma di Jonny SM5TOG (wrc-rotor-control), senza copiarne il codice: grazie.

**Novità della 1.3**:
- **rotore fermo riconosciuto**: un Prosistel fermo legge 138, 140, 139… (±1° di rumore dell'encoder) e YA-ROT lo credeva sempre in movimento, così il blocco TX accendeva e spegneva i relè ogni pochi secondi. Ora conta lo stato del controllore (gira / fermo) e, per gli altri rotori, uno spostamento di almeno 1,5°. *Fix: a stationary rotator with encoder jitter is no longer seen as moving.*
- **rotore fermo poco prima del bersaglio**: il Prosistel si ferma a 2–3° dalla direzione comandata (138° invece di 141°) e YA-ROT lo credeva ancora in viaggio; ora vale lo stato «fermo» del controllore.
- **avviso di overlap**: con l'overlap simmetrico la zona è attorno al polo del passaggio (per esempio 110…250° con un sud-stop da 140°); l'avviso non dice più «oltre il giro di 360°».
- **un relè alla volta anche per le regole**: le regole di antenna, bande e settori accendono un solo relè; il relè di blocco TX resta a parte. In Impostazioni › Relè la colonna «TX» si chiama ora «Blocco TX» (va spuntata solo sul relè collegato al PTT-inhibit dell'amplificatore).
- **Nord del rotore ben in vista**: la correzione azimut del rotore è in un riquadro evidenziato in cima a Impostazioni › Rotore, con il pulsante «Taratura guidata…» e un esempio (il rotore legge 138° ma il beam guarda a 162° → +24). Chi aveva corretto il Nord con l'offset dell'unica antenna trova il pulsante «Sposta qui», che porta il valore nella correzione del rotore e azzera l'offset dell'antenna. *New: rotator North correction at the top of the Rotator settings.* Lo scostamento in «Antenne sul rotore» resta per due antenne puntate in direzioni diverse sullo stesso palo.
- **grazie** a Fabio IZ7NLJ per le prove con la scheda relè KMTronic e con il Prosistel, e per i registri che hanno permesso queste correzioni. *Thanks to Fabio IZ7NLJ for testing with the KMTronic relay board and the Prosistel rotator.*

**Novità della 1.2.2**:
- **un relè alla volta** (Impostazioni › Relè, attivo di serie): come un commutatore d'antenna, il clic accende il nuovo relè e spegne il precedente; un clic sul relè già acceso lo lascia acceso. All'avvio YA-ROT legge la scheda e lascia acceso il relè che è già acceso. Il relè di blocco TX resta a parte. *New: one relay at a time (antenna switch), the relay already on is kept at start-up.*
- **Copia da PstRotator** attiva anche il modulo relè, così la scheda copiata si usa subito.
- **Prosistel con overlap**: al collegamento una posizione nella zona di overlap (per esempio 153° con un sud-stop da 140°) non vale più il secondo giro, e la conferma delle rotazioni oltre 180° calcola il giro più breve che il controllore può fare (prima chiedeva 374° per andare da 153° a 139°; segnalazione di Fabio IZ7NLJ).
- tolto l'errore «task non osservato» nel registro quando si salvano le impostazioni.

**Novità della 1.2.1**:
- **scelta a tendina nella striscia**: al posto delle linguette Zone, Città, Beacon una sola pillola («Zone ▾») apre la tendina per scegliere cosa mostrare, comoda con la fascia stretta. *New: dropdown to choose zones, cities, beacons or relays on the strip.*
- **relè sulla striscia**: scelta «Relè» nella tendina: i pulsanti dei relè KMTronic e Modbus, con numero e nome, al posto di tutte le altre pillole; verdi quando sono accesi, un clic li accende o li spegne. *New: relay buttons tab on the strip.*

**Novità della 1.2**:
- **mappa azimutale eccentrica**: pulsante «Eccentrica» accanto a Continentale e Mondiale. Il centro si sceglie scrivendo un locatore (per esempio JO70CL83CL) o un nominativo, trascinando la mappa, con «Su di me» o «Centra sul lobo»; rotellina e − + per il raggio. La stazione resta al suo posto e lobo, linee, percorso lungo e cerchi di distanza seguono i veri cerchi massimi; bordo graduato, orizzonte e fine corsa su una rosa attorno alla stazione. *New: off-centre azimuthal map with true great-circle beam.*
- **novità dopo l'aggiornamento**: al primo avvio di una versione nuova YA-ROT mostra cosa è cambiato dalla versione usata prima. *New: a "what's new" window after each update.*
- **memorie in tabella**: Impostazioni › Memorie ha una riga per memoria con nome, bersaglio e direzione calcolata (gradi e km), i pulsanti ↑ ↓ per l'ordine (i tasti 1…9 richiamano le prime nove) e ✕ per toglierla, più «+ Aggiungi memoria» e «+ Dove punta ora l'antenna». Le righe scritte alla vecchia maniera («vesuvio 26 ;») si correggono da sole. *New: pointing memories edited in a table.*
- **finestrella della memoria**: tasto destro su un pulsante ★ (mappa e strisce) › «Cambia…» per nome e bersaglio, o per toglierla; «★ +» e il **tasto destro sulla mappa** aprono la stessa finestrella per dare il nome alla memoria nuova. *New: memory popup, right-click on the map to store a point.*
- **nominativo come bersaglio**: nella memoria si può scrivere anche un nominativo; il locatore si cerca nel file dei locatori (CALL3.TXT) e si salva al suo posto. *New: a callsign can be used as memory target (looked up in CALL3.TXT).*
- **icona**: riducendo a icona la finestra principale, la fascia resta sullo schermo.
- **overlap a scelta**: «Mostra l'overlap» (riquadro «Antenne sul rotore» e Impostazioni) nasconde arco arancio, scritta OVERLAP e colore arancio; resta un solo trattino al polo del passaggio.
- **Prosistel**: l'overlap è simmetrico rispetto al polo del passaggio (metà prima e metà dopo il Sud per i nord passanti, il Nord per i sud passanti); i fine corsa si vedono ai due capi dell'arco.
- **grazie** a Francesco IK0XBX per le ulteriori richieste, realizzate in questa versione. *Thanks to Francesco IK0XBX for the further requests implemented in this version.*

**Novità della 1.1.3**:
- **bande dei rotori**: per ogni rotore (principale e rotori in più) si scelgono le bande in cui deve girare. Sulle altre bande i comandi dei programmi (WSJT-X, JTDX, MSHV, NBMODES, N1MM…) e gli inseguimenti non lo muovono, perché sulle bande basse con le verticali è inutile girare la direttiva; i comandi dati a mano girano sempre. YA-ROT lo chiede al primo avvio; poi Impostazioni › Rotore › «In quali bande girano…», con scelte rapide (HF alte, HF alte + 6 m, VHF e su, solo 2 m). La banda si prende dalla frequenza della radio (CAT o programmi). *New: per-rotator band selection.*

**Novità della 1.1.2**:
- la **finestra** ricorda anche posizione, stato massimizzato e monitor; se non entra più nello schermo si riduce e torna dentro, con la barra del titolo sempre visibile. *New: the window remembers size, position, maximized state and monitor, and always stays inside the screen with the title bar visible.*

**Novità della 1.1.1**:
- pulsanti **GitHub** (la pagina del programma) e **Ko-fi** nella finestra principale. *New: GitHub and Ko-fi buttons in the main window.*

**Novità della 1.1**:
- **finestrina Luna** (☾ Finestra Luna, nel riquadro Inseguimento, nel menu dell'icona e col tasto destro sul pulsante Luna delle strisce): fascia blu «INSEGUO LA LUNA» con Ferma, azimut ed elevazione grandi, scarto dell'antenna (verde se dentro il lobo), il cielo visto dal QTH con la traccia di oggi, le ore UTC e l'orizzonte del terreno, orari di levata, culminazione e tramonto, distanza e fase, Doppler dell'eco a 144 e 432 MHz, perdita EME e, per tutti i dettagli EME (Tsky, degrado, finestre in comune), il pulsante che apre **YAEC** se è installato sul PC o la sua pagina su GitHub; passo, intervallo, parcheggio al tramonto e «sempre davanti». *New: Moon tracking window.*
- **passi di 1, 2, 5 e 10 gradi**: riga −10 −5 −2 −1 +1 +2 +5 +10 nella finestra della mappa e nelle strisce, e nel menu dell'icona. *New: ±1, ±2, ±5, ±10 degree steps.*
- **rampa a tratti** (Impostazioni › Rotore): fermo, partenza 1 e partenza 2 (tempo e percentuale), scorrimento al 100%, arrivo 2 e arrivo 1 (tempo e percentuale), stop. Funziona con Yaesu GS-232B (velocità X1…X4) e con rotctld quando il modello di Hamlib accetta la velocità. Grazie a Matteo IW5DHN per la richiesta. *New: soft start/stop speed ramp (thanks to Matteo IW5DHN).*
- **movimento automatico dai programmi FT8 senza clic**: finita l'attesa dopo un comando a mano (di serie 60 s, si sceglie, 0 = niente attesa), YA-ROT va da solo sull'ultima stazione scelta in NBMODES, JTDX, WSJT-X o MSHV, senza il pulsante «Vai su…?» (che resta a scelta). *New: automatic resume after manual moves.*

**Novità della 1.0.9**:
- **passi di un grado**: pulsanti **−1** e **+1** accanto a −10 e +10, nella finestra della mappa, nelle strisce e nel menu dell'icona, per antenne a lobo stretto e parabole (suggerimento di Matteo IW5DHN). Premuti di seguito si sommano (+1 +1 +1 = +3) anche mentre il rotore gira. Da tastiera restano Maiusc+← e Maiusc+→. *New: −1/+1 degree buttons for narrow beams and dishes.*
- **inseguimento ben visibile** (suggerimento di Fabio IZ7NLJ): quando YA-ROT insegue la Luna (o Sole, satellite, radiosorgente) la mappa mostra una linea blu verso l'oggetto con la targa «☾ INSEGUO LUNA · az · el», la finestra principale una fascia blu con il pulsante «Ferma», i quadranti delle strisce e la rosa grande la linea blu con il simbolo. Nelle strisce c'è un pulsante «☾ Insegui la Luna» che avvia e ferma l'inseguimento con un clic. *New: Moon tracking is now clearly visible on the map, the strips and the main window.*

**Novità della 1.0.8**:
- **sloveno**: interfaccia anche in sloveno (Slovenščina), 38 lingue in tutto. *New: the interface is now in Slovenian too (38 languages in all).*

**Novità della 1.0.7**:
- **niente più 5 o 6 YA-ROT all'avvio del PC**: fino alla 1.0.6 ogni istanza scriveva la sua voce di avvio automatico, e le copie si aprivano tutte insieme. Ora con il sistema parte solo la prima istanza (che poi avvia le altre configurate) e le voci vecchie delle altre si cancellano da sole; un'istanza che è solo una copia della prima (stesso rotore) non si apre più e al suo posto si mostra la prima.

**Novità della 1.0.6**:
- **una sola istanza**: riaprendo YA-ROT mentre è già aperto non nasce più una copia, torna davanti la finestra aperta; la prima istanza, all'avvio, fa partire da sola le altre istanze configurate (rotori indipendenti con impostazioni proprie). Un rotore indipendente si aggiunge da Impostazioni › Altri rotori › «Rotore indipendente in un'altra finestra»;
- **copia di sicurezza delle impostazioni**: a ogni salvataggio l'ultimo file buono resta come YA-ROT.json.bak; se il file si rovina (crash o mancanza di corrente durante il salvataggio) YA-ROT riparte dalla copia e avvisa, tenendo da parte il file rovinato.

**Novità della 1.0.5**:
- **città di tutto il mondo**: capitali di ogni nazione (**criterio HF**) oppure le città importanti entro **1000, 1500, 2000 o 2500 km** dalla stazione (**criterio VHF**), oppure come prima solo quelle della propria nazione. Al primo uso YA-ROT chiede quale criterio usare; si cambia in Impostazioni › Zone › Città. Le più importanti diventano pillole (in ordine di azimut), le altre sono nella tendina «Altre città…»;
- con le capitali il pulsante porta **prefisso e città** («JA Tokyo»); le città in un **settore vietato** o dove il **terreno chiude l'orizzonte** sono in grigio: il clic avvisa e non gira;
- **la mano vince per 60 s**: dopo un comando dato a mano (mappa, frecce, pulsanti), i comandi di WSJT-X, JTDX, MSHV, NBMODES, N1MM e degli altri programmi vengono ignorati per un minuto (lo STOP passa sempre). Finito il minuto, se un programma aveva chiesto una stazione, YA-ROT la propone: pulsante «Vai su …?» nella finestra della mappa, «FT8 ↻» sulla striscia (tasto destro: no); durante il minuto la striscia mostra il conto alla rovescia;
- **collegamento perso mentre il rotore gira**: al ritorno YA-ROT non riprende il comando, ferma il rotore dov'è e avvisa;
- **chiudere YA-ROT con il rotore che gira**: chiede se fermarlo o lasciarlo finire (con il parcheggio alla chiusura attivo vale il parcheggio);
- **arco dell'overlap a scelta**: l'arco arancio su mappa e quadranti si può nascondere (Impostazioni, riquadro dei settori vietati); il trattino rosso del fine corsa resta.

**Novità della 1.0.4** (suggerimenti degli utenti):
- **da «segue FT8» a «manuale» con un clic**: pulsante «FT8» sulla striscia (verde = l'antenna segue la stazione scelta in WSJT-X, JTDX, MSHV o NBMODES; grigio = manuale, i programmi aggiornano solo la mappa), casella nella finestra della mappa e tasto **F**;
- **seguire i programmi FT8 solo su alcune bande**: in Impostazioni › Programmi FT8 › «Solo su queste bande» (HF, 50, 70, 144, 432, 1296 MHz, 2,3 GHz e oltre); sulle altre bande l'antenna resta ferma.

**Novità della 1.0.3**:
- **meteor scatter con settori vietati**: se l'HOT scelto (A o B, o il punto caldo calcolato da YA-ROT) cade in un settore vietato e quello dall'altro lato no, YA-ROT lo scrive e gira sull'altro HOT.

**Novità della 1.0.2** (dal registro della stazione di IC8TEM):
- **Collega / Scollega anche sulla striscia**, colorato: verde collegato, arancio in attesa, blu scollegato. Con il rotore spento YA-ROT non si arrende: riprova ogni 10 s e si collega da solo appena lo accendi; «Scollega» ferma l'attesa;
- **Prosistel acceso dopo YA-ROT**: appena risponde YA-ROT rilegge i parametri (overlap, sud-stop) e spegne di nuovo la trasmissione continua della posizione; le risposte spezzate vengono scartate senza errore;
- **settori vietati a Sud con un Prosistel nord passante**: il tragitto partiva da una posizione sbagliata quando quella vera non era ancora nota e risultava passare per il Sud; ora i giri per il Nord non vengono più bloccati;
- **un comando nuovo mentre il rotore gira**: prima lo STOP, poi (fermo davvero e dopo il ritardo d'inversione) il comando nuovo; se intanto ne arriva un altro vale l'ultimo;
- **Prosistel: decide sempre il controllore**: YA-ROT manda 0…359, l'overlap è sempre quello letto dal controllore e il tragitto non viene più calcolato da YA-ROT (i settori vietati valgono per la direzione da puntare). Lo STOP dolce 977 ora aspetta la rampa prima di ricorrere al 999;
- **avviso evidente** (banda gialla) finché il rotore è spento o non raggiungibile.
- **correzioni piccole ignorate**: dai programmi FT8 un comando a meno di 3° dalla direzione già comandata non fa ripartire il rotore;
- **impostazioni di base**: di serie si vedono solo quelle essenziali; zone, mappe, dati, registro, pagina web, altri rotori, beacon e le altre avanzate sono dietro «Mostra le avanzate» (restano attive anche nascoste);
- **cinque viste**: fascione orizzontale o verticale con la mappa, solo la mappa, **solo il fascione orizzontale**, **solo il fascione verticale** (la mappa si apre a richiesta con il pulsante Mappa).

**Novità della 1.0.1**:
- **Prosistel in sud-stop («nord passante»)**: l'overlap sta a Sud. Il giro va da Sud a Sud passando per il Nord (180…540°) e l'overlap continua oltre il Sud; YA-ROT legge dal controllore il modo nord-stop/sud-stop e corregge da solo l'impostazione;
- **Yaesu GS-232**: overlap 90° (450° in tutto, come da manuali: G-450, G-650, G-800, G-1000, G-2800, G-5500) oppure nessuno (360°) per i rotori limitati a un giro, da scegliere in Impostazioni › Rotore. Prima era sempre 450°;
- l'indicazione OVERLAP compare solo sui rotori che hanno davvero più di un giro;
- **meteor scatter con MSHV e NBMODES**: nei modi MS (MSK144, FSK441, JTMS, JT6M, ISCAT) l'antenna segue l'HOT scelto nella nuova tendina «Con MSHV e NBMODES» (HOT A o HOT B), calcolato come in quei programmi (tabella AMS: 13° fino a 1000 km, 11° a 1250, 10° da 1500).
- **orizzonte dal terreno (Copernicus) per capire le chiusure**, sempre solo come aiuto: decide l'utente. Fascia verde/arancio/rossa sul bordo di mappa, strisce e rosa grande, con fine corsa e zona di overlap; avviso al puntamento con l'altezza dell'orizzonte e la distanza dell'ostacolo; in meteor scatter avviso se l'HOT scelto è coperto dal terreno e l'altro no; pulsante «Proponi settori dal terreno», che diventano settori vietati solo se li salvi.

**YA-ROT 1.0** — la prima versione completa: tutto quello che serviva per comandare uno o più rotori dalla stazione, dalla rete e dal telefono, in 37 lingue. La 1.0 raccoglie le novità preparate per la 0.7.6, mai pubblicata da sola.

**Guide in PDF** (nella cartella docs del repository e sul sito): «Raspberry Pi come server dei rotori» e «Interfacce Arduino ed ESP32 per i rotori», con le spiegazioni, i protocolli, la diagnostica e i progetti che le hanno ispirate.

**Novità della 1.0**:
- **tre viste**: fascia orizzontale + finestra con la mappa, fascia verticale + finestra con la mappa, solo la finestra con la mappa; mappa e fascia si riducono a icona ognuna per conto suo (pulsante «–» della fascia). Chiudendo la mappa con la fascia aperta YA-ROT chiede se chiudere tutto o solo la mappa;
- **più rotori** (fino a 4): rotori in più su altre porte (seriale, rete TCP, rotctld o libreria Hamlib), ognuno con escursione, overlap, correzione e **scostamento** (180 = direzione opposta). Con «Comanda» si muovono tutti insieme oppure uno solo, così puntano direzioni diverse; lancette colorate sulla mappa; STOP ferma sempre tutti;
- **collegamento via rete TCP** per tutti i protocolli: ARCO microHAM in LAN, interfacce ESP32/NodeMCU, ser2net, kit Ethernet Prosistel (USR-TCP232-T2, porta 20108);
- **libreria Hamlib** (protocollo «Hamlib (libreria, tutti i modelli)»): tutti i rotori di Hamlib senza rotctld; elenco dei modelli letto dalla libreria; di serie Hamlib 4, Hamlib 5 solo se scelta;
- **Prosistel secondo il documento ufficiale** («USB-RS232 philosophy»): STOP G977 dolce e, se il rotore non si ferma, G999 immediato (il 997 di Hamlib non è un comando del controllore); al collegamento si leggono firmware e parametri (overlap dai limiti assoluti, nord/sud-stop, ritardo d'inversione); **finestra dei parametri** per leggerli e scriverli nella memoria del controllore;
- **meteor scatter**: il rotore punta sul punto caldo invece che sulla direzione diretta, con il locatore preso da NBMODES, WSJT-X, MSHV, JTDX o dalla mappa: HOT geometrico (punto caldo a 150 km dalla congiungente, W8WN; quota delle scie letta ogni ora dal radar di Collm come in YA-MS) o tabella dell'AMS Bulletin n. 203; lato automatico secondo ora e direzione del percorso o fisso;
- **server per gli altri PC e per il Raspberry**: `YA-ROT --server` senza finestre (servizio systemd pronto), un rotctld per ogni rotore (4533, 4534, 4535, 4536), UDP compatibile PstRotator, **pagina web** con mappa e rosa cliccabili e password facoltativa;
- **PreviSat** (inseguimento satelliti) e **rotore per nome da N1MM** (`<rotor>nome</rotor>`), numero del rotore da Win-Test e AirScout;
- **percorso lungo dalla mappa** (riquadro «LP», o Maiusc + doppio clic), **percorsi a tappe** (direzioni con sosta, ripetibili), **cronologia** delle ultime 20 direzioni;
- **sicurezza**: STOP se la posizione non cambia per 10 s dopo un comando o se la rotazione dura più di 120 s; conferma per le rotazioni oltre 180° comandate a mano; contatori di ore e giri per la manutenzione;
- **velocità automatica GS-232B** (lenta sotto i 20°), velocità misurata e tempo d'arrivo;
- **rosa grande** a schermo intero, **tema notte** al volo (🌙), **fascia semitrasparente**;
- **esporta e importa le impostazioni**, **copia da PstRotatorAz.ini** (locatore, preset come memorie, scheda relè KMTronic);
- **avvio automatico con il sistema operativo** (Windows, Linux, Mac);
- **traduzioni complete** di tutte le voci nuove nelle 37 lingue dell'interfaccia.

**Novità della 0.7.5**:
- **riduzione a icona**: la striscia (che non ha la cornice di sistema) ha il pulsante «–» che riduce a icona YA-ROT; con la mappa e la striscia a lato le due finestre si riducono e tornano insieme dalla barra delle applicazioni.

**Novità della 0.7.4**:
- **corretto su Linux: i pulsanti in alto della finestra con la mappa non rispondevano** (Continentale, Mondiale, Collega, Striscia, Impostazioni, ?). La mappa e l'orologio azimutale accettavano il clic in qualsiasi punto della finestra e lo rubavano ai pulsanti; ora solo dentro i loro confini. Trovato con IU5HIU Simona e verificato con clic veri del mouse su Linux a ogni modifica;
- la barra di stato non resta ferma su «Scarico le frequenze da SatNOGS…»: a fine lavoro dice quanti satelliti ha caricato;
- se le impostazioni non si possono salvare (per esempio programma in /opt senza permessi) compare un avviso con il percorso e il motivo;
- nel registro giornaliero ogni pressione del mouse con la finestra e il controllo che la riceve, per le diagnosi.

**Novità della 0.7.3**:
- **parametri da riga di comando** (proposta di IU5HIU Simona): `--help` (elenco dei parametri), `--version`, `--view-cfg` (dove stanno impostazioni, log, file di dati e porte seriali trovate) e `--force-setup` (riapre la prima configurazione all'avvio, con le impostazioni già compilate); restano `--istanza N` / `-i N`. Su Windows l'uscita compare nella finestra del prompt da cui si lancia.

**Novità della 0.7.2**:
- **corretto su Linux (KDE)**: dopo la prima configurazione la domanda sulla finestra a lato poteva aprirsi dietro la mappa e bloccarla, così i pulsanti Impostazioni e Collega non rispondevano. Ora la vista si sceglie di nuovo nella finestra di benvenuto (mappa, mappa con striscia a lato, solo striscia) e i dialoghi si portano sempre davanti;
- **«Rifai la prima configurazione…»** in Impostazioni › Stazione, con il percorso del file delle impostazioni;
- su Linux, se la porta seriale non si apre per i permessi, il messaggio spiega di aggiungere l'utente al gruppo dialout;
- i pulsanti normali tornano al clic classico; solo le pillole di puntamento (zone, memorie, città, pulsanti rapidi) partono alla pressione.

**Novità della 0.7.1**:
- **porte seriali aggiornate da sole**: l'elenco si rilegge ogni volta che apri la tendina (adattatori USB collegati o tolti); su Linux e Mac compaiono anche /dev/ttyUSB*, /dev/ttyACM*, /dev/serial/by-id e /dev/cu.usb*; su Linux e Mac la porta di serie non è più «COM3» ma il primo adattatore USB trovato;
- **primo avvio con rotctld**: scegliendo «rotctld (Hamlib in rete)» al posto di porta e baud compaiono indirizzo e porta TCP.

**Novità della 0.7.0**:
- **icona con l'azimut** nell'area di notifica di Windows, nell'area di stato di Linux e nella barra dei menu del Mac: numero dell'azimut colorato (blu, arancio in overlap, rosso con un avviso, grigio se il rotore è scollegato), suggerimento con rotore e bersaglio, menu completo (STOP, Park, ±10°, memorie, zone, beacon, inseguimento, striscia, mappa, impostazioni, log, chiudi); l'azimut compare anche nel titolo, quindi sul pulsante della barra delle applicazioni;
- **la mappa è la finestra del primo avvio**, poi YA-ROT chiede se aggiungere la **finestra ancorata a lato** (verticale o orizzontale), che resta aperta insieme alla mappa; nuova opzione **finestra a lato mobile**: stessa misura, si sposta dove vuoi senza agganciarsi ai bordi;
- **6 pulsanti di puntamento a scelta** (Puntamenti rapidi): vuoti si riempiono con un clic con il punto scelto sulla mappa o l'azimut attuale; tasto destro per salvarne un altro o svuotarli; Ctrl+1…6; **memorie create dalla finestra** con «★ +» e tolte con il tasto destro;
- **città della propria nazione** come pillole (le più popolose, elenco Natural Earth), anche nelle strisce con il pulsante «Città»; la nazione si ricava dal locatore o si sceglie in Impostazioni › Zone;
- **controllo esterno rotctld** (protocollo di rete Hamlib, porta TCP 4533): Gpredict, rotctl -m 2, SatDump, Log4OM, CQRLOG e gli altri programmi Hamlib leggono la posizione e comandano YA-ROT, qualunque rotore ci sia dietro; provato a ogni compilazione con il vero rotctl di Hamlib;
- **Prosistel con overlap**: si indica l'overlap impostato nel controllore; YA-ROT segue il passaggio per lo 0, mostra l'escursione vera e OVERLAP;
- **aggiornamento**: controllo delle versioni nuove ogni 5 minuti; dopo l'installazione YA-ROT **si chiude e si riapre da solo** (Windows, Linux e Mac), aspettando che la copia vecchia abbia finito il parcheggio;
- **37 lingue complete come YA-NEC**: tradotti tutti i testi dell'interfaccia, impostazioni comprese;
- i pulsanti della finestra con la mappa partono alla pressione: con mappa e striscia aperte insieme su Windows il clic non va più perso.

**Novità della 0.6.0**:
- **beacon da 50 MHz a 47 GHz**, soprattutto dai 1296 MHz in su (elenco IARU Regione 1): finestra con mappa e filtri per banda, pallino pieno se raggiungibile e vuoto se dietro l'orizzonte del terreno o oltre la portata, un clic punta; nelle strisce i pulsanti **Zone / Beacon**; beacon personali e importazione da file (anche dalla pagina IARU salvata dal browser);
- **rotore nord passante o sud passante** (fine corsa a Sud o a Nord): con il fine corsa a Sud da 283° a 87° si passa per il Nord, anche con i settori vietati; si sceglie nel primo avvio e in Impostazioni › Rotore;
- **primo avvio completo**: nominativo, lingua, locatore con la quota del suolo, altezza dell'antenna, rotore (protocollo, porta, velocità, fine corsa, collegamento all'avvio), vista e tema;
- **memorie di puntamento** personali (★, tasti 1…9), **parcheggio automatico** dopo N minuti e alla chiusura, **taratura guidata** del nord vero, dei fondi corsa e del parcheggio;
- **N1MM Logger+ in tutte e due le direzioni**: YA-ROT rimanda la posizione dell'antenna (porta 13010);
- **scorciatoie da tastiera** (Esc/Spazio STOP, ←/→, P, A, 1…9, B, T, M, F1), **temi notturni** «Notte rossa» e «Notte attenuata», scritte della mappa che crescono sui monitor 4K;
- **strisce**: la verticale si regola in larghezza, altezza e posizione come l'orizzontale; ridimensionamento senza la cornice di Windows e posizione calcolata con la scala della finestra, così la striscia resta dentro l'area utile e non finisce sotto la barra delle applicazioni; zone su due colonne e orologio sempre visibile;
- **zone**: le spunte nelle impostazioni ora valgono anche se prima era scelto l'elenco completo;
- **file di log** in Dati/log (uno al giorno): avvio, schermi e scala, posizione delle strisce, clic, puntamenti, impostazioni, errori; si apre dal tasto destro della striscia o da Impostazioni › Registro.

**Novità della 0.5.0**:
- **aggiornamento automatico con avviso**: YA-ROT controlla da solo su GitHub se c'è una versione nuova. Su Windows scarica il setup, lo controlla con l'impronta SHA-256 e la **firma digitale** (ECDSA P-256) e chiede «Installa adesso / Più tardi»: il setup aggiorna in silenzio e riapre il programma; impostazioni e dati restano. Su Linux (archivio tar.gz) sostituisce i file e la versione nuova parte al prossimo avvio; su Mac e con i pacchetti di sistema avvisa con il collegamento ai download. Si spegne in Impostazioni › Dati, dove c'è anche «Controlla adesso».
- **corretto il clic su «Mappa» dalla striscia che chiudeva il programma** (segnalato con un video su Windows 10 4K): la procedura di avvio ripartiva quando la finestra con la mappa tornava visibile. Ora il programma si chiude solo con «Chiudi YA-ROT», × o chiudendo la finestra principale; una prova automatica (avvio con la striscia, clic su Mappa) gira a ogni compilazione.

**Novità della 0.4.0**:
- **striscia orizzontale regolabile e spostabile**: altezza (80–260 px) e larghezza si cambiano trascinando i bordi o in Impostazioni › Viste e moduli; la striscia si trascina dove vuoi e si aggancia vicino ai bordi alto e basso; doppio clic su un bordo = misure di serie;
- i pulsanti **Mappa, ?, Verticale, ⇅, Impostazioni e ×** restano sempre visibili, anche su schermi ad alta risoluzione con il ridimensionamento di Windows; **tasto destro** sulla striscia con **Chiudi YA-ROT**;
- **passaggio dalla striscia alla mappa più robusto**: un errore dell'interfaccia non chiude più il programma, viene scritto in Dati/errori.txt;
- **corretto**: le impostazioni non si salvavano finché la quota del suolo non era stata letta;
- **traduzioni**: tutte le scritte delle 37 lingue completate, anche i messaggi dinamici (rotore scollegato, settori vietati, escursione…); suggerimenti lunghi tradotti in tedesco, francese, spagnolo, portoghese, russo, giapponese e cinese (nelle altre lingue in inglese);
- **aiuto e wiki** in italiano, inglese, tedesco, francese e spagnolo;
- il riquadro dei **relè** nella finestra con la mappa è subito sotto quello dell'antenna.

**Novità della 0.3.0**:
- **scheda relè** come in PstRotator: KMTronic W8CR/W16CR (rete HTTP o UDP), KMTronic USB, Modbus RTU/TCP; relè per antenna (si commuta con «Punta con»), per settore di azimut (antenne fisse, anche senza rotore), per banda (frequenza letta da WSJT-X, JTDX, MSHV, NBMODES) e **blocco TX mentre il rotore gira**; interblocco; pulsanti dei relè nelle strisce e nella mappa;
- **aiuto dentro il programma** (F1 e pulsanti «?»), con indice e ricerca, **esportabile in PDF A4**;
- **interfaccia in 37 lingue** (Impostazioni › Stazione › Lingua);
- **più istanze sullo stesso PC**: ognuna con le sue impostazioni (`--istanza N`), porte UDP diverse, strisce affiancate.

**Novità della 0.2.0**:
- **strisce compatte**, sempre in primo piano: orizzontale (108 px, in basso o in alto) o verticale (200 px, a destra o a sinistra), meno del 15% di uno schermo 1366×768; la finestra con la mappa grande diventa facoltativa;
- **orologio azimutale cliccabile** con mappa stilizzata: un clic punta l'antenna, la rotellina cambia il raggio in km;
- **fino a 4 antenne sullo stesso rotore**, con offset 0…359°, lobo e dipolo bidirezionale; «Punta con» sceglie quale puntare;
- **zone di puntamento** per continente (dal cty.dat): di serie le aree più popolose, elenco completo di capitali e città a scelta (50 MHz), isole del Pacifico;
- **propagazione**: MUF(3000)/foF2 di KC2G e ovale aurorale NOAA sulla mappa;
- **moduli spegnibili**: quello che non usi non compare e non scarica niente.

**Novità della 0.1.1**: locatore fino a 10 caratteri (precisione di circa 20 m, per puntare anche i dischi); azimut, elevazione e distanze al decimo; scarto d'inseguimento fino a 0,1°; al primo avvio il programma legge la quota del suolo al QTH (Copernicus DEM GLO-90) e chiede l'altezza dell'antenna sul suolo.

Prima versione pubblica (0.1.0, sperimentale):
- mappa azimutale equidistante continentale e mondiale, linea grigia, Sole e Luna, lobo dell'antenna a scelta;
- rotori Prosistel, Yaesu GS-232A/B, SPID Rot1Prog/Rot2Prog, EasyComm I/II, Hy-Gain DCU-1 / Rotor-EZ e Hamlib rotctld;
- escursione dal driver o a mano (360, 450, 500, 540°), overlap con avviso, settori vietati;
- inseguimento di Luna, Sole, satelliti (TLE CelesTrak, frequenze SatNOGS con Doppler) e radiosorgenti, anche senza elevazione;
- comandi da PstRotator UDP, N1MM, Win-Test, AirScout, WSJT-X/JTDX/MSHV/NBMODES (UDP e file di stato);
- CALL3.TXT con le fonti di LIVETROPOVHF; orizzonte dal terreno (Copernicus DEM GLO-90) solo informativo.

| Sistema | Installatore | Zip / archivio (senza installare) |
|---|---|---|
| Windows 10/11 64 bit | [YA-ROT-@VER@-windows-x64-setup.exe](https://github.com/ic8tem/YA-ROT/releases/download/v@VER@/YA-ROT-@VER@-windows-x64-setup.exe) | [YA-ROT-@VER@-windows-x64-portatile.zip](https://github.com/ic8tem/YA-ROT/releases/download/v@VER@/YA-ROT-@VER@-windows-x64-portatile.zip) |
| Windows 10/11 32 bit | [YA-ROT-@VER@-windows-x86-setup.exe](https://github.com/ic8tem/YA-ROT/releases/download/v@VER@/YA-ROT-@VER@-windows-x86-setup.exe) | [YA-ROT-@VER@-windows-x86-portatile.zip](https://github.com/ic8tem/YA-ROT/releases/download/v@VER@/YA-ROT-@VER@-windows-x86-portatile.zip) |
| Windows su ARM (Snapdragon) | [YA-ROT-@VER@-windows-arm64-setup.exe](https://github.com/ic8tem/YA-ROT/releases/download/v@VER@/YA-ROT-@VER@-windows-arm64-setup.exe) | [YA-ROT-@VER@-windows-arm64-portatile.zip](https://github.com/ic8tem/YA-ROT/releases/download/v@VER@/YA-ROT-@VER@-windows-arm64-portatile.zip) |
| Windows 7 SP1, 8, 8.1 - 64 bit | [YA-ROT-@VER@-windows7-x64-setup.exe](https://github.com/ic8tem/YA-ROT/releases/download/v@VER@/YA-ROT-@VER@-windows7-x64-setup.exe) | [YA-ROT-@VER@-windows7-x64-portatile.zip](https://github.com/ic8tem/YA-ROT/releases/download/v@VER@/YA-ROT-@VER@-windows7-x64-portatile.zip) |
| Windows 7 SP1, 8, 8.1 - 32 bit | [YA-ROT-@VER@-windows7-x86-setup.exe](https://github.com/ic8tem/YA-ROT/releases/download/v@VER@/YA-ROT-@VER@-windows7-x86-setup.exe) | [YA-ROT-@VER@-windows7-x86-portatile.zip](https://github.com/ic8tem/YA-ROT/releases/download/v@VER@/YA-ROT-@VER@-windows7-x86-portatile.zip) |
| macOS Apple Silicon (M1-M4) | [YA-ROT-@VER@-mac-apple-silicon.dmg](https://github.com/ic8tem/YA-ROT/releases/download/v@VER@/YA-ROT-@VER@-mac-apple-silicon.dmg) | [YA-ROT-@VER@-mac-apple-silicon-app.zip](https://github.com/ic8tem/YA-ROT/releases/download/v@VER@/YA-ROT-@VER@-mac-apple-silicon-app.zip) |
| macOS Intel | [YA-ROT-@VER@-mac-intel.dmg](https://github.com/ic8tem/YA-ROT/releases/download/v@VER@/YA-ROT-@VER@-mac-intel.dmg) | [YA-ROT-@VER@-mac-intel-app.zip](https://github.com/ic8tem/YA-ROT/releases/download/v@VER@/YA-ROT-@VER@-mac-intel-app.zip) |
| Debian, Ubuntu, Mint (x86_64) | [ya-rot_@VER@_amd64.deb](https://github.com/ic8tem/YA-ROT/releases/download/v@VER@/ya-rot_@VER@_amd64.deb) | [YA-ROT-@VER@-linux-x64.tar.gz](https://github.com/ic8tem/YA-ROT/releases/download/v@VER@/YA-ROT-@VER@-linux-x64.tar.gz) |
| Fedora, openSUSE (x86_64) | [ya-rot-@VER@.x86_64.rpm](https://github.com/ic8tem/YA-ROT/releases/download/v@VER@/ya-rot-@VER@.x86_64.rpm) | [YA-ROT-@VER@-linux-x64.tar.gz](https://github.com/ic8tem/YA-ROT/releases/download/v@VER@/YA-ROT-@VER@-linux-x64.tar.gz) |
| Arch, Manjaro, EndeavourOS (x86_64) | [ya-rot-@VER@-1-x86_64.pkg.tar.zst](https://github.com/ic8tem/YA-ROT/releases/download/v@VER@/ya-rot-@VER@-1-x86_64.pkg.tar.zst) | [YA-ROT-@VER@-linux-x64.tar.gz](https://github.com/ic8tem/YA-ROT/releases/download/v@VER@/YA-ROT-@VER@-linux-x64.tar.gz) |
| Slackware (x86_64) | [ya-rot-@VER@-x86_64-1_ic8tem.txz](https://github.com/ic8tem/YA-ROT/releases/download/v@VER@/ya-rot-@VER@-x86_64-1_ic8tem.txz) | [YA-ROT-@VER@-linux-x64.tar.gz](https://github.com/ic8tem/YA-ROT/releases/download/v@VER@/YA-ROT-@VER@-linux-x64.tar.gz) |
| Qualsiasi Linux x86_64 (AppImage) | [YA-ROT-@VER@-x86_64.AppImage](https://github.com/ic8tem/YA-ROT/releases/download/v@VER@/YA-ROT-@VER@-x86_64.AppImage) | [YA-ROT-@VER@-linux-x64.tar.gz](https://github.com/ic8tem/YA-ROT/releases/download/v@VER@/YA-ROT-@VER@-linux-x64.tar.gz) |
| Raspberry Pi OS 64 bit (e altri Linux ARM64) | [ya-rot_@VER@_arm64.deb](https://github.com/ic8tem/YA-ROT/releases/download/v@VER@/ya-rot_@VER@_arm64.deb) | [YA-ROT-@VER@-raspberry-pi-64bit.tar.gz](https://github.com/ic8tem/YA-ROT/releases/download/v@VER@/YA-ROT-@VER@-raspberry-pi-64bit.tar.gz) |
| Raspberry Pi OS 32 bit (armv7l) | [ya-rot_@VER@_armhf.deb](https://github.com/ic8tem/YA-ROT/releases/download/v@VER@/ya-rot_@VER@_armhf.deb) | [YA-ROT-@VER@-raspberry-pi-32bit.tar.gz](https://github.com/ic8tem/YA-ROT/releases/download/v@VER@/YA-ROT-@VER@-raspberry-pi-32bit.tar.gz) |
| Linux ARM64 rpm (Fedora ARM...) | [ya-rot-@VER@.aarch64.rpm](https://github.com/ic8tem/YA-ROT/releases/download/v@VER@/ya-rot-@VER@.aarch64.rpm) | [YA-ROT-@VER@-linux-arm64.tar.gz](https://github.com/ic8tem/YA-ROT/releases/download/v@VER@/YA-ROT-@VER@-linux-arm64.tar.gz) |
| Linux ARMv7 rpm (armv7hl) | [ya-rot-@VER@.armv7hl.rpm](https://github.com/ic8tem/YA-ROT/releases/download/v@VER@/ya-rot-@VER@.armv7hl.rpm) | [YA-ROT-@VER@-linux-armv7l.tar.gz](https://github.com/ic8tem/YA-ROT/releases/download/v@VER@/YA-ROT-@VER@-linux-armv7l.tar.gz) |
| Arch Linux ARM (aarch64) | [ya-rot-@VER@-1-aarch64.pkg.tar.zst](https://github.com/ic8tem/YA-ROT/releases/download/v@VER@/ya-rot-@VER@-1-aarch64.pkg.tar.zst) | [YA-ROT-@VER@-linux-arm64.tar.gz](https://github.com/ic8tem/YA-ROT/releases/download/v@VER@/YA-ROT-@VER@-linux-arm64.tar.gz) |
| Slackware ARM64 | [ya-rot-@VER@-aarch64-1_ic8tem.txz](https://github.com/ic8tem/YA-ROT/releases/download/v@VER@/ya-rot-@VER@-aarch64-1_ic8tem.txz) | [YA-ROT-@VER@-linux-arm64.tar.gz](https://github.com/ic8tem/YA-ROT/releases/download/v@VER@/YA-ROT-@VER@-linux-arm64.tar.gz) |
| Qualsiasi Linux ARM64 (AppImage) | [YA-ROT-@VER@-aarch64.AppImage](https://github.com/ic8tem/YA-ROT/releases/download/v@VER@/YA-ROT-@VER@-aarch64.AppImage) | [YA-ROT-@VER@-linux-arm64.tar.gz](https://github.com/ic8tem/YA-ROT/releases/download/v@VER@/YA-ROT-@VER@-linux-arm64.tar.gz) |
| Alpine / musl x64 | - | [YA-ROT-@VER@-alpine-x64.tar.gz](https://github.com/ic8tem/YA-ROT/releases/download/v@VER@/YA-ROT-@VER@-alpine-x64.tar.gz) |
| Alpine / musl ARM64 | - | [YA-ROT-@VER@-alpine-arm64.tar.gz](https://github.com/ic8tem/YA-ROT/releases/download/v@VER@/YA-ROT-@VER@-alpine-arm64.tar.gz) |

**Installatori:** Windows `setup.exe` in `C:\YA-ROT` senza diritti di amministratore (menu Start, desktop, disinstallazione da App installate; impostazioni e dati restano in `C:\YA-ROT\Dati`); `.deb`, `.rpm`, Arch (`sudo pacman -U ./ya-rot-...pkg.tar.zst`) e Slackware (da root `installpkg ya-rot-...txz`) in `/opt/YA-ROT` con il comando `ya-rot` e la voce nel menu (si aggiornano con il gestore dei pacchetti); AppImage: si rende eseguibile e si avvia, al primo avvio copia il programma in `~/YA-ROT` (si aggiorna scaricando il nuovo AppImage); `.dmg` per Mac: trascina la cartella YA-ROT in Applicazioni.

Manuale: [wiki](https://github.com/ic8tem/YA-ROT/wiki).
