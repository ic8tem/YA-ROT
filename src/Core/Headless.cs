// YA-ROT - modalità server senza finestre (0.7.6): per un Raspberry (o un PC) acceso vicino ai rotori.
//   YA-ROT --server        (alias --senza-finestre)
// Usa le impostazioni già salvate (rotore principale, rotori in più, porte), collega i rotori e li offre in rete:
//   · rotctld (Hamlib) sulla 4533 per il rotore principale (o quelli scelti) e 4534, 4535, 4536 per i rotori in più
//   · UDP compatibile PstRotator (12000, risposta su 12001), N1MM (12040, anche <rotor>nome</rotor>), Win-Test/AirScout
//   · pagina web (8073) con password facoltativa
// Gli altri PC usano YA-ROT con il protocollo «rotctld (Hamlib in rete)» verso l'indirizzo del Raspberry.
// Il registro va sulla console e in Dati/log; si ferma con Ctrl+C o «systemctl stop ya-rot».
using System.Globalization;

namespace YaRot
{
    public static class Headless
    {
        public static bool Wanted(string[] args) => args.Any(a => a is "--server" or "--senza-finestre" or "--headless");

        static void Out(string s)
        {
            Console.WriteLine($"{DateTime.Now:HH:mm:ss} {s}");
            try { DiagLog.Write("server", s); } catch { }
        }

        public static int Run(string[] args)
        {
            var s = AppSettings.Load();
            L.Init(s.Language);
            var stopAll = new ManualResetEventSlim();
            // Ctrl+C (SIGINT) e «systemctl stop» (SIGTERM): si chiude in ordine (rotore fermo, porte liberate) e si esce
            using var sigInt = System.Runtime.InteropServices.PosixSignalRegistration.Create(System.Runtime.InteropServices.PosixSignal.SIGINT, c => { c.Cancel = true; stopAll.Set(); });
            using var sigTerm = System.Runtime.InteropServices.PosixSignalRegistration.Create(System.Runtime.InteropServices.PosixSignal.SIGTERM, c => { c.Cancel = true; stopAll.Set(); });
            Out($"YA-ROT {typeof(Headless).Assembly.GetName().Version?.ToString(3)} server · {s.Rotor.Type} · {s.ExtraRotors.Count(x => x.Enabled)} rotori in più · impostazioni {AppSettings.FilePath}");

            var rot = new RotorController(s);
            bool debug = args.Contains("--debug");
            rot.Trace += t => { if (debug || !(t.StartsWith("TX ") || t.StartsWith("RX ") || t.Contains("] TX ") || t.Contains("] RX "))) Out("rotore: " + t); };
            string lastState = "";
            rot.Changed += () =>
            {
                string st = (rot.Connected ? "collegato" : "scollegato " + rot.Error) + " · " + rot.FollowersText;
                if (st != lastState) { lastState = st; Out(rot.MainName + " " + st); }
            };
            rot.Connect();

            bool lan = !args.Contains("--solo-locale");   // il server serve agli altri PC: la rete è accesa salvo richiesta
            string Point(double az, double? el, int? target, string from)
            {
                int t = target ?? rot.Target;
                var why = rot.GoTo(Geo.Norm360(az), el, t);
                Out($"{from}: {az:0.0}°" + (el.HasValue ? $" el {el:0.0}°" : "") + $" → {(t < 0 ? L.T("tutti") : t == 0 ? rot.MainName : t <= rot.Followers.Count ? rot.Followers[t - 1].Label : "?")}" + (why != "" ? " · " + why : ""));
                return why;
            }
            void OnCommand(RemoteCommand c)
            {
                if (c.Stop) { rot.Stop(); Out("STOP da " + c.Source); return; }
                if (c.Park) { Point(s.Rotor.ParkAz, null, null, "park da " + c.Source); return; }
                if (c.Source == "PreviSat" && c.Aos == false) return;
                int? only = c.Rotor != "" ? rot.FindByName(c.Rotor) : c.RotorNumber > 0 && c.RotorNumber <= rot.Followers.Count ? c.RotorNumber : null;
                if (c.Az.HasValue) { Point(c.Az.Value, c.El, only, c.Source); return; }
                if (c.Grid != "" && Locator.TryParse(s.Locator, out var me) && Locator.TryParse(c.Grid, out var p))
                    Point(Geo.Azimuth(me, p), null, only, c.Source + " " + c.Grid);
            }

            var udp = new Listeners();
            udp.Position = () => (rot.GeoAz, rot.El);
            udp.Command += OnCommand; udp.Log += Out;
            if (s.ModUdp) udp.Start(s.Udp);

            var servers = new List<RotctldServer>();
            int basePort = s.Udp.RotctldPort + (Instance.N - 1) * 10;
            void Serve(int port, int target, string name)
            {
                var srv = new RotctldServer();
                srv.Position = () => target <= 0 ? (rot.GeoAz, rot.El) : target <= rot.Followers.Count ? (rot.Followers[target - 1].GeoAz, rot.Followers[target - 1].El) : (null, null);
                srv.Range = () => target <= 0 ? rot.Range : target <= rot.Followers.Count ? rot.Followers[target - 1].Range : rot.Range;
                srv.Command += c => { if (c.Stop) rot.Stop(); else if (c.Az.HasValue) Point(c.Az.Value, c.El, target <= 0 ? null : target, $"rotctld {port}"); };
                srv.Log += Out;
                srv.Start(port, lan);
                Out(srv.Error != "" ? srv.Error : $"rotctld di {name} sulla porta TCP {port}" + (lan ? " (rete)" : " (solo questo PC)"));
                servers.Add(srv);
            }
            Serve(basePort, 0, rot.MainName + (s.ExtraRotors.Any(x => x.Enabled) ? " (o i rotori scelti)" : ""));
            var extra = s.ExtraRotors.Where(x => x.Enabled).Take(RotorController.MaxFollowers).ToList();
            for (int i = 0; i < extra.Count; i++) Serve(basePort + i + 1, i + 1, extra[i].Name is { Length: > 0 } n ? n : "R" + (i + 2));

            var web = new WebServer { Password = s.Udp.WebPassword ?? "" };
            web.StatusJson = () => WebServer.Json(rot, s.Call != "" ? s.Call : s.Locator, s.Rotor.ParkAz);
            web.Point = (az, t) => Point(az, null, t, "pagina web");
            web.Stop = () => { rot.Stop(); Out("STOP dalla pagina web"); };
            web.Park = () => Point(s.Rotor.ParkAz, null, null, "park dalla pagina web");
            web.Select = n => { rot.Target = n; s.Save(); Out("comando a: " + rot.TargetName); };
            web.Log += Out;
            if (s.Udp.WebEnabled || args.Contains("--web"))
            {
                web.Start(s.Udp.WebPort + (Instance.N - 1) * 10, lan);
                Out(web.Error != "" ? web.Error : $"pagina web su http://{MainWindow.LocalIp()}:{web.Port}/" + (web.Password == "" ? " (senza password)" : " (con password)"));
            }

            Out("pronto · Ctrl+C per uscire");
            stopAll.Wait();
            Out("chiusura");
            web.StopServer(); foreach (var x in servers) x.Stop(); udp.Stop();
            rot.Dispose();
            s.Save();
            Environment.Exit(0);   // nessun thread rimasto deve tenere vivo il processo
            return 0;
        }
    }
}
