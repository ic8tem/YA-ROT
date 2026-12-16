using System.Linq;
// YA-ROT - meteor scatter: puntamento sul «punto caldo» (hot spot) invece che sulla direzione diretta (0.7.6)
//
// Le riflessioni delle meteore sporadiche non arrivano dal centro del percorso ma da due zone a lato del punto di mezzo,
// circa 50-150 km a destra e a sinistra. Si gira quindi l'antenna di qualche grado rispetto al percorso diretto.
//  · HOT geometrico: lo scostamento si calcola dalla geometria: atan(distanza laterale / metà percorso), con la
//    distanza laterale scelta (di serie 100 km); l'elevazione dal punto di riflessione a 100 km di quota.
//  · HOT AMS: la tabella dell'AMS Bulletin n. 203 (American Meteor Society, Radiometeor Project): 500 km → 21°,
//    1000 km → 13°, 2000 km → 10°…, con le elevazioni consigliate.
// Il lato: automatico secondo ora e direzione del percorso (OH5IY/SM5BSZ: percorsi N-S lato Ovest dalle 18 alle 06 ora
// locale, lato Est dalle 06 alle 18; percorsi E-O lato Nord dalle 00 alle 12, lato Sud dalle 12 alle 24; nell'emisfero
// australe Nord e Sud si scambiano), oppure fisso a destra o a sinistra. Le due stazioni devono usare lo stesso lato.
// Vale tra 300 e 2400 km: più vicino non c'è geometria utile, più lontano il punto caldo è uno solo, a metà percorso.
namespace YaRot
{
    public sealed class MsSettings
    {
        public string Mode = "";        // "" spento · "geometrico" · "AMS"
        public string Side = "auto";    // "auto" · "destra" · "sinistra"
        public double SideKm = 150;     // HOT geometrico: distanza del punto caldo dalla congiungente (W8WN: 150 km)
        public double HeightKm = 90;    // quota delle scie (SCP): 90 km tipici (moda SKiYMET 89,5 km)
        public bool HeightFromCollm = true;   // quota letta ogni ora dal radar di Collm (come in YA-MS)
        public double MinKm = 300, MaxKm = 2400;
        // 1.0.1 (IC8TEM 14/12/2026): con MSHV e NBMODES nei modi MS si segue l'HOT di quei programmi: tabella AMS come loro
        // (13° fino a 1000 km, 11° a 1250, 10° da 1500), lato A = azimut − δ o B = azimut + δ; "" = calcolo di YA-ROT
        public string ProgramHot = "A";
        // 1.0.4 (IC8TEM 16/12/2026, voce 403 di NBMODES): con NBMODES vale la tabella AMS intera (21° a 500 km … 8° a 2500),
        // e se NBMODES scrive nel file di stato l'azimut HOT (campi 7-9) si usa quello, anche con «Calcolo di YA-ROT»
    }

    /// <summary>1.0.4: HOT scelto per una stazione arrivata da MSHV o NBMODES, e l'altro HOT (per il settore vietato).</summary>
    public sealed class HotChoice
    {
        public string Side = "A", AltSide = "B";
        public double Az, Delta, AltAz, AltDelta;
        public bool FromFile;   // azimut HOT letto dal file di stato di NBMODES
    }

    public static class MsHot
    {
        /// <summary>Modi meteor scatter in cui MSHV e NBMODES mostrano HOT A e B.</summary>
        public static bool IsMsMode(string mode) =>
            mode != null && new[] { "MSK144", "FSK441", "JTMS", "JT6M", "ISCAT", "FSK315", "MSKMS" }.Any(m => mode.Trim().StartsWith(m, StringComparison.OrdinalIgnoreCase));

        /// <summary>Programmi che mostrano HOT A/B (azimut diretto ± δ) nelle righe dei modi MS.</summary>
        public static bool IsHotProgram(string source) =>
            source != null && (source.StartsWith("MSHV", StringComparison.OrdinalIgnoreCase) || source.StartsWith("NBMODES", StringComparison.OrdinalIgnoreCase));

        /// <summary>
        /// 1.0.1: HOT A o B come in MSHV e NBMODES (metodo AMS, J. Richardson, «Some Notes and Equations for Forward Scatter»):
        /// δ = 13° fino a 1000 km, da 13° a 11° tra 1000 e 1250 km, da 11° a 10° tra 1250 e 1500 km, 10° oltre.
        /// A = azimut − δ (a sinistra), B = azimut + δ (a destra). Gli angoli sono interi, come in quei programmi.
        /// </summary>
        public static (double Az, double Delta) ProgramHot(double az, double km, string side, string source = "")
        {
            // 1.0.4: NBMODES usa la tabella AMS intera (come la sua etichetta Az); MSHV resta a 13°/11°/10°
            double delta = IsNbmodes(source) ? AmsDelta(km)
                : km <= 1000 ? 13 : km <= 1250 ? 13 + (11 - 13.0) * (km - 1000) / 250 : km <= 1500 ? 11 + (10 - 11.0) * (km - 1250) / 250 : 10;
            double a = side == "B" ? az + delta : az - delta;
            return IsNbmodes(source) ? (Round360(a), delta) : ((Math.Round(a) % 360 + 360) % 360, delta);
        }

        public static bool IsNbmodes(string source) => source != null && source.StartsWith("NBMODES", StringComparison.OrdinalIgnoreCase);

        // 1.0.4: tabella dell'AMS Bulletin n. 203 come in NBMODES (widgets/NbmHotSpot.hpp, amsOffsetDeg) e in lib/azdist.f90
        // di WSJT-X: scostamento da 500 a 2600 km ogni 100 km, interpolato; 21° sotto 500 km, 8° oltre 2600 km
        static readonly double[] AmsTable = { 21, 18, 16, 15, 14, 13, 12, 11, 10.7, 10.3, 10, 10, 10, 10, 10, 10, 9, 9, 9, 8, 8, 8 };

        public static double AmsDelta(double km)
        {
            if (!(km > 500)) return AmsTable[0];
            double x = (km - 500) / 100;
            int i = (int)x;
            if (i >= AmsTable.Length - 1) return AmsTable[^1];
            return AmsTable[i] + (x - i) * (AmsTable[i + 1] - AmsTable[i]);
        }

        /// <summary>Azimut intero 0…359 arrotondato come in NBMODES (lround: 0,5 in su; 359,6 → 0).</summary>
        public static double Round360(double a) => Math.Round(Geo.Norm360(a), MidpointRounding.AwayFromZero) % 360;

        static double AngleDiff(double a, double b) => Math.Abs(Geo.Norm360(a - b + 180) - 180);

        /// <summary>
        /// 1.0.4: l'HOT da seguire per una stazione scelta in un programma FT8, o null se si punta sulla direzione diretta.
        /// Se NBMODES ha scritto l'azimut HOT nel file di stato (campi 7-9: azimut;A|B;lato) si usa quello: l'altro HOT è lo
        /// speculare rispetto alla direzione diretta. Altrimenti, con «HOT A» o «HOT B» scelto e MSHV/NBMODES in un modo MS,
        /// si calcola come in quel programma.
        /// </summary>
        public static HotChoice Choose(double az, double km, string programHot, string source, string mode, double? hotAz, string hotSide)
        {
            if (hotAz.HasValue && hotSide is "A" or "B")
            {
                double h = Round360(hotAz.Value), alt = Round360(2 * az - hotAz.Value);
                return new HotChoice { FromFile = true, Side = hotSide, AltSide = hotSide == "A" ? "B" : "A",
                                       Az = h, Delta = AngleDiff(hotAz.Value, az), AltAz = alt, AltDelta = AngleDiff(hotAz.Value, az) };
            }
            if (!(programHot is "A" or "B") || !IsHotProgram(source) || !IsMsMode(mode)) return null;
            string other = programHot == "A" ? "B" : "A";
            var a = ProgramHot(az, km, programHot, source); var b = ProgramHot(az, km, other, source);
            return new HotChoice { Side = programHot, AltSide = other, Az = a.Az, Delta = a.Delta, AltAz = b.Az, AltDelta = b.Delta };
        }

        // AMS Bulletin No. 203: distanza (km), elevazione (°), scostamento d'azimut (°)
        static readonly (double Km, double El, double Off)[] Ams =
        {
            (500, 18, 21), (600, 15, 18), (700, 13, 16), (800, 11, 15), (900, 9, 14), (1000, 8, 13),
            (1200, 6, 11), (1500, 4, 10), (1800, 2, 10), (2000, 1, 10), (2500, 0, 8)
        };

        static (double El, double Off) AmsAt(double km)
        {
            if (km <= Ams[0].Km) return (Ams[0].El, Ams[0].Off);
            for (int i = 1; i < Ams.Length; i++)
                if (km <= Ams[i].Km)
                {
                    var a = Ams[i - 1]; var b = Ams[i]; double f = (km - a.Km) / (b.Km - a.Km);
                    return (a.El + (b.El - a.El) * f, a.Off + (b.Off - a.Off) * f);
                }
            return (Ams[^1].El, Ams[^1].Off);
        }

        /// <summary>Quota del punto di riflessione: dal radar di Collm se scelto e aggiornato da meno di 3 ore, altrimenti quella scritta.</summary>
        public static double Height(MsSettings s) =>
            s.HeightFromCollm && CollmHeight.ModeKm.HasValue && (DateTime.UtcNow - CollmHeight.Updated).TotalHours < 3 ? CollmHeight.ModeKm.Value : Math.Clamp(s.HeightKm, 70, 120);

        /// <summary>1.0.1: elevazione verso il punto caldo con scostamento δ (HOT A/B di MSHV e NBMODES), alla quota delle scie.</summary>
        public static double ProgramHotElevation(double km, double delta, MsSettings s) =>
            Geometric(km, km / 2 * Math.Tan(delta * Math.PI / 180), Height(s)).El;

        static (double El, double Off) Geometric(double km, double sideKm, double H)
        {
            const double R = 6371;   // raggio terrestre (km)
            double half = km / 2;
            double off = Math.Atan(sideKm / half) * 180 / Math.PI;
            // elevazione verso il punto di riflessione (a metà percorso, spostato di lato) a 100 km di quota
            double d = Math.Sqrt(half * half + sideKm * sideKm), th = d / R;
            double el = Math.Atan2(Math.Cos(th) - R / (R + H), Math.Sin(th)) * 180 / Math.PI;
            return (Math.Max(0, el), off);
        }

        /// <summary>
        /// Azimut del punto caldo per un corrispondente a <paramref name="az"/>° e <paramref name="km"/> km.
        /// Restituisce null se il meteor scatter è spento o la distanza è fuori dall'intervallo utile.
        /// </summary>
        public static (double Az, double El, string Note)? Adjust(MsSettings s, double az, double km, double myLat, double myLon, DateTime utc)
        {
            if (s == null || string.IsNullOrEmpty(s.Mode) || km < s.MinKm || km > s.MaxKm) return null;
            var (el, off) = s.Mode == "AMS" ? AmsAt(km) : Geometric(km, Math.Max(10, s.SideKm), Height(s));
            double right = Geo.Norm360(az + off), left = Geo.Norm360(az - off);
            string side = s.Side;
            if (side != "destra" && side != "sinistra") side = AutoSide(az, myLat, myLon, utc, right, left);
            double h = side == "destra" ? right : left;
            return (h, el, $"MS {(s.Mode == "AMS" ? "AMS" : "geometrico " + Height(s).ToString("0") + " km")} {L.T(side)} {off:0}° el {el:0}°");
        }

        /// <summary>Lato più attivo per le sporadiche secondo l'ora solare locale e la direzione del percorso.</summary>
        static string AutoSide(double az, double lat, double lon, DateTime utc, double right, double left)
        {
            double local = (utc.TimeOfDay.TotalHours + lon / 15 + 48) % 24;
            double a = Geo.Norm360(az);
            bool northSouth = a < 45 || a >= 315 || (a >= 135 && a < 225);
            double want;   // direzione cardinale del lato voluto
            if (northSouth) want = local >= 6 && local < 18 ? 90 : 270;   // Est di giorno, Ovest di notte
            else
            {
                bool north = local < 12;
                if (lat < 0) north = !north;                            // emisfero australe
                want = north ? 0 : 180;
            }
            static double D(double x, double y) => Math.Abs(((x - y) % 360 + 540) % 360 - 180);
            return D(right, want) <= D(left, want) ? "destra" : "sinistra";
        }
    }
}
