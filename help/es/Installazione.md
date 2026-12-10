# Instalación

Descarga el paquete adecuado de la página Releases (github.com/ic8tem/YA-ROT/releases).

| Sistema | Qué descargar |
|---|---|
| Windows 10/11 | `YA-ROT-<versión>-windows-x64-setup.exe`, o el zip `-portatile` |
| Windows 7 SP1, 8, 8.1 | `-windows7-x64-setup.exe` o `-windows7-x86-setup.exe` |
| Mac Apple Silicon / Intel | `-mac-apple-silicon.dmg` / `-mac-intel.dmg` |
| Debian, Ubuntu, Mint | `ya-rot_<versión>_amd64.deb` |
| Fedora, openSUSE | `.x86_64.rpm` |
| Arch, Manjaro | `.pkg.tar.zst` |
| Cualquier Linux | `.AppImage` o `-linux-x64.tar.gz` |
| Raspberry Pi | `_arm64.deb` (64 bits) o `_armhf.deb` (32 bits) |

- **Windows**: el instalador pone el programa en `C:\YA-ROT` sin pedir derechos de administrador.
- **Mac**: arrastra la carpeta YA-ROT a Aplicaciones; la primera vez clic derecho en YA-ROT.app › Abrir, porque el programa no está firmado por Apple.
- **Linux**: los paquetes instalan en `/opt/YA-ROT` con entrada en el menú. Para el puerto serie añade tu usuario al grupo `dialout`: `sudo usermod -aG dialout $USER`

## Actualización automática

YA-ROT busca una versión nueva cada 5 minutos. Tras la instalación se cierra y se vuelve a abrir solo (Windows, Linux y Mac), esperando a que la copia antigua termine, aparcamiento incluido.

## Parámetros de línea de comandos

Por ejemplo desde un terminal: `YA-ROT --help`.

- `--help`, `-h`: lista de parámetros
- `--version`, `-v`: solo la versión
- `--view-cfg`: dónde están ajustes, logs y archivos de datos, rotor y puertos serie encontrados
- `--force-setup`: vuelve a abrir la configuración inicial al arrancar (los ajustes se conservan y aparecen rellenados)
- `--instance N`, `-i N`: instancia número N, con sus ajustes y puertos UDP

En Windows el texto aparece en la ventana del símbolo del sistema desde la que se lanza el programa. La configuración inicial también se repite en Ajustes › Estación › «Repetir la configuración inicial…».
