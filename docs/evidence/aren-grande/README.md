# Mapa grande: Arén con Sobrecastell y Berganuy (24-12-2026)

**WIP para jugar** en `task/aren-calidad-rendimiento`. Pedido por el usuario: un mapa grande con los tres pueblos y uno pequeño solo con Arén. Sigue a [aren-sobrecastell](../aren-sobrecastell/README.md); los mapas `aren_sobrecastell` y `aren_berganuy` de ese informe quedan retirados.

## Qué hay

- **Grande:** `aren_grande`, 4660 × 2340 m, Conquista 32 contra 32, 30 minutos, seis banderas (cuatro en Arén, una en Sobrecastell y otra en Berganuy). **Pequeño:** `aren_real`, solo Arén. `aren_1936` sigue igual.
- **Salidas:** República en lo alto de Arén, junto a la fuente vieja; Nacionales en la N-230, junto a la gasolinera.
- **Carreteras:** N-230 con dos carriles y rayas; A-2614 en su sitio. A Berganuy, la pista de verdad (4 km). A Sobrecastell, por la ladera, bajando del castillo o por la nacional y la A-2614.
- **Fuente vieja:** terraza empedrada, fuente de dos caños, lavadero y puente.
- **Nacional:** gasolinera con marquesina, tienda, bar restaurante, pizzería, hostal y apartamentos. Persianas y marcos lisos en vez de sillares.
- **Sobrecastell rehecho:** casas de piedra, naves largas, silos, cochera, huertos, arroyo y ermita en ruinas.

## Con fuente e inventado

- **Con fuente:** relieve (MDT25), plantas de Arén (Catastro), carreteras, caminos y contornos de los otros dos pueblos (OpenStreetMap).
- **Aproximado a ojo**, mirando el sitio en Google Maps y Street View sin copiar ni calcar: gasolinera, naves y ermita.
- **Inventado:** alturas, fachadas, interiores, uso de cada casa, forma de la fuente, del lavadero y del puente, rótulos (genéricos), campos, muros, rocas y árboles. La batalla no representa un combate documentado.
- **Se ha tocado Arén en un punto:** la terraza de la fuente (14–28, 192–200) está nivelada y se quitaron nueve árboles y matas inventados que la tapaban. No se movió ningún edificio ni calle.

## IA y vehículos

- Una escuadra por bando se dedica a los pueblos lejanos: empieza por el que tiene más a mano que el enemigo, lo guarda cuatro minutos y va al siguiente (`Commander.Expedition`). Solo actúa en mapas con banderas a más de 800 m de las demás.
- Nadie coge un vehículo si a pie llega antes. En `aren_real` y `aren_1936` los vehículos republicanos solo salían dando 3,5 km de rodeo: ahora tres están junto a la salida con paso directo y ocho a la salida del pueblo.
- Guardado en versión 23; los anteriores se siguen abriendo.

Batallas solas de 30 minutos, 220 refuerzos republicanos y 320 nacionales (atacan cuesta arriba):

| Semilla | Gana | Bajas R / N |
|---|---|---|
| 7 | República | 210 / 315 |
| 21 | República | 221 / 255 |
| 33 | Nacionales | 222 / 276 |
| 44 | República | 198 / 335 |
| 55 | Nacionales | 194 / 220 |
| 66 | Nacionales | 189 / 297 |
| 77 | Nacionales | 145 / 198 |
| 88 | Nacionales | 225 / 253 |

Con 200 y 260 ganaba la República cinco de seis. Las dos banderas lejanas se toman hacia los minutos 8 y 12 y casi siempre cambian de manos en la segunda mitad.

Herramienta: `dotnet build tools/medir/batalla -c Release` y `Batalla.dll escenario segundos semilla`.

## Carga y FPS

Radeon 860M, 1080p, Alta, 64 combatientes, **con otra partida abierta en el equipo**: los valores absolutos salen muy bajos y solo sirve comparar.

- `aren_real`, cuatro vistas, versión anterior y nueva alternadas (anterior, nueva, nueva, anterior): 28, 31, 30 y 25 FPS. No pierde.
- `aren_grande`: 21 de media (Sobrecastell 13, Berganuy 20, bosque 16, nacional 29, plaza 26). Sin comparar con la versión anterior.
- Carga del núcleo: de 21 a 2,3 s en `aren_grande` y de 3,0 a 1,1 s en `aren_real`.
- Memoria: 4,7 GB del proceso, 1,9 GB de C#. El núcleo solo ocupa 618 MB a los dos minutos, de ellos 146 en rutas de vehículos.

## Lo que no cumple o no se ha comprobado

- **FPS del mapa grande sin medir en limpio**, y memoria alta (4,7 GB frente a 3,0 de `aren_real`). Es lo siguiente.
- Equilibrio con ocho semillas: 3 a 5. Falta jugarlo a mano.
- En `aren_real` y `aren_1936` no se ha medido el equilibrio tras mover los vehículos republicanos.
- El puente de la fuente no se vio despejado en la última tanda de capturas: lo tapan los árboles.
- Hay rocas sueltas junto a la nacional puestas como cobertura.
- Más allá de lo medido, el horizonte del oeste repite el relieve del revés.
- Sin compilar con Unity 6000.3.23f1.

## Pruebas

Serie del núcleo en seis grupos (.NET 9): ocho fallos, de versión de guardado y de vehículos en los mapas pequeños. Corregidos y repetidas solo esas clases, en verde; la serie entera no se ha vuelto a pasar. Compila con Unity 6000.7.1f1 sin errores. No se han pasado las series del banco, del gestor ni `Unity.CompileCheck`.
