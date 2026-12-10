# Placa de relés

YA-ROT maneja una placa de relés de red o USB, como PstRotator con las placas KMTronic: elección de antena, antenas fijas por sectores, banda leída de los programas FT8 y bloqueo de la transmisión mientras gira el rotor.

| Tipo | Conexión | Notas |
|---|---|---|
| KMTronic WEB | red, HTTP puerto 80 | W8CR (8 relés) y W16CR (16 relés); dirección de fábrica 192.168.1.199, admin / admin |
| KMTronic UDP | red, puerto 12345 | mismas órdenes que la página web, más rápido |
| KMTronic USB | serie 9600 baudios | placas USB de 1, 2, 4, 8 relés |
| Modbus RTU | serie RS-485 | placas genéricas: función 05 para escribir, 01 para leer |
| Modbus TCP | red, puerto 502 | igual, por red |

El módulo se activa en **Ajustes › Vistas y módulos › Placa de relés**.

## Ajustes › Relés
Tipo y canales (8 o 16), dirección IP y puerto, usuario y contraseña, puerto serie y baudios; **Probar la placa** comprueba que responde. Para cada relé un **nombre** y reglas:
- **Antena**: se enciende cuando apuntas con esa antena;
- **Sector (°)**, p. ej. `300-60`: se enciende cuando el azimut cae en el sector (antenas fijas);
- **Bandas (MHz)**, p. ej. `144` o `14 21 28`: se enciende cuando los programas FT8 pasan a esa banda;
- **TX**: bloqueo de transmisión, encendido mientras gira el rotor (conéctalo al PTT-inhibit del amplificador o del equipo).

**Enclavamiento**: un solo relé de antena o sector encendido (primero apaga, luego enciende). **Antenas fijas por sectores también sin rotor**. **Apagar todos los relés al iniciar**.

## En las barras
Los botones numerados encienden y apagan los relés a mano (verde = encendido). Debajo, el estado de la placa; si el rotor gira con un relé TX encendido aparece en rojo **TX bloqueada: el rotor gira**.
