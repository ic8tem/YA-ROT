// YA-ROT - collegamento seriale con letture a tempo (fino a un terminatore o a un numero di byte).
using System.Diagnostics;
using System.IO.Ports;
using System.Text;

namespace YaRot
{
    public sealed class SerialLink : IDisposable
    {
        SerialPort _p;
        public Action<string> Trace;

        public void Open(string port, int baud, bool dtr, bool rts)
        {
            _p = new SerialPort(port, baud, Parity.None, 8, StopBits.One)
            {
                Handshake = Handshake.None, DtrEnable = dtr, RtsEnable = rts,
                ReadTimeout = 200, WriteTimeout = 1000, Encoding = Encoding.ASCII
            };
            try { _p.Open(); }
            catch (UnauthorizedAccessException)
            {
                if (!OperatingSystem.IsWindows())
                    throw new IOException(L.F("{0}: permesso negato. Su Linux aggiungi l'utente al gruppo dialout (sudo usermod -aG dialout $USER) e rientra nella sessione; oppure la porta è usata da un altro programma", port));
                throw new IOException(port + " è già usata da un altro programma (PstRotator, un software di log, Omni-Rig…)");
            }
            catch (FileNotFoundException) { throw new IOException(port + " non esiste: numero di porta sbagliato o cavo scollegato"); }
        }

        public void Discard() { try { _p.DiscardInBuffer(); } catch { } }

        public void Write(byte[] b)
        {
            Trace?.Invoke("TX " + Show(b));
            _p.Write(b, 0, b.Length);
        }

        public void Write(string s) => Write(Encoding.ASCII.GetBytes(s));

        /// <summary>Legge fino al terminatore compreso; null se non arriva niente nel tempo.</summary>
        public byte[] ReadUntil(byte term, int timeoutMs)
        {
            var rx = new List<byte>();
            var sw = Stopwatch.StartNew();
            while (sw.ElapsedMilliseconds < timeoutMs)
            {
                int n = _p.BytesToRead;
                if (n > 0)
                {
                    var b = new byte[n]; _p.Read(b, 0, n);
                    foreach (var x in b) { rx.Add(x); if (x == term) { Trace?.Invoke("RX " + Show(rx.ToArray())); return rx.ToArray(); } }
                }
                else Thread.Sleep(5);
            }
            if (rx.Count > 0) { Trace?.Invoke("RX (senza terminatore) " + Show(rx.ToArray())); return rx.ToArray(); }
            Trace?.Invoke("RX nessuna risposta in " + timeoutMs + " ms");
            return null;
        }

        /// <summary>Legge esattamente count byte; null se non arrivano in tempo.</summary>
        public byte[] ReadCount(int count, int timeoutMs)
        {
            var rx = new List<byte>();
            var sw = Stopwatch.StartNew();
            while (sw.ElapsedMilliseconds < timeoutMs && rx.Count < count)
            {
                int n = Math.Min(_p.BytesToRead, count - rx.Count);
                if (n > 0) { var b = new byte[n]; _p.Read(b, 0, n); rx.AddRange(b); }
                else Thread.Sleep(5);
            }
            Trace?.Invoke(rx.Count == count ? "RX " + Show(rx.ToArray()) : $"RX incompleta ({rx.Count}/{count} byte)");
            return rx.Count == count ? rx.ToArray() : null;
        }

        public static string Show(byte[] d) => string.Concat(d.Select(b => b switch
        {
            0x02 => "<STX>", 0x0D => "<CR>", 0x0A => "<LF>",
            >= 0x20 and < 0x7F => ((char)b).ToString(),
            _ => $"<{b:X2}>"
        }));

        public void Dispose() { try { _p?.Close(); } catch { } try { _p?.Dispose(); } catch { } _p = null; }
    }
}
