// YA-ROT - satelliti: elementi kepleriani (TLE) da CelesTrak, calcolo SGP4 con SGP.NET (MIT), frequenze da SatNOGS DB.
using System.Globalization;
using System.Text.Json;
using SGPdotNET.CoordinateSystem;
using SGPdotNET.Observation;
using SGPdotNET.TLE;
using SGPdotNET.Util;

namespace YaRot
{
    public sealed class Transmitter
    {
        public string Description = "", Mode = "", Status = "";
        public long? UplinkLow, UplinkHigh, DownlinkLow, DownlinkHigh;
        public bool Alive, Invert;
        public override string ToString()
        {
            static string F(long? hz) => hz.HasValue ? (hz.Value / 1e6).ToString("0.000###", CultureInfo.InvariantCulture) : "";
            string dn = DownlinkLow.HasValue ? "↓ " + F(DownlinkLow) + (DownlinkHigh.HasValue && DownlinkHigh != DownlinkLow ? "–" + F(DownlinkHigh) : "") : "";
            string up = UplinkLow.HasValue ? "↑ " + F(UplinkLow) + (UplinkHigh.HasValue && UplinkHigh != UplinkLow ? "–" + F(UplinkHigh) : "") : "";
            return (Description + "  " + Mode + "  " + dn + "  " + up + (Invert ? "  (invertente)" : "")).Trim();
        }
    }

    public sealed class SatInfo
    {
        public string Name;
        public int Norad;
        public Satellite Sat;
        public override string ToString() => Name;
    }

    public struct SatLook { public double Az, El, RangeKm, RangeRateKmS; public LatLon Sub; public bool Valid; }

    public struct SatPass { public DateTime Aos, Los, MaxTime; public double MaxEl, AosAz, LosAz; }

    public sealed class Satellites
    {
        public List<SatInfo> All = new List<SatInfo>();
        public Dictionary<int, List<Transmitter>> Tx = new Dictionary<int, List<Transmitter>>();
        public DateTime TleTime;
        public string Status = "";
        public event Action Changed;

        static string TleFile => Path.Combine(AppSettings.DataDir, "satelliti.tle");
        static string TxFile => Path.Combine(AppSettings.DataDir, "satnogs_transmitters.json");
        const string TxUrl = "https://db.satnogs.org/api/transmitters/?format=json";

        /// <summary>Carica i TLE salvati; se sono più vecchi di maxAgeH (o se force) li riscarica, con le frequenze di SatNOGS.</summary>
        public async Task LoadAsync(HttpClient http, string url, double maxAgeH, bool force)
        {
            try
            {
                bool old = !File.Exists(TleFile) || (DateTime.UtcNow - File.GetLastWriteTimeUtc(TleFile)).TotalHours > maxAgeH;
                if (force || old)
                {
                    Status = "Scarico gli elementi kepleriani…"; Changed?.Invoke();
                    try
                    {
                        string t = await http.GetStringAsync(url);
                        if (t.Contains("\n1 ") && t.Contains("\n2 ")) { File.WriteAllText(TleFile + ".part", t); File.Move(TleFile + ".part", TleFile, true); }
                        else Status = "CelesTrak ha risposto senza TLE: tengo quelli salvati";
                    }
                    catch (Exception ex) { Status = "TLE non scaricati (" + ex.Message + "): uso quelli salvati"; }
                    try
                    {
                        Status = "Scarico le frequenze da SatNOGS…"; Changed?.Invoke();
                        var b = await http.GetByteArrayAsync(TxUrl);
                        if (b.Length > 1000) { File.WriteAllBytes(TxFile + ".part", b); File.Move(TxFile + ".part", TxFile, true); }
                    }
                    catch (Exception ex) { ErrorLog.Write("SatNOGS", ex); }
                }
                await Task.Run(Parse);
                // 0.7.4: a fine lavoro un messaggio che sostituisce «Scarico…» nella barra di stato
                if (Status.StartsWith("Scarico") || Status == "") Status = L.F("satelliti pronti: {0}", All.Count);
                DiagLog.Write("satelliti", Status);
            }
            catch (Exception ex) { Status = "Satelliti non disponibili: " + ex.Message; ErrorLog.Write("satelliti", ex); }
            Changed?.Invoke();
        }

        void Parse()
        {
            var list = new List<SatInfo>();
            if (File.Exists(TleFile))
            {
                TleTime = File.GetLastWriteTimeUtc(TleFile);
                var lines = File.ReadAllLines(TleFile).Select(l => l.TrimEnd()).Where(l => l.Length > 0).ToList();
                for (int i = 0; i + 2 < lines.Count; i++)
                {
                    if (!lines[i + 1].StartsWith("1 ") || !lines[i + 2].StartsWith("2 ")) continue;
                    try
                    {
                        string name = lines[i].Trim();
                        var tle = new Tle(name, lines[i + 1], lines[i + 2]);
                        int norad = int.Parse(lines[i + 1].Substring(2, 5).Trim(), CultureInfo.InvariantCulture);
                        list.Add(new SatInfo { Name = name, Norad = norad, Sat = new Satellite(tle) });
                        i += 2;
                    }
                    catch { }
                }
            }
            var tx = new Dictionary<int, List<Transmitter>>();
            if (File.Exists(TxFile))
            {
                try
                {
                    using var doc = JsonDocument.Parse(File.ReadAllBytes(TxFile));
                    foreach (var e in doc.RootElement.EnumerateArray())
                    {
                        if (!e.TryGetProperty("norad_cat_id", out var n) || n.ValueKind != JsonValueKind.Number) continue;
                        long? L(string k) => e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetInt64() : null;
                        string S(string k) => e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : "";
                        bool B(string k) => e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.True;
                        var t = new Transmitter
                        {
                            Description = S("description"), Mode = S("mode"), Status = S("status"),
                            UplinkLow = L("uplink_low"), UplinkHigh = L("uplink_high"), DownlinkLow = L("downlink_low"), DownlinkHigh = L("downlink_high"),
                            Alive = B("alive"), Invert = B("invert")
                        };
                        if (t.Status != "" && t.Status != "active") continue;
                        int id = n.GetInt32();
                        if (!tx.TryGetValue(id, out var l)) tx[id] = l = new List<Transmitter>();
                        l.Add(t);
                    }
                }
                catch (Exception ex) { ErrorLog.Write("lettura SatNOGS", ex); }
            }
            All = list.OrderBy(s => s.Name, StringComparer.OrdinalIgnoreCase).ToList();
            Tx = tx;
        }

        public List<Transmitter> TransmittersOf(SatInfo s) => s != null && Tx.TryGetValue(s.Norad, out var l) ? l : new List<Transmitter>();

        public static SatLook Look(SatInfo s, LatLon qth, double heightM, DateTime utc)
        {
            try
            {
                var gs = new GroundStation(new GeodeticCoordinate(Angle.FromDegrees(qth.Lat), Angle.FromDegrees(qth.Lon), heightM / 1000.0));
                var o = gs.Observe(s.Sat, utc);
                var g = s.Sat.Predict(utc).ToGeodetic();
                return new SatLook
                {
                    Az = Geo.Norm360(o.Azimuth.Degrees), El = o.Elevation.Degrees, RangeKm = o.Range, RangeRateKmS = o.RangeRate,
                    Sub = new LatLon(g.Latitude.Degrees, ((g.Longitude.Degrees + 540) % 360) - 180), Valid = true
                };
            }
            catch { return default; }
        }

        /// <summary>Punto sotto il satellite (traccia al suolo).</summary>
        public static LatLon? SubPoint(SatInfo s, DateTime utc)
        {
            try
            {
                var g = s.Sat.Predict(utc).ToGeodetic();
                return new LatLon(g.Latitude.Degrees, ((g.Longitude.Degrees + 540) % 360) - 180);
            }
            catch { return null; }
        }

        /// <summary>Prossimo passaggio sopra minEl entro 24 ore (passo 20 s, poi raffinato a 1 s).</summary>
        public static SatPass? NextPass(SatInfo s, LatLon qth, double heightM, DateTime from, double minEl = 0)
        {
            DateTime t = from, end = from.AddHours(24);
            var first = Look(s, qth, heightM, t);
            if (!first.Valid) return null;
            bool up = first.El > minEl;
            DateTime aos = up ? from : default;
            if (!up)
            {
                while (t < end) { t = t.AddSeconds(20); if (Look(s, qth, heightM, t).El > minEl) break; }
                if (t >= end) return null;
                var a = t.AddSeconds(-20);
                while (a < t && Look(s, qth, heightM, a).El <= minEl) a = a.AddSeconds(1);
                aos = a;
            }
            double maxEl = -90; DateTime maxT = aos; t = aos;
            while (t < aos.AddHours(12))
            {
                var l = Look(s, qth, heightM, t);
                if (l.El <= minEl && t > aos) break;
                if (l.El > maxEl) { maxEl = l.El; maxT = t; }
                t = t.AddSeconds(10);
            }
            return new SatPass { Aos = aos, Los = t, MaxEl = maxEl, MaxTime = maxT, AosAz = Look(s, qth, heightM, aos).Az, LosAz = Look(s, qth, heightM, t).Az };
        }

        /// <summary>Frequenza ricevuta corretta per Doppler (Hz) dalla velocità radiale (km/s, positiva se si allontana).</summary>
        public static double Doppler(double fHz, double rangeRateKmS) => fHz * (1 - rangeRateKmS / 299792.458);
    }
}
