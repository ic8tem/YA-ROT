// YA-ROT - taratura guidata del rotore (0.6.0, IC8TEM 10/12/2026), in tre passi:
//  1. nord vero: punta l'antenna su un riferimento di azimut noto (Sole, Luna, un locatore o un azimut scritto), poi «Calcola»:
//     correzione = azimut vero − azimut letto dal rotore; «Applica» la salva (Impostazioni › Rotore › Correzione azimut);
//  2. fondi corsa: prova i limiti del rotore e scrivi quelli veri (togliendo «Escursione dal driver»);
//  3. parcheggio: la posizione attuale dell'antenna diventa la posizione di parcheggio.
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace YaRot
{
    public sealed class CalibrationWindow : Window
    {
        static CalibrationWindow _open;
        readonly MainWindow M;
        AppSettings S => M.S;
        readonly TextBlock live = U.Lbl("", 13, true, Pal.Accent), result = U.Lbl("", 12.5), info2 = U.Lbl("", 12), info3 = U.Lbl("", 12);
        double? _newOffset;

        public static void Open(MainWindow m)
        {
            if (_open == null || !_open.IsVisible) { _open = new CalibrationWindow(m); _open.Show(); }
            _open.Activate();
        }

        CalibrationWindow(MainWindow m)
        {
            M = m;
            Title = "YA-ROT – " + L.T("taratura del rotore");
            Width = 620; SizeToContent = SizeToContent.Height; CanResize = false;
            Background = Pal.B(Pal.Back);
            var sp = new StackPanel { Spacing = 4, Margin = new Thickness(12) };

            // 1. nord vero
            string[] refs = { "Sole", "Luna", "Locatore", "Azimut scritto" };
            var cbRef = U.Combo(refs, "Sole", 150); cbRef.ItemTemplate = U.TrTemplate;
            var refText = U.Box("", 140, "JN61FW / 123.4");
            var calc = U.Pill("Calcola", () =>
            {
                var raw = M.Rot.RotorAz;
                if (!raw.HasValue) { result.Text = L.T("Il rotore non legge la posizione: collegalo (serve un controllore che risponde)."); return; }
                double? truth = null; string what = cbRef.SelectedItem as string ?? "";
                if (!Locator.TryParse(S.Locator, out var me)) { result.Text = L.T("Imposta il tuo locatore in Impostazioni › Stazione"); return; }
                var now = DateTime.UtcNow;
                if (what == "Sole") { var p = Sky.SunAt(now, me); if (p.El < 0) { result.Text = L.T("Il Sole è sotto l'orizzonte"); return; } truth = p.Az; }
                else if (what == "Luna") { var p = Sky.MoonAt(now, me, S.HeightM); if (p.El < 0) { result.Text = L.T("La Luna è sotto l'orizzonte"); return; } truth = p.Az; }
                else if (what == "Locatore") { if (Locator.TryParse((refText.Text ?? "").Trim(), out var q)) truth = Geo.Azimuth(me, q); }
                else truth = U.Num(refText.Text);
                if (!truth.HasValue) { result.Text = L.T("Scrivi il riferimento (locatore o azimut)"); return; }
                // l'antenna attiva può avere un offset rispetto al rotore: si tara la direzione del rotore
                double rotorTruth = Geo.Norm360(truth.Value - S.Antenna.Offset);
                double off = Geo.Norm360(rotorTruth - raw.Value + 180) - 180;
                _newOffset = Math.Round(off, 1);
                result.Text = L.F("Riferimento {0:0.0}° · letto {1:0.0}° · correzione proposta {2:+0.0;-0.0;0.0}° (ora {3:+0.0;-0.0;0.0}°)", truth.Value, raw.Value, _newOffset.Value, S.Rotor.AzOffset);
            }, true);
            var apply = U.Pill("Applica", () =>
            {
                if (!_newOffset.HasValue) return;
                S.Rotor.AzOffset = _newOffset.Value; S.Save();
                result.Text = L.F("Correzione azimut salvata: {0:+0.0;-0.0;0.0}°", S.Rotor.AzOffset);
                _newOffset = null;
            });
            sp.Children.Add(U.Card("1. Nord vero",
                U.Lbl("Punta l'antenna esattamente sul riferimento (al massimo del segnale per un beacon, con l'ombra o il rumore solare per il Sole), poi premi «Calcola».", 11.5, false, Pal.Muted),
                U.Row(U.Lbl("Riferimento", 12), cbRef, refText), live, U.Row(calc, apply), result));

            // 2. fondi corsa
            var (min, max, _, _) = M.Rot.Range;
            info2.Text = L.F("Escursione in uso: {0:0}…{1:0}°", min, max);
            sp.Children.Add(U.Card("2. Fondi corsa",
                U.Lbl("Porta il rotore a un fondo corsa con i comandi del controllore e leggi l'azimut qui sopra; se l'escursione vera è diversa, scrivila in Impostazioni › Limiti e orizzonte togliendo «Escursione dal driver».", 11.5, false, Pal.Muted),
                info2, U.Pill("Apri i limiti", M.OpenSettings)));

            // 3. parcheggio
            info3.Text = L.F("Parcheggio attuale: {0:0.0}°", S.Rotor.ParkAz);
            sp.Children.Add(U.Card("3. Parcheggio",
                U.Lbl("La posizione in cui l'antenna resta quando non la usi (vento, notte, chiusura del programma).", 11.5, false, Pal.Muted),
                info3, U.Pill("Usa la posizione attuale", () =>
                {
                    var g = M.Rot.GeoAz;
                    if (!g.HasValue) return;
                    S.Rotor.ParkAz = Math.Round(g.Value, 1); S.Save();
                    info3.Text = L.F("Parcheggio attuale: {0:0.0}°", S.Rotor.ParkAz);
                })));
            Content = sp;
            M.Refreshed += Refresh;
            Closed += (_, _) => { M.Refreshed -= Refresh; if (_open == this) _open = null; };
            Refresh();
        }

        void Refresh()
        {
            var raw = M.Rot.RotorAz; var geo = M.Rot.GeoAz;
            live.Text = raw.HasValue ? L.F("Rotore: letto {0:0.0}° · con la correzione {1:0.0}°", raw.Value, geo ?? raw.Value) : L.T("Rotore: posizione non letta");
        }
    }
}
