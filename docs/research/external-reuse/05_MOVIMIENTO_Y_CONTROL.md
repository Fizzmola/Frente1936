# 05 · Movimiento y control

**Conclusión:** el movimiento propio se conserva. Vive en el núcleo, sirve a jugador e IA y ya está listo para la red. Los controladores de Unity (gold-player, VeryHotShark, TheFirstPerson) mueven un objeto de Unity: adoptarlos partiría el estado en dos.

| Capacidad | Hoy | Mejora | Prioridad |
|---|---|---|---|
| Andar, correr, agacharse, tumbarse | Sí, con fatiga y transiciones | Verlo en Unity | P0 |
| Salto y franqueo | Sí, con prueba de sitio libre | - | - |
| Rozar muros y camiones | Desliza por ejes y por el costado del camión | Comparar con `Movement.fs` de fsharp-of-duty si aparecen atascos | P3 |
| Asomarse | Solo en la galería de modelos | Llevarlo al núcleo con exposición real | P1, RX-017 |
| Contener la respiración | No | Gasta fatiga y calma el balanceo | P1, RX-017 |
| Velocidad con la rueda | No | Idea de Zone Interdite; probar solo si el usuario la quiere | P3 |
| Ruido al moverse | Solo lo oye el jugador | Que lo oiga la IA | P1, RX-012 |

## Enemy Territory: Legacy

`bg_pmove.c` tiene 5.539 líneas y resuelve bien lo mismo que nosotros: cuerpo tumbado con cabeza y piernas comprobadas aparte, escalones y deslizamiento contra cinco planos. Es **GPL**: no se copia. El único concepto que merece una prueba propia es que un soldado tumbado no gire las piernas a través de un muro.

## Regla para cualquier cambio

El jugador y el bot pasan por el mismo `Intent`. Si una mejora solo funciona en `PlayerInput`, no está terminada.
