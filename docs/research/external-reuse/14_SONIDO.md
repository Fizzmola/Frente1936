# 14 · Sonido

**Conclusión:** los disparos ya son grabaciones CC0. El siguiente salto son los pasos y las explosiones, que siguen siendo sintéticos.

| Id | Recurso | Autor | Licencia | Color | Triángulos | Encaje | Prioridad | Nota |
|---|---|---|---|---|---|---|---|---|
| S01 | [Footsteps (Grass/Sand & Stone)](https://opengameart.org/content/fantozzis-footsteps-grasssand-stone) | Fantozzi | CC0 1.0 | VERDE | - | Neutro | P1 | - |
| S02 | [Impact Sounds](https://kenney.nl/assets/impact-sounds) | Kenney | CC0 1.0 | VERDE | - | Neutro | P2 | - |
| S03 | [Ambient Bird Sounds](https://opengameart.org/content/ambient-bird-sounds) | isaiah658 | CC0 1.0 | VERDE | - | Neutro | P2 | - |
| S04 | [Chunky Explosion](https://opengameart.org/content/chunky-explosion) | Joth | CC0 1.0 | VERDE | - | Neutro | P2 | - |
| S05 | [Sonniss GDC Game Audio Bundle](https://sonniss.com/gameaudiogdc) | Varios | Propia, libre de derechos | ROJO | - | Neutro | - | El repositorio público distribuiría los WAV sueltos. |

## El ruido repetido

El código explica la causa: el eco de las lomas era una sola grabación sin posición que sonaba con cada disparo, unas cinco veces por segundo. Ahora hay como mucho uno cada 2,5 s y con otro tono; en el menú solo quedan viento y pájaros. **Nadie ha confirmado en Unity que haya desaparecido.** RX-015 lo cierra con escucha y traza.

Si persiste, mirar en este orden: truenos lejanos (`nextRumble`), fuego (`UpdateFireSound`) y voces que se quedan en bucle.

## Lo que ya hace `BattleAudio.cs`

32 voces con prioridad, grupos de volumen, toma cercana y lejana, interior amortiguado, límite de disparos lejanos, mecánica sincronizada y tono por arma. Cubre lo que ofrecen Prime Audio System y los paquetes de oclusión.

## Mejoras

| Mejora | Origen | Prioridad |
|---|---|---|
| Pasos por superficie, 4 a 6 tomas | Fantozzi y Kenney, CC0 | P1, RX-016 |
| Explosión en tres capas: golpe, cuerpo y escombros | Joth y Kenney, CC0 | P2 |
| Sonido apagado tras un muro | `World.LineOfSight`, idea de AudioOcclusion | P2 |
| Ambiente por zona: huerta, agua, pueblo | isaiah658, CC0, y lo actual | P2 |
| Motor por capas | Por encontrar con licencia CC0 | P2, RX-027 |
| Voces en castellano y otras lenguas | Grabación propia con permiso | F06 |

## Límite del repositorio público

Los paquetes gratuitos de Sonniss permiten uso en juegos, pero no redistribuir los archivos sueltos. En GitHub quedarían sueltos. **Usar solo CC0 o CC BY.** En Freesound cada sonido tiene su licencia; se comprueba uno a uno.
