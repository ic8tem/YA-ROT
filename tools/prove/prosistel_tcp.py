# Emulatore di un controllore Prosistel CBOX (documento «USB-RS232 philosophy», firmware 3.22) via TCP, per la CI:
# V, L (19 parametri), ?, G<angolo>, G977/G999, S, M. Posizione relativa 0…359; limiti assoluti 0…500, sud-stop.
import socket, sys, time
port = int(sys.argv[1]) if len(sys.argv) > 1 else 20108
srv = socket.socket(); srv.setsockopt(socket.SOL_SOCKET, socket.SO_REUSEADDR, 1); srv.bind(("127.0.0.1", port)); srv.listen(2)
log = open("/tmp/prosistel_tcp.log", "w")
pos, target, t = 0.0, 0.0, time.time()
def rep(idc, cmd, data): return b"\x02" + f"{idc},{cmd},{data}".encode() + b"\r"
while True:
    c, _ = srv.accept(); buf = b""
    while True:
        try: d = c.recv(256)
        except Exception: break
        if not d: break
        buf += d
        while b"\r" in buf:
            line, buf = buf.split(b"\r", 1)
            line = line[line.rfind(b"\x02") + 1:].decode(errors="ignore")
            now = time.time(); step = 6 * (now - t); t = now
            diff = ((target - pos + 540) % 360) - 180
            pos = target if abs(diff) <= step else (pos + step * (1 if diff > 0 else -1)) % 360
            log.write(line + "\n"); log.flush()
            if len(line) < 2: continue
            idc, cmd = line[0], line[1:]
            if cmd == "V": c.sendall(rep(idc, "V", "00322"))
            elif cmd == "L": c.sendall(rep(idc, "L", ",".join([f"{round(pos):03d}", "B" if pos != target else "R", "00001", "00000", "00500", "01829", "00001", "00100", "00010", "00010", "00030", "00001", "01829", "00000", "00001", "00002", "03049", "00000", "08000"])))
            elif cmd == "?": c.sendall(rep(idc, "?", f"{round(pos):03d},{'B' if abs(pos - target) > 0.5 else 'R'}"))
            elif cmd.startswith("G"):
                v = int(cmd[1:] or 0)
                if v in (977, 999): target = pos; c.sendall(rep(idc, "G", "R"))
                elif 0 <= v <= 359: target = float(v); c.sendall(rep(idc, "G", "R"))
                else: c.sendall(rep(idc, "G", "E"))
            elif cmd in ("S", "M"): c.sendall(rep(idc, cmd, "R"))
            elif cmd == "W":
                c.sendall(rep(idc, "W", "R"))
                vals = []
                for k in range(15):
                    c.sendall(b"N")
                    v = b""
                    while not v.endswith(b"\r"): v += c.recv(1)
                    vals.append(v.strip().decode())
                c.sendall(b"\r"); log.write("W " + ",".join(vals) + "\n"); log.flush()
            else: c.sendall(rep(idc, cmd[:1], "E,00010"))
