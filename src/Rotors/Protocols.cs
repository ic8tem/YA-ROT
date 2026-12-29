// YA-ROT - protocolli dei rotori, riscritti in C# dai driver di Hamlib (rotators/prosistel, gs232a, spid, easycomm,
// rotorez) e dal protocollo di rete di rotctld. Escursioni predefinite = quelle dichiarate dai driver di Hamlib.
using System.Globalization;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;

namespace YaRot
{
    public struct RotorPos { public double Az; public double? El; }

    public abstract class Rotor : IDisposable
    {
        protected readonly RotorSettings S;
        protected SerialLink L;
        public Action<string> Trace;
        protected Rotor(RotorSettings s) { S = s; }

        public abstract string Name { get; }
        public virtual bool CanRead => true;
        public virtual bool HasElevation => S.HasElevation;
        /// <summary>Escursione dichiarata dal driver (come in Hamlib): azimut minimo e massimo, elevazione.</summary>
        public virtual (double, double, double, double) Range => (0, 360, 0, 90);   // az min, az max, el min, el max

        public virtual void Open()
        {
            L = new SerialLink { Trace = t => Trace?.Invoke(t) };
            if (S.Network) L.OpenTcp(S.Host, S.TcpPort);
            else L.Open(S.Port, S.Baud, S.Dtr, S.Rts);
        }
        public abstract RotorPos? Read();
        public abstract void Set(double az, double? el);
        public abstract void Stop();
        /// <summary>1.1: il controllore accetta la velocità durante il giro (per la rampa a tratti).</summary>
        public virtual bool CanSpeed => false;
        /// <summary>1.1: velocità in percentuale della massima; restituisce la percentuale davvero impostata (null = non va).</summary>
        public virtual int? SetSpeed(int pct) => null;
        public virtual void Dispose() { L?.Dispose(); L = null; }

        protected static string F0(double v) => Math.Round(v).ToString("0", CultureInfo.InvariantCulture);
        protected static string F1(double v) => v.ToString("0.0", CultureInfo.InvariantCulture);

        public static readonly string[] Types =
            { "Prosistel", "GS-232A", "GS-232B", "SPID Rot2Prog", "SPID Rot1Prog", "EasyComm I", "EasyComm II", "DCU-1 / Rotor-EZ", "rotctld (Hamlib in rete)", "Hamlib (libreria, tutti i modelli)" };

        public static int DefaultBaud(string type) => type switch
        {
            "SPID Rot2Prog" => 600, "SPID Rot1Prog" => 1200, "DCU-1 / Rotor-EZ" => 4800, _ => 9600
        };

        public static Rotor Create(RotorSettings s) => s.Type switch
        {
            "Prosistel" => new ProsistelRotor(s),
            "GS-232A" => new Gs232Rotor(s, false),
            "GS-232B" => new Gs232Rotor(s, true),
            "SPID Rot2Prog" => new SpidRotor(s, true),
            "SPID Rot1Prog" => new SpidRotor(s, false),
            "EasyComm I" => new EasyCommRotor(s, false),
            "EasyComm II" => new EasyCommRotor(s, true),
            "DCU-1 / Rotor-EZ" => new Dcu1Rotor(s),
            _ when s.Type.StartsWith("rotctld") => new RotctldRotor(s),
            _ when s.Type.StartsWith("Hamlib") => new HamlibRotor(s),
            _ => new ProsistelRotor(s)
        };
    }

    // ------------------------------------------------------------------ Prosistel (Hamlib: prosistel.c, IZ7CRX)
    // STX <id> <cmd> [valore] CR · posizione: STX <id> , ? , <valore> , R|B CR · 9600 8N1
    // Dal documento ufficiale «USB-RS232 philosophy» (CBOX firmware 3.22): G977 arresto dolce (con PWM), G999 arresto
    // immediato; «S» spegne solo l'invio continuo della posizione (CPM), non ferma il motore; «L» elenca 19 parametri
    // (modo nord/sud-stop, limiti assoluti 0…500, ritardo d'inversione, PWM, offset…); «V» la versione del firmware.
    // Durante il ritardo d'inversione (REV_DELAY, di serie 3 s) il controllore non risponde: i tempi d'attesa lo considerano.
    public sealed class ProsistelRotor : Rotor
    {
        const byte STX = 0x02, CR = 0x0D;
        public ProsistelRotor(RotorSettings s) : base(s) { }
        public override string Name => "Prosistel";
        // con l'overlap del controllore l'escursione va da 0 a 360 + overlap (YA-ROT segue il giro dalle letture successive);
        // 1.0.1: sud-stop («nord passante»): il giro parte dal fine corsa a Sud, 180…540 passando per il Nord, e l'overlap
        // sta di nuovo a Sud, 540…540 + overlap (IC8TEM 14/12/2026)
        // 1.1.4 (IC8TEM 29/12/2026): «per i Prosistel, nel momento in cui ti viene detto se il rotore sia nord passante o sud
        // passante, l'overlap è simmetrico rispetto al polo dove c'è il passaggio»: metà prima e metà dopo il polo
        // (nord passante, fine corsa a Sud: 180−ov/2 … 540+ov/2; sud passante, fine corsa a Nord: −ov/2 … 360+ov/2)
        public override (double, double, double, double) Range
        {
            get
            {
                double pole = S.NorthPassing ? 180 : 0, h = Math.Max(0, S.ProsistelOverlap) / 2.0;
                return (pole - h, pole + 360 + h, 0, 90);
            }
        }
        char IdAz => string.IsNullOrEmpty(S.ProsistelIdAz) ? 'A' : char.ToUpperInvariant(S.ProsistelIdAz[0]);
        char IdEl => string.IsNullOrEmpty(S.ProsistelIdEl) ? 'B' : char.ToUpperInvariant(S.ProsistelIdEl[0]);
        double Mult => S.ProsistelMult <= 0 ? 1 : S.ProsistelMult;

        int _waitMs = 1500;
        /// <summary>Ultimo stato letto: true = rotazione in corso (B, Busy), false = fermo (R, Ready).</summary>
        public bool? Busy { get; private set; }
        /// <summary>1.0.2: ritardo d'inversione del controllore (REV_DELAY), di serie circa 3 s.</summary>
        int _revMs = 3000;
        public int ReverseDelayMs => _revMs;
        public string Info { get; private set; } = "";

        byte[] Tx(char id, string body, int? waitMs = null)
        {
            var b = new List<byte> { STX, (byte)id }; b.AddRange(Encoding.ASCII.GetBytes(body)); b.Add(CR);
            L.Discard(); L.Write(b.ToArray());
            return L.ReadUntil(CR, waitMs ?? _waitMs);
        }

        static string[] Fields(byte[] r) => r == null ? Array.Empty<string>() : Encoding.ASCII.GetString(r).Trim('\x02', '\r', '\n', ' ').Split(',');

        /// <summary>
        /// Al collegamento: versione del firmware e parametri (comandi V e L). Ricava overlap (limiti assoluti), modo
        /// nord/sud-stop e ritardo d'inversione, così i tempi d'attesa non scadono mentre il controllore aspetta.
        /// </summary>
        /// <summary>1.0.2: rilegge i parametri quando il controllore, spento al collegamento, comincia a rispondere.</summary>
        public void Reload() { try { Tx(IdAz, "S"); if (HasElevation) Tx(IdEl, "S"); } catch { } ReadParameters(); }

        void ReadParameters()
        {
            try
            {
                var v = Fields(Tx(IdAz, "V"));
                string fw = v.Length >= 3 && int.TryParse(v[2].Trim(), out int vv) ? (vv / 100.0).ToString("0.00", CultureInfo.InvariantCulture) : "?";
                var p = Fields(Tx(IdAz, "L", 2500));
                if (p.Length < 2 + 17 || p[1].Trim() != "L") { Info = "Prosistel firmware " + fw; return; }
                int I(int k) => int.TryParse(p[k + 1].Trim(), out int x) ? x : -1;   // <data k> (1 = posizione)
                int mode = I(3), lo = I(4), hi = I(5), rev = I(6), pwm = I(7), off = I(14);
                if (rev > 0) { _waitMs = Math.Max(1500, (int)(rev * 1.64) + 800); _revMs = (int)(rev * 1.64); }
                int range = hi - lo;
                if (range > 360 && range <= 500) DetectedOverlap = range - 360;
                DetectedNorthStop = mode == 0 ? true : mode == 1 ? false : null;
                Info = $"Prosistel firmware {fw} · {(mode == 0 ? "nord-stop" : mode == 1 ? "sud-stop" : "assoluto")} · limiti {lo}…{hi} ({range}°)"
                     + $" · inversione {rev * 1.64 / 1000:0.0} s · PWM {(pwm == 1 ? "sì" : "no")} · offset {(short)off}°";
                Trace?.Invoke(Info);
            }
            catch (Exception ex) { Trace?.Invoke("parametri Prosistel non letti: " + ex.Message); }
        }

        /// <summary>0.7.6: comando L: i 19 valori del controllore (posizione, stato, MODE … CAL_FACT).</summary>
        public string[] ListParams()
        {
            var p = Fields(Tx(IdAz, "L", 3000));
            if (p.Length < 2 + 19 || p[1].Trim() != "L") throw new IOException("risposta L non valida");
            return p.Skip(2).Take(19).Select(x => x.Trim()).ToArray();
        }

        /// <summary>
        /// 0.7.6: comando W (documento ufficiale CBOX): il controllore risponde R (pronto) o B (in rotazione), poi chiede
        /// ogni parametro con «N»; si risponde con il valore e CR, nell'ordine MODE, LOWLIM, HILIM, REV_DELAY, ENA_PWM,
        /// PWM_ON_VALUE, PWM_OFF_VALUE, RAMP, MIN_ON_VALUE, OPTIMIZE, PRESET_DELAY, POS_OFFSET, ROTATION_CHECK,
        /// CHECK_ANGLE, ROTATION_TIMEOUT. Se un valore non arriva entro 1,64 s il controllore annulla (T) e non scrive niente.
        /// </summary>
        public void WriteParams(int[] v)
        {
            if (v.Length != 15) throw new ArgumentException("servono 15 valori");
            var r = Fields(Tx(IdAz, "W", 2000));
            if (r.Length < 3 || r[1].Trim() != "W") throw new IOException("risposta W non valida");
            if (r[2].Trim() == "B") throw new IOException(YaRot.L.T("il controllore sta girando: parametri non scritti"));
            if (r[2].Trim() != "R") throw new IOException("W: " + string.Join(",", r));
            for (int i = 0; i < 15; i++)
            {
                var n = L.ReadUntil((byte)'N', 1500);
                if (n == null || !n.Contains((byte)'N')) throw new IOException(YaRot.L.F("il controllore non ha chiesto il parametro {0}", i + 1));
                L.Write(v[i].ToString(CultureInfo.InvariantCulture) + "\r");
            }
            var end = L.ReadUntil(CR, 2000);
            if (end != null && end.Contains((byte)'T')) throw new IOException(YaRot.L.T("il controllore ha annullato la scrittura (tempo scaduto)"));
            Trace?.Invoke("parametri scritti nella EEPROM del controllore");
            ReadParameters();
        }

        public int? DetectedOverlap { get; private set; }
        public bool? DetectedNorthStop { get; private set; }

        public override void Open()
        {
            base.Open();
            Tx(IdAz, "S");                       // disabilita il CPM (trasmissione continua della posizione), come Hamlib
            if (HasElevation) Tx(IdEl, "S");
            ReadParameters();
        }

        double? Pos(char id)
        {
            var r = Tx(id, "?");
            if (r == null) return null;
            string s = Encoding.ASCII.GetString(r).Trim('\x02', '\r', '\n', ' ');
            var p = s.Split(',');
            if (p.Length < 3 || p[0].Trim().Length == 0 || char.ToUpperInvariant(p[0].Trim()[0]) != id || p[1].Trim() != "?")
            {
                // 1.0.2: risposta spezzata (dal registro di IC8TEM: «,?,298,B» con il controllore acceso dopo YA-ROT, che
                // trasmetteva ancora la posizione da solo): si scarta la lettura, si rimanda S e si riprova al giro dopo
                Trace?.Invoke("risposta Prosistel incompleta, scartata: " + SerialLink.Show(r));
                try { L.Discard(); Tx(id, "S"); } catch { }
                return null;
            }
            if (p[2].Trim().Equals("E", StringComparison.OrdinalIgnoreCase))
                throw new IOException("il controllore Prosistel segnala un errore" + (p.Length > 3 ? " (codice " + p[3].Trim() + ")" : ""));
            if (id == IdAz && p.Length > 3) Busy = p[3].Trim() == "B" ? true : p[3].Trim() == "R" ? false : null;
            return double.Parse(p[2].Trim(), CultureInfo.InvariantCulture) / Mult;
        }

        public override RotorPos? Read()
        {
            var az = Pos(IdAz);
            if (az == null) return null;
            return new RotorPos { Az = az.Value, El = HasElevation ? Pos(IdEl) : null };
        }

        public override void Set(double az, double? el)
        {
            Tx(IdAz, "G" + F0(Geo.Norm360(az) * Mult));   // il controllore vuole 0…359 e gestisce da sé l'overlap
            if (HasElevation && el.HasValue) Tx(IdEl, "G" + F0(el.Value * Mult));
        }

        // 0.7.6: STOP secondo il documento ufficiale: G977 (arresto dolce) e subito dopo G999 (immediato) se il controllore
        // risponde «E» o resta in rotazione; il valore scelto nelle impostazioni va per primo
        public override void Stop()
        {
            void One(char id)
            {
                var r = Fields(Tx(id, "G" + S.ProsistelStop.ToString(CultureInfo.InvariantCulture)));
                bool refused = r.Length >= 3 && r[2].Trim() == "E";
                if (refused || S.ProsistelStop != 999)
                {
                    // 1.0.2: la rampa dello STOP dolce dura più di 0,4 s: prima si mandava sempre anche 999. Ora si aspetta
                    // fino a 2,5 s che il controllore dica «fermo» (R) e solo se gira ancora si manda l'arresto immediato
                    if (!refused)
                        for (int i = 0; i < 10; i++) { Thread.Sleep(250); try { Pos(id); } catch { } if (Busy != true) break; }
                    if (refused || Busy == true) { Trace?.Invoke("STOP dolce non eseguito: arresto immediato G999"); Tx(id, "G999"); }
                }
            }
            One(IdAz);
            if (HasElevation) One(IdEl);
        }
    }

    // ------------------------------------------------------------------ Yaesu GS-232A / GS-232B (Hamlib: gs232a.c, gs232b.c)
    // M aaa (solo azimut), W aaa eee, C / C2 (posizione: "+0aaa+0eee" oppure "AZ=aaa  EL=eee"), S stop. Overlap fino a 450°.
    public sealed class Gs232Rotor : Rotor
    {
        readonly bool _b;
        static readonly Regex Num = new Regex(@"(?:AZ\s*=|EL\s*=|\+)\s*(-?\d+(?:\.\d+)?)", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        public Gs232Rotor(RotorSettings s, bool b) : base(s) { _b = b; }
        public override string Name => _b ? "Yaesu GS-232B" : "Yaesu GS-232A";
        // 1.0.1: overlap dopo il Nord dalle impostazioni (di solito 90°, al massimo 90°); 0 = rotore limitato a 360°
        public override (double, double, double, double) Range => (0, 360 + Math.Clamp(S.YaesuOverlap, 0, 90), 0, 180);

        public override RotorPos? Read()
        {
            L.Discard(); L.Write(HasElevation ? "C2\r" : "C\r");
            var r = L.ReadUntil(0x0D, 1500);
            if (r == null) return null;
            var m = Num.Matches(Encoding.ASCII.GetString(r));
            if (m.Count == 0) throw new IOException("risposta GS-232 non valida: " + SerialLink.Show(r));
            double az = double.Parse(m[0].Groups[1].Value, CultureInfo.InvariantCulture);
            _lastAz = az;
            double? el = HasElevation && m.Count > 1 ? double.Parse(m[1].Groups[1].Value, CultureInfo.InvariantCulture) : null;
            return new RotorPos { Az = az, El = el };
        }

        double? _lastAz;
        int _speed;

        public override void Set(double az, double? el)
        {
            int a = (int)Math.Round(Math.Max(0, Math.Min(450, az)));
            L.Discard();
            // 0.7.6: velocità automatica (solo GS-232B, comandi X1…X4): lenta per i piccoli spostamenti, veloce per i grandi giri
            if (_b && S.AutoSpeed && !S.RampOn && _lastAz.HasValue)
            {
                int sp = Math.Abs(a - _lastAz.Value) < 20 ? 1 : 4;
                if (sp != _speed) { L.Write($"X{sp}\r"); L.ReadUntil(0x0D, 300); _speed = sp; L.Discard(); }
            }
            if (HasElevation && el.HasValue)
                L.Write($"W{a:000} {(int)Math.Round(Math.Max(0, Math.Min(180, el.Value))):000}\r");
            else
                L.Write($"M{a:000}\r");
            L.ReadUntil(0x0D, 300);   // alcune interfacce rispondono con un eco o un ?>: si scarta
        }

        public override void Stop() { L.Discard(); L.Write("S\r"); L.ReadUntil(0x0D, 300); }

        // 1.1: GS-232B ha quattro velocità (X1 lenta … X4 veloce): la percentuale si arrotonda al gradino più vicino
        public override bool CanSpeed => _b;
        public override int? SetSpeed(int pct)
        {
            if (!_b) return null;
            int sp = Math.Clamp((int)Math.Round(pct / 25.0), 1, 4);
            if (sp != _speed) { L.Discard(); L.Write($"X{sp}\r"); L.ReadUntil(0x0D, 300); _speed = sp; L.Discard(); }
            return sp * 25;
        }
    }

    // ------------------------------------------------------------------ SPID Rot2Prog / Rot1Prog (Hamlib: spid.c)
    // pacchetto di 13 byte: 'W' H1-H4 PH V1-V4 PV K 0x20; K = 0x1F stato, 0x2F imposta, 0x0F stop. Escursione −180…540°.
    public sealed class SpidRotor : Rotor
    {
        readonly bool _rot2;
        int _ph = 1, _pv = 1;
        public SpidRotor(RotorSettings s, bool rot2) : base(s) { _rot2 = rot2; }
        public override string Name => _rot2 ? "SPID Rot2Prog" : "SPID Rot1Prog";
        public override bool HasElevation => _rot2 && S.HasElevation;
        public override (double, double, double, double) Range => (-180, 540, -20, 210);

        static byte[] Packet(byte k)
        {
            var b = new byte[13]; b[0] = 0x57; b[11] = k; b[12] = 0x20; return b;
        }

        static int D(byte x) => x >= 0x30 ? x - 0x30 : x;

        public override void Open()
        {
            base.Open();
            if (_rot2)
            {
                L.Discard(); L.Write(Packet(0x1F));
                var r = L.ReadCount(12, 1500);
                if (r != null) { _ph = r[5] == 0 ? 1 : r[5]; _pv = r[10] == 0 ? 1 : r[10]; }
            }
        }

        RotorPos? Parse(byte[] r)
        {
            if (r == null || r[0] != 0x57) return null;
            double az = D(r[1]) * 100 + D(r[2]) * 10 + D(r[3]);
            double? el = null;
            if (_rot2)
            {
                az += D(r[4]) / 10.0;
                el = D(r[6]) * 100 + D(r[7]) * 10 + D(r[8]) + D(r[9]) / 10.0 - 360;
            }
            return new RotorPos { Az = az - 360, El = HasElevation ? el : null };
        }

        public override RotorPos? Read()
        {
            L.Discard(); L.Write(Packet(0x1F));
            return Parse(L.ReadCount(_rot2 ? 12 : 5, 1500));
        }

        public override void Set(double az, double? el)
        {
            var b = Packet(0x2F);
            if (_rot2)
            {
                int u = (int)Math.Round(_ph * (360 + az));
                b[1] = (byte)(0x30 + u / 1000); b[2] = (byte)(0x30 + u / 100 % 10); b[3] = (byte)(0x30 + u / 10 % 10); b[4] = (byte)(0x30 + u % 10);
                b[5] = (byte)_ph;
                int v = (int)Math.Round(_pv * (360 + (el ?? 0)));
                b[6] = (byte)(0x30 + v / 1000); b[7] = (byte)(0x30 + v / 100 % 10); b[8] = (byte)(0x30 + v / 10 % 10); b[9] = (byte)(0x30 + v % 10);
                b[10] = (byte)_pv;
            }
            else
            {
                int u = (int)Math.Round(360 + az);
                b[1] = (byte)(0x30 + u / 100); b[2] = (byte)(0x30 + u / 10 % 10); b[3] = (byte)(0x30 + u % 10); b[4] = 0x30;
            }
            L.Discard(); L.Write(b);
        }

        public override void Stop()
        {
            L.Discard(); L.Write(Packet(0x0F));
            L.ReadCount(_rot2 ? 12 : 5, 800);
        }
    }

    // ------------------------------------------------------------------ EasyComm I / II (Hamlib: easycomm.c)
    // I: solo comando "AZaaa.a ELeee.e UP000 XXX DN000 XXX"; II: "AZ123.4 EL0.0", lettura "AZ EL ", stop "SA SE ".
    public sealed class EasyCommRotor : Rotor
    {
        readonly bool _two;
        static readonly Regex Az = new Regex(@"AZ\s*(-?\d+(?:\.\d+)?)", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        static readonly Regex El = new Regex(@"EL\s*(-?\d+(?:\.\d+)?)", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        public EasyCommRotor(RotorSettings s, bool two) : base(s) { _two = two; }
        public override string Name => _two ? "EasyComm II" : "EasyComm I";
        public override bool CanRead => _two;
        public override (double, double, double, double) Range => (0, 360, 0, 180);

        public override RotorPos? Read()
        {
            if (!_two) return null;
            L.Discard(); L.Write("AZ EL \n");
            var r = L.ReadUntil(0x0A, 1500);
            if (r == null) return null;
            string s = Encoding.ASCII.GetString(r);
            var a = Az.Match(s);
            if (!a.Success) throw new IOException("risposta EasyComm non valida: " + SerialLink.Show(r));
            var e = El.Match(s);
            return new RotorPos
            {
                Az = double.Parse(a.Groups[1].Value, CultureInfo.InvariantCulture),
                El = HasElevation && e.Success ? double.Parse(e.Groups[1].Value, CultureInfo.InvariantCulture) : null
            };
        }

        public override void Set(double az, double? el)
        {
            double e = HasElevation ? el ?? 0 : 0;
            L.Discard();
            if (_two) L.Write("AZ" + F1(az) + " EL" + F1(e) + "\n");
            else L.Write("AZ" + az.ToString("000.0", CultureInfo.InvariantCulture) + " EL" + e.ToString("000.0", CultureInfo.InvariantCulture) + " UP000 XXX DN000 XXX\n");
        }

        public override void Stop()
        {
            if (_two) { L.Discard(); L.Write("SA SE \n"); }
        }
    }

    // ------------------------------------------------------------------ Hy-Gain DCU-1 / Rotor-EZ (Hamlib: rotorez.c)
    // AP1aaa CR va subito all'azimut; AI1; legge (";aaa"); ";" ferma. 4800 baud. Il DCU-1 originale non legge la posizione.
    public sealed class Dcu1Rotor : Rotor
    {
        bool _noRead;
        public Dcu1Rotor(RotorSettings s) : base(s) { }
        public override string Name => "Hy-Gain DCU-1 / Rotor-EZ";
        public override bool HasElevation => false;
        public override bool CanRead => !_noRead;

        public override RotorPos? Read()
        {
            if (_noRead) return null;
            L.Discard(); L.Write("AI1;");
            var r = L.ReadCount(4, 1000);
            if (r == null) { _noRead = true; Trace?.Invoke("il controllore non risponde ad AI1;: lettura della posizione non disponibile (DCU-1 originale)"); return null; }
            string s = new string(Encoding.ASCII.GetString(r).Where(char.IsDigit).ToArray());
            return s.Length == 0 ? null : new RotorPos { Az = double.Parse(s, CultureInfo.InvariantCulture) };
        }

        public override void Set(double az, double? el)
        {
            L.Discard(); L.Write("AP1" + ((int)Math.Round(Geo.Norm360(az)) % 360).ToString("000") + "\r");
        }

        public override void Stop() { L.Discard(); L.Write(";"); }
    }

    // ------------------------------------------------------------------ Hamlib rotctld (rete, porta 4533)
    // p → az\nel\n · P az el → RPRT 0 · S → stop · \dump_state → escursione del rotore configurato in rotctld.
    public sealed class RotctldRotor : Rotor
    {
        TcpClient _c; NetworkStream _ns; StreamReader _r;
        (double, double, double, double) _range = (0, 360, 0, 90);
        public RotctldRotor(RotorSettings s) : base(s) { }
        public override string Name => "rotctld " + S.Host + ":" + S.TcpPort;
        public override (double, double, double, double) Range => _range;

        public override void Open()
        {
            _c = new TcpClient();
            if (!_c.ConnectAsync(S.Host, S.TcpPort).Wait(5000)) throw new IOException("rotctld non risponde su " + S.Host + ":" + S.TcpPort);
            _ns = _c.GetStream(); _ns.ReadTimeout = 2000;
            _r = new StreamReader(_ns, Encoding.ASCII);
            try { ReadRange(); } catch (Exception ex) { Trace?.Invoke("dump_state non letto: " + ex.Message); }
        }

        void Send(string s) { Trace?.Invoke("TX " + s.Trim()); var b = Encoding.ASCII.GetBytes(s); _ns.Write(b, 0, b.Length); }
        string Line() { string l = _r.ReadLine(); Trace?.Invoke("RX " + l); return l; }

        void ReadRange()
        {
            Send("\\dump_state\n");
            var lines = new List<string>();
            var until = DateTime.UtcNow.AddMilliseconds(1200);
            _ns.ReadTimeout = 400;
            try { while (DateTime.UtcNow < until) { var l = _r.ReadLine(); if (l == null) break; lines.Add(l.Trim()); if (l.StartsWith("RPRT") || lines.Count > 40) break; } }
            catch (IOException) { }
            _ns.ReadTimeout = 2000;
            double? Key(string k)
            {
                foreach (var l in lines)
                    if (l.StartsWith(k + "=", StringComparison.OrdinalIgnoreCase) &&
                        double.TryParse(l.Substring(k.Length + 1), NumberStyles.Float, CultureInfo.InvariantCulture, out double v)) return v;
                return null;
            }
            double? mi = Key("min_az"), ma = Key("max_az"), me = Key("min_el"), xe = Key("max_el");
            if (mi == null)
            {
                // formato vecchio: versione, modello, min_az, max_az, min_el, max_el una per riga
                var n = lines.Select(l => double.TryParse(l, NumberStyles.Float, CultureInfo.InvariantCulture, out double v) ? (double?)v : null).ToList();
                if (n.Count >= 6 && n.Take(6).All(x => x.HasValue)) { mi = n[2]; ma = n[3]; me = n[4]; xe = n[5]; }
            }
            if (mi.HasValue && ma.HasValue) _range = (mi.Value, ma.Value, me ?? 0, xe ?? 90);
        }

        public override RotorPos? Read()
        {
            Send("p\n");
            string a = Line();
            if (a == null || a.StartsWith("RPRT")) return null;
            string e = Line();
            return new RotorPos
            {
                Az = double.Parse(a.Trim(), CultureInfo.InvariantCulture),
                El = HasElevation && e != null && !e.StartsWith("RPRT") ? double.Parse(e.Trim(), CultureInfo.InvariantCulture) : null
            };
        }

        public override void Set(double az, double? el) { Send("P " + F1(az) + " " + F1(HasElevation ? el ?? 0 : 0) + "\n"); Line(); }
        public override void Stop() { Send("S\n"); Line(); }

        // 1.1: rotctld «V SPEED n» (1…100): se il modello di Hamlib non lo accetta, non si riprova più
        bool _noSpeed; int _lastPct = -1;
        public override bool CanSpeed => !_noSpeed;
        public override int? SetSpeed(int pct)
        {
            if (_noSpeed) return null;
            pct = Math.Clamp(pct, 1, 100);
            if (pct == _lastPct) return pct;
            Send("V SPEED " + pct + "\n");
            string r = Line();
            if (r == null || !r.Trim().StartsWith("RPRT 0")) { _noSpeed = true; Trace?.Invoke("rotctld non accetta la velocità (V SPEED): rampa non usata"); return null; }
            _lastPct = pct; return pct;
        }

        public override void Dispose()
        {
            try { _r?.Dispose(); } catch { }
            try { _c?.Close(); } catch { }
            _c = null;
        }
    }
}
