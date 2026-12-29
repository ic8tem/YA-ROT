// YA-ROT - rosa grande a schermo intero (0.7.6): azimut con numeri grandi, leggibile da lontano in stazione.
// Clic sulla rosa per puntare, Esc o doppio clic sul numero per uscire.
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace YaRot
{
    public sealed class BigRoseWindow : Window
    {
        static BigRoseWindow _open;
        readonly MainWindow M;
        readonly AzDial _dial;
        readonly TextBlock _az, _info;
        readonly DispatcherTimer _t;

        public static void Open(MainWindow m)
        {
            if (_open != null) { _open.Activate(); return; }
            _open = new BigRoseWindow(m); _open.Show();
        }

        BigRoseWindow(MainWindow m)
        {
            M = m;
            Title = "YA-ROT"; Background = Pal.B(Pal.Back);
            WindowState = WindowState.FullScreen;
            _dial = new AzDial { S = m.S, Data = m.Data, HorizontalAlignment = HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Stretch, Margin = new Thickness(20) };
            _dial.Clicked += az => { M.AskNext = true; M.GoTarget(az, null, L.T("rosa grande")); };
            _az = new TextBlock { FontSize = 160, FontWeight = FontWeight.Bold, Foreground = Pal.B(Pal.Accent), HorizontalAlignment = HorizontalAlignment.Center };
            _info = new TextBlock { FontSize = 30, Foreground = Pal.B(Pal.Fore), HorizontalAlignment = HorizontalAlignment.Center, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap };
            var stop = U.Pill("STOP", () => M.StopRotor(), false, Pal.Red); stop.FontSize = 28; stop.Padding = new Thickness(30, 10);
            var exit = U.Pill("Esci (Esc)", Close); exit.FontSize = 18;
            var right = new StackPanel { Spacing = 18, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(20) };
            right.Children.Add(_az); right.Children.Add(_info); right.Children.Add(stop); right.Children.Add(exit);
            stop.HorizontalAlignment = exit.HorizontalAlignment = HorizontalAlignment.Center;
            var g = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*") };
            Grid.SetColumn(right, 1);
            g.Children.Add(_dial); g.Children.Add(right);
            Content = g;
            KeyDown += (_, e) => { if (e.Key == Avalonia.Input.Key.Escape) Close(); else if (e.Key == Avalonia.Input.Key.Space) M.StopRotor(); };
            _t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) };
            _t.Tick += (_, _) => Update();
            _t.Start();
            Closed += (_, _) => { _t.Stop(); _open = null; };
            Update();
        }

        void Update()
        {
            var r = M.Rot;
            var az = M.AntennaAz;
            _az.Text = az.HasValue ? $"{az.Value:0}°" : "---°";
            _dial.TrackAz = M.TrackAzNow; _dial.TrackIcon = M.TrackIconNow; _dial.Heading = r.GeoAz; _dial.TargetAz = M.CommandedAntennaAz; _dial.Overlap = M.OverlapShown;
            _dial.Hz = M.Hz; (var stopAz, _dial.OverlapSpan) = r.StopAndOverlap; if (!M.S.ShowOverlapArc) { stopAz = Geo.Norm360(stopAz + _dial.OverlapSpan / 2); _dial.OverlapSpan = 0; } _dial.StopAz = r.Connected ? stopAz : null;
            _dial.InvalidateVisual();
            var lines = new List<string>();
            if (M.CommandedAntennaAz.HasValue) lines.Add("→ " + $"{M.CommandedAntennaAz.Value:0}°" + (r.Eta.HasValue ? "  ·  " + L.F("arrivo tra {0} s", r.Eta.Value.ToString("0")) : ""));
            if (r.Speed.HasValue) lines.Add($"{r.Speed.Value:0.0}°/s");
            if (M.OverlapShown) lines.Add("OVERLAP");
            if (r.Followers.Count > 0) lines.Add(r.FollowersText);
            if (!r.Connected) lines.Add(L.T("rotore scollegato"));
            _info.Text = string.Join("\n", lines);
        }
    }
}
