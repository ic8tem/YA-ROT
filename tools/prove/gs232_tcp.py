# Emulatore GS-232B via TCP per la prova della CI (come ARCO in LAN o un ESP32): M aaa, C, S, X1…X4
import socket, sys, time
port = int(sys.argv[1]) if len(sys.argv) > 1 else 4542
srv = socket.socket(); srv.setsockopt(socket.SOL_SOCKET, socket.SO_REUSEADDR, 1); srv.bind(("127.0.0.1", port)); srv.listen(2)
az, target, speed, t = 0.0, 0.0, 4, time.time()
log = open("/tmp/gs232_tcp.log", "w")
while True:
    c, _ = srv.accept(); buf = b""
    while True:
        try: d = c.recv(256)
        except Exception: break
        if not d: break
        buf += d
        while b"\r" in buf:
            line, buf = buf.split(b"\r", 1); cmd = line.decode(errors="ignore").strip()
            now = time.time(); step = (2 if speed == 1 else 8) * (now - t); t = now
            az = target if abs(target - az) <= step else az + step * (1 if target > az else -1)
            log.write(cmd + "\n"); log.flush()
            if cmd.startswith("M"): target = float(cmd[1:]); c.sendall(b"\r")
            elif cmd.startswith("X"): speed = int(cmd[1:] or 4); c.sendall(b"\r")
            elif cmd.startswith("S"): target = az; c.sendall(b"\r")
            elif cmd.startswith("C"): c.sendall(("AZ=%03d\r" % round(az)).encode())
            else: c.sendall(b"?>\r")
