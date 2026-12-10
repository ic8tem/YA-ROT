// YA-ROT - orizzonte del QTH dal terreno, facoltativo: quote del Copernicus DEM GLO-90 (ESA, 90 m) tramite la
// Open-Meteo Elevation API (gratuita, senza chiave, fino a 100 punti per richiesta). Solo informativo: dice dove
// l'orizzonte è chiuso, non impedisce di girare l'antenna. Salvato in Dati/orizzonte.txt.
using System.Globalization;
using System.Text;
using System.Text.Json;

namespace YaRot
{
    public sealed class Horizon
    {
        public const double Step = 2;                 // gradi di azimut fra due raggi
        public double[] El = Array.Empty<double>();   // elevazione dell'orizzonte per azimut (gradi)
        public double[] Dist = Array.Empty<double>(); // distanza dell'ostacolo più alto (km)
        public double GroundM, AntennaM;
        public string Locator = "";
        public DateTime When;
        public bool Valid => El.Length > 0;

        static string FilePath => Path.Combine(AppSettings.DataDir, "orizzonte.txt");

        public double At(double az)
        {
            int n = El.Length;
            if (n == 0) return double.NaN;
            double x = Geo.Norm360(az) / Step;
            int i = (int)Math.Floor(x) % n; double f = x - Math.Floor(x);
            return El[i] * (1 - f) + El[(i + 1) % n] * f;
        }

        public static Horizon Load()
        {
            var h = new Horizon();
            try
            {
                if (!File.Exists(FilePath)) return h;
                var el = new List<double>(); var di = new List<double>();
                foreach (var line in File.ReadAllLines(FilePath))
                {
                    if (line.StartsWith("#")) continue;
                    if (line.StartsWith("locator=")) { h.Locator = line.Substring(8).Trim(); continue; }
                    if (line.StartsWith("suolo=")) { h.GroundM = double.Parse(line.Substring(6), CultureInfo.InvariantCulture); continue; }
                    if (line.StartsWith("antenna=")) { h.AntennaM = double.Parse(line.Substring(8), CultureInfo.InvariantCulture); continue; }
                    if (line.StartsWith("data=")) { DateTime.TryParse(line.Substring(5), CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal, out h.When); continue; }
                    var p = line.Split(';');
                    if (p.Length >= 3) { el.Add(double.Parse(p[1], CultureInfo.InvariantCulture)); di.Add(double.Parse(p[2], CultureInfo.InvariantCulture)); }
                }
                if (el.Count == (int)(360 / Step)) { h.El = el.ToArray(); h.Dist = di.ToArray(); }
            }
            catch (Exception ex) { ErrorLog.Write("orizzonte", ex); }
            return h;
        }

        void Save()
        {
            var sb = new StringBuilder();
            sb.AppendLine("# YA-ROT - orizzonte dal terreno (Copernicus DEM GLO-90 tramite Open-Meteo); azimut;elevazione;distanza km");
            sb.AppendLine("locator=" + Locator);
            sb.AppendLine("suolo=" + GroundM.ToString("0.0", CultureInfo.InvariantCulture));
            sb.AppendLine("antenna=" + AntennaM.ToString("0.0", CultureInfo.InvariantCulture));
            sb.AppendLine("data=" + When.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture));
            for (int i = 0; i < El.Length; i++)
                sb.AppendLine((i * Step).ToString("0", CultureInfo.InvariantCulture) + ";" + El[i].ToString("0.00", CultureInfo.InvariantCulture) + ";" + Dist[i].ToString("0.0", CultureInfo.InvariantCulture));
            File.WriteAllText(FilePath, sb.ToString());
        }

        /// <summary>Quota del suolo (m s.l.m.) in un punto: Copernicus DEM GLO-90 tramite Open-Meteo.</summary>
        public static async Task<double> GroundAsync(HttpClient http, LatLon p, CancellationToken ct = default)
        {
            string url = "https://api.open-meteo.com/v1/elevation?latitude=" + p.Lat.ToString("0.#####", CultureInfo.InvariantCulture) +
                         "&longitude=" + p.Lon.ToString("0.#####", CultureInfo.InvariantCulture);
            using var doc = JsonDocument.Parse(await http.GetStringAsync(url, ct));
            var e = doc.RootElement.GetProperty("elevation")[0];
            return e.ValueKind == JsonValueKind.Number ? e.GetDouble() : 0;
        }

        static readonly double[] Distances = BuildDistances();
        static double[] BuildDistances()
        {
            var d = new List<double>();
            for (double x = 0.15; x < 2.0; x += 0.15) d.Add(x);
            for (double x = 2.0; x < 10.0; x += 0.4) d.Add(x);
            for (double x = 10.0; x <= 50.0; x += 1.0) d.Add(x);
            return d.ToArray();
        }

        /// <summary>Calcola l'orizzonte (raggio 50 km, rifrazione standard k = 4/3). Circa 120 richieste a Open-Meteo.</summary>
        public static async Task<Horizon> ComputeAsync(HttpClient http, string locator, LatLon qth, double antennaAgl, Action<string> status, CancellationToken ct)
        {
            var pts = new List<LatLon> { qth };
            int rays = (int)(360 / Step);
            for (int i = 0; i < rays; i++)
                foreach (var km in Distances) pts.Add(Geo.Destination(qth, i * Step, km / Geo.R));
            var h = new double[pts.Count];
            const int chunk = 100;
            int done = 0;
            for (int s = 0; s < pts.Count; s += chunk)
            {
                ct.ThrowIfCancellationRequested();
                var part = pts.Skip(s).Take(chunk).ToList();
                string url = "https://api.open-meteo.com/v1/elevation?latitude=" +
                    string.Join(",", part.Select(p => p.Lat.ToString("0.#####", CultureInfo.InvariantCulture))) + "&longitude=" +
                    string.Join(",", part.Select(p => p.Lon.ToString("0.#####", CultureInfo.InvariantCulture)));
                string json = null;
                for (int attempt = 0; attempt < 4 && json == null; attempt++)
                {
                    try { json = await http.GetStringAsync(url, ct); }
                    catch (OperationCanceledException) { throw; }
                    catch { await Task.Delay(1500 * (attempt + 1), ct); }
                }
                if (json == null) throw new IOException("Open-Meteo non risponde: riprova più tardi");
                using var doc = JsonDocument.Parse(json);
                int k = 0;
                foreach (var e in doc.RootElement.GetProperty("elevation").EnumerateArray())
                    h[s + k++] = e.ValueKind == JsonValueKind.Number ? e.GetDouble() : 0;
                done += part.Count;
                status?.Invoke($"Orizzonte: quote {done:N0} di {pts.Count:N0}…");
                await Task.Delay(120, ct);   // gentile con il servizio
            }
            const double kR = 4.0 / 3.0 * 6371000.0;
            double h0 = h[0] + antennaAgl;
            var hz = new Horizon { GroundM = h[0], AntennaM = antennaAgl, Locator = locator, When = DateTime.UtcNow, El = new double[rays], Dist = new double[rays] };
            int idx = 1;
            for (int i = 0; i < rays; i++)
            {
                double best = -90, bestD = 0;
                foreach (var km in Distances)
                {
                    double d = km * 1000, z = Math.Max(h[idx], 0) - h0 - d * d / (2 * kR);
                    double a = Math.Atan2(z, d) * 180 / Math.PI;
                    if (a > best) { best = a; bestD = km; }
                    idx++;
                }
                hz.El[i] = best; hz.Dist[i] = bestD;
            }
            hz.Save();
            return hz;
        }
    }
}
