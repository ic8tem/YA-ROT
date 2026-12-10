// YA-ROT - città della propria nazione come pillole di puntamento (0.7.0).
// Fonte: Natural Earth "populated places" (pubblico dominio), scaricato una volta in Dati/ come le mappe.
// La nazione si ricava dalle località più vicine al locatore (o si sceglie nelle impostazioni, Zone).
using System.Globalization;
using System.Text.Json;

namespace YaRot
{
    public sealed class City
    {
        public string Name = "", Country = "";
        public double Lat, Lon, Pop;
        public LatLon Pos => new LatLon(Lat, Lon);
        public override string ToString() => Name;
    }

    public static class Cities
    {
        public const string File = "ne_10m_populated_places_simple.geojson";
        public static List<City> All = new List<City>();
        public static string Status = "";
        public static event Action Changed;
        static bool _loading;

        public static string FilePath => Path.Combine(AppSettings.DataDir, File);

        public static async Task LoadAsync(HttpClient http)
        {
            if (_loading || All.Count > 0) return;
            _loading = true;
            try
            {
                var p = FilePath;
                if (!System.IO.File.Exists(p) || new FileInfo(p).Length < 10000)
                {
                    Status = L.T("Scarico l'elenco delle città (Natural Earth)…"); Changed?.Invoke();
                    var bytes = await http.GetByteArrayAsync(MapData.BaseUrl + File);
                    await System.IO.File.WriteAllBytesAsync(p + ".part", bytes);
                    System.IO.File.Move(p + ".part", p, true);
                }
                var list = await Task.Run(() => Parse(System.IO.File.ReadAllBytes(p)));
                All = list;
                Status = "";
                DiagLog.Write("città", $"{list.Count} località caricate");
            }
            catch (Exception ex)
            {
                Status = L.F("Elenco delle città non disponibile: {0}", ex.Message);
                ErrorLog.Write("città", ex);
            }
            finally { _loading = false; Changed?.Invoke(); }
        }

        static string Str(JsonElement p, params string[] names)
        {
            foreach (var n in names)
                foreach (var v in p.EnumerateObject())
                    if (string.Equals(v.Name, n, StringComparison.OrdinalIgnoreCase) && v.Value.ValueKind == JsonValueKind.String)
                        return v.Value.GetString() ?? "";
            return "";
        }

        static double Num(JsonElement p, params string[] names)
        {
            foreach (var n in names)
                foreach (var v in p.EnumerateObject())
                    if (string.Equals(v.Name, n, StringComparison.OrdinalIgnoreCase))
                    {
                        if (v.Value.ValueKind == JsonValueKind.Number) return v.Value.GetDouble();
                        if (v.Value.ValueKind == JsonValueKind.String && double.TryParse(v.Value.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var d)) return d;
                    }
            return double.NaN;
        }

        public static List<City> Parse(byte[] json)
        {
            var res = new List<City>();
            using var doc = JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty("features", out var feats)) return res;
            foreach (var f in feats.EnumerateArray())
            {
                if (!f.TryGetProperty("properties", out var p)) continue;
                var c = new City
                {
                    Name = Str(p, "name", "nameascii"),
                    Country = Str(p, "adm0name", "sov0name", "admin"),
                    Lat = Num(p, "latitude"), Lon = Num(p, "longitude"),
                    Pop = Num(p, "pop_max", "pop_min")
                };
                if ((double.IsNaN(c.Lat) || double.IsNaN(c.Lon)) && f.TryGetProperty("geometry", out var g) && g.ValueKind == JsonValueKind.Object
                    && g.TryGetProperty("coordinates", out var co) && co.ValueKind == JsonValueKind.Array && co.GetArrayLength() >= 2)
                { c.Lon = co[0].GetDouble(); c.Lat = co[1].GetDouble(); }
                if (double.IsNaN(c.Pop)) c.Pop = 0;
                if (c.Name == "" || c.Country == "" || double.IsNaN(c.Lat) || double.IsNaN(c.Lon)) continue;
                res.Add(c);
            }
            return res;
        }

        /// <summary>Nazione della stazione: la più frequente tra le 5 località più vicine (pesate con la distanza).</summary>
        public static string CountryNear(LatLon me)
        {
            if (All.Count == 0) return "";
            return All.Select(c => (c, km: Geo.DistKm(me, c.Pos))).OrderBy(x => x.km).Take(5)
                .GroupBy(x => x.c.Country).OrderByDescending(g => g.Sum(x => 1.0 / (1 + x.km))).First().Key;
        }

        public static List<string> Countries() => All.Select(c => c.Country).Distinct().OrderBy(x => x, StringComparer.CurrentCulture).ToList();

        /// <summary>Nazione in uso: quella scelta nelle impostazioni, altrimenti quella del locatore.</summary>
        public static string CountryFor(AppSettings s, LatLon me) =>
            !string.IsNullOrWhiteSpace(s.CitiesCountry) && All.Any(c => c.Country == s.CitiesCountry) ? s.CitiesCountry : CountryNear(me);

        /// <summary>Le città più popolose della nazione, escluse quelle a meno di 25 km dalla stazione.</summary>
        public static List<City> ForStation(AppSettings s, LatLon me)
        {
            if (!s.CitiesShow || All.Count == 0) return new List<City>();
            string country = CountryFor(s, me);
            return All.Where(c => c.Country == country && Geo.DistKm(me, c.Pos) >= 25)
                .GroupBy(c => c.Name).Select(g => g.OrderByDescending(c => c.Pop).First())
                .OrderByDescending(c => c.Pop).Take(Math.Clamp(s.CitiesCount, 1, 60)).ToList();
        }
    }
}
