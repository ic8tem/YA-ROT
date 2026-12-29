// YA-ROT - controllo esterno con il protocollo di rete di Hamlib (rotctld), 0.7.0.
// Gpredict, rotctl -m 2, SatDump, Log4OM, CQRLOG, WSJT-X/Hamlib e gli altri programmi che parlano con un "rotctld" leggono
// la posizione e comandano YA-ROT come se fosse un rotore Hamlib, qualunque rotore vero ci sia dietro.
// Comandi: p / \get_pos, P az el / \set_pos, S / \stop, K / \park, M dir vel / \move, _ / \get_info, \dump_state,
// \dump_caps, q / \quit; prefisso "+" (o ";" "|" ",") per le risposte estese come rotctld.
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace YaRot
{
    public sealed class RotctldServer : IDisposable
    {
        TcpListener _l;
        CancellationTokenSource _cts;
        public Func<(double? az, double? el)> Position;
        public Func<(double minAz, double maxAz, double minEl, double maxEl)> Range;
        public event Action<RemoteCommand> Command;
        public event Action<string> Log;
        public string Error = "";
        public int Port { get; private set; }
        public int Clients;

        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public void Start(int port, bool lan)
        {
            Stop();
            Error = "";
            Port = port;
            try
            {
                _l = new TcpListener(lan ? IPAddress.Any : IPAddress.Loopback, port);
                _l.Start();
                _cts = new CancellationTokenSource();
                _ = AcceptLoop(_cts.Token);
            }
            catch (Exception ex) { Error = $"rotctld {port}: {ex.Message}"; _l = null; }
        }

        public void Stop()
        {
            try { _cts?.Cancel(); } catch { }
            try { _l?.Stop(); } catch { }
            _l = null;
        }

        public void Dispose() => Stop();

        async Task AcceptLoop(CancellationToken ct)
        {
            while (!ct.IsCancellationRequested)
            {
                TcpClient c;
                try { var at = _l.AcceptTcpClientAsync().AsTask(); _ = at.ContinueWith(x => _ = x.Exception, TaskContinuationOptions.OnlyOnFaulted); c = await at.WaitAsync(ct); }
                catch { return; }
                _ = Serve(c, ct);
            }
        }

        async Task Serve(TcpClient c, CancellationToken ct)
        {
            string who = c.Client.RemoteEndPoint?.ToString() ?? "?";
            Interlocked.Increment(ref Clients);
            Log?.Invoke(L.F("rotctld: collegato {0}", who));
            try
            {
                using (c)
                using (var ns = c.GetStream())
                using (var r = new StreamReader(ns, Encoding.ASCII))
                {
                    c.NoDelay = true;
                    while (!ct.IsCancellationRequested)
                    {
                        var line = await r.ReadLineAsync().WaitAsync(ct);
                        if (line == null) break;
                        line = line.Trim();
                        if (line.Length == 0) continue;
                        var reply = Handle(line, out bool quit);
                        if (reply.Length > 0) { var b = Encoding.ASCII.GetBytes(reply); await ns.WriteAsync(b, 0, b.Length, ct); }
                        if (quit) break;
                    }
                }
            }
            catch { }
            finally { Interlocked.Decrement(ref Clients); Log?.Invoke(L.F("rotctld: scollegato {0}", who)); }
        }

        static string F(double v) => v.ToString("0.000000", Inv);

        /// <summary>Una riga di comando (anche più comandi brevi di seguito, come accetta rotctld) → risposta.</summary>
        public string Handle(string line, out bool quit)
        {
            quit = false;
            bool ext = false; char sep = '\n';
            if (line[0] == '+' || line[0] == ';' || line[0] == '|' || line[0] == ',')
            {
                ext = true; if (line[0] != '+') sep = line[0];
                line = line.Substring(1).TrimStart();
            }
            var t = line.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            if (t.Length == 0) return "";
            string cmd = t[0];
            string name = cmd.StartsWith("\\") ? cmd.Substring(1) : cmd switch
            {
                "p" => "get_pos", "P" => "set_pos", "S" => "stop", "K" => "park", "M" => "move", "_" => "get_info",
                "q" or "Q" => "quit", "1" => "dump_caps", "R" => "reset", "C" => "set_conf", "w" => "send_cmd",
                _ => cmd
            };
            string Ok(string body = "") => ext ? name + ":" + sep + body + "RPRT 0\n" : (body != "" ? body : "RPRT 0\n");
            string ExtKv(string k, string v) => ext ? k + ": " + v + sep : v + "\n";
            double Arg(int i) => i < t.Length && double.TryParse(t[i], NumberStyles.Float, Inv, out var v) ? v : double.NaN;

            switch (name)
            {
                case "get_pos":
                {
                    var (az, el) = Position?.Invoke() ?? (null, null);
                    if (!az.HasValue) return ext ? name + ":" + sep + "RPRT -9\n" : "RPRT -9\n";   // rotore scollegato
                    double a = az.Value > 180 && (Range?.Invoke().minAz ?? 0) < 0 ? az.Value - 360 : az.Value;
                    return Ok(ExtKv("Azimuth", F(a)) + ExtKv("Elevation", F(el ?? 0)));
                }
                case "set_pos":
                {
                    double a = Arg(1), e = Arg(2);
                    if (double.IsNaN(a)) return "RPRT -1\n";
                    Command?.Invoke(new RemoteCommand { Source = "rotctld", Az = Geo.Norm360(a), El = double.IsNaN(e) || e <= 0 ? null : e });
                    return Ok();
                }
                case "stop": Command?.Invoke(new RemoteCommand { Source = "rotctld", Stop = true }); return Ok();
                case "park": Command?.Invoke(new RemoteCommand { Source = "rotctld", Park = true }); return Ok();
                case "move":
                {
                    // direzione Hamlib: 2 su, 4 giù, 8 sinistra (antiorario), 16 destra (orario); si gira di 10° per comando
                    int dir = (int)Arg(1);
                    var (az, _) = Position?.Invoke() ?? (null, null);
                    if (az.HasValue && (dir == 8 || dir == 16))
                        Command?.Invoke(new RemoteCommand { Source = "rotctld", Az = Geo.Norm360(az.Value + (dir == 16 ? 10 : -10)) });
                    return Ok();
                }
                case "get_info": return Ok(ExtKv("Info", "YA-ROT " + MainWindow.Version));
                case "dump_state":
                {
                    // come rotctld di Hamlib 4: versione del protocollo, modello, limiti; poi le voci chiave=valore e "done"
                    var (minAz, maxAz, minEl, maxEl) = Range?.Invoke() ?? (0, 360, 0, 90);
                    return "1\n2\n" + F(minAz) + "\n" + F(maxAz) + "\n" + F(minEl) + "\n" + F(maxEl) + "\n" +
                           "south_zero=0\nrot_type=" + (maxEl > 0 ? "AzEl" : "Az") + "\ndone\n";
                }
                case "dump_caps":
                    return Ok(ExtKv("Model name", "YA-ROT") + ExtKv("Mfg name", "IC8TEM") + ExtKv("Backend version", MainWindow.Version) +
                              ExtKv("Rot type", "Az-El"));
                case "set_conf": case "reset": case "send_cmd": return Ok();
                case "quit": quit = true; return "";
                case "chk_vfo": return "0\n";
                default: return "RPRT -4\n";   // non disponibile
            }
        }
    }
}
