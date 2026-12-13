// YA-ROT - avvio automatico con il sistema operativo (0.7.6)
// Windows: valore in HKCU\Software\Microsoft\Windows\CurrentVersion\Run (solo per l'utente, niente permessi di amministratore)
// Linux:   ~/.config/autostart/ya-rot.desktop (standard XDG: KDE, GNOME, XFCE, LXQt, Cinnamon, MATE…)
// macOS:   ~/Library/LaunchAgents/com.ic8tem.ya-rot.plist
// Ogni istanza ha la sua voce (ya-rot-2, ya-rot-3…) con il parametro --istanza N.
using System.Diagnostics;

namespace YaRot
{
    public static class Autostart
    {
        static string Name => "YA-ROT" + Instance.Suffix;
        static string Id => "ya-rot" + Instance.Suffix;
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

        /// <summary>Il programma da avviare: l'AppImage se si gira da AppImage, il .app su Mac, altrimenti l'eseguibile.</summary>
        static string Exe
        {
            get
            {
                var ai = Environment.GetEnvironmentVariable("APPIMAGE");
                if (!string.IsNullOrEmpty(ai) && File.Exists(ai)) return ai;
                return Environment.ProcessPath ?? Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "YA-ROT.exe" : "YA-ROT");
            }
        }

        static string[] Args => Instance.N == 1 ? Array.Empty<string>() : new[] { "--istanza", Instance.N.ToString() };

        static string LinuxFile => Path.Combine(Environment.GetEnvironmentVariable("XDG_CONFIG_HOME") is { Length: > 0 } x ? x
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".config"), "autostart", Id + ".desktop");
        static string MacFile => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Library", "LaunchAgents", "com.ic8tem." + Id + ".plist");

        public static bool IsEnabled()
        {
            try
            {
                if (OperatingSystem.IsWindows())
                {
                    using var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(RunKey);
                    return k?.GetValue(Name) != null;
                }
                if (OperatingSystem.IsMacOS()) return File.Exists(MacFile);
                return File.Exists(LinuxFile);
            }
            catch { return false; }
        }

        /// <summary>Scrive o toglie la voce di avvio automatico. Restituisce "" se va bene, altrimenti il motivo.</summary>
        public static string Set(bool on)
        {
            try
            {
                if (OperatingSystem.IsWindows())
                {
                    using var k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(RunKey, true);
                    if (on) k.SetValue(Name, "\"" + Exe + "\"" + string.Concat(Args.Select(a => " " + a)));
                    else if (k.GetValue(Name) != null) k.DeleteValue(Name, false);
                }
                else if (OperatingSystem.IsMacOS())
                {
                    if (!on) { if (File.Exists(MacFile)) File.Delete(MacFile); }
                    else
                    {
                        Directory.CreateDirectory(Path.GetDirectoryName(MacFile)!);
                        string exe = Exe;
                        // dentro un pacchetto .app si apre il pacchetto con «open», così il Dock mostra l'icona giusta
                        int app = exe.IndexOf(".app/", StringComparison.Ordinal);
                        var prog = app > 0 ? new List<string> { "/usr/bin/open", "-a", exe.Substring(0, app + 4) } : new List<string> { exe };
                        if (Args.Length > 0) { if (app > 0) prog.Add("--args"); prog.AddRange(Args); }
                        string items = string.Concat(prog.Select(p => "\n    <string>" + System.Security.SecurityElement.Escape(p) + "</string>"));
                        File.WriteAllText(MacFile, $"""
                            <?xml version="1.0" encoding="UTF-8"?>
                            <!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
                            <plist version="1.0">
                            <dict>
                              <key>Label</key><string>com.ic8tem.{Id}</string>
                              <key>ProgramArguments</key>
                              <array>{items}
                              </array>
                              <key>RunAtLoad</key><true/>
                            </dict>
                            </plist>

                            """);
                    }
                }
                else
                {
                    if (!on) { if (File.Exists(LinuxFile)) File.Delete(LinuxFile); }
                    else
                    {
                        Directory.CreateDirectory(Path.GetDirectoryName(LinuxFile)!);
                        static string Q(string s) => s.Contains(' ') || s.Contains('"') ? "\"" + s.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"" : s;
                        File.WriteAllText(LinuxFile, string.Join("\n", new[]
                        {
                            "[Desktop Entry]", "Type=Application", "Name=" + Name,
                            "Comment=YA-ROT - controllo del rotore d'antenna (IC8TEM)",
                            "Exec=" + Q(Exe) + string.Concat(Args.Select(a => " " + a)),
                            "Path=" + Path.GetDirectoryName(Exe), "Icon=ya-rot", "Terminal=false",
                            "X-GNOME-Autostart-enabled=true", "X-GNOME-Autostart-Delay=5", ""
                        }));
                    }
                }
                DiagLog.Write("avvio automatico", (on ? "attivato: " : "tolto: ") + Exe);
                return "";
            }
            catch (Exception ex) { ErrorLog.Write("avvio automatico", ex); return ex.Message; }
        }
    }
}
