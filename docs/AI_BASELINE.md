# Evolución medida de la IA

Para la candidata 0.3.0, las comparaciones de referencia están en [avances con cobertura](#f02-012-escuadras-que-se-cubren-al-avanzar-17-12-2026), [combate en calles](#f02-013-combate-en-calles-17-12-2026) y [efecto del vendaje](#f03-008-efecto-del-vendaje-en-las-partidas-autónomas). Son mediciones de simulación. El registro del editor, la build y el protocolo de la prueba manual están en [VALIDATION.md](VALIDATION.md). Las rondas de abajo conservan sus bases históricas.

## Tercera ronda: F02-007, F02-008 y clase de asalto

Medido con .NET, mismas semillas, desde la 1. «Líder a mitad» es cuántas veces gana quien va por delante al gastarse la mitad de las fuerzas. En un duelo equilibrado y al azar sería un 75 %: por debajo no hay bola de nieve.

| Conquista | Partidas | Líder a mitad | Remontadas | Ventaja final | Victorias |
|---|---|---|---|---|---|
| Paralelo 32, antes | 400 | 95 % | 4,3 % | 46 % | 210 – 190 |
| **Paralelo 32, ahora** | 400 | **86 %** | **14,5 %** | 40 % | 195 – 205 |
| Paralelo 10, antes | 400 | 87 % | 19,5 % | 34 % | 196 – 204 |
| **Paralelo 10, ahora** | 400 | **76 %** | **32 %** | 29 % | 215 – 185 |
| Pueblo 32 | 100 | 80 % | 25 % | 31 % | 48 – 52 |
| **Frente 32, cinco sectores** | 400 | **77 %** | 1,8 % | **9 %** | 207 – 193 |
| Frente 50 | 100 | 70 % | 0 % | 7 % | 48 – 52 |
| Frente 100 | 40 | 65 % | 0 % | 8 % | 23 – 17 |

En «Frente» casi no hay remontadas porque nadie llega a ir un 10 % por detrás: las batallas están igualadas hasta el final.

Qué cambió:

- **El mando adapta el plan.** Alterna presión en todo el frente y asalto concentrado cuando el que usa no gana terreno. Ninguno es mejor siempre: con solo asaltos, el ataque a dos objetivos ganaba 15 de 60; con solo presión, 55 de 60, pero en Asalto bajaba a 16 de 60.
- **Guarnición.** Al contraatacar, hasta un tercio de las escuadras guarda lo conquistado. En cinco sectores, quien va por delante al 25 % pasó de ganar el 91 % al 63 % (50 partidas, en local).
- **Dirección de ataque.** Evita contactos conocidos y lo que ya falló. Aporta poco; los flancos muy abiertos empeoraban y se descartaron.
- **Objetivos asegurados** en Ofensiva tras 45 s, iguales para quien ataque.
- **Clase de asalto**, con arma corta, para ambos bandos.

**Dependencia del mapa.** Es grande y no la arregla la IA: con sectores en paralelo, el que domina defiende cerca de los suyos; con sectores escalonados, avanzar aleja de los refuerzos. Los mapas futuros deben tener profundidad. `front_32` es el recomendado.

Peor que antes: los cambios de acción suben de 16,8 a 19,8 por bot y minuto en 32 contra 32, porque hay más cambios de plan y combate cercano. En Ofensiva con dos objetivos iniciales, el ataque ahora gana demasiado.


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
| Pueblo de pruebas 32 contra 32, 100 partidas | 52 – 48 | 708 s | 3,0 % |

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

## F02-012: escuadras que se cubren al avanzar (17-12-2026)

Bajo amenaza, la mitad de turno solo salta con valor alto si la otra mitad está disparando o suprimiendo. Quien ya ha empezado el salto lo termina. Medido con `src/Frente.Headless`:

| Medida | Antes (F02-010) | F02-012 |
|---|---|---|
| Saltos bajo amenaza cubiertos (prueba, 3 semillas) | 61 % | 67 % |
| 32 contra 32, semillas 1-100: cambios por bot y minuto | 17,1 | 16,8 |
| Atasco | 3,3 % | 3,1 % |
| Victorias 32 contra 32 | 54-46 | 51-49 |
| village_32, semillas 61-260 | 100-100 | 116-84 |
| village_32, semillas 261-460 | 107-93 | 108-92 |
| offensive_32, semillas 61-260 | 95-105 | 109-91 |

En Pueblo, las 400 semillas dan 56 % al bando 0 con F02-012 y 52 % antes. Es una diferencia pequeña, pero hay que vigilarla en F02-013 (combate en calles).

## F02-013: combate en calles (17-12-2026)

**Calle:** casilla libre, a más de 2,6 m de cualquier obstáculo y a menos de 10 m de un edificio. Sale solo de la geometría del mapa (`World.IsStreet`), igual para los dos bandos; la prueba comprueba que es simétrica. **Expuesto en calle:** decisión tomada en calle con una amenaza conocida por percepción y sin nada que cubra de ella. Ningún bot recibe información nueva.

Cambios:

- El camino cuesta 1,3 veces más por casilla de calle, así que sigue las fachadas cuando el rodeo es corto.
- Los puestos de la escuadra evitan el centro de la calle (−4 en la puntuación).
- Quien avanza amenazado y está en plena calle corre hasta salir de ella, aunque no sea el turno de su mitad.

Mismas semillas, `src/Frente.Headless`, línea base medida en el develop de F02-012 (8e97400) con la métrica nueva:

| Medida | Antes | F02-013 |
|---|---|---|
| village_32, 61-260: expuesto en calle (s por bot y minuto) | 6,00 | **4,48** (−25 %) |
| village_32, 61-260: en calle | 10,41 | 7,49 |
| village_32, 61-260: atasco | 3,4 % | 3,4 % |
| village_32, 61-260: victorias | 116-84 (58 %) | **103-97 (51,5 %)** |
| village_32, 261-460: expuesto / atasco / victorias | 6,06 / 3,4 % / 108-92 | 4,55 / 3,3 % / 105-95 |
| village_32, 400 semillas: bando 0 | 56 % | **52 %** |
| Conquista 32, 1-100: expuesto / atasco / victorias | 5,64 / 3,1 % / 51-49 | 4,68 / 3,0 % / 46-54 |
| Ofensiva 32, 61-260: expuesto / atasco / victorias | 8,76 / 3,3 % / 109-91 | 6,66 / 3,4 % / 94-106 |
| Cambios por bot y minuto (village / 32 / ofensiva) | 17,1 / 16,8 / 18,0 | 16,7 / 16,8 / 17,8 |
| Prueba (village_32, semillas 1-2, 4 min): expuestos por mil decisiones | 89,6 | 71,3 (umbral 80) |

Cumple el criterio: baja el tiempo expuesto, el atasco de village_32 no sube y las victorias quedan en el 45-55 %. En Ofensiva el atasco sube una décima (3,3 → 3,4 %) y el ataque pasa de ganar 109 a 94 de 200: queda más equilibrada, pero conviene vigilarla.

Variantes descartadas (60 semillas, salvo indicación):

| Variante | Resultado |
|---|---|
| Coste 1,8, puestos −4, correr, +0,1 a cubrirse en calle (200 semillas) | Expuesto 3,53, pero Ofensiva 65-135, Pueblo 88-112 y atasco 3,8 % |
| Solo coste 1,8 | Ofensiva de 38-22 a 19-41: el atacante da demasiado rodeo |
| +0,1 a cubrirse en calle | Sube el atasco (3,5 %): corren a coberturas y se estorban |
| Sin la penalización de puestos | Pueblo 121-79 (200 semillas) |

## F03-008: efecto del vendaje en las partidas autónomas

Se repitieron los lotes de F02-013 con las mismas semillas. El atasco se redondea a una décima, igual que en las cifras previas.

| Lote | Victorias antes · ahora | Atasco antes · ahora | Exposición en calle antes · ahora (s por bot y minuto) |
|---|---|---|---|
| Pueblo, 61–260 | 103–97 · 111–89 | 3,4 % · 3,4 % | 4,48 · 4,53 |
| Pueblo, 261–460 | 105–95 · 105–95 | 3,3 % · 3,5 % | 4,55 · 4,51 |
| Conquista 32, 1–100 | 46–54 · 58–42 | 3,0 % · 3,0 % | 4,68 · 4,67 |
| Ofensiva, 61–260 | 94–106 · 98–102 | 3,4 % · 3,5 % | 6,66 · 6,80 |

En Pueblo, el bando 0 pasa del 52 % al 54 % en las 400 semillas. El primer lote alcanza el 55,5 %, medio punto por encima del criterio anterior. El atasco aumenta en el segundo lote de Pueblo y en Ofensiva. Conviene vigilar ambas medidas al añadir nuevas funciones de escuadra.

## F03-013: clase Sanitario (17-12-2026)

Cada escuadra cambia un fusilero por un sanitario (`squad rifle support rifle assault medic rifle`). Lleva mosquetón, venda a un compañero a 2 m o menos en 3 s (no en 4) y lo deja con 100 de vida (no con 70). Para sí mismo usa el vendaje normal. El bot sanitario acude a heridos graves de su escuadra (vida < 60, a 25 m o menos) solo si no ve enemigos, no está amenazado y no tiene fuego encima. Del compañero solo usa la posición, como haría un jugador con su escuadra; no recibe información del adversario.

Medido en la nube con `src/Frente.Headless` (Release, .NET 10.0.116, Linux), mismas semillas. «Antes» es el develop de F03-012; repite exactamente las cifras de F03-008.

| Lote | Victorias antes · ahora | Atasco antes · ahora | Líder a mitad antes · ahora | Exposición en calle antes · ahora |
|---|---|---|---|---|
| Pueblo, 61–260 | 111–89 · **100–100** | 3,40 % · 3,42 % | 79,5 % · 84 % | 4,53 · 4,59 |
| Pueblo, 261–460 | 105–95 · **102–98** | 3,48 % · 3,42 % | 79,5 % · 86 % | 4,51 · 4,59 |
| Conquista 32, 1–400 | 217–183 · **192–208** | 3,07 % · 3,19 % | 87 % · 86 % | — |
| Ofensiva, 61–260 | 98–102 · 109–91 | 3,48 % · 3,68 % | — | 6,80 · 6,87 |

Vendajes por partida: unos 11 de sanitario a compañero y 61–67 propios (Conquista 32 y Pueblo, 40–150 semillas).

Cumple el criterio de la tarea: victorias entre 45 y 55 % y atasco sin subir más de 0,2 puntos. En Ofensiva el atasco sube justo 0,20 puntos: está en el límite.

**A vigilar:** en el Pueblo, quien va por delante a mitad de partida gana más a menudo (del 79,5 % a 84–86 %): curar ayuda algo más a quien ya domina. En Conquista 32 no se aprecia. Conviene repetir esta medida al añadir la granada (F03-015).

## F03-015: granada de mano (17-12-2026)

La clase de asalto lleva dos granadas por vida. Se lanzan hacia donde se mira, de 5 a 30 m; un muro alto las detiene y caen delante. Estallan a los 4 s del lanzamiento: daño pleno (110) hasta 2 m, que baja hasta 0 a 7 m. Los muros altos tapan la onda; agachado o tumbado tras una cobertura baja se recibe el 35 %. Todos a 12 m o menos con línea libre reciben supresión. Hieren también a los propios, pero esa baja no cuenta para quien la lanzó. El bot de asalto lanza solo contra un enemigo que conoce, a 9-26 m, parapetado y sin muros altos en medio. No lo hace si algún compañero está a menos de 9 m de donde caerá, y deja 12 s entre una granada y la siguiente.

Medido en la nube con `src/Frente.Headless` (Release), mismas semillas. «Antes» es el develop de F03-014 (ya con Sanitario).

| Lote | Victorias antes · ahora | Atasco antes · ahora | Líder a mitad antes · ahora |
|---|---|---|---|
| Pueblo, 61–260 | 100–100 · 105–95 | 3,42 % · 3,38 % | 84 % · 83 % |
| Pueblo, 261–460 | 102–98 · 113–87 | 3,42 % · 3,35 % | 86 % · 83,5 % |
| Pueblo, 461–660 | 106–94 · 98–102 | 3,40 % · 3,32 % | 84,5 % · 85 % |
| Conquista 32, 1–400 | 192–208 · 201–199 | 3,19 % · 3,14 % | 86 % · 86 % |
| Ofensiva, 61–260 | 109–91 · 100–100 | 3,68 % · 3,60 % | — |

Granadas por partida: 16,8 en el Pueblo, unas 9 en Conquista 32 y 2,5 en Ofensiva. En el Pueblo hieren a 25 por partida, y 1,9 de ellos son del propio bando: los compañeros se mueven después del lanzamiento.

Las victorias del bando 0 en el Pueblo, sumando los tres lotes, son 316 de 600 (52,7 %; antes 51,3 %). El segundo lote solo, con un 56,5 %, supera el 55 %; el tercero lo compensa. Atasco a la baja en todos los lotes y la ventaja de quien va por delante en el Pueblo, algo menor. Cumple el criterio de la tarea.

## F03-017: casa con interior en el Pueblo (17-12-2026)

Nueva orden de escenario `house x y ancho alto borde@centro…`. Crea cuatro muros altos de 0,4 m con huecos de puerta de 3 m, que el núcleo trata como cualquier otro muro. En el Pueblo, el bloque `97 40 14 18` pasa a ser una casa hueca con una puerta oeste, a la calle lateral, y otra este, desplazada, a la calle principal. La simetría crea la del otro bando. De la calle lateral a la principal, la ruta más corta la atraviesa.

Mismas semillas, `src/Frente.Headless`. «Antes» es el develop de F03-016 (con granada):

| Lote | Victorias antes · ahora | Atasco antes · ahora | Líder a mitad antes · ahora |
|---|---|---|---|
| Pueblo, 61–260 | 105–95 · 112–88 | 3,38 % · 3,37 % | 83 % · 82 % |
| Pueblo, 261–460 | 113–87 · 107–93 | 3,35 % · 3,33 % | 83,5 % · 85,5 % |
| Pueblo, 461–660 | 98–102 · 106–94 | 3,32 % · 3,40 % | 85 % · 82,5 % |

En las 600 partidas, el bando 0 gana 325 (54,2 %; antes 52,7 %). El primer lote, con un 56 %, supera el 55 %. Atasco: como mucho +0,08 puntos.

Uso de la casa: 0,18 s dentro por bot y minuto, unos 11 s por hora de bot. Los bots solo la cruzan cuando es su ruta más corta; todavía no la buscan como refugio. Si se quiere más uso, sería una tarea de IA aparte.

**A vigilar:** el bando 0 lleva tres mediciones seguidas en el Pueblo por encima del 52 % (52,7 % y 54,2 %). El mapa es simétrico y el bando 1 tiene la casa reflejada, así que puede ser ruido. Conviene un lote más grande cuando se añada la barricada.

## F03-019: barricada rompible (17-12-2026)

Nueva orden de escenario `barricade x y ancho alto`. Crea un obstáculo alto con 100 de resistencia. Mientras está entera bloquea el paso, la vista y la metralla. Una granada la daña según la misma curva que a los soldados (`Grenade.DamageAt` hasta su caja), así que una que caiga a su lado (≤ 2 m) la rompe y una a 4–6 m solo la daña. Rota, su caja sigue en la lista pero queda abierta: `World.SetOpen` rehace paso, cobertura y calle solo en las celdas a 12 m de ella. Las pruebas comparan el resultado con el mapa calculado entero sin la barricada y coinciden celda a celda. Su estado (resistencia, rota, reconstrucciones) va en el guardado, formato 7; los guardados 3–6 se cargan con todas enteras.

En el Pueblo, `barricade 80 62 2 8` cierra el callejón oeste hacia la Plaza entre dos manzanas. La simetría pone la otra en el callejón este del bando 1.

IA:

- **Romper (`Breach`).** Un Asalto que avanza sin enemigo a la vista, con una barricada entera entre 8,5 y 20 m y su destino al otro lado, la rompe con una granada. La línea a su destino debe pasar a menos de 4 m de la caja, y no puede haber ningún compañero a 12 m de ella. Después espera agachado a que estalle.
- **Apartarse (`Dodge`).** Cualquier bot se aparta del punto donde va a estallar una granada de su bando, porque los suyos avisan. Antes, 1,6–1,9 de cada 25 heridos por granada eran del propio bando. Ahora son 0,3 por partida.

Mismas semillas, `src/Frente.Headless`. «Antes» es F03-017 (casa):

| Lote | Victorias antes · ahora | Atasco antes · ahora | Expuesto en calle antes · ahora | Heridos propios por granada antes · ahora |
|---|---|---|---|---|
| Pueblo, 61–260 | 112–88 · 102–98 | 3,37 % · 3,38 % | 4,60 · 4,62 | 1,6 · 0,3 |
| Pueblo, 261–460 | 107–93 · 104–96 | 3,33 % · 3,42 % | 4,62 · 4,62 | 1,7 · 0,3 |
| Pueblo, 461–660 | 106–94 · 97–103 | 3,40 % · 3,39 % | 4,60 · 4,60 | 1,5 · 0,3 |
| Conquista 32, 1–100 | — · 53–47 | — · 3,18 % | — · 4,62 | — · 0,0 |
| Ofensiva, 61–260 | 100–100 · 101–99 | 3,60 % · 3,57 % | — · 6,92 | — · 0,0 |

En las 600 partidas del Pueblo, el bando 0 gana 303 (50,5 %; antes 54,2 %): desaparece el sesgo que se vigilaba desde F03-015. Atasco: como mucho +0,09 puntos. En el Pueblo se rompen 1,4 barricadas por partida y los bots pasan 0,06 s por minuto en el hueco abierto. Conquista 32 y Ofensiva no tienen barricadas: solo les afecta `Dodge`.

Variantes descartadas:

| Variante | Resultado |
|---|---|
| Sin IA de ruptura | 0,00 rotas por partida: los bots nunca la usaban |
| Línea exacta a su destino (sin margen) | 0,02 rotas por partida |
| Margen de 4 m, sin esperar ni apartarse | 1,5 rotas, pero 5,8 heridos propios por partida |
| Con espera del lanzador, sin `Dodge` | 5,4 heridos propios: los compañeros entran en la explosión |

**Pendiente:** las balas no dañan la barricada, solo las granadas. Decidirlo si en Unity se echa de menos.

## F03-021: Apoyo rehace la barricada (17-12-2026)

Un soldado de Apoyo vivo, quieto, a menos de 2,5 m de una barricada rota y con el hueco vacío puede rehacerla manteniendo la acción 5 s. Lo comprueba `Simulation.RebuildSite`, la misma regla para el jugador y la IA. Cada bando puede rehacer cada barricada una vez por partida (`Barricade.Rebuilt`, un bit por bando). Si alguien entra en el hueco, el progreso vuelve a cero, y al terminar se comprueba otra vez. Rehecha, vuelve a bloquear y se rehace la navegación de su zona. Guardado: formato 8, con el progreso y la barricada en curso de cada soldado.

IA: un Apoyo bot la rehace si se cumplen estas condiciones:

- No ve enemigos ni está amenazado.
- Su escuadra tiene un sector de su bando a menos de 45 m de la barricada.
- La barricada queda del lado del enemigo respecto a ese sector, es decir, defienden ese paso.
- Está a menos de 40 m de ella.

Se coloca pegado a la cara que mira a su sector.

Mismas semillas que F03-019. «Antes» es F03-019:

| Lote | Victorias antes · ahora | Atasco antes · ahora | Rotas / rehechas por partida |
|---|---|---|---|
| Pueblo, 61–260 | 102–98 · 108–92 | 3,38 % · 3,44 % | 1,43 / 0,08 |
| Pueblo, 261–460 | 104–96 · 97–103 | 3,42 % · 3,44 % | 1,46 / 0,12 |
| Pueblo, 461–660 | 97–103 · 97–103 | 3,39 % · 3,44 % | 1,46 / 0,10 |

En las 600 partidas, el bando 0 gana 302 (50,3 %). Atasco: como mucho +0,06 puntos. Los bots la rehacen poco, unas 0,1 veces por partida: solo cuando su escuadra ya defiende un sector propio cerca y nadie les amenaza. Conquista 32 y Ofensiva no tienen barricadas y no cambian.

## F03-024: Belchite provisional (17-12-2026)

Conquista 32 contra 32, semillas 1–200. Ejecutar `dotnet run -c Release --project src/Frente.Headless -- game/Assets/StreamingAssets/Scenarios/belchite_plaza.scenario 1 200`. Para el control, repetir con `village_32.scenario` y las mismas semillas. El atasco es la media de la columna `atasco%`, que se redondea a enteros por partida.

| Escenario | Victorias por bando | Atasco medio | Tiempo interior, s por bot y minuto |
|---|---:|---:|---:|
| Pueblo de pruebas | 104–96 | 3,46 % | 0,19 |
| Belchite provisional | 99–101 | 3,32 % | 0,35 |

El primer trazado concentraba obstáculos junto a las entradas y la plaza, con atascos típicos del 6–8 %. Se quitaron piezas bajas, se despejaron los accesos del patio y se retranqueó el volumen reservado para la iglesia. El test de escenario comprueba el cruce del patio a la calle por las dos puertas y detecta decisiones de los bots dentro de las casas en una partida. La presentación y el recorrido desde el editor siguen pendientes.

## F03-022: camión de transporte en el núcleo (18-12-2026)

Nueva orden de escenario `truck x y rumbo bando`. El rumbo va en grados, como las cámaras: 0 hacia +y y 90 hacia +x. La simetría pone el camión reflejado al otro bando. En el Pueblo hay un camión por bando aparcado detrás de su base (4, 80), fuera de los carriles de las escuadras.

Física de juego, sin terceros:

- **Movimiento.** Modelo de bicicleta: 11 m/s como máximo, 3 m/s² de aceleración, frenada de 7 m/s², 3,6 m de batalla y un volante de ±0,6 rad.
- **Choques.** Tres círculos de 1,15 m cubren la caja de 6 × 2,2 m. Si la nueva pose toca un muro, el borde, otro camión o a alguien a pie, el camión se queda donde estaba y se para: ni atraviesa ni atropella.
- **A pie.** Los soldados chocan con el camión.
- **Subir.** Solo se sube a uno del propio bando, a menos de 2,5 m y casi parado (≤ 1,5 m/s). El primero que sube conduce; los demás van en la caja. Ocho asientos, una escuadra.
- **Bajar.** Se baja casi parado, por el costado del asiento, por detrás, por el otro costado o por delante, al primer sitio libre.
- **Montado.** Ni anda, ni dispara, ni venda. Al morir, deja libre el asiento.
- **Guardado.** Formato 9.

IA: un bot que se queda montado, por ejemplo porque el jugador cambia de soldado, se baja en cuanto el camión se para. Usar el camión a propósito es F03-026.

**Regresión.**
- Escenarios sin camión: Belchite, Ofensiva, Frente, Asalto 10 y Conquista 32, 20 partidas cada uno. La huella conjunta es idéntica a la de `develop`.
- Pueblo, con los camiones aparcados: las 600 partidas de las semillas 61–660 dan los mismos ganadores, duraciones, bajas y atasco (3,44 %) que en F03-021. Solo cambia la huella, que ahora incluye la posición de los camiones. Los bots no tropiezan con ellos.

## F03-026: los bots llevan a su escuadra en camión (18-12-2026)

Pueblo de pruebas, Conquista 32 contra 32: 600 partidas, lotes de 200 con semillas 61, 261 y 461 (`Frente.Headless`). La comparación es con F03-022, donde los camiones estaban aparcados y no los usaba nadie.

| Medida | F03-022 | F03-026 |
|---|---|---|
| Victorias (bando 0 – bando 1) | 302 – 298 | 317 – 283 (52,8 %) |
| Por lote | 108-92, 97-103, 97-103 | 95-105, 108-92, 114-86 |
| Atasco | 3,44 % | 3,62 % |
| Expuesto en calle (s por bot y minuto) | 4,60 | 4,59 |
| Duración media | — | 645–664 s |

Transportes por partida, media de los tres lotes:

| Decididos | Salen | Llegan | Cortados | Anulados al subir | Soldados llevados | Marchas atrás |
|---|---|---|---|---|---|---|
| 4,21 | 2,82 | 2,36 | 0,46 | 1,39 | 15,1 | 0,43 |

- **Completados.** El 84 % de los que salen llega al desembarco. Los cortados lo son casi siempre por contacto con el enemigo; con la ruta cortada solo lo provocan las pruebas.
- **Anulados al subir.** Casi todos por amenaza cercana mientras suben. En el lote 61 fueron 87 del bando 0 y 113 del bando 1, de 200 partidas.
- **Atasco: cómo se corrigió.** Antes de corregir los camiones aparcados, el atasco era del 7,0 %. Los camiones se quedan en los desembarcos, en la boca de los callejones, y los soldados empujaban contra su caja girada. El arreglo:
  - Sus casillas se tapan para quien va a pie.
  - El atajo en línea recta no las cruza (con 0,9 m de margen y sin cruzarlas, el soldado oscilaba sobre el borde).
  - Contra el costado se desliza.
  - Con 1,4 m de margen en vez de 0,9 fue peor (5,2 %).
- **Equilibrio.** Con los desembarcos en coordenadas pares, la rejilla de 2 m no se reflejaba igual: el bando 1 conducía 3 s más por viaje y el bando 0 ganaba el 54–56 % en todas las variantes. En coordenadas impares, el 52,8 %.

**Regresión.** La huella es idéntica a `develop` en los escenarios sin camión: Belchite, Ofensiva, Frente, Asalto 10, Conquista 32 y la Conquista 32 contra 32 de código. Ni el aparcado ni el deslizamiento hacen nada sin camiones.

**Límites.**
- Solo el Pueblo tiene camiones y desembarcos.
- Un camión hace un viaje por partida o pocos más, porque se queda en el desembarco y solo sale con una escuadra a 35 m. No vuelve a la base: es una propuesta para más adelante.
- Los conductores no esquivan a otros camiones en marcha: hay uno por bando y no se cruzan.

## F03-029: IA a pie, casos torpes del Pueblo (18-12-2026)

**Cómo se buscaron.** Un detector fuera del repositorio jugó 20 partidas del Pueblo (semillas 61–80, 8 min) y marcó cinco tipos de episodio:
- dar vueltas sin avanzar;
- ir y volver dos veces entre los mismos dos destinos (ping-pong);
- amontonarse quietos;
- quedarse quieto al descubierto con una amenaza conocida;
- rezagarse de la escuadra.

El ping-pong era con diferencia lo más frecuente: unas 156 veces por partida. Casi siempre era entre «avanza…» y «busca una posición protegida».

**Caso 1. Ida y vuelta entre el puesto y una cobertura cercana.**
- *Dónde verlo:* semilla 61. Apoyo republicano (soldado 13, escuadra 2) en el borde nordeste de la Plaza, entre el segundo 50 y el 65.
- *Qué pasaba:* iba a su puesto de la formación (123, 79), que está al descubierto, y allí se cubría en (127, 73). Desde la cobertura volvía a su puesto, porque le tocaba avanzar, y se repetía cada 1–2 s.
- *Causa:* las dos reglas se contradicen. El puesto está al descubierto y la cobertura está a más de 1,5 m del puesto.
- *Corrección:*
  - Con una amenaza conocida o recordada hasta 20 s, si el puesto queda expuesto a ella o a una de las otras dos amenazas más relevantes que recuerda, su destino pasa a ser la casilla protegida más cercana al puesto (a 8 m como mucho).
  - Esa casilla favorece la que está cerca del soldado, para no saltar de una a otra.
  - Se llega hasta 0,7 m y se arranca otra vez a más de 1,2 m.
  - No guarda estado nuevo y solo usa lo que el soldado sabe.
- *Resultado:* en la misma semilla se queda en (127, 73) disparando y cubriendo.

**Caso 2. El Apoyo que va a rehacer la barricada da media vuelta.**
- *Qué pasaba:* hacía 30 m hacia la barricada, recordaba una amenaza, volvía a su puesto y, al olvidarla, salía otra vez. Ocurría unas 0,6 veces por partida.
- *Corrección:* sigue saliendo solo sin amenaza reciente. Una vez en camino (su destino ya es el sitio de la obra), solo lo para ver a alguien o estar bajo fuego.

**Prueba** (`FootAiTests`, semillas 61–66, 6 min):

| Ida y vuelta | Antes | Después | Límite de la prueba |
|---|---|---|---|
| Entre avanzar y cubrirse | 665 | 395 | 500 |
| Al rehacer la barricada | 13 | 0 | 3 |

**Partidas automáticas, Pueblo** (600 partidas, semillas 61, 261 y 461):

| Medida | Antes (F03-026) | Ahora |
|---|---|---|
| Expuesto en calle (s por bot y minuto) | 4,59 | 4,35 |
| Decisiones a cubierto | 33,7 % | 37,1 % |
| Atasco | 3,62 % | 3,44 % |
| Cambios de acción (por bot y minuto) | 16,7 | 16,1 |
| Barricadas rehechas por partida | 0,11 | 0,33 |
| Victorias (bando 0 – bando 1) | 317 – 283 | 328 – 272 |

Con 400 semillas más (661–1060), las 1000 partidas dan un 51,9 % antes y un 53,3 % ahora para el bando 0, dentro de la banda del 45–55 %.

**Otros escenarios** (antes con `develop`, ahora con el cambio):

| Escenario | Partidas | Victorias | Cubierto | Expuesto en calle | Atasco |
|---|---|---|---|---|---|
| Ofensiva, semillas 61– | 200 | 101-99 → 108-92 | 37,0 → 39,3 % | 6,92 → 6,65 | 3,57 → 3,67 % |
| Conquista 32 contra 32 | 150 | 78-72 → 79-71 | 35,7 → 40,6 % | 4,68 → 4,58 | 3,17 → 3,23 % |
| Frente | 100 | 55-45 → 58-42 | 36,2 → 39,4 % | 5,86 → 5,51 | 3,06 → 2,99 % |
| Belchite | 100 | 49-51 → 56-44 | 9,2 → 9,9 % | 7,76 → 7,93 | 3,32 → 3,28 % |

**Qué no cambia.** La medida general de vueltas atrás (A, B, A) sigue en el 40 % de los cambios. Cuenta también los saltos normales (avanzar, cubrirse, avanzar), así que no sirve para estos casos. Quedan unos 200 vaivenes de más de 3 m por partida: la mayoría son saltos y comprobaciones de la última posición conocida. Se revisaron varios ejemplos y no parecen torpes, pero conviene verlos en espectador.

## F03-032: pistola secundaria de Apoyo y Sanitario (18-12-2026)

**Qué hace.** Apoyo y Sanitario llevan una pistola provisional: 8 cartuchos, recarga de 2 s, tiro a tiro, útil hasta unos 25 m. Cada arma guarda sus cartuchos. Sacarla o guardarla cuesta 0,6 s sin disparar y pierde la recarga a medias. Un bot la saca si:
- ve a un enemigo a 20 m o menos;
- y su arma larga está vacía o le falta más de 1 s para acabar de recargar.

Vuelve al arma larga cuando lleva 3 s sin saber de nadie cerca, o si vacía la pistola y el arma larga aún tiene cartuchos. Entre dos cambios pasan al menos 2 s. Solo usa lo que el soldado sabe.

**Uso medido** (20 partidas del Pueblo, semillas 61–80):
- 16,8 cambios de arma por partida;
- 23,2 disparos de pistola por partida (0,56 % de los disparos);
- 2,9 bajas con pistola por partida.

Es una decisión poco frecuente, de cruce cercano.

**Ajuste descartado.** Con 15 m y guardando la pistola en cuanto perdía de vista al enemigo, casi no disparaba: 2 cambios y 0 disparos en la semilla 61. Además iba y venía cada 2 s.

**Dos correcciones que destapó la pistola.** Cualquier cambio en la partida las sacaba a la luz; con la pistola salieron en las pruebas.
- *Esquiva de una granada propia.* Un bot se apartaba solo a menos de 7,5 m del punto de caída. Entre dos decisiones recorre más de un metro, así que quien avanzaba hacia la granada entraba en el radio antes de verla. En la semilla 61, un fusilero de otra escuadra que estaba a 22 m al lanzarse la granada de la brecha acabó herido. Ahora se aparta a 9,5 m.
- *Apoyo que va a rehacer la barricada.* Salía hacia la obra tras 6 s sin amenaza, y el siguiente disparo oído le devolvía a la cobertura. Sin la pistola, el mismo detector de F03-029 contaba 11 idas y vueltas con el nuevo margen de esquiva. Ahora solo sale si no recuerda ninguna amenaza en 20 s, la misma cautela que su puesto (F03-029). Ya en camino, sigue como antes.

**Prueba** (`FootAiTests`, semillas 61–66, 6 min):

| Ida y vuelta | F03-029 | Ahora | Límite |
|---|---|---|---|
| Entre avanzar y cubrirse | 395 | 390 | 500 |
| Al rehacer la barricada | 0 | 1 | 3 |

**Partidas automáticas** (mismas semillas que F03-029):

| Escenario | Partidas | Victorias | Atasco | Cubierto | Cambios de acción | Acierto |
|---|---|---|---|---|---|---|
| Pueblo, semillas 61, 261 y 461 | 600 | 328-272 → 320-280 (53,3 %) | 3,44 → 3,43 % | 37,1 → 37,2 % | 16,09 → 16,06 | 22,1 → 22,0 % |
| Conquista 32 contra 32 | 150 | 79-71 → 78-72 | 3,23 → 3,11 % | 40,6 → 39,9 % | 15,7 → 15,9 | 17,3 → 17,3 % |

**Huella.** Cambia en todos los escenarios: los dos ajustes de IA afectan a cualquier partida, y Apoyo y Sanitario están en todas. Antes de esos dos ajustes, quitar la pistola desde el escenario (`sidearm both support none` y `sidearm both medic none`) daba lo mismo que `develop` en la prueba de dificultad (58 y 69 bajas): sin pistola, el código nuevo no cambiaba nada.

**Prueba de dificultad.** `DifficultyOnlyChangesTheEnemyBotsAim` pasa de 6 a 12 semillas. Con 6, el ruido invertía la comparación con la pistola: 65 bajas en fácil y 64 en difícil. Con 40 semillas son 458 y 537, y con 12 son 137 y 150.

## F03-034: Ingeniero y sacos terreros (17-12-2026)

La primera versión de Claude (`b0c3282`) daba 3,94 % de atasco en el Pueblo. La comprobación de progreso se actualiza al viajar (`BotBrain.Travel`). El constructor quieto pide `Rebuild` y no actualiza ese progreso, así que no suma directamente decisiones atascadas. Se conservó la misma métrica para todas las comparaciones.

En 64 partidas (semillas 61–124), con el Ingeniero y sin anclajes se obtuvo 3,67 %. El diseño inicial marcó 3,84 %. Acortar a 3 m sin mover los anclajes marcó 3,91 %. Desplazarlos hacia el borde oeste de la calle, de x=113 a x=111, junto con el espejo al este, bajó a 3,59 %. Otra variante acercó los sacos de 4 m a diferentes piezas de fachada y obtuvo 3,58 %. Ambas candidatas pasaron a la batería completa para evitar elegir por un solo lote corto.

| Disposición, Pueblo 32 contra 32 | Victorias en 600 partidas | Atasco en semillas 61–260 | 261–460 | 461–660 | Media |
|---|---:|---:|---:|---:|---:|
| Anclajes de 5 m, checkpoint de Claude | 322–278 | 3,94 % | 3,87 % | 4,02 % | 3,94 % |
| Anclajes de 4 m, alternativa junto a fachadas | 322–278 | 3,60 % | 3,54 % | 3,62 % | 3,59 % |
| Anclajes de 3 m al borde de la calle, elegidos | **312–288 (52,0 %)** | **3,62 %** | **3,48 %** | **3,48 %** | **3,53 %** |

La variante elegida cumple el límite de 3,8 % en cada lote, deja un corredor comprobable y da el mejor equilibrio global de las medidas. El guardado, la duración de obra y la IA del Ingeniero conservan las reglas del checkpoint. En Conquista 32 sin Ingeniero ni sacos, el checkpoint ya dio la misma huella que la base en 150 partidas. El ajuste final cambia solo anclajes del Pueblo.

Para reproducir el resultado, ejecutar `Frente.Headless` con `village_32.scenario` y semillas iniciales 61, 261 y 461, 200 partidas por lote, y pasar los CSV a `tools/battery_summary.py`. `atasco%` se redondea por partida antes de promediar.

## F03-028: vuelta del camión a la base (17-12-2026)

Tras un desembarco completo, el conductor vuelve con la caja vacía. Reutiliza el buscador y el control del viaje de ida. Sigue hacia atrás el recorrido dentro de su mitad del mapa para dejar el vehículo orientado hacia el Pueblo al aparcar. Si no hay ruta, sube otro pasajero o se agota el tiempo, se detiene y el conductor baja. El estado se conserva con los campos de transporte ya guardados.

Con el umbral anterior de 50 m de ahorro, las vueltas eran frecuentes pero pocos grupos aprovechaban un segundo viaje. El umbral final de 36 m mantiene una ganancia mínima y permite recoger unidades más cerca de la salida de su base. Mediciones de la candidata, 120 partidas por lote:

| Semillas | Victorias bando 0–1 | Atasco | Viajes completos por partida | Vueltas a base por partida |
|---|---:|---:|---:|---:|
| 61–180 | 73–47 | 3,62 % | 2,96 | 2,83 |
| 261–380 | 62–58 | 3,70 % | 3,03 | 2,82 |
| 461–580 | 57–63 | 3,52 % | 2,88 | 2,76 |
| **Total** | **192–168 (53,3 % bando 0)** | **3,61 %** | **2,96** | **2,80** |

Se supera la referencia de 2,36 transportes completos por partida de F03-026, con la media dentro del margen de equilibrio y los tres lotes por debajo de 3,8 % de atasco. El primer lote favoreció al bando 0, por lo que conviene vigilar esa diferencia en futuras mediciones. En los siete escenarios sin el camión del Pueblo, las huellas y todas las columnas por partida coinciden con `7a22287` en las semillas 61 y 62. La observación del recorrido y la mezcla de la puerta siguen pendientes en Unity.

## Reutilización externa: sanitarios, detección, alarma y contraataque (24-12-2026)

Antes y después con las mismas semillas. Se pueden apagar por separado con `FRENTE_SIN=reanimar,vista,alerta,pasos,contraataque,registro` en `Frente.Headless`.

| Mapa | Partidas | Gana bando 0 | Atasco | Cambios de decisión por bot y minuto |
|---|---:|---:|---:|---:|
| `front_32` | 30 | 60 % → 60 % | 1,03 % → 1,0 % | 14,0 → 13,9 |
| `pueblo_mediterraneo` | 30 | 43 % → 50 % | 1,4 % → 1,3 % | 15,3 → 15,4 |
| `aren_1936` | 12 | 25 % → 33 % | 0,08 % → 0 % | sin comparar |

En `pueblo_mediterraneo` los bots reaniman a 2,3 compañeros por partida; en `aren_1936`, a 0,3. El arrastre se usa muy poco (0,2 m por partida). Con tan pocas partidas, las diferencias de victorias no demuestran un cambio de equilibrio; sí que no empeoran el atasco ni la indecisión.

Para saber dónde se separan dos ejecuciones: `Frente.Headless divergencia archivo.scenario semilla [cada_pasos] [guardar_en_paso] [regla_apagada]`.
