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
