# Arén v2 (25-12-2026)

Petición: «haz todo eso plis pero guarda el mapa actual y crea dos mapas v2 con todo esto nuevo».
`aren_grande_v2` y `aren_pequeno_v2` (y sus dos `_ofensiva`) los escribe `tools/aren_v2.py` a partir de los actuales, que no se tocan.
Todo lo nuevo del núcleo depende de `Simulation.Modern`; en los demás mapas las batallas salen idénticas.

## Qué hay

- **Combate:** deslizarse, apoyar el arma, arrastrar y levantar compañeros, supresión en vista y puntería, retroceso según apoyo, balas que
  silban, impactos según el material, agujeros en fachadas, eco según lo cerrada que sea la calle.
- **Escuadra:** al caer se sigue con el compañero vivo más cercano; N y número para elegir; cualquiera da órdenes; punto de reunión (J);
  avisos de la escuadra por escrito.
- **Tiempo:** despejado, lluvia, niebla, atardecer y noche, elegible en Personalizada.
- **Vehículos:** coche blindado y cañón antitanque.
- **Aspecto:** impactos y mugre en muros, tierra en el empedrado, suelo y ropa mojados, piel y tela corregidas, y cuatro tocados propios
  (`Tocados.cs`). Los tocados siguen siluetas de época de memoria, sin fuente consultada: aproximación plausible, no reconstrucción.
- **Destrozos:** incendios de casas y ruinas con esquinas en pie y muros ennegrecidos.

## Qué no hay

- Voces de la escuadra: no hay grabaciones con licencia; van por escrito.
- Boquetes por los que se pueda pasar: las brechas de una casa tocada son solo dibujo. La casa pierde el tejado y luego cae entera.
- Texturas y modelos de fuera: solo la lista [RECURSOS_GRATUITOS.md](../RECURSOS_GRATUITOS.md), sin descargar nada.
- Armas en primera persona: sin rehacer.

## Cómo se revisa

`Frente1936.exe -combate CARPETA -v2 aren_grande_v2` juega sola la secuencia (reunión, deslizamiento, supresión, arrastre, incendio,
derrumbe y relevo), guarda capturas y anota en el registro si cada cosa ha ocurrido.

## Resultados

- **Pruebas completas:** 499. En la pasada completa, 492 bien y 7 mal, todas por esperar el formato de guardado 27 (ahora es 28). Corregida la
  prueba, `SaveIntegrityTests` pasa 17/17. Después solo ha cambiado el dibujo.
- **Mapas de siempre:** `aren_real`, `aren_1936` y `aren_grande_ofensiva`, dos semillas y 9.000 pasos cada una: huella idéntica con el núcleo
  anterior y el nuevo.
- **FPS** (1440p, escala 100 %, 24 s, dos vueltas alternas; media de los ocho sitios): `aren_grande` 58 y 67; `aren_grande_v2` 68 y 68. La
  primera vuelta de `aren_grande` salió baja sin causa conocida, así que lo prudente es decir que van igual. Por sitios en v2: avión 117, calle
  79, campo 74, Sobrecastell y tanque 65, plaza 51–54, fuente 45–47 y valle 43–44. **No se llega a 60 en plaza, fuente ni valle.** No se ha
  medido `aren_pequeno_v2`.
- **Partida automática** en `aren_grande_v2`: reunión, deslizamiento, supresión, arrastre (2,3 m), incendio con llamas, ruina y relevo, bien.
- **Visto en capturas:** `aren_pequeno_v2` despejado, con niebla y al atardecer; el grande también con lluvia y de noche.

**Sin comprobar:** el sonido (eco, silbidos), levantar con E, elegir compañero con N y número, el selector de tiempo del menú y jugarlo a mano.

# Segunda tanda: el pueblo en guerra (25-12-2026)

Petición: «al usar el mortero se ha cerrado el juego. la clase pesada que se mueva un poco más rápido. y no he notado ningún avance gráfico».

- **Cierre con el mortero: causa no demostrada.** El registro se corta sin error y Windows no guardó ningún fallo; la aplicación de Claude,
  desde la que se había lanzado el juego, se reinició al actualizarse 33 s después de la última línea. 23 disparos seguidos a 2880 × 1800 con
  el mapa de tiro abierto y cerrado (`-combate CARPETA -v2 aren_grande_v2 -mortero`): sin cierre y con la memoria estable.
- **Clase pesada:** andando de 2,1 a 2,7 m/s; el lanzallamas corriendo de 4,2 a 4,7. En todos los mapas.
- **Humo, fuego y explosiones que desaparecían:** sus mallas declaraban una caja de ±2.500 m y el pueblo del mapa grande está hacia
  x = 3.400: mirando al este quedaban fuera del encuadre. Ahora ±10.000 m.
- **Pueblo castigado al empezar** (solo v2): 46 casas caídas, 60 tocadas, 64 parapetos, escombros, 56 hoyos y ocho columnas de humo altas. Orden
  nueva `guerra casa|tocada x y` y `guerra hoyo x y radio`; `tools/medir/guerra` elige los sitios y escribe `aren_guerra.inc`. Son daños
  inventados por jugabilidad, no documentados.
- **Imagen reescalada con más detalle:** realce en `Reescala.shader`; cuesta 0,6 ms.
- **IA:** en los v2 la infantería se cuela junto a un vehículo parado con tripulación. Un blindado cerraba la calle y dejaba atrás a la
  escuadra. Atascos en `aren_pequeno_v2`, media de seis semillas: 29 antes del arreglo y 11,5 después.

**Rendimiento** en este PC (Radeon 860M integrada, 2880 × 1800, plaza, tiempo de gráfica): 18,9 ms sin la guerra y 21,8 con ella, con la imagen al
60 %; al 70 % serían 25,1. El humo no cuesta nada medible; de esos 3 ms, 1,3 son del suelo que se abre en los hoyos, que antes empezaban a pagarse con
la primera explosión. **Sigue sin llegar a 60 FPS en la plaza a esa resolución.**

**Pruebas de esta tanda:** 499 de 499, y `ModernoTests` con dos pruebas nuevas de daños iniciales, 18 de 18.

# Tercera tanda: fotos, modelos y cielos de Poly Haven (25 y 26-12-2026)

El usuario aprobó descargar los 16 recursos de [RECURSOS_GRATUITOS.md](../RECURSOS_GRATUITOS.md). Se usan 14, **solo en los v2**. Licencias y
cambios en [ASSET_LICENSES.md](../ASSET_LICENSES.md).

- **Superficies:** mampostería (también la que asoma bajo el revoco), empedrado de calles y Plaza Mayor, barro, tierra quemada de los hoyos y cascotes.
  El empedrado sustituye a la losa que imitaba la plaza de hoy: gana en aspecto y pierde parecido con el lugar actual.
- **Modelos** (`BattlefieldView.Modelos.cs`): cajas militares y de madera, toneles, peñas y troncos caídos. Ocupan lo mismo que el mueble del núcleo;
  los troncos son solo imagen.
- **Cielos** (`Cielo.shader`, `PonCielo`): nubes con claros de día y al atardecer, techo de tormenta con lluvia y niebla, luna y Vía Láctea de noche.
- **Descartados:** `clay_roof_tiles_02`, casi idéntica a la teja actual, y `shrub_04`, que al simplificarlo pierde las hojas.

![Antes y después](../img/aren_v2_polyhaven.jpg)
![Noche y lluvia](../img/aren_v2_cielos.jpg)

**Rendimiento** (`aren_grande_v2`, 2880 × 1800, tres cámaras fijas, 15 s, dos vueltas alternas en este PC): versión anterior 39,8 y 40,2 ms; nueva
39,2 y 39,4. Van igual. 100 MB más de memoria. Estas medidas se hicieron con otra copia del juego abierta, que
ocupaba la gráfica: valen para comparar las dos versiones, no como FPS reales. Los 20,5 ms de la plaza que se dieron en su día eran
con la resolución interna al 60 % (`-costes` la fija ahí), no a resolución completa: ver la cuarta tanda.

**Pruebas:** 501 de 501. `aren_grande`, comparado en dos capturas con la versión anterior, se ve igual. Sin jugar a mano.

## Cuarta tanda: árboles, hierba, terreno y edificios (26-12-2026)

Solo en los v2. Sin descargas nuevas.

- **Árboles y matas:** ramitas más pequeñas y más numerosas con las hojas fotografiadas de `hojas.png`; el fondo de la copa ya no es negro. Los lejanos se retratan con las mismas hojas.
- **Hierba:** corros anchos (`MallaCorro`) en vez de matas sueltas, con el tono del suelo, y sin tarjetas vistas de canto (queda alguna suelta a ras de suelo).
- **Terreno:** verde de monte en lugar de césped, tierra parda, barro sin brillo azul en seco y piedras sueltas (`SiembraPiedras`), solo imagen.
- **Edificios:** capas de cal gastadas, grietas y churretes; cada piedra de su tono; tejas con liquen; nubes en los cristales; sacos de arpillera (`Molde.Saco`, `tools/texturas/yute_v2.ps1`);
  interiores en penumbra; iglesia encalada con pilastras y suelo de barro cocido. **Ese interior es inventado**, no una reconstrucción.

![Antes y después](../img/aren_v2_campo.jpg)

**Rendimiento** (`aren_grande_v2`, pantalla de 2880 × 1800, calidad Alta, tres cámaras, 15 s, dos vueltas alternas, ningún otro juego abierto):

| Resolución interna | Anterior | Nueva |
|---|---|---|
| 100 % | 47,0 y 46,9 ms (21 FPS) | 49,0 y 49,8 ms (20 FPS) |
| 60 %, donde se queda el modo automático en este PC | 28,7 y 28,9 ms (35 FPS) | 30,2 y 32,8 ms (30-33 FPS) |

Cuesta entre un 4 y un 13 % más. Sigue lejos de los 60 FPS en este portátil de gráfica integrada.

**Pruebas:** 501 de 501. Vistos día, lluvia, noche y `aren_pequeno_v2`; `aren_grande` antiguo, igual que antes en dos capturas. Sin jugar a mano.

## Quinta tanda: IA más humana, hoyos, brechas y soldados (26-12-2026)

Lo pidió el usuario: la IA acertaba siempre, se movía como un robot, los boquetes se veían mal y los soldados eran feos. La IA y el mapa, solo en los v2;
los soldados, en todos los mapas. Guardado en versión 29.

- **Puntería** (`Simulation.Humano.cs`): las primeras balas se van a un lado y se acercan según sigue viendo al blanco; falla más si este cruza. Las automáticas tiran a ráfagas.
- **Movimiento** (`BotBrain.Humano.cs`): arranca y frena poco a poco, se asoma y se esconde, da pasos laterales al descubierto, hace zigzag bajo fuego y anda mirando a los lados cuando no hay prisa.
- **Hoyos:** borde irregular de tierra levantada, terrones y fondo quemado; sin hierba ni árboles en pie dentro.
- **Brechas:** agujeros de verdad en la fachada, con canto de piedra roto y el interior a oscuras. Son solo imagen: no se pasa por ellas ni las atraviesan las balas.
- **Soldados:** cara, orejas, cuello, nacimiento del pelo, tela, correas y tocados más ceñidos.
- **Mapa:** hoja de los árboles menos amarilla y mampostería que ya no repite el mismo trozo.

Aciertos de un bot contra un blanco quieto (60 duelos por distancia):

| Distancia | Antes | Ahora | Primera bala, antes | Primera bala, ahora |
|---|---|---|---|---|
| 8 m | 78 % | 57 % | 72 % | 38 % |
| 15 m | 53 % | 36 % | 50 % | 28 % |
| 30 m | 35 % | 16 % | 33 % | 12 % |
| 60 m | 27 % | 11 % | — | — |

A 15 m tarda de media 9,6 s en matar, antes 5,6.

![Hoyos, antes a la izquierda y ahora a la derecha](../img/aren_v2_hoyos.jpg)
![Soldados, antes arriba y ahora abajo](../img/aren_v2_soldados.jpg)

**Rendimiento:** pendiente de medir con el PC libre. Solo hay dos vueltas alternas con otra partida abierta (`aren_grande_v2`, 2880 × 1800): anterior 97,9 y 69,9 ms;
nueva 81,0 y 70,0. Tanta dispersión no permite dar un porcentaje; no se ve que empeore. Simulación por paso: de 1,0-1,1 a 1,1-1,3 ms.

**Pruebas:** 504. Pasaron 497; las otras 7 fijaban la versión 28 del guardado, se pusieron al día y su clase pasó entera (con `ModernoTests`, 38 de 38).
Tres pruebas nuevas: puntería, arranque y árboles en los hoyos. `aren_real` (sin v2) da las mismas batallas que antes. Secuencia de combate de `aren_grande`, entera y sin excepciones;
la de los v2 (`-combate … -v2 aren_pequeno_v2`) no terminó: la ventana perdió el foco y quedó en pausa. Hay que repetirla. Sin jugar a mano.
