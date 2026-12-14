// YA-ROT - parametri del controllore Prosistel (0.7.6): lettura (comando L) e scrittura nella EEPROM (comando W),
// come il programma «RotorVxxx» di Prosistel. Valori dal documento ufficiale «USB-RS232 philosophy» (CBOX 3.22).
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace YaRot
{
    public sealed class ProsistelWindow : Window
    {
        // nome, spiegazione, unità («t» = tempi in tacche da 1,64 ms mostrati in secondi)
        static readonly (string Name, string Help, string Unit)[] P =
        {
            ("MODE", "0 = nord-stop, 1 = sud-stop (2 = assoluto solo per la taratura)", ""),
            ("LOWLIM", "limite inferiore in gradi assoluti (0…500; di serie 70, con 500° di escursione 0)", "°"),
            ("HILIM", "limite superiore in gradi assoluti (di serie 430, con 500° di escursione 500)", "°"),
            ("REV_DELAY", "attesa prima di ripartire nel senso opposto (di serie 3 s)", "t"),
            ("ENA_PWM", "1 = partenza e arresto dolci (rampa PWM), 0 = bruschi", ""),
            ("PWM_ON_VALUE", "PWM: tempo acceso alla velocità massima (tacche da 1,64 ms)", ""),
            ("PWM_OFF_VALUE", "PWM: tempo spento alla velocità massima (tacche da 1,64 ms)", ""),
            ("RAMP", "gradi di rampa dopo la partenza e prima dell'arrivo", "°"),
            ("MIN_ON_VALUE", "PWM: tempo acceso minimo, velocità minima", ""),
            ("OPTIMIZE", "1 = percorso più corto usando l'extra-corsa", ""),
            ("PRESET_DELAY", "attesa dopo la manopola prima di partire (1…5 s)", "t"),
            ("POS_OFFSET", "correzione della posizione (−70…70°)", "°"),
            ("ROTATION_CHECK", "1 = ferma se il rotore gira nel senso sbagliato", ""),
            ("CHECK_ANGLE", "gradi nel senso sbagliato che fanno scattare il controllo (≥ 2)", "°"),
            ("ROTATION_TIMEOUT", "ferma se la posizione non cambia di 3° in questo tempo (di serie 5 s)", "t"),
        };

        readonly RotorController _rot;
        readonly TextBox[] _box = new TextBox[15];
        readonly TextBlock _info = U.Lbl("", 12, false, Pal.Muted);

        public static void Open(MainWindow m) => new ProsistelWindow(m.Rot).ShowDialog(m);

        ProsistelWindow(RotorController rot)
        {
            _rot = rot;
            Title = L.T("Parametri del controllore Prosistel");
            Width = 640; SizeToContent = SizeToContent.Height; CanResize = false;
            WindowStartupLocation = WindowStartupLocation.CenterOwner; Background = Pal.B(Pal.Back);
            var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("170,110,*"), Margin = new Thickness(0, 6) };
            for (int i = 0; i < 15; i++)
            {
                grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
                var n = U.Lbl(P[i].Name, 12, true, Pal.Fore); Grid.SetRow(n, i);
                _box[i] = new TextBox { Width = 100, FontSize = 12.5, Margin = new Thickness(0, 2), HorizontalAlignment = HorizontalAlignment.Left };
                Grid.SetRow(_box[i], i); Grid.SetColumn(_box[i], 1);
                var h = U.Lbl(P[i].Help + (P[i].Unit == "t" ? " · " + L.T("in secondi") : ""), 11, false, Pal.Muted); h.TextWrapping = TextWrapping.Wrap;
                Grid.SetRow(h, i); Grid.SetColumn(h, 2);
                grid.Children.Add(n); grid.Children.Add(_box[i]); grid.Children.Add(h);
            }
            _info.TextWrapping = TextWrapping.Wrap;
            var read = U.Pill("Leggi dal controllore", Read, true);
            var write = U.Pill("Scrivi nel controllore…", Write, false, Pal.Red);
            var close = U.Pill("Chiudi", Close);
            var row = U.Row(read, write, close); row.HorizontalAlignment = HorizontalAlignment.Right;
            var sp = new StackPanel { Spacing = 8, Margin = new Thickness(16, 12) };
            sp.Children.Add(U.Lbl("I parametri restano nella memoria del controllore. Con il dip-switch 1 acceso, MODE, LOWLIM, HILIM ed ENA_PWM li decide il dip-switch e la scrittura non li cambia.", 11.5, false, Pal.Muted));
            sp.Children.Add(grid); sp.Children.Add(_info); sp.Children.Add(row);
            Content = sp;
            Opened += (_, _) => { if (!_noRead) Read(); };
        }

        /// <summary>Per le schermate del wiki: valori di serie di un controllore D con 500° di escursione.</summary>
        public void FillExample()
        {
            string[] v = { "1", "0", "500", "3.0", "1", "100", "10", "10", "30", "1", "3.0", "0", "1", "2", "5.0" };
            for (int i = 0; i < 15; i++) _box[i].Text = v[i];
            _info.Text = L.F("Posizione {0}°, stato {1}, dip-switch {2}, fattore di taratura {3}", "040", L.T("fermo"), L.T("spento"), "8000");
        }

        public static ProsistelWindow ForShot(MainWindow m) { var w = new ProsistelWindow(m.Rot); w._noRead = true; return w; }
        bool _noRead;

        static string Sec(string ticks) => int.TryParse(ticks, out int t) ? (t * 1.64 / 1000).ToString("0.0#", CultureInfo.InvariantCulture) : ticks;
        static int Ticks(string sec) => (int)Math.Round((U.Num(sec) ?? 0) * 1000 / 1.64);

        async void Read()
        {
            _info.Text = L.T("lettura…");
            try
            {
                var d = await _rot.OnProsistel(p => p.ListParams());
                // d[0] posizione, d[1] stato, d[2…16] i 15 parametri scrivibili, d[17] dip-switch, d[18] taratura
                for (int i = 0; i < 15; i++)
                {
                    string v = d[i + 2].TrimStart('0'); if (v == "") v = "0";
                    if (P[i].Name == "POS_OFFSET" && int.TryParse(v, out int o)) v = ((short)o).ToString(CultureInfo.InvariantCulture);
                    _box[i].Text = P[i].Unit == "t" ? Sec(v) : v;
                }
                _info.Text = L.F("Posizione {0}°, stato {1}, dip-switch {2}, fattore di taratura {3}", d[0], d[1] == "B" ? L.T("in rotazione") : L.T("fermo"), d[17] == "00001" || d[17] == "1" ? L.T("acceso") : L.T("spento"), d[18].TrimStart('0'));
            }
            catch (Exception ex) { _info.Text = ex.Message; }
        }

        async void Write()
        {
            var v = new int[15];
            for (int i = 0; i < 15; i++)
            {
                string t = (_box[i].Text ?? "").Trim();
                if (P[i].Unit == "t") v[i] = Ticks(t);
                else if (!int.TryParse(t, out v[i])) { _info.Text = L.F("valore non valido per {0}", P[i].Name); return; }
            }
            if (v[1] >= v[2] || v[1] < 0 || v[2] > 500) { _info.Text = L.T("limiti non validi: LOWLIM deve essere minore di HILIM, tra 0 e 500"); return; }
            if (v[11] < -70 || v[11] > 70) { _info.Text = L.T("POS_OFFSET tra −70 e 70"); return; }
            var c = new Window { Title = "YA-ROT", Width = 420, SizeToContent = SizeToContent.Height, CanResize = false, WindowStartupLocation = WindowStartupLocation.CenterOwner, Background = Pal.B(Pal.Back) };
            bool ok = false;
            var sp = new StackPanel { Spacing = 10, Margin = new Thickness(16, 12) };
            sp.Children.Add(U.Lbl("Scrivo i parametri nella memoria del controllore Prosistel? Limiti e rampa sbagliati possono forzare il rotore e l'antenna.", 13, true, Pal.Fore));
            var r = U.Row(U.Pill("Sì, scrivi", () => { ok = true; c.Close(); }, false, Pal.Red), U.Pill("No", () => c.Close()));
            r.HorizontalAlignment = HorizontalAlignment.Right; sp.Children.Add(r); c.Content = sp;
            await c.ShowDialog(this);
            if (!ok) return;
            _info.Text = L.T("scrittura…");
            try { await _rot.OnProsistel(p => { p.WriteParams(v); return 0; }); _info.Text = L.T("parametri scritti"); Read(); }
            catch (Exception ex) { _info.Text = ex.Message; }
        }
    }
}
