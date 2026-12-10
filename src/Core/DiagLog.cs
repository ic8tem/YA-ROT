// YA-ROT - file di log diagnostico (IC8TEM 10/12/2026): Dati/log/YA-ROT-aaaa-mm-gg.log, uno al giorno, tenuti 14 giorni.
// Contiene l'avvio (versione, sistema, schermi con area utile e ridimensionamento), le posizioni e le misure delle strisce e
// delle finestre, i cambi di vista, il primo avvio, le impostazioni salvate, il rotore, i comandi da altri programmi, gli avvisi
// e gli errori. Serve per capire i problemi segnalati: si apre da Impostazioni › Registro o dal menu del tasto destro della striscia.
using System.Runtime.InteropServices;

namespace YaRot
{
    public static class DiagLog
    {
        static readonly object Lock = new object();
        static bool _cleaned;

        public static string Dir => Path.Combine(AppSettings.DataDir, "log");
        public static string Today => Path.Combine(Dir, "YA-ROT-" + DateTime.Now.ToString("yyyy-MM-dd") + (Instance.N > 1 ? "-" + Instance.N : "") + ".log");

        public static void Write(string area, string text)
        {
            try
            {
                lock (Lock)
                {
                    Directory.CreateDirectory(Dir);
                    if (!_cleaned)
                    {
                        _cleaned = true;
                        foreach (var f in Directory.GetFiles(Dir, "YA-ROT-*.log"))
                            if (File.GetLastWriteTime(f) < DateTime.Now.AddDays(-14)) try { File.Delete(f); } catch { }
                    }
                    File.AppendAllText(Today, $"{DateTime.Now:HH:mm:ss.fff}  [{area}] {text}{Environment.NewLine}");
                }
            }
            catch { }
        }

        public static void Startup(string version)
        {
            Write("avvio", $"YA-ROT {version} · istanza {Instance.N} · {RuntimeInformation.OSDescription} · {RuntimeInformation.ProcessArchitecture} · .NET {Environment.Version} · cartella {AppContext.BaseDirectory} · dati {AppSettings.DataDir}");
        }

        public static void Open()
        {
            try
            {
                Write("log", "aperto dall'utente");
                var p = new System.Diagnostics.ProcessStartInfo(Today) { UseShellExecute = true };
                System.Diagnostics.Process.Start(p);
            }
            catch
            {
                try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Dir) { UseShellExecute = true }); } catch { }
            }
        }
    }
}
