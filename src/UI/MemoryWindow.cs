// YA-ROT - finestrella di una memoria di puntamento (1.1.4, IC8TEM 29/12/2026): nome e bersaglio (azimut, locatore
// o nominativo, che si cerca nel file dei locatori CALL3.TXT), con la direzione calcolata mentre si scrive.
// Si apre dal tasto destro sui pulsanti ★, da «★ +» e dal tasto destro sulla mappa.
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace YaRot
{
    public sealed class MemoryWindow : Window
    {
        public enum Esito { Annulla, Salva, Togli }
        public Esito Result = Esito.Annulla;
        public string NewName = "", NewTarget = "";
        int _seq;

        /// <summary>Apre la finestrella; con Salva i campi sono in NewName/NewTarget (un nominativo trovato diventa il suo locatore).</summary>
        public static async Task<MemoryWindow> Ask(Window owner, MainWindow m, Memory src, string title, bool canDelete)
        {
            var w = new MemoryWindow(m, src, title, canDelete);
            if (owner != null && owner.IsVisible) await w.ShowDialog(owner); else { var t = new TaskCompletionSource(); w.Closed += (_, _) => t.TrySetResult(); w.Show(); await t.Task; }
            return w;
        }

        /// <summary>Testo della direzione per un bersaglio: gradi, locatore (azimut e km) o nominativo (cercato).</summary>
        public static async Task<(string text, string grid)> Describe(MainWindow m, string t)
        {
            t = (t ?? "").Trim();
            LatLon me = Locator.TryParse(m.S.Locator, out var ml) ? ml : null;
            string Dir(LatLon p) => me != null ? $"{Geo.Azimuth(me, p):0}° · {Geo.DistKm(me, p):0} km" : L.T("manca il tuo locatore");
            if (t == "") return ("⚠ " + L.T("manca il bersaglio"), null);
            if (U.Num(t.TrimEnd('°')) is double a) return ($"→ {Geo.Norm360(a):0}°", null);
            if (Locator.TryParse(t, out var p)) return ("→ " + Dir(p), null);
            if (Memory.LooksLikeCall(t))
            {
                var g = await m.CallGridAsync(t);
                if (g != null && Locator.TryParse(g, out var q)) return ($"→ {t.ToUpperInvariant()} = {g} · " + Dir(q), g);
                return ("⚠ " + L.F("{0} non è nel file dei locatori: scrivi il locatore", t.ToUpperInvariant()), null);
            }
            return ("⚠ " + L.T("scrivi gradi, un locatore o un nominativo"), null);
        }

        MemoryWindow(MainWindow m, Memory src, string title, bool canDelete)
        {
            Title = L.T(title) + " – YA-ROT" + Instance.Tag;
            Width = 420; SizeToContent = SizeToContent.Height; CanResize = false;
            WindowStartupLocation = WindowStartupLocation.CenterOwner; Background = Pal.B(Pal.Back);
            var name = new TextBox { Text = src?.Name ?? "", FontSize = 13, Watermark = L.T("es. Monte Faito") };
            var tgt = new TextBox { Text = src?.Target ?? "", FontSize = 13, Watermark = L.T("95, JN70FQ o IK0ABC") };
            var info = U.Lbl("", 12, false, Pal.Muted);
            string grid = null;
            async void Upd()
            {
                int me = ++_seq;
                var (t, g) = await Describe(m, tgt.Text);
                if (me != _seq) return;
                info.Text = t; grid = g;
            }
            tgt.TextChanged += (_, _) => Upd();
            Upd();
            void Ok()
            {
                var t = (tgt.Text ?? "").Trim(); var n = (name.Text ?? "").Trim();
                if (grid != null && Memory.LooksLikeCall(t)) { if (n == "") n = t.ToUpperInvariant(); t = grid; }
                var c = new Memory { Name = n, Target = t }; Memory.Repair(c);
                if (c.Name == "") c.Name = c.Target;
                if (c.Name == "") { info.Text = "⚠ " + L.T("scrivi almeno il nome o il bersaglio"); return; }
                NewName = c.Name; NewTarget = c.Target; Result = Esito.Salva; Close();
            }
            name.KeyDown += (_, e) => { if (e.Key == Avalonia.Input.Key.Enter) Ok(); };
            tgt.KeyDown += (_, e) => { if (e.Key == Avalonia.Input.Key.Enter) Ok(); };
            KeyDown += (_, e) => { if (e.Key == Avalonia.Input.Key.Escape) Close(); };
            var buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, HorizontalAlignment = HorizontalAlignment.Right };
            if (canDelete) buttons.Children.Add(U.Pill("Togli la memoria", () => { Result = Esito.Togli; Close(); }, false, Pal.Red));
            buttons.Children.Add(U.Pill("Annulla", Close));
            buttons.Children.Add(U.Pill("Salva", Ok, true));
            Content = new StackPanel { Spacing = 8, Margin = new Thickness(14, 12), Children =
            {
                U.Field("Nome", name, null),
                U.Field("Azimut, locatore o nominativo", tgt, "Il nominativo si cerca nel file dei locatori (CALL3.TXT) e si salva come locatore"),
                info, buttons,
            } };
            Opened += (_, _) => { name.Focus(); name.SelectAll(); };
        }
    }
}
