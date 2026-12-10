# Données et fichiers

Tout se trouve dans le dossier **Dati** à côté du programme, **jamais dans AppData**. Sur Mac, à côté de YA-ROT.app.

| Fichier | Contenu |
|---|---|
| `YA-ROT.json` | paramètres |
| `CALL3.TXT` | indicatifs et locators |
| `ne_50m_*.geojson`, `ne_10m_*.geojson` | côtes, terres et frontières (Natural Earth) |
| `satelliti.tle`, `satnogs_transmitters.json` | éléments képlériens et fréquences des satellites |
| `orizzonte.txt` | horizon du terrain |
| `registro.txt`, `errori.txt` | journal des commandes et des erreurs |

## Plusieurs instances sur le même PC
YA-ROT peut s'ouvrir plusieurs fois, par exemple une pour le rotor 2 m et une pour le rotor HF. Chaque instance a ses paramètres (`YA-ROT-2.json`, …) et son journal. Sans paramètre, le premier numéro libre est pris ; pour le fixer : `--istanza 2` (par ex. `YA-ROT.exe --istanza 2`). Une nouvelle instance reprend les paramètres de la première, avec les ports UDP décalés de 10, l'écoute WSJT-X et les relais désactivés, sans se connecter seule au rotor. Le numéro figure dans le titre, par ex. **YA-ROT [2]**.

## Remerciements
Hamlib (protocoles des rotors ; pilote Prosistel d'IZ7CRX), SGP.NET (MIT), CelesTrak, SatNOGS DB, Natural Earth, Copernicus DEM GLO-90 via Open-Meteo, AirScout de DL2ALF, KMTronic, YAEC (Lune, Soleil, radiosources), YA-NEC (thèmes et style).
