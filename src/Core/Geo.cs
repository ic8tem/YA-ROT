// YA-ROT - geografia: punti, locatori Maidenhead (4-10 caratteri), distanza, azimut e proiezione azimutale equidistante.
using System.Globalization;

namespace YaRot
{
    public readonly struct LatLon
    {
        public readonly double Lat, Lon;
        public LatLon(double lat, double lon) { Lat = lat; Lon = lon; }
        public override string ToString() => Lat.ToString("0.0000", CultureInfo.InvariantCulture) + ", " + Lon.ToString("0.0000", CultureInfo.InvariantCulture);
    }

    public static class Locator
    {
        /// <summary>Centro del locatore (4, 6, 8 o 10 caratteri; ammessi anche 2 caratteri, il campo).</summary>
        public static bool TryParse(string loc, out LatLon p)
        {
            p = default;
            if (string.IsNullOrWhiteSpace(loc)) return false;
            var l = loc.Trim().ToUpperInvariant();
            if (l.Length % 2 != 0 || l.Length < 2 || l.Length > 10) return false;
            if (l[0] < 'A' || l[0] > 'R' || l[1] < 'A' || l[1] > 'R') return false;
            double lon = (l[0] - 'A') * 20 - 180, lat = (l[1] - 'A') * 10 - 90, w = 20, h = 10;
            for (int k = 2; k < l.Length; k += 2)
            {
                bool digits = (k / 2) % 2 == 1;   // coppie 2 e 4: cifre; 3 e 5: lettere
                char a = l[k], b = l[k + 1];
                if (digits)
                {
                    if (a < '0' || a > '9' || b < '0' || b > '9') return false;
                    w /= 10; h /= 10; lon += (a - '0') * w; lat += (b - '0') * h;
                }
                else
                {
                    if (a < 'A' || a > 'X' || b < 'A' || b > 'X') return false;
                    w /= 24; h /= 24; lon += (a - 'A') * w; lat += (b - 'A') * h;
                }
            }
            p = new LatLon(lat + h / 2, lon + w / 2);
            return true;
        }

        public static bool IsValid(string loc) => loc != null && loc.Trim().Length >= 4 && TryParse(loc, out _);

        public static string FromLatLon(double lat, double lon, int chars = 6)
        {
            double x = lon + 180, y = lat + 90;
            x = ((x % 360) + 360) % 360; y = Math.Max(0, Math.Min(179.999999, y));
            var sb = new System.Text.StringBuilder();
            double w = 20, h = 10;
            sb.Append((char)('A' + (int)(x / w))); sb.Append((char)('A' + (int)(y / h)));
            x %= w; y %= h;
            for (int k = 2; k < chars; k += 2)
            {
                bool digits = (k / 2) % 2 == 1;
                if (digits) { w /= 10; h /= 10; sb.Append((char)('0' + Math.Min(9, (int)(x / w)))); sb.Append((char)('0' + Math.Min(9, (int)(y / h)))); }
                else { w /= 24; h /= 24; sb.Append((char)('A' + Math.Min(23, (int)(x / w)))); sb.Append((char)('A' + Math.Min(23, (int)(y / h)))); }
                x %= w; y %= h;
            }
            return sb.ToString();
        }

        /// <summary>Accetta un locatore oppure "lat, lon" in gradi decimali.</summary>
        public static bool TryParseAny(string s, out LatLon p)
        {
            p = default;
            if (string.IsNullOrWhiteSpace(s)) return false;
            if (TryParse(s.Trim(), out p) && s.Trim().Length >= 4) return true;
            var parts = s.Replace(';', ',').Split(',');
            if (parts.Length == 2 &&
                double.TryParse(parts[0].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double la) &&
                double.TryParse(parts[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double lo) &&
                Math.Abs(la) <= 90 && Math.Abs(lo) <= 180)
            { p = new LatLon(la, lo); return true; }
            return false;
        }
    }

    public static class Geo
    {
        public const double R = 6371.0;
        public const double Deg = Math.PI / 180;

        public static double Norm360(double a) { a %= 360; return a < 0 ? a + 360 : a; }

        /// <summary>Distanza angolare (radianti) sul cerchio massimo.</summary>
        public static double Angle(LatLon a, LatLon b)
        {
            double p1 = a.Lat * Deg, p2 = b.Lat * Deg, dl = (b.Lon - a.Lon) * Deg;
            double s = Math.Sin((p2 - p1) / 2), t = Math.Sin(dl / 2);
            double h = s * s + Math.Cos(p1) * Math.Cos(p2) * t * t;
            return 2 * Math.Asin(Math.Min(1, Math.Sqrt(h)));
        }

        public static double DistKm(LatLon a, LatLon b) => Angle(a, b) * R;

        public static double Azimuth(LatLon a, LatLon b)
        {
            double p1 = a.Lat * Deg, p2 = b.Lat * Deg, dl = (b.Lon - a.Lon) * Deg;
            double y = Math.Sin(dl) * Math.Cos(p2);
            double x = Math.Cos(p1) * Math.Sin(p2) - Math.Sin(p1) * Math.Cos(p2) * Math.Cos(dl);
            return Norm360(Math.Atan2(y, x) / Deg);
        }

        /// <summary>Punto a distanza angolare c (radianti) lungo l'azimut az (gradi).</summary>
        public static LatLon Destination(LatLon from, double azDeg, double cRad)
        {
            double p1 = from.Lat * Deg, l1 = from.Lon * Deg, th = azDeg * Deg;
            double p2 = Math.Asin(Math.Sin(p1) * Math.Cos(cRad) + Math.Cos(p1) * Math.Sin(cRad) * Math.Cos(th));
            double l2 = l1 + Math.Atan2(Math.Sin(th) * Math.Sin(cRad) * Math.Cos(p1), Math.Cos(cRad) - Math.Sin(p1) * Math.Sin(p2));
            double lon = l2 / Deg;
            lon = ((lon + 540) % 360) - 180;
            return new LatLon(p2 / Deg, lon);
        }
    }

    /// <summary>
    /// Proiezione azimutale equidistante centrata sul QTH: le rette dal centro sono cerchi massimi e la distanza dal centro
    /// è proporzionale ai km. Coordinate "unitarie": il bordo della mappa è il cerchio di raggio 1.
    /// </summary>
    public sealed class AzProjection
    {
        public readonly LatLon Center;
        public readonly double MaxAngle;   // radianti che corrispondono al bordo (π = mondo intero)
        readonly double sp0, cp0, l0;

        public AzProjection(LatLon center, double radiusKm)
        {
            Center = center;
            MaxAngle = Math.Min(Math.PI, radiusKm / Geo.R);
            sp0 = Math.Sin(center.Lat * Geo.Deg); cp0 = Math.Cos(center.Lat * Geo.Deg); l0 = center.Lon * Geo.Deg;
        }

        /// <summary>Proietta; restituisce la distanza angolare c (radianti). x verso est, y verso il basso (schermo).</summary>
        public double Project(double lat, double lon, out double x, out double y)
        {
            double p = lat * Geo.Deg, dl = lon * Geo.Deg - l0;
            double sp = Math.Sin(p), cpp = Math.Cos(p), cdl = Math.Cos(dl);
            double cc = sp0 * sp + cp0 * cpp * cdl;
            if (cc > 1) cc = 1; else if (cc < -1) cc = -1;
            double c = Math.Acos(cc);
            double az = Math.Atan2(Math.Sin(dl) * cpp, cp0 * sp - sp0 * cpp * cdl);
            double r = c / MaxAngle;
            x = r * Math.Sin(az); y = -r * Math.Cos(az);
            return c;
        }

        /// <summary>Dal punto unitario (x, y) alla posizione geografica; false se fuori dal cerchio.</summary>
        public bool Inverse(double x, double y, out LatLon p, out double azDeg, out double km)
        {
            double r = Math.Sqrt(x * x + y * y);
            azDeg = Geo.Norm360(Math.Atan2(x, -y) / Geo.Deg);
            double c = r * MaxAngle;
            km = c * Geo.R;
            p = Geo.Destination(Center, azDeg, c);
            return r <= 1.0;
        }
    }
}
