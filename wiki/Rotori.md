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
- **Correzione azimut**: si somma all'azimut letto. Serve se il nord del rotore non coincide con il nord vero.
- **Scarto per inseguire**: in inseguimento il rotore si muove solo quando lo scarto supera questo valore. Così non si consuma il motore.

## Prosistel con overlap

I controllori Prosistel leggono e accettano sempre 0…359° e scelgono da soli il giro nella zona di overlap. In Impostazioni › Rotore scrivi l'overlap impostato nel menu del controllore: YA-ROT segue il passaggio per lo 0, mostra l'escursione vera (per esempio 0…450°) e il riquadro OVERLAP. Con 0 la striscia ricorda di impostarlo.

## Più rotori insieme
Dalla 0.7.6, in **Impostazioni › Rotore › Altri rotori, mossi insieme al principale**, si aggiungono fino a **3 rotori in più**, ognuno sulla sua porta (seriale o rotctld) con protocollo, velocità, overlap Prosistel e correzione d'azimut propri.

- Ogni comando (clic sulla mappa, percorso lungo, zone, memorie, pulsanti rapidi, inseguimento, comandi UDP e rotctld, STOP, Collega/Scollega) va **a tutti insieme**, verso la stessa direzione; ognuno rispetta la sua escursione e i settori vietati.
- Sulla mappa ogni rotore in più ha la sua **lancetta colorata** con il nome (arancio, viola, azzurro); nella riga del rotore e nella striscia c'è l'azimut di ognuno («432 123°»).
- Se un rotore in più non può arrivare alla direzione voluta, il motivo va nel registro con il suo nome tra parentesi quadre.
