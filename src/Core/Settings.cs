// YA-ROT - impostazioni in Dati/YA-ROT.json accanto al programma (mai AppData).
using System.Text.Json;
using System.Text.Json.Serialization;

namespace YaRot
{
    /// <summary>Una delle due configurazioni generali della mappa (continentale o mondiale).</summary>
    public sealed class MapProfile
    {
        public double RadiusKm = 3500;      // raggio della mappa: km dal centro al bordo
        public double RingKm = 500;         // passo dei cerchi di distanza
        public string Grid = "quadrati";    // nessuna | campi | quadrati
        public bool GridLabels = true;
        public bool Borders = true;
        public bool HighDetail = true;      // Natural Earth 1:10M invece di 1:50M
        public bool Graticule = false;      // meridiani e paralleli ogni 10°
    }

    /// <summary>Settore in cui l'antenna non deve puntare né passare (ostacoli, cavi, tetto…). Gradi geografici.</summary>
    public sealed class Sector
    {
        public double From, To;             // da From a To in senso orario
        public string Note = "";
        public bool Contains(double az)
        {
            az = Geo.Norm360(az); double f = Geo.Norm360(From), t = Geo.Norm360(To);
            return f <= t ? az >= f && az <= t : az >= f || az <= t;
        }
    }

    public sealed class RotorSettings
    {
        public string Type = "Prosistel";   // Prosistel | GS-232A | GS-232B | SPID Rot2Prog | SPID Rot1Prog | EasyComm I | EasyComm II | DCU-1 | rotctld
        public string Port = "COM3";
        public int Baud = 9600;
        public bool Dtr = true, Rts = true;
        public bool HasElevation = false;
        // 0.6.0 (IC8TEM 10/12/2026): rotori a 360° con il fine corsa a Sud («nord passante»): da 283° a 87° si gira passando per il Nord
        public bool NorthPassing = false;
        // Prosistel
        public string ProsistelIdAz = "A", ProsistelIdEl = "B";
        public double ProsistelMult = 1;    // 1 modelli D, 10 Combi-Track
        public int ProsistelStop = 977;    // 0.7.6: G977 arresto dolce, G999 immediato (documento ufficiale CBOX); 997 non è previsto
        // 1.0.1 (IC8TEM 14/12/2026): Yaesu GS-232: overlap dopo il Nord, 90° per tutti gli Yaesu dei manuali (450° in tutto); 0 = rotore limitato a 360°
        public int YaesuOverlap = 90;
        public int ProsistelOverlap = 0;     // 0.7.0: overlap impostato nel controllore Prosistel (°); il controllore legge e accetta 0…359 e sceglie lui il giro
        // rotctld (Hamlib in rete)
        public string Host = "127.0.0.1";
        public int TcpPort = 4533;
        // 0.7.6: libreria Hamlib: numero del modello (come rotctl -m), cartella della DLL, parametri in più (nome=valore, …)
        public int HamlibModel = 1; public string HamlibFolder = ""; public string HamlibConf = "";
        public bool Hamlib5;   // 0.7.6: di serie Hamlib 4 (stabile); Hamlib 5 (in sviluppo) solo se scelta
        public bool AutoSpeed = true;   // 0.7.6: GS-232B, X1 sotto 20° e X4 oltre
        // 1.1 (IC8TEM 24/12/2026): rampa a tratti, «fermo, partenza 1 (tempo e percentuale), partenza 2, scorrimento,
        // arrivo 2, arrivo 1, stop»; dove il controllore accetta la velocità durante il giro (GS-232B, rotctld)
        public List<string> Bands = new List<string>();   // 1.1.3: bande in cui gira (vuota = tutte), vedi Bands.cs
        public bool RampOn = false;
        public double RampS1Sec = 1, RampS1Pct = 50, RampS2Sec = 1, RampS2Pct = 75;
        public double RampE2Sec = 2, RampE2Pct = 75, RampE1Sec = 1, RampE1Pct = 50;
        public double RampCruiseDps = 0;   // velocità al 100% misurata (°/s); 0 = ancora da misurare
        public bool Network;   // 0.7.6: protocollo del controllore via rete TCP (Host:TcpPort) invece della porta seriale
        public int PollMs = 1000;
        // escursione: se Auto, dai dati del driver (come Hamlib) o da rotctld; altrimenti quella scritta qui
        public bool RangeAuto = true;
        public double MinAz = 0, MaxAz = 360;
        public bool UseOverlap = true;      // con escursione oltre 360° sceglie il giro più corto dentro i limiti
        public double MinEl = 0, MaxEl = 90;
        public double AzOffset = 0;         // correzione: azimut vero = letto + offset
        public double TrackStepAz = 3, TrackStepEl = 3;  // in inseguimento si muove solo oltre questi scarti
        public double ParkAz = 0;
    }

    /// <summary>0.7.6: un rotore in più su un'altra porta, mosso insieme al principale.</summary>
    /// <summary>0.7.6: percorso a tappe: «nome ; az/sec, az/sec, … [; ripeti]».</summary>
    public sealed class RouteDef
    {
        public string Name = ""; public bool Repeat;
        public List<(double Az, int Sec)> Steps = new();

        public static RouteDef Parse(string line)
        {
            if (string.IsNullOrWhiteSpace(line)) return null;
            var p = line.Split(';');
            if (p.Length < 2) return null;
            var r = new RouteDef { Name = p[0].Trim(), Repeat = p.Skip(2).Any(x => x.Trim().StartsWith("ripet", StringComparison.OrdinalIgnoreCase) || x.Trim().StartsWith("repeat", StringComparison.OrdinalIgnoreCase)) };
            foreach (var st in p[1].Split(','))
            {
                var ab = st.Trim().Split('/');
                if (ab.Length == 0 || !double.TryParse(ab[0].Trim().TrimEnd('°'), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var az)) continue;
                int sec = ab.Length > 1 && int.TryParse(ab[1].Trim().TrimEnd('s'), out var s) ? Math.Clamp(s, 0, 86400) : 30;
                r.Steps.Add((Geo.Norm360(az), sec));
            }
            return r.Name != "" && r.Steps.Count > 0 ? r : null;
        }

        public string Describe() => string.Join(" → ", Steps.Select(s => $"{s.Az:0}° {s.Sec}s")) + (Repeat ? " ↻" : "");
    }

    /// <summary>0.7.6: una direzione puntata (cronologia, ultime 20).</summary>
    public sealed class HistoryItem
    {
        public double Az; public string Label = ""; public DateTime Utc;
    }

    public sealed class ExtraRotor
    {
        public bool Enabled = true;
        public string Name = "";
        public string Color = "#E8A33D";
        public double Offset;   // 0.7.6: gradi aggiunti alla direzione comune (180 = direzione opposta, antenna posteriore)
        public RotorSettings R = new RotorSettings();
    }

    /// <summary>Un relè della scheda: nome, antenna collegata, settore per le antenne fisse, bande, blocco TX.</summary>
    public sealed class Memory
    {
        public string Name = "", Target = "";      // Target: azimut in gradi oppure locatore

        /// <summary>1.1.4: sembra un nominativo (lettere e cifre, almeno una cifra, non un locatore né un numero).</summary>
        public static bool LooksLikeCall(string t)
        {
            t = (t ?? "").Trim().ToUpperInvariant();
            if (t.Length < 3 || t.Length > 14 || Locator.IsValid(t)) return false;
            return System.Text.RegularExpressions.Regex.IsMatch(t, @"^([A-Z0-9]{1,4}/)?[A-Z0-9]{0,3}[0-9][A-Z]{1,4}(/[A-Z0-9]{1,4})?$") && t.Any(char.IsLetter);
        }

        /// <summary>1.1.4: «vesuvio 26 ;» (bersaglio scritto nel nome, vecchia casella di testo) diventa nome «vesuvio», bersaglio «26».</summary>
        public static void Repair(Memory m)
        {
            m.Name = (m.Name ?? "").Trim(); m.Target = (m.Target ?? "").Trim();
            if (m.Target != "") return;
            var x = System.Text.RegularExpressions.Regex.Match(m.Name, @"^(.*\S)\s+(\d{1,3}(?:[.,]\d+)?°?|[A-Ra-r]{2}\d{2}(?:[A-Xa-x]{2}(?:\d{2}(?:[A-Xa-x]{2})?)?)?)$");
            if (x.Success) { m.Name = x.Groups[1].Value.Trim(); m.Target = x.Groups[2].Value.Trim(); }
        }
        public override string ToString() => Name;
    }

    public sealed class RelayDef
    {
        public string Name = "";
        public int Antenna = -1;               // indice dell'antenna sul rotore (-1 = nessuna)
        public string Sector = "";             // "30-60": settore di azimut di un'antenna fissa
        public string Bands = "";              // "3.5 14 144": bande in MHz (parte intera della frequenza; 1.8 e 3.5 per 160 e 80 m)
        public bool TxBlock;                   // acceso mentre il rotore gira
    }

    public sealed class RelaySettings
    {
        public string Type = "KMTronic WEB";   // KMTronic WEB | KMTronic UDP | KMTronic USB | Modbus RTU | Modbus TCP
        public int Channels = 8;
        public string Host = "192.168.1.199";
        public int Port = 80;
        public string User = "admin", Password = "admin";
        public string SerialPort = "COM5";
        public int Baud = 9600;
        public int ModbusAddress = 1;
        public bool Interlock = true;          // antenne e settori: uno solo acceso
        public bool SectorsWithoutRotor = true;
        public bool OffAtStart = false;
        public bool OneAtATime = true;         // 1.2.2: un relè alla volta (commutatore d'antenna): acceso il nuovo, spento il precedente
        public int PollMs = 1000;
        public List<RelayDef> Relays = new List<RelayDef>();
    }

    public sealed class UdpSettings
    {
        public bool PstEnabled = true; public int PstPort = 12000;            // compatibile PstRotator (<PST>…</PST>), risposta su porta+1
        public bool N1mmEnabled = true; public int N1mmPort = 12040;          // N1MM Logger+ rotor
        public bool WinTestEnabled = true; public int WinTestPort = 9871;     // Win-Test / AirScout (SETAZIMUTH)
        public bool AirScoutEnabled = true; public int AirScoutPort = 9872;   // AirScout (SETAZIMUTH, SETELEVATION, SETAZEL)
        public bool WsjtEnabled = false; public string WsjtAddress = "127.0.0.1"; public int WsjtPort = 2237;   // WSJT-X / JTDX / MSHV
        public bool WsjtForward = false; public string WsjtForwardAddress = "127.0.0.1"; public int WsjtForwardPort = 2238;
        public bool FollowWsjtDx = false;   // ruota da solo verso il DX scelto in WSJT-X
        public bool AcceptRemote = true;    // i comandi da UDP e dai file di stato muovono il rotore
        public bool RotctldEnabled = true; public int RotctldPort = 4533; public bool RotctldLan = false;   // 0.7.0: server rotctld (Hamlib)
        public bool RotctldPerRotor = true;   // 0.7.6: un rotctld in più per ogni rotore in più (porta +1, +2, +3)
        public bool WebEnabled = false; public int WebPort = 8073; public bool WebLan = true; public string WebPassword = "";   // 0.7.6: pagina web
        // file di stato dei programmi FT8 (wsjtx_status.txt di WSJT-X, JTDX, NBMODES-IC8TEM; mshv_status.txt di MSHV)
        public bool StatusFilesEnabled = true;
        public List<string> StatusFiles = new List<string>();
        public bool FollowStatusFiles = true;   // quando nel programma FT8 si sceglie una stazione, l'antenna gira verso di lei
        // 1.0.4 (IC8TEM 16/12/2026): bande su cui seguire i programmi FT8 (vuoto = tutte); "HF", "50", "70", "144", "432", "1296", "2300"
        public List<string> FollowBands = new List<string>();
        // 1.1 (IC8TEM 24/12/2026): «movimento automatico da NBMODES, JTDX, WSJT-X, MSHV senza clic per partire»
        public int HandHoldSec = 60;        // dopo un comando a mano i programmi aspettano (0 = mai)
        public bool HandHoldAuto = true;    // finita l'attesa, si va da soli sull'ultima stazione chiesta (false = pulsante «Vai su…?»)
    }

    public sealed class Preset { public string Name = ""; public double Az; }

    /// <summary>Un'antenna sul rotore: offset rispetto alla direzione del rotore (0…359°), lobo e colore.</summary>
    public sealed class AntennaDef
    {
        public string Name = "Antenna";
        public double Offset;              // l'antenna punta a (direzione del rotore + offset)
        public double BeamWidth = 32;      // apertura a −3 dB
        public bool Bidirectional;         // dipolo: due lobi opposti
        public string Color = "#1F6FD1";
    }

    public sealed class AppSettings
    {
        public string Locator = "JN70CN";
        public double HeightM = 10;
        public bool HeightManual = false;          // altezza dell'antenna s.l.m. scritta a mano: vale quella, non suolo + antenna (IC8TEM 10/12/2026)
        public string Call = "";
        public int Schema = 0;
        public string MapMode = "continentale";   // continentale | mondiale | eccentrica (1.2)
        public string EccCenter = "";             // 1.2: centro della mappa eccentrica (locatore; vuoto = il QTH)
        public MapProfile Continental = new MapProfile();
        public MapProfile World = new MapProfile { RadiusKm = 20015, RingKm = 2500, Grid = "campi", HighDetail = false, Graticule = false };
        public bool ShowGrayline = true, ShowSunMoon = true, ShowLobe = true, ShowSectors = true, ShowSources = false;
        public double BeamWidth = 32;              // apertura del lobo a −3 dB (gradi)
        public double AntennaAglM = 8;             // altezza dell'antenna sul suolo (orizzonte dal terreno)
        public double GroundAslM = double.NaN;     // quota del suolo al QTH (Copernicus DEM GLO-90), NaN = non ancora letta
        public string GroundLocator = "";          // locatore per cui è stata letta la quota del suolo
        public bool FirstRunDone = false;
        // viste: striscia orizzontale, striscia verticale o finestra con la mappa
        public bool CompactStart = false;          // 1.4: chiuso con la sola striscia (mappa nascosta): riparte così
        public bool SideStripOff = false;          // 1.4: fascia a lato chiusa con il pulsante Striscia: riparte senza
        public string View = "orizzontale";        // orizzontale | verticale | mappa
        public string StripEdgeH = "basso";        // basso | alto
        public string StripEdgeV = "destra";       // destra | sinistra
        // striscia orizzontale regolabile (IC8TEM 10/12/2026): altezza, larghezza (0 = tutto lo schermo) e bordo sinistro (-1 = a sinistra)
        public int StripOpacity = 100;   // 0.7.6: opacità della fascia (40…100 %)
        public int DaySchema = 0;        // 0.7.6: tema da riprendere quando si esce dal tema notte con il pulsante 🌙
        public int StripHPx = 108, StripWPx = 0, StripXPx = -1, StripYPx = -1;   // StripYPx >= 0: posizione libera sullo schermo
        public double DialRadiusKm = 0;            // mappa stilizzata nell'orologio azimutale: 0 = mondo intero
        public bool DialShowKm = true;             // scrive la distanza della direzione puntata
        // antenne sul rotore (fino a 4)
        public List<AntennaDef> Antennas = new List<AntennaDef>();
        public int ActiveAntenna = 0;
        // propagazione (da YA-GT)
        public bool ShowKc2g = false, ShowAurora = false;
        public string Kc2gMetric = "mufd";         // mufd | fof2
        public int OverlayAlpha = 70;
        public string Continent = "";              // vuoto = dal cty.dat o dal locatore
        // moduli: quello che non serve si spegne e non scarica niente (programma snello)
        public bool ModSatellites = true, ModSky = true, ModProp = true, ModUdp = true, ModHorizon = true, ModRelays = false, ModTray = true;
        public bool AutoStartOs;
        public List<ExtraRotor> ExtraRotors = new List<ExtraRotor>();
        public string LastRunVersion = "";  // 1.2: ultima versione avviata, per mostrare le novità dopo l'aggiornamento
        public bool BandsAsked = false;   // 1.1.3: si è già chiesto in quali bande girano i rotori
        public string MainRotorName = "R1";     // 0.7.6: nome del rotore principale (scelta del rotore, N1MM <rotor>)
        public int RotorTarget = -1;            // 0.7.6: quale rotore comandare: -1 tutti, 0 il principale, 1…3 i rotori in più   // 0.7.6: fino a 3 rotori in più   // 0.7.6: avvio automatico con il sistema operativo
        public RelaySettings Relay = new RelaySettings();
        public WindSettings Wind = new WindSettings();   // 1.4: vento forte e parcheggio
        public string Language = "";               // vuoto = quella del sistema
        public string ZoneSet = "popolose";         // popolose | completo (capitali e città, per es. 50 MHz) | mio
        public List<string> ZonesShown = new List<string>();
        public string SideStrip = "";                 // 0.7.0: con la vista "mappa", finestra a lato insieme: "" | verticale | orizzontale
        public bool StripFloat = false;               // 0.7.0: la finestra a lato si sposta liberamente, stessa misura, senza aggancio ai bordi
        public bool CitiesShow = true;                // 0.7.0: città della propria nazione come pillole (Natural Earth)
        public int CitiesCount = 12;
        public string CitiesMode = "";                // 1.0.5: "nazione", "hf" (capitali del mondo), "vhf" (città entro CitiesKm); "" = da chiedere
        public int CitiesKm = 1500;                   // 1.0.5: raggio del criterio VHF (1000, 1500, 2000, 2500)
        public string CitiesCountry = "";             // vuoto = dalla posizione del locatore   // vuoto = zone di serie (le più popolose del proprio continente e le DX)
        public bool ShowOverlapArc = true;         // 1.0.5: arco arancio della zona di overlap su mappa e quadranti (a scelta)
        public bool ShowHorizon = true;            // mostra dove l'orizzonte è chiuso (solo informativo)
        public double HorizonClosedDeg = 1.0;      // oltre questa elevazione l'orizzonte si considera chiuso
        public List<Sector> Sectors = new List<Sector>();
        public RotorSettings Rotor = new RotorSettings();
        public UdpSettings Udp = new UdpSettings();
        public MsSettings Ms = new MsSettings();   // 0.7.6: meteor scatter, puntamento sul punto caldo
        public string Call3Path = "";              // vuoto = Dati/CALL3.TXT accanto al programma
        public List<Preset> Presets = new List<Preset>
        {
            new Preset { Name = "N", Az = 0 }, new Preset { Name = "NE", Az = 45 }, new Preset { Name = "E", Az = 90 }, new Preset { Name = "SE", Az = 135 },
            new Preset { Name = "S", Az = 180 }, new Preset { Name = "SO", Az = 225 }, new Preset { Name = "O", Az = 270 }, new Preset { Name = "NO", Az = 315 },
        };
        public double FreqMHz = 144.300;           // frequenza di lavoro (flussi delle radiosorgenti)
        public int TrackIntervalS = 2;
        // 1.1: finestrina Luna
        public bool MoonWindowOpen = false, MoonWindowTopmost = true, MoonParkAtSet = false;
        public int MoonWindowX = -1, MoonWindowY = -1;
        public string TleUrl = "https://celestrak.org/NORAD/elements/gp.php?GROUP=amateur&FORMAT=tle";
        public double TleMaxAgeH = 12;
        public string LastSatellite = "";
        public string LastSource = "Cas A";
        public double WinW = 900, WinH = 600;
        public int WinX = int.MinValue, WinY = int.MinValue; public bool WinMax;   // posizione e stato della finestra (richiesta di IC8TEM del 20-25/12/2026)
        public bool AutoConnect = false;
        public bool ShowAdvanced = false;   // 1.0.2: impostazioni avanzate visibili (di serie solo quelle di base)
        public bool AutoUpdate = true;
        // 0.6.0 (IC8TEM 10/12/2026)
        public int AutoParkMin = 0;                // parcheggio dopo N minuti di fermo (0 = spento)
        // 0.7.6: sicurezza della rotazione
        public int SafetyMaxSec = 120;             // STOP se il rotore gira più di N secondi senza arrivare (0 = spento)
        public int SafetyStallSec = 10;            // STOP se la posizione non cambia per N secondi dopo un comando (0 = spento)
        public int SafetyRetries = 2;              // 1.4: prima dello STOP si ripete il comando fino a N volte se il rotore è fermo lontano dal bersaglio
        public bool ConfirmBigTurn = true;         // chiede conferma per rotazioni oltre 180° comandate a mano
        // 0.7.6: contatori per la manutenzione e cronologia delle direzioni
        public double StatSeconds, StatDegrees;    // tempo di rotazione e gradi percorsi in totale (rotore principale)
        public List<HistoryItem> History = new List<HistoryItem>();
        public bool ParkOnExit = false;            // parcheggio alla chiusura
        public List<Memory> Memories = new List<Memory>();   // memorie di puntamento personali
        // 0.7.6: percorsi a tappe, una riga per percorso: «nome ; azimut/secondi, azimut/secondi, … [; ripeti]»
        public List<string> Routes = new List<string> { "Giro d'ascolto ; 0/60, 90/60, 180/60, 270/60" };
        public List<Memory> QuickSlots = new List<Memory>();    // 0.7.0: 6 pulsanti di puntamento a scelta (vuoti = da riempire con un clic)
        public bool N1mmSend = false; public string N1mmSendAddress = "127.0.0.1"; public int N1mmSendPort = 13010; public string N1mmRotorName = "YA-ROT";
        public int StripVWPx = 200, StripVHPx = 0, StripVXPx = -1, StripVYPx = -1;   // striscia verticale regolabile (0/-1 = di serie)
        public double MapTextScale = 1.0;          // grandezza delle scritte della mappa (si somma all'adattamento automatico ai monitor grandi)
        public string BeaconUrl = "", BeaconBands = "1296,2320,3400,5760,10368,24048,47088";
        public bool BeaconOnlyReach = true; public int BeaconMaxKm = 0; public double BeaconRadiusKm = 700;
        public string StripPanel = "zone";         // striscia: zone | beacon             // controllo delle versioni nuove su GitHub con avviso (setup firmato)

        [JsonIgnore] public MapProfile Map => MapMode == "mondiale" ? World : Continental;
        [JsonIgnore] public AntennaDef Antenna => Antennas[Math.Max(0, Math.Min(Antennas.Count - 1, ActiveAntenna))];

        // ------------------------------------------------------------ percorsi

        public static string AppDir
        {
            get
            {
                try { return AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar); }
                catch { return "."; }
            }
        }

        static string _dataDir;
        /// <summary>Dati/ accanto al programma; se non è scrivibile (per es. dentro un pacchetto Mac) la cartella YA-ROT nella home.</summary>
        public static string DataDir
        {
            get
            {
                if (_dataDir != null) return _dataDir;
                string baseDir = AppDir;
                int app = baseDir.IndexOf(".app" + Path.DirectorySeparatorChar + "Contents", StringComparison.Ordinal);
                if (app > 0) baseDir = Path.GetDirectoryName(baseDir.Substring(0, app + 4)) ?? baseDir;   // macOS: Dati accanto a YA-ROT.app
                string d = Path.Combine(baseDir, "Dati");
                try
                {
                    Directory.CreateDirectory(d);
                    string probe = Path.Combine(d, ".prova");
                    File.WriteAllText(probe, "ok"); File.Delete(probe);
                }
                catch
                {
                    d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "YA-ROT");
                    try { Directory.CreateDirectory(d); } catch { }
                }
                return _dataDir = d;
            }
        }

        public string Call3File => string.IsNullOrWhiteSpace(Call3Path) ? Path.Combine(DataDir, "CALL3.TXT") : Call3Path;

        // NaN (quota del suolo non ancora letta) e infiniti si scrivono come "NaN": prima il salvataggio falliva in silenzio
        static readonly JsonSerializerOptions Opt = new JsonSerializerOptions { IncludeFields = true, WriteIndented = true, NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowNamedFloatingPointLiterals };
        public static string FilePath => Path.Combine(DataDir, "YA-ROT" + Instance.Suffix + ".json");

        /// <summary>1.0.6 (IC8TEM 18/12/2026): copia di sicurezza dell'ultimo file buono, accanto alle impostazioni.</summary>
        public static string BackupPath => FilePath + ".bak";
        /// <summary>Avviso da mostrare all'avvio se il file era rovinato ("" = tutto bene): chiave e valori,
        /// tradotti dopo, quando la lingua (che sta nelle impostazioni) è caricata.</summary>
        public static string LoadNote = "";
        public static object[] LoadNoteArgs = Array.Empty<object>();

        /// <summary>Legge le impostazioni di un'altra istanza senza toccarle (null se mancano o sono rovinate).</summary>
        public static AppSettings Peek(string path) { try { return TryRead(path); } catch { return null; } }

        static AppSettings TryRead(string path)
        {
            if (!File.Exists(path)) return null;
            string txt = File.ReadAllText(path);
            if (string.IsNullOrWhiteSpace(txt)) throw new InvalidDataException("file vuoto");
            return JsonSerializer.Deserialize<AppSettings>(txt, Opt) ?? throw new InvalidDataException("file non valido");
        }

        public static AppSettings Load()
        {
            try
            {
                var s = TryRead(FilePath);
                if (s != null) { s.Fix(); return s; }
            }
            catch (Exception ex)
            {
                // file rovinato (crash o mancanza di corrente durante il salvataggio): si tiene da parte e si riparte dalla copia
                ErrorLog.Write("lettura impostazioni", ex);
                string bad = FilePath + ".rovinato-" + DateTime.Now.ToString("yyyyMMdd-HHmmss");
                try { File.Copy(FilePath, bad, true); } catch { }
                try
                {
                    var b = TryRead(BackupPath);
                    if (b != null)
                    {
                        b.Fix();
                        LoadNote = "Il file delle impostazioni era rovinato: ho ripreso la copia di sicurezza del {0}. Il file rovinato è in {1}";
                        LoadNoteArgs = new object[] { File.GetLastWriteTime(BackupPath).ToString("dd/MM/yyyy HH:mm"), Path.GetFileName(bad) };
                        return b;
                    }
                }
                catch (Exception ex2) { ErrorLog.Write("lettura copia delle impostazioni", ex2); }
                LoadNote = "Il file delle impostazioni era rovinato e la copia di sicurezza manca: riparto dalle impostazioni di serie. Il file rovinato è in {0}";
                LoadNoteArgs = new object[] { Path.GetFileName(bad) };
            }
            if (Instance.N > 1)
            {
                // nuova istanza: si parte dalla prima, con porte UDP diverse e senza rotore collegato in automatico
                AppSettings f = null;
                try { string p1 = Path.Combine(DataDir, "YA-ROT.json"); if (File.Exists(p1)) f = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(p1), Opt); } catch { }
                f ??= new AppSettings(); f.Fix();
                int k = 10 * (Instance.N - 1);
                f.Udp.PstPort += k; f.Udp.N1mmPort += k; f.Udp.WinTestPort += k; f.Udp.AirScoutPort += k;
                f.Udp.WsjtEnabled = false; f.Udp.WsjtForward = false;
                f.AutoConnect = false; f.FirstRunDone = true;
                f.ModRelays = false;
                return f;
            }
            var n = new AppSettings(); n.Fix(); return n;
        }

        void Fix()
        {
            Continental ??= new MapProfile(); World ??= new MapProfile { RadiusKm = 20015, RingKm = 2500, Grid = "campi", HighDetail = false };
            Rotor ??= new RotorSettings();
            // su Linux e Mac «COM3» non esiste: si propone il primo adattatore USB trovato
            if (!OperatingSystem.IsWindows() && Rotor.Port.StartsWith("COM", StringComparison.OrdinalIgnoreCase)) Rotor.Port = SerialPorts.Default(); Udp ??= new UdpSettings(); Sectors ??= new List<Sector>(); Presets ??= new List<Preset>();
            World.RadiusKm = Math.Max(1000, Math.Min(20015, World.RadiusKm));
            Continental.RadiusKm = Math.Max(100, Math.Min(20015, Continental.RadiusKm));
            BeamWidth = Math.Max(1, Math.Min(180, BeamWidth));
            ZonesShown ??= new List<string>();
            // 1.0.2 (IC8TEM 15/12/2026): cinque viste: fascione orizzontale o verticale con la mappa, solo la mappa,
            // solo il fascione orizzontale, solo il fascione verticale (View = "orizzontale" / "verticale", senza mappa)
            if (View != "orizzontale" && View != "verticale") View = "mappa";
            SideStrip ??= "";
            ExtraRotors ??= new List<ExtraRotor>();
            Ms ??= new MsSettings();
            History ??= new List<HistoryItem>(); History.RemoveAll(h => h == null);
            Routes ??= new List<string>();
            // 0.7.6: 997 (Hamlib) non è un comando del controllore Prosistel: si passa allo STOP dolce 977
            foreach (var r in new[] { Rotor }.Concat(ExtraRotors.Select(x => x.R))) if (r.ProsistelStop == 997 || r.ProsistelStop == 9777 || r.ProsistelStop == 9999) r.ProsistelStop = 977;
            ExtraRotors.RemoveAll(x => x == null);
            foreach (var x in ExtraRotors) { x.R ??= new RotorSettings(); x.Name ??= ""; x.Color ??= "#E8A33D"; }
            foreach (var r in new[] { Rotor }.Concat(ExtraRotors.Select(x => x.R))) r.Bands ??= new List<string>();
            if (ExtraRotors.Count > 3) ExtraRotors.RemoveRange(3, ExtraRotors.Count - 3);
            Memories ??= new List<Memory>();
            Memories.RemoveAll(m => m == null);
            foreach (var m in Memories) Memory.Repair(m);
            QuickSlots ??= new List<Memory>(); while (QuickSlots.Count < 6) QuickSlots.Add(new Memory()); if (QuickSlots.Count > 6) QuickSlots.RemoveRange(6, QuickSlots.Count - 6);
            for (int i = 0; i < 6; i++) QuickSlots[i] ??= new Memory(); StripVWPx = Math.Max(150, Math.Min(400, StripVWPx)); MapTextScale = Math.Max(0.7, Math.Min(2.5, MapTextScale));
            Relay ??= new RelaySettings(); Relay.Relays ??= new List<RelayDef>();
            Wind ??= new WindSettings(); if (Wind.Unit != "mph" && Wind.Unit != "kn") Wind.Unit = "kmh";
            Wind.Threshold = Math.Clamp(Wind.Threshold, 5, 300); Wind.EveryMin = Math.Clamp(Wind.EveryMin, 5, 180); Wind.DirTolerance = Math.Clamp(Wind.DirTolerance, 5, 180);
            Relay.Channels = Relay.Channels > 8 ? 16 : 8;
            while (Relay.Relays.Count < 16) Relay.Relays.Add(new RelayDef { Name = "Relè " + (Relay.Relays.Count + 1) });
            // 1.4 (IC8TEM 30/12/2026): gli 80 m si scrivono 3.5 (non 3); 3,5 con la virgola diventa 3.5
            foreach (var r in Relay.Relays)
                if (!string.IsNullOrWhiteSpace(r.Bands))
                    r.Bands = string.Join(" ", r.Bands.Replace("3,5", "3.5").Split(new[] { ' ', ',', ';' }, StringSplitOptions.RemoveEmptyEntries).Select(x => x == "3" ? "3.5" : x));
            Antennas ??= new List<AntennaDef>();
            if (Antennas.Count == 0) Antennas.Add(new AntennaDef { Name = "Antenna principale", BeamWidth = BeamWidth });
            if (Antennas.Count > 4) Antennas = Antennas.Take(4).ToList();
            foreach (var a in Antennas) { a.Offset = Geo.Norm360(a.Offset); a.BeamWidth = Math.Max(1, Math.Min(360, a.BeamWidth)); }
            ActiveAntenna = Math.Max(0, Math.Min(Antennas.Count - 1, ActiveAntenna));
            if (!double.IsFinite(WinW) || WinW < 400) WinW = 900;
            if (!double.IsFinite(WinH) || WinH < 300) WinH = 600;
            if (View != "verticale" && View != "mappa") View = "orizzontale";
        }

        public void Save()
        {
            try
            {
                string tmp = FilePath + ".tmp";
                File.WriteAllText(tmp, JsonSerializer.Serialize(this, Opt));
                // 1.0.6: prima di sostituirlo, l'ultimo file buono diventa la copia di sicurezza; poi la sostituzione in un colpo
                if (File.Exists(FilePath))
                {
                    try { if (TryRead(FilePath) != null) File.Copy(FilePath, BackupPath, true); } catch { }
                    File.Replace(tmp, FilePath, null, true);
                }
                else File.Move(tmp, FilePath);
            }
            catch (Exception ex) { ErrorLog.Write("salvataggio impostazioni", ex); SaveError?.Invoke(L.F("Impostazioni non salvate in {0}: {1}", FilePath, ex.Message)); }
        }

        /// <summary>0.7.4: se le impostazioni non si possono scrivere (cartella senza permessi) lo si dice nella finestra.</summary>
        public static event Action<string> SaveError;
    }
}
