// YA-ROT - schede relè (come PstRotator, che usa le KMTronic): KMTronic WEB (HTTP), UDP e USB, Modbus RTU e Modbus TCP.
// KMTronic: comandi ASCII "FF" + canale (2 cifre esadecimali) + 00/01, per esempio http://192.168.1.199/FF0101 accende il
// relè 1; UDP sulla porta 12345 con gli stessi comandi (FF0000 = stato); USB a 9600 baud con i tre byte FF 01 01.
using System.Globalization;
using System.IO.Ports;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;

namespace YaRot
{
    public sealed class RelayBoard : IDisposable
    {
        readonly RelaySettings S;
        readonly object _lock = new object();
        HttpClient _http;
        SerialPort _sp;
        public bool[] State = new bool[16];
        public bool Online { get; private set; }
        public string Error { get; private set; } = "";
        public DateTime LastRead { get; private set; }
        public event Action Changed;

        public RelayBoard(RelaySettings s) { S = s; }
        int N => S.Channels > 8 ? 16 : 8;

        // ------------------------------------------------------------ comandi

        public async Task<bool> SetAsync(int ch, bool on)
        {
            if (ch < 1 || ch > N) return false;
            try
            {
                switch (S.Type)
                {
                    case "KMTronic WEB": await Http($"FF{ch:X2}{(on ? "01" : "00")}"); break;
                    case "KMTronic UDP": await Udp($"FF{ch:X2}{(on ? "01" : "00")}", false); break;
                    case "KMTronic USB": Serial(new byte[] { 0xFF, (byte)ch, (byte)(on ? 1 : 0) }, 0); break;
                    case "Modbus RTU": ModbusRtu(Coil(ch - 1, on), 8); break;
                    case "Modbus TCP": await ModbusTcp(Coil(ch - 1, on)); break;
                }
                State[ch - 1] = on; Online = true; Error = "";
                Changed?.Invoke();
                return true;
            }
            catch (Exception ex) { Online = false; Error = ex.Message; Changed?.Invoke(); return false; }
        }

        public async Task PollAsync()
        {
            try
            {
                bool[] st = null;
                switch (S.Type)
                {
                    case "KMTronic WEB":
                        {
                            string x = await Http("status.xml");
                            st = new bool[16];
                            foreach (Match m in Regex.Matches(x, @"<relay(\d+)>\s*([01])\s*</relay\d+>", RegexOptions.IgnoreCase))
                            {
                                int i = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
                                if (i >= 1 && i <= 16) st[i - 1] = m.Groups[2].Value == "1";
                            }
                            break;
                        }
                    case "KMTronic UDP":
                        {
                            string r = await Udp("FF0000", true);
                            var bits = new string((r ?? "").Where(c => c == '0' || c == '1').ToArray());
                            if (bits.Length >= 8) { st = new bool[16]; for (int i = 0; i < Math.Min(16, bits.Length); i++) st[i] = bits[i] == '1'; }
                            break;
                        }
                    case "KMTronic USB":
                        {
                            var r = Serial(new byte[] { 0xFF, 0x09, 0x00 }, N);
                            if (r != null) { st = new bool[16]; for (int i = 0; i < r.Length && i < 16; i++) st[i] = r[i] == 1; }
                            break;
                        }
                    case "Modbus RTU":
                        {
                            var r = ModbusRtu(ReadCoils(), 5 + (N + 7) / 8);
                            if (r != null && r.Length >= 3 + (N + 7) / 8) st = Bits(r, 3);
                            break;
                        }
                    case "Modbus TCP":
                        {
                            var r = await ModbusTcp(ReadCoils());
                            if (r != null && r.Length >= 2 + (N + 7) / 8) st = Bits(r, 2);
                            break;
                        }
                }
                if (st != null) { State = st; LastRead = DateTime.UtcNow; }
                Online = true; Error = "";
            }
            catch (Exception ex) { Online = false; Error = ex.Message; }
            Changed?.Invoke();
        }

        bool[] Bits(byte[] r, int start)
        {
            var st = new bool[16];
            for (int i = 0; i < N; i++) st[i] = (r[start + i / 8] >> (i % 8) & 1) == 1;
            return st;
        }

        // ------------------------------------------------------------ trasporti

        async Task<string> Http(string path)
        {
            if (_http == null)
            {
                _http = new HttpClient { Timeout = TimeSpan.FromSeconds(4) };
                if (!string.IsNullOrEmpty(S.User))
                    _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic",
                        Convert.ToBase64String(Encoding.ASCII.GetBytes(S.User + ":" + S.Password)));
            }
            return await _http.GetStringAsync($"http://{S.Host}:{S.Port}/{path}");
        }

        async Task<string> Udp(string cmd, bool reply)
        {
            using var c = new UdpClient();
            c.Client.ReceiveTimeout = 1500;
            var b = Encoding.ASCII.GetBytes(cmd);
            int port = S.Port == 80 ? 12345 : S.Port;
            await c.SendAsync(b, b.Length, S.Host, port);
            if (!reply) return "";
            var t = c.ReceiveAsync();
            if (await Task.WhenAny(t, Task.Delay(1500)) != t) throw new IOException("la scheda non risponde");
            return Encoding.ASCII.GetString(t.Result.Buffer);
        }

        byte[] Serial(byte[] tx, int replyLen)
        {
            lock (_lock)
            {
                if (_sp == null || !_sp.IsOpen)
                {
                    _sp = new SerialPort(S.SerialPort, S.Baud, Parity.None, 8, StopBits.One) { ReadTimeout = 600, WriteTimeout = 600 };
                    _sp.Open();
                }
                _sp.DiscardInBuffer();
                _sp.Write(tx, 0, tx.Length);
                if (replyLen <= 0) return null;
                var r = new byte[replyLen]; int got = 0;
                var until = DateTime.UtcNow.AddMilliseconds(800);
                while (got < replyLen && DateTime.UtcNow < until)
                {
                    if (_sp.BytesToRead > 0) got += _sp.Read(r, got, Math.Min(_sp.BytesToRead, replyLen - got));
                    else Thread.Sleep(5);
                }
                if (got < replyLen) throw new IOException("la scheda non risponde");
                return r;
            }
        }

        // Modbus: PDU (funzione + dati), indirizzo dello slave e CRC solo per RTU
        byte[] Coil(int coil, bool on) => new byte[] { 0x05, (byte)(coil >> 8), (byte)coil, (byte)(on ? 0xFF : 0x00), 0x00 };
        byte[] ReadCoils() => new byte[] { 0x01, 0x00, 0x00, 0x00, (byte)N };

        byte[] ModbusRtu(byte[] pdu, int replyLen)
        {
            var f = new List<byte> { (byte)S.ModbusAddress }; f.AddRange(pdu);
            ushort crc = Crc(f.ToArray()); f.Add((byte)crc); f.Add((byte)(crc >> 8));
            return Serial(f.ToArray(), replyLen);
        }

        async Task<byte[]> ModbusTcp(byte[] pdu)
        {
            using var c = new TcpClient();
            var conn = c.ConnectAsync(S.Host, S.Port == 80 ? 502 : S.Port);
            if (await Task.WhenAny(conn, Task.Delay(3000)) != conn) throw new IOException("Modbus TCP non risponde");
            var ns = c.GetStream(); ns.ReadTimeout = 2000;
            var f = new List<byte> { 0, 1, 0, 0, 0, (byte)(pdu.Length + 1), (byte)S.ModbusAddress }; f.AddRange(pdu);
            await ns.WriteAsync(f.ToArray(), 0, f.Count);
            var buf = new byte[260];
            int n = await ns.ReadAsync(buf, 0, buf.Length);
            if (n < 9) throw new IOException("risposta Modbus corta");
            return buf.Skip(7).Take(n - 7).ToArray();   // funzione + dati
        }

        static ushort Crc(byte[] d)
        {
            ushort crc = 0xFFFF;
            foreach (var b in d)
            {
                crc ^= b;
                for (int i = 0; i < 8; i++) crc = (crc & 1) != 0 ? (ushort)((crc >> 1) ^ 0xA001) : (ushort)(crc >> 1);
            }
            return crc;
        }

        public void Dispose()
        {
            try { _sp?.Close(); } catch { }
            _sp = null; _http?.Dispose(); _http = null;
        }
    }
}
