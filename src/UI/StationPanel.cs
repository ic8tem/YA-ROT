// YA-ROT - locatore e altezze della stazione. La quota del suolo al QTH si legge dal Copernicus DEM GLO-90 (Open-Meteo):
// l'operatore la vede e fissa l'altezza dell'antenna sul suolo; la quota dell'antenna sul mare (Luna, satelliti) è la somma.
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace YaRot
{
    public sealed class StationPanel : StackPanel
    {
        readonly AppSettings S;
        readonly HttpClient Http;
        readonly TextBox loc, agl;
        readonly TextBlock ground, asl;
        double _ground;
        string _groundLoc;
        CancellationTokenSource _cts;

        public StationPanel(AppSettings s, HttpClient http)
        {
            S = s; Http = http; Spacing = 5;
            _ground = s.GroundAslM; _groundLoc = s.GroundLocator;
            loc = U.Box(s.Locator, 140, "es. JN70CN83CL");
            agl = U.Box(s.AntennaAglM.ToString("0.#", CultureInfo.InvariantCulture), 70);
            ground = U.Lbl("", 12.5, true);
            asl = U.Lbl("", 12.5, false, Pal.Muted);
            Children.Add(U.Field("Locatore (fino a 10 caratteri)", loc,
                "Centro della mappa e punto da cui si calcolano azimut, Luna, Sole e satelliti. Con 10 caratteri la posizione è precisa a circa 20 m: utile per puntare i dischi"));
            Children.Add(U.Field("Suolo al QTH", U.Row(ground, U.Pill("Rileggi", () => _ = Read(true), false, null, "Quota del terreno dal Copernicus DEM GLO-90 (ESA, 90 m) tramite Open-Meteo"))));
            Children.Add(U.Field("Antenna sul suolo (m)", agl, "Altezza dell'antenna (centro elettrico) sopra il terreno"));
            Children.Add(U.Field("", asl));
            loc.TextChanged += (_, _) => { Show(); _ = Read(false); };
            agl.TextChanged += (_, _) => Show();
            Show();
            _ = Read(false);
        }

        string Loc => (loc.Text ?? "").Trim().ToUpperInvariant();

        void Show()
        {
            bool known = !double.IsNaN(_ground) && _groundLoc == Loc;
            ground.Text = known ? L.F("{0:0} m sul livello del mare", _ground) : L.T(Locator.IsValid(Loc) ? "lettura…" : "scrivi un locatore valido");
            double? a = U.Num(agl.Text);
            asl.Text = known && a.HasValue ? L.F("antenna a {0:0} m sul livello del mare (per Luna e satelliti)", _ground + a.Value) : "";
        }

        async Task Read(bool force)
        {
            string l = Loc;
            if (!Locator.IsValid(l) || !Locator.TryParse(l, out var p)) { Show(); return; }
            if (!force && _groundLoc == l && !double.IsNaN(_ground)) { Show(); return; }
            try { _cts?.Cancel(); } catch { }
            var cts = _cts = new CancellationTokenSource();
            try
            {
                await Task.Delay(500, cts.Token);   // aspetta che si finisca di scrivere
                double g = await Horizon.GroundAsync(Http, p, cts.Token);
                if (cts.IsCancellationRequested) return;
                _ground = g; _groundLoc = l;
            }
            catch (OperationCanceledException) { return; }
            catch (Exception ex) { ground.Text = L.F("quota non letta ({0}): puoi scrivere l'altezza sul mare a mano", ex.Message); return; }
            Dispatcher.UIThread.Post(Show);
        }

        /// <summary>Copia i valori nelle impostazioni; false se il locatore non è valido.</summary>
        public bool Save()
        {
            if (!Locator.IsValid(Loc)) return false;
            S.Locator = Loc;
            S.AntennaAglM = U.Num(agl.Text) ?? S.AntennaAglM;
            if (_groundLoc == Loc && !double.IsNaN(_ground))
            {
                S.GroundAslM = _ground; S.GroundLocator = Loc;
                S.HeightM = _ground + S.AntennaAglM;
            }
            return true;
        }
    }

    /// <summary>Al primo avvio: locatore, quota del suolo letta da Copernicus e altezza dell'antenna sul suolo.</summary>
    public sealed class FirstRunWindow : Window
    {
        public FirstRunWindow(AppSettings s, HttpClient http)
        {
            Title = "YA-ROT – " + L.T("primo avvio");
            Width = 520; SizeToContent = SizeToContent.Height;
            Background = Pal.B(Pal.Back);
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            var panel = new StationPanel(s, http);
            var err = U.Lbl("", 12, false, Pal.Red);
            var ok = U.Pill("Fatto", () =>
            {
                if (!panel.Save()) { err.Text = L.T("Scrivi un locatore valido (4, 6, 8 o 10 caratteri)"); return; }
                s.FirstRunDone = true; s.Save(); Close();
            }, true);
            var later = U.Pill("Più tardi", () => Close());
            var bottom = U.Row(ok, later); bottom.HorizontalAlignment = HorizontalAlignment.Right;
            Content = new Border
            {
                Padding = new Thickness(14),
                Child = new StackPanel
                {
                    Spacing = 8,
                    Children =
                    {
                        U.Lbl("Benvenuto in YA-ROT", 16, true),
                        U.Lbl("Scrivi il tuo locatore: il programma legge la quota del suolo al tuo QTH dal Copernicus DEM. Poi indica a che altezza sul suolo sta l'antenna.", 12.5, false, Pal.Muted),
                        U.Card("", panel), err, bottom
                    }
                }
            };
        }
    }
}
