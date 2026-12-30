// YA-ROT - finestra principale: mappa azimutale a sinistra, comandi a destra, fascia scura in alto e barra di stato in basso.
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace YaRot
{
    public sealed class MainWindow : Window
    {
        FinestraMemorizzata placement;
        // chiavi di FinestraMemorizzata sui campi delle impostazioni (WinX/WinY/WinW/WinH/WinMax)
        string WinGet(string k)
        {
            var ci = System.Globalization.CultureInfo.InvariantCulture;
            switch (k)
            {
                case "finestra_x": return S.WinX == int.MinValue ? null : S.WinX.ToString(ci);
                case "finestra_y": return S.WinY == int.MinValue ? null : S.WinY.ToString(ci);
                case "finestra_larghezza": return S.WinX == int.MinValue ? null : S.WinW.ToString(ci);
                case "finestra_altezza": return S.WinX == int.MinValue ? null : S.WinH.ToString(ci);
                case "finestra_massimizzata": return S.WinMax ? "1" : "0";
            }
            return null;
        }
        void WinSet(string k, string v)
        {
            var ci = System.Globalization.CultureInfo.InvariantCulture;
            int n; double d;
            switch (k)
            {
                case "finestra_x": if (int.TryParse(v, System.Globalization.NumberStyles.Integer, ci, out n)) S.WinX = n; break;
                case "finestra_y": if (int.TryParse(v, System.Globalization.NumberStyles.Integer, ci, out n)) S.WinY = n; break;
                case "finestra_larghezza": if (double.TryParse(v, System.Globalization.NumberStyles.Float, ci, out d)) S.WinW = d; break;
                case "finestra_altezza": if (double.TryParse(v, System.Globalization.NumberStyles.Float, ci, out d)) S.WinH = d; break;
                case "finestra_massimizzata": S.WinMax = v == "1"; break;
            }
        }

        public static readonly string Version = typeof(MainWindow).Assembly.GetName().Version?.ToString(3) ?? "0.1.0";

        public readonly AppSettings S;
        public readonly RotorController Rot;
        readonly Listeners Udp = new Listeners();
        readonly RotctldServer Rctl = new RotctldServer();
        readonly List<RotctldServer> RctlExtra = new List<RotctldServer>();   // 0.7.6: un rotctld per ogni rotore in più
        readonly WebServer Web = new WebServer();
        readonly StatusFileWatcher StatusFiles = new StatusFileWatcher();
        public readonly MapData Data = new MapData();
        public readonly Satellites Sats = new Satellites();
        readonly Kc2gData Kc2g = new Kc2gData();
        readonly AuroraData Aurora = new AuroraData();
        string _previSat = ""; bool? _previAos;
        DateTime _lastOverlay = DateTime.MinValue, _lastCollm = DateTime.MinValue;
        StripWindow _strip;

        /// <summary>0.7.5: riduce a icona la mappa e la striscia insieme (pulsante «–» della striscia, che non ha cornice).</summary>
        /// <summary>0.7.6: pulsante «–» della striscia: si riduce a icona solo la striscia, la mappa resta aperta.</summary>
        public void MinimizeStrip()
        {
            if (_strip?.IsVisible != true) return;
            DiagLog.Write("vista", "striscia ridotta a icona" + (IsVisible ? ", la mappa resta aperta" : ""));
            _strip.WindowState = WindowState.Minimized;
        }

        public void MinimizeAll()
        {
            DiagLog.Write("vista", "ridotto a icona");
            if (IsVisible) WindowState = WindowState.Minimized;
            if (_strip?.IsVisible == true) _strip.WindowState = WindowState.Minimized;
        }

        /// <summary>Quando una delle due finestre torna dalla barra delle applicazioni, torna anche l'altra.</summary>
        public void RestoreAll(Window from)
        {
            if (IsVisible && from != this && WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
            if (_strip?.IsVisible == true && from != _strip && _strip.WindowState == WindowState.Minimized) _strip.WindowState = WindowState.Normal;
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs e)
        {
            base.OnPropertyChanged(e);
            if (e.Property != WindowStateProperty) return;
            // la striscia (sempre in primo piano) segue la mappa quando questa si riduce a icona o torna
            // 1.1.4 (IC8TEM 29/12/2026): riducendo a icona la finestra principale la fascia resta sullo schermo
            if (WindowState == WindowState.Minimized) { }
            else if (e.OldValue is WindowState.Minimized) RestoreAll(this);
        }
        public RelayBoard Relays;
        DateTime _lastRelayPoll = DateTime.MinValue, _rotMoved = DateTime.MinValue;
        bool _linkLost, _lostMoving, _closeAsked; double? _lostTarget;
        double? _lastRotAz;
        public string Band = "";
        public double FreqMHz;
        bool _quit, _started;
        /// <summary>Si alza ogni secondo e a ogni lettura del rotore: le strisce si aggiornano.</summary>
        public event Action Refreshed;
        public Horizon Hz = Horizon.Load();
        public static MainWindow Current;
        public static readonly HttpClient Http = MakeHttp();

        AzMap Map;
        TextBlock lblAz, lblEl, lblTarget, lblAlert, lblStatus, lblRotor, lblSearch, lblTrack, lblRemote, lblSky;
        Border alertBox;
        readonly List<Button> _relayButtons = new List<Button>();
        TextBlock lblRelay;
        TextBox txtAz, txtEl, txtSearch;
        Button btnConnect, btnCont, btnWorld, btnEcc;
        Border eccBar; TextBox eccCenter;
        ComboBox cbMode, cbObject, cbBeam, cbAnt, cbOther;
        CheckBox chkTrack;
        StackPanel elRow;
        readonly List<string> _log = new List<string>();

        // ricerca / punto scelto
        LatLon? _pt; string _ptCall = "", _ptGrid = "";
        double _ptAz, _ptKm;
        // inseguimento
        DateTime _lastTrackCmd = DateTime.MinValue, _lastTrackCalc = DateTime.MinValue, _lastPassCalc = DateTime.MinValue;
        SatPass? _pass;
        string _alert = "";
        DateTime _alertTime;
        double? _lastRemoteAz;

        static HttpClient MakeHttp()
        {
            var h = new HttpClient { Timeout = TimeSpan.FromMinutes(5) };   // tempi lunghi, come LIVETROPOVHF
            h.DefaultRequestHeaders.UserAgent.ParseAdd("YA-ROT/" + Version + " (IC8TEM)");
            return h;
        }

        public MainWindow(AppSettings s)
        {
            Current = this;
            DiagLog.Startup(Version);
            try
            {
                Opened += (_, _) =>
                {
                    foreach (var sc in Screens.All)
                        DiagLog.Write("schermo", $"{(sc.IsPrimary ? "principale" : "secondario")} · area {sc.Bounds} · area utile {sc.WorkingArea} · ridimensionamento {sc.Scaling:0.##}");
                };
            }
            catch { }
            S = s;
            Rot = new RotorController(S);
            Title = "YA-ROT" + Instance.Tag + " " + Version + " – " + L.T("controllo rotore e mappa azimutale");
            try { Icon = new WindowIcon(Avalonia.Platform.AssetLoader.Open(new Uri("avares://YA-ROT/assets/ya-rot-256.png"))); } catch { }
            MinWidth = 680; MinHeight = 460;
            // dimensione, posizione, stato massimizzato e monitor ricordati, sempre dentro lo schermo (richiesta di IC8TEM del 20-25/12/2026)
            placement = new FinestraMemorizzata(this, WinGet, S.WinW, S.WinH);
            BuildUi();

            Rot.Changed += () => Dispatcher.UIThread.Post(UpdateRotor);
            Rot.Trace += t => Dispatcher.UIThread.Post(() => Log("rotore: " + t, false));
            Rot.Alarm += a => Dispatcher.UIThread.Post(() => { Alert("STOP " + L.T("di sicurezza") + ": " + a); try { Console.Beep(); } catch { } });
            Udp.Position = () => (Rot.GeoAz, Rot.El);
            Rctl.Position = () => (Rot.GeoAz, Rot.El);
            Rctl.Range = () => Rot.Range;
            Rctl.Command += c => Dispatcher.UIThread.Post(() => OnRemote(c));
            Rctl.Log += t => Dispatcher.UIThread.Post(() => Log(t, false));
            Web.StatusJson = () => WebServer.Json(Rot, S.Call != "" ? S.Call : S.Locator, S.Rotor.ParkAz);
            Web.Point = (az, rot) => { string why = ""; Dispatcher.UIThread.Invoke(() => { why = WebPoint(az, rot); }); return why; };
            Web.Stop = () => Dispatcher.UIThread.Post(() => { Rot.Stop(); Log("STOP " + L.T("dalla pagina web"), true); });
            Web.Park = () => Dispatcher.UIThread.Post(() => GoHeading(S.Rotor.ParkAz, null, "park " + L.T("dalla pagina web")));
            Web.Select = n => Dispatcher.UIThread.Post(() => { Rot.Target = n; S.Save(); BuildUi(); });
            Web.Log += t => Dispatcher.UIThread.Post(() => Log(t, false));
            Web.MapPng = () => { byte[] b = null; try { Dispatcher.UIThread.Invoke(() => b = MapSnapshot()); } catch { } return b; };
            Udp.Command += c => Dispatcher.UIThread.Post(() => OnRemote(c));
            Udp.Log += t => Dispatcher.UIThread.Post(() => Log(t, false));
            StatusFiles.Command += c => Dispatcher.UIThread.Post(() => OnRemote(c));
            Data.Changed += () => Dispatcher.UIThread.Post(() => Map?.Rebuild());
            Sats.Changed += () => Dispatcher.UIThread.Post(FillObjects);
            AppSettings.SaveError += m => Dispatcher.UIThread.Post(() => Alert(m));
            if (AppSettings.LoadNote != "") { string ln = L.F(AppSettings.LoadNote, AppSettings.LoadNoteArgs); Dispatcher.UIThread.Post(() => { Log(ln, true); Alert(ln); }); }
            Refreshed += UpdateRelayButtons;

            Opened += async (_, _) =>
            {
                // Avalonia rilancia Opened ogni volta che la finestra nascosta torna visibile (clic su «Mappa» dalla striscia):
                // l'avvio va fatto una volta sola, altrimenti riapriva la striscia e nascondeva di nuovo la mappa
                if (_started) return;
                _started = true;
                if (TestMapSwitch) { S.FirstRunDone = true; S.Locator = "JN70CN83CL"; }
                if (TestRotors)
                {
                    // --prova-rotori: due rotctld simulati (Hamlib, porte 4540 e 4541): il principale e uno in più
                    S.FirstRunDone = true; S.Locator = "JN70CN83CL"; S.View = "mappa"; S.SideStrip = ""; S.AutoConnect = true; S.ModUdp = false; S.ConfirmBigTurn = false;
                    S.Udp.WebEnabled = true; S.Udp.WebPort = 8074; S.Udp.WebPassword = "";
                    S.Rotor.Type = "rotctld (Hamlib in rete)"; S.Rotor.Host = "127.0.0.1"; S.Rotor.TcpPort = 4540; S.Rotor.RangeAuto = false; S.Rotor.MinAz = 0; S.Rotor.MaxAz = 360;
                    S.ExtraRotors = new List<ExtraRotor> { new ExtraRotor { Name = "432", R = new RotorSettings { Type = "rotctld (Hamlib in rete)", Host = "127.0.0.1", TcpPort = 4541, RangeAuto = false, MinAz = 0, MaxAz = 360 } },
                        new ExtraRotor { Name = "TCP", R = new RotorSettings { Type = "GS-232B", Network = true, Host = "127.0.0.1", TcpPort = 4542, RangeAuto = false, MinAz = 0, MaxAz = 360 } },
                        new ExtraRotor { Name = "PST", R = new RotorSettings { Type = "Prosistel", Network = true, Host = "127.0.0.1", TcpPort = 20108 } } };
                    // il quarto posto è per la prova della libreria Hamlib (modello 1, finto) al posto del rotore principale rotctld
                    if (Environment.GetEnvironmentVariable("YAROT_PROVA_HAMLIB") == "1") { S.Rotor.Type = "Hamlib (libreria, tutti i modelli)"; S.Rotor.HamlibModel = 1; }
                }
                if (TestRealClicks) { S.FirstRunDone = true; S.Locator = "JN70CN83CL"; S.View = "mappa"; S.SideStrip = ""; }
                bool wasInstalled = S.FirstRunDone;
                if (!S.FirstRunDone && !Screenshots)
                {
                    var fr = new FirstRunWindow(S, Http);
                    await fr.ShowDialog(this);
                    IsEnabled = true; Activate();   // su alcuni desktop Linux la finestra restava bloccata dopo il dialogo
                    if (fr.Done) { BuildUi(); Title = "YA-ROT" + Instance.Tag + " " + Version + " – " + L.T("controllo rotore e mappa azimutale"); }
                    Map.Rebuild();
                }
                // 1.2: dopo un aggiornamento si mostrano le novità (non alla prima installazione né nelle istanze in più)
                if (S.LastRunVersion != Version)
                {
                    string from = S.LastRunVersion == "" ? "1.1.3" : S.LastRunVersion;
                    if (wasInstalled && !Screenshots && !TestMapSwitch && !TestRealClicks && !TestRotors && Instance.N == 1 && NewsWindow.V(Version) > NewsWindow.V(from))
                        NewsWindow.ShowIfAny(this, from);
                    S.LastRunVersion = Version; S.Save();
                }
                if (S.ModUdp) Udp.Start(S.Udp);
                if (Udp.Errors.Count > 0) Alert("UDP: " + string.Join("; ", Udp.Errors));
                StartRotctld();
                // 0.7.6: il percorso del programma può cambiare (aggiornamento, AppImage spostato): si riscrive la voce di avvio automatico
                // 1.0.7: l'avvio automatico è solo della prima istanza (poi avvia lei le altre configurate)
                if (!Screenshots && !TestMapSwitch && !TestRealClicks)
                {
                    if (Instance.N == 1)
                    {
                        if (S.AutoStartOs) Autostart.Set(true);
                        int gone = Autostart.RemoveOthers();
                        if (gone > 0) Log(L.F("tolte {0} voci di avvio automatico delle altre istanze: ora parte solo la prima, che avvia le altre configurate", gone), true);
                    }
                    else if (Autostart.IsEnabled()) Autostart.Set(false);
                }
                if (S.AutoConnect) Rot.Connect();
                if (S.MoonWindowOpen && S.ModSky && !Screenshots && !TestMapSwitch && !TestRealClicks && !TestRotors) Dispatcher.UIThread.Post(() => MoonWindow.Open(this));
                // 1.0.6 (IC8TEM 18/12/2026): la prima istanza fa partire le altre istanze configurate (rotori indipendenti)
                if (!Screenshots && !TestMapSwitch && !TestRealClicks && !TestRotors)
                    _ = Task.Run(async () =>
                    {
                        await Task.Delay(1500);
                        var st = Instance.StartOthers(S.Rotor);
                        if (st.Count > 0) Dispatcher.UIThread.Post(() => Log(L.F("avviate le altre istanze configurate: {0}", string.Join(", ", st.Select(n => "[" + n + "]"))), true));
                    });
                StartRelays();
                if (TestMapSwitch) { S.FirstRunDone = true; S.View = "orizzontale"; }
                // 0.7.6: fascia orizzontale + mappa, fascia verticale + mappa, solo mappa; 1.0.2: di nuovo anche solo il fascione
                if (!Screenshots && (TestMapSwitch || S.View == "orizzontale" || S.View == "verticale")) ShowStrip();
                else if (!Screenshots && S.SideStrip != "" && (!S.SideStripOff || S.CompactStart))
                {
                    ShowSideStrip();
                    // 1.4 (IC8TEM 30/12/2026): chiuso in vista compatta (sola striscia) riparte in vista compatta
                    if (S.CompactStart && !TestMapSwitch && !TestRealClicks && !TestRotors) { DiagLog.Write("vista", "riparte compatta, come alla chiusura"); Hide(); }
                }
                if (TestRealClicks)
                {
                    // --prova-clic: le coordinate sullo schermo dei pulsanti vanno in Dati/pulsanti.txt; xdotool (CI) ci clicca
                    // davvero con il mouse e il registro dice quali clic arrivano (segnalazione da Linux KDE)
                    await Task.Delay(3000);
                    var lines = new List<string>();
                    foreach (var b in this.GetVisualDescendants().OfType<Button>())
                    {
                        if (b.Content is not string t || !b.IsEffectivelyVisible || b.Bounds.Width < 2) continue;
                        var p = b.PointToScreen(new Point(b.Bounds.Width / 2, b.Bounds.Height / 2));
                        lines.Add($"{t.Replace(' ', '_')} {p.X} {p.Y}");
                    }
                    File.WriteAllLines(Path.Combine(AppSettings.DataDir, "pulsanti.txt"), lines);
                    if (Avalonia.Application.Current?.ApplicationLifetime is Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime lt)
                        foreach (var w in lt.Windows)
                            DiagLog.Write("prova-clic", $"finestra {w.GetType().Name} «{w.Title}» visibile {w.IsVisible} pos {w.Position} dim {w.Bounds.Width:0}x{w.Bounds.Height:0} topmost {w.Topmost} abilitata {w.IsEnabled} attiva {w.IsActive}");
                    DiagLog.Write("prova-clic", $"{lines.Count} pulsanti, finestra {Position} scala {RenderScaling}");
                    await Task.Delay(45000);
                    (Avalonia.Application.Current?.ApplicationLifetime as Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime)?.Shutdown();
                }
                if (TestRotors)
                {
                    var f = Path.Combine(AppSettings.DataDir, "prova-rotori.txt");
                    await Task.Delay(4000);
                    File.AppendAllText(f, $"principale: {S.Rotor.Type} {Rot.RotorName} {Rot.Error}\n");
                    File.AppendAllText(f, $"collegati: principale {Rot.Connected}, in più {Rot.Followers.Count} {string.Join(",", Rot.Followers.Select(x => x.Connected))}\n");
                    // 1.0.1: il Prosistel dell'emulatore è in sud-stop con limiti 0…500: nord passante, overlap 140° a Sud (180…680)
                    foreach (var x in Rot.Followers.Where(x => x.RS.Type == "Prosistel"))
                    { var (mi, ma, _, _) = x.Range; File.AppendAllText(f, $"Prosistel: nord passante {x.RS.NorthPassing}, overlap {x.RS.ProsistelOverlap}, escursione {mi:0}…{ma:0}, posizione {x.RotorAz:0}, in overlap {x.InOverlap}, fine corsa {x.StopAndOverlap.Stop:0}° overlap {x.StopAndOverlap.OverlapSpan:0}°\n"); }
                    // 1.0.1: settori proposti dal terreno su un orizzonte finto (chiuso 100…130° e 350…10°)
                    { var hz = new Horizon { El = Enumerable.Range(0, 180).Select(i => { double az = i * Horizon.Step; return az >= 100 && az <= 130 || az >= 350 || az <= 10 ? 3.5 : 0.4; }).ToArray(), Dist = new double[180] };
                      File.AppendAllText(f, "settori dal terreno: " + string.Join(", ", hz.ClosedRuns(1).Select(r => $"{r.From:0}-{r.To:0} ({r.MaxEl:0.0}°)")) + "\n"); }
                    // 1.0.2: Prosistel nord passante con settore vietato a Sud (170…190°): i giri per il Nord devono passare
                    foreach (var x in Rot.Followers.Where(x => x.RS.Type == "Prosistel"))
                    {
                        var keep = S.Sectors; S.Sectors = new List<Sector> { new Sector { From = 170, To = 190, Note = "prova" } };
                        var outs = new[] { 48.0, 300, 120, 250, 180 }.Select(t => { var pl = x.Plan(t, out string w); return $"{t:0}°→{(pl.HasValue ? pl.Value.ToString("0") : "no (" + w + ")")}"; });
                        File.AppendAllText(f, $"nord passante con settore a Sud, da {x.RotorAz?.ToString("0") ?? "?"}: " + string.Join(", ", outs) + "\n");
                        S.Sectors = keep;
                    }
                    GoTarget(123, null, "prova");
                    await Task.Delay(9000);
                    File.AppendAllText(f, $"dopo 123°: principale {Rot.GeoAz:0} · {Rot.FollowersText}\n");
                    SetPoint(new LatLon(-33.9, 18.4), 165, 7700, "ZS1", "JF96");   // punto scelto, poi il riquadro LP della mappa
                    Map.ClickLongPath();
                    await Task.Delay(9000);
                    File.AppendAllText(f, $"dopo LP di 165° (345°): principale {Rot.GeoAz:0} · {Rot.FollowersText}\n");
                    // meteor scatter: punto caldo per un percorso verso Nord (0°) a 500, 1000, 2000 km, alle 03 e alle 10 UTC
                    await CollmHeight.LoadAsync(Http, CancellationToken.None);
                    File.AppendAllText(f, CollmHeight.Status + "\n");
                    foreach (var mode in new[] { "geometrico", "AMS" })
                        foreach (var hh in new[] { 3, 10 })
                            foreach (var dk in new[] { 500.0, 1000, 2000 })
                            {
                                var ms = new MsSettings { Mode = mode };
                                var r = MsHot.Adjust(ms, 0, dk, 41, 15, new DateTime(2026, 12, 14, hh, 0, 0, DateTimeKind.Utc));
                                File.AppendAllText(f, $"MS {mode} {hh:00} UTC {dk} km verso 0°: {(r.HasValue ? $"{r.Value.Az:0.0}° el {r.Value.El:0.0}° ({r.Value.Note})" : "-")}\n");
                            }
                    // 1.0.1: HOT A/B come MSHV e NBMODES (stesso calcolo: diretto 45°, 800/1200/2000 km)
                    foreach (var dk in new[] { 800.0, 1200, 2000 })
                        File.AppendAllText(f, $"HOT programma {dk} km verso 45°: A {MsHot.ProgramHot(45, dk, "A").Az:0}° B {MsHot.ProgramHot(45, dk, "B").Az:0}° · MS {MsHot.IsMsMode("MSK144")} {MsHot.IsMsMode("FT8")} · {MsHot.IsHotProgram("MSHV")} {MsHot.IsHotProgram("NBMODES-IC8TEM")} {MsHot.IsHotProgram("WSJT-X")}\n");
                    Rot.Stop();
                    await Task.Delay(2500);
                    File.AppendAllText(f, $"dopo STOP: {Rot.FollowersText}\n");
                    // parametri Prosistel (L e W) sul rotore in più «PST»: si leggono e si riscrivono uguali
                    var pst = Rot.Followers.FirstOrDefault(x => x.Label == "PST");
                    if (pst != null)
                        try
                        {
                            var d = await pst.OnProsistel(p => p.ListParams());
                            File.AppendAllText(f, $"Prosistel L: {string.Join(",", d)}\n");
                            var v = d.Skip(2).Take(15).Select(x => (int)(short)int.Parse(x)).ToArray();
                            await pst.OnProsistel(p => { p.WriteParams(v); return 0; });
                            File.AppendAllText(f, "Prosistel W: scritti\n");
                        }
                        catch (Exception ex) { File.AppendAllText(f, "Prosistel L/W: " + ex.Message + "\n"); }
                    (Avalonia.Application.Current?.ApplicationLifetime as Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime)?.Shutdown();
                }
                if (TestMapSwitch)
                {
                    await Task.Delay(4000);
                    File.AppendAllText(Path.Combine(AppSettings.DataDir, "prova-mappa.txt"), "striscia aperta, clic su Mappa\n");
                    ShowMapWindow(true);   // come il pulsante «Mappa» della striscia: tutte e due aperte
                    await Task.Delay(2500);
                    File.AppendAllText(Path.Combine(AppSettings.DataDir, "prova-mappa.txt"), $"striscia e mappa aperte: striscia {(_strip?.IsVisible == true)} mappa {IsVisible}\n");
                    _strip?.TestClick();
                    TestClick(this);
                    await Task.Delay(1500);
                    ShowMapWindow(false);
                    await Task.Delay(4000);
                    File.AppendAllText(Path.Combine(AppSettings.DataDir, "prova-mappa.txt"), $"dopo 4 s: finestra visibile={IsVisible}, larghezza={Bounds.Width}\n");
                    (Avalonia.Application.Current?.ApplicationLifetime as Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime)?.Shutdown();
                }
                // aggiornamento automatico con avviso
                Updater.SetupReady += (v, pkg, manual) => Dispatcher.UIThread.Post(async () =>
                {
                    var w = new UpdateWindow(L.F("È disponibile YA-ROT {0}", v),
                        L.T("Scaricata e controllata (firma valida). L'installazione chiude YA-ROT e lo riapre aggiornato; impostazioni e dati restano."),
                        L.T("Installa adesso"), true);
                    var owner = IsVisible ? this : (Window)_strip;
                    if (owner != null) await w.ShowDialog(owner); else { w.Show(); return; }
                    if (w.Install && Updater.RunSetup(pkg)) Quit();
                });
                // Linux e Mac: installata la versione nuova, YA-ROT si chiude e si riapre (o più tardi, se si preferisce)
                Updater.Ready += v => Dispatcher.UIThread.Post(async () =>
                {
                    var w = new UpdateWindow(L.F("YA-ROT {0} installato", v), L.T("YA-ROT si chiude e si riapre aggiornato; impostazioni e dati restano."), L.T("Riavvia adesso"), true);
                    var owner = IsVisible ? this : (Window)_strip;
                    if (owner != null) await w.ShowDialog(owner); else { w.Show(); return; }
                    if (w.Install && Updater.Relaunch()) Quit();
                });
                Updater.Available += (v, manual) => Dispatcher.UIThread.Post(async () =>
                {
                    var w = new UpdateWindow(L.F("È disponibile YA-ROT {0}", v), L.T("Su questo sistema l'aggiornamento si fa a mano: apri la pagina dei download."), L.T("Apri la pagina"), true);
                    var owner = IsVisible ? this : (Window)_strip;
                    if (owner != null) await w.ShowDialog(owner); else { w.Show(); return; }
                    if (w.Install) UpdateWindow.OpenPage();
                });
                StartTray();
                var applied = Updater.CleanAfterStart();
                if (applied != null) Log(applied, true);
                Updater.Start(S.AutoUpdate);
                var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
                timer.Tick += (_, _) => Tick();
                timer.Start();
                var maps = Data.LoadAsync(Http, S.Map.HighDetail);
                var sats = S.ModSatellites ? Sats.LoadAsync(Http, S.TleUrl, S.TleMaxAgeH, false) : Task.CompletedTask;
                Cities.Changed += () => Dispatcher.UIThread.Post(() => { if (Cities.All.Count > 0) { BuildUi(); _strip?.Rebuild(); } });
                var cities = S.CitiesShow || Screenshots ? Cities.LoadAsync(Http) : Task.CompletedTask;
                if (Screenshots) { await Task.WhenAll(maps, sats, cities); await TakeScreenshots(); }
                else await maps;
            };
            Closing += (_, e) =>
            {
                // solo con la vecchia vista «solo striscia» la mappa si nasconde; con la fascia a lato chiudere la mappa chiude YA-ROT
                if (!_quit && _strip != null && _strip.IsVisible && !_strip.Side) { e.Cancel = true; Hide(); return; }
                // 0.7.6: con la fascia aperta si chiede ogni volta: chiudere YA-ROT o solo la mappa (la fascia resta)
                if (!_quit && _strip != null && _strip.IsVisible && _strip.Side && !Screenshots && !TestMapSwitch && !TestRealClicks && !TestRotors) { e.Cancel = true; _ = AskClose(); return; }
                // 1.0.5 (scelta di IC8TEM): chiudendo con il rotore che gira si chiede se fermarlo o lasciarlo finire
                if (!_closeAsked && !S.ParkOnExit && RotorMoving && !Screenshots && !TestMapSwitch && !TestRealClicks && !TestRotors)
                { e.Cancel = true; _ = AskCloseMoving(); return; }
                _quit = true;
                var st = _strip; _strip = null;
                try { st?.Close(); } catch { }
                if (double.IsFinite(Width) && Width > 0) S.WinW = Width; if (double.IsFinite(Height) && Height > 0) S.WinH = Height;
                try { placement?.Save(WinSet); } catch { }
                if (!_noSave) S.Save();
                Udp.Stop();
                Rctl.Stop(); foreach (var x in RctlExtra) x.Stop(); Web.StopServer();
                ParkBeforeExit();
                try { _tray?.Dispose(); } catch { }
                Rot.Dispose();
                try { _n1mmOut?.Dispose(); } catch { }
            };
            Closed += (_, _) => (Avalonia.Application.Current?.ApplicationLifetime as Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime)?.Shutdown();
        }

        // ============================================================ interfaccia

        /// <summary>Apre un indirizzo nel browser (pulsanti GitHub e Ko-fi).</summary>
        async void OpenLink(string url)
        {
            try { await Launcher.LaunchUriAsync(new Uri(url)); } catch (Exception ex) { ErrorLog.Write("apertura di " + url, ex); }
        }

        void BuildUi()
        {
            Background = Pal.B(Pal.Back);
            var root = new DockPanel();

            // fascia in alto
            var top = new Border { Background = Pal.B(Pal.Track), Padding = new Thickness(12, 6) };
            var tl = new DockPanel();
            var title = new TextBlock { Text = "YA-ROT", FontSize = 19, FontWeight = FontWeight.Bold, Foreground = Pal.B(Pal.BarFore), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0) };
            DockPanel.SetDock(title, Dock.Left); tl.Children.Add(title);
            var right = U.Row(
                btnCont = U.Pill("Continentale", () => SetMode("continentale")),
                btnWorld = U.Pill("Mondiale", () => SetMode("mondiale")),
                btnEcc = U.Pill("Eccentrica", () => SetMode("eccentrica"), false, null, "Mappa azimutale con il centro dove vuoi: la stazione resta al suo posto e il lobo segue i veri cerchi massimi"),
                btnConnect = U.Pill("Collega", ToggleConnect, true),
                U.Pill("Striscia", ToggleSideStrip, false, null, "Mostra o nasconde la fascia a lato (la mappa resta aperta)"),
                U.Pill("Impostazioni", OpenSettings),
                U.Pill("◎", () => BigRoseWindow.Open(this), false, null, "Rosa grande a schermo intero (Esc per uscire)"),
                U.Pill("🌙", ToggleNight, false, null, "Tema notte rosso su nero e ritorno al tema di prima"),
                U.Pill("?", () => HelpWindow.Open(S, this), false, null, "Aiuto (F1)"));
            DockPanel.SetDock(right, Dock.Right); tl.Children.Add(right);
            lblRotor = new TextBlock { FontSize = 12.5, Foreground = Pal.B(Pal.BarMuted), VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
            tl.Children.Add(lblRotor);
            top.Child = tl;
            DockPanel.SetDock(top, Dock.Top); root.Children.Add(top);

            // barra di stato
            var st = new Border { Background = Pal.B(Pal.Track), Padding = new Thickness(10, 3) };
            lblStatus = new TextBlock { FontSize = 12, Foreground = Pal.B(Pal.BarFore), TextTrimming = TextTrimming.CharacterEllipsis };
            // pulsanti Ko-fi e GitHub, a destra nella barra di stato (in alto toglievano posto allo stato del rotore)
            var stLine = new DockPanel();
            foreach (var (testo, url) in new[] { ("♥ Ko-fi", "https://ko-fi.com/ic8tem"), ("GitHub", "https://github.com/ic8tem/YA-ROT") })
            {
                var bl = U.Pill(testo, () => OpenLink(url), false, null, url);
                bl.Padding = new Thickness(9, 0); bl.FontSize = 11; bl.Margin = new Thickness(6, 0, 0, 0);
                DockPanel.SetDock(bl, Dock.Right); stLine.Children.Add(bl);
            }
            lblStatus.VerticalAlignment = VerticalAlignment.Center;
            stLine.Children.Add(lblStatus);
            st.Child = stLine;
            DockPanel.SetDock(st, Dock.Bottom); root.Children.Add(st);

            // colonna destra
            var side = new StackPanel { Width = 262, Margin = new Thickness(0, 8, 8, 8) };
            var sv = new ScrollViewer { Content = side, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled };
            DockPanel.SetDock(sv, Dock.Right); root.Children.Add(sv);

            // antenna
            lblAz = new TextBlock { Text = "---°", FontSize = 34, FontWeight = FontWeight.Bold, Foreground = Pal.B(Pal.Accent) };
            lblEl = U.Lbl("", 13, true, Pal.Muted);
            lblTarget = U.Lbl("", 12, false, Pal.Muted);
            lblAlert = new TextBlock { FontSize = 12.5, FontWeight = FontWeight.Bold, Foreground = Pal.B(Pal.Rgb(255, 255, 255)), TextWrapping = TextWrapping.Wrap };
            alertBox = new Border { Background = Pal.B(Pal.Orange), CornerRadius = new CornerRadius(8), Padding = new Thickness(8, 4), Child = lblAlert, IsVisible = false };
            txtAz = U.Box("", 62, "az°"); txtEl = U.Box("", 52, "el°");
            KeyDown -= OnKeyHelp; KeyDown += OnKeyHelp;
            txtAz.KeyDown += (_, e) => { if (e.Key == Avalonia.Input.Key.Enter) GoTyped(); };
            txtEl.KeyDown += (_, e) => { if (e.Key == Avalonia.Input.Key.Enter) GoTyped(); };
            elRow = U.Row(U.Lbl("El", 12.5), txtEl);
            var goRow = U.Row(U.Lbl("Az", 12.5), txtAz, elRow, U.Pill("Vai", GoTyped, true));
            var stopRow = U.Row(
                U.Pill("STOP", () => { StopRoute(); Rot.Stop(); Log("STOP", true); }, false, Pal.Red),
                U.Pill("Park", () => GoHeading(S.Rotor.ParkAz, null, "park")));
            // 1.1 (IW5DHN, IC8TEM): correzioni di 1, 2, 5 e 10 gradi
            var nudgeRow = NudgeRow(Nudge, 3);
            // 1.0.8 (IZ7NLJ): inseguimento ben visibile
            lblTrackBanner = new TextBlock { FontSize = 13, FontWeight = FontWeight.Bold, Foreground = Pal.B(Pal.Rgb(255, 255, 255)), TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
            var stopTrack = U.Pill("Ferma", () => SetTrackOn(false), false, null, "Smetti di inseguire (il rotore resta dov'è)");
            trackBanner = new Border { Background = Pal.B(TrackColor), CornerRadius = new CornerRadius(8), Padding = new Thickness(8, 4), IsVisible = false,
                Child = new DockPanel { Children = { DockRightCtl(stopTrack), lblTrackBanner } } };
            side.Children.Add(U.Card("Antenna", U.Row(lblAz, lblEl), lblTarget, alertBox, trackBanner, BandsAsk(), goRow, stopRow, nudgeRow));

            // antenne sul rotore e lobo
            cbAnt = new ComboBox { ItemsSource = S.Antennas.Select(x => x.Name).ToList(), SelectedIndex = S.ActiveAntenna, Width = 150, FontSize = 12.5 };
            cbAnt.SelectionChanged += (_, _) => { if (cbAnt.SelectedIndex >= 0) SetActiveAntenna(cbAnt.SelectedIndex); };
            var beams = new[] { 6, 8, 10, 12, 15, 18, 20, 25, 30, 32, 35, 40, 45, 50, 60, 70, 78, 90, 120, 180 }.Select(b => b + "°").ToList();
            string cur = U.F(Math.Round(S.Antenna.BeamWidth)) + "°";
            if (!beams.Contains(cur)) beams.Insert(0, cur);
            cbBeam = U.Combo(beams, cur, 76);
            cbBeam.SelectionChanged += (_, _) => { var v = U.Num((cbBeam.SelectedItem as string ?? "").TrimEnd('°')); if (v.HasValue) { S.Antenna.BeamWidth = v.Value; Map.Refresh(); Refreshed?.Invoke(); } };
            var rotSel = RotorSelector(); if (rotSel != null) side.Children.Add(U.Card("Rotori", rotSel));
            side.Children.Add(U.Card("Antenne sul rotore", U.Row(U.Lbl("Punta con", 12), cbAnt), U.Row(U.Lbl("Lobo", 12), cbBeam, U.Check("mostra", S.ShowLobe, v => { S.ShowLobe = v; Map.Refresh(); })),
                U.Check("Mostra l'overlap (arco arancio e scritta OVERLAP)", S.ShowOverlapArc, v => { S.ShowOverlapArc = v; S.Save(); UpdateRotor(); _strip?.OnRefresh(); })));

            // ricerca
            txtSearch = U.Box("", 150, "nominativo o locatore");
            txtSearch.KeyDown += (_, e) => { if (e.Key == Avalonia.Input.Key.Enter) Search(); };
            lblSearch = U.Lbl("", 12, false, Pal.Fore);
            side.Children.Add(U.Card("Cerca una stazione",
                U.Row(txtSearch, U.Pill("Cerca", Search)), lblSearch,
                U.Row(U.Pill("Ruota", () => { if (_pt.HasValue) { AskNext = true; GoStation(_ptAz, _ptKm, _ptCall != "" ? _ptCall : _ptGrid); } }, true),
                      U.Pill("Lungo", () => { AskNext = _pt.HasValue; if (_pt.HasValue) GoTarget(Geo.Norm360(_ptAz + 180), null, "percorso lungo"); }, false, null, "Percorso lungo: azimut opposto"),
                      U.Pill("Salva", SaveManual, false, null, "Salva nominativo e locatore nel CALL3.TXT (voci a mano)"))));

            // 0.7.6: cronologia delle ultime 20 direzioni puntate, richiamabili con un clic
            var hist = new ComboBox { Width = 300, FontSize = 12.5, PlaceholderText = L.T("ultime direzioni puntate"), MaxDropDownHeight = 420 };
            void FillHist() => hist.ItemsSource = S.History.Select(h => $"{h.Az:0}°  {h.Label}  ·  {h.Utc.ToLocalTime():dd/MM HH:mm}").ToList();
            FillHist();
            HistoryChanged += () => Dispatcher.UIThread.Post(FillHist);
            hist.SelectionChanged += (_, _) =>
            {
                int i = hist.SelectedIndex; if (i < 0 || i >= S.History.Count) return;
                var h = S.History[i];
                hist.SelectedIndex = -1;
                AskNext = true; GoTarget(h.Az, null, "cronologia · " + h.Label);
            };
            side.Children.Add(U.Card("Cronologia", hist));

            // 0.7.6: percorsi a tappe (direzioni con attesa), per esempio un giro d'ascolto
            var routes = (S.Routes ?? new List<string>()).Select(RouteDef.Parse).Where(r => r != null).ToList();
            if (routes.Count > 0)
            {
                var rp = new WrapPanel();
                foreach (var r in routes) { var rr = r; rp.Children.Add(U.Pill("▶ " + r.Name, () => StartRoute(rr), false, null, r.Describe())); }
                rp.Children.Add(U.Pill("■", StopRoute, false, null, "Ferma il percorso"));
                lblRoute = U.Lbl(_route != null ? _routeState : "", 11.5, false, Pal.Muted);
                side.Children.Add(U.Card("Percorsi a tappe", rp, lblRoute));
            }

            // inseguimento
            cbMode = U.Combo(TrackModes, TrackMode, 130); cbMode.ItemTemplate = U.TrTemplate;
            cbObject = new ComboBox { Width = 230, FontSize = 12.5, IsVisible = false, MaxDropDownHeight = 420 };
            cbMode.SelectionChanged += (_, _) => { TrackMode = cbMode.SelectedItem as string ?? "Nessuno"; FillObjects(); _lastTrackCalc = DateTime.MinValue; Refreshed?.Invoke(); };
            cbObject.SelectionChanged += (_, _) => { _pass = null; _lastPassCalc = DateTime.MinValue; RememberObject(); };
            chkTrack = U.Check("Insegui con il rotore", TrackOn, v => { if (v != TrackOn) SetTrackOn(v); });
            lblTrack = U.Lbl("", 12, false, Pal.Fore);
            side.Children.Add(U.Card("Inseguimento",
                U.Row(cbMode, S.ModSatellites ? U.Pill("TLE", () => _ = Sats.LoadAsync(Http, S.TleUrl, S.TleMaxAgeH, true), false, null, "Riscarica gli elementi kepleriani (CelesTrak) e le frequenze (SatNOGS)") : null),
                cbObject, chkTrack, lblTrack,
                S.ModSky ? U.Pill("☾ Finestra Luna", () => MoonWindow.Toggle(this), false, null, "Finestrina per l'inseguimento della Luna: cielo, traccia di oggi, orari, Doppler") : null));

            // comandi da altri programmi
            lblRemote = U.Lbl("", 11.5, false, Pal.Muted);
            // 1.0.5: finiti i 60 s di mano, l'ultimo comando ignorato di un programma si propone qui
            btnPending = U.Pill("", RunPending, true, null, "L'ultimo comando arrivato da un programma mentre giravi a mano");
            btnPendingNo = U.Pill("No", ClearPending);
            pendingRow = new WrapPanel { IsVisible = false, Children = { btnPending, btnPendingNo } };
            btnPending.Margin = new Thickness(0, 0, 4, 4);
            side.Children.Add(U.Card("Da altri programmi", pendingRow,
                U.Check("Accetta i comandi (UDP, AirScout, FT8)", S.Udp.AcceptRemote, v => S.Udp.AcceptRemote = v),
                chkFollow = U.Check("Gira verso la stazione scelta nei programmi FT8", S.Udp.FollowStatusFiles, v => { if (v != S.Udp.FollowStatusFiles) ToggleFollow(v); }),
                lblRemote));

            // zone di puntamento
            side.Children.Add(ZonesCard());

            // relè (modulo)
            _relayButtons.Clear();
            if (S.ModRelays)
            {
                var wp = new WrapPanel();
                for (int i = 1; i <= RelayCount; i++)
                {
                    int ch = i;
                    var b = new Button { Content = ch.ToString(), Width = 28, Height = 24, Padding = new Thickness(0), FontSize = 11.5, Margin = new Thickness(0, 0, 3, 3), CornerRadius = new CornerRadius(5), HorizontalContentAlignment = HorizontalAlignment.Center };
                    b.Click += (_, _) => ToggleRelay(ch);
                    ToolTip.SetTip(b, S.Relay.Relays[ch - 1].Name);
                    _relayButtons.Add(b); wp.Children.Add(b);
                }
                lblRelay = U.Lbl("", 11.5, false, Pal.Muted);
                side.Children.Insert(Math.Min(2, side.Children.Count), U.Card("Relè", wp, lblRelay));   // subito sotto Antenna e Antenne sul rotore
                UpdateRelayButtons();
            }

            // propagazione (modulo)
            if (S.ModProp)
            {
                var metric = U.Combo(new[] { "MUF(3000)", "foF2" }, S.Kc2gMetric == "fof2" ? "foF2" : "MUF(3000)", 110);
                metric.SelectionChanged += (_, _) => { S.Kc2gMetric = metric.SelectedIndex == 1 ? "fof2" : "mufd"; _lastOverlay = DateTime.MinValue; };
                side.Children.Add(U.Card("Propagazione",
                    U.Row(U.Check("KC2G", S.ShowKc2g, v => { S.ShowKc2g = v; _lastOverlay = DateTime.MinValue; Map.Refresh(); }), metric),
                    U.Check("Ovale aurorale NOAA (OVATION)", S.ShowAurora, v => { S.ShowAurora = v; _lastOverlay = DateTime.MinValue; Map.Rebuild(); })));
            }

            // cielo
            lblSky = U.Lbl("", 11.5, false, Pal.Muted);
            if (S.ModSky) side.Children.Add(U.Card("Sole e Luna", lblSky, U.Row(
                U.Check("linea grigia", S.ShowGrayline, v => { S.ShowGrayline = v; Map.Rebuild(); }),
                U.Check("Sole/Luna", S.ShowSunMoon, v => { S.ShowSunMoon = v; Map.Refresh(); }))));

            // mappa
            Map = new AzMap { S = S, Data = Data, Hz = Hz, Kc2g = Kc2g, Aurora = Aurora, Margin = new Thickness(6) };
            Map.Clicked += (az, g, km) => SetPoint(g, az, km, "", Locator.FromLatLon(g.Lat, g.Lon, 8));
            // 1.1.4: tasto destro sulla mappa = nuova memoria di quel punto (finestrella col nome)
            Map.RightClicked += (az, g, km) => { SetPoint(g, az, km, "", Locator.FromLatLon(g.Lat, g.Lon, 8)); AddMemory(); };
            Map.DoubleClicked += (az, g, km) => { SetPoint(g, az, km, "", Locator.FromLatLon(g.Lat, g.Lon, 8)); AskNext = true; GoStation(az, km, "mappa"); };
            Map.LongPathClicked += lp => { AskNext = true; GoTarget(lp, null, "percorso lungo" + (_ptCall != "" ? " " + _ptCall : _ptGrid != "" ? " " + _ptGrid : "")); };
            Map.ZoomChanged += () => { if (S.Continental.HighDetail && !Data.High.Loaded) _ = Data.LoadHighAsync(Http); };
            // 1.2: barra della mappa eccentrica: centro (locatore), su di me, centra sul lobo, zoom
            eccCenter = new TextBox { Width = 130, FontSize = 12.5, Text = S.EccCenter, Watermark = L.T("locatore"), VerticalContentAlignment = VerticalAlignment.Center };
            void ApplyCenter()
            {
                var t = (eccCenter.Text ?? "").Trim();
                if (Locator.TryParse(t, out var c)) Map.SetCenter(c);
                else if (Memory.LooksLikeCall(t)) _ = CallGridAsync(t).ContinueWith(r => Dispatcher.UIThread.Post(() => { if (r.Result != null && Locator.TryParse(r.Result, out var q)) Map.SetCenter(q); else Alert(L.F("{0} non è nel file dei locatori: scrivi il locatore", t.ToUpperInvariant())); }));
                else Alert(L.T("Centro della mappa: scrivi un locatore (per esempio JO70CL83CL) o un nominativo"));
            }
            eccCenter.KeyDown += (_, e) => { if (e.Key == Avalonia.Input.Key.Enter) ApplyCenter(); };
            void Zoom(double f) { S.Continental.RadiusKm = Math.Max(150, Math.Min(20015, Math.Round(S.Continental.RadiusKm * f / 50) * 50)); Map.Rebuild(); S.Save(); }
            var eccRow = U.Row(
                U.Lbl("Centro", 12.5, false, Pal.Muted), eccCenter,
                U.Pill("Vai", ApplyCenter, true),
                U.Pill("Su di me", () => Map.SetCenter(Map.Me), false, null, "Rimette il centro sul tuo QTH"),
                U.Pill("Centra sul lobo", () => Map.CenterOnLobe(AntennaAz ?? CommandedAntennaAz ?? 0), false, null, "Sposta il centro lungo la direzione dell'antenna, per vedere tutto il lobo"),
                U.Pill("−", () => Zoom(1.25), false, null, "Allarga (più territorio)"),
                U.Pill("+", () => Zoom(0.8), false, null, "Stringe (più dettaglio)"),
                U.Pill("?", () => Alert(L.T("Trascina per spostare il centro · rotella = zoom · doppio clic = vai lì · tasto destro = memoria")), false, null, "Trascina per spostare il centro · rotella = zoom · doppio clic = vai lì · tasto destro = memoria"));
            eccBar = new Border { Child = eccRow, Padding = new Thickness(10, 4), IsVisible = S.MapMode == "eccentrica", ClipToBounds = true };
            DockPanel.SetDock(eccBar, Dock.Top); root.Children.Add(eccBar);
            Map.CenterChanged += () => { eccCenter.Text = S.EccCenter; S.Save(); };
            root.Children.Add(Map);

            Content = root;
            UpdateModeButtons();
            FillObjects();
            UpdateRotor();
        }

        void UpdateModeButtons()
        {
            void Set(Button b, bool on)
            {
                b.Background = Pal.B(on ? Pal.Accent : Pal.Pill);
                b.Foreground = Pal.B(on ? Pal.AccentFore : Pal.PillFore);
                b.BorderBrush = Pal.B(on ? Pal.Accent : Pal.PillBorder);
            }
            Set(btnCont, S.MapMode == "continentale" || (S.MapMode != "mondiale" && S.MapMode != "eccentrica")); Set(btnWorld, S.MapMode == "mondiale");
            if (btnEcc != null) Set(btnEcc, S.MapMode == "eccentrica");
            if (eccBar != null) eccBar.IsVisible = S.MapMode == "eccentrica";
        }

        void SetMode(string m)
        {
            S.MapMode = m;
            // 1.2: la prima volta la eccentrica parte dal QTH; poi si sposta trascinando o scrivendo il centro
            if (m == "eccentrica" && string.IsNullOrWhiteSpace(S.EccCenter)) S.EccCenter = Locator.FromLatLon(Map.Me.Lat, Map.Me.Lon, 10);
            if (eccCenter != null) eccCenter.Text = S.EccCenter;
            UpdateModeButtons(); Map.Rebuild();
            if (S.Map.HighDetail && !Data.High.Loaded) _ = Data.LoadHighAsync(Http);
        }

        // ============================================================ rotore

        public void ToggleConnect()
        {
            // 1.0.2: «Scollega» ferma anche l'attesa del rotore spento
            if (Rot.Active) { Rot.Disconnect(); Log("rotore scollegato", true); }
            else { Log("collego " + S.Rotor.Type + "…", true); Rot.Connect(); }
            UpdateRotor();
        }

        void UpdateRotor()
        {
            if (lblAz == null) return;
            var az = Rot.GeoAz;
            var aaz = AntennaAz;
            lblAz.Text = aaz.HasValue ? $"{aaz.Value:0.0}°" : "---°";
            bool hasEl = Rot.HasElevation;
            lblEl.Text = hasEl ? (Rot.El.HasValue ? $"el {Rot.El.Value:0.0}°" : "el --") : "";
            elRow.IsVisible = hasEl;
            var (min, max, _, _) = Rot.Range;
            string raw = Rot.RotorAz.HasValue && Math.Abs(Geo.Norm360(Rot.RotorAz.Value + S.Rotor.AzOffset) - Rot.RotorAz.Value) > 0.5 ? $" · rotore {Rot.RotorAz.Value:0}°" : "";
            string motion = Rot.Speed.HasValue ? $" · {Rot.Speed.Value:0.0}°/s" + (Rot.Eta.HasValue ? " · " + L.F("arrivo tra {0} s", Rot.Eta.Value.ToString("0")) : "") : "";
            lblTarget.Text = motion.TrimStart(' ', '·') + (motion != "" ? " · " : "") + (S.Antenna.Offset != 0 && az.HasValue ? $"{L.T("rotore")} {az.Value:0.0}° · " : "") + (Rot.CommandedRotorAz.HasValue ? $"{L.T("comandato")} {Geo.Norm360(Rot.CommandedRotorAz.Value + S.Rotor.AzOffset):0}°" : "") + raw + $" · {L.T("escursione")} {min:0}…{max:0}°" + (Rot.CanRead || !Rot.Connected ? "" : " · " + L.T("senza lettura"));
            btnConnect.Content = L.T(Rot.Active ? "Scollega" : "Collega");
            btnConnect.Background = Pal.B(!Rot.Active ? Pal.Accent : Rot.Connected && !Rot.Silent && Rot.Error == "" ? Pal.Rgb(46, 150, 70) : Pal.Orange);
            lblRotor.Text = Rot.Connected ? $"{Rot.RotorName} · {(S.Rotor.Type.StartsWith("rotctld") || S.Rotor.Network ? S.Rotor.Host + ":" + S.Rotor.TcpPort : S.Rotor.Port)}" + (Rot.Error != "" ? " · " + Rot.Error : "")
                                          : L.T("rotore scollegato") + (Rot.Error != "" ? " · " + Rot.Error : "");
            if (Rot.Followers.Count > 0) lblRotor.Text += " · " + Rot.FollowersText;
            lblRotor.Foreground = Pal.B(Rot.Error != "" ? Pal.Rgb(255, 150, 120) : Rot.Connected ? Pal.Rgb(140, 230, 160) : Pal.BarMuted);
            Map.AntennaAz = az;
            Map.TargetAz = CommandedAntennaAz;
            Map.Extra = Rot.Followers.Select(f => (f.Label, f.GeoAz, f.Color)).ToList();
            Map.Overlap = OverlapShown;
            { var (stopAz, ovSpan) = Rot.StopAndOverlap; if (!S.ShowOverlapArc) { stopAz = Geo.Norm360(stopAz + ovSpan / 2); ovSpan = 0; }   // 1.1.4: senza overlap, un solo segno al polo del passaggio
              Map.StopAz = Rot.Connected || Screenshots ? stopAz : null; Map.OverlapSpan = ovSpan; }
            UpdateAlert();
            Map.Refresh();
            Refreshed?.Invoke();
        }

        /// <summary>Direzione dell'antenna scelta: rotore + offset.</summary>
        public double? AntennaAz => Rot.GeoAz.HasValue ? Geo.Norm360(Rot.GeoAz.Value + S.Antenna.Offset) : null;
        public double? CommandedAntennaAz => Rot.CommandedRotorAz.HasValue ? Geo.Norm360(Rot.CommandedRotorAz.Value + S.Rotor.AzOffset + S.Antenna.Offset) : null;
        public string AlertText => lblAlert?.Text ?? "";
        /// <summary>1.0.2: collegamento acceso ma rotore muto o porta assente.</summary>
        public bool RotorOffWarning => Rot.Active && (!Rot.Connected || Rot.Silent);
        public string Continent => S.Continent != "" ? S.Continent : Zones.ContinentOf(S.Call, Locator.TryParse(S.Locator, out var me) ? me : null);

        // ============================================================ zone

        Control ZonesCard()
        {
            Zones.Set = S.ZoneSet;
            string cont = Continent;
            WrapPanel Wrap(IEnumerable<Zone> zz)
            {
                var wp = new WrapPanel();
                foreach (var z in zz)
                {
                    var zz2 = z;
                    double az = Locator.TryParse(S.Locator, out var me) ? Geo.Azimuth(me, z.Pos) : 0;
                    var b = U.AimPill(z.Prefix, () => GoZone(zz2), false, null, $"{z.City} · {az:0}°");
                    b.Margin = new Thickness(0, 0, 4, 4); b.Padding = new Thickness(9, 2);
                    wp.Children.Add(b);
                }
                return wp;
            }
            var others = Zones.Others(cont, S.ZonesShown);
            cbOther = new ComboBox { ItemsSource = others, PlaceholderText = L.T("Altre zone…"), Width = 230, FontSize = 12.5, MaxDropDownHeight = 420, IsVisible = others.Count > 0 };
            cbOther.SelectionChanged += (_, _) => { if (cbOther.SelectedItem is Zone z) { GoZone(z); cbOther.SelectedItem = null; } };
            string name = Zones.ContNames.TryGetValue(cont, out var n) ? n : cont;
            var mem = new WrapPanel();
            for (int i = 0; i < S.Memories.Count; i++)
            {
                var b = MemoryPill(S.Memories[i], i, "★ " + S.Memories[i].Name);
                b.Margin = new Thickness(0, 0, 4, 4); b.Padding = new Thickness(9, 2);
                mem.Children.Add(b);
            }
            // città (0.7.0; 1.0.5: della nazione, capitali del mondo per l'HF o città vicine per il VHF)
            var cityWrap = new WrapPanel();
            string country = "";
            Control cityAsk = null, cityMore = null;
            if (S.CitiesShow && Locator.TryParse(S.Locator, out var meC))
            {
                country = Cities.Title(S, meC);
                foreach (var c in Cities.ForStation(S, meC))
                {
                    var cc = c;
                    string why = CityBlocked(c, meC);
                    var b = U.AimPill(Cities.Label(S, c), () => GoCity(cc), false, null, Cities.Tip(c, meC) + (why != "" ? " · ⚠ " + why : ""));
                    b.Margin = new Thickness(0, 0, 4, 4); b.Padding = new Thickness(9, 2);
                    if (why != "") b.Opacity = 0.4;
                    cityWrap.Children.Add(b);
                }
                var more = Cities.Others(S, meC);
                if (more.Count > 0)
                {
                    var cb = new ComboBox { ItemsSource = more, PlaceholderText = L.T("Altre città…"), Width = 300, FontSize = 12.5, MaxDropDownHeight = 420 };
                    cb.SelectionChanged += (_, _) => { if (cb.SelectedItem is CityPick x) { GoCity(x.City); cb.SelectedItem = null; } };
                    cityMore = cb;
                }
                // prima volta: si chiede quali città mostrare (si cambia poi in Impostazioni › Zone)
                if (S.CitiesMode == "" && Cities.All.Count > 0)
                {
                    void Pick(string m) { S.CitiesMode = m; S.Save(); Log(L.F("città: {0}", Cities.Title(S, meC)), false); BuildUi(); _strip?.Rebuild(); }
                    var row = new WrapPanel();
                    foreach (var (t, m, tip) in new[] {
                        ("Capitali del mondo (HF)", "hf", "Una capitale per ogni nazione"),
                        (L.F("Città vicine entro {0} km (VHF)", Cities.Km(S)), "vhf", "Le città più importanti attorno alla stazione; il raggio (1000…2500 km) si sceglie in Impostazioni › Zone"),
                        ("Solo la mia nazione", "nazione", "Le città più popolose della propria nazione") })
                    {
                        var mm = m;
                        var b = U.Pill(t, () => Pick(mm), false, null, tip);
                        b.Margin = new Thickness(0, 0, 4, 4); b.Padding = new Thickness(9, 2);
                        row.Children.Add(b);
                    }
                    cityAsk = new StackPanel { Spacing = 3, Children = { U.Lbl("Quali città vuoi vedere?", 11.5, true, Pal.Accent), row } };
                }
            }
            bool cities = cityWrap.Children.Count > 0;
            var presets = new WrapPanel();
            for (int i = 0; i < 6; i++)
            {
                var b = PresetPill(i, false);
                b.Margin = new Thickness(0, 0, 4, 4); b.Padding = new Thickness(9, 2);
                presets.Children.Add(b);
            }
            var addMem = U.Pill("★ +", () => AddMemory(), false, null, "Nuova memoria: il punto scelto sulla mappa o l'azimut attuale dell'antenna (tasto destro su una memoria per cambiarla o toglierla)");
            addMem.Margin = new Thickness(0, 0, 4, 4); addMem.Padding = new Thickness(9, 2);
            mem.Children.Add(addMem);
            return U.Card("Zone di puntamento", U.Lbl("Puntamenti rapidi", 11.5, true, Pal.Muted), presets, U.Lbl("Memorie", 11.5, true, Pal.Muted), mem,
                U.Row(U.Pill("Beacon…", () => BeaconWindow.Open(this), false, null, "Beacon 50 MHz … 47 GHz (B)"), U.Pill("Taratura…", () => CalibrationWindow.Open(this), false, null, "Taratura guidata del rotore (T)")),
                U.Lbl(name, 11.5, true, Pal.Muted), Wrap(Zones.Home(cont, S.ZonesShown)),
                U.Lbl("DX", 11.5, true, Pal.Muted), Wrap(Zones.Dx(cont, S.ZonesShown)), cbOther,
                cityAsk, cities ? U.Lbl(country, 11.5, true, Pal.Muted) : null, cities ? cityWrap : null, cities ? cityMore : null);
        }

        /// <summary>Server rotctld: se anche il rotore è un rotctld sulla stessa porta di questo PC, si usa la porta successiva.</summary>
        string WebPoint(double az, int? rot)
        {
            if (!rot.HasValue) return GoTarget(Geo.Norm360(az), null, L.T("pagina web")) ? "" : _alert;
            int keep = S.RotorTarget; S.RotorTarget = rot.Value;
            try { return GoTarget(Geo.Norm360(az), null, L.T("pagina web") + " → " + Rot.TargetName) ? "" : _alert; }
            finally { S.RotorTarget = keep; }
        }

        /// <summary>0.7.6: pagina web per il controllo dal browser (telefono, tablet, altro PC), con password facoltativa.</summary>
        void StartWeb()
        {
            Web.StopServer();
            if (!S.Udp.WebEnabled || Screenshots) return;
            Web.Password = S.Udp.WebPassword ?? "";
            int port = S.Udp.WebPort + (Instance.N - 1) * 10;
            Web.Start(port, S.Udp.WebLan);
            if (Web.Error != "") Alert(Web.Error);
            else Log(L.F("pagina web su http://{0}:{1}/", S.Udp.WebLan ? LocalIp() : "127.0.0.1", port) + (Web.Password == "" ? "" : " · " + L.T("con password")), false);
        }

        public static string LocalIp()
        {
            try
            {
                using var s = new System.Net.Sockets.Socket(System.Net.Sockets.AddressFamily.InterNetwork, System.Net.Sockets.SocketType.Dgram, 0);
                s.Connect("192.0.2.1", 9);   // nessun pacchetto parte: serve solo a scegliere l'interfaccia
                return ((System.Net.IPEndPoint)s.LocalEndPoint).Address.ToString();
            }
            catch { return "127.0.0.1"; }
        }

        void StartRotctld()
        {
            Rctl.Stop();
            foreach (var x in RctlExtra) x.Stop();
            RctlExtra.Clear();
            StartWeb();
            if (!S.ModUdp || !S.Udp.RotctldEnabled || Screenshots) return;
            int port = S.Udp.RotctldPort + (Instance.N - 1) * 10;
            bool clash = S.Rotor.Type.StartsWith("rotctld") && S.Rotor.TcpPort == port && (S.Rotor.Host == "127.0.0.1" || S.Rotor.Host == "localhost" || S.Rotor.Host == "::1");
            if (clash) port++;
            Rctl.Start(port, S.Udp.RotctldLan);
            if (Rctl.Error != "") Alert(Rctl.Error);
            else Log(L.F("rotctld in ascolto sulla porta TCP {0}", port) + (clash ? " " + L.T("(la 4533 la usa il rotore)") : ""), false);
            // 0.7.6: un rotctld per ogni rotore in più, sulle porte successive: un altro PC (o il Raspberry) li comanda uno per uno
            if (!S.Udp.RotctldPerRotor) return;
            var extra = S.ExtraRotors.Where(x => x.Enabled).Take(RotorController.MaxFollowers).ToList();
            for (int i = 0; i < extra.Count; i++)
            {
                int idx = i + 1, p = port + idx;
                var srv = new RotctldServer();
                srv.Position = () => idx <= Rot.Followers.Count ? (Rot.Followers[idx - 1].GeoAz, Rot.Followers[idx - 1].El) : (null, null);
                srv.Range = () => idx <= Rot.Followers.Count ? Rot.Followers[idx - 1].Range : Rot.Range;
                srv.Command += c => Dispatcher.UIThread.Post(() =>
                {
                    if (c.Stop) { Rot.Stop(); return; }
                    if (c.Az.HasValue) { int keep = S.RotorTarget; S.RotorTarget = idx; try { Auto(() => GoTarget(Geo.Norm360(c.Az.Value), c.El, "rotctld " + p)); } finally { S.RotorTarget = keep; } }
                });
                srv.Log += t => Dispatcher.UIThread.Post(() => Log(t, false));
                srv.Start(p, S.Udp.RotctldLan);
                if (srv.Error != "") Log(srv.Error, true);
                else { RctlExtra.Add(srv); Log(L.F("rotctld di {0} sulla porta TCP {1}", extra[i].Name is { Length: > 0 } nm ? nm : "R" + (idx + 1), p), false); }
            }
        }

        /// <summary>0.7.6: scelta del rotore da comandare (tutti insieme o uno solo); null con un solo rotore.</summary>
        public Control RotorSelector(double width = 200)
        {
            var extra = S.ExtraRotors.Where(x => x.Enabled).Take(RotorController.MaxFollowers).ToList();
            if (extra.Count == 0) return null;
            var items = new List<string> { L.T("Tutti insieme"), string.IsNullOrWhiteSpace(S.MainRotorName) ? "R1" : S.MainRotorName };
            items.AddRange(extra.Select((x, i) => (x.Name is { Length: > 0 } n ? n : "R" + (i + 2)) + (x.Offset != 0 ? $" ({x.Offset:+0;-0}°)" : "")));
            var cb = new ComboBox { ItemsSource = items, SelectedIndex = Math.Clamp(S.RotorTarget + 1, 0, items.Count - 1), Width = width };
            ToolTip.SetTip(cb, L.T("Quale rotore riceve i comandi di puntamento; lo STOP ferma sempre tutti"));
            cb.SelectionChanged += (_, _) => { if (cb.SelectedIndex < 0) return; Rot.Target = cb.SelectedIndex - 1; S.Save(); Log(L.F("comando a: {0}", Rot.TargetName), false); Refreshed?.Invoke(); };
            return U.Row(U.Lbl("Comanda", 12), cb);
        }

        /// <summary>1.0.5: perché non si punta una città (settore vietato o orizzonte chiuso dal terreno); "" = si può.</summary>
        public string CityBlocked(City c, LatLon me)
        {
            double az = Geo.Azimuth(me, c.Pos);
            if (Rot.BlockedGeo(az)) return L.T("in un settore vietato");
            if (S.ModHorizon && Hz.Valid && Hz.At(az) >= S.HorizonClosedDeg)
                return L.F("orizzonte {0}° a {1}° (ostacolo a {2} km)", U.F(Hz.At(az), "0.0"), U.F(az, "0"), U.F(Hz.DistAt(az), "0"));
            return "";
        }

        public void GoCity(City c)
        {
            if (!Locator.TryParse(S.Locator, out var me)) return;
            double az = Geo.Azimuth(me, c.Pos), km = Geo.DistKm(me, c.Pos);
            // città in grigio: il clic avvisa e non punta
            if (CityBlocked(c, me) is { Length: > 0 } why) { Alert(L.F("Non punto {0}: {1}", c.Name, why)); return; }
            if (lblSearch != null) SetPoint(c.Pos, az, km, "", c.Name);
            AskNext = true; GoStation(az, km, c.Name);
        }

        public void GoZone(Zone z)
        {
            if (!Locator.TryParse(S.Locator, out var me)) return;
            double az = Geo.Azimuth(me, z.Pos), km = Geo.DistKm(me, z.Pos);
            if (lblSearch != null) SetPoint(z.Pos, az, km, z.Prefix, z.City);
            AskNext = true; GoStation(az, km, z.Prefix + " " + z.City);
        }

        // ============================================================ viste

        public void ShowStrip()
        {
            DiagLog.Write("vista", "striscia " + (S.View == "verticale" ? "verticale" : "orizzontale"));
            _lastTitleAz = "";
            if (S.View == "mappa") S.View = "orizzontale";
            // 1.0.2: la striscia vecchia si chiude «per cambio», altrimenti la sua chiusura chiuderebbe YA-ROT
            { var old = _strip; _strip = null; try { old?.CloseForSwitch(); } catch { } }
            _strip = new StripWindow(this);
            _strip.Closed += (_, _) => { if (_strip != null && !_strip.Switching) { _quit = true; Close(); } };
            _strip.Show();
            Hide();
        }

        /// <summary>0.7.0: finestra a lato (verticale o orizzontale) aperta insieme alla mappa, che resta la finestra principale.</summary>
        /// <summary>0.7.6: pulsante «Striscia» e tasto M: apre o chiude la fascia a lato; la mappa resta sempre aperta.</summary>
        async Task AskClose()
        {
            var w = new Window { Title = "YA-ROT", Width = 400, SizeToContent = SizeToContent.Height, CanResize = false, WindowStartupLocation = WindowStartupLocation.CenterOwner, Background = Pal.B(Pal.Back) };
            int pick = 0;
            var sp = new StackPanel { Spacing = 10, Margin = new Thickness(16, 12) };
            sp.Children.Add(U.Lbl("Chiudo YA-ROT o solo la finestra con la mappa?", 14, true, Pal.Fore));
            sp.Children.Add(U.Lbl("Chiudendo solo la mappa resta la fascia; la mappa si riapre con il pulsante Mappa della fascia.", 11.5, false, Pal.Muted));
            var row = U.Row(U.Pill("Chiudi YA-ROT", () => { pick = 1; w.Close(); }, true), U.Pill("Solo la mappa", () => { pick = 2; w.Close(); }), U.Pill("Annulla", () => w.Close()));
            row.HorizontalAlignment = HorizontalAlignment.Right; sp.Children.Add(row);
            w.Content = sp;
            await w.ShowDialog(this);
            if (pick == 1) Quit();
            else if (pick == 2) { DiagLog.Write("vista", "mappa chiusa, resta la fascia"); Hide(); S.CompactStart = true; S.SideStripOff = false; S.Save(); }
        }

        public void ToggleSideStrip()
        {
            // fascia chiusa con la mappa nascosta: non resterebbe nessuna finestra, quindi si chiude YA-ROT
            if (_strip != null && _strip.IsVisible && !IsVisible) { Quit(); return; }
            if (_strip != null && _strip.IsVisible && _strip.WindowState != WindowState.Minimized)
            {
                DiagLog.Write("vista", "fascia a lato chiusa, resta la mappa");
                var st = _strip; _strip = null; try { st.CloseForSwitch(); } catch { }
                S.SideStripOff = true; S.CompactStart = false; S.Save();
                return;
            }
            if (_strip != null) { _strip.WindowState = WindowState.Normal; _strip.Activate(); return; }
            if (S.SideStripOff) { S.SideStripOff = false; S.Save(); }
            ShowSideStrip(S.SideStrip != "" ? S.SideStrip : "orizzontale");
        }

        public void ShowSideStrip() => ShowSideStrip(S.SideStrip);

        /// <summary>Riporta davanti la finestra in uso (striscia o mappa), anche se ridotta a icona o nella barra delle notifiche.</summary>
        void BringToFront()
        {
            DiagLog.Write("vista", "riaperto mentre era già aperto: si porta davanti");
            if (_strip != null) { if (!_strip.IsVisible) _strip.Show(); _strip.WindowState = WindowState.Normal; _strip.Activate(); _strip.Topmost = !_strip.Topmost; _strip.Topmost = !_strip.Topmost; return; }
            ShowMapWindow(true);
            Topmost = true; Topmost = false;
        }
        string _tempSide = "";
        public string SideKind => _tempSide != "" ? _tempSide : S.SideStrip;
        /// <summary>Cambio orizzontale/verticale dalla fascia: si salva solo se la fascia fa parte della vista scelta.</summary>
        public void SetSideKind(string kind) { if (_tempSide != "") _tempSide = kind; else S.SideStrip = kind; }
        public void ShowSideStrip(string kind)
        {
            if (kind == "") return;
            S.View = "mappa"; _tempSide = kind == S.SideStrip ? "" : kind;
            DiagLog.Write("vista", "mappa con la fascia a lato " + kind + (S.StripFloat ? " (mobile)" : ""));
            try { _strip?.CloseForSwitch(); } catch { }
            _strip = new StripWindow(this);
            var mine = _strip;
            _strip.Closed += (_, _) => { if (_strip == mine) _strip = null; };   // chiusa la finestra a lato, la mappa resta
            _strip.Show();
        }

        /// <summary>Primo avvio: la mappa è la finestra principale, poi si chiede se aggiungere la finestra a lato.</summary>
        async Task AskSideStrip()
        {
            var w = new Window
            {
                Title = "YA-ROT", Width = 470, SizeToContent = SizeToContent.Height, CanResize = false,
                WindowStartupLocation = WindowStartupLocation.CenterOwner, Background = Pal.B(Pal.Back)
            };
            string pick = "";
            var flt = U.Check("Si può spostare sullo schermo (stessa misura, senza aggancio ai bordi)", false);
            void Choose(string v) { pick = v; w.Close(); }
            var sp = new StackPanel { Spacing = 10, Margin = new Thickness(18, 14) };
            sp.Children.Add(U.Lbl("Vuoi anche la finestra ancorata a lato dello schermo?", 15, true, Pal.Fore));
            sp.Children.Add(U.Lbl("Una striscia compatta sempre in primo piano con azimut, zone e memorie; la mappa resta la finestra principale.", 12.5, false, Pal.Muted));
            sp.Children.Add(flt);
            var row = U.Row(U.Pill("Sì, verticale", () => Choose("verticale"), true), U.Pill("Sì, orizzontale", () => Choose("orizzontale")), U.Pill("No, solo la mappa", () => Choose("")));
            row.HorizontalAlignment = HorizontalAlignment.Right;
            sp.Children.Add(row);
            w.Content = sp;
            await w.ShowDialog(this);
            S.SideStrip = pick; S.StripFloat = flt.IsChecked == true; S.SideStripOff = false; S.Save();
            DiagLog.Write("primo avvio", "finestra a lato: " + (pick == "" ? "no" : pick) + (S.StripFloat ? " (mobile)" : ""));
        }

        public void ShowMapWindow(bool keepStrip)
        {
            DiagLog.Write("vista", "finestra con la mappa" + (keepStrip ? " (striscia aperta)" : ""));
            // prima si mostra la finestra con la mappa, poi si chiude la striscia: il programma non resta mai senza finestre
            if (S.CompactStart && !Screenshots) { S.CompactStart = false; S.Save(); }   // 1.4: di nuovo vista completa
            try { Show(); Activate(); Map?.Rebuild(); }
            catch (Exception ex) { ErrorLog.Write("apertura della mappa", ex); }
            if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
            if (!keepStrip) { S.View = "mappa"; var st = _strip; _strip = null; try { st?.CloseForSwitch(); } catch (Exception ex) { ErrorLog.Write("chiusura striscia", ex); } }
        }

        public void Quit() { _quit = true; Close(); }

        // ============================================================ 1.4: vento forte
        DateTime _windNext = DateTime.MinValue, _windSnooze = DateTime.MinValue; WindReading _windRef; bool _windOpen, _windBusy;

        void WindTick(DateTime now, LatLon me)
        {
            if (!S.Wind.On || _windBusy || now < _windNext || Screenshots) return;
            _windNext = now.AddMinutes(S.Wind.EveryMin); _windBusy = true;
            _ = Task.Run(async () =>
            {
                try
                {
                    var r = await Wind.FetchAsync(Http, me, S.Wind, CancellationToken.None);
                    Dispatcher.UIThread.Post(() => { _windBusy = false; if (r != null) WindCheck(r); else DiagLog.Write("vento", "lettura non riuscita: " + Wind.LastError); });
                }
                catch { _windBusy = false; }
            });
        }

        /// <summary>
        /// Sopra la soglia si apre l'avviso. Dopo una risposta («Gira» o «Non ora») si riapre solo se la direzione del vento
        /// cambia oltre la tolleranza scelta o (opzione) se il vento sale ancora; sotto l'85% della soglia si ricomincia da capo.
        /// </summary>
        void WindCheck(WindReading r)
        {
            var w = S.Wind; double thr = Wind.ToKmh(w.Threshold, w.Unit), v = r.ValueKmh(w);
            DiagLog.Write("vento", $"{v:0} km/h da {r.DirDeg:0}°{(r.Forecast ? " (previsto " + r.When.ToString("HH:mm") + " UTC)" : "")}, soglia {thr:0} km/h");
            if (v < thr * 0.85) { _windRef = null; return; }
            if (v < thr || _windOpen || DateTime.UtcNow < _windSnooze) return;
            if (_windRef != null)
            {
                bool turned = Wind.AngDiff(r.DirDeg, _windRef.DirDeg) > w.DirTolerance;
                bool rose = w.RepeatOnRise && v >= _windRef.ValueKmh(w) + Wind.ToKmh(w.RiseStep, w.Unit);
                if (!turned && !rose) return;   // il vento oscilla entro la tolleranza: non si muove nulla
            }
            ShowWind(r);
        }

        public void ShowWind(WindReading r)
        {
            _windOpen = true;
            Log(L.F("vento forte: {0} da {1}°", Wind.Fmt(r.ValueKmh(S.Wind), S.Wind.Unit), U.F(r.DirDeg, "0")), true);
            var win = new WindWindow(this, r);
            win.Closed += (_, _) =>
            {
                _windOpen = false;
                if (win.Result == "dopo") { _windSnooze = DateTime.UtcNow.AddMinutes(30); _windRef = null; }
                else _windRef = r;   // «Gira» o «Non ora»: si richiede solo se il vento cambia oltre la tolleranza
            };
            win.Show();
            try { win.Activate(); } catch { }
        }

        /// <summary>1.4: esegue un comando arrivato con «YA-ROT --vai / --stop / --park / --chiudi».</summary>
        void RemoteTick()
        {
            string f = Instance.CommandFile(Instance.N);
            if (!File.Exists(f)) return;
            var lines = File.ReadAllLines(f);
            string cmd = lines.Length > 0 ? lines[0].Trim() : "";
            DateTime when = lines.Length > 1 && DateTime.TryParse(lines[1], null, System.Globalization.DateTimeStyles.RoundtripKind, out var w) ? w : DateTime.UtcNow;
            bool needRotor = cmd.StartsWith("vai") || cmd == "park";
            if (needRotor && !Rot.Connected && (DateTime.UtcNow - when).TotalSeconds < 60) return;   // aspetta il rotore (al massimo 1 minuto)
            File.Delete(f);
            Log(L.F("comando da riga di comando: {0}", cmd), true);
            if (cmd == "stop") { StopRoute(); Rot.Stop(); Log("STOP", true); }
            else if (cmd == "park") GoHeading(S.Rotor.ParkAz, null, "park");
            else if (cmd == "chiudi") { _closeAsked = true; StopRoute(); try { Rot.Stop(); } catch { } Quit(); }
            else if (cmd.StartsWith("vai ") && double.TryParse(cmd.Substring(4), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double az))
                GoHeading(Geo.Norm360(az), null, L.T("riga di comando"));
        }

        async Task AskCloseMoving()
        {
            var w = new Window { Title = "YA-ROT", Width = 440, SizeToContent = SizeToContent.Height, CanResize = false, WindowStartupLocation = WindowStartupLocation.CenterOwner, Background = Pal.B(Pal.Back) };
            int pick = 0;
            var sp = new StackPanel { Spacing = 10, Margin = new Thickness(16, 12) };
            var tgt = CommandedAntennaAz;
            sp.Children.Add(U.Lbl(tgt.HasValue ? L.F("Il rotore sta girando verso {0}°. Lo fermo o lo lascio finire?", U.F(tgt.Value, "0")) : L.T("Il rotore sta girando. Lo fermo o lo lascio finire?"), 14, true, Pal.Fore));
            var row = U.Row(U.Pill("Ferma e chiudi", () => { pick = 1; w.Close(); }, true), U.Pill("Lascia finire e chiudi", () => { pick = 2; w.Close(); }), U.Pill("Annulla", () => w.Close()));
            row.HorizontalAlignment = HorizontalAlignment.Right; sp.Children.Add(row);
            w.Content = sp;
            await w.ShowDialog(IsVisible ? this : (Window)_strip ?? this);
            if (pick == 0) return;
            if (pick == 1) { try { Rot.Stop(); Log(L.T("STOP alla chiusura"), true); Thread.Sleep(300); } catch { } }
            else Log(L.T("chiusura: il controllore finisce il giro da solo"), true);
            _closeAsked = true; Quit();
        }

        // ============================================================ icona nell'area di notifica (Windows, Linux, macOS)

        Tray _tray;
        bool _askSide;
        string _lastTitleAz = "";
        public bool HasAlert => _alert != "";
        public bool StripVisible => _strip != null && _strip.IsVisible;

        public string TrayText
        {
            get
            {
                var az = AntennaAz; var t = CommandedAntennaAz;
                string l1 = "YA-ROT · " + (az.HasValue ? az.Value.ToString("0.0", CultureInfo.InvariantCulture) + "°" : "---") + (t.HasValue ? " → " + t.Value.ToString("0", CultureInfo.InvariantCulture) + "°" : "");
                string l2 = Rot.Connected ? $"{Rot.RotorName} {S.Rotor.Port}" + (S.Rotor.NorthPassing ? " · " + L.T("nord passante") : "") : L.T("rotore scollegato");
                string l3 = _alert != "" ? "⚠ " + _alert : OverlapShown ? "OVERLAP" : "";
                var txt = l1 + "\n" + l2 + (l3 != "" ? "\n" + l3 : "");
                return txt.Length > 120 ? txt.Substring(0, 120) : txt;   // Windows tronca i suggerimenti lunghi
            }
        }

        void StartTray()
        {
            try { _tray?.Dispose(); } catch { }
            _tray = null;
            if (!S.ModTray || Screenshots || TestMapSwitch) return;
            try { _tray = new Tray(this); } catch (Exception ex) { ErrorLog.Write("icona nell'area di notifica", ex); }
        }

        /// <summary>Clic sull'icona: porta davanti la striscia o la mappa (e la riapre se era nascosta).</summary>
        public void ToggleFromTray()
        {
            if (S.View == "mappa") { ShowMapWindow(true); if (S.SideStrip != "" && _strip == null) ShowSideStrip(); return; }
            if (_strip == null) ShowStrip();
            else { if (!_strip.IsVisible) _strip.Show(); _strip.Activate(); }
        }

        /// <summary>Con l'icona attiva la striscia si può nascondere e riprendere senza chiudere il programma.</summary>
        public void ToggleStrip()
        {
            if (_strip == null) { ShowStrip(); return; }
            if (_strip.IsVisible) { _strip.Hide(); DiagLog.Write("vista", "striscia nascosta (resta l'icona)"); }
            else { _strip.Show(); _strip.Activate(); }
        }

        /// <summary>Azimut nel titolo: si legge sul pulsante della barra delle applicazioni.</summary>
        void UpdateTitles()
        {
            var az = AntennaAz;
            string a = az.HasValue ? Math.Round(az.Value).ToString("0", CultureInfo.InvariantCulture) + "° · " : "";
            if (a == _lastTitleAz) return;
            _lastTitleAz = a;
            Title = a + "YA-ROT" + Instance.Tag + " " + Version + " – " + L.T("controllo rotore e mappa azimutale");
            if (_strip != null) _strip.Title = a + "YA-ROT" + Instance.Tag;
        }

        // ============================================================ memorie create dalla finestra

        /// <summary>Nuova memoria: il punto scelto sulla mappa o nella ricerca, altrimenti l'azimut attuale dell'antenna.</summary>
        /// <summary>Punto da memorizzare: quello scelto sulla mappa o nella ricerca, altrimenti l'azimut attuale dell'antenna.</summary>
        Memory CurrentPoint()
        {
            if (_pt.HasValue && (_ptGrid != "" || _ptCall != ""))
                return new Memory { Name = _ptCall != "" ? _ptCall : _ptGrid, Target = _ptGrid != "" ? _ptGrid : Locator.FromLatLon(_pt.Value.Lat, _pt.Value.Lon, 6) };
            if (AntennaAz.HasValue)
                return new Memory { Name = AntennaAz.Value.ToString("0", CultureInfo.InvariantCulture) + "°", Target = AntennaAz.Value.ToString("0.0", CultureInfo.InvariantCulture) };
            return null;
        }

        // ============================================================ 6 pulsanti di puntamento a scelta (0.7.0)

        public void StorePreset(int i)
        {
            var m = CurrentPoint();
            if (m == null) { Alert(L.T("Per riempire il pulsante scegli un punto sulla mappa o collega il rotore")); return; }
            S.QuickSlots[i] = m; S.Save();
            Log(L.F("pulsante {0}: {1} ({2})", i + 1, m.Name, m.Target), true);
            BuildUi(); _strip?.Rebuild(); _tray?.RefreshMenu();
        }

        public void ClearPreset(int i)
        {
            S.QuickSlots[i] = new Memory(); S.Save();
            BuildUi(); _strip?.Rebuild(); _tray?.RefreshMenu();
        }

        /// <summary>Pulsante n. i: pieno punta, vuoto memorizza il punto attuale; tasto destro: salva qui / svuota.</summary>
        public Button PresetPill(int i, bool compact)
        {
            var p = S.QuickSlots[i];
            bool empty = string.IsNullOrWhiteSpace(p.Target);
            var maz = empty ? null : MemoryAz(p);
            string text = empty ? $"{i + 1} +" : $"{i + 1} {p.Name}" + (compact && maz.HasValue ? $" {maz.Value:0}°" : "");
            string tip = empty ? L.T("Pulsante vuoto: un clic memorizza il punto scelto sulla mappa o l'azimut attuale")
                               : (maz.HasValue ? $"{maz.Value:0.0}° · " : "") + p.Target + " · " + L.T("tasto destro: salva qui o svuota");
            var b = U.AimPill(text, () => { if (empty) StorePreset(i); else GoMemory(S.QuickSlots[i]); }, false, null, tip);
            if (empty) b.Opacity = 0.65;
            var save = new MenuItem { Header = L.T("Salva qui il punto attuale") }; save.Click += (_, _) => StorePreset(i);
            var clr = new MenuItem { Header = L.T("Svuota il pulsante"), IsEnabled = !empty }; clr.Click += (_, _) => ClearPreset(i);
            b.ContextMenu = new ContextMenu { ItemsSource = new[] { save, clr } };
            return b;
        }

        public void AddMemory() => AddMemory(null);
        public async void AddMemory(Window owner)
        {
            Memory m;
            if (_pt.HasValue && (_ptGrid != "" || _ptCall != ""))
                m = new Memory { Name = _ptCall != "" ? _ptCall : _ptGrid, Target = _ptGrid != "" ? _ptGrid : Locator.FromLatLon(_pt.Value.Lat, _pt.Value.Lon, 6) };
            else if (AntennaAz.HasValue)
                m = new Memory { Name = AntennaAz.Value.ToString("0", CultureInfo.InvariantCulture) + "°", Target = AntennaAz.Value.ToString("0.0", CultureInfo.InvariantCulture) };
            else { Alert(L.T("Per creare una memoria scegli un punto sulla mappa o collega il rotore")); return; }
            // 1.1.4: prima di salvare si conferma o si cambia il nome nella finestrella
            var w = await MemoryWindow.Ask(owner ?? this, this, m, "Nuova memoria di puntamento", false);
            if (w.Result != MemoryWindow.Esito.Salva) return;
            m = new Memory { Name = w.NewName, Target = w.NewTarget };
            if (S.Memories.Any(x => x.Target == m.Target && x.Name == m.Name)) return;
            S.Memories.Add(m); S.Save();
            Log(L.F("memoria aggiunta: ★ {0} ({1})", m.Name, m.Target), true);
            BuildUi(); _strip?.Rebuild(); _tray?.RefreshMenu();
        }

        public void RemoveMemory(Memory m)
        {
            S.Memories.Remove(m); S.Save();
            Log(L.F("memoria tolta: ★ {0}", m.Name), true);
            BuildUi(); _strip?.Rebuild(); _tray?.RefreshMenu();
        }

        /// <summary>Pillola di una memoria, con il tasto destro per toglierla.</summary>
        public Button MemoryPill(Memory m, int i, string text)
        {
            var maz = MemoryAz(m);
            var b = U.AimPill(text, () => GoMemory(m), false, null, (i < 9 ? $"[{i + 1}] " : "") + (maz.HasValue ? $"{maz.Value:0.0}°" : m.Target) + " · " + L.T("tasto destro: cambia o togli"));
            var edit = new MenuItem { Header = L.F("Cambia la memoria «{0}»…", m.Name) };
            edit.Click += (_, _) => EditMemory(m, TopLevel.GetTopLevel(b) as Window);
            var del = new MenuItem { Header = L.F("Togli la memoria «{0}»", m.Name) };
            del.Click += (_, _) => RemoveMemory(m);
            b.ContextMenu = new ContextMenu { ItemsSource = new[] { edit, del } };
            return b;
        }

        /// <summary>Prova automatica: clic simulato sulla prima pillola di zona di una finestra.</summary>
        public static void TestClick(Control root)
        {
            var b = root.GetVisualDescendants().OfType<Button>().FirstOrDefault(x => x.Content is string t && t.Contains("°") || x.Content is string t2 && (t2 == "K2" || t2 == "DL" || t2 == "I0"));
            File.AppendAllText(Path.Combine(AppSettings.DataDir, "prova-mappa.txt"), $"clic su «{b?.Content}» in {root.GetType().Name}\n");
            b?.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
        }
        void OnKeyHelp(object s, Avalonia.Input.KeyEventArgs e) => HandleKey(e, this);

        /// <summary>
        /// Scorciatoie da tastiera (0.6.0), uguali nella mappa, nelle strisce e nei beacon: Esc o Spazio = STOP, ←/→ = −10/+10 (con Maiusc ±1),
        /// P = Park, A = antenna successiva, 1…9 = memorie di puntamento (senza memorie: le zone), B = beacon, M = mappa/striscia,
        /// T = taratura, F1 = aiuto, Ctrl+, = impostazioni. Mentre si scrive in un campo valgono solo Esc e F1.
        /// </summary>
        public void HandleKey(Avalonia.Input.KeyEventArgs e, Window w)
        {
            var k = e.Key; var mod = e.KeyModifiers;
            bool typing = w.FocusManager?.GetFocusedElement() is TextBox;
            if (k == Avalonia.Input.Key.F1) { HelpWindow.Open(S, w); e.Handled = true; return; }
            if (k == Avalonia.Input.Key.Escape) { StopRoute(); Rot.Stop(); Log("STOP", true); e.Handled = true; return; }
            if (typing) return;
            bool shift = mod.HasFlag(Avalonia.Input.KeyModifiers.Shift), ctrl = mod.HasFlag(Avalonia.Input.KeyModifiers.Control);
            switch (k)
            {
                case Avalonia.Input.Key.Space: StopRoute(); Rot.Stop(); Log("STOP", true); break;
                case Avalonia.Input.Key.Left: Nudge(shift ? -1 : -10); break;
                case Avalonia.Input.Key.Right: Nudge(shift ? 1 : 10); break;
                case Avalonia.Input.Key.P: GoHeading(S.Rotor.ParkAz, null, "park"); break;
                case Avalonia.Input.Key.A: if (S.Antennas.Count > 1) SetActiveAntenna((S.ActiveAntenna + 1) % S.Antennas.Count); break;
                case Avalonia.Input.Key.B: BeaconWindow.Open(this); break;
                case Avalonia.Input.Key.T: CalibrationWindow.Open(this); break;
                case Avalonia.Input.Key.M: ToggleSideStrip(); break;
                case Avalonia.Input.Key.F: ToggleFollow(); break;   // 1.0.4: segue FT8 / manuale
                case Avalonia.Input.Key.OemComma when ctrl: OpenSettings(); break;
                default:
                    if (k >= Avalonia.Input.Key.D1 && k <= Avalonia.Input.Key.D9 || k >= Avalonia.Input.Key.NumPad1 && k <= Avalonia.Input.Key.NumPad9)
                    {
                        int n = k >= Avalonia.Input.Key.NumPad1 ? k - Avalonia.Input.Key.NumPad1 : k - Avalonia.Input.Key.D1;
                        if (ctrl) { if (n < 6 && !string.IsNullOrWhiteSpace(S.QuickSlots[n].Target)) GoMemory(S.QuickSlots[n]); }   // Ctrl+1…6: pulsanti a scelta
                        else if (S.Memories.Count > 0) { if (n < S.Memories.Count) GoMemory(S.Memories[n]); }
                        else
                        {
                            var zz = Zones.Home(Continent, S.ZonesShown).Concat(Zones.Dx(Continent, S.ZonesShown)).ToList();
                            if (n < zz.Count) GoZone(zz[n]);
                        }
                        break;
                    }
                    return;
            }
            e.Handled = true;
        }

        // ============================================================ memorie di puntamento

        /// <summary>Azimut di una memoria: numero = azimut, altrimenti locatore (dal proprio QTH).</summary>
        public double? MemoryAz(Memory m)
        {
            var t = (m.Target ?? "").Trim();
            var n = U.Num(t.TrimEnd('°'));
            if (n.HasValue) return Geo.Norm360(n.Value);
            bool haveMe = Locator.TryParse(S.Locator, out var me);
            if (haveMe && Locator.TryParse(t, out var p)) return Geo.Azimuth(me, p);
            // 1.1.4: un nominativo si cerca nel file dei locatori (una volta, poi resta in memoria)
            if (haveMe && Memory.LooksLikeCall(t))
            {
                var k = t.ToUpperInvariant();
                lock (_callGrid) if (_callGrid.TryGetValue(k, out var g)) return g != null && Locator.TryParse(g, out var q) ? Geo.Azimuth(me, q) : null;
                _ = CallGridAsync(k).ContinueWith(r => { if (r.Result != null) Dispatcher.UIThread.Post(() => { BuildUi(); _strip?.Rebuild(); _tray?.RefreshMenu(); }); });
            }
            return null;
        }

        readonly Dictionary<string, string> _callGrid = new Dictionary<string, string>();
        /// <summary>1.1.4: locatore di un nominativo dal file CALL3.TXT (null se non c'è).</summary>
        public async Task<string> CallGridAsync(string call)
        {
            var k = (call ?? "").Trim().ToUpperInvariant();
            if (k == "") return null;
            lock (_callGrid) if (_callGrid.TryGetValue(k, out var g0)) return g0;
            string path = S.Call3File;
            string g = await Task.Run(() => { try { return Call3.Lookup(path, k, out _); } catch { return null; } });
            lock (_callGrid) _callGrid[k] = g;
            return g;
        }

        /// <summary>1.1.4: finestrella per cambiare nome e bersaglio di una memoria, o toglierla.</summary>
        public async void EditMemory(Memory m, Window owner = null)
        {
            var w = await MemoryWindow.Ask(owner ?? this, this, m, "Memoria di puntamento", true);
            if (w.Result == MemoryWindow.Esito.Togli) { RemoveMemory(m); return; }
            if (w.Result != MemoryWindow.Esito.Salva) return;
            m.Name = w.NewName; m.Target = w.NewTarget; S.Save();
            Log(L.F("memoria cambiata: ★ {0} ({1})", m.Name, m.Target), true);
            BuildUi(); _strip?.Rebuild(); _tray?.RefreshMenu();
        }

        public void GoMemory(Memory m)
        {
            var az = MemoryAz(m);
            var t = (m.Target ?? "").Trim();
            AskNext = true;
            if (az.HasValue && Locator.TryParse(S.Locator, out var me) && Locator.TryParse(t, out var p) && !U.Num(t.TrimEnd('°')).HasValue)
                GoStation(az.Value, Geo.DistKm(me, p), "★ " + m.Name);
            else if (az.HasValue) GoTarget(az.Value, null, "★ " + m.Name);
            else if (Memory.LooksLikeCall(t)) Alert(L.F("Memoria «{0}»: {1} non è nel file dei locatori; scrivi il locatore (tasto destro sulla memoria)", m.Name, t.ToUpperInvariant()));
            else Alert(L.F("Memoria «{0}»: scrivi un azimut o un locatore", m.Name));
        }

        // ============================================================ parcheggio automatico e posizione verso N1MM

        DateTime _lastMove = DateTime.UtcNow, _lastN1mm = DateTime.MinValue;
        double? _lastAzSeen;
        bool _autoParked;
        System.Net.Sockets.UdpClient _n1mmOut;
        string _lastN1mmSent = "";

        void SafetyTick(DateTime now)
        {
            var az = Rot.GeoAz;
            if (az.HasValue && (!_lastAzSeen.HasValue || Math.Abs(az.Value - _lastAzSeen.Value) > 0.5)) { _lastAzSeen = az; _lastMove = now; _autoParked = false; }
            if (Rot.CommandedRotorAz.HasValue && RotorMoving) { _lastMove = now; _autoParked = false; }
            // parcheggio dopo N minuti di fermo (non durante l'inseguimento)
            if (S.AutoParkMin > 0 && Rot.Connected && !TrackOn && !_autoParked && (now - _lastMove).TotalMinutes >= S.AutoParkMin)
            {
                _autoParked = true;
                if (!az.HasValue || Math.Abs(Geo.Norm360(az.Value - S.Rotor.ParkAz + 180) - 180) > 2)
                    if (Auto(() => GoHeading(S.Rotor.ParkAz, null, L.F("parcheggio dopo {0} minuti di fermo", S.AutoParkMin)))) _lastMove = now;
            }
            // posizione verso N1MM Logger+ (formato del server di rotori di N1MM, porta 13010 di serie)
            if (S.N1mmSend && az.HasValue && (now - _lastN1mm).TotalSeconds >= 1)
            {
                string xml = "<?xml version=\"1.0\" encoding=\"utf-8\"?><N1MMRotor><rotor>" + System.Security.SecurityElement.Escape(S.N1mmRotorName) + "</rotor><heading>"
                    + az.Value.ToString("0.0", CultureInfo.InvariantCulture) + "</heading><freqband>" + (Band == "" ? "0" : Band) + "</freqband></N1MMRotor>";
                if (xml != _lastN1mmSent || (now - _lastN1mm).TotalSeconds >= 5)
                {
                    try
                    {
                        _n1mmOut ??= new System.Net.Sockets.UdpClient();
                        var b = System.Text.Encoding.UTF8.GetBytes(xml);
                        _n1mmOut.Send(b, b.Length, S.N1mmSendAddress, S.N1mmSendPort);
                        _lastN1mmSent = xml; _lastN1mm = now;
                    }
                    catch (Exception ex) { _lastN1mm = now.AddSeconds(30); Log("N1MM: " + ex.Message, false); }
                }
            }
        }

        /// <summary>Chiusura: se richiesto, parcheggia e aspetta un attimo che il comando parta.</summary>
        void ParkBeforeExit()
        {
            if (!S.ParkOnExit || !Rot.Connected) return;
            try { if (GoHeading(S.Rotor.ParkAz, null, "park alla chiusura")) Thread.Sleep(800); } catch { }
        }

        /// <summary>Colori dei pulsanti dei relè (verde = acceso) e stato della scheda; lo usano anche le strisce.</summary>
        public static void PaintRelay(Button b, bool on)
        {
            b.Background = Pal.B(on ? Pal.Green : Pal.Pill);
            b.Foreground = Pal.B(on ? Pal.Rgb(255, 255, 255) : Pal.Fore);
            b.BorderBrush = Pal.B(on ? Pal.Green : Pal.PillBorder);
            b.BorderThickness = new Thickness(1);
        }

        public string RelayStatus => Relays == null ? "" :
            (Relays.Online ? "● " : "○ ") + S.Relay.Type + (S.Relay.Type.Contains("USB") || S.Relay.Type == "Modbus RTU" ? " " + S.Relay.SerialPort : " " + S.Relay.Host) +
            (Relays.Error != "" ? " · " + Relays.Error : "") + (TxBlocked ? " · " + L.T("TX bloccata: il rotore gira") : "");

        void UpdateRelayButtons()
        {
            if (Relays == null) return;
            for (int i = 0; i < _relayButtons.Count; i++) PaintRelay(_relayButtons[i], Relays.State[i]);
            if (lblRelay != null) { lblRelay.Text = RelayStatus; lblRelay.Foreground = Pal.B(TxBlocked ? Pal.Red : Relays.Online ? Pal.Green : Pal.Muted); }
        }

        // ============================================================ relè

        public int RelayCount => S.Relay.Channels > 8 ? 16 : 8;

        void StopRelaysForShots() { try { Relays?.Dispose(); } catch { } Relays = null; }

        void StartRelays()
        {
            try { Relays?.Dispose(); } catch { }
            Relays = null;
            if (!S.ModRelays) return;
            Relays = new RelayBoard(S.Relay);
            Relays.Changed += () => Dispatcher.UIThread.Post(() => Refreshed?.Invoke());
            _ = Task.Run(async () =>
            {
                if (S.Relay.OffAtStart) for (int i = 1; i <= RelayCount; i++) await Relays.SetAsync(i, false);
                await Relays.PollAsync();
                Dispatcher.UIThread.Post(RelayAntenna);
            });
        }

        /// <summary>Clic su un pulsante: acceso/spento; con l'interblocco si spengono gli altri relè d'antenna e di settore.</summary>
        public void ToggleRelay(int ch)
        {
            if (Relays == null || ch < 1 || ch > RelayCount) return;
            bool on = !Relays.State[ch - 1];
            var d = S.Relay.Relays.Count >= ch ? S.Relay.Relays[ch - 1] : new RelayDef();
            // 1.2.2 (IZ7NLJ 29/12/2026): un relè alla volta, come un commutatore d'antenna: il clic accende il nuovo e spegne
            // il precedente; un clic sul relè già acceso lo lascia acceso. Il relè di blocco TX resta fuori da questa regola.
            if (S.Relay.OneAtATime && !d.TxBlock)
            {
                if (!on) { Log(L.F("relè {0} già acceso: resta acceso finché non scegli un altro relè", ch), true); return; }
                var sw = new List<(int, bool)> { (ch, true) };
                for (int i = 1; i <= RelayCount; i++)
                    if (i != ch && Relays.State[i - 1] && !(S.Relay.Relays.Count >= i && S.Relay.Relays[i - 1].TxBlock)) sw.Add((i, false));
                SetRelays(sw, "a mano");
                return;
            }
            var list = new List<(int, bool)> { (ch, on) };
            if (on && S.Relay.Interlock && (d.Antenna >= 0 || d.Sector != ""))
                for (int i = 1; i <= RelayCount; i++)
                {
                    var o = S.Relay.Relays[i - 1];
                    if (i != ch && (o.Antenna >= 0 || o.Sector != "") && Relays.State[i - 1]) list.Add((i, false));
                }
            SetRelays(list, "a mano");
        }

        void SetRelays(List<(int ch, bool on)> list, string why)
        {
            if (Relays == null || list.Count == 0) return;
            // 1.2.3: con «un relè alla volta» anche le regole (antenna, bande, settori) ne accendono uno solo: il primo; gli
            // altri relè accesi (tranne il blocco TX) si spengono
            if (S.Relay.OneAtATime)
            {
                bool Tx(int ch) => S.Relay.Relays.Count >= ch && S.Relay.Relays[ch - 1].TxBlock;
                var first = list.FirstOrDefault(x => x.on && !Tx(x.ch));
                if (first.ch > 0)
                {
                    list = list.Select(x => x.on && !Tx(x.ch) && x.ch != first.ch ? (x.ch, false) : x).ToList();
                    for (int i = 1; i <= RelayCount; i++)
                        if (i != first.ch && !Tx(i) && Relays.State[i - 1] && !list.Any(x => x.ch == i)) list.Add((i, false));
                }
            }
            var todo = list.Where(x => Relays.State[x.ch - 1] != x.on).ToList();
            if (todo.Count == 0) return;
            // prima si spegne, poi si accende: due antenne non restano mai accese insieme
            todo = todo.OrderBy(x => x.on).ToList();
            _ = Task.Run(async () => { foreach (var (ch, on) in todo) await Relays.SetAsync(ch, on); });
            Log("relè " + string.Join(", ", todo.Select(x => $"{x.ch} {(x.on ? "ON" : "OFF")}")) + $" ({why})", false);
        }

        static bool InSector(string sec, double az)
        {
            var p = (sec ?? "").Replace('–', '-').Split('-');
            if (p.Length != 2 || !U.Num(p[0]).HasValue || !U.Num(p[1]).HasValue) return false;
            return new Sector { From = U.Num(p[0]).Value, To = U.Num(p[1]).Value }.Contains(az);
        }

        void RelayAntenna()
        {
            if (Relays == null) return;
            var l = new List<(int, bool)>();
            for (int i = 1; i <= RelayCount; i++) { var d = S.Relay.Relays[i - 1]; if (d.Antenna >= 0) l.Add((i, d.Antenna == S.ActiveAntenna)); }
            SetRelays(l, "antenna " + S.Antenna.Name);
        }

        void RelaySectors(double az)
        {
            if (Relays == null) return;
            az = Geo.Norm360(az);
            var withSec = Enumerable.Range(1, RelayCount).Where(i => S.Relay.Relays[i - 1].Sector != "").ToList();
            if (withSec.Count == 0 || !withSec.Any(i => InSector(S.Relay.Relays[i - 1].Sector, az))) return;
            SetRelays(withSec.Select(i => (i, InSector(S.Relay.Relays[i - 1].Sector, az))).ToList(), $"settore {az:0}°");
        }

        // 1.0.4: ultima frequenza di ogni programma FT8, per seguire solo le bande scelte
        readonly Dictionary<string, double> _srcFreq = new Dictionary<string, double>();

        /// <summary>1.0.4: banda di una frequenza, come nelle impostazioni («HF», «50», «144», «432», «1296», «2300»…).</summary>
        public static string BandOf(double mhz) =>
            mhz < 30 ? "HF" : mhz < 60 ? "50" : mhz < 100 ? "70" : mhz < 200 ? "144" : mhz < 500 ? "432" : mhz < 1500 ? "1296" : "2300";

        /// <summary>1.0.4: il programma è su una banda da seguire? Frequenza sconosciuta = sì.</summary>
        bool BandFollowed(string source, out string band)
        {
            band = "";
            var list = S.Udp.FollowBands;
            if (list == null || list.Count == 0) return true;
            double f = source != null && _srcFreq.TryGetValue(source, out double sf) ? sf : FreqMHz;
            if (f <= 0) return true;
            band = BandOf(f);
            return list.Contains(band);
        }

        /// <summary>1.0.4: passa da «segue i programmi FT8» a «manuale» e ritorno (pulsante sulla striscia, nella mappa e tasto F).</summary>
        public void ToggleFollow(bool? on = null)
        {
            bool v = on ?? !S.Udp.FollowStatusFiles;
            S.Udp.FollowStatusFiles = v; S.Udp.FollowWsjtDx = v;
            if (chkFollow != null) chkFollow.IsChecked = v;
            Log(v ? L.T("segue di nuovo i programmi FT8") : L.T("manuale: i programmi FT8 non girano più l'antenna"), true);
            Refreshed?.Invoke();
        }
        CheckBox chkFollow;

        void SetFreq(double mhz, string source)
        {
            FreqMHz = mhz;
            Rot.CurrentBand = Bands.Of(mhz);   // 1.1.3: bande dei rotori
            if (!string.IsNullOrEmpty(source)) _srcFreq[source] = mhz;
            string band = ((int)Math.Floor(mhz)).ToString(CultureInfo.InvariantCulture);
            if (mhz >= 1.8 && mhz < 2) band = "1.8";
            if (mhz >= 3.5 && mhz < 4) band = "3.5";   // 1.4: gli 80 m sono 3.5 (vale ancora anche 3)
            if (band == Band) return;
            Band = band;
            if (Relays == null) return;
            var l = new List<(int, bool)>();
            for (int i = 1; i <= RelayCount; i++)
            {
                var b = (S.Relay.Relays[i - 1].Bands ?? "").Split(new[] { ' ', ',', ';' }, StringSplitOptions.RemoveEmptyEntries);
                if (b.Length > 0) l.Add((i, b.Any(x => x == band || x == ((int)Math.Floor(mhz)).ToString(CultureInfo.InvariantCulture))));
            }
            SetRelays(l, $"banda {band} MHz da {source}");
        }

        /// <summary>Il rotore si sta muovendo: posizione cambiata da poco o lontana dalla comandata.</summary>
        public bool RotorMoving
        {
            get
            {
                if (!Rot.Connected) return false;
                if ((DateTime.UtcNow - _rotMoved).TotalSeconds < 2.5) return true;
                if (Rot.ControllerBusy == false) return false;   // 1.2.3: il controllore dice «fermo»
                return Rot.CanRead && Rot.ToGo is double g && g > 2;
            }
        }

        public bool TxBlocked => Relays != null && Enumerable.Range(1, RelayCount).Any(i => S.Relay.Relays[i - 1].TxBlock && Relays.State[i - 1]);

        void RelayTick(DateTime now)
        {
            if (Rot.RotorAz.HasValue)
            {
                // 1.2.3 (log di IZ7NLJ 29/12/2026): il Prosistel fermo legge 138, 140, 139… (±1° di rumore dell'encoder) e
                // YA-ROT lo credeva sempre in movimento: il blocco TX accendeva e spegneva i relè ogni pochi secondi. Ora conta
                // lo stato del controllore (B/R) quando c'è, altrimenti uno spostamento di almeno 1,5° dall'ultima posizione ferma
                bool? busy = Rot.ControllerBusy;
                if (busy == true) { _rotMoved = now; _lastRotAz = Rot.RotorAz; }
                else if (busy == null)
                {
                    if (!_lastRotAz.HasValue) _lastRotAz = Rot.RotorAz;
                    else if (Math.Abs(Rot.RotorAz.Value - _lastRotAz.Value) >= 1.5) { _rotMoved = now; _lastRotAz = Rot.RotorAz; }
                }
                else _lastRotAz = Rot.RotorAz;
            }
            // 1.0.5 (scelta di IC8TEM): collegamento perso mentre il rotore girava → al ritorno YA-ROT non riprende il comando,
            // ferma il rotore dov'è e avvisa
            bool lost = Rot.Active && (!Rot.Connected || Rot.Silent);
            if (lost && !_linkLost) { _linkLost = true; _lostMoving = (now - _rotMoved).TotalSeconds < 6; _lostTarget = CommandedAntennaAz; }
            else if (!lost && _linkLost && Rot.Connected && !Rot.Silent)
            {
                _linkLost = false;
                if (_lostMoving)
                {
                    try { Rot.Stop(); } catch { }
                    Alert(L.F("Collegamento col rotore ripreso: stava girando verso {0}°. Non riprendo il comando: l'antenna resta dov'è ({1}°)",
                        _lostTarget.HasValue ? U.F(_lostTarget.Value, "0") : "?", Rot.GeoAz.HasValue ? U.F(Rot.GeoAz.Value, "0") : "?"));
                }
            }
            UpdatePending();
            if (Relays == null) return;
            if ((now - _lastRelayPoll).TotalMilliseconds >= Math.Max(500, S.Relay.PollMs)) { _lastRelayPoll = now; _ = Task.Run(Relays.PollAsync); }
            bool mv = RotorMoving;
            var l = new List<(int, bool)>();
            for (int i = 1; i <= RelayCount; i++) if (S.Relay.Relays[i - 1].TxBlock) l.Add((i, mv));
            SetRelays(l, mv ? "blocco TX: il rotore gira" : "rotore fermo");
        }

        void UpdateAlert()
        {
            string a = "";
            if (OverlapShown)
            {
                double r = Rot.RotorAz ?? Rot.CommandedRotorAz ?? 0;
                // 1.2.3: con l'overlap simmetrico del Prosistel la zona è attorno al polo del passaggio, non «oltre i 360°»
                a = L.F("Zona di overlap: il rotore è a {0}°, una direzione raggiungibile da tutti e due i giri. Nei comandi lunghi il controllore sceglie il giro", U.F(Geo.Norm360(r), "0"));
            }
            // 1.0.2 (IC8TEM 15/12/2026): avviso evidente finché il rotore non risponde (spento, cavo staccato)
            bool off = RotorOffWarning;
            if (off) a = (a == "" ? "" : a + "\n") + L.T("Rotore spento o non raggiungibile: YA-ROT lo aspetta e si collega da solo appena risponde");
            if (_alert != "" && (DateTime.UtcNow - _alertTime).TotalSeconds < 20) a = a == "" ? _alert : a + "\n" + _alert;
            lblAlert.Text = a;
            alertBox.IsVisible = a != "";
            alertBox.Background = Pal.B(_alert != "" && (DateTime.UtcNow - _alertTime).TotalSeconds < 20 ? Pal.Red : OverlapShown ? Pal.Orange : off ? Pal.Rgb(230, 190, 0) : Pal.Red);
            lblAlert.Foreground = Pal.B(off && !OverlapShown && _alert == "" ? Pal.Rgb(30, 30, 30) : Pal.Rgb(255, 255, 255));
        }

        public void Note(string s) => Log(s, true);

        /// <summary>0.7.6: tema notte (rosso su nero) al volo, per il contest notturno; di nuovo per tornare al tema di prima.</summary>
        public void ToggleNight()
        {
            if (S.Schema == Pal.SchemaNotteRossa) S.Schema = S.DaySchema == Pal.SchemaNotteRossa ? 0 : S.DaySchema;
            else { S.DaySchema = S.Schema; S.Schema = Pal.SchemaNotteRossa; }
            Pal.Load(S.Schema);
            Background = Pal.B(Pal.Back);
            BuildUi();
            if (_strip != null) _strip.Redock();
            Map?.Rebuild();
            S.Save();
            Log(S.Schema == Pal.SchemaNotteRossa ? L.T("tema notte") : L.F("tema {0}", L.T(Pal.SchemaNames[S.Schema])), false);
        }

        // ------------------------------------------------------------ 0.7.6: percorsi a tappe

        CancellationTokenSource _route; string _routeState = ""; TextBlock lblRoute;

        void RouteStatus(string t) { _routeState = t; if (lblRoute != null) lblRoute.Text = t; }

        public void StopRoute()
        {
            if (_route == null) return;
            _route.Cancel(); _route = null; RouteStatus(L.T("percorso fermato")); Log(L.T("percorso fermato"), true);
        }

        async void StartRoute(RouteDef r)
        {
            StopRoute();
            var cts = _route = new CancellationTokenSource();
            Log(L.F("percorso «{0}»: {1}", r.Name, r.Describe()), true);
            try
            {
                do
                {
                    for (int i = 0; i < r.Steps.Count; i++)
                    {
                        var (az, sec) = r.Steps[i];
                        RouteStatus(L.F("{0}: tappa {1}/{2} → {3}°", r.Name, i + 1, r.Steps.Count, U.F(az, "0")));
                        if (!Auto(() => GoTarget(az, null, L.F("percorso {0} {1}/{2}", r.Name, i + 1, r.Steps.Count)))) { StopRoute(); return; }
                        // si aspetta l'arrivo (al massimo il tempo di sicurezza), poi la sosta
                        var t0 = DateTime.UtcNow;
                        while (!cts.IsCancellationRequested && Rot.GeoAz.HasValue && Math.Abs(((Rot.GeoAz.Value - az + 540) % 360) - 180) > 3
                               && (DateTime.UtcNow - t0).TotalSeconds < Math.Max(30, S.SafetyMaxSec))
                            await Task.Delay(500, cts.Token);
                        for (int k = sec; k > 0 && !cts.IsCancellationRequested; k--)
                        {
                            RouteStatus(L.F("{0}: tappa {1}/{2} a {3}° · ancora {4} s", r.Name, i + 1, r.Steps.Count, U.F(az, "0"), k));
                            await Task.Delay(1000, cts.Token);
                        }
                    }
                } while (r.Repeat && !cts.IsCancellationRequested);
                RouteStatus(L.F("percorso «{0}» finito", r.Name)); Log(L.F("percorso «{0}» finito", r.Name), true);
            }
            catch (OperationCanceledException) { }
            finally { if (_route == cts) _route = null; }
        }

        bool _noSave;
        /// <summary>0.7.6: dopo l'importazione delle impostazioni: si riparte senza salvare quelle in memoria.</summary>
        public void RestartWithoutSaving(string why)
        {
            Log(why, true);
            _noSave = true;
            if (Updater.Relaunch()) Quit();
        }

        public void Alert(string s) { _alert = s; _alertTime = DateTime.UtcNow; Log("⚠ " + s, true); UpdateAlert(); }

        /// <summary>
        /// Punta l'antenna scelta («Punta con») verso un azimut geografico: il rotore va a (azimut − offset dell'antenna); per
        /// un'antenna bidirezionale vale anche la soluzione opposta, e si prende quella possibile più vicina alla posizione attuale.
        /// </summary>
        /// <summary>
        /// Punta verso un corrispondente: se è acceso il meteor scatter e la distanza è tra 300 e 2400 km,
        /// si gira sul punto caldo (HOT geometrico o tabella AMS) invece che sul percorso diretto.
        /// </summary>
        /// <summary>
        /// 1.0.1: confronta l'elevazione del punto caldo scelto con l'orizzonte del terreno in quella direzione e, se l'HOT
        /// scelto è coperto e l'altro no, lo dice. Solo un'indicazione: la scelta dell'utente resta quella che comanda.
        /// </summary>
        string MsHorizonNote(double direct, double hotAz, double hotEl, string chosen, string other)
        {
            if (!S.ModHorizon || !Hz.Valid) return "";
            double d = ((hotAz - direct) % 360 + 540) % 360 - 180, otherAz = Geo.Norm360(direct - d);
            double hc = Hz.At(hotAz), ho = Hz.At(otherAz);
            bool coveredC = hc >= hotEl, coveredO = ho >= hotEl;
            if (coveredC && !coveredO) return " · " + L.F("{0} coperto dal terreno (orizzonte {1}°, punto caldo a {2}°); {3} libero (orizzonte {4}°)", chosen, U.F(hc, "0.0"), U.F(hotEl, "0.0"), other, U.F(ho, "0.0"));
            if (coveredC) return " · " + L.F("{0} e {1} coperti dal terreno (orizzonte {2}° e {3}°, punto caldo a {4}°)", chosen, other, U.F(hc, "0.0"), U.F(ho, "0.0"), U.F(hotEl, "0.0"));
            return "";
        }

        public bool GoStation(double az, double km, string why)
        {
            if (Locator.TryParse(S.Locator, out var me))
            {
                var h = MsHot.Adjust(S.Ms, az, km, me.Lat, me.Lon, DateTime.UtcNow);
                if (h.HasValue)
                {
                    // 1.0.3: punto caldo in un settore vietato e quello dall'altro lato libero: avviso e si va sull'altro
                    double d = ((h.Value.Az - az) % 360 + 540) % 360 - 180, mirror = Geo.Norm360(az - d);
                    if (Rot.BlockedGeo(h.Value.Az) && !Rot.BlockedGeo(mirror))
                    {
                        Log(L.F("il punto caldo a {0}° è in un settore vietato: vado su quello dall'altro lato a {1}°", U.F(h.Value.Az, "0"), U.F(mirror, "0")), true);
                        h = (mirror, h.Value.El, h.Value.Note + " · " + L.T("lato opposto (settore vietato)"));
                    }
                    Map.MsAz = h.Value.Az;
                    string note = MsHorizonNote(az, h.Value.Az, h.Value.El, L.T("il punto caldo scelto"), L.T("quello dall'altro lato"));
                    if (note != "") Log(note.TrimStart(' ', '·'), true);
                    return GoTarget(h.Value.Az, Rot.HasElevation ? h.Value.El : null, why + $" · {h.Value.Note} (diretto {az:0}°)");
                }
            }
            Map.MsAz = null;
            return GoTarget(az, null, why);
        }

        async Task ConfirmTurn(double az, double? el, string why, double turn)
        {
            var w = new Window { Title = "YA-ROT", Width = 420, SizeToContent = SizeToContent.Height, CanResize = false, WindowStartupLocation = WindowStartupLocation.CenterOwner, Background = Pal.B(Pal.Back) };
            bool ok = false;
            var sp = new StackPanel { Spacing = 10, Margin = new Thickness(16, 12) };
            sp.Children.Add(U.Lbl(L.F("Per arrivare a {0}° il rotore gira di {1}°. Procedo?", U.F(az, "0"), U.F(turn, "0")), 14, true, Pal.Fore));
            var row = U.Row(U.Pill("Sì, gira", () => { ok = true; w.Close(); }, true), U.Pill("No", () => w.Close()));
            row.HorizontalAlignment = HorizontalAlignment.Right; sp.Children.Add(row);
            w.Content = sp;
            await w.ShowDialog(IsVisible ? this : (Window)_strip ?? this);
            if (ok) { S.ConfirmBigTurn = true; GoHeading(az, el, why); }
            else Log(L.F("rotazione di {0}° annullata", U.F(turn, "0")), true);
        }

        void AddHistory(double az, string why)
        {
            var h = S.History;
            if (h.Count > 0 && Math.Abs(h[0].Az - az) < 0.5) return;
            h.Insert(0, new HistoryItem { Az = Math.Round(az, 1), Label = why, Utc = DateTime.UtcNow });
            if (h.Count > 20) h.RemoveRange(20, h.Count - 20);
            HistoryChanged?.Invoke();
        }
        public event Action HistoryChanged;

        static readonly AsyncLocal<bool> _fromProgram = new AsyncLocal<bool>();

        // 1.0.5 (IC8TEM 17/12/2026): dopo un comando a mano i programmi (WSJT-X, MSHV, N1MM…) aspettano 60 s
        public int HandHoldSec => Math.Clamp(S.Udp.HandHoldSec, 0, 600);
        DateTime _manualAt = DateTime.MinValue;
        bool _auto;   // comandi automatici (inseguimento, percorsi, parcheggio, rotctld): né a mano né da programma

        bool Auto(Func<bool> f) { bool keep = _auto; _auto = true; try { return f(); } finally { _auto = keep; } }

        /// <summary>true = comando di un programma da ignorare perché da meno di 60 s l'antenna è stata girata a mano.
        /// L'ultimo comando ignorato resta in attesa: finiti i 60 s si propone con un pulsante (scelta di IC8TEM).</summary>
        bool HeldByHand(string why, double az, Func<bool> replay)
        {
            if (!_fromProgram.Value || HandHoldSec == 0) return false;
            double s = (DateTime.UtcNow - _manualAt).TotalSeconds;
            if (s >= HandHoldSec) return false;
            string w = L.F("{0}: ignorato, comando a mano {1} s fa (i programmi riprendono tra {2} s)", why, U.F(s, "0"), U.F(HandHoldSec - s, "0"));
            Log(w, false); lblRemote.Text += " · ✋ " + w;
            _pendingGo = replay; PendingText = $"{why} → {Geo.Norm360(az):0}°";
            return true;
        }

        Func<bool> _pendingGo;
        /// <summary>Comando di un programma ignorato durante i 60 s di mano ("" = nessuno).</summary>
        public string PendingText { get; private set; } = "";
        /// <summary>Secondi che mancano alla fine dei 60 s di mano (0 = i programmi comandano di nuovo).</summary>
        public int HandHoldLeft => Math.Max(0, (int)Math.Ceiling(HandHoldSec - (DateTime.UtcNow - _manualAt).TotalSeconds));
        /// <summary>Il comando in attesa si propone solo a 60 s finiti.</summary>
        public bool PendingReady => _pendingGo != null && HandHoldLeft == 0;

        public void RunPending() => RunPending(false);

        /// <summary>auto = finita l'attesa, senza clic (1.1): il comando resta «del programma», non conta come mossa a mano.</summary>
        void RunPending(bool auto)
        {
            var go = _pendingGo; string t = PendingText;
            ClearPending();
            if (go == null) return;
            if (auto) { Log(L.F("finita l'attesa dopo il comando a mano: vado su {0}", t), true); Auto(go); return; }
            Log(L.F("comando in attesa confermato: {0}", t), true);
            AskNext = true; go();
        }

        public void ClearPending() { _pendingGo = null; PendingText = ""; UpdatePending(); _strip?.OnRefresh(); }

        Button btnPending, btnPendingNo;
        WrapPanel pendingRow;
        void UpdatePending()
        {
            if (PendingReady && S.Udp.HandHoldAuto) { RunPending(true); return; }
            if (pendingRow == null) return;
            bool show = PendingReady;
            pendingRow.IsVisible = show;
            if (show) btnPending.Content = L.F("Vai su {0}?", PendingText);
        }

        public bool GoTarget(double target, double? el, string why)
        {
            if (HeldByHand(why, target, () => GoTarget(target, el, why))) return true;
            // 1.0.2 (IC8TEM 15/12/2026): dai programmi FT8 arrivano correzioni di 1…3° a un secondo di distanza; sotto 3° dalla
            // direzione già comandata si ignorano, così il rotore non fa stop-e-riparti
            if (_fromProgram.Value && Rot.Connected && CommandedAntennaAz is double prev && Math.Abs(((target - prev) % 360 + 540) % 360 - 180) < 3)
            {
                Log(L.F("{0}: {1}° è a meno di 3° dalla direzione già comandata ({2}°), ignorato", why, U.F(Geo.Norm360(target), "0"), U.F(prev, "0")), true);
                return true;
            }
            DiagLog.Write("punta", $"{Geo.Norm360(target):0.0}° ({why}) · rotore {(Rot.Connected ? "collegato" : "scollegato")} · finestra mappa {(IsVisible ? "visibile" : "nascosta")} · striscia {(_strip != null ? "aperta" : "chiusa")}");
            RelaySectors(target);
            if (!Rot.Connected && S.ModRelays && S.Relay.SectorsWithoutRotor && S.Relay.Relays.Any(r => r.Sector != ""))
            { Log($"→ {Geo.Norm360(target):0.0}° ({why}): antenna fissa scelta con i relè", true); return true; }
            // con un solo rotore in più scelto, le antenne del rotore principale (scostamenti, bidirezionali) non contano
            var a = Rot.Target > 0 ? new AntennaDef { Name = Rot.TargetName } : S.Antenna;
            var cand = new List<double> { Geo.Norm360(target - a.Offset) };
            if (a.Bidirectional) cand.Add(Geo.Norm360(target - a.Offset + 180));
            double cur = Rot.GeoAz ?? 0;
            string last = "";
            foreach (var h in cand.OrderBy(h => Math.Abs(((h - cur + 540) % 360) - 180)))
            {
                if (Rot.Plan(h, out last) != null)
                    return GoHeading(h, el, why + (a.Offset != 0 || a.Bidirectional ? $" · {a.Name} verso {Geo.Norm360(target):0.0}°" : ""));
            }
            AskNext = false;
            Alert(L.F("Non giro verso {0}° con {1}", U.F(Geo.Norm360(target), "0"), a.Name) + ": " + last);
            return false;
        }

        public void SetActiveAntenna(int i)
        {
            S.ActiveAntenna = Math.Max(0, Math.Min(S.Antennas.Count - 1, i));
            RelayAntenna();
            if (cbAnt != null && cbAnt.SelectedIndex != S.ActiveAntenna) cbAnt.SelectedIndex = S.ActiveAntenna;
            if (cbBeam != null)
            {
                string cur = U.F(Math.Round(S.Antenna.BeamWidth)) + "°";
                var items = (cbBeam.ItemsSource as List<string>) ?? new List<string>();
                if (!items.Contains(cur)) { items.Insert(0, cur); cbBeam.ItemsSource = null; cbBeam.ItemsSource = items; }
                cbBeam.SelectedItem = cur;
            }
            UpdateRotor();
        }

        public void StopRotor() { StopRoute(); Rot.Stop(); Log("STOP", true); }

        /// <summary>Gira il rotore (direzione di riferimento, offset 0). Settori vietati ed escursione bloccano; l'orizzonte chiuso avvisa e basta.</summary>
        /// <summary>0.7.6: i comandi dati a mano (mappa, Ruota, memorie, zone, orologio, azimut scritto) passano di qui:
        /// cronologia e, per rotazioni oltre 180°, conferma.</summary>
        public bool AskNext;

        public bool GoHeading(double az, double? el, string why)
        {
            if (HeldByHand(why, az, () => GoHeading(az, el, why))) return true;
            if (!_fromProgram.Value && !_auto)
            {
                _manualAt = DateTime.UtcNow;
                if (_pendingGo != null) { _pendingGo = null; PendingText = ""; }   // un nuovo comando a mano scarta quello in attesa
            }
            az = Geo.Norm360(az);
            bool ask = AskNext; AskNext = false;
            bool connected = Rot.Target > 0 && Rot.Target <= Rot.Followers.Count ? Rot.Followers[Rot.Target - 1].Connected : Rot.Connected;
            if (!connected) { Alert(L.T("Rotore non collegato: premi Collega")); return false; }
            if (ask && S.ConfirmBigTurn && Rot.Target <= 0 && Rot.TurnTo(az) is double turn && turn > 180)
            {
                _ = ConfirmTurn(az, el, why, turn);
                return true;
            }
            AddHistory(az, why);
            Rot.ManualCommand = !_fromProgram.Value && !_auto;
            string r = Rot.GoTo(az, el);
            Rot.ManualCommand = false;
            if (r != "") { Alert(L.F("Non giro verso {0}°", U.F(az, "0")) + ": " + r); return false; }
            if (Rot.BandSkipped.Count > 0)
            {
                // 1.1.3: rotori di altre bande lasciati fermi (nessun avviso: è voluto)
                string bs = L.F("banda {0}: {1} non gira (bande del rotore)", Rot.CurrentBand, string.Join(", ", Rot.BandSkipped));
                Log(bs, false); lblRemote.Text = "· " + bs;
                if (Rot.BandSkipped.Contains(Rot.MainName) && (Rot.Followers.Count == 0 || Rot.Target == 0)) return true;
            }
            _alert = "";
            string info = $"→ {az:0.0}°" + (el.HasValue && Rot.HasElevation ? $" el {el.Value:0.0}°" : "") + $" ({why})";
            // 1.0.1: avviso con l'altezza dell'orizzonte e la distanza dell'ostacolo (solo un avviso: decide l'utente)
            if (S.ModHorizon && Hz.Valid && Hz.At(az) >= S.HorizonClosedDeg)
            {
                string hzTxt = L.F("orizzonte {0}° a {1}° (ostacolo a {2} km)", U.F(Hz.At(az), "0.0"), U.F(az, "0"), U.F(Hz.DistAt(az), "0"));
                info += " · " + L.T("attenzione") + ": " + hzTxt;
                lblRemote.Text = "⚠ " + hzTxt;
            }
            Log(info, true);
            UpdateRotor();
            return true;
        }

        void GoTyped()
        {
            var a = U.Num(txtAz.Text);
            if (!a.HasValue) { Alert(L.T("Scrivi un azimut da 0 a 360")); return; }
            AskNext = true; GoTarget(a.Value, Rot.HasElevation ? U.Num(txtEl.Text) : null, "a mano");
        }

        /// <summary>1.1: riga dei passi −10 −5 −2 −1 +1 +2 +5 +10 (finestra principale e strisce).</summary>
        public static WrapPanel NudgeRow(Action<double> nudge, double pad = 3)
        {
            var w = new WrapPanel();
            foreach (int st in new[] { -10, -5, -2, -1, 1, 2, 5, 10 })
            {
                int v = st;
                var b = U.Pill((v > 0 ? "+" : "−") + Math.Abs(v), () => nudge(v), false, null,
                    Math.Abs(v) == 1 ? (v > 0 ? "Un grado (per lobi stretti e parabole) · Maiusc+→" : "Un grado (per lobi stretti e parabole) · Maiusc+←") : null);
                b.Padding = new Thickness(pad, 2); b.Margin = new Thickness(0, 0, 2, 3); b.MinWidth = 0; b.FontSize = 11.5;
                w.Children.Add(b);
            }
            return w;
        }

        public void Nudge(double d)
        {
            // 1.0.8: mentre il rotore va ancora verso il comando precedente si somma a quello (+1 +1 +1 = +3), non alla posizione di passaggio
            bool going = Rot.CommandedRotorAz.HasValue && (!Rot.CanRead || RotorMoving);
            var cur = going ? Geo.Norm360(Rot.CommandedRotorAz.Value + S.Rotor.AzOffset) : Rot.GeoAz ?? 0;
            GoHeading(cur + d, null, (d > 0 ? "+" : "") + d + "°");
        }

        // ============================================================ ricerca

        void SetPoint(LatLon p, double az, double km, string call, string grid)
        {
            _pt = p; _ptAz = az; _ptKm = km; _ptCall = call; _ptGrid = grid;
            Map.Marker = p; Map.MarkerLabel = call != "" ? call : grid; Map.MarkerAz = az;
            string hz = Hz.Valid ? $" · orizzonte {Hz.At(az):0.0}°" : "";
            string blocked = Rot.BlockedGeo(az) ? " · DENTRO UN SETTORE VIETATO" : "";
            lblSearch.Text = $"{(call != "" ? call + " · " : "")}{grid}\n{km:0.0} km · az {az:0.0}° ({L.T("lungo")} {Geo.Norm360(az + 180):0.0}°){hz}{blocked}";
            Map.Refresh();
        }

        async void Search()
        {
            string q = (txtSearch.Text ?? "").Trim().ToUpperInvariant();
            if (q == "") return;
            if (!Locator.TryParse(S.Locator, out var me)) { Alert(L.T("Imposta il tuo locatore nelle impostazioni")); return; }
            if ((Locator.IsValid(q) || q.Contains(',')) && Locator.TryParseAny(q, out var p))
            {
                SetPoint(p, Geo.Azimuth(me, p), Geo.DistKm(me, p), "", Locator.IsValid(q) ? q : Locator.FromLatLon(p.Lat, p.Lon, 6));
                return;
            }
            lblSearch.Text = L.F("cerco {0} nel CALL3.TXT…", q);
            string path = S.Call3File;
            string grid = await Task.Run(() => Call3.Lookup(path, q, out _));
            if (grid == null)
            {
                lblSearch.Text = File.Exists(path) ? $"{q}: non trovato nel CALL3.TXT. Scrivi il locatore e premi Salva per aggiungerlo."
                                                   : "CALL3.TXT mancante: aggiornalo da Impostazioni › Dati.";
                _ptCall = q; _pt = null;
                return;
            }
            Locator.TryParse(grid, out var pg);
            SetPoint(pg, Geo.Azimuth(me, pg), Geo.DistKm(me, pg), q, grid);
        }

        async void SaveManual()
        {
            // "Salva": nominativo cercato (o scritto come "NOMINATIVO LOCATORE") e locatore
            string t = (txtSearch.Text ?? "").Trim().ToUpperInvariant();
            var parts = t.Split(new[] { ' ', ',', ';' }, StringSplitOptions.RemoveEmptyEntries);
            string call = _ptCall, grid = _ptGrid;
            if (parts.Length == 2 && Locator.IsValid(parts[1])) { call = parts[0]; grid = parts[1]; }
            if (call == "" || !Locator.IsValid(grid)) { Alert(L.T("Per salvare scrivi «NOMINATIVO LOCATORE», per esempio «IK0ABC JN61FW»")); return; }
            try
            {
                string path = S.Call3File;
                await Task.Run(() => Call3.SaveManual(path, call, grid));
                Log($"CALL3.TXT: {call} = {grid} (voce a mano)", true);
                if (Locator.TryParse(S.Locator, out var me) && Locator.TryParse(grid, out var p)) SetPoint(p, Geo.Azimuth(me, p), Geo.DistKm(me, p), call, grid);
            }
            catch (Exception ex) { Alert(L.T("CALL3.TXT non scritto") + ": " + ex.Message); }
        }

        // ============================================================ inseguimento

        public string TrackMode = "Nessuno";
        bool? _moonWasUp;
        public static readonly Color TrackColor = Pal.Rgb(30, 136, 229);   // 1.0.8: colore dell'inseguimento (mappa, quadranti, strisce)
        Border trackBanner; TextBlock lblTrackBanner;
        /// <summary>Direzione dell'oggetto inseguito (null = non si insegue o è sotto l'orizzonte).</summary>
        public double? TrackAzNow { get; private set; }
        /// <summary>Scritta dell'inseguimento per strisce e mappa ("" = non si insegue).</summary>
        public string TrackBadge { get; private set; } = "";
        /// <summary>Scritta corta per la striscia orizzontale («☾ 123° · 34°»).</summary>
        public string TrackShort { get; private set; } = "";
        static Control DockRightCtl(Control c) { DockPanel.SetDock(c, Avalonia.Controls.Dock.Right); c.Margin = new Thickness(6, 0, 0, 0); return c; }
        public string TrackIconNow => TrackIcon(TrackMode);
        static string TrackIcon(string mode) => mode switch { "Luna" => "☾", "Sole" => "☀", "Satellite" => "▲", "Radiosorgente" => "✦", _ => "◎" };

        void SetTrackBadge(string badge, double? az)
        {
            bool changed = badge != TrackBadge || az != TrackAzNow;
            TrackBadge = badge; TrackAzNow = az;
            Map.TrackAz = az; Map.TrackLabel = badge;
            if (trackBanner != null) { trackBanner.IsVisible = badge != ""; lblTrackBanner.Text = badge; }
            if (changed) { Map.Refresh(); Refreshed?.Invoke(); }
        }
        public bool TrackOn;
        public string TrackText => lblTrack?.Text ?? "";
        public string RemoteText => lblRemote?.Text ?? "";
        string ModeName => TrackMode;
        public List<string> TrackModes
        {
            get
            {
                var l = new List<string> { "Nessuno" };
                if (S.ModSky) { l.Add("Luna"); l.Add("Sole"); }
                if (S.ModSatellites) l.Add("Satellite");
                if (S.ModSky) l.Add("Radiosorgente");
                return l;
            }
        }
        public System.Collections.IEnumerable TrackObjects => cbObject?.IsVisible == true ? cbObject.ItemsSource : null;
        public object TrackObject { get => cbObject?.SelectedItem; set { if (cbObject != null) cbObject.SelectedItem = value; } }
        public void SetTrackMode(string m) { if (cbMode != null) cbMode.SelectedItem = m; else TrackMode = m; }
        public void SetTrackOn(bool on)
        {
            TrackOn = on; if (chkTrack != null) chkTrack.IsChecked = on;
            if (!on) { _lastTrackCmd = DateTime.MinValue; SetTrackBadge("", null); }
            else if (lblTrack != null && Locator.TryParse(S.Locator, out var me)) TrackTick(DateTime.UtcNow, me);
            Refreshed?.Invoke();
        }

        /// <summary>1.0.8: avvio rapido dalla striscia: Luna se non c'è un oggetto scelto, poi inseguimento acceso.</summary>
        public void QuickTrack()
        {
            if (TrackOn) { SetTrackOn(false); Log(L.T("inseguimento fermato"), true); return; }
            if (TrackMode == "Nessuno" && TrackModes.Contains("Luna")) SetTrackMode("Luna");
            if (TrackMode == "Nessuno") return;
            SetTrackOn(true); Log(L.F("inseguo {0}", L.T(TrackMode)), true);
        }

        void FillObjects()
        {
            if (cbObject == null) return;
            string m = ModeName;
            if (m == "Satellite")
            {
                cbObject.ItemsSource = Sats.All;
                var sel = Sats.All.FirstOrDefault(x => x.Name == S.LastSatellite) ?? Sats.All.FirstOrDefault(x => x.Name.Contains("ISS"));
                cbObject.SelectedItem = sel;
                cbObject.IsVisible = true;
            }
            else if (m == "Radiosorgente")
            {
                cbObject.ItemsSource = Sky.Sources.Select(x => x.Name).ToList();
                cbObject.SelectedItem = Sky.Sources.Any(x => x.Name == S.LastSource) ? S.LastSource : "Cas A";
                cbObject.IsVisible = true;
            }
            else cbObject.IsVisible = false;
            if (Sats.Status != "") Log(Sats.Status, false);
        }

        void RememberObject()
        {
            if (cbObject.SelectedItem is SatInfo si) S.LastSatellite = si.Name;
            else if (cbObject.SelectedItem is string s) S.LastSource = s;
        }

        /// <summary>Posizione dell'oggetto inseguito vista dal QTH.</summary>
        (SkyPos pos, string name) TrackTarget(DateTime now, LatLon me)
        {
            switch (ModeName)
            {
                case "Luna": return (Sky.MoonAt(now, me, S.HeightM), "Luna");
                case "Sole": return (Sky.SunAt(now, me), "Sole");
                case "Satellite":
                    if (cbObject.SelectedItem is SatInfo si)
                    {
                        var l = Satellites.Look(si, me, S.HeightM, now);
                        return (new SkyPos { Az = l.Az, El = l.El, Valid = l.Valid }, si.Name);
                    }
                    break;
                case "Radiosorgente":
                    var src = Sky.Sources.FirstOrDefault(x => x.Name == cbObject.SelectedItem as string);
                    if (src != null) return (Sky.Source(src, now, me), src.Name);
                    break;
            }
            return (default, "");
        }

        void TrackTick(DateTime now, LatLon me)
        {
            var (pos, name) = TrackTarget(now, me);
            Map.SatSky = null; Map.SourceSky = null; Map.SatSub = null; Map.SatName = "";
            // 1.0.8 (IZ7NLJ): «deve essere più visibile sullo schermo e nei fascioni il tracking della luna»
            if (!TrackOn || !pos.Valid) SetTrackBadge("", null);
            else
            {
                var (_, _, minElB, _) = Rot.Range;
                bool below = pos.El < Math.Max(-1, minElB - 1);
                // 1.1: park al tramonto della Luna (finestrina Luna)
                if (ModeName == "Luna" && S.MoonParkAtSet)
                {
                    if (below && _moonWasUp == true && Rot.Connected) { Log(L.T("la Luna è tramontata: parcheggio"), true); Auto(() => GoHeading(S.Rotor.ParkAz, null, "park al tramonto della Luna")); }
                    _moonWasUp = !below;
                }
                TrackShort = $"{TrackIcon(ModeName)} {pos.Az:0}° · {pos.El:0}°" + (below ? " ↓" : "");
                SetTrackBadge($"{TrackIcon(ModeName)} {L.F("INSEGUO {0}", L.T(name).ToUpper())} · az {pos.Az:0}° · el {pos.El:0}°" + (below ? " · " + L.T("sotto l'orizzonte") : ""),
                    below ? null : pos.Az);
            }
            if (!pos.Valid) { lblTrack.Text = ModeName == "Satellite" && Sats.All.Count == 0 ? L.T("nessun TLE: premi TLE") + (Sats.Status != "" ? " · " + Sats.Status : "") : ""; if (ModeName != "Satellite") Map.SatTrack = null; return; }
            var sb = new System.Text.StringBuilder();
            sb.Append($"{name}: az {pos.Az:0.0}° · el {pos.El:0.0}°");
            if (S.ShowHorizon && Hz.Valid) sb.Append($" · orizzonte {Hz.At(pos.Az):0.0}°");
            if (ModeName == "Satellite" && cbObject.SelectedItem is SatInfo si)
            {
                var l = Satellites.Look(si, me, S.HeightM, now);
                Map.SatSky = pos; Map.SatSub = l.Sub; Map.SatName = si.Name;
                sb.Append($"\ndistanza {l.RangeKm:0} km · {l.RangeRateKmS:+0.00;-0.00} km/s");
                if ((now - _lastPassCalc).TotalSeconds > 60)
                {
                    _lastPassCalc = now;
                    Task.Run(() => Satellites.NextPass(si, me, S.HeightM, now)).ContinueWith(t => Dispatcher.UIThread.Post(() => _pass = t.Result));
                    var track = new List<LatLon>();
                    for (int m = -10; m <= 100; m += 1) { var sp = Satellites.SubPoint(si, now.AddMinutes(m)); if (sp.HasValue) track.Add(sp.Value); }
                    Map.SatTrack = track;
                }
                if (_pass.HasValue)
                {
                    var p = _pass.Value;
                    sb.Append(p.Aos <= now ? $"\nin vista fino alle {p.Los:HH:mm:ss} UTC · max {p.MaxEl:0}°"
                                           : $"\nprossimo passaggio {p.Aos:HH:mm} UTC (az {p.AosAz:0}°) · max {p.MaxEl:0}° · fine {p.Los:HH:mm}");
                }
                foreach (var t in Sats.TransmittersOf(si).Take(5))
                {
                    sb.Append("\n" + t.Description + (t.Mode != "" ? " " + t.Mode : ""));
                    if (t.DownlinkLow.HasValue) sb.Append($"  ↓ {Satellites.Doppler(t.DownlinkLow.Value, l.RangeRateKmS) / 1e6:0.000000}");
                    if (t.UplinkLow.HasValue) sb.Append($"  ↑ {t.UplinkLow.Value * (1 + l.RangeRateKmS / 299792.458) / 1e6:0.000000}");
                }
            }
            else Map.SatTrack = null;
            if (ModeName == "Radiosorgente")
            {
                Map.SourceSky = pos; Map.SourceName = name;
                var src = Sky.Sources.First(x => x.Name == name);
                sb.Append($"\n{src.Kind} · {src.Flux(S.FreqMHz):0} Jy a {S.FreqMHz:0} MHz (indicativo)");
            }
            if (!Rot.HasElevation) sb.Append("\nrotore senza elevazione: inseguo solo in azimut");

            if (TrackOn)
            {
                var (_, _, minEl, _) = Rot.Range;
                if (pos.El < Math.Max(-1, minEl - 1)) sb.Append("\nsotto l'orizzonte: aspetto");
                else if ((now - _lastTrackCmd).TotalSeconds >= Math.Max(1, S.TrackIntervalS))
                {
                    var cur = AntennaAz;
                    double dAz = cur.HasValue ? Math.Abs(((pos.Az - cur.Value + 540) % 360) - 180) : 999;
                    if (cur.HasValue && S.Antenna.Bidirectional) dAz = Math.Min(dAz, Math.Abs(((pos.Az - cur.Value + 360) % 360) - 180));
                    double dEl = Rot.HasElevation && Rot.El.HasValue ? Math.Abs(pos.El - Rot.El.Value) : 0;
                    if (dAz >= S.Rotor.TrackStepAz || dEl >= S.Rotor.TrackStepEl)
                    {
                        _lastTrackCmd = now;
                        Auto(() => GoTarget(pos.Az, Math.Max(0, pos.El), "inseguo " + name));
                    }
                }
            }
            lblTrack.Text = sb.ToString();
        }

        // ============================================================ comandi da altri programmi

        async void OnRemote(RemoteCommand c)
        {
            _fromProgram.Value = true;   // AsyncLocal: vale solo dentro questo comando, non per i clic dell'utente intanto
            await OnRemoteCore(c);
        }

        async Task OnRemoteCore(RemoteCommand c)
        {
            if (c.FreqMHz > 0) { SetFreq(c.FreqMHz, c.Source); if (!c.Az.HasValue && c.Call == "" && c.Grid == "" && !c.Stop && !c.Park) return; }
            if (c.Sat != "") { _previSat = c.Sat; _previAos = c.Aos; }
            string what = c.Stop ? "STOP" : c.Park ? "park" : c.Sat != "" && !c.Az.HasValue ? $"{c.Sat} AOS {(c.Aos == true ? "sì" : c.Aos == false ? "no" : "?")}" : c.Az.HasValue ? $"az {c.Az.Value:0}°" + (c.El.HasValue ? $" el {c.El.Value:0}°" : "") : (c.Call + " " + c.Grid).Trim();
            lblRemote.Text = $"{DateTime.UtcNow:HH:mm:ss} {c.Source}: {what}";
            if (!Locator.TryParse(S.Locator, out var me)) return;

            // stazione scelta in un programma FT8: si mostra sempre; si gira solo se richiesto
            if (c.Call != "" || (c.Grid != "" && !c.Az.HasValue))
            {
                string grid = Locator.IsValid(c.Grid) ? c.Grid : null;
                if (grid == null && c.Call != "") { string path = S.Call3File; grid = await Task.Run(() => Call3.Lookup(path, c.Call, out _)); }
                if (grid == null) { lblRemote.Text += " · locatore sconosciuto"; return; }
                Locator.TryParse(grid, out var p);
                double az = Geo.Azimuth(me, p), km = Geo.DistKm(me, p);
                Map.Dx = p; Map.DxLabel = c.Call != "" ? c.Call : grid;
                SetPoint(p, az, km, c.Call, grid);
                lblRemote.Text += $" → {az:0.0}° {km:0.0} km";
                bool follow = c.Source == "PstRotator" || S.Udp.FollowStatusFiles;   // QRA da PstRotator-UDP: si gira sempre
                if (!S.Udp.FollowStatusFiles && c.Source != "PstRotator") lblRemote.Text += " · " + L.T("manuale (premi F o «FT8» per seguire)");
                // 1.0.4: solo sulle bande scelte
                if (follow && c.Source != "PstRotator" && !BandFollowed(c.Source, out string bnd))
                {
                    follow = false;
                    lblRemote.Text += " · " + L.F("banda {0} non seguita", bnd == "HF" ? "HF" : bnd + " MHz");
                }
                // 1.0.1: MSHV e NBMODES nei modi MS: si segue l'HOT A o B scelto, calcolato come in quei programmi
                if (S.Ms.ProgramHot is "A" or "B" && MsHot.IsHotProgram(c.Source) && MsHot.IsMsMode(c.Mode))
                {
                    string side = S.Ms.ProgramHot;
                    var h = MsHot.ProgramHot(az, km, side);
                    // 1.0.3 (IC8TEM 16/12/2026): se l'HOT scelto cade in un settore vietato e l'altro no, avviso e si va sull'altro
                    string alt = side == "A" ? "B" : "A";
                    var ha = MsHot.ProgramHot(az, km, alt);
                    if (Rot.BlockedGeo(h.Az) && !Rot.BlockedGeo(ha.Az))
                    {
                        string w = L.F("HOT {0} a {1}° è in un settore vietato: vado su HOT {2} a {3}°", side, U.F(h.Az, "0"), alt, U.F(ha.Az, "0"));
                        Log(w, true); lblRemote.Text += " · ⚠ " + w;
                        side = alt; h = ha;
                    }
                    Map.MsAz = h.Az;
                    lblRemote.Text += $" · HOT {side} {h.Az:0}°";
                    string other = side == "A" ? "HOT B" : "HOT A";
                    string note = MsHorizonNote(az, h.Az, MsHot.ProgramHotElevation(km, h.Delta, S.Ms), "HOT " + side, other);
                    if (note != "") { lblRemote.Text += note; Log(note.TrimStart(' ', '·'), true); }
                    if (S.Udp.AcceptRemote && follow && Rot.Connected)
                        GoTarget(h.Az, null, $"{c.Source} {Map.DxLabel} · HOT {side} {h.Az:0}° (δ {h.Delta:0.#}°, {L.T("diretto")} {az:0}°)");
                    return;
                }
                if (S.Udp.AcceptRemote && follow && Rot.Connected) GoStation(az, km, c.Source + " " + Map.DxLabel);
                return;
            }
            if (!S.Udp.AcceptRemote) { lblRemote.Text += " (ignorato: comandi non accettati)"; return; }
            if (c.Stop) { Rot.Stop(); Log("STOP da " + c.Source, true); return; }
            if (c.Park) { GoHeading(S.Rotor.ParkAz, null, "park da " + c.Source); return; }
            // PreviSat: con il satellite sotto l'orizzonte (AOS 0) non si insegue
            if (c.Source == "PreviSat" && c.Aos == false) { lblRemote.Text += " · " + L.T("satellite sotto l'orizzonte"); return; }
            // 0.7.6: con più rotori, N1MM dice quale (per nome) e Win-Test/AirScout il numero (00 = il primo)
            int? only = c.Rotor != "" ? Rot.FindByName(c.Rotor) : c.RotorNumber > 0 && c.RotorNumber <= Rot.Followers.Count ? c.RotorNumber : null;
            if (c.Rotor != "" && only == null) Log(L.F("{0}: rotore «{1}» sconosciuto, comando a: {2}", c.Source, c.Rotor, Rot.TargetName), false);
            if (c.Az.HasValue && only.HasValue)
            {
                int keep = S.RotorTarget; S.RotorTarget = only.Value;
                try { GoTarget(Geo.Norm360(c.Az.Value), c.El, c.Source + " → " + Rot.TargetName); } finally { S.RotorTarget = keep; }
                return;
            }
            if (c.Az.HasValue)
            {
                // flussi continui (AirScout, tracker): si muove solo oltre lo scarto d'inseguimento
                double az = Geo.Norm360(c.Az.Value);
                if (_lastRemoteAz.HasValue && Math.Abs(((az - _lastRemoteAz.Value + 540) % 360) - 180) < S.Rotor.TrackStepAz && !c.El.HasValue) return;
                _lastRemoteAz = az;
                GoTarget(az, c.El, c.Source);
            }
            else if (c.El.HasValue && Rot.HasElevation && Rot.GeoAz.HasValue) GoHeading(Rot.GeoAz.Value, c.El, c.Source);
        }

        // ============================================================ ogni secondo

        void Tick()
        {
            // 1.0.6: riaprendo YA-ROT già aperto, la nuova copia non parte e chiede a questa di farsi vedere
            try
            {
                string sig = Instance.ShowSignal(Instance.N);
                if (File.Exists(sig)) { File.Delete(sig); BringToFront(); }
                RemoteTick();
            }
            catch (Exception ex) { ErrorLog.Write("comando da riga di comando", ex); }
            var now = DateTime.UtcNow;
            if (!Locator.TryParse(S.Locator, out var me)) { lblStatus.Text = L.T("Imposta il tuo locatore in Impostazioni › Stazione"); return; }
            var sun = Sky.SunAt(now, me);
            var moon = Sky.MoonAt(now, me, S.HeightM);
            Map.Sun = sun; Map.MoonSky = moon;
            if (now.Second % 20 == 0 || !Map.SunSub.HasValue) { Map.SunSub = Sky.SubSolar(now); Map.MoonSub = Sky.SubLunar(now); }
            lblSky.Text = $"{L.T("Sole")} az {sun.Az:0}° el {sun.El:0}° · {L.T("Luna")} az {moon.Az:0}° el {moon.El:0}°";
            TrackTick(now, me);
            WindTick(now, me);
            if (S.Udp.StatusFilesEnabled) StatusFiles.Poll(S.Udp.StatusFiles.Concat(StatusFileWatcher.DefaultCandidates()));
            if (S.ModProp && (S.ShowKc2g || S.ShowAurora) && (now - _lastOverlay).TotalMinutes >= 15)
            {
                _lastOverlay = now;
                _ = Task.Run(async () =>
                {
                    if (S.ShowKc2g) await Kc2g.LoadAsync(Http, S.Kc2gMetric, CancellationToken.None);
                    if (S.ShowAurora) await Aurora.LoadAsync(Http, CancellationToken.None);
                    Dispatcher.UIThread.Post(() => { Map.Rebuild(); if (Kc2g.Status != "") Log(Kc2g.Status, false); if (Aurora.Status != "") Log(Aurora.Status, false); });
                });
            }
            // 0.7.6: quota delle scie dal radar di Collm, ogni ora (il grafico si aggiorna al minuto 10)
            if (S.Ms.Mode == "geometrico" && S.Ms.HeightFromCollm && (now - _lastCollm).TotalMinutes >= 60)
            {
                _lastCollm = now;
                _ = Task.Run(async () => { await CollmHeight.LoadAsync(Http, CancellationToken.None); Dispatcher.UIThread.Post(() => Log(CollmHeight.Status, false)); });
            }
            RelayTick(now);
            SafetyTick(now);
            _tray?.Update();
            UpdateTitles();
            UpdateAlert();
            Refreshed?.Invoke();
            string udp = Udp.Active.Count > 0 ? "UDP: " + string.Join(", ", Udp.Active) : "UDP spento";
            lblStatus.Text = $"{now:HH:mm:ss} UTC · {S.Locator} · {udp}" + (_log.Count > 0 ? " · " + _log[^1] : "");
            Map.Refresh();
        }

        public bool Quitting => _quit;
        /// <summary>1.1.4: «l'overlap mi confonde»: arco, scritte OVERLAP e colore arancio solo se scelti nelle impostazioni.</summary>
        public bool ShowOverlap => S.ShowOverlapArc;
        public bool OverlapShown => S.ShowOverlapArc && Rot.InOverlap;

        /// <summary>1.1.3: al primo avvio si chiede in quali bande girano i rotori (con le verticali sulle bande basse non serve girare).</summary>
        Control BandsAsk()
        {
            if (S.BandsAsked || Screenshots || TestMapSwitch || TestRealClicks || TestRotors) return null;
            var box = new Border { Background = Pal.B(Pal.A(40, Pal.Accent)), CornerRadius = new CornerRadius(8), Padding = new Thickness(8, 6) };
            var row = new WrapPanel { Children =
            {
                U.Pill("Scegli le bande", () => new BandsWindow(this).ShowDialog(this), true),
                U.Pill("Tutte le bande", () => { S.BandsAsked = true; S.Save(); BandsChanged(); }),
            } };
            foreach (var c in row.Children) c.Margin = new Thickness(0, 4, 4, 0);
            var t = U.Lbl("In quali bande devono girare i rotori? Sulle bande basse, con le verticali, è inutile girare la direttiva.", 11.5, true, Pal.Fore);
            t.TextWrapping = TextWrapping.Wrap;
            box.Child = new StackPanel { Children = { t, row } };
            return box;
        }

        public void BandsChanged() { BuildUi(); _strip?.Rebuild(); }
        public void Log(string s, bool status)
        {
            DiagLog.Write("registro", s);
            string line = $"{DateTime.UtcNow:HH:mm:ss} {s}";
            _log.Add(line); if (_log.Count > 500) _log.RemoveAt(0);
            if (status && lblStatus != null) lblStatus.Text = line;
            try { File.AppendAllText(Path.Combine(AppSettings.DataDir, "registro" + Instance.Suffix + ".txt"), line + "\n"); } catch { }
        }

        // ============================================================ immagini per README e wiki (--schermate)

        public static bool Screenshots;
        public static bool TestRealClicks;
        public static bool TestRotors;      // --prova-rotori: principale + rotore in più su due rotctld simulati  // --prova-clic: clic veri del mouse dalla CI (xdotool)
        public static bool TestMapSwitch;   // --prova-mappa: avvio normale con la striscia, poi clic su Mappa (prova automatica)

        DateTime _snapAt; byte[] _snap;
        /// <summary>0.7.6: la mappa azimutale come immagine per la pagina web (quadrata, centrata sulla stazione), al massimo ogni 2 s.</summary>
        byte[] MapSnapshot()
        {
            if (_snap != null && (DateTime.UtcNow - _snapAt).TotalSeconds < 2) return _snap;
            if (Map == null || Map.Bounds.Width < 50 || Map.Bounds.Height < 50) return null;
            var full = new PixelSize((int)Map.Bounds.Width, (int)Map.Bounds.Height);
            using var bmp = new Avalonia.Media.Imaging.RenderTargetBitmap(full, new Vector(96, 96));
            bmp.Render(Map);
            using var ms = new MemoryStream();
            bmp.Save(ms);
            // ritaglio quadrato al centro: il centro dell'immagine è la stazione, l'angolo dal centro è l'azimut
            using var src = new Avalonia.Media.Imaging.Bitmap(new MemoryStream(ms.ToArray()));
            int side = Math.Min(full.Width, full.Height);
            var crop = new Avalonia.Media.Imaging.CroppedBitmap(src, new PixelRect((full.Width - side) / 2, (full.Height - side) / 2, side, side));
            using var sq = new Avalonia.Media.Imaging.RenderTargetBitmap(new PixelSize(side, side), new Vector(96, 96));
            using (var ctx = sq.CreateDrawingContext()) ctx.DrawImage(crop, new Rect(0, 0, side, side));
            using var o = new MemoryStream(); sq.Save(o);
            _snapAt = DateTime.UtcNow; return _snap = o.ToArray();
        }

        static async Task Shot(Visual v, string dir, string name)
        {
            await Task.Delay(900);
            var ps = new PixelSize(Math.Max(1, (int)v.Bounds.Width), Math.Max(1, (int)v.Bounds.Height));
            using var bmp = new Avalonia.Media.Imaging.RenderTargetBitmap(ps, new Vector(96, 96));
            bmp.Render(v);
            bmp.Save(Path.Combine(dir, name + ".png"));
        }

        async Task TakeScreenshots()
        {
            string dir = Path.Combine(AppSettings.DataDir, "schermate");
            Directory.CreateDirectory(dir);
            try
            {
                Width = 1100; Height = 720;
                S.Locator = "JN70CN83CL"; S.FirstRunDone = true; S.Sectors = new List<Sector> { new Sector { From = 125, To = 150, Note = "esempio" } };
                if (S.Continental.HighDetail) await Data.LoadHighAsync(Http);
                Map.Rebuild();
                Map.AntennaAz = 40; Map.TargetAz = 40;
                txtSearch.Text = "JN61FW"; Search();
                await Shot(this, dir, "01-mappa-continentale");
                cbMode.SelectedItem = "Luna"; Tick();
                SetMode("mondiale"); Map.AntennaAz = 40;
                await Shot(this, dir, "02-mappa-mondiale-luna");
                cbMode.SelectedItem = "Satellite"; FillObjects(); _lastPassCalc = DateTime.MinValue; Tick();
                await Task.Delay(3000); Tick();
                await Shot(this, dir, "03-satellite");
                SetMode("continentale"); cbMode.SelectedItem = "Nessuno"; Tick();
                Map.Overlap = true; Map.AntennaAz = 60;
                await Shot(Map, dir, "04-overlap");
                Map.Overlap = false;
                // 1.2: mappa azimutale eccentrica, centro JO70CL83CL, lobo a 339°
                var oldR = S.Continental.RadiusKm; S.Continental.RadiusKm = 2500;
                S.EccCenter = "JO70CL83CL"; SetMode("eccentrica"); Map.AntennaAz = 339; Map.TargetAz = 339;
                await Shot(this, dir, "35-mappa-eccentrica");
                // 1.4: avviso di vento forte (dati di prova)
                try
                {
                    var wr = new WindReading { SpeedKmh = 68, GustKmh = 85, DirDeg = 240, When = DateTime.UtcNow };
                    var ww = new WindWindow(this, wr); ww.Show(); await Task.Delay(900);
                    await Shot(ww, dir, "36-vento-forte"); ww.Close();
                }
                catch (Exception ex) { ErrorLog.Write("schermata vento", ex); }
                S.Continental.RadiusKm = oldR; SetMode("continentale"); Map.AntennaAz = 40; Map.TargetAz = 40;
                var fr = new FirstRunWindow(S, Http);
                fr.Show(this);
                await Task.Delay(4000);   // lettura della quota del suolo
                await Shot(fr, dir, "05-primo-avvio");
                fr.Close();
                // relè: scheda d'esempio (non c'è, quindi resta «non raggiungibile»)
                S.ModRelays = true;
                string[] rn = { "Yagi 144", "Dipolo 20 m", "Verticale nord", "Verticale sud", "Blocco TX", "Preamp 144", "", "" };
                for (int i = 0; i < rn.Length; i++) S.Relay.Relays[i].Name = rn[i];
                S.Relay.Relays[0].Antenna = 0; S.Relay.Relays[1].Antenna = 1; S.Relay.Relays[2].Sector = "300-60"; S.Relay.Relays[3].Sector = "120-240";
                S.Relay.Relays[4].TxBlock = true; S.Relay.Relays[5].Bands = "144";
                var w = new SettingsWindow(S, Http, Rot, Hz, _log);
                w.Show(this);
                string[] names = { "stazione", "viste-moduli", "antenne", "zone", "rotore", "mappe", "limiti-orizzonte", "udp-ft8", "rele", "memorie", "dati" };
                for (int i = 0; i < names.Length; i++) { w.Tabs.SelectedIndex = i; await Shot(w, dir, $"{10 + i}-impostazioni-{names[i]}"); }
                w.Close();
                StartRelays(); BuildUi();
                if (Relays != null) { Relays.State[0] = true; Relays.State[2] = true; }
                UpdateRelayButtons();
                await Shot(this, dir, "07-rele-mappa");
                // aiuto e manuale PDF
                HelpWindow.Open(S, this, "Rele");
                await Task.Delay(800);
                var hw = Avalonia.Application.Current?.ApplicationLifetime is Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime lt ? lt.Windows.OfType<HelpWindow>().FirstOrDefault() : null;
                if (hw != null) { await Shot(hw, dir, "08-aiuto"); hw.Close(); }
                HelpPdf.Write(Path.Combine(dir, "YA-ROT-manuale.pdf"), HelpText.Load(L.Code));
                // beacon (elenco IARU scaricato da internet) e taratura guidata
                S.Memories = new List<Memory> { new Memory { Name = "Faito", Target = "95" }, new Memory { Name = "IK0ABC", Target = "JN61FW" } };
                try { await Beacons.UpdateAsync(Http, S.BeaconUrl); } catch (Exception ex) { File.AppendAllText(Path.Combine(dir, "beacon.txt"), ex.ToString()); Beacons.LoadLocal(); }
                BeaconWindow.Open(this);
                await Task.Delay(1500);
                var bw = (Avalonia.Application.Current?.ApplicationLifetime as Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime)?.Windows.OfType<BeaconWindow>().FirstOrDefault();
                if (bw != null) { await Shot(bw, dir, "21-beacon"); bw.Close(); }
                CalibrationWindow.Open(this);
                await Task.Delay(800);
                var cw = (Avalonia.Application.Current?.ApplicationLifetime as Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime)?.Windows.OfType<CalibrationWindow>().FirstOrDefault();
                if (cw != null) { await Shot(cw, dir, "22-taratura"); cw.Close(); }
                BuildUi();
                // strisce compatte, con un dipolo dei 20 m a 120° sullo stesso rotore
                S.Antennas.Add(new AntennaDef { Name = "Dipolo 20 m", Offset = 120, BeamWidth = 78, Bidirectional = true, Color = "#D97B00" });
                Map.AntennaAz = 40; Map.Refresh();
                await Shot(this, dir, "05b-due-antenne");
                foreach (var v in new[] { "orizzontale", "verticale" })
                {
                    S.View = v;
                    var st = new StripWindow(this);
                    st.Show();
                    await Task.Delay(1500);
                    if (Relays != null) { Relays.State[0] = true; Relays.State[2] = true; }
                    st.UpdateNow();
                    await Shot(st, dir, "06-striscia-" + v);
                    st.CloseForSwitch();
                }
                // 0.7.6: più rotori, meteor scatter e percorso lungo, tema notte, rosa grande, parametri Prosistel, pagina web
                S.Antennas.RemoveAll(a => a.Name == "Dipolo 20 m"); S.ActiveAntenna = 0;
                S.ModRelays = false; StopRelaysForShots();
                S.ExtraRotors = new List<ExtraRotor>
                {
                    new ExtraRotor { Name = "432", Color = "#E8A33D", Offset = 0, R = new RotorSettings { Type = "GS-232B", Network = true, Host = "192.168.1.50", TcpPort = 4001 } },
                    new ExtraRotor { Name = "HF", Color = "#D46BD9", Offset = 180, R = new RotorSettings { Type = "Prosistel", Port = "COM5" } },
                };
                S.MainRotorName = "144"; S.RotorTarget = -1;
                BuildUi(); Map.Rebuild();
                Rot.FakeAz = 40; UpdateRotor();
                Map.AntennaAz = 40; Map.TargetAz = 40;
                Map.Extra = new List<(string, double?, string)> { ("432", 40, "#E8A33D"), ("HF", 220, "#D46BD9") };
                Map.Refresh();
                await Shot(this, dir, "30-piu-rotori");
                // meteor scatter verso un corrispondente a circa 1100 km (JO40, Francoforte): punto caldo e percorso lungo
                Map.Extra = new List<(string, double?, string)>();
                S.Ms.Mode = "geometrico";
                txtSearch.Text = "JO40HD"; Search();
                if (_pt.HasValue && Locator.TryParse(S.Locator, out var meS))
                {
                    var h = MsHot.Adjust(S.Ms, _ptAz, _ptKm, meS.Lat, meS.Lon, new DateTime(2026, 12, 14, 3, 0, 0, DateTimeKind.Utc));
                    if (h.HasValue) { Map.MsAz = h.Value.Az; Map.AntennaAz = h.Value.Az; Map.TargetAz = h.Value.Az; }
                }
                Map.Refresh();
                await Shot(this, dir, "31-meteor-scatter");
                Map.MsAz = null;
                // tema notte
                ToggleNight(); await Task.Delay(500); Map.AntennaAz = 40; Map.Refresh();
                await Shot(this, dir, "32-tema-notte");
                ToggleNight(); await Task.Delay(300);
                // rosa grande a schermo intero
                BigRoseWindow.Open(this);
                await Task.Delay(1200);
                var br = (Avalonia.Application.Current?.ApplicationLifetime as Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime)?.Windows.OfType<BigRoseWindow>().FirstOrDefault();
                if (br != null) { await Shot(br, dir, "33-rosa-grande"); br.Close(); }
                // parametri del controllore Prosistel (valori d'esempio: in CI non c'è un controllore)
                var pw = ProsistelWindow.ForShot(this);
                pw.Show(this); pw.FillExample();
                await Task.Delay(800);
                await Shot(pw, dir, "34-parametri-prosistel"); pw.Close();
                // pagina web: la CI la fotografa con un browser alla misura di un telefono (Dati/schermate/web-pronta.txt)
                Web.Password = ""; Web.Start(8075, false);
                Map.AntennaAz = 40; Map.Refresh();
                File.WriteAllText(Path.Combine(dir, "web-pronta.txt"), "8075");
                for (int i = 0; i < 60 && !File.Exists(Path.Combine(dir, "web-fatta.txt")); i++) await Task.Delay(500);
                Web.StopServer();
                Rot.FakeAz = null;
                S.ExtraRotors = new List<ExtraRotor>(); S.Ms.Mode = ""; BuildUi();
                // prova del passaggio striscia → mappa (segnalato da un utente: il programma si chiudeva)
                S.View = "orizzontale"; ShowStrip(); await Task.Delay(1500);
                _strip?.UpdateNow();
                ShowMapWindow(false); await Task.Delay(2500);
                await Shot(this, dir, "09-da-striscia-a-mappa");
            }
            catch (Exception ex) { File.WriteAllText(Path.Combine(dir, "errore.txt"), ex.ToString()); }
            (Avalonia.Application.Current?.ApplicationLifetime as Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime)?.Shutdown();
        }

        // ============================================================ impostazioni

        public async void OpenSettings()
        {
            DiagLog.Write("impostazioni", "finestra aperta");
            var w = new SettingsWindow(S, Http, Rot, Hz, _log);
            var owner = IsVisible ? this : (Window)_strip ?? this;
            await w.ShowDialog(owner);
            owner.IsEnabled = true;
            if (w.RedoFirstRun)
            {
                var fr = new FirstRunWindow(S, Http);
                await fr.ShowDialog(owner);
                owner.IsEnabled = true;
                if (!fr.Done) return;
                DiagLog.Write("impostazioni", "prima configurazione rifatta");
            }
            else if (!w.Saved) return;
            S.Save();
            DiagLog.Write("impostazioni", $"salvate · vista {S.View} · rotore {S.Rotor.Type} {S.Rotor.Port} {S.Rotor.Baud} · locatore {S.Locator} · lingua {S.Language} · tema {S.Schema} · relè {S.ModRelays} · aggiornamento {S.AutoUpdate}");
            if (w.Horizon != null) Hz = w.Horizon;
            Pal.Load(S.Schema);
            bool wasConnected = Rot.Connected;
            if ((w.RotorChanged || w.RedoFirstRun) && wasConnected) { Rot.Disconnect(); Rot.Connect(); }
            else if (w.RedoFirstRun && S.AutoConnect) Rot.Connect();
            Udp.Stop();
            if (S.ModUdp) Udp.Start(S.Udp);
            StartRotctld();
            if (Udp.Errors.Count > 0) Alert("UDP: " + string.Join("; ", Udp.Errors));
            StartRelays();
            BuildUi();
            StartTray();
            // 1.0.2: «solo il fascione» chiude la mappa; altrimenti la mappa c'è sempre e la fascia a lato secondo la vista
            if (S.View == "orizzontale" || S.View == "verticale")
            {
                if (_strip == null || _strip.Side || _strip.IsVertical != (S.View == "verticale")) ShowStrip(); else Hide();
            }
            else
            {
                ShowMapWindow(true);
                S.SideStripOff = false;
                if (S.SideStrip != "") ShowSideStrip();
                else if (_strip != null) { var st = _strip; _strip = null; try { st.CloseForSwitch(); } catch { } }
            }
            Map.Hz = Hz;
            Map.Rebuild();
            if (S.Map.HighDetail && !Data.High.Loaded) _ = Data.LoadHighAsync(Http);
            if (S.ModSatellites) _ = Sats.LoadAsync(Http, S.TleUrl, S.TleMaxAgeH, false);
        }
    }
}
