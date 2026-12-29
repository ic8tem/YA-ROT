using System.Globalization;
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

        double StripVW => Math.Max(150, Math.Min(400, S.StripVWPx <= 0 ? 200 : S.StripVWPx));
        double StripH => Math.Max(80, Math.Min(260, S.StripHPx <= 0 ? 108 : S.StripHPx));
        bool _docking;
        readonly DispatcherTimer _settle = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(700) };

        public StripWindow(MainWindow m)
        {
            M = m;
            Title = "YA-ROT" + Instance.Tag;
            Icon = m.Icon;
            Topmost = true;
            Opacity = Math.Clamp(S.StripOpacity, 40, 100) / 100.0;   // 0.7.6: fascia semitrasparente
            // niente cornice e niente bordo di ridimensionamento di Windows (che sporgeva oltre l'area utile e finiva sotto la
            // barra delle applicazioni): le maniglie sui bordi ridimensionano a mano
            CanResize = false;
            SystemDecorations = SystemDecorations.None;
            ShowInTaskbar = true;
            Background = Pal.B(Pal.Back);
            Rebuild();
            PropertyChanged += (_, e) => { if (e.Property == WindowStateProperty && e.OldValue is WindowState.Minimized && WindowState != WindowState.Minimized) M.RestoreAll(this); };
            // tasto destro sulla striscia: le stesse azioni dei pulsanti, compresa l'uscita
            MenuItem Mi(string t, Action a) { var mi = new MenuItem { Header = L.T(t) }; mi.Click += (_, _) => a(); return mi; }
            ContextMenu = new ContextMenu { ItemsSource = new object[] {
                Mi("Mappa", () => M.ShowMapWindow(Side)), Mi("Impostazioni", M.OpenSettings), Mi("Aiuto", () => HelpWindow.Open(S, this)),
                Mi("Misure di serie della striscia", ResetSize), Mi("Beacon", () => BeaconWindow.Open(M)), Mi("Taratura del rotore", () => CalibrationWindow.Open(M)), Mi("Parametri Prosistel", () => ProsistelWindow.Open(M)), Mi("Rosa grande", () => BigRoseWindow.Open(M)), Mi("Tema notte", M.ToggleNight),
                Mi("Apri il file di log", DiagLog.Open), new Separator(), Mi("Chiudi YA-ROT", M.Quit) } };
            // posizionamento all'apertura e di nuovo dopo un attimo: Windows aggiorna la scala quando la finestra arriva sul monitor
            Opened += async (_, _) => { Dock(); await Task.Delay(700); Dock(); };
            // dopo uno spostamento o un ridimensionamento a mano si salvano misure e posizione, poi si riaggancia al bordo
            _settle.Tick += (_, _) => { _settle.Stop(); Settle(); };
            PositionChanged += (_, _) => { if (!_docking) { _settle.Stop(); _settle.Start(); } };
            SizeChanged += (_, _) => { if (!_docking) { _settle.Stop(); _settle.Start(); } };
            Closed += (_, _) => _settle.Stop();
            m.Refreshed += OnRefresh;
            Closed += (_, _) => m.Refreshed -= OnRefresh;
        }

        bool Vertical => S.View == "verticale" || (S.View == "mappa" && M.SideKind == "verticale");
        public bool IsVertical => Vertical;
        /// <summary>Finestra a lato aperta insieme alla mappa (0.7.0).</summary>
        Button bConn, bFollow, bTrack;
        public bool Side => S.View == "mappa" && M.SideKind != "";

        /// <summary>
        /// Pixel fisici per unità di Avalonia DI QUESTA finestra. Su Windows con monitor 4K e ridimensionamento al 150-200% la scala
        /// dello schermo e quella della finestra possono differire finché la finestra non è sul monitor: usare quella sbagliata
        /// faceva uscire la striscia dallo schermo (a destra e sotto la barra delle applicazioni). Si usa la scala della finestra.
        /// </summary>
        double Scale(Avalonia.Platform.Screen scr)
        {
            double d = DesktopScaling, r = RenderScaling;
            double k = d > 0.1 ? d : r > 0.1 ? r : scr.Scaling;
            if (Math.Abs(k - scr.Scaling) > 0.01) DiagLog.Write("striscia", $"scala finestra {k:0.##} ≠ scala schermo {scr.Scaling:0.##}: uso quella della finestra");
            return k;
        }

        /// <summary>Dopo il posizionamento: se la finestra (cornice compresa) esce dall'area utile, la si rimette dentro.</summary>
        void KeepInside()
        {
            var scr = Screens.ScreenFromVisual(this) ?? Screens.Primary;
            if (scr == null) return;
            var wa = scr.WorkingArea; double k = Scale(scr);
            var fs = FrameSize ?? Bounds.Size;
            int w = (int)Math.Ceiling(fs.Width * k), h = (int)Math.Ceiling(fs.Height * k);
            int x = Position.X, y = Position.Y;
            bool fix = false;
            if (w > wa.Width) { Width = Math.Max(150, wa.Width / k - (fs.Width - Bounds.Width)); w = wa.Width; fix = true; }
            if (h > wa.Height) { Height = Math.Max(80, wa.Height / k - (fs.Height - Bounds.Height)); h = wa.Height; fix = true; }
            if (x + w > wa.Right) { x = wa.Right - w; fix = true; }
            if (y + h > wa.Bottom) { y = wa.Bottom - h; fix = true; }
            if (x < wa.X) { x = wa.X; fix = true; }
            if (y < wa.Y) { y = wa.Y; fix = true; }
            if (fix)
            {
                _docking = true;
                Position = new PixelPoint(x, y);
                Dispatcher.UIThread.Post(() => _docking = false, DispatcherPriority.Background);
                DiagLog.Write("striscia", $"rimessa dentro l'area utile {wa}: {Bounds.Width:0}×{Bounds.Height:0} in {Position}");
            }
        }

        void Dock()
        {
            var scr = Screens.ScreenFromVisual(this) ?? Screens.Primary;
            if (scr == null) return;
            var wa = scr.WorkingArea; double k = Scale(scr);
            Dispatcher.UIThread.Post(() =>
            {
                KeepInside();
                DiagLog.Write("striscia", $"{(Vertical ? "verticale" : "orizzontale")} · area utile {wa} · scala {k:0.##} (schermo {scr.Scaling:0.##}) · finestra {Bounds.Width:0}×{Bounds.Height:0} in {Position} · cornice {FrameSize}");
            }, DispatcherPriority.Background);
            if (Vertical)
            {
                _docking = true;
                try
                {
                    double fullH = wa.Height / k;
                    double h = S.StripVHPx >= 300 ? Math.Min(S.StripVHPx, fullH) : fullH;
                    Width = StripVW; Height = h;
                    int wp = (int)Math.Round(StripVW * k), hp = (int)Math.Round(h * k);
                    int off = (Instance.N - 1) * wp;   // le altre istanze si affiancano
                    int x = S.StripVXPx >= 0 ? wa.X + S.StripVXPx : S.StripEdgeV == "sinistra" ? wa.X + off : wa.Right - wp - off;
                    x = Math.Max(wa.X, Math.Min(wa.Right - wp, x));
                    int y = hp < wa.Height && S.StripVYPx >= 0 ? Math.Max(wa.Y, Math.Min(wa.Bottom - hp, wa.Y + S.StripVYPx)) : wa.Y;
                    Position = new PixelPoint(x, y);
                }
                finally { Dispatcher.UIThread.Post(() => _docking = false, DispatcherPriority.Background); }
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
            if (Vertical) { SettleV(); return; }
            if (MainWindow.Screenshots || Bounds.Width < 200 || Bounds.Height < 40) return;
            var scr = Screens.ScreenFromVisual(this) ?? Screens.Primary;
            if (scr == null) return;
            var wa = scr.WorkingArea; double k = Scale(scr);
            double full = wa.Width / k;
            int h = (int)Math.Round(Math.Max(80, Math.Min(260, Bounds.Height)));
            int w = (int)Math.Round(Bounds.Width);
            bool rebuild = Math.Abs(h - StripH) > 2;
            int hp = (int)Math.Round(h * k);
            S.StripHPx = h;
            S.StripWPx = w >= full - 4 ? 0 : Math.Max(300, w);
            S.StripXPx = S.StripWPx == 0 ? -1 : Math.Max(0, Position.X - wa.X);
            // vicino al bordo alto o basso (entro 40 px) si aggancia, altrimenti resta dove l'hai lasciata
            int snap = S.StripFloat ? -1 : (int)Math.Round(40 * k);   // mobile: nessun aggancio ai bordi
            if (S.StripFloat) { S.StripYPx = Math.Max(0, Position.Y - wa.Y); if (S.StripWPx > 0) S.StripXPx = Math.Max(0, Position.X - wa.X); }
            else if (Position.Y - wa.Y <= snap) { S.StripEdgeH = "alto"; S.StripYPx = -1; }
            else if (wa.Bottom - (Position.Y + hp) <= snap) { S.StripEdgeH = "basso"; S.StripYPx = -1; }
            else S.StripYPx = Position.Y - wa.Y;
            M.S.Save();
            if (rebuild) Rebuild();
            Dock();
        }

        /// <summary>Striscia verticale: larghezza (150…400 px), altezza (tutto lo schermo se arriva ai bordi), posizione libera o agganciata a destra/sinistra.</summary>
        void SettleV()
        {
            if (MainWindow.Screenshots || Bounds.Width < 100 || Bounds.Height < 200) return;
            var scr = Screens.ScreenFromVisual(this) ?? Screens.Primary;
            if (scr == null) return;
            var wa = scr.WorkingArea; double k = Scale(scr);
            double fullH = wa.Height / k;
            int w = (int)Math.Round(Math.Max(150, Math.Min(400, Bounds.Width)));
            int h = (int)Math.Round(Bounds.Height);
            bool rebuild = Math.Abs(w - StripVW) > 2;
            int wp = (int)Math.Round(w * k);
            S.StripVWPx = w;
            S.StripVHPx = h >= fullH - 4 ? 0 : Math.Max(300, h);
            S.StripVYPx = S.StripVHPx == 0 ? -1 : Math.Max(0, Position.Y - wa.Y);
            int snap = S.StripFloat ? -1 : (int)Math.Round(40 * k);
            if (S.StripFloat) { S.StripVXPx = Math.Max(0, Position.X - wa.X); if (S.StripVHPx > 0) S.StripVYPx = Math.Max(0, Position.Y - wa.Y); }
            else if (Position.X - wa.X <= snap) { S.StripEdgeV = "sinistra"; S.StripVXPx = -1; }
            else if (wa.Right - (Position.X + wp) <= snap) { S.StripEdgeV = "destra"; S.StripVXPx = -1; }
            else S.StripVXPx = Position.X - wa.X;
            M.S.Save();
            if (rebuild) Rebuild();
            Dock();
        }

        /// <summary>Torna alle misure di serie della striscia in uso.</summary>
        public void ResetSize()
        {
            if (Vertical) { S.StripVWPx = 200; S.StripVHPx = 0; S.StripVXPx = -1; S.StripVYPx = -1; }
            else { S.StripHPx = 108; S.StripWPx = 0; S.StripXPx = -1; S.StripYPx = -1; }
            M.S.Save(); Rebuild(); Dock();
        }

        Control Grip(Cursor cur, WindowEdge edge, double w, double h, HorizontalAlignment ha, VerticalAlignment va)
        {
            if (S.StripFloat) return new Border { Width = 0, Height = 0, IsVisible = false };   // mobile: stessa misura, niente maniglie
            var b = new Border { Width = w, Height = h, HorizontalAlignment = ha, VerticalAlignment = va, Background = Brushes.Transparent, Cursor = cur };
            ToolTip.SetTip(b, L.T("Trascina per cambiare la misura; doppio clic per tornare alla misura di serie"));
            PixelPoint start = default; PixelPoint pos0 = default; Size size0 = default; bool drag = false;
            b.PointerPressed += (_, e) =>
            {
                if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
                if (e.ClickCount >= 2) { ResetSize(); return; }
                start = this.PointToScreen(e.GetPosition(this)); pos0 = Position; size0 = Bounds.Size; drag = true;
                e.Pointer.Capture(b); e.Handled = true;
            };
            b.PointerMoved += (_, e) =>
            {
                if (!drag) return;
                var now = this.PointToScreen(e.GetPosition(this));
                double k = RenderScaling > 0 ? RenderScaling : 1;
                double dx = (now.X - start.X) / k, dy = (now.Y - start.Y) / k;
                _docking = true;
                switch (edge)
                {
                    case WindowEdge.East: Width = Math.Max(150, size0.Width + dx); break;
                    case WindowEdge.West: Width = Math.Max(150, size0.Width - dx); Position = new PixelPoint(pos0.X + (int)Math.Round((size0.Width - Width) * k), pos0.Y); break;
                    case WindowEdge.South: Height = Math.Max(80, size0.Height + dy); break;
                    case WindowEdge.North: Height = Math.Max(80, size0.Height - dy); Position = new PixelPoint(pos0.X, pos0.Y + (int)Math.Round((size0.Height - Height) * k)); break;
                }
            };
            b.PointerReleased += (_, e) =>
            {
                if (!drag) return;
                drag = false; e.Pointer.Capture(null);
                _docking = false;
                DiagLog.Write("striscia", $"misura cambiata a mano: {Bounds.Width:0}×{Bounds.Height:0} in {Position}");
                Settle();
            };
            return b;
        }

        public void TestClick() => MainWindow.TestClick(this);

        public void CloseForSwitch() { Switching = true; Close(); }

        public void Redock() { Rebuild(); Dock(); }

        void Switch(string view)
        {
            if (Side) M.SetSideKind(view); else S.View = view;
            S.Save();
            Rebuild();
            Dock();
        }

        // ------------------------------------------------------------ costruzione

        public void Rebuild()
        {
            Background = Pal.B(Pal.Back);
            dial = new AzDial { S = S, Data = M.Data };
            dial.Clicked += az => { M.AskNext = true; M.GoTarget(az, null, "orologio"); };
            lblAz = new TextBlock { Text = "---°", FontSize = Vertical ? 28 : 30, FontWeight = FontWeight.Bold, Foreground = Pal.B(Pal.Accent) };
            lblTarget = U.Lbl("", 11.5, false, Pal.Muted); lblTarget.TextWrapping = TextWrapping.NoWrap; lblTarget.TextTrimming = TextTrimming.CharacterEllipsis;
            lblRotor = U.Lbl("", 11, false, Pal.Muted); lblRotor.TextWrapping = TextWrapping.NoWrap; lblRotor.TextTrimming = TextTrimming.CharacterEllipsis;
            lblOverlap = new TextBlock { FontSize = 11, FontWeight = FontWeight.Bold, Foreground = Pal.B(Pal.Rgb(255, 255, 255)), TextTrimming = TextTrimming.CharacterEllipsis };
            overlap = new Border { Background = Pal.B(Pal.Orange), CornerRadius = new CornerRadius(8), Padding = new Thickness(7, 1), Child = lblOverlap, IsVisible = false, HorizontalAlignment = HorizontalAlignment.Left };
            txtAz = U.Box("", 62, "az°");
            txtAz.KeyDown += (_, e) => { if (e.Key == Key.Enter) GoTyped(); };
            var vai = U.Pill("Vai", GoTyped, true);
            var stop = U.Pill("STOP", M.StopRotor, false, Pal.Red);
            // 1.1: passi di 1, 2, 5 e 10 gradi
            var nudges = MainWindow.NudgeRow(M.Nudge, 3);
            // 1.0.8 (IZ7NLJ): inseguimento ben visibile: targa blu (clic = ferma); spento, «☾ Luna» lo avvia
            bTrack = U.Pill("☾", () => { M.QuickTrack(); OnRefresh(); }, false, null, "Insegui la Luna (o l'oggetto scelto) · clic di nuovo per fermare");
            bTrack.HorizontalAlignment = HorizontalAlignment.Stretch;
            var moonWin = new MenuItem { Header = L.T("☾ Finestra Luna") };
            moonWin.Click += (_, _) => MoonWindow.Toggle(M);
            bTrack.ContextMenu = new ContextMenu { ItemsSource = new[] { moonWin } };
            cbAnt = new ComboBox { ItemsSource = S.Antennas.Select(a => a.Name).ToList(), SelectedIndex = S.ActiveAntenna, FontSize = 12, MinHeight = 24 };
            cbAnt.SelectionChanged += (_, _) => { if (!_filling && cbAnt.SelectedIndex >= 0) M.SetActiveAntenna(cbAnt.SelectedIndex); };

            // zone
            Zones.Set = S.ZoneSet;
            string cont = M.Continent;
            var zones = Zones.Home(cont, S.ZonesShown).Concat(Zones.Dx(cont, S.ZonesShown)).ToList();
            Locator.TryParse(S.Locator, out var me);
            var wp = new WrapPanel { ClipToBounds = true };
            Button Small(string t, Action a, bool on, string tip)
            {
                var b = U.AimPill(t, a, on, null, tip);
                b.FontSize = 11.5; b.Padding = new Thickness(8, 1); b.Margin = new Thickness(0, 0, 4, 4); b.MinHeight = 23;
                if (Vertical) b.Width = Math.Floor((StripVW - 18) / 2) - 4;
                return b;
            }
            bool beaconMode = S.StripPanel == "beacon", cityMode = S.StripPanel == "citta" && S.CitiesShow;
            // 1.2.1 (IC8TEM 29/12/2026): linguetta «Relè»: i pulsanti dei relè (KMTronic, Modbus) al posto di tutte le altre pillole
            bool relayMode = S.StripPanel == "rele" && S.ModRelays;
            // 6 pulsanti di puntamento a scelta, sempre per primi
            for (int i = 0; i < (relayMode ? 0 : 6); i++)
            {
                var pb = M.PresetPill(i, true);
                pb.FontSize = 11.5; pb.Padding = new Thickness(8, 1); pb.Margin = new Thickness(0, 0, 4, 4); pb.MinHeight = 23;
                if (Vertical) pb.Width = Math.Floor((StripVW - 18) / 2) - 4;
                wp.Children.Add(pb);
            }
            // memorie personali (prima di tutto)
            if (!beaconMode && !relayMode)
                for (int i = 0; i < S.Memories.Count; i++)
                {
                    var m = S.Memories[i]; var maz = M.MemoryAz(m);
                    var mb = M.MemoryPill(m, i, "★" + m.Name + (maz.HasValue ? $" {maz.Value:0}°" : ""));
                    mb.FontSize = 11.5; mb.Padding = new Thickness(8, 1); mb.Margin = new Thickness(0, 0, 4, 4); mb.MinHeight = 23;
                    if (Vertical) mb.Width = Math.Floor((StripVW - 18) / 2) - 4;
                    wp.Children.Add(mb);
                }
            // beacon raggiungibili al posto delle zone
            if (beaconMode)
            {
                if (Beacons.All.Count == 0) Beacons.LoadLocal();
                foreach (var bc in BeaconWindow.Filtered(S).Take(40))
                {
                    var b2 = bc;
                    string band = bc.MHz >= 1000 ? (bc.MHz >= 10000 ? (bc.MHz / 1000).ToString("0", CultureInfo.InvariantCulture) + "G" : (bc.MHz / 1000).ToString("0.#", CultureInfo.InvariantCulture) + "G") : bc.Band;
                    wp.Children.Add(Small($"{bc.Call.Split('/')[0]} {band} {bc.Az:0}°", () => M.GoTarget(b2.Az, null, $"{b2.Call} {b2.MHz.ToString("0.###", CultureInfo.InvariantCulture)} MHz"), false,
                        $"{bc.MHz.ToString("0.000", CultureInfo.InvariantCulture)} MHz · {bc.Locator} · {bc.Km:0} km · {bc.Az:0.0}°"));
                }
                if (wp.Children.Count == 0) wp.Children.Add(U.Lbl("Nessun beacon: apri «Beacon» per scaricare l'elenco o cambiare i filtri", 11, false, Pal.Muted));
            }
            // città della propria nazione al posto delle zone
            if (cityMode)
            {
                foreach (var c in Cities.ForStation(S, me))
                {
                    var cc = c;
                    string why = M.CityBlocked(c, me);
                    var cb = Small($"{Cities.Label(S, c)} {Geo.Azimuth(me, c.Pos):0}°", () => M.GoCity(cc), false, c.Name + " · " + Cities.Tip(c, me) + (why != "" ? " · ⚠ " + why : ""));
                    if (why != "") cb.Opacity = 0.4;
                    wp.Children.Add(cb);
                }
                if (wp.Children.Count == 0) wp.Children.Add(U.Lbl(Cities.Status != "" ? Cities.Status : "Nessuna città: attivale in Impostazioni › Zone", 11, false, Pal.Muted));
            }
            foreach (var z in beaconMode || cityMode || relayMode ? new List<Zone>() : zones)
            {
                var zz = z;
                var b = U.AimPill($"{z.Prefix} {Geo.Azimuth(me, z.Pos):0}°", () => M.GoZone(zz), false, null, $"{z.City} · {Geo.DistKm(me, z.Pos):0} km");
                b.FontSize = 11.5; b.Padding = new Thickness(8, 1); b.Margin = new Thickness(0, 0, 4, 4); b.MinHeight = 23;
                if (Vertical) b.Width = Math.Floor((StripVW - 18) / 2) - 4;
                wp.Children.Add(b);
            }
            var others = Zones.Others(cont, S.ZonesShown);
            // 1.0.5: con le città, la tendina offre le altre città del criterio scelto
            var otherCities = cityMode ? Cities.Others(S, me) : new List<CityPick>();
            cbOther = cityMode
                ? new ComboBox { ItemsSource = otherCities, PlaceholderText = L.T("Altre città…"), FontSize = 11.5, MaxDropDownHeight = 400, IsVisible = otherCities.Count > 0, MinHeight = 23 }
                : new ComboBox { ItemsSource = others, PlaceholderText = L.T("Altre zone…"), FontSize = 11.5, MaxDropDownHeight = 400, IsVisible = others.Count > 0 && !beaconMode && !relayMode, MinHeight = 23 };
            // interruttore Zone / Beacon e apertura della finestra dei beacon
            // 1.2.1 (IC8TEM 29/12/2026): con la fascia stretta le linguette non entravano: una sola pillola con il nome di
            // quello che si vede (Zone, Città, Beacon, Relè) apre la tendina per scegliere
            string cur = relayMode ? "Relè" : beaconMode ? "Beacon" : cityMode ? "Città" : "Zone";
            var pick = Small2(L.T(cur) + " ▾", () => { }, true);
            ToolTip.SetTip(pick, L.T("Cosa mostrare nei pulsanti: zone, città, beacon o relè"));
            MenuItem Pm(string t, string key, bool on)
            {
                var mi = new MenuItem { Header = (on ? "● " : "    ") + L.T(t) };
                mi.Click += (_, _) => { S.StripPanel = key; S.Save(); Rebuild(); };
                return mi;
            }
            var items = new List<object> { Pm("Zone", "zone", cur == "Zone") };
            if (S.CitiesShow) items.Add(Pm("Città", "citta", cur == "Città"));
            items.Add(Pm("Beacon", "beacon", cur == "Beacon"));
            if (S.ModRelays) items.Add(Pm("Relè", "rele", cur == "Relè"));
            items.Add(new Separator());
            var miBw = new MenuItem { Header = L.T("Finestra dei beacon (B)") }; miBw.Click += (_, _) => BeaconWindow.Open(M); items.Add(miBw);
            pick.ContextMenu = new ContextMenu { ItemsSource = items };
            pick.Click += (_, _) => pick.ContextMenu?.Open(pick);
            panelSwitch = U.Row(pick, Small2("★+", () => M.AddMemory(this), false));
            panelSwitch.Spacing = 3;
            cbOther.SelectionChanged += (_, _) =>
            {
                if (cbOther.SelectedItem is Zone z) { M.GoZone(z); cbOther.SelectedItem = null; }
                else if (cbOther.SelectedItem is CityPick x) { M.GoCity(x.City); cbOther.SelectedItem = null; }
            };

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
            if (relayMode)
            {
                // pulsanti grandi con il nome del relè, verdi quando è acceso; un clic lo accende o lo spegne
                for (int i = 1; i <= M.RelayCount; i++)
                {
                    int ch = i;
                    string nm = (S.Relay.Relays.Count >= ch ? S.Relay.Relays[ch - 1].Name : "").Trim();
                    var b = Small(nm != "" ? $"{ch} · {nm}" : L.F("Relè {0}", ch), () => M.ToggleRelay(ch), false, L.F("Relè {0}: un clic lo accende o lo spegne", ch) + (nm != "" ? " · " + nm : ""));
                    b.HorizontalContentAlignment = HorizontalAlignment.Left;
                    relayBtns.Add(b); wp.Children.Add(b);
                }
                if (M.RelayCount == 0) wp.Children.Add(U.Lbl("Nessun relè: configurali in Impostazioni › Relè", 11, false, Pal.Muted));
            }
            else if (S.ModRelays)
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
            KeyDown += (_, e) => M.HandleKey(e, this);

            var bMap = U.Pill("Mappa", () => M.ShowMapWindow(true), false, null, "Apre la finestra con la mappa grande");
            // 1.0.2 (IC8TEM 15/12/2026): Collega / Scollega anche sulla striscia; con il rotore spento YA-ROT aspetta e riprova
            // 1.0.4 (IC8TEM 16/12/2026): un clic per passare da «segue i programmi FT8» a «manuale» (anche tasto F)
            bFollow = U.Pill("FT8", () => { if (M.PendingReady) M.RunPending(); else M.ToggleFollow(); OnRefresh(); }, false, null, "Verde: l'antenna segue la stazione scelta nei programmi FT8 (WSJT-X, JTDX, MSHV, NBMODES). Grigio: manuale, i programmi aggiornano solo la mappa. Tasto F");
            var noPend = new MenuItem { Header = L.T("No") };
            noPend.Click += (_, _) => { M.ClearPending(); OnRefresh(); };
            bFollow.ContextMenu = new ContextMenu { ItemsSource = new[] { noPend } };
            bConn = U.Pill("Collega", () => { M.ToggleConnect(); OnRefresh(); }, true, null, "Collega o scollega il rotore. Se il rotore è spento YA-ROT resta in attesa e si collega da solo appena lo accendi");
            var bTurn = U.Pill(Vertical ? "Orizz." : "Verticale", () => Switch(Vertical ? "orizzontale" : "verticale"), false, null, "Striscia orizzontale o verticale");
            var bSet = U.Pill(Vertical ? "Imp." : "Impostazioni", M.OpenSettings);
            // 0.7.6: con la mappa aperta la × della fascia chiude solo la fascia; YA-ROT si chiude dalla finestra con la mappa
            var bClose = Side ? U.Pill("×", M.ToggleSideStrip, false, null, "Chiude la fascia (la mappa resta aperta)") : U.Pill("×", () => M.Quit(), false, null, "Chiude YA-ROT");
            // 0.7.5: la striscia non ha la cornice di sistema, quindi ha un suo pulsante per ridurre a icona (anche la mappa, se aperta)
            var bMin = U.Pill("–", M.MinimizeStrip, false, null, "Riduci a icona la striscia (la mappa resta aperta)");
            var bEdge = U.Pill("⇅", () =>
            {
                if (Vertical) { S.StripEdgeV = S.StripEdgeV == "sinistra" ? "destra" : "sinistra"; S.StripVXPx = -1; }
                else { S.StripEdgeH = S.StripEdgeH == "alto" ? "basso" : "alto"; S.StripYPx = -1; }
                M.S.Save(); Rebuild(); Dock();
            }, false, null, "Sposta la striscia sull'altro bordo dello schermo");

            Control content;
            if (Vertical)
            {
                dial.Height = Math.Max(130, StripVW - 24); dial.Width = dial.Height; dial.HorizontalAlignment = HorizontalAlignment.Center;
                wp.Width = StripVW - 18; wp.HorizontalAlignment = HorizontalAlignment.Left;
                var head = new Border
                {
                    Background = Pal.B(Pal.Track), Padding = new Thickness(8, 4),
                    Child = new DockPanel { Children = { DockRight(U.Row(bHelp, bEdge, bMin, bClose)), new TextBlock { Text = "YA-ROT" + Instance.Tag, FontWeight = FontWeight.Bold, FontSize = 13, Foreground = Pal.B(Pal.BarFore), VerticalAlignment = VerticalAlignment.Center } } }
                };
                head.PointerPressed += (_, e) => { if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) BeginMoveDrag(e); };
                var body = new StackPanel { Spacing = 5, Margin = new Thickness(8, 6) };
                body.Children.Add(dial);
                body.Children.Add(lblAz); body.Children.Add(lblTarget); body.Children.Add(overlap);
                body.Children.Add(U.Row(txtAz, vai, stop));
                body.Children.Add(bTrack);
                nudges.MaxWidth = StripVW - 16; body.Children.Add(nudges);
                body.Children.Add(U.Lbl("Punta con", 11, true, Pal.Muted)); body.Children.Add(cbAnt);
                if (M.RotorSelector(StripVW - 90) is Control rsv) body.Children.Add(rsv);
                body.Children.Add(panelSwitch); body.Children.Add(wp); body.Children.Add(cbOther);
                if (S.ModRelays) { body.Children.Add(U.Lbl("Relè", 11, true, Pal.Muted)); if (!relayMode) body.Children.Add(relWrap); body.Children.Add(lblRelay); }
                body.Children.Add(U.Lbl("Inseguimento", 11, true, Pal.Muted));
                body.Children.Add(U.Row(cbMode, chkTrack)); body.Children.Add(cbObj); body.Children.Add(lblTrack); body.Children.Add(lblRemote);
                body.Children.Add(lblRotor);
                cbAnt.Width = StripVW - 18; cbOther.Width = StripVW - 18; cbObj.Width = StripVW - 18; cbMode.Width = StripVW - 100;
                bConn.Width = StripVW - 18 - 74; bFollow.Width = 70;
                var foot = new StackPanel { Spacing = 4, Margin = new Thickness(8, 4), Children = { U.Row(bConn, bFollow), U.Row(bMap, bTurn, bSet) } };
                var dp = new DockPanel();
                DockPanel.SetDock(head, Avalonia.Controls.Dock.Top); dp.Children.Add(head);
                DockPanel.SetDock(foot, Avalonia.Controls.Dock.Bottom); dp.Children.Add(foot);
                dp.Children.Add(new ScrollViewer { Content = body, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled });
                bool leftEdge = S.StripEdgeV == "sinistra" && S.StripVXPx < 0;
                var layerV = new Grid();
                layerV.Children.Add(dp);
                layerV.Children.Add(Grip(new Cursor(StandardCursorType.SizeWestEast), leftEdge ? WindowEdge.East : WindowEdge.West, 5, double.NaN, leftEdge ? HorizontalAlignment.Right : HorizontalAlignment.Left, VerticalAlignment.Stretch));
                layerV.Children.Add(Grip(new Cursor(StandardCursorType.SizeNorthSouth), WindowEdge.South, double.NaN, 5, HorizontalAlignment.Stretch, VerticalAlignment.Bottom));
                content = new Border { BorderBrush = Pal.B(Pal.Track), BorderThickness = leftEdge ? new Thickness(0, 0, 3, 0) : new Thickness(3, 0, 0, 0), Child = layerV };
            }
            else
            {
                double dh = StripH - 8;
                dial.Width = dh; dial.Height = dh; dial.Margin = new Thickness(4);
                string c0 = ((int)StripH).ToString();
                var g = new Grid { ColumnDefinitions = new ColumnDefinitions(S.ModRelays ? c0 + ",150,245,*,232,215" : c0 + ",150,245,*,0,215"), Margin = new Thickness(0, 0, 4, 0), MinWidth = S.ModRelays ? 1310 : 1080, Background = Brushes.Transparent };
                void Col(Control c, int i, bool sep = false)
                {
                    Grid.SetColumn(c, i);
                    if (sep) { c.Margin = new Thickness(10, 0, 0, 0); }
                    g.Children.Add(c);
                }
                Col(dial, 0);
                var c1 = new StackPanel { Spacing = 1, Margin = new Thickness(2, 6, 4, 0) };
                c1.Children.Add(lblAz); c1.Children.Add(lblTarget); c1.Children.Add(lblRotor); c1.Children.Add(overlap); c1.Children.Add(bTrack);
                Col(c1, 1);
                var c2 = new StackPanel { Spacing = 5, Margin = new Thickness(6, 8, 6, 0) };
                c2.Children.Add(U.Row(txtAz, vai, stop)); nudges.MaxWidth = 236; c2.Children.Add(nudges); c2.Children.Add(M.RotorSelector(118) ?? (Control)cbAnt); cbAnt.Width = 180;
                Col(c2, 2);
                var c3 = new DockPanel { Margin = new Thickness(10, 6, 6, 4) };
                var zt = U.Row(panelSwitch, cbOther); cbOther.Width = 150;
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
                bConn.Width = 104; bMap.Width = 64; bTurn.Width = 104; bEdge.Width = 30; bClose.Width = 30; bMin.Width = 30;
                bEdge.Padding = new Thickness(0, 3); bClose.Padding = new Thickness(0, 3); bMin.Padding = new Thickness(0, 3);
                bFollow.Width = 64;
                c5.Children.Add(U.Row(bConn, bMap, bFollow)); c5.Children.Add(U.Row(bTurn, bEdge, bMin)); c5.Children.Add(U.Row(bSet, bHelp, bClose));
                bSet.Width = 104; bHelp.Width = 30; bHelp.Padding = new Thickness(0, 3);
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

        StackPanel panelSwitch;
        static Button Small2(string t, Action a, bool on)
        {
            var b = U.Pill(t, a, on, null, t == "…" ? "Finestra dei beacon (B)" : t == "★+" ? "Nuova memoria: il punto scelto sulla mappa o l'azimut attuale (tasto destro su una memoria per toglierla)" : null);
            b.FontSize = 11; b.Padding = new Thickness(7, 0); b.MinHeight = 20; b.Height = 20;
            return b;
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
            if (a.HasValue) { M.AskNext = true; M.GoTarget(a.Value, null, "a mano"); }
        }

        // ------------------------------------------------------------ aggiornamento

        public void UpdateNow() => OnRefresh();
        public void OnRefresh()
        {
            if (!Dispatcher.UIThread.CheckAccess()) { Dispatcher.UIThread.Post(OnRefresh); return; }
            if (lblAz == null) return;
            var rot = M.Rot;
            var aaz = M.AntennaAz ?? (MainWindow.Screenshots ? 40 : null);
            lblAz.Text = aaz.HasValue ? $"{aaz.Value:0.0}°" : "---°";
            var tgt = M.CommandedAntennaAz;
            lblTarget.Text = tgt.HasValue ? $"→ {tgt.Value:0.0}°" + (S.Antenna.Offset != 0 && rot.GeoAz.HasValue ? $" · rotore {rot.GeoAz.Value:0}°" : "") : "";
            var (min, max, _, _) = rot.Range;
            if (bFollow != null)
            {
                bool f = S.Udp.FollowStatusFiles;
                // 1.0.5: durante i 60 s di mano il conto alla rovescia; dopo, se un programma aveva chiesto una stazione, «FT8 ↻» la propone
                int left = M.HandHoldLeft;
                bool pend = M.PendingReady;
                bFollow.Content = pend ? "FT8 ↻" : f && left > 0 ? $"FT8 {left}s" : f ? "FT8 ●" : "FT8 ✋";
                bFollow.Background = Pal.B(pend ? Pal.Accent : f ? Pal.Rgb(46, 150, 70) : Pal.Rgb(110, 110, 110));
                ToolTip.SetTip(bFollow, pend ? L.F("Vai su {0}?", M.PendingText) + " · " + L.T("Tasto destro: no")
                    : L.T("Verde: l'antenna segue la stazione scelta nei programmi FT8 (WSJT-X, JTDX, MSHV, NBMODES). Grigio: manuale, i programmi aggiornano solo la mappa. Tasto F"));
                bFollow.Foreground = Pal.B(Pal.Rgb(255, 255, 255));
            }
            if (bConn != null)
            {
                // 1.0.2: verde = collegato e risponde; arancio = in attesa (rotore spento o controllore muto); neutro = scollegato
                bConn.Content = L.T(rot.Active ? "Scollega" : "Collega");
                bConn.Background = Pal.B(!rot.Active ? Pal.Accent : rot.Connected && !rot.Silent && rot.Error == "" ? Pal.Rgb(46, 150, 70) : Pal.Orange);
                ToolTip.SetTip(bConn, L.T(!rot.Active ? "Collega il rotore" : rot.Connected && !rot.Silent ? "Rotore collegato: premi per scollegarlo" : "In attesa del rotore (spento?): si collega da solo appena risponde. Premi per smettere"));
            }
            lblRotor.Text = (rot.Speed.HasValue ? $"{rot.Speed.Value:0.0}°/s" + (rot.Eta.HasValue ? $" · {rot.Eta.Value:0} s" : "") + " · " : "") + (rot.Followers.Count > 0 ? rot.FollowersText + " · " : "") + (rot.Connected ? $"{rot.RotorName} · {min:0}…{max:0}°" + (S.Rotor.Type.StartsWith("Prosistel") && S.Rotor.ProsistelOverlap <= 0 ? " · " + L.T("overlap: impostalo in Rotore") : "") + (rot.Error != "" ? " · " + rot.Error : "") : L.T("rotore scollegato") + (rot.Error != "" ? " · " + rot.Error : ""));
            lblRotor.Foreground = Pal.B(rot.Error != "" ? Pal.Red : rot.Connected ? Pal.Green : Pal.Muted);
            string alert = M.AlertText;
            overlap.IsVisible = alert != "";
            bool ovs = M.OverlapShown;
            lblOverlap.Text = ovs ? $"OVERLAP {(rot.RotorAz ?? rot.CommandedRotorAz ?? 0):0}°" + (alert.Contains('\n') ? " · " + alert.Split('\n')[1] : "") : alert;
            overlap.Background = Pal.B(ovs ? Pal.Orange : M.RotorOffWarning && !alert.Contains("⚠") ? Pal.Rgb(230, 190, 0) : Pal.Red);
            if (M.RotorOffWarning && !ovs) lblOverlap.Text = L.T("Rotore spento?");
            ToolTip.SetTip(overlap, alert);
            dial.TrackAz = M.TrackAzNow; dial.TrackIcon = M.TrackIconNow;
            if (bTrack != null)
            {
                bool on = M.TrackBadge != "";
                bTrack.Content = on ? (Vertical ? M.TrackBadge : M.TrackShort) : M.TrackOn ? M.TrackIconNow + " " + L.T("Inseguimento acceso") : M.TrackMode == "Nessuno" || M.TrackMode == "Luna" ? "☾ " + L.T("Insegui la Luna") : M.TrackIconNow + " " + L.F("Insegui {0}", L.T(M.TrackMode));
                bTrack.Background = Pal.B(M.TrackOn ? MainWindow.TrackColor : Pal.Rgb(110, 110, 110));
                bTrack.FontWeight = M.TrackOn ? FontWeight.Bold : FontWeight.Normal;
                bTrack.Foreground = Pal.B(Pal.Rgb(255, 255, 255));
                if (!Vertical) { bTrack.FontSize = 11; bTrack.Padding = new Thickness(6, 1); }
                bTrack.IsVisible = S.ModSky || S.ModSatellites;
                ToolTip.SetTip(bTrack, on ? M.TrackBadge + " · " + L.T("clic: smetti di inseguire") : L.T("Insegui la Luna (o l'oggetto scelto) · clic di nuovo per fermare"));
            }
            dial.Heading = rot.GeoAz ?? (MainWindow.Screenshots ? 40 : null); dial.TargetAz = tgt ?? (MainWindow.Screenshots ? 302 : null); dial.Overlap = ovs;
            dial.Hz = M.Hz; (var stopAz, dial.OverlapSpan) = rot.StopAndOverlap; if (!S.ShowOverlapArc) { stopAz = Geo.Norm360(stopAz + dial.OverlapSpan / 2); dial.OverlapSpan = 0; } dial.StopAz = rot.Connected || MainWindow.Screenshots ? stopAz : null;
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
