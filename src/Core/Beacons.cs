// YA-ROT - beacon VHF, UHF e microonde (bozzetto approvato da IC8TEM il 10/12/2026): elenco IARU Regione 1 (iaru-r1-c5-beacons.org),
// soprattutto dai 1296 MHz in su. L'elenco si scarica e si tiene in Dati/beacon.txt; si possono aggiungere i propri beacon in
// Dati/beacon-personali.csv (una riga per beacon: nominativo;MHz;locatore;note). La lettura è tollerante: da ogni riga di una
// tabella HTML, di un CSV o di un testo si prendono il nominativo, la frequenza in MHz e il locatore (4…10 caratteri), così
// il programma continua a funzionare anche se il sito cambia l'impaginazione.
using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;

namespace YaRot
{
    public sealed class Beacon
    {
        public string Call = "", Locator = "", Notes = "", Source = "";
        public double MHz;
        public LatLon Pos;
        public bool Personal;
        // calcolati per il proprio QTH
        public double Az, Km, HorizonEl;
        public bool Reachable;
        public string Band => Beacons.BandOf(MHz);
        public override string ToString() => $"{Call} {MHz.ToString("0.000", CultureInfo.InvariantCulture)} {Locator}";
    }

    public static class Beacons
    {
        public const string DefaultUrl = "https://iaru-r1-c5-beacons.org/";
        public static readonly (string Id, string Label, double Lo, double Hi, double Range)[] BandList =
        {
            ("50", "50", 50, 54, 900), ("144", "144", 144, 148, 800), ("432", "432", 430, 440, 650), ("1296", "1296", 1240, 1300, 500),
            ("2320", "2,3 G", 2300, 2450, 400), ("3400", "3,4 G", 3300, 3500, 350), ("5760", "5,7 G", 5650, 5850, 300),
            ("10368", "10 G", 10000, 10500, 300), ("24048", "24 G", 24000, 24250, 150), ("47088", "47 G", 47000, 47200, 80),
        };
        public static List<Beacon> All = new List<Beacon>();
        public static string Status = "";
        public static event Action Changed;

        static string CacheFile => Path.Combine(AppSettings.DataDir, "beacon.txt");
        static string PersonalFile => Path.Combine(AppSettings.DataDir, "beacon-personali.csv");

        public static string BandOf(double mhz)
        {
            foreach (var b in BandList) if (mhz >= b.Lo && mhz <= b.Hi) return b.Id;
            return "";
        }

        public static double RangeKm(string band)
        {
            foreach (var b in BandList) if (b.Id == band) return b.Range;
            return 500;
        }

        static readonly Regex RxCall = new Regex(@"\b([A-Z0-9]{1,3}[0-9][A-Z0-9]{0,4}[A-Z](?:/[A-Z0-9]{1,4})?)\b", RegexOptions.Compiled);
        static readonly Regex RxFreq = new Regex(@"\b(\d{2,5}[.,]\d{1,4})\b", RegexOptions.Compiled);
        static readonly Regex RxLoc = new Regex(@"\b([A-R]{2}[0-9]{2}(?:[A-X]{2}(?:[0-9]{2}(?:[A-X]{2})?)?)?)\b", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        /// <summary>Righe di testo da HTML (una per riga di tabella), CSV o testo semplice.</summary>
        static IEnumerable<string> Rows(string text)
        {
            if (text.IndexOf("<tr", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                foreach (Match m in Regex.Matches(text, @"<tr[\s\S]*?</tr>", RegexOptions.IgnoreCase))
                {
                    var cells = Regex.Matches(m.Value, @"<t[dh][^>]*>([\s\S]*?)</t[dh]>", RegexOptions.IgnoreCase)
                        .Select(c => WebUtility.HtmlDecode(Regex.Replace(c.Groups[1].Value, "<[^>]+>", " ")).Trim());
                    yield return string.Join(" ; ", cells);
                }
                yield break;
            }
            foreach (var l in text.Replace("\r", "").Split('\n')) yield return l;
        }

        /// <summary>Beacon trovati nel testo: nominativo, frequenza in una banda radioamatoriale da 50 MHz in su, locatore.</summary>
        public static List<Beacon> Parse(string text, string source, bool personal = false)
        {
            var res = new List<Beacon>();
            foreach (var row in Rows(text))
            {
                if (row.Length < 8 || row.TrimStart().StartsWith("#")) continue;
                var up = row.ToUpperInvariant();
                double mhz = 0;
                foreach (Match f in RxFreq.Matches(row))
                {
                    double v = double.Parse(f.Groups[1].Value.Replace(',', '.'), CultureInfo.InvariantCulture);
                    if (v > 50000 && v < 50000000) v /= 1000;   // in kHz
                    if (BandOf(v) != "") { mhz = v; break; }
                }
                if (mhz == 0) continue;
                string loc = null;
                foreach (Match m in RxLoc.Matches(up))
                {
                    var t = m.Groups[1].Value;
                    if (t.Length >= 6 && Locator.TryParse(t, out _)) { loc = t; break; }
                    if (loc == null && t.Length == 4 && Locator.TryParse(t, out _)) loc = t;
                }
                if (loc == null || !Locator.TryParse(loc, out var pos)) continue;
                string call = null;
                foreach (Match m in RxCall.Matches(up))
                {
                    var c = m.Groups[1].Value;
                    if (c == loc || c.Length < 3 || !c.Any(char.IsLetter) || !c.Any(char.IsDigit)) continue;
                    if (Regex.IsMatch(c, @"^\d")) { if (!Regex.IsMatch(c, @"^\d[A-Z]")) continue; }
                    call = c; break;
                }
                if (call == null) continue;
                string notes = Regex.Replace(row, @"\s*;\s*", " · ").Trim(' ', '·');
                if (notes.Length > 160) notes = notes.Substring(0, 160) + "…";
                res.Add(new Beacon { Call = call, MHz = mhz, Locator = loc, Pos = pos, Notes = notes, Source = source, Personal = personal });
            }
            // un solo beacon per nominativo e banda
            return res.GroupBy(b => b.Call + "|" + b.Band).Select(g => g.OrderByDescending(b => b.Locator.Length).First()).ToList();
        }

        /// <summary>Elenco salvato e beacon personali, senza rete.</summary>
        public static void LoadLocal()
        {
            var list = new List<Beacon>();
            try { if (File.Exists(CacheFile)) list.AddRange(Parse(File.ReadAllText(CacheFile), "IARU")); } catch (Exception ex) { ErrorLog.Write("beacon.txt", ex); }
            try { if (File.Exists(PersonalFile)) list.AddRange(Parse(File.ReadAllText(PersonalFile), L.T("personali"), true)); } catch (Exception ex) { ErrorLog.Write("beacon-personali.csv", ex); }
            All = list.GroupBy(b => b.Call + "|" + b.Band).Select(g => g.OrderBy(b => b.Personal ? 0 : 1).First()).OrderBy(b => b.MHz).ToList();
            Status = All.Count == 0 ? L.T("nessun beacon: premi «Aggiorna elenco»") : L.F("{0} beacon", All.Count) + (File.Exists(CacheFile) ? " · " + File.GetLastWriteTime(CacheFile).ToString("dd/MM/yyyy") : "");
            try { Changed?.Invoke(); } catch { }
        }

        /// <summary>Scarica l'elenco (la pagina indicata e le pagine di banda che collega) e lo salva in Dati/beacon.txt.</summary>
        public static async Task<string> UpdateAsync(HttpClient http, string url)
        {
            url = string.IsNullOrWhiteSpace(url) ? DefaultUrl : url.Trim();
            var sb = new System.Text.StringBuilder();
            var seen = new HashSet<string>();
            async Task Get(string u)
            {
                if (!seen.Add(u) || seen.Count > 25) return;
                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(60));
                using var rs = await http.GetAsync(u, cts.Token);
                // se il sito non accetta lo scaricamento da programma, si spiega come importare la pagina salvata dal browser
                if (!rs.IsSuccessStatusCode)
                    throw new HttpRequestException(L.F("il sito ha risposto {0}: apri la pagina nel browser, salvala e usa «Importa file…»", (int)rs.StatusCode));
                var t = await rs.Content.ReadAsStringAsync(cts.Token);
                sb.AppendLine(t);
                if (seen.Count > 1) return;
                // pagine collegate che parlano di beacon, bande o liste (stesso sito)
                var bas = new Uri(u);
                foreach (Match m in Regex.Matches(t, @"href=""([^""#]+)""", RegexOptions.IgnoreCase))
                {
                    var h = WebUtility.HtmlDecode(m.Groups[1].Value);
                    if (!Regex.IsMatch(h, @"beacon|band|list|\d+\s*(mhz|ghz|cm)|csv|export", RegexOptions.IgnoreCase)) continue;
                    if (!Uri.TryCreate(bas, h, out var abs) || abs.Host != bas.Host) continue;
                    try { await Get(abs.ToString()); } catch { }
                }
            }
            await Get(url);
            var found = Parse(sb.ToString(), "IARU");
            if (found.Count == 0) throw new InvalidDataException(L.T("nessun beacon riconosciuto nella pagina: indica un altro indirizzo o importa un file"));
            Directory.CreateDirectory(AppSettings.DataDir);
            File.WriteAllLines(CacheFile, new[] { "# YA-ROT - beacon da " + url + " - " + DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm") + " UTC" }
                .Concat(found.Select(b => $"{b.Call};{b.MHz.ToString("0.000", CultureInfo.InvariantCulture)};{b.Locator};{b.Notes.Replace(';', ',')}")));
            LoadLocal();
            return L.F("{0} beacon scaricati", found.Count);
        }

        /// <summary>Importa un file (CSV, testo o pagina HTML salvata) nei beacon personali.</summary>
        public static int Import(string path)
        {
            var found = Parse(File.ReadAllText(path), L.T("personali"), true);
            if (found.Count == 0) return 0;
            Directory.CreateDirectory(AppSettings.DataDir);
            var lines = new List<string>();
            if (!File.Exists(PersonalFile)) lines.Add("# YA-ROT - beacon personali: nominativo;MHz;locatore;note");
            lines.AddRange(found.Select(b => $"{b.Call};{b.MHz.ToString("0.000", CultureInfo.InvariantCulture)};{b.Locator};{b.Notes.Replace(';', ',')}"));
            File.AppendAllLines(PersonalFile, lines);
            LoadLocal();
            return found.Count;
        }

        /// <summary>Azimut, distanza, orizzonte e raggiungibilità dal proprio QTH.</summary>
        public static void Compute(LatLon me, Horizon hz, double closedDeg)
        {
            foreach (var b in All)
            {
                b.Az = Geo.Azimuth(me, b.Pos);
                b.Km = Geo.DistKm(me, b.Pos);
                b.HorizonEl = hz != null && hz.Valid ? hz.At(b.Az) : 0;
                b.Reachable = b.Km <= RangeKm(b.Band) && !(hz != null && hz.Valid && b.HorizonEl >= closedDeg);
            }
        }
    }
}
