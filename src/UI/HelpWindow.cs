// YA-ROT - aiuto dentro il programma (bozzetto approvato da IC8TEM il 10/12/2026): gli stessi capitoli del wiki, incorporati
// nell'eseguibile (funziona senza rete), indice a sinistra, testo a destra, ricerca, esportazione in PDF A4 con SkiaSharp
// (la libreria grafica di Avalonia, nessun pacchetto in più) e apertura sul paragrafo giusto dai «?» delle impostazioni.
using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using SkiaSharp;

namespace YaRot
{
    public sealed class HelpChapter { public string File, Title; public List<string> Lines; public override string ToString() => Title; }

    public static class HelpText
    {
        /// <summary>Ordine dei capitoli, come la barra laterale del wiki.</summary>
        public static readonly string[] Order = { "Primo-avvio", "Strisce", "Mappa", "Zone", "Antenne", "Rotori", "Limiti-e-overlap", "Inseguimento", "Propagazione", "Altri-programmi", "Rele", "Memorie", "Beacon", "Aiuto", "CALL3.TXT", "Dati-e-file", "Installazione" };

        public static List<HelpChapter> Load(string lang)
        {
            var asm = typeof(HelpText).Assembly;
            var names = asm.GetManifestResourceNames();
            string Pick(string file)
            {
                foreach (var l in new[] { lang, lang.Split('-')[0], "en", "it" }.Distinct())
                {
                    var n = names.FirstOrDefault(x => x == "help." + l + "." + file + ".md");
                    if (n != null) return n;
                }
                return null;
            }
            var res = new List<HelpChapter>();
            foreach (var f in Order)
            {
                var n = Pick(f); if (n == null) continue;
                using var s = asm.GetManifestResourceStream(n);
                using var r = new StreamReader(s);
                var lines = r.ReadToEnd().Replace("\r", "").Split('\n').ToList();
                string title = lines.FirstOrDefault(x => x.StartsWith("# "))?.Substring(2).Trim() ?? f;
                res.Add(new HelpChapter { File = f, Title = (res.Count + 1) + "  " + title, Lines = lines });
            }
            return res;
        }

        /// <summary>Testo semplice: link del wiki e markdown leggero tolti.</summary>
        public static string Plain(string s)
        {
            s = Regex.Replace(s, @"\[\[([^\]|]+)\|([^\]]+)\]\]", "$1");
            s = Regex.Replace(s, @"\[\[([^\]]+)\]\]", "$1");
            s = Regex.Replace(s, @"\[([^\]]+)\]\([^)]+\)", "$1");
            s = Regex.Replace(s, @"<[^>]+>", "");
            return s.Replace("`", "");
        }
    }

    public sealed class HelpWindow : Window
    {
        static HelpWindow _open;
        readonly List<HelpChapter> _ch;
        readonly ListBox _index;
        readonly StackPanel _body;
        readonly TextBox _search;
        readonly AppSettings S;

        public static void Open(AppSettings s, Window owner, string file = null)
        {
            if (_open == null || !_open.IsVisible) { _open = new HelpWindow(s); _open.Show(); }
            _open.Activate();
            if (file != null) _open.Go(file);
        }

        HelpWindow(AppSettings s)
        {
            S = s;
            Title = "YA-ROT – " + L.T("Aiuto");
            Width = 920; Height = 620; MinWidth = 560; MinHeight = 380;
            Background = Pal.B(Pal.Back);
            _ch = HelpText.Load(L.Code);
            _search = U.Box("", 240, L.T("Cerca"));
            _search.TextChanged += (_, _) => Filter();
            var top = new Border { Background = Pal.B(Pal.Track), Padding = new Thickness(12, 6) };
            var tl = new DockPanel();
            var t = new TextBlock { Text = "YA-ROT – " + L.T("Aiuto"), FontSize = 16, FontWeight = FontWeight.Bold, Foreground = Pal.B(Pal.BarFore), VerticalAlignment = VerticalAlignment.Center };
            var right = U.Row(_search, U.Pill(L.T("Esporta PDF"), ExportPdf, true));
            DockPanel.SetDock(right, Dock.Right); tl.Children.Add(right); tl.Children.Add(t);
            top.Child = tl;
            _index = new ListBox { ItemsSource = _ch, Width = 240, Margin = new Thickness(8), Background = Pal.B(Pal.Panel) };
            _index.SelectionChanged += (_, _) => { if (_index.SelectedItem is HelpChapter c) Show(c); };
            _body = new StackPanel { Spacing = 6, Margin = new Thickness(16, 10, 20, 20) };
            var sv = new ScrollViewer { Content = _body };
            var card = new Border { Background = Pal.B(Pal.Panel), BorderBrush = Pal.B(Pal.Border), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(10), Margin = new Thickness(0, 8, 8, 8), Child = sv };
            var dp = new DockPanel();
            DockPanel.SetDock(top, Dock.Top); dp.Children.Add(top);
            DockPanel.SetDock(_index, Dock.Left); dp.Children.Add(_index);
            dp.Children.Add(card);
            Content = dp;
            if (_ch.Count > 0) _index.SelectedIndex = 0;
            Closed += (_, _) => { if (_open == this) _open = null; };
        }

        public void Go(string file)
        {
            var c = _ch.FirstOrDefault(x => x.File.Equals(file, StringComparison.OrdinalIgnoreCase));
            if (c != null) _index.SelectedItem = c;
        }

        void Filter()
        {
            string q = (_search.Text ?? "").Trim();
            var list = q.Length < 2 ? _ch : _ch.Where(c => c.Lines.Any(l => l.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0)).ToList();
            _index.ItemsSource = list;
            if (list.Count > 0) _index.SelectedIndex = 0;
        }

        // ------------------------------------------------------------ markdown leggero → controlli

        static TextBlock Para(string text, double size, bool bold = false, Color? col = null)
        {
            var tb = new TextBlock { TextWrapping = TextWrapping.Wrap, FontSize = size, Foreground = Pal.B(col ?? Pal.Fore), FontWeight = bold ? FontWeight.Bold : FontWeight.Normal };
            var parts = Regex.Split(HelpText.Plain(text), @"(\*\*[^*]+\*\*)");
            foreach (var p in parts)
            {
                if (p.Length == 0) continue;
                if (p.StartsWith("**") && p.EndsWith("**")) tb.Inlines.Add(new Run(p.Trim('*')) { FontWeight = FontWeight.Bold });
                else tb.Inlines.Add(new Run(p));
            }
            return tb;
        }

        void Show(HelpChapter c)
        {
            _body.Children.Clear();
            string q = (_search.Text ?? "").Trim();
            foreach (var raw in c.Lines)
            {
                var l = raw.TrimEnd();
                if (l.Length == 0 || l.StartsWith("![") || l.StartsWith("<p") || l.StartsWith("<h") || l.StartsWith("<sub") || l.StartsWith("<img") || l.StartsWith("|---") || l.StartsWith("| |")) continue;
                Control ctl;
                if (l.StartsWith("### ")) ctl = Para(l.Substring(4), 15, true);
                else if (l.StartsWith("## ")) { ctl = Para(l.Substring(3), 17, true, Pal.Accent); ctl.Margin = new Thickness(0, 8, 0, 0); }
                else if (l.StartsWith("# ")) ctl = Para(l.Substring(2), 21, true);
                else if (l.TrimStart().StartsWith("- ")) { int ind = l.Length - l.TrimStart().Length; ctl = Para("•  " + l.TrimStart().Substring(2), 13.5); ctl.Margin = new Thickness(10 + ind * 6, 0, 0, 0); }
                else if (Regex.IsMatch(l.TrimStart(), @"^\d+\. ")) { int ind = l.Length - l.TrimStart().Length; ctl = Para(l.TrimStart(), 13.5); ctl.Margin = new Thickness(10 + ind * 6, 0, 0, 0); }
                else if (l.StartsWith("|"))
                {
                    var cells = l.Trim('|').Split('|').Select(x => x.Trim()).ToList();
                    var g = new Grid { ColumnDefinitions = new ColumnDefinitions(string.Join(",", cells.Select((_, i) => i == 0 ? "180" : "*"))) };
                    for (int i = 0; i < cells.Count; i++) { var p = Para(cells[i], 12.5, i == 0); p.Margin = new Thickness(0, 1, 10, 1); Grid.SetColumn(p, i); g.Children.Add(p); }
                    ctl = new Border { BorderBrush = Pal.B(Pal.Border), BorderThickness = new Thickness(0, 0, 0, 1), Child = g };
                }
                else if (l.StartsWith("```")) continue;
                else ctl = Para(l, 13.5);
                if (q.Length >= 2 && l.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0)
                    ctl = new Border { Background = Pal.B(Pal.A(70, Pal.Yellow)), CornerRadius = new CornerRadius(4), Child = ctl };
                _body.Children.Add(ctl);
            }
        }

        // ------------------------------------------------------------ PDF A4 con SkiaSharp

        async void ExportPdf()
        {
            try
            {
                string path = Path.Combine(AppSettings.DataDir, "YA-ROT-" + L.T("manuale") + "-" + MainWindow.Version + "-" + L.Code + ".pdf");
                var sp = StorageProvider;
                if (sp != null && sp.CanSave)
                {
                    var f = await sp.SaveFilePickerAsync(new Avalonia.Platform.Storage.FilePickerSaveOptions
                    {
                        SuggestedFileName = Path.GetFileName(path), DefaultExtension = "pdf",
                        FileTypeChoices = new[] { new Avalonia.Platform.Storage.FilePickerFileType("PDF") { Patterns = new[] { "*.pdf" } } }
                    });
                    if (f == null) return;
                    path = f.TryGetLocalPath() ?? path;
                }
                await Task.Run(() => HelpPdf.Write(path, HelpText.Load(L.Code)));
                Title = "YA-ROT – " + L.T("Aiuto") + " · PDF: " + path;
            }
            catch (Exception ex) { Title = "YA-ROT – PDF: " + ex.Message; ErrorLog.Write("PDF aiuto", ex); }
        }
    }

    /// <summary>Manuale in PDF A4: copertina, indice con le pagine, capitoli. Testo a capo misurato con SkiaSharp.</summary>
    public static class HelpPdf
    {
        const float W = 595, H = 842, M = 56;

        static SKTypeface Face(string text, bool bold)
        {
            var baseFace = SKTypeface.FromFamilyName(null, bold ? SKFontStyle.Bold : SKFontStyle.Normal) ?? SKTypeface.Default;
            foreach (var ch in text)
                if (ch > 0x2FF && !char.IsPunctuation(ch) && !char.IsWhiteSpace(ch) && !baseFace.ContainsGlyph(ch))
                {
                    var f = SKFontManager.Default.MatchCharacter(null, bold ? SKFontStyle.Bold : SKFontStyle.Normal, null, ch);
                    if (f != null) return f;
                }
            return baseFace;
        }

        static List<string> Wrap(string text, SKPaint p, float width)
        {
            var res = new List<string>();
            bool cjk = text.Any(c => c >= 0x3000);
            var words = cjk ? text.Select(c => c.ToString()).ToList() : text.Split(' ').ToList();
            string line = "";
            foreach (var w in words)
            {
                string t = line.Length == 0 ? w : line + (cjk ? "" : " ") + w;
                if (p.MeasureText(t) > width && line.Length > 0) { res.Add(line); line = w; }
                else line = t;
            }
            if (line.Length > 0) res.Add(line);
            return res;
        }

        public static void Write(string path, List<HelpChapter> chapters)
        {
            // due passaggi: il primo conta le pagine dei capitoli per l'indice
            var pages = Layout(null, chapters, null);
            using var fs = File.Create(path);
            using var doc = SKDocument.CreatePdf(fs, new SKDocumentPdfMetadata { Title = "YA-ROT", Author = "Costantino Cerrotta IC8TEM", Creator = "YA-ROT " + MainWindow.Version });
            Layout(doc, chapters, pages);
            doc.Close();
        }

        static List<int> Layout(SKDocument doc, List<HelpChapter> chapters, List<int> startPages)
        {
            var starts = new List<int>();
            int page = 0;
            SKCanvas c = null;
            float y = 0;
            void NewPage()
            {
                if (c != null) { Footer(c, page); doc?.EndPage(); }
                page++;
                c = doc?.BeginPage(W, H);
                y = M;
            }
            // copertina e indice
            NewPage();
            if (c != null)
            {
                using var bg = new SKPaint { Color = new SKColor(30, 41, 59) };
                c.DrawRect(0, 0, W, 250, bg);
                using var t1 = new SKPaint { Color = SKColors.White, TextSize = 40, IsAntialias = true, Typeface = Face("YA-ROT", true) };
                c.DrawText("YA-ROT", M, 120, t1);
                using var t2 = new SKPaint { Color = new SKColor(226, 232, 240), TextSize = 15, IsAntialias = true, Typeface = Face(L.T("Manuale d'uso"), false) };
                c.DrawText(L.T("Manuale d'uso") + " · " + MainWindow.Version, M, 156, t2);
                c.DrawText("Costantino Cerrotta IC8TEM", M, 182, t2);
                using var hi = new SKPaint { Color = SKColors.Black, TextSize = 18, IsAntialias = true, Typeface = Face(L.T("Indice"), true) };
                c.DrawText(L.T("Indice"), M, 300, hi);
                for (int i = 0; i < chapters.Count; i++)
                {
                    using var ti = new SKPaint { Color = new SKColor(40, 40, 40), TextSize = 12.5f, IsAntialias = true, Typeface = Face(chapters[i].Title, false) };
                    float yy = 330 + i * 22;
                    c.DrawText(chapters[i].Title, M, yy, ti);
                    if (startPages != null && i < startPages.Count) c.DrawText(startPages[i].ToString(), W - M - 20, yy, ti);
                }
            }
            foreach (var ch in chapters)
            {
                NewPage();
                starts.Add(page);
                foreach (var raw in ch.Lines)
                {
                    var l = raw.TrimEnd();
                    if (l.Length == 0) { y += 6; continue; }
                    if (l.StartsWith("![") || l.StartsWith("<") || l.StartsWith("|---") || l.StartsWith("| |") || l.StartsWith("```")) continue;
                    float size = 11; bool bold = false; float indent = 0; var col = new SKColor(30, 30, 30);
                    string text = l;
                    if (l.StartsWith("# ")) { text = l.Substring(2); size = 20; bold = true; }
                    else if (l.StartsWith("## ")) { text = l.Substring(3); size = 14.5f; bold = true; col = new SKColor(31, 111, 209); y += 6; }
                    else if (l.StartsWith("### ")) { text = l.Substring(4); size = 12.5f; bold = true; }
                    else if (l.TrimStart().StartsWith("- ")) { indent = 12 + (l.Length - l.TrimStart().Length) * 5; text = "•  " + l.TrimStart().Substring(2); }
                    else if (l.StartsWith("|")) text = string.Join("   ·   ", l.Trim('|').Split('|').Select(x => x.Trim()).Where(x => x != ""));
                    text = HelpText.Plain(text).Replace("**", "");
                    using var p = new SKPaint { Color = col, TextSize = size, IsAntialias = true, Typeface = Face(text, bold) };
                    foreach (var line in Wrap(text, p, W - 2 * M - indent))
                    {
                        if (y + size * 1.45f > H - M) NewPage();
                        y += size * 1.45f;
                        c?.DrawText(line, M + indent, y, p);
                    }
                }
            }
            if (c != null) { Footer(c, page); doc.EndPage(); }
            return starts;
        }

        static void Footer(SKCanvas c, int page)
        {
            if (c == null) return;
            using var p = new SKPaint { Color = new SKColor(140, 140, 140), TextSize = 9, IsAntialias = true };
            c.DrawText("YA-ROT " + MainWindow.Version + " · github.com/ic8tem/YA-ROT", M, H - 28, p);
            c.DrawText(page.ToString(), W - M - 10, H - 28, p);
        }
    }
}
