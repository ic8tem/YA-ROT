// YA-ROT - novità dopo l'aggiornamento (1.2, IC8TEM 29/12/2026): al primo avvio di una versione nuova si mostra cosa è
// cambiato dalla versione usata prima. Il testo è quello delle note di rilascio (.github/release.md), incorporato nel programma:
// in italiano per chi usa l'italiano, altrimenti la frase inglese «New: …» quando c'è.
using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace YaRot
{
    public sealed class NewsWindow : Window
    {
        public static Version V(string s) => System.Version.TryParse((s ?? "").Trim() + (s != null && s.Count(c => c == '.') == 1 ? ".0" : ""), out var v) ? v : new Version(0, 0, 0);

        /// <summary>Sezioni «Novità della X» con X più nuova di <paramref name="from"/> e non oltre la versione in uso.</summary>
        public static List<(string ver, List<string> items)> Sections(string from)
        {
            var res = new List<(string, List<string>)>();
            string text;
            try
            {
                using var st = typeof(NewsWindow).Assembly.GetManifestResourceStream("YaRot.Novita.md");
                if (st == null) return res;
                text = new StreamReader(st).ReadToEnd();
            }
            catch { return res; }
            var vf = V(from); var vc = V(MainWindow.Version);
            List<string> cur = null;
            foreach (var raw in text.Split('\n'))
            {
                var l = raw.TrimEnd();
                var h = Regex.Match(l, @"^\*\*Novità della ([\d.]+)\*\*");
                if (h.Success)
                {
                    var v = V(h.Groups[1].Value);
                    cur = v > vf && v <= vc ? new List<string>() : null;
                    if (cur != null) res.Add((h.Groups[1].Value, cur));
                    continue;
                }
                if (cur != null && l.StartsWith("- ")) cur.Add(Clean(l.Substring(2)));
            }
            return res;
        }

        static string Clean(string s)
        {
            var en = Regex.Match(s, @"\*New:\s*(.+?)\*\s*$");
            if (L.Code != "it" && en.Success) return en.Groups[1].Value.Trim();
            if (en.Success) s = s.Substring(0, en.Index);
            return s.Replace("**", "").Replace("*", "").Trim();
        }

        public static void ShowIfAny(Window owner, string from)
        {
            var secs = Sections(from);
            if (secs.Count == 0) return;
            var w = new NewsWindow(secs);
            if (owner != null && owner.IsVisible) w.ShowDialog(owner); else w.Show();
        }

        NewsWindow(List<(string ver, List<string> items)> secs)
        {
            Title = L.F("Novità di YA-ROT {0}", MainWindow.Version) + Instance.Tag;
            Width = 640; Height = 560; CanResize = true;
            WindowStartupLocation = WindowStartupLocation.CenterOwner; Background = Pal.B(Pal.Back);
            var sp = new StackPanel { Spacing = 8, Margin = new Thickness(16, 14) };
            sp.Children.Add(U.Lbl(L.F("YA-ROT è stato aggiornato alla {0}. Ecco cosa c'è di nuovo:", MainWindow.Version), 14, true, Pal.Fore));
            foreach (var (ver, items) in secs)
            {
                sp.Children.Add(U.Lbl(L.F("Novità della {0}", ver), 13, true, Pal.Accent));
                foreach (var it in items)
                    sp.Children.Add(new TextBlock { Text = "• " + it, TextWrapping = TextWrapping.Wrap, FontSize = 12.5, Foreground = Pal.B(Pal.Fore), Margin = new Thickness(6, 0, 0, 2) });
            }
            sp.Children.Add(U.Lbl("Le note complete e le versioni precedenti sono nella pagina delle versioni su GitHub.", 11.5, false, Pal.Muted));
            var close = U.Pill("Chiudi", Close, true); close.HorizontalAlignment = HorizontalAlignment.Right;
            var pages = U.Pill("Pagina delle versioni", () => { try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("https://github.com/ic8tem/YA-ROT/releases") { UseShellExecute = true }); } catch { } });
            var bar = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(16, 6, 16, 12), Children = { pages, close } };
            var dp = new DockPanel();
            DockPanel.SetDock(bar, Dock.Bottom); dp.Children.Add(bar);
            dp.Children.Add(new ScrollViewer { Content = sp });
            Content = dp;
            KeyDown += (_, e) => { if (e.Key == Avalonia.Input.Key.Escape) Close(); };
        }
    }
}
