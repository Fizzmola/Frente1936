# P5-01 y P5-14 · Diagnóstico de bots

Fecha: 22-12-2026. Agente: Claude Code (Opus 5.5), único escritor de la copia `Frente1936-p5-bots`, rama `task/P5-01-14-diagnostico-bots`, desde `5a487a6` (candidata P2). Commits solo locales: sin push ni integración en `develop`. No se han tocado `BACKLOG.json`, `HANDOFF.md` ni `STATUS.md`. Se respeta el ADR 0005: ningún agente ha abierto Unity. Todo lo de este informe sale del núcleo .NET y es reproducible con los comandos que siguen.

Los identificadores P5-01 y P5-14 no existen en el repositorio. La especificación es la del encargo.

## Commits

| Commit | Qué |
|---|---|
| `3aeefb8` | P5-01: `BotWatch` (núcleo), órdenes `bots` y `bots-buscar` de `Frente.Headless`, capa F1 ampliada y 5 pruebas. No cambia el comportamiento. |
| `3864df5` | P5-14: el bot pegado al extremo de un murete sale por la casilla vecina. 1 prueba que fallaba antes. |
| este | Este informe, las evidencias y dos herramientas de medida. |

## P5-01 · Herramienta de diagnóstico

### Lo que ya había

| Herramienta | Qué da | Qué le faltaba para explicar a un bot |
|---|---|---|
| Cámara libre (F6, F7, F8 y F10, velocidad 1-3) y F1 en `Hud.cs` | El motivo (`Mind.Reason`) sobre cada bot cercano | Ni estado anterior, ni orden, ni percepción, ni tiempo quieto |
| `tools/battle_viewer` | Repetición cenital con visión, conocimiento y motivo | Solo Conquista, sin detección de atascos y con un JSON que se genera aparte |
| `Frente.Headless stuck` (`StuckReport.cs`) | Puntos de atasco por sectores de 6 × 6 m, con obstáculo y motivo | Una muestra por sector, sin historia ni percepción |
| `docs/evidence/p1-diagnostico/herramientas/plano` | Plano SVG con soldados y puntos de atasco | Una imagen fija |
| `benchmarks/` y `tools/battery_summary.py` | Medias de batería (atasco %, cambios por minuto) | Agregados, sin decir quién, dónde ni por qué |

### Lo nuevo

`src/Frente.Core/BotWatch.cs` es un observador que se llama tras cada `Simulation.Step()`. Solo lee: no decide, no escribe intenciones, no se suscribe a eventos y no usa el azar. Para cada bot guarda:

- **Estado:** acción y motivo, y desde cuándo.
- **Último cambio de decisión:** de qué acción y con qué motivo venía.
- **Orden de su escuadra:** sector, reunión, ataque, asalto general, se reorganiza, sostiene o sigue al jefe.
- **Destino y ruta:** distancia al destino y casillas de ruta que le quedan.
- **Percepción:** enemigos a la vista, enemigos que recuerda, su objetivo, la distancia y la antigüedad del dato.
- **Tiempo quieto:** segundos sin alejarse 0,5 m.
- **Compañeros cerca:** cuántos del mismo bando tiene a menos de 2 m.

Detecta tres episodios:

| Episodio | Criterio |
|---|---|
| **parado** | Acción de viaje (avanza, se cubre, investiga o se retira), destino a más de 2 m y 5 s sin moverse 0,5 m |
| **vueltas** | En los últimos 10 s recorre 10 m o más pero acaba a menos de 2 m de donde estaba |
| **agrupado** | 4 o más compañeros a menos de 2 m durante 5 s |

Episodios del mismo tipo separados por 2 s o menos cuentan como uno y no se solapan.

**Consola sin interfaz** (`src/Frente.Headless/BotReport.cs`, salida en UTF-8):

```
# Volcado de un bot: tabla cada N s, cada cambio de decisión, su ficha y sus episodios
dotnet run -c Release --project src/Frente.Headless -- bots ESCENARIO SEMILLA [desde_s] [hasta_s] [bot|todos|ninguno] [cada_s]
# Búsqueda en varias partidas: episodios por semilla y los más largos de cada tipo
dotnet run -c Release --project src/Frente.Headless -- bots-buscar ESCENARIO SEMILLA_INICIAL CANTIDAD [top]
```

Ficha real (`traza_conquista_s59_bot33.txt`, segundo 240):

```
bot 33 · bando 1 · Support · (125.0, 132.7) · salud 54 · moral 1.0 · supresión 0.0
  estado: Avanza desde hace 3.6 s · motivo: avanza sin cobertura de los suyos
  último cambio: Dispara -> Avanza (venía de: dispara desde cobertura) · cambios 46
  orden: escuadra 1.0 → Plaza (se reorganiza) · destino (141.0, 127.0) a 17.0 m · ruta 13 casillas
  percibe: ve 0 · recuerda 19 · objetivo 14 a 42.8 m (visto hace 4.1 s)
  quieto 32 s · compañeros a menos de 2 m 0 ¡PARADO 19.0 s!
```

«Quieto» cuenta desde que dejó de moverse (segundo 208) y el episodio «parado», desde que se cerró el anterior (segundo 221).

**Capa del juego (F1, apagada por defecto).** `Hud.cs` ya tenía F1 con el motivo. Ahora crea un `BotWatch` solo mientras F1 está activa: muestra una línea corta sobre cada bot cercano, con el formato `Clase id · Acción: motivo · ve N · quieto N s ¡PARADO N s!`, y la ficha completa del bot que sigue la cámara. Jugando, solo se ven los de tu bando, como antes. Con F1 apagada no se crea nada. En el juego se observa una vez por fotograma: si en un mismo fotograma hay varios pasos, puede perderse un cambio intermedio. No se ha comprobado en Unity.

### No cambia el comportamiento

Las ocho baterías de `.github/workflows/validate.yml` dan el **mismo CSV byte a byte** en `5a487a6` y en `3aeefb8` (`cmp` sin diferencias, con `dotnet run --no-build` en los dos casos):

| Batería | SHA-256 (16 primeros) |
|---|---|
| `10 1 400` | `99f89415fd0f3e46` |
| `32 1 400` | `d685f53e2b0a9a10` |
| `offensive_32 1 100` | `f9aafcd069837178` |
| `assault_10 1 200` | `3c47cb94b87dcb01` |
| `village_32 1 100` | `6ce4c4960b91af33` |
| `front_32 1 400` | `91f0d656083393b1` |
| `front_32@50 1 100` | `ce514e46a8cc6022` |
| `front_32@100 1 40` | `d64a7624ca072349` |

Además, la huella de cada partida de `bots-buscar` coincide con la del modo normal en La Vega · Conquista, La Vega · Ofensiva y `village_32`, semillas 57–62. La prueba `ObservarNoCambiaLaPartida` lo comprueba durante 60 s en `village_32` y en la Ofensiva.

Nota: ejecutar el `.exe` directamente en vez de `dotnet run` cambia la codificación de la consola de Windows en las líneas de resumen con tildes, no en los datos. Por eso la comparación se hizo con `dotnet run` en los dos casos.

## P5-14 · Comportamientos defectuosos encontrados

Búsqueda con semillas 57–62 en La Vega · Conquista, La Vega · Ofensiva y `village_32` (`buscar_*_57_62.txt`). Totales en las seis partidas de cada escenario:

| Escenario | parado (episodios / s) | vueltas (episodios / s) | agrupado (episodios / s) |
|---|---|---|---|
| Vega · Conquista | 433 / 5191 | 1755 / 18 947 | 252 / 2221 |
| Vega · Ofensiva | 312 / 3448 | 1056 / 11 624 | 1427 / 19 491 |
| `village_32` | 338 / 4649 | 1178 / 13 007 | 305 / 2329 |

Son señales para revisar, no fallos confirmados. Muchas «vueltas» son idas y vueltas reales (caso 2), pero el criterio también recoge bots que se apartan unos a otros. Muchos «agrupado» de la Ofensiva están en la zona de aparición (x ≈ 7, y ≈ 133–143), con bots que se retiran a recuperar el ánimo. Las coordenadas son del núcleo; en Unity, x es la misma y **z = 150 − y** en La Vega.

### 1. Bot pegado al extremo de un murete (corregido)

- **Dónde:** La Vega · Conquista, semilla 59. El **bot 33** (bando 1) se queda quieto en **(125,0, 132,7)** entre los segundos **221 y 309** (88 s; 171 s en 5 episodios en esa partida). El **bot 57** vuelve a quedarse en el mismo punto entre los segundos **623 y 672**.
- **Qué hace:** cambia de destino, a la Huerta, a la Plaza, a la reunión y a la Era, con rutas de 13 a 32 casillas, pero no se mueve ni un centímetro (`traza_conquista_s59_bot33.txt`).
- **Causa:** está justo al lado del extremo del murete bajo [122–125] × [132–132,3]. Su casilla aparece como ocupada, así que `Travel` busca la casilla libre más cercana (`NearestFree`). Esa casilla, (125, 131), queda justo al norte, al otro lado de la esquina. El paso recto (0, −1) choca con el murete, ensanchado por el radio del cuerpo hasta x = 125,4, y, como no tiene componente lateral, el movimiento por ejes no se desliza. Cuando se para, el bot vuelve al centro de su casilla, pero solo si esa casilla está libre, y aquí no lo está.
- **Arreglo** (`BotBrain.cs`, `Steps` y `SideStep`): si el paso hacia la casilla libre más cercana no mueve al soldado, va a la casilla libre vecina más cercana hacia la que sí puede dar el paso. Solo actúa en ese caso. Si el paso hacia la casilla libre funciona, todo sigue igual.
- **Prueba** `CornerEscapeTests.UnBotPegadoAlExtremoDeUnMuretoSaleDeLaEsquina`: pone a un soldado en el punto exacto y lo lleva 6 s con la misma rutina de viaje de la IA (`BotBrain.TravelTo`) hacia la Plaza y hacia la Huerta.
  - En `3aeefb8`, **falla** en los dos casos: `de (125, 132,717) a (125,00, 132,72): 0,00 m en 6 s`.
  - Con el arreglo, **pasa**.

### 2. Ida y vuelta entre el puesto y la cobertura (sin corregir)

- La Vega · Conquista, semilla 61. El **bot 4** (bando 0) recorre 32 m en 10 s sin alejarse de **(51–53, 63–69)** entre los segundos **279 y 306**, junto a la Era.
- Alterna **Avanza** hacia su puesto (49, 71) y **Se cubre** en (53, 63), a 6,6 m, cada 1–2 s, con 18 cambios de acción en 27 s (`traza_conquista_s61_bot4.txt`). El mismo bot ya repite el patrón entre los segundos 145 y 195.
- Es el mismo tipo de duda que F03-029: su puesto está descubierto y la cobertura, lejos. No se corrige aquí.

### 3. Cuatro escuadras detrás del mismo bloque de la Era (sin corregir)

- La Vega · Ofensiva, semilla 58, segundos **132–206**. Hasta **16 atacantes** se juntan a menos de 2 m unos de otros en **(37–41, 62–69)** (`traza_ofensiva_s58_era.txt`).
- En el segundo 160, 17 bots de las cuatro escuadras tienen el mismo destino, la casilla (39, 65). Está junto al único bloque bajo de 2 × 2 m ([40–42] × [65–67]) al oeste de la Era.
- **Hipótesis por leer el código, sin probar:** `CoverNear` penaliza las casillas que ya tiene un compañero mediante `Taken()`. Pero `Taken()` solo mira la `CoverCell` y la posición de los demás, no su destino de viaje (`GoalCell`), así que todos eligen la misma casilla mientras van hacia ella. Queda para otra tarea con su propia prueba.

### 4. Pendiente de mirar

En `village_32`, semilla 61, los bots 33 y 34 se quedan 133–134 s parados en (130, 137–138) con «comprueba la última posición conocida», segundos 240–375. No se ha analizado.

## Medida del arreglo antes y después

Semillas **57–86** (30 partidas por escenario). «Antes» es `3aeefb8` y «después», `3aeefb8` con el arreglo. La diferencia se calcula semilla a semilla, con un intervalo del 95 % (`antes_despues_57_86.txt`). En 21 de 30 partidas de cada Vega y en 29 de 30 de `village_32` la huella es idéntica: el arreglo solo actúa en el caso descrito.

**En el punto del fallo** (episodios de bot parado a menos de 1,5 m de (125,0, 132,7), herramienta `herramientas/esquina`):

| Escenario | Antes | Después |
|---|---|---|
| Vega · Conquista | 15 episodios, 406 s (semillas 59, 66, 67, 68, 82 y 86) | 1 episodio, 7 s (semilla 82) |
| Vega · Ofensiva | 2 episodios, 36 s | 0 |

**En conjunto, no hay una mejora significativa** y no se presenta como tal:

| Escenario | Atasco % (batería) | Parado (s por partida) | Agrupado (episodios por partida) | Victorias 0–1 |
|---|---|---|---|---|
| Vega · Conquista | 3,00 → 3,00 (±0,09) | 944 → 928 (−16 ± 25) | 42,9 → 47,8 (**+4,9 ± 4,2**) | 22–8 → 23–7 |
| Vega · Ofensiva | 3,97 → 3,83 (−0,13 ± 0,18) | 613 → 574 (−39 ± 53) | 221 → 223 (+2 ± 6) | 26–4 → 24–6 |
| `village_32` | 2,13 → 2,03 (−0,10 ± 0,20) | 894 → 888 (−6 ± 11) | 53,4 → 51,0 (−2,4 ± 4,7) | 15–15 → 16–14 |

- Lo único cuyo intervalo no incluye el cero es el **aumento de «agrupado» en la Conquista**: hay más en 7 semillas y menos en ninguna. De 24 comparaciones, se espera más o menos una así por azar, pero puede ser un efecto secundario: el bot que antes se quedaba pegado ahora vuelve a la pelea y se junta con los suyos. Hay que vigilarlo.
- La duración y el reparto de victorias no cambian de forma apreciable.

### Baterías de CI con el arreglo

| Batería | CSV frente a `3aeefb8` | Victorias | Duración | Atasco % | Cambios por bot y min | Huella conjunta (`battery_summary.py`) |
|---|---|---|---|---|---|---|
| 10 contra 10 (400) | idéntico | 198-202 | 498s | 1.70 | 14.98 | `0b5ffedf22057bdc` |
| 32 contra 32 (400) | idéntico | 200-200 | 575s | 2.25 | 14.56 | `887188241d444c39` |
| offensive_32 (100) | idéntico | 46-54 | 318s | 2.56 | 16.29 | `66eb4ae1588549b4` |
| assault_10 (200) | idéntico | 53-147 | 370s | 1.94 | 14.60 | `21c25bf5767f774b` |
| village_32 (100) | **distinto** (solo la semilla 69) | 50-50 → 51-49 | 676s → 676s | 2.08 → 2.05 | 14.82 → 14.83 | `3f52da74b8ec7f04` |
| front_32 (400) | idéntico | 201-199 | 659s | 2.19 | 16.71 | `2c182fc80670aba0` |
| front_32@50 (100) | idéntico | 49-51 | 730s | 2.31 | 16.36 | `ae34579a3f39b3de` |
| front_32@100 (40) | idéntico | 23-17 | 896s | 2.98 | 16.25 | `2276354173c204cb` |

Salida real de `dotnet run -c Release --project src/Frente.Headless -- ...` en `3864df5`. Solo cambia `village_32` y solo en una partida, la 69, que gana el otro bando, con 20 s más. La diferencia de una partida en 100 no es significativa.

`bench` (tiempos de esta máquina; varían de una ejecución a otra):

```
combatientes;pasos;media_ms;p50_ms;p95_ms;p99_ms;max_ms;bytes_por_paso;margen_frente_a_50ms
20;1800;0.036;0.028;0.077;0.177;1.202;105;651x
64;1800;0.069;0.041;0.180;0.345;1.873;162;277x
100;1800;0.044;0.032;0.090;0.152;1.378;156;557x
200;1800;0.156;0.144;0.243;0.351;0.813;310;205x
500;400;0.908;0.872;1.176;1.781;2.592;1456;43x
1000;400;3.082;2.932;3.885;5.115;6.072;2265;13x
```

## Pruebas

Salida real en `3864df5`, más este informe:

| Orden | Resultado |
|---|---|
| `dotnet test tests/Frente.Core.Tests -c Release` | `Correctas! - Con error: 0, Superado: 233, Omitido: 0, Total: 233` (eran 226 en `5a487a6`: +5 de `BotWatchTests` y +2 de `CornerEscapeTests`) |
| `dotnet build tests/Unity.CompileCheck -c Release` | `0 Advertencia(s)`, `0 Errores` |
| `py -m unittest discover -s tests/benchmarks` | `Ran 13 tests`, `OK` |
| `CornerEscapeTests` en `3aeefb8`, sin el arreglo | 2 fallos: `de (125, 132,717) a (125,00, 132,72): 0,00 m en 6 s` |

En `3aeefb8` pasaban las 231 pruebas de entonces (226 + 5). Antes de este último commit se repitieron las ocho baterías: dan el mismo CSV byte a byte que en `3864df5`.

## Cómo reproducirlo

```
# P5-01: volcados y búsquedas de este informe (desde la raíz de la copia)
S=game/Assets/StreamingAssets/Scenarios
dotnet run -c Release --project src/Frente.Headless -- bots-buscar $S/pueblo_de_la_vega.scenario 57 6 10
dotnet run -c Release --project src/Frente.Headless -- bots-buscar $S/pueblo_de_la_vega_ofensiva.scenario 57 6 10
dotnet run -c Release --project src/Frente.Headless -- bots-buscar $S/village_32.scenario 57 6 10
dotnet run -c Release --project src/Frente.Headless -- bots $S/pueblo_de_la_vega.scenario 59 195 320 33 15
dotnet run -c Release --project src/Frente.Headless -- bots $S/pueblo_de_la_vega.scenario 61 278 306 4 4
dotnet run -c Release --project src/Frente.Headless -- bots $S/pueblo_de_la_vega_ofensiva.scenario 58 150 170 ninguno 10

# P5-14: la prueba del arreglo
dotnet test tests/Frente.Core.Tests -c Release --filter "FullyQualifiedName~CornerEscape"

# P5-14: antes y después. Repetir en 3aeefb8 (antes) y en el commit del arreglo (después), cada uno en su carpeta
for sc in pueblo_de_la_vega pueblo_de_la_vega_ofensiva village_32; do
  dotnet run -c Release --project src/Frente.Headless -- $S/$sc.scenario 57 30 > CARPETA/$sc.csv
  dotnet run -c Release --project src/Frente.Headless -- bots-buscar $S/$sc.scenario 57 30 10 > CARPETA/buscar_$sc.txt
done
py docs/evidence/p5-bots/herramientas/comparar.py ANTES DESPUES pueblo_de_la_vega pueblo_de_la_vega_ofensiva village_32
dotnet run --project docs/evidence/p5-bots/herramientas/esquina -c Release -- $S/pueblo_de_la_vega.scenario 57 30 125 132.7
```

## Qué mirar en Unity (pendiente; ningún agente lo ha hecho)

1. **F1 en una partida de La Vega · Conquista:**
   - Que esté apagada al empezar.
   - Con F1, que cada bot cercano de tu bando muestre «Clase número · Acción: motivo · ve N» y, si toca, «quieto N s» o «¡PARADO…!».
   - En cámara libre o siguiendo a un bot, la ficha de seis líneas abajo a la izquierda. Comprobar que se lee, que no tapa la barra de salud y que no baja los FPS.
   - F1 otra vez la apaga.
2. **El murete del arreglo:**
   - Está en Unity en x ≈ 125, z ≈ 17–18 (en el núcleo, (125, 132,7)), cerca del borde del mapa, unos 30 m al este de la Huerta.
   - Comprobar que ningún bot se queda empujando contra su extremo.
   - En la simulación pasaba en la semilla 59, pero en Unity la partida no tiene por qué repetir la semilla. Basta con mirar el sitio con F1 durante una partida larga.
3. **La Era en la Ofensiva:** en la fase 1, si se ve el montón de atacantes detrás del bloque bajo del oeste de la Era (x ≈ 39–41, z ≈ 83–87). Es el caso 3, todavía sin corregir.

## Limitaciones

- La capa F1 y el arreglo no se han visto en Unity.
- `Unity.CompileCheck` solo demuestra que `Hud.cs` compila contra firmas mínimas.
- Los umbrales de los episodios son una primera elección razonable, no calibrada. Sirven para encontrar casos, no como métrica de calidad.
- La medida antes y después es de 30 semillas por escenario. Basta para ver que el punto del fallo desaparece, pero no para afirmar mejoras globales pequeñas.
