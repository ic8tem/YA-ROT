# Relay board

YA-ROT drives a network or USB relay board, as PstRotator does with KMTronic boards: it selects the antenna, switches fixed antennas by sector, selects the band read from FT8 programs and blocks transmission while the rotator turns.

## Supported boards

| Type | Connection | Notes |
|---|---|---|
| KMTronic WEB | network, HTTP port 80 | W8CR (8 relays) and W16CR (16 relays); factory address 192.168.1.199, user and password admin / admin |
| KMTronic UDP | network, port 12345 | same commands as the web page, faster |
| KMTronic USB | serial 9600 baud | USB boards with 1, 2, 4, 8 relays |
| Modbus RTU | RS-485 serial | generic boards: function 05 to write, 01 to read coils |
| Modbus TCP | network, port 502 | as above, over the network |

Switch the module on in **Settings › Views and modules › Relay board**. When it is off it is not shown and opens no connection.

## Settings › Relays
- **Type and channels**: 8 or 16 relays.
- **IP address and port**, **user and password**: those of the board web page.
- **Serial port and baud**: for USB and Modbus RTU boards.
- **Test the board**: reads the relay state and tells you whether the board answers.

For each relay you write a **name** and one or more rules:
- **Antenna**: the relay switches on when you point with that antenna ("Point with"). With several antennas on the same rotator, YA-ROT switches the right coax by itself.
- **Sector (°)**: for example `300-60`. The relay switches on when the chosen azimuth falls in the sector. For fixed antennas: verticals, yagis pointed north and south, etc.
- **Bands (MHz)**: for example `144` or `14 21 28`. The relay switches on when WSJT-X, JTDX, MSHV or NBMODES-IC8TEM move to that band (the integer part of the frequency is used).
- **TX**: transmit inhibit. The relay stays on while the rotator turns: connect it to the PTT-inhibit input of the amplifier or transceiver.

Other options:
- **Interlock**: only one antenna or sector relay on at a time. YA-ROT switches off first, then on, so two antennas are never connected together.
- **Fixed sector antennas also without a rotator**: if the rotator is not connected, pointing (click on the map, zone, FT8 station) only selects the sector relay.
- **Switch all relays off at start**.

## In the strips
The numbered buttons switch the relays on and off by hand (green = on). Below them is the board state: filled dot if it answers, empty if it does not. When the rotator turns and a TX relay is on, **TX blocked: rotator turning** appears in red.

## Commands used
KMTronic WEB: `http://IP/FF0101` switches relay 1 on, `FF0100` off, `FF0000` reads the state. KMTronic UDP uses the same strings on port 12345. KMTronic USB uses the bytes `FF 01 01` / `FF 01 00`. Modbus: function 05 (write coil) and 01 (read coils), CRC16 for RTU.
