# Límites, overlap y horizonte

## Recorrido del rotor
Con **«Recorrido del driver»** marcado valen los límites del protocolo, como en Hamlib. Si tu rotor gira más o menos (450, 500, 540°…), desmárcalo y escribe los valores.

## Overlap
Si el rotor pasa de 360°, la misma dirección se alcanza de dos formas, por ejemplo 30° y 390°.
- Con **«Usar el overlap»** el programa elige el giro más corto desde la posición actual, dentro del recorrido y sin cruzar sectores prohibidos.
- Cuando el rotor está más allá de 360° (o por debajo de 0°) aparece el aviso **OVERLAP** en el mapa y en *Antena*.

## Sectores prohibidos
Uno por línea, como `120-150 tejado del vecino`, en grados geográficos en sentido horario. La antena **no apunta ni pasa** por ellos: la orden se rechaza con un aviso rojo, también desde AirScout, los logs y los programas FT8.

## Horizonte del terreno (opcional, informativo)
**Calcular desde el terreno** descarga cotas del **Copernicus DEM GLO-90** (ESA) vía Open-Meteo hasta 50 km y calcula la elevación del horizonte cada 2° de azimut, con la altura de la antena y la refracción estándar. Donde el horizonte supera el umbral, el mapa lo marca en **naranja**. El programa avisa pero **no te impide girar**.
