# YA-ROT - guide PDF per Raspberry Pi e Arduino/ESP32 (0.7.6). Uso: python3 tools/doc/genera_pdf.py docs/
import sys, os, datetime
from reportlab.lib.pagesizes import A4
from reportlab.lib.units import mm
from reportlab.lib import colors
from reportlab.lib.styles import ParagraphStyle
from reportlab.platypus import SimpleDocTemplate, Paragraph, Spacer, Table, TableStyle, Preformatted, KeepTogether
from reportlab.pdfbase import pdfmetrics
from reportlab.pdfbase.ttfonts import TTFont

FD = "/usr/share/fonts/truetype/dejavu/"
pdfmetrics.registerFont(TTFont("DV", FD + "DejaVuSans.ttf"))
pdfmetrics.registerFont(TTFont("DVB", FD + "DejaVuSans-Bold.ttf"))
pdfmetrics.registerFont(TTFont("DVI", FD + "DejaVuSans-Oblique.ttf"))
pdfmetrics.registerFont(TTFont("DVM", FD + "DejaVuSansMono.ttf"))
from reportlab.pdfbase.pdfmetrics import registerFontFamily
registerFontFamily("DV", normal="DV", bold="DVB", italic="DVI", boldItalic="DVB")

BLU = colors.HexColor("#1F5FAF"); GRIGIO = colors.HexColor("#555555"); FONDO = colors.HexColor("#EEF3FA")
st = {
    "t": ParagraphStyle("t", fontName="DVB", fontSize=20, leading=24, textColor=BLU, spaceAfter=4),
    "st": ParagraphStyle("st", fontName="DV", fontSize=11, leading=15, textColor=GRIGIO, spaceAfter=10),
    "h1": ParagraphStyle("h1", fontName="DVB", fontSize=14, leading=18, textColor=BLU, spaceBefore=12, spaceAfter=5),
    "h2": ParagraphStyle("h2", fontName="DVB", fontSize=11.5, leading=15, spaceBefore=8, spaceAfter=3),
    "p": ParagraphStyle("p", fontName="DV", fontSize=10.5, leading=14.5, spaceAfter=5),
    "li": ParagraphStyle("li", fontName="DV", fontSize=10.5, leading=14.5, leftIndent=12, bulletIndent=2, spaceAfter=2),
    "code": ParagraphStyle("code", fontName="DVM", fontSize=8.8, leading=11.5, backColor=FONDO, borderPadding=5, leftIndent=4, rightIndent=4, spaceBefore=3, spaceAfter=8),
    "note": ParagraphStyle("note", fontName="DVI", fontSize=9.5, leading=13, textColor=GRIGIO, spaceAfter=5),
    "cell": ParagraphStyle("cell", fontName="DV", fontSize=9.2, leading=12),
    "cellb": ParagraphStyle("cellb", fontName="DVB", fontSize=9.2, leading=12),
}
def P(t, s="p"): return Paragraph(t, st[s])
def L(items): return [Paragraph(i, st["li"], bulletText="•") for i in items]
def C(t): return Preformatted(t.strip("\n"), st["code"])
def T(rows, widths):
    data = [[Paragraph(c, st["cellb" if r == 0 else "cell"]) for c in row] for r, row in enumerate(rows)]
    t = Table(data, colWidths=[w * mm for w in widths], repeatRows=1)
    t.setStyle(TableStyle([("BACKGROUND", (0, 0), (-1, 0), FONDO), ("GRID", (0, 0), (-1, -1), 0.4, colors.HexColor("#B8C4D6")),
                           ("VALIGN", (0, 0), (-1, -1), "TOP"), ("LEFTPADDING", (0, 0), (-1, -1), 4), ("RIGHTPADDING", (0, 0), (-1, -1), 4)]))
    return t

def build(path, title, sub, story):
    def page(c, d):
        c.saveState(); c.setFont("DV", 8); c.setFillColor(GRIGIO)
        c.drawString(20 * mm, 12 * mm, f"YA-ROT · {title} · IC8TEM")
        c.drawRightString(190 * mm, 12 * mm, f"pagina {d.page}")
        c.restoreState()
    doc = SimpleDocTemplate(path, pagesize=A4, leftMargin=20 * mm, rightMargin=20 * mm, topMargin=18 * mm, bottomMargin=20 * mm,
                            title=f"YA-ROT – {title}", author="Costantino IC8TEM", subject=sub)
    doc.build([P(title, "t"), P(sub, "st")] + story, onFirstPage=page, onLaterPages=page)

OGGI = datetime.date.today().strftime("%d/%m/%Y")

# ======================================================================== Raspberry
rpi = []
rpi += [P("Questa guida spiega come mettere un <b>Raspberry Pi</b> (o un piccolo PC Linux) accanto ai rotori, sempre acceso, e comandarli dai PC della stazione, dal telefono e, con le dovute cautele, da internet. Vale per YA-ROT 0.7.6 e successive.", "p")]
rpi += [P("1. Lo schema", "h1"), C("""
 rotori ──(RS-232/USB/TCP)── Raspberry Pi  «YA-ROT --server»
                               │  rotctld 4533 (principale), 4534…4536 (rotori in più)
                               │  UDP 12000 (PstRotator) · 12040 (N1MM) · 9871/9872
                               │  pagina web 8073 (password facoltativa)
        ┌──────────────────────┼──────────────────────┐
  PC della stazione       PC del contest          telefono / tablet
  YA-ROT, protocollo      N1MM, Log4OM,           browser
  «rotctld (Hamlib        Gpredict, rotctl        http://ip-del-raspberry:8073/
  in rete)» → ip:4533     (Hamlib «NET rotctl»)
""")]
rpi += [P("2. Due modi di usare il Raspberry", "h1"),
        T([["Modo", "Cosa gira sul Raspberry", "Pregi", "Limiti"],
           ["A · YA-ROT senza finestre (consigliato)", "<font name='DVM'>YA-ROT --server</font>, servizio systemd", "Più rotori, scostamenti, sicurezza (rotore fermo, tempo massimo), Prosistel secondo il documento ufficiale, pagina web con password, un rotctld per rotore", "Serve configurare YA-ROT una volta (con le finestre via VNC o copiando le impostazioni da un PC)"],
           ["B · Solo Hamlib", "<font name='DVM'>rotctld -m &lt;modello&gt; -r /dev/ttyUSB0 -t 4533</font>", "Minimo, stabile, nessuna configurazione grafica", "Un rotore per processo; niente sicurezza né pagina web lato server"]],
          [38, 42, 50, 40])]
rpi += [P("3. Cosa serve", "h1")] + L([
    "Raspberry Pi 3, 4 o 5 (o Zero 2 W) con Raspberry Pi OS a 64 bit (Bookworm o successivo); alimentatore stabile e scheda microSD di qualità.",
    "Un adattatore USB-seriale per ogni controllore (FTDI o CH340), oppure il controllore già in rete (kit Ethernet Prosistel, ARCO microHAM in LAN, interfacce ESP32).",
    "Rete cablata se possibile: il Raspberry resta vicino alla torre, il Wi-Fi può soffrire con i trasmettitori accesi.",
    "Per l'uso da fuori casa: una VPN (WireGuard o Tailscale) oppure la password della pagina web."])
rpi += [P("4. Installazione di YA-ROT (modo A)", "h1"),
        P("Dalla pagina delle release di YA-ROT scarica il pacchetto per Raspberry (.deb arm64, oppure l'archivio «raspberry-pi-64bit»). Con il pacchetto il programma va in <font name='DVM'>/opt/YA-ROT</font>:"),
        C("""
sudo apt install ./ya-rot_0.7.6_arm64.deb
sudo usermod -aG dialout $USER   # porte seriali; poi esci e rientra
YA-ROT --view-cfg                # impostazioni, registri, porte trovate
"""),
        P("Configurazione: il modo più comodo è preparare tutto su un PC con le finestre (rotori, porte, rotori in più, pagina web e password) e poi <b>Impostazioni › Stazione › Esporta impostazioni…</b>. Copia il file .json sul Raspberry come <font name='DVM'>/opt/YA-ROT/Dati/YA-ROT.json</font> e cambia nelle impostazioni le porte seriali (su Linux sono /dev/ttyUSB0, /dev/ttyACM0…). In alternativa apri YA-ROT con le finestre sul Raspberry (monitor o VNC) e configuralo lì."),
        P("Prova a mano:"),
        C("""
YA-ROT --server            # Ctrl+C per uscire
YA-ROT --server --debug    # ogni byte scambiato con i controllori
YA-ROT --server --web      # pagina web anche se spenta nelle impostazioni
""")]
rpi += [P("5. Avvio automatico con systemd", "h1"),
        P("Nel repository c'è <font name='DVM'>installer/raspberry/ya-rot.service</font>:"),
        C("""
[Unit]
Description=YA-ROT rotator server (IC8TEM)
After=network-online.target
Wants=network-online.target

[Service]
Type=simple
# il tuo utente, nel gruppo dialout (systemd non accetta commenti in fondo alla riga)
User=pi
SupplementaryGroups=dialout
ExecStart=/opt/YA-ROT/YA-ROT --server
Restart=on-failure
RestartSec=5

[Install]
WantedBy=multi-user.target
"""),
        C("""
sudo cp ya-rot.service /etc/systemd/system/
sudo systemctl daemon-reload
sudo systemctl enable --now ya-rot
journalctl -u ya-rot -f              # registro in diretta
sudo systemctl stop ya-rot           # ferma il server in ordine
""")]
rpi += [P("6. Solo Hamlib (modo B)", "h1"),
        C("""
sudo apt install libhamlib-utils
rotctl -l | grep -i prosistel        # numero del modello
rotctld -m <modello> -r /dev/ttyUSB0 -s 9600 -t 4533 -T 0.0.0.0
"""),
        P("Per più rotori si avvia un rotctld per porta (4533, 4534…). Per i controllori Prosistel ricorda che il documento ufficiale prevede lo STOP con G977 (dolce) o G999 (immediato): il valore 997 usato di serie da Hamlib non è un comando del controllore; se il tuo rotore non si ferma, usa il modo A.")]
rpi += [P("7. Dai PC della stazione", "h1")] + L([
    "<b>YA-ROT</b>: protocollo «rotctld (Hamlib in rete)», indirizzo del Raspberry, porta 4533 per il rotore principale (o i rotori scelti in «Comanda»), 4534… per i rotori in più. Più PC possono collegarsi insieme.",
    "<b>N1MM Logger+, Log4OM, Gpredict, SatDump, CQRLOG</b>: rotore Hamlib «NET rotctl» (modello 2) verso le stesse porte, oppure i pacchetti UDP come con PstRotator.",
    "<b>Telefono</b>: <font name='DVM'>http://ip-del-raspberry:8073/</font> — rosa dei venti cliccabile, Vai, STOP, Park, scelta del rotore."])
rpi += [P("8. Da internet, con prudenza", "h1")] + L([
    "La strada migliore è una <b>VPN</b> (WireGuard, Tailscale): nessuna porta aperta sul router.",
    "Se apri la porta della pagina web, metti <b>sempre una password</b>. La pagina viaggia in chiaro (HTTP): usa una password dedicata.",
    "rotctld e UDP non hanno password: tienili nella rete di casa o nella VPN.",
    "Un rotore che gira da remoto può fare danni: lascia attivi i controlli di sicurezza di YA-ROT (STOP se la posizione non cambia per 10 s, tempo massimo 120 s)."])
rpi += [P("9. Progetti che hanno ispirato questa soluzione", "h1"),
        P("Nessuna riga di codice di questi progetti è stata copiata in YA-ROT: ne abbiamo studiato le idee e, dove indicato, i protocolli. A tutti gli autori va il nostro ringraziamento; per l'uso dei loro lavori valgono le licenze dei rispettivi repository.", "note"),
        T([["Progetto", "Autore", "Cosa ci ha ispirato"],
           ["Hamlib (rotctld, rotctl)", "Hamlib Group", "Protocollo rotctld che YA-ROT parla come client e come server; libreria usata dal protocollo «Hamlib (libreria)»"],
           ["prosistel-bridge (ERMISTrack)", "SpMakris", "Un ponte rotctld per i Prosistel D in Docker: l'idea del Raspberry come server dei rotori"],
           ["Rotor-Interface-GS232B", "timbornemann", "Controllo da più client, sincronizzazione via WebSocket, percorsi (route) con attese: pagina web e percorsi a tappe di YA-ROT"],
           ["Yaesu-GS232-Rotator-Remote", "EA1NK (SCQ Devices)", "Controllo remoto via web su Raspberry Pi con Node.js e WebSocket"],
           ["CatRotator", "PianetaRadio (licenza GPL-3.0)", "Lettura di PreviSat via UDP, nome del rotore nei pacchetti N1MM, preset"],
           ["ARCO", "microHAM", "Manuale: controllo via LAN con protocolli GS-232A/DCU-1/SPID, più rotori sincronizzati, controrotazione"]],
          [44, 38, 88])]
rpi += [Spacer(1, 8), P(f"Costantino IC8TEM · YA-ROT · {OGGI} · https://github.com/ic8tem/YA-ROT", "note")]

# ======================================================================== Arduino / ESP32
ard = []
ard += [P("Questa guida descrive tre interfacce economiche con <b>ESP32</b> (o Arduino) che YA-ROT sa già comandare, senza modifiche al programma. È una guida per progettare e costruire: <b>non contiene sketch</b>, ma i protocolli, i collegamenti e le impostazioni di YA-ROT da usare. Vale per YA-ROT 0.7.6 e successive.", "p")]
ard += [P("Sicurezza elettrica prima di tutto", "h2")] + L([
    "Mai collegare o scollegare i cavi del rotore e della RS-232 con il controllore acceso (lo ricorda anche il manuale Prosistel).",
    "Livelli: la RS-232 dei controllori va a ±12 V, l'ESP32 a 3,3 V. Serve sempre un convertitore (MAX3232 a 3,3 V); mai collegare direttamente.",
    "Comando dei motori con relè o optoisolatori; il potenziometro del rotore va letto con un partitore che non superi 3,3 V sull'ingresso dell'ESP32."])
ard += [P("1. Ponte Prosistel in rete (ESP32)", "h1"),
        P("Mette in rete un controllore Prosistel come fa il kit Ethernet ufficiale (USR-TCP232-T2), a costo molto più basso. L'ESP32 apre un server TCP e passa i byte tra la rete e la RS-232 del controllore, senza interpretarli."),
        P("Collegamenti", "h2")] + L([
    "Controllore Prosistel, connettore DB9 femmina: pin 2 dati in uscita dal controllore, pin 3 dati in ingresso, pin 5 massa (dal manuale del controllore).",
    "DB9 → modulo MAX3232 → UART2 dell'ESP32 (per esempio GPIO16 RX, GPIO17 TX). Alimentazione 5 V da un alimentatore separato, non dal controllore.",
    "Come nel lavoro di IW7DMH: niente SoftwareSerial, che sulle lunghe sessioni si è dimostrato inaffidabile; si usa una seriale hardware."]) + [
        P("Protocollo (documento ufficiale Prosistel «USB-RS232 philosophy», CBOX firmware 3.22)", "h2"),
        T([["Comando", "Significato", "Risposta"],
           ["STX A ? CR", "posizione e stato", "STX A,?,157,B CR (B = in rotazione, R = fermo)"],
           ["STX A G<i>nnn</i> CR", "vai a <i>nnn</i> gradi (0…359)", "STX A,G,R CR oppure E se fuori limiti"],
           ["STX A G977 CR", "STOP dolce (rampa PWM)", "R"],
           ["STX A G999 CR", "STOP immediato", "R"],
           ["STX A S CR / M CR", "spegne / accende l'invio continuo della posizione (CPM): <b>non ferma il motore</b>", "R"],
           ["STX A V CR · L CR · W CR", "firmware · 19 parametri · scrittura dei parametri (handshake con «N»)", "vedi documento"]],
          [42, 66, 62]),
        P("Impostazioni del ponte: 9600 baud, 8N1, porta TCP 20108 (la stessa del kit ufficiale). Il controllore non risponde durante il ritardo d'inversione (di serie 3 s): il ponte non deve chiudere la connessione per un silenzio di qualche secondo.", "p"),
        P("In YA-ROT", "h2"),
        P("Impostazioni › Rotore: protocollo <b>Prosistel</b>, Collegamento <b>Rete TCP</b>, indirizzo dell'ESP32 e porta 20108. Al collegamento YA-ROT legge firmware e parametri (overlap, nord/sud-stop) e la finestra «Parametri del controllore…» funziona anche attraverso il ponte.")]
ard += [P("2. Interfaccia GS-232 per rotori senza seriale (ESP32 o Arduino Nano)", "h1"),
        P("Per rotori con potenziometro e motore comandato da relè (Yaesu G-450/G-1000/G-5500 tramite la presa esterna del controllore, rotori autocostruiti). L'interfaccia legge la posizione, comanda i relè CW/CCW e parla <b>GS-232B</b> su USB e, con l'ESP32, anche su TCP."),
        T([["Comando GS-232B", "Significato", "Risposta"],
           ["C", "posizione azimut", "AZ=123 (o +0123)"],
           ["C2", "azimut ed elevazione", "AZ=123  EL=045"],
           ["M<i>aaa</i>", "vai a <i>aaa</i> gradi (0…450)", "CR"],
           ["W<i>aaa eee</i>", "vai ad azimut ed elevazione", "CR"],
           ["S", "STOP", "CR"],
           ["X1…X4", "velocità (YA-ROT usa X1 sotto i 20° e X4 oltre)", "CR"],
           ["L / R / A", "giro antiorario / orario / STOP azimut", "CR"]],
          [40, 80, 50]),
        P("Collegamenti tipici per la presa esterna Yaesu (DIN a 8 poli del G-1000DXC e simili): uscita del potenziometro (2…4,5 V a fondo scala, va riportata sotto 3,3 V), comandi CW e CCW verso massa con transistor o optoisolatori, massa comune. Verifica sempre lo schema del tuo modello prima di collegare.", "p"),
        P("In YA-ROT: protocollo <b>GS-232B</b>, Collegamento «Porta seriale» (USB) oppure «Rete TCP» con l'indirizzo dell'ESP32; con l'escursione di 450° YA-ROT sceglie il giro più corto dentro i limiti.", "p")]
ard += [P("3. Server rotctld su ESP32", "h1"),
        P("Un ESP32 collegato al controllore (come al punto 1) che parla direttamente <b>rotctld</b> sulla porta 4533: comandi <font name='DVM'>p</font> (posizione), <font name='DVM'>P az el</font> (vai), <font name='DVM'>S</font> (stop), <font name='DVM'>\\dump_state</font> (limiti). È l'alternativa più economica al Raspberry, ma senza le funzioni di YA-ROT lato server (più rotori, sicurezza, pagina web). In YA-ROT: protocollo «rotctld (Hamlib in rete)».")]
ard += [P("4. Quale scegliere", "h1"),
        T([["Situazione", "Interfaccia consigliata"],
           ["Controllore Prosistel con RS-232, lo voglio in rete", "1 · ponte Prosistel ESP32 (oppure il kit Ethernet ufficiale)"],
           ["Yaesu o rotore senza seriale, oppure controllore rotto", "2 · interfaccia GS-232 ESP32/Arduino"],
           ["Voglio un solo apparecchio piccolo in torre, senza PC", "3 · rotctld su ESP32, oppure Raspberry con YA-ROT --server"],
           ["Più rotori, sicurezza, pagina web, accesso da remoto", "Raspberry con YA-ROT --server (vedi la guida Raspberry)"]],
          [80, 90])]
ard += [P("5. Progetti che hanno ispirato queste interfacce", "h1"),
        P("Nessuna riga di codice di questi progetti è stata copiata in YA-ROT né in questa guida: ne abbiamo studiato idee, collegamenti e protocolli. Grazie agli autori; per l'uso dei loro lavori valgono le licenze dei rispettivi repository.", "note"),
        T([["Progetto", "Autore", "Cosa ci ha ispirato"],
           ["RemoteQTH Prosistel rotator adapter", "IW7DMH", "Arduino Mega tra RemoteQTH (protocollo Yaesu) e la RS-232 Prosistel; seriale hardware al posto di SoftwareSerial; STOP con 977"],
           ["Kit Ethernet Prosistel (USR-TCP232-T2)", "PRO.SIS.TEL. / USR IOT", "Modo TCP server, porta 20108, 9600 8N1: lo stesso modo del ponte ESP32"],
           ["USB-RS232 philosophy (CBOX 3.22)", "PRO.SIS.TEL.", "Protocollo ufficiale: G977/G999, CPM, comandi V, L, W, parametri"],
           ["prosistel-bridge (ERMISTrack)", "SpMakris", "Ponte rotctld per Prosistel D (Python, pyserial)"],
           ["g-1000dxc", "janakj", "Logica del controllore Yaesu G-1000DXC rifatta con ESP32, overlap 90°, interfaccia web"],
           ["yaesu_rotator", "DL2SBA", "NodeMCU con server GS-232A su socket TCP e pagina HTTP"],
           ["GS232_RotorControler", "Stephaneshm", "Controllore GS-232 per G-1000DXC su Arduino"],
           ["g5500-ardushield", "Libre Space Foundation", "Shield Arduino per Yaesu G-5500 (progetto spostato su GitLab)"],
           ["ARCO", "microHAM", "Protocolli GS-232A, DCU-1 e SPID via LAN; nota su ModemManager e ttyACM su Linux"]],
          [46, 40, 84])]
ard += [Spacer(1, 8), P(f"Costantino IC8TEM · YA-ROT · {OGGI} · https://github.com/ic8tem/YA-ROT", "note")]

out = sys.argv[1] if len(sys.argv) > 1 else "."
os.makedirs(out, exist_ok=True)
build(os.path.join(out, "YA-ROT-Raspberry-server.pdf"), "Raspberry Pi come server dei rotori", "Comandare i rotori da tutti i PC della stazione, dal telefono e da remoto", rpi)
build(os.path.join(out, "YA-ROT-Arduino-ESP32.pdf"), "Interfacce Arduino ed ESP32 per i rotori", "Ponte Prosistel in rete, interfaccia GS-232, rotctld su ESP32 — protocolli, collegamenti, impostazioni", ard)
print("ok")
