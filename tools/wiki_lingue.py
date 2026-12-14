#!/usr/bin/env python3
# YA-ROT - pagine del wiki nelle altre lingue: dai capitoli dell'aiuto (help/<lingua>/*.md) crea <Pagina>-<lingua>.md e
# Home-<lingua>.md nella cartella del wiki, con le stesse immagini delle pagine italiane. Uso: wiki_lingue.py <cartella del wiki>
import os, re, sys, glob
THANKS = {'en': '\n## Thanks\n\n- IU6PPX Cristian and IC8FAX Giacobbe for the idea and for asking for the program.\n- IK7FPV Giuseppe (Pino) and IK7IMK Nicola for the very first tests and for their help.\n- IU5HIU Simona for testing on Linux and for her help: thanks to her, YA-ROT got the self-refreshing serial port list, rotctld host and port in the first setup, the command-line options (--help, --version, --view-cfg, --force-setup), the warning when settings cannot be saved and the automatic test with real mouse clicks.\n', 'de': '\n## Dank\n\n- IU6PPX Cristian und IC8FAX Giacobbe für die Idee und den Wunsch nach dem Programm.\n- IK7FPV Giuseppe (Pino) und IK7IMK Nicola für die allerersten Tests und ihre Hilfe.\n- IU5HIU Simona für die Tests unter Linux und ihre Hilfe: dank ihr hat YA-ROT die sich selbst aktualisierende Liste der seriellen Ports, Host und Port von rotctld in der Ersteinrichtung, die Kommandozeilenoptionen (--help, --version, --view-cfg, --force-setup), die Warnung, wenn Einstellungen nicht gespeichert werden können, und den automatischen Test mit echten Mausklicks.\n', 'fr': "\n## Remerciements\n\n- IU6PPX Cristian et IC8FAX Giacobbe pour l'idée et la demande du programme.\n- IK7FPV Giuseppe (Pino) et IK7IMK Nicola pour les tout premiers tests et pour leur aide.\n- IU5HIU Simona pour les essais sous Linux et pour son aide : grâce à elle, YA-ROT a la liste des ports série qui se met à jour seule, l'hôte et le port rotctld dans la première configuration, les options de ligne de commande (--help, --version, --view-cfg, --force-setup), l'avertissement quand les réglages ne peuvent pas être enregistrés et le test automatique avec de vrais clics de souris.\n", 'es': '\n## Agradecimientos\n\n- IU6PPX Cristian y IC8FAX Giacobbe por la idea y la petición del programa.\n- IK7FPV Giuseppe (Pino) y IK7IMK Nicola por las primeras pruebas y por su ayuda.\n- IU5HIU Simona por las pruebas en Linux y por su ayuda: gracias a ella, YA-ROT tiene la lista de puertos serie que se actualiza sola, el host y el puerto de rotctld en la primera configuración, las opciones de línea de comandos (--help, --version, --view-cfg, --force-setup), el aviso cuando los ajustes no se pueden guardar y la prueba automática con clics reales del ratón.\n'}   # ringraziamenti (0.7.1)
dst = sys.argv[1]
root = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ORDER = ["Primo-avvio", "Strisce", "Mappa", "Zone", "Antenne", "Rotori", "Limiti-e-overlap", "Inseguimento", "Propagazione",
         "Altri-programmi", "Rele", "Memorie", "Beacon", "Aiuto", "CALL3.TXT", "Dati-e-file", "Installazione"]
NAMES = {"en": "English", "de": "Deutsch", "fr": "Français", "es": "Español", "pt": "Português"}
INTRO = {
    "en": "Antenna rotator control with an azimuthal map, by Costantino IC8TEM. Compact strips for small screens, clickable azimuth clock, up to 4 antennas on one rotator, pointing zones, Moon, Sun, satellites, AirScout and FT8 programs, KC2G and auroral oval, KMTronic/Modbus relay board, built-in help with PDF export, 37 languages.",
    "de": "Rotorsteuerung mit azimutaler Karte, von Costantino IC8TEM. Kompakte Leisten für kleine Bildschirme, anklickbare Azimut-Uhr, bis zu 4 Antennen an einem Rotor, Richtungszonen, Mond, Sonne, Satelliten, AirScout und FT8-Programme, KC2G und Polarlichtoval, Relaiskarte KMTronic/Modbus, eingebaute Hilfe mit PDF-Export, 37 Sprachen.",
    "fr": "Commande de rotor d'antenne avec carte azimutale, par Costantino IC8TEM. Bandeaux compacts pour petits écrans, horloge azimutale cliquable, jusqu'à 4 antennes sur un rotor, zones de pointage, Lune, Soleil, satellites, AirScout et programmes FT8, KC2G et ovale auroral, carte relais KMTronic/Modbus, aide intégrée exportable en PDF, 37 langues.",
    "es": "Control del rotor de antena con mapa azimutal, de Costantino IC8TEM. Barras compactas para pantallas pequeñas, reloj azimutal pulsable, hasta 4 antenas en un rotor, zonas de apuntamiento, Luna, Sol, satélites, AirScout y programas FT8, KC2G y óvalo auroral, placa de relés KMTronic/Modbus, ayuda integrada exportable a PDF, 37 idiomas.",
}
DL = {"en": "Download", "de": "Herunterladen", "fr": "Télécharger", "es": "Descargar"}
langs = sorted(d for d in os.listdir(os.path.join(root, "help")) if os.path.isdir(os.path.join(root, "help", d)))
def images(page):
    p = os.path.join(root, "wiki", page + ".md")
    return [l.strip() for l in open(p, encoding="utf-8")] if os.path.exists(p) else []
for lang in langs:
    titles = []
    for page in ORDER:
        src = os.path.join(root, "help", lang, page + ".md")
        if not os.path.exists(src): continue
        lines = open(src, encoding="utf-8").read().split("\n")
        title = next((l[2:].strip() for l in lines if l.startswith("# ")), page)
        titles.append((page, title))
        imgs = [l for l in images(page) if l.startswith("![")]
        out = []
        for i, l in enumerate(lines):
            out.append(l)
            if l.startswith("# ") and imgs: out += [""] + imgs[:1]
        rest = imgs[1:]
        if rest: out += [""] + rest
        out += ["", f"[[Home|Home-{lang}]] · 🇮🇹 [[Italiano|{page}]]"]
        open(os.path.join(dst, f"{page}-{lang}.md"), "w", encoding="utf-8").write("\n".join(out) + "\n")
    home = [f"# YA-ROT ({NAMES.get(lang, lang)})", "", '<img src="immagini/ya-rot.png" width="64" align="right">', "", INTRO.get(lang, INTRO["en"]), "",
            "![](immagini/06-striscia-orizzontale.png)", "", "![](immagini/01-mappa-continentale.png)", ""]
    home += [f"{i + 1}. [[{t}|{p}-{lang}]]" for i, (p, t) in enumerate(titles)]
    home += THANKS.get(lang, THANKS["en"]).split("\n")
    home += ["", "📄 PDF: [Raspberry Pi server](https://github.com/ic8tem/YA-ROT/raw/main/docs/YA-ROT-Raspberry-server.pdf) · [Arduino / ESP32](https://github.com/ic8tem/YA-ROT/raw/main/docs/YA-ROT-Arduino-ESP32.pdf) (🇮🇹)"]
    home += ["", f"⬇️ [{DL.get(lang, DL['en'])}](https://github.com/ic8tem/YA-ROT/releases/latest) · 🇮🇹 [[Italiano|Home]]"]
    open(os.path.join(dst, f"Home-{lang}.md"), "w", encoding="utf-8").write("\n".join(home) + "\n")
print("lingue del wiki:", ", ".join(langs))
