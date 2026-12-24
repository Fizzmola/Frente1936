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

## Lo que no cumple o no se ha comprobado

- **Mapa grande desequilibrado:** los Republicanos (norte) ganan 7 de 8 batallas solas (semillas 1-7 y 21); antes de rehacer Sobrecastell, 6 de 6. Acercar la base nacional a x = 530 (8-2) y 500 (7-1) no lo arregla y a 470 lo invierte (0-4); se dejó como estaba. Causa sin encontrar.
- Persianas, bajantes y cables en 1936 no tienen fuente.
- En Sobrecastell el empedrado aún ondula junto a algunas casas y hay cuestas cortas y empinadas al borde de la plaza; las laderas de roca se ven estiradas; varias fachadas tienen pocas ventanas.
- El primer tirón de la partida sigue ahí.
- Sin compilar con Unity 6000.3.23f1, sin medir en el PC de referencia y sin jugar una partida a mano.
- El equilibrio del mapa grande solo se ha probado con dos semillas.

## Pruebas

413 del núcleo (.NET 9; la del mapa grande espera ahora 63 casas en vez de 16), 24 del banco de medidas, las cuatro series del orquestador, `Unity.CompileCheck` y Unity 6000.7.1f1 sin errores. Ocho batallas solas, 0 % de atasco.
