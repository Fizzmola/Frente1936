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
- Capturas del ejecutable en `aren_grande`, Vega, Mediterráneo, Belchite, `conquest_32` y la galería, sin excepciones en los registros mirados. Los mapas que no son Arén mejoran poco: usan materiales más simples.

## Sin comprobar

- Jugarlo a mano, y compilar con 6000.3.23f1.
- Ultra y Baja con la última vuelta de árboles y hierba, y el PC de referencia (RTX 4080).
- El visor web `tools/visor` lee estos sombreadores y no se ha probado tras el cambio; puede necesitar adaptarse.
