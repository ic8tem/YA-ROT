# YA-ROT - guide PDF per Raspberry Pi e Arduino/ESP32 (1.1.2). Uso: python3 tools/doc/genera_pdf.py docs/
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
    "h1": ParagraphStyle("h1", fontName="DVB", fontSize=14, leading=18, textColor=BLU, spaceBefore=12, spaceAfter=5, keepWithNext=1),
    "h2": ParagraphStyle("h2", fontName="DVB", fontSize=11.5, leading=15, spaceBefore=8, spaceAfter=3, keepWithNext=1),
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
    t = Table(data, colWidths=[w * mm for w in widths], repeatRows=1, spaceBefore=3, spaceAfter=7)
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
MESI = ["GENNAIO", "FEBBRAIO", "MARZO", "APRILE", "MAGGIO", "GIUGNO", "LUGLIO", "AGOSTO", "SETTEMBRE", "OTTOBRE", "NOVEMBRE", "DICEMBRE"]
_d = datetime.date.today(); OGGI = f"{_d.day} {MESI[_d.month - 1]} {_d.year}"
def M(t): return f"<font name='DVM'>{t}</font>"
def R(*n): return "<super>[" + ",".join(str(x) for x in n) + "]</super>"
def BOX(t):
    tb = Table([[Paragraph(t, st["cell"])]], colWidths=[170 * mm])
    tb.setStyle(TableStyle([("BACKGROUND", (0, 0), (-1, -1), colors.HexColor("#FFF6E0")), ("BOX", (0, 0), (-1, -1), 0.6, colors.HexColor("#D9A400")),
                            ("LEFTPADDING", (0, 0), (-1, -1), 6), ("RIGHTPADDING", (0, 0), (-1, -1), 6), ("TOPPADDING", (0, 0), (-1, -1), 5), ("BOTTOMPADDING", (0, 0), (-1, -1), 5)]))
    return [tb, Spacer(1, 6)]
def REFS(rows):
    out = [P("Riferimenti", "h1"), P("I numeri tra parentesi quadre nel testo rimandano a questo elenco. I collegamenti erano validi alla data della guida; i progetti citati appartengono ai rispettivi autori e restano sotto le loro licenze.", "note")]
    for i, (chi, cosa, url) in enumerate(rows, 1):
        out.append(Paragraph(f"[{i}] <b>{chi}</b> — {cosa}" + (f"<br/>{M(url)}" if url else ""), ParagraphStyle("ref", parent=st["p"], fontSize=9.4, leading=12.6, leftIndent=18, firstLineIndent=-18, spaceAfter=4)))
    return out

# ======================================================================== Raspberry
# numeri dei riferimenti (devono seguire l'ordine dell'elenco REFS in fondo)
H, ERM, RIG, EA1, CAT, ARCO, PST_DOC, KIT, PST, N1MM, AIRS, VPN, WG, DEB = range(1, 15)
rpi = []
rpi += [P("Questa guida spiega come mettere un <b>Raspberry Pi</b> (o un piccolo PC Linux) accanto ai rotori, sempre acceso, e comandarli dai PC della stazione, dal telefono e, con le dovute cautele, da internet. Oltre ai comandi da dare, prova a spiegare <i>perché</i> le cose sono fatte così, quali alternative esistono e da quali progetti vengono le idee. Vale per YA-ROT 1.0 e successive.")]

rpi += [P("1. Perché un server dei rotori", "h1"),
        P("In una stazione VHF/UHF il controllore del rotore sta quasi sempre vicino al palo o in un locale tecnico, mentre i PC sono in stazione. Collegarli direttamente porta tre problemi noti a chi ha montato più di un'antenna:"),
        *L(["<b>La distanza.</b> La RS-232 è pensata per pochi metri (lo standard parla di circa 15 m a velocità basse) e l'USB per 5 m. Allungare i cavi accanto ai coassiali di un trasmettitore da centinaia di watt invita disturbi, blocchi della porta e posizioni lette male.",
           "<b>La porta in esclusiva.</b> Una porta seriale può essere aperta da un solo programma alla volta. Se il logger, il programma dei satelliti, quello per il meteor scatter e il programma del rotore vogliono tutti girare l'antenna, uno solo ci riesce; gli altri restano senza posizione.",
           "<b>Più persone e più posti.</b> In un contest multi-operatore o in una stazione remota il rotore deve rispondere a chi è in turno, dal PC che sta usando, e mostrare a tutti dove è puntato."]),
        P("La soluzione è separare <b>chi parla col controllore</b> (un solo processo, vicino ai rotori, che tiene aperta la porta seriale) da <b>chi comanda</b> (tanti client in rete). È esattamente l'idea di " + M("rotctld") + " di Hamlib" + R(H) + ", del ponte ERMISTrack per i Prosistel D in Docker" + R(ERM) + ", dell'interfaccia web GS-232B di timbornemann con più client sincronizzati" + R(RIG) + " e del telecomando su Raspberry Pi di EA1NK, che già nel 2012 usava Node.js e WebSocket" + R(EA1) + ". YA-ROT riprende queste idee senza copiarne il codice e le mette insieme: un solo programma che è contemporaneamente client dei controllori e server per tutti gli altri.")]

rpi += [P("2. Lo schema", "h1"), C("""
 rotori ──(RS-232/USB/TCP)── Raspberry Pi  «YA-ROT --server»
                               │  rotctld 4533 (principale), 4534…4536 (rotori in più)
                               │  UDP 12000 (PstRotator) · 12040 (N1MM) · 9871/9872
                               │  pagina web 8073 (password facoltativa)
        ┌──────────────────────┼──────────────────────┐
  PC della stazione       PC del contest          telefono / tablet
  YA-ROT, protocollo      N1MM, Log4OM,           browser
  «rotctld (Hamlib        Gpredict, rotctl        http://ip-del-raspberry:8073/
  in rete)» → ip:4533     (Hamlib «NET rotctl»)
"""),
        P("Il flusso è sempre lo stesso. Il server legge di continuo la posizione dai controllori e la tiene in memoria; ogni client che chiede «dove sei?» riceve quel valore, senza disturbare la seriale. I comandi di puntamento arrivano da qualsiasi porta e vengono eseguiti nell'ordine in cui arrivano: l'ultimo vince, come succede premendo due volte il tasto del controllore. Lo <b>STOP</b> ha sempre la precedenza e ferma tutti i rotori, qualunque sia la porta da cui arriva. I controlli di sicurezza (rotore che non si muove, rotazione troppo lunga) girano sul server, quindi proteggono l'impianto anche quando il comando arriva da un programma che non sa nulla di sicurezza.")]

rpi += [P("3. Due modi di usare il Raspberry", "h1"),
        T([["Modo", "Cosa gira sul Raspberry", "Pregi", "Limiti"],
           ["A · YA-ROT senza finestre (consigliato)", M("YA-ROT --server") + ", servizio systemd", "Più rotori, scostamenti, sicurezza (rotore fermo, tempo massimo), Prosistel secondo il documento ufficiale, pagina web con password, un rotctld per rotore, ascolti UDP compatibili", "Serve configurare YA-ROT una volta (con le finestre via VNC o importando le impostazioni da un PC)"],
           ["B · Solo Hamlib", M("rotctld -m &lt;modello&gt; -r /dev/ttyUSB0 -t 4533"), "Minimo, stabile, nessuna configurazione grafica, presente in tutte le distribuzioni", "Un rotore per processo; niente sicurezza né pagina web lato server; lo STOP dei Prosistel dipende dalla versione di Hamlib"]],
          [38, 42, 50, 40]),
        P("Il modo B è perfetto se hai un solo rotore e un controllore ben supportato da Hamlib. Il modo A conviene appena entra in gioco una di queste cose: due o più rotori (per esempio 2 m e 70 cm su pali diversi), un controllore Prosistel, la pagina web per il telefono, il bisogno di fermare comunque il rotore se qualcosa va storto.")]

rpi += [P("4. Cosa serve", "h1")] + L([
    "Raspberry Pi 3, 4 o 5 (o Zero 2 W) con Raspberry Pi OS a 64 bit (Bookworm o successivo). YA-ROT --server usa poca CPU: anche un Pi 3 basta. C'è anche il pacchetto a 32 bit per i modelli più vecchi.",
    "Alimentatore stabile e scheda microSD di qualità (o un SSD su USB): un server che gira tutto l'anno scrive registri, e le microSD economiche sono la prima causa di guasto.",
    "Un adattatore USB-seriale per ogni controllore con porta RS-232. I modelli con chip FTDI hanno un numero di serie che rende stabile il nome del dispositivo (vedi sotto); i CH340 funzionano, ma spesso non hanno numero di serie.",
    "Oppure il controllore già in rete: kit Ethernet Prosistel" + R(KIT) + ", ARCO di microHAM in LAN" + R(ARCO) + ", interfacce ESP32 (vedi la guida «Interfacce Arduino ed ESP32»).",
    "Rete cablata se possibile: il Raspberry resta vicino alla torre e il Wi-Fi a 2,4 GHz può soffrire con i trasmettitori accesi.",
    "Per l'uso da fuori casa: una VPN (WireGuard" + R(WG) + " o Tailscale" + R(VPN) + ") oppure, come minimo, la password della pagina web."])

rpi += [P("5. Installazione di YA-ROT (modo A)", "h1"),
        P("Dalla pagina delle release di YA-ROT scarica il pacchetto per Raspberry: il .deb arm64 per Raspberry Pi OS a 64 bit, il .deb armhf per quello a 32 bit, oppure gli archivi «raspberry-pi-64bit» e «raspberry-pi-32bit». Con il pacchetto il programma va in " + M("/opt/YA-ROT") + ":"),
        C("""
sudo apt install ./ya-rot_1.1.2_arm64.deb
sudo usermod -aG dialout $USER   # accesso alle porte seriali; poi esci e rientra
YA-ROT --view-cfg                # impostazioni, registri, porte trovate
"""),
        P("Il gruppo " + M("dialout") + " è quello che su Debian e Raspberry Pi OS possiede i dispositivi " + M("/dev/ttyUSB*") + " e " + M("/dev/ttyACM*") + ": senza, YA-ROT vede le porte ma non può aprirle." + R(DEB)),
        P("Nomi stabili delle porte", "h2"),
        P("Linux assegna " + M("ttyUSB0") + ", " + M("ttyUSB1") + "… nell'ordine in cui gli adattatori vengono trovati all'avvio: dopo un riavvio i due rotori possono scambiarsi di posto. Per evitarlo usa i nomi in " + M("/dev/serial/by-id/") + ", che contengono marca e numero di serie dell'adattatore e non cambiano mai. YA-ROT li elenca già tra le porte disponibili:"),
        C("""
ls -l /dev/serial/by-id/
# usb-FTDI_FT232R_USB_UART_A10K3XYZ-if00-port0 -> ../../ttyUSB0
"""),
        P("Se usi un controllore che si presenta come " + M("ttyACM") + " (molti Arduino e l'ARCO), ricorda che ModemManager prova a parlarci all'avvio credendolo un modem, e il rotore può ricevere comandi strani o la porta risultare occupata: lo segnala anche il manuale ARCO" + R(ARCO) + ". Su un server dei rotori ModemManager non serve: " + M("sudo apt remove modemmanager") + ".")]

rpi += [P("6. Configurazione", "h1"),
        P("Il modo più comodo è preparare tutto su un PC con le finestre (rotori, porte, rotori in più con colori e scostamenti, pagina web e password, sicurezza) e poi <b>Impostazioni › Stazione › Esporta impostazioni…</b>. Copia il file .json sul Raspberry come " + M("/opt/YA-ROT/Dati/YA-ROT.json") + " e correggi le porte seriali con i nomi di Linux. In alternativa apri YA-ROT con le finestre sul Raspberry (monitor o VNC) e configuralo lì: le impostazioni sono le stesse e il server le legge all'avvio."),
        # aggiunta Claude 27/12/2026: cosa è cambiato dopo la 1.0, dalle note delle release
        P("Dalla 1.0.2 pagina web, altri rotori, registro e dati si trovano nelle Impostazioni dopo aver premuto <b>Mostra le avanzate</b>; restano attivi anche quando sono nascosti. Dalla 1.0.6 a ogni salvataggio l'ultimo file buono resta come " + M("YA-ROT.json.bak") + ": se il file si rovina per una mancanza di corrente, YA-ROT riparte dalla copia e avvisa."),
        P("Prova a mano prima di farne un servizio:"),
        C("""
YA-ROT --server              # Ctrl+C per uscire
YA-ROT --server --debug      # ogni byte scambiato con i controllori
YA-ROT --server --web        # pagina web anche se spenta nelle impostazioni
YA-ROT --server --solo-locale   # server raggiungibile solo dal Raspberry stesso
"""),
        P("Con " + M("--debug") + " vedi passare i comandi e le risposte dei controllori: è il primo strumento quando un rotore «non risponde». Un controllore che risponde a ogni richiesta della posizione e si ferma quando premi STOP è un controllore configurato bene.")]

rpi += [P("7. Avvio automatico con systemd", "h1"),
        P("systemd è il gestore dei servizi di Raspberry Pi OS: avvia YA-ROT all'accensione, lo riavvia se si chiude per errore e ne raccoglie i messaggi. Nel repository c'è " + M("installer/raspberry/ya-rot.service") + ":"),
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
        T([["Riga", "Perché"],
           [M("After/Wants=network-online.target"), "Aspetta che la rete sia pronta: i controllori in TCP e le porte in ascolto ne hanno bisogno"],
           [M("User=") + " e " + M("SupplementaryGroups=dialout"), "Il server non gira come root: un programma raggiungibile dalla rete deve avere solo i permessi che gli servono"],
           [M("Restart=on-failure"), "Se il processo si chiude per un errore, systemd lo riavvia dopo " + M("RestartSec") + " secondi"],
           [M("systemctl stop"), "Manda SIGTERM: YA-ROT ferma i rotori, libera le porte e si chiude in ordine (verificato nelle prove automatiche)"]],
          [62, 108]),
        C("""
sudo cp ya-rot.service /etc/systemd/system/
sudo systemctl daemon-reload
sudo systemctl enable --now ya-rot
journalctl -u ya-rot -f              # registro in diretta
sudo systemctl stop ya-rot           # ferma il server in ordine
""")]

rpi += [P("8. Solo Hamlib (modo B)", "h1"),
        C("""
sudo apt install libhamlib-utils
rotctl -l | grep -i prosistel        # numero del modello
rotctld -m <modello> -r /dev/serial/by-id/usb-FTDI_… -s 9600 -t 4533 -T 0.0.0.0
"""),
        P(M("-T 0.0.0.0") + " mette rotctld in ascolto su tutte le interfacce di rete; senza, risponde solo al Raspberry stesso. Per più rotori si avvia un rotctld per porta seriale (4533, 4534…), ognuno con il suo servizio systemd."),
        *BOX("<b>Prosistel e STOP.</b> Il documento ufficiale PRO.SIS.TEL. «USB-RS232 philosophy» (CBOX firmware 3.22)" + R(PST_DOC) + " prevede lo stop con " + M("G977") + " (dolce, con rampa PWM) o " + M("G999") + " (immediato); il comando " + M("S") + " spegne solo l'invio continuo della posizione e non ferma il motore. Alcune versioni di Hamlib mandano valori diversi: se con il modo B il tuo Prosistel non si ferma, usa il modo A, dove YA-ROT manda 977 e, se il rotore continua a girare, subito dopo 999.")]

rpi += [P("9. Quello che il server parla", "h1"),
        P("Ogni porta del server parla un protocollo che altri programmi conoscono già. Non serve installare nulla sui PC dei client: basta scegliere il protocollo giusto nel programma che usi."),
        T([["Porta", "Protocollo", "Chi lo usa", "Esempio"],
           ["4533 (+1, +2, +3)", "rotctld di Hamlib" + R(H), "YA-ROT, N1MM, Log4OM, Gpredict, SatDump, rotctl", M("p") + " → posizione; " + M("P 123 0") + " → vai; " + M("S") + " → stop; " + M("K") + " → park"],
           ["12000 UDP", "stile PstRotator" + R(PST), "programmi che comandano PstRotator", M("&lt;PST&gt;&lt;AZIMUTH&gt;123&lt;/AZIMUTH&gt;&lt;/PST&gt;") + ", risposta «AZ:» sulla porta 12001; anche STOP e PARK"],
           ["12040 UDP", "N1MM Logger+" + R(N1MM), "N1MM, con il nome del rotore", M("&lt;N1MMRotor&gt;&lt;rotor&gt;nome&lt;/rotor&gt;&lt;goazi&gt;123&lt;/goazi&gt;…")],
           ["9871 / 9872 UDP", "Win-Test / AirScout" + R(AIRS), "Win-Test, AirScout (aerei)", M("SETAZIMUTH") + ", " + M("SETELEVATION") + ", " + M("SETAZEL")],
           ["8073 TCP", "pagina web e API", "telefono, tablet, script", M("POST /api/punta?az=123") + ", " + M("/api/stop") + ", " + M("/api/park") + ", " + M("GET /api/stato")]],
          [26, 34, 44, 66]),
        P("Una prova veloce da qualunque PC Linux o Mac, senza installare nulla:"),
        C("""
echo p | nc ip-del-raspberry 4533           # posizione: due righe, azimut ed elevazione
printf 'P 90 0\\n' | nc ip-del-raspberry 4533 # punta a 90°, risposta «RPRT 0» se tutto va bene
rotctl -m 2 -r ip-del-raspberry:4533 p      # lo stesso con Hamlib (modello 2 = NET rotctl)
"""),
        P("La pagina web, oltre alla rosa cliccabile, mostra la mappa azimutale della stazione come immagine (la stessa che vedi sul PC) e lo stato di ogni rotore: collegato o no, direzione comandata, eventuale errore. L'idea di una pagina sola, usabile dal telefono e sincronizzata tra più client, viene dall'interfaccia di timbornemann" + R(RIG) + " e dal lavoro di EA1NK" + R(EA1) + "; in YA-ROT la pagina è servita direttamente dal programma, senza Node.js né Python.")]

rpi += [P("10. Più rotori e scostamenti", "h1"),
        P("Fino a tre rotori in più si aggiungono in Impostazioni › Rotore, ciascuno con la sua porta (seriale o TCP), il suo protocollo, un nome, un colore e uno <b>scostamento</b>. Con «Comanda» scegli se un comando muove tutti i rotori insieme o uno solo. Lo scostamento serve quando i rotori devono puntare in direzioni diverse ma legate tra loro: per esempio una seconda antenna montata girata di 180° (scostamento 180) o un'antenna per il ricevitore puntata 30° a lato del corridoio del meteor scatter."),
        P("Sul server ogni rotore ha anche la sua porta rotctld: 4533 risponde al rotore (o ai rotori) scelti in «Comanda», 4534, 4535 e 4536 ai rotori in più. Così un PC può seguire i satelliti con il rotore 2 mentre la stazione HF usa il rotore principale. Il comando via N1MM può indicare il rotore per nome, come fa CatRotator con i rotori multipli" + R(CAT) + "; la gestione di più rotori sincronizzati ricorda il manuale dell'ARCO" + R(ARCO) + ".")]

rpi += [P("11. Da internet, con prudenza", "h1"),
        P("Un rotore comandabile da internet è comodo e pericoloso allo stesso tempo: un'antenna che gira all'improvviso può urtare tiranti, alberi o un'altra antenna, e chi trova la porta aperta non ha bisogno di sapere chi sei. Le regole sono poche:"),
        *L(["La strada migliore è una <b>VPN</b>: WireGuard" + R(WG) + " o Tailscale" + R(VPN) + ". Il router resta chiuso, il telefono entra nella rete di casa come se fosse in stazione e usa tutte le porte del server, rotctld compreso.",
            "Se apri la porta della pagina web sul router, metti <b>sempre una password</b>. La pagina usa l'autenticazione Basic dell'HTTP, che viaggia in chiaro: scegli una password dedicata, non quella della posta.",
            "rotctld e gli ascolti UDP non hanno password, per scelta dei protocolli stessi: tienili nella rete di casa o nella VPN, mai aperti verso internet. " + M("--solo-locale") + " li chiude anche alla rete di casa.",
            "Lascia attivi i controlli di sicurezza di YA-ROT: STOP se la posizione non cambia per 10 s dopo un comando (rotore bloccato, fine corsa, potenziometro o cavo guasto) e STOP se una rotazione dura più di 120 s. Da remoto non vedi il palo: è il programma a doversene accorgere."])]

rpi += [P("12. Quando qualcosa non va", "h1"),
        T([["Sintomo", "Causa probabile", "Rimedio"],
           ["La porta seriale c'è ma non si apre", "Utente non nel gruppo dialout, o porta presa da un altro programma", M("groups") + " per controllare; " + M("fuser /dev/ttyUSB0") + " mostra chi la usa"],
           ["Dopo un riavvio i rotori sono scambiati", "Nomi ttyUSB assegnati in ordine diverso", "Usa " + M("/dev/serial/by-id/…")],
           ["ttyACM occupata o comandi strani all'avvio", "ModemManager", M("sudo apt remove modemmanager")],
           ["Il client non si collega a 4533", "Firewall, " + M("--solo-locale") + ", indirizzo sbagliato", M("ss -ltnp | grep 4533") + " sul Raspberry"],
           ["Il Prosistel non si ferma", "STOP con un comando non previsto dal controllore", "Modo A, STOP 977 nelle impostazioni (YA-ROT aggiunge 999)"],
           ["Il server non riparte dopo un guasto", "Servizio non abilitato", M("systemctl status ya-rot") + ", " + M("journalctl -u ya-rot -b")],
           ["La posizione salta o è rumorosa", "Disturbi RF sul cavo del controllore", "Ferriti sui cavi, adattatore vicino al controllore, cavo schermato"]],
          [48, 58, 64])]

rpi += [P("13. Progetti che hanno ispirato questa soluzione", "h1"),
        P("Nessuna riga di codice di questi progetti è stata copiata in YA-ROT: ne abbiamo studiato le idee e, dove indicato, i protocolli. A tutti gli autori va il nostro ringraziamento.", "note"),
        T([["Progetto", "Autore", "Cosa ci ha ispirato"],
           ["Hamlib (rotctld, rotctl)" + R(H), "Hamlib Group", "Il protocollo rotctld, che YA-ROT parla come client e come server; la libreria usata dal protocollo «Hamlib (libreria)»"],
           ["prosistel-bridge (ERMISTrack)" + R(ERM), "SpMakris", "Un ponte rotctld per i Prosistel D in Docker, con limiti e posizione di park: l'idea del Raspberry come server dei rotori"],
           ["Rotor-Interface-GS232B" + R(RIG), "timbornemann (GPL-3.0)", "Server con API REST e WebSocket, più client sincronizzati, percorsi con attese: pagina web e percorsi a tappe di YA-ROT"],
           ["Yaesu-GS232-Rotator-Remote" + R(EA1), "EA1NK, SCQ Devices (GPL-3.0)", "Telecomando web su Raspberry Pi per G-1000DXC e unità GS-232, con Node.js e WebSocket"],
           ["CatRotator" + R(CAT), "PianetaRadio (GPL-3.0)", "Fino a tre rotori, lettura di PreviSat via UDP, nome del rotore nei pacchetti N1MM, preset"],
           ["ARCO" + R(ARCO), "microHAM", "Controllo via LAN con protocolli GS-232A, DCU-1 e SPID, più rotori, nota su ModemManager"],
           ["Kit Ethernet Prosistel" + R(KIT), "PRO.SIS.TEL. / USR IOT", "Controllore in rete con un convertitore seriale-TCP sulla porta 20108"]],
          [46, 38, 86])]
rpi += REFS([
    ("Hamlib", "libreria e programmi rotctl/rotctld per il controllo di radio e rotori.", "https://github.com/Hamlib/Hamlib"),
    ("SpMakris, ERMISTrack – prosistel-bridge", "ponte di rete rotctld per il rotore Prosistel D, Python e Docker.", "https://github.com/SpMakris/prosistel-bridge"),
    ("timbornemann, Rotor-Interface-GS232B", "controllo web per controllori GS-232B con server Python, API REST, WebSocket e percorsi.", "https://github.com/timbornemann/Rotor-Interface-GS232B"),
    ("EA1NK (SCQ Devices), Yaesu-GS232-Rotator-Remote", "telecomando web per Yaesu G-1000DXC su Raspberry Pi (2012).", "https://github.com/ea1nk/Yaesu-GS232-Rotator-Remote"),
    ("PianetaRadio, CatRotator", "programma di controllo dei rotori basato su Hamlib.", "https://github.com/PianetaRadio/CatRotator"),
    ("microHAM, ARCO", "controllore di rotori con rete; manuale d'uso.", "https://www.microham.com"),
    ("PRO.SIS.TEL., «USB-RS232 philosophy»", "documento ufficiale del protocollo dei controllori CBOX (firmware 3.22).", "https://www.prosistel.it"),
    ("PRO.SIS.TEL., kit Ethernet", "convertitore USR-TCP232-T2, modo TCP server, porta 20108.", ""),
    ("PstRotator (YO3DMU)", "programma di controllo dei rotori; formato UDP «PST».", "https://www.pstrotator.com"),
    ("N1MM Logger+", "documentazione dei pacchetti UDP per i rotori.", "https://n1mmwp.hamdocs.com"),
    ("DL2ALF, AirScout", "previsione degli scatter da aerei; comandi SETAZIMUTH/SETELEVATION (modulo WinTest).", "https://github.com/dl2alf/AirScout"),
    ("Tailscale", "VPN basata su WireGuard, senza porte aperte sul router.", "https://tailscale.com"),
    ("WireGuard", "VPN veloce e semplice, inclusa nel kernel Linux.", "https://www.wireguard.com"),
    ("Debian / Raspberry Pi OS", "gruppo dialout, systemd, nomi /dev/serial/by-id (udev).", "https://www.raspberrypi.com/documentation"),
])
rpi += [Spacer(1, 8), P(f"Costantino IC8TEM · YA-ROT 1.1.2 · {OGGI} · https://github.com/ic8tem/YA-ROT", "note")]

# ======================================================================== Arduino / ESP32
A_PST, A_KIT, A_DMH, A_ERM, A_JAN, A_DL2, A_STE, A_LSF, A_GS, A_ESP, A_H, A_ARCO = range(1, 13)
ard = []
ard += [P("Questa guida descrive tre interfacce economiche con <b>ESP32</b> (o Arduino) che YA-ROT sa già comandare, senza modifiche al programma. È una guida per progettare e costruire: <b>non contiene sketch</b>. Contiene invece i principi di funzionamento, i protocolli da rispettare, i collegamenti, gli errori da evitare e le impostazioni di YA-ROT da usare, con il rimando ai progetti di altri radioamatori da cui vengono le idee. Vale per YA-ROT 1.0 e successive.")]

ard += [P("1. Come è fatto un controllore di rotore", "h1"),
        P("Prima di scegliere un'interfaccia conviene ricordare che cosa fa un controllore, perché ogni funzione che togliamo all'hardware va rifatta, bene, nel software:"),
        T([["Parte", "Cosa fa", "Cosa può andare storto"],
           ["Sensore di posizione", "Quasi sempre un potenziometro nel rotore (Yaesu, molti autocostruiti); a volte un encoder a impulsi o assoluto (Prosistel, SPID)", "Rumore e disturbi RF, non linearità agli estremi, contatto del potenziometro consumato"],
           ["Attuatore", "Motore AC o DC comandato da relè o da un ponte PWM; nei rotori grandi anche un freno", "Inversione di marcia troppo rapida: picchi di corrente, ingranaggi e freno sotto sforzo"],
           ["Fine corsa", "Interruttori meccanici che tolgono corrente al motore agli estremi", "Se il software li ignora, il motore resta alimentato contro il fine corsa"],
           ["Logica", "Calcola il giro più corto, gestisce l'overlap (450° sui G-1000/G-2800), il ritardo d'inversione, le rampe", "Un comando a 359° quando il rotore è a 1° fa fare un giro completo se la logica non conosce l'overlap"]],
          [30, 72, 68]),
        P("Le interfacce di questa guida si dividono proprio su questo punto. Il <b>ponte</b> (capitolo 3) lascia tutta la logica al controllore originale e si limita a portare i suoi byte in rete. L'<b>interfaccia GS-232</b> (capitolo 4) sostituisce in parte la logica: deve leggere il potenziometro, comandare i relè e rispettare fine corsa e ritardi. Il <b>server rotctld</b> (capitolo 5) è un ponte che traduce anche il protocollo.")]

ard += [P("2. Sicurezza elettrica prima di tutto", "h1")] + L([
    "Mai collegare o scollegare i cavi del rotore e della RS-232 con il controllore acceso: lo ricorda anche il manuale Prosistel, e vale per ogni marca.",
    "<b>Livelli.</b> La RS-232 dei controllori lavora tra circa ±5 e ±12 V con logica invertita; l'ESP32 a 3,3 V e non tollera i 5 V. Serve sempre un convertitore (MAX3232, che funziona a 3,3 V); mai collegare direttamente un pin dell'ESP32 al DB9.",
    "<b>Motori.</b> Comandali con relè o optoisolatori, mai direttamente dai pin. I motori dei rotori Yaesu sono in corrente alternata a 24 V: il circuito di comando deve restare isolato dalla logica.",
    "<b>Potenziometro.</b> La tensione che arriva al convertitore analogico non deve mai superare 3,3 V (ESP32) o 5 V (Arduino Nano/Uno). Un partitore e un piccolo condensatore verso massa la limitano e la ripuliscono.",
    "<b>Radiofrequenza.</b> L'interfaccia sta vicino ai coassiali: scatola metallica, ferriti sui cavi, masse corte. Una posizione che salta solo quando trasmetti è un problema di RF, non di software."])

ard += [P("3. Ponte Prosistel in rete (ESP32)", "h1"),
        P("Mette in rete un controllore Prosistel come fa il kit Ethernet ufficiale" + R(A_KIT) + ", basato sul convertitore USR-TCP232-T2, a costo molto più basso. L'ESP32 apre un server TCP e passa i byte tra la rete e la RS-232 del controllore <b>senza interpretarli</b>."),
        P("Perché un ponte trasparente", "h2"),
        P("Si potrebbe far parlare all'ESP32 un protocollo diverso (GS-232, rotctld) e tradurre i comandi, come fanno l'adattatore di IW7DMH per RemoteQTH" + R(A_DMH) + " e il ponte ERMISTrack in Python" + R(A_ERM) + ". Il ponte trasparente però ha due vantaggi: non c'è nulla da aggiornare quando cambia il firmware del controllore, e YA-ROT può usare <i>tutto</i> il protocollo Prosistel" + R(A_PST) + ", compresa la lettura e la scrittura dei 19 parametri (limiti, rampe, ritardo d'inversione, overlap), lo STOP dolce e la versione del firmware. Con una traduzione in GS-232 tutto questo andrebbe perso."),
        P("Collegamenti", "h2")] + L([
    "Controllore Prosistel, connettore DB9 femmina: pin 2 dati in uscita dal controllore, pin 3 dati in ingresso, pin 5 massa (dal manuale del controllore).",
    "DB9 → modulo MAX3232 → UART2 dell'ESP32 (per esempio GPIO16 RX, GPIO17 TX). Alimentazione 5 V da un alimentatore separato, non dal controllore.",
    "Seriale <b>hardware</b>, non emulata: IW7DMH ha trovato la SoftwareSerial inaffidabile nelle sessioni lunghe" + R(A_DMH) + ", e l'ESP32 ha tre UART vere.",
    "Rete: il Wi-Fi integrato basta in casa; vicino alla torre è meglio una scheda con Ethernet (per esempio le schede ESP32 con chip LAN8720 o W5500), così la radiofrequenza dei trasmettitori non disturba il collegamento."]) + [
        P("Il protocollo che il ponte deve lasciar passare", "h2"),
        P("Dal documento ufficiale «USB-RS232 philosophy» per CBOX firmware 3.22" + R(A_PST) + ". Ogni comando inizia con il carattere STX (0x02), poi la lettera dell'asse (A azimut; per l'elevazione E nel documento CBOX, B sui Combi-Track) e finisce con CR (0x0D)."),
        T([["Comando", "Significato", "Risposta"],
           ["STX A ? CR", "posizione e stato", "STX A,?,157,B CR (B = in rotazione, R = fermo)"],
           ["STX A G<i>nnn</i> CR", "vai a <i>nnn</i> gradi (0…359)", "STX A,G,R CR oppure E se fuori limiti"],
           ["STX A G977 CR", "STOP dolce (rampa PWM)", "R"],
           ["STX A G999 CR", "STOP immediato", "R"],
           ["STX A S CR / M CR", "spegne / accende l'invio continuo della posizione (CPM): <b>non ferma il motore</b>", "R"],
           ["STX A V CR · L CR · W CR", "firmware · 19 parametri · scrittura dei parametri (handshake con «N»)", "vedi documento"]],
          [42, 66, 62]),
        P("Due dettagli contano per chi scrive il ponte. Primo: durante il ritardo d'inversione (di serie circa 3 s, impostabile in passi di 1,64 ms) il controllore può non rispondere; il ponte non deve chiudere la connessione per qualche secondo di silenzio. Secondo: il controllore non sa distinguere due client, quindi il ponte deve accettarne <b>uno alla volta</b>. Se più PC devono comandare lo stesso rotore, il client unico è YA-ROT (anche in modo server su Raspberry), che poi distribuisce la posizione a tutti gli altri."),
        P("Impostazioni del ponte: 9600 baud, 8N1, porta TCP 20108, la stessa del kit ufficiale" + R(A_KIT) + ", così YA-ROT e gli altri programmi non vedono differenze."),
        P("In YA-ROT", "h2"),
        P("Impostazioni › Rotore: protocollo <b>Prosistel</b>, Collegamento <b>Rete TCP</b>, indirizzo dell'ESP32 e porta 20108. Al collegamento YA-ROT legge firmware e parametri (overlap, nord/sud-stop) e la finestra «Parametri del controllore…» funziona anche attraverso il ponte. Per provare YA-ROT senza il controllore, nel repository c'è un emulatore: " + M("python3 tools/prove/prosistel_tcp.py") + " risponde sulla porta 20108 come un CBOX, scrittura dei parametri compresa.")]

ard += [P("4. Interfaccia GS-232 per rotori senza seriale (ESP32 o Arduino Nano)", "h1"),
        P("Per rotori con potenziometro e motore comandato da relè: Yaesu G-450, G-1000, G-2800 e G-5500 tramite la presa per il controllo esterno, rotori autocostruiti, controllori con la logica guasta. L'interfaccia legge la posizione, comanda i relè CW/CCW e parla <b>GS-232</b>, il protocollo dell'interfaccia Yaesu GS-232" + R(A_GS) + " che quasi tutti i programmi conoscono, su USB e, con l'ESP32, anche su TCP."),
        P("Il protocollo", "h2"),
        T([["Comando", "Significato", "Risposta"],
           ["C", "posizione azimut", "GS-232A: +0123 · GS-232B: AZ=123"],
           ["C2", "azimut ed elevazione", "AZ=123  EL=045 (B)"],
           ["M<i>aaa</i>", "vai a <i>aaa</i> gradi (0…450)", "CR"],
           ["W<i>aaa eee</i>", "vai ad azimut ed elevazione", "CR"],
           ["S", "STOP di tutti gli assi", "CR"],
           ["X1…X4", "velocità (YA-ROT, se richiesto, usa X1 sotto i 20° e X4 oltre)", "CR"],
           ["L / R / A", "giro antiorario / orario / STOP azimut", "CR"]],
          [32, 78, 60]),
        P("La differenza tra GS-232A e B è soprattutto nel formato delle risposte. YA-ROT capisce entrambi, ma conviene che l'interfaccia ne imiti uno solo e in modo coerente. Il progetto di DL2SBA usa il GS-232A su un socket TCP (porta 8844) con un NodeMCU" + R(A_DL2) + "; quello di Stephaneshm comanda un G-1000DXC da un Arduino con due relè CW/CCW e la lettura analogica del potenziometro" + R(A_STE) + "."),
        P("Leggere bene il potenziometro", "h2"),
        P("È la parte che decide la precisione. Alcuni numeri aiutano a capire: con un convertitore a 10 bit (1024 livelli) e 450° di escursione ogni passo vale circa 0,44°; con 12 bit, 0,11°. In pratica il limite non è la risoluzione ma il rumore."),
        *L(["<b>Media su più campioni.</b> Janakj, nel suo controllore ESP32 che sostituisce la scheda logica del G-1000DXC, legge il potenziometro con una media mobile su molti campioni e porta l'ADC a 10 bit proprio per ridurre il rumore" + R(A_JAN) + ".",
            "<b>ADC1, non ADC2.</b> Sull'ESP32 il secondo convertitore (ADC2) non è utilizzabile mentre il Wi-Fi è acceso" + R(A_ESP) + ": il potenziometro va su un ingresso di ADC1 (GPIO32…39).",
            "<b>Non linearità.</b> L'ADC dell'ESP32 è poco lineare vicino a 0 V e vicino al fondo scala" + R(A_ESP) + ". Conviene che il partitore porti la tensione del potenziometro tra circa 0,15 e 3,0 V e che la calibrazione usi almeno tre punti (inizio, metà, fine corsa), non due.",
            "<b>Arduino Nano/Uno.</b> L'ADC a 10 bit è più lineare e lavora a 5 V, ma non c'è la rete: va bene per l'interfaccia USB."]),
        P("Comandare il motore senza farsi male", "h2"),
        *L(["Un relè per verso, con un interblocco (software e, meglio, anche hardware) che impedisca di chiudere CW e CCW insieme.",
            "Un <b>ritardo d'inversione</b> di qualche secondo: il motore deve fermarsi prima di ripartire nel verso opposto. È lo stesso parametro che i Prosistel chiamano REV_DELAY.",
            "I fine corsa del rotore non si toccano: restano in serie al motore. Il software si ferma prima, ma l'ultima difesa resta meccanica.",
            "Un tempo massimo di rotazione nell'interfaccia stessa. YA-ROT ha già i suoi controlli (STOP se la posizione non cambia per 10 s o se la rotazione dura più di 120 s), ma un'interfaccia autonoma deve fermarsi anche se il PC si blocca o la rete cade."]),
        P("Collegamenti tipici per la presa esterna Yaesu (DIN a 8 poli del G-1000DXC e simili): uscita del potenziometro (circa 2…4,5 V a fondo scala, da riportare sotto 3,3 V), comandi CW e CCW verso massa con transistor o optoisolatori, massa comune. Lo schema della presa cambia tra i modelli: verificalo sempre sul manuale del tuo controllore prima di collegare. Per il G-5500 (azimut ed elevazione) la Libre Space Foundation ha pubblicato uno shield Arduino" + R(A_LSF) + "."),
        P("In YA-ROT", "h2"),
        P("Protocollo <b>GS-232B</b> (o GS-232A), Collegamento «Porta seriale» per l'USB oppure «Rete TCP» con indirizzo e porta dell'ESP32. Con un'escursione di 450° YA-ROT sceglie il giro più corto dentro i limiti. Per provare senza hardware c'è l'emulatore " + M("python3 tools/prove/gs232_tcp.py") + ", che risponde come un GS-232B su TCP.")]

ard += [P("5. Server rotctld su ESP32", "h1"),
        P("Un ESP32 collegato al controllore (come nel capitolo 3, o con la lettura del potenziometro del capitolo 4) che parla direttamente <b>rotctld</b>" + R(A_H) + " sulla porta 4533. È un protocollo a righe di testo, facile da implementare:"),
        T([["Comando", "Significato", "Risposta attesa"],
           [M("p"), "posizione", "due righe: azimut ed elevazione"],
           [M("P az el"), "vai", M("RPRT 0") + " (0 = tutto bene, numero negativo = errore)"],
           [M("S"), "stop", M("RPRT 0")],
           [M("K"), "park", M("RPRT 0")],
           [M("\\dump_state"), "limiti del rotore", "più righe con versione del protocollo e limiti"]],
          [34, 50, 86]),
        P("È l'alternativa più economica al Raspberry: un solo apparecchio piccolo in torre, raggiungibile da tutti i programmi che usano Hamlib (modello 2, «NET rotctl»). Mancano però le funzioni che YA-ROT fa lato server: più rotori, sicurezza, pagina web con password. La prova si fa con " + M("rotctl -m 2 -r ip-dell-esp32:4533 p") + "; in YA-ROT si sceglie il protocollo «rotctld (Hamlib in rete)».")]

ard += [P("6. Quale scegliere", "h1"),
        T([["Situazione", "Interfaccia consigliata", "Perché"],
           ["Controllore Prosistel con RS-232, lo voglio in rete", "3 · ponte Prosistel ESP32 (oppure il kit Ethernet ufficiale)", "Tutto il protocollo resta disponibile, parametri compresi"],
           ["Yaesu o rotore senza seriale, oppure controllore guasto", "4 · interfaccia GS-232 ESP32/Arduino", "Protocollo conosciuto da tutti i programmi"],
           ["Un solo apparecchio piccolo in torre, senza PC", "5 · rotctld su ESP32", "Hamlib lo parla già; nessun sistema operativo da curare"],
           ["Più rotori, sicurezza, pagina web, accesso da remoto", "Raspberry con YA-ROT --server", "Vedi la guida «Raspberry Pi come server dei rotori»"]],
          [52, 60, 58])]

ard += [P("7. Collaudo, prima di salire sul palo", "h1")] + L([
    "Prova l'interfaccia al banco con un potenziometro uguale a quello del rotore e due LED al posto dei relè: verifica il verso, il ritardo d'inversione e lo STOP.",
    "Collega YA-ROT con " + M("--debug") + ": devi vedere ogni richiesta di posizione seguita dalla risposta, senza buchi né ripetizioni.",
    "Collauda il rotore vero partendo dal centro dell'escursione, con la mano vicino all'interruttore del controllore.",
    "Trasmetti alla massima potenza su tutte le bande e guarda la posizione: se si muove, intervieni su ferriti, schermi e masse prima di andare avanti.",
    "Spegni il router o stacca il cavo di rete mentre il rotore gira: l'interfaccia deve fermarsi da sola entro il suo tempo massimo."])

ard += [P("8. Progetti che hanno ispirato queste interfacce", "h1"),
        P("Nessuna riga di codice di questi progetti è stata copiata in YA-ROT né in questa guida: ne abbiamo studiato idee, collegamenti e protocolli. Grazie agli autori.", "note"),
        T([["Progetto", "Autore", "Cosa ci ha ispirato"],
           ["Adattatore Prosistel per RemoteQTH" + R(A_DMH), "IW7DMH", "Arduino Mega tra RemoteQTH (protocollo Yaesu) e la RS-232 Prosistel; seriale hardware al posto di SoftwareSerial; STOP con 977"],
           ["Kit Ethernet Prosistel (USR-TCP232-T2)" + R(A_KIT), "PRO.SIS.TEL. / USR IOT", "Modo TCP server, porta 20108, 9600 8N1: lo stesso modo del ponte ESP32"],
           ["USB-RS232 philosophy (CBOX 3.22)" + R(A_PST), "PRO.SIS.TEL.", "Protocollo ufficiale: G977/G999, CPM, comandi V, L, W, parametri"],
           ["prosistel-bridge (ERMISTrack)" + R(A_ERM), "SpMakris", "Ponte rotctld per Prosistel D (Python, pyserial, Docker)"],
           ["g-1000dxc" + R(A_JAN), "janakj", "Scheda logica del Yaesu G-1000DXC rifatta con ESP32: overlap, media dei campioni, ADC1 a 10 bit, interfaccia web"],
           ["yaesu_rotator" + R(A_DL2), "DL2SBA", "NodeMCU con server GS-232A su socket TCP e pagina HTTP"],
           ["GS232_RotorControler" + R(A_STE), "Stephaneshm", "Controllore GS-232 per G-1000DXC su Arduino, relè CW/CCW"],
           ["g5500-ardushield" + R(A_LSF), "Libre Space Foundation", "Shield Arduino per Yaesu G-5500 (progetto spostato su GitLab)"],
           ["ARCO" + R(A_ARCO), "microHAM", "Protocolli GS-232A, DCU-1 e SPID via LAN; nota su ModemManager e ttyACM su Linux"]],
          [46, 36, 88])]
ard += REFS([
    ("PRO.SIS.TEL., «USB-RS232 philosophy»", "documento ufficiale del protocollo dei controllori CBOX, firmware 3.22.", "https://www.prosistel.it"),
    ("PRO.SIS.TEL., kit Ethernet", "convertitore USR-TCP232-T2 in modo TCP server, porta 20108, 9600 8N1 (istruzioni del kit).", ""),
    ("IW7DMH", "adattatore Arduino Mega tra RemoteQTH e i controllori Prosistel (descrizione e note dell'autore).", ""),
    ("SpMakris, ERMISTrack – prosistel-bridge", "ponte rotctld per Prosistel D.", "https://github.com/SpMakris/prosistel-bridge"),
    ("janakj, g-1000dxc", "ESP32 al posto della scheda logica del Yaesu G-1000DXC, con schema KiCad e manuale.", "https://github.com/janakj/g-1000dxc"),
    ("DL2SBA, yaesu_rotator", "controllo del rotore con NodeMCU, GS-232A su TCP e HTTP.", "https://github.com/dl2sba/yaesu_rotator"),
    ("Stephaneshm, GS232_RotorControler", "controllore GS-232 per G-1000DXC su Arduino.", "https://github.com/Stephaneshm/GS232_RotorControler"),
    ("Libre Space Foundation, g5500-ardushield", "shield Arduino per Yaesu G-5500, ora su GitLab.", "https://gitlab.com/librespacefoundation"),
    ("Yaesu, GS-232A/GS-232B", "manuali dell'interfaccia per computer dei rotori Yaesu (set di comandi).", "https://www.yaesu.com"),
    ("Espressif, ESP-IDF", "documentazione dell'ADC dell'ESP32: limiti di ADC2 con il Wi-Fi, attenuazione e calibrazione.", "https://docs.espressif.com/projects/esp-idf/en/latest/esp32/api-reference/peripherals/adc_oneshot.html"),
    ("Hamlib", "protocollo rotctld e programma rotctl.", "https://github.com/Hamlib/Hamlib"),
    ("microHAM, ARCO", "manuale del controllore ARCO.", "https://www.microham.com"),
])
ard += [Spacer(1, 8), P(f"Costantino IC8TEM · YA-ROT 1.1.2 · {OGGI} · https://github.com/ic8tem/YA-ROT", "note")]

out = sys.argv[1] if len(sys.argv) > 1 else "."
os.makedirs(out, exist_ok=True)
build(os.path.join(out, "YA-ROT-Raspberry-server.pdf"), "Raspberry Pi come server dei rotori", "Comandare i rotori da tutti i PC della stazione, dal telefono e da remoto: perché, come e con quali precauzioni", rpi)
build(os.path.join(out, "YA-ROT-Arduino-ESP32.pdf"), "Interfacce Arduino ed ESP32 per i rotori", "Ponte Prosistel in rete, interfaccia GS-232, rotctld su ESP32 — principi, protocolli, collegamenti, collaudo", ard)
print("ok")
