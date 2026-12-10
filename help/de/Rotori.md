# Rotoren

| Protokoll | Rotoren und Interfaces | Standard-Drehbereich |
|---|---|---|
| Prosistel | D-Steuergeräte (nur Azimut, ID A) und Combi-Track (Az+El, ID A und B, Zehntelgrad) | 0–360° |
| GS-232A / GS-232B | Yaesu GS-232, k3ng, ERC, viele Arduino-Interfaces | 0–450° |
| SPID Rot2Prog / Rot1Prog | Alfa SPID | −180…540° |
| EasyComm I / II | SatNOGS- und Arduino-Interfaces | 0–360° |
| DCU-1 / Rotor-EZ | Hy-Gain DCU-1, Rotor-EZ, RotorCard | 0–360° |
| rotctld | jeder von Hamlib unterstützte Rotor, auch auf einem anderen PC | vom Rotor gelesen |

Die Protokolle sind aus den [Hamlib](https://github.com/Hamlib/Hamlib)-Treibern nach C# übertragen.

**Auflösung der Befehle**: 1° bei GS-232, DCU-1, Prosistel D; 0,1° bei Prosistel Combi-Track, EasyComm und rotctld; bei SPID Rot2Prog die des Steuergeräts (z. B. 0,5° oder 0,1°). Für Spiegel ein Protokoll mit Zehntelgrad wählen und die «Nachführschwelle» senken (bis 0,1°).

## Prosistel
- **Befehle**: STX, ID, Befehl, CR. 9600 Baud, 8N1.
- **ID**: A für den Azimut; für die Elevation B (Combi-Track) oder E (separates D-Gerät).
- **Multiplikator**: 1 für D-Modelle, 10 für Combi-Track.
- **STOP**: ein besonderer Winkel wird gesendet. Hamlib nutzt 997; die Treiberkommentare nennen auch 977 (sanft) und 999 (schnell). Im Handbuch prüfen.

## Wenn der Port sich nicht öffnet
- **«von einem anderen Programm benutzt»**: PstRotator, Logprogramm oder Omni-Rig schließen;
- **«existiert nicht»**: falsche COM-Nummer oder Kabel nicht verbunden.

## Lesen und Korrektur
- **Positionsabfrage**: alle wie viele Millisekunden das Steuergerät abgefragt wird (Standard 1000).
- **Azimutkorrektur**: wird zum gelesenen Azimut addiert, wenn der Rotor-Nordpunkt nicht der wahre Norden ist.
- **Nachführschwelle**: bei der Nachführung bewegt sich der Rotor nur, wenn die Abweichung diesen Wert überschreitet.

## Prosistel mit Overlap

Prosistel-Steuergeräte lesen und akzeptieren immer 0…359° und wählen die Umdrehung im Overlap selbst. Trage unter Einstellungen › Rotor den im Menü des Steuergeräts eingestellten Overlap ein: YA-ROT verfolgt den Durchgang durch 0, zeigt den echten Drehbereich (zum Beispiel 0…450°) und das OVERLAP-Feld. Bei 0 erinnert die Leiste daran.
