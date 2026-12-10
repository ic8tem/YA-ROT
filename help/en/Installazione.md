# Installation

Download the right package from the Releases page (github.com/ic8tem/YA-ROT/releases).

| System | What to download |
|---|---|
| Windows 10/11 | `YA-ROT-<version>-windows-x64-setup.exe`, or the `-portatile` zip |
| Windows 7 SP1, 8, 8.1 | `-windows7-x64-setup.exe` or `-windows7-x86-setup.exe` |
| Mac Apple Silicon / Intel | `-mac-apple-silicon.dmg` / `-mac-intel.dmg` |
| Debian, Ubuntu, Mint | `ya-rot_<version>_amd64.deb` |
| Fedora, openSUSE | `.x86_64.rpm` |
| Arch, Manjaro | `.pkg.tar.zst` |
| Any Linux | `.AppImage` or `-linux-x64.tar.gz` |
| Raspberry Pi | `_arm64.deb` (64 bit) or `_armhf.deb` (32 bit) |

- **Windows**: the installer puts the program in `C:\YA-ROT` and does not ask for administrator rights.
- **Mac**: drag the YA-ROT folder to Applications. On first start right-click YA-ROT.app › Open, because the program is not signed by Apple.
- **Linux**: the packages install to `/opt/YA-ROT` with a menu entry. To use the serial port add your user to the `dialout` group: `sudo usermod -aG dialout $USER`

## Building from source
You need the .NET 8 SDK.
- Windows: `compila.bat`, or `avvia.bat` which builds on first start. For Windows 7: `compila_win7.bat`.
- Linux, Raspberry, Mac: `./compila.sh`.

## Automatic update

YA-ROT checks for a new version every 5 minutes. After installing it closes and reopens by itself (Windows, Linux and Mac), waiting for the old copy to finish, parking included.

## Command-line options

Run for example from a terminal: `YA-ROT --help`.

- `--help`, `-h`: list of options
- `--version`, `-v`: version only
- `--view-cfg`: where settings, logs and data files are, rotator and serial ports found
- `--force-setup`: reopen the first setup at start (settings are kept and pre-filled)
- `--instance N`, `-i N`: instance number N, with its own settings and UDP ports

On Windows the text appears in the command prompt window the program is started from. The first setup can also be redone from Settings › Station › «Redo the first setup…».
