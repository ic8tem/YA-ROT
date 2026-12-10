// YA-ROT - zone di puntamento (preset geografici) e continente della stazione dal cty.dat (AD1C, country-files.com).
// Riga "regionale": le zone del proprio continente; "Zone DX": quelle degli altri continenti; il resto in "Altre zone…".
using System.Globalization;
using System.Text.RegularExpressions;

namespace YaRot
{
    public sealed class Zone
    {
        public string Prefix, City, Cont;
        public double Lat, Lon;
        public bool Home, Dx;   // Home: tra le prime del proprio continente; Dx: proposta agli altri continenti
        public Zone(string pre, string city, string cont, double lat, double lon, bool home, bool dx)
        { Prefix = pre; City = city; Cont = cont; Lat = lat; Lon = lon; Home = home; Dx = dx; }
        public LatLon Pos => new LatLon(Lat, Lon);
        public override string ToString() => Prefix + " " + City;
    }

    public static class Zones
    {
        // Home = proposta di serie a chi sta in quel continente (le aree più popolose; per l'Europa la scelta di IC8TEM);
        // Dx = proposta di serie agli altri continenti; tutte le altre si attivano dalle impostazioni (Zone).
        public static readonly Zone[] All =
        {
            // Europa
            new Zone("UA3A", "Mosca", "EU", 55.76, 37.62, true, true),
            new Zone("UA1A", "San Pietroburgo", "EU", 59.93, 30.36, true, false),
            new Zone("DL", "Berlino", "EU", 52.52, 13.40, true, true),
            new Zone("SV1", "Atene", "EU", 37.98, 23.73, true, false),
            new Zone("EA4", "Madrid", "EU", 40.42, -3.70, true, false),
            new Zone("I0", "Roma", "EU", 41.90, 12.50, true, true),
            new Zone("G", "Londra", "EU", 51.51, -0.13, false, true),
            new Zone("F", "Parigi", "EU", 48.86, 2.35, false, false),
            new Zone("SM5", "Stoccolma", "EU", 59.33, 18.07, false, false),
            new Zone("OH", "Helsinki", "EU", 60.17, 24.94, false, false),
            new Zone("SP", "Varsavia", "EU", 52.23, 21.01, false, false),
            new Zone("CT1", "Lisbona", "EU", 38.72, -9.14, false, false),
            // Nord America
            new Zone("K2", "New York", "NA", 40.71, -74.01, true, true),
            new Zone("K6", "California", "NA", 34.05, -118.24, true, true),
            new Zone("K9", "Chicago", "NA", 41.88, -87.63, true, false),
            new Zone("XE1", "Città del Messico", "NA", 19.43, -99.13, true, false),
            new Zone("K5", "Dallas", "NA", 32.78, -96.80, true, false),
            new Zone("VE3", "Toronto", "NA", 43.65, -79.38, true, false),
            new Zone("K4", "Miami", "NA", 25.76, -80.19, false, false),
            new Zone("K1", "Boston", "NA", 42.36, -71.06, false, false),
            new Zone("K7", "Seattle", "NA", 47.61, -122.33, false, false),
            new Zone("VE2", "Montréal", "NA", 45.50, -73.57, false, false),
            new Zone("KL7", "Anchorage", "NA", 61.22, -149.90, false, false),
            // Sud America
            new Zone("PY2", "San Paolo", "SA", -23.55, -46.63, true, true),
            new Zone("LU·A", "Buenos Aires", "SA", -34.60, -58.38, true, true),
            new Zone("PY1", "Rio de Janeiro", "SA", -22.91, -43.17, true, false),
            new Zone("OA", "Lima", "SA", -12.05, -77.04, true, false),
            new Zone("HK", "Bogotá", "SA", 4.71, -74.07, true, false),
            new Zone("CE", "Santiago", "SA", -33.45, -70.67, true, false),
            new Zone("LU·X", "Patagonia", "SA", -51.62, -69.22, false, true),
            new Zone("YV", "Caracas", "SA", 10.48, -66.90, false, false),
            new Zone("CX", "Montevideo", "SA", -34.90, -56.16, false, false),
            new Zone("HC", "Quito", "SA", -0.18, -78.47, false, false),
            // Africa
            new Zone("SU", "Il Cairo", "AF", 30.04, 31.24, true, false),
            new Zone("5N", "Lagos", "AF", 6.52, 3.38, true, false),
            new Zone("9Q", "Kinshasa", "AF", -4.44, 15.27, true, false),
            new Zone("ZS6", "Johannesburg", "AF", -26.20, 28.05, true, false),
            new Zone("5Z", "Nairobi", "AF", -1.29, 36.82, true, false),
            new Zone("CN", "Casablanca", "AF", 33.57, -7.59, true, false),
            new Zone("ZS1", "Città del Capo", "AF", -33.92, 18.42, false, true),
            new Zone("6W", "Dakar", "AF", 14.72, -17.47, false, false),
            // Asia
            new Zone("JA1", "Tokyo", "AS", 35.68, 139.69, true, true),
            new Zone("VU2", "Nuova Delhi", "AS", 28.61, 77.21, true, false),
            new Zone("BY4", "Shanghai", "AS", 31.23, 121.47, true, false),
            new Zone("BY1", "Pechino", "AS", 39.90, 116.41, true, true),
            new Zone("S2", "Dacca", "AS", 23.81, 90.41, true, false),
            new Zone("HL", "Seul", "AS", 37.57, 126.98, true, false),
            new Zone("HZ", "Arabia", "AS", 24.71, 46.68, false, true),
            new Zone("4X", "Tel Aviv", "AS", 32.09, 34.78, false, false),
            new Zone("A6", "Dubai", "AS", 25.20, 55.27, false, false),
            new Zone("HS", "Bangkok", "AS", 13.76, 100.50, false, false),
            new Zone("9V", "Singapore", "AS", 1.35, 103.82, false, false),
            new Zone("UA9", "Novosibirsk", "AS", 55.01, 82.93, false, false),
            new Zone("UA0", "Vladivostok", "AS", 43.12, 131.89, false, false),
            // Oceania e isole del Pacifico (nel cty.dat KH6, YB e DU sono Oceania)
            new Zone("YB", "Giacarta", "OC", -6.21, 106.85, true, false),
            new Zone("DU", "Manila", "OC", 14.60, 120.98, true, false),
            new Zone("VK2", "Sydney", "OC", -33.87, 151.21, true, true),
            new Zone("VK3", "Melbourne", "OC", -37.81, 144.96, true, false),
            new Zone("ZL1", "Auckland", "OC", -36.85, 174.76, true, true),
            new Zone("VK4", "Brisbane", "OC", -27.47, 153.03, true, false),
            new Zone("VK6", "Perth", "OC", -31.95, 115.86, false, false),
            new Zone("ZL2", "Wellington", "OC", -41.29, 174.78, false, false),
            new Zone("KH6", "Hawaii", "OC", 21.31, -157.86, false, false),
            new Zone("3D2", "Figi", "OC", -18.14, 178.44, false, false),
            new Zone("FK", "Nuova Caledonia", "OC", -22.27, 166.44, false, false),
            new Zone("5W", "Samoa", "OC", -13.83, -171.76, false, false),
        };

        /// <summary>Chiave di una zona nelle impostazioni (ZonesShown).</summary>
        public static string Key(Zone z) => z.Prefix + "|" + z.City;

        public static readonly Dictionary<string, string> ContNames = new Dictionary<string, string>
        { ["EU"] = "Europa", ["NA"] = "Nord America", ["SA"] = "Sud America", ["AF"] = "Africa", ["AS"] = "Asia", ["OC"] = "Oceania" };

        /// <summary>Zone mostrate di serie (shown vuoto) o scelte nelle impostazioni.</summary>
        /// <summary>Elenco attivo: "popolose" (di serie), "completo" (tutte le città e capitali, utile per esempio sui 50 MHz)
        /// oppure "mio" (quelle spuntate nelle impostazioni).</summary>
        public static string Set = "popolose";

        static bool Shown(Zone z, string cont, List<string> shown) =>
            Set == "completo" ? true :
            Set == "mio" && shown != null && shown.Count > 0 ? shown.Contains(Key(z)) : (z.Cont == cont ? z.Home : z.Dx);
        public static List<Zone> Home(string cont, List<string> shown) => All.Where(z => z.Cont == cont && Shown(z, cont, shown)).ToList();
        public static List<Zone> Dx(string cont, List<string> shown) => All.Where(z => z.Cont != cont && Shown(z, cont, shown)).ToList();
        public static List<Zone> Others(string cont, List<string> shown) => All.Where(z => !Shown(z, cont, shown)).ToList();
        public static List<string> Defaults(string cont) => All.Where(z => z.Cont == cont ? z.Home : z.Dx).Select(Key).ToList();

        // ------------------------------------------------------------ continente

        static Dictionary<string, string> _prefix, _exact;
        static int _maxLen;
        static readonly Regex ReCont = new Regex(@"\{([A-Z]{2})\}", RegexOptions.Compiled);
        static readonly Regex ReMods = new Regex(@"\([0-9]+\)|\[[0-9]+\]|<[^>]*>|\{[^}]*\}|~[^~]*~", RegexOptions.Compiled);

        static void LoadCty()
        {
            if (_prefix != null) return;
            _prefix = new Dictionary<string, string>(StringComparer.Ordinal); _exact = new Dictionary<string, string>(StringComparer.Ordinal);
            string path = new[] { Path.Combine(AppSettings.DataDir, "cty.dat"), Path.Combine(AppSettings.AppDir, "cty.dat") }.FirstOrDefault(File.Exists);
            if (path == null) return;
            string cont = null, pending = "";
            foreach (var raw in File.ReadAllText(path, System.Text.Encoding.Latin1).Split('\n'))
            {
                var line = raw.TrimEnd('\r');
                if (line.Length == 0) continue;
                if (line[0] != ' ' && line[0] != '\t' && line.Contains(':'))
                {
                    var p = line.Split(':');
                    if (p.Length >= 8) { cont = p[3].Trim(); pending = ""; }
                    continue;
                }
                if (cont == null) continue;
                pending += line.Trim();
                if (!pending.EndsWith(";")) continue;
                foreach (var t0 in pending.TrimEnd(';').Split(','))
                {
                    var t = t0.Trim(); if (t.Length == 0) continue;
                    var m = ReCont.Match(t);
                    string c = m.Success ? m.Groups[1].Value : cont;
                    var key = ReMods.Replace(t, "").Trim().ToUpperInvariant();
                    if (key.Length == 0) continue;
                    if (key[0] == '=') _exact[key.Substring(1)] = c;
                    else { _prefix[key] = c; _maxLen = Math.Max(_maxLen, key.Length); }
                }
                pending = "";
            }
        }

        /// <summary>Continente dal nominativo (cty.dat); se non c'è, dalla posizione del locatore.</summary>
        public static string ContinentOf(string call, LatLon? pos)
        {
            try
            {
                LoadCty();
                if (!string.IsNullOrWhiteSpace(call) && _prefix != null && _prefix.Count > 0)
                {
                    var c = call.Trim().ToUpperInvariant();
                    if (_exact.TryGetValue(c, out var e)) return e;
                    string main = c.Contains('/') ? c.Split('/').OrderByDescending(x => x.Length).First() : c;
                    for (int n = Math.Min(_maxLen, main.Length); n > 0; n--)
                        if (_prefix.TryGetValue(main.Substring(0, n), out var v)) return v;
                }
            }
            catch (Exception ex) { ErrorLog.Write("cty.dat", ex); }
            return pos.HasValue ? FromPosition(pos.Value) : "EU";
        }

        static string FromPosition(LatLon p)
        {
            double la = p.Lat, lo = p.Lon;
            if (lo < -25) return la > 12 || (la > 7 && lo < -77) ? "NA" : "SA";
            if (la > 35 && lo < 60 && !(la < 42 && lo > 26)) return "EU";
            if (la < 37 && la > -36 && lo > -20 && lo < 52 && !(la > 12 && lo > 34)) return "AF";
            if ((la < -10 && lo > 110) || lo > 160 || lo < -150) return "OC";
            return "AS";
        }
    }
}
