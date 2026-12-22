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
