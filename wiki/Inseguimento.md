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
