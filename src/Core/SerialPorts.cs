// YA-ROT - elenco delle porte seriali, aggiornato a ogni apertura della tendina (0.7.1).
// Su Linux e Mac si aggiungono i dispositivi USB che GetPortNames non sempre elenca (ttyUSB, ttyACM, /dev/serial/by-id, cu.*).
using System.IO.Ports;
using System.Text.RegularExpressions;
using Avalonia.Controls;

namespace YaRot
{
    public static class SerialPorts
    {
        public static List<string> List()
        {
            var set = new HashSet<string>(StringComparer.Ordinal);
            try { foreach (var p in SerialPort.GetPortNames()) set.Add(p); } catch { }
            if (!OperatingSystem.IsWindows())
            {
                void Add(string dir, string pattern)
                {
                    try { if (Directory.Exists(dir)) foreach (var f in Directory.GetFiles(dir, pattern)) set.Add(f); } catch { }
                }
                Add("/dev", "ttyUSB*"); Add("/dev", "ttyACM*"); Add("/dev/serial/by-id", "*");
                if (OperatingSystem.IsMacOS()) { Add("/dev", "cu.usb*"); Add("/dev", "cu.SLAB*"); Add("/dev", "cu.wch*"); }
                // le ttyS0…31 di Linux esistono quasi sempre anche senza porta: si tengono solo le prime quattro
                set.RemoveWhere(p => Regex.IsMatch(p, @"^/dev/ttyS([4-9]|\d\d)$"));
            }
            return set.OrderBy(p => Regex.Replace(p, @"\d+", m => m.Value.PadLeft(4, '0')), StringComparer.Ordinal).ToList();
        }

        /// <summary>Porta di serie: COM3 su Windows, altrove il primo adattatore USB trovato.</summary>
        public static string Default()
        {
            if (OperatingSystem.IsWindows()) return "COM3";
            var l = List();
            return l.FirstOrDefault(p => p.Contains("ttyUSB") || p.Contains("ttyACM") || p.Contains("cu.")) ?? l.FirstOrDefault() ?? "/dev/ttyUSB0";
        }

        /// <summary>Tendina delle porte che si aggiorna da sola quando si apre (porte USB collegate o tolte nel frattempo).</summary>
        public static ComboBox Combo(string current, double width)
        {
            var cb = new ComboBox { Width = width, FontSize = 12.5 };
            void Fill()
            {
                var sel = cb.SelectedItem as string ?? current;
                var l = List();
                if (!string.IsNullOrEmpty(sel) && !l.Contains(sel)) l.Insert(0, sel);
                cb.ItemsSource = l; cb.SelectedItem = sel;
            }
            Fill();
            cb.DropDownOpened += (_, _) => Fill();
            return cb;
        }
    }
}
