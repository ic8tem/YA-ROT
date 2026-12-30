// YA-ROT - impostazioni: stazione, rotore, mappe (continentale e mondiale), limiti e orizzonte, UDP e programmi FT8, dati.
using System.Globalization;
using System.IO.Ports;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Threading;

namespace YaRot
{
    public sealed class SettingsWindow : Window
    {
        readonly AppSettings S;
        readonly HttpClient Http;
        readonly RotorController Rot;
        readonly List<Action> _save = new List<Action>();
        public bool Saved, RotorChanged;
        public bool RedoFirstRun { get; private set; }
        public Horizon Horizon;
        CancellationTokenSource _hzCts;
        public TabControl Tabs;

        // ------------------------------------------------------------ 0.7.6: esporta, importa, copia da PstRotator

        async void ExportSettings()
        {
            try
            {
                S.Save();
                var f = await StorageProvider.SaveFilePickerAsync(new Avalonia.Platform.Storage.FilePickerSaveOptions
                { Title = L.T("Esporta impostazioni"), SuggestedFileName = $"YA-ROT-impostazioni-{DateTime.Now:yyyyMMdd}.json", DefaultExtension = "json" });
                var p = f?.TryGetLocalPath();
                if (p == null) return;
                File.Copy(AppSettings.FilePath, p, true);
                Info(L.F("Impostazioni esportate in {0}", p));
            }
            catch (Exception ex) { Info(ex.Message); }
        }

        async void ImportSettings()
        {
            try
            {
                var f = await StorageProvider.OpenFilePickerAsync(new Avalonia.Platform.Storage.FilePickerOpenOptions { Title = L.T("Importa impostazioni"), AllowMultiple = false });
                var p = f.Count > 0 ? f[0].TryGetLocalPath() : null;
                if (p == null) return;
                var test = System.Text.Json.JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(p), new System.Text.Json.JsonSerializerOptions { IncludeFields = true, NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowNamedFloatingPointLiterals });
                if (test == null) throw new InvalidDataException(L.T("file di impostazioni non valido"));
                File.Copy(AppSettings.FilePath, AppSettings.FilePath + ".prima-di-importare", true);
                File.Copy(p, AppSettings.FilePath, true);
                // si riparte con le impostazioni nuove, senza riscriverle con quelle in memoria
                MainWindow.Current?.RestartWithoutSaving(L.T("Impostazioni importate: YA-ROT si riavvia"));
                Close();
            }
            catch (Exception ex) { Info(L.F("Importazione non riuscita: {0}", ex.Message)); }
        }

        async void ImportPst()
        {
            string file = PstImport.Candidates().FirstOrDefault();
            if (file == null)
            {
                var f = await StorageProvider.OpenFilePickerAsync(new Avalonia.Platform.Storage.FilePickerOpenOptions { Title = "PstRotatorAz.ini", AllowMultiple = false });
                file = f.Count > 0 ? f[0].TryGetLocalPath() : null;
                if (file == null) return;
            }
            var found = PstImport.Read(file);
            var w = new Window { Title = L.T("Copia da PstRotator"), Width = 560, SizeToContent = SizeToContent.Height, CanResize = false, WindowStartupLocation = WindowStartupLocation.CenterOwner, Background = Pal.B(Pal.Back) };
            var cLoc = U.Check("Locatore", found.Locator != ""); cLoc.IsEnabled = found.Locator != "";
            var cPre = U.Check("Preset come memorie ★", found.Presets.Count > 0); cPre.IsEnabled = found.Presets.Count > 0;
            var cRel = U.Check("Scheda relè KMTronic e nomi", found.RelayHost != ""); cRel.IsEnabled = found.RelayHost != "";
            var txt = U.Lbl(found.Summary(), 12, false, Pal.Fore); txt.TextWrapping = TextWrapping.Wrap;
            var sp = new StackPanel { Spacing = 8, Margin = new Thickness(16, 12) };
            sp.Children.Add(txt); sp.Children.Add(cLoc); sp.Children.Add(cPre); sp.Children.Add(cRel);
            var other = U.Pill("Altro file…", async () =>
            {
                var f = await w.StorageProvider.OpenFilePickerAsync(new Avalonia.Platform.Storage.FilePickerOpenOptions { Title = "PstRotatorAz.ini", AllowMultiple = false });
                var p = f.Count > 0 ? f[0].TryGetLocalPath() : null;
                if (p == null) return;
                found = PstImport.Read(p); txt.Text = found.Summary();
                cLoc.IsChecked = cLoc.IsEnabled = found.Locator != ""; cPre.IsChecked = cPre.IsEnabled = found.Presets.Count > 0; cRel.IsChecked = cRel.IsEnabled = found.RelayHost != "";
            });
            var row = U.Row(other, U.Pill("Copia", () =>
            {
                var done = PstImport.Apply(found, S, cLoc.IsChecked == true, cPre.IsChecked == true, cRel.IsChecked == true);
                S.Save();
                Info(done == "" ? L.T("niente da copiare") : L.F("Copiato da PstRotator: {0}", done));
                w.Close();
                // le impostazioni copiate valgono subito: si chiude senza riscriverle con i campi di questa finestra
                if (done != "") { Saved = true; RotorChanged = true; Close(); }
            }, true), U.Pill("Annulla", () => w.Close()));
            row.HorizontalAlignment = HorizontalAlignment.Right; sp.Children.Add(row);
            w.Content = sp;
            await w.ShowDialog(this);
        }

        void Info(string t) { if (InfoLabel != null) InfoLabel.Text = t; MainWindow.Current?.Note(t); }
        TextBlock InfoLabel;

        public SettingsWindow(AppSettings s, HttpClient http, RotorController rot, Horizon hz, List<string> log)
        {
            // 0.7.2: su alcuni desktop Linux (KDE) il dialogo si apriva dietro la mappa e la bloccava: lo si porta davanti
            Opened += (_, _) => { Activate(); Topmost = true; Avalonia.Threading.Dispatcher.UIThread.Post(() => Topmost = false, Avalonia.Threading.DispatcherPriority.Background); };
            S = s; Http = http; Rot = rot;
            Title = "YA-ROT – " + L.T("impostazioni");
            Width = 640; Height = 560; MinWidth = 560; MinHeight = 420;
            Background = Pal.B(Pal.Back);
            WindowStartupLocation = WindowStartupLocation.CenterOwner;

            var tabs = Tabs = new TabControl { Padding = new Thickness(4) };
            tabs.ItemsSource = new[]
            {
                Tab("Stazione", Station()),
                Tab("Viste e moduli", ViewsTab()),
                Tab("Antenne", AntennasTab()),
                Tab("Zone", ZonesTab()),
                Tab("Rotore", RotorTab()),
                Tab("Mappe", Maps()),
                Tab("Limiti e orizzonte", Limits(hz)),
                Tab("UDP e FT8", UdpTab()),
                Tab("Relè", RelayTab()),
                Tab("Memorie e altro", MemoryTab()),
                Tab("Dati", DataTab()),
                Tab("Registro", LogTab(log)),
            };
            Action openHelp = () =>
            {
                string[] pages = { "Primo-avvio", "Strisce", "Antenne", "Zone", "Rotori", "Mappa", "Limiti-e-overlap", "Altri-programmi", "Rele", "Memorie", "Dati-e-file", "Dati-e-file" };
                HelpWindow.Open(S, this, pages[Math.Max(0, Math.Min(pages.Length - 1, tabs.SelectedIndex))]);
            };
            var help = U.Pill("?", openHelp, false, null, "Aiuto su questa pagina (F1)");
            KeyDown += (_, e) => { if (e.Key == Avalonia.Input.Key.F1) openHelp(); };
            var ok = U.Pill("Salva", () => { foreach (var a in _save) a(); Saved = true; Close(); }, true);
            var cancel = U.Pill("Annulla", () => Close());
            InfoLabel = U.Lbl("", 11.5, false, Pal.Muted); InfoLabel.TextWrapping = TextWrapping.Wrap; InfoLabel.MaxWidth = 520; InfoLabel.VerticalAlignment = VerticalAlignment.Center;
            // 1.0.2 (IC8TEM 15/12/2026): impostazioni di base; le altre dietro «Mostra le avanzate»
            var adv = U.Check("Mostra le avanzate", S.ShowAdvanced);
            ToolTip.SetTip(adv, L.T("Di serie si vedono solo le impostazioni di base; le avanzate (zone, mappe, dati, registro, pagina web, altri rotori, beacon…) restano valide anche quando sono nascoste"));
            adv.IsCheckedChanged += (_, _) => { S.ShowAdvanced = adv.IsChecked == true; ApplyAdvanced(); };
            var bottom = U.Row(adv, InfoLabel, help, ok, cancel); bottom.HorizontalAlignment = HorizontalAlignment.Right; bottom.Margin = new Thickness(8);
            var dp = new DockPanel();
            DockPanel.SetDock(bottom, Dock.Bottom); dp.Children.Add(bottom);
            dp.Children.Add(tabs);
            Content = dp;
            ApplyAdvanced();
            Closing += (_, _) => { try { _hzCts?.Cancel(); } catch { } };
        }

        static readonly string[] AdvancedTabs = { "Zone", "Mappe", "Dati", "Registro" };
        static readonly string[] AdvancedCards =
        {
            "Città", "Altri rotori, mossi insieme al principale", "Comandi dai programmi (porte UDP)",
            "Controllo esterno rotctld (TCP)", "Pagina web", "Percorsi a tappe", "Parcheggio automatico",
            "N1MM Logger+ in tutte e due le direzioni", "Mappa grande e monitor 4K", "Beacon", "CALL3.TXT (nominativo → locatore)", "Satelliti"
        };

        /// <summary>1.0.2: nasconde o mostra schede e riquadri avanzati (restano attivi anche nascosti).</summary>
        void ApplyAdvanced()
        {
            bool show = S.ShowAdvanced;
            var advTabs = AdvancedTabs.Select(L.T).ToHashSet();
            var advCards = AdvancedCards.Select(L.T).ToHashSet();
            foreach (var t in Tabs.Items.OfType<TabItem>())
            {
                if (t.Header is TextBlock h && advTabs.Contains(h.Text)) t.IsVisible = show;
                Walk(t.Content as Control);
            }
            if (Tabs.SelectedItem is TabItem sel && !sel.IsVisible) Tabs.SelectedIndex = 0;
            void Walk(Control c)
            {
                switch (c)
                {
                    case null: return;
                    case Border b when b.Child is StackPanel sp && sp.Children.Count > 0 && sp.Children[0] is TextBlock tb && advCards.Contains(tb.Text):
                        b.IsVisible = show; return;
                    case Decorator d: Walk(d.Child); return;
                    case ContentControl cc: Walk(cc.Content as Control); return;
                    case Panel p: foreach (var ch in p.Children) Walk(ch); return;
                }
            }
        }

        static TabItem Tab(string name, Control content) => new TabItem
        {
            Header = new TextBlock { Text = L.T(name), FontSize = 13 },
            Content = new ScrollViewer { Content = new Border { Padding = new Thickness(10, 6), Child = content } }
        };

        TextBox Text(string v, double w = 200) => U.Box(v, w);
        static string N(double v) => v.ToString("0.###", CultureInfo.InvariantCulture);
        static double D(TextBox t, double def) => U.Num(t.Text) ?? def;

        // ------------------------------------------------------------ stazione

        Control Station()
        {
            var sp = new StackPanel { Spacing = 4 };
            var call = Text(S.Call, 140);
            var station = new StationPanel(S, Http);
            // vuoto = automatica (suolo Copernicus + antenna sul suolo); se la scrivi tu, vale quella
            var h = Text(S.HeightManual ? N(S.HeightM) : "", 80); h.Watermark = L.F("auto {0}", N(Math.Round(S.HeightM)));
            var f = Text(N(S.FreqMHz), 100);
            var theme = U.Combo(Pal.SchemaNames, Pal.SchemaNames[Math.Max(0, Math.Min(Pal.SchemaNames.Length - 1, S.Schema))], 220); theme.ItemTemplate = U.TrTemplate;
            var auto = U.Check("Collega il rotore all'avvio", S.AutoConnect);
            sp.Children.Add(U.Field("Nominativo", call));
            sp.Children.Add(station);
            sp.Children.Add(U.Field("Antenna s.l.m. a mano (m)", h, "Se la scrivi vale questa, anche se la quota del suolo è nota; vuoto = suolo (Copernicus) + antenna sul suolo"));
            sp.Children.Add(U.Field("Frequenza di lavoro (MHz)", f, "Per i flussi indicativi delle radiosorgenti"));
            sp.Children.Add(U.Field("Tema", theme));
            var langs = L.All.Select(x => x[1]).ToList();
            var lang = U.Combo(langs, L.All[Math.Max(0, L.IndexOf(L.Code))][1], 220);
            sp.Children.Add(U.Field("Lingua", lang, "Vale dal prossimo avvio del programma"));
            sp.Children.Add(auto);
            // 0.7.2: la prima configurazione si può rifare; e si vede dove sta il file delle impostazioni
            sp.Children.Add(U.Row(U.Pill("Rifai la prima configurazione…", () => { RedoFirstRun = true; Close(); }, false, null, "Riapre la finestra di benvenuto: stazione, locatore, rotore, vista e tema")));
            sp.Children.Add(U.Lbl(L.F("Impostazioni salvate in {0}", AppSettings.FilePath), 11, false, Pal.Muted));
            // 0.7.6: esporta e importa tutte le impostazioni (per passarle a un altro PC o al Raspberry); PstRotatorAz.ini
            sp.Children.Add(U.Row(
                U.Pill("Esporta impostazioni…", ExportSettings, false, null, "Salva tutte le impostazioni in un file .json"),
                U.Pill("Importa impostazioni…", ImportSettings, false, null, "Carica le impostazioni da un file .json esportato da YA-ROT"),
                U.Pill("Copia da PstRotator…", ImportPst, false, null, "Legge PstRotatorAz.ini e copia locatore, preset, relè e porte")));
            _save.Add(() =>
            {
                S.Call = (call.Text ?? "").Trim().ToUpperInvariant();
                var manual = U.Num(h.Text);
                S.HeightManual = manual.HasValue;
                if (manual.HasValue) S.HeightM = manual.Value;
                station.Save();   // senza valore a mano, se la quota del suolo è nota l'altezza sul mare diventa suolo + antenna
                DiagLog.Write("stazione", $"antenna s.l.m. {S.HeightM:0.#} m ({(S.HeightManual ? "a mano" : "suolo + antenna")})");
                S.FreqMHz = D(f, S.FreqMHz);
                S.Schema = Math.Max(0, theme.SelectedIndex); S.AutoConnect = auto.IsChecked == true;
                if (lang.SelectedIndex >= 0) S.Language = L.All[lang.SelectedIndex][0];
            });
            return sp;
        }

        // ------------------------------------------------------------ viste e moduli

        Control ViewsTab()
        {
            var sp = new StackPanel { Spacing = 6 };
            // 1.0.2: anche «solo fascione», senza la finestra con la mappa (si apre a richiesta con il pulsante Mappa)
            string[] views = { "Fascia orizzontale e finestra con la mappa", "Fascia verticale e finestra con la mappa", "Solo la finestra con la mappa", "Solo il fascione orizzontale", "Solo il fascione verticale" };
            var view = U.Combo(views, S.View == "orizzontale" ? views[3] : S.View == "verticale" ? views[4] : S.SideStrip == "orizzontale" ? views[0] : S.SideStrip == "verticale" ? views[1] : views[2], 330); view.ItemTemplate = U.TrTemplate;
            var edgeH = U.Combo(new[] { "basso", "alto" }, S.StripEdgeH, 100);
            var edgeV = U.Combo(new[] { "destra", "sinistra" }, S.StripEdgeV, 100);
            var dialKm = Text(S.DialRadiusKm <= 0 ? "0" : N(S.DialRadiusKm), 90);
            var showKm = U.Check("Scrivi la distanza in km nell'orologio", S.DialShowKm);
            var floatS = U.Check("La finestra a lato si sposta liberamente sullo schermo (stessa misura, senza aggancio ai bordi)", S.StripFloat);
            var stripOp = Text(S.StripOpacity.ToString(), 60);
            _save.Add(() => S.StripOpacity = int.TryParse(stripOp.Text, out int so) ? Math.Clamp(so, 40, 100) : 100);
            var stripH = Text(S.StripHPx.ToString(), 70); var stripW = Text(S.StripWPx.ToString(), 70);
            sp.Children.Add(U.Card("Vista all'avvio",
                U.Field("Vista", view, "La fascia occupa meno del 15% di uno schermo 1366×768 e resta in primo piano; mappa e fascia si riducono a icona ognuna per conto suo. Con «Solo il fascione» la mappa non si apre all'avvio: la apri quando vuoi con il pulsante Mappa del fascione"),
                floatS,
                U.Field("Opacità della fascia (%)", stripOp, "100 = piena; 40…90 = semitrasparente, si vede cosa c'è sotto (vale dalla prossima apertura della fascia)"),
                U.Field("Striscia orizzontale sul bordo", edgeH),
                U.Field("Striscia verticale sul bordo", edgeV),
                U.Field("Striscia orizzontale: altezza e larghezza (px)", U.Row(stripH, U.Lbl("×", 12), stripW), "Altezza da 80 a 260 px; larghezza 0 = tutto lo schermo. Si regolano anche trascinando i bordi della striscia (doppio clic sul bordo = misure di serie) e la striscia si sposta trascinandola"),
                U.Field("Orologio: raggio della mappa (km)", dialKm, "0 = mondo intero; si cambia anche con la rotellina sull'orologio"),
                showKm));
            var mSat = U.Check("Satelliti (TLE CelesTrak, frequenze SatNOGS)", S.ModSatellites);
            var mSky = U.Check("Luna, Sole e radiosorgenti", S.ModSky);
            var mProp = U.Check("Propagazione: MUF/foF2 di KC2G e ovale aurorale NOAA", S.ModProp);
            var mUdp = U.Check("Comandi UDP e programmi FT8 (PstRotator, N1MM, Win-Test, AirScout, WSJT-X…)", S.ModUdp);
            var mHz = U.Check("Orizzonte dal terreno", S.ModHorizon);
            var mTray = U.Check("Icona con l'azimut nell'area di notifica (Windows), nell'area di stato (Linux) o nella barra dei menu (Mac)", S.ModTray);
            var mRel = U.Check("Scheda relè (KMTronic, Modbus)", S.ModRelays);
            var mAuto = U.Check("Avvia YA-ROT con il sistema operativo (Windows, Linux, Mac)", S.AutoStartOs || Autostart.IsEnabled());
            if (Instance.N > 1)
            {
                // 1.0.7: parte con il sistema solo la prima istanza, che poi avvia le altre configurate
                mAuto.IsChecked = false; mAuto.IsEnabled = false;
                ToolTip.SetTip(mAuto, L.T("Con il sistema parte solo la prima istanza, che poi avvia le altre configurate: si sceglie nelle impostazioni della prima"));
            }
            var alpha = Text(S.OverlayAlpha.ToString(), 60);
            sp.Children.Add(U.Card("Moduli (quello che spegni non si vede e non scarica niente)", mSat, mSky, mProp, U.Field("Opacità della propagazione (%)", alpha), mUdp, mHz, mRel, mTray, mAuto));
            _save.Add(() =>
            {
                S.View = view.SelectedIndex == 3 ? "orizzontale" : view.SelectedIndex == 4 ? "verticale" : "mappa";
                S.SideStrip = view.SelectedIndex == 0 ? "orizzontale" : view.SelectedIndex == 1 ? "verticale" : ""; S.StripFloat = floatS.IsChecked == true;
                S.StripEdgeH = edgeH.SelectedItem as string ?? "basso"; S.StripEdgeV = edgeV.SelectedItem as string ?? "destra";
                int sh = (int)D(stripH, 108), sw = (int)D(stripW, 0);
                if (sh != S.StripHPx || sw != S.StripWPx) { S.StripHPx = Math.Max(80, Math.Min(260, sh)); S.StripWPx = sw < 300 ? 0 : sw; if (S.StripWPx == 0) S.StripXPx = -1; }
                double k = D(dialKm, 0); S.DialRadiusKm = k < 100 ? 0 : k; S.DialShowKm = showKm.IsChecked == true;
                S.ModSatellites = mSat.IsChecked == true; S.ModSky = mSky.IsChecked == true; S.ModProp = mProp.IsChecked == true;
                S.ModUdp = mUdp.IsChecked == true; S.ModHorizon = mHz.IsChecked == true; S.ModRelays = mRel.IsChecked == true; S.ModTray = mTray.IsChecked == true;
                bool auto = mAuto.IsChecked == true;
                if (Instance.N == 1 && (auto != Autostart.IsEnabled() || auto != S.AutoStartOs))
                {
                    var err = Autostart.Set(auto);
                    if (err == "") S.AutoStartOs = auto;
                    else ((Avalonia.Application.Current?.ApplicationLifetime as Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime)?.MainWindow as MainWindow)?.Alert(L.F("Avvio automatico non impostato: {0}", err));
                }
                S.OverlayAlpha = (int)Math.Max(10, Math.Min(100, D(alpha, 70)));
            });
            return sp;
        }

        // ------------------------------------------------------------ antenne sul rotore

        Control AntennasTab()
        {
            var sp = new StackPanel { Spacing = 6 };
            sp.Children.Add(U.Lbl("Fino a 4 antenne sullo stesso rotore. L'offset è l'angolo di cui l'antenna è girata rispetto alla direzione del rotore (0…359°): un dipolo montato a 120° dalla yagi ha offset 120. «Punta con» sceglie l'antenna che si punta.", 12, false, Pal.Muted));
            sp.Children.Add(U.Lbl("Per correggere il Nord del rotore (il rotore legge un azimut diverso da quello vero) non usare l'offset dell'antenna: usa Impostazioni › Rotore › «Correzione azimut del rotore», in cima alla pagina.", 12, true, Pal.Orange));
            string[] colors = { "#1F6FD1", "#D97B00", "#139650", "#7C3AED", "#B22222", "#008CA0" };
            var rows = new List<(CheckBox use, TextBox name, TextBox off, TextBox bw, CheckBox bi, ComboBox col)>();
            for (int i = 0; i < 4; i++)
            {
                var a = i < S.Antennas.Count ? S.Antennas[i] : new AntennaDef { Name = "Antenna " + (i + 1), Color = colors[i] };
                var use = U.Check("", i < S.Antennas.Count); use.IsEnabled = i > 0;
                var name = Text(a.Name, 150); var off = Text(N(a.Offset), 55); var bw = Text(N(a.BeamWidth), 50);
                var bi = U.Check("bidir.", a.Bidirectional);
                var col = U.Combo(colors, colors.Contains(a.Color) ? a.Color : colors[i], 100);
                rows.Add((use, name, off, bw, bi, col)); _antOff.Add(off);
                sp.Children.Add(U.Card(i == 0 ? "Antenna 1 (riferimento del rotore)" : L.F("Antenna {0}", i + 1),
                    U.Row(use, name, U.Lbl("offset°", 11.5), off, U.Lbl("lobo°", 11.5), bw, bi, col)));
            }
            _save.Add(() =>
            {
                var list = new List<AntennaDef>();
                foreach (var r in rows)
                {
                    if (!(r.use.IsChecked == true) && list.Count > 0) continue;
                    list.Add(new AntennaDef
                    {
                        Name = string.IsNullOrWhiteSpace(r.name.Text) ? "Antenna " + (list.Count + 1) : r.name.Text.Trim(),
                        Offset = Geo.Norm360(D(r.off, 0)), BeamWidth = Math.Max(1, Math.Min(360, D(r.bw, 32))),
                        Bidirectional = r.bi.IsChecked == true, Color = r.col.SelectedItem as string ?? "#1F6FD1"
                    });
                }
                S.Antennas = list;
                S.ActiveAntenna = Math.Min(S.ActiveAntenna, list.Count - 1);
            });
            return sp;
        }

        // ------------------------------------------------------------ zone

        Control ZonesTab()
        {
            var sp = new StackPanel { Spacing = 6 };
            string[] sets = { "Le più popolose (di serie)", "Elenco completo di capitali e città (per es. 50 MHz)", "Le mie zone (spunta qui sotto)" };
            var set = U.Combo(sets, S.ZoneSet == "completo" ? sets[1] : S.ZoneSet == "mio" ? sets[2] : sets[0], 360);
            var conts = new List<string> { "Automatico (dal nominativo o dal locatore)" };
            conts.AddRange(Zones.ContNames.Select(k => k.Key + " – " + k.Value));
            var cont = U.Combo(conts, S.Continent == "" ? conts[0] : conts.FirstOrDefault(c => c.StartsWith(S.Continent)) ?? conts[0], 300);
            string auto = Zones.ContinentOf(S.Call, Locator.TryParse(S.Locator, out var me) ? me : null);
            sp.Children.Add(U.Card("Zone di puntamento",
                U.Field("Elenco", set),
                U.Field("Il mio continente", cont, "Dal cty.dat (AD1C) in base al nominativo; senza nominativo dalla posizione del locatore"),
                U.Lbl(L.F("Riconosciuto: {0}. Le zone del tuo continente vanno nella riga regionale, le altre tra le DX; il resto in «Altre zone…».", L.T(Zones.ContNames.TryGetValue(auto, out var an) ? an : auto)), 11.5, false, Pal.Muted)));
            // le spunte mostrano l'elenco in uso: tutte con l'elenco completo, quelle scelte con «le mie», altrimenti quelle di serie
            var shown = S.ZoneSet == "completo" ? Zones.All.Select(Zones.Key).ToList()
                      : S.ZoneSet == "mio" && S.ZonesShown.Count > 0 ? S.ZonesShown : Zones.Defaults(S.Continent != "" ? S.Continent : auto);
            // città (Natural Earth, scaricate una volta); 1.0.5: criterio HF (capitali) o VHF (entro un raggio)
            var cShow = U.Check("Mostra le città come pillole", S.CitiesShow);
            var cCount = U.Box(S.CitiesCount.ToString(CultureInfo.InvariantCulture), 60, "12");
            string[] modes = { "Solo la mia nazione", "Capitali del mondo (criterio HF)", "Città importanti vicine (criterio VHF)" };
            var cMode = U.Combo(modes, Cities.Mode(S) switch { "hf" => modes[1], "vhf" => modes[2], _ => modes[0] }, 330);
            cMode.ItemTemplate = U.TrTemplate;
            int mode0 = cMode.SelectedIndex;   // finché non si sceglie, la finestra principale continua a chiederlo
            var kms = Cities.KmChoices.Select(k => k.ToString(CultureInfo.InvariantCulture) + " km").ToList();
            var cKm = U.Combo(kms, Cities.Km(S).ToString(CultureInfo.InvariantCulture) + " km", 120);
            var countries = new List<string> { L.T("Automatica (dal locatore)") };
            countries.AddRange(Cities.Countries());
            var cCountry = U.Combo(countries, S.CitiesCountry != "" && countries.Contains(S.CitiesCountry) ? S.CitiesCountry : countries[0], 300);
            string autoCountry = Locator.TryParse(S.Locator, out var meC) ? Cities.CountryNear(meC) : "";
            var fKm = U.Field("Raggio (VHF)", cKm, "Le città più importanti entro questa distanza dalla stazione; le capitali per prime");
            var fCountry = U.Field("Nazione", cCountry);
            void ModeVis() { fKm.IsVisible = cMode.SelectedIndex == 2; fCountry.IsVisible = cMode.SelectedIndex == 0; }
            cMode.SelectionChanged += (_, _) => ModeVis();
            ModeVis();
            sp.Children.Add(U.Card("Città", cShow,
                U.Field("Quali città", cMode, "HF: una capitale per ogni nazione del mondo. VHF: le città più importanti attorno alla stazione"),
                fKm, fCountry,
                U.Field("Quante come pillole", cCount, "Le più importanti diventano pillole, le altre vanno nella tendina «Altre città…»"),
                U.Lbl(Cities.All.Count == 0 ? (Cities.Status != "" ? Cities.Status : L.T("L'elenco delle città (Natural Earth) si scarica al primo uso.")) :
                    L.F("Riconosciuta dal locatore: {0}. Le città a meno di 25 km dalla stazione non si mostrano.", autoCountry), 11.5, false, Pal.Muted)));
            _save.Add(() =>
            {
                S.CitiesShow = cShow.IsChecked == true;
                if (int.TryParse(cCount.Text, out int n)) S.CitiesCount = Math.Clamp(n, 1, 100);
                if (S.CitiesMode != "" || cMode.SelectedIndex != mode0) S.CitiesMode = cMode.SelectedIndex switch { 1 => "hf", 2 => "vhf", _ => "nazione" };
                S.CitiesKm = Cities.KmChoices[Math.Clamp(cKm.SelectedIndex, 0, Cities.KmChoices.Length - 1)];
                S.CitiesCountry = cCountry.SelectedIndex <= 0 ? "" : cCountry.SelectedItem as string ?? "";
            });
            var initial = new HashSet<string>(shown);
            var checks = new List<(Zone z, CheckBox c)>();
            foreach (var g in Zones.All.GroupBy(z => z.Cont))
            {
                var wp = new WrapPanel();
                foreach (var z in g)
                {
                    var c = U.Check(z.Prefix + " " + z.City, shown.Contains(Zones.Key(z)));
                    c.Width = 170; checks.Add((z, c)); wp.Children.Add(c);
                }
                sp.Children.Add(U.Card(Zones.ContNames[g.Key], wp));
            }
            _save.Add(() =>
            {
                S.ZoneSet = set.SelectedIndex == 1 ? "completo" : set.SelectedIndex == 2 ? "mio" : "popolose";
                S.Continent = cont.SelectedIndex <= 0 ? "" : (cont.SelectedItem as string ?? "").Substring(0, 2);
                var mine = checks.Where(x => x.c.IsChecked == true).Select(x => Zones.Key(x.z)).ToList();
                // se hai cambiato le spunte valgono le tue, qualunque elenco fosse scelto (prima con «completo» venivano ignorate)
                bool changed = !new HashSet<string>(mine).SetEquals(initial);
                if (changed) { S.ZoneSet = "mio"; S.ZonesShown = mine; }
                else if (S.ZoneSet == "mio") S.ZonesShown = mine;
                DiagLog.Write("zone", $"elenco {S.ZoneSet} · {S.ZonesShown.Count} zone scelte");
            });
            return sp;
        }

        // ------------------------------------------------------------ rotore

        readonly List<TextBox> _antOff = new List<TextBox>();   // 1.3: caselle offset delle antenne, per «Sposta nella correzione del rotore»

        Control RotorTab()
        {
            var r = S.Rotor;
            var sp = new StackPanel { Spacing = 4 };
            var type = U.Combo(Rotor.Types, Rotor.Types.FirstOrDefault(t => t == r.Type || (r.Type.StartsWith("rotctld") && t.StartsWith("rotctld"))) ?? Rotor.Types[0], 240);
            var port = SerialPorts.Combo(r.Port, OperatingSystem.IsWindows() ? 120 : 220);
            var baud = U.Combo(new[] { "600", "1200", "2400", "4800", "9600", "19200", "38400", "57600", "115200" }, r.Baud.ToString(), 100);
            var dtr = U.Check("DTR", r.Dtr); var rts = U.Check("RTS", r.Rts);
            var el = U.Check("Il rotore ha anche l'elevazione", r.HasElevation);
            var autoSp = U.Check("GS-232B: velocità automatica (lenta sotto i 20°, veloce oltre)", r.AutoSpeed);
            string[] stops = { "Sud passante (fine corsa a Nord, di serie)", "Nord passante (fine corsa a Sud)" };
            var stopSide = U.Combo(stops, r.NorthPassing ? stops[1] : stops[0], 300); stopSide.ItemTemplate = U.TrTemplate;
            var idAz = Text(r.ProsistelIdAz, 40); var idEl = Text(r.ProsistelIdEl, 40);
            var mult = U.Combo(new[] { "1", "10" }, N(r.ProsistelMult), 70);
            var stop = U.Combo(new[] { "977", "999" }, r.ProsistelStop == 999 ? "999" : "977", 90);
            var pOv = Text(r.ProsistelOverlap.ToString(), 60);
            // 1.0.1: Yaesu GS-232: overlap dai manuali (G-450, G-650, G-800, G-1000, G-2800, G-5500: 90°, 450° in tutto); «nessuno» per i rotori limitati a 360°
            string[] yOv = { "90° · 450° in tutto (G-450, G-650, G-800, G-1000, G-2800, G-5500)", "Nessuno · 360°" };
            var yOvC = U.Combo(yOv, r.YaesuOverlap > 0 ? yOv[0] : yOv[1], 360); yOvC.ItemTemplate = U.TrTemplate;
            var yae = U.Field("Yaesu: overlap", yOvC, "Dai manuali Yaesu: G-450, G-650, G-800, G-1000, G-2800 e l'azimut del G-5500 girano 450°, cioè 90° di overlap oltre il fine corsa (a Nord o a Sud). «Nessuno» se il tuo rotore o il controllore è limitato a 360°");
            var host = Text(r.Host, 160); var tcp = Text(r.TcpPort.ToString(), 70);
            var poll = Text(r.PollMs.ToString(), 70);
            var off = Text(N(r.AzOffset), 70);
            var park = Text(N(r.ParkAz), 70);
            var stAz = Text(N(r.TrackStepAz), 60); var stEl = Text(N(r.TrackStepEl), 60);
            var pros = new StackPanel { Spacing = 4 };
            pros.Children.Add(U.Field("Prosistel: ID azimut / elev.", U.Row(idAz, idEl), "A = azimut; per l'elevazione E (documento ufficiale CBOX) o B (Combi-Track, come in Hamlib)"));
            pros.Children.Add(U.Field("Prosistel: moltiplicatore", mult, "1 per i modelli D, 10 per il Combi-Track (decimi di grado)"));
            pros.Children.Add(U.Field("Prosistel: overlap del controllore (°)", U.Row(pOv, U.Lbl("oltre 360 = escursione totale (500 → 140)", 11, false, Pal.Muted)), "Quello impostato nel menu del controllore (0 = nessuno); di solito YA-ROT lo legge da solo dal controllore. Con il fine corsa a Nord l'overlap sta a Nord, con il fine corsa a Sud («nord passante») sta a Sud. Il controllore legge 0…359 e sceglie da sé il giro; YA-ROT segue il giro e mostra OVERLAP"));
            pros.Children.Add(U.Row(U.Pill("Parametri del controllore…", () => { var m = MainWindow.Current; if (m != null) ProsistelWindow.Open(m); }, false, null, "Legge e scrive nella memoria del controllore: limiti, offset, rampa, ritardo d'inversione (rotore collegato)")));
            pros.Children.Add(U.Field("Prosistel: valore di STOP", stop, "Dal documento ufficiale Prosistel: 977 = arresto dolce (rampa PWM), 999 = arresto immediato. Se il dolce non ferma il rotore, YA-ROT manda subito anche 999"));
            // 0.7.6: libreria Hamlib, tutti i modelli
            var ham = new StackPanel { Spacing = 4 };
            var hModel = Text(r.HamlibModel.ToString(), 70);
            var hList = new ComboBox { Width = 330, PlaceholderText = L.T("scegli dall'elenco della libreria") };
            var hFolder = Text(r.HamlibFolder, 260); var hConf = Text(r.HamlibConf, 260);
            var h5 = U.Check("Usa Hamlib 5 (in sviluppo) invece di Hamlib 4", r.Hamlib5);
            var hInfo = U.Lbl("", 11, false, Pal.Muted); hInfo.TextWrapping = TextWrapping.Wrap;
            List<(int Model, string Name)> models = null;
            void FillModels()
            {
                HamlibNative.Use5 = h5.IsChecked == true;
                models = HamlibNative.Models((hFolder.Text ?? "").Trim());
                hList.ItemsSource = models.Select(m => $"{m.Model} · {m.Name}").ToList();
                var cur = models.FindIndex(m => m.Model.ToString() == (hModel.Text ?? "").Trim());
                if (cur >= 0) hList.SelectedIndex = cur;
                hInfo.Text = models.Count > 0 ? L.F("{0} modelli da {1}", models.Count, HamlibNative.LoadedFrom) : HamlibNative.Error;
            }
            hList.SelectionChanged += (_, _) => { if (models != null && hList.SelectedIndex >= 0) hModel.Text = models[hList.SelectedIndex].Model.ToString(); };
            hList.DropDownOpened += (_, _) => { if (models == null || models.Count == 0) FillModels(); };
            h5.IsCheckedChanged += (_, _) => { HamlibNative.Use5 = h5.IsChecked == true; models = null; hList.ItemsSource = null; hInfo.Text = ""; };
            ham.Children.Add(U.Field("Hamlib: modello", U.Row(hModel, hList), "Lo stesso numero di rotctl -m (1 = finto, per prova). L'elenco si legge dalla libreria"));
            ham.Children.Add(U.Field("Hamlib: versione", h5, "Di serie Hamlib 4, la versione stabile (libhamlib-4.dll, libhamlib.so.4). Hamlib 5 si usa solo se la scegli qui"));
            ham.Children.Add(U.Field("Hamlib: cartella della libreria", hFolder, "Vuota = cartella del programma o installazione di Hamlib. Su Windows la DLL deve avere la stessa architettura di YA-ROT (32 o 64 bit)"));
            ham.Children.Add(U.Field("Hamlib: parametri in più", hConf, "Come rotctl --set-conf: nome=valore separati da virgola (per es. post_write_delay=50)"));
            ham.Children.Add(hInfo);
            var net = new StackPanel { Spacing = 4 };
            string[] links = { "Porta seriale (USB, RS-232)", "Rete TCP (ARCO in LAN, ESP32, ser2net, convertitore seriale-Ethernet)" };
            var link = U.Combo(links, r.Network ? links[1] : links[0], 420); link.ItemTemplate = U.TrTemplate;
            var linkRow = U.Field("Collegamento", link, "Lo stesso protocollo del controllore, sulla porta seriale o via rete TCP");
            net.Children.Add(U.Field("Indirizzo e porta TCP", U.Row(host, tcp), "rotctld di Hamlib, oppure l'apparecchio in rete che parla il protocollo scelto"));
            // 1.4: WRC Wi-Fi Rotor Controller (GS-232 su TCP, porta 23), come nel programma di SM5TOG
            var wrcBtn = U.Row(U.Pill("WRC Wi-Fi Rotor Controller", () =>
            {
                type.SelectedItem = "GS-232A"; link.SelectedIndex = 1;
                if (string.IsNullOrWhiteSpace(host.Text) || host.Text == "127.0.0.1" || host.Text == "localhost") host.Text = "192.168.1.";
                tcp.Text = "23"; host.Focus();
            }, false, null, "Imposta GS-232A via rete TCP sulla porta 23: scrivi poi l'indirizzo IP del WRC"));
            var ser = new StackPanel { Spacing = 4 };
            ser.Children.Add(U.Field("Porta seriale", U.Row(port, U.Pill("Aggiorna", () => { var sel = port.SelectedItem as string; var l = SerialPorts.List(); if (sel != null && !l.Contains(sel)) l.Insert(0, sel); port.ItemsSource = l; port.SelectedItem = sel; }, false, null, "L'elenco si aggiorna anche da solo quando apri la tendina"))));
            ser.Children.Add(U.Field("Velocità", U.Row(baud, dtr, rts)));
            void Vis()
            {
                string t = type.SelectedItem as string ?? "";
                bool rc = t.StartsWith("rotctld"), tcpM = !rc && link.SelectedIndex == 1;
                pros.IsVisible = t == "Prosistel"; yae.IsVisible = t.StartsWith("GS-232"); net.IsVisible = rc || tcpM; ser.IsVisible = !rc && !tcpM; linkRow.IsVisible = !rc;
                ham.IsVisible = t.StartsWith("Hamlib");
            }
            type.SelectionChanged += (_, _) =>
            {
                Vis();
                string t = type.SelectedItem as string ?? "";
                baud.SelectedItem = Rotor.DefaultBaud(t).ToString();
            };
            link.SelectionChanged += (_, _) => Vis();
            Vis();
            sp.Children.Add(U.Field("Protocollo", U.Row(type, wrcBtn), "Protocolli riscritti dai driver di Hamlib; con «rotctld» si usa qualsiasi rotore supportato da Hamlib"));
            sp.Children.Add(U.Field("Fine corsa", stopSide, "Con il fine corsa a Nord da 283° a 87° si gira passando per il Sud e l'eventuale overlap sta a Nord; con il fine corsa a Sud («nord passante») si passa per il Nord e l'overlap sta a Sud. Conta per i settori vietati, per la strada scelta e per l'indicazione OVERLAP. Per i Prosistel lo legge YA-ROT dal controllore"));
            sp.Children.Add(ham); sp.Children.Add(linkRow); sp.Children.Add(ser); sp.Children.Add(net); sp.Children.Add(pros); sp.Children.Add(yae);
            sp.Children.Add(el); sp.Children.Add(autoSp);
            // 1.2.3 (IC8TEM per IZ7NLJ 29/12/2026): la correzione del Nord del rotore stava in fondo alla pagina e non si trovava;
            // ora è subito dopo il collegamento, con il pulsante della taratura guidata che la calcola
            var offStack = new StackPanel { Spacing = 4 };
            var offBox = new Border { Background = Pal.B(Pal.Panel2), BorderBrush = Pal.B(Pal.Accent), BorderThickness = new Thickness(2), CornerRadius = new CornerRadius(8), Padding = new Thickness(10, 8), Margin = new Thickness(0, 0, 0, 8),
                Child = offStack };
            offStack.Children.Add(U.Lbl("Nord del rotore", 13.5, true, Pal.Accent));
            // 1.3: chi aveva corretto il Nord con l'offset dell'unica antenna (IZ7NLJ) lo sposta qui con un clic
            if (S.Antennas.Count == 1 && Math.Abs(S.Antennas[0].Offset) > 0.05 && Math.Abs(r.AzOffset) < 0.05)
            {
                double ao = S.Antennas[0].Offset, signed = ao > 180 ? ao - 360 : ao;
                var hint = U.Lbl(L.F("L'antenna «{0}» ha un offset di {1}°: se serve a correggere il Nord del rotore, spostalo qui.", S.Antennas[0].Name, U.F(signed, "0.#")), 12, false, Pal.Orange);
                hint.TextWrapping = TextWrapping.Wrap;
                Button mv = null;
                mv = U.Pill("Sposta qui", () =>
                {
                    off.Text = U.F(signed, "0.#");
                    if (_antOff.Count > 0) _antOff[0].Text = "0";
                    hint.Text = L.T("Fatto: correzione del rotore impostata e offset dell'antenna a 0. Premi Salva."); mv.IsVisible = false;
                }, true, null, "Mette questo valore nella correzione azimut del rotore e azzera l'offset dell'antenna");
                offStack.Children.Add(U.Row(hint, mv));
            }
            offStack.Children.Add(new StackPanel { Spacing = 4, Children =
                {
                    U.Field("Correzione azimut del rotore (°)", U.Row(off, U.Pill("Taratura guidata…", () => { var m = MainWindow.Current; if (m != null) CalibrationWindow.Open(m); }, false, null, "Punti l'antenna su un riferimento noto (Sole, Luna, un locatore) e YA-ROT calcola la correzione")),
                        "Azimut vero = letto dal rotore + correzione: per un Nord del rotore spostato o un'antenna montata storta su tutto il rotore. Esempio: il rotore legge 138° ma il beam guarda a 162° → correzione +24. Lo scostamento in «Antenne sul rotore» serve invece per due antenne puntate in direzioni diverse sullo stesso palo"),
                } });
            sp.Children.Insert(0, offBox);
            // 1.1 (IC8TEM 24/12/2026): rampa a tratti, partenza e arrivo dolci
            string Iv(double v) => v.ToString("0.#", CultureInfo.InvariantCulture);
            var rampOn = U.Check("Rampa: partenza e arrivo dolci (al posto della velocità automatica)", r.RampOn);
            TextBox Rb(double v) => U.Box(Iv(v), 52, "");
            var rs1t = Rb(r.RampS1Sec); var rs1p = Rb(r.RampS1Pct); var rs2t = Rb(r.RampS2Sec); var rs2p = Rb(r.RampS2Pct);
            var re2t = Rb(r.RampE2Sec); var re2p = Rb(r.RampE2Pct); var re1t = Rb(r.RampE1Sec); var re1p = Rb(r.RampE1Pct);
            Control Stage(string name, TextBox t, TextBox p) => U.Field(name, U.Row(t, U.Lbl("s", 12), p, U.Lbl("%", 12)));
            var rampBox = new StackPanel { Spacing = 2, Margin = new Thickness(18, 0, 0, 4), Children =
            {
                U.Lbl("Fermo → partenza 1 → partenza 2 → scorrimento al 100% → arrivo 2 → arrivo 1 → stop. Per ogni tratto: durata in secondi e velocità in percentuale della massima.", 11.5, false, Pal.Muted),
                Stage("Partenza 1", rs1t, rs1p), Stage("Partenza 2", rs2t, rs2p),
                Stage("Arrivo 2 (secondi prima dell'arrivo 1)", re2t, re2p), Stage("Arrivo 1 (ultimi secondi)", re1t, re1p),
                U.Lbl(L.F("I secondi dell'arrivo si contano sulla velocità piena misurata ({0}). Funziona con Yaesu GS-232B (quattro velocità X1…X4: 25, 50, 75, 100%) e con rotctld quando il modello di Hamlib accetta la velocità; per il Prosistel la rampa è nei parametri del controllore (RAMP, PWM).",
                    r.RampCruiseDps > 0.3 ? Iv(r.RampCruiseDps) + " °/s" : L.T("ancora da misurare")), 11.5, false, Pal.Muted)
            } };
            rampBox.IsVisible = r.RampOn;
            rampOn.IsCheckedChanged += (_, _) => rampBox.IsVisible = rampOn.IsChecked == true;
            sp.Children.Add(rampOn); sp.Children.Add(rampBox);
            // 1.1.3: bande in cui gira ogni rotore
            var bandsLbl = U.Lbl(L.F("Gira in: {0}", Bands.Summary(S.Rotor)) + (S.ExtraRotors.Any(x => x.Enabled) ? " · " + string.Join(" · ", S.ExtraRotors.Where(x => x.Enabled).Select(x => (x.Name is { Length: > 0 } n ? n : "R+") + ": " + Bands.Summary(x.R))) : ""), 11.5, false, Pal.Muted);
            bandsLbl.TextWrapping = TextWrapping.Wrap;
            sp.Children.Add(U.Field("Bande dei rotori", U.Pill("In quali bande girano…", () => { if (MainWindow.Current != null) new BandsWindow(MainWindow.Current).ShowDialog(this); }), "Sulle altre bande i comandi automatici non muovono quel rotore; quelli a mano sì"));
            sp.Children.Add(bandsLbl);
            sp.Children.Add(U.Field("Lettura posizione (ms)", poll));
            sp.Children.Add(U.Field("Posizione di parcheggio (°)", U.Row(park, U.Pill("Dove punta ora", () => { var g = MainWindow.Current?.Rot.GeoAz; if (g.HasValue) park.Text = U.F(Geo.Norm360(g.Value), "0"); }, false, null, "Mette come parcheggio la direzione attuale del rotore")),
                "Un azimut qualsiasi: il parcheggio dei pulsanti Park, del parcheggio automatico e dell'avviso di vento forte"));
            sp.Children.Add(U.Field("Scarto per inseguire az / el (°)", U.Row(stAz, stEl), "In inseguimento (Luna, satelliti, AirScout…) il rotore si muove solo quando lo scarto supera questi valori"));
            _save.Add(() =>
            {
                string before = $"{r.Network}|{r.Type}|{r.Port}|{r.Baud}|{r.Dtr}|{r.Rts}|{r.HasElevation}|{r.ProsistelIdAz}|{r.ProsistelIdEl}|{r.ProsistelMult}|{r.Host}|{r.TcpPort}";
                r.Type = type.SelectedItem as string ?? r.Type;
                r.NorthPassing = stopSide.SelectedIndex == 1;
                r.Port = port.SelectedItem as string ?? r.Port;
                r.Baud = int.TryParse(baud.SelectedItem as string, out int b) ? b : r.Baud;
                r.Dtr = dtr.IsChecked == true; r.Rts = rts.IsChecked == true; r.HasElevation = el.IsChecked == true;
                r.ProsistelIdAz = (idAz.Text ?? "A").Trim().ToUpperInvariant(); r.ProsistelIdEl = (idEl.Text ?? "B").Trim().ToUpperInvariant();
                r.ProsistelMult = U.Num(mult.SelectedItem as string) ?? 1; r.ProsistelStop = int.TryParse(stop.SelectedItem as string, out int st) ? st : 977;
                r.YaesuOverlap = yOvC.SelectedIndex == 1 ? 0 : 90;
                r.ProsistelOverlap = int.TryParse(pOv.Text, out int pov) ? (pov > 360 ? Math.Clamp(pov - 360, 0, 360) : Math.Max(0, pov)) : 0;   // oltre 360 = escursione totale (per es. 500 → overlap 140)
                r.Host = (host.Text ?? "").Trim(); r.TcpPort = int.TryParse(tcp.Text, out int tp) ? tp : 4533;
                r.PollMs = int.TryParse(poll.Text, out int pm) ? Math.Max(200, pm) : 1000;
                r.AzOffset = D(off, 0); r.ParkAz = Geo.Norm360(D(park, 0));
                r.TrackStepAz = Math.Max(0.1, D(stAz, 3)); r.TrackStepEl = Math.Max(0.1, D(stEl, 3));
                r.Network = link.SelectedIndex == 1 && !r.Type.StartsWith("rotctld");
                r.AutoSpeed = autoSp.IsChecked == true;
                r.RampOn = rampOn.IsChecked == true;
                double Pc(TextBox t, double d) => Math.Clamp(U.Num(t.Text) ?? d, 1, 100);
                double Sc(TextBox t, double d) => Math.Clamp(U.Num(t.Text) ?? d, 0, 30);
                r.RampS1Sec = Sc(rs1t, 1); r.RampS1Pct = Pc(rs1p, 50); r.RampS2Sec = Sc(rs2t, 1); r.RampS2Pct = Pc(rs2p, 75);
                r.RampE2Sec = Sc(re2t, 2); r.RampE2Pct = Pc(re2p, 75); r.RampE1Sec = Sc(re1t, 1); r.RampE1Pct = Pc(re1p, 50);
                r.HamlibModel = int.TryParse(hModel.Text, out int hm) ? hm : r.HamlibModel;
                r.HamlibFolder = (hFolder.Text ?? "").Trim(); r.HamlibConf = (hConf.Text ?? "").Trim(); r.Hamlib5 = h5.IsChecked == true;
                string after = $"{r.Network}|{r.Type}|{r.Port}|{r.Baud}|{r.Dtr}|{r.Rts}|{r.HasElevation}|{r.ProsistelIdAz}|{r.ProsistelIdEl}|{r.ProsistelMult}|{r.Host}|{r.TcpPort}";
                RotorChanged = before != after;
            });
            sp.Children.Add(ExtraRotorsCard());
            sp.Children.Add(MeteorScatterCard());
            return sp;
        }

        // 0.7.6: meteor scatter: puntamento sul punto caldo invece che sulla direzione diretta
        Control MeteorScatterCard()
        {
            var m = S.Ms;
            string[] modes = { "No, punta sulla direzione diretta", "Sì, HOT geometrico", "Sì, HOT dalla tabella dell'AMS Bulletin n. 203" };
            var mode = U.Combo(modes, m.Mode == "geometrico" ? modes[1] : m.Mode == "AMS" ? modes[2] : modes[0], 380); mode.ItemTemplate = U.TrTemplate;
            string[] sides = { "Automatico (ora e direzione del percorso)", "Sempre a destra", "Sempre a sinistra" };
            var side = U.Combo(sides, m.Side == "destra" ? sides[1] : m.Side == "sinistra" ? sides[2] : sides[0], 320); side.ItemTemplate = U.TrTemplate;
            var km = Text(N(m.SideKm), 60);
            string[] progHot = { "HOT A (azimut − δ)", "HOT B (azimut + δ)", "Calcolo di YA-ROT (impostazioni qui sopra)" };
            var pHot = U.Combo(progHot, m.ProgramHot == "A" ? progHot[0] : m.ProgramHot == "B" ? progHot[1] : progHot[2], 320); pHot.ItemTemplate = U.TrTemplate;
            var hKm = Text(N(m.HeightKm), 60);
            var collm = U.Check("Quota letta ogni ora dal radar meteorico di Collm (SKiYMET, Univ. Lipsia), come in YA-MS", m.HeightFromCollm);
            var hLbl = U.Lbl(CollmHeight.ModeKm.HasValue ? CollmHeight.Status : "", 11, false, Pal.Muted);
            var min = Text(N(m.MinKm), 60); var max = Text(N(m.MaxKm), 60);
            var kmRow = U.Field("HOT geometrico: punto caldo a lato della congiungente (km)", km, "W8WN: il punto caldo giusto è a circa 150 km dalla linea che unisce le due stazioni");
            var hRow = U.Field("Quota delle scie, punto di riflessione (km)", U.Row(hKm, collm), "Serve per l'elevazione: 90 km tipici; con il radar di Collm si usa la quota più frequente dell'ultima ora");
            void Vis() { kmRow.IsVisible = hRow.IsVisible = hLbl.IsVisible = mode.SelectedIndex == 1; side.IsEnabled = min.IsEnabled = max.IsEnabled = mode.SelectedIndex > 0; }
            mode.SelectionChanged += (_, _) => Vis(); Vis();
            _save.Add(() =>
            {
                m.Mode = mode.SelectedIndex == 1 ? "geometrico" : mode.SelectedIndex == 2 ? "AMS" : "";
                m.Side = side.SelectedIndex == 1 ? "destra" : side.SelectedIndex == 2 ? "sinistra" : "auto";
                m.ProgramHot = pHot.SelectedIndex == 0 ? "A" : pHot.SelectedIndex == 1 ? "B" : "";
                m.SideKm = Math.Clamp(D(km, 150), 10, 300);
                m.HeightKm = Math.Clamp(D(hKm, 90), 70, 120); m.HeightFromCollm = collm.IsChecked == true;
                m.MinKm = Math.Clamp(D(min, 300), 0, 3000); m.MaxKm = Math.Clamp(D(max, 2400), m.MinKm + 100, 4000);
            });
            return U.Card("Meteor scatter",
                U.Field("Il rotore lavora in meteor scatter?", mode, "Con un corrispondente a distanza nota l'antenna va sul punto caldo e non sulla direzione diretta: locatore preso da NBMODES, WSJT-X, MSHV o JTDX, clic sulla mappa, ricerca, memorie. Le due stazioni devono usare lo stesso lato"),
                U.Field("Lato del punto caldo", side, "Automatico: percorsi Nord-Sud lato Ovest dalle 18 alle 06 ora locale e lato Est dalle 06 alle 18; percorsi Est-Ovest lato Nord dalle 00 alle 12 e lato Sud dalle 12 alle 24"),
                U.Field("Con MSHV e NBMODES", pHot, "Nei modi meteor scatter (MSK144, FSK441, JTMS, JT6M, ISCAT) l'antenna va sull'HOT scelto, calcolato come in MSHV e NBMODES: tabella AMS, 13° fino a 1000 km, 11° a 1250 km, 10° da 1500 km; A = a sinistra del percorso diretto, B = a destra. Vale anche con il meteor scatter spento qui sopra"),
                kmRow, hRow, hLbl,
                U.Field("Solo tra (km)", U.Row(min, U.Lbl("e", 12), max)));
        }

        // 0.7.6: fino a 3 rotori in più su altre porte, mossi insieme al principale (stessa direzione, ognuno con la sua escursione)
        static readonly string[] ExtraColors = { "#E8A33D", "#D46BD9", "#3DC7D9" };
        Control ExtraRotorsCard()
        {
            var rows = new StackPanel { Spacing = 6 };
            string sig() => string.Join(";", S.ExtraRotors.Select(x => $"{x.Offset}|{x.R.Network}|{x.Enabled}|{x.R.Type}|{x.R.Port}|{x.R.Baud}|{x.R.Host}|{x.R.TcpPort}|{x.R.ProsistelOverlap}|{x.R.YaesuOverlap}|{x.R.AzOffset}|{x.Name}"));
            string before = sig();
            for (int i = 0; i < 3; i++)
            {
                var x = i < S.ExtraRotors.Count ? S.ExtraRotors[i] : null;
                var r = x?.R ?? new RotorSettings { Port = SerialPorts.Default() };
                var on = U.Check("", x?.Enabled == true);
                var name = Text(x?.Name is { Length: > 0 } nm ? nm : "R" + (i + 2), 56);
                var type = U.Combo(Rotor.Types, Rotor.Types.FirstOrDefault(t => t == r.Type || (r.Type.StartsWith("rotctld") && t.StartsWith("rotctld"))) ?? Rotor.Types[0], 170);
                var port = SerialPorts.Combo(r.Port, OperatingSystem.IsWindows() ? 100 : 170);
                var baud = U.Combo(new[] { "600", "1200", "2400", "4800", "9600", "19200", "38400", "57600", "115200" }, r.Baud.ToString(), 86);
                var host = Text(r.Host, 110); var tcp = Text(r.TcpPort.ToString(), 60);
                var netC = U.Check("rete", r.Network); ToolTip.SetTip(netC, L.T("Rete TCP (ARCO in LAN, ESP32, ser2net, convertitore seriale-Ethernet)"));
                var ov = Text((r.Type.StartsWith("GS-232") ? r.YaesuOverlap : r.ProsistelOverlap).ToString(), 46); ToolTip.SetTip(ov, L.T("Overlap (°): Prosistel come nel controllore; Yaesu 90 o 0"));
                var off = Text(N(r.AzOffset), 46); ToolTip.SetTip(off, L.T("Correzione azimut (°)"));
                var dirOff = Text(N(x?.Offset ?? 0), 46); ToolTip.SetTip(dirOff, L.T("Scostamento rispetto alla direzione comune (180 = direzione opposta)"));
                var sw = new Border { Width = 12, Height = 12, CornerRadius = new CornerRadius(6), Background = new SolidColorBrush(Color.Parse(ExtraColors[i])), VerticalAlignment = VerticalAlignment.Center };
                var serial = U.Row(port, baud); var netw = U.Row(host, tcp); var pros = U.Row(U.Lbl("overlap", 11, false, Pal.Muted), ov);
                void Vis() { string t = type.SelectedItem as string ?? ""; bool rc = t.StartsWith("rotctld"), tm = !rc && netC.IsChecked == true; serial.IsVisible = !rc && !tm; netw.IsVisible = rc || tm; netC.IsVisible = !rc; pros.IsVisible = t == "Prosistel" || t.StartsWith("GS-232"); }
                netC.IsCheckedChanged += (_, _) => Vis();
                type.SelectionChanged += (_, _) => { Vis(); baud.SelectedItem = Rotor.DefaultBaud(type.SelectedItem as string ?? "").ToString(); };
                Vis();
                var row = new WrapPanel();
                foreach (var c in new Control[] { on, sw, name, type, netC, serial, netw, pros, U.Lbl("corr.", 11, false, Pal.Muted), off, U.Lbl("scost.", 11, false, Pal.Muted), dirOff })
                { c.Margin = new Thickness(0, 0, 6, 2); c.VerticalAlignment = VerticalAlignment.Center; row.Children.Add(c); }
                rows.Children.Add(row);
                int idx = i;
                _save.Add(() =>
                {
                    bool want = on.IsChecked == true;
                    if (!want && idx >= S.ExtraRotors.Count) return;
                    while (S.ExtraRotors.Count <= idx) S.ExtraRotors.Add(new ExtraRotor { Enabled = false, Color = ExtraColors[S.ExtraRotors.Count] });
                    var e = S.ExtraRotors[idx];
                    e.Enabled = want; e.Color = ExtraColors[idx]; e.Name = (name.Text ?? "").Trim();
                    e.R.Type = type.SelectedItem as string ?? e.R.Type;
                    e.R.Port = port.SelectedItem as string ?? e.R.Port;
                    e.R.Baud = int.TryParse(baud.SelectedItem as string, out int b) ? b : Rotor.DefaultBaud(e.R.Type);
                    e.R.Network = netC.IsChecked == true && !e.R.Type.StartsWith("rotctld");
                    e.R.Host = (host.Text ?? "").Trim(); e.R.TcpPort = int.TryParse(tcp.Text, out int tp) ? tp : 4533;
                    int.TryParse(ov.Text, out int pov);
                    if (e.R.Type.StartsWith("GS-232")) e.R.YaesuOverlap = pov > 0 ? 90 : 0;   // Yaesu: 90° o nessuno (rotore limitato a 360°)
                    else e.R.ProsistelOverlap = pov > 360 ? Math.Clamp(pov - 360, 0, 360) : Math.Max(0, pov);
                    e.R.AzOffset = D(off, 0); e.Offset = Math.Clamp(D(dirOff, 0), -359, 359);
                });
            }
            _save.Add(() => RotorChanged |= sig() != before);
            var mainName = Text(S.MainRotorName, 80);
            _save.Add(() => S.MainRotorName = (mainName.Text ?? "").Trim() is { Length: > 0 } mn ? mn : "R1");
            return U.Card("Altri rotori, mossi insieme al principale",
                U.Field("Nome del rotore principale", mainName, "Per la scelta «Comanda» e per N1MM (<rotor>nome</rotor>)"),
                U.Lbl("Con «Comanda» nella finestra della mappa e nella fascia scegli se muovere tutti i rotori insieme (ognuno con il suo scostamento) oppure uno solo: così i rotori puntano direzioni diverse.", 11.5, false, Pal.Muted),
                U.Lbl("Fino a 3 rotori su altre porte: ogni comando va a tutti, verso la stessa direzione, ognuno con la sua escursione e la sua lancetta colorata sulla mappa.", 11.5, false, Pal.Muted), rows,
                // 1.0.6: un rotore del tutto indipendente (sue impostazioni, sua finestra) = un'altra istanza
                U.Row(U.Pill("Rotore indipendente in un'altra finestra", () => { if (!Instance.StartNew()) Info(L.T("Non riesco ad aprire un'altra istanza")); }, false, null,
                    "Apre un'altra istanza di YA-ROT con le sue impostazioni (YA-ROT-2.json…), per un rotore che si muove per conto suo. Una volta configurata, la prima istanza la fa partire da sola a ogni avvio")),
                U.Lbl(Instance.N == 1 && Instance.Configured(S.Rotor) is { Count: > 0 } oth
                    ? L.F("Istanze configurate che partono con questa: {0}", string.Join(", ", oth.Select(n => "[" + n + "]")))
                    : L.T("Riaprendo YA-ROT mentre è già aperto non nasce una copia: torna davanti la finestra aperta."), 11.5, false, Pal.Muted));
        }

        // ------------------------------------------------------------ mappe

        Control Maps()
        {
            var sp = new StackPanel { Spacing = 6 };
            sp.Children.Add(U.Lbl("Due configurazioni generali della mappa azimutale, scelte con i pulsanti in alto. Con la rotellina del mouse si cambia il raggio di quella continentale.", 12, false, Pal.Muted));
            sp.Children.Add(Profile("Mappa continentale", S.Continental, false));
            sp.Children.Add(Profile("Mappa mondiale", S.World, true));
            return sp;
        }

        Control Profile(string title, MapProfile m, bool world)
        {
            var radius = Text(N(m.RadiusKm), 90); var ring = Text(N(m.RingKm), 90);
            var grid = U.Combo(new[] { "nessuna", "campi", "quadrati" }, m.Grid, 120);
            var labels = U.Check("Scritte dei locatori", m.GridLabels);
            var borders = U.Check("Confini di stato", m.Borders);
            var high = U.Check("Dettaglio alto (Natural Earth 1:10M, circa 25 MB da scaricare una volta)", m.HighDetail);
            var grat = U.Check("Meridiani e paralleli ogni 10°", m.Graticule);
            _save.Add(() =>
            {
                m.RadiusKm = world ? 20015 : Math.Max(150, Math.Min(20015, D(radius, m.RadiusKm)));
                m.RingKm = Math.Max(50, D(ring, m.RingKm));
                m.Grid = grid.SelectedItem as string ?? m.Grid; m.GridLabels = labels.IsChecked == true;
                m.Borders = borders.IsChecked == true; m.HighDetail = high.IsChecked == true; m.Graticule = grat.IsChecked == true;
            });
            var items = new List<Control>();
            if (!world) items.Add(U.Field("Raggio (km)", radius, "Distanza dal centro al bordo della mappa"));
            items.Add(U.Field("Cerchi di distanza ogni (km)", ring));
            items.Add(U.Field("Griglia dei locatori", grid, "Campi (JN) o quadrati (JN70); i quadrati si disegnano fino a circa 7000 km di raggio"));
            items.Add(labels); items.Add(borders); items.Add(high); items.Add(grat);
            return U.Card(title, items.ToArray());
        }

        // ------------------------------------------------------------ limiti e orizzonte

        Control Limits(Horizon hz)
        {
            var r = S.Rotor;
            var sp = new StackPanel { Spacing = 6 };
            var auto = U.Check("Escursione dal driver del rotore (come Hamlib; con rotctld la dice il rotore configurato)", r.RangeAuto);
            var minAz = Text(N(r.MinAz), 70); var maxAz = Text(N(r.MaxAz), 70);
            var minEl = Text(N(r.MinEl), 70); var maxEl = Text(N(r.MaxEl), 70);
            var overlap = U.Check("Usa l'overlap: con escursione oltre 360° sceglie il giro più corto", r.UseOverlap);
            var range = Rot.Range;
            var info = U.Lbl($"Escursione attuale: azimut {range.minAz:0}…{range.maxAz:0}°, elevazione {range.minEl:0}…{range.maxEl:0}°. Predefiniti dei driver: Prosistel, EasyComm, DCU-1 0…360°; Yaesu GS-232 0…450°; SPID −180…540°. Se il tuo rotore ha 450°, 500° o 540° scrivili qui togliendo la spunta.", 11.5, false, Pal.Muted);
            sp.Children.Add(U.Card("Escursione del rotore", auto,
                U.Field("Azimut minimo / massimo (°)", U.Row(minAz, maxAz)),
                U.Field("Elevazione min / max (°)", U.Row(minEl, maxEl)), overlap, info));

            var secText = new TextBox
            {
                AcceptsReturn = true, Height = 90, FontSize = 12.5,
                Text = string.Join("\n", S.Sectors.Select(x => N(x.From) + "-" + N(x.To) + (x.Note != "" ? " " + x.Note : ""))),
                Watermark = "una riga per settore, per esempio:\n120-150 tetto del vicino\n350-10 cavo"
            };
            var showSec = U.Check("Mostra i settori sulla mappa", S.ShowSectors);
            var showOv = U.Check("Mostra l'overlap (arco arancio e scritta OVERLAP)", S.ShowOverlapArc);
            ToolTip.SetTip(showOv, L.T("Il settore in cui il rotore può arrivare per due strade, dal fine corsa (trattino rosso) in poi. Il trattino del fine corsa resta sempre"));
            sp.Children.Add(U.Card("Settori vietati (l'antenna non ci punta e non ci passa)", secText, showSec, showOv,
                U.Lbl("Gradi geografici da…a in senso orario. Un comando verso un settore vietato, o che dovrebbe attraversarlo, viene rifiutato con un avviso.", 11.5, false, Pal.Muted),
                U.Lbl("Con il Prosistel il giro lo sceglie il controllore: i settori vietano solo la direzione da puntare, non il passaggio", 11.5, false, Pal.Muted)));

            var thr = Text(N(S.HorizonClosedDeg), 60);
            var showHz = U.Check("Mostra sulla mappa dove l'orizzonte è chiuso", S.ShowHorizon);
            var hzInfo = U.Lbl(hz != null && hz.Valid ? $"Orizzonte calcolato il {hz.When:dd/MM/yyyy} per {hz.Locator} (suolo {hz.GroundM:0} m, antenna {hz.AntennaM:0} m)." : "Orizzonte non ancora calcolato.", 12);
            Button calc = null;
            calc = U.Pill("Calcola dal terreno", async () =>
            {
                if (!Locator.TryParse(S.Locator, out var me)) { hzInfo.Text = "Imposta prima il locatore"; return; }
                calc.IsEnabled = false;
                _hzCts = new CancellationTokenSource();
                try
                {
                    var res = await Horizon.ComputeAsync(Http, S.Locator, me, S.AntennaAglM, t => Dispatcher.UIThread.Post(() => hzInfo.Text = t), _hzCts.Token);
                    Horizon = res;
                    int closed = res.El.Count(e => e >= S.HorizonClosedDeg);
                    hzInfo.Text = $"Fatto: suolo {res.GroundM:0} m, massimo {res.El.Max():0.0}°, chiuso oltre la soglia su {closed * Horizon.Step:0}° di azimut. Salva per vederlo sulla mappa.";
                }
                catch (Exception ex) { hzInfo.Text = "Orizzonte non calcolato: " + ex.Message; }
                calc.IsEnabled = true;
            }, true);
            // 1.0.1: proposta di settori dove il terreno chiude l'orizzonte; vanno nella casella dei settori vietati solo
            // se l'utente la chiede, e diventano vincolanti solo se lui li lascia e salva
            var propose = U.Pill("Proponi settori dal terreno", () =>
            {
                var h = Horizon ?? hz;
                if (h == null || !h.Valid) { hzInfo.Text = L.T("Calcola prima l'orizzonte dal terreno"); return; }
                double t = D(thr, 1);
                var runs = h.ClosedRuns(t);
                var have = (secText.Text ?? "").Split('\n').Select(x => x.Trim()).ToHashSet();
                var add = runs.Select(r => $"{N(r.From)}-{N(r.To)} {L.F("terreno, orizzonte fino a {0}°", U.F(r.MaxEl, "0.0"))}").Where(x => !have.Contains(x)).ToList();
                if (add.Count > 0) secText.Text = ((secText.Text ?? "").TrimEnd() + "\n" + string.Join("\n", add)).Trim();
                hzInfo.Text = runs.Count == 0 ? L.F("Nessun tratto con l'orizzonte oltre {0}°", U.F(t, "0.#"))
                    : L.F("Proposti {0} settori nella casella dei settori vietati: controllali, togli quelli che non vuoi e salva. Diventano vincolanti solo se li salvi.", add.Count);
            }, false, null, "Mette nella casella dei settori vietati i tratti dove il terreno supera la soglia; decidi tu quali tenere");
            sp.Children.Add(U.Card("Orizzonte dal terreno (facoltativo, solo informativo)",
                U.Lbl("Quote del Copernicus DEM GLO-90 (ESA) tramite Open-Meteo, entro 50 km, rifrazione standard. Il programma ti avvisa quando punti dove l'orizzonte è chiuso, ma non ti impedisce di girare.", 11.5, false, Pal.Muted),
                U.Field("Chiuso oltre (° di elevazione)", thr), showHz, U.Row(calc, propose), hzInfo,
                U.Lbl("Sulla mappa e sulle rose: fascia verde dove l'orizzonte è aperto, arancio vicino alla soglia, rosso dove è chiuso; trattino rosso al fine corsa e arco arancio sull'overlap. Il modello vede il terreno, non palazzi e alberi vicini.", 11.5, false, Pal.Muted)));

            _save.Add(() =>
            {
                r.RangeAuto = auto.IsChecked == true;
                r.MinAz = D(minAz, 0); r.MaxAz = D(maxAz, 360); r.MinEl = D(minEl, 0); r.MaxEl = D(maxEl, 90);
                if (r.MaxAz <= r.MinAz) r.MaxAz = r.MinAz + 360;
                r.UseOverlap = overlap.IsChecked == true;
                var list = new List<Sector>();
                foreach (var line in (secText.Text ?? "").Split('\n'))
                {
                    var t = line.Trim(); if (t == "") continue;
                    int sp2 = t.IndexOf(' ');
                    string range2 = sp2 > 0 ? t.Substring(0, sp2) : t, note = sp2 > 0 ? t.Substring(sp2 + 1).Trim() : "";
                    var p = range2.Split('-');
                    if (p.Length == 2 && U.Num(p[0]).HasValue && U.Num(p[1]).HasValue)
                        list.Add(new Sector { From = Geo.Norm360(U.Num(p[0]).Value), To = Geo.Norm360(U.Num(p[1]).Value), Note = note });
                }
                S.Sectors = list; S.ShowSectors = showSec.IsChecked == true; S.ShowOverlapArc = showOv.IsChecked == true;
                S.HorizonClosedDeg = D(thr, 1); S.ShowHorizon = showHz.IsChecked == true;
            });
            return sp;
        }

        // ------------------------------------------------------------ UDP e FT8

        Control UdpTab()
        {
            var u = S.Udp;
            var sp = new StackPanel { Spacing = 6 };
            var pst = U.Check("PstRotator (UDP)", u.PstEnabled); var pstP = Text(u.PstPort.ToString(), 70);
            var n1 = U.Check("N1MM Logger+ (rotore)", u.N1mmEnabled); var n1P = Text(u.N1mmPort.ToString(), 70);
            var wt = U.Check("Win-Test", u.WinTestEnabled); var wtP = Text(u.WinTestPort.ToString(), 70);
            var air = U.Check("AirScout", u.AirScoutEnabled); var airP = Text(u.AirScoutPort.ToString(), 70);
            sp.Children.Add(U.Card("Comandi dai programmi (porte UDP)",
                U.Field("PstRotator", U.Row(pst, pstP), "Messaggi <PST><AZIMUTH>…</AZIMUTH></PST>, <ELEVATION>, <STOP>, <QRA>, richieste AZ? ed EL? (risposta su porta+1): usato da molti log, tracker e SatDump"),
                U.Field("N1MM Logger+", U.Row(n1, n1P)),
                U.Field("Win-Test", U.Row(wt, wtP)),
                U.Field("AirScout", U.Row(air, airP), "In AirScout: Options › Track › UDP «AirScout» (porta 9872) o «Win-Test» (9871). YA-ROT insegue gli aerei anche senza rotore di elevazione"),
                U.Lbl("AirScout: in Options › Track scegli l'uscita UDP «AirScout» o «Win-Test» e attiva il tracking: YA-ROT gira in azimut anche senza modulo di elevazione.", 11.5, false, Pal.Muted)));

            var rc = U.Check("Server rotctld (Hamlib)", u.RotctldEnabled); var rcP = Text(u.RotctldPort.ToString(), 70);
            var rcLan = U.Check("Accetta anche dagli altri PC della rete", u.RotctldLan);
            var rcPer = U.Check("Un rotctld anche per ogni rotore in più (porte successive: 4534, 4535, 4536)", u.RotctldPerRotor);
            sp.Children.Add(U.Card("Controllo esterno rotctld (TCP)",
                U.Field("Porta TCP", U.Row(rc, rcP), "Gpredict, rotctl -m 2, SatDump, Log4OM, CQRLOG e gli altri programmi Hamlib vedono YA-ROT come un rotore rotctld: leggono la posizione e lo comandano"),
                rcLan, rcPer,
                U.Lbl("Dagli altri PC: YA-ROT con il protocollo «rotctld (Hamlib in rete)» verso l'indirizzo di questo PC (o del Raspberry) e la porta del rotore.", 11.5, false, Pal.Muted),
                U.Lbl("In Gpredict: Edit › Preferences › Interfaces › Rotators, host localhost (o l'indirizzo di questo PC), porta 4533. Con altri programmi scegli il rotore Hamlib «NET rotctl» (modello 2).", 11.5, false, Pal.Muted)));

            // 0.7.6: pagina web (telefono, tablet, altro PC), con password per l'uso da internet
            var web = U.Check("Pagina web per comandare i rotori dal browser", u.WebEnabled); var webP = Text(u.WebPort.ToString(), 70);
            var webLan = U.Check("Raggiungibile dagli altri dispositivi della rete", u.WebLan);
            var webPw = new TextBox { Width = 180, PasswordChar = '•', Text = u.WebPassword ?? "", Watermark = L.T("nessuna") };
            sp.Children.Add(U.Card("Pagina web",
                U.Field("Porta TCP", U.Row(web, webP), L.F("Dal telefono: http://{0}:{1}/ — rosa dei venti cliccabile, Vai, STOP, Park, scelta del rotore", MainWindow.LocalIp(), u.WebPort)),
                webLan,
                U.Field("Password", webPw, "Obbligatoria se apri la porta sul router per usarla da internet (il browser la chiede una volta; il nome utente è libero). Più sicuro ancora: una VPN come WireGuard o Tailscale")));
            _save.Add(() =>
            {
                u.WebEnabled = web.IsChecked == true; u.WebPort = int.TryParse(webP.Text, out int wp) && wp > 0 && wp < 65536 ? wp : 8073;
                u.WebLan = webLan.IsChecked == true; u.WebPassword = webPw.Text ?? "";
                u.RotctldPerRotor = rcPer.IsChecked == true;
            });

            var ws = U.Check("Ascolta WSJT-X / JTDX / MSHV in UDP", u.WsjtEnabled);
            var wsA = Text(u.WsjtAddress, 130); var wsP = Text(u.WsjtPort.ToString(), 70);
            var fw = U.Check("Ripeti i pacchetti verso", u.WsjtForward); var fwA = Text(u.WsjtForwardAddress, 130); var fwP = Text(u.WsjtForwardPort.ToString(), 70);
            var sf = U.Check("Leggi i file di stato dei programmi FT8", u.StatusFilesEnabled);
            var follow = U.Check("Gira verso la stazione scelta (doppio clic su una decodifica)", u.FollowStatusFiles);
            // 1.0.4 (IC8TEM 16/12/2026): seguire i programmi FT8 solo su alcune bande (nessuna spunta = tutte)
            var bandIds = new[] { "HF", "50", "70", "144", "432", "1296", "2300" };
            var bandChecks = bandIds.Select(b => U.Check(b == "HF" ? "HF" : b == "2300" ? "2,3 GHz +" : b + " MHz", u.FollowBands.Contains(b))).ToList();
            var bandsRow = new WrapPanel();
            foreach (var cb in bandChecks) { cb.Margin = new Thickness(0, 0, 10, 0); bandsRow.Children.Add(cb); }
            var files = new TextBox { AcceptsReturn = true, Height = 70, FontSize = 12, Text = string.Join("\n", u.StatusFiles), Watermark = "percorsi in più, uno per riga (per es. la cartella di MSHV con mshv_status.txt)" };
            var found = U.Lbl(L.F("Trovati: {0}", string.Join(", ", StatusFileWatcher.DefaultCandidates().Concat(u.StatusFiles).Where(File.Exists).DefaultIfEmpty(L.T("nessuno per ora")))), 11.5, false, Pal.Muted);
            // 1.1: attesa dopo un comando a mano e partenza senza clic
            var hold = U.Box(u.HandHoldSec.ToString(CultureInfo.InvariantCulture), 60, "60");
            var holdAuto = U.Check("Finita l'attesa, gira da solo sull'ultima stazione scelta nei programmi (senza clic)", u.HandHoldAuto);
            sp.Children.Add(U.Card("Programmi FT8 (WSJT-X, JTDX, MSHV, NBMODES-IC8TEM)",
                U.Field("UDP: indirizzo e porta", U.Row(ws, wsA, wsP), "Per condividere la porta con altri programmi usa un indirizzo multicast, per esempio 224.0.0.1"),
                U.Field("", U.Row(fw, fwA, fwP)),
                sf, follow,
                U.Field("Solo su queste bande", bandsRow, "L'antenna segue i programmi FT8 solo quando la radio è su una banda spuntata; nessuna spunta = tutte le bande. Sulle altre bande i programmi aggiornano solo la mappa"),
                U.Field("Dopo un comando a mano, i programmi aspettano (s)", hold, "0 = mai: i programmi comandano sempre"), holdAuto,
                U.Lbl("Per passare al volo da «segue FT8» a «manuale»: pulsante FT8 sulla striscia, casella nella finestra della mappa o tasto F.", 11.5, false, Pal.Muted),
                U.Lbl("I file wsjtx_status.txt (WSJT-X, JTDX, NBMODES-IC8TEM) si cercano da soli nella cartella temporanea; per MSHV aggiungi qui il percorso del suo mshv_status.txt.", 11.5, false, Pal.Muted),
                files, found));

            _save.Add(() =>
            {
                int P(TextBox t, int d) => int.TryParse(t.Text, out int v) && v > 0 && v < 65536 ? v : d;
                u.PstEnabled = pst.IsChecked == true; u.PstPort = P(pstP, 12000);
                u.RotctldEnabled = rc.IsChecked == true; u.RotctldPort = P(rcP, 4533); u.RotctldLan = rcLan.IsChecked == true;
                u.N1mmEnabled = n1.IsChecked == true; u.N1mmPort = P(n1P, 12040);
                u.WinTestEnabled = wt.IsChecked == true; u.WinTestPort = P(wtP, 9871);
                u.AirScoutEnabled = air.IsChecked == true; u.AirScoutPort = P(airP, 9872);
                u.WsjtEnabled = ws.IsChecked == true; u.WsjtAddress = (wsA.Text ?? "127.0.0.1").Trim(); u.WsjtPort = P(wsP, 2237);
                u.WsjtForward = fw.IsChecked == true; u.WsjtForwardAddress = (fwA.Text ?? "127.0.0.1").Trim(); u.WsjtForwardPort = P(fwP, 2238);
                u.HandHoldSec = int.TryParse(hold.Text, out int hs) ? Math.Clamp(hs, 0, 600) : 60; u.HandHoldAuto = holdAuto.IsChecked == true;
                u.StatusFilesEnabled = sf.IsChecked == true; u.FollowStatusFiles = follow.IsChecked == true; u.FollowWsjtDx = u.FollowStatusFiles;
                u.FollowBands = bandIds.Where((b, i) => bandChecks[i].IsChecked == true).ToList();
                u.StatusFiles = (files.Text ?? "").Split('\n').Select(x => x.Trim().Trim('"')).Where(x => x != "")
                    .Select(x => Directory.Exists(x) ? Path.Combine(x, File.Exists(Path.Combine(x, "mshv_status.txt")) ? "mshv_status.txt" : "wsjtx_status.txt") : x).ToList();
            });
            return sp;
        }

        // ------------------------------------------------------------ relè

        Control RelayTab()
        {
            var r = S.Relay;
            var sp = new StackPanel { Spacing = 6 };
            string[] types = { "KMTronic WEB", "KMTronic UDP", "KMTronic USB", "Modbus RTU", "Modbus TCP" };
            var type = U.Combo(types, r.Type, 160);
            var ch = U.Combo(new[] { "8", "16" }, r.Channels > 8 ? "16" : "8", 70);
            var host = Text(r.Host, 140); var port = Text(r.Port.ToString(), 60);
            var user = Text(r.User, 90); var pwd = new TextBox { Text = r.Password, Width = 90, PasswordChar = '•', FontSize = 12.5 };
            var com = SerialPorts.Combo(r.SerialPort, OperatingSystem.IsWindows() ? 110 : 200);
            var baud = Text(r.Baud.ToString(), 70); var addr = Text(r.ModbusAddress.ToString(), 50);
            var testLbl = U.Lbl("", 11.5, false, Pal.Muted);
            var test = U.Pill("Prova la scheda", async () =>
            {
                var tmp = new RelaySettings { Type = type.SelectedItem as string ?? r.Type, Channels = ch.SelectedIndex == 1 ? 16 : 8, Host = (host.Text ?? "").Trim(), Port = int.TryParse(port.Text, out int pp) ? pp : 80,
                    User = user.Text ?? "", Password = pwd.Text ?? "", SerialPort = com.SelectedItem as string ?? r.SerialPort, Baud = int.TryParse(baud.Text, out int bb) ? bb : 9600, ModbusAddress = int.TryParse(addr.Text, out int aa) ? aa : 1 };
                testLbl.Text = L.T("Prova in corso…");
                using var b = new RelayBoard(tmp);
                await Task.Run(b.PollAsync);
                testLbl.Text = b.Online ? L.T("Scheda raggiungibile") + ": " + string.Join(" ", b.State.Take(tmp.Channels).Select((x, i) => (i + 1) + (x ? "●" : "○"))) : L.T("Nessuna risposta") + (b.Error != "" ? ": " + b.Error : "");
                testLbl.Foreground = Pal.B(b.Online ? Pal.Green : Pal.Red);
            }, true);
            sp.Children.Add(U.Card("Scheda",
                U.Field("Tipo", U.Row(type, U.Lbl("canali", 12), ch), "KMTronic W8CR / W16CR (rete, come in PstRotator), UDP porta 12345, USB 9600 baud; Modbus per le schede RTU/TCP generiche"),
                U.Field("Indirizzo IP e porta", U.Row(host, port), "KMTronic: 192.168.1.199, porta 80 (WEB) o 12345 (UDP); Modbus TCP: porta 502"),
                U.Field("Utente e password", U.Row(user, pwd), "Quelli della pagina web della scheda (in fabbrica admin / admin)"),
                U.Field("Porta seriale e baud", U.Row(com, baud)),
                U.Field("Indirizzo Modbus", addr),
                U.Row(test, testLbl)));

            var rows = new StackPanel { Spacing = 3 };
            var head = new Grid { ColumnDefinitions = new ColumnDefinitions("26,130,110,90,90,70") };
            string[] hd = { "N.", "Nome", "Antenna", "Settore (°)", "Bande (MHz)", "Blocco TX" };
            for (int i = 0; i < hd.Length; i++) { var t = U.Lbl(hd[i], 11.5, true, Pal.Muted); Grid.SetColumn(t, i); head.Children.Add(t); }
            rows.Children.Add(head);
            var antNames = new List<string> { "—" }; antNames.AddRange(S.Antennas.Select(a => a.Name));
            var saves = new List<Action>();
            for (int i = 0; i < 16; i++)
            {
                var d = r.Relays[i];
                var g = new Grid { ColumnDefinitions = new ColumnDefinitions("26,130,110,90,90,70") };
                var n = U.Lbl((i + 1).ToString(), 12, true);
                var name = Text(d.Name, 124);
                var ant = U.Combo(antNames, d.Antenna >= 0 && d.Antenna < S.Antennas.Count ? S.Antennas[d.Antenna].Name : "—", 104);
                var sec = Text(d.Sector, 84); sec.Watermark = "30-60";
                var bands = Text(d.Bands, 84); bands.Watermark = "3.5 14 144";
                var tx = new CheckBox { IsChecked = d.TxBlock };
                ToolTip.SetTip(tx, L.T("Blocco TX: acceso mentre il rotore gira (collegalo al PTT-inhibit dell'amplificatore)"));
                ToolTip.SetTip(ant, L.T("Si accende da solo quando punti con questa antenna; «—» = nessuna regola"));
                ToolTip.SetTip(bands, L.T("Si accende da solo quando la radio è su queste bande; vuoto = nessuna regola"));
                Control[] cells = { n, name, ant, sec, bands, tx };
                for (int c = 0; c < cells.Length; c++) { Grid.SetColumn(cells[c], c); g.Children.Add(cells[c]); }
                rows.Children.Add(g);
                int k = i;
                saves.Add(() =>
                {
                    var o = r.Relays[k];
                    o.Name = (name.Text ?? "").Trim(); o.Antenna = ant.SelectedIndex - 1; o.Sector = (sec.Text ?? "").Trim(); o.Bands = (bands.Text ?? "").Trim(); o.TxBlock = tx.IsChecked == true;
                });
            }
            var inter = U.Check("Interblocco: un solo relè d'antenna o di settore acceso (prima spegne, poi accende)", r.Interlock);
            var noRot = U.Check("Antenne fisse a settori anche senza rotore: puntare sceglie il relè del settore", r.SectorsWithoutRotor);
            var off = U.Check("Spegni tutti i relè all'avvio", r.OffAtStart);
            var one = U.Check("Un relè alla volta: il clic accende il nuovo e spegne il precedente; all'avvio resta acceso quello già acceso sulla scheda", r.OneAtATime);
            sp.Children.Add(U.Card("Relè e regole",
                U.Lbl("Antenna: il relè si accende quando punti con quell'antenna. Settore: si accende quando l'azimut cade nel settore. Bande: si accende con la frequenza letta dai programmi FT8. TX: blocco della trasmissione mentre il rotore gira.", 11.5, false, Pal.Muted),
                rows, one, inter, noRot, off));
            _save.Add(() =>
            {
                r.Type = type.SelectedItem as string ?? r.Type; r.Channels = ch.SelectedIndex == 1 ? 16 : 8;
                r.Host = (host.Text ?? "").Trim(); r.Port = int.TryParse(port.Text, out int p) && p > 0 ? p : 80;
                r.User = user.Text ?? ""; r.Password = pwd.Text ?? "";
                r.SerialPort = (com.SelectedItem as string ?? r.SerialPort).Trim();
                r.Baud = int.TryParse(baud.Text, out int b) && b > 0 ? b : 9600; r.ModbusAddress = int.TryParse(addr.Text, out int a) ? a : 1;
                foreach (var sv in saves) sv();
                r.Interlock = inter.IsChecked == true; r.SectorsWithoutRotor = noRot.IsChecked == true; r.OffAtStart = off.IsChecked == true; r.OneAtATime = one.IsChecked == true;
            });
            return sp;
        }

        // ------------------------------------------------------------ memorie, parcheggio, N1MM, mappa, beacon (0.6.0)

        Control MemoryTab()
        {
            var sp = new StackPanel { Spacing = 6 };
            // 1.1.4 (IC8TEM 29/12/2026): memorie in tabella (nome, bersaglio, direzione calcolata, sposta, togli)
            var memRows = new StackPanel { Spacing = 3 };
            var memList = S.Memories.Select(m => { var c = new Memory { Name = m.Name, Target = m.Target }; Memory.Repair(c); return c; }).ToList();
            async void AzText(TextBlock info, string t)
            {
                var mw = MainWindow.Current; if (mw == null) return;
                info.Tag = t;
                var (txt, _) = await MemoryWindow.Describe(mw, t);
                if (Equals(info.Tag, t)) info.Text = txt;
            }
            void Rebuild()
            {
                memRows.Children.Clear();
                var head = new Grid { ColumnDefinitions = new ColumnDefinitions("26,*,130,150,96") };
                void H(string t, int c) { var l = U.Lbl(t, 11, true, Pal.Muted); Grid.SetColumn(l, c); head.Children.Add(l); }
                H("#", 0); H("Nome", 1); H("Azimut, locatore o nominativo", 2); H("Direzione", 3);
                memRows.Children.Add(head);
                for (int i = 0; i < memList.Count; i++)
                {
                    var m = memList[i]; int idx = i;
                    var g = new Grid { ColumnDefinitions = new ColumnDefinitions("26,*,130,150,96") };
                    var num = U.Lbl(i < 9 ? (i + 1).ToString() : "", 12, true, Pal.Accent); num.VerticalAlignment = VerticalAlignment.Center;
                    var name = new TextBox { Text = m.Name, FontSize = 12.5, Margin = new Thickness(0, 0, 4, 0), Watermark = L.T("es. Monte Faito") };
                    var tgt = new TextBox { Text = m.Target, FontSize = 12.5, Margin = new Thickness(0, 0, 4, 0), Watermark = L.T("95, JN70FQ o IK0ABC") };
                    var info = U.Lbl("", 11.5, false, Pal.Muted); info.VerticalAlignment = VerticalAlignment.Center; info.TextWrapping = TextWrapping.Wrap;
                    AzText(info, m.Target);
                    name.TextChanged += (_, _) => m.Name = name.Text ?? "";
                    tgt.TextChanged += (_, _) => { m.Target = tgt.Text ?? ""; AzText(info, m.Target); };
                    var up = U.Pill("↑", () => { if (idx > 0) { (memList[idx - 1], memList[idx]) = (memList[idx], memList[idx - 1]); Rebuild(); } }, false, null, "Sposta su");
                    var dn = U.Pill("↓", () => { if (idx < memList.Count - 1) { (memList[idx + 1], memList[idx]) = (memList[idx], memList[idx + 1]); Rebuild(); } }, false, null, "Sposta giù");
                    var del = U.Pill("✕", () => { memList.RemoveAt(idx); Rebuild(); }, false, Pal.Red, "Togli questa memoria");
                    foreach (var b in new[] { up, dn, del }) { b.Padding = new Thickness(7, 2); b.Margin = new Thickness(0, 0, 2, 0); }
                    var btns = new StackPanel { Orientation = Orientation.Horizontal, Children = { up, dn, del } };
                    Grid.SetColumn(num, 0); Grid.SetColumn(name, 1); Grid.SetColumn(tgt, 2); Grid.SetColumn(info, 3); Grid.SetColumn(btns, 4);
                    g.Children.Add(num); g.Children.Add(name); g.Children.Add(tgt); g.Children.Add(info); g.Children.Add(btns);
                    memRows.Children.Add(g);
                }
                if (memList.Count == 0) memRows.Children.Add(U.Lbl("Nessuna memoria: aggiungine una qui sotto.", 11.5, false, Pal.Muted));
            }
            Rebuild();
            var addMem = U.Pill("+ Aggiungi memoria", () => { memList.Add(new Memory()); Rebuild(); }, true);
            var addHere = U.Pill("+ Dove punta ora l'antenna", () =>
            {
                var az = MainWindow.Current?.AntennaAz;
                if (az == null) return;
                memList.Add(new Memory { Name = az.Value.ToString("0", CultureInfo.InvariantCulture) + "°", Target = az.Value.ToString("0", CultureInfo.InvariantCulture) }); Rebuild();
            }, false, null, "Aggiunge una riga con la direzione attuale dell'antenna; poi scrivi il nome");
            sp.Children.Add(U.Card("Memorie di puntamento",
                U.Lbl("Pulsanti ★ nella mappa e nelle strisce, prima delle zone; i tasti 1…9 richiamano le prime nove. Il bersaglio è un azimut in gradi o un locatore (fino a 10 caratteri).", 11.5, false, Pal.Muted),
                memRows, U.Row(addMem, addHere)));
            var routes = new TextBox { AcceptsReturn = true, Height = 90, FontSize = 12.5, Text = string.Join("\n", S.Routes), Watermark = L.T("nome ; azimut/secondi, azimut/secondi, … ; ripeti") };
            sp.Children.Add(U.Card("Percorsi a tappe",
                U.Lbl("Una riga per percorso: il rotore va a ogni direzione, aspetta di arrivare, resta i secondi indicati e passa alla successiva; «; ripeti» lo fa ricominciare. Esempio: Giro d'ascolto ; 0/60, 90/60, 180/60, 270/60 ; ripeti. Si avvia dalla finestra della mappa; STOP o ■ lo ferma.", 11.5, false, Pal.Muted), routes));
            _save.Add(() => S.Routes = (routes.Text ?? "").Split('\n').Select(l => l.Trim()).Where(l => RouteDef.Parse(l) != null).ToList());
            var parkMin = Text(S.AutoParkMin.ToString(), 60);
            var parkExit = U.Check("Parcheggia alla chiusura di YA-ROT", S.ParkOnExit);
            sp.Children.Add(U.Card("Parcheggio automatico",
                U.Field("Dopo minuti di fermo (0 = mai)", parkMin, "Non durante l'inseguimento; la posizione di parcheggio si sceglie in Rotore o nella taratura guidata"),
                parkExit, U.Pill("Taratura guidata…", () => { var m = MainWindow.Current; if (m != null) CalibrationWindow.Open(m); })));
            // 1.4 (bozzetto approvato da IC8TEM il 30/12/2026): vento forte dal QTH con Open-Meteo
            var W = S.Wind;
            var wOn = U.Check("Controlla il vento", W.On);
            var wThr = Text(U.F(W.Threshold, "0"), 70);
            string unit = W.Unit;
            var uK = U.Pill("km/h", () => { }); var uM = U.Pill("mi/h", () => { }); var uN = U.Pill("nodi", () => { });
            var wGust = U.Check("Conta le raffiche (altrimenti il vento medio)", W.Gusts);
            var wEvery = Text(W.EveryMin.ToString(), 60); var wAhead = Text(W.AheadHours.ToString(), 50);
            var wTol = Text(U.F(W.DirTolerance, "0"), 60);
            var wRise = U.Check("Avvisa di nuovo se il vento sale ancora di", W.RepeatOnRise); var wRiseV = Text(U.F(W.RiseStep, "0"), 50);
            var wAuto = U.Check("Se nessuno risponde entro 5 minuti, gira da solo sulla proposta di serie", W.AutoAfter5);
            string[] defs = { "Boom allineato al vento", "Boom al vento", "Parcheggio" }; string[] defK = { "aligned", "cross", "park" };
            var wDef = U.Combo(defs, defs[Math.Max(0, Array.IndexOf(defK, W.Default))], 220); wDef.ItemTemplate = U.TrTemplate;
            var uLbl = U.Lbl("", 12, false, Pal.Muted);
            void PaintU()
            {
                foreach (var (b, k) in new[] { (uK, "kmh"), (uM, "mph"), (uN, "kn") }) { b.Background = Pal.B(unit == k ? Pal.Accent : Pal.Panel3); b.Foreground = Pal.B(unit == k ? Colors.White : Pal.Fore); }
                uLbl.Text = Wind.UnitLabel(unit);
            }
            void SetU(string k)
            {
                if (k == unit) return;
                double tk = Wind.ToKmh(U.Num(wThr.Text) ?? W.Threshold, unit), rk = Wind.ToKmh(U.Num(wRiseV.Text) ?? W.RiseStep, unit);
                unit = k; wThr.Text = U.F(Wind.FromKmh(tk, unit), "0"); wRiseV.Text = U.F(Wind.FromKmh(rk, unit), "0"); PaintU();
            }
            uK.Click += (_, _) => SetU("kmh"); uM.Click += (_, _) => SetU("mph"); uN.Click += (_, _) => SetU("kn");
            PaintU();
            var last = Wind.Last;
            var wLast = U.Lbl(last == null ? L.T("Nessuna lettura ancora") : L.F("Ultima lettura: {0}, raffiche {1}, da {2}° ({3})", Wind.Fmt(last.SpeedKmh, unit), Wind.Fmt(last.GustKmh, unit), U.F(last.DirDeg, "0"), Wind.Compass(last.DirDeg)), 11.5, false, Pal.Muted);
            var wTest = U.Pill("Prova l'avviso", () =>
            {
                var m = MainWindow.Current; if (m == null) return;
                m.ShowWind(Wind.Last ?? new WindReading { SpeedKmh = Wind.ToKmh(U.Num(wThr.Text) ?? 60, unit) + 5, GustKmh = Wind.ToKmh(U.Num(wThr.Text) ?? 60, unit) + 15, DirDeg = 240, When = DateTime.UtcNow });
            }, false, null, "Apre l'avviso con l'ultima lettura (o con dati di prova) senza aspettare il vento");
            sp.Children.Add(U.Card("Vento forte",
                U.Lbl(L.F("Dal tuo QTH ({0}) YA-ROT legge il vento attuale e previsto da Open-Meteo, senza chiave.", S.Locator.ToUpperInvariant()), 11.5, false, Pal.Muted),
                wOn,
                U.Field("Avvisa e proponi il parcheggio sopra", U.Row(wThr, uK, uM, uN), "Velocità minima del vento da cui parte l'avviso"),
                wGust,
                U.Field("Controlla ogni (minuti)", U.Row(wEvery, U.Lbl("e nelle prossime ore di previsione:", 12, false, Pal.Muted), wAhead)),
                U.Field("Tolleranza della direzione (°)", wTol, "Se il vento cambia direzione entro questi gradi non si muove nulla; oltre, l'avviso si ripete"),
                U.Field("Proposta di serie nell'avviso", wDef, "Boom allineato: antenna verso il vento o 180° oltre. Boom al vento: antenna a 90° o 270° dal vento. Vale sempre la direzione più vicina"),
                U.Row(wRise, wRiseV, uLbl),
                wAuto,
                U.Row(wTest, wLast)));
            _save.Add(() =>
            {
                W.On = wOn.IsChecked == true; W.Unit = unit;
                W.Threshold = Math.Clamp(U.Num(wThr.Text) ?? W.Threshold, 5, 300);
                W.Gusts = wGust.IsChecked == true;
                W.EveryMin = int.TryParse(wEvery.Text, out int ev) ? Math.Clamp(ev, 5, 180) : 15;
                W.AheadHours = int.TryParse(wAhead.Text, out int ah) ? Math.Clamp(ah, 0, 24) : 3;
                W.DirTolerance = Math.Clamp(U.Num(wTol.Text) ?? 30, 5, 180);
                W.RepeatOnRise = wRise.IsChecked == true; W.RiseStep = Math.Clamp(U.Num(wRiseV.Text) ?? 10, 1, 100);
                W.AutoAfter5 = wAuto.IsChecked == true;
                W.Default = defK[Math.Max(0, wDef.SelectedIndex)];
            });
            // 0.7.6: sicurezza della rotazione e contatori per la manutenzione
            var sMax = Text(S.SafetyMaxSec.ToString(), 60); var sStall = Text(S.SafetyStallSec.ToString(), 60); var sRetry = Text(S.SafetyRetries.ToString(), 60);
            var sBig = U.Check("Chiedi conferma per le rotazioni oltre 180° comandate a mano", S.ConfirmBigTurn);
            var stat = U.Lbl(L.F("Rotore principale: {0} ore di rotazione, {1} giri completi ({2}°)", (S.StatSeconds / 3600).ToString("0.0"), (S.StatDegrees / 360).ToString("0"), S.StatDegrees.ToString("0")), 12, false, Pal.Fore);
            sp.Children.Add(U.Card("Sicurezza della rotazione",
                U.Field("STOP se la posizione non cambia per (s)", sStall, "Dopo un comando: rotore bloccato, fine corsa, encoder o cavo guasto. 0 = spento"),
                U.Field("Prima dello STOP ripeti il comando (volte)", sRetry, "Se il rotore si ferma a più di 5° dal bersaglio o va oltre, YA-ROT rimanda il comando fino a queste volte. 0 = mai"),
                U.Field("STOP se la rotazione dura più di (s)", sMax, "Il rotore gira ma non arriva mai. 0 = spento"),
                sBig,
                stat,
                U.Pill("Azzera i contatori", () => { S.StatSeconds = 0; S.StatDegrees = 0; stat.Text = L.T("contatori azzerati"); })));
            _save.Add(() =>
            {
                S.SafetyStallSec = int.TryParse(sStall.Text, out int st) ? Math.Clamp(st, 0, 600) : 10;
                S.SafetyMaxSec = int.TryParse(sMax.Text, out int mx) ? Math.Clamp(mx, 0, 3600) : 120;
                S.SafetyRetries = int.TryParse(sRetry.Text, out int rt) ? Math.Clamp(rt, 0, 5) : 2;
                S.ConfirmBigTurn = sBig.IsChecked == true;
            });
            var n1 = U.Check("Invia la posizione dell'antenna a N1MM Logger+", S.N1mmSend);
            var n1a = Text(S.N1mmSendAddress, 120); var n1p = Text(S.N1mmSendPort.ToString(), 70); var n1n = Text(S.N1mmRotorName, 110);
            sp.Children.Add(U.Card("N1MM Logger+ in tutte e due le direzioni",
                U.Lbl("N1MM comanda YA-ROT sulla porta di Impostazioni › UDP e FT8; qui YA-ROT rimanda ogni secondo l'azimut letto, come il server di rotori di N1MM (di serie porta 13010).", 11.5, false, Pal.Muted),
                n1, U.Field("Indirizzo e porta", U.Row(n1a, n1p)), U.Field("Nome del rotore in N1MM", n1n)));
            var scale = Text(S.MapTextScale.ToString("0.##", CultureInfo.InvariantCulture), 60);
            sp.Children.Add(U.Card("Mappa grande e monitor 4K",
                U.Field("Grandezza delle scritte (×)", scale, "1 = automatica; le scritte crescono già da sole con la finestra, qui si aggiunge un fattore da 0.7 a 2.5")));
            var burl = Text(S.BeaconUrl, 360);
            sp.Children.Add(U.Card("Beacon",
                U.Field("Indirizzo dell'elenco (vuoto = IARU Regione 1)", burl, Beacons.DefaultUrl),
                U.Lbl("I beacon personali si aggiungono in Dati/beacon-personali.csv (nominativo;MHz;locatore;note) o con «Importa file…» nella finestra dei beacon.", 11.5, false, Pal.Muted),
                U.Pill("Apri la finestra dei beacon", () => { var m = MainWindow.Current; if (m != null) BeaconWindow.Open(m); })));
            _save.Add(() =>
            {
                foreach (var m in memList)
                {
                    Memory.Repair(m);
                    // 1.1.4: un nominativo trovato nel file dei locatori si salva come locatore (il nome resta, o diventa il nominativo)
                    if (Memory.LooksLikeCall(m.Target))
                    {
                        string g = null; try { g = Call3.Lookup(S.Call3File, m.Target, out _); } catch { }
                        if (g != null) { if (m.Name == "") m.Name = m.Target.ToUpperInvariant(); m.Target = g; }
                    }
                    if (m.Name == "" && m.Target != "") m.Name = m.Target;
                }
                S.Memories = memList.Where(m => m.Name != "" || m.Target != "").Select(m => new Memory { Name = m.Name, Target = m.Target }).ToList();
                S.AutoParkMin = int.TryParse(parkMin.Text, out int pm) ? Math.Max(0, pm) : 0;
                S.ParkOnExit = parkExit.IsChecked == true;
                S.N1mmSend = n1.IsChecked == true; S.N1mmSendAddress = (n1a.Text ?? "127.0.0.1").Trim();
                S.N1mmSendPort = int.TryParse(n1p.Text, out int np) && np > 0 && np < 65536 ? np : 13010; S.N1mmRotorName = string.IsNullOrWhiteSpace(n1n.Text) ? "YA-ROT" : n1n.Text.Trim();
                S.MapTextScale = Math.Max(0.7, Math.Min(2.5, U.Num(scale.Text) ?? 1));
                S.BeaconUrl = (burl.Text ?? "").Trim();
            });
            return sp;
        }

        // ------------------------------------------------------------ dati

        Control DataTab()
        {
            var sp = new StackPanel { Spacing = 6 };
            var path = Text(S.Call3Path, 360);
            var info = U.Lbl(File.Exists(S.Call3File) ? $"In uso: {S.Call3File} ({new FileInfo(S.Call3File).Length / 1e6:0.0} MB, {File.GetLastWriteTime(S.Call3File):dd/MM/yyyy})" : "CALL3.TXT non ancora presente: premi Aggiorna.", 12);
            Button upd = null;
            upd = U.Pill("Aggiorna CALL3.TXT", async () =>
            {
                upd.IsEnabled = false;
                string p = string.IsNullOrWhiteSpace(path.Text) ? Path.Combine(AppSettings.DataDir, "CALL3.TXT") : path.Text.Trim();
                try { info.Text = await Call3.UpdateAsync(Http, p, t => Dispatcher.UIThread.Post(() => info.Text = t)); }
                catch (Exception ex) { info.Text = "Aggiornamento non riuscito: " + ex.Message; }
                upd.IsEnabled = true;
            }, true);
            sp.Children.Add(U.Card("CALL3.TXT (nominativo → locatore)",
                U.Lbl("Stesse fonti di LIVETROPOVHF e MSHV-IC8TEM: WSJT-X Improved, CALL3 EME di W7GJ, grid_data.bin di JTDX, più le voci del file precedente. Le voci a mano e i blocchi di LIVETROPOVHF/NBMODES restano in cima. Puoi usare il CALL3.TXT di LIVETROPOVHF scrivendone qui il percorso.", 11.5, false, Pal.Muted),
                U.Field("Percorso (vuoto = Dati/CALL3.TXT)", path), U.Row(upd), info));

            var tle = Text(S.TleUrl, 380); var age = Text(N(S.TleMaxAgeH), 60); var iv = Text(S.TrackIntervalS.ToString(), 60);
            sp.Children.Add(U.Card("Satelliti",
                U.Field("Elementi kepleriani (URL)", tle, "Predefinito: gruppo «amateur» di CelesTrak; le frequenze vengono da SatNOGS DB"),
                U.Field("Riscarica dopo (ore)", age),
                U.Field("Inseguimento: ogni (s)", iv)));
            var autoUpd = U.Check("Controlla da solo le versioni nuove e avvisami", S.AutoUpdate);
            var updState = U.Lbl(L.T(Updater.Status), 11.5, false, Pal.Muted);
            Action<string> onUpd = t => Dispatcher.UIThread.Post(() => updState.Text = t);
            Updater.Changed += onUpd; Closed += (_, _) => Updater.Changed -= onUpd;
            sp.Children.Add(U.Card("Aggiornamento",
                U.Lbl(L.F("Versione installata: {0}. Su Windows il setup nuovo si scarica, si controlla con impronta e firma digitale e si installa dopo la tua conferma; impostazioni e dati restano.", MainWindow.Version), 11.5, false, Pal.Muted),
                autoUpd, U.Row(U.Pill("Controlla adesso", () => _ = Updater.CheckAsync(true), true), U.Pill("Pagina dei download", UpdateWindow.OpenPage)), updState));
            sp.Children.Add(U.Lbl(L.F("Tutti i file stanno in {0} (mai in AppData).", AppSettings.DataDir), 11.5, false, Pal.Muted));
            _save.Add(() =>
            {
                S.Call3Path = (path.Text ?? "").Trim().Trim('"');
                if (S.AutoUpdate != (autoUpd.IsChecked == true)) { S.AutoUpdate = autoUpd.IsChecked == true; if (S.AutoUpdate) Updater.Start(true); else Updater.Stop(); }
                if (!string.IsNullOrWhiteSpace(tle.Text)) S.TleUrl = tle.Text.Trim();
                S.TleMaxAgeH = Math.Max(1, D(age, 12));
                S.TrackIntervalS = int.TryParse(iv.Text, out int v) ? Math.Max(1, v) : 2;
            });
            return sp;
        }

        Control LogTab(List<string> log)
        {
            var tb = new TextBox
            {
                IsReadOnly = true, AcceptsReturn = true, FontFamily = Pal.Mono, FontSize = 11.5, Height = 400,
                Text = string.Join("\n", log.AsEnumerable().Reverse().Take(300))
            };
            return new StackPanel { Spacing = 4, Children = { U.Row(U.Pill("Apri il file di log", DiagLog.Open, true), U.Lbl(L.T("Dati/log, un file al giorno"), 11.5, false, Pal.Muted)), U.Lbl("Ultimi messaggi (i più recenti in alto); il registro completo è in Dati/registro.txt.", 11.5, false, Pal.Muted), tb } };
        }
    }
}
