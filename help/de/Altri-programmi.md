# Andere Programme: AirScout, FT8, Logs

| Programm | Port | Funktion |
|---|---|---|
| **AirScout** | UDP 9872 | folgt Flugzeugen für Aircraft Scatter, auch **ohne Elevationsrotor** |
| **Win-Test** (auch AirScout im Win-Test-Modus) | UDP 9871 | SETAZIMUTH |
| **PstRotator UDP** (Logs, Tracker, SatDump…) | UDP 12000 | `<PST><AZIMUTH>…</AZIMUTH></PST>`, ELEVATION, STOP, QRA; antwortet auf AZ? und EL? auf Port 12001 |
| **N1MM Logger+** | UDP 12040 | Rotormeldungen (goazi, stop) |
| **WSJT-X, JTDX, MSHV** | UDP 2237 (standardmäßig aus) | DX Call, DX Grid und Frequenz aus der Status-Meldung |
| **WSJT-X, JTDX, NBMODES-IC8TEM, MSHV** | Statusdateien | `wsjtx_status.txt` und `mshv_status.txt` |

## AirScout
In AirScout **Options › Track** öffnen, als UDP-Ausgang **«AirScout»** (Port 9872) oder **«Win-Test»** (Port 9871) wählen und Tracking aktivieren. AirScout sendet auch den Azimut allein, daher dreht YA-ROT die Antenne auch ohne Elevationsmodul hinter dem Flugzeug her.

## FT8-Programme
Ein Doppelklick auf eine Dekodierung in WSJT-X, JTDX, NBMODES-IC8TEM oder MSHV schreibt Rufzeichen und Locator der DX-Station in die Statusdatei. YA-ROT liest sie jede Sekunde, zeigt die Station grün auf der Karte und dreht mit **«Zur gewählten Station drehen»** die Antenne, unter Beachtung von gesperrten Sektoren und Drehbereich. Fehlt der Locator, wird er in der CALL3.TXT gesucht. Die Frequenz schaltet die **Bandrelais**. Für **MSHV** den Ordner seiner `mshv_status.txt` in den Einstellungen hinzufügen.

Der UDP-Empfang auf Port 2237 ist standardmäßig aus, um anderen Programmen keine Pakete wegzunehmen; mit einer Multicast-Adresse wie 224.0.0.1 lässt sich der Port teilen. Mit **«Befehle annehmen»** aus zeigt YA-ROT an, was ankommt, bewegt die Antenne aber nicht.

## Externe Steuerung über rotctld (Hamlib)

YA-ROT arbeitet als rotctld-Server auf TCP-Port 4533 (Einstellungen › UDP und FT8): Gpredict, rotctl -m 2, SatDump, Log4OM, CQRLOG und andere Hamlib-Programme lesen die Position und steuern den Rotor, egal welcher es ist. In Gpredict: Edit › Preferences › Interfaces › Rotators, Host localhost, Port 4533. Befehle: p, P az el, S, K, M, _, \dump_state. Standardmäßig nur von diesem PC; es gibt eine Option für das lokale Netz. Ist der Rotor selbst ein rotctld auf Port 4533 dieses PCs, nimmt YA-ROT 4534.
