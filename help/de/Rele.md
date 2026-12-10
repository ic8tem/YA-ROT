# Relaiskarte

YA-ROT steuert eine Relaiskarte über Netzwerk oder USB, wie PstRotator mit den KMTronic-Karten: Antennenwahl, feste Sektorantennen, Bandwahl nach der Frequenz der FT8-Programme und Sendesperre, solange der Rotor dreht.

| Typ | Verbindung | Hinweise |
|---|---|---|
| KMTronic WEB | Netzwerk, HTTP Port 80 | W8CR (8 Relais) und W16CR (16 Relais); Werksadresse 192.168.1.199, admin / admin |
| KMTronic UDP | Netzwerk, Port 12345 | dieselben Befehle wie die Webseite, schneller |
| KMTronic USB | seriell 9600 Baud | USB-Karten mit 1, 2, 4, 8 Relais |
| Modbus RTU | seriell RS-485 | allgemeine Karten: Funktion 05 schreiben, 01 Spulen lesen |
| Modbus TCP | Netzwerk, Port 502 | wie oben, über Netzwerk |

Das Modul wird in **Einstellungen › Ansichten und Module › Relaiskarte** eingeschaltet.

## Einstellungen › Relais
Typ und Kanäle (8 oder 16), IP-Adresse und Port, Benutzer und Passwort, serieller Port und Baud; **Karte testen** prüft, ob die Karte antwortet. Für jedes Relais ein **Name** und Regeln:
- **Antenne**: das Relais schaltet ein, wenn du mit dieser Antenne ausrichtest;
- **Sektor (°)**, z. B. `300-60`: ein, wenn der Azimut im Sektor liegt (feste Antennen);
- **Bänder (MHz)**, z. B. `144` oder `14 21 28`: ein, wenn die FT8-Programme auf dieses Band wechseln;
- **TX**: Sendesperre, an, solange der Rotor dreht (an PTT-Inhibit von Endstufe oder Transceiver anschließen).

**Verriegelung**: nur ein Antennen- oder Sektorrelais an (erst aus, dann ein). **Feste Sektorantennen auch ohne Rotor**: ohne verbundenen Rotor wählt das Ausrichten nur das Sektorrelais. **Alle Relais beim Start ausschalten**.

## In den Leisten
Die nummerierten Knöpfe schalten die Relais von Hand (grün = an). Darunter der Kartenstatus; dreht der Rotor bei eingeschaltetem TX-Relais, erscheint rot **TX gesperrt: Rotor dreht**.
