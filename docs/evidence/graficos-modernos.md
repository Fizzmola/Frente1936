# Gráficos: luz, materiales y vegetación (25-12-2026)

Rama `task/pista-avion-tanque`. Solo presentación: no cambia la simulación ni los mapas.

![Antes a la izquierda, después a la derecha](../img/graficos_modernos_antes_despues.jpg)

## Qué cambia

- **Luz**: sol más fuerte y sombras más azules; las nubes del cielo dan sombra en el suelo, las casas, los árboles y los soldados. La lejanía azulea en vez de blanquear.
- **Cámara**: revelado de película (ajuste de la curva ACES), el ojo se acostumbra al pasar de sombra a sol, y sombra de contacto a dos alcances (rincones y calles).
- **Vehículos, avión y tanque** (`Chapa.shader`, nuevo): reflejo del cielo, desconchones, churretes, polvo y barro en las ruedas y el tanque.
- **Suelo**: terrones con relieve cerca del jugador, huecos oscuros, rodales húmedos y borde menos recto entre hierba y tierra.
- **Árboles**: cada rama con su tono y contorno roto de lejos; la hoja pegada a la cámara se aparta.
- **Cielo**: menos nubes, con rizo en el borde.

Sin recursos nuevos de terceros: texturas que ya estaban y ruido propio.

## Rendimiento

`aren_grande`, 2560 × 1440, Radeon 860M integrada, seis cámaras fijas, 15 s, alternando la versión anterior y la nueva. El portátil estaba a batería y **había otra partida abierta a la vez** desde la 1:15, además de otros programas: las cifras absolutas salen bajas y bailan mucho, y solo vale comparar parejas. Conviene repetirlas con el equipo libre.

| Calidad | Anterior | Nueva |
|---|---|---|
| Alta, versión final | 35, 38, 31 FPS | 38, 31, 32 FPS |
| Alta, penúltima versión | 44, 43 | 43, 44 |
| Baja, penúltima versión | 56, 41, 37 | 43, 42, 50 |
| Ultra, penúltima versión | 17 | 17 |

No se aprecia coste dentro de ese ruido. **No llega a 60 FPS** en esta gráfica a 1440p, ni antes ni ahora.

## Comprobado

- Compila con Unity 6000.7.1f1 y contra las firmas de `tests/Unity.CompileCheck`.
- Serie completa del núcleo, 446/446.
- Unido con `7eb7e83` (pistola, mortero y zoom de los mapas): compila y las capturas de mortero y mapas salen bien, sin excepciones.
- Capturas del ejecutable en `aren_grande`, Vega, Mediterráneo, Belchite, `conquest_32` y la galería, sin excepciones en los registros mirados. Los demás mapas mejoraban poco en esa vuelta; se rehacen en la segunda parte.

## Sin comprobar

- Jugarlo a mano, y compilar con 6000.3.23f1.
- Ultra y Baja con la última vuelta de árboles y hierba, y el PC de referencia (RTX 4080).
- El visor web `tools/visor` lee estos sombreadores y no se ha probado tras el cambio; puede necesitar adaptarse.

# Segunda parte: los demás mapas

Mismo día y rama. Todo lo que no es Arén usaba colores lisos, árboles de bolas y suelo de una textura pequeña.

![Antes y después en Comarca, Vega, Pueblo de la galería y Mediterráneo](../img/graficos_mapas_antes_despues.jpg)

- **Casas, tapias, tejas, maderas y caminos** (`Obra.shader`, `BattlefieldView.Obra.cs`): foto con relieve, manchas y churretes. Cada pieza conserva su color, y los barrios de la Comarca los suyos.
- **Suelo**: tierra o pasto según el color que ya tenía cada punto, lomas sin facetas y hierba cercana donde no hay losa, calle, huerto ni cráter.
- **Árboles, matas y olivos**: hojas en vez de bolas y corteza en los troncos. A partir de unos 40 m llevan menos hojas.
- **Luz**: sol más bajo y cálido con sombra azulada, como en Arén.
- Las piezas fijas se agrupan por trozos de 64 m, así que lo que queda a la espalda no se dibuja.

Solo presentación, con texturas que ya estaban en el repositorio.

## Rendimiento

1920 × 1080, Alta, recorrido automático de 6 s, Radeon 860M, alternando versiones. **Había una o dos partidas más abiertas**, que rebajan mucho las cifras (Belchite pasa de 74 a unos 45 FPS con la versión anterior): solo vale comparar parejas.

| Mapa | Anterior | Nueva |
|---|---|---|
| Pueblo de la galería (versión final de los árboles) | 18, 18 | 17, 17 |
| Vega (versión final de los árboles) | 20, 21 | 18, 18 |
| Comarca | 10, 10 | 10, sin segunda medida válida |
| Mediterráneo | 31 (una sola válida) | 27, 27 |
| Belchite | 46 (una sola válida) | 41 |
| `village_32` | 37, 37 | 35, 36 |
| `conquest_32` | 46, 45 | 35, 41 |

Cuesta entre nada y un 13 % según el mapa, y hasta un 24 % en una pareja de `conquest_32`. Los cinco últimos se midieron antes del último recorte de hojas. Lo caro son las hojas; los materiales no se notan. `-apagar follaje`, `obra` o `trozos` en el banco de medidas los quita para comparar. **La Comarca ya iba muy lenta antes y sigue igual.**

## Comprobado y sin comprobar

- Compila con Unity 6000.7.1f1 y `tests/Unity.CompileCheck`; 446/446 pruebas del núcleo (después solo cambió la vista: copas de `campo_de_pruebas`).
- Capturas de 16 mapas sin excepciones, `aren_grande` incluido, que sigue igual.
- El ejecutable anterior (`unida`) se cerró solo una vez al medir `pueblo_mediterraneo`. No se ha repetido ni investigado.
- Sin comprobar: jugarlo a mano, Baja, Media y Ultra en estos mapas, tiempo de carga, 6000.3.23f1 y el PC de referencia.
- Algunos árboles y casas del campo del Mediterráneo son modelos importados con su propio material y siguen como estaban.
