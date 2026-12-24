# Inseguimento: Luna, Sole, satelliti, radiosorgenti

Nel riquadro **Inseguimento** scegli cosa seguire, poi spunta **«Insegui con il rotore»**.

- **Luna**: le effemeridi sono quelle di YAEC (Meeus cap. 47, precisione circa 0,01°), con la correzione topocentrica e la rifrazione.
- **Sole**: Meeus cap. 25.
- **Radiosorgenti**: Cas A, Cyg A, Tau A, Vir A, centro galattico e le altre della tabella di YAEC. Il flusso è indicativo e calcolato alla frequenza di lavoro.
- **Satelliti**:
  - **Calcolo**: SGP4, con la libreria SGP.NET.
  - **Elementi kepleriani**: dal gruppo «amateur» di **CelesTrak**, riscaricati da soli ogni 12 ore. Il pulsante **TLE** li riscarica subito.
  - **Frequenze**: dal database **SatNOGS**, con il downlink e l'uplink corretti per il Doppler in tempo reale.
  - **Passaggio**: prossimo passaggio (inizio, elevazione massima, fine) e traccia al suolo sulla mappa.

![Satellite](immagini/03-satellite.png)

## Senza rotore di elevazione
Se il rotore ha solo l'azimut, YA-ROT insegue lo stesso: segue l'azimut e ignora l'elevazione. Vale anche per gli aerei di AirScout.

Quando l'oggetto è sotto l'orizzonte, il rotore aspetta.

## Si vede quando YA-ROT insegue (dalla 1.0.9)

Quando l'inseguimento è acceso:

- sulla **mappa** c'è una linea blu dal centro verso l'oggetto, con la targa **«☾ INSEGUO LUNA · az … · el …»** (☀ per il Sole, ▲ per un satellite, ✦ per una radiosorgente);
- nella **finestra principale**, nel riquadro Antenna, una fascia blu con la stessa scritta e il pulsante **Ferma**;
- nelle **strisce** e nella **rosa grande** il quadrante ha la linea blu con il simbolo sul bordo, e il pulsante blu dell'inseguimento mostra azimut ed elevazione.

Nelle strisce, a inseguimento spento, lo stesso pulsante si chiama **«☾ Insegui la Luna»**: un clic sceglie la Luna (se non c'è già un altro oggetto scelto) e accende l'inseguimento, un altro clic lo ferma. Quando la Luna è sotto l'orizzonte la scritta lo dice e la linea non c'è.
