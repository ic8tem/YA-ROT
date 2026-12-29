// YA-ROT - copia delle impostazioni da PstRotatorAz.ini (YO3DMU) (0.7.6)
// Il file di PstRotator è un elenco di valori, uno per riga, senza nomi (Vero/Falso in italiano, True/False in inglese):
// la posizione delle righe cambia con le versioni, quindi i dati si riconoscono dalla forma, non dal numero di riga:
//   · locatore (6-10 caratteri) e coordinate (due numeri decimali vicini, coerenti con il locatore)
//   · 12 pulsanti preset: 12 etichette seguite da 12 azimut (0…450)
//   · scheda relè KMTronic in rete: indirizzo IP, porta, utente e password; i nomi dei relè/antenne
//   · porte UDP di N1MM, Win-Test e PstRotator
// Si mostra all'utente cosa si è trovato e si copia solo quello che conferma.
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace YaRot
{
    public sealed class PstFound
    {
        public string File = "", Locator = "";
        public double? Lat, Lon;
        public List<(string Name, int Az)> Presets = new();
        public string RelayHost = ""; public int RelayPort; public string RelayUser = "", RelayPassword = "";
        public bool KmTronic;
        public List<string> RelayNames = new();
        public List<string> Notes = new();

        public string Summary()
        {
            var sb = new StringBuilder();
            sb.AppendLine(L.F("File: {0}", File));
            if (Locator != "") sb.AppendLine(L.F("Locatore: {0}", Locator) + (Lat.HasValue ? $" ({Lat.Value:0.0000}, {Lon.Value:0.0000})" : ""));
            if (Presets.Count > 0) sb.AppendLine(L.F("Preset ({0}): {1}", Presets.Count, string.Join(", ", Presets.Select(p => $"{p.Name} {p.Az}°"))));
            if (RelayHost != "") sb.AppendLine(L.F("Scheda relè {0} {1}:{2}", KmTronic ? "KMTronic" : "", RelayHost, RelayPort));
            if (RelayNames.Count > 0) sb.AppendLine(L.F("Nomi dei relè: {0}", string.Join(", ", RelayNames)));
            foreach (var n in Notes) sb.AppendLine(n);
            return sb.ToString().TrimEnd();
        }
    }

    public static class PstImport
    {
        /// <summary>Dove PstRotatorAz.ini si trova di solito (Windows: cartella del programma, VirtualStore, AppData).</summary>
        public static IEnumerable<string> Candidates()
        {
            var list = new List<string>();
            void Dir(string d) { try { if (Directory.Exists(d)) list.AddRange(Directory.GetFiles(d, "PstRotator*.ini", SearchOption.AllDirectories)); } catch { } }
            string pf86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), roam = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            string docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            foreach (var root in new[] { pf86, pf }) if (!string.IsNullOrEmpty(root)) foreach (var n in new[] { "PstRotatorAz", "PstRotator", "PSTRotator", "PSTRotators" }) Dir(Path.Combine(root, n));
            if (!string.IsNullOrEmpty(local)) { Dir(Path.Combine(local, "VirtualStore", "Program Files (x86)", "PstRotatorAz")); Dir(Path.Combine(local, "VirtualStore", "Program Files", "PstRotatorAz")); Dir(Path.Combine(local, "PstRotatorAz")); }
            if (!string.IsNullOrEmpty(roam)) Dir(Path.Combine(roam, "PstRotatorAz"));
            if (!string.IsNullOrEmpty(docs)) Dir(Path.Combine(docs, "PstRotatorAz"));
            // su Linux con Wine
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if (!OperatingSystem.IsWindows() && home != "") { Dir(Path.Combine(home, ".wine", "drive_c", "Program Files (x86)", "PstRotatorAz")); Dir(Path.Combine(home, ".wine", "drive_c", "Program Files", "PstRotatorAz")); }
            return list.Distinct().OrderByDescending(f => { try { return File.GetLastWriteTimeUtc(f); } catch { return DateTime.MinValue; } });
        }

        static readonly Regex Loc = new Regex(@"^[A-R]{2}[0-9]{2}([A-X]{2}([0-9]{2}([A-X]{2})?)?)$", RegexOptions.IgnoreCase);
        static readonly Regex Ip = new Regex(@"^(\d{1,3})\.(\d{1,3})\.(\d{1,3})\.(\d{1,3})$");

        static int? Int(string s) => int.TryParse(s.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) ? v : null;
        static double? Dec(string s)
        {
            s = s.Trim();
            if (!s.Contains(',') && !s.Contains('.')) return null;
            return double.TryParse(s.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : null;
        }

        public static PstFound Read(string file)
        {
            var f = new PstFound { File = file };
            string[] l;
            try { l = File.ReadAllLines(file, Encoding.Latin1); }
            catch (Exception ex) { f.Notes.Add(ex.Message); return f; }
            string T(int i) => i >= 0 && i < l.Length ? l[i].Trim() : "";

            // locatore: il primo di almeno 6 caratteri
            for (int i = 0; i < l.Length && f.Locator == ""; i++) if (T(i).Length >= 6 && Loc.IsMatch(T(i))) f.Locator = T(i).ToUpperInvariant();
            // coordinate: due decimali consecutivi (longitudine, latitudine o viceversa) che cadono nel quadrato del locatore
            if (f.Locator != "" && Locator.TryParse(f.Locator, out var lp))
                for (int i = 0; i + 1 < l.Length; i++)
                {
                    var a = Dec(T(i)); var b = Dec(T(i + 1));
                    if (!a.HasValue || !b.HasValue) continue;
                    foreach (var (lat, lon) in new[] { (b.Value, a.Value), (a.Value, b.Value) })
                        if (Math.Abs(lat) <= 90 && Math.Abs(lon) <= 180 && Math.Abs(lat - lp.Lat) < 1.1 && Math.Abs(lon - lp.Lon) < 2.1) { f.Lat = lat; f.Lon = lon; break; }
                    if (f.Lat.HasValue) break;
                }
            // preset: 12 etichette (non vuote, non Vero/Falso) seguite da 12 azimut
            for (int i = 0; i + 23 < l.Length && f.Presets.Count == 0; i++)
            {
                bool ok = true; int words = 0;
                for (int k = 0; k < 12 && ok; k++)
                {
                    string t = T(i + k);
                    if (t == "" || t.Length > 16 || t is "Vero" or "Falso" or "True" or "False") ok = false;
                    else if (!Int(t).HasValue) words++;
                }
                for (int k = 12; k < 24 && ok; k++) { var v = Int(T(i + k)); if (!v.HasValue || v < 0 || v > 450) ok = false; }
                if (ok && words >= 6)
                    for (int k = 0; k < 12; k++) f.Presets.Add((T(i + k), Int(T(i + 12 + k)).Value % 360));
            }
            // scheda relè in rete: IP privato, porta, utente, password (es. 192.168.10.199 / 80 / admin / admin)
            for (int i = 0; i + 3 < l.Length && f.RelayHost == ""; i++)
            {
                var m = Ip.Match(T(i));
                if (!m.Success || T(i).StartsWith("127.") || T(i).EndsWith(".255")) continue;
                var port = Int(T(i + 1));
                if (port is > 0 and < 65536 && T(i + 2) != "" && !Int(T(i + 2)).HasValue && T(i + 3) != "" && !Ip.IsMatch(T(i + 2)))
                { f.RelayHost = T(i); f.RelayPort = port.Value; f.RelayUser = T(i + 2); f.RelayPassword = T(i + 3); }
            }
            f.KmTronic = l.Any(x => x.Trim().Equals("KMTRONIC", StringComparison.OrdinalIgnoreCase));
            // nomi delle antenne/relè: blocco di almeno 4 righe di testo breve, non predefinite («Relay n», «CMD n»)
            for (int i = 0; i + 4 < l.Length && f.RelayNames.Count == 0; i++)
            {
                int k = i; var names = new List<string>();
                while (k < l.Length && T(k) != "" && T(k).Length <= 20 && !Int(T(k)).HasValue && !Dec(T(k)).HasValue && T(k) is not ("Vero" or "Falso" or "True" or "False") && !Ip.IsMatch(T(k)) && !T(k).Contains('\\')) { names.Add(T(k)); k++; }
                var real = names.Where(n => !Regex.IsMatch(n, @"^(Relay|CMD|Rel[eè])\s*\d+$", RegexOptions.IgnoreCase)).ToList();
                // i preset non sono nomi di relè: si scartano i blocchi fatti di etichette dei preset
                var presetNames = new HashSet<string>(f.Presets.Select(p => p.Name), StringComparer.OrdinalIgnoreCase);
                if (names.Count >= 4 && real.Count >= 3 && real.Count(n => presetNames.Contains(n)) * 2 < real.Count) f.RelayNames = real;
                if (k > i) i = k;
            }
            if (f.Locator == "" && f.Presets.Count == 0) f.Notes.Add(L.T("Nessun dato riconosciuto: forse non è un file di PstRotatorAz"));
            return f;
        }

        /// <summary>Copia nelle impostazioni quello che è stato trovato; restituisce la descrizione di cosa è cambiato.</summary>
        public static string Apply(PstFound f, AppSettings s, bool locator, bool presets, bool relays)
        {
            var done = new List<string>();
            if (locator && f.Locator != "") { s.Locator = f.Locator; done.Add(L.F("locatore {0}", f.Locator)); }
            if (presets && f.Presets.Count > 0)
            {
                int n = 0;
                foreach (var (name, az) in f.Presets)
                    if (!s.Memories.Any(m => m.Name.Equals(name, StringComparison.OrdinalIgnoreCase))) { s.Memories.Add(new Memory { Name = name, Target = az.ToString(CultureInfo.InvariantCulture) }); n++; }
                done.Add(L.F("{0} memorie dai preset", n));
            }
            if (relays && f.RelayHost != "")
            {
                s.Relay.Type = "KMTronic WEB"; s.Relay.Host = f.RelayHost; s.Relay.Port = f.RelayPort;
                s.Relay.User = f.RelayUser; s.Relay.Password = f.RelayPassword;
                s.ModRelays = true;   // 1.2.2: la scheda copiata da PstRotator si usa subito
                for (int i = 0; i < f.RelayNames.Count && i < 16; i++)
                {
                    while (s.Relay.Relays.Count <= i) s.Relay.Relays.Add(new RelayDef { Name = L.F("Relè {0}", s.Relay.Relays.Count + 1) });
                    s.Relay.Relays[i].Name = f.RelayNames[i];
                }
                done.Add(L.F("scheda relè {0}:{1}", f.RelayHost, f.RelayPort) + (f.RelayNames.Count > 0 ? " " + L.F("e {0} nomi", f.RelayNames.Count) : ""));
            }
            return string.Join(", ", done);
        }
    }
}
