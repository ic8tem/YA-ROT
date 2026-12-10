#!/usr/bin/env bash
# YA-ROT - pacchetto Slackware (.txz), ricavato dal .deb della stessa architettura: stessi file (/opt/YA-ROT, /usr/bin/ya-rot,
# voce di menu e icone). Si installa da root con: installpkg ya-rot-<versione>-<arch>-1_ic8tem.txz
# (1.3.1, come installer/make-txz.sh di YA-MS)
# Uso: make-txz.sh <arch: x86_64|aarch64> <versione> <file .deb> <cartella di uscita>
set -euo pipefail
ARCH="$1"; VERSION="$2"; DEB="$3"; OUT="$4"
T="$(mktemp -d)"
dpkg-deb -x "$DEB" "$T"
mkdir -p "$T/install"
cat > "$T/install/slack-desc" <<'EOF'
      |-----handy-ruler------------------------------------------------------|
ya-rot: ya-rot (controllo del rotore con mappa azimutale)
ya-rot:
ya-rot: YA-ROT - controllo del rotore con mappa azimutale: Prosistel,
ya-rot: GS-232, SPID, EasyComm, Hamlib; Luna, Sole, satelliti, AirScout.
ya-rot: Impostazioni e modelli in /opt/YA-ROT/Dati.
ya-rot: A cura di Costantino Cerrotta IC8TEM.
ya-rot:
ya-rot: https://github.com/ic8tem/YA-ROT
ya-rot:
ya-rot:
ya-rot:
EOF
cat > "$T/install/doinst.sh" <<'EOF'
mkdir -p opt/YA-ROT/Dati && chmod -R a+rwX opt/YA-ROT/Dati
if [ -x /usr/bin/update-desktop-database ]; then /usr/bin/update-desktop-database -q usr/share/applications >/dev/null 2>&1; fi
if [ -x /usr/bin/gtk-update-icon-cache ]; then /usr/bin/gtk-update-icon-cache -q usr/share/icons/hicolor >/dev/null 2>&1; fi
EOF
SV="${VERSION//-/_}"
mkdir -p "$OUT"
tar -C "$T" --owner=0 --group=0 -cJf "$OUT/ya-rot-${SV}-${ARCH}-1_ic8tem.txz" install opt usr
ls -la "$OUT/ya-rot-${SV}-${ARCH}-1_ic8tem.txz"
