# Autres programmes : AirScout, FT8, logs

| Programme | Port | Rôle |
|---|---|---|
| **AirScout** | UDP 9872 | suit les avions pour l'aircraft scatter, même **sans rotor d'élévation** |
| **Win-Test** (et AirScout en mode Win-Test) | UDP 9871 | SETAZIMUTH |
| **PstRotator UDP** (logs, trackers, SatDump…) | UDP 12000 | `<PST><AZIMUTH>…</AZIMUTH></PST>`, ELEVATION, STOP, QRA ; répond à AZ? et EL? sur le port 12001 |
| **N1MM Logger+** | UDP 12040 | messages du rotor (goazi, stop) |
| **WSJT-X, JTDX, MSHV** | UDP 2237 (désactivé par défaut) | DX Call, DX Grid et fréquence du message Status |
| **WSJT-X, JTDX, NBMODES-IC8TEM, MSHV** | fichiers d'état | `wsjtx_status.txt` et `mshv_status.txt` |

## AirScout
Dans AirScout, **Options › Track** : choisissez la sortie UDP **«AirScout»** (port 9872) ou **«Win-Test»** (9871) et activez le suivi. AirScout envoie aussi l'azimut seul : YA-ROT suit l'avion même sans module d'élévation.

## Programmes FT8
Un double clic sur un décodage dans WSJT-X, JTDX, NBMODES-IC8TEM ou MSHV écrit l'indicatif et le locator du DX dans le fichier d'état. YA-ROT le lit chaque seconde, montre la station en vert et, avec **«Tourner vers la station choisie»**, tourne l'antenne en respectant secteurs interdits et débattement. Sans locator, il le cherche dans le CALL3.TXT. La fréquence commande les **relais de bande**. Pour **MSHV**, ajoutez le dossier de son `mshv_status.txt` dans les paramètres.

L'écoute UDP sur le port 2237 est désactivée par défaut ; une adresse multicast comme 224.0.0.1 permet de partager le port. Avec **«Accepter les commandes»** désactivé, YA-ROT affiche ce qui arrive sans bouger l'antenne.

## Contrôle externe rotctld (Hamlib)

YA-ROT sert de serveur rotctld sur le port TCP 4533 (Réglages › UDP et FT8) : Gpredict, rotctl -m 2, SatDump, Log4OM, CQRLOG et les autres programmes Hamlib lisent la position et commandent le rotor, quel qu'il soit. Dans Gpredict : Edit › Preferences › Interfaces › Rotators, hôte localhost, port 4533. Commandes : p, P az el, S, K, M, _, \dump_state. Par défaut seulement depuis ce PC ; une option ouvre au réseau local. Si le rotor est lui-même un rotctld sur le port 4533 de ce PC, YA-ROT utilise 4534.
