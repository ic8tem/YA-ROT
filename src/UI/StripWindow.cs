// YA-ROT - striscia compatta (bozzetto approvato da IC8TEM il 10/12/2026): orizzontale in basso o in alto (108 px) oppure
// verticale a destra o a sinistra (200 px), sempre in primo piano, meno del 15% di uno schermo 1366×768.
// Contiene l'orologio azimutale cliccabile con la mappa stilizzata, l'azimut, i comandi, le zone e l'inseguimento.
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace YaRot
{
    public sealed class StripWindow : Window
    {
        readonly MainWindow M;
        AppSettings S => M.S;
        public bool Switching { get; private set; }

        AzDial dial;
        TextBlock lblAz, lblTarget, lblRotor, lblOverlap, lblTrack, lblRemote;
        Border overlap;
        TextBox txtAz;
        ComboBox cbAnt, cbMode, cbObj, cbOther;
        CheckBox chkTrack;
        readonly List<Button> relayBtns = new List<Button>();
        TextBlock lblRelay;
        bool _filling;

        const double StripW = 200;
        double StripH => Math.Max(80, Math.Min(260, S.StripHPx <= 0 ? 108 : S.StripHPx));
        bool _docking;
        readonly DispatcherTimer _settle = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(700) };

        public StripWindow(MainWindow m)
        {
            M = m;
            Title = "YA-ROT" + Instance.Tag;
            Icon = m.Icon;
            Topmost = true;
            CanResize = true;   // senza cornice: si ridimensiona con le maniglie sui bordi
            SystemDecorations = SystemDecorations.None;
            ShowInTaskbar = true;
            Background = Pal.B(Pal.Back);
            Rebuild();
            // tasto destro sulla striscia: le stesse azioni dei pulsanti, compresa l'uscita
            MenuItem Mi(string t, Action a) { var mi = new MenuItem { Header = L.T(t) }; mi.Click += (_, _) => a(); return mi; }
            ContextMenu = new ContextMenu { ItemsSource = new object[] {
                Mi("Mappa", () => M.ShowMapWindow(false)), Mi("Impostazioni", M.OpenSettings), Mi("Aiuto", () => HelpWindow.Open(S, this)),
                Mi("Misure di serie della striscia", ResetSize), new Separator(), Mi("Chiudi YA-ROT", M.Quit) } };
            Opened += (_, _) => Dock();
            // dopo uno spostamento o un ridimensionamento a mano si salvano misure e posizione, poi si riaggancia al bordo
            _settle.Tick += (_, _) => { _settle.Stop(); Settle(); };
            PositionChanged += (_, _) => { if (!_docking && !Vertical) { _settle.Stop(); _settle.Start(); } };
            SizeChanged += (_, _) => { if (!_docking && !Vertical) { _settle.Stop(); _settle.Start(); } };
            Closed += (_, _) => _settle.Stop();
            m.Refreshed += OnRefresh;
            Closed += (_, _) => m.Refreshed -= OnRefresh;
        }

        bool Vertical => S.View == "verticale";

        void Dock()
        {
            var scr = Screens.ScreenFromVisual(this) ?? Screens.Primary;
            if (scr == null) return;
            var wa = scr.WorkingArea; double k = scr.Scaling;
            if (Vertical)
            {
                Width = StripW; Height = wa.Height / k;
                int off = (Instance.N - 1) * (int)Math.Round(StripW * k);   // le altre istanze si affiancano
                int x = S.StripEdgeV == "sinistra" ? wa.X + off : wa.Right - (int)Math.Round(StripW * k) - off;
                Position = new PixelPoint(x, wa.Y);
            }
            else
            {
                _docking = true;
                try
                {
                    double full = wa.Width / k;
                    double w = S.StripWPx >= 300 ? Math.Min(S.StripWPx, full) : full;
                    Width = w; Height = StripH;
                    Position = DockPos(wa, k, w);
                }
                finally { Dispatcher.UIThread.Post(() => _docking = false, DispatcherPriority.Background); }
            }
        }

        /// <summary>Posizione della striscia orizzontale: agganciata al bordo alto o basso, oppure libera dove l'ha lasciata l'utente.</summary>
        PixelPoint DockPos(PixelRect wa, double k, double w)
        {
            int hp = (int)Math.Round(StripH * k), wp = (int)Math.Round(w * k);
            int off = (Instance.N - 1) * hp;   // le altre istanze si impilano
            int y = S.StripYPx >= 0 ? wa.Y + S.StripYPx : S.StripEdgeH == "alto" ? wa.Y + off : wa.Bottom - hp - off;
            y = Math.Max(wa.Y, Math.Min(wa.Bottom - hp, y));
            int x = wa.X;
            if (wp < wa.Width && S.StripXPx >= 0) x = Math.Max(wa.X, Math.Min(wa.Right - wp, wa.X + S.StripXPx));
            return new PixelPoint(x, y);
        }

        /// <summary>Misure scelte a mano: altezza e larghezza in pixel, bordo sinistro, bordo alto o basso secondo dove si è lasciata.</summary>
        void Settle()
        {
            if (Vertical || MainWindow.Screenshots || Bounds.Width < 200 || Bounds.Height < 40) return;
            var scr = Screens.ScreenFromVisual(this) ?? Screens.Primary;
            if (scr == null) return;
            var wa = scr.WorkingArea; double k = scr.Scaling;
            double full = wa.Width / k;
            int h = (int)Math.Round(Math.Max(80, Math.Min(260, Bounds.Height)));
            int w = (int)Math.Round(Bounds.Width);
            bool rebuild = Math.Abs(h - StripH) > 2;
            int hp = (int)Math.Round(h * k);
            S.StripHPx = h;
            S.StripWPx = w >= full - 4 ? 0 : Math.Max(300, w);
            S.StripXPx = S.StripWPx == 0 ? -1 : Math.Max(0, Position.X - wa.X);
            // vicino al bordo alto o basso (entro 40 px) si aggancia, altrimenti resta dove l'hai lasciata
            int snap = (int)Math.Round(40 * k);
            if (Position.Y - wa.Y <= snap) { S.StripEdgeH = "alto"; S.StripYPx = -1; }
            else if (wa.Bottom - (Position.Y + hp) <= snap) { S.StripEdgeH = "basso"; S.StripYPx = -1; }
            else S.StripYPx = Position.Y - wa.Y;
            M.S.Save();
            if (rebuild) Rebuild();
            Dock();
        }

        /// <summary>Torna alle misure di serie: tutta la larghezza, 108 px.</summary>
        public void ResetSize() { S.StripHPx = 108; S.StripWPx = 0; S.StripXPx = -1; S.StripYPx = -1; M.S.Save(); Rebuild(); Dock(); }

        Control Grip(Cursor cur, WindowEdge edge, double w, double h, HorizontalAlignment ha, VerticalAlignment va)
        {
            var b = new Border { Width = w, Height = h, HorizontalAlignment = ha, VerticalAlignment = va, Background = Brushes.Transparent, Cursor = cur };
            ToolTip.SetTip(b, L.T("Trascina per cambiare la misura; doppio clic per tornare alla misura di serie"));
            b.PointerPressed += (_, e) =>
            {
                if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
                if (e.ClickCount >= 2) { ResetSize(); return; }
                BeginResizeDrag(edge, e);
            };
            return b;
        }

        public void CloseForSwitch() { Switching = true; Close(); }

        public void Redock() { Rebuild(); Dock(); }

        void Switch(string view)
        {
            S.View = view;
            Rebuild();
            Dock();
        }

        // ------------------------------------------------------------ costruzione

        public void Rebuild()
        {
            Background = Pal.B(Pal.Back);
            dial = new AzDial { S = S, Data = M.Data };
            dial.Clicked += az => M.GoTarget(az, null, "orologio");
            lblAz = new TextBlock { Text = "---°", FontSize = Vertical ? 28 : 30, FontWeight = FontWeight.Bold, Foreground = Pal.B(Pal.Accent) };
            lblTarget = U.Lbl("", 11.5, false, Pal.Muted); lblTarget.TextWrapping = TextWrapping.NoWrap; lblTarget.TextTrimming = TextTrimming.CharacterEllipsis;
            lblRotor = U.Lbl("", 11, false, Pal.Muted); lblRotor.TextWrapping = TextWrapping.NoWrap; lblRotor.TextTrimming = TextTrimming.CharacterEllipsis;
            lblOverlap = new TextBlock { FontSize = 11, FontWeight = FontWeight.Bold, Foreground = Pal.B(Pal.Rgb(255, 255, 255)), TextTrimming = TextTrimming.CharacterEllipsis };
            overlap = new Border { Background = Pal.B(Pal.Orange), CornerRadius = new CornerRadius(8), Padding = new Thickness(7, 1), Child = lblOverlap, IsVisible = false, HorizontalAlignment = HorizontalAlignment.Left };
            txtAz = U.Box("", 62, "az°");
            txtAz.KeyDown += (_, e) => { if (e.Key == Key.Enter) GoTyped(); };
            var vai = U.Pill("Vai", GoTyped, true);
            var stop = U.Pill("STOP", M.StopRotor, false, Pal.Red);
            var minus = U.Pill("−10", () => M.Nudge(-10)); var plus = U.Pill("+10", () => M.Nudge(10));
            cbAnt = new ComboBox { ItemsSource = S.Antennas.Select(a => a.Name).ToList(), SelectedIndex = S.ActiveAntenna, FontSize = 12, MinHeight = 24 };
            cbAnt.SelectionChanged += (_, _) => { if (!_filling && cbAnt.SelectedIndex >= 0) M.SetActiveAntenna(cbAnt.SelectedIndex); };

            // zone
            Zones.Set = S.ZoneSet;
            string cont = M.Continent;
            var zones = Zones.Home(cont, S.ZonesShown).Concat(Zones.Dx(cont, S.ZonesShown)).ToList();
            Locator.TryParse(S.Locator, out var me);
            var wp = new WrapPanel { ClipToBounds = true };
            foreach (var z in zones)
            {
                var zz = z;
                var b = U.Pill($"{z.Prefix} {Geo.Azimuth(me, z.Pos):0}°", () => M.GoZone(zz), false, null, $"{z.City} · {Geo.DistKm(me, z.Pos):0} km");
                b.FontSize = 11.5; b.Padding = new Thickness(8, 1); b.Margin = new Thickness(0, 0, 4, 4); b.MinHeight = 23;
                if (Vertical) b.Width = 84;
                wp.Children.Add(b);
            }
            var others = Zones.Others(cont, S.ZonesShown);
            cbOther = new ComboBox { ItemsSource = others, PlaceholderText = L.T("Altre zone…"), FontSize = 11.5, MaxDropDownHeight = 400, IsVisible = others.Count > 0, MinHeight = 23 };
            cbOther.SelectionChanged += (_, _) => { if (cbOther.SelectedItem is Zone z) { M.GoZone(z); cbOther.SelectedItem = null; } };

            // inseguimento
            cbMode = new ComboBox { ItemsSource = M.TrackModes, SelectedItem = M.TrackMode, FontSize = 12, MinHeight = 24, Width = 110, ItemTemplate = U.TrTemplate };
            cbMode.SelectionChanged += (_, _) => { if (!_filling) { M.SetTrackMode(cbMode.SelectedItem as string ?? "Nessuno"); FillObj(); } };
            cbObj = new ComboBox { FontSize = 11.5, MinHeight = 23, MaxDropDownHeight = 400, IsVisible = false };
            cbObj.SelectionChanged += (_, _) => { if (!_filling && cbObj.SelectedItem != null) M.TrackObject = cbObj.SelectedItem; };
            chkTrack = U.Check("insegui", M.TrackOn, v => { if (!_filling) M.SetTrackOn(v); });
            lblTrack = U.Lbl("", 11, false, Pal.Muted); lblTrack.TextWrapping = TextWrapping.NoWrap; lblTrack.TextTrimming = TextTrimming.CharacterEllipsis;
            lblRemote = U.Lbl("", 11, false, Pal.Muted); lblRemote.TextWrapping = TextWrapping.NoWrap; lblRemote.TextTrimming = TextTrimming.CharacterEllipsis;
            FillObj();

            // relè
            relayBtns.Clear();
            var relWrap = new WrapPanel();
            if (S.ModRelays)
                for (int i = 1; i <= M.RelayCount; i++)
                {
                    int ch = i;
                    var b = new Button { Content = ch.ToString(), Width = 25, Height = 22, Padding = new Thickness(0), FontSize = 11, Margin = new Thickness(0, 0, 2, 3), CornerRadius = new CornerRadius(5), HorizontalContentAlignment = HorizontalAlignment.Center };
                    b.Click += (_, _) => M.ToggleRelay(ch);
                    ToolTip.SetTip(b, S.Relay.Relays[ch - 1].Name);
                    relayBtns.Add(b); relWrap.Children.Add(b);
                }
            lblRelay = U.Lbl("", 10.5, true, Pal.Muted); lblRelay.TextWrapping = TextWrapping.NoWrap; lblRelay.TextTrimming = TextTrimming.CharacterEllipsis;
            var bHelp = U.Pill("?", () => HelpWindow.Open(S, this), true, null, "Aiuto (F1)");
            KeyDown += (_, e) => { if (e.Key == Key.F1) HelpWindow.Open(S, this); };

            var bMap = U.Pill("Mappa", () => M.ShowMapWindow(true), false, null, "Apre la finestra con la mappa grande");
            var bTurn = U.Pill(Vertical ? "Orizz." : "Verticale", () => Switch(Vertical ? "orizzontale" : "verticale"), false, null, "Striscia orizzontale o verticale");
            var bSet = U.Pill(Vertical ? "Imp." : "Impostazioni", M.OpenSettings);
            var bClose = U.Pill("×", () => M.Quit(), false, null, "Chiude YA-ROT");
            var bEdge = U.Pill("⇅", () =>
            {
                if (Vertical) S.StripEdgeV = S.StripEdgeV == "sinistra" ? "destra" : "sinistra";
                else { S.StripEdgeH = S.StripEdgeH == "alto" ? "basso" : "alto"; S.StripYPx = -1; }
                M.S.Save(); Rebuild(); Dock();
            }, false, null, "Sposta la striscia sull'altro bordo dello schermo");

            Control content;
            if (Vertical)
            {
                dial.Height = 180;
                var head = new Border
                {
                    Background = Pal.B(Pal.Track), Padding = new Thickness(8, 4),
                    Child = new DockPanel { Children = { DockRight(U.Row(bHelp, bEdge, bClose)), new TextBlock { Text = "YA-ROT" + Instance.Tag, FontWeight = FontWeight.Bold, FontSize = 13, Foreground = Pal.B(Pal.BarFore), VerticalAlignment = VerticalAlignment.Center } } }
                };
                head.PointerPressed += (_, e) => { if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) BeginMoveDrag(e); };
                var body = new StackPanel { Spacing = 5, Margin = new Thickness(8, 6) };
                body.Children.Add(dial);
                body.Children.Add(lblAz); body.Children.Add(lblTarget); body.Children.Add(overlap);
                body.Children.Add(U.Row(txtAz, vai));
                body.Children.Add(U.Row(stop, minus, plus));
                body.Children.Add(U.Lbl("Punta con", 11, true, Pal.Muted)); body.Children.Add(cbAnt);
                body.Children.Add(U.Lbl("Zone", 11, true, Pal.Muted)); body.Children.Add(wp); body.Children.Add(cbOther);
                if (S.ModRelays) { body.Children.Add(U.Lbl("Relè", 11, true, Pal.Muted)); body.Children.Add(relWrap); body.Children.Add(lblRelay); }
                body.Children.Add(U.Lbl("Inseguimento", 11, true, Pal.Muted));
                body.Children.Add(U.Row(cbMode, chkTrack)); body.Children.Add(cbObj); body.Children.Add(lblTrack); body.Children.Add(lblRemote);
                body.Children.Add(lblRotor);
                cbAnt.Width = 182; cbOther.Width = 182; cbObj.Width = 182;
                var foot = U.Row(bMap, bTurn, bSet); foot.Margin = new Thickness(8, 4);
                var dp = new DockPanel();
                DockPanel.SetDock(head, Avalonia.Controls.Dock.Top); dp.Children.Add(head);
                DockPanel.SetDock(foot, Avalonia.Controls.Dock.Bottom); dp.Children.Add(foot);
                dp.Children.Add(new ScrollViewer { Content = body, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled });
                content = new Border { BorderBrush = Pal.B(Pal.Track), BorderThickness = new Thickness(3, 0, 0, 0), Child = dp };
            }
            else
            {
                double dh = StripH - 8;
                dial.Width = dh; dial.Height = dh; dial.Margin = new Thickness(4);
                string c0 = ((int)StripH).ToString();
                var g = new Grid { ColumnDefinitions = new ColumnDefinitions(S.ModRelays ? c0 + ",150,195,*,232,215" : c0 + ",150,195,*,0,215"), Margin = new Thickness(0, 0, 4, 0), MinWidth = S.ModRelays ? 1260 : 1030, Background = Brushes.Transparent };
                void Col(Control c, int i, bool sep = false)
                {
                    Grid.SetColumn(c, i);
                    if (sep) { c.Margin = new Thickness(10, 0, 0, 0); }
                    g.Children.Add(c);
                }
                Col(dial, 0);
                var c1 = new StackPanel { Spacing = 1, Margin = new Thickness(2, 6, 4, 0) };
                c1.Children.Add(lblAz); c1.Children.Add(lblTarget); c1.Children.Add(lblRotor); c1.Children.Add(overlap);
                Col(c1, 1);
                var c2 = new StackPanel { Spacing = 5, Margin = new Thickness(6, 8, 6, 0) };
                c2.Children.Add(U.Row(txtAz, vai)); c2.Children.Add(U.Row(stop, minus, plus)); c2.Children.Add(cbAnt); cbAnt.Width = 180;
                Col(c2, 2);
                var c3 = new DockPanel { Margin = new Thickness(10, 6, 6, 4) };
                var zt = U.Row(U.Lbl("Zone", 11, true, Pal.Muted), cbOther); cbOther.Width = 150;
                DockPanel.SetDock(zt, Avalonia.Controls.Dock.Top); c3.Children.Add(zt);
                wp.MaxHeight = 56; wp.Margin = new Thickness(0, 4, 0, 0);
                c3.Children.Add(wp);
                Col(c3, 3);
                var c4 = new StackPanel { Spacing = 3, Margin = new Thickness(8, 6, 4, 0) };
                c4.Children.Add(U.Lbl("Inseguimento", 11, true, Pal.Muted));
                c4.Children.Add(U.Row(cbMode, chkTrack)); c4.Children.Add(cbObj); cbObj.Width = 200;
                c4.Children.Add(lblTrack); c4.Children.Add(lblRemote);
                if (S.ModRelays)
                {
                    var cr = new StackPanel { Spacing = 2, Margin = new Thickness(8, 6, 4, 0) };
                    cr.Children.Add(U.Lbl("Relè", 11, true, Pal.Muted)); relWrap.MaxWidth = 222; cr.Children.Add(relWrap); cr.Children.Add(lblRelay);
                    Col(cr, 4);
                }
                Col(c4, 5);
                var c5 = new StackPanel { Spacing = 4, Margin = new Thickness(4, 6, 0, 0) };
                bMap.Width = 100; bTurn.Width = 100; bEdge.Width = 30; bClose.Width = 30;
                bEdge.Padding = new Thickness(0, 3); bClose.Padding = new Thickness(0, 3);
                c5.Children.Add(U.Row(bMap, bHelp)); c5.Children.Add(U.Row(bTurn, bEdge)); c5.Children.Add(U.Row(bSet, bClose));
                bSet.Width = 100; bHelp.Width = 30; bHelp.Padding = new Thickness(0, 3);
                // i pulsanti Mappa, ?, Verticale, bordo, Impostazioni e × restano sempre visibili a destra, fuori dallo scorrimento
                var right = new Border { Child = c5, Padding = new Thickness(0, 0, 8, 0), Background = Pal.B(Pal.Back) };
                g.PointerPressed += (_, e) => { if (e.Source == g && e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) BeginMoveDrag(e); };
                // se la striscia è più stretta del contenuto si scorre di lato; maniglie: bordo interno (altezza), destro e sinistro (larghezza)
                var sv = new ScrollViewer { Content = g, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto, VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled };
                // la colonna delle zone si allarga solo fino alla larghezza visibile: sotto il minimo il contenuto scorre di lato
                sv.SizeChanged += (_, e) => g.Width = Math.Max(g.MinWidth, e.NewSize.Width);
                bool top = S.StripEdgeH == "alto";
                var layer = new Grid();
                var main = new DockPanel();
                DockPanel.SetDock(right, Avalonia.Controls.Dock.Right); main.Children.Add(right); main.Children.Add(sv);
                layer.Children.Add(main);
                layer.Children.Add(Grip(new Cursor(StandardCursorType.SizeNorthSouth), top ? WindowEdge.South : WindowEdge.North, double.NaN, 5, HorizontalAlignment.Stretch, top ? VerticalAlignment.Bottom : VerticalAlignment.Top));
                layer.Children.Add(Grip(new Cursor(StandardCursorType.SizeWestEast), WindowEdge.East, 6, double.NaN, HorizontalAlignment.Right, VerticalAlignment.Stretch));
                layer.Children.Add(Grip(new Cursor(StandardCursorType.SizeWestEast), WindowEdge.West, 6, double.NaN, HorizontalAlignment.Left, VerticalAlignment.Stretch));
                content = new Border { BorderBrush = Pal.B(Pal.Track), BorderThickness = new Thickness(0, top ? 0 : 3, 0, top ? 3 : 0), Child = layer, Background = Pal.B(Pal.Back) };
            }
            Content = content;
            OnRefresh();
        }

        static Control DockRight(Control c) { DockPanel.SetDock(c, Avalonia.Controls.Dock.Right); return c; }

        void FillObj()
        {
            _filling = true;
            try
            {
                var items = M.TrackObjects;
                cbObj.IsVisible = items != null;
                if (items != null) { cbObj.ItemsSource = items; cbObj.SelectedItem = M.TrackObject; }
            }
            finally { _filling = false; }
        }

        void GoTyped()
        {
            var a = U.Num(txtAz.Text);
            if (a.HasValue) M.GoTarget(a.Value, null, "a mano");
        }

        // ------------------------------------------------------------ aggiornamento

        public void UpdateNow() => OnRefresh();
        void OnRefresh()
        {
            if (!Dispatcher.UIThread.CheckAccess()) { Dispatcher.UIThread.Post(OnRefresh); return; }
            if (lblAz == null) return;
            var rot = M.Rot;
            var aaz = M.AntennaAz ?? (MainWindow.Screenshots ? 40 : null);
            lblAz.Text = aaz.HasValue ? $"{aaz.Value:0.0}°" : "---°";
            var tgt = M.CommandedAntennaAz;
            lblTarget.Text = tgt.HasValue ? $"→ {tgt.Value:0.0}°" + (S.Antenna.Offset != 0 && rot.GeoAz.HasValue ? $" · rotore {rot.GeoAz.Value:0}°" : "") : "";
            var (min, max, _, _) = rot.Range;
            lblRotor.Text = rot.Connected ? $"{rot.RotorName} · {min:0}…{max:0}°" + (rot.Error != "" ? " · " + rot.Error : "") : L.T("rotore scollegato") + (rot.Error != "" ? " · " + rot.Error : "");
            lblRotor.Foreground = Pal.B(rot.Error != "" ? Pal.Red : rot.Connected ? Pal.Green : Pal.Muted);
            string alert = M.AlertText;
            overlap.IsVisible = alert != "";
            lblOverlap.Text = rot.InOverlap ? $"OVERLAP {(rot.RotorAz ?? rot.CommandedRotorAz ?? 0):0}°" + (alert.Contains('\n') ? " · " + alert.Split('\n')[1] : "") : alert;
            overlap.Background = Pal.B(rot.InOverlap ? Pal.Orange : Pal.Red);
            ToolTip.SetTip(overlap, alert);
            dial.Heading = rot.GeoAz ?? (MainWindow.Screenshots ? 40 : null); dial.TargetAz = tgt ?? (MainWindow.Screenshots ? 302 : null); dial.Overlap = rot.InOverlap;
            dial.InvalidateVisual();
            _filling = true;
            try
            {
                if (cbAnt.SelectedIndex != S.ActiveAntenna) cbAnt.SelectedIndex = S.ActiveAntenna;
                if ((cbMode.SelectedItem as string) != M.TrackMode) { cbMode.SelectedItem = M.TrackMode; }
                if (chkTrack.IsChecked != M.TrackOn) chkTrack.IsChecked = M.TrackOn;
            }
            finally { _filling = false; }
            if (cbObj.IsVisible != (M.TrackObjects != null)) FillObj();
            string tt = M.TrackText;
            lblTrack.Text = tt.Split('\n')[0];
            ToolTip.SetTip(lblTrack, tt);
            lblRemote.Text = M.RemoteText;
            if (M.Relays != null)
            {
                for (int i = 0; i < relayBtns.Count; i++) MainWindow.PaintRelay(relayBtns[i], M.Relays.State[i]);
                lblRelay.Text = M.TxBlocked ? L.T("TX bloccata: il rotore gira") : M.RelayStatus;
                lblRelay.Foreground = Pal.B(M.TxBlocked ? Pal.Red : M.Relays.Online ? Pal.Green : Pal.Muted);
            }
        }
    }
}
