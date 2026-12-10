#!/bin/sh
# YA-ROT - installazione per Linux dal tar.gz nella cartella personale ~/YA-ROT (programma e cartella Dati insieme),
# con la voce nel menu delle applicazioni. Il tar.gz si puo' anche usare senza installare: ./YA-ROT dalla cartella estratta.
# (1.3.1, come installer/linux-install.sh di YA-MS)
set -e
SRC="$(cd "$(dirname "$0")" && pwd)"
DEST="$HOME/YA-ROT"
echo "Installo YA-ROT in $DEST"
mkdir -p "$DEST"
# copia tutto; i file creati dal programma (Dati/config.ini, modelli, registri) restano
cp -R "$SRC/." "$DEST/"
rm -f "$DEST/installa.sh"
chmod +x "$DEST/YA-ROT"
mkdir -p "$HOME/.local/share/applications" "$HOME/.local/share/icons/hicolor/256x256/apps"
cp "$DEST/ya-rot.png" "$HOME/.local/share/icons/hicolor/256x256/apps/ya-rot.png"
cat > "$HOME/.local/share/applications/ya-rot.desktop" <<DESK
[Desktop Entry]
Type=Application
Name=YA-ROT
Comment=Antenna rotator control with azimuthal map (IC8TEM)
Comment[it]=Controllo del rotore d'antenna con mappa azimutale (IC8TEM)
Exec="$DEST/YA-ROT"
Path=$DEST
Icon=ya-rot
Terminal=false
Categories=HamRadio;Science;Engineering;
DESK
command -v update-desktop-database >/dev/null 2>&1 && update-desktop-database "$HOME/.local/share/applications" || true
echo "Fatto. Avvia YA-ROT dal menu delle applicazioni oppure con: $DEST/YA-ROT"
