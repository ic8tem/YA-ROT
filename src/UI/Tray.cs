// YA-ROT - icona nell'area di notifica (bozzetto approvato da IC8TEM il 10/12/2026): l'azimut dell'antenna scelta disegnato
// nell'icona (blu normale, arancione in overlap, rossa con un avviso o un settore vietato, grigia con il rotore scollegato),
// il suggerimento con i dettagli e il menu col tasto destro con STOP, Park, ±10°, memorie, zone, beacon, inseguimento,
// striscia, mappa, impostazioni, file di log e uscita. Con l'icona si può tenere nascosta la striscia e lavorare solo da qui.
// L'icona si ridisegna al massimo due volte al secondo e solo quando cambia.
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace YaRot
{
    public sealed class Tray : IDisposable
    {
        readonly MainWindow M;
        AppSettings S => M.S;
        TrayIcon _icon;
        TrayIcons _icons;
        NativeMenu _menu;
        string _lastKey = "";
        DateTime _last = DateTime.MinValue;

        public Tray(MainWindow m)
        {
            M = m;
            _menu = new NativeMenu();
            _menu.Opening += (_, _) => BuildMenu();
            BuildMenu();
            _icon = new TrayIcon { ToolTipText = "YA-ROT", Menu = _menu, IsVisible = true, Icon = Draw("---", Pal.Rgb(120, 128, 140)) };
            _icon.Clicked += (_, _) => M.ToggleFromTray();
            _icons = new TrayIcons { _icon };
            TrayIcon.SetIcons(Application.Current!, _icons);
            DiagLog.Write("icona", "icona nell'area di notifica attiva");
        }

        public void Dispose()
        {
            try { if (_icon != null) _icon.IsVisible = false; } catch { }
            try { TrayIcon.SetIcons(Application.Current!, new TrayIcons()); } catch { }
            try { _icon?.Dispose(); } catch { }
            _icon = null;
        }

        /// <summary>Icona quadrata con il numero (64×64, Windows la riduce alla misura della barra).</summary>
        static WindowIcon Draw(string text, Color back)
        {
            const int N = 64;
            var rtb = new RenderTargetBitmap(new PixelSize(N, N), new Vector(96, 96));
            using (var ctx = rtb.CreateDrawingContext())
            {
                ctx.DrawRectangle(new SolidColorBrush(back), null, new Rect(0, 0, N, N), 12, 12);
                double size = text.Length <= 2 ? 38 : text.Length == 3 ? 31 : 24;
                var ft = new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                    new Typeface(FontFamily.Default, FontStyle.Normal, FontWeight.Bold), size, Brushes.White);
                ctx.DrawText(ft, new Point((N - ft.Width) / 2, (N - ft.Height) / 2));
            }
            using var ms = new MemoryStream();
            rtb.Save(ms);
            ms.Position = 0;
            return new WindowIcon(ms);
        }

        /// <summary>Aggiorna numero, colore e suggerimento (chiamata a ogni aggiornamento della finestra).</summary>
        public void Update()
        {
            if (_icon == null) return;
            var az = M.AntennaAz;
            string num = az.HasValue ? Math.Round(az.Value).ToString("0", CultureInfo.InvariantCulture) : "---";
            if (num == "360") num = "0";
            Color col = !M.Rot.Connected ? Pal.Rgb(120, 128, 140) : M.HasAlert ? Pal.Rgb(178, 34, 34) : M.Rot.InOverlap ? Pal.Rgb(217, 123, 0) : Pal.Rgb(31, 111, 209);
            if (M.Rot.InOverlap && M.Rot.RotorAz.HasValue) num = Math.Round(M.Rot.RotorAz.Value).ToString("0", CultureInfo.InvariantCulture);
            string key = num + "|" + col;
            var now = DateTime.UtcNow;
            if (key != _lastKey && (now - _last).TotalMilliseconds >= 500)
            {
                _lastKey = key; _last = now;
                try { _icon.Icon = Draw(num, col); } catch (Exception ex) { ErrorLog.Write("icona", ex); }
            }
            try { _icon.ToolTipText = M.TrayText; } catch { }
        }

        static NativeMenuItem Item(string text, Action a, string key = null)
        {
            var it = new NativeMenuItem(L.T(text) + (key != null ? "\t" + key : ""));
            it.Click += (_, _) =>
            {
                DiagLog.Write("icona", "menu: " + text);
                try { a(); } catch (Exception ex) { ErrorLog.Write("menu dell'icona «" + text + "»", ex); }
            };
            return it;
        }

        void BuildMenu()
        {
            try
            {
                _menu.Items.Clear();
                var az = M.AntennaAz; var tgt = M.CommandedAntennaAz;
                var head = new NativeMenuItem("YA-ROT " + (az.HasValue ? az.Value.ToString("0.0", CultureInfo.InvariantCulture) + "°" : "---") + (tgt.HasValue ? " → " + tgt.Value.ToString("0", CultureInfo.InvariantCulture) + "°" : "")) { IsEnabled = false };
                _menu.Items.Add(head);
                _menu.Items.Add(new NativeMenuItemSeparator());
                _menu.Items.Add(Item("STOP", () => { M.Rot.Stop(); }, "Esc"));
                _menu.Items.Add(Item("Park", () => M.GoHeading(S.Rotor.ParkAz, null, "park"), "P"));
                _menu.Items.Add(Item("−10°", () => M.Nudge(-10), "←"));
                _menu.Items.Add(Item("+10°", () => M.Nudge(10), "→"));
                _menu.Items.Add(Item("−5°", () => M.Nudge(-5)));
                _menu.Items.Add(Item("+5°", () => M.Nudge(5)));
                _menu.Items.Add(Item("−2°", () => M.Nudge(-2)));
                _menu.Items.Add(Item("+2°", () => M.Nudge(2)));
                _menu.Items.Add(Item("−1°", () => M.Nudge(-1), "Maiusc+←"));
                _menu.Items.Add(Item("+1°", () => M.Nudge(1), "Maiusc+→"));
                _menu.Items.Add(new NativeMenuItemSeparator());
                for (int i = 0; i < S.Memories.Count; i++)
                {
                    var m = S.Memories[i]; var maz = M.MemoryAz(m);
                    _menu.Items.Add(Item("★ " + m.Name + (maz.HasValue ? $" {maz.Value:0}°" : ""), () => M.GoMemory(m), i < 9 ? (i + 1).ToString() : null));
                }
                // zone
                var zm = new NativeMenu();
                Zones.Set = S.ZoneSet;
                string cont = M.Continent;
                Locator.TryParse(S.Locator, out var me);
                foreach (var z in Zones.Home(cont, S.ZonesShown).Concat(Zones.Dx(cont, S.ZonesShown)))
                {
                    var zz = z;
                    zm.Items.Add(Item($"{z.Prefix} {z.City} {Geo.Azimuth(me, z.Pos):0}°", () => M.GoZone(zz)));
                }
                _menu.Items.Add(new NativeMenuItem(L.T("Zone")) { Menu = zm });
                // beacon raggiungibili
                var bm = new NativeMenu();
                if (Beacons.All.Count == 0) Beacons.LoadLocal();
                foreach (var b in BeaconWindow.Filtered(S).Take(25))
                {
                    var bb = b;
                    bm.Items.Add(Item($"{b.Call} {b.MHz.ToString("0.###", CultureInfo.InvariantCulture)} MHz {b.Az:0}°", () => M.GoTarget(bb.Az, null, $"{bb.Call} {bb.MHz.ToString("0.###", CultureInfo.InvariantCulture)} MHz")));
                }
                bm.Items.Add(new NativeMenuItemSeparator());
                bm.Items.Add(Item("Finestra dei beacon…", () => BeaconWindow.Open(M), "B"));
                _menu.Items.Add(new NativeMenuItem(L.T("Beacon")) { Menu = bm });
                _menu.Items.Add(new NativeMenuItemSeparator());
                // inseguimento
                var tm = new NativeMenu();
                foreach (var mode in M.TrackModes)
                {
                    var md = mode;
                    tm.Items.Add(new NativeMenuItem(L.T(mode)) { ToggleType = NativeMenuItemToggleType.Radio, IsChecked = M.TrackMode == mode });
                    ((NativeMenuItem)tm.Items[^1]).Click += (_, _) => M.SetTrackMode(md);
                }
                tm.Items.Add(new NativeMenuItemSeparator());
                var on = new NativeMenuItem(L.T("Insegui con il rotore")) { ToggleType = NativeMenuItemToggleType.CheckBox, IsChecked = M.TrackOn };
                on.Click += (_, _) => M.SetTrackOn(!M.TrackOn);
                tm.Items.Add(on);
                if (M.S.ModSky) tm.Items.Add(Item("☾ Finestra Luna", () => MoonWindow.Toggle(M)));
                _menu.Items.Add(new NativeMenuItem(L.T("Inseguimento") + ": " + L.T(M.TrackMode)) { Menu = tm });
                _menu.Items.Add(new NativeMenuItemSeparator());
                _menu.Items.Add(Item(M.StripVisible ? "Nascondi la striscia" : "Mostra la striscia", M.ToggleStrip));
                _menu.Items.Add(Item("Mappa", () => M.ShowMapWindow(true), "M"));
                _menu.Items.Add(Item("Impostazioni…", M.OpenSettings, "Ctrl+,"));
                _menu.Items.Add(Item("Apri il file di log", DiagLog.Open));
                _menu.Items.Add(new NativeMenuItemSeparator());
                _menu.Items.Add(Item("Chiudi YA-ROT", M.Quit));
            }
            catch (Exception ex) { ErrorLog.Write("menu dell'icona", ex); }
        }

        public void RefreshMenu() => BuildMenu();
    }
}
