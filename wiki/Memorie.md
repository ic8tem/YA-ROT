# Memorie, parcheggio, taratura, tasti

![Taratura guidata](immagini/22-taratura.png)

## Memorie di puntamento
In **Impostazioni › Memorie e altro** le memorie sono in una tabella: una riga per memoria con **nome**, **bersaglio** e la **direzione** calcolata dal tuo locatore (gradi e km). Il bersaglio può essere:
- un **azimut** in gradi, per esempio `95`;
- un **locatore**, per esempio `JN61FW` (fino a 10 caratteri);
- un **nominativo**, per esempio `IK0ABC`: il locatore si cerca nel file dei locatori (CALL3.TXT) e si salva al posto del nominativo.

I pulsanti **↑ ↓** cambiano l'ordine, **✕** toglie la riga; **+ Aggiungi memoria** aggiunge una riga vuota e **+ Dove punta ora l'antenna** una riga con la direzione attuale. Le righe scritte alla vecchia maniera, con il numero nel nome («vesuvio 26 ;»), si correggono da sole in nome e bersaglio.

Le memorie compaiono come pulsanti **★** nella mappa e nelle strisce, prima delle zone. I tasti **1…9** richiamano le prime nove. Con il **tasto destro** su un pulsante ★: **Cambia…** apre una finestrella con nome e bersaglio (e «Togli la memoria»), **Togli** la toglie subito. **★ +** e il **tasto destro sulla mappa** creano una memoria nuova (il punto scelto o la direzione dell'antenna) e aprono la stessa finestrella per darle il nome.

## Novità dopo l'aggiornamento
Al primo avvio di una versione nuova YA-ROT mostra una finestra con le novità dalla versione usata prima, e il pulsante per la pagina delle versioni su GitHub.

## Parcheggio automatico
- **Dopo N minuti di fermo** l'antenna va nella posizione di parcheggio (non durante l'inseguimento). 0 = mai.
- **Parcheggia alla chiusura di YA-ROT**.

## Taratura guidata
Si apre con **Taratura…** o con il tasto **T**.
1. **Nord vero**: punta l'antenna su un riferimento noto (Sole, Luna, un locatore o un azimut scritto) e premi **Calcola**: la correzione è azimut vero − azimut letto. **Applica** la salva.
2. **Fondi corsa**: controlla l'escursione vera e, se serve, scrivila nei limiti.
3. **Parcheggio**: «Usa la posizione attuale».

## N1MM Logger+ in tutte e due le direzioni
N1MM comanda YA-ROT sulla porta di Impostazioni › UDP e FT8. Con **Invia la posizione dell'antenna a N1MM Logger+** YA-ROT rimanda ogni secondo l'azimut, come il server di rotori di N1MM (di serie 127.0.0.1, porta 13010).

## Scorciatoie da tastiera
| Tasto | Azione |
|---|---|
| Esc o Spazio | STOP |
| ← / → | −10° / +10° (con Maiusc ±1°; ci sono anche i pulsanti −1 e +1) |
| P | parcheggio |
| A | antenna successiva sul rotore |
| 1…9 | memorie (senza memorie: le zone) |
| B | beacon |
| T | taratura |
| M | mappa / striscia |
| F1 | aiuto |
| F | segue FT8 / manuale |
| Ctrl+, | impostazioni |

Mentre scrivi in un campo valgono solo Esc e F1.

## Temi notturni e monitor 4K
- In **Impostazioni › Stazione › Tema** ci sono **Notte rossa (shack)**, con rossi e ambra scuri su nero, e **Notte attenuata**, con grigi caldi a basso contrasto.
- Sulla mappa grande le scritte crescono da sole con la finestra; in **Memorie e altro** si aggiunge un fattore da 0,7 a 2,5.
- La **striscia verticale** si regola come quella orizzontale: larghezza dal bordo interno, altezza dal bordo basso, posizione trascinando la testata (si aggancia vicino ai bordi destro e sinistro).

## Memorie dalla finestra

Il pulsante «★ +» (nella mappa e nelle strisce) aggiunge una memoria con il punto scelto sulla mappa o, se non c'è, l'azimut attuale. Tasto destro su una memoria: «Togli la memoria».
