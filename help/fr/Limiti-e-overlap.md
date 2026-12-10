# Limites, overlap et horizon

## Débattement du rotor
Avec **«Débattement du pilote»** coché, les limites du protocole s'appliquent, comme dans Hamlib. Si votre rotor tourne plus ou moins (450, 500, 540°…), décochez et saisissez les valeurs.

## Overlap
Si le rotor dépasse 360°, la même direction peut s'atteindre de deux façons, par exemple 30° et 390°.
- Avec **«Utiliser l'overlap»**, le programme choisit le chemin le plus court depuis la position actuelle, dans le débattement et sans traverser de secteur interdit.
- Quand le rotor est au-delà de 360° (ou sous 0°), l'alerte **OVERLAP** apparaît sur la carte et dans *Antenne*.

## Secteurs interdits
Un par ligne, comme `120-150 toit du voisin`, en degrés géographiques dans le sens horaire. L'antenne **n'y pointe pas et ne les traverse pas** : la commande est refusée avec une alerte rouge, y compris pour AirScout, les logs et les programmes FT8.

## Horizon du terrain (facultatif, informatif)
**Calculer à partir du terrain** télécharge les altitudes du **Copernicus DEM GLO-90** (ESA) via Open-Meteo dans un rayon de 50 km et calcule l'élévation de l'horizon tous les 2° d'azimut, avec la hauteur de l'antenne et la réfraction standard. Là où l'horizon dépasse le seuil, la carte le marque en **orange**. Le programme vous avertit mais **ne vous empêche pas de tourner**.
