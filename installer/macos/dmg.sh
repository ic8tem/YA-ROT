#!/bin/bash
# YA-ROT - immagine .dmg per macOS da un pacchetto zip gia' compilato (chiamato da .github/workflows/build.yml, su macOS).
# Uso: dmg.sh <cartella YA-ROT estratta> <versione> <nome: mac-apple-silicon|mac-intel> <cartella di uscita>
# 1.3.1 (elenco di YA-MS): oltre al .dmg, YA-ROT-<versione>-<nome>-app.zip con la stessa cartella YA-ROT (YA-ROT.app + Dati)
# da estrarre dove si vuole.
# Dentro il .dmg c'e' la cartella "YA-ROT" (da trascinare in Applicazioni) con YA-ROT.app e, accanto, Dati/ e i documenti:
# impostazioni e modelli restano accanto al programma come negli zip (niente Library/Application Support, scelta di IC8TEM);
# il programma trova Dati/ accanto a YA-ROT.app (src/UI/AppPaths.cs). Firma ad hoc (nessun certificato Apple):
# la prima volta si apre con tasto destro > Apri.
set -e
SRC="$1"; VER="$2"; NOME="$3"; OUT="$4"
QUI="$(cd "$(dirname "$0")" && pwd)"; RADICE="$(cd "$QUI/../.." && pwd)"
W=$(mktemp -d); C="$W/YA-ROT"; A="$C/YA-ROT.app/Contents"
mkdir -p "$A/MacOS" "$A/Resources"
# eseguibile e librerie dentro il pacchetto .app, dati e documenti accanto
cp -a "$SRC/YA-ROT" "$A/MacOS/"; cp -a "$SRC/lib" "$A/MacOS/" 2>/dev/null || true
for f in "$SRC"/*; do b=$(basename "$f"); case "$b" in YA-ROT|lib) ;; *) cp -a "$f" "$C/";; esac; done
touch "$C/installato-da-pacchetto"
# icona .icns dal PNG 1024
I="$(mktemp -d)/ya-rot.iconset"; mkdir -p "$I"   # 1.10.3: fuori da $W, prima finiva dentro il .dmg (prove-mac del 03/12/2026)
for s in 16 32 128 256 512; do
  sips -z $s $s "$RADICE/assets/ya-rot-1024.png" --out "$I/icon_${s}x${s}.png" >/dev/null
  d=$((s*2)); sips -z $d $d "$RADICE/assets/ya-rot-1024.png" --out "$I/icon_${s}x${s}@2x.png" >/dev/null
done
iconutil -c icns "$I" -o "$A/Resources/ya-rot.icns"
cat > "$A/Info.plist" <<EOP
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0"><dict>
<key>CFBundleName</key><string>YA-ROT</string>
<key>CFBundleDisplayName</key><string>YA-ROT</string>
<key>CFBundleIdentifier</key><string>com.github.ic8tem.ya-rot</string>
<key>CFBundleVersion</key><string>$VER</string>
<key>CFBundleShortVersionString</key><string>$VER</string>
<key>CFBundleExecutable</key><string>YA-ROT</string>
<key>CFBundleIconFile</key><string>ya-rot</string>
<key>CFBundlePackageType</key><string>APPL</string>
<key>NSHighResolutionCapable</key><true/>
<key>LSMinimumSystemVersion</key><string>10.15</string>
<key>NSLocalNetworkUsageDescription</key><string>YA-ROT can talk to programs and rotators on your local network (UDP).</string>
</dict></plist>
EOP
chmod +x "$A/MacOS/YA-ROT"
codesign --force --deep -s - "$C/YA-ROT.app"
ln -s /Applications "$W/Applicazioni - Applications"
cat > "$W/LEGGIMI - README.txt" <<EOT
YA-ROT $VER

IT: trascina la cartella YA-ROT in Applicazioni. Al primo avvio: tasto destro su YA-ROT.app > Apri > Apri
(il programma non e' firmato da Apple). Impostazioni e modelli restano nella cartella YA-ROT/Dati.

EN: drag the YA-ROT folder to Applications. First launch: right-click YA-ROT.app > Open > Open
(the app is not signed by Apple). Settings and models stay in the YA-ROT/Dati folder.
EOT
mkdir -p "$OUT"
# dimensione esplicita: con il calcolo automatico hdiutil a volte si ferma con "No space left on device"
SZ=$(du -sm "$W" | cut -f1)
hdiutil create -volname "YA-ROT $VER" -srcfolder "$W" -ov -format UDZO -size $((SZ * 2 + 60))m "$OUT/YA-ROT-$VER-$NOME.dmg"
(cd "$W" && ditto -c -k --keepParent "YA-ROT" "$OUT/YA-ROT-$VER-$NOME-app.zip")
ls -l "$OUT"
