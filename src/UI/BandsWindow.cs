// YA-ROT - in quali bande gira ogni rotore (1.1.3, IC8TEM 29/12/2026): una riga per rotore (principale e rotori in più)
// con le bande da spuntare e le scelte rapide. Si chiede al primo avvio e si riapre da Impostazioni › Rotore.
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace YaRot
{
    public sealed class BandsWindow : Window
    {
        public BandsWindow(MainWindow m)
        {
            var S = m.S;
            Title = L.T("In quali bande girano i rotori") + " – YA-ROT" + Instance.Tag;
            Width = 620; SizeToContent = SizeToContent.Height; MaxHeight = 760; CanResize = true;
            WindowStartupLocation = WindowStartupLocation.CenterOwner; Background = Pal.B(Pal.Back);
            var sp = new StackPanel { Spacing = 10, Margin = new Thickness(14, 12) };
            sp.Children.Add(U.Lbl("Su quali bande deve girare ogni rotore? Sulle altre bande i comandi dei programmi (WSJT-X, JTDX, MSHV, NBMODES, N1MM…) e gli inseguimenti non lo muovono: per esempio, sulle bande basse con le verticali è inutile girare la direttiva. I comandi dati a mano girano sempre. Nessuna banda spuntata = tutte.", 12, false, Pal.Fore));
            var rows = new List<(RotorSettings r, List<CheckBox> boxes)>();
            void Row(string name, RotorSettings r)
            {
                var boxes = new List<CheckBox>();
                var wrap = new WrapPanel();
                foreach (var b in Bands.All)
                {
                    var c = new CheckBox { Content = b.Key, IsChecked = r.Bands.Contains(b.Key), Margin = new Thickness(0, 0, 8, 0), FontSize = 12, Tag = b.Key };
                    boxes.Add(c); wrap.Children.Add(c);
                }
                void Set(IEnumerable<string> keys) { var k = keys.ToHashSet(); foreach (var c in boxes) c.IsChecked = k.Contains((string)c.Tag); }
                var quick = new WrapPanel { Children =
                {
                    U.Pill("Tutte", () => Set(Array.Empty<string>())),
                    U.Pill("HF alte (20–10 m)", () => Set(Bands.HfHigh)),
                    U.Pill("HF alte + 6 m", () => Set(Bands.HfHigh.Append("6 m"))),
                    U.Pill("VHF e su (6 m…)", () => Set(Bands.VhfUp)),
                    U.Pill("Solo 2 m", () => Set(new[] { "2 m" })),
                } };
                foreach (var q in quick.Children) q.Margin = new Thickness(0, 0, 4, 4);
                sp.Children.Add(new Border
                {
                    Background = Pal.B(Pal.Panel), BorderBrush = Pal.B(Pal.Border), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(10), Padding = new Thickness(10, 8),
                    Child = new StackPanel { Spacing = 4, Children = { U.Lbl(name, 13, true, Pal.Fore), wrap, quick } }
                });
                rows.Add((r, boxes));
            }
            Row(L.F("Rotore principale ({0})", m.Rot.MainName), S.Rotor);
            foreach (var x in S.ExtraRotors.Where(x => x.Enabled).Take(RotorController.MaxFollowers))
                Row(x.Name is { Length: > 0 } n ? n : L.T("Rotore in più"), x.R);
            var ok = U.Pill("Salva", () =>
            {
                foreach (var (r, boxes) in rows) r.Bands = boxes.Where(c => c.IsChecked == true).Select(c => (string)c.Tag).ToList();
                S.BandsAsked = true; S.Save();
                m.Log(L.F("bande dei rotori: {0}", string.Join(" · ", rows.Select(x => Bands.Summary(x.r)))), true);
                m.BandsChanged();
                Close();
            }, true);
            var cancel = U.Pill("Annulla", () => Close());
            var bar = U.Row(cancel, ok); bar.HorizontalAlignment = HorizontalAlignment.Right;
            sp.Children.Add(bar);
            Content = new ScrollViewer { Content = sp };
        }
    }
}
