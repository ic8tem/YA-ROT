// YA-ROT - ascolti UDP e file di stato dei programmi digitali:
//  · compatibile PstRotator (porta 12000, <PST><AZIMUTH>…</AZIMUTH></PST>, risposta "AZ:…" su porta+1)
//  · N1MM Logger+ (porta 12040, <N1MMRotor><goazi>…</goazi></N1MMRotor>)
//  · Win-Test e AirScout (porte 9871 e 9872: SETAZIMUTH, SETELEVATION, SETAZEL, come in AirScout/WinTest.cs di DL2ALF):
//    AirScout manda l'azimut anche da solo, quindi l'inseguimento degli aerei funziona pure senza rotore di elevazione
//  · WSJT-X / JTDX / MSHV / NBMODES in UDP (porta 2237, messaggio Status: DX Call e DX Grid)
//  · file di stato wsjtx_status.txt / mshv_status.txt (freq;modo;DX call;rapporto;modo;DX grid); 1.0.4: NBMODES-IC8TEM con l'HOT
//    acceso in un modo MS aggiunge azimut HOT;A|B;lato (es. 144.36;MSK144;IK0ABC;26;MSK144;JN61;262;A;S), solo nel suo
//    nbmodes_status.txt: wsjtx_status.txt resta di sei campi come WSJT-X. Se in una cartella ci sono tutti e due si legge
//    nbmodes_status.txt
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;

namespace YaRot
{
    public sealed class RemoteCommand
    {
        public string Source = "";
        public double? Az, El;
        public bool Stop, Park;
        public string Grid = "", Call = "";
        public string Mode = "";   // 1.0.1: modo del programma FT8 (MSK144, FSK441…), per seguire l'HOT di MSHV e NBMODES
        public double? HotAz; public string HotSide = "";   // 1.0.4: azimut HOT e lettera A/B scritti da NBMODES nel file di stato
        public bool FromStatusFile;   // 1.0.4: comando letto da un file di stato (non da UDP)
        public double FreqMHz;   // frequenza della radio (dai programmi FT8), 0 = sconosciuta
        public string Rotor = "";   // 0.7.6: nome del rotore (N1MM <rotor>), vuoto = quello scelto in YA-ROT
        public int RotorNumber = -1;   // 0.7.6: numero del rotore (Win-Test/AirScout: 0 = il primo)
        public string Sat = ""; public bool? Aos;   // 0.7.6: PreviSat <PREVISAT><SAT>…</SAT><AOS>0|1</AOS>
    }

    public sealed class Listeners : IDisposable
    {
        readonly List<UdpClient> _socks = new List<UdpClient>();
        CancellationTokenSource _cts;
        public Func<(double? az, double? el)> Position;
        public event Action<RemoteCommand> Command;
        public event Action<string> Log;
        public readonly List<string> Active = new List<string>();
        public readonly List<string> Errors = new List<string>();

        public void Start(UdpSettings u)
        {
            Stop();
            _cts = new CancellationTokenSource();
            Active.Clear(); Errors.Clear();
            if (u.PstEnabled) Listen("PstRotator", "0.0.0.0", u.PstPort, OnPst);
            if (u.N1mmEnabled) Listen("N1MM", "0.0.0.0", u.N1mmPort, OnN1mm);
            if (u.WinTestEnabled) Listen("Win-Test", "0.0.0.0", u.WinTestPort, OnWinTest);
            if (u.AirScoutEnabled && !(u.WinTestEnabled && u.AirScoutPort == u.WinTestPort)) Listen("AirScout", "0.0.0.0", u.AirScoutPort, OnWinTest);
            if (u.WsjtEnabled)
            {
                _fwd = u.WsjtForward ? (u.WsjtForwardAddress, u.WsjtForwardPort) : (null, 0);
                Listen("WSJT-X", u.WsjtAddress, u.WsjtPort, OnWsjt);
            }
        }

        (string host, int port) _fwd;

        void Listen(string name, string address, int port, Action<byte[], IPEndPoint, UdpClient, string> handler)
        {
            try
            {
                var ip = IPAddress.Parse(string.IsNullOrWhiteSpace(address) ? "0.0.0.0" : address.Trim());
                bool multicast = ip.AddressFamily == AddressFamily.InterNetwork && (ip.GetAddressBytes()[0] & 0xF0) == 0xE0;
                var c = new UdpClient(AddressFamily.InterNetwork);
                c.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
                c.EnableBroadcast = true;
                c.Client.Bind(new IPEndPoint(multicast ? IPAddress.Any : ip, port));
                if (multicast) c.JoinMulticastGroup(ip);
                _socks.Add(c);
                Active.Add($"{name} {port}");
                var ct = _cts.Token;
                Task.Run(async () =>
                {
                    while (!ct.IsCancellationRequested)
                    {
                        UdpReceiveResult r;
                        try { r = await c.ReceiveAsync(); } catch { break; }
                        try { handler(r.Buffer, r.RemoteEndPoint, c, name); }
                        catch (Exception ex) { Log?.Invoke($"{name}: pacchetto non leggibile ({ex.Message})"); }
                    }
                });
            }
            catch (Exception ex) { Errors.Add($"{name} {port}: {ex.Message}"); }
        }

        public void Stop()
        {
            try { _cts?.Cancel(); } catch { }
            foreach (var s in _socks) { try { s.Close(); } catch { } }
            _socks.Clear();
        }

        public void Dispose() => Stop();

        static double? Num(string s) =>
            double.TryParse(s.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out double v) ? v : null;

        static string Tag(string xml, string tag)
        {
            var m = Regex.Match(xml, "<" + tag + ">(.*?)</" + tag + ">", RegexOptions.IgnoreCase | RegexOptions.Singleline);
            return m.Success ? m.Groups[1].Value.Trim() : null;
        }

        // ------------------------------------------------------------ PstRotator

        void OnPst(byte[] data, IPEndPoint from, UdpClient sock, string name)
        {
            string s = Encoding.ASCII.GetString(data);
            Log?.Invoke($"{name} da {from.Address}: {s.Trim()}");
            string body = Tag(s, "PST") ?? s;
            if (body.Contains("AZ?") || body.Contains("EL?"))
            {
                (double? az, double? el) p = Position != null ? Position() : (null, null);
                string reply = body.Contains("AZ?") ? "AZ:" + (p.az ?? 0).ToString("0.0", CultureInfo.InvariantCulture) : "EL:" + (p.el ?? 0).ToString("0.0", CultureInfo.InvariantCulture);
                try { var b = Encoding.ASCII.GetBytes(reply); sock.Send(b, b.Length, new IPEndPoint(from.Address, ((IPEndPoint)sock.Client.LocalEndPoint).Port + 1)); } catch { }
                return;
            }
            var cmd = new RemoteCommand { Source = name };
            var az = Tag(body, "AZIMUTH"); var el = Tag(body, "ELEVATION");
            if (az != null) cmd.Az = Num(az);
            if (el != null) cmd.El = Num(el);
            if (Tag(body, "STOP") != null) cmd.Stop = true;
            if (Tag(body, "PARK") != null) cmd.Park = true;
            var qra = Tag(body, "QRA"); if (!string.IsNullOrEmpty(qra)) cmd.Grid = qra;
            // PreviSat (inseguimento satelliti): nome del satellite e AOS; con AOS=0 il satellite è sotto l'orizzonte
            if (s.Contains("<PREVISAT>", StringComparison.OrdinalIgnoreCase))
            {
                cmd.Source = "PreviSat";
                cmd.Sat = Tag(s, "SAT") ?? "";
                var aos = Tag(s, "AOS"); if (aos != null) cmd.Aos = aos.Trim() == "1";
            }
            if (cmd.Az.HasValue || cmd.El.HasValue || cmd.Stop || cmd.Park || cmd.Grid != "" || cmd.Sat != "") Command?.Invoke(cmd);
        }

        // ------------------------------------------------------------ N1MM Logger+

        void OnN1mm(byte[] data, IPEndPoint from, UdpClient sock, string name)
        {
            string s = Encoding.UTF8.GetString(data);
            Log?.Invoke($"{name}: {s.Trim()}");
            var cmd = new RemoteCommand { Source = name };
            var go = Tag(s, "goazi");
            if (go != null) cmd.Az = Num(go);
            if (Tag(s, "stop") != null) cmd.Stop = true;
            cmd.Rotor = (Tag(s, "rotor") ?? "").Trim();   // con più rotori N1MM dice quale muovere
            if (cmd.Az.HasValue || cmd.Stop) Command?.Invoke(cmd);
        }

        // ------------------------------------------------------------ Win-Test / AirScout

        void OnWinTest(byte[] data, IPEndPoint from, UdpClient sock, string name)
        {
            string s = Encoding.ASCII.GetString(data, 0, Math.Max(0, data.Length - 1));   // l'ultimo byte è la somma di controllo
            int k = s.IndexOf(": ", StringComparison.Ordinal);
            if (k <= 0) return;
            string msg = s.Substring(0, k).Trim().ToUpperInvariant();
            if (msg != "SETAZIMUTH" && msg != "SETELEVATION" && msg != "SETAZEL") return;
            string tail = s.Substring(s.LastIndexOf('"') + 1).Trim('?', ' ', '\0');
            var nums = tail.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Select(Num).Where(v => v.HasValue).Select(v => v.Value).ToList();
            // formato " 00 123" oppure " 00 az el": il primo numero è il numero del rotore
            if (nums.Count < 2) return;
            var cmd = new RemoteCommand { Source = name == "AirScout" ? "AirScout" : name, RotorNumber = (int)nums[0] };
            if (msg == "SETAZIMUTH") cmd.Az = nums[1];
            else if (msg == "SETELEVATION") cmd.El = nums[1];
            else { cmd.Az = nums[1]; if (nums.Count > 2) cmd.El = nums[2]; }
            Log?.Invoke($"{name}: {msg} {string.Join(" ", nums.Skip(1).Select(v => v.ToString("0.0", CultureInfo.InvariantCulture)))}");
            Command?.Invoke(cmd);
        }

        // ------------------------------------------------------------ WSJT-X / JTDX / MSHV (QDataStream big-endian)

        string _lastDx = "", _lastGrid = "", _lastMode = "";
        double _lastFreq;

        void OnWsjt(byte[] data, IPEndPoint from, UdpClient sock, string name)
        {
            if (_fwd.host != null) { try { sock.Send(data, data.Length, _fwd.host, _fwd.port); } catch { } }
            if (data.Length < 12) return;
            int p = 0;
            uint U32() { uint v = (uint)(data[p] << 24 | data[p + 1] << 16 | data[p + 2] << 8 | data[p + 3]); p += 4; return v; }
            string Str() { uint n = U32(); if (n == 0xFFFFFFFF) return ""; var r = Encoding.UTF8.GetString(data, p, (int)n); p += (int)n; return r; }
            if (U32() != 0xADBCCBDA) return;
            U32(); uint type = U32(); string id = Str();
            if (type != 1) return;   // solo Status
            ulong dial = (ulong)U32() << 32 | U32();
            string mode = Str();     // modo
            string dx = Str().Trim().ToUpperInvariant();
            Str(); Str();            // rapporto, modo TX
            p += 3;                  // TX abilitata, in trasmissione, in decodifica
            p += 8;                  // Rx DF, Tx DF
            Str(); Str();            // DE call, DE grid
            string grid = p < data.Length ? Str().Trim().ToUpperInvariant() : "";
            if (dial > 0 && Math.Abs(dial / 1e6 - _lastFreq) > 0.0005) { _lastFreq = dial / 1e6; Command?.Invoke(new RemoteCommand { Source = string.IsNullOrEmpty(id) ? "WSJT-X" : id, FreqMHz = _lastFreq }); }
            if (dx == _lastDx && grid == _lastGrid && mode == _lastMode) return;
            _lastDx = dx; _lastGrid = grid; _lastMode = mode;
            if (dx == "") return;
            Log?.Invoke($"{id}: DX {dx} {grid}");
            Command?.Invoke(new RemoteCommand { Source = string.IsNullOrEmpty(id) ? "WSJT-X" : id, Call = dx, Grid = grid, Mode = mode });
        }
    }

    /// <summary>
    /// Legge i file di stato dei programmi FT8 (wsjtx_status.txt di WSJT-X, JTDX e NBMODES-IC8TEM, mshv_status.txt di MSHV):
    /// una riga "frequenza;modo;DX call;rapporto;modo;DX grid" che si aggiorna quando si sceglie una stazione.
    /// 1.0.4: NBMODES-IC8TEM scrive accanto nbmodes_status.txt, uguale ma con l'HOT in coda (solo li', verifica 451 R5-5 di
    /// NBMODES): se nella stessa cartella c'e' nbmodes_status.txt, wsjtx_status.txt non si legge.
    /// </summary>
    public sealed class StatusFileWatcher
    {
        readonly Dictionary<string, (DateTime t, string dx, string grid, string mode, string hot)> _seen = new Dictionary<string, (DateTime, string, string, string, string)>();
        readonly Dictionary<string, double> _freq = new Dictionary<string, double>();
        public event Action<RemoteCommand> Command;

        // 1.0.4: programmi (nome della cartella del file, come l'id UDP di WSJT-X) di cui esiste un file di stato letto qui
        readonly HashSet<string> _present = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public bool HasFileFor(string source) => !string.IsNullOrEmpty(source) && _present.Contains(source);

        public const string NbmodesFile = "nbmodes_status.txt";

        /// <summary>1.0.4: wsjtx_status.txt con accanto nbmodes_status.txt (NBMODES-IC8TEM): si legge solo quest'ultimo, con l'HOT.</summary>
        public static bool ShadowedByNbmodes(string f)
        {
            if (!string.Equals(Path.GetFileName(f), "wsjtx_status.txt", StringComparison.OrdinalIgnoreCase)) return false;
            string dir = Path.GetDirectoryName(f);
            return !string.IsNullOrEmpty(dir) && File.Exists(Path.Combine(dir, NbmodesFile));
        }

        public static IEnumerable<string> DefaultCandidates()
        {
            string tmp = Path.GetTempPath();
            foreach (var d in new[] { "WSJT-X", "JTDX", "NBMODES-IC8TEM", "NBMODES", "wsjtx", "jtdx" })
            {
                if (d.StartsWith("NBMODES", StringComparison.OrdinalIgnoreCase)) yield return Path.Combine(tmp, d, NbmodesFile);
                yield return Path.Combine(tmp, d, "wsjtx_status.txt");
            }
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            yield return Path.Combine(home, ".local", "share", "WSJT-X", "wsjtx_status.txt");
        }

        /// <summary>
        /// 1.0.4 (voce 403 di NBMODES): campi in coda alla riga di NBMODES con l'HOT acceso in un modo MS: azimut HOT intero
        /// 0…359; lettera A o B; lato sul terreno N/E/S/W (facoltativo). Assenti o non validi: nessun HOT, riga come prima.
        /// </summary>
        public static (double? Az, string Side) ParseHot(string[] p)
        {
            if (p == null || p.Length < 8) return (null, "");
            if (!int.TryParse(p[6].Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int az) || az < 0 || az > 359) return (null, "");
            string side = p[7].Trim().ToUpperInvariant();
            return side is "A" or "B" ? (az, side) : (null, "");
        }

        public void Poll(IEnumerable<string> files)
        {
            var present = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var f in files.Where(x => !string.IsNullOrWhiteSpace(x)).Distinct())
            {
                try
                {
                    if (!File.Exists(f)) continue;
                    present.Add(Path.GetFileName(Path.GetDirectoryName(f)) ?? "");
                    if (ShadowedByNbmodes(f)) continue;   // 1.0.4: stesso programma, la riga con l'HOT e' in nbmodes_status.txt
                    var t = File.GetLastWriteTimeUtc(f);
                    if (_seen.TryGetValue(f, out var old) && old.t == t) continue;
                    string line;
                    using (var fs = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                    using (var sr = new StreamReader(fs)) line = sr.ReadLine() ?? "";
                    var p = line.Split(';');
                    string dx = p.Length > 2 ? p[2].Trim().ToUpperInvariant() : "";
                    string grid = p.Length > 5 ? p[5].Trim().ToUpperInvariant() : "";
                    if (grid == "N/A") grid = "";
                    if (p.Length > 0 && double.TryParse(p[0].Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double mhz) && mhz > 0)
                    {
                        if (!_freq.TryGetValue(f, out double of) || Math.Abs(of - mhz) > 0.0005)
                        { _freq[f] = mhz; Command?.Invoke(new RemoteCommand { Source = Path.GetFileName(f).StartsWith("mshv", StringComparison.OrdinalIgnoreCase) ? "MSHV" : Path.GetFileName(Path.GetDirectoryName(f)), FreqMHz = mhz }); }
                    }
                    string mode = p.Length > 1 ? p[1].Trim() : "";
                    var hot = ParseHot(p);
                    string hotKey = hot.Az.HasValue ? hot.Az.Value.ToString(CultureInfo.InvariantCulture) + hot.Side : "";
                    bool first = !_seen.ContainsKey(f);
                    // 1.0.4: anche il cambio del solo HOT (acceso o spento in NBMODES, A↔B, lato automatico che cambia con l'ora)
                    bool changed = !first && (old.dx != dx || old.grid != grid || old.mode != mode || old.hot != hotKey);
                    _seen[f] = (t, dx, grid, mode, hotKey);
                    if (changed && dx != "")
                        Command?.Invoke(new RemoteCommand { Source = Path.GetFileName(f).StartsWith("mshv", StringComparison.OrdinalIgnoreCase) ? "MSHV" : Path.GetFileName(Path.GetDirectoryName(f)), Call = dx, Grid = grid, Mode = mode, HotAz = hot.Az, HotSide = hot.Side, FromStatusFile = true });
                }
                catch { }
            }
            _present.Clear(); _present.UnionWith(present);
        }
    }
}
