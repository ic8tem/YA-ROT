# Otros programas: AirScout, FT8, logs

| Programa | Puerto | Qué hace |
|---|---|---|
| **AirScout** | UDP 9872 | sigue a los aviones para aircraft scatter, también **sin rotor de elevación** |
| **Win-Test** (y AirScout en modo Win-Test) | UDP 9871 | SETAZIMUTH |
| **PstRotator UDP** (logs, trackers, SatDump…) | UDP 12000 | `<PST><AZIMUTH>…</AZIMUTH></PST>`, ELEVATION, STOP, QRA; responde a AZ? y EL? en el puerto 12001 |
| **N1MM Logger+** | UDP 12040 | mensajes del rotor (goazi, stop) |
| **WSJT-X, JTDX, MSHV** | UDP 2237 (apagado por defecto) | DX Call, DX Grid y frecuencia del mensaje Status |
| **WSJT-X, JTDX, NBMODES-IC8TEM, MSHV** | archivos de estado | `wsjtx_status.txt` y `mshv_status.txt` |

## AirScout
En AirScout, **Options › Track**: elige la salida UDP **«AirScout»** (puerto 9872) o **«Win-Test»** (9871) y activa el seguimiento. AirScout envía también el azimut solo, así que YA-ROT sigue al avión aunque no haya módulo de elevación.

## Programas FT8
Un doble clic en una decodificación de WSJT-X, JTDX, NBMODES-IC8TEM o MSHV escribe indicativo y localizador del DX en el archivo de estado. YA-ROT lo lee cada segundo, muestra la estación en verde y, con **«Girar hacia la estación elegida»**, gira la antena respetando sectores prohibidos y recorrido. Si falta el localizador lo busca en el CALL3.TXT. La frecuencia mueve los **relés de banda**. Para **MSHV** añade en los ajustes la carpeta de su `mshv_status.txt`.

La escucha UDP en el puerto 2237 está apagada por defecto; con una dirección multicast como 224.0.0.1 se comparte el puerto. Con **«Aceptar órdenes»** apagado, YA-ROT muestra lo que llega sin mover la antena.

## Control externo rotctld (Hamlib)

YA-ROT hace de servidor rotctld en el puerto TCP 4533 (Ajustes › UDP y FT8): Gpredict, rotctl -m 2, SatDump, Log4OM, CQRLOG y los demás programas Hamlib leen la posición y mandan el rotor, sea cual sea. En Gpredict: Edit › Preferences › Interfaces › Rotators, host localhost, puerto 4533. Comandos: p, P az el, S, K, M, _, \dump_state. Por defecto solo desde este PC; hay una opción para la red local. Si el rotor es también un rotctld en el puerto 4533 de este PC, YA-ROT usa el 4534.
