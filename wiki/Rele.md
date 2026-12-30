# Scheda relè

YA-ROT comanda una scheda relè di rete o USB, come fa PstRotator con le schede KMTronic: si sceglie l'antenna, si commutano le antenne fisse a settori, si seleziona la banda letta dai programmi FT8 e si blocca la trasmissione mentre il rotore gira.

![Relè nella finestra con la mappa](immagini/07-rele-mappa.png)

## Schede supportate

| Tipo | Collegamento | Note |
|---|---|---|
| KMTronic WEB | rete, HTTP porta 80 | W8CR (8 relè) e W16CR (16 relè); indirizzo di fabbrica 192.168.1.199, utente e password admin / admin |
| KMTronic UDP | rete, porta 12345 | stessi comandi della pagina web, più veloce |
| KMTronic USB | seriale 9600 baud | schede USB a 1, 2, 4, 8 relè |
| Modbus RTU | seriale RS-485 | schede generiche: funzione 05 per scrivere, 01 per leggere le bobine |
| Modbus TCP | rete, porta 502 | come sopra, via rete |

Il modulo si accende in **Impostazioni › Viste e moduli › Scheda relè**. Quando è spento non si vede e non apre nessun collegamento.

## Impostazioni › Relè

![Impostazioni dei relè](immagini/18-impostazioni-rele.png)

- **Tipo e canali**: 8 o 16 relè.
- **Indirizzo IP e porta**, **utente e password**: quelli della pagina web della scheda.
- **Porta seriale e baud**: per le schede USB e Modbus RTU.
- **Prova la scheda**: legge lo stato dei relè e dice se la scheda risponde.

Per ogni relè si scrive un **nome** e una o più regole:

- **Antenna**: il relè si accende quando punti con quell'antenna (scelta «Punta con»). Con più antenne sullo stesso rotore, YA-ROT commuta da solo il cavo giusto.
- **Settore (°)**: per esempio `300-60`. Il relè si accende quando l'azimut scelto cade nel settore. Serve per le antenne fisse: verticali, yagi puntate a nord e a sud, ecc.
- **Bande (MHz)**: per esempio `144` o `14 21 28`. Il relè si accende quando WSJT-X, JTDX, MSHV o NBMODES-IC8TEM passano su quella banda (si usa la parte intera della frequenza; i 160 m sono `1.8` e gli 80 m `3.5`).
- **TX**: blocco della trasmissione. Il relè resta acceso mentre il rotore gira: collegalo all'ingresso PTT-inhibit dell'amplificatore o del ricetrasmettitore.

Altre opzioni:

- **Interblocco**: un solo relè d'antenna o di settore acceso alla volta. YA-ROT prima spegne, poi accende, così due antenne non restano mai collegate insieme.
- **Antenne fisse a settori anche senza rotore**: se il rotore non è collegato, puntare (clic sulla mappa, zona, stazione FT8) sceglie solo il relè del settore.
- **Spegni tutti i relè all'avvio**.

## Nelle strisce

![Striscia orizzontale con i relè](immagini/06-striscia-orizzontale.png)

I pulsanti numerati accendono e spengono i relè a mano (verde = acceso). Sotto compare lo stato della scheda: pallino pieno se risponde, vuoto se non risponde. Quando il rotore gira e un relè TX è acceso compare in rosso **TX bloccata: il rotore gira**.

## Comandi usati

KMTronic WEB: `http://IP/FF0101` accende il relè 1, `FF0100` lo spegne, `FF0000` legge lo stato. KMTronic UDP usa le stesse stringhe sulla porta 12345. KMTronic USB usa i byte `FF 01 01` / `FF 01 00`. Modbus: funzione 05 (scrivi bobina) e 01 (leggi bobine), CRC16 per RTU.

## Relè sulla striscia
Nella striscia (orizzontale o verticale) la scelta **Relè** nella tendina della pillola **Zone ▾** mette i pulsanti dei relè al posto delle pillole di puntamento: un pulsante per relè con numero e nome, verde quando è acceso. Un clic lo accende o lo spegne, come i pulsantini piccoli della colonna Relè. Si torna alle zone scegliendo **Zone** nella stessa tendina.

## Un relè alla volta
Con **Un relè alla volta** (Impostazioni › Relè, attivo di serie) la scheda fa da commutatore d'antenna: un clic su un relè accende quello e spegne il precedente, un clic sul relè già acceso lo lascia acceso. All'avvio YA-ROT legge la scheda e lascia acceso il relè che trova acceso, finché non ne scegli un altro. Il relè di blocco TX non segue questa regola. Togliendo la spunta ogni relè si accende e si spegne per conto suo (resta l'interblocco dei relè d'antenna e di settore).
