// YA-ROT - pagina web per comandare i rotori dal telefono, dal tablet o da un altro PC (0.7.6)
// Piccolo server HTTP su TcpListener (niente permessi di amministratore, funziona anche sul Raspberry senza finestre).
//   GET  /            pagina (HTML + JS, aggiornamento ogni secondo)
//   GET  /api/stato   JSON: rotori con nome, azimut, comandato, collegato, rotore scelto
//   POST /api/punta?az=123[&rotore=n]   /api/stop   /api/park   /api/rotore?n=-1|0|1…
// Password facoltativa (autenticazione HTTP Basic, utente qualsiasi): da usare se si apre la porta sul router;
// per l'accesso da internet resta consigliata una VPN (WireGuard, Tailscale): HTTP non è cifrato.
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace YaRot
{
    public sealed class WebServer : IDisposable
    {
        TcpListener _l; CancellationTokenSource _cts;
        public string Error = "";
        public int Port { get; private set; }
        public string Password = "";
        public Func<string> StatusJson;                  // stato dei rotori
        public Func<byte[]> MapPng;                      // 0.7.6: immagine della mappa azimutale (solo con le finestre)
        public Func<double, int?, string> Point;         // azimut, rotore (null = quello scelto) → "" o motivo
        public Action Stop, Park;
        public Action<int> Select;                       // -1 tutti, 0 principale, 1… rotori in più
        public event Action<string> Log;

        public void Start(int port, bool lan)
        {
            StopServer();
            Error = "";
            try
            {
                _l = new TcpListener(lan ? IPAddress.Any : IPAddress.Loopback, port);
                _l.Start(); Port = port;
                _cts = new CancellationTokenSource();
                _ = Task.Run(() => AcceptLoop(_cts.Token));
            }
            catch (Exception ex) { Error = L.F("Pagina web: porta TCP {0} non disponibile ({1})", port, ex.Message); _l = null; }
        }

        public void StopServer() { try { _cts?.Cancel(); } catch { } try { _l?.Stop(); } catch { } _l = null; }
        public void Dispose() => StopServer();

        async Task AcceptLoop(CancellationToken ct)
        {
            while (!ct.IsCancellationRequested)
            {
                TcpClient c;
                try { var at = _l.AcceptTcpClientAsync().AsTask(); _ = at.ContinueWith(x => _ = x.Exception, TaskContinuationOptions.OnlyOnFaulted); c = await at.WaitAsync(ct); } catch { break; }
                _ = Task.Run(() => Serve(c));
            }
        }

        async Task Serve(TcpClient c)
        {
            using var _ = c;
            try
            {
                c.ReceiveTimeout = 5000; c.SendTimeout = 5000;
                var ns = c.GetStream();
                var buf = new byte[8192]; int n = 0;
                // si legge l'intestazione (fino alla riga vuota); i comandi viaggiano nella query, il corpo non serve
                while (n < buf.Length)
                {
                    int k = await ns.ReadAsync(buf.AsMemory(n, buf.Length - n)).AsTask().WaitAsync(TimeSpan.FromSeconds(5));
                    if (k <= 0) break; n += k;
                    if (Encoding.ASCII.GetString(buf, 0, n).Contains("\r\n\r\n")) break;
                }
                var head = Encoding.ASCII.GetString(buf, 0, n).Split("\r\n");
                var first = head[0].Split(' ');
                if (first.Length < 2) return;
                string method = first[0], url = first[1];
                if (Password != "" && !Authorized(head))
                {
                    await Send(ns, "401 Unauthorized", "text/plain", "password", "WWW-Authenticate: Basic realm=\"YA-ROT\"\r\n");
                    return;
                }
                string path = url.Split('?')[0];
                var q = Query(url);
                string from = ((IPEndPoint)c.Client.RemoteEndPoint).Address.ToString();
                switch (path)
                {
                    case "/": case "/index.html": await Send(ns, "200 OK", "text/html; charset=utf-8", Page()); break;
                    case "/api/stato": await Send(ns, "200 OK", "application/json; charset=utf-8", (StatusJson?.Invoke() ?? "{}").TrimEnd('}') + $",\"mappa\":{(MapPng != null ? "true" : "false")}}}"); break;
                    case "/api/mappa.png":
                        {
                            var png = MapPng?.Invoke();
                            if (png == null) { await Send(ns, "404 Not Found", "text/plain", "?"); break; }
                            var h = Encoding.ASCII.GetBytes($"HTTP/1.1 200 OK\r\nContent-Type: image/png\r\nContent-Length: {png.Length}\r\nCache-Control: no-store\r\nConnection: close\r\n\r\n");
                            await ns.WriteAsync(h); await ns.WriteAsync(png);
                            break;
                        }
                    case "/api/punta" when method == "POST":
                        {
                            double? az = q.TryGetValue("az", out var a) && double.TryParse(a, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : null;
                            int? rot = q.TryGetValue("rotore", out var r) && int.TryParse(r, out var ri) ? ri : null;
                            if (!az.HasValue) { await Send(ns, "400 Bad Request", "text/plain", "az?"); break; }
                            Log?.Invoke($"pagina web da {from}: punta {az.Value:0}°" + (rot.HasValue ? $" rotore {rot}" : ""));
                            string why = Point?.Invoke(az.Value, rot) ?? "";
                            await Send(ns, "200 OK", "text/plain; charset=utf-8", why == "" ? "ok" : why);
                            break;
                        }
                    case "/api/stop" when method == "POST": Log?.Invoke($"pagina web da {from}: STOP"); Stop?.Invoke(); await Send(ns, "200 OK", "text/plain", "ok"); break;
                    case "/api/park" when method == "POST": Log?.Invoke($"pagina web da {from}: park"); Park?.Invoke(); await Send(ns, "200 OK", "text/plain", "ok"); break;
                    case "/api/rotore" when method == "POST":
                        if (q.TryGetValue("n", out var sn) && int.TryParse(sn, out var ni)) Select?.Invoke(ni);
                        await Send(ns, "200 OK", "text/plain", "ok"); break;
                    default: await Send(ns, "404 Not Found", "text/plain", "?"); break;
                }
            }
            catch { }
        }

        bool Authorized(string[] head)
        {
            foreach (var h in head)
                if (h.StartsWith("Authorization: Basic ", StringComparison.OrdinalIgnoreCase))
                    try
                    {
                        var s = Encoding.UTF8.GetString(Convert.FromBase64String(h.Substring(21).Trim()));
                        int k = s.IndexOf(':');
                        return k >= 0 && CryptographicEquals(s.Substring(k + 1), Password);
                    }
                    catch { return false; }
            return false;
        }

        static bool CryptographicEquals(string a, string b) =>
            System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(a), Encoding.UTF8.GetBytes(b));

        static Dictionary<string, string> Query(string url)
        {
            var d = new Dictionary<string, string>();
            int i = url.IndexOf('?'); if (i < 0) return d;
            foreach (var p in url.Substring(i + 1).Split('&'))
            {
                var kv = p.Split('=', 2);
                if (kv.Length == 2) d[Uri.UnescapeDataString(kv[0])] = Uri.UnescapeDataString(kv[1]);
            }
            return d;
        }

        static async Task Send(NetworkStream ns, string status, string type, string body, string extra = "")
        {
            var b = Encoding.UTF8.GetBytes(body);
            var h = Encoding.ASCII.GetBytes($"HTTP/1.1 {status}\r\nContent-Type: {type}\r\nContent-Length: {b.Length}\r\nCache-Control: no-store\r\n{extra}Connection: close\r\n\r\n");
            await ns.WriteAsync(h); await ns.WriteAsync(b);
        }

        static string J(string s) => (s ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"");

        /// <summary>JSON dello stato, comune a finestra e modalità server.</summary>
        public static string Json(RotorController rot, string station, double? parkAz)
        {
            var sb = new StringBuilder();
            sb.Append($"{{\"stazione\":\"{J(station)}\",\"scelto\":{rot.Target},\"rotori\":[");
            void One(string name, RotorController r, double off, bool first)
            {
                if (!first) sb.Append(',');
                string F(double? v) => v.HasValue ? v.Value.ToString("0.0", CultureInfo.InvariantCulture) : "null";
                double? cmd = r.CommandedRotorAz.HasValue ? Geo.Norm360(r.CommandedRotorAz.Value + r.AzOffsetForJson) : null;
                sb.Append($"{{\"nome\":\"{J(name)}\",\"az\":{F(r.GeoAz)},\"el\":{F(r.El)},\"comandato\":{F(cmd)},\"collegato\":{(r.Connected ? "true" : "false")},\"errore\":\"{J(r.Error)}\",\"scostamento\":{off.ToString("0", CultureInfo.InvariantCulture)}}}");
            }
            One(rot.MainName, rot, 0, true);
            foreach (var f in rot.Followers) One(f.Label, f, f.Offset, false);
            sb.Append("]}");
            return sb.ToString();
        }

        static string Page() => """
<!DOCTYPE html><html lang="it"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>YA-ROT</title><style>
body{font-family:system-ui,sans-serif;background:#101418;color:#e8eef4;margin:0;padding:12px}
h1{font-size:18px;margin:0 0 8px}.r{background:#1b232b;border-radius:10px;padding:10px;margin:8px 0}
.az{font-size:34px;font-weight:700}.mut{color:#8ea0b0;font-size:13px}button{font-size:16px;padding:10px 14px;margin:3px;border-radius:8px;border:0;background:#2a3a4a;color:#fff}
button.stop{background:#c0392b}button.on{outline:2px solid #4aa3ff}input{font-size:18px;width:90px;padding:8px;border-radius:8px;border:0}
canvas{display:block;margin:6px auto;touch-action:manipulation}
</style></head><body><h1 id="t">YA-ROT</h1>
<div id="sel"></div><canvas id="c" width="300" height="300"></canvas>
<div id="mapbox" style="display:none;text-align:center"><img id="map" style="max-width:100%;border-radius:10px;cursor:crosshair"><div class="mut">tocca la mappa per puntare (azimut dal centro, cioè dalla tua stazione)</div></div>
<div><input id="az" inputmode="decimal" placeholder="az°"><button onclick="go()">Vai</button><button class="stop" onclick="post('/api/stop')">STOP</button><button onclick="post('/api/park')">Park</button></div>
<div id="rot"></div><div class="mut" id="msg"></div>
<script>
let st=null;const cv=document.getElementById('c'),cx=cv.getContext('2d');
const col=['#4aa3ff','#E8A33D','#D46BD9','#3DC7D9'];
async function post(u){const r=await fetch(u,{method:'POST'});document.getElementById('msg').textContent=await r.text();load();}
function go(){const v=parseFloat(document.getElementById('az').value.replace(',','.'));if(!isNaN(v))post('/api/punta?az='+v);}
cv.onclick=e=>{const b=cv.getBoundingClientRect(),x=e.clientX-b.left-150,y=e.clientY-b.top-150;let a=Math.atan2(x,-y)*180/Math.PI;if(a<0)a+=360;post('/api/punta?az='+a.toFixed(0));};
function draw(){cx.clearRect(0,0,300,300);cx.strokeStyle='#3a4856';cx.lineWidth=1;cx.beginPath();cx.arc(150,150,140,0,7);cx.stroke();
cx.fillStyle='#8ea0b0';cx.font='13px sans-serif';[['N',150,22],['E',282,155],['S',150,292],['W',12,155]].forEach(t=>cx.fillText(t[0],t[1]-4,t[2]));
if(!st)return;st.rotori.forEach((r,i)=>{if(r.az==null)return;const a=(r.az-90)*Math.PI/180;cx.strokeStyle=col[i%4];cx.lineWidth=i==0?4:3;cx.beginPath();cx.moveTo(150,150);cx.lineTo(150+130*Math.cos(a),150+130*Math.sin(a));cx.stroke();
if(r.comandato!=null){const b=(r.comandato-90)*Math.PI/180;cx.setLineDash([5,5]);cx.lineWidth=1.5;cx.beginPath();cx.moveTo(150,150);cx.lineTo(150+138*Math.cos(b),150+138*Math.sin(b));cx.stroke();cx.setLineDash([]);}});}
const im=document.getElementById('map');let mt=0;
im.onclick=e=>{const b=im.getBoundingClientRect(),x=e.clientX-b.left-b.width/2,y=e.clientY-b.top-b.height/2;let a=Math.atan2(x,-y)*180/Math.PI;if(a<0)a+=360;post('/api/punta?az='+a.toFixed(0));};
async function load(){try{st=await (await fetch('/api/stato')).json();}catch(e){return;}
if(st.mappa){document.getElementById('mapbox').style.display='block';cv.style.display='none';if(Date.now()-mt>3000){mt=Date.now();im.src='/api/mappa.png?t='+mt;}}
document.getElementById('t').textContent='YA-ROT '+st.stazione;
let h='';if(st.rotori.length>1){h='<button '+(st.scelto<0?'class="on"':'')+' onclick="post(\'/api/rotore?n=-1\')">Tutti</button>';st.rotori.forEach((r,i)=>h+='<button '+(st.scelto==i?'class="on"':'')+' onclick="post(\'/api/rotore?n='+i+'\')">'+r.nome+'</button>');}
document.getElementById('sel').innerHTML=h;
document.getElementById('rot').innerHTML=st.rotori.map((r,i)=>'<div class="r"><span style="color:'+col[i%4]+'">●</span> '+r.nome+' <span class="az">'+(r.az==null?'---':r.az.toFixed(1))+'°</span> <span class="mut">'+(r.collegato?'':'scollegato ')+(r.comandato!=null?'→ '+r.comandato.toFixed(0)+'° ':'')+(r.errore||'')+'</span></div>').join('');draw();}
load();setInterval(load,1000);
</script></body></html>
""";
    }
}
