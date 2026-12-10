// YA-ROT - più istanze sullo stesso PC (IC8TEM 10/12/2026): ogni istanza ha le sue impostazioni (Dati/YA-ROT.json per la prima,
// YA-ROT-2.json, YA-ROT-3.json… per le altre), il suo registro e un file di blocco che dice quali numeri sono già in uso.
// Si sceglie con --istanza N (o -i N, utile nei collegamenti sul desktop); senza parametro si prende il primo numero libero.
// Una nuova istanza parte dalle impostazioni della prima, con le porte UDP spostate di 10 per ogni numero, l'ascolto WSJT-X
// spento e senza collegarsi da sola al rotore: due istanze non si contendono porte né rotore.
namespace YaRot
{
    public static class Instance
    {
        public static int N { get; private set; } = 1;
        public static string Suffix => N == 1 ? "" : "-" + N;
        public static string Tag => N == 1 ? "" : " [" + N + "]";
        static FileStream _lock;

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
            if (wanted > 0) { N = wanted; TryLock(wanted); return; }
            for (int n = 1; n <= 99; n++) if (TryLock(n)) { N = n; return; }
            N = 1;
        }

        static bool TryLock(int n)
        {
            try
            {
                Directory.CreateDirectory(AppSettings.DataDir);
                string p = Path.Combine(AppSettings.DataDir, "YA-ROT" + (n == 1 ? "" : "-" + n) + ".lock");
                _lock = new FileStream(p, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None, 1, FileOptions.DeleteOnClose);
                return true;
            }
            catch { return false; }
        }
    }
}
