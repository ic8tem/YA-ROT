// YA-ROT - piccoli aiuti per costruire l'interfaccia nello stile di YA-NEC (pillole, riquadri bianchi, fascia scura).
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.Media;

namespace YaRot
{
    public static class U
    {
        /// <summary>Elementi di un elenco mostrati tradotti (il valore resta la chiave italiana).</summary>
        public static readonly IDataTemplate TrTemplate = new FuncDataTemplate<object>((o, _) => new TextBlock { Text = L.T(o?.ToString() ?? ""), FontSize = 12 });

        public static TextBlock Lbl(string text, double size = 12.5, bool bold = false, Color? color = null) => new TextBlock
        {
            Text = L.T(text), FontSize = size, FontWeight = bold ? FontWeight.Bold : FontWeight.Normal,
            Foreground = Pal.B(color ?? Pal.Fore), TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center
        };

        public static Border Card(string title, params Control[] children)
        {
            var sp = new StackPanel { Spacing = 5 };
            if (!string.IsNullOrEmpty(title)) sp.Children.Add(Lbl(title, 12.5, true, Pal.Muted));
            foreach (var c in children) if (c != null) sp.Children.Add(c);
            return new Border
            {
                Background = Pal.B(Pal.Panel), BorderBrush = Pal.B(Pal.Border), BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10), Padding = new Thickness(10, 7), Margin = new Thickness(0, 0, 0, 7), Child = sp
            };
        }

        public static StackPanel Row(params Control[] items)
        {
            var sp = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 5 };
            foreach (var c in items) if (c != null) sp.Children.Add(c);
            return sp;
        }

        /// <summary>Pillola di puntamento (zone, memorie, città, pulsanti rapidi): parte alla pressione, così con mappa e striscia
        /// aperte insieme il clic non va perso; i pulsanti che aprono finestre restano al rilascio (0.7.2).</summary>
        public static Button AimPill(string text, Action click, bool accent = false, Color? back = null, string tip = null)
        {
            var b = Pill(text, click, accent, back, tip);
            b.ClickMode = ClickMode.Press;
            return b;
        }

        public static Button Pill(string text, Action click, bool accent = false, Color? back = null, string tip = null)
        {
            var b = new Button
            {
                Content = L.T(text), CornerRadius = new CornerRadius(14), Padding = new Thickness(11, 3), FontSize = 12.5,
                BorderThickness = new Thickness(1), BorderBrush = Pal.B(accent || back.HasValue ? back ?? Pal.Accent : Pal.PillBorder),
                Background = Pal.B(back ?? (accent ? Pal.Accent : Pal.Pill)),
                Foreground = Pal.B(accent || back.HasValue ? Pal.Rgb(255, 255, 255) : Pal.PillFore),
                VerticalAlignment = VerticalAlignment.Center
            };
            if (accent || back.HasValue) b.Classes.Add("accento");
            if (tip != null) ToolTip.SetTip(b, L.T(tip));
            if (click != null) b.Click += (s, e) =>
            {
                DiagLog.Write("clic", text + (tip != null ? " · " + tip : ""));
                try { click(); }
                catch (Exception ex) { ErrorLog.Write("pulsante «" + text + "»", ex); }
            };
            return b;
        }

        public static TextBox Box(string text, double width, string watermark = null) => new TextBox
        {
            Text = text ?? "", Width = width, Watermark = L.T(watermark), FontSize = 12.5, VerticalAlignment = VerticalAlignment.Center
        };

        public static CheckBox Check(string text, bool value, Action<bool> changed = null)
        {
            var c = new CheckBox { Content = new TextBlock { Text = L.T(text), FontSize = 12.5, TextWrapping = TextWrapping.Wrap, Foreground = Pal.B(Pal.Fore) }, IsChecked = value };
            if (changed != null) c.IsCheckedChanged += (s, e) => changed(c.IsChecked == true);
            return c;
        }

        public static ComboBox Combo(IEnumerable<string> items, string selected, double width)
        {
            var list = items.ToList();
            return new ComboBox { ItemsSource = list, SelectedIndex = Math.Max(0, list.IndexOf(selected)), Width = width, FontSize = 12.5 };
        }

        public static double? Num(string s) =>
            double.TryParse((s ?? "").Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out double v) ? v : null;

        public static string F(double v, string fmt = "0.#") => v.ToString(fmt, CultureInfo.InvariantCulture);

        /// <summary>Riga "etichetta: controllo" per le finestre di impostazioni.</summary>
        public static Control Field(string label, Control c, string help = null)
        {
            var g = new Grid { ColumnDefinitions = new ColumnDefinitions("170,*"), Margin = new Thickness(0, 2) };
            var l = Lbl(label, 12.5); Grid.SetColumn(l, 0); g.Children.Add(l);
            Grid.SetColumn(c, 1); g.Children.Add(c);
            if (help != null) ToolTip.SetTip(g, L.T(help));
            return g;
        }
    }
}
