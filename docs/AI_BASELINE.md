# Evolución medida de la IA

## Segunda ronda: F02-006 y manejo del arma

Medido con .NET. 400 partidas por escala en Conquista, semillas 1 a 400. «Antes» es el final de F02-005.

| | 10 contra 10, antes | ahora | 32 contra 32, antes | ahora |
|---|---|---|---|---|
| Victorias por bando | 197 – 203 | 196 – 204 | 202 – 198 | 210 – 190 |
| Cambios de sector por partida | 13,3 | **16,4** | 7,6 | **14,4** |
| Remontadas | 17,5 % | 19,5 % | 4,0 % | 4,3 % |
| Ventaja final del ganador | — | 34 % | 57 % (200 partidas) | **46 %** |
| Cambios de acción por bot y minuto | 23,2 | **18,7** | 26,8 | **16,8** |
| Decisiones sin progreso al moverse | 3,1 % | 2,5 % | 5,3 % | **3,1 %** |
| A cubierto estando amenazado | 32 % | 31 % | 34 % | 30 % |
| Duración media | — | 472 s | — | 600 s |

Qué cambió:

- **Asaltos generales.** El mando alterna reunión y ataque. Antes llegaban 7 atacantes contra 11 defensores; ahora, 16 contra 10, y ganan el 44 % de los asaltos.
- **Retirada sin dudas.** Quien pierde el ánimo aguanta si está cubierto y se aleja si no. Fue lo que más redujo los cambios de acción.
- **Cobertura algo menos protectora** para ambos bandos.
- **Munición, recarga y apuntado**, iguales para todos. No alteraron el equilibrio.

Se midieron y se descartaron: exigir que cada salto entre coberturas se complete (más dudas) y rutas que evitan zonas expuestas (menos cambios de sector).

**Sin resolver: en 32 contra 32, quien va ganando a mitad de partida gana el 95 % de las veces.** Las batallas son más movidas y menos aplastantes, pero siguen decidiéndose pronto. La medida de remontada, que exige haber ido un 10 % por detrás, es muy difícil de alcanzar con tantos soldados; conviene mirar también la ventaja final.

### Otros escenarios

| | Ataque o bando 0 – bando 1 | Duración media | Sin avanzar |
|---|---|---|---|
| Ofensiva 32 contra 32, 100 partidas | 66 – 34 | 540 s | 3,3 % |
| Asalto 10 contra 10, 200 partidas | 122 – 78 | 188 s | 2,3 % |
| Pueblo de pruebas 32 contra 32 | 31 – 29 en 60, medido en local | 708 s | 3,0 % |

En Ofensiva, una fase inicial con dos sectores simultáneos casi siempre la ganaba la defensa: la IA no reparte bien el ataque entre dos objetivos. El escenario empieza con uno.

## Primera ronda: F02-005

400 partidas por escala, semillas 1 a 400, mismas reglas de victoria.

| | 10 contra 10, antes | después | 32 contra 32, antes | después |
|---|---|---|---|---|
| Victorias por bando | 206 – 194 | 197 – 203 | 224 – 176 | 202 – 198 |
| Cambios de sector por partida | 5,1 | **13,3** | 3,7 | **7,6** |
| Remontadas | 13,8 % | **17,5 %** | 2,3 % | 4,0 % |
| Cambios de acción por bot y minuto | 30,3 | **23,2** | 25,5 | 26,8 |
| Decisiones sin progreso al moverse | 5,9 % | 3,1 % | 5,1 % | 5,3 % |
| A cubierto estando amenazado | 38 % | 32 % | 38 % | 34 % |
| Duración mediana | 311 s | 388 s | 329 s | 415 s |

**Remontada:** gana un bando que llegó a ir por detrás en al menos un 10 % de su fuerza inicial.

## Qué cambió (F02-005)

- Las decisiones tienen continuidad: solo las rompe una situación claramente distinta.
- Moral y fatiga, iguales para bots y humanos. Quien pierde el ánimo se retira y vuelve.
- El bando con menos sectores concentra un ataque conjunto en el menos defendido que conoce.
- Las escuadras se reúnen a cubierto; antes esperaban de pie y a la vista.
- Vista reducida de 110 a 65 m, aciertos más difíciles contra quien corre y muros entre sectores, para ambos bandos.

La auditoría de omnisciencia sigue en verde.

## Qué sigue mal

- **En 32 contra 32 casi no hay remontadas.** Quien defiende a cubierto mata mucho más de lo que pierde.
- En esa escala los bots no son más estables que antes.
- Se cubren algo menos, en parte porque ahora se mueven más.

Parte de la mejora viene del mapa y de las reglas, no solo de la IA: los cambios se midieron juntos.
