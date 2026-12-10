# Premier démarrage

À la première ouverture, YA-ROT demande les données de la station :

1. Saisissez votre **locator** : 6 caractères suffisent, mais vous pouvez en saisir jusqu'à 10 (par exemple `JN70CN83CL`, précision d'environ 20 m). Avec 10 caractères, les directions sont assez précises pour pointer une parabole ; azimut et distance s'affichent au dixième.
2. Le programme lit aussitôt l'**altitude du sol** à votre QTH dans le **Copernicus DEM GLO-90** et l'affiche, par exemple «23 m au-dessus du niveau de la mer».
3. Saisissez la **hauteur de l'antenne au-dessus du sol**. La hauteur au-dessus de la mer (sol plus antenne) sert pour la Lune et les satellites ; la hauteur au-dessus du sol sert pour l'horizon du terrain.
4. Appuyez sur **Terminé**. Tout se modifie ensuite dans **Paramètres › Station**, où se trouvent aussi le thème et la langue.

Puis, dans **Paramètres › Rotor**, choisissez le protocole et le port COM (voir Rotors) et appuyez sur **Connecter** en haut.

Au premier démarrage, le programme télécharge aussi quelques données : côtes et frontières (Natural Earth), éléments képlériens et fréquences des satellites. Ensuite il fonctionne aussi hors ligne. Le CALL3.TXT ne se télécharge que lorsque vous appuyez sur **Mettre à jour**.

## La fenêtre
- **En haut** : le rotor connecté, carte continentale ou monde, Connecter/Déconnecter, Paramètres et **?** (aide).
- **À gauche** : la carte.
- **À droite**, de haut en bas : **Antenne** (azimut et élévation lus, champ de saisie, STOP, ±10°, Parking), **Lobe de l'antenne**, **Chercher une station**, **Poursuite**, **Depuis d'autres programmes**, **Zones** et **Relais**, **Soleil et Lune**.
- **En bas** : l'heure UTC, les écoutes UDP actives et le dernier message.

## Carte et fenêtre latérale

Après les premiers réglages, la fenêtre avec la carte s'ouvre ; YA-ROT demande ensuite s'il faut ajouter la fenêtre ancrée sur le côté de l'écran (verticale ou horizontale) et si elle doit pouvoir se déplacer librement. Modifiable à tout moment dans Réglages › Vues et modules.
