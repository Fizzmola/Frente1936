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
## Humo del disparo (`991c658`)

- **Causa:** `ShowShot` creaba un icosaedro gris opaco de 0,22 m a 0,25 m de la boca del arma. Crecía ×3 y subía en diagonal, justo por la línea de mira. Se ve en el vídeo a los 4, 26–34 y 62–64 s.
- **Arreglo:** `BattlefieldView` recuerda qué soldado se ve en primera persona (`HideForFirstPerson`) y no dibuja ese humo para él. El resto de soldados lo siguen soltando. El polvo del impacto, que se dibujaba a 0,1 m de altura fija, ahora se pone sobre el relieve de ese punto (hallazgo 8 de P1-06).
- **Pruebas:** solo presentación, así que no hay prueba del núcleo. CompileCheck sin errores. Falta verlo en Unity.

## Ayuda de controles del HUD (`9f67cf7`)

- **Origen:** el cambio estaba sin commit en `Frente1936-ayuda-hud` (rama `fix/ayuda-controles-hud`, sobre `64fbbba`). Se copió como parche, sin cambiarlo. Esa copia queda como estaba.
- **Qué hace:** el aviso de contexto (jefe, sin munición, primeros segundos) ya no se dibuja suelto encima de los controles. Se apila con ellos en un bloque con fondo oscuro que ajusta el texto entre los paneles laterales.
- **Pruebas:** CompileCheck sin errores. Falta verlo en Unity.

## Reaparición en un soldado malherido (`f2f72f0`)

- **Reproducido en el núcleo:** con escuadra 3 y Apoyo como preferencias, el único Apoyo de esa escuadra, con 8 de salud, era el único soldado que cumplía todas. La salud solo desempataba entre iguales y nunca llegaba a usarse. La prueba elegía al soldado 25, el que estaba a punto de caer.
- **Arreglo:** en el despliegue automático tras caer, quien tiene menos de 30 de salud (`PlayerSeat.CriticalHealth`) queda detrás de todos los demás.
  - Entre los soldados que cumplen las mismas preferencias sigue ganando el más sano.
  - Si todos están malheridos, se toma igualmente al que mejor encaja.
  - El despliegue elegido a mano no cambia.
- **Pruebas:** `RespawnTests`, 4 pruebas.

## Etiqueta del menú (`a39185b`)

- **Causa:** `MainMenu.cs:112` tenía un texto fijo, «Pueblo Mediterráneo · Conquista». Es lo que abre JUGAR, pero se mostraba también al elegir la Vega en Partida personalizada.
- **Arreglo:** en Partida personalizada, la etiqueta muestra el mapa y el modo elegidos. En el resto de páginas dice «JUGAR: …».
- **Pruebas:** CompileCheck sin errores. Falta verlo en Unity.

## Demás hallazgos de P1-06

| Hallazgo | Qué se comprobó | Resultado |
|---|---|---|
| 7. Caídos rígidos | `BattlefieldView.ShowFallen`: tres posturas colocadas a mano, elegidas por soldado y tic, en plano, sin animación de caída ni adaptación a la pendiente | No es un fallo con causa concreta: es el alcance actual de la presentación. Mejorarlo es una tarea de animación y no se toca aquí |
| 8. Polvo del impacto a altura fija | `ShowShot` | Arreglado junto con el humo |
| Iconos de altavoz | Gizmos de la pestaña Game del editor | No es del juego: hay que desactivar **Gizmos** antes de comprobar nada |
| Controles y clases | No hay registro de pulsaciones | Sin evidencia: queda en la lista de comprobación |

## Resultado final de la rama

Los resultados de la suite del núcleo, CompileCheck y el runner están en el informe de cierre de la sesión y en `runner_57_62_plaza_*.txt`.
## Era: aparición propia del ataque en la primera fase

- **Por qué la guarnición no bastaba:** el escenario solo daba a cada fase una línea vertical de aparición (`phase x_base_0 x_base_1`). Las 4 escuadras del ataque salían repartidas a lo largo de esa línea, la más cercana a 29 m del borde de la Era. `ERA_OCULTO=1` dibuja desde qué sitios del lado del ataque se ve la Era: se ve desde toda la franja oeste (x de 2 a 70). Mover la línea no servía: ya está en x 8, junto al borde del mapa.
- **Cambio:** una orden nueva y opcional, `phasespawn fase bando x y`. En esa fase, el bando aparece agrupado en ese punto, una escuadra por fila. Vale para el despliegue inicial y para los refuerzos de esa fase, y se escribe con el escenario y con los guardados. Solo la usa `pueblo_de_la_vega_ofensiva.scenario`: `phasespawn 1 0 8 118`, a unos 60 m de la Era. `vega_layout.inc`, la Conquista y las demás fases no cambian.
- **Punto elegido:** se probaron (12, 14), (12, 136), (24, 12), (24, 138), (8, 30), (8, 40), (8, 105), (8, 118), (16, 124) y (8, 128), cada uno con las semillas 57–62 y 1936. Con (24, 12) el ataque no llega a tomar la Era en dos semillas. Con (12, 14), (8, 30), (8, 40) y (8, 128), el ataque gana 6 o 7 de 7. Con (8, 118) gana 4 de 7, igual que sin el cambio.

**Antes y después** (`era_aparicion_antes.txt`, `era_aparicion_despues.txt`; semillas 57–62 y 1936):

| | Antes | Después |
|---|---|---|
| Entrada del ataque en la Era | 5,8 s en todas | 13–17 s en cinco; 131 s en 58 y 1936 |
| Máximo de defensores dentro de la Era | 0 en todas | 4 en 57, 60 y 61; 16–23 en 58, 59, 62 y 1936 |
| Era tomada | 28–33 s | 35–40 s en 57, 60 y 61; 150–236 s en las otras cuatro |
| Bajas en la fase 1 | 16–33 | 24–26 en las rápidas; 98–172 en las largas |
| Victorias del ataque | 4 de 7 | 4 de 7 |
| Atasco total, Ofensiva | 4,5 % | 3,8 % |

Runner de 57–62 (`runner_57_62_era_aparicion.txt`): la Ofensiva pasa de 3–3 a 4–2. Vega Conquista y Pueblo Mediterráneo dan exactamente las mismas huellas que el commit anterior.

**Qué es disputar aquí:** la defensa ocupa la Era antes de que llegue el ataque, y los dos bandos están a menos de 15 m del borde a la vez durante 12–50 s. Dentro del círculo coinciden poco (0–5 s): el tiroteo se decide en el borde, y el ataque entra cuando la defensa ha caído o se ha retirado.

**Pruebas:** `PhaseSpawnTests` (4) comprueban:
- que el ataque aparece agrupado y la Conquista sigue con su línea;
- que con la semilla 57 hay al menos 3 defensores dentro y 10 s de disputa antes de que caiga la Era;
- que la fase 2 vuelve a usar su línea;
- que la orden se lee y se escribe igual, y que se rechazan los valores erróneos.