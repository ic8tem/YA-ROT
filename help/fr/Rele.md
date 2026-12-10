# Carte relais

YA-ROT pilote une carte relais réseau ou USB, comme PstRotator avec les cartes KMTronic : choix de l'antenne, antennes fixes par secteur, bande lue dans les programmes FT8 et blocage de l'émission pendant que le rotor tourne.

| Type | Liaison | Notes |
|---|---|---|
| KMTronic WEB | réseau, HTTP port 80 | W8CR (8 relais) et W16CR (16 relais) ; adresse d'usine 192.168.1.199, admin / admin |
| KMTronic UDP | réseau, port 12345 | mêmes commandes que la page web, plus rapide |
| KMTronic USB | série 9600 bauds | cartes USB à 1, 2, 4, 8 relais |
| Modbus RTU | série RS-485 | cartes génériques : fonction 05 pour écrire, 01 pour lire |
| Modbus TCP | réseau, port 502 | idem, par le réseau |

Le module s'active dans **Paramètres › Vues et modules › Carte relais**.

## Paramètres › Relais
Type et canaux (8 ou 16), adresse IP et port, utilisateur et mot de passe, port série et bauds ; **Tester la carte** vérifie qu'elle répond. Pour chaque relais un **nom** et des règles :
- **Antenne** : actif quand vous pointez avec cette antenne ;
- **Secteur (°)**, par ex. `300-60` : actif quand l'azimut tombe dans le secteur (antennes fixes) ;
- **Bandes (MHz)**, par ex. `144` ou `14 21 28` : actif quand les programmes FT8 passent sur cette bande ;
- **TX** : blocage d'émission, actif pendant que le rotor tourne (à relier au PTT-inhibit de l'ampli ou du transceiver).

**Verrouillage** : un seul relais d'antenne ou de secteur actif (coupe d'abord, puis active). **Antennes fixes par secteur même sans rotor**. **Couper tous les relais au démarrage**.

## Dans les bandeaux
Les boutons numérotés commandent les relais à la main (vert = actif). Dessous, l'état de la carte ; si le rotor tourne avec un relais TX actif, **TX bloquée : le rotor tourne** apparaît en rouge.
