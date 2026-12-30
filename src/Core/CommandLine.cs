// YA-ROT - parametri da riga di comando (0.7.3, richiesta di IU5HIU Simona): --help, --version, --view-cfg, --force-setup.
// I testi sono in inglese, come d'uso per la riga di comando. Su Windows (programma a finestre) l'uscita va nella console
// da cui è stato lanciato, se c'è.
using System.Runtime.InteropServices;

namespace YaRot
{
    public static class CommandLine
    {
        [DllImport("kernel32.dll")] static extern bool AttachConsole(int pid);

        static bool Has(string[] a, params string[] names) => a.Any(x => names.Contains(x, StringComparer.OrdinalIgnoreCase));

        public static bool ForceSetup;

        /// <summary>true = il programma deve uscire subito (ha solo stampato qualcosa).</summary>
        public static bool Handle(string[] args)
        {
            ForceSetup = Has(args, "--force-setup", "--forza-setup");
            bool help = Has(args, "--help", "-h", "-?", "/?", "--aiuto");
            bool ver = Has(args, "--version", "-v", "--versione");
            bool cfg = Has(args, "--view-cfg", "--mostra-cfg");
            int pi = Array.IndexOf(args, "--prova-pst");
            if (pi >= 0 && pi + 1 < args.Length)
            {
                // prova della CI: cosa si ricava da un PstRotatorAz.ini
                var f = PstImport.Read(args[pi + 1]);
                Console.WriteLine(f.Summary());
                return true;
            }
            int ci = Array.IndexOf(args, "--prova-citta");
            if (ci >= 0 && ci + 1 < args.Length)
            {
                // prova della CI (1.0.5): capitali (HF) e città entro 1000…2500 km (VHF) da un file Natural Earth
                Cities.All = Cities.Parse(File.ReadAllBytes(args[ci + 1]));
                var st = new AppSettings { CitiesShow = true, CitiesCount = 12 };
                Locator.TryParse(ci + 2 < args.Length ? args[ci + 2] : "JN70CN", out var me);
                Console.WriteLine($"località {Cities.All.Count}, capitali segnate {Cities.All.Count(c => c.Capital)}, nazioni {Cities.Countries().Count}, capitali scelte {Cities.Capitals().Count}");
                foreach (var m in new[] { "nazione", "hf", "vhf" })
                    foreach (int km in m == "vhf" ? Cities.KmChoices : new[] { 0 })
                    {
                        st.CitiesMode = m; if (km > 0) st.CitiesKm = km;
                        Console.WriteLine($"{Cities.Title(st, me)}: {Cities.Pool(st, me).Count} in tutto; pillole: " +
                            string.Join(", ", Cities.ForStation(st, me).Select(c => $"{c.Name} {Geo.Azimuth(me, c.Pos):0}° {Geo.DistKm(me, c.Pos):0} km")));
                    }
                return true;
            }
            if (Has(args, "--prova-avvio-auto"))
            {
                // prova della CI: scrive la voce di avvio automatico, la mostra e la toglie
                Console.WriteLine("avvio automatico: prima " + Autostart.IsEnabled() + ", scrivo: '" + Autostart.Set(true) + "', ora " + Autostart.IsEnabled());
                var f = Path.Combine(Environment.GetEnvironmentVariable("XDG_CONFIG_HOME") is { Length: > 0 } x ? x : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".config"), "autostart", "ya-rot.desktop");
                if (File.Exists(f)) Console.WriteLine(File.ReadAllText(f));
                Console.WriteLine("tolgo: '" + Autostart.Set(false) + "', ora " + Autostart.IsEnabled());
                return true;
            }
            if (!help && !ver && !cfg) return false;
            if (OperatingSystem.IsWindows()) { try { AttachConsole(-1); } catch { } }
            var o = Console.Out;
            string version = typeof(CommandLine).Assembly.GetName().Version?.ToString(3) ?? "?";
            if (ver) o.WriteLine("YA-ROT " + version);
            if (help)
            {
                o.WriteLine($"YA-ROT {version} - antenna rotator control with azimuthal map (IC8TEM)");
                o.WriteLine();
                o.WriteLine("Usage: YA-ROT [options]");
                o.WriteLine();
                o.WriteLine("  -h, --help          show this list and exit");
                o.WriteLine("  -v, --version       show the version and exit");
                o.WriteLine("      --view-cfg      show where settings, logs and data files are, and exit");
                o.WriteLine("      --force-setup   open the first-setup window again at start (settings are kept and pre-filled)");
                o.WriteLine("  -i, --instance N    run instance number N (own settings, UDP ports +10*(N-1), own rotator)");
                o.WriteLine("  --new-instance      open a new instance with the first free number (independent rotator)");
                o.WriteLine("      --goto AZ       send the open YA-ROT to azimuth AZ (opens YA-ROT if needed)");
                o.WriteLine("      --stop          stop the rotator of the open YA-ROT");
                o.WriteLine("      --park          send the open YA-ROT to the park azimuth");
                o.WriteLine("      --close         stop the rotator and close the open YA-ROT tidily (e.g. from Thetis or a script)");
                o.WriteLine("      --server        no windows: connect the rotators and serve them on the network");
                o.WriteLine("                      (rotctld 4533 + one port per extra rotator, PstRotator/N1MM UDP, web page)");
                o.WriteLine("                      e.g. on a Raspberry Pi; --web forces the web page, --solo-locale = this PC only,");
                o.WriteLine("                      --debug shows every byte sent to and received from the controllers");
                o.WriteLine();
                o.WriteLine("Italian aliases: --aiuto, --versione, --mostra-cfg, --forza-setup, --istanza N, --nuova-istanza, --senza-finestre, --vai AZ, --ferma, --parcheggia, --chiudi");
                o.WriteLine("Docs: https://github.com/ic8tem/YA-ROT/wiki");
            }
            if (cfg)
            {
                Instance.Init(args, true);
                string F(string p) => p + (File.Exists(p) || Directory.Exists(p) ? "" : "   (not present)");
                o.WriteLine($"YA-ROT {version}  instance {Instance.N}  {RuntimeInformation.OSDescription} {RuntimeInformation.OSArchitecture}");
                o.WriteLine("Program folder : " + AppSettings.AppDir);
                o.WriteLine("Data folder    : " + AppSettings.DataDir);
                o.WriteLine("Settings file  : " + F(AppSettings.FilePath));
                o.WriteLine("Daily logs     : " + F(DiagLog.Dir));
                o.WriteLine("Error log      : " + F(Path.Combine(AppSettings.DataDir, "errori.txt")));
                o.WriteLine("Event log      : " + F(Path.Combine(AppSettings.DataDir, "registro.txt")));
                o.WriteLine("Updates        : " + F(Path.Combine(AppSettings.DataDir, "aggiornamenti")));
                try
                {
                    var s = AppSettings.Load();
                    o.WriteLine("CALL3.TXT      : " + F(s.Call3File));
                    o.WriteLine($"Rotator        : {s.Rotor.Type} · " + (s.Rotor.Type.StartsWith("rotctld") ? $"{s.Rotor.Host}:{s.Rotor.TcpPort}" : $"{s.Rotor.Port} {s.Rotor.Baud} baud") + $" · auto-connect {s.AutoConnect}");
                    o.WriteLine($"Station        : {s.Call} {s.Locator} · language {s.Language} · view {s.View}" + (s.SideStrip != "" ? "+" + s.SideStrip : "") + $" · first setup done {s.FirstRunDone}");
                    o.WriteLine("Serial ports   : " + string.Join(", ", SerialPorts.List().DefaultIfEmpty("none")));
                }
                catch (Exception ex) { o.WriteLine("Settings       : unreadable (" + ex.Message + ")"); }
                o.WriteLine("Delete the settings file to start from scratch, or use --force-setup to redo the first setup.");
            }
            o.Flush();
            return true;
        }
    }
}
