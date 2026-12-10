# Installation

Lade das passende Paket von der Releases-Seite (github.com/ic8tem/YA-ROT/releases).

| System | Was laden |
|---|---|
| Windows 10/11 | `YA-ROT-<Version>-windows-x64-setup.exe` oder das `-portatile`-Zip |
| Windows 7 SP1, 8, 8.1 | `-windows7-x64-setup.exe` oder `-windows7-x86-setup.exe` |
| Mac Apple Silicon / Intel | `-mac-apple-silicon.dmg` / `-mac-intel.dmg` |
| Debian, Ubuntu, Mint | `ya-rot_<Version>_amd64.deb` |
| Fedora, openSUSE | `.x86_64.rpm` |
| Arch, Manjaro | `.pkg.tar.zst` |
| Jedes Linux | `.AppImage` oder `-linux-x64.tar.gz` |
| Raspberry Pi | `_arm64.deb` (64 Bit) oder `_armhf.deb` (32 Bit) |

- **Windows**: der Installer legt das Programm in `C:\YA-ROT` ab und braucht keine Administratorrechte.
- **Mac**: den Ordner YA-ROT nach Programme ziehen; beim ersten Start Rechtsklick auf YA-ROT.app › Öffnen, da das Programm nicht von Apple signiert ist.
- **Linux**: die Pakete installieren nach `/opt/YA-ROT` mit Menüeintrag. Für den seriellen Port den Benutzer zur Gruppe `dialout` hinzufügen: `sudo usermod -aG dialout $USER`

## Automatische Aktualisierung

YA-ROT sucht alle 5 Minuten nach einer neuen Version. Nach der Installation schließt es sich und startet von selbst neu (Windows, Linux und Mac); es wartet, bis die alte Kopie fertig ist, Parken inklusive.

## Befehlszeilenparameter

Zum Beispiel im Terminal: `YA-ROT --help`.

- `--help`, `-h`: Liste der Parameter
- `--version`, `-v`: nur die Version
- `--view-cfg`: wo Einstellungen, Logs und Datendateien liegen, Rotor und gefundene serielle Ports
- `--force-setup`: Ersteinrichtung beim Start erneut öffnen (Einstellungen bleiben und sind vorausgefüllt)
- `--instance N`, `-i N`: Instanz Nummer N mit eigenen Einstellungen und UDP-Ports

Unter Windows erscheint der Text im Eingabeaufforderungsfenster, aus dem das Programm gestartet wird. Die Ersteinrichtung lässt sich auch unter Einstellungen › Station › «Ersteinrichtung wiederholen…» wiederholen.
