// YA-ROT - il rotore in un thread a parte: comandi in coda, lettura periodica della posizione, escursione e overlap,
// settori vietati. Le coordinate "rotore" possono andare oltre 0-360 (overlap); quelle "geografiche" sono sempre 0-360.
using System.Collections.Concurrent;

namespace YaRot
{
    public sealed class RotorController : IDisposable
    {
        readonly AppSettings _s;
        Rotor _r;
        Thread _t;
        volatile bool _run;
        readonly BlockingCollection<Action> _q = new BlockingCollection<Action>();

        public bool Connected { get; private set; }
        /// <summary>1.0.2: il collegamento è acceso (anche se il rotore è spento e YA-ROT lo aspetta riprovando).</summary>
        public bool Active => _run;
        /// <summary>1.0.2: porta aperta ma il controllore non risponde (spento, cavo staccato).</summary>
        public bool Silent { get; private set; }
        bool _needParams;
        public string Error { get; private set; } = "";
        public string RotorName => _r?.Name ?? "";
        /// <summary>Posizione letta in coordinate del rotore (può essere oltre 360 o sotto 0).</summary>
        public double? RotorAz { get; private set; }
        public double? El { get; private set; }
        /// <summary>Ultimo azimut comandato (coordinate del rotore): per i rotori che non leggono la posizione.</summary>
        public double? CommandedRotorAz { get; private set; }
        public double? CommandedEl { get; private set; }
        public bool CanRead => _r?.CanRead ?? false;
        public bool HasElevation => _r?.HasElevation ?? RS.HasElevation;
        public DateTime LastRead { get; private set; }

        public event Action Changed;
        /// <summary>0.7.6: allarme di sicurezza (rotore fermo, rotazione troppo lunga): il rotore è già stato fermato.</summary>
        public event Action<string> Alarm;

        // 0.7.6: sorveglianza della rotazione e contatori
        DateTime _moveStart, _lastProgress;
        double? _progressAz, _lastCountAz;
        DateTime _lastCount;
        bool _watch;
        public event Action<string> Trace;

        public RotorController(AppSettings s) { _s = s; }

        // ------------------------------------------------------------ 0.7.6: più rotori su più porte, mossi insieme
        // Il rotore principale ha fino a 3 «seguaci» (Impostazioni › Rotore › Altri rotori): ognuno con la sua porta, il suo
        // protocollo, la sua escursione e il suo offset. Ogni comando (punta, STOP, collega/scollega) va a tutti insieme.

        readonly RotorSettings _own;
        public RotorSettings RS => _own ?? _s.Rotor;
        public string Label { get; private set; } = "";
        public string Color { get; private set; } = "";
        public int Index { get; private set; }
        public readonly List<RotorController> Followers = new List<RotorController>();
        public const int MaxFollowers = 3;
        // 1.1.3: bande dei rotori. CurrentBand = banda della radio (null = sconosciuta); ManualCommand = comando dato a mano
        // (quelli a mano girano sempre). Sulle bande non scelte i comandi automatici non muovono quel rotore.
        public string CurrentBand;
        public bool ManualCommand;
        /// <summary>Rotori lasciati fermi dall'ultimo comando perché non sono della banda in uso.</summary>
        public readonly List<string> BandSkipped = new List<string>();

        RotorController(AppSettings s, ExtraRotor x, int index) { _s = s; _own = x.R; Label = x.Name; Color = x.Color; Index = index; Offset = x.Offset; }
        public double Offset { get; private set; }
        public double AzOffsetForJson => RS.AzOffset;

        /// <summary>
        /// Quale rotore riceve i comandi di puntamento: -1 tutti insieme (ognuno con il suo scostamento), 0 solo il principale,
        /// 1…3 solo quel rotore in più. Così i rotori possono puntare direzioni diverse. Lo STOP va sempre a tutti.
        /// </summary>
        public int Target
        {
            get => Math.Clamp(_s.RotorTarget, -1, Followers.Count);
            set { _s.RotorTarget = value; Changed?.Invoke(); }
        }
        public string TargetName => Target < 0 ? L.T("tutti") : Target == 0 ? MainName : Followers[Target - 1].Label;
        public string MainName => string.IsNullOrWhiteSpace(_s.MainRotorName) ? "R1" : _s.MainRotorName;

        /// <summary>Sceglie il rotore da un nome (N1MM &lt;rotor&gt;): restituisce l'indice o null se il nome non c'è.</summary>
        public int? FindByName(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return null;
            if (name.Trim().Equals(MainName, StringComparison.OrdinalIgnoreCase)) return 0;
            for (int i = 0; i < Followers.Count; i++) if (Followers[i].Label.Equals(name.Trim(), StringComparison.OrdinalIgnoreCase)) return i + 1;
            return null;
        }

        /// <summary>Riga di stato dei rotori in più: «R2 123° · R3 scollegato».</summary>
        public string FollowersText => string.Join(" · ", Followers.Select(f => f.Label + " " + (f.Connected ? (f.GeoAz.HasValue ? $"{f.GeoAz.Value:0}°" : "--°") + (f.Error != "" ? " ⚠ " + f.Error : "") : L.T("scollegato") + (f.Error != "" ? " (" + f.Error + ")" : ""))));

        /// <summary>Ricrea i rotori in più dalle impostazioni (scollegando quelli vecchi).</summary>
        public void SyncFollowers()
        {
            foreach (var f in Followers) { try { f.Dispose(); } catch { } }
            Followers.Clear();
            int i = 1;
            foreach (var x in _s.ExtraRotors.Where(x => x.Enabled).Take(MaxFollowers))
            {
                var f = new RotorController(_s, x, i++);
                if (f.Label == "") f.Label = "R" + (f.Index + 1);
                f.Changed += () => Changed?.Invoke();
                f.Alarm += a => Alarm?.Invoke(a);
                var lbl = f.Label;
                f.Trace += t => Trace?.Invoke("[" + lbl + "] " + t);
                Followers.Add(f);
            }
        }

        // ------------------------------------------------------------ escursione

        public (double minAz, double maxAz, double minEl, double maxEl) Range
        {
            get
            {
                var rs = RS;
                if (!rs.RangeAuto) return (rs.MinAz, rs.MaxAz, rs.MinEl, rs.MaxEl);
                var r = _r?.Range ?? Rotor.Create(rs).Range;
                return (r.Item1, r.Item2, Math.Max(r.Item3, rs.MinEl), Math.Min(r.Item4, rs.MaxEl));
            }
        }

        /// <summary>Azimut geografico (0-360) attuale: letto, o l'ultimo comandato se il rotore non legge.</summary>
        /// <summary>Solo per le schermate del wiki: azimut d'esempio quando non c'è un rotore collegato.</summary>
        public double? FakeAz;

        public double? GeoAz
        {
            get
            {
                if (FakeAz.HasValue && !Connected) return FakeAz;
                double? r = RotorAz ?? (CanRead ? null : CommandedRotorAz);
                return r.HasValue ? Geo.Norm360(r.Value + RS.AzOffset) : null;
            }
        }

        /// <summary>
        /// 1.0.1: fine corsa e zona di overlap in gradi geografici, per disegnarli sulla mappa e sulle rose: l'overlap parte
        /// dal primo fine corsa (inizio escursione) in senso orario e dura (escursione − 360°); il secondo fine corsa è alla
        /// fine dell'arco. Prosistel (1.1.4): l'arco è simmetrico rispetto al polo del passaggio.
        /// </summary>
        public (double Stop, double OverlapSpan) StopAndOverlap
        {
            get
            {
                var (min, max, _, _) = Range;
                double span = max - min;
                double stop = RS.NorthPassing && span <= 360.5 ? 180 : min;
                return (Geo.Norm360(stop + RS.AzOffset), Math.Max(0, span - 360));
            }
        }

        /// <summary>Il rotore è nella zona di sovrapposizione (oltre 360° o sotto 0°).</summary>
        public bool InOverlap
        {
            get
            {
                double? r = RotorAz ?? (CanRead ? null : CommandedRotorAz);
                if (!r.HasValue) return false;
                var (min, max, _, _) = Range;
                if (max - min <= 360.5) return false;                  // un giro solo: niente overlap
                double start = RS.NorthPassing ? 180 : 0;             // 1.0.1: «nord passante» = giro da Sud a Sud, overlap a Sud
                // 1.2.3: Prosistel (overlap simmetrico rispetto al polo del passaggio, 1.1.4): la zona doppia è pole ± ov/2
                if (RS.Type.StartsWith("Prosistel") && RS.ProsistelOverlap > 0)
                {
                    double h = RS.ProsistelOverlap / 2.0, d = r.Value - start;
                    return d < h - 0.5 || d > 360 - h + 0.5;
                }
                return r.Value > start + 360.5 || r.Value < start - 0.5;
            }
        }

        /// <summary>
        /// Prosistel con overlap: il controllore dice sempre 0…359; YA-ROT ricostruisce il giro dalle letture successive
        /// (passando per lo 0 verso destra si entra nell'overlap, 360…360+overlap). Al collegamento si parte dal primo giro.
        /// </summary>
        double Unwrap(double raw)
        {
            int ov = RS.ProsistelOverlap;
            if (!RS.Type.StartsWith("Prosistel") || ov <= 0 || raw < 0 || raw > 360.5) return raw;
            // 1.0.1: sud-stop («nord passante»): il primo giro va da 180 a 540 passando per il Nord; l'overlap è 540…540+ov, a Sud
            // 1.1.4: overlap simmetrico rispetto al polo del passaggio: escursione pole−ov/2 … pole+360+ov/2
            double start = RS.NorthPassing ? 180 : 0, h = ov / 2.0;
            // 1.2.2 (log di IZ7NLJ 29/12/2026): al collegamento una lettura nella zona di overlap (153° con un sud-stop da 140°)
            // valeva sempre il secondo giro (513°) e «Ruota 138,7°» chiedeva conferma per 374°: il primo giro parte da pole−ov/2
            double first = raw < start - h ? raw + 360 : raw;
            if (!RotorAz.HasValue) return first;
            double prev = RotorAz.Value, d = ((raw - Geo.Norm360(prev)) % 360 + 540) % 360 - 180;   // passo più breve
            double u = prev + d;
            if (u < start - h - 2 || u > start + 360 + h + 2) u = first;   // fuori escursione: la lettura del controllore ha ragione
            return u;
        }

        /// <summary>
        /// 1.2.2: gradi che il rotore principale gira per andare all'azimut geografico. Col Prosistel il giro lo sceglie il
        /// controllore dentro i suoi limiti: si prende il più breve tra quelli possibili, perché la posizione dentro la zona di
        /// overlap può valere due giri.
        /// </summary>
        public double? TurnTo(double geoTarget)
        {
            if (!RotorAz.HasValue || !(Plan(geoTarget, out _) is double plan)) return null;
            double cur = RotorAz.Value;
            if (!RS.Type.StartsWith("Prosistel")) return Math.Abs(plan - cur);
            var (min, max, _, _) = Range;
            double best = double.MaxValue;
            for (int k = -2; k <= 2; k++)
            {
                double c = plan + 360 * k;
                if (c < min - 0.5 || c > max + 0.5) continue;
                foreach (double p in new[] { cur, cur + 360, cur - 360 })
                    if (p >= min - 0.5 && p <= max + 0.5) best = Math.Min(best, Math.Abs(c - p));
            }
            return best == double.MaxValue ? Math.Abs(plan - cur) : best;
        }

        public bool BlockedGeo(double geoAz) => _s.Sectors.Any(x => x.Contains(geoAz));

        /// <summary>
        /// Sceglie l'angolo da comandare al rotore per l'azimut geografico voluto: tra le soluzioni dentro l'escursione
        /// (az, az±360…) quella più vicina alla posizione attuale che non attraversa un settore vietato.
        /// </summary>
        public double? Plan(double geoTarget, out string why)
        {
            why = "";
            geoTarget = Geo.Norm360(geoTarget);
            if (BlockedGeo(geoTarget)) { why = L.F("{0:0}° è dentro un settore vietato", geoTarget); return null; }
            // 1.0.2 (IC8TEM 15/12/2026): con il Prosistel decide sempre il controllore: YA-ROT manda 0…359 e il giro lo sceglie
            // lui dentro i suoi limiti; YA-ROT non calcola il tragitto (i settori vietati valgono per la direzione da puntare)
            if (RS.Type.StartsWith("Prosistel")) return Geo.Norm360(geoTarget - RS.AzOffset);
            var (min, max, _, _) = Range;
            double off = RS.AzOffset;
            double baseRot = geoTarget - off;                      // in coordinate del rotore
            double cur = RotorAz ?? CommandedRotorAz ?? (RS.ParkAz - off);
            // 1.0.2 (IC8TEM 15/12/2026): la posizione di partenza va portata dentro l'escursione del rotore. Con un Prosistel
            // «nord passante» (giro 180…540 più l'overlap a Sud) una posizione ignota valeva 0 (park) e il tragitto da 0 a
            // 300° risultava passare per il Sud: i settori vietati a Sud bloccavano anche i giri che passano per il Nord
            while (cur < min - 0.5) cur += 360;
            while (cur > max + 0.5) cur -= 360;
            var cand = new List<double>();
            for (int k = -2; k <= 2; k++)
            {
                double c = baseRot + 360 * k;
                if (c >= min - 0.01 && c <= max + 0.01) cand.Add(Math.Max(min, Math.Min(max, c)));
            }
            if (!RS.UseOverlap)
            {
                double st0 = RS.NorthPassing ? 180 : 0;
                var plain = cand.Where(c => c >= st0 && c < st0 + 360).ToList();
                if (plain.Count > 0) cand = plain;
            }
            // rotore «nord passante» (fine corsa a Sud) con escursione di un giro: il percorso va da 180° a 540° passando per il Nord;
            // al controllore si manda sempre l'angolo 0…360, è lui che gira dal lato giusto
            if (RS.NorthPassing && max - min <= 360.5)
            {
                double U(double x) { x = Geo.Norm360(x); return x < 180 ? x + 360 : x; }
                double tgt = Geo.Norm360(baseRot), from = U(cur), to = U(tgt);
                if (CrossesSector(from, to, off)) { why = L.F("per arrivare a {0:0}° l'antenna dovrebbe passare in un settore vietato", geoTarget) + " (" + L.T("nord passante") + ")"; return null; }
                return tgt;
            }
            if (cand.Count == 0) { why = L.F("{0:0}° è fuori dall'escursione del rotore ({1:0}…{2:0}°)", geoTarget, min, max); return null; }
            var ok = cand.Where(c => !CrossesSector(cur, c, off)).OrderBy(c => Math.Abs(c - cur)).ToList();
            if (ok.Count == 0) { why = L.F("per arrivare a {0:0}° l'antenna dovrebbe passare in un settore vietato", geoTarget); return null; }
            return ok[0];
        }

        bool CrossesSector(double fromRot, double toRot, double off)
        {
            if (_s.Sectors.Count == 0) return false;
            double a = Math.Min(fromRot, toRot), b = Math.Max(fromRot, toRot);
            for (double x = a; x <= b; x += 1) if (BlockedGeo(Geo.Norm360(x + off))) return true;
            return BlockedGeo(Geo.Norm360(b + off));
        }

        // ------------------------------------------------------------ collegamento

        public void Connect()
        {
            Disconnect();
            if (_own == null) { SyncFollowers(); foreach (var f in Followers) f.Connect(); }
            _run = true;
            _t = new Thread(Loop) { IsBackground = true, Name = _own == null ? "rotore" : "rotore " + Label };
            _t.Start();
        }

        public void Disconnect()
        {
            if (_own == null) foreach (var f in Followers) { try { f.Disconnect(); } catch { } }
            _run = false;
            try { _t?.Join(3000); } catch { }
            _t = null;
            try { _r?.Dispose(); } catch { }
            _r = null;
            if (Connected) { Connected = false; RotorAz = null; El = null; Changed?.Invoke(); }
        }

        void Loop()
        {
            // 1.0.2 (IC8TEM 15/12/2026): con il rotore spento (o l'adattatore USB alimentato dal controllore staccato) la porta
            // non si apre: invece di arrendersi, YA-ROT riprova ogni 10 s finché non lo colleghi o premi Scollega
            int tries = 0;
            while (_run)
            {
                try
                {
                    _r = Rotor.Create(RS);
                    _r.Trace = t => Trace?.Invoke(t);
                    _r.Open();
                    break;
                }
                catch (Exception ex)
                {
                    try { _r?.Dispose(); } catch { }
                    _r = null; Connected = false;
                    Error = ex.Message + " · " + L.T("riprovo tra 10 s");
                    if (tries++ == 0) Trace?.Invoke("rotore non raggiungibile (" + ex.Message + "): riprovo ogni 10 s");
                    Changed?.Invoke();
                    for (int i = 0; i < 50 && _run; i++) Thread.Sleep(200);
                }
            }
            if (!_run) { try { _r?.Dispose(); } catch { } _r = null; return; }
            try
            {
                Connected = true; Error = ""; Silent = false;
                Trace?.Invoke("collegato: " + _r.Name);
                ApplyProsistel();
                // 1.0.2: controllore Prosistel spento al collegamento: i parametri si leggono appena risponde
                _needParams = _r is ProsistelRotor pz && pz.DetectedOverlap == null;
                Changed?.Invoke();
            }
            catch (Exception ex)
            {
                Error = ex.Message; Connected = false;
                try { _r?.Dispose(); } catch { }
                _r = null;
                Changed?.Invoke();
                return;
            }
            LoopRun();
        }

        /// <summary>Prosistel: overlap e lato del fine corsa letti dal controllore (comando L), anche quando si riaccende.</summary>
        void ApplyProsistel()
        {
            {
                // 0.7.6: Prosistel: overlap e lato del fine corsa letti dal controllore (comando L)
                if (_r is ProsistelRotor pr)
                {
                    if (pr.DetectedOverlap is int ov && RS.ProsistelOverlap != ov)
                    {
                        // 1.0.2: decide sempre il controllore (scelta di IC8TEM)
                        Trace?.Invoke($"overlap letto dal controllore: {ov}° (escursione {360 + ov}°)" + (RS.ProsistelOverlap != 0 ? $", al posto di {RS.ProsistelOverlap}° delle impostazioni" : ""));
                        RS.ProsistelOverlap = ov;
                    }
                    // sud-stop Prosistel = fine corsa a Sud = «nord passante» in YA-ROT (conta solo con escursione di un giro)
                    // 1.0.1: conta anche con l'overlap (sud-stop = overlap a Sud): vale quello che dice il controllore
                    if (pr.DetectedNorthStop is bool ns && ns == RS.NorthPassing)
                    {
                        RS.NorthPassing = !ns; RotorAz = null;
                        Trace?.Invoke(ns ? "il controllore è in nord-stop (fine corsa a Nord, overlap a Nord): impostato «Sud passante»" : "il controllore è in sud-stop (fine corsa a Sud, overlap a Sud): impostato «Nord passante»");
                    }
                }
            }
        }

        void LoopRun()
        {
            var next = DateTime.UtcNow;
            int fails = 0;
            while (_run)
            {
                try
                {
                    if (_q.TryTake(out var cmd, 50)) { cmd(); continue; }
                    if (DateTime.UtcNow < next) continue;
                    next = DateTime.UtcNow.AddMilliseconds(Math.Max(200, RS.PollMs));
                    if (!_r.CanRead) continue;
                    var p = _r.Read();
                    if (p.HasValue)
                    {
                        // 1.0.2: il controllore era spento e ora risponde: si rileggono i suoi parametri (overlap, fine corsa)
                        if (Silent) { Trace?.Invoke("il controllore risponde di nuovo"); Silent = false; }
                        if (_needParams && _r is ProsistelRotor p2)
                        {
                            _needParams = false;
                            p2.Reload(); ApplyProsistel();
                            p = _r.Read(); if (!p.HasValue) continue;
                        }
                        RotorAz = Unwrap(p.Value.Az); El = p.Value.El; LastRead = DateTime.UtcNow; fails = 0;
                        if (Error != "") Error = "";
                        Watch();
                        Ramp();
                        Changed?.Invoke();
                    }
                    else if (++fails >= 3)
                    {
                        if (!Silent) Trace?.Invoke("il controllore non risponde: è acceso? YA-ROT continua a interrogarlo");
                        Silent = true; RotorAz = null;
                        Error = L.T("il controllore non risponde") + " · " + L.T("acceso?"); Changed?.Invoke();
                    }
                }
                catch (Exception ex)
                {
                    Error = ex.Message; Changed?.Invoke();
                    Trace?.Invoke("errore: " + ex.Message);
                    Thread.Sleep(500);
                }
            }
        }

        void Enqueue(Action a) { if (Connected) _q.Add(a); }

        /// <summary>0.7.6: esegue un'operazione sul protocollo Prosistel nel thread del rotore (niente letture in mezzo).</summary>
        public Task<T> OnProsistel<T>(Func<ProsistelRotor, T> f)
        {
            var tcs = new TaskCompletionSource<T>();
            if (!Connected || _r is not ProsistelRotor) { tcs.SetException(new IOException(L.T("serve un rotore Prosistel collegato"))); return tcs.Task; }
            _q.Add(() => { try { tcs.SetResult(f((ProsistelRotor)_r)); } catch (Exception ex) { tcs.SetException(ex); } });
            return tcs.Task;
        }
        public bool IsProsistel => _r is ProsistelRotor;
        /// <summary>1.2.3: stato «sta girando» letto dal controllore (Prosistel: B = gira, R = fermo); null se il rotore non lo dice.</summary>
        public bool? ControllerBusy => _r is ProsistelRotor p ? p.Busy : null;

        /// <summary>
        /// Sorveglianza dopo ogni lettura: contatori (secondi e gradi di rotazione) e sicurezza: se la posizione non cambia
        /// per SafetyStallSec secondi o la rotazione dura più di SafetyMaxSec senza arrivare, STOP e allarme.
        /// </summary>
        double? _spAz; DateTime _spT;
        /// <summary>0.7.6: velocità misurata (°/s, media mobile) e secondi stimati all'arrivo; null da fermo.</summary>
        public double? Speed { get; private set; }
        /// <summary>
        /// 1.0.2: gradi che mancano alla direzione comandata. Con il Prosistel si comanda 0…359 e il giro lo sceglie il
        /// controllore, quindi la distanza si misura sul cerchio; con gli altri rotori sulla scala del rotore.
        /// </summary>
        public double? ToGo => RotorAz.HasValue && CommandedRotorAz.HasValue
            ? (RS.Type.StartsWith("Prosistel") ? Math.Abs(((RotorAz.Value - CommandedRotorAz.Value) % 360 + 540) % 360 - 180) : Math.Abs(CommandedRotorAz.Value - RotorAz.Value))
            : null;

        public double? Eta => Speed is > 0.2 && ToGo is double g && g > 2.5 ? g / Speed.Value : null;

        // ------------------------------------------------------------ 1.1: rampa a tratti
        // partenza 1 (tempo, %) → partenza 2 (tempo, %) → scorrimento al 100% → arrivo 2 (%) → arrivo 1 (%) → stop.
        // I tempi d'arrivo si misurano con la velocità al 100% (misurata e ricordata): «mancano 2 s di giro a tutta velocità».
        DateTime _rampStart; int _rampPct = -1;
        public bool RampActive => RS.RampOn && _r != null && _r.CanSpeed;
        /// <summary>Percentuale di velocità in uso nella rampa (null = rampa spenta o non supportata).</summary>
        public int? RampPct => RampActive && _rampPct > 0 ? _rampPct : null;

        void RampBegin()
        {
            if (!RampActive) return;
            int p = (int)Math.Clamp(RS.RampS1Sec > 0 ? RS.RampS1Pct : RS.RampS2Sec > 0 ? RS.RampS2Pct : 100, 1, 100);
            var got = _r.SetSpeed(p);
            _rampPct = got ?? -1;
            if (got.HasValue) Trace?.Invoke(L.F("rampa: partenza al {0}%", got.Value));
        }

        void Ramp()
        {
            if (!RampActive || !_watch || ToGo is not double togo) return;
            double el = (DateTime.UtcNow - _rampStart).TotalSeconds;
            double start = el < RS.RampS1Sec ? RS.RampS1Pct : el < RS.RampS1Sec + RS.RampS2Sec ? RS.RampS2Pct : 100;
            if (_rampPct == 100 && Speed is double v && v > 0.3) RS.RampCruiseDps = RS.RampCruiseDps > 0 ? RS.RampCruiseDps * 0.8 + v * 0.2 : v;
            double cruise = RS.RampCruiseDps > 0.3 ? RS.RampCruiseDps : 4;   // finché non è misurata: 4 °/s
            double rem = togo / cruise;
            double arrive = rem <= RS.RampE1Sec ? RS.RampE1Pct : rem <= RS.RampE1Sec + RS.RampE2Sec ? RS.RampE2Pct : 100;
            int want = (int)Math.Clamp(Math.Min(start, arrive), 1, 100);
            if (want == _rampPct) return;
            var got = _r.SetSpeed(want);
            if (got.HasValue && got.Value != _rampPct) { _rampPct = got.Value; Trace?.Invoke(L.F("rampa: velocità {0}%", got.Value)); }
        }

        int _retries;   // 1.4: comandi ripetuti dopo uno stallo

        void Watch()
        {
            var now = DateTime.UtcNow;
            if (RotorAz.HasValue && _spAz.HasValue && (now - _spT).TotalSeconds > 0.2)
            {
                double v = Math.Abs(RotorAz.Value - _spAz.Value) / (now - _spT).TotalSeconds;
                Speed = v < 0.15 ? null : Speed.HasValue ? Speed.Value * 0.6 + v * 0.4 : v;
            }
            _spAz = RotorAz; _spT = now;
            if (_own == null && RotorAz.HasValue && _lastCountAz.HasValue)
            {
                double d = Math.Abs(RotorAz.Value - _lastCountAz.Value);
                if (d > 0.4 && d < 90) { _s.StatDegrees += d; _s.StatSeconds += Math.Min(5, (now - _lastCount).TotalSeconds); }
            }
            _lastCountAz = RotorAz; _lastCount = now;
            if (!_watch || !RotorAz.HasValue || !CommandedRotorAz.HasValue) return;
            if (ToGo <= 2.5) { _watch = false; return; }   // arrivato
            if (!_progressAz.HasValue || Math.Abs(RotorAz.Value - _progressAz.Value) >= 1) { _progressAz = RotorAz; _lastProgress = now; }
            string why = "";
            bool stalled = _s.SafetyStallSec > 0 && (now - _lastProgress).TotalSeconds >= _s.SafetyStallSec;
            // 1.4: fermo a pochi gradi dal bersaglio (il controllore ha la sua tolleranza): arrivato, senza allarme
            if (stalled && ToGo <= 5) { _watch = false; return; }
            // 1.4 (idea da SM5TOG, WRC rotor control): fermo lontano dal bersaglio o andato oltre → si rimanda il comando,
            // fino a SafetyRetries volte, prima dello STOP di sicurezza
            if (stalled && _retries < _s.SafetyRetries && CommandedRotorAz.HasValue)
            {
                _retries++; _lastProgress = now; _progressAz = RotorAz;
                double ra = CommandedRotorAz.Value; double? re = CommandedEl; int n = _retries;
                Enqueue(() => { _r.Set(ra, re); Trace?.Invoke(L.F("fermo a {0}° dal bersaglio: ripeto il comando ({1}/{2})", (ToGo ?? 0).ToString("0"), n, _s.SafetyRetries)); });
                return;
            }
            if (stalled)
                why = L.F("{0}: la posizione non cambia da {1} s dopo il comando (rotore bloccato, fine corsa, encoder o cavo?)", Label == "" ? MainName : Label, _s.SafetyStallSec);
            else if (_s.SafetyMaxSec > 0 && (now - _moveStart).TotalSeconds >= _s.SafetyMaxSec)
                why = L.F("{0}: la rotazione dura da più di {1} s senza arrivare", Label == "" ? MainName : Label, _s.SafetyMaxSec);
            if (why == "") return;
            _watch = false;
            try { _r.Stop(); } catch { }
            CommandedRotorAz = RotorAz;
            Error = L.T("fermato per sicurezza");
            Trace?.Invoke("STOP di sicurezza: " + why);
            Alarm?.Invoke(why);
        }

        /// <summary>Gira verso un azimut geografico (ed elevazione, se il rotore ce l'ha). Restituisce il motivo se non si può.</summary>
        public string GoTo(double geoAz, double? el = null) => GoTo(geoAz, el, _own == null ? Target : 0);

        /// <summary>Punta il rotore scelto (target come <see cref="Target"/>).</summary>
        public string GoTo(double geoAz, double? el, int target)
        {
            bool gate = _own == null && !ManualCommand && CurrentBand != null;
            if (_own == null) BandSkipped.Clear();
            if (_own == null && target != 0)
            {
                // rotori in più: tutti insieme (con il loro scostamento) o uno solo; un loro errore va nel registro
                for (int i = 0; i < Followers.Count; i++)
                {
                    var f = Followers[i];
                    if (target > 0 && target != i + 1) continue;
                    if (gate && !Bands.Allows(f.RS, CurrentBand)) { BandSkipped.Add(f.Label); continue; }
                    if (!f.Connected) { if (target > 0) return f.Label + ": " + L.T("rotore non collegato"); continue; }
                    var fw = f.GoTo(Geo.Norm360(geoAz + (target < 0 ? f.Offset : 0)), el, 0);
                    if (fw != "") { if (target > 0) return f.Label + ": " + fw; Trace?.Invoke("[" + f.Label + "] " + fw); }
                }
                if (target > 0) { Changed?.Invoke(); return ""; }
            }
            if (gate && !Bands.Allows(RS, CurrentBand)) { BandSkipped.Add(MainName); return ""; }
            if (!Connected) return L.T("rotore non collegato");
            double? rot = Plan(geoAz, out string why);
            if (rot == null) return why;
            var (_, _, minEl, maxEl) = Range;
            double? e = HasElevation && el.HasValue ? Math.Max(minEl, Math.Min(maxEl, el.Value)) : null;
            // 1.0.2 (IC8TEM 15/12/2026): se il rotore sta ancora girando verso il comando precedente, prima lo STOP, poi
            // (fermo davvero, dopo il ritardo d'inversione) il comando nuovo; se intanto ne arriva un altro vale l'ultimo
            bool moving = _watch || (_r is ProsistelRotor bp && bp.Busy == true);
            CommandedRotorAz = rot; CommandedEl = e;
            _watch = CanRead; _moveStart = _lastProgress = DateTime.UtcNow; _progressAz = RotorAz; _retries = 0;
            int seq = Interlocked.Increment(ref _cmdSeq);
            Enqueue(() =>
            {
                if (seq != _cmdSeq) return;                         // superato da un comando più recente
                if (moving && CanRead)
                {
                    _r.Stop(); Trace?.Invoke("STOP prima del nuovo comando");
                    WaitStill(seq);
                    if (seq != _cmdSeq || !_run) return;
                    _moveStart = _lastProgress = DateTime.UtcNow; _progressAz = RotorAz;
                }
                RampBegin();
                _r.Set(rot.Value, e); Trace?.Invoke($"comando: az {rot.Value:0.0}° (rotore){(e.HasValue ? $", el {e.Value:0.0}°" : "")}");
                _rampStart = DateTime.UtcNow;
            });
            Changed?.Invoke();
            return "";
        }

        int _cmdSeq;

        /// <summary>1.0.2: aspetta che il rotore sia fermo (Prosistel: stato R; gli altri: due letture uguali), al massimo 10 s.</summary>
        void WaitStill(int seq)
        {
            var end = DateTime.UtcNow.AddSeconds(10);
            double? last = null; int same = 0;
            while (DateTime.UtcNow < end && _run && seq == _cmdSeq)
            {
                Thread.Sleep(400);
                RotorPos? p = null;
                try { p = _r.Read(); } catch { }
                if (!p.HasValue) continue;
                RotorAz = Unwrap(p.Value.Az); El = p.Value.El; LastRead = DateTime.UtcNow; Changed?.Invoke();
                if (_r is ProsistelRotor pr && pr.Busy.HasValue) { if (pr.Busy == false) break; continue; }
                same = last.HasValue && Math.Abs(p.Value.Az - last.Value) < 0.6 ? same + 1 : 0;
                last = p.Value.Az;
                if (same >= 2) break;
            }
            if (_r is ProsistelRotor pw) Thread.Sleep(Math.Min(4000, pw.ReverseDelayMs));   // il controllore rispetta il ritardo d'inversione
        }

        public void Stop()
        {
            foreach (var f in Followers) f.Stop();
            CommandedRotorAz = RotorAz ?? CommandedRotorAz;
            Interlocked.Increment(ref _cmdSeq);                    // annulla un comando in attesa dopo uno STOP
            Enqueue(() => { _r.Stop(); Trace?.Invoke("STOP"); });
        }

        public void Dispose() { Disconnect(); }
    }
}
