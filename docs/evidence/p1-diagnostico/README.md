# Diagnóstico P1 de La Vega · Ofensiva (P1-01, P1-02, P1-03, P1-04, P1-06)

Fecha: 22-12-2026. Agente: Claude Code (Opus), sesión interactiva. **Es solo diagnóstico:** el diagnóstico describe `64fbbba` y no cambia el juego, la cola (`BACKLOG.json`) ni `HANDOFF.md`. El único cambio de juego es el arreglo de la mira, en commits locales aparte (ver P1-04). Sin push ni integración. Respeta el ADR 0005: ningún agente ha abierto Unity ni pulsado Play. Unity solo aparece en el vídeo grabado por el usuario y en capturas de su editor.

Hay tres tipos de evidencia y no se mezclan:

- **Núcleo:** runner y scripts .NET sobre `src/Frente.Core`. Es reproducible y determinista.
- **Unity, vídeo:** grabación del usuario. Muestra lo que se ve, pero no se puede repetir.
- **Lectura de código:** hipótesis con su archivo y línea.

## Versión

| Campo | Valor |
|---|---|
| Copia y rama | `Frente1936-vega`, `task/vega-casas-rehechas` (1 commit por delante de `origin`) |
| SHA | `64fbbba5e636ffae242155aec2dd17f0c5cf362d` |
| Cambios locales conservados | `docs/HANDOFF.md` (+4 líneas, de antes) y carpetas sin seguimiento ajenas; ningún archivo de juego modificado |
| Unity | 6000.3.23f1 con `Frente1936-vega/game` (comprobado en la línea de órdenes del proceso) |
| Hardware | Ryzen 9 7900X3D · RTX 4080 SUPER · 32 GB · Windows 11 Home 22631 · .NET SDK 11.0.101 |

## Resumen de las seis tareas

| Tarea | Estado | Resultado real | Evidencia |
|---|---|---|---|
| **P1-01** Arranque en la Vega | **Parcial** | El vídeo es de la Ofensiva, pero empieza en la fase 2 (Plaza, reloj 5:42); el despliegue no está grabado. En la simulación con semilla 1936 la Era no se disputa: el ataque aparece a 29–52 m de su borde, la primera escuadra entra a los 5,8 s, el primer disparo llega a los 18,2 s y la Era cae a los 25,9 s. **Queda pendiente** qué ve y entiende una persona al desplegarse. | `arranque_1936.txt`, `llegadas_1936.txt`, `video/` |
| **P1-02** Mira e impacto | **Reproducido en el núcleo**; Unity sin comprobar | La inclinación vertical de la cámara no llega al núcleo. Con la misma semilla, los tiros a nivel, arriba, abajo y **al aire a +30°** dan el mismo resultado: impacto en las semillas 1936 y 1937 y fallo por dispersión en la 1938, con huellas idénticas. El muro alto sí bloquea (3/3 fallos). | `mira_15_tiros.txt`, `herramientas/mira/` |
| **P1-03** Línea base de bots | **Hecha** (sesión anterior, mismo SHA) | Semillas 57–62: el ataque gana 4–2, atasco del 6,41 %. La Era cae a los 25 s en todas. A la Plaza se llega entre 55 y 185 s tras empezar la fase; en la semilla 60 nadie llega. El 48 % del atasco está en la Plaza, sin muros cerca. | `resumen_57_62.txt`, `atascos_57_62.txt`, `llegadas_57_62.txt`, `plano_*.png` |
| **P1-04** Tres arreglos | **Hecha**; la 3 es provisional en Unity | 1) Mira sin altura: arreglada en `4b001f6` y `c990056`, pendiente de Unity. 2) La Era no se disputa: el siguiente arreglo. 3) El humo del disparo tapa la mira. | Sección P1-04 |
| **P1-05** Jugador nuevo | **Fuera de este encargo** | Queda para una sesión con un jugador nuevo. | — |
| **P1-06** Auditoría | **Cerrada** con el vídeo, la línea base de bots y las pruebas de la mira | 8 fallos, cada uno con lugar, segundo y grado de evidencia (A automático, B vídeo y código, C un caso o solo código), y 7 cosas que merece la pena conservar. Editor.log sin excepciones. Controles y clases, sin evidencia suficiente. | Sección P1-06 |

---

## P1-01 · Arranque

### Vídeo del usuario (Unity)

`20261222-0003-06.9162174.mp4`: 111 s, 1478×784, SHA-256 `3E529F53…3182497A`. Se grabó a las 1:03 del 22-12-2026. El original sigue en la carpeta de recortes de Windows y una copia, en `artifacts/p1/` (ignorada por Git). Fotogramas cada 2 s en `artifacts/p1/fotogramas/`; los cuatro de referencia están en `video/`.

- El HUD confirma el modo en todo el vídeo: **REPUBLICANOS contra NACIONALES**, «FASE 2/3 · republicanos atacan», objetivos **E · P · H** y marcador «P Plaza 44 m».
- El clip **empieza en la fase 2**, no en el despliegue. No sirve para medir cuándo se entiende el objetivo ni cuándo se ve a la escuadra por primera vez.
- El vídeo anterior de Pueblo Mediterráneo · Conquista solo vale para revisar el HUD.

### Simulación del arranque, semilla 1936 (núcleo)

`dotnet run --project docs/evidence/p1-diagnostico/herramientas/arranque -c Release -- game/Assets/StreamingAssets/Scenarios/pueblo_de_la_vega_ofensiva.scenario 1936`

| Escuadra atacante | Aparición (centro) | Distancia al borde de la Era (radio 11 m) | Primera entrada |
|---|---|---|---|
| 0 | (8, 32) | 44,9 m | 9,4 s |
| 1 | (8, 62) | 29,3 m | 5,8 s |
| 2 | (8, 92) | 32,8 m | 9,0 s |
| 3 | (8, 122) | 52,4 m | 10,6 s |

- La defensa aparece en x = 165, a **107,8–115,6 m** del borde de la Era.
- El primer disparo de la partida llega a los **18,2 s**, cuando ya han entrado las cuatro escuadras.
- La Era cae a los **25,9 s** y la fase 2 empieza a los 70,8 s. Hay 12 bajas en toda la fase 1.
- Partida completa con semilla 1936: gana el ataque en 416 s. Se llega a la Plaza 149 s después de empezar la fase 2 y se toma a los 243 s.
- Con `HumanSide = 0` la huella es idéntica a la de solo bots: sin una plaza de jugador, el lado humano no cambia la simulación. En Unity el jugador controla a un soldado, así que la partida real puede separarse de esta línea base.
- **Corrección** respecto a la versión anterior de este informe: la escuadra más cercana aparece a 29 m del borde de la Era. Los «~6 m» de antes eran su posición a los 5 s, no la de aparición.

**Pendiente (solo humano):** qué ve y entiende una persona en los primeros 60–90 s desde el despliegue. No está grabado.

---

## P1-02 · Mira e impacto

### Recorrido del dato, de la cámara al impacto (lectura de código)

1. `CameraRig` guarda `Yaw` y `Pitch` (inclinación vertical).
2. `PlayerInput.cs:371-384`: `heading = Quaternion.Euler(0f, rig.Yaw, 0f)` y `intent.LookX = look.x; intent.LookY = -look.z`. **El `Pitch` se descarta aquí.**
3. En tercera persona, `PlayerInput.cs:386-394` llama a `Simulation.ConvergeAim` (`Simulation.Aim.cs:18-49`), que también trabaja solo en planta.
4. `Intent` (`Soldier.cs:39-44`) solo tiene `LookX` y `LookY`: el contrato entre humano, IA y red no puede transportar la altura.
5. `Simulation.Shoot` (`Simulation.cs:1280-1355`): rayo 2D con dispersión. Acierta al enemigo más cercano si pasa a menos de 0,2–0,38 m de su eje, si hay línea de visión en planta (`World.LineOfSight`) y si no lo para la cobertura baja, que es un sorteo del 30 % o del 70 % (`CoverAgainst`).
6. Presentación (`BattlefieldView.cs:2501-2521`): el trazador acaba 1 m por encima del punto 2D y el polvo se dibuja a y = 0,1 m del mundo, sin inclinación ni relieve.

### Script de 15 tiros (núcleo)

`dotnet run --project docs/evidence/p1-diagnostico/herramientas/mira -c Release -- game/Assets/StreamingAssets/Scenarios/training.scenario 1936`

Montaje de cada intento:

- Campo de entrenamiento recién creado, con semillas 1936, 1937 y 1938.
- Tirador humano (`PlayerSeat`) a 50 m de un blanco; el resto de soldados, apartados a esquinas opuestas.
- 30 pasos apuntando quieto y después un disparo.
- La intención se construye igual que `PlayerInput`: solo el rumbo.

| Caso | Cámara | Intención que llega al núcleo | 1936 | 1937 | 1938 | ¿Reproduce el fallo? |
|---|---|---|---|---|---|---|
| 1 A nivel | 0° | (1, 0) | impacto | impacto | fallo (dispersión) | Referencia |
| 2 Arriba, blanco +10 m | +11,3° | (1, 0) | impacto | impacto | fallo | Sí: la altura no cuenta |
| 3 Abajo, blanco −10 m | −11,3° | (1, 0) | impacto | impacto | fallo | Sí: la altura no cuenta |
| 4 **Al aire, mismo rumbo** | **+30°** | (1, 0) | **impacto** | **impacto** | fallo | **Sí: la bala al cielo acierta** |
| 5 Tras muro alto | 0° | (1, 0) | fallo | fallo | fallo | No: el muro bloquea bien |
| Extra: parapeto bajo, blanco agachado | 0° | (−1, 0) | fallo | fallo | fallo | No se puede saber: no depende de la altura de la mira |

En cada semilla, los casos 1 a 4 tienen la **misma huella**: el resultado de la partida no depende de la inclinación. **Veredicto: reproducido en el núcleo.**

**Unity, sin comprobar (pendiente):** que en Play un disparo al aire marque «Enemigo abatido» o haga caer el blanco, y dónde aparece el polvo en la Vega con relieve.

---

## P1-06 · Auditoría (cerrada)

**Cerrada el 22-12-2026.** Fuentes: el vídeo de la Ofensiva (Unity, fase 2, 111 s), la línea base de bots P1-03 (núcleo, semillas 57–62 y 1936) y las pruebas de la mira P1-02 (núcleo, 15 tiros y 3 extra). No se ha jugado ninguna partida nueva ni se ha cambiado el juego para esta auditoría. El arreglo de la mira está en otra rama (`task/P1-04-mira-con-altura`, `4b001f6` y `c990056`); la auditoría describe `64fbbba`.

### Fallos observados

Cada fallo tiene un **grado de evidencia**:

- **A:** reproducido de forma automática y determinista.
- **B:** visto en el vídeo y localizado en el código.
- **C:** un solo caso o solo lectura de código.

| # | Área | Dónde y cuándo | Qué pasó | Qué debería pasar | Fuente | Grado |
|---|---|---|---|---|---|---|
| 1 | Arma | Cualquier disparo del jugador; P1-02, casos 2–4 | El impacto ignora la inclinación: con la mira a +30° sobre el rumbo del blanco, acierta 2 de 3 veces, lo mismo que a nivel y con la misma huella | Fallar si la mira no está sobre el cuerpo en altura | Núcleo (`mira_15_tiros.txt`) y recorrido del dato en el código | A |
| 2 | IA / escenario | Fase 1, la Era, en 7 de 7 semillas | La defensa aparece a 107–116 m del borde de la Era. El ataque entra entre 5,8 y 10,6 s, el primer disparo llega a los 18,2 s y la Era cae a los 25–26 s sin combate dentro | Un primer objetivo disputado | Núcleo (`arranque_1936.txt`, `llegadas_57_62.txt`, `llegadas_1936.txt`) | A |
| 3 | Arma / efectos | Vídeo 4, 26–34 y 62–64 s; `video/p1-01-f030.jpg` | Tras cada disparo aparece delante del cañón un poliedro gris opaco que tapa la mira y el blanco (`Puff` con `Shapes.Ico`, `BattlefieldView.cs:2517` y `2536-2543`) | Humo leve o translúcido que no tape la línea de mira | Vídeo y código | B |
| 4 | IA | La Plaza, puntos A1–A4 de P1-03 | El 48 % del atasco medido está dentro de la Plaza, sin obstáculo a 0,8 m. Un bot «avanza» a 1,1 m de su destino durante 643 muestras. En la semilla 60 nadie llega a la Plaza | Llegar y cambiar de acción | Núcleo (`atascos_57_62.txt`, planos) | A en el núcleo; sin ver en Unity |
| 5 | Despliegue | Vídeo 40→46→50 s; `video/p1-01-f046.jpg` y `f050.jpg` | El despliegue automático «con tus preferencias» elige un Apoyo de la escuadra 4 con la salud casi a cero («HERIDO»), aunque había compañeros sanos, y caes 4 s después. En `PlayerSeat.TakeBest` la salud solo desempata entre soldados de la misma escuadra, clase y función; `64fbbba` añadió ese desempate, pero no basta | No reaparecer en un soldado a punto de caer, o avisar antes | Vídeo y código, un solo caso | C |
| 6 | HUD / menú | Menú principal, captura del usuario | La etiqueta dice siempre «Alfa 0.5.0 · Pueblo Mediterráneo · Conquista», también en la Vega (`MainMenu.cs:112`, texto fijo) | Indicar el bloque instalado, o el mapa y el modo elegidos | Captura y código | B (efecto menor) |
| 7 | Animación | Vídeo 0 s, `video/p1-01-f000.jpg` | Los caídos quedan en posturas rígidas y estiradas | Una caída creíble | Vídeo, sin reproducción dirigida | C |
| 8 | Presentación del arma | `BattlefieldView.cs:2501-2521` | El polvo del impacto se dibuja a 0,1 m de altura del mundo y la estela acaba 1 m por encima del punto 2D, sin inclinación ni relieve | Polvo donde acaba la bala | Solo código | C |
| — | Montaje de la prueba | Vídeo 0–110 s | Filas de iconos de altavoz: el botón **Gizmos** de la pestaña Game estaba activado | Gizmos apagados al grabar | Vídeo | **No es un fallo del juego** |

**Estabilidad:** Editor.log, escrito por última vez a la 1:05 del 22-12, no tiene ninguna excepción ni error de compilación. Solo aparecen 12 avisos «Animation component deleted: Component belongs to a disabled built-in package». En 7 de 7 partidas automáticas no hubo bloqueos y todas terminaron con motivo.

**Sin evidencia suficiente** (no se cierra en falso):

- **Controles:** no hay registro de pulsaciones.
- **Clases:** se ven Fusilero, Apoyo con fusil ametrallador y Francotirador con visor (vídeo 90–106 s), sin fallos claros.
- **Arranque visto por una persona:** pendiente de P1-01 y de P1-05.

Comprobación corta para una sesión con Unity: cruzar la puerta de una casa de dos plantas y cambiar de clase en el despliegue.

### Lo que funciona y merece conservarse

- HUD de la Ofensiva claro: fase, quién ataca, E · P · H con el objetivo activo resaltado, distancia al objetivo y escuadra con su salud (vídeo, todo el clip).
- Pantalla de despliegue con mapa, escuadras, salud por soldado, clase y arma (vídeo 42–44 s).
- Visor del francotirador legible y fusil ametrallador del Apoyo (vídeo 90–106 s).
- Línea de visión en planta: el muro alto bloquea siempre (P1-02, caso 5, 3 de 3).
- Simulación determinista: el runner y los observadores dan las mismas huellas, y el arreglo de la mira mantiene idénticas las 6 huellas de la Vega.
- Las partidas automáticas terminan siempre con motivo (7 de 7) y el ataque gana 4–2, así que no hay un ganador fijo.
- Editor estable durante la sesión grabada.

---

## P1-04 · Los tres fallos mejor documentados, ordenados por impacto en la primera partida

Criterio: solo entran fallos con evidencia A o B. Se ordenan por cuántos momentos de la primera partida estropean. F03-044 (HECHA) se cita como antecedente del ticket 2. La cola no se ha tocado.

### 1. La mira no tiene altura: el tiro al aire acierta · evidencia A · **arreglado en código, pendiente de Unity**

- **Impacto:** afecta a todos los disparos del jugador durante toda la partida.
- **Reproducción:** `herramientas/mira`, sobre `64fbbba`. En los casos 2–4 el resultado coincide con el caso 1 en las tres semillas.
- **Arreglo:** `task/P1-04-mira-con-altura`, commits `4b001f6` y `c990056`. Archivos: `PlayerInput.cs`, `Soldier.cs`, `StateCodec.cs`, `Simulation.cs` y `Simulation.Aim.cs`.
- **Pruebas:** `AimHeightTests` (8) y `SaveCompatibilityTests` (3). 192 de 192 en el núcleo. Las 6 huellas de la Vega no cambian. Un guardado de `64fbbba` carga con sus mismas huellas.
- **Falta:** en el campo de entrenamiento, comprobar que el tiro al aire ya no abate y que los tiros a nivel siguen acertando, en primera y en tercera persona.

### 2. La Era no se disputa · evidencia A · **firme**

- **Impacto:** es lo primero que juega cualquiera en la Ofensiva. El primer objetivo se toma solo en unos 25 s y el primer combate llega en la fase 2. Pasa en 7 de 7 semillas.
- **Reproducción:**
  - `dotnet run --project docs/evidence/p1-diagnostico/herramientas/arranque -c Release -- game/Assets/StreamingAssets/Scenarios/pueblo_de_la_vega_ofensiva.scenario 1936`
  - `herramientas/llegadas` con las semillas 57–62.
- **Esperado:** algún defensor en la Era o en sus accesos al empezar, y una captura con combate.
- **Archivos probables:**
  - `game/Assets/StreamingAssets/Scenarios/pueblo_de_la_vega_ofensiva.scenario` (base del defensor, `phase` y `force`);
  - `vega_layout.inc`;
  - el despliegue inicial del defensor en las fases de la Ofensiva (`OffensiveRule` y el reparto de objetivos de la IA en el núcleo).
- **Prueba de arreglado** (semillas 57–62 y 1936):
  - el primer disparo llega antes de que la primera escuadra atacante entre en la Era;
  - la Era cae después de 60 s;
  - todas las partidas terminan, ganan los dos bandos alguna vez y el atasco sigue en el 6,4 % o menos.
- **Riesgo:** cambia el equilibrio y todas las huellas de la Vega. Hay que fijar una línea base nueva.

### 3. El humo del disparo tapa la mira · evidencia B · **provisional en Unity**

- **Impacto:** afecta a cada disparo en primera persona. Se ve en 3 tramos del vídeo (4, 26–34 y 62–64 s) y tapa justo lo que se quiere comprobar al apuntar.
- **Reproducción:**
  - vídeo y `video/p1-01-f030.jpg`;
  - en código, `ShowShot` crea un `Puff` opaco de 0,22 m que crece ×3, a 0,25 m de la boca del arma.
- **Esperado:** un humo que no ocupe la línea de mira propia o que sea translúcido.
- **Archivos probables:** `game/Assets/Scripts/BattlefieldView.cs:2501-2543`.
- **Prueba de arreglado:** en el campo de entrenamiento, cinco disparos en primera persona con la cruz y el blanco visibles en todos los fotogramas siguientes. Las huellas del núcleo no deben cambiar.
- **Por qué es provisional:** solo lo confirma una persona en Unity.

**Se quedan fuera:**

- **Atasco en la Plaza:** evidencia A en el núcleo, pero puede ser un falso positivo de la métrica (bots que llegan y no cambian de acción). Está ligado a F03-045 (PENDIENTE) y no se ha visto en Unity.
- **Reaparición en un soldado herido:** un solo caso.
- **Etiqueta del menú:** efecto menor.

## Qué arreglaría primero

**La mira (1) ya está hecha en código.** Lo primero es la comprobación de la mira en Unity, unos minutos jugando, porque cierra el fallo de más impacto.

El siguiente arreglo sería **el 2, la Era sin disputa**:

- Es el que más estropea la primera impresión de la Ofensiva.
- Tiene la evidencia más sólida que queda: automática, en 7 de 7 semillas.
- Se puede comprobar de principio a fin sin Unity, con el runner y la prueba de arriba.

El humo (3) es más barato, pero solo se puede validar en Unity. Conviene hacerlo en la misma sesión en que se compruebe la mira.

## Comandos

```powershell
dotnet build src/Frente.Headless -c Release
dotnet artifacts/bin/Frente.Headless/release/Frente.Headless.dll game/Assets/StreamingAssets/Scenarios/pueblo_de_la_vega_ofensiva.scenario 57 6
dotnet artifacts/bin/Frente.Headless/release/Frente.Headless.dll stuck game/Assets/StreamingAssets/Scenarios/pueblo_de_la_vega_ofensiva.scenario 57 6 12
dotnet run --project docs/evidence/p1-diagnostico/herramientas/llegadas -c Release -- game/Assets/StreamingAssets/Scenarios/pueblo_de_la_vega_ofensiva.scenario 57 6
dotnet run --project docs/evidence/p1-diagnostico/herramientas/arranque -c Release -- game/Assets/StreamingAssets/Scenarios/pueblo_de_la_vega_ofensiva.scenario 1936
dotnet run --project docs/evidence/p1-diagnostico/herramientas/mira -c Release -- game/Assets/StreamingAssets/Scenarios/training.scenario 1936
dotnet run --project docs/evidence/p1-diagnostico/herramientas/plano -c Release -- game/Assets/StreamingAssets/Scenarios/pueblo_de_la_vega_ofensiva.scenario 62 5 docs/evidence/p1-diagnostico/atascos_57_62.txt plano.svg
```

Las herramientas solo leen el estado. El script de mira mueve al tirador, al blanco y al resto de soldados en su propia simulación de prueba; nunca escribe en el juego.
