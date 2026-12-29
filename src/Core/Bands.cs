// YA-ROT - bande radioamatoriali (1.1.3, IC8TEM 29/12/2026): «chiedi all'utente in quali bande deve girare uno o più
// rotori, perché in bande basse è inutile far girare le antenne quando siamo in bande dove ci sono verticali che non girano».
// Ogni rotore ha la sua lista di bande (vuota = tutte): sulle altre bande i comandi dei programmi e degli inseguimenti
// non lo muovono; i comandi dati a mano sì.
namespace YaRot
{
    public static class Bands
    {
        /// <summary>Chiave, nome mostrato, limiti in MHz (larghi quanto basta per tutte le regioni IARU).</summary>
        public static readonly (string Key, double Lo, double Hi)[] All =
        {
            ("160 m", 1.8, 2.0), ("80 m", 3.5, 4.0), ("60 m", 5.25, 5.45), ("40 m", 7.0, 7.3), ("30 m", 10.1, 10.15),
            ("20 m", 14.0, 14.35), ("17 m", 18.068, 18.168), ("15 m", 21.0, 21.45), ("12 m", 24.89, 24.99), ("10 m", 28.0, 29.7),
            ("6 m", 50.0, 54.0), ("4 m", 69.9, 71.0), ("2 m", 144.0, 148.0), ("70 cm", 420.0, 450.0),
            ("23 cm", 1240.0, 1300.0), ("13 cm", 2300.0, 2450.0), ("3 cm", 10000.0, 10500.0)
        };

        public static readonly string[] HfLow = { "160 m", "80 m", "60 m", "40 m", "30 m" };
        public static readonly string[] HfHigh = { "20 m", "17 m", "15 m", "12 m", "10 m" };
        public static readonly string[] VhfUp = { "6 m", "4 m", "2 m", "70 cm", "23 cm", "13 cm", "3 cm" };

        /// <summary>Banda di una frequenza (null = fuori dalle bande radioamatoriali o sconosciuta).</summary>
        public static string Of(double mhz)
        {
            if (mhz <= 0) return null;
            foreach (var b in All) if (mhz >= b.Lo - 0.001 && mhz <= b.Hi + 0.001) return b.Key;
            return null;
        }

        /// <summary>Il rotore gira su questa banda? Lista vuota o banda sconosciuta = sì.</summary>
        public static bool Allows(RotorSettings r, string band) =>
            band == null || r?.Bands == null || r.Bands.Count == 0 || r.Bands.Contains(band);

        /// <summary>Riassunto per le impostazioni: «tutte» oppure «20 m, 17 m…».</summary>
        public static string Summary(RotorSettings r) =>
            r?.Bands == null || r.Bands.Count == 0 ? L.T("tutte le bande") : string.Join(", ", All.Select(b => b.Key).Where(k => r.Bands.Contains(k)));
    }
}
