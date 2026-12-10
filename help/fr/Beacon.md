# Balises

YA-ROT affiche les balises de la liste **IARU Région 1**, de 50 MHz à 47 GHz, surtout **à partir de 1296 MHz**. Un clic et l'antenne pointe.

## La fenêtre des balises
Ouverture avec **Balises…** dans la fenêtre carte, **…** dans les bandeaux ou la touche **B**.
- **Carte à gauche** : balises colorées par bande. **Point plein** = joignable ; **point vide** = derrière l'horizon du terrain (Copernicus DEM) ou au-delà de la portée typique de la bande. La molette change le rayon ; un clic sur une balise pointe l'antenne.
- **Bandes** : un bouton par bande ; par défaut 1296 MHz, 2,3, 3,4, 5,7, 10, 24 et 47 GHz.
- **Filtres** : «seulement joignables», «dans N km», recherche par indicatif ou locator.
- **Liste** : par distance, avec fréquence, locator, km, azimut au dixième, élévation de l'horizon et **Pointer**.

## La liste
- **Mettre à jour la liste** la télécharge depuis iaru-r1-c5-beacons.org et l'enregistre dans `Dati/beacon.txt`.
- **Importer un fichier…** ajoute des balises d'un CSV, d'un texte ou d'une page HTML enregistrée.
- **Balises personnelles** : `Dati/beacon-personali.csv`, `indicatif;MHz;locator;notes`.

## Dans les bandeaux
Au-dessus des zones, les boutons **Zones** et **Balises** : avec **Balises**, les balises joignables remplacent les zones.
