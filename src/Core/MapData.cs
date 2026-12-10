// YA-ROT - terre, coste e confini da Natural Earth (pubblico dominio), scaricati una volta in Dati/ come LIVETROPOVHF.
using System.Text.Json;

namespace YaRot
{
    /// <summary>Una linea o un anello: coppie lat/lon in gradi, più il rettangolo che le contiene.</summary>
    public sealed class Shape
    {
        public float[] Lat, Lon;
        public float MinLat, MaxLat, MinLon, MaxLon;
        public Shape(List<float> lat, List<float> lon)
        {
            Lat = lat.ToArray(); Lon = lon.ToArray();
            MinLat = Lat.Min(); MaxLat = Lat.Max(); MinLon = Lon.Min(); MaxLon = Lon.Max();
        }
    }

    public sealed class MapLayerSet
    {
        public List<Shape> Land = new List<Shape>(), Coast = new List<Shape>(), Borders = new List<Shape>();
        public bool Loaded;
    }

    public sealed class MapData
    {
        public const string BaseUrl = "https://raw.githubusercontent.com/nvkelso/natural-earth-vector/master/geojson/";
        static readonly string[] Files50 = { "ne_50m_land.geojson", "ne_50m_coastline.geojson", "ne_50m_admin_0_boundary_lines_land.geojson" };
        static readonly string[] Files10 = { "ne_10m_land.geojson", "ne_10m_coastline.geojson", "ne_10m_admin_0_boundary_lines_land.geojson" };

        public MapLayerSet Low = new MapLayerSet(), High = new MapLayerSet();
        public string Status = "";
        public event Action Changed;

        public async Task LoadAsync(HttpClient http, bool wantHigh)
        {
            await LoadSet(http, Files50, Low, "1:50M");
            if (wantHigh) await LoadHighAsync(http);
        }

        public async Task LoadHighAsync(HttpClient http)
        {
            if (High.Loaded) return;
            await LoadSet(http, Files10, High, "1:10M");
        }

        async Task LoadSet(HttpClient http, string[] files, MapLayerSet set, string label)
        {
            try
            {
                foreach (var f in files)
                {
                    var p = Path.Combine(AppSettings.DataDir, f);
                    if (File.Exists(p) && new FileInfo(p).Length > 1000) continue;
                    Status = "Scarico la mappa " + label + " (" + f + ")…"; Changed?.Invoke();
                    var bytes = await http.GetByteArrayAsync(BaseUrl + f);
                    string tmp = p + ".part";
                    await File.WriteAllBytesAsync(tmp, bytes);
                    File.Move(tmp, p, true);
                }
                var land = await Task.Run(() => Read(Path.Combine(AppSettings.DataDir, files[0]), true));
                var coast = await Task.Run(() => Read(Path.Combine(AppSettings.DataDir, files[1]), false));
                var borders = await Task.Run(() => Read(Path.Combine(AppSettings.DataDir, files[2]), false));
                set.Land = land; set.Coast = coast; set.Borders = borders; set.Loaded = true;
                Status = "";
            }
            catch (Exception ex)
            {
                Status = "Mappa " + label + " non disponibile: " + ex.Message + " (puoi copiare i file Natural Earth in Dati/)";
                ErrorLog.Write("mappa " + label, ex);
            }
            Changed?.Invoke();
        }

        static List<Shape> Read(string path, bool outerOnly)
        {
            var res = new List<Shape>();
            if (!File.Exists(path)) return res;
            using var doc = JsonDocument.Parse(File.ReadAllBytes(path));
            if (!doc.RootElement.TryGetProperty("features", out var feats)) return res;
            foreach (var f in feats.EnumerateArray())
            {
                if (!f.TryGetProperty("geometry", out var g) || g.ValueKind != JsonValueKind.Object) continue;
                string type = g.GetProperty("type").GetString();
                var c = g.GetProperty("coordinates");
                switch (type)
                {
                    case "LineString": Add(res, c); break;
                    case "MultiLineString": foreach (var l in c.EnumerateArray()) Add(res, l); break;
                    case "Polygon": foreach (var r in c.EnumerateArray()) { Add(res, r); if (outerOnly) break; } break;
                    case "MultiPolygon":
                        foreach (var poly in c.EnumerateArray())
                            foreach (var r in poly.EnumerateArray()) { Add(res, r); if (outerOnly) break; }
                        break;
                }
            }
            return res;
        }

        static void Add(List<Shape> res, JsonElement arr)
        {
            var la = new List<float>(); var lo = new List<float>();
            foreach (var p in arr.EnumerateArray()) { lo.Add((float)p[0].GetDouble()); la.Add((float)p[1].GetDouble()); }
            if (la.Count >= 2) res.Add(new Shape(la, lo));
        }
    }
}
