// Finestra principale che si riapre come era stata lasciata (richiesta dell'autore del 20-25/12/2026):
// ricorda dimensione, posizione, stato massimizzato e monitor; se la finestra ricordata non entra piu' nello
// schermo (monitor staccato, desktop remoto, risoluzione diversa) la riduce e la riporta dentro l'area libera,
// con la barra del titolo sempre visibile. Alla prima apertura usa la dimensione predefinita, centrata e ridotta
// se serve. Classe autonoma, senza dipendenze dal programma: si copia uguale negli altri programmi Avalonia.
using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Platform;

namespace YaRot
{
    public sealed class FinestraMemorizzata
    {
        const string KX = "finestra_x", KY = "finestra_y", KW = "finestra_larghezza", KH = "finestra_altezza", KM = "finestra_massimizzata";
        // spazio della cornice e della barra del titolo del sistema (in DIP) attorno all'area interna Width x Height
        const double CorniceW = 16, CorniceH = 40;

        readonly Window w;
        PixelPoint normPos;
        double normW, normH;
        bool haveNorm, lastMax;

        // get: legge una chiave delle impostazioni (null se manca)
        public FinestraMemorizzata(Window win, Func<string, string> get, double defW, double defH)
        {
            w = win;
            double sw = Num(get(KW)), sh = Num(get(KH)), sx = Num(get(KX)), sy = Num(get(KY));
            bool max = get(KM) == "1";
            bool saved = !double.IsNaN(sw) && !double.IsNaN(sh) && !double.IsNaN(sx) && !double.IsNaN(sy) && sw > 100 && sh > 100;
            double ww = saved ? sw : defW, hh = saved ? sh : defH;
            PixelPoint? pos = saved ? new PixelPoint((int)sx, (int)sy) : (PixelPoint?)null;
            try { Place(pos, ww, hh); }
            catch { w.Width = ww; w.Height = hh; w.WindowStartupLocation = WindowStartupLocation.CenterScreen; }
            if (max) w.WindowState = WindowState.Maximized;
            lastMax = max;

            w.Opened += (s, e) => { try { Fix(); } catch { } Track(); };
            w.PositionChanged += (s, e) => Track();
            w.PropertyChanged += (s, e) =>
            {
                if (e.Property == Window.ClientSizeProperty || e.Property == Window.WindowStateProperty) Track();
            };
        }

        static double Num(string s)
        {
            double v;
            return s != null && double.TryParse(s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v) ? v : double.NaN;
        }

        // schermo su cui si trova di piu' il rettangolo (in pixel), altrimenti il principale
        Screen ScreenFor(PixelRect r)
        {
            Screens scr = w.Screens;
            if (scr == null || scr.ScreenCount == 0) return null;
            Screen best = null; long area = 0;
            foreach (Screen s in scr.All)
            {
                PixelRect i = s.WorkingArea.Intersect(r);
                long a = (long)i.Width * i.Height;
                if (i.Width > 0 && i.Height > 0 && a > area) { area = a; best = s; }
            }
            return best ?? scr.Primary ?? scr.All[0];
        }

        void Place(PixelPoint? pos, double ww, double hh)
        {
            Screens scr = w.Screens;
            if (scr == null || scr.ScreenCount == 0) throw new InvalidOperationException();
            Screen s = pos.HasValue ? ScreenFor(new PixelRect(pos.Value.X, pos.Value.Y, (int)(ww * 1.25), (int)(hh * 1.25)))
                                    : (scr.Primary ?? scr.All[0]);
            PixelRect wa = s.WorkingArea;
            double sc = s.Scaling > 0 ? s.Scaling : 1;
            // dimensione ridotta allo spazio libero sopra la barra delle applicazioni
            double maxW = wa.Width / sc - CorniceW, maxH = wa.Height / sc - CorniceH;
            ww = Math.Max(200, Math.Min(ww, maxW)); hh = Math.Max(150, Math.Min(hh, maxH));
            if (w.MinWidth > ww) w.MinWidth = ww;
            if (w.MinHeight > hh) w.MinHeight = hh;
            int fw = (int)Math.Ceiling((ww + CorniceW) * sc), fh = (int)Math.Ceiling((hh + CorniceH) * sc);
            int x, y;
            if (pos.HasValue) { x = pos.Value.X; y = pos.Value.Y; }
            else { x = wa.X + (wa.Width - fw) / 2; y = wa.Y + (wa.Height - fh) / 2; }
            x = Math.Max(wa.X, Math.Min(x, wa.Right - fw));
            y = Math.Max(wa.Y, Math.Min(y, wa.Bottom - fh));   // barra del titolo mai sopra il bordo
            w.WindowStartupLocation = WindowStartupLocation.Manual;
            w.Position = new PixelPoint(x, y);
            w.Width = ww; w.Height = hh;
        }

        // a finestra aperta: se la cornice reale esce dallo schermo la riporta dentro (misura vera di FrameSize)
        void Fix()
        {
            if (w.WindowState != WindowState.Normal) return;
            Screen s = w.Screens != null ? w.Screens.ScreenFromWindow(w) : null;
            if (s == null) return;
            PixelRect wa = s.WorkingArea;
            double sc = s.Scaling > 0 ? s.Scaling : 1;
            Size fr = w.FrameSize ?? new Size(w.Width + CorniceW, w.Height + CorniceH);
            double padW = Math.Max(0, fr.Width - w.ClientSize.Width), padH = Math.Max(0, fr.Height - w.ClientSize.Height);
            double ww = w.ClientSize.Width, hh = w.ClientSize.Height;
            double maxW = wa.Width / sc - padW, maxH = wa.Height / sc - padH;
            bool resize = ww > maxW + 0.5 || hh > maxH + 0.5;
            if (resize)
            {
                ww = Math.Min(ww, maxW); hh = Math.Min(hh, maxH);
                if (w.MinWidth > ww) w.MinWidth = ww;
                if (w.MinHeight > hh) w.MinHeight = hh;
                w.Width = ww; w.Height = hh;
            }
            int fw = (int)Math.Ceiling((ww + padW) * sc), fh = (int)Math.Ceiling((hh + padH) * sc);
            int x = Math.Max(wa.X, Math.Min(w.Position.X, wa.Right - fw));
            int y = Math.Max(wa.Y, Math.Min(w.Position.Y, wa.Bottom - fh));
            if (resize || x != w.Position.X || y != w.Position.Y) w.Position = new PixelPoint(x, y);
        }

        // annota la posizione e la dimensione "normali" (non massimizzata, non ridotta a icona)
        void Track()
        {
            if (w.WindowState == WindowState.Normal && w.IsVisible)
            {
                normPos = w.Position; normW = w.ClientSize.Width; normH = w.ClientSize.Height; haveNorm = normW > 100 && normH > 100;
                lastMax = false;
            }
            else if (w.WindowState == WindowState.Maximized) lastMax = true;
        }

        // set: scrive una chiave delle impostazioni
        public void Save(Action<string, string> set)
        {
            Track();
            System.Globalization.CultureInfo ci = System.Globalization.CultureInfo.InvariantCulture;
            if (haveNorm)
            {
                set(KX, normPos.X.ToString(ci)); set(KY, normPos.Y.ToString(ci));
                set(KW, Math.Round(normW).ToString(ci)); set(KH, Math.Round(normH).ToString(ci));
            }
            set(KM, lastMax ? "1" : "0");
        }
    }
}
