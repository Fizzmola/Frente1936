# Arén: calidad gráfica y rendimiento (en curso)

Rama `task/aren-calidad-rendimiento`, sobre `bbb81f7`. Estado: **WIP**, 23-12-2026.

## Encargo

Convertir Arén (Real y 1936) en el mapa principal y de más calidad: ambientación bélica cinematográfica con identidad propia y 60 FPS estables a 1440p en 32 contra 32. Sin eliminar edificios ni reducir el mapa, sin inventar edificios, conservando huellas y alturas. No tocar otros mapas, modos, multijugador ni blindados. No repetir las 261 pruebas anteriores: solo pruebas dirigidas. Compilar una vez al final. No integrar en `main` ni `develop`.

## Hecho

- **Soldados:** solo se actualizan los clips en uso, las piezas ocultas se apagan, los lejanos (más de 45 m) no recalculan el agarre y su sombra se corta según la calidad (25/40/60/90 m).
- **Medición** (`FrameBenchmark.cs`): recorrido repetible por los sectores (`-view tour`), `-calidad`, `-sombras`, `-apagar`, `-capturas`; CSV por fotograma y resumen `.txt` con lo que limita.
- `benchmarks/analyze.py` lee el CSV nuevo y el antiguo.
- `tools/medir/medir.sh`: mide el C# actual sobre una copia de una build de Windows, sin abrir el editor. Recién escrito, **sin validar**.

## Mediciones

`aren_real`, recorrido, 64 combatientes, 2560 × 1440, calidad Muy alta, semilla 7, RTX 4080 SUPER y Ryzen 9 7900X3D. Build del usuario con solo el C# sustituido.

| Prueba | FPS | 1 % peor | Hilo principal | p99 | Llamadas | Triángulos |
|---|---|---|---|---|---|---|
| Antes (12 + 50 s) | 120 | 52 | 8,16 ms | 14,8 ms | 3.771 | 3,57 M |
| Antes (5 + 16 s) | 116 | 42 | 8,42 ms | 18,0 ms | 3.785 | 3,56 M |
| **Soldados optimizados (5 + 16 s)** | **160** | **51** | 6,05 ms | 12,6 ms | 3.243 | 3,23 M |
| Antes, sin soldados | 263 | 94 | 3,62 ms | 6,7 ms | 2.269 | 3,26 M |
| Antes, sin plantas | 170 | 56 | 5,79 ms | 12,5 ms | 3.175 | 2,11 M |
| Antes, sin sombras | 123 | 43 | 7,95 ms | 16,3 ms | 3.420 | 2,84 M |

- Limita el **hilo principal**, no la gráfica. Una sola medida tras el cambio.
- El 1 % peor **no ha mejorado de forma clara**: los pasos de simulación llegan a unos 21 ms (p99 de 12 a 18 ms).
- Unos 890 MB de memoria de C#, sin causa confirmada. Peor punto: «Vista general» (116 FPS, 5,4 M triángulos).
- Sin tiempos de gráfica: la build no lleva `enableFrameTimingStats`.

## Segunda parte (otro PC, sin Unity)

Criterio del usuario: **no recortar vegetación ni detalle visible**; solo que vaya mejor.

- **Vegetación:** mismos árboles, hierba, mallas y distancias, en menos llamadas (bloques de 160 m para lo lejano, hierba en tandas de hasta 1.000) y siembra con presupuesto por fotograma. Llamadas de plantas contadas con `tools/visor` en `aren_real`: plaza 266 → 80, calle 232 → 78, vista alta 452 → 103, campo 454 → 90, con los mismos triángulos.
- **Picos de simulación:** casi todos eran búsquedas de ruta. `Pathfinder` guarda cálculos repetidos, acota la búsqueda y no reabre casillas. 3 minutos, 64 combatientes, .NET 9 en un portátil (no es Unity):

| Mapa | Media | p95 | p99 | Peor paso |
|---|---|---|---|---|
| `aren_real`, semilla 7 | 0,334 → 0,209 ms | 1,54 → 0,89 | 6,42 → 3,68 | 38,7 → 14,3 |
| `aren_1936`, semilla 21 | 0,337 → 0,198 ms | 1,54 → 0,84 | 7,04 → 3,74 | 36,6 → 13,7 |

  Algunas rutas largas cambian: en torno al 6 % de las búsquedas, un 2–3 % más costosas de media y un 8 % como mucho. Desde la tercera parte solo se aplica a mapas de más de 200.000 casillas (Arén), donde una misma semilla ya no da la misma partida que antes. El primer paso, al empezar, sigue en unos 36 ms.
- **Interiores:** los muebles bajo techo van en la capa de detalle, que deja de dibujarse a 95 m en Alta. Ahorro pequeño: un 1 % de triángulos o menos.
- **Aspecto, solo en Arén** (`_Aren` en los sombreadores, `TonoAren`): luz más cálida, piedra en sombra menos negra, verdes, maderas y cielo menos saturados, variación de tono en muros y campos, y sin puntos blancos en la piedra a contraluz.
- **Ajustes:** Baja, Media, Alta y Ultra fijan sombras, distancia, vegetación, detalle y partículas; hay un control para cada uno. Vegetación mantiene las distancias que ya tenía cada nivel.
- **Diagnóstico:** `BuildTool` activa `enableFrameTimingStats`; casos `aren_real_64_tour` y `aren_1936_64_tour` en `benchmarks/spec.json`. `-calidad 3` fija ahora también sombras suaves y 900 m: no es comparable sin más con la tabla de arriba.

## Tercera parte: parte baja del pueblo y aspecto más bélico

Petición del usuario: aspecto más cercano a Battlefield o Enlisted, y llenar las zonas vacías de la parte baja con cultivos, un campamento o lo que tenga sentido.

- **Contenido inventado, no histórico.** Está en `aren_bajo.inc`, generado por `tools/aren_bajo.py` (no se edita a mano), y lo cargan los cuatro escenarios de Arén, cuya descripción lo avisa. No añade ni quita edificios.
  - Una vega continua entre la carretera y el camino de abajo, y otro pago junto a las granjas: 72 parcelas de trigo, huerta, viñedo, frutales y barbecho que comparten linde, siguen los caminos y se unen por sendas de carro. Las huertas quedan junto a las casas. Sustituye a un primer reparto de parcelas sueltas que el usuario rechazó; el generador descarta los grupos de menos de cinco.
  - Dos campamentos, uno junto a una senda de la vega y otro junto a la nacional, con tiendas, cajas, hoguera, leña y carro; 16 parapetos de sacos junto a las cuatro banderas de abajo.
  - 80 montones de escombros pegados a las fachadas, que se pueden pisar.
- **Aspecto, solo en Arén:** sol más bajo, más contraste, nitidez y viñeta (`_Cine` en `Camara.shader`), y bordes de calle manchados de tierra.
- **Coste:** la vista de la calle pasa de 3,60 a 4,07 millones de triángulos. La simulación no se encarece: 0,22 ms de media con el mapa anterior y con el nuevo en `aren_real` (portátil, .NET 9, 64 combatientes, 3 minutos).
- **Fallo corregido:** la búsqueda de rutas de la segunda parte rompía tres pruebas de otros mapas (`assault_10` y `village_32`), que entonces no se pasaron. Ahora solo se aplica en Arén y las tres vuelven a pasar.

- **Orden nueva del escenario:** `parcela clase x y x y x y x y`, cuatro esquinas en el sentido de las agujas del reloj; las hileras van de la primera a la segunda. La clase `camino` dibuja una senda.

## Primera compilación en Unity (portátil, 6000.7.1f1)

- Compila con 0 errores en una copia del proyecto, con Unity **6000.7.1f1** y no con la 6000.3.23f1 fijada. El proyecto no se ha migrado.
- Capturas del ejecutable: calles, vega, campamento, árboles y hierba se ven como en `tools/visor`. Con `-pantallas -vistas` no salen plantas, porque se dibujan para la cámara principal; con `-benchmark … -view tour`, sí.
- Recorrido de 30 s en `aren_real`, calidad Media, gráfica integrada Radeon 860M y otra copia del juego abierta a la vez: 27 FPS de media y 10 en el 1 % peor. No sirve para juzgar el equipo de referencia.

## Más definición: soldados, armas, materiales y luz

- **Soldados y armas:** al importar los FBX, `MallaFina.cs` redondea la malla y `Escultor.cs` pone cabezas, manos y botas nuevas (caras inventadas, hechas por código). `Figura.shader` y `Telas.cs` dan tela, cuero, metal, madera y piel, con cantos gastados y polvo. Sin recursos de terceros nuevos.
- **De lejos** el soldado lleva la malla sencilla: desde 14, 22, 35 o 60 m según la calidad (Baja a Ultra), con la mira descontada. El equipo pegado al cuerpo ya no proyecta sombra propia.
- **Escenario:** texturas con mejor compresión; grano de cerca en muros y suelo, solo en Alta y Ultra; piedra y hojas en sombra más claras; más color y bruma más azul; rayos de sol en Alta y Ultra; sombras de 4096 en Alta y 8192 en Ultra; suavizado 8x en Ultra.
- **Coste medido** (portátil, Radeon 860M integrada, 1600 x 900, `aren_real`, recorrido, 64 combatientes, Unity 6000.7.1f1). Antes es la compilación de `982c0b7`:

| Calidad | FPS medios antes | FPS medios después | Nota |
|---|---|---|---|
| Media | 28 | 25 | Antes de la malla sencilla de lejos |
| Media | 21 y 21 | 20 y 20 | Versión final, alternando; a batería y con otro Frente1936 abierto |
| Alta | 19 | 18 | Antes de la malla sencilla de lejos |
| Ultra | sin medir | 13 | Antes de la malla sencilla de lejos |

  Las filas no se comparan entre sí: cambiaron las condiciones del portátil. El 1 % peor sigue bajo (5 a 10 FPS) antes y después.
- **Comprobado:** compila en Unity 6000.7.1f1, `Unity.CompileCheck` con 0 errores, 157 pruebas dirigidas, 8 del banco de medidas y `PruebaSoldados` correctas.
- **Pendiente de aspecto entonces:** cortes rectos entre asfalto y tierra, y suelo liso lejos de los cultivos. Tratado en el apartado siguiente.

## Más rápido sin quitar nada, y ropa, orillas y copas mejores

- **Lo que tapan las casas no se dibuja** (`Horizonte.cs`, `BattlefieldView.Vista.cs`): muros macizos sin puerta como pantalla; las sombras de lo tapado se conservan. Comparadas 60 vistas con y sin ello: 0 con diferencias.
- **Mallas compactas** (40 octetos por vértice en vez de 72), fachadas antes que suelos y sombras sin sombreador propio en muros y campo.
- **Versiones con menos caras** de campo, troncos y armas donde apenas se distinguen. En 24 vistas a 960 x 540, 18 sin diferencias apreciables y el resto con un 0,3 % de píxeles distintos como mucho (tonos del monte lejano).
- **Resolución interna** (`Reescalado.cs`, `Reescala.shader`), ajuste nuevo en Gráficos: en «Automática» calcula el mundo entre el 60 y el 100 % de la pantalla y lo amplía siguiendo los bordes, solo si la gráfica no llega a 60 FPS. La interfaz va siempre a tamaño real. Con «100 %» no actúa. El banco de medidas usa 100 % salvo `-escala`.
- **Aspecto:** ropa con pliegues en malla y textura y colores menos vivos, piel menos naranja, correas sin zigzag; copas sin planos cruzados a la vista; orillas de calles y caminos deshechas en vez de cortadas; límites del monte ondulados y con rodales. Corregido que en la galería los soldados salieran como siluetas de color niebla.
- **Medido** alternando versiones (portátil, Radeon 860M, recorrido de `aren_real`, 64 combatientes, Unity 6000.7.1f1, con otras dos copias del juego abiertas). Antes es la compilación de `0971b5b`:

| Caso | FPS medios antes | FPS medios ahora |
|---|---|---|
| Alta, 1600 x 900 | 11 y 11 | 15 y 15 |
| Media, 1600 x 900 | 14 | 22 |
| Alta, 2880 x 1800, resolución interna automática | 7 | 10 y 11 |

  En la calle Mayor, en Media, de 14 a 40. Las vistas abiertas del valle mejoran poco: ahí no hay casas que tapen. El 1 % peor sigue bajo (5 a 8 FPS).
- **Comprobado:** compila con 0 errores, `Unity.CompileCheck` con 0 errores, 157 pruebas dirigidas, 8 del banco de medidas y `PruebaSoldados` correctas; `village_32` y la galería, vistos en captura.

## Comprobado y sin comprobar

- `Unity.CompileCheck`: 0 errores y 0 avisos. Pruebas del banco de medidas: 8 correctas. Pruebas dirigidas del núcleo (rutas, bots, puertas, guardado, escenarios, Arén): 157 correctas, compiladas para .NET 9. No es la serie completa.
- Aspecto visto en `tools/visor` (vistas de calle, campos y campamentos en `aren_real` y `aren_1936`), que usa las funciones de superficie del juego pero no es Unity.
- **Sin comprobar:** compilación con Unity 6000.3.23f1, FPS tras estos cambios en el equipo de referencia, panel de ajustes en pantalla y soldados lejanos. **No se puede afirmar que se cumplan los 60 FPS estables.** `tools/medir/medir.sh` sigue sin validar.

## Siguiente, por orden

1. En el PC de sobremesa: abrir `game/` en Unity, comprobar que no hay errores en la consola y compilar con **Frente 1936 → Compilar para Windows**.
2. Medir: `BENCHMARK.bat --caso aren_real_64_tour` y `BENCHMARK.bat --caso aren_1936_64_tour`.
3. Según lo medido: memoria de C# (unos 890 MB, sin causa confirmada) y tirones por carga de recursos, ambos sin tocar.
4. Aspecto pendiente: suelo de las lomas todavía algo uniforme visto desde el aire, contacto edificio-suelo, montañas, y polvo, humo e impactos.

## Retomar en otro PC

`git fetch`, `git switch task/aren-calidad-rendimiento` y seguir por el punto 1 de «Siguiente». En el primer PC quedan sin subir los ajustes y `.meta` que genera Unity: no hacen falta para continuar, Unity los vuelve a crear.

## Fachadas como las del pueblo y más definición (23-12-2026)

Petición del usuario: que Arén se parezca más al real y que gráficos, texturas y modelos sean más HD.

- **Referencia:** Street View (2024–2026) y Google Earth, solo mirados. No se ha copiado, calcado ni guardado ninguna imagen. Colores, portales, persianas y balcones son una aproximación general: no reproducen casa por casa.
- **Muros:** mampostería de canto ocre, dorado y rojizo con junta clara (4096 px cada 5 m) y revoco liso (2048 px cada 4 m), que se desconcha por abajo. Solo en Arén; los demás mapas conservan los suyos.
- **Fachadas:** portales de dovelas con tablas a plomo, persianas a medio bajar, canecillos, bajantes y trepadoras. Cables y ciruelos de hoja granate en la plaza de la iglesia, solo en «Arén real». En 1936, persianas y bajantes son plausibles, sin fuente.
- **Soldados:** cabeza con el triple de puntos, labios y barba con borde natural, cuello que se abre a los hombros, y tela, cuero y piel con el doble de resolución.
- **Fallo corregido:** Unity daba por nula la normal de los triángulos muy pequeños; dejaba ojos grises y manchas sin luz en la cara.
- **Comprobado:** compila con Unity 6000.7.1f1 con 0 errores; capturas de Arén real y 1936; 157 pruebas dirigidas, 8 de Python y CompileCheck. **Sin medir FPS** en este cambio y sin compilar con 6000.3.23f1.
- **Pendiente:** correas con borde irregular, solapas y bolsillos planos, y hombros algo angulosos.
## Iglesia de San Martín y casas de las plazas (23-12-2026)

Petición del usuario: iglesia más parecida a la real y revisar las casas.

- **Referencia, solo mirada:** fotos de la iglesia y de las plazas en la búsqueda de imágenes de Google (Casa Bernat, Heraldo de Aragón, Rutas con Historia, Románico Aragonés, Fotocasa) y Street View. Ninguna se ha guardado ni usado como textura.
- **Iglesia:** mampostería grisácea con esquinas, pilastras y canto del frontón de ladrillo; nave central más alta que las laterales; óculo con rosca de ladrillo; cornisa; portada barroca con columnas, frontón partido y hornacina; torre con base cuadrada, reloj y cuerpo octogonal de ladrillo con dos pisos de campanas. Proporciones estimadas a ojo sobre la planta del Catastro.
- **Puerta de la iglesia:** estaba descentrada; ahora queda a eje con el frontón (`4@9.9`). Altar y bancos se han movido con ella; hay dos bancos menos junto a la torre.
- **Casas:** en la Plaza Mayor, una ocre y otra blanca con el bajo ocre; en la de la Iglesia, hilera enlucida, casas blancas al fondo y una amarilla. La piedra varía ahora del gris rosado al dorado. El reparto es aproximado, y en 1936 los colores no tienen fuente.
- **Cambios de escenario:** hechos a mano en `aren_real_casco.inc` y anotados en `tools/escenario_aren_real.py`, que **no se ha vuelto a ejecutar** (falta numpy en este PC).
- **Escalinata y soportales:** hechos después; ver la sección siguiente.
- **Comprobado:** 157 pruebas dirigidas, 8 de Python, CompileCheck y Unity 6000.7.1f1 sin errores. Sin medir FPS.
## Escalinata y soportales de la Plaza de la Iglesia (23-12-2026)

- **Escalinata:** la plaza se rebaja hasta 0,7 m ante la puerta (`tools/retoques_aren.py`), sin mover el suelo de la iglesia. Encima se dibujan el rellano y cinco escalones. El núcleo pisa una rampa: los pies pueden no coincidir unos centímetros con cada peldaño.
- **Soportales:** tres y dos arcos en las casas blancas del fondo, transitables y con pilares que cubren. En las fotos se ven los bajos abiertos, pero **el número de arcos y su forma son supuestos**. Número de peldaños y ancho, estimados a ojo.
- **Generador:** `escenario_aren_real.py` aplica ya estos cambios, pero no se ha vuelto a ejecutar (falta numpy en este PC).
- **Comprobado:** 157 pruebas dirigidas con el relieve nuevo, 8 de Python, CompileCheck y Unity 6000.7.1f1 sin errores. Sin medir FPS.
## Plaza Mayor, calles y castillo con Street View (24-12-2026)

Petición del usuario: más imágenes del pueblo, con Street View, y que se parezca más a la realidad.

- **Referencia, solo mirada:** Street View y vista aérea de Google Maps, y fotos de la búsqueda de imágenes. Nada se ha guardado en el repositorio ni usado como textura.
- **Con Street View:** Plaza Mayor, plaza de la Iglesia y calles San Martín, Castillo, los Arcos, San Miguel, del Sol, Manuel Pérez Mañanet, del Carmen y Ribagorzana. **Sin panorama propio:** la calle la Virgen y los callejones de encima, donde solo salió una panorámica cercana subida por un usuario. No se han probado todas las calles.
- **Plaza Mayor:** bajo almagre y faja oscura en la casa blanca; museo con ventanas altas de antepecho de madera; persianas verde agua y pilares rojizos en la casa del porche de vigas.
- **Solo en «Arén real»:** losas grises entre fajas de canto dorado y franja acristalada bajo el alero del museo; lados de las calles más dorados y plazas abiertas más claras. Número y tamaño de las losas, aproximados.
- **Todo el pueblo:** piedra menos amarilla, cercos más grises, persianas teja, marrón, crema y verde, y más casas con el bajo de piedra. El reparto por casa es aproximado y en 1936 no tiene fuente.
- **Castillo:** ruinas de mampostería dorada y un arco en pie. **El sitio exacto y las medidas del arco son una aproximación**; está en un hueco por el que ya se pasaba, y sus jambas son solo dibujo.
- **Comprobado:** 157 pruebas dirigidas, 8 de Python, CompileCheck y Unity 6000.7.1f1 sin errores; capturas de los dos mapas. Sin medir FPS y sin compilar con 6000.3.23f1.
