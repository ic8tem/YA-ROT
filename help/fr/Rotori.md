# Rotors

| Protocole | Rotors et interfaces | Débattement par défaut |
|---|---|---|
| Prosistel | contrôleurs D (azimut seul, ID A) et Combi-Track (az+él, ID A et B, dixièmes de degré) | 0–360° |
| GS-232A / GS-232B | Yaesu GS-232, k3ng, ERC, nombreuses interfaces Arduino | 0–450° |
| SPID Rot2Prog / Rot1Prog | Alfa SPID | −180…540° |
| EasyComm I / II | interfaces SatNOGS et Arduino | 0–360° |
| DCU-1 / Rotor-EZ | Hy-Gain DCU-1, Rotor-EZ, RotorCard | 0–360° |
| rotctld | tout rotor pris en charge par Hamlib, même sur un autre PC | lu sur le rotor |

Les protocoles sont réécrits en C# d'après les pilotes [Hamlib](https://github.com/Hamlib/Hamlib).

**Résolution** : 1° pour GS-232, DCU-1, Prosistel D ; 0,1° pour Prosistel Combi-Track, EasyComm et rotctld ; pour SPID Rot2Prog, celle du contrôleur. Pour les paraboles, choisissez un protocole au dixième et baissez l'«écart de poursuite» (jusqu'à 0,1°).

## Prosistel
- **Commandes** : STX, ID, commande, CR. 9600 bauds, 8N1.
- **ID** : A pour l'azimut ; pour l'élévation B (Combi-Track) ou E (unité D séparée).
- **Multiplicateur** : 1 pour les modèles D, 10 pour le Combi-Track.
- **STOP** : on envoie un angle spécial. Hamlib utilise 997 ; les commentaires du pilote citent aussi 977 (doux) et 999 (rapide). Vérifiez dans le manuel.

## Si le port ne s'ouvre pas
- **«déjà utilisé par un autre programme»** : fermez PstRotator, le logiciel de log ou Omni-Rig ;
- **«n'existe pas»** : numéro de COM erroné ou câble débranché.

## Lecture et correction
- **Lecture de la position** : intervalle d'interrogation du contrôleur (1000 ms par défaut).
- **Correction d'azimut** : ajoutée à l'azimut lu si le nord du rotor n'est pas le nord vrai.
- **Écart de poursuite** : en poursuite, le rotor ne bouge que si l'écart dépasse cette valeur.

## Prosistel avec overlap

Les contrôleurs Prosistel lisent et acceptent toujours 0…359° et choisissent eux-mêmes le tour dans la zone d'overlap. Dans Réglages › Rotor, indiquez l'overlap réglé dans le menu du contrôleur : YA-ROT suit le passage par 0, affiche le débattement réel (par exemple 0…450°) et le cadre OVERLAP. Avec 0, la bande rappelle de le régler.
