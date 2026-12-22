# Diagnóstico P1 de La Vega · Ofensiva (P1-01, P1-02, P1-03, P1-04, P1-06)

Fecha: 22-12-2026. Agente: Claude Code (Opus), sesión interactiva. **Es solo diagnóstico:** no cambia ningún archivo del juego, ni la cola (`BACKLOG.json`) ni `HANDOFF.md`. Sin commit, push ni integración. Respeta el ADR 0005: ningún agente ha abierto Unity ni pulsado Play. Unity solo aparece en el vídeo grabado por el usuario y en capturas de su editor.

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
| **P1-04** Tres arreglos | **Hecha**; la prioridad 2 es provisional en Unity | 1) Mira sin altura. 2) Humo del disparo que tapa la mira. 3) Era sin defensa. | Sección P1-04 |
| **P1-05** Jugador nuevo | **Fuera de este encargo** | Queda para una sesión con un jugador nuevo. | — |
| **P1-06** Auditoría | **Hecha** con la evidencia disponible | 8 fallos con lugar y segundo, y 7 cosas que merece la pena conservar. Editor.log sin excepciones. | Sección P1-06 |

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

## P1-06 · Auditoría

### Fallos observados

| # | Área | Dónde y cuándo | Qué pasó | Qué debería pasar | Fuente |
|---|---|---|---|---|---|
| 1 | Arma | Todo disparo del jugador | El impacto ignora la inclinación: el tiro al aire acierta | Fallar si la mira no está sobre el cuerpo en altura | Núcleo (P1-02) |
| 2 | Arma / efectos | Vídeo 4, 26–34 y 62–64 s; `video/p1-01-f030.jpg` | Tras cada disparo aparece delante del cañón un poliedro gris opaco que tapa la mira y el blanco (`Puff` con `Shapes.Ico`, `BattlefieldView.cs:2517` y `2536-2543`) | Humo leve que no tape la vista en primera persona | Vídeo + código |
| 3 | IA / escenario | Fase 1, todas las semillas | La Era no se disputa: la defensa aparece a más de 107 m y el primer disparo llega cuando las cuatro escuadras ya han entrado | Un primer objetivo con combate | Núcleo (P1-01, P1-03) |
| 4 | IA | Plaza, puntos A1–A4 de P1-03 | El 48 % del atasco está dentro de la Plaza, sin obstáculo a 0,8 m; un bot «avanza» a 1,1 m de su destino durante 643 muestras | Llegar y cambiar de acción | Núcleo (P1-03) |
| 5 | Despliegue | Vídeo 40→46→50 s; `video/p1-01-f046.jpg` y `f050.jpg` | Tras caer, el despliegue automático «con tus preferencias» te mete en un Apoyo de la escuadra 4 con la salud casi a cero («HERIDO») y caes 4 s después. En `PlayerSeat.TakeBest` (`PlayerSeat.cs:79-114`) la salud solo desempata cuando escuadra, clase y función coinciden | No reaparecer en un soldado a punto de caer, o avisar | Vídeo + código; un solo caso |
| 6 | HUD / menú | Menú principal, captura del usuario | La etiqueta dice siempre «Alfa 0.5.0 · Pueblo Mediterráneo · Conquista», aunque se juegue la Vega (`MainMenu.cs:112`, texto fijo) | La etiqueta del bloque instalado, o el mapa y modo elegidos | Captura + código |
| 7 | Animación | Vídeo 0 s, `video/p1-01-f000.jpg` | Caídos en posturas rígidas y estiradas | Pose de caída creíble | Vídeo; sin reproducción dirigida |
| 8 | Montaje de la prueba | Vídeo 0–110 s | Filas de iconos de altavoz en pantalla: el botón **Gizmos** de la pestaña Game estaba activado | Gizmos apagados al grabar. **No es un fallo del juego** | Vídeo |

**Estabilidad:** Editor.log, escrito por última vez a la 1:05, no tiene ninguna excepción ni error de compilación. Solo aparecen 12 avisos «Animation component deleted: Component belongs to a disabled built-in package».

**Sin evidencia suficiente:** controles (no hay registro de pulsaciones) y clases (se ven Fusilero, Apoyo con fusil ametrallador y Francotirador con visor, en el vídeo a los 90–106 s, sin fallos claros). Comprobación corta que lo cerraría: cruzar la puerta de una casa de dos plantas y cambiar de clase en el despliegue. Queda para una sesión con Unity.

### Lo que funciona y merece conservarse

- HUD de la Ofensiva claro: fase, quién ataca, E · P · H con el activo resaltado, distancia al objetivo y lista de la escuadra con salud.
- Pantalla de despliegue con mapa, escuadras, salud por soldado, clase y arma.
- Visor del francotirador legible y fusil ametrallador del Apoyo.
- Línea de visión en planta: el muro alto bloquea siempre (P1-02, caso 5).
- Simulación determinista: las mismas huellas en el runner y en los observadores.
- La partida termina siempre con motivo (7/7 semillas).
- Editor estable durante la sesión grabada.

---

## P1-04 · Tres arreglos, ordenados por impacto en la primera partida

Orden: primero el fallo que afecta a más momentos de juego y después el que tiene mejor evidencia. F03-044 está HECHA y no activa; se cita como antecedente del ticket 3. La cola no se ha tocado.

### 1. La mira no tiene altura: el tiro al aire acierta (prioridad firme)

- **Reproducción:** ejecutar el script `herramientas/mira`. En los casos 2 a 4 el resultado coincide con el caso 1 en las tres semillas.
- **Esperado:** si la recta de la cámara no pasa por la altura del cuerpo del blanco (de pie, agachado o tumbado, sobre el `World.Ground` de su posición), el tiro falla.
- **Archivos probables:** `PlayerInput.cs:371-394`, `Soldier.cs` (`Intent` y `Sync`), `Simulation.cs:1280-1355`, `Simulation.Aim.cs`, `BattlefieldView.cs:2501-2521`.
- **Prueba de arreglado:** convertir el script en prueba de `tests/Frente.Core.Tests`:
  - al aire a +30° con el blanco en el rumbo → 0/3 impactos;
  - a nivel → el mismo resultado que hoy;
  - runner de la Vega 57–62 con **huellas idénticas**, porque los bots apuntan con inclinación 0 o hacia el blanco.
- **Pendiente:** comprobación visual en Unity.

### 2. El humo del disparo tapa la mira (prioridad provisional: falta la comprobación en Unity)

- **Reproducción:** vídeo a los 4, 26–34 y 62–64 s. En código, `ShowShot` crea un `Puff` opaco de 0,22 m que crece ×3 a 0,25 m de la boca del arma.
- **Esperado:** humo que no ocupe la línea de mira propia, o translúcido.
- **Archivos probables:** `BattlefieldView.cs:2501-2543`.
- **Prueba de arreglado:** en el campo de entrenamiento, cinco disparos en primera persona con la cruz visible en todos los fotogramas siguientes. No cambia nada del núcleo.

### 3. La Era no se disputa (prioridad firme)

- **Reproducción:** `herramientas/arranque` con la semilla 1936 y `herramientas/llegadas` con 57–62. La Era cae a los 25–26 s en 7/7 semillas y el primer disparo llega cuando el ataque ya está dentro.
- **Esperado:** algún defensor en la Era o cerca al empezar, y captura con combate.
- **Archivos probables:** `pueblo_de_la_vega_ofensiva.scenario` (bases, `phase`, `force`), `vega_layout.inc` y el despliegue del defensor en el núcleo.
- **Prueba de arreglado:** con las semillas 57–62 y 1936:
  - primer disparo antes de que entre la primera escuadra;
  - Era tomada después de 60 s;
  - las partidas siguen terminando, con victorias de ambos bandos y atasco ≤ 6,4 %.

Candidatos que se quedan fuera:

- Atasco en la Plaza: posible falso positivo de la métrica; relacionado con F03-045, que está PENDIENTE.
- Reaparición en un soldado herido: un solo caso.
- Etiqueta del menú: trivial, pero barata de arreglar.

## Primer arreglo propuesto

**Ticket 1, mira con altura.** El primer paso, acotado y comprobable sin Unity:

1. Añadir la inclinación a `Intent`, incluida en `Sync`.
2. Rellenarla en `PlayerInput` desde `CameraRig.Pitch`.
3. En `Shoot`, descartar el impacto si la recta vertical no corta la altura del cuerpo del blanco.
4. Para los bots, inclinación hacia el blanco o 0, de modo que sus resultados no cambien.

Aceptación: la prueba nueva de 15 tiros (el caso 4 falla 3/3) y el runner de la Vega 57–62 con las mismas huellas. Perfil recomendado: COMPLEJO, porque toca el contrato de intención y la serialización. La comprobación visual en Unity queda como criterio `revision`.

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
