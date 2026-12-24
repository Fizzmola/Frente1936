# Arén: pueblo entero, carga por zonas, armas nuevas y mapa hasta Sobrecastell (24-12-2026)

**WIP** en `task/aren-calidad-rendimiento`. Sigue a [plaza-mayor](../plaza-mayor/README.md), que el usuario aprobó.

## Solo existe lo que se ve

- **Zonas de 40 m** (`BattlefieldView.Zonas.cs`). De cada una hay siempre una versión sencilla y una silueta para la sombra. Puertas, sillares, tejas, herrajes e interiores se levantan en otro hilo al acercarse (45, 70, 100 o 150 m según calidad), primero lo que se mira, y se borran al alejarse.
- **Montes que tapan** (`Horizonte.cs`). A lo que tapan las casas se suma el relieve: casas, campo y árboles detrás de una loma no se mandan a la gráfica. Usa la cota más baja de cada celda de 8 m y sus vecinas, para no quitar nada visible. En ocho vistas del mapa grande con y sin recorte, la diferencia es del 0,01 al 0,2 % de los puntos (viento y grano) en siete; en la octava la cámara estaba dentro de una casa.
- **Tejas una a una** hasta 36 m en Alta (antes 60); Ultra no cambia (74 m).
- **Rutas largas** (`Grueso`, en `Pathfinder.cs`): solo en mapas de más de 400.000 casillas, un mapa de manzanas de 8 casillas orienta la búsqueda, y cada bando reparte el trabajo en más pasos. Los demás mapas no cambian.

Vista hacia el bosque del mapa grande (`172,270`): de 31 a 47 FPS y de 10.600 a 1.900 llamadas. Pasos de más de 16 ms en 200 s: de 10 a 1 de 4.000; queda el primero de la partida (unos 140 ms).

## Pueblo y armas

- El sistema de la Plaza Mayor vale ya para todo Arén: huecos hundidos, sillares, tablas, hierro, desgaste al pie.
- 44 armas con `tools/armas/fabricar.py` (Python puro, sin Blender), desde las recetas propias de `tools/blender/armas.py`: unas 9.500 caras de media cerca y 1.000 de lejos. Miras, manos, boca y piezas móviles no se mueven. Miradas en primera persona unas 17, y en manos de los soldados a unos 10-15 m.

## Mapa `aren_sobrecastell`

- 1130 × 1890 m, Conquista 32 contra 32, 30 minutos, siete sectores. El pueblo es el de `aren_real` corrido 1.000 m al sur (`desplaza`). Se genera con `tools/aren_norte.py`.
- **Con fuente:** relieve (MDT25), contorno de las 16 hileras de casas y caminos (OpenStreetMap). **Inventado:** el reparto de cada hilera en casas, la plaza y las calles empedradas, la fuente, los huertos, los nombres Eras, Barranco y Camino, alturas, fachadas, tapias, rocas y posición de cada árbol.

### Segunda pasada: Sobrecastell a pie de calle

El usuario lo encontró «totalmente roto». Cambios:

- Las 16 hileras son 63 casas (9 abiertas) con altura y tejado propios; plaza casi llana, calles, fuente, faroles, macetas y 9 huertos con tapia.
- Las calles rehacen su perfil después de asentar las casas; dentro del pueblo el asfalto pasa a empedrado. Prados en vez de roca alrededor.
- Árboles: tronco y ramas de una sola piel, cinco portes por especie, alturas distintas y 6.162 árboles (antes 4.318).
- Balcones, dinteles y alféizares con cara inferior; esquinas con junta y mortero; cables que acaban en caja; gavillas atadas en lugar del doble cono naranja.
- Desconchados: cada zona arranca en otro punto del ruido y pela más o menos.
- Sombras (`Grafica/SombraSol.shader`, Alta y Ultra): nítidas al pie y más blandas cuanto más lejos cae la sombra. Baja y Media conservan el filtro de Unity.
- 44 armas revisadas de perfil (derecha, izquierda y tres cuartos, modo `-perfil`): corregidos cargadores curvos, recortada, culata del subfusil compacto, bastidores de dos pistolas, tambor del revólver, visores y fusil de milicia.
- Dos batallas solas de 10 minutos (semillas 7 y 21): 274 y 268 bajas, 4–3 las dos.

### Tercera pasada: arroyo, tres caminos, muros y vehículos

El usuario pidió rehacer Sobrecastell mirando el sitio de verdad, un arroyo permanente, tres caminos, muros con sentido y vehículos para los dos bandos.

- Arroyo con agua todo el año, puentes y soto; tres rutas entre los pueblos: pista de la ladera, senda que baja del castillo y nacional.
- Muros solo donde hacen algo: pretil donde cae la ladera, contención donde la corta, corrales pegados a una casa y huertos cerrados. El remate sigue la cuesta.
- Camión, coche, moto y bicicleta (`VehicleModel.cs`, `RoadField.cs`, `Simulation.Rides.cs`), con modelos propios por código, que usan los bots de los dos bandos. **Adelanta parte de F07 por decisión del usuario (24-12-2026).**
- Bosque lejano barato (`Lejanos.cs`). Medidas en el apartado FPS.
- Quitado el parón de medio segundo en el primer viaje: las rutas de vehículos se calculan en la carga.

## Mapa `aren_berganuy`

Pedido por el usuario. Mapa aparte, no unido al de Sobrecastell: juntos en un rectángulo serían unas tres veces más grandes.

- 4230 × 890 m, Conquista 32 contra 32, 35 minutos, siete sectores, 26 vehículos. El pueblo es el de `aren_real` corrido 3.100 m al este (`desplaza sur este`, nuevo). Se genera con `tools/aren_berganuy.py`.
- **Con fuente:** relieve (MDT25), plantas de las casas y pistas (OpenStreetMap), y que la parroquia es del siglo XII, reformada en el XVIII ([Wikipedia](https://es.wikipedia.org/wiki/Berganuy)). Los campos en terrazas y los setos, a ojo mirando la vista aérea de Google Maps, sin copiar ni calcar.
- **Inventado:** cuál de los edificios es la iglesia y cómo es, alturas, fachadas, interiores, forma de cada campo, muros, rocas, árboles y los nombres Eras, Collado, Loma y Carrasca. No se encontraron fotos del pueblo con licencia libre.
- Seis batallas solas de 35 minutos: el frente se mueve en las dos direcciones, 59 a 143 bajas por bando. Con la primera colocación de sectores el oeste ganaba siempre, también cambiando los bandos de lado; se recolocaron. Sigue algo a favor del oeste: gana la única que terminó antes de tiempo.
- FPS en Alta, 1080p, 64 combatientes (Radeon 860M): pueblo 73, bosque 54, pista 81, Plaza de la Iglesia 67. Tanda única, sin alternar.
- Corregido de paso: el techo de las iglesias estaba limitado a la cota 99 m, y a 240 m la nave salía sin paredes por dentro.

## FPS

Portátil con Radeon 860M, 1080p, Alta, 64 combatientes. Se frena con el calor: solo valen las medidas alternadas en la misma tanda.

`aren_real`, seis cámaras de la Plaza, dos pasadas de cada versión alternadas, 30 s. «Antes» es la build anterior a la Plaza Mayor nueva:

| | Antes | Ahora |
|---|---|---|
| Media de las seis | 45 y 50 | 51 y 48 |
| Este | 44 y 46 | 51 y 51 |
| Oeste | 45 y 47 | 54 y 52 |
| Norte | 40 y 43 | 47 y 40 |
| Muro de revoco | 44 y 58 | 64 y 58 |
| Muro de piedra | 47 y 55 | 55 y 50 |
| Aérea, con las tejas ya acortadas (otra tanda) | 43 y 56 | 50 y 48 |
| Memoria del proceso | 3,3 GB | 2,7 GB |

**La vista aérea no se puede dar por cumplida:** entre la mejor pasada de antes (56) y las de ahora hay más de un 10 %, y el ruido entre pasadas es igual de grande.

Segunda pasada, `aren_sobrecastell`, build anterior y nueva alternadas:

- Cinco vistas, dos parejas: 45 y 44 antes, 45 y 47 ahora. En esa tanda el bosque bajaba de 26,5 a 24.
- Después se acortó la copa más fina en Alta (de 38 a 28 m). Solo bosque: 37 → 36 en frío; 21 y 22 → 20 con el equipo caliente (−3 % y −7 %). La penumbra no muestra coste medible.
- Descartadas dos tandas por cruzarse con otro juego abierto o por bajar las dos versiones a la mitad.

`aren_sobrecastell`, primera pasada: 44 de media (pueblo 44, bosque 39, barranco 37, plaza 56), 1 % peor 29, 2,9 GB. **No llega a 60 FPS en este portátil.**

Tercera pasada, `aren_sobrecastell`, build anterior (`windows-sobrecastell2`) y nueva alternadas, 12 s, FPS medios:

| | Antes | Ahora |
|---|---|---|
| Bosque | 31 y 30 | 42 y 38 |
| Casas de Sobrecastell | 53 y 49 | 56 y 50 |
| Eras | 44 y 41 | 48 y 53 |

La segunda pareja pudo coincidir con otra partida abierta en el equipo. El 1 % peor de la nueva queda entre 20 y 38. **El bosque sigue sin llegar a 60 FPS.**

## Lo que no cumple o no se ha comprobado

- **Mapa grande desequilibrado:** los Republicanos (norte) ganan 7 de 8 batallas solas (semillas 1-7 y 21); antes de rehacer Sobrecastell, 6 de 6. Acercar la base nacional a x = 530 (8-2) y 500 (7-1) no lo arregla y a 470 lo invierte (0-4); se dejó como estaba. Causa sin encontrar.
- Persianas, bajantes y cables en 1936 no tienen fuente.
- La A-2614 pasa en la realidad hasta 300 m más al norte: en el mapa va pegada a su borde. El Noguera se puede vadear. Los caminos de la ladera y del castillo comparten el tramo final.
- Coches y camiones no caben en los callejones altos de Arén: se quedan a las puertas. Dos vehículos atascados pueden atravesarse para no bloquear la calle, y los abandonados vuelven a su base si no hay nadie cerca.
- En Arén real y 1936 parte de los vehículos sale bajo las copas de los árboles.
- Berganuy: más allá de lo medido, el horizonte del oeste repite el relieve del revés.
- En Sobrecastell el empedrado aún ondula junto a algunas casas y hay cuestas cortas y empinadas al borde de la plaza; las laderas de roca se ven estiradas; varias fachadas tienen pocas ventanas.
- El primer tirón de la partida sigue ahí.
- Sin compilar con Unity 6000.3.23f1, sin medir en el PC de referencia y sin jugar una partida a mano.
- El equilibrio del mapa grande solo se ha probado con dos semillas.

## Pruebas

413 del núcleo (.NET 9; la del mapa grande espera ahora 63 casas en vez de 16), 24 del banco de medidas, las cuatro series del orquestador, `Unity.CompileCheck` y Unity 6000.7.1f1 sin errores. Ocho batallas solas, 0 % de atasco.
