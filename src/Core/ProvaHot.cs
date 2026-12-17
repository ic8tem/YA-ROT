// YA-ROT 1.0.4 - prova dell'HOT di NBMODES nel file di stato (voce 403 di NBMODES-IC8TEM), senza rotore e senza finestre:
//   YA-ROT --prova-hot <mio-locatore>
// Scrive un file di stato finto in una cartella temporanea «NBMODES-IC8TEM», lo fa leggere a StatusFileWatcher come fa il
// programma, e stampa i comandi che ne escono con l'HOT scelto da MsHot.Choose (lo stesso usato in MainWindow.OnRemoteCore).
using System.Globalization;

namespace YaRot
{
    public static class ProvaHot
    {
        public static void Run(string myGrid, TextWriter o)
        {
            if (!Locator.TryParse(myGrid, out var me)) { o.WriteLine("locatore non valido: " + myGrid); return; }
            string dir = Path.Combine(Path.GetTempPath(), "ya-rot-prova-hot-" + Environment.ProcessId, "NBMODES-IC8TEM");
            Directory.CreateDirectory(dir);
            string f = Path.Combine(dir, StatusFileWatcher.NbmodesFile);   // l'HOT c'e' solo qui (verifica 451 R5-5 di NBMODES)
            string fw = Path.Combine(dir, "wsjtx_status.txt");               // accanto, sempre di sei campi come WSJT-X
            var w = new StatusFileWatcher();
            var t = DateTime.UtcNow.AddMinutes(-10);
            string step = "";
            w.Command += c =>
            {
                if (c.Call == "") return;   // solo frequenza
                Locator.TryParse(c.Grid, out var p);
                double az = Geo.Azimuth(me, p), km = Geo.DistKm(me, p);
                string Txt(HotChoice h) => h == null ? "diretto" : $"HOT {h.Side} {h.Az:0}° (δ {h.Delta:0.#}°), altro HOT {h.AltSide} {h.AltAz:0}°{(h.FromFile ? " dal file" : " calcolato")}";
                o.WriteLine($"  {step}: {c.Source} {c.Call} {c.Grid} {c.Mode} · file HOT {(c.HotAz.HasValue ? c.HotAz.Value.ToString("0", CultureInfo.InvariantCulture) + " " + c.HotSide : "-")}" +
                            $" · diretto {az:0.0}° {km:0} km");
                o.WriteLine($"      con «HOT A»: {Txt(MsHot.Choose(az, km, "A", c.Source, c.Mode, c.HotAz, c.HotSide))}");
                o.WriteLine($"      con «Calcolo di YA-ROT»: {Txt(MsHot.Choose(az, km, "", c.Source, c.Mode, c.HotAz, c.HotSide))}");
            };
            void Write(string name, string line)
            {
                step = name;
                File.WriteAllText(f, line + "\r\n");
                File.WriteAllText(fw, string.Join(";", line.Split(';').Take(6)) + "\r\n");
                t = t.AddSeconds(5); File.SetLastWriteTimeUtc(f, t); File.SetLastWriteTimeUtc(fw, t);   // ogni scrittura con un'ora diversa
                o.WriteLine(name + ": " + line);
                w.Poll(new[] { fw, f });   // tutti e due, come il programma: wsjtx_status.txt si salta perche' c'e' nbmodes_status.txt
            }
            Write("1 prima lettura (nessun comando)", "144.36;MSK144;IK0ABC;26;MSK144;JN61");
            Write("2 HOT acceso in NBMODES", "144.36;MSK144;IK0ABC;26;MSK144;JN61;262;A;S");
            Write("3 cambia solo l'HOT", "144.36;MSK144;IK0ABC;26;MSK144;JN61;246;B;N");
            Write("4 riscritto uguale (nessun comando)", "144.36;MSK144;IK0ABC;26;MSK144;JN61;246;B;N");
            Write("5 HOT spento: riga di 6 campi", "144.36;MSK144;IK0ABC;26;MSK144;JN61");
            Write("6 FT8, 6 campi", "144.174;FT8;IK0ABC;-15;FT8;JN61");
            Write("7 campi HOT non validi (360)", "144.36;MSK144;IK0ABC;26;MSK144;JN61;360;A;S");
            Write("8 campi HOT non validi (lettera C)", "144.36;MSK144;IK0ABC;26;MSK144;JN61;262;C;S");
            Write("9 campi HOT non validi (testo)", "144.36;MSK144;IK0ABC;26;MSK144;JN61;abc;A;S");
            Write("10 HOT senza il lato (8 campi)", "144.36;MSK144;IK0ABC;26;MSK144;JN61;10;A");
            Write("11 HOT vicino al nord (mirror)", "50.28;MSK144;G4ABC;26;MSK144;IO91;3;B;N");
            o.WriteLine($"wsjtx_status.txt saltato accanto a nbmodes_status.txt: {StatusFileWatcher.ShadowedByNbmodes(fw)}; nbmodes_status.txt saltato: {StatusFileWatcher.ShadowedByNbmodes(f)}");
            // lettore vecchio (1.0.3): campi 2 e 5
            var old = "144.36;MSK144;IK0ABC;26;MSK144;JN61;262;A;S".Split(';');
            o.WriteLine($"lettore 1.0.3 sulla riga di 9 campi: DX {old[2]} locatore {old[5]}");
            o.WriteLine("tabella AMS (km → δ): " + string.Join(", ", new[] { 300.0, 500, 1000, 1300, 1500, 2050, 2100, 2400, 2600, 3000 }.Select(k => $"{k:0} {MsHot.AmsDelta(k):0.##}")));
            foreach (var k in new[] { 800.0, 1200, 2000 })
                o.WriteLine($"HOT verso 45° a {k:0} km: NBMODES A {MsHot.ProgramHot(45, k, "A", "NBMODES-IC8TEM").Az:0} B {MsHot.ProgramHot(45, k, "B", "NBMODES-IC8TEM").Az:0} · MSHV A {MsHot.ProgramHot(45, k, "A", "MSHV").Az:0} B {MsHot.ProgramHot(45, k, "B", "MSHV").Az:0}");
            o.WriteLine($"arrotondamento: 359,6 → {MsHot.Round360(359.6):0}, 10,5 → {MsHot.Round360(10.5):0}, -0,4 → {MsHot.Round360(-0.4):0}");
            try { Directory.Delete(Path.GetDirectoryName(dir), true); } catch { }
        }
    }
}
