// YA-ROT - quota delle scie meteoriche dal radar SKiYMET di Collm (Univ. Lipsia / IAP Kühlungsborn), come in YA-MS (0.7.6)
// Grafico standard 720x720 aggiornato ogni ora: pannello delle quote con y 633 = 70 km e y 374 = 110 km, barre gialle
// (istogramma, bin di 1 km). Si prende la moda (la quota più frequente): è l'altezza del punto di riflessione (SCP)
// usata per l'elevazione del punto caldo meteor scatter. Calibrazione di YA-MS sul grafico del 5/11/2026 (moda 89,5 km).
using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace YaRot
{
    public static class CollmHeight
    {
        public const string Url = "https://wetterdaten.meteo.uni-leipzig.de/graphiken/flux.png";
        public static double? ModeKm { get; private set; }
        public static double? MeanKm { get; private set; }
        public static DateTime Updated { get; private set; } = DateTime.MinValue;
        public static string Status { get; private set; } = "";

        public static async Task LoadAsync(HttpClient http, CancellationToken ct)
        {
            try
            {
                var bytes = await http.GetByteArrayAsync(Url, ct);
                using var ms = new MemoryStream(bytes);
                using var bmp = new Bitmap(ms);
                int w = bmp.PixelSize.Width, h = bmp.PixelSize.Height;
                if (w != 720 || h != 720) { Status = L.F("Collm: formato del grafico cambiato ({0}x{1})", w, h); return; }
                var px = new byte[w * h * 4];
                unsafe
                {
                    fixed (byte* p = px) bmp.CopyPixels(new PixelRect(0, 0, w, h), (IntPtr)p, px.Length, w * 4);
                }
                // il formato in memoria è BGRA (Avalonia su tutte le piattaforme); il giallo è FFFF00
                bool Yellow(int x, int y) { int i = (y * w + x) * 4; return px[i] < 40 && px[i + 1] > 215 && px[i + 2] > 215; }
                double tot = 0, sum = 0; int best = -1; double bestN = 0;
                for (int k = 0; k < 40; k++)
                {
                    int y = (int)Math.Round(633 - (k + 0.5) * (633 - 374) / 40.0);
                    int n = 0;
                    for (int x = 530; x < 720; x++) if (Yellow(x, y)) n++;
                    tot += n; sum += n * (70.5 + k);
                    if (n > bestN) { bestN = n; best = k; }
                }
                if (tot <= 0 || best < 0) { Status = L.T("Collm: istogramma delle quote non trovato"); return; }
                ModeKm = 70.5 + best; MeanKm = sum / tot; Updated = DateTime.UtcNow;
                Status = L.F("Collm: quota delle scie {0} km (media {1} km)", ModeKm.Value.ToString("0.0"), MeanKm.Value.ToString("0.0"));
            }
            catch (Exception ex) { Status = L.F("Collm non raggiungibile: {0}", ex.Message); }
        }
    }
}
