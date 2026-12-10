// YA-ROT - effemeridi di Luna e Sole riprese da YAEC (Yet Another EME Calc) di IC8TEM:
// Luna con la teoria di Meeus cap. 47 (precisione circa 0,01°), correzione topocentrica e rifrazione; Sole Meeus cap. 25.
// Tolte le grandezze EME (Tsky, Dgrd) che in YA-ROT non servono.
namespace YaRot
{
    public struct MoonPos
    {
        public double Az, El, Ra, Dec, Dist, Ha;
        public double ElGeo;    // elevazione geometrica (senza rifrazione)
        public double DistTopo; // distanza stazione-Luna (km)
        public double Lambda;   // longitudine eclittica topocentrica (gradi), come in WSJT-X
        public double DecGeo;   // declinazione geocentrica (gradi): curva mensile senza l'oscillazione diurna della parallasse
        public double RaGeo;    // ascensione retta geocentrica (gradi)
        public double Gast;     // tempo siderale apparente di Greenwich (gradi)
    }

    public static class Moon
    {
        // D, M, M', F, coefficiente longitudine (1e-6 gradi), coefficiente distanza (1e-3 km)
        static readonly int[,] TL = {
            {0,0,1,0,6288774,-20905355},{2,0,-1,0,1274027,-3699111},{2,0,0,0,658314,-2955968},
            {0,0,2,0,213618,-569925},{0,1,0,0,-185116,48888},{0,0,0,2,-114332,-3149},
            {2,0,-2,0,58793,246158},{2,-1,-1,0,57066,-152138},{2,0,1,0,53322,-170733},
            {2,-1,0,0,45758,-204586},{0,1,-1,0,-40923,-129620},{1,0,0,0,-34720,108743},
            {0,1,1,0,-30383,104755},{2,0,0,-2,15327,10321},{0,0,1,2,-12528,0},
            {0,0,1,-2,10980,79661},{4,0,-1,0,10675,-34782},{0,0,3,0,10034,-23210},
            {4,0,-2,0,8548,-21636},{2,1,-1,0,-7888,24208},{2,1,0,0,-6766,30824},
            {1,0,-1,0,-5163,-8379},{1,1,0,0,4987,-16675},{2,-1,1,0,4036,-12831},
            {2,0,2,0,3994,-10445},{4,0,0,0,3861,-11650},{2,0,-3,0,3665,14403},
            {0,1,-2,0,-2689,-7003},{2,0,-1,2,-2602,0},{2,-1,-2,0,2390,10056},
            {1,0,1,0,-2348,6322},{2,-2,0,0,2236,-9884},{0,1,2,0,-2120,5751},
            {0,2,0,0,-2069,0},{2,-2,-1,0,2048,-4950},{2,0,1,-2,-1773,4130},
            {2,0,0,2,-1595,0},{4,-1,-1,0,1215,-3958},{0,0,2,2,-1110,0},
            {3,0,-1,0,-892,3258},{2,1,1,0,-810,2616},{4,-1,-2,0,759,-1897},
            {0,2,-1,0,-713,-2117},{2,2,-1,0,-700,2354},{2,1,-2,0,691,0},
            {2,-1,0,-2,596,0},{4,0,1,0,549,-1423},{0,0,4,0,537,-1117},
            {4,-1,0,0,520,-1571},{1,0,-2,0,-487,-1739},{2,1,0,-2,-399,0},
            {0,0,2,-2,-381,-4421},{1,1,1,0,351,0},{3,0,-2,0,-340,0},
            {4,0,-3,0,330,0},{2,-1,2,0,327,0},{0,2,1,0,-323,1165},
            {1,1,-1,0,299,0},{2,0,3,0,294,0},{2,0,-1,-2,0,8752}
        };

        // D, M, M', F, coefficiente latitudine (1e-6 gradi)
        static readonly int[,] TB = {
            {0,0,0,1,5128122},{0,0,1,1,280602},{0,0,1,-1,277693},{2,0,0,-1,173237},
            {2,0,-1,1,55413},{2,0,-1,-1,46271},{2,0,0,1,32573},{0,0,2,1,17198},
            {2,0,1,-1,9266},{0,0,2,-1,8822},{2,-1,0,-1,8216},{2,0,-2,-1,4324},
            {2,0,1,1,4200},{2,1,0,-1,-3359},{2,-1,-1,1,2463},{2,-1,0,1,2211},
            {2,-1,-1,-1,2065},{0,1,-1,-1,-1870},{4,0,-1,-1,1828},{0,1,0,1,-1794},
            {0,0,0,3,-1749},{0,1,-1,1,-1565},{1,0,0,1,-1491},{0,1,1,1,-1475},
            {0,1,1,-1,-1410},{0,1,0,-1,-1344},{1,0,0,-1,-1335},{0,0,3,1,1107},
            {4,0,0,-1,1021},{4,0,-1,1,833},{0,0,1,-3,777},{4,0,-2,1,671},
            {2,0,0,-3,607},{2,0,2,-1,596},{2,-1,1,-1,491},{2,0,-2,1,-451},
            {0,0,3,-1,439},{2,0,2,1,422},{2,0,-3,-1,421},{2,1,-1,1,-366},
            {2,1,0,1,-351},{4,0,0,1,331},{2,-1,1,1,315},{2,-2,0,-1,302},
            {0,0,1,3,-283},{2,1,1,-1,-229},{1,1,0,-1,223},{1,1,0,1,223},
            {0,1,-2,-1,-220},{2,1,-1,-1,-220},{1,0,1,1,-185},{2,-1,-2,-1,181},
            {0,1,2,1,-177},{4,0,-2,-1,176},{4,-1,-1,-1,166},{1,0,1,-1,-164},
            {4,0,1,-1,132},{1,0,-1,-1,-119},{4,-1,0,-1,115},{2,-2,0,1,107}
        };

        const double DEG = Math.PI / 180.0;
        static readonly long J2000Ticks = new DateTime(2000, 1, 1, 12, 0, 0, DateTimeKind.Utc).Ticks;

        static double N360(double x)
        {
            x = x % 360.0;
            if (x < 0) x += 360.0;
            return x;
        }

        // Differenza TT - UT in secondi (valore approssimato, adeguato per gli anni 2015-2035)
        public static double DeltaT(int year)
        {
            if (year < 2015) return 67.6;
            if (year <= 2035) return 69.2;
            double t = year - 2000;
            return 62.92 + 0.32217 * t + 0.005589 * t * t;
        }

        public static double JulianDay(DateTime utc)
        {
            return 2451545.0 + (double)(utc.Ticks - J2000Ticks) / TimeSpan.TicksPerDay;
        }

        // Calcola azimut/elevazione topocentrici. Az da Nord verso Est.
        public static MoonPos Compute(DateTime utc, double latDeg, double lonDeg, double heightM, bool refraction)
        {
            double jdUT = JulianDay(utc);
            double jde = jdUT + DeltaT(utc.Year) / 86400.0;
            double T = (jde - 2451545.0) / 36525.0;
            double T2 = T * T, T3 = T2 * T, T4 = T3 * T;

            double Lp = N360(218.3164477 + 481267.88123421 * T - 0.0015786 * T2 + T3 / 538841.0 - T4 / 65194000.0);
            double D = N360(297.8501921 + 445267.1114034 * T - 0.0018819 * T2 + T3 / 545868.0 - T4 / 113065000.0);
            double M = N360(357.5291092 + 35999.0502909 * T - 0.0001536 * T2 + T3 / 24490000.0);
            double Mp = N360(134.9633964 + 477198.8675055 * T + 0.0087414 * T2 + T3 / 69699.0 - T4 / 14712000.0);
            double F = N360(93.2720950 + 483202.0175233 * T - 0.0036539 * T2 - T3 / 3526000.0 + T4 / 863310000.0);
            double A1 = N360(119.75 + 131.849 * T);
            double A2 = N360(53.09 + 479264.290 * T);
            double A3 = N360(313.45 + 481266.484 * T);
            double E = 1.0 - 0.002516 * T - 0.0000074 * T2;

            double sl = 0, sr = 0, sb = 0;
            for (int i = 0; i < TL.GetLength(0); i++)
            {
                double arg = (TL[i, 0] * D + TL[i, 1] * M + TL[i, 2] * Mp + TL[i, 3] * F) * DEG;
                int am = Math.Abs(TL[i, 1]);
                double e = am == 1 ? E : (am == 2 ? E * E : 1.0);
                sl += TL[i, 4] * e * Math.Sin(arg);
                sr += TL[i, 5] * e * Math.Cos(arg);
            }
            for (int i = 0; i < TB.GetLength(0); i++)
            {
                double arg = (TB[i, 0] * D + TB[i, 1] * M + TB[i, 2] * Mp + TB[i, 3] * F) * DEG;
                int am = Math.Abs(TB[i, 1]);
                double e = am == 1 ? E : (am == 2 ? E * E : 1.0);
                sb += TB[i, 4] * e * Math.Sin(arg);
            }
            sl += 3958 * Math.Sin(A1 * DEG) + 1962 * Math.Sin((Lp - F) * DEG) + 318 * Math.Sin(A2 * DEG);
            sb += -2235 * Math.Sin(Lp * DEG) + 382 * Math.Sin(A3 * DEG)
                  + 175 * Math.Sin((A1 - F) * DEG) + 175 * Math.Sin((A1 + F) * DEG)
                  + 127 * Math.Sin((Lp - Mp) * DEG) - 115 * Math.Sin((Lp + Mp) * DEG);

            double lambda = Lp + sl / 1e6;
            double beta = sb / 1e6;
            double dist = 385000.56 + sr / 1000.0;

            // Nutazione (precisione ~0.5") e obliquità
            double Om = (125.04452 - 1934.136261 * T) * DEG;
            double Ls = (280.4665 + 36000.7698 * T) * DEG;
            double Lm = (218.3165 + 481267.8813 * T) * DEG;
            double dpsi = (-17.20 * Math.Sin(Om) - 1.32 * Math.Sin(2 * Ls) - 0.23 * Math.Sin(2 * Lm) + 0.21 * Math.Sin(2 * Om)) / 3600.0;
            double deps = (9.20 * Math.Cos(Om) + 0.57 * Math.Cos(2 * Ls) + 0.10 * Math.Cos(2 * Lm) - 0.09 * Math.Cos(2 * Om)) / 3600.0;
            double eps = (23.4392911111 - (46.8150 * T + 0.00059 * T2 - 0.001813 * T3) / 3600.0 + deps) * DEG;

            double la = (lambda + dpsi) * DEG;
            double b = beta * DEG;
            double ra = Math.Atan2(Math.Sin(la) * Math.Cos(eps) - Math.Tan(b) * Math.Sin(eps), Math.Cos(la));
            double dec = Math.Asin(Math.Sin(b) * Math.Cos(eps) + Math.Cos(b) * Math.Sin(eps) * Math.Sin(la));

            // Tempo siderale apparente di Greenwich
            double Tu = (jdUT - 2451545.0) / 36525.0;
            double gmst = N360(280.46061837 + 360.98564736629 * (jdUT - 2451545.0) + 0.000387933 * Tu * Tu - Tu * Tu * Tu / 38710000.0);
            double gast = gmst + dpsi * Math.Cos(eps);

            // Correzione topocentrica (Meeus cap. 40)
            double phi = latDeg * DEG;
            double u = Math.Atan(0.99664719 * Math.Tan(phi));
            double rhoSin = 0.99664719 * Math.Sin(u) + heightM / 6378140.0 * Math.Sin(phi);
            double rhoCos = Math.Cos(u) + heightM / 6378140.0 * Math.Cos(phi);
            double sinPi = 6378.14 / dist;
            double H = (gast + lonDeg) * DEG - ra;
            double dra = Math.Atan2(-rhoCos * sinPi * Math.Sin(H), Math.Cos(dec) - rhoCos * sinPi * Math.Cos(H));
            double decT = Math.Atan2((Math.Sin(dec) - rhoSin * sinPi) * Math.Cos(dra), Math.Cos(dec) - rhoCos * sinPi * Math.Cos(H));
            double Ht = H - dra;

            double az = Math.Atan2(Math.Sin(Ht), Math.Cos(Ht) * Math.Sin(phi) - Math.Tan(decT) * Math.Cos(phi)) / DEG + 180.0;
            double el = Math.Asin(Math.Sin(phi) * Math.Sin(decT) + Math.Cos(phi) * Math.Cos(decT) * Math.Cos(Ht)) / DEG;
            double elGeo = el;

            // Distanza topocentrica
            double rc = rhoCos * 6378.14, rs = rhoSin * 6378.14;
            double distTopo = Math.Sqrt(dist * dist + rc * rc + rs * rs
                - 2.0 * dist * (rc * Math.Cos(dec) * Math.Cos(H) + rs * Math.Sin(dec)));

            // Longitudine eclittica (obliquità 23.443° come in WSJT-X)
            double raT = ra + dra;
            double eW = 23.443 * DEG;
            double lamT = N360(Math.Atan2(Math.Sin(raT) * Math.Cos(eW) + Math.Tan(decT) * Math.Sin(eW), Math.Cos(raT)) / DEG);

            if (refraction && el > -1.5)
            {
                // Saemundsson: da elevazione vera ad apparente (primi d'arco), atmosfera standard
                double r = 1.02 / Math.Tan((el + 10.3 / (el + 5.11)) * DEG);
                if (r > 0) el += r / 60.0;
            }

            MoonPos p;
            p.Az = N360(az);
            p.El = el;
            p.Ra = N360((ra + dra) / DEG);
            p.Dec = decT / DEG;
            p.DecGeo = dec / DEG;
            p.RaGeo = N360(ra / DEG);
            p.Gast = gast;
            double ha = N360(Ht / DEG);
            p.Ha = ha > 180 ? ha - 360 : ha;
            p.Dist = dist;
            p.ElGeo = elGeo;
            p.DistTopo = distTopo;
            p.Lambda = lamT;
            return p;
        }

        // Posizione del Sole (Meeus cap. 25, precisione ~0,01°): az/el topocentrici, RA/Dec apparenti
        public static void SunPos(DateTime utc, double latDeg, double lonDeg, out double az, out double el, out double raDeg, out double decDeg)
        {
            double jdUT = JulianDay(utc);
            double jde = jdUT + DeltaT(utc.Year) / 86400.0;
            double T = (jde - 2451545.0) / 36525.0;
            double L0 = 280.46646 + 36000.76983 * T + 0.0003032 * T * T;
            double M = (357.52911 + 35999.05029 * T - 0.0001537 * T * T) * DEG;
            double C = (1.914602 - 0.004817 * T - 0.000014 * T * T) * Math.Sin(M)
                     + (0.019993 - 0.000101 * T) * Math.Sin(2 * M) + 0.000289 * Math.Sin(3 * M);
            double Om = (125.04 - 1934.136 * T) * DEG;
            double lam = (L0 + C - 0.00569 - 0.00478 * Math.Sin(Om)) * DEG;
            double eps = (23.4392911111 - 46.8150 * T / 3600.0 + 0.00256 * Math.Cos(Om)) * DEG;
            double ra = Math.Atan2(Math.Cos(eps) * Math.Sin(lam), Math.Cos(lam));
            double dec = Math.Asin(Math.Sin(eps) * Math.Sin(lam));
            double Tu = (jdUT - 2451545.0) / 36525.0;
            double gmst = N360(280.46061837 + 360.98564736629 * (jdUT - 2451545.0) + 0.000387933 * Tu * Tu - Tu * Tu * Tu / 38710000.0);
            double phi = latDeg * DEG;
            double H = (gmst + lonDeg) * DEG - ra;
            az = N360(Math.Atan2(Math.Sin(H), Math.Cos(H) * Math.Sin(phi) - Math.Tan(dec) * Math.Cos(phi)) / DEG + 180.0);
            el = Math.Asin(Math.Sin(phi) * Math.Sin(dec) + Math.Cos(phi) * Math.Cos(dec) * Math.Cos(H)) / DEG;
            raDeg = N360(ra / DEG);
            decDeg = dec / DEG;
        }

        // Tempo siderale locale (gradi)
        public static double Lst(DateTime utc, double lonDeg)
        {
            double jdUT = JulianDay(utc);
            double Tu = (jdUT - 2451545.0) / 36525.0;
            return N360(280.46061837 + 360.98564736629 * (jdUT - 2451545.0) + 0.000387933 * Tu * Tu - Tu * Tu * Tu / 38710000.0 + lonDeg);
        }

        // Coordinate galattiche -> equatoriali J2000 (gradi)
        public static void GalToEq(double lDeg, double bDeg, out double raDeg, out double decDeg)
        {
            double aG = 192.85948 * DEG, dG = 27.12825 * DEG, lN = 122.93192 * DEG;
            double l = lDeg * DEG, b = bDeg * DEG;
            double sd = Math.Sin(dG) * Math.Sin(b) + Math.Cos(dG) * Math.Cos(b) * Math.Cos(lN - l);
            double ra = aG + Math.Atan2(Math.Cos(b) * Math.Sin(lN - l), Math.Cos(dG) * Math.Sin(b) - Math.Sin(dG) * Math.Cos(b) * Math.Cos(lN - l));
            raDeg = N360(ra / DEG);
            decDeg = Math.Asin(sd) / DEG;
        }

        // Eclittica (latitudine 0) -> equatoriali, obliquità 23,44°
        public static void EclToEq(double lamDeg, out double raDeg, out double decDeg)
        {
            double e = 23.44 * DEG, l = lamDeg * DEG;
            raDeg = N360(Math.Atan2(Math.Sin(l) * Math.Cos(e), Math.Cos(l)) / DEG);
            decDeg = Math.Asin(Math.Sin(e) * Math.Sin(l)) / DEG;
        }

        // Distanza angolare tra due punti del cielo (gradi)
        public static double Separation(double ra1, double dec1, double ra2, double dec2)
        {
            double c = Math.Sin(dec1 * DEG) * Math.Sin(dec2 * DEG)
                     + Math.Cos(dec1 * DEG) * Math.Cos(dec2 * DEG) * Math.Cos((ra1 - ra2) * DEG);
            if (c > 1) c = 1;
            if (c < -1) c = -1;
            return Math.Acos(c) / DEG;
        }

        // Perdita di tratta EME tra antenne isotropiche (equazione radar), dB.
        // Riflettività lunare 0,065, raggio lunare 1737,4 km, distanze topocentriche TX e RX in km.
        public static double PathLoss(double freqMHz, double dTxKm, double dRxKm)
        {
            double lambda = 299.792458 / freqMHz;
            double rm = 1737.4e3;
            double sigma = 0.065 * Math.PI * rm * rm;
            double d1 = dTxKm * 1e3, d2 = dRxKm * 1e3;
            return 10.0 * Math.Log10(Math.Pow(4.0 * Math.PI, 3) * d1 * d1 * d2 * d2 / (sigma * lambda * lambda));
        }

        // Angolo di polarizzazione locale (gradi): angolo parallattico della Luna (Meeus, cap. 14, eq. 14.1),
        // con il segno opposto (positivo a est del meridiano). Da azimut/elevazione si ricavano angolo orario H e declinazione d.
        public static double PolAngle(double latDeg, double azDeg, double elDeg)
        {
            double f = latDeg * DEG, A = azDeg * DEG, h = elDeg * DEG;
            double sd = Math.Sin(f) * Math.Sin(h) + Math.Cos(f) * Math.Cos(h) * Math.Cos(A);
            double d = Math.Asin(Math.Max(-1.0, Math.Min(1.0, sd)));
            double H = Math.Atan2(-Math.Sin(A) * Math.Cos(h), Math.Cos(f) * Math.Sin(h) - Math.Sin(f) * Math.Cos(h) * Math.Cos(A));
            double q = Math.Atan2(Math.Sin(H), Math.Tan(f) * Math.Cos(d) - Math.Sin(d) * Math.Cos(H));
            return -q / DEG;
        }

        // Offset di polarizzazione spaziale DX rispetto a me, tra -90 e +90 gradi
        public static double PolOffset(double polMe, double polDx)
        {
            double p = (polDx - polMe + 720.0) % 180.0;
            if (p > 90.0) p -= 180.0;
            return p;
        }

        // Perdita per polarizzazione lineare dovuta al solo offset spaziale (senza Faraday), dB
        public static double PolLoss(double offDeg)
        {
            double x = Math.Abs(Math.Cos(offDeg * DEG));
            if (x < 0.0316228) x = 0.0316228; // limite 30 dB
            return -20.0 * Math.Log10(x);
        }

        // Massima non reciprocità (MNR) tra i due sensi di trasmissione, dB: -20·log|cos 2·Dpol|, limitata a 25 dB
        public static double Mnr(double offDeg)
        {
            double x = Math.Abs(Math.Cos(2.0 * offDeg * DEG));
            if (x < 0.056234) x = 0.056234;
            return -20.0 * Math.Log10(x);
        }
    }

}
