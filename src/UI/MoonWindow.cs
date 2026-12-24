// YA-ROT - finestrina accessoria per l'inseguimento della Luna (1.1, bozzetto approvato da IC8TEM il 24/12/2026):
// fascia blu con Ferma, numeri grandi, scarto dell'antenna, cielo visto dal QTH con la traccia di oggi e l'orizzonte
// dal terreno, orari di levata, culminazione e tramonto, distanza e fase, Doppler dell'eco e perdita EME, comandi.
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace YaRot
{
    public sealed class MoonWindow : Window
    {
        static MoonWindow _open;
        public static bool IsOpen => _open != null;
        readonly MainWindow M;
        readonly DispatcherTimer _t;
        readonly Border _band; readonly TextBlock _bandText; readonly Button _bandBtn;
        readonly TextBlock _az, _el, _ant, _off;
        readonly Border _offChip;
        readonly SkyPlot _sky;
        readonly TextBlock[] _val = new TextBlock[6];
        readonly ComboBox _step, _every;
        readonly CheckBox _park, _top;

        public static void Toggle(MainWindow m)
        {
            if (_open != null) { _open.Close(); return; }
            Open(m);
        }

        public static void Open(MainWindow m)
        {
            if (_open != null) { _open.Activate(); return; }
            _open = new MoonWindow(m); _open.Show();
            m.S.MoonWindowOpen = true; m.S.Save();
        }

        MoonWindow(MainWindow m)
        {
            M = m;
            var S = m.S;
            Title = L.T("Luna") + " – YA-ROT" + Instance.Tag;
            Width = 400; Height = 640; MinWidth = 340; MinHeight = 480;
            Background = Pal.B(Pal.Back); Topmost = S.MoonWindowTopmost;
            if (S.MoonWindowX >= 0 && S.MoonWindowY >= 0) { WindowStartupLocation = WindowStartupLocation.Manual; Position = new PixelPoint(S.MoonWindowX, S.MoonWindowY); }

            // fascia dell'inseguimento
            _bandText = new TextBlock { FontSize = 14, FontWeight = FontWeight.Bold, Foreground = Pal.B(Pal.Rgb(255, 255, 255)), VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap };
            _bandBtn = U.Pill("Ferma", ToggleTrack);
            DockPanel.SetDock(_bandBtn, Dock.Right); _bandBtn.Margin = new Thickness(6, 0, 0, 0);
            _band = new Border { CornerRadius = new CornerRadius(8), Padding = new Thickness(10, 6), Child = new DockPanel { Children = { _bandBtn, _bandText } } };

            // numeri grandi
            _az = new TextBlock { FontSize = 30, FontWeight = FontWeight.Bold, Foreground = Pal.B(MainWindow.TrackColor) };
            _el = new TextBlock { FontSize = 30, FontWeight = FontWeight.Bold, Foreground = Pal.B(MainWindow.TrackColor), Margin = new Thickness(24, 0, 0, 0) };
            _ant = U.Lbl("", 12, false, Pal.Fore);
            _off = new TextBlock { FontSize = 11.5, FontWeight = FontWeight.Bold, Foreground = Pal.B(Pal.Rgb(255, 255, 255)) };
            _offChip = new Border { CornerRadius = new CornerRadius(11), Padding = new Thickness(10, 2), Child = _off, HorizontalAlignment = HorizontalAlignment.Right };
            var antRow = new DockPanel(); DockPanel.SetDock(_offChip, Dock.Right); antRow.Children.Add(_offChip); antRow.Children.Add(_ant);
            var big = Card(new StackPanel { Spacing = 2, Children = { U.Lbl("Luna", 11, true, Pal.Muted), new StackPanel { Orientation = Orientation.Horizontal, Children = { _az, _el } }, antRow } });

            // cielo
            _sky = new SkyPlot { M = m, Height = 236, HorizontalAlignment = HorizontalAlignment.Stretch };
            var skyCard = Card(_sky);

            // dati
            string[] names = { "Sorge", "Culmina", "Tramonta", "Distanza", "Doppler eco", "Perdita EME" };
            var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("96,*") };
            for (int i = 0; i < names.Length; i++)
            {
                grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
                var n = U.Lbl(names[i], 11, true, Pal.Muted); Grid.SetRow(n, i);
                _val[i] = U.Lbl("", 11.5, false, Pal.Fore); Grid.SetRow(_val[i], i); Grid.SetColumn(_val[i], 1);
                grid.Children.Add(n); grid.Children.Add(_val[i]);
            }
            // 1.1 (IC8TEM 24/12/2026): «per la perdita EME o per maggiori specificità rimanda a YAEC su GitHub o se lo
            // cerchi installato nel PC»
            string yaec = FindYaec();
            var yaecBtn = U.Pill(yaec != null ? "Apri YAEC" : "YAEC su GitHub", () => OpenYaec(yaec), false, null,
                yaec != null ? L.F("YAEC trovato in {0}", yaec) : "https://github.com/ic8tem/YAEC");
            var yaecRow = new DockPanel { Margin = new Thickness(0, 6, 0, 0) };
            DockPanel.SetDock(yaecBtn, Dock.Right); yaecRow.Children.Add(yaecBtn);
            var yaecLbl = U.Lbl("Perdita EME, Tsky, degrado e finestre in comune: YAEC (Yet Another EME Calc) di IC8TEM", 11, false, Pal.Muted);
            yaecLbl.TextWrapping = TextWrapping.Wrap; yaecLbl.VerticalAlignment = VerticalAlignment.Center; yaecRow.Children.Add(yaecLbl);
            var dataCard = Card(new StackPanel { Children = { grid, yaecRow } });

            // comandi: passo, intervallo, parcheggio al tramonto, sempre davanti
            var steps = new List<string> { "1°", "2°", "3°", "5°" };
            _step = new ComboBox { ItemsSource = steps, SelectedItem = steps.FirstOrDefault(x => x == $"{S.Rotor.TrackStepAz:0}°") ?? "3°", FontSize = 12, MinHeight = 24 };
            _step.SelectionChanged += (_, _) => { if (U.Num((_step.SelectedItem as string ?? "").TrimEnd('°')) is double v) { S.Rotor.TrackStepAz = v; S.Rotor.TrackStepEl = v; S.Save(); } };
            var evs = new List<string> { "2 s", "5 s", "10 s", "30 s" };
            _every = new ComboBox { ItemsSource = evs, SelectedItem = evs.FirstOrDefault(x => x == $"{S.TrackIntervalS} s") ?? "2 s", FontSize = 12, MinHeight = 24 };
            _every.SelectionChanged += (_, _) => { if (int.TryParse((_every.SelectedItem as string ?? "").Split(' ')[0], out int v)) { S.TrackIntervalS = v; S.Save(); } };
            _park = U.Check("park al tramonto", S.MoonParkAtSet, v => { S.MoonParkAtSet = v; S.Save(); });
            _top = U.Check("sempre davanti", S.MoonWindowTopmost, v => { S.MoonWindowTopmost = v; Topmost = v; S.Save(); });
            var ctl = new WrapPanel { Children = { U.Lbl("passo", 11.5, false, Pal.Muted), _step, U.Lbl("ogni", 11.5, false, Pal.Muted), _every, _park, _top } };
            foreach (var c in ctl.Children) c.Margin = new Thickness(0, 2, 6, 2);
            ToolTip.SetTip(_step, L.T("Il rotore si muove quando la Luna si è spostata di almeno questo angolo"));
            ToolTip.SetTip(_park, L.T("Quando la Luna tramonta (o scende sotto l'elevazione minima) l'antenna va in parcheggio"));

            var sp = new StackPanel { Spacing = 8, Margin = new Thickness(10) };
            sp.Children.Add(_band); sp.Children.Add(big); sp.Children.Add(skyCard); sp.Children.Add(dataCard); sp.Children.Add(ctl);
            Content = new ScrollViewer { Content = sp };

            _t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _t.Tick += (_, _) => Refresh();
            Opened += (_, _) => { Refresh(); _t.Start(); };
            PositionChanged += (_, e) => { S.MoonWindowX = e.Point.X; S.MoonWindowY = e.Point.Y; };
            Closed += (_, _) =>
            {
                _t.Stop(); _open = null;
                if (!M.Quitting) { S.MoonWindowOpen = false; }
                S.Save();
            };
            KeyDown += (_, e) => { if (e.Key == Avalonia.Input.Key.Escape) Close(); };
        }

        /// <summary>YAEC installato sul PC: Windows (Documenti\YAEC, Programmi, accanto a YA-ROT), Linux (/usr/bin/yaec), Mac (YAEC.app).</summary>
        static string FindYaec()
        {
            var c = new List<string>();
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if (OperatingSystem.IsWindows())
            {
                c.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "YAEC", "YAEC.exe"));
                c.Add(Path.Combine(home, "Documents", "YAEC", "YAEC.exe"));
                c.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "YAEC", "YAEC.exe"));
                c.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "YAEC", "YAEC.exe"));
                c.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "YAEC", "YAEC.exe"));
                try { c.Add(Path.Combine(Directory.GetParent(AppContext.BaseDirectory.TrimEnd('\\', '/'))!.FullName, "YAEC", "YAEC.exe")); } catch { }
            }
            else if (OperatingSystem.IsMacOS())
            {
                c.Add("/Applications/YAEC.app"); c.Add(Path.Combine(home, "Applications", "YAEC.app"));
            }
            else
            {
                c.Add("/usr/bin/yaec"); c.Add("/usr/local/bin/yaec"); c.Add(Path.Combine(home, ".local", "bin", "yaec")); c.Add("/opt/yaec/yaec");
            }
            return c.FirstOrDefault(x => File.Exists(x) || Directory.Exists(x) && x.EndsWith(".app"));
        }

        void OpenYaec(string path)
        {
            try
            {
                System.Diagnostics.ProcessStartInfo psi;
                if (path == null) psi = new System.Diagnostics.ProcessStartInfo("https://github.com/ic8tem/YAEC") { UseShellExecute = true };
                else if (path.EndsWith(".app")) { psi = new System.Diagnostics.ProcessStartInfo("open") { UseShellExecute = false }; psi.ArgumentList.Add("-a"); psi.ArgumentList.Add(path); }
                else psi = new System.Diagnostics.ProcessStartInfo(path) { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(path) ?? "" };
                System.Diagnostics.Process.Start(psi);
                M.Log(path == null ? L.T("apro la pagina di YAEC su GitHub") : L.F("apro YAEC: {0}", path), false);
            }
            catch (Exception ex) { M.Log(L.F("YAEC non si apre: {0}", ex.Message), true); }
        }

        static Border Card(Control c) => new Border { Background = Pal.B(Pal.Panel), BorderBrush = Pal.B(Pal.Border), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(10), Padding = new Thickness(10, 8), Child = c };

        bool TrackingMoon => M.TrackOn && M.TrackMode == "Luna";

        void ToggleTrack()
        {
            if (TrackingMoon) { M.SetTrackOn(false); M.Log(L.T("inseguimento fermato"), true); }
            else
            {
                M.SetTrackMode("Luna"); M.SetTrackOn(true); M.Log(L.F("inseguo {0}", L.T("Luna")), true);
            }
            Refresh();
        }

        // effemeridi del giorno: si ricalcolano una volta al minuto
        DateTime _dayAt = DateTime.MinValue;
        DateTime? _rise, _set, _cul; double _riseAz, _setAz, _culEl;

        void Refresh()
        {
            var S = M.S;
            if (!Locator.TryParse(S.Locator, out var me)) { _bandText.Text = L.T("Imposta il tuo locatore in Impostazioni › Stazione"); return; }
            var now = DateTime.UtcNow;
            var mp = Moon.Compute(now, me.Lat, me.Lon, S.HeightM, true);
            bool on = TrackingMoon;
            var (_, _, minEl, _) = M.Rot.Range;
            bool below = mp.El < Math.Max(-1, minEl - 1);
            _band.Background = Pal.B(on ? MainWindow.TrackColor : Pal.Rgb(110, 110, 110));
            _bandText.Text = "☾  " + (on ? L.T("INSEGUO LA LUNA") + (below ? " · " + L.T("sotto l'orizzonte") : "") : M.TrackOn ? L.F("Ora si insegue: {0}", L.T(M.TrackMode)) : L.T("Luna non inseguita"));
            _bandBtn.Content = L.T(on ? "Ferma" : "Insegui la Luna");

            _az.Text = $"{mp.Az:0.0}°"; _el.Text = $"el {mp.El:0.0}°";
            var aaz = M.AntennaAz; var ael = M.Rot.El;
            _ant.Text = aaz.HasValue ? $"{L.T("Antenna")}  az {aaz.Value:0}°" + (M.Rot.HasElevation && ael.HasValue ? $"  el {ael.Value:0}°" : "") : L.T("Antenna") + "  —";
            if (aaz.HasValue)
            {
                double dAz = Math.Abs(((mp.Az - aaz.Value + 540) % 360) - 180);
                double dEl = M.Rot.HasElevation && ael.HasValue ? mp.El - ael.Value : 0;
                double off = Math.Sqrt(dAz * dAz * Math.Pow(Math.Cos(Math.Max(0, mp.El) * Math.PI / 180), 2) + dEl * dEl);
                bool ok = off <= Math.Max(1, S.Antenna.BeamWidth / 2);
                _off.Text = L.F("scarto {0}°", U.F(off, "0.0")) + (ok ? " · ok" : "");
                _offChip.Background = Pal.B(ok ? Pal.Rgb(19, 150, 80) : Pal.Orange);
                _offChip.IsVisible = true;
            }
            else _offChip.IsVisible = false;

            if ((now - _dayAt).TotalMinutes >= 1) { Day(now, me, S.HeightM); _dayAt = now; }
            string T(DateTime? t) => t.HasValue ? t.Value.ToString("HH:mm", CultureInfo.InvariantCulture) + " UTC" : "—";
            _val[0].Text = _rise.HasValue ? $"{T(_rise)} · az {_riseAz:0}°" : L.T("non sorge nelle prossime 24 ore");
            _val[1].Text = _cul.HasValue ? $"{T(_cul)} · el {_culEl:0}°" : "—";
            _val[2].Text = _set.HasValue ? $"{T(_set)} · az {_setAz:0}°" : L.T("non tramonta nelle prossime 24 ore");
            Moon.SunPos(now, me.Lat, me.Lon, out _, out _, out double sra, out double sdec);
            double D = Math.PI / 180;
            double cosPsi = Math.Sin(sdec * D) * Math.Sin(mp.Dec * D) + Math.Cos(sdec * D) * Math.Cos(mp.Dec * D) * Math.Cos((sra - mp.Ra) * D);
            double phase = (1 - cosPsi) / 2;
            _val[3].Text = mp.DistTopo.ToString("#,0", CultureInfo.InvariantCulture).Replace(",", " ") + " km · " + L.F("fase {0} %", U.F(phase * 100, "0"));
            // Doppler dell'eco dalla variazione della distanza stazione-Luna in 10 s
            var m2 = Moon.Compute(now.AddSeconds(10), me.Lat, me.Lon, S.HeightM, false);
            double vr = (m2.DistTopo - mp.DistTopo) / 10.0;   // km/s
            double Dop(double mhz) => -2 * vr / 299792.458 * mhz * 1e6;
            _val[4].Text = $"144 MHz {Dop(144):+0;-0} Hz · 432 MHz {Dop(432):+0;-0} Hz";
            double f = S.FreqMHz > 30 ? S.FreqMHz : 144;
            double lam = 299.792458 / f, d = mp.DistTopo * 1e3, sigma = 0.065 * Math.PI * 1737e3 * 1737e3;
            double loss = 10 * Math.Log10(Math.Pow(4 * Math.PI, 3) * Math.Pow(d, 4) / (sigma * lam * lam));
            _val[5].Text = $"{f:0} MHz {loss:0.0} dB";
            _sky.Now = now; _sky.MoonAz = mp.Az; _sky.MoonEl = mp.El; _sky.AntAz = aaz; _sky.AntEl = M.Rot.HasElevation ? ael : null;
            _sky.InvalidateVisual();
        }

        void Day(DateTime now, LatLon me, double h)
        {
            _rise = _set = _cul = null; _culEl = -90;
            var pts = new List<(DateTime t, double az, double el)>();
            for (int m = -12 * 60; m <= 24 * 60; m += 5)
            {
                var t = now.AddMinutes(m);
                var p = Moon.Compute(t, me.Lat, me.Lon, h, true);
                pts.Add((t, p.Az, p.El));
            }
            for (int i = 1; i < pts.Count; i++)
            {
                var a = pts[i - 1]; var b = pts[i];
                if (a.el < 0 && b.el >= 0 && b.t > now.AddHours(-12) && (_rise == null || (_rise < now && b.t <= now))) { _rise = b.t; _riseAz = b.az; }
            }
            // la levata di riferimento: l'ultima già avvenuta se la Luna è su, altrimenti la prossima
            var cur = Moon.Compute(now, me.Lat, me.Lon, h, true);
            if (cur.El >= 0) { var r = pts.LastOrDefault(x => x.t <= now && pts.IndexOf(x) > 0 && pts[pts.IndexOf(x) - 1].el < 0 && x.el >= 0); if (r.t != default) { _rise = r.t; _riseAz = r.az; } }
            else { var r = pts.FirstOrDefault(x => x.t > now && pts.IndexOf(x) > 0 && pts[pts.IndexOf(x) - 1].el < 0 && x.el >= 0); _rise = r.t != default ? r.t : null; _riseAz = r.az; }
            if (_rise.HasValue)
            {
                var s = pts.FirstOrDefault(x => x.t > _rise && pts.IndexOf(x) > 0 && pts[pts.IndexOf(x) - 1].el >= 0 && x.el < 0);
                _set = s.t != default ? s.t : null; _setAz = s.az;
                foreach (var x in pts) if (x.t >= _rise && (_set == null || x.t <= _set) && x.el > _culEl) { _culEl = x.el; _cul = x.t; }
            }
            _sky.Track = pts.Where(x => x.el > -1 && (_rise == null || x.t >= _rise.Value.AddMinutes(-5)) && (_set == null || x.t <= _set.Value.AddMinutes(5))).ToList();
        }

        /// <summary>Il cielo visto dal QTH: orizzonte, cerchi di 30° e 60°, terreno, traccia di oggi, Luna e antenna.</summary>
        sealed class SkyPlot : Control
        {
            public MainWindow M;
            public DateTime Now;
            public double MoonAz, MoonEl; public double? AntAz, AntEl;
            public List<(DateTime t, double az, double el)> Track = new();

            static FormattedText Txt(string s, double size, Color c, bool bold = false) =>
                new FormattedText(s, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, new Typeface(FontFamily.Default, FontStyle.Normal, bold ? FontWeight.Bold : FontWeight.Normal), size, new SolidColorBrush(c));

            public override void Render(DrawingContext ctx)
            {
                double W = Bounds.Width, H = Bounds.Height;
                double R = Math.Min(W, H) / 2 - 16; if (R < 30) return;
                var c = new Point(W / 2, H / 2);
                Point P(double az, double el) { double r = R * (90 - Math.Max(-2, Math.Min(90, el))) / 90; return new Point(c.X + r * Math.Sin(az * Math.PI / 180), c.Y - r * Math.Cos(az * Math.PI / 180)); }
                ctx.DrawEllipse(Pal.B(Pal.A(40, MainWindow.TrackColor)), Pal.P(Pal.Muted, 1.2), c, R, R);
                foreach (int e in new[] { 30, 60 })
                {
                    double r = R * (90 - e) / 90; ctx.DrawEllipse(null, Pal.P(Pal.A(90, Pal.Muted), 0.8), c, r, r);
                    ctx.DrawText(Txt(e + "°", 9, Pal.Muted), new Point(c.X + 3, c.Y - r + 1));
                }
                foreach (var (a, t) in new[] { (0, "N"), (90, "E"), (180, "S"), (270, "O") })
                {
                    var ft = Txt(t, 11, Pal.Fore, true); var p = P(a, -9);
                    ctx.DrawText(ft, new Point(p.X - ft.Width / 2, p.Y - ft.Height / 2));
                }
                // orizzonte dal terreno (Copernicus) e elevazione minima del rotore
                var hz = M.Hz;
                if (M.S.ModHorizon && hz.Valid)
                {
                    var g = new StreamGeometry();
                    using (var gc = g.Open())
                    {
                        gc.BeginFigure(P(0, Math.Max(0, hz.At(0))), true);
                        for (int a = 2; a <= 360; a += 2) gc.LineTo(P(a, Math.Max(0, hz.At(a))));
                        for (int a = 360; a >= 0; a -= 2) gc.LineTo(P(a, 0));
                        gc.EndFigure(true);
                    }
                    ctx.DrawGeometry(Pal.B(Pal.A(170, Pal.Rgb(196, 168, 120))), Pal.P(Pal.Rgb(146, 110, 60), 1.2), g);
                    var ft = Txt(L.T("terreno (Copernicus)"), 9, Pal.Rgb(146, 110, 60)); ctx.DrawText(ft, new Point(4, H - ft.Height - 2));
                }
                // traccia: passato pieno grigio, futuro tratteggiato blu, ore pari
                var past = Pal.P(Pal.Muted, 2); var fut = Pal.P(MainWindow.TrackColor, 2, Pal.Dash);
                for (int i = 1; i < Track.Count; i++)
                {
                    var a = Track[i - 1]; var b = Track[i];
                    ctx.DrawLine(b.t <= Now ? past : fut, P(a.az, a.el), P(b.az, b.el));
                }
                foreach (var x in Track)
                    if (x.t.Minute < 5 && x.t.Hour % 2 == 0 && x.el > 2)
                    {
                        var p = P(x.az, x.el); ctx.DrawEllipse(Pal.B(Pal.Muted), null, p, 2, 2);
                        ctx.DrawText(Txt(x.t.ToString("HH", CultureInfo.InvariantCulture), 9, Pal.Muted), new Point(p.X + 4, p.Y - 7));
                    }
                var hu = Txt(L.T("ore UTC"), 9, Pal.Muted); ctx.DrawText(hu, new Point(W - hu.Width - 4, H - hu.Height - 2));
                // antenna e Luna
                if (AntAz.HasValue) ctx.DrawLine(Pal.P(Pal.Accent, 2), c, P(AntAz.Value, AntEl ?? 0));
                if (MoonEl > -2)
                {
                    var mpnt = P(MoonAz, MoonEl);
                    ctx.DrawEllipse(Pal.B(Pal.Rgb(250, 250, 240)), Pal.P(MainWindow.TrackColor, 3), mpnt, 9, 9);
                }
            }
        }
    }
}
