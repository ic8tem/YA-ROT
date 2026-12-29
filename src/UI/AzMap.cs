// YA-ROT - mappa azimutale equidistante centrata sul QTH: terre, coste, confini, griglia dei locatori, cerchi di distanza,
// linea grigia, lobo dell'antenna, settori vietati, orizzonte chiuso, Sole, Luna, satelliti, radiosorgenti e stazioni.
using System.Globalization;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Rendering;

namespace YaRot
{
    public sealed class AzMap : Control, ICustomHitTest
    {
        public AppSettings S;
        public MapData Data;
        public Horizon Hz;
        public Kc2gData Kc2g;
        public AuroraData Aurora;

        // stato da disegnare (lo aggiorna la finestra principale)
        public double? AntennaAz, TargetAz;
        /// <summary>0.7.6: rotori in più (nome, azimut, colore), disegnati con la loro lancetta.</summary>
        public List<(string Name, double? Az, string Color)> Extra = new();
        public bool Overlap;
        public LatLon? Marker; public string MarkerLabel = "";
        public LatLon? Dx; public string DxLabel = "";
        public LatLon? SunSub, MoonSub;
        public SkyPos Sun, MoonSky;
        public LatLon? SatSub; public List<LatLon> SatTrack; public string SatName = ""; public SkyPos? SatSky;
        public SkyPos? SourceSky; public string SourceName = "";

        public event Action<double, LatLon, double> Clicked;        // azimut, punto, km
        public event Action<double, LatLon, double> DoubleClicked;
        public event Action<double, LatLon, double> RightClicked;   // 1.1.4: tasto destro = memoria del punto
        public event Action ZoomChanged;
        /// <summary>0.7.6: clic sul riquadro «LP» del punto scelto (o Maiusc + doppio clic): percorso lungo, azimut opposto.</summary>
        public event Action<double> LongPathClicked;
        public double? MarkerAz;
        public double? MsAz;   // 0.7.6: direzione del punto caldo meteor scatter (tratteggio arancio)
        public double? TrackAz; public string TrackLabel = "";   // 1.0.8: oggetto inseguito (Luna, Sole, satellite…), linea blu e targa sul bordo
        Rect _lpBox;
        /// <summary>Come un clic sul riquadro «LP» (per la prova della CI).</summary>
        public void ClickLongPath() { if (MarkerAz.HasValue) LongPathClicked?.Invoke(Geo.Norm360(MarkerAz.Value + 180)); }

        AzProjection _proj;
        string _key = "";
        StreamGeometry _land, _coast, _borders, _grid, _graticule;
        readonly List<(Point p, string t)> _gridLabels = new List<(Point, string)>();
        WriteableBitmap _night;
        DateTime _nightTime;
        string _nightKey = "";
        double _cx, _cy, _R;
        string _hover = "";

        // 0.7.4: solo dentro i propri confini. Con «true» per ogni punto, su Linux/X11 il controllo rubava i clic
        // ai pulsanti dell'intestazione (segnalazione di IU5HIU Simona, riprodotta in CI con clic veri via xdotool)
        public bool HitTest(Point p) => p.X >= 0 && p.Y >= 0 && p.X <= Bounds.Width && p.Y <= Bounds.Height;

        public void Refresh() => InvalidateVisual();
        public void Rebuild() { _key = ""; _nightKey = ""; InvalidateVisual(); }

        /// <summary>Stazione (QTH).</summary>
        public LatLon Me => Locator.TryParse(S?.Locator ?? "", out var p) ? p : new LatLon(41, 14);
        /// <summary>1.2: mappa azimutale eccentrica, centrata su un punto diverso dal QTH (S.EccCenter).</summary>
        public bool Ecc => S?.MapMode == "eccentrica";
        /// <summary>Centro della proiezione: il QTH, o nella eccentrica il centro scelto.</summary>
        public LatLon Center => Ecc && Locator.TryParse(S.EccCenter ?? "", out var c) ? c : Me;
        public event Action CenterChanged;
        double _sx, _sy, _roseR;   // 1.2: stazione sullo schermo e raggio della rosa attorno a lei (eccentrica)

        // ------------------------------------------------------------ colori (dalla tavolozza di YA-NEC)

        static Color Mix(Color a, Color b, double t) =>
            Color.FromRgb((byte)(a.R + (b.R - a.R) * t), (byte)(a.G + (b.G - a.G) * t), (byte)(a.B + (b.B - a.B) * t));
        static Color Ocean => Pal.Dark ? Mix(Pal.ChartBg, Pal.Accent, 0.14) : Mix(Pal.ChartBg, Pal.Accent, 0.16);
        static Color LandC => Pal.Dark ? Mix(Pal.Panel3, Pal.Green, 0.12) : Mix(Pal.Panel, Pal.Green, 0.14);
        static Color CoastC => Pal.Dark ? Mix(Pal.Muted, Pal.Fore, 0.2) : Mix(Pal.Muted, Pal.Fore, 0.25);

        // ------------------------------------------------------------ geometria

        void Layout(Size sz)
        {
            double m = 22;
            _R = Math.Max(20, Math.Min(sz.Width, sz.Height) / 2 - m);
            _cx = sz.Width / 2; _cy = sz.Height / 2;
        }

        Point Px(double ux, double uy) => new Point(_cx + ux * _R, _cy + uy * _R);

        Point PolarPx(double az, double r)
        {
            if (!Ecc) return new Point(_cx + r * Math.Sin(az * Geo.Deg), _cy - r * Math.Cos(az * Geo.Deg));
            // 1.2: nella eccentrica il bordo graduato, l'orizzonte e i fine corsa stanno su una rosa attorno alla stazione,
            // orientata come le direzioni vere che partono da lei
            double a = ScreenAng(az), rr = RoseR(r);
            return new Point(_sx + rr * Math.Sin(a), _sy - rr * Math.Cos(a));
        }

        double RoseR(double r) => !Ecc ? r : r > _R ? _roseR + (r - _R) : r >= _R * 0.85 ? _roseR + (r - _R) * 0.5 : r / _R * _roseR;

        /// <summary>1.2: angolo sullo schermo (radianti, da «su» in senso orario) del cerchio massimo che parte dal QTH con azimut az.</summary>
        double ScreenAng(double az)
        {
            if (_proj == null) return az * Geo.Deg;
            var me = Me;
            _proj.Project(me.Lat, me.Lon, out double x0, out double y0);
            var q = Geo.Destination(me, az, 20 / Geo.R);
            _proj.Project(q.Lat, q.Lon, out double x1, out double y1);
            return Math.Atan2(x1 - x0, -(y1 - y0));
        }

        /// <summary>Km fino a cui arrivano le linee dalla stazione (il bordo della mappa, anche se la stazione non è al centro).</summary>
        double ReachKm => _proj == null ? 0 : _proj.MaxAngle * Geo.R + (Ecc ? Geo.DistKm(Center, Me) : 0);

        /// <summary>Punto a frac del raggio lungo l'azimut az dalla stazione (cerchio massimo, anche nella eccentrica).</summary>
        Point RayPt(double az, double frac)
        {
            if (!Ecc || _proj == null) return new Point(_cx + frac * _R * Math.Sin(az * Geo.Deg), _cy - frac * _R * Math.Cos(az * Geo.Deg));
            var q = Geo.Destination(Me, az, frac * _proj.MaxAngle);
            return ProjPx(q, out _) ?? new Point(_sx, _sy);
        }

        /// <summary>Linea dalla stazione lungo l'azimut az: retta sulla mappa centrata, cerchio massimo nella eccentrica.</summary>
        void RayLine(DrawingContext ctx, IPen pen, double az, double frac = 1)
        {
            if (!Ecc || _proj == null) { ctx.DrawLine(pen, new Point(_cx, _cy), PolarPx(az, frac * _R)); return; }
            double km = ReachKm * frac;
            ctx.DrawGeometry(null, pen, GeoPath(Enumerable.Range(0, 81).Select(i => Geo.Destination(Me, az, km * i / 80 / Geo.R))));
        }

        /// <summary>Linea dalla stazione a un punto lungo il cerchio massimo.</summary>
        void GcLine(DrawingContext ctx, IPen pen, LatLon b)
        {
            var px = ProjPx(b, out bool inside);
            if (px == null) return;
            if (!Ecc) { if (inside) ctx.DrawLine(pen, new Point(_cx, _cy), px.Value); return; }
            double az = Geo.Azimuth(Me, b), c = Geo.Angle(Me, b);
            ctx.DrawGeometry(null, pen, GeoPath(Enumerable.Range(0, 61).Select(i => Geo.Destination(Me, az, c * i / 60))));
        }

        StreamGeometry GeoPath(IEnumerable<LatLon> pts)
        {
            var g = new StreamGeometry();
            using (var c = g.Open())
            {
                bool open = false; Point last = default;
                foreach (var p in pts)
                {
                    var q = ProjPx(p, out _); if (q == null) continue;
                    if (!open) { c.BeginFigure(q.Value, false); open = true; }
                    else if (Math.Abs(q.Value.X - last.X) + Math.Abs(q.Value.Y - last.Y) > _R * 0.8) { c.EndFigure(false); c.BeginFigure(q.Value, false); }
                    else c.LineTo(q.Value);
                    last = q.Value;
                }
                if (open) c.EndFigure(false);
            }
            return g;
        }

        void EnsureGeometry()
        {
            if (S == null || Data == null) return;
            var mp = S.Map;
            bool world = S.MapMode == "mondiale";
            var set = mp.HighDetail && Data.High.Loaded ? Data.High : Data.Low;
            string key = $"{S.Locator}|{S.MapMode}|{Center.Lat:0.0000},{Center.Lon:0.0000}|{mp.RadiusKm}|{Bounds.Width}x{Bounds.Height}|{(set == Data.High ? 10 : 50)}|{set.Loaded}|{mp.Grid}|{mp.Borders}|{mp.Graticule}|{mp.GridLabels}";
            if (key == _key) return;
            _key = key;
            _proj = new AzProjection(Center, world ? 20015 : mp.RadiusKm);
            double jump = _R * (world ? 0.35 : 0.6);
            double keepAngle = _proj.MaxAngle * 1.25;
            _land = Polys(set.Land, true, jump, keepAngle);
            _coast = Polys(set.Coast, false, jump, keepAngle);
            _borders = mp.Borders ? Polys(set.Borders, false, jump, keepAngle) : null;
            BuildGrid(mp, jump);
            _graticule = mp.Graticule ? Graticule(10, 10, jump) : null;
        }

        StreamGeometry Polys(List<Shape> shapes, bool fill, double jump, double keepAngle)
        {
            var g = new StreamGeometry();
            using (var c = g.Open())
            {
                c.SetFillRule(FillRule.NonZero);
                var pts = new List<Point>();
                foreach (var sh in shapes)
                {
                    int n = sh.Lat.Length;
                    pts.Clear();
                    bool any = false, broken = false;
                    double lastX = 0, lastY = 0;
                    for (int i = 0; i < n; i++)
                    {
                        double cang = _proj.Project(sh.Lat[i], sh.Lon[i], out double x, out double y);
                        var p = Px(x, y);
                        if (cang <= keepAngle) any = true;
                        if (i > 0 && (Math.Abs(p.X - lastX) + Math.Abs(p.Y - lastY)) > jump) broken = true;
                        pts.Add(p); lastX = p.X; lastY = p.Y;
                    }
                    if (!any) continue;
                    if (fill)
                    {
                        if (broken || pts.Count < 3) continue;   // anello che attraversa l'antipodo: niente riempimento (restano le coste)
                        c.BeginFigure(pts[0], true);
                        for (int i = 1; i < pts.Count; i++) c.LineTo(pts[i]);
                        c.EndFigure(true);
                    }
                    else
                    {
                        bool open = false;
                        for (int i = 0; i < pts.Count; i++)
                        {
                            if (i > 0 && (Math.Abs(pts[i].X - pts[i - 1].X) + Math.Abs(pts[i].Y - pts[i - 1].Y)) > jump)
                            { if (open) c.EndFigure(false); open = false; }
                            if (!open) { c.BeginFigure(pts[i], false); open = true; }
                            else c.LineTo(pts[i]);
                        }
                        if (open) c.EndFigure(false);
                    }
                }
            }
            return g;
        }

        StreamGeometry Lines(IEnumerable<List<(double lat, double lon)>> lines, double jump)
        {
            var g = new StreamGeometry();
            using (var c = g.Open())
            {
                foreach (var l in lines)
                {
                    bool open = false; Point last = default;
                    foreach (var (la, lo) in l)
                    {
                        double ang = _proj.Project(la, lo, out double x, out double y);
                        var p = Px(x, y);
                        bool vis = ang <= _proj.MaxAngle * 1.1;
                        if (!vis || (open && (Math.Abs(p.X - last.X) + Math.Abs(p.Y - last.Y)) > jump))
                        { if (open) c.EndFigure(false); open = false; if (!vis) continue; }
                        if (!open) { c.BeginFigure(p, false); open = true; } else c.LineTo(p);
                        last = p;
                    }
                    if (open) c.EndFigure(false);
                }
            }
            return g;
        }

        StreamGeometry Graticule(double dLat, double dLon, double jump)
        {
            var lines = new List<List<(double, double)>>();
            for (double lo = -180; lo < 180; lo += dLon) { var l = new List<(double, double)>(); for (double la = -90; la <= 90; la += 1) l.Add((la, lo)); lines.Add(l); }
            for (double la = -80; la <= 80; la += dLat) { var l = new List<(double, double)>(); for (double lo = -180; lo <= 180; lo += 1) l.Add((la, lo)); lines.Add(l); }
            return Lines(lines, jump);
        }

        void BuildGrid(MapProfile mp, double jump)
        {
            _gridLabels.Clear();
            _grid = null;
            if (mp.Grid == "nessuna") return;
            bool squares = mp.Grid == "quadrati" && _proj.MaxAngle * Geo.R <= 7000;
            double dLon = squares ? 2 : 20, dLat = squares ? 1 : 10, sampleStep = squares ? 0.25 : 1;
            double la0 = -90, la1 = 90, lo0 = -180, lo1 = 180;
            if (squares)
            {
                double spanLat = _proj.MaxAngle / Geo.Deg + 2;
                la0 = Math.Max(-90, Math.Floor((Center.Lat - spanLat) / dLat) * dLat);
                la1 = Math.Min(90, Math.Ceiling((Center.Lat + spanLat) / dLat) * dLat);
                double cosl = Math.Cos(Math.Min(85, Math.Max(Math.Abs(la0), Math.Abs(la1))) * Geo.Deg);
                double spanLon = Math.Min(180, spanLat / Math.Max(0.05, cosl));
                if (spanLon < 180)
                {
                    lo0 = Math.Floor((Center.Lon - spanLon) / dLon) * dLon;
                    lo1 = Math.Ceiling((Center.Lon + spanLon) / dLon) * dLon;
                }
            }
            var lines = new List<List<(double, double)>>();
            for (double lo = lo0; lo <= lo1 + 1e-9; lo += dLon)
            { var l = new List<(double, double)>(); for (double la = la0; la <= la1 + 1e-9; la += sampleStep) l.Add((la, Wrap(lo))); lines.Add(l); }
            for (double la = la0; la <= la1 + 1e-9; la += dLat)
            { var l = new List<(double, double)>(); for (double lo = lo0; lo <= lo1 + 1e-9; lo += sampleStep) l.Add((la, Wrap(lo))); lines.Add(l); }
            _grid = Lines(lines, jump);
            if (!mp.GridLabels) return;
            // etichette al centro delle celle abbastanza grandi
            for (double la = la0; la < la1; la += dLat)
                for (double lo = lo0; lo < lo1; lo += dLon)
                {
                    double cla = la + dLat / 2, clo = Wrap(lo + dLon / 2);
                    double ang = _proj.Project(cla, clo, out double x, out double y);
                    if (ang > _proj.MaxAngle * 0.97) continue;
                    _proj.Project(la + dLat / 2, Wrap(lo + dLon), out double x2, out double y2);
                    double w = Math.Abs(x2 - x) * _R * 2;
                    if (w < (squares ? 30 : 22)) continue;
                    string t = Locator.FromLatLon(cla, clo, squares ? 4 : 2);
                    _gridLabels.Add((Px(x, y), t));
                }
        }

        static double Wrap(double lo) => ((lo + 540) % 360) - 180;

        // ------------------------------------------------------------ linea grigia

        void EnsureNight()
        {
            bool aurora = S.ModProp && S.ShowAurora && Aurora != null && Aurora.Valid;
            if ((!S.ShowGrayline && !aurora) || _proj == null) { _night = null; return; }
            var now = DateTime.UtcNow;
            string k = _key + "|" + S.ShowGrayline + "|" + aurora + "|" + (Aurora?.Version ?? 0);
            if (_night != null && k == _nightKey && (now - _nightTime).TotalSeconds < 60) return;
            _nightKey = k; _nightTime = now;
            const int N = 220;
            var sub = Sky.SubSolar(now);
            var px = new int[N * N];
            for (int j = 0; j < N; j++)
                for (int i = 0; i < N; i++)
                {
                    double ux = (i + 0.5) / N * 2 - 1, uy = (j + 0.5) / N * 2 - 1;
                    if (ux * ux + uy * uy > 1.0) continue;
                    _proj.Inverse(ux, uy, out var p, out _, out _);
                    double a = 0, cr = 8, cg = 14, cb = 42;
                    if (S.ShowGrayline)
                    {
                        double e = Sky.SunElevationAt(sub, p.Lat, p.Lon);
                        a = e >= 0 ? 0 : e <= -12 ? 0.40 : 0.40 * (-e / 12.0);
                    }
                    if (aurora)
                    {
                        double v = Aurora.At(p.Lat, p.Lon);
                        if (v >= 4)
                        {
                            double aa = Math.Min(1, v / 50.0) * S.OverlayAlpha / 100.0;   // verde dell'aurora sopra la notte
                            cr = (cr * a * (1 - aa) + 40 * aa) / Math.Max(1e-6, a * (1 - aa) + aa);
                            cg = (cg * a * (1 - aa) + 230 * aa) / Math.Max(1e-6, a * (1 - aa) + aa);
                            cb = (cb * a * (1 - aa) + 90 * aa) / Math.Max(1e-6, a * (1 - aa) + aa);
                            a = a + aa * (1 - a);
                        }
                    }
                    if (a <= 0) continue;
                    byte A = (byte)(a * 255);
                    byte r = (byte)(cr * a), g = (byte)(cg * a), b = (byte)(cb * a);   // premoltiplicato
                    px[j * N + i] = (A << 24) | (r << 16) | (g << 8) | b;
                }
            var bmp = new WriteableBitmap(new PixelSize(N, N), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Premul);
            using (var fb = bmp.Lock())
                for (int j = 0; j < N; j++) Marshal.Copy(px, j * N, fb.Address + j * fb.RowBytes, N);
            _night = bmp;
        }

        // ------------------------------------------------------------ disegno

        /// <summary>Grandezza delle scritte (0.6.0): cresce con la mappa sui monitor grandi (4K) ed è regolabile nelle impostazioni.</summary>
        static double TextScale = 1;

        static FormattedText Txt(string s, double size, Color c, bool bold = false) =>
            new FormattedText(s, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
                new Typeface(FontFamily.Default, FontStyle.Normal, bold ? FontWeight.Bold : FontWeight.Normal), size * TextScale, Pal.B(c));

        static void DrawCentered(DrawingContext ctx, FormattedText t, Point p) =>
            ctx.DrawText(t, new Point(p.X - t.Width / 2, p.Y - t.Height / 2));

        Geometry Wedge(double az1, double az2, double r0, double r1)
        {
            var g = new StreamGeometry();
            double span = Geo.Norm360(az2 - az1); if (span == 0) span = 360;
            using (var c = g.Open())
            {
                double s1 = RoseR(r1), s0 = RoseR(r0);
                if (Ecc && r0 <= 0 && _proj != null)
                {
                    // 1.2: lobi e settori nella eccentrica: ventaglio di cerchi massimi dalla stazione fino al bordo
                    double reach = ReachKm / Geo.R;
                    int n = Math.Max(8, (int)(span / 1.5));
                    c.BeginFigure(new Point(_sx, _sy), true);
                    for (int i = 0; i <= n; i++) { var q = ProjPx(Geo.Destination(Me, az1 + span * i / n, reach), out _); if (q != null) c.LineTo(q.Value); }
                    c.EndFigure(true);
                    return g;
                }
                if (span >= 359.9)
                {
                    c.BeginFigure(PolarPx(0, r1), true);
                    c.ArcTo(PolarPx(180, r1), new Size(s1, s1), 0, false, SweepDirection.Clockwise);
                    c.ArcTo(PolarPx(0, r1), new Size(s1, s1), 0, false, SweepDirection.Clockwise);
                    c.EndFigure(true);
                    return g;
                }
                bool large = span > 180;
                if (r0 <= 0)
                {
                    c.BeginFigure(new Point(_cx, _cy), true);
                    c.LineTo(PolarPx(az1, r1));
                    c.ArcTo(PolarPx(az1 + span, r1), new Size(s1, s1), 0, large, SweepDirection.Clockwise);
                }
                else
                {
                    c.BeginFigure(PolarPx(az1, r0), true);
                    c.LineTo(PolarPx(az1, r1));
                    c.ArcTo(PolarPx(az1 + span, r1), new Size(s1, s1), 0, large, SweepDirection.Clockwise);
                    c.LineTo(PolarPx(az1 + span, r0));
                    c.ArcTo(PolarPx(az1, r0), new Size(s0, s0), 0, large, SweepDirection.CounterClockwise);
                }
                c.EndFigure(true);
            }
            return g;
        }

        Point? ProjPx(LatLon p, out bool inside)
        {
            inside = false;
            if (_proj == null) return null;
            double ang = _proj.Project(p.Lat, p.Lon, out double x, out double y);
            inside = ang <= _proj.MaxAngle;
            return Px(x, y);
        }

        // 1.2: trascinamento della eccentrica: mentre si trascina la mappa scorre, al rilascio si ricentra
        Point? _dragStart; bool _dragging; AzProjection _dragProj; Vector _dragOff;

        public override void Render(DrawingContext ctx)
        {
            if (_dragOff != default) { using (ctx.PushTransform(Matrix.CreateTranslation(_dragOff.X, _dragOff.Y))) RenderCore(ctx); }
            else RenderCore(ctx);
        }

        void RenderCore(DrawingContext ctx)
        {
            TextScale = Math.Max(1, Math.Min(2.6, Math.Min(Bounds.Width, Bounds.Height) / 720.0)) * (S?.MapTextScale ?? 1);
            if (S == null) return;
            Layout(Bounds.Size);
            EnsureGeometry();
            _sx = _cx; _sy = _cy; _roseR = _R;
            if (Ecc && _proj != null)
            {
                var sp = ProjPx(Me, out _);
                if (sp != null) { _sx = sp.Value.X; _sy = sp.Value.Y; }
                _roseR = Math.Max(46, _R * 0.17);
            }
            EnsureNight();
            var disk = new EllipseGeometry(new Rect(_cx - _R, _cy - _R, 2 * _R, 2 * _R));
            ctx.DrawGeometry(Pal.B(Ocean), null, disk);

            using (ctx.PushGeometryClip(disk))
            {
                if (_land != null) ctx.DrawGeometry(Pal.B(LandC), null, _land);
                if (_night != null) ctx.DrawImage(_night, new Rect(0, 0, _night.PixelSize.Width, _night.PixelSize.Height), new Rect(_cx - _R, _cy - _R, 2 * _R, 2 * _R));
                if (_graticule != null) ctx.DrawGeometry(null, Pal.P(Pal.A(70, Pal.Muted), 0.6), _graticule);
                if (_grid != null) ctx.DrawGeometry(null, Pal.P(Pal.A(110, Pal.Accent), 0.7), _grid);
                if (_borders != null) ctx.DrawGeometry(null, Pal.P(Pal.A(150, Pal.Muted), 0.7, Pal.Dash), _borders);
                if (_coast != null) ctx.DrawGeometry(null, Pal.P(CoastC, 0.9), _coast);
                foreach (var (p, t) in _gridLabels) DrawCentered(ctx, Txt(t, 10, Pal.A(170, Pal.Accent)), p);

                DrawKc2g(ctx);
                DrawRings(ctx);
                DrawHorizon(ctx);
                DrawSectors(ctx);
                DrawLobe(ctx);
                DrawObjects(ctx);
            }

            ctx.DrawGeometry(null, Pal.P(Pal.Border, 1.5), disk);
            if (Ecc)
            {
                // 1.2: crocetta sul centro della proiezione e cerchio della rosa attorno alla stazione
                var cpen = Pal.P(Pal.A(200, Pal.Red), 1.6);
                ctx.DrawLine(cpen, new Point(_cx - 8, _cy), new Point(_cx + 8, _cy)); ctx.DrawLine(cpen, new Point(_cx, _cy - 8), new Point(_cx, _cy + 8));
                ctx.DrawEllipse(Pal.B(Pal.A(Pal.Dark ? 90 : 120, Pal.ChartBg)), Pal.P(Pal.A(150, Pal.Muted), 1), new Point(_sx, _sy), _roseR, _roseR);
            }
            DrawRim(ctx);

            // scritte in alto e in basso
            string mode = S.MapMode == "mondiale" ? L.T("Mondiale") : Ecc ? L.F("Eccentrica · centro {0} · {1} km", (S.EccCenter ?? "").ToUpperInvariant(), S.Map.RadiusKm.ToString("0")) : $"{L.T("Continentale")} · {S.Map.RadiusKm:0} km";
            ctx.DrawText(Txt(mode, 11, Pal.Muted), new Point(4, 2));
            if (Data != null && Data.Status != "") ctx.DrawText(Txt(Data.Status, 10.5, Pal.Orange), new Point(4, 16));
            if (_hover != "") ctx.DrawText(Txt(_hover, 11, Pal.Fore), new Point(4, Bounds.Height - 18));
            if (Overlap)
            {
                var t = Txt("OVERLAP", 12, Pal.Rgb(255, 255, 255), true);
                var r = new Rect(Bounds.Width - t.Width - 18, 4, t.Width + 12, t.Height + 4);
                ctx.DrawRectangle(Pal.B(Pal.Orange), null, r, 6, 6);
                ctx.DrawText(t, new Point(r.X + 6, r.Y + 2));
            }
        }

        void DrawKc2g(DrawingContext ctx)
        {
            if (!S.ModProp || !S.ShowKc2g || Kc2g == null || Kc2g.Contours.Count == 0 || _proj == null) return;
            double jump = _R * 0.3;
            byte alpha = (byte)(Math.Max(20, Math.Min(100, S.OverlayAlpha)) * 2.55);
            foreach (var c in Kc2g.Contours)
            {
                var col = Color.FromArgb(alpha, (byte)(c.Color >> 16), (byte)(c.Color >> 8), (byte)c.Color);
                var g = Lines(c.Lines.Select(l => l.Select(p => (p.Lat, p.Lon)).ToList()), jump);
                ctx.DrawGeometry(null, Pal.P(col, 1.6), g);
                // etichetta sul primo punto visibile della curva
                foreach (var l in c.Lines)
                {
                    var mid = l[l.Length / 2];
                    double ang = _proj.Project(mid.Lat, mid.Lon, out double x, out double y);
                    if (ang > _proj.MaxAngle * 0.95) continue;
                    ctx.DrawText(Txt(c.Label, 9.5, Color.FromRgb((byte)(c.Color >> 16), (byte)(c.Color >> 8), (byte)c.Color), true), Px(x, y));
                    break;
                }
            }
        }

        void DrawRings(DrawingContext ctx)
        {
            double maxKm = _proj.MaxAngle * Geo.R, step = Math.Max(50, S.Map.RingKm);
            var pen = Pal.P(Pal.A(90, Pal.Muted), 0.7, Pal.Dot);
            if (Ecc)
            {
                // 1.2: cerchi di distanza dalla stazione, veri cerchi sulla Terra (nella proiezione si deformano)
                for (double km = step; km < ReachKm; km += step)
                {
                    var pts = Enumerable.Range(0, 121).Select(i => Geo.Destination(Me, i * 3, km / Geo.R)).ToList();
                    ctx.DrawGeometry(null, pen, GeoPath(pts));
                    var lp = ProjPx(pts[30], out bool ins);
                    if (lp != null && ins) ctx.DrawText(Txt(km >= 1000 ? (km / 1000).ToString("0.#", CultureInfo.InvariantCulture) + "k" : km.ToString("0"), 9.5, Pal.A(200, Pal.Muted)), new Point(lp.Value.X + 2, lp.Value.Y - 12));
                }
                return;
            }
            for (double km = step; km < maxKm - step * 0.3; km += step)
            {
                double r = km / maxKm * _R;
                ctx.DrawEllipse(null, pen, new Point(_cx, _cy), r, r);
                var t = Txt(km >= 1000 ? (km / 1000).ToString("0.#", CultureInfo.InvariantCulture) + "k" : km.ToString("0"), 9.5, Pal.A(200, Pal.Muted));
                ctx.DrawText(t, new Point(_cx + 2, _cy - r - t.Height));
            }
        }

        /// <summary>1.0.1: fine corsa del rotore (gradi geografici) e ampiezza della zona di overlap, da disegnare sul bordo.</summary>
        public double? StopAz; public double OverlapSpan;

        // 1.0.1: fascia d'orizzonte su tutto il giro (verde aperto, arancio vicino alla soglia, rosso chiuso), e dentro
        // il fine corsa (trattino rosso) e la zona di overlap (arco arancio): si vede tutto insieme a settori e lobi
        void DrawHorizon(DrawingContext ctx)
        {
            if (S.ShowHorizon && Hz != null && Hz.Valid)
            {
                int n = Hz.El.Length;
                for (int i = 0; i < n; i++)
                {
                    var (r, g, b) = Horizon.Shade(Hz.El[i], S.HorizonClosedDeg);
                    int alpha = Hz.El[i] < S.HorizonClosedDeg - 0.5 ? 70 : (int)Math.Min(200, 120 + (Hz.El[i] - S.HorizonClosedDeg) * 15);
                    ctx.DrawGeometry(Pal.B(Pal.A(alpha, Pal.Rgb(r, g, b))), null, Wedge(i * Horizon.Step - Horizon.Step / 2, i * Horizon.Step + Horizon.Step / 2, _R * 0.95, _R));
                }
            }
            if (StopAz.HasValue)
            {
                if (OverlapSpan > 0.5)
                    ctx.DrawGeometry(Pal.B(Pal.A(150, Pal.Orange)), null, Wedge(StopAz.Value, StopAz.Value + OverlapSpan, _R * 0.915, _R * 0.945));
                ctx.DrawLine(Pal.P(Pal.Red, 3), PolarPx(StopAz.Value, _R * 0.88), PolarPx(StopAz.Value, _R));
                if (OverlapSpan > 0.5) ctx.DrawLine(Pal.P(Pal.Red, 3), PolarPx(StopAz.Value + OverlapSpan, _R * 0.88), PolarPx(StopAz.Value + OverlapSpan, _R));   // 1.1.4: l'altro fine corsa
            }
        }

        void DrawSectors(DrawingContext ctx)
        {
            if (!S.ShowSectors) return;
            foreach (var s in S.Sectors)
            {
                var g = Wedge(s.From, s.To, 0, _R);
                ctx.DrawGeometry(Pal.B(Pal.A(48, Pal.Red)), Pal.P(Pal.A(160, Pal.Red), 1), g);
            }
        }

        void DrawLobe(DrawingContext ctx)
        {
            if (TargetAz.HasValue)
                RayLine(ctx, Pal.P(Pal.Orange, 1.6, Pal.Dash), TargetAz.Value);
            if (!AntennaAz.HasValue) return;
            for (int i = 0; i < S.Antennas.Count; i++)
            {
                var a = S.Antennas[i];
                Color c; try { c = Color.Parse(a.Color); } catch { c = Pal.Accent; }
                bool act = i == S.ActiveAntenna;
                double az = AntennaAz.Value + a.Offset, bw = a.BeamWidth;
                foreach (var dir in a.Bidirectional ? new[] { az, az + 180 } : new[] { az })
                {
                    if (S.ShowLobe) ctx.DrawGeometry(Pal.B(Pal.A(act ? 52 : 30, c)), Pal.P(Pal.A(act ? 120 : 70, c), 1), Wedge(dir - bw / 2, dir + bw / 2, 0, _R));
                    RayLine(ctx, Pal.P(act && Overlap ? Pal.Orange : c, act ? 2.4 : 1.4), dir);
                }
                if (S.Antennas.Count > 1) ctx.DrawText(Txt(a.Name, 10, c, true), RayPt(az, 0.55));
            }
            foreach (var x in Extra)
            {
                if (!x.Az.HasValue) continue;
                Color c; try { c = Color.Parse(x.Color); } catch { c = Pal.Orange; }
                if (S.ShowLobe) ctx.DrawGeometry(Pal.B(Pal.A(26, c)), Pal.P(Pal.A(90, c), 1), Wedge(x.Az.Value - S.Antenna.BeamWidth / 2, x.Az.Value + S.Antenna.BeamWidth / 2, 0, _R));
                RayLine(ctx, Pal.P(c, 1.8), x.Az.Value);
                ctx.DrawText(Txt(x.Name, 10, c, true), RayPt(x.Az.Value, 0.42));
            }
            ctx.DrawEllipse(Pal.B(Overlap ? Pal.Orange : Pal.Accent), Ecc ? Pal.P(Pal.Rgb(255, 255, 255), 1.5) : null, new Point(_sx, _sy), Ecc ? 6 : 4, Ecc ? 6 : 4);
        }

        void Dot(DrawingContext ctx, LatLon p, Color c, double r, string label)
        {
            var px = ProjPx(p, out bool inside);
            if (px == null || !inside) return;
            ctx.DrawEllipse(Pal.B(c), Pal.P(Pal.Dark ? Pal.Rgb(0, 0, 0) : Pal.Rgb(255, 255, 255), 1), px.Value, r, r);
            if (!string.IsNullOrEmpty(label)) ctx.DrawText(Txt(label, 10.5, Pal.Fore, true), new Point(px.Value.X + r + 2, px.Value.Y - 7));
        }

        void DrawObjects(DrawingContext ctx)
        {
            if (S.ShowSunMoon)
            {
                if (SunSub.HasValue) Dot(ctx, SunSub.Value, Pal.Rgb(255, 196, 0), 6, L.T("Sole"));
                if (MoonSub.HasValue) Dot(ctx, MoonSub.Value, Pal.Rgb(200, 200, 210), 5, L.T("Luna"));
            }
            if (SatTrack != null && SatTrack.Count > 1)
            {
                var pts = SatTrack.Select(p => ProjPx(p, out bool inside)).ToList();
                var pen = Pal.P(Pal.A(200, Pal.Violet), 1.3);
                for (int i = 1; i < pts.Count; i++)
                    if (pts[i - 1].HasValue && pts[i].HasValue &&
                        Math.Abs(pts[i].Value.X - pts[i - 1].Value.X) + Math.Abs(pts[i].Value.Y - pts[i - 1].Value.Y) < _R * 0.3)
                        ctx.DrawLine(pen, pts[i - 1].Value, pts[i].Value);
            }
            if (SatSub.HasValue) Dot(ctx, SatSub.Value, Pal.Violet, 5, SatName);
            if (Dx.HasValue)
            {
                GcLine(ctx, Pal.P(Pal.A(150, Pal.Green), 1.2), Dx.Value);
                Dot(ctx, Dx.Value, Pal.Green, 5, DxLabel);
            }
            if (Marker.HasValue)
            {
                GcLine(ctx, Pal.P(Pal.A(170, Pal.Red), 1.2), Marker.Value);
                Dot(ctx, Marker.Value, Pal.Red, 5, MarkerLabel);
            }
            if (MsAz.HasValue && Marker.HasValue)
            {
                RayLine(ctx, Pal.P(Pal.Orange, 1.6, Pal.Dash), MsAz.Value, 0.9);
                ctx.DrawText(Txt("MS HOT", 10, Pal.Orange, true), RayPt(MsAz.Value, 0.62));
            }
            if (TrackAz.HasValue)
            {
                var tc = MainWindow.TrackColor;
                RayLine(ctx, Pal.P(Pal.A(230, tc), 3), TrackAz.Value);
                ctx.DrawEllipse(Pal.B(tc), Pal.P(Pal.Rgb(255, 255, 255), 1.5), Ecc ? RayPt(TrackAz.Value, 0.9) : PolarPx(TrackAz.Value, _R), 7, 7);
                if (TrackLabel != "")
                {
                    var t = Txt(TrackLabel, 12, Pal.Rgb(255, 255, 255), true);
                    var c = RayPt(TrackAz.Value, 0.55);
                    double w = t.Width + 14, h = t.Height + 8;
                    var box = new Rect(Math.Clamp(c.X - w / 2, 2, Math.Max(2, Bounds.Width - w - 2)), Math.Clamp(c.Y - h / 2, 2, Math.Max(2, Bounds.Height - h - 2)), w, h);
                    ctx.DrawRectangle(Pal.B(Pal.A(235, tc)), Pal.P(Pal.Rgb(255, 255, 255), 1), box, 7, 7);
                    ctx.DrawText(t, new Point(box.X + 7, box.Y + 4));
                }
            }
            _lpBox = default;
            if (Marker.HasValue && MarkerAz.HasValue)
            {
                // percorso lungo: linea tratteggiata verso l'azimut opposto e un riquadro «LP» cliccabile sul bordo
                double lp = Geo.Norm360(MarkerAz.Value + 180);
                RayLine(ctx, Pal.P(Pal.A(150, Pal.Red), 1.2, Pal.Dash), lp);
                var t = Txt($"LP {lp:0}°", 11, Pal.Rgb(255, 255, 255), true);
                var c = RayPt(lp, 0.82);
                double w = t.Width + 12, h = t.Height + 6;
                _lpBox = new Rect(c.X - w / 2, c.Y - h / 2, w, h);
                ctx.DrawRectangle(Pal.B(Pal.A(220, Pal.Red)), Pal.P(Pal.Rgb(255, 255, 255), 1), _lpBox, 5, 5);
                ctx.DrawText(t, new Point(_lpBox.X + 6, _lpBox.Y + 3));
            }
        }

        void Tick(DrawingContext ctx, double az, Color c, string label)
        {
            ctx.DrawLine(Pal.P(c, 3), PolarPx(az, _R - 8), PolarPx(az, _R + 6));
            var t = Txt(label, 9.5, c, true);
            DrawCentered(ctx, t, PolarPx(az, _R - 16));
        }

        void DrawRim(DrawingContext ctx)
        {
            var pen = Pal.P(Pal.Muted, 1);
            for (int a = 0; a < 360; a += 10)
            {
                bool major = a % 30 == 0;
                ctx.DrawLine(pen, PolarPx(a, _R), PolarPx(a, _R + (major ? 6 : 3)));
                if (major)
                {
                    string s = a == 0 ? "N" : a == 90 ? "E" : a == 180 ? "S" : a == 270 ? "O" : a.ToString();
                    DrawCentered(ctx, Txt(s, 10.5, a % 90 == 0 ? Pal.Fore : Pal.Muted, a % 90 == 0), PolarPx(a, _R + 14));
                }
            }
            if (S.ShowSunMoon)
            {
                if (Sun.Valid && Sun.El > -1) Tick(ctx, Sun.Az, Pal.Rgb(230, 170, 0), "☀");
                if (MoonSky.Valid && MoonSky.El > -1) Tick(ctx, MoonSky.Az, Pal.Rgb(150, 150, 170), "☾");
            }
            if (SatSky.HasValue && SatSky.Value.El > -1) Tick(ctx, SatSky.Value.Az, Pal.Violet, "▲");
            if (SourceSky.HasValue && SourceSky.Value.El > -1) Tick(ctx, SourceSky.Value.Az, Pal.Cyan, "✦");
        }

        // ------------------------------------------------------------ mouse

        bool At(Point p, out double az, out LatLon geo, out double km)
        {
            az = 0; geo = default; km = 0;
            if (_proj == null) return false;
            double ux = (p.X - _cx) / _R, uy = (p.Y - _cy) / _R;
            bool ok = _proj.Inverse(ux, uy, out geo, out az, out km);
            if (Ecc) { az = Geo.Azimuth(Me, geo); km = Geo.DistKm(Me, geo); }   // 1.2: direzione e distanza sempre dalla stazione
            return ok;
        }

        protected override void OnPointerMoved(PointerEventArgs e)
        {
            base.OnPointerMoved(e);
            if (_dragStart.HasValue && e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            {
                var d = e.GetPosition(this) - _dragStart.Value;
                if (!_dragging && Math.Abs(d.X) + Math.Abs(d.Y) > 5) _dragging = true;
                if (_dragging) { _dragOff = d; _hover = ""; InvalidateVisual(); return; }
            }
            if (At(e.GetPosition(this), out double az, out var g, out double km))
                _hover = $"{Locator.FromLatLon(g.Lat, g.Lon, 8)} · {km:0.0} km · {az:0.0}°" + (Hz != null && Hz.Valid ? $" · orizzonte {Hz.At(az):0.0}°" : "");
            else _hover = "";
            InvalidateVisual();
        }

        protected override void OnPointerExited(PointerEventArgs e) { base.OnPointerExited(e); _hover = ""; InvalidateVisual(); }

        protected override void OnPointerPressed(PointerPressedEventArgs e)
        {
            base.OnPointerPressed(e);
            if (e.GetCurrentPoint(this).Properties.IsRightButtonPressed && RightClicked != null)
            {
                if (At(e.GetPosition(this), out double raz, out var rg, out double rkm)) { RightClicked.Invoke(raz, rg, rkm); e.Handled = true; }
                return;
            }
            if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
            var pos = e.GetPosition(this);
            if (_lpBox.Width > 0 && _lpBox.Contains(pos) && MarkerAz.HasValue) { LongPathClicked?.Invoke(Geo.Norm360(MarkerAz.Value + 180)); e.Handled = true; return; }
            if (!At(pos, out double az, out var g, out double km)) return;
            if (Ecc && e.ClickCount < 2)
            {
                // 1.2: nella eccentrica il clic si decide al rilascio: se il mouse si è spostato è un trascinamento del centro
                _dragStart = pos; _dragging = false; _dragProj = _proj; _dragOff = default;
                e.Pointer.Capture(this); e.Handled = true;
                return;
            }
            if (e.ClickCount >= 2 && e.KeyModifiers.HasFlag(KeyModifiers.Shift)) { Clicked?.Invoke(az, g, km); LongPathClicked?.Invoke(Geo.Norm360(az + 180)); return; }
            if (e.ClickCount >= 2) DoubleClicked?.Invoke(az, g, km);
            else Clicked?.Invoke(az, g, km);
        }

        protected override void OnPointerReleased(PointerReleasedEventArgs e)
        {
            base.OnPointerReleased(e);
            if (!_dragStart.HasValue) return;
            var start = _dragStart.Value; _dragStart = null;
            e.Pointer.Capture(null);
            if (_dragging && _dragProj != null)
            {
                var d = e.GetPosition(this) - start;
                _dragProj.Inverse(-d.X / _R, -d.Y / _R, out var nc, out _, out _);
                S.EccCenter = Locator.FromLatLon(nc.Lat, nc.Lon, 10);
                _dragging = false; _dragOff = default;
                Rebuild(); CenterChanged?.Invoke();
                return;
            }
            _dragging = false; _dragOff = default;
            if (At(start, out double az, out var g, out double km)) Clicked?.Invoke(az, g, km);
        }

        /// <summary>1.2: sposta il centro della eccentrica (locatore) e ridisegna.</summary>
        public void SetCenter(LatLon c) { S.EccCenter = Locator.FromLatLon(c.Lat, c.Lon, 10); Rebuild(); CenterChanged?.Invoke(); }

        /// <summary>1.2: centra la eccentrica a metà del lobo dell'antenna (o della direzione data).</summary>
        public void CenterOnLobe(double az)
        {
            double km = S.Continental.RadiusKm * 0.6;
            SetCenter(Geo.Destination(Me, az, km / Geo.R));
        }

        protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
        {
            base.OnPointerWheelChanged(e);
            if (S == null || S.MapMode == "mondiale") return;
            double f = e.Delta.Y > 0 ? 1 / 1.2 : 1.2;
            S.Continental.RadiusKm = Math.Max(150, Math.Min(20015, Math.Round(S.Continental.RadiusKm * f / 50) * 50));
            ZoomChanged?.Invoke();
            InvalidateVisual();
            e.Handled = true;
        }
    }
}
