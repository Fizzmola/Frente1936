# P1 · Arreglos de la partida (rama `task/P1-arreglos-partida`)

Copia `Frente1936-p1`, creada desde `64fbbba`. Un commit local por arreglo. Sin push, sin integración y sin cambios en la cola. Ningún agente ha abierto Unity (ADR 0005): lo visual queda para la lista de comprobación final.

## Era: la defensa no llega a disputar el sector

**Antes** (`era_antes.txt`, semillas 57–62 y 1936):

- el ataque entra a los 5,8 s;
- el primer disparo llega a los 18–20 s;
- ningún defensor llega a menos de 4 m de la Era antes de que caiga, a los 25,9 s en las 7 semillas.

**Causa medida:** son dos problemas a la vez.

1. La defensa aparece a 107–116 m del borde de la Era y el ataque a 29–52 m.
2. La Era está entera a la vista de la línea de aparición del ataque. Cuando llegan, los defensores se cubren a unos 20–25 m del centro y **ninguno entra en el sector** (columna `max_defensores_dentro`: 0 en todas las semillas, con y sin el arreglo). El control solo cuenta quién tiene más gente dentro, así que la Era cae en el mínimo posible: 20 s desde la entrada.

**Probado y descartado:**

| Prueba | Resultado |
|---|---|
| Acercar la línea de la defensa a x = 140, 125, 110, 100, 90 u 80 | Desde x = 125, los dos bandos se ven al aparecer: entre 15 y 323 parejas a tiro |
| Guarnición dentro de la Era | Primer disparo a los 0,5 s, con 256 parejas a tiro al aparecer |
| Guarnición con la orden de mantener posición en la Era | Siguen sin entrar y mueren más; la Era cae igual |

**Arreglo aplicado:** `garrison 2` en `pueblo_de_la_vega_ofensiva.scenario` (`Simulation.Garrison.cs`). Al empezar, dos escuadras de la defensa (16 soldados) se colocan al este de la Era. Cada soldado toma el primer sitio libre, fuera de casas y sin línea de visión con ningún atacante a tiro. Las reapariciones no cambian.

**Después** (`era_despues.txt` y `runner_57_62_era.txt`):

| Medida | Antes | Después |
|---|---|---|
| Parejas a tiro al aparecer | 0 | 0 |
| Primer defensor junto a la Era | 22 s o nunca | 4–7 s |
| Primer disparo | 18–20 s | 2,7 s, antes de que entre el ataque |
| Era tomada | 25,9 s | 28–30 s |
| Victorias en 57–62 | Ataque 4–2 | Ataque 4–2 |
| Atasco medio por semilla | 6,5 % | 7,5 % |

**Qué queda sin resolver:** la defensa llega antes y combate, pero la Era sigue cayendo en unos 29 s. Hacer que se dispute de verdad exige otra geometría, porque el objetivo entero se ve desde la aparición del ataque. Las opciones son mover la Era o la línea de aparición del ataque en `vega_layout.inc`, que también usa la Conquista, o hacer que la IA defensiva entre en un sector expuesto. Las dos son decisiones de diseño y quedan para el usuario. El atasco sube un punto y queda anotado.

`herramientas/era` permite repetir todas las mediciones:

```powershell
dotnet run --project docs/evidence/p1-arreglos/herramientas/era -c Release -- game/Assets/StreamingAssets/Scenarios/pueblo_de_la_vega_ofensiva.scenario 57,58,59,60,61,62,1936 "garrison 0"
```

- `garrison 0` reproduce exactamente las huellas de antes.
- `ERA_VISTA=1` dibuja la rejilla de lo que se ve desde la aparición del ataque.
- `ERA_ESCUADRAS=1` muestra las órdenes de cada escuadra.

## Plaza: ¿atasco real o métrica?

**Las dos cosas, y sobre todo real.** `herramientas/atasco` clasifica cada muestra que la métrica cuenta como atasco según la distancia del bot a su destino y si tiene un compañero a menos de 1,4 m. En `atasco_plaza_antes.txt` (f2f72f0, semillas 57–62, 1.130 muestras en la Plaza):

| Clase | En la Plaza | Con compañero pegado | Qué es |
|---|---|---|---|
| Llegado (< 0,5 m del destino) | 4,5 % | 32 de 51 | **Error de la métrica:** está esperando en su sitio con la acción «avanzar» |
| Casi (0,5–1,5 m) | 40,8 % | 455 de 461 | **Real:** dos bots se empujan (`Separate`) por el mismo punto y ninguno se asienta |
| Lejos (> 1,5 m) | 54,7 % | 533 de 618 | **Real:** bloqueados por compañeros en un paso estrecho |

**Arreglo:**

- **Comportamiento** (`BotBrain.Travel`): a menos de 1,5 m del destino y con un compañero ya en él, el bot se da por llegado y deja de empujar. No lo hace en plena calle, donde seguiría expuesto: sin esa condición, la prueba F02-013 de exposición en calle pasaba de 80 por mil (81,0).
- **Métrica:** `BotMind.Settled` marca a quien ya está en su destino. Solo sirve para la métrica, no se guarda y no cambia ninguna regla.

**Después** (`atasco_plaza_despues.txt` y `runner_57_62_plaza_*.txt`):

| Escenario, semillas 57–62 | Victorias antes | Victorias después | Atasco por semilla antes | Atasco por semilla después |
|---|---|---|---|---|
| Vega · Ofensiva | 4–2 (ataque) | 3–3 | 4–10 % (total 7,3 %) | 4–5 % (total 4,7 %) |
| Vega · Conquista | 4–2 | 3–3 | 4–6 % | 3 % |
| Pueblo Mediterráneo · Conquista | 4–2, dos partidas agotan el tiempo (960 s) | 3–3, una agota el tiempo | 4–11 % | 3–8 % |

Muestras en la Plaza: de 1.130 a 532. Lo que queda está lejos del destino, con compañeros cerca: son pasos estrechos, F03-045 sigue PENDIENTE y esta rama no lo toca.

**Corrección de un dato anterior:** `hold` por encima de 45 no hace nada. A los 45 s, `OffensiveRule` asegura el sector y pasa de fase igualmente. Un primer intento con `hold 60` pareció equilibrar la Ofensiva, pero solo movía la partida un paso de simulación. Se descartó y el escenario mantiene `hold 45`.

**Guardados:** el guardado de `64fbbba` sigue cargando el mismo estado, con la misma huella. Seguir 200 pasos ya no da la huella de ese commit porque la IA ha cambiado. `SaveCompatibilityTests` exige ahora la carga idéntica y una continuación determinista.

Con este cambio, la tabla de la Era de arriba (`era_despues.txt`) ya no es la final: las huellas y los tiempos posteriores cambian. El primer disparo sigue llegando antes de que entre el ataque (`GarrisonTests`).