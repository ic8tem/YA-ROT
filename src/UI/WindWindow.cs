// YA-ROT - avviso di vento forte (1.4, bozzetto approvato da IC8TEM il 30/12/2026): bussola con il vento e le tre
// scelte (boom allineato, boom al vento, parcheggio), ognuna con la direzione più vicina e i gradi da girare.
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace YaRot
{
    public sealed class WindWindow : Window
    {
        public sealed class Choice { public string Kind, Title, Note; public double Antenna, Rotor, Turn, OtherAntenna, OtherTurn; public bool HasOther; public Color Color; }

        /// <summary>Le tre scelte con la direzione più vicina (gradi che il rotore deve girare, fine corsa e overlap compresi).</summary>
        public static List<Choice> Choices(MainWindow m, WindReading r)
        {
            var S = m.S;
            double off0 = S.Antennas.Count > 0 ? S.Antennas[0].Offset : 0;
            double cur = m.Rot.GeoAz ?? 0;
            double Turn(double rotorGeo) => m.Rot.TurnTo(rotorGeo) ?? Wind.AngDiff(cur, rotorGeo);
            var list = new List<Choice>();
            foreach (var (kind, title, col) in new[] { ("aligned", "Boom allineato al vento", Color.FromRgb(130, 60, 200)), ("cross", "Boom al vento", Color.FromRgb(30, 150, 80)), ("park", "Parcheggio", Color.FromRgb(200, 45, 45)) })
            {
                var cand = Wind.Candidates(kind, r.DirDeg, S.Rotor.ParkAz + off0);
                var opts = cand.Select(a => (ant: a, rot: Geo.Norm360(a - off0))).Select(x => (x.ant, x.rot, turn: Turn(x.rot))).OrderBy(x => x.turn).ToList();
                var c = new Choice { Kind = kind, Title = title, Antenna = opts[0].ant, Rotor = opts[0].rot, Turn = opts[0].turn, Color = col };
                if (opts.Count > 1) { c.HasOther = true; c.OtherAntenna = opts[1].ant; c.OtherTurn = opts[1].turn; }
                c.Note = kind == "park" ? L.T("azimut scelto nelle impostazioni") : L.F("l'altra, {0}°, sarebbe {1}°", U.F(c.OtherAntenna, "0"), U.F(c.OtherTurn, "0"));
                list.Add(c);
            }
            return list;
        }

        sealed class Compass : Control
        {
            public double Wind, Now; public List<Choice> Ch;
            public override void Render(DrawingContext ctx)
            {
                double R = Math.Min(Bounds.Width, Bounds.Height) / 2 - 22, cx = Bounds.Width / 2, cy = Bounds.Height / 2;
                Point P(double a, double r) => new Point(cx + r * Math.Sin(a * Geo.Deg), cy - r * Math.Cos(a * Geo.Deg));
                ctx.DrawEllipse(Pal.B(Pal.ChartBg), Pal.P(Pal.Muted, 1.5), new Point(cx, cy), R, R);
                for (int a = 0; a < 360; a += 30) ctx.DrawLine(Pal.P(Pal.Muted, 1.5), P(a, a % 90 == 0 ? R - 12 : R - 7), P(a, R));
                foreach (var (a, t) in new[] { (0, "N"), (90, "E"), (180, "S"), (270, L.T("O")) })
                {
                    var ft = new FormattedText(t, System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface("Inter", FontStyle.Normal, FontWeight.SemiBold), 12.5, Pal.B(Pal.Fore));
                    var p = P(a, R + 12); ctx.DrawText(ft, new Point(p.X - ft.Width / 2, p.Y - ft.Height / 2));
                }
                if (Ch != null) foreach (var c in Ch) ctx.DrawLine(new Pen(new SolidColorBrush(c.Color), 2.5, new DashStyle(new double[] { 3, 2 }, 0)), new Point(cx, cy), P(c.Antenna, R * 0.9));
                ctx.DrawLine(Pal.P(Pal.Accent, 4), new Point(cx, cy), P(Now, R * 0.92));
                // il vento arriva da Wind: freccia dal bordo verso il centro
                var a1 = P(Wind, R + 2); var a2 = P(Wind, R * 0.55);
                var wp = new Pen(new SolidColorBrush(Color.FromRgb(225, 120, 25)), 5);
                ctx.DrawLine(wp, a1, a2);
                double ang = Math.Atan2(a2.Y - a1.Y, a2.X - a1.X);
                foreach (double s in new[] { 2.6, -2.6 }) ctx.DrawLine(wp, a2, new Point(a2.X - 13 * Math.Cos(ang + s), a2.Y - 13 * Math.Sin(ang + s)));
                ctx.DrawEllipse(Pal.B(Pal.Accent), null, new Point(cx, cy), 5, 5);
            }
        }

        readonly MainWindow _m; readonly WindReading _r; Choice _pick; DispatcherTimer _auto;
        public string Result = "";   // gira | dopo | no

        public WindWindow(MainWindow m, WindReading r)
        {
            _m = m; _r = r;
            var S = m.S; var w = S.Wind;
            Title = L.T("vento forte") + " – YA-ROT" + Instance.Tag;
            Width = 660; SizeToContent = SizeToContent.Height; CanResize = false; Topmost = true;
            WindowStartupLocation = WindowStartupLocation.CenterScreen; Background = Pal.B(Pal.Back);
            var ch = Choices(m, r);
            _pick = ch.FirstOrDefault(c => c.Kind == w.Default) ?? ch[0];
            double v = r.ValueKmh(w);
            var head = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(255, 240, 224)), BorderBrush = new SolidColorBrush(Color.FromRgb(225, 120, 25)), BorderThickness = new Thickness(2),
                CornerRadius = new CornerRadius(10), Padding = new Thickness(14, 10), Margin = new Thickness(14, 12, 14, 6),
                Child = new StackPanel { Spacing = 3, Children =
                {
                    new TextBlock { Text = "⚠ " + L.F(w.Gusts ? "Raffiche a {0} da {1}° ({2})" : "Vento a {0} da {1}° ({2})", Wind.Fmt(v, w.Unit), U.F(r.DirDeg, "0"), Wind.Compass(r.DirDeg)) + (r.Forecast ? " · " + L.F("previsto alle {0} UTC", r.When.ToString("HH:mm")) : ""),
                        FontSize = 17, FontWeight = FontWeight.SemiBold, Foreground = new SolidColorBrush(Color.FromRgb(150, 70, 0)), TextWrapping = TextWrapping.Wrap },
                    new TextBlock { Text = L.F("vento medio {0} · raffiche {1} · soglia {2} · Open-Meteo, {3}", Wind.Fmt(r.SpeedKmh, w.Unit), Wind.Fmt(r.GustKmh, w.Unit), Wind.Fmt(Wind.ToKmh(w.Threshold, w.Unit), w.Unit), S.Locator.ToUpperInvariant()),
                        FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(150, 90, 40)), TextWrapping = TextWrapping.Wrap },
                } }
            };
            var comp = new Compass { Wind = r.DirDeg, Now = (m.Rot.GeoAz ?? 0) + (S.Antennas.Count > 0 ? S.Antennas[0].Offset : 0), Ch = ch, Width = 250, Height = 260 };
            var nowLbl = U.Lbl(L.F("antenna ora a {0}°", U.F(Geo.Norm360(comp.Now), "0")), 12, true, Pal.Accent); nowLbl.HorizontalAlignment = HorizontalAlignment.Center;
            var left = new StackPanel { Spacing = 4, Children = { comp, nowLbl } };
            var opts = new StackPanel { Spacing = 8, Width = 340 };
            opts.Children.Add(U.Lbl("Cosa faccio?", 14.5, true, Pal.Fore));
            var cards = new List<(Border b, RadioButton rb, Choice c)>();
            foreach (var c in ch)
            {
                var rb = new RadioButton { GroupName = "vento" + GetHashCode(), IsChecked = c == _pick, VerticalAlignment = VerticalAlignment.Top };
                var g = new Grid { ColumnDefinitions = new ColumnDefinitions("28,*,Auto") };
                var tx = new StackPanel { Spacing = 2, Children =
                {
                    U.Lbl(c.Title, 14, true, Pal.Fore),
                    U.Lbl(L.F("gira di {0}°", U.F(c.Turn, "0")), 12.5, false, Pal.Fore),
                    U.Lbl(c.Note, 11.5, false, Pal.Muted),
                } };
                var az = new TextBlock { Text = "→ " + U.F(c.Antenna, "0") + "°", FontSize = 15, FontWeight = FontWeight.SemiBold, Foreground = new SolidColorBrush(c.Color) };
                Grid.SetColumn(rb, 0); Grid.SetColumn(tx, 1); Grid.SetColumn(az, 2);
                g.Children.Add(rb); g.Children.Add(tx); g.Children.Add(az);
                var b = new Border { Child = g, CornerRadius = new CornerRadius(10), Padding = new Thickness(10, 8), BorderThickness = new Thickness(1), Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Hand) };
                cards.Add((b, rb, c));
                opts.Children.Add(b);
            }
            void Paint() { foreach (var (b, rb, c) in cards) { bool on = c == _pick; rb.IsChecked = on; b.Background = Pal.B(on ? Pal.A(40, Pal.Accent) : Pal.Panel); b.BorderBrush = Pal.B(on ? Pal.Accent : Pal.Border); b.BorderThickness = new Thickness(on ? 2 : 1); } }
            foreach (var (b, rb, c) in cards)
            {
                b.PointerPressed += (_, _) => { _pick = c; Paint(); };
                rb.IsCheckedChanged += (_, _) => { if (rb.IsChecked == true) { _pick = c; Paint(); } };
            }
            Paint();
            opts.Children.Add(U.Lbl(L.F("Di serie: {0}. Per ogni scelta vale la direzione con meno gradi da girare, fine corsa e overlap compresi.", L.T(ch.First(c => c.Kind == w.Default).Title).ToLowerInvariant()), 11.5, false, Pal.Muted));
            var body = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 18, Margin = new Thickness(14, 6), Children = { left, opts } };
            var go = U.Pill("Gira sulla scelta", () => { Result = "gira"; Do(); Close(); }, true);
            var later = U.Pill("Ricordamelo tra 30 min", () => { Result = "dopo"; Close(); });
            var no = U.Pill("Non ora", () => { Result = "no"; Close(); }, false, null, "Non chiede più finché il vento non cambia direzione oltre la tolleranza o non sale ancora");
            var autoLbl = U.Lbl("", 11.5, false, Pal.Muted);
            var bar = new DockPanel { Margin = new Thickness(14, 8, 14, 14) };
            var lbar = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Children = { later, no, autoLbl } };
            DockPanel.SetDock(go, Dock.Right); bar.Children.Add(go); bar.Children.Add(lbar);
            Content = new StackPanel { Children = { head, body, bar } };
            if (w.AutoAfter5)
            {
                var end = DateTime.UtcNow.AddMinutes(5);
                _auto = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
                _auto.Tick += (_, _) =>
                {
                    var left5 = end - DateTime.UtcNow;
                    if (left5 <= TimeSpan.Zero) { _auto.Stop(); _pick = ch.FirstOrDefault(c => c.Kind == w.Default) ?? _pick; Result = "gira"; Do(); Close(); return; }
                    autoLbl.Text = L.F("giro da solo tra {0}", left5.ToString(@"m\:ss"));
                };
                _auto.Start();
            }
            Closed += (_, _) => _auto?.Stop();
        }

        void Do()
        {
            _m.Log(L.F("vento forte: {0} → {1}° (gira di {2}°)", L.T(_pick.Title), U.F(_pick.Antenna, "0"), U.F(_pick.Turn, "0")), true);
            _m.GoHeading(_pick.Rotor, null, L.T("vento forte"));
        }
    }
}
