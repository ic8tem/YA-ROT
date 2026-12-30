// YA-ROT - vento forte (1.4, IC8TEM 30/12/2026): dal QTH si legge il vento attuale e delle prossime ore da Open-Meteo
// (senza chiave) e, sopra la soglia, si propone di parcheggiare il rotore, di allineare il boom al vento o di metterlo
// di traverso, sempre con lo spostamento più breve.
using System.Globalization;
using System.Text.Json;

namespace YaRot
{
    public class WindSettings
    {
        public bool On = false;
        public double Threshold = 60;        // nell'unità scelta
        public string Unit = "kmh";          // kmh | mph | kn
        public bool Gusts = true;            // conta le raffiche (altrimenti il vento medio)
        public int EveryMin = 15;
        public int AheadHours = 3;           // ore di previsione considerate
        public string Default = "aligned";   // park | aligned | cross
        public bool AutoAfter5 = false;      // se nessuno risponde entro 5 minuti gira da solo sulla proposta di serie
        public bool RepeatOnRise = true;     // avvisa di nuovo se il vento sale di altri RiseStep
        public double RiseStep = 10;         // nell'unità scelta
        public double DirTolerance = 30;     // se la direzione cambia entro questi gradi non si muove nulla
    }

    public sealed class WindReading
    {
        public double SpeedKmh, GustKmh, DirDeg;   // direzione da cui arriva il vento
        public DateTime When;                      // ora della lettura (o della previsione usata)
        public bool Forecast;                      // presa dalla previsione delle prossime ore
        public double ValueKmh(WindSettings w) => w.Gusts ? Math.Max(GustKmh, SpeedKmh) : SpeedKmh;
    }

    public static class Wind
    {
        public static WindReading Last;
        public static string LastError = "";

        public static double FromKmh(double kmh, string unit) => unit == "mph" ? kmh / 1.609344 : unit == "kn" ? kmh / 1.852 : kmh;
        public static double ToKmh(double v, string unit) => unit == "mph" ? v * 1.609344 : unit == "kn" ? v * 1.852 : v;
        public static string UnitLabel(string unit) => unit == "mph" ? "mi/h" : unit == "kn" ? L.T("nodi") : "km/h";
        public static string Fmt(double kmh, string unit) => FromKmh(kmh, unit).ToString("0", CultureInfo.InvariantCulture) + " " + UnitLabel(unit);

        static readonly string[] Pts = { "N", "NNE", "NE", "ENE", "E", "ESE", "SE", "SSE", "S", "SSO", "SO", "OSO", "O", "ONO", "NO", "NNO" };
        public static string Compass(double deg)
        {
            string p = Pts[(int)Math.Round(Geo.Norm360(deg) / 22.5) % 16], w = L.T("O");
            return w.Length == 1 && w[0] < 128 ? p.Replace("O", w) : p;
        }

        /// <summary>Vento attuale e, se più forte, quello previsto nelle prossime ore.</summary>
        public static async Task<WindReading> FetchAsync(HttpClient http, LatLon p, WindSettings w, CancellationToken ct)
        {
            try
            {
                string url = string.Format(CultureInfo.InvariantCulture,
                    "https://api.open-meteo.com/v1/forecast?latitude={0:0.####}&longitude={1:0.####}&current=wind_speed_10m,wind_direction_10m,wind_gusts_10m&hourly=wind_speed_10m,wind_direction_10m,wind_gusts_10m&forecast_hours={2}&wind_speed_unit=kmh&timezone=UTC",
                    p.Lat, p.Lon, Math.Clamp(w.AheadHours, 1, 24));
                using var doc = JsonDocument.Parse(await http.GetStringAsync(url, ct));
                var root = doc.RootElement;
                var cur = root.GetProperty("current");
                var best = new WindReading
                {
                    SpeedKmh = cur.GetProperty("wind_speed_10m").GetDouble(),
                    GustKmh = cur.TryGetProperty("wind_gusts_10m", out var g) && g.ValueKind == JsonValueKind.Number ? g.GetDouble() : 0,
                    DirDeg = cur.GetProperty("wind_direction_10m").GetDouble(),
                    When = DateTime.UtcNow,
                };
                if (w.AheadHours > 0 && root.TryGetProperty("hourly", out var h))
                {
                    var ts = h.GetProperty("time"); var sp = h.GetProperty("wind_speed_10m"); var dr = h.GetProperty("wind_direction_10m");
                    h.TryGetProperty("wind_gusts_10m", out var gu);
                    for (int i = 0; i < ts.GetArrayLength(); i++)
                    {
                        if (sp[i].ValueKind != JsonValueKind.Number || dr[i].ValueKind != JsonValueKind.Number) continue;
                        var r = new WindReading { SpeedKmh = sp[i].GetDouble(), DirDeg = dr[i].GetDouble(), Forecast = true,
                            GustKmh = gu.ValueKind == JsonValueKind.Array && gu[i].ValueKind == JsonValueKind.Number ? gu[i].GetDouble() : 0,
                            When = DateTime.TryParse(ts[i].GetString(), CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var t) ? t : DateTime.UtcNow };
                        if (r.When < DateTime.UtcNow.AddMinutes(-30)) continue;
                        if (r.ValueKmh(w) > best.ValueKmh(w) + 0.1) best = r;
                    }
                }
                Last = best; LastError = "";
                return best;
            }
            catch (Exception ex) when (!(ex is OperationCanceledException)) { LastError = ex.Message; return null; }
        }

        /// <summary>Le due direzioni dell'antenna per una scelta: allineato = vento o 180° oltre, traverso = vento ±90°.</summary>
        public static double[] Candidates(string kind, double windDir, double parkAz) => kind switch
        {
            "aligned" => new[] { Geo.Norm360(windDir), Geo.Norm360(windDir + 180) },
            "cross" => new[] { Geo.Norm360(windDir + 90), Geo.Norm360(windDir + 270) },
            _ => new[] { Geo.Norm360(parkAz) },
        };

        /// <summary>La differenza angolare più piccola tra due direzioni (0…180).</summary>
        public static double AngDiff(double a, double b) { double d = Math.Abs(Geo.Norm360(a - b)); return d > 180 ? 360 - d : d; }
    }
}
