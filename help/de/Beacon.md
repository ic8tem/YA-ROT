# Baken

YA-ROT zeigt die Baken der Liste **IARU Region 1** von 50 MHz bis 47 GHz, vor allem **ab 1296 MHz**. Ein Klick, und die Antenne richtet sich aus.

## Das Bakenfenster
Öffnen mit **Baken…** im Kartenfenster, **…** in den Leisten oder Taste **B**.
- **Karte links**: Baken nach Band gefärbt. **Voller Punkt** = erreichbar; **leerer Punkt** = hinter dem Geländehorizont (Copernicus DEM) oder jenseits der typischen Reichweite des Bandes. Mausrad ändert den Radius; Klick auf eine Bake richtet die Antenne aus.
- **Bänder**: ein Knopf pro Band; standardmäßig 1296 MHz, 2,3, 3,4, 5,7, 10, 24 und 47 GHz.
- **Filter**: «nur erreichbare», «bis N km», Suche nach Rufzeichen oder Locator.
- **Liste**: nach Entfernung, mit Frequenz, Locator, km, Azimut auf ein Zehntel, Horizonthöhe in dieser Richtung und **Ausrichten**.

## Die Liste
- **Liste aktualisieren** lädt sie von iaru-r1-c5-beacons.org und speichert sie in `Dati/beacon.txt`.
- **Datei importieren…** fügt Baken aus CSV, Text oder gespeicherter HTML-Seite hinzu.
- **Eigene Baken** stehen in `Dati/beacon-personali.csv`: `Rufzeichen;MHz;Locator;Notizen`.

## In den Leisten
Über den Zonen gibt es die Knöpfe **Zonen** und **Baken**: mit **Baken** erscheinen statt der Zonen die erreichbaren Baken mit Band und Azimut.
