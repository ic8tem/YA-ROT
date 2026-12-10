# Rotores

| Protocolo | Rotores e interfaces | Recorrido por defecto |
|---|---|---|
| Prosistel | controladores D (solo azimut, ID A) y Combi-Track (az+el, ID A y B, décimas de grado) | 0–360° |
| GS-232A / GS-232B | Yaesu GS-232, k3ng, ERC, muchas interfaces Arduino | 0–450° |
| SPID Rot2Prog / Rot1Prog | Alfa SPID | −180…540° |
| EasyComm I / II | interfaces SatNOGS y Arduino | 0–360° |
| DCU-1 / Rotor-EZ | Hy-Gain DCU-1, Rotor-EZ, RotorCard | 0–360° |
| rotctld | cualquier rotor soportado por Hamlib, también en otro PC | leído del rotor |

Los protocolos están reescritos en C# a partir de los drivers de [Hamlib](https://github.com/Hamlib/Hamlib).

**Resolución**: 1° en GS-232, DCU-1, Prosistel D; 0,1° en Prosistel Combi-Track, EasyComm y rotctld; en SPID Rot2Prog la del controlador. Para parábolas elige un protocolo a la décima y baja el «umbral de seguimiento» (hasta 0,1°).

## Prosistel
- **Órdenes**: STX, ID, orden, CR. 9600 baudios, 8N1.
- **ID**: A para el azimut; para la elevación B (Combi-Track) o E (unidad D separada).
- **Multiplicador**: 1 para los modelos D, 10 para el Combi-Track.
- **STOP**: se envía un ángulo especial. Hamlib usa 997; los comentarios del driver citan también 977 (suave) y 999 (rápido). Compruébalo en el manual.

## Si el puerto no se abre
- **«usado por otro programa»**: cierra PstRotator, el programa de log u Omni-Rig;
- **«no existe»**: número de COM erróneo o cable desconectado.

## Lectura y corrección
- **Lectura de posición**: cada cuántos milisegundos se consulta el controlador (1000 por defecto).
- **Corrección de azimut**: se suma al azimut leído si el norte del rotor no es el norte verdadero.
- **Umbral de seguimiento**: en seguimiento el rotor solo se mueve si el desvío supera este valor.

## Prosistel con overlap

Los controladores Prosistel leen y aceptan siempre 0…359° y eligen ellos mismos la vuelta en la zona de overlap. En Ajustes › Rotor escribe el overlap configurado en el menú del controlador: YA-ROT sigue el paso por 0, muestra el recorrido real (por ejemplo 0…450°) y el recuadro OVERLAP. Con 0 la franja recuerda configurarlo.
