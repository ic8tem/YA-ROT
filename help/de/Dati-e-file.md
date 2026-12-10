# Daten und Dateien

Alles liegt im Ordner **Dati** neben dem Programm, **nie in AppData**. Auf dem Mac neben YA-ROT.app.

| Datei | Inhalt |
|---|---|
| `YA-ROT.json` | Einstellungen |
| `CALL3.TXT` | Rufzeichen und Locatoren |
| `ne_50m_*.geojson`, `ne_10m_*.geojson` | Küsten, Land und Grenzen (Natural Earth) |
| `satelliti.tle`, `satnogs_transmitters.json` | Keplerdaten und Satellitenfrequenzen |
| `orizzonte.txt` | Horizont aus dem Gelände |
| `registro.txt`, `errori.txt` | Befehls- und Fehlerprotokoll |

## Mehrere Instanzen auf demselben PC
YA-ROT lässt sich mehrfach öffnen, z. B. eine für den 2-m-Rotor und eine für den KW-Rotor. Jede Instanz hat eigene Einstellungen (`YA-ROT-2.json`, …) und ein eigenes Protokoll. Ohne Parameter wird die erste freie Nummer genommen; fest mit `--istanza 2` (z. B. `YA-ROT.exe --istanza 2`). Eine neue Instanz übernimmt die Einstellungen der ersten, mit um 10 verschobenen UDP-Ports, ausgeschaltetem WSJT-X-Empfang und Relais, und verbindet sich nicht selbst mit dem Rotor. Die Nummer steht im Titel, z. B. **YA-ROT [2]**.

## Danksagungen
Hamlib (Rotorprotokolle; Prosistel-Treiber von IZ7CRX), SGP.NET (MIT), CelesTrak, SatNOGS DB, Natural Earth, Copernicus DEM GLO-90 über Open-Meteo, AirScout von DL2ALF, KMTronic, YAEC (Mond, Sonne, Radioquellen), YA-NEC (Farbschemata und Stil).
