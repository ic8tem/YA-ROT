# Datos y archivos

Todo está en la carpeta **Dati** junto al programa, **nunca en AppData**. En Mac, junto a YA-ROT.app.

| Archivo | Contenido |
|---|---|
| `YA-ROT.json` | ajustes |
| `CALL3.TXT` | indicativos y localizadores |
| `ne_50m_*.geojson`, `ne_10m_*.geojson` | costas, tierras y fronteras (Natural Earth) |
| `satelliti.tle`, `satnogs_transmitters.json` | elementos keplerianos y frecuencias de los satélites |
| `orizzonte.txt` | horizonte del terreno |
| `registro.txt`, `errori.txt` | registro de órdenes y de errores |

## Varias instancias en el mismo PC
YA-ROT se puede abrir varias veces, por ejemplo una para el rotor de 2 m y otra para el de HF. Cada instancia tiene sus ajustes (`YA-ROT-2.json`, …) y su registro. Sin parámetros se toma el primer número libre; para fijarlo: `--istanza 2` (p. ej. `YA-ROT.exe --istanza 2`). Una nueva instancia parte de los ajustes de la primera, con los puertos UDP desplazados 10, la escucha WSJT-X y los relés apagados, y sin conectarse sola al rotor. El número aparece en el título, p. ej. **YA-ROT [2]**.

## Agradecimientos
Hamlib (protocolos de rotores; driver Prosistel de IZ7CRX), SGP.NET (MIT), CelesTrak, SatNOGS DB, Natural Earth, Copernicus DEM GLO-90 vía Open-Meteo, AirScout de DL2ALF, KMTronic, YAEC (Luna, Sol, radiofuentes), YA-NEC (temas y estilo).
