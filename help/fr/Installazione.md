# Installation

Téléchargez le bon paquet sur la page Releases (github.com/ic8tem/YA-ROT/releases).

| Système | Quoi télécharger |
|---|---|
| Windows 10/11 | `YA-ROT-<version>-windows-x64-setup.exe`, ou le zip `-portatile` |
| Windows 7 SP1, 8, 8.1 | `-windows7-x64-setup.exe` ou `-windows7-x86-setup.exe` |
| Mac Apple Silicon / Intel | `-mac-apple-silicon.dmg` / `-mac-intel.dmg` |
| Debian, Ubuntu, Mint | `ya-rot_<version>_amd64.deb` |
| Fedora, openSUSE | `.x86_64.rpm` |
| Arch, Manjaro | `.pkg.tar.zst` |
| Tout Linux | `.AppImage` ou `-linux-x64.tar.gz` |
| Raspberry Pi | `_arm64.deb` (64 bits) ou `_armhf.deb` (32 bits) |

- **Windows** : l'installateur place le programme dans `C:\YA-ROT` sans droits d'administrateur.
- **Mac** : glissez le dossier YA-ROT dans Applications ; au premier démarrage clic droit sur YA-ROT.app › Ouvrir, car le programme n'est pas signé par Apple.
- **Linux** : les paquets s'installent dans `/opt/YA-ROT` avec une entrée de menu. Pour le port série, ajoutez votre utilisateur au groupe `dialout` : `sudo usermod -aG dialout $USER`

## Mise à jour automatique

YA-ROT cherche une nouvelle version toutes les 5 minutes. Après l'installation, il se ferme et se rouvre tout seul (Windows, Linux et Mac), en attendant que l'ancienne copie ait terminé, parking compris.
