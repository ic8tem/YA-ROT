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
            asl.Text = S.HeightManual ? L.F("antenna a {0:0} m sul livello del mare, scritta a mano: vale questa (per Luna e satelliti)", S.HeightM)
                     : known && a.HasValue ? L.F("antenna a {0:0} m sul livello del mare (per Luna e satelliti)", _ground + a.Value) : "";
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
                if (!S.HeightManual) S.HeightM = _ground + S.AntennaAglM;   // l'altezza scritta a mano vale sempre
            }
            return true;
        }
    }

    /// <summary>
    /// Primo avvio (0.6.0, completato su segnalazione di IC8TEM): nominativo, lingua, locatore con la quota del suolo (Copernicus) e
    /// l'altezza dell'antenna, rotore (protocollo, porta, velocità, collegamento all'avvio), vista all'avvio e tema. Tutto si
    /// cambia poi nelle impostazioni.
    /// </summary>
    public sealed class FirstRunWindow : Window
    {
        public bool Done;

        public FirstRunWindow(AppSettings s, HttpClient http)
        {
            // 0.7.2: su alcuni desktop Linux (KDE) il dialogo si apriva dietro la mappa e la bloccava: lo si porta davanti
            Opened += (_, _) => { Activate(); Topmost = true; Avalonia.Threading.Dispatcher.UIThread.Post(() => Topmost = false, Avalonia.Threading.DispatcherPriority.Background); };
            Title = "YA-ROT – " + L.T("primo avvio");
            Width = 620; SizeToContent = SizeToContent.Height;
            Background = Pal.B(Pal.Back);
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            var call = U.Box(s.Call, 140, "IC8TEM");
            var langs = L.All.Select(x => x[1]).ToList();
            var lang = U.Combo(langs, L.All[Math.Max(0, L.IndexOf(L.Code))][1], 220);
            var panel = new StationPanel(s, http);
            var type = U.Combo(Rotor.Types, Rotor.Types.FirstOrDefault(t => t == s.Rotor.Type) ?? Rotor.Types[0], 220);
            var port = SerialPorts.Combo(s.Rotor.Port, OperatingSystem.IsWindows() ? 120 : 220);
            // rotctld (Hamlib in rete): al posto di porta e baud, indirizzo e porta TCP
            var host = U.Box(s.Rotor.Host, 160, "127.0.0.1"); var tcp = U.Box(s.Rotor.TcpPort.ToString(), 70, "4533");
            var baud = U.Combo(new[] { "600", "1200", "2400", "4800", "9600", "19200", "38400", "57600", "115200" }, s.Rotor.Baud.ToString(), 100);
            var auto = U.Check("Collega il rotore all'avvio", true);
            string[] stops = { "Sud passante (fine corsa a Nord, di serie)", "Nord passante (fine corsa a Sud)" };
            var stopSide = U.Combo(stops, s.Rotor.NorthPassing ? stops[1] : stops[0], 300); stopSide.ItemTemplate = U.TrTemplate;
            // 0.7.2: la vista si sceglie di nuovo qui (la domanda in una seconda finestra, su KDE, poteva finire dietro e bloccare la mappa)
            string[] views = { "Finestra con la mappa", "Mappa e striscia verticale a lato", "Mappa e striscia orizzontale a lato", "Solo striscia orizzontale", "Solo striscia verticale" };
            int vi = s.View == "orizzontale" ? 3 : s.View == "verticale" ? 4 : s.SideStrip == "verticale" ? 1 : s.SideStrip == "orizzontale" ? 2 : 0;
            var view = U.Combo(views, views[vi], 300); view.ItemTemplate = U.TrTemplate;
            var floatS = U.Check("La finestra a lato si sposta liberamente sullo schermo (stessa misura, senza aggancio ai bordi)", s.StripFloat);
            var theme = U.Combo(Pal.SchemaNames, Pal.SchemaNames[Math.Max(0, Math.Min(Pal.SchemaNames.Length - 1, s.Schema))], 220); theme.ItemTemplate = U.TrTemplate;
            var serRow = U.Field("Porta seriale e baud", U.Row(port, baud));
            var netRow = U.Field("rotctld: indirizzo e porta", U.Row(host, tcp), "Il computer dove gira rotctld (127.0.0.1 = questo) e la sua porta TCP, di serie 4533");
            void Vis() { bool net = (type.SelectedItem as string ?? "").StartsWith("rotctld"); serRow.IsVisible = !net; netRow.IsVisible = net; }
            Vis(); type.SelectionChanged += (_, _) => Vis();
            var err = U.Lbl("", 12, false, Pal.Red);
            var ok = U.Pill("Fatto", () =>
            {
                if (!panel.Save()) { err.Text = L.T("Scrivi un locatore valido (4, 6, 8 o 10 caratteri)"); return; }
                s.Call = (call.Text ?? "").Trim().ToUpperInvariant();
                if (lang.SelectedIndex >= 0) { s.Language = L.All[lang.SelectedIndex][0]; L.Init(s.Language); }
                s.Rotor.Type = type.SelectedItem as string ?? s.Rotor.Type;
                s.Rotor.Port = port.SelectedItem as string ?? s.Rotor.Port;
                s.Rotor.Host = string.IsNullOrWhiteSpace(host.Text) ? "127.0.0.1" : host.Text.Trim();
                s.Rotor.TcpPort = int.TryParse(tcp.Text, out int tp) && tp > 0 && tp < 65536 ? tp : 4533;
                s.Rotor.Baud = int.TryParse(baud.SelectedItem as string, out int b) ? b : s.Rotor.Baud;
                s.AutoConnect = auto.IsChecked == true;
                s.Rotor.NorthPassing = stopSide.SelectedIndex == 1;
                int v = Math.Max(0, view.SelectedIndex);
                s.View = v == 3 ? "orizzontale" : v == 4 ? "verticale" : "mappa";
                s.SideStrip = v == 1 ? "verticale" : v == 2 ? "orizzontale" : "";
                s.StripFloat = floatS.IsChecked == true;
                s.Schema = Math.Max(0, theme.SelectedIndex); Pal.Load(s.Schema);
                s.FirstRunDone = true; s.Save();
                DiagLog.Write("primo avvio", $"{s.Call} {s.Locator} · lingua {s.Language} · rotore {s.Rotor.Type} {s.Rotor.Port} {s.Rotor.Baud} · vista {s.View} · tema {s.Schema}");
                Done = true; Close();
            }, true);
            var later = U.Pill("Più tardi", () => Close());
            var bottom = U.Row(ok, later); bottom.HorizontalAlignment = HorizontalAlignment.Right;
            Content = new ScrollViewer
            {
                Content = new Border
                {
                    Padding = new Thickness(14),
                    Child = new StackPanel
                    {
                        Spacing = 8,
                        Children =
                        {
                            U.Lbl("Benvenuto in YA-ROT", 16, true),
                            U.Card("Stazione", U.Field("Nominativo", call), U.Field("Lingua", lang)),
                            U.Card("Posizione e antenna",
                                U.Lbl("Scrivi il tuo locatore: il programma legge la quota del suolo al tuo QTH dal Copernicus DEM. Poi indica a che altezza sul suolo sta l'antenna.", 11.5, false, Pal.Muted),
                                panel),
                            U.Card("Rotore",
                                U.Field("Protocollo", type, "Protocolli riscritti dai driver di Hamlib; con «rotctld» si usa qualsiasi rotore supportato da Hamlib"),
                                serRow,
                                netRow,
                                U.Field("Fine corsa", stopSide, "Rotori a un giro (360°): con il fine corsa a Sud («nord passante») per andare da 283° a 87° si passa per il Nord"), auto,
                                U.Lbl("Prosistel: 9600 baud. Gli altri dettagli (ID, elevazione, rotctld, limiti) sono in Impostazioni › Rotore.", 11.5, false, Pal.Muted)),
                            U.Card("Aspetto", U.Field("Vista all'avvio", view), floatS, U.Field("Tema", theme)),
                            err, bottom
                        }
                    }
                }
            };
            MaxHeight = 900;
        }
    }
}
