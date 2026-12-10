// YA-ROT - aggiornamento automatico con avviso (IC8TEM 10/12/2026), come in YA-GT e YA-NEC:
//  - 15 secondi dopo l'avvio e poi ogni 5 minuti si legge l'ultima versione pubblicata (api.github.com/repos/ic8tem/YA-ROT/releases/latest,
//    con If-None-Match: la risposta 304 non conta nel limite di GitHub); se GitHub non risponde si tace e si riprova dopo un'ora;
//  - Windows: si scarica il setup della propria versione (-windows-x64-setup.exe, -windows7-x64-setup.exe…) con l'impronta .sha256 e la
//    firma .sig (ECDSA P-256 / SHA-256, r||s in base64, fatta nella release con la chiave privata del segreto UPDATE_SIGNING_KEY);
//    senza impronta o firma giuste non si installa niente. Un avviso chiede «Installa adesso / Più tardi»: il setup parte in silenzio
//    nella stessa cartella, YA-ROT si chiude e il setup lo riapre. La cartella Dati (impostazioni, CALL3.TXT…) non si tocca;
//  - Linux portatile (tar.gz): si sostituiscono i file (il vecchio diventa *.old), la versione nuova parte al prossimo avvio;
//  - Mac e pacchetti di sistema (.deb, .rpm…): solo l'avviso con il collegamento alla pagina dei download;
//  - solo la prima istanza controlla; spento nelle prove automatiche, quando la cartella del programma non è scrivibile e nelle impostazioni.
using System.Diagnostics;
using System.Globalization;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;

namespace YaRot
{
    public static class Updater
    {
        public const string Repo = "ic8tem/YA-ROT";
        public const string Page = "https://github.com/ic8tem/YA-ROT/releases/latest";
        /// <summary>Chiave pubblica della firma dei pacchetti (P-256): coordinate X e Y in base64.</summary>
        const string KeyX = "WfKGd4Xe43XIYXdz2kPjYO/DScujggXsoKskIVy3PPM=";
        const string KeyY = "BfrE4Lll5cW/eKaFs3RMSuoVWM/jtDxiK407aQkVo1k=";
        const long MaxPackage = 400L * 1024 * 1024;

        public static string Status { get; private set; } = "non ancora controllato";
        public static event Action<string> Changed;
        /// <summary>Windows: setup controllato e pronto (versione, percorso, controllo a mano).</summary>
        public static event Action<string, string, bool> SetupReady;
        /// <summary>Linux portatile: versione nuova installata, parte al prossimo avvio.</summary>
        public static event Action<string> Ready;
        /// <summary>Versione nuova senza installazione automatica (Mac, pacchetti di sistema): solo l'avviso con la pagina dei download.</summary>
        public static event Action<string, bool> Available;

        static Timer _timer;
        static int _busy;
        static string _etag, _lastJson, _announced = "";
        static DateTime _quietUntil = DateTime.MinValue;

        static string AppDir => AppContext.BaseDirectory.TrimEnd('\\', '/');
        static string UpdDir => Path.Combine(AppSettings.DataDir, "aggiornamenti");
        public static string Current => MainWindow.Version;

        static void Set(string s)
        {
            Status = s;
            try { Directory.CreateDirectory(AppSettings.DataDir); File.AppendAllText(Path.Combine(AppSettings.DataDir, "aggiornamenti.txt"), DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + s + "\n"); } catch { }
            try { Changed?.Invoke(s); } catch { }
        }

        /// <summary>All'avvio: cancella i .old e i setup già installati; restituisce «aggiornato da … a …» se un aggiornamento è appena entrato in funzione.</summary>
        public static string CleanAfterStart()
        {
            string msg = null;
            try
            {
                foreach (var f in Directory.GetFiles(AppDir, "*.old", SearchOption.AllDirectories)) try { File.Delete(f); } catch { }
                if (Directory.Exists(UpdDir))
                {
                    foreach (var f in Directory.GetFiles(UpdDir, "YA-ROT-*-setup.exe*"))
                    {
                        var m = System.Text.RegularExpressions.Regex.Match(Path.GetFileName(f), @"YA-ROT-(\d+\.\d+\.\d+)-");
                        if (m.Success && Compare(m.Groups[1].Value, Current) <= 0) try { File.Delete(f); } catch { }
                    }
                    var done = Path.Combine(UpdDir, "applicato.txt");
                    if (File.Exists(done)) { msg = File.ReadAllText(done).Trim(); File.Delete(done); }
                }
            }
            catch { }
            return msg;
        }

        static bool Writable()
        {
            try
            {
                var p = Path.Combine(AppDir, ".prova_scrittura_" + Environment.ProcessId);
                File.WriteAllText(p, ""); File.Delete(p);
                return true;
            }
            catch { return false; }
        }

        public static void Start(bool enabled)
        {
            if (MainWindow.Screenshots || MainWindow.TestMapSwitch) { Set(L.T("spento durante le prove automatiche")); return; }
            if (Instance.N > 1) { Set(L.T("lo controlla la prima istanza di YA-ROT")); return; }
            if (!enabled) { Set(L.T("aggiornamento automatico spento nelle impostazioni")); return; }
            _timer?.Dispose();
            _timer = new Timer(_ => { _ = CheckAsync(false); }, null, TimeSpan.FromSeconds(15), TimeSpan.FromMinutes(5));   // 0.7.0: ogni 5 minuti (con ETag: 12 richieste l'ora, sotto il limite di 60 di GitHub)
        }

        public static void Stop() { try { _timer?.Dispose(); } catch { } _timer = null; }

        /// <summary>Nome del pacchetto che questa copia di YA-ROT sa installare da sola (null = solo avviso).</summary>
        static string PackageName(string v)
        {
            var p = "YA-ROT-" + v + "-";
            var arch = RuntimeInformation.ProcessArchitecture;
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
#if WINDOWS7
                return p + (arch == Architecture.X86 ? "windows7-x86-setup.exe" : "windows7-x64-setup.exe");
#else
                return p + (arch == Architecture.X86 ? "windows-x86-setup.exe" : arch == Architecture.Arm64 ? "windows-arm64-setup.exe" : "windows-x64-setup.exe");
#endif
            }
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux) && !AppDir.StartsWith("/opt/") && !AppDir.StartsWith("/usr/")
                && Environment.GetEnvironmentVariable("APPIMAGE") == null && Writable())
            {
                if (arch == Architecture.X64) return p + "linux-x64.tar.gz";
                if (arch == Architecture.Arm64) return p + "linux-arm64.tar.gz";
            }
            return null;
        }

        /// <summary>Confronto di versioni: 0.4.10 &gt; 0.4.9; rc/beta prima della finale.</summary>
        public static int Compare(string a, string b)
        {
            (Version v, int k) P(string x)
            {
                x = (x ?? "").Trim().TrimStart('v', 'V');
                int i = x.IndexOfAny(new[] { '-', '+' });
                string core = i > 0 ? x.Substring(0, i) : x;
                Version.TryParse(core, out var v);
                return (v ?? new Version(0, 0), i > 0 ? 0 : 1);
            }
            var pa = P(a); var pb = P(b);
            int c = pa.v.CompareTo(pb.v);
            return c != 0 ? c : pa.k.CompareTo(pb.k);
        }

        static string Hex(byte[] b) => Convert.ToHexString(b).ToLowerInvariant();

        public static bool SignatureValid(byte[] data, string sigB64)
        {
            try
            {
                var sig = Convert.FromBase64String((sigB64 ?? "").Trim());
                var prm = new ECParameters { Curve = ECCurve.NamedCurves.nistP256, Q = new ECPoint { X = Convert.FromBase64String(KeyX), Y = Convert.FromBase64String(KeyY) } };
                using var ec = ECDsa.Create(prm);
                return ec.VerifyData(data, sig, HashAlgorithmName.SHA256);
            }
            catch { return false; }
        }

        /// <summary>Un controllo, dal timer o dal pulsante «Controlla adesso».</summary>
        public static async Task CheckAsync(bool manual)
        {
            if (!manual && DateTime.UtcNow < _quietUntil) return;
            if (Interlocked.Exchange(ref _busy, 1) == 1) return;
            try
            {
                using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(60) };
                http.DefaultRequestHeaders.UserAgent.ParseAdd("YA-ROT/" + Current + " (IC8TEM)");
                http.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
                string json;
                using (var rq = new HttpRequestMessage(HttpMethod.Get, "https://api.github.com/repos/" + Repo + "/releases/latest"))
                {
                    if (_etag != null && _lastJson != null) rq.Headers.TryAddWithoutValidation("If-None-Match", _etag);
                    using var rs = await http.SendAsync(rq);
                    if (rs.StatusCode == System.Net.HttpStatusCode.NotModified) json = _lastJson;
                    else
                    {
                        rs.EnsureSuccessStatusCode();
                        json = await rs.Content.ReadAsStringAsync();
                        _etag = rs.Headers.ETag?.ToString();
                        _lastJson = json;
                    }
                }
                string tag;
                var assets = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                using (var d = JsonDocument.Parse(json))
                {
                    tag = d.RootElement.GetProperty("tag_name").GetString() ?? "";
                    foreach (var a in d.RootElement.GetProperty("assets").EnumerateArray())
                        assets[a.GetProperty("name").GetString() ?? ""] = a.GetProperty("browser_download_url").GetString() ?? "";
                }
                string latest = tag.TrimStart('v', 'V');
                if (Compare(latest, Current) <= 0)
                {
                    Set(manual ? L.F("hai già l'ultima versione ({0})", Current) : L.F("aggiornato: l'ultima versione è la {0} ({1})", latest, DateTime.Now.ToString("HH:mm")));
                    return;
                }
                var name = PackageName(latest);
                if (name == null || !assets.ContainsKey(name))
                {
                    Set(L.F("versione {0} disponibile su {1}", latest, Page));
                    if (_announced != latest || manual) { _announced = latest; try { Available?.Invoke(latest, manual); } catch { } }
                    return;
                }
                if (!assets.TryGetValue(name + ".sha256", out var urlSha) || !assets.TryGetValue(name + ".sig", out var urlSig))
                {
                    Set(L.F("versione {0}: mancano impronta o firma del pacchetto, non si installa", latest));
                    if (_announced != latest || manual) { _announced = latest; try { Available?.Invoke(latest, manual); } catch { } }
                    return;
                }
                Directory.CreateDirectory(UpdDir);
                var pkg = Path.Combine(UpdDir, name);
                bool setup = name.EndsWith("-setup.exe", StringComparison.OrdinalIgnoreCase);
                if (setup && File.Exists(pkg) && File.Exists(pkg + ".ok")) { Announce(latest, pkg, manual); return; }
                Set(L.F("scarico la versione {0} ({1})", latest, name));
                byte[] data;
                using (var cts = new CancellationTokenSource(TimeSpan.FromMinutes(10)))
                using (var rs = await http.GetAsync(assets[name], HttpCompletionOption.ResponseHeadersRead, cts.Token))
                {
                    rs.EnsureSuccessStatusCode();
                    if (rs.Content.Headers.ContentLength > MaxPackage) { Set(L.T("pacchetto troppo grande, non si scarica")); return; }
                    using var s = await rs.Content.ReadAsStreamAsync(cts.Token);
                    using var ms = new MemoryStream();
                    var buf = new byte[81920]; int n;
                    while ((n = await s.ReadAsync(buf, 0, buf.Length, cts.Token)) > 0)
                    {
                        ms.Write(buf, 0, n);
                        if (ms.Length > MaxPackage) throw new IOException("pacchetto troppo grande");
                    }
                    data = ms.ToArray();
                }
                var expected = (await http.GetStringAsync(urlSha)).Trim().Split(' ', '\t', '\r', '\n')[0].ToLowerInvariant();
                string actual = Hex(SHA256.HashData(data));
                if (actual != expected) { Set(L.F("versione {0}: impronta SHA-256 diversa, pacchetto scartato", latest)); return; }
                if (!SignatureValid(data, await http.GetStringAsync(urlSig))) { Set(L.F("versione {0}: FIRMA NON VALIDA, pacchetto scartato", latest)); return; }
                File.WriteAllBytes(pkg, data);
                if (setup)
                {
                    File.WriteAllText(pkg + ".ok", actual);
                    Set(L.F("versione {0} scaricata e controllata (firma valida): pronta da installare", latest));
                    Announce(latest, pkg, manual);
                    return;
                }
                Install(pkg, Current, latest);
            }
            catch (Exception ex)
            {
                if (manual) Set(L.F("controllo non riuscito: {0}", ex.Message));
                else
                {
                    _quietUntil = DateTime.UtcNow.AddMinutes(15);
                    Set(L.F("GitHub non risponde ({0}): riprovo alle {1}", ex.Message, DateTime.Now.AddMinutes(15).ToString("HH:mm", CultureInfo.InvariantCulture)));
                }
            }
            finally { Interlocked.Exchange(ref _busy, 0); }
        }

        static void Announce(string ver, string pkg, bool manual)
        {
            if (_announced == ver && !manual) return;
            _announced = ver;
            try { SetupReady?.Invoke(ver, pkg, manual); } catch { }
        }

        /// <summary>Avvia il setup già controllato, silenzioso e nella cartella del programma; poi l'interfaccia chiude YA-ROT.</summary>
        public static bool RunSetup(string pkg)
        {
            try
            {
                string expected = File.ReadAllText(pkg + ".ok").Trim();
                if (Hex(SHA256.HashData(File.ReadAllBytes(pkg))) != expected)
                {
                    Set(L.T("il setup scaricato è cambiato: scartato"));
                    try { File.Delete(pkg); File.Delete(pkg + ".ok"); } catch { }
                    return false;
                }
                // 0.7.0: uno script nascosto aspetta che YA-ROT sia chiuso (parcheggio compreso), installa e lo riapre;
                // il setup non lo riapre da sé (/NORELAUNCH), così non partono due copie e non resta il blocco dell'istanza
                int pid = Environment.ProcessId;
                string exe = Path.Combine(AppDir, "YA-ROT.exe");
                string inst = Instance.N > 1 ? " --istanza " + Instance.N : "";
                string cmd = Path.Combine(UpdDir, "riavvio.cmd");
                File.WriteAllText(cmd, string.Join("\r\n", new[]
                {
                    "@echo off", "chcp 65001 >nul",
                    ":attesa",
                    $"tasklist /FI \"PID eq {pid}\" 2>nul | find \"{pid}\" >nul",
                    "if not errorlevel 1 (ping -n 2 127.0.0.1 >nul & goto attesa)",
                    $"start \"\" /wait \"{pkg}\" /VERYSILENT /SUPPRESSMSGBOXES /NORESTART /NOCANCEL /NORELAUNCH /DIR=\"{AppDir}\"",
                    $"start \"\" \"{exe}\"{inst}", ""
                }), new System.Text.UTF8Encoding(false));
                Process.Start(new ProcessStartInfo("cmd.exe", "/c \"" + cmd + "\"") { UseShellExecute = false, CreateNoWindow = true, WindowStyle = ProcessWindowStyle.Hidden });
                try { File.WriteAllText(Path.Combine(UpdDir, "applicato.txt"), L.F("aggiornato da {0} a {1} il {2}", Current, Path.GetFileName(pkg).Split('-')[2], DateTime.Now.ToString("dd/MM/yyyy HH:mm"))); } catch { }
                Set(L.F("installazione avviata: {0}", Path.GetFileName(pkg)));
                return true;
            }
            catch (Exception ex) { Set(L.F("il setup non è partito: {0}", ex.Message)); return false; }
        }

        /// <summary>Linux e Mac: dopo l'installazione YA-ROT si riapre da sé (la copia nuova aspetta che questa sia chiusa).</summary>
        public static bool Relaunch()
        {
            try
            {
                var exe = Environment.ProcessPath;
                if (string.IsNullOrEmpty(exe) || !File.Exists(exe)) return false;
                var psi = new ProcessStartInfo(exe) { UseShellExecute = false, WorkingDirectory = AppDir };
                psi.ArgumentList.Add("--attendi-pid"); psi.ArgumentList.Add(Environment.ProcessId.ToString(CultureInfo.InvariantCulture));
                if (Instance.N > 1) { psi.ArgumentList.Add("--istanza"); psi.ArgumentList.Add(Instance.N.ToString(CultureInfo.InvariantCulture)); }
                Process.Start(psi);
                return true;
            }
            catch (Exception ex) { Set(L.F("riavvio non riuscito: {0}", ex.Message)); return false; }
        }

        /// <summary>--attendi-pid N: aspetta (al massimo 2 minuti, il parcheggio può durare) che la copia precedente sia chiusa.</summary>
        public static void WaitForPrevious(string[] args)
        {
            int i = Array.IndexOf(args, "--attendi-pid");
            if (i < 0 || i + 1 >= args.Length || !int.TryParse(args[i + 1], out int pid)) return;
            try { using var p = Process.GetProcessById(pid); p.WaitForExit(120000); } catch { }
            Thread.Sleep(300);
        }

        static void Install(string pkg, string oldV, string newV)
        {
            var ext = Path.Combine(UpdDir, newV);
            if (Directory.Exists(ext)) Directory.Delete(ext, true);
            Directory.CreateDirectory(ext);
            try
            {
                if (pkg.EndsWith(".tar.gz", StringComparison.OrdinalIgnoreCase))
                {
#if NET7_0_OR_GREATER
                    using var fs = File.OpenRead(pkg);
                    using var gz = new GZipStream(fs, CompressionMode.Decompress);
                    System.Formats.Tar.TarFile.ExtractToDirectory(gz, ext, true);
#else
                    throw new PlatformNotSupportedException("tar.gz");
#endif
                }
                else ZipFile.ExtractToDirectory(pkg, ext);
                var root = ext;
                if (Directory.GetFiles(ext).Length == 0 && Directory.GetDirectories(ext).Length == 1) root = Directory.GetDirectories(ext)[0];
                var renamed = new List<string>(); var added = new List<string>();
                try
                {
                    foreach (var f in Directory.GetFiles(root, "*", SearchOption.AllDirectories))
                    {
                        var rel = Path.GetRelativePath(root, f);
                        if (rel.Replace('\\', '/').StartsWith("Dati/", StringComparison.OrdinalIgnoreCase)) continue;
                        var dest = Path.Combine(AppDir, rel);
                        Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
                        if (File.Exists(dest))
                        {
                            var old = dest + ".old";
                            if (File.Exists(old)) File.Delete(old);
                            File.Move(dest, old);
                            renamed.Add(dest);
                        }
                        else added.Add(dest);
                        File.Copy(f, dest, false);
#if NET7_0_OR_GREATER
                        if (!OperatingSystem.IsWindows()) try { File.SetUnixFileMode(dest, File.GetUnixFileMode(f)); } catch { }
#endif
                    }
                    File.WriteAllText(Path.Combine(UpdDir, "applicato.txt"), L.F("aggiornato da {0} a {1} il {2}", oldV, newV, DateTime.Now.ToString("dd/MM/yyyy HH:mm")));
                    Set(L.F("versione {0} installata: YA-ROT si chiude e si riapre", newV));
                    Stop();
                    if (_announced != newV) { _announced = newV; try { Ready?.Invoke(newV); } catch { } }
                }
                catch (Exception ex)
                {
                    foreach (var d in added) try { File.Delete(d); } catch { }
                    foreach (var d in renamed) try { if (File.Exists(d)) File.Delete(d); File.Move(d + ".old", d); } catch { }
                    Set(L.F("installazione della {0} non riuscita, rimessa la {1}: {2}", newV, oldV, ex.Message));
                }
            }
            finally { try { Directory.Delete(ext, true); } catch { } try { File.Delete(pkg); } catch { } }
        }
    }
}
