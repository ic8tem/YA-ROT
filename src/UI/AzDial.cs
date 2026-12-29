// YA-ROT - orologio azimutale delle strisce: mappa stilizzata (coste in proiezione azimutale centrata sul QTH), lobi delle
// antenne, direzione comandata. Un clic punta l'antenna scelta in quella direzione; la rotellina cambia il raggio in km.
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Rendering;

namespace YaRot
{
    public sealed class AzDial : Control, ICustomHitTest
    {
        public AppSettings S;
        public MapData Data;
        public double? Heading, TargetAz;   // direzione del rotore (riferimento, offset 0) e direzione comandata dell'antenna scelta
        public bool Overlap;
        public Horizon Hz;                         // 1.0.1: orizzonte dal terreno (fascia colorata sul bordo)
        public double? StopAz; public double OverlapSpan;   // 1.0.1: fine corsa e zona di overlap (gradi geografici)
        public double? TrackAz; public string TrackIcon = "☾";   // 1.0.8: oggetto inseguito (linea blu e simbolo sul bordo)
        public event Action<double> Clicked;
        public event Action Zoomed;

        StreamGeometry _coast;
        string _key = "";
        double _cx, _cy, _R;
        double? _hoverAz; double _hoverKm;

        // 0.7.4: solo dentro i propri confini. Con «true» per ogni punto, su Linux/X11 il controllo rubava i clic
        // ai pulsanti dell'intestazione (segnalazione di IU5HIU Simona, riprodotta in CI con clic veri via xdotool)
        public bool HitTest(Point p) => p.X >= 0 && p.Y >= 0 && p.X <= Bounds.Width && p.Y <= Bounds.Height;

        double RadiusKm => S.DialRadiusKm <= 0 ? 20015 : S.DialRadiusKm;

        Point Polar(double az, double r) => new Point(_cx + r * Math.Sin(az * Geo.Deg), _cy - r * Math.Cos(az * Geo.Deg));

        void EnsureCoast()
        {
            if (Data == null || !Data.Low.Loaded) return;
            string key = $"{S.Locator}|{RadiusKm}|{_R:0}|{Bounds.Width}x{Bounds.Height}";
            if (key == _key) return;
            _key = key;
            if (!Locator.TryParse(S.Locator, out var c)) return;
            var pr = new AzProjection(c, RadiusKm);
            var g = new StreamGeometry();
            double jump = _R * 0.3;
            using (var ctx = g.Open())
            {
                foreach (var sh in Data.Low.Coast)
                {
                    bool open = false; Point last = default;
                    int step = sh.Lat.Length > 400 ? 3 : 1;   // stilizzata: meno punti
                    for (int i = 0; i < sh.Lat.Length; i += step)
                    {
                        double ang = pr.Project(sh.Lat[i], sh.Lon[i], out double x, out double y);
                        var p = new Point(_cx + x * _R, _cy + y * _R);
                        bool vis = ang <= pr.MaxAngle * 1.05;
                        if (!vis || (open && Math.Abs(p.X - last.X) + Math.Abs(p.Y - last.Y) > jump)) { if (open) ctx.EndFigure(false); open = false; if (!vis) continue; }
                        if (!open) { ctx.BeginFigure(p, false); open = true; } else ctx.LineTo(p);
                        last = p;
                    }
                    if (open) ctx.EndFigure(false);
                }
            }
            _coast = g;
        }

        Geometry Wedge(double az, double bw)
        {
            var g = new StreamGeometry();
            using (var c = g.Open())
            {
                c.BeginFigure(new Point(_cx, _cy), true);
                c.LineTo(Polar(az - bw / 2, _R));
                c.ArcTo(Polar(az + bw / 2, _R), new Size(_R, _R), 0, bw > 180, SweepDirection.Clockwise);
                c.EndFigure(true);
            }
            return g;
        }

        static FormattedText Txt(string s, double size, Color c, bool bold = false) =>
            new FormattedText(s, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
                new Typeface(FontFamily.Default, FontStyle.Normal, bold ? FontWeight.Bold : FontWeight.Normal), size, Pal.B(c));

        public override void Render(DrawingContext ctx)
        {
            if (S == null) return;
            _R = Math.Max(10, Math.Min(Bounds.Width, Bounds.Height) / 2 - 2);
            _cx = Bounds.Width / 2; _cy = Bounds.Height / 2;
            EnsureCoast();
            var disk = new EllipseGeometry(new Rect(_cx - _R, _cy - _R, 2 * _R, 2 * _R));
            ctx.DrawGeometry(Pal.B(Pal.Dark ? Pal.Panel3 : Pal.Rgb(214, 232, 246)), Pal.P(Pal.Muted, 1.5), disk);
            using (ctx.PushGeometryClip(disk))
            {
                if (_coast != null) ctx.DrawGeometry(null, Pal.P(Pal.A(170, Pal.Muted), 0.8), _coast);
                // settori vietati
                foreach (var s in S.Sectors)
                {
                    double span = Geo.Norm360(s.To - s.From);
                    ctx.DrawGeometry(Pal.B(Pal.A(55, Pal.Red)), null, Wedge(s.From + span / 2, span));
                }
                // lobi delle antenne
                if (Heading.HasValue)
                    for (int i = 0; i < S.Antennas.Count; i++)
                    {
                        var a = S.Antennas[i];
                        Color col; try { col = Color.Parse(a.Color); } catch { col = Pal.Accent; }
                        double az = Heading.Value + a.Offset;
                        int alpha = i == S.ActiveAntenna ? 90 : 45;
                        ctx.DrawGeometry(Pal.B(Pal.A(alpha, col)), null, Wedge(az, a.BeamWidth));
                        if (a.Bidirectional) ctx.DrawGeometry(Pal.B(Pal.A(alpha, col)), null, Wedge(az + 180, a.BeamWidth));
                        ctx.DrawLine(Pal.P(col, i == S.ActiveAntenna ? 3 : 1.5), new Point(_cx, _cy), Polar(az, _R));
                    }
                if (TargetAz.HasValue) ctx.DrawLine(Pal.P(Pal.Orange, 1.6, Pal.Dash), new Point(_cx, _cy), Polar(TargetAz.Value, _R));
                if (_hoverAz.HasValue) ctx.DrawLine(Pal.P(Pal.A(140, Pal.Fore), 1, Pal.Dot), new Point(_cx, _cy), Polar(_hoverAz.Value, _R));
            }
            ctx.DrawEllipse(Pal.B(Overlap ? Pal.Orange : Pal.Accent), null, new Point(_cx, _cy), 3.5, 3.5);
            // 1.0.1: orizzonte dal terreno, overlap e fine corsa sul bordo della rosa
            double band = Math.Max(3, _R * 0.05);
            if (S.ShowHorizon && Hz != null && Hz.Valid)
                for (int i = 0; i < Hz.El.Length; i++)
                {
                    var (r, g, b) = Horizon.Shade(Hz.El[i], S.HorizonClosedDeg);
                    double a0 = i * Horizon.Step - Horizon.Step / 2, a1 = a0 + Horizon.Step;
                    ctx.DrawLine(Pal.P(Pal.A(Hz.El[i] < S.HorizonClosedDeg - 0.5 ? 110 : 220, Pal.Rgb(r, g, b)), band), Polar(a0, _R - band / 2), Polar(a1, _R - band / 2));
                }
            if (StopAz.HasValue)
            {
                for (double a = 0; a < OverlapSpan; a += 2)
                    ctx.DrawLine(Pal.P(Pal.A(200, Pal.Orange), band * 0.8), Polar(StopAz.Value + a, _R - band * 1.6), Polar(StopAz.Value + Math.Min(OverlapSpan, a + 2), _R - band * 1.6));
                ctx.DrawLine(Pal.P(Pal.Red, 2.5), Polar(StopAz.Value, _R - band * 3), Polar(StopAz.Value, _R));
                if (OverlapSpan > 0.5) ctx.DrawLine(Pal.P(Pal.Red, 2.5), Polar(StopAz.Value + OverlapSpan, _R - band * 3), Polar(StopAz.Value + OverlapSpan, _R));
            }
            if (TrackAz.HasValue)
            {
                var tc = MainWindow.TrackColor;
                ctx.DrawLine(Pal.P(Pal.A(220, tc), Math.Max(2, _R / 30)), Polar(TrackAz.Value, _R * 0.15), Polar(TrackAz.Value, _R));
                double rr = Math.Max(6, _R / 9);
                var pc = Polar(TrackAz.Value, _R - rr);
                ctx.DrawEllipse(Pal.B(tc), Pal.P(Pal.Rgb(255, 255, 255), 1.2), pc, rr, rr);
                var ft = Txt(TrackIcon, rr * 1.3, Pal.Rgb(255, 255, 255), true);
                ctx.DrawText(ft, new Point(pc.X - ft.Width / 2, pc.Y - ft.Height / 2));
            }
            var pen = Pal.P(Pal.Muted, 1);
            for (int a = 0; a < 360; a += 30) ctx.DrawLine(pen, Polar(a, _R), Polar(a, _R - (a % 90 == 0 ? 7 : 4)));
            if (_R > 40)
                foreach (var (a, t) in new[] { (0, "N"), (90, "E"), (180, "S"), (270, "O") })
                {
                    var ft = Txt(t, Math.Max(9, _R / 7), Pal.Fore, true);
                    var p = Polar(a, _R - 9 - ft.Height / 2);
                    ctx.DrawText(ft, new Point(p.X - ft.Width / 2, p.Y - ft.Height / 2));
                }
            if (S.DialShowKm && _R > 30)
            {
                string km = S.DialRadiusKm <= 0 ? L.T("mondo") : RadiusKm >= 1000 ? (RadiusKm / 1000).ToString("0.#", CultureInfo.InvariantCulture) + " Mm" : RadiusKm.ToString("0") + " km";
                var ft = Txt(km, 9.5, Pal.Muted);
                ctx.DrawText(ft, new Point(_cx + _R * 0.62, _cy + _R * 0.62));
            }
            if (_hoverAz.HasValue)
            {
                var ft = Txt($"{_hoverAz.Value:0}°" + (S.DialShowKm ? $" {_hoverKm:0} km" : ""), 10, Pal.Fore, true);
                ctx.DrawRectangle(Pal.B(Pal.A(220, Pal.Panel)), null, new Rect(_cx - ft.Width / 2 - 3, _cy + _R * 0.25, ft.Width + 6, ft.Height), 3, 3);
                ctx.DrawText(ft, new Point(_cx - ft.Width / 2, _cy + _R * 0.25));
            }
        }

        bool At(Point p, out double az, out double km)
        {
            double dx = p.X - _cx, dy = p.Y - _cy, r = Math.Sqrt(dx * dx + dy * dy);
            az = Geo.Norm360(Math.Atan2(dx, -dy) / Geo.Deg);
            km = r / Math.Max(1, _R) * RadiusKm;
            return r <= _R + 4 && r > 3;
        }

        protected override void OnPointerMoved(PointerEventArgs e)
        {
            base.OnPointerMoved(e);
            _hoverAz = At(e.GetPosition(this), out double az, out double km) ? az : null; _hoverKm = km;
            InvalidateVisual();
        }

        protected override void OnPointerExited(PointerEventArgs e) { base.OnPointerExited(e); _hoverAz = null; InvalidateVisual(); }

        protected override void OnPointerPressed(PointerPressedEventArgs e)
        {
            base.OnPointerPressed(e);
            if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
            if (At(e.GetPosition(this), out double az, out _)) Clicked?.Invoke(az);
        }

        protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
        {
            base.OnPointerWheelChanged(e);
            double r = S.DialRadiusKm <= 0 ? 20015 : S.DialRadiusKm;
            r = e.Delta.Y > 0 ? r / 1.5 : r * 1.5;
            S.DialRadiusKm = r >= 15000 ? 0 : Math.Max(200, Math.Round(r / 100) * 100);
            _key = "";
            Zoomed?.Invoke();
            InvalidateVisual();
            e.Handled = true;
        }
    }
}
