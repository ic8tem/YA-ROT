// YA-ROT - rotore attraverso la libreria Hamlib (libhamlib), tutti i modelli di Hamlib senza rotctld (0.7.6)
// Windows: libhamlib-4.dll / libhamlib-5.dll nella cartella del programma, nella cartella scelta o in C:\Program Files\hamlib-*\bin
//          (la DLL deve avere la stessa architettura di YA-ROT: a 32 bit con la versione x86, a 64 bit con la x64)
// Linux:   libhamlib.so.4 / .so.5 (pacchetto libhamlib4 o libhamlib-utils) · Mac: libhamlib.4.dylib (Homebrew)
// Funzioni usate (ABI C stabile): rot_init, rot_token_lookup, rot_set_conf, rot_open, rot_get_position,
// rot_set_position, rot_stop, rot_close, rot_cleanup, rot_load_all_backends, rot_list_foreach.
using System.Runtime.InteropServices;

namespace YaRot
{
    public static class HamlibNative
    {
        static IntPtr _lib;
        public static string LoadedFrom { get; private set; } = "";
        public static string Error { get; private set; } = "";

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate IntPtr RotInit(int model);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate CLong TokenLookup(IntPtr rot, [MarshalAs(UnmanagedType.LPStr)] string name);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int SetConf(IntPtr rot, CLong token, [MarshalAs(UnmanagedType.LPStr)] string val);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int RotH(IntPtr rot);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int GetPos(IntPtr rot, out float az, out float el);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int SetPos(IntPtr rot, float az, float el);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int LoadAll();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int ListCb(IntPtr caps, IntPtr data);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int ListForeach(ListCb cb, IntPtr data);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate IntPtr ErrStr(int code);

        static RotInit _init; static TokenLookup _tok; static SetConf _conf; static RotH _open, _stop, _close, _cleanup;
        static GetPos _get; static SetPos _set; static LoadAll _loadAll; static ListForeach _list; static ErrStr _err;

        /// <summary>Hamlib 5 (in sviluppo) si usa solo se scelta nelle impostazioni; di serie Hamlib 4.</summary>
        public static bool Use5;

        static IEnumerable<string> Candidates(string folder)
        {
            string[] names = OperatingSystem.IsWindows() ? (Use5 ? new[] { "libhamlib-5.dll" } : new[] { "libhamlib-4.dll" })
                : OperatingSystem.IsMacOS() ? (Use5 ? new[] { "libhamlib.5.dylib" } : new[] { "libhamlib.4.dylib", "libhamlib.dylib" })
                : (Use5 ? new[] { "libhamlib.so.5" } : new[] { "libhamlib.so.4", "libhamlib.so" });
            var dirs = new List<string>();
            if (!string.IsNullOrWhiteSpace(folder)) dirs.Add(folder.Trim());
            dirs.Add(AppContext.BaseDirectory);
            if (OperatingSystem.IsWindows())
                foreach (var pf in new[] { Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86) })
                    try { if (Directory.Exists(pf)) dirs.AddRange(Directory.GetDirectories(pf, "hamlib*").OrderByDescending(d => d).Select(d => Path.Combine(d, "bin"))); } catch { }
            else if (OperatingSystem.IsMacOS()) dirs.AddRange(new[] { "/opt/homebrew/lib", "/usr/local/lib" });
            foreach (var d in dirs) foreach (var n in names) yield return Path.Combine(d, n);
            foreach (var n in names) yield return n;   // percorsi di sistema (ld.so, PATH)
        }

        static bool _loaded5;
        public static bool Load(string folder)
        {
            if (_lib != IntPtr.Zero && _loaded5 != Use5) { try { NativeLibrary.Free(_lib); } catch { } _lib = IntPtr.Zero; }   // cambiata la versione scelta
            if (_lib != IntPtr.Zero) return true;
            _loaded5 = Use5;
            var tried = new List<string>();
            foreach (var c in Candidates(folder))
            {
                if (Path.IsPathRooted(c) && !File.Exists(c)) continue;
                if (NativeLibrary.TryLoad(c, out _lib)) { LoadedFrom = c; break; }
                tried.Add(Path.GetFileName(c));
            }
            if (_lib == IntPtr.Zero)
            {
                Error = L.T("libreria Hamlib non trovata") + (Use5 ? " (Hamlib 5" : " (Hamlib 4") + (Environment.Is64BitProcess ? ", 64 bit)" : ", 32 bit)")
                      + ": " + (OperatingSystem.IsWindows() ? L.F("metti {0}, della stessa architettura di YA-ROT, nella cartella del programma o indica la cartella", Use5 ? "libhamlib-5.dll" : "libhamlib-4.dll")
                         : L.T("installa il pacchetto libhamlib4 (o libhamlib-utils)"));
                return false;
            }
            T F<T>(string n) where T : Delegate => Marshal.GetDelegateForFunctionPointer<T>(NativeLibrary.GetExport(_lib, n));
            try
            {
                _init = F<RotInit>("rot_init"); _tok = F<TokenLookup>("rot_token_lookup"); _conf = F<SetConf>("rot_set_conf");
                _open = F<RotH>("rot_open"); _stop = F<RotH>("rot_stop"); _close = F<RotH>("rot_close"); _cleanup = F<RotH>("rot_cleanup");
                _get = F<GetPos>("rot_get_position"); _set = F<SetPos>("rot_set_position");
                _loadAll = F<LoadAll>("rot_load_all_backends"); _list = F<ListForeach>("rot_list_foreach"); _err = F<ErrStr>("rigerror");
            }
            catch (Exception ex) { Error = "Hamlib: " + ex.Message; NativeLibrary.Free(_lib); _lib = IntPtr.Zero; return false; }
            return true;
        }

        public static string Err(int code) { try { return Marshal.PtrToStringAnsi(_err(code)) ?? code.ToString(); } catch { return code.ToString(); } }

        /// <summary>Elenco dei modelli di rotore della libreria: numero, costruttore, modello.</summary>
        public static List<(int Model, string Name)> Models(string folder)
        {
            var list = new List<(int, string)>();
            if (!Load(folder)) return list;
            try
            {
                _loadAll();
                // struct rot_caps: rot_model_t (int) seguito dai puntatori model_name e mfg_name (allineati)
                ListCb cb = (caps, _) =>
                {
                    int model = Marshal.ReadInt32(caps);
                    int o = IntPtr.Size;   // dopo l'int il puntatore è allineato alla sua dimensione
                    string name = Marshal.PtrToStringAnsi(Marshal.ReadIntPtr(caps, o)) ?? "";
                    string mfg = Marshal.PtrToStringAnsi(Marshal.ReadIntPtr(caps, o + IntPtr.Size)) ?? "";
                    list.Add((model, (mfg + " " + name).Trim()));
                    return 1;
                };
                _list(cb, IntPtr.Zero);
                GC.KeepAlive(cb);
            }
            catch (Exception ex) { Error = "Hamlib: " + ex.Message; }
            return list.OrderBy(x => x.Item2, StringComparer.OrdinalIgnoreCase).ToList();
        }

        public sealed class Handle : IDisposable
        {
            IntPtr _rot;
            public Handle(int model, IDictionary<string, string> conf)
            {
                _rot = _init(model);
                if (_rot == IntPtr.Zero) throw new IOException(L.F("Hamlib: modello {0} non disponibile in questa libreria", model));
                foreach (var kv in conf)
                {
                    if (string.IsNullOrEmpty(kv.Value)) continue;
                    var t = _tok(_rot, kv.Key);
                    if (t.Value == 0) continue;
                    int r = _conf(_rot, t, kv.Value);
                    if (r != 0) throw new IOException($"Hamlib {kv.Key}={kv.Value}: {Err(r)}");
                }
                int o = _open(_rot);
                if (o != 0) { _cleanup(_rot); _rot = IntPtr.Zero; throw new IOException("Hamlib: " + Err(o)); }
            }
            public (float Az, float El)? Get() { int r = _get(_rot, out float az, out float el); return r == 0 ? (az, el) : null; }
            public void Set(float az, float el) { int r = _set(_rot, az, el); if (r != 0) throw new IOException("Hamlib: " + Err(r)); }
            public void Stop() => _stop(_rot);
            public void Dispose() { if (_rot == IntPtr.Zero) return; try { _close(_rot); } catch { } try { _cleanup(_rot); } catch { } _rot = IntPtr.Zero; }
        }
    }

    public sealed class HamlibRotor : Rotor
    {
        HamlibNative.Handle _h;
        public HamlibRotor(RotorSettings s) : base(s) { }
        public override string Name => "Hamlib " + S.HamlibModel;
        public override (double, double, double, double) Range => (S.MinAz, S.MaxAz, S.MinEl, S.MaxEl);

        public override void Open()
        {
            HamlibNative.Use5 = S.Hamlib5;
            if (!HamlibNative.Load(S.HamlibFolder)) throw new IOException(HamlibNative.Error);
            Trace?.Invoke("libreria " + HamlibNative.LoadedFrom);
            var conf = new Dictionary<string, string>
            {
                ["rot_pathname"] = S.Network || S.HamlibModel == 2 ? $"{S.Host}:{S.TcpPort}" : S.Port,
                ["serial_speed"] = S.Network ? "" : S.Baud.ToString(),
            };
            foreach (var kv in (S.HamlibConf ?? "").Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var p = kv.Split('=', 2);
                if (p.Length == 2) conf[p[0].Trim()] = p[1].Trim();
            }
            _h = new HamlibNative.Handle(S.HamlibModel, conf);
        }

        public override RotorPos? Read()
        {
            var p = _h.Get();
            return p.HasValue ? new RotorPos { Az = p.Value.Az, El = HasElevation ? p.Value.El : null } : null;
        }

        public override void Set(double az, double? el) => _h.Set((float)az, (float)(el ?? 0));
        public override void Stop() => _h.Stop();
        public override void Dispose() { _h?.Dispose(); _h = null; }
    }
}
