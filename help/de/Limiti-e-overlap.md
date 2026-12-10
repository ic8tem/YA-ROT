# Grenzen, Overlap und Horizont

## Drehbereich
Mit **«Drehbereich aus dem Treiber»** gelten die Grenzen des Protokolls, wie in Hamlib. Dreht dein Rotor mehr oder weniger (450, 500, 540°…), Haken entfernen und Werte von Hand eintragen.

## Overlap
Dreht der Rotor über 360° hinaus, lässt sich dieselbe Richtung auf zwei Wegen erreichen, z. B. 30° und 390°.
- Mit **«Overlap nutzen»** wählt das Programm den kürzesten Weg von der aktuellen Position, innerhalb des Drehbereichs und ohne gesperrte Sektoren zu durchqueren.
- Ist der Rotor über 360° (oder unter 0°), erscheint die Warnung **OVERLAP** auf der Karte und im Feld *Antenne*.

## Gesperrte Sektoren
Einer pro Zeile, z. B. `120-150 Dach des Nachbarn`, in geografischen Grad im Uhrzeigersinn. Die Antenne **zeigt nicht dorthin und dreht nicht hindurch**: der Befehl wird mit einer roten Warnung abgelehnt. Das gilt auch für Befehle von AirScout, Logs und FT8-Programmen.

## Horizont aus dem Gelände (optional, nur zur Information)
**Aus dem Gelände berechnen** lädt Höhen aus dem **Copernicus DEM GLO-90** (ESA) über Open-Meteo im Umkreis von 50 km und berechnet die Horizonthöhe alle 2° Azimut, unter Berücksichtigung der Antennenhöhe und der Standardrefraktion. Wo der Horizont die Schwelle überschreitet, markiert die Karte den Rand **orange**. Das Programm warnt, **hindert dich aber nicht am Drehen**.
