// YA-ROT - oggetti del cielo da puntare: Sole, Luna e radiosorgenti (tabella di YAEC, flussi indicativi a ~160 MHz).
namespace YaRot
{
    public sealed class RadioSource
    {
        public string Name, Kind;
        public double Ra, Dec;   // J2000, gradi
        public double S160;      // flusso indicativo a ~160 MHz (Jy)
        public double Alpha;     // indice spettrale (S ~ f^-alfa)

        public RadioSource(string name, string kind, double raH, double raM, double raS, double decD, double decM, double s160, double alpha)
        {
            Name = name; Kind = kind;
            Ra = (raH + raM / 60.0 + raS / 3600.0) * 15.0;
            double sg = decD < 0 || (decD == 0 && decM < 0) ? -1 : 1;
            Dec = sg * (Math.Abs(decD) + Math.Abs(decM) / 60.0);
            S160 = s160; Alpha = alpha;
        }

        public double Flux(double fMHz) => S160 * Math.Pow(fMHz / 160.0, -Alpha);
    }

    public struct SkyPos { public double Az, El; public bool Valid; }

    public static class Sky
    {
        /// <summary>Le radiosorgenti di YAEC (stessi dati: posizione J2000, flusso a 160 MHz, indice spettrale).</summary>
        public static readonly RadioSource[] Sources =
        {
            new RadioSource("Cas A", "resto di supernova", 23, 23, 24, 58, 48.9, 9000, 0.77),
            new RadioSource("Cyg A", "radiogalassia", 19, 59, 28, 40, 44.0, 8000, 0.74),
            new RadioSource("Centro galattico (Sgr A)", "regione estesa", 17, 45, 40, -29, 0.5, 4000, 0.6),
            new RadioSource("Cen A", "radiogalassia estesa", 13, 25, 28, -43, 1.2, 2500, 0.7),
            new RadioSource("Tau A (Crab)", "resto di supernova", 5, 34, 32, 22, 0.9, 1500, 0.30),
            new RadioSource("Vir A (M87)", "radiogalassia", 12, 30, 49, 12, 23.5, 1100, 0.80),
            new RadioSource("Fornax A", "radiogalassia estesa", 3, 22, 42, -37, 12.5, 650, 0.8),
            new RadioSource("Pictor A", "radiogalassia", 5, 19, 50, -45, 46.7, 450, 0.8),
            new RadioSource("Her A", "radiogalassia", 16, 51, 8, 4, 59.6, 360, 1.0),
            new RadioSource("Hydra A", "radiogalassia", 9, 18, 6, -12, 5.7, 240, 0.9),
            new RadioSource("Cygnus X", "regione HII estesa", 20, 22, 0, 40, 30, 1500, 0.3),
            new RadioSource("Orion A (M42)", "nebulosa termica", 5, 35, 17, -5, 23.5, 200, -0.1),
            new RadioSource("Puppis A", "resto di supernova", 8, 24, 7, -42, 59, 200, 0.5),
            new RadioSource("3C 123", "radiogalassia", 4, 37, 4, 29, 40.2, 200, 0.7),
            new RadioSource("3C 295", "radiogalassia", 14, 11, 20, 52, 12.2, 90, 0.6),
            new RadioSource("3C 273", "quasar", 12, 29, 7, 2, 3.2, 70, 0.5)
        };

        const double D = Math.PI / 180;

        /// <summary>Precessione approssimata da J2000 alla data (errore sotto 0,01° per qualche decennio).</summary>
        public static void Precess(double ra, double dec, DateTime utc, out double raD, out double decD)
        {
            double t = (Moon.JulianDay(utc) - 2451545.0) / 365.25;          // anni da J2000
            double m = 46.124 / 3600.0, n = 20.043 / 3600.0;                 // gradi/anno
            raD = Geo.Norm360(ra + (m + n * Math.Sin(ra * D) * Math.Tan(dec * D)) * t);
            decD = dec + n * Math.Cos(ra * D) * t;
        }

        /// <summary>Azimut ed elevazione (geometrica) da ascensione retta e declinazione della data.</summary>
        public static SkyPos RaDecToAzEl(double raDeg, double decDeg, DateTime utc, LatLon qth)
        {
            double lst = Moon.Lst(utc, qth.Lon);
            double H = (lst - raDeg) * D, phi = qth.Lat * D, dec = decDeg * D;
            double el = Math.Asin(Math.Sin(phi) * Math.Sin(dec) + Math.Cos(phi) * Math.Cos(dec) * Math.Cos(H)) / D;
            double az = Geo.Norm360(Math.Atan2(Math.Sin(H), Math.Cos(H) * Math.Sin(phi) - Math.Tan(dec) * Math.Cos(phi)) / D + 180.0);
            return new SkyPos { Az = az, El = el, Valid = true };
        }

        public static SkyPos Source(RadioSource s, DateTime utc, LatLon qth)
        {
            Precess(s.Ra, s.Dec, utc, out double ra, out double dec);
            return RaDecToAzEl(ra, dec, utc, qth);
        }

        public static SkyPos MoonAt(DateTime utc, LatLon qth, double heightM, bool refraction = true)
        {
            var m = Moon.Compute(utc, qth.Lat, qth.Lon, heightM, refraction);
            return new SkyPos { Az = m.Az, El = m.El, Valid = true };
        }

        public static SkyPos SunAt(DateTime utc, LatLon qth)
        {
            Moon.SunPos(utc, qth.Lat, qth.Lon, out double az, out double el, out _, out _);
            return new SkyPos { Az = az, El = el, Valid = true };
        }

        /// <summary>Punto subsolare (dove il Sole è allo zenit).</summary>
        public static LatLon SubSolar(DateTime utc)
        {
            Moon.SunPos(utc, 0, 0, out _, out _, out double ra, out double dec);
            double gst = Moon.Lst(utc, 0);
            double lon = Geo.Norm360(ra - gst + 180) - 180;
            return new LatLon(dec, lon);
        }

        /// <summary>Punto sublunare (geocentrico).</summary>
        public static LatLon SubLunar(DateTime utc)
        {
            var m = Moon.Compute(utc, 0, 0, 0, false);
            double lon = Geo.Norm360(m.RaGeo - m.Gast + 180) - 180;
            return new LatLon(m.DecGeo, lon);
        }

        /// <summary>Elevazione del Sole (gradi) in un punto, dato il punto subsolare: serve per la linea grigia.</summary>
        public static double SunElevationAt(LatLon sub, double lat, double lon)
        {
            double p = lat * D, d = sub.Lat * D, h = (lon - sub.Lon) * D;
            return Math.Asin(Math.Sin(p) * Math.Sin(d) + Math.Cos(p) * Math.Cos(d) * Math.Cos(h)) / D;
        }
    }
}
