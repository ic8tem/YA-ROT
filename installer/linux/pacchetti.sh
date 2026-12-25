#!/bin/bash
# YA-ROT - pacchetti .deb e .rpm da un pacchetto zip gia' compilato (chiamato da .github/workflows/build.yml).
# Uso: pacchetti.sh <cartella YA-ROT estratta> <versione> <arch deb: amd64|arm64|armhf> <arch rpm: x86_64|aarch64|armv7hl> <cartella di uscita>
# Installazione in /opt/YA-ROT; Dati/ resta scrivibile per tutti (impostazioni e modelli accanto al programma, niente cartelle
# nascoste nella home: scelta di IC8TEM). Il file installato-da-pacchetto spegne l'aggiornamento automatico (si aggiorna con apt/dnf).
set -e
SRC="$1"; VER="$2"; DEB="$3"; RPM="$4"; OUT="$5"
QUI="$(cd "$(dirname "$0")" && pwd)"; RADICE="$(cd "$QUI/../.." && pwd)"
R=$(mktemp -d); chmod 755 "$R"
mkdir -p "$R/opt" "$R/usr/bin" "$R/usr/share/applications" "$R/usr/share/icons/hicolor/256x256/apps" "$R/usr/share/icons/hicolor/512x512/apps"
cp -a "$SRC" "$R/opt/YA-ROT"
touch "$R/opt/YA-ROT/installato-da-pacchetto"
ln -s /opt/YA-ROT/YA-ROT "$R/usr/bin/ya-rot"
cp "$QUI/ya-rot.desktop" "$R/usr/share/applications/"
cp "$RADICE/assets/ya-rot-256.png" "$R/usr/share/icons/hicolor/256x256/apps/ya-rot.png"
cp "$RADICE/assets/ya-rot-512.png" "$R/usr/share/icons/hicolor/512x512/apps/ya-rot.png"
POST='#!/bin/sh
mkdir -p /opt/YA-ROT/Dati && chmod -R a+rwX /opt/YA-ROT/Dati
command -v update-desktop-database >/dev/null 2>&1 && update-desktop-database -q /usr/share/applications || true
exit 0'
# --- .deb
D=$(mktemp -d); chmod 755 "$D"; cp -a "$R/." "$D/"; mkdir -p "$D/DEBIAN"
KB=$(du -sk "$D" | cut -f1)
cat > "$D/DEBIAN/control" <<EOC
Package: ya-rot
Version: $VER
Section: hamradio
Priority: optional
Architecture: $DEB
Installed-Size: $KB
Depends: libc6, libfontconfig1, libice6, libsm6, libx11-6
Maintainer: Costantino Cerrotta IC8TEM <noreply@github.com>
Homepage: https://github.com/ic8tem/YA-ROT
Description: YA-ROT - antenna rotator control with azimuthal map
 Controllo del rotore d'antenna con mappa azimutale, a cura di Costantino IC8TEM.
 Self-contained: .NET is included.
EOC
printf '%s\n' "$POST" > "$D/DEBIAN/postinst"; chmod 755 "$D/DEBIAN/postinst"
mkdir -p "$OUT"
dpkg-deb --root-owner-group -Zxz --build "$D" "$OUT/ya-rot_${VER}_${DEB}.deb"
# --- .rpm
# librerie richieste con il nome della libreria, uguale in Fedora e openSUSE (i nomi dei pacchetti sono diversi)
# libssl.so.3: .NET 8 non usa OpenSSL 4, che in Fedora 45 e' quello predefinito (senza, il programma si chiude)
if [ "$RPM" = armv7hl ]; then LIB=""; else LIB="()(64bit)"; fi
T=$(mktemp -d); mkdir -p "$T"/{BUILD,RPMS,SOURCES,SPECS,SRPMS,BUILDROOT}
cat > "$T/SPECS/ya-rot.spec" <<EOS
Name: ya-rot
Version: $VER
Release: 1
Summary: YA-ROT - antenna rotator control with azimuthal map
License: GPL-3.0
URL: https://github.com/ic8tem/YA-ROT
AutoReqProv: no
Requires: fontconfig, libICE.so.6${LIB}, libSM.so.6${LIB}, libX11.so.6${LIB}, libssl.so.3${LIB}
%description
Controllo del rotore d'antenna con mappa azimutale, a cura di Costantino IC8TEM. Self-contained: .NET is included.
%global __os_install_post %{nil}
%global debug_package %{nil}
%install
cp -a $R/. %{buildroot}/
%post
$(printf '%s\n' "$POST" | sed 1d)
%files
/opt/YA-ROT
/usr/bin/ya-rot
/usr/share/applications/ya-rot.desktop
/usr/share/icons/hicolor/256x256/apps/ya-rot.png
/usr/share/icons/hicolor/512x512/apps/ya-rot.png
EOS
rpmbuild --define "_topdir $T" --target "$RPM" -bb "$T/SPECS/ya-rot.spec" >/dev/null
# 1.3.1: nome come in YA-MS (ya-rot-<versione>.<arch>.rpm, senza il "-1" del rilascio)
cp "$T"/RPMS/*/*.rpm "$OUT/ya-rot-${VER}.${RPM}.rpm"
ls -l "$OUT"
