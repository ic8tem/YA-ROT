// YA-ROT - più istanze sullo stesso PC (IC8TEM 10/12/2026): ogni istanza ha le sue impostazioni (Dati/YA-ROT.json per la prima,
// YA-ROT-2.json, YA-ROT-3.json… per le altre), il suo registro e un file di blocco che dice quali numeri sono già in uso.
// Si sceglie con --istanza N (o -i N, utile nei collegamenti sul desktop); senza parametro si prende il primo numero libero.
// Una nuova istanza parte dalle impostazioni della prima, con le porte UDP spostate di 10 per ogni numero, l'ascolto WSJT-X
// spento e senza collegarsi da sola al rotore: due istanze non si contendono porte né rotore.
// 1.0.6 (IC8TEM 18/12/2026): si avvia una sola istanza. Riaprendo YA-ROT mentre è già aperto non nasce una copia:
// si riporta davanti quella aperta. La prima istanza, all'avvio, fa partire da sola le altre istanze configurate
// (con un proprio rotore, diverso da quello della prima). Una nuova istanza si crea apposta con --nuova-istanza
// (Impostazioni › Altri rotori › «Rotore indipendente in un'altra finestra»).
namespace YaRot
{
    public static class Instance
    {
        public static int N { get; private set; } = 1;
        public static string Suffix => N == 1 ? "" : "-" + N;
        public static string Tag => N == 1 ? "" : " [" + N + "]";
        static FileStream _lock;
        /// <summary>L'istanza chiesta è già aperta: le si è chiesto di farsi vedere e questo processo si chiude.</summary>
        public static bool AlreadyRunning { get; private set; }

        static string LockPath(int n) => Path.Combine(AppSettings.DataDir, "YA-ROT" + (n == 1 ? "" : "-" + n) + ".lock");
        /// <summary>File-segnale: chi lo trova (la propria istanza) si mostra e lo cancella.</summary>
        /// <summary>1.4: comando da riga di comando per un'istanza già aperta (--vai, --stop, --park, --chiudi).</summary>
        public static string CommandFile(int n) => Path.Combine(AppSettings.DataDir, "YA-ROT" + (n == 1 ? "" : "-" + n) + ".comando");

        public static string ShowSignal(int n) => Path.Combine(AppSettings.DataDir, "YA-ROT" + (n == 1 ? "" : "-" + n) + ".mostra");

        /// <summary>true se l'istanza n è aperta (il suo file di blocco è tenuto da un altro processo).</summary>
        public static bool IsRunning(int n)
        {
            if (n == N && _lock != null) return true;
            try
            {
                using var f = new FileStream(LockPath(n), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None, 1, FileOptions.DeleteOnClose);
                return false;
            }
            catch { return true; }
        }

        static void AskToShow(int n)
        {
            AlreadyRunning = true;
            try { File.WriteAllText(ShowSignal(n), DateTime.Now.ToString("s")); } catch { }
        }

        public static void Init(string[] args, bool noLock)
        {
            int wanted = 0;
            for (int i = 0; i < args.Length; i++)
            {
                string a = args[i].ToLowerInvariant();
                string v = null;
                if ((a == "--istanza" || a == "--instance" || a == "-i") && i + 1 < args.Length) v = args[i + 1];
                else if (a.StartsWith("--istanza=") || a.StartsWith("--instance=")) v = a.Substring(a.IndexOf('=') + 1);
                if (v != null && int.TryParse(v, out int n) && n >= 1 && n <= 99) wanted = n;
            }
            if (noLock) { N = wanted > 0 ? wanted : 1; return; }
            bool fresh = args.Any(a => a.Equals("--nuova-istanza", StringComparison.OrdinalIgnoreCase) || a.Equals("--new-instance", StringComparison.OrdinalIgnoreCase));
            if (fresh)
            {
                // nuova istanza voluta: il primo numero libero dopo la prima
                for (int n = 2; n <= 99; n++) if (TryLock(n)) { N = n; return; }
                N = 1; AskToShow(1); return;
            }
            if (wanted == 0) wanted = 1;   // senza parametro: sempre la prima, mai una copia
            // 1.0.7 (IC8TEM 21/12/2026: «continua ad aprirsi in 5 o 6 istanze»): un'istanza N>1 che è solo una copia
            // della prima (stesso rotore) non si apre: si mostra la prima, avviandola se serve
            if (wanted > 1 && IsCopyOfFirst(wanted))
            {
                N = wanted; AlreadyRunning = true;
                if (IsRunning(1)) AskToShow(1);
                else
                    try
                    {
                        string exe = Environment.ProcessPath;
                        if (!string.IsNullOrEmpty(exe)) System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(exe) { UseShellExecute = false, WorkingDirectory = AppContext.BaseDirectory });
                    }
                    catch (Exception ex) { ErrorLog.Write("avvio della prima istanza", ex); }
                return;
            }
            N = wanted;
            if (!TryLock(wanted)) AskToShow(wanted);
        }

        static string RotorKey(RotorSettings r) => r.Network || r.Type.StartsWith("rotctld") ? $"{r.Type}|{r.Host}|{r.TcpPort}" : $"{r.Type}|{r.Port}";

        /// <summary>true se l'istanza n ha lo stesso rotore della prima (o non ha impostazioni sue): è una copia, non un rotore in più.</summary>
        static bool IsCopyOfFirst(int n)
        {
            try
            {
                var mine = AppSettings.Peek(Path.Combine(AppSettings.DataDir, $"YA-ROT-{n}.json"));
                var first = AppSettings.Peek(Path.Combine(AppSettings.DataDir, "YA-ROT.json"));
                if (mine?.Rotor == null || first?.Rotor == null) return mine == null && first != null;
                return RotorKey(mine.Rotor) == RotorKey(first.Rotor);
            }
            catch { return false; }
        }

        /// <summary>Le altre istanze configurate: un file YA-ROT-N.json con un rotore suo (porta o indirizzo diversi
        /// da quelli della prima). Le copie nate per sbaglio, con lo stesso rotore della prima, non si avviano.</summary>
        public static List<int> Configured(RotorSettings first)
        {
            var list = new List<int>();
            try
            {
                foreach (var f in Directory.GetFiles(AppSettings.DataDir, "YA-ROT-*.json"))
                {
                    var m = System.Text.RegularExpressions.Regex.Match(Path.GetFileName(f), @"^YA-ROT-(\d{1,2})\.json$");
                    if (!m.Success || !int.TryParse(m.Groups[1].Value, out int n) || n < 2) continue;
                    var s = AppSettings.Peek(f);
                    if (s?.Rotor == null) continue;
                    if (RotorKey(s.Rotor) == RotorKey(first)) continue;
                    list.Add(n);
                }
            }
            catch (Exception ex) { ErrorLog.Write("altre istanze", ex); }
            list.Sort();
            return list;
        }

        /// <summary>Avvia le altre istanze configurate che non sono già aperte (solo dalla prima). Restituisce i numeri avviati.</summary>
        public static List<int> StartOthers(RotorSettings first)
        {
            var started = new List<int>();
            if (N != 1) return started;
            string exe = Environment.ProcessPath;
            if (string.IsNullOrEmpty(exe)) return started;
            foreach (int n in Configured(first))
            {
                if (IsRunning(n)) continue;
                try
                {
                    var psi = new System.Diagnostics.ProcessStartInfo(exe) { UseShellExecute = false, WorkingDirectory = AppContext.BaseDirectory };
                    psi.ArgumentList.Add("--istanza"); psi.ArgumentList.Add(n.ToString());
                    System.Diagnostics.Process.Start(psi);
                    started.Add(n);
                }
                catch (Exception ex) { ErrorLog.Write("avvio istanza " + n, ex); }
            }
            return started;
        }

        /// <summary>Apre una nuova istanza (un rotore indipendente in un'altra finestra).</summary>
        public static bool StartNew()
        {
            try
            {
                string exe = Environment.ProcessPath; if (string.IsNullOrEmpty(exe)) return false;
                var psi = new System.Diagnostics.ProcessStartInfo(exe) { UseShellExecute = false, WorkingDirectory = AppContext.BaseDirectory };
                psi.ArgumentList.Add("--nuova-istanza");
                System.Diagnostics.Process.Start(psi);
                return true;
            }
            catch (Exception ex) { ErrorLog.Write("nuova istanza", ex); return false; }
        }

        static bool TryLock(int n)
        {
            try
            {
                Directory.CreateDirectory(AppSettings.DataDir);
                string p = LockPath(n);
                _lock = new FileStream(p, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None, 1, FileOptions.DeleteOnClose);
                return true;
            }
            catch { return false; }
        }
    }
}
