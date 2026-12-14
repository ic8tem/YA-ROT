// YA-ROT - collegamento seriale con letture a tempo (fino a un terminatore o a un numero di byte).
using System.Diagnostics;
using System.IO.Ports;
using System.Text;

namespace YaRot
{
    public sealed class SerialLink : IDisposable
    {
        SerialPort _p;
        // 0.7.6: stesso protocollo anche via rete TCP (ARCO in LAN, ESP32/NodeMCU, ser2net, convertitori seriale-Ethernet)
        System.Net.Sockets.TcpClient _tcp;
        System.Net.Sockets.NetworkStream _ns;
        public Action<string> Trace;

        public void OpenTcp(string host, int port)
        {
            _tcp = new System.Net.Sockets.TcpClient { NoDelay = true, ReceiveTimeout = 200, SendTimeout = 1000 };
            try
            {
                if (!_tcp.ConnectAsync(host, port).Wait(4000)) throw new TimeoutException();
            }
            catch (Exception ex) when (ex is TimeoutException || ex is AggregateException || ex is System.Net.Sockets.SocketException)
            {
                _tcp.Dispose(); _tcp = null;
                throw new IOException(L.F("{0}:{1} non risponde (indirizzo o porta sbagliati, apparecchio spento o porta TCP non attiva)", host, port));
            }
            _ns = _tcp.GetStream();
            Trace?.Invoke($"rete TCP {host}:{port}");
        }

        int Available => _ns != null ? _tcp.Available : _p.BytesToRead;
        int ReadSome(byte[] b, int n) => _ns != null ? _ns.Read(b, 0, n) : _p.Read(b, 0, n);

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

        public void Discard()
        {
            try
            {
                if (_ns != null) { var b = new byte[256]; while (_tcp.Available > 0) _ns.Read(b, 0, Math.Min(b.Length, _tcp.Available)); }
                else _p.DiscardInBuffer();
            }
            catch { }
        }

        public void Write(byte[] b)
        {
            Trace?.Invoke("TX " + Show(b));
            if (_ns != null) _ns.Write(b, 0, b.Length); else _p.Write(b, 0, b.Length);
        }

        public void Write(string s) => Write(Encoding.ASCII.GetBytes(s));

        /// <summary>Legge fino al terminatore compreso; null se non arriva niente nel tempo.</summary>
        public byte[] ReadUntil(byte term, int timeoutMs)
        {
            var rx = new List<byte>();
            var sw = Stopwatch.StartNew();
            while (sw.ElapsedMilliseconds < timeoutMs)
            {
                int n = Available;
                if (n > 0)
                {
                    var b = new byte[n]; n = ReadSome(b, n); Array.Resize(ref b, n);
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
                int n = Math.Min(Available, count - rx.Count);
                if (n > 0) { var b = new byte[n]; n = ReadSome(b, n); rx.AddRange(b.Take(n)); }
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

        public void Dispose() { try { _ns?.Dispose(); } catch { } try { _tcp?.Dispose(); } catch { } _ns = null; _tcp = null; try { _p?.Close(); } catch { } try { _p?.Dispose(); } catch { } _p = null; }
    }
}
