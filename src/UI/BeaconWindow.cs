// YA-ROT - finestra dei beacon (bozzetto approvato da IC8TEM il 10/12/2026): mappa con i beacon per banda (pieno = raggiungibile,
// vuoto = dietro l'orizzonte o oltre la portata tipica), filtri per banda (di serie dai 1296 MHz in su), «solo raggiungibili»,
// «entro N km», ricerca, elenco in ordine di distanza con «Punta», scheda del beacon scelto. Clic sulla mappa = punta.
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Threading;

namespace YaRot
{
    public static class BeaconColors
    {
        public static Color Of(string band) => band switch
        {
            "50" => Pal.Rgb(120, 120, 120), "144" => Pal.Rgb(31, 111, 209), "432" => Pal.Rgb(124, 58, 237), "1296" => Pal.Rgb(217, 123, 0),
            "2320" => Pal.Rgb(178, 34, 34), "3400" => Pal.Rgb(0, 140, 160), "5760" => Pal.Rgb(19, 150, 80), "10368" => Pal.Rgb(200, 40, 140),
            "24048" => Pal.Rgb(110, 75, 40), _ => Pal.Rgb(90, 90, 90),
        };
    }

    /// <summary>Mappa polare dei beacon centrata sul QTH; la rotellina cambia il raggio.</summary>
    public sealed class BeaconMap : Control
    {
        public List<Beacon> Items = new List<Beacon>();
        public Beacon Selected;
        public double RadiusKm = 700, AntennaAz = double.NaN, BeamWidth = 12;
        public Horizon Hz; public double ClosedDeg = 1;
        public event Action<Beacon> Clicked;
        public event Action RadiusChanged;

        public BeaconMap() { ClipToBounds = true; }

        double R => Math.Max(10, Math.Min(Bounds.Width, Bounds.Height) / 2 - 24);
        Point C => new Point(Bounds.Width / 2, Bounds.Height / 2);
        Point P(double az, double km) { double r = R * Math.Min(km, RadiusKm) / RadiusKm; return new Point(C.X + r * Math.Sin(az * Math.PI / 180), C.Y - r * Math.Cos(az * Math.PI / 180)); }

        static FormattedText T(string s, double sz, Color c, bool b = false) =>
            new FormattedText(s, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, new Typeface(FontFamily.Default, FontStyle.Normal, b ? FontWeight.Bold : FontWeight.Normal), sz, Pal.B(c));

        public override void Render(DrawingContext ctx)
        {
            var c = C; double r = R;
            ctx.DrawEllipse(Pal.B(Pal.Dark ? Pal.Panel2 : Pal.Rgb(222, 236, 248)), Pal.P(Pal.Muted, 1.5), c, r, r);
            double step = RadiusKm <= 300 ? 50 : RadiusKm <= 800 ? 100 : RadiusKm <= 1600 ? 250 : 500;
            for (double km = step; km < RadiusKm; km += step)
            {
                double rr = r * km / RadiusKm;
                ctx.DrawEllipse(null, Pal.P(Pal.A(90, Pal.Muted), 1), c, rr, rr);
                ctx.DrawText(T(km.ToString("0") + " km", 9.5, Pal.Muted), new Point(c.X + 3, c.Y - rr + 1));
            }
            for (int a = 0; a < 360; a += 30)
            {
                double s = Math.Sin(a * Math.PI / 180), co = Math.Cos(a * Math.PI / 180);
                ctx.DrawLine(Pal.P(Pal.Muted, 2), new Point(c.X + r * s, c.Y - r * co), new Point(c.X + (r - 7) * s, c.Y - (r - 7) * co));
                if (a % 90 == 0)
                {
                    var t = T(a == 0 ? "N" : a == 90 ? "E" : a == 180 ? "S" : L.T("O"), 12, Pal.Fore, true);
                    ctx.DrawText(t, new Point(c.X + (r + 12) * s - t.Width / 2, c.Y - (r + 12) * co - t.Height / 2));
                }
            }
            // orizzonte chiuso dal terreno
            if (Hz != null && Hz.Valid)
                for (int a = 0; a < 360; a += 2)
                    if (Hz.At(a) >= ClosedDeg)
                    {
                        double s = Math.Sin(a * Math.PI / 180), co = Math.Cos(a * Math.PI / 180);
                        ctx.DrawLine(Pal.P(Pal.Orange, 4), new Point(c.X + r * s, c.Y - r * co), new Point(c.X + (r - 5) * s, c.Y - (r - 5) * co));
                    }
            // lobo e direzione dell'antenna
            if (!double.IsNaN(AntennaAz))
            {
                var g = new StreamGeometry();
                using (var gc = g.Open())
                {
                    gc.BeginFigure(c, true);
                    for (int i = 0; i <= 16; i++) { double a = (AntennaAz - BeamWidth / 2 + BeamWidth * i / 16) * Math.PI / 180; gc.LineTo(new Point(c.X + r * Math.Sin(a), c.Y - r * Math.Cos(a))); }
                    gc.EndFigure(true);
                }
                ctx.DrawGeometry(Pal.B(Pal.A(70, Pal.Accent)), null, g);
                ctx.DrawLine(Pal.P(Pal.Accent, 2.5), c, new Point(c.X + r * Math.Sin(AntennaAz * Math.PI / 180), c.Y - r * Math.Cos(AntennaAz * Math.PI / 180)));
            }
            foreach (var b in Items)
            {
                if (b.Km > RadiusKm * 1.02) continue;
                var p = P(b.Az, b.Km); var col = BeaconColors.Of(b.Band);
                double rad = b == Selected ? 7.5 : 5.5;
                if (b.Reachable) ctx.DrawEllipse(Pal.B(col), Pal.P(Pal.Rgb(255, 255, 255), 1.5), p, rad, rad);
                else ctx.DrawEllipse(Pal.B(Pal.Panel), Pal.P(col, 2), p, rad, rad);
                if (b == Selected || Items.Count < 60) ctx.DrawText(T(b.Call.Split('/')[0], 9.5, Pal.Fore, b == Selected), new Point(p.X + rad + 2, p.Y - 7));
            }
            ctx.DrawEllipse(Pal.B(Pal.Accent), null, c, 4, 4);
            ctx.DrawText(T(L.F("Raggio {0} km (rotellina)", RadiusKm.ToString("0")), 10.5, Pal.Muted), new Point(6, 4));
        }

        protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
        {
            RadiusKm = Math.Max(50, Math.Min(3000, RadiusKm * (e.Delta.Y > 0 ? 0.8 : 1.25)));
            RadiusChanged?.Invoke(); InvalidateVisual(); e.Handled = true;
        }

        protected override void OnPointerPressed(PointerPressedEventArgs e)
        {
            var pt = e.GetPosition(this);
            Beacon best = null; double bd = 14;
            foreach (var b in Items)
            {
                if (b.Km > RadiusKm * 1.02) continue;
                var p = P(b.Az, b.Km); double d = Math.Sqrt((p.X - pt.X) * (p.X - pt.X) + (p.Y - pt.Y) * (p.Y - pt.Y));
                if (d < bd) { bd = d; best = b; }
            }
            if (best != null) Clicked?.Invoke(best);
        }
    }

    public sealed class BeaconWindow : Window
    {
        static BeaconWindow _open;
        readonly MainWindow M;
        AppSettings S => M.S;
        readonly BeaconMap map = new BeaconMap();
        readonly StackPanel rows = new StackPanel { Spacing = 2 };
        readonly TextBlock detail = U.Lbl("", 12.5), status = U.Lbl("", 11.5, false, Pal.Muted);
        readonly TextBox search, maxKm;
        readonly CheckBox onlyReach, useMax;
        readonly WrapPanel bandPanel = new WrapPanel();
        Beacon _sel;

        public static void Open(MainWindow m)
        {
            if (_open == null || !_open.IsVisible) { _open = new BeaconWindow(m); _open.Show(); }
            _open.Activate();
        }

        BeaconWindow(MainWindow m)
        {
            M = m;
            Title = "YA-ROT – " + L.T("Beacon");
            Width = 1100; Height = 680; MinWidth = 760; MinHeight = 480;
            Background = Pal.B(Pal.Back);
            search = U.Box("", 240, "Cerca nominativo o locatore");
            search.TextChanged += (_, _) => Fill();
            onlyReach = U.Check("solo raggiungibili", S.BeaconOnlyReach, v => { S.BeaconOnlyReach = v; Fill(); });
            useMax = U.Check("entro", S.BeaconMaxKm > 0, v => { S.BeaconMaxKm = v ? (int)(U.Num(maxKm.Text) ?? 700) : 0; Fill(); });
            maxKm = U.Box(S.BeaconMaxKm > 0 ? S.BeaconMaxKm.ToString() : "700", 60);
            maxKm.TextChanged += (_, _) => { if (useMax.IsChecked == true) { S.BeaconMaxKm = (int)(U.Num(maxKm.Text) ?? 700); Fill(); } };
            map.RadiusKm = S.BeaconRadiusKm;
            map.RadiusChanged += () => S.BeaconRadiusKm = map.RadiusKm;
            map.Clicked += b => { Select(b); Point(b); };

            var head = new Border { Background = Pal.B(Pal.Track), Padding = new Thickness(12, 7) };
            var hl = new DockPanel();
            var upd = U.Pill("Aggiorna elenco", async () =>
            {
                status.Text = L.T("scarico l'elenco…");
                try { status.Text = await Beacons.UpdateAsync(MainWindow.Http, S.BeaconUrl); }
                catch (Exception ex) { status.Text = L.T("elenco non scaricato") + ": " + ex.Message; }
            }, true);
            var imp = U.Pill("Importa file…", async () =>
            {
                var f = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions { AllowMultiple = false, Title = L.T("Importa beacon (CSV, testo o pagina HTML)") });
                var p = f.Count > 0 ? f[0].TryGetLocalPath() : null;
                if (p == null) return;
                try { int n = Beacons.Import(p); status.Text = L.F("{0} beacon importati nei personali", n); }
                catch (Exception ex) { status.Text = ex.Message; }
            });
            var right = U.Row(imp, upd); DockPanel.SetDock(right, Dock.Right); hl.Children.Add(right);
            hl.Children.Add(new TextBlock { Text = "YA-ROT – " + L.T("Beacon") + "   ·   " + L.T("elenco IARU Regione 1, 50 MHz … 47 GHz"), Foreground = Pal.B(Pal.BarFore), FontSize = 15, FontWeight = FontWeight.Bold, VerticalAlignment = VerticalAlignment.Center });
            head.Child = hl;

            var left = new Border { Background = Pal.B(Pal.Panel), BorderBrush = Pal.B(Pal.Border), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(10), Margin = new Thickness(8, 8, 4, 8), Child = map, MinWidth = 380 };
            var filters = new StackPanel { Spacing = 6 };
            filters.Children.Add(U.Lbl("Bande", 12, true, Pal.Muted));
            filters.Children.Add(bandPanel);
            filters.Children.Add(U.Row(onlyReach, useMax, maxKm, U.Lbl("km", 12), search));
            var hdr = new Grid { ColumnDefinitions = new ColumnDefinitions("22,110,95,105,60,70,60,*"), Margin = new Thickness(0, 6, 0, 0) };
            string[] hn = { "", "Beacon", "MHz", "Locatore", "km", "Az", "Oriz.", "" };
            for (int i = 0; i < hn.Length; i++) { var t = U.Lbl(hn[i], 11.5, true, Pal.Muted); Grid.SetColumn(t, i); hdr.Children.Add(t); }
            filters.Children.Add(hdr);
            var rp = new DockPanel { Margin = new Thickness(4, 8, 8, 8) };
            var card = new Border { Background = Pal.B(Pal.Panel), BorderBrush = Pal.B(Pal.Border), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(10), Padding = new Thickness(10, 8) };
            var bottom = new StackPanel { Spacing = 4, Margin = new Thickness(0, 8, 0, 0) };
            bottom.Children.Add(new Border { Background = Pal.B(Pal.Panel2), CornerRadius = new CornerRadius(8), Padding = new Thickness(10, 8), Child = detail });
            bottom.Children.Add(status);
            var inner = new DockPanel();
            DockPanel.SetDock(filters, Dock.Top); inner.Children.Add(filters);
            DockPanel.SetDock(bottom, Dock.Bottom); inner.Children.Add(bottom);
            inner.Children.Add(new ScrollViewer { Content = rows });
            card.Child = inner; rp.Children.Add(card);

            var g = new Grid { ColumnDefinitions = new ColumnDefinitions("5*,6*") };
            Grid.SetColumn(left, 0); g.Children.Add(left);
            Grid.SetColumn(rp, 1); g.Children.Add(rp);
            var dp = new DockPanel();
            DockPanel.SetDock(head, Dock.Top); dp.Children.Add(head);
            dp.Children.Add(g);
            Content = dp;

            BuildBands();
            Action refill = () => Dispatcher.UIThread.Post(Fill);
            Beacons.Changed += refill;
            M.Refreshed += OnRefresh;
            Closed += (_, _) => { Beacons.Changed -= refill; M.Refreshed -= OnRefresh; if (_open == this) _open = null; S.Save(); };
            KeyDown += (_, e) => M.HandleKey(e, this);
            if (Beacons.All.Count == 0) Beacons.LoadLocal();
            Fill();
        }

        void OnRefresh() { var a = M.AntennaAz; map.AntennaAz = a ?? double.NaN; map.BeamWidth = S.Antenna.BeamWidth; map.InvalidateVisual(); }

        HashSet<string> Bands => new HashSet<string>((S.BeaconBands ?? "").Split(',', ' ').Where(x => x != ""));

        void BuildBands()
        {
            bandPanel.Children.Clear();
            var on = Bands;
            foreach (var b in Beacons.BandList)
            {
                var col = BeaconColors.Of(b.Id);
                bool sel = on.Contains(b.Id);
                var btn = new Button
                {
                    Content = b.Label, CornerRadius = new CornerRadius(12), Padding = new Thickness(10, 2), Margin = new Thickness(0, 0, 5, 5), FontSize = 12, FontWeight = FontWeight.SemiBold,
                    Background = Pal.B(sel ? col : Pal.Panel), Foreground = Pal.B(sel ? Pal.Rgb(255, 255, 255) : col), BorderBrush = Pal.B(col), BorderThickness = new Thickness(1.5)
                };
                string id = b.Id;
                btn.Click += (_, _) =>
                {
                    var s = Bands;
                    if (!s.Remove(id)) s.Add(id);
                    S.BeaconBands = string.Join(",", Beacons.BandList.Select(x => x.Id).Where(s.Contains));
                    BuildBands(); Fill();
                };
                bandPanel.Children.Add(btn);
            }
        }

        public static List<Beacon> Filtered(AppSettings s, string q = "")
        {
            if (!Locator.TryParse(s.Locator, out var me)) return new List<Beacon>();
            Beacons.Compute(me, MainWindow.Instance?.Hz, s.HorizonClosedDeg);
            var bands = new HashSet<string>((s.BeaconBands ?? "").Split(',', ' ').Where(x => x != ""));
            q = (q ?? "").Trim().ToUpperInvariant();
            return Beacons.All.Where(b => bands.Contains(b.Band) && (!s.BeaconOnlyReach || b.Reachable) && (s.BeaconMaxKm <= 0 || b.Km <= s.BeaconMaxKm)
                && (q == "" || b.Call.Contains(q) || b.Locator.StartsWith(q))).OrderBy(b => b.Km).ToList();
        }

        void Fill()
        {
            var list = Filtered(S, search.Text);
            map.Items = list; map.Hz = M.Hz; map.ClosedDeg = S.HorizonClosedDeg;
            OnRefresh();
            rows.Children.Clear();
            foreach (var b in list.Take(400))
            {
                var col = BeaconColors.Of(b.Band);
                var g = new Grid { ColumnDefinitions = new ColumnDefinitions("22,110,95,105,60,70,60,*"), Background = Pal.B(b == _sel ? Pal.AccentSoft : Colors.Transparent) };
                var dot = new Border { Width = 11, Height = 11, CornerRadius = new CornerRadius(6), Background = Pal.B(b.Reachable ? col : Pal.Panel), BorderBrush = Pal.B(col), BorderThickness = new Thickness(2), VerticalAlignment = VerticalAlignment.Center };
                Control[] cells =
                {
                    dot, U.Lbl(b.Call, 12, true), U.Lbl(b.MHz.ToString("0.000", CultureInfo.InvariantCulture), 12), U.Lbl(b.Locator, 12),
                    U.Lbl(b.Km.ToString("0"), 12), U.Lbl(b.Az.ToString("0.0", CultureInfo.InvariantCulture) + "°", 12, true, Pal.Accent),
                    U.Lbl(b.HorizonEl.ToString("0.0", CultureInfo.InvariantCulture) + "°", 12, false, b.Reachable ? Pal.Fore : Pal.Orange),
                    U.Pill("Punta", () => { Select(b); Point(b); }, b == _sel)
                };
                for (int i = 0; i < cells.Length; i++) { Grid.SetColumn(cells[i], i); g.Children.Add(cells[i]); }
                var bb = b;
                g.PointerPressed += (_, _) => Select(bb);
                ToolTip.SetTip(g, b.Notes);
                rows.Children.Add(g);
            }
            if (list.Count == 0) rows.Children.Add(U.Lbl(Beacons.All.Count == 0 ? "Elenco vuoto: premi «Aggiorna elenco» o importa un file." : "Nessun beacon con questi filtri.", 12, false, Pal.Muted));
            if (string.IsNullOrEmpty(status.Text) || status.Text == Beacons.Status || status.Text.EndsWith("beacon")) status.Text = Beacons.Status;
            ShowDetail();
        }

        void Select(Beacon b) { _sel = b; map.Selected = b; Fill(); }

        void Point(Beacon b) => M.GoTarget(b.Az, null, $"{b.Call} {b.MHz.ToString("0.###", CultureInfo.InvariantCulture)} MHz");

        void ShowDetail()
        {
            var b = _sel;
            if (b == null) { detail.Text = L.T("Clic su un beacon nella mappa o nell'elenco; «Punta» gira l'antenna."); return; }
            detail.Text = $"{b.Call} · {b.MHz.ToString("0.000", CultureInfo.InvariantCulture)} MHz · {b.Locator}\n"
                + $"{b.Km.ToString("0.0", CultureInfo.InvariantCulture)} km · az {b.Az.ToString("0.0", CultureInfo.InvariantCulture)}° ({L.T("lungo")} {Geo.Norm360(b.Az + 180).ToString("0.0", CultureInfo.InvariantCulture)}°) · {L.T("orizzonte")} {b.HorizonEl.ToString("0.0", CultureInfo.InvariantCulture)}°"
                + (b.Reachable ? "" : " · " + L.T("dietro l'orizzonte o oltre la portata tipica")) + (b.Notes != "" ? "\n" + b.Notes : "");
        }
    }
}
