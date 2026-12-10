// YA-ROT - CALL3.TXT: ricerca del locatore di un nominativo e aggiornamento dalle stesse fonti di LIVETROPOVHF.
//
// Il file resta nel formato di WSJT-X/JTDX/MSHV (CALL,LOCATORE,…). I blocchi in cima segnati da "// [...-MANUALI]",
// "// [...-CLUSTER]", "// [...-FISSI]" (YA-ROT, LIVETROPOVHF, NBMODES) si tengono così come sono a ogni aggiornamento e
// valgono sopra le fonti: per questo si può puntare YA-ROT anche al CALL3.TXT di LIVETROPOVHF senza rovinarlo.
using System.IO.Compression;
using System.Text;

namespace YaRot
{
    public static class Call3
    {
        public const string MarkManual = "// [YA-ROT-MANUALI]";
        public const string MarkBody = "// [YA-ROT-FONTI]";

        /// <summary>Le fonti nell'ordine di MSHV-IC8TEM e LIVETROPOVHF: la prima che ha un nominativo vince.</summary>
        public static readonly (string Name, string Url, bool Binary)[] Sources =
        {
            ("WSJT-X Improved", "https://downloads.sourceforge.net/project/wsjt-x-improved/Additional%20Files/CALL3.TXT", false),
            ("W7GJ (EME)", "https://www.bigskyspaces.com/w7gj/CALL3.TXT", false),
            ("JTDX grid_data.bin", "https://downloads.sourceforge.net/project/jtdx/grid_data.bin", true),
        };

        static readonly Encoding Latin1 = Encoding.Latin1;

        static bool LooksLikeCall(string c) => c.Length >= 3 && c.Length <= 16 && c.Any(char.IsDigit) && c.Any(char.IsLetter) && c.All(ch => char.IsLetterOrDigit(ch) || ch == '/');

        static bool IsKeepMark(string l) => l.StartsWith("// [") && (l.Contains("-MANUALI]") || l.Contains("-CLUSTER]") || l.Contains("-FISSI]"));
        static bool IsBodyMark(string l) => l.StartsWith("// [") && l.Contains("-FONTI]");

        /// <summary>Cerca il nominativo (anche con /P, /M… si prova pure la parte principale). Il primo trovato dall'alto vince.</summary>
        public static string Lookup(string path, string call, out int count)
        {
            count = 0;
            if (string.IsNullOrWhiteSpace(call) || !File.Exists(path)) return null;
            call = call.Trim().ToUpperInvariant();
            string main = call;
            if (call.Contains('/'))
                main = call.Split('/').OrderByDescending(p => p.Length).First();
            string found = null, foundMain = null;
            using var sr = new StreamReader(path, Latin1, false, 1 << 16);
            string line;
            while ((line = sr.ReadLine()) != null)
            {
                if (line.Length < 4 || line[0] == '/' || line.StartsWith("ZZZZ")) continue;
                count++;
                int k = line.IndexOf(',');
                if (k <= 0) continue;
                if (found == null && k == call.Length && string.CompareOrdinal(line, 0, call, 0, k) == 0) found = Grid(line, k);
                else if (foundMain == null && main != call && k == main.Length && string.CompareOrdinal(line, 0, main, 0, k) == 0) foundMain = Grid(line, k);
            }
            return found ?? foundMain;
        }

        static string Grid(string line, int k)
        {
            int e = line.IndexOf(',', k + 1);
            string g = (e < 0 ? line.Substring(k + 1) : line.Substring(k + 1, e - k - 1)).Trim();
            return Locator.IsValid(g) ? g.Substring(0, Math.Min(g.Length, 10)) : null;
        }

        /// <summary>Aggiunge o corregge una voce a mano (blocco YA-ROT-MANUALI in cima, vale sopra le fonti).</summary>
        public static void SaveManual(string path, string call, string grid)
        {
            call = call.Trim().ToUpperInvariant(); grid = grid.Trim().ToUpperInvariant();
            var lines = File.Exists(path) ? File.ReadAllLines(path, Latin1).ToList() : new List<string>();
            int m = lines.FindIndex(l => l.StartsWith(MarkManual));
            if (m < 0)
            {
                int ins = 0;
                while (ins < lines.Count && lines[ins].StartsWith("//") && !lines[ins].StartsWith("// [")) ins++;
                lines.Insert(ins, MarkManual + " voci inserite a mano in YA-ROT: valgono sopra le fonti e restano agli aggiornamenti");
                m = ins;
            }
            int i = m + 1;
            for (; i < lines.Count && !lines[i].StartsWith("//"); i++)
                if (lines[i].StartsWith(call + ",")) { lines.RemoveAt(i); i--; }
            lines.Insert(m + 1, call + "," + grid + ",,,");
            string tmp = path + ".tmp";
            File.WriteAllLines(tmp, lines, Latin1);
            File.Copy(tmp, path, true); File.Delete(tmp);
        }

        public static List<(string call, string grid)> ParseCall3(string text)
        {
            var r = new List<(string, string)>();
            foreach (var raw in text.Split('\n'))
            {
                var line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("//") || line.StartsWith("ZZZZ")) continue;
                var p = line.Split(',');
                if (p.Length < 2) continue;
                var call = p[0].Trim().ToUpperInvariant(); var grid = p[1].Trim().ToUpperInvariant();
                if (LooksLikeCall(call) && Locator.IsValid(grid)) r.Add((call, grid));
            }
            return r;
        }

        /// <summary>grid_data.bin di JTDX: qCompress di un QDataStream (quint32 righe, poi coppie di QString UTF-16BE).</summary>
        public static List<(string call, string grid)> ParseGridData(byte[] raw)
        {
            var r = new List<(string, string)>();
            if (raw.Length <= 8 || raw[4] != 0x78) throw new InvalidDataException("non è un grid_data.bin");
            byte[] d;
            using (var ms = new MemoryStream(raw, 6, raw.Length - 6))
            using (var ds = new DeflateStream(ms, CompressionMode.Decompress))
            using (var outp = new MemoryStream()) { ds.CopyTo(outp); d = outp.ToArray(); }
            int pos = 0;
            uint U32() { uint v = (uint)(d[pos] << 24 | d[pos + 1] << 16 | d[pos + 2] << 8 | d[pos + 3]); pos += 4; return v; }
            string Str() { uint n = U32(); if (n == 0xFFFFFFFF) return ""; var s = Encoding.BigEndianUnicode.GetString(d, pos, (int)n); pos += (int)n; return s; }
            uint rows = U32();
            if (rows == 0 || rows > 3_000_000) throw new InvalidDataException("numero di righe non valido");
            for (uint i = 0; i < rows && pos + 8 <= d.Length; i++)
            {
                var call = Str().Trim().ToUpperInvariant().Replace("<", "").Replace(">", ""); var grid = Str().Trim().ToUpperInvariant();
                if (LooksLikeCall(call) && Locator.IsValid(grid)) r.Add((call, grid));
            }
            return r;
        }

        /// <summary>
        /// Scarica le fonti e riscrive il file: intestazione nuova, blocchi da tenere (voci a mano, cluster, fissi) così come
        /// sono, poi le voci delle fonti in ordine alfabetico; restano le voci del file precedente che le fonti non hanno e i
        /// locatori a 6 caratteri precedenti dove una fonte ne ha solo 4 dello stesso quadrato.
        /// </summary>
        public static async Task<string> UpdateAsync(HttpClient http, string path, Action<string> status)
        {
            var merged = new Dictionary<string, string>(1_400_000, StringComparer.Ordinal);
            var parts = new List<string>();
            foreach (var (name, url, bin) in Sources)
            {
                try
                {
                    status?.Invoke("CALL3: scarico " + name + "…");
                    var bytes = await http.GetByteArrayAsync(url);
                    var list = await Task.Run(() => bin ? ParseGridData(bytes) : ParseCall3(Latin1.GetString(bytes)));
                    if (list.Count < 300) { parts.Add(name + ": file non valido"); continue; }
                    int added = 0;
                    foreach (var (c, g) in list) if (!merged.ContainsKey(c)) { merged[c] = g; added++; }
                    parts.Add($"{name}: {list.Count:N0} ({added:N0} nuovi)");
                }
                catch (Exception ex) { parts.Add(name + ": non riuscito (" + ex.Message + ")"); }
            }
            if (merged.Count < 50_000) throw new InvalidDataException("fonti non raggiungibili o troppo piccole: " + string.Join("; ", parts));

            status?.Invoke("CALL3: unisco con il file precedente…");
            return await Task.Run(() =>
            {
                var keep = new List<string>();
                var keepCalls = new HashSet<string>(StringComparer.Ordinal);
                string bodyMark = MarkBody;
                int kept = 0, six = 0;
                if (File.Exists(path))
                {
                    bool inKeep = false;
                    foreach (var line in File.ReadLines(path, Latin1))
                    {
                        if (IsKeepMark(line)) { inKeep = true; keep.Add(line); continue; }
                        if (IsBodyMark(line)) { inKeep = false; bodyMark = line.Split(']')[0] + "]"; continue; }
                        if (line.StartsWith("//") || line.Trim().Length == 0) continue;
                        if (inKeep) { keep.Add(line); int k = line.IndexOf(','); if (k > 0) keepCalls.Add(line.Substring(0, k).Trim().ToUpperInvariant()); continue; }
                        var p = line.Split(',');
                        if (p.Length < 2) continue;
                        string call = p[0].Trim().ToUpperInvariant(), loc = p[1].Trim().ToUpperInvariant();
                        if (!LooksLikeCall(call) || !Locator.IsValid(loc)) continue;
                        if (!merged.TryGetValue(call, out var g)) { merged[call] = loc; kept++; }
                        else if (g.Length == 4 && loc.Length == 6 && loc.StartsWith(g)) { merged[call] = loc; six++; }
                    }
                }
                parts.Add($"dal file precedente: {kept:N0} (+{six:N0} a 6 caratteri)");
                foreach (var c in keepCalls) merged.Remove(c);
                if (!keep.Any(l => IsKeepMark(l))) keep.Insert(0, MarkManual + " voci inserite a mano in YA-ROT: valgono sopra le fonti e restano agli aggiornamenti");

                string tmp = path + ".tmp";
                using (var sw = new StreamWriter(tmp, false, Latin1, 1 << 16))
                {
                    sw.NewLine = "\n";
                    sw.WriteLine("// CALL3.TXT riscritto da YA-ROT il " + DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm") + " UTC");
                    sw.WriteLine("// Fonti, in ordine di precedenza: voci a mano, WSJT-X Improved (DG2YCB), CALL3.TXT EME di W7GJ, grid_data.bin di JTDX; poi le voci del file precedente");
                    sw.WriteLine("// " + string.Join(" · ", parts));
                    sw.WriteLine("// Contains " + (merged.Count + keepCalls.Count) + " unique callsigns.");
                    sw.WriteLine("//");
                    foreach (var l in keep) sw.WriteLine(l);
                    sw.WriteLine(bodyMark);
                    foreach (var kv in merged.OrderBy(k => k.Key, StringComparer.Ordinal)) sw.WriteLine(kv.Key + "," + kv.Value + ",,,");
                }
                File.Copy(tmp, path, true); File.Delete(tmp);
                return $"CALL3.TXT aggiornato: {merged.Count + keepCalls.Count:N0} nominativi · " + string.Join(" · ", parts);
            });
        }
    }
}
