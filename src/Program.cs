using System.Globalization;
using Avalonia;

namespace YaRot
{
    internal static class Program
    {
        [STAThread]
        public static void Main(string[] args)
        {
            CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
            if (CommandLine.Handle(args)) return;   // --help, --version, --view-cfg: stampano e escono
            if (CmdLineCommand.Handle(args)) return;   // 1.4: --vai 270, --stop, --park, --chiudi mandati alla finestra già aperta
            AppDomain.CurrentDomain.UnhandledException += (s, e) => ErrorLog.Write("eccezione non gestita", e.ExceptionObject as Exception);
            TaskScheduler.UnobservedTaskException += (s, e) => { ErrorLog.Write("task", e.Exception); e.SetObserved(); };
            Updater.WaitForPrevious(args);   // riavvio dopo un aggiornamento: si aspetta che la copia vecchia sia chiusa
            MainWindow.Screenshots = args.Contains("--schermate");   // immagini per README e wiki (Dati/schermate), poi si chiude
            MainWindow.TestMapSwitch = args.Contains("--prova-mappa");
            MainWindow.TestRealClicks = args.Contains("--prova-clic");
            MainWindow.TestRotors = args.Contains("--prova-rotori");
            Instance.Init(args, MainWindow.Screenshots || MainWindow.TestMapSwitch);             // più istanze sullo stesso PC
            if (Instance.AlreadyRunning) return;   // 1.0.6: già aperta, le si è chiesto di farsi vedere
            if (Headless.Wanted(args)) { Environment.ExitCode = Headless.Run(args); return; }   // 0.7.6: server senza finestre (Raspberry)
            BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        }

        public static AppBuilder BuildAvaloniaApp() =>
            AppBuilder.Configure<App>().UsePlatformDetect().WithInterFont().LogToTrace();
    }

    /// <summary>
    /// 1.4 (idea da SM5TOG, WRC rotor control): comandi da riga di comando per script, macro e programmi come Thetis.
    /// «YA-ROT --vai 270», «--stop», «--park», «--chiudi» (anche --goto, --park, --close; --istanza N per un'altra istanza).
    /// Se YA-ROT è già aperto il comando va a lui ed esce; se non lo è, --chiudi e --stop non fanno nulla, --vai e --park
    /// aprono YA-ROT che esegue il comando appena il rotore è collegato.
    /// </summary>
    public static class CmdLineCommand
    {
        public static bool Handle(string[] args)
        {
            string cmd = null;
            for (int i = 0; i < args.Length; i++)
            {
                string a = args[i].ToLowerInvariant();
                if ((a == "--vai" || a == "--goto") && i + 1 < args.Length && double.TryParse(args[i + 1].Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out double az)) cmd = "vai " + az.ToString("0.#", CultureInfo.InvariantCulture);
                else if (a == "--stop" || a == "--ferma") cmd = "stop";
                else if (a == "--park" || a == "--parcheggia") cmd = "park";
                else if (a == "--chiudi" || a == "--close") cmd = "chiudi";
            }
            if (cmd == null) return false;
            int n = 1;
            for (int i = 0; i + 1 < args.Length; i++)
                if ((args[i] == "--istanza" || args[i] == "--instance" || args[i] == "-i") && int.TryParse(args[i + 1], out int k) && k >= 1 && k <= 99) n = k;
            bool running = Instance.IsRunning(n);
            if (!running && (cmd == "stop" || cmd == "chiudi")) { Console.WriteLine("YA-ROT non è aperto: niente da fare"); return true; }
            try { Directory.CreateDirectory(AppSettings.DataDir); File.WriteAllText(Instance.CommandFile(n), cmd + "\n" + DateTime.UtcNow.ToString("o")); }
            catch (Exception ex) { Console.Error.WriteLine("YA-ROT: " + ex.Message); Environment.ExitCode = 1; return true; }
            Console.WriteLine("YA-ROT: " + cmd + (running ? "" : " (apro YA-ROT)"));
            return running;   // se non è aperto si continua con l'avvio normale e il comando resta in attesa
        }
    }

    /// <summary>Registro degli errori in Dati/errori.txt accanto al programma (mai in AppData).</summary>
    public static class ErrorLog
    {
        static readonly object L = new object();
        public static void Write(string where, Exception ex)
        {
            try
            {
                DiagLog.Write("errore", where + ": " + ex);
                lock (L)
                    File.AppendAllText(Path.Combine(AppSettings.DataDir, "errori.txt"),
                        $"{DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC  {where}: {ex}\n\n");
            }
            catch { }
        }
    }
}
