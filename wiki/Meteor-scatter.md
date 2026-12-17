# Meteor scatter: puntamento sul punto caldo

![Punto caldo meteor scatter e percorso lungo](immagini/31-meteor-scatter.png)

In meteor scatter le riflessioni delle meteore sporadiche non arrivano dal centro del percorso ma da due zone **a lato del punto di mezzo**. Con **Impostazioni › Rotore › Meteor scatter** YA-ROT gira l'antenna sul punto caldo invece che sulla direzione diretta, ogni volta che conosce la distanza del corrispondente:

- locatore preso da **NBMODES, WSJT-X, MSHV, JTDX** (stazione scelta nel programma, file di stato o UDP);
- clic sulla mappa, ricerca di un nominativo o locatore, memorie con un locatore, città e zone.

Vale tra 300 e 2400 km (si cambia): più vicino non c'è geometria utile, più lontano il punto caldo è uno solo, a metà percorso. Sulla mappa la direzione del punto caldo è tratteggiata in arancio con la scritta «MS HOT»; nel registro c'è la direzione diretta tra parentesi.

## HOT geometrico
Lo scostamento si calcola dalla geometria: il punto caldo è a **150 km dalla linea che unisce le due stazioni** (W8WN), a metà percorso: scostamento = atan(150 km / metà distanza). A 500 km sono 31°, a 1000 km 17°, a 2000 km 9°.

L'**elevazione** (se il rotore ha l'elevazione) viene dalla quota del punto di riflessione: 90 km tipici, oppure **letta ogni ora dal radar meteorico di Collm** (SKiYMET, Università di Lipsia), come in YA-MS: si usa la quota più frequente dell'ultima ora.

## HOT dalla tabella AMS
La tabella dell'**AMS Bulletin n. 203** (American Meteor Society, Radiometeor Project): 500 km → 21° di scostamento e 18° di elevazione, 1000 km → 13° e 8°, 2000 km → 10° e 1°; i valori intermedi sono interpolati.

## Il lato
- **Automatico**, secondo l'ora solare locale e la direzione del percorso: percorsi Nord-Sud lato **Ovest** dalle 18 alle 06 e lato **Est** dalle 06 alle 18; percorsi Est-Ovest lato **Nord** dalle 00 alle 12 e lato **Sud** dalle 12 alle 24 (nell'emisfero australe Nord e Sud si scambiano).
- **Sempre a destra** o **sempre a sinistra**.

Le due stazioni devono usare **lo stesso lato** del percorso.


## Con MSHV e NBMODES: HOT A o HOT B

MSHV e NBMODES mostrano, sulle righe dei modi meteor scatter, due angoli: **HOT A** (azimut diretto − δ, a sinistra) e **HOT B** (azimut diretto + δ, a destra), con δ dalla tabella AMS: MSHV usa 13° fino a 1000 km, 11° a 1250 km e 10° da 1500 km; NBMODES la tabella intera (21° a 500 km, 13° a 1000, 10° da 1500 a 2000, 8° a 2500). In **Impostazioni › Rotore › Meteor scatter › Con MSHV e NBMODES** scegli quale seguire: quando uno di questi programmi è in MSK144, FSK441, JTMS, JT6M o ISCAT e scegli una stazione, YA-ROT gira l'antenna sull'HOT scelto, con lo stesso calcolo, e scrive nel registro l'HOT, δ e l'azimut diretto. Con «Calcolo di YA-ROT» vale invece l'HOT geometrico o AMS impostato più sopra. Negli altri modi (FT8, Q65…) l'antenna va sulla direzione diretta.

Se in NBMODES è accesa **Strumenti › HOT A/B del meteor scatter per il rotore**, NBMODES scrive nel suo file di stato `nbmodes_status.txt` anche l'azimut HOT che ha scelto (`wsjtx_status.txt` resta di sei campi come in WSJT-X; YA-ROT legge `nbmodes_status.txt` quando c'è) (punto automatico, A o B, tabella AMS o distanza scritta a mano). YA-ROT allora gira l'antenna proprio su quell'azimut, qualunque sia la scelta qui sopra, così l'antenna va dove dice NBMODES; nel registro compare «NBMODES». Se l'HOT cade in un settore vietato si va sull'altro, speculare rispetto alla direzione diretta. Con l'HOT spento in NBMODES vale di nuovo la scelta qui sopra.
