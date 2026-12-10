#!/usr/bin/env bash
# YA-ROT - AppImage (un solo file, gira su quasi tutte le distribuzioni Linux con glibc).
# L'AppImage e' in sola lettura: al primo avvio (e a ogni nuova versione) copia il programma in ~/YA-ROT e lo avvia da li',
# cosi' la cartella Dati resta accanto al programma come negli altri pacchetti. La copia si aggiorna scaricando il nuovo AppImage
# (file installato-da-pacchetto: niente aggiornamento automatico). (1.3.1, come installer/make-appimage.sh di YA-MS)
# Uso: make-appimage.sh <arch: x86_64|aarch64> <versione> <cartella YA-ROT estratta> <cartella di uscita>
set -euo pipefail
ARCH="$1"; VERSION="$2"; SRC="$3"; OUT="$4"
QUI="$(cd "$(dirname "$0")" && pwd)"; RADICE="$(cd "$QUI/../.." && pwd)"
A="$(mktemp -d)/YA-ROT.AppDir"
mkdir -p "$A/opt/YA-ROT" "$A/usr/share/icons/hicolor/256x256/apps"
cp -R "$SRC/." "$A/opt/YA-ROT/"
chmod 755 "$A/opt/YA-ROT/YA-ROT"
echo "$VERSION" > "$A/opt/YA-ROT/VERSIONE_PACCHETTO"
touch "$A/opt/YA-ROT/installato-da-pacchetto"
cp "$RADICE/assets/ya-rot-256.png" "$A/ya-rot.png"
cp "$RADICE/assets/ya-rot-256.png" "$A/usr/share/icons/hicolor/256x256/apps/ya-rot.png"
cat > "$A/ya-rot.desktop" <<'EOF'
[Desktop Entry]
Type=Application
Name=YA-ROT
Comment=Antenna rotator control with azimuthal map (IC8TEM)
Exec=AppRun
Icon=ya-rot
Terminal=false
Categories=HamRadio;Science;Engineering;
EOF
cat > "$A/AppRun" <<'EOF'
#!/bin/sh
# YA-ROT: copia il programma in ~/YA-ROT (solo la prima volta o con una versione nuova) e lo avvia.
HERE="$(dirname "$(readlink -f "$0")")"
DEST="$HOME/YA-ROT"
NEW="$(cat "$HERE/opt/YA-ROT/VERSIONE_PACCHETTO" 2>/dev/null)"
OLD="$(cat "$DEST/VERSIONE_PACCHETTO" 2>/dev/null)"
if [ ! -x "$DEST/YA-ROT" ] || [ "$NEW" != "$OLD" ]; then
  mkdir -p "$DEST"
  cp -R "$HERE/opt/YA-ROT/." "$DEST/"
  chmod +x "$DEST/YA-ROT"
fi
cd "$DEST" && exec "$DEST/YA-ROT" "$@"
EOF
chmod 755 "$A/AppRun"
T="$(mktemp -d)"
curl -fsSL -o "$T/appimagetool" "https://github.com/AppImage/appimagetool/releases/download/continuous/appimagetool-$(uname -m).AppImage"
chmod +x "$T/appimagetool"
mkdir -p "$OUT"
ARCH=$ARCH "$T/appimagetool" --appimage-extract-and-run "$A" "$OUT/YA-ROT-${VERSION}-${ARCH}.AppImage"
ls -la "$OUT/YA-ROT-${VERSION}-${ARCH}.AppImage"
