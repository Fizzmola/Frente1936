# Arreglo 1 de P1-04 · mira con altura

Rama `task/P1-04-mira-con-altura`, creada desde `64fbbba`. Sin commit, push ni integración. La cola no se ha tocado.

## Cambio

| Archivo | Qué cambia |
|---|---|
| `src/Frente.Core/Soldier.cs` | `Intent` tiene dos campos nuevos: `HasAimSlope` y `AimSlope` (metros que sube la mira por cada metro en planta). Se serializan a partir del formato 17 |
| `src/Frente.Core/StateCodec.cs` | `Version` pasa de 16 a 17 |
| `src/Frente.Core/Simulation.cs` | `Submit` copia la pendiente. En `Shoot`, un blanco solo cuenta si la bala pasa a la altura de su cuerpo (`PassesAtBodyHeight`). La estela de un tiro hacia abajo acaba donde toca el suelo (`GroundReach`) |
| `src/Frente.Core/Simulation.Aim.cs` | Altura de los ojos (1,62 / 1,08 / 0,42 m, la misma que la cámara) y del cuerpo (1,8 / 1,2 / 0,5 m), con 0,1 m de holgura. `ConvergeAim` puede devolver ahora la distancia hasta el punto que hay bajo la cruz |
| `game/Assets/Scripts/PlayerInput.cs` | Envía la pendiente `-tan(Pitch)` de la cámara. En tercera persona calcula la pendiente desde los ojos hasta el punto bajo la cruz. En el camión no la envía |
| `tests/Frente.Core.Tests/AimHeightTests.cs` | 8 pruebas nuevas |

Los bots no envían pendiente y el núcleo la ignora para la IA. Por eso sus partidas no cambian.

## Resultados reales

| Comprobación | Resultado |
|---|---|
| `dotnet test tests/Frente.Core.Tests -c Release` | 189/189 (181 de antes + 8 nuevas) |
| Tiro al aire a +30° en el rumbo del blanco, semillas 1936–1938 | 0/3 impactos (antes, 2/3: `mira_15_tiros.txt`) |
| Mira al pecho comparada con la intención antigua sin pendiente | Mismo resultado y misma huella en las 3 semillas |
| Cabeza (1,65 m) y pies (0,15 m) | El mismo resultado que antes |
| 0,6 m por encima de la cabeza y al suelo antes del blanco | 0/3 en ambos casos |
| A 1,5 m de altura, blanco agachado | 0/3; de pie acierta |
| La pendiente se guarda y se lee con `StateCodec` | Correcto |
| `dotnet build tests/Unity.CompileCheck -c Release` | 0 errores y 0 avisos |
| Runner de la Vega · Ofensiva, semillas 57–62 | **Las 6 filas son idénticas** a `resumen_57_62.txt`, huellas incluidas (`arreglo_mira_resumen_57_62.txt`) |

`herramientas/mira` sigue construyendo la intención antigua, sin pendiente. Es la evidencia de **antes** y por eso se conserva tal cual.

## Limitaciones y pendientes

- **Sin comprobar en Unity:** hay que confirmar que, en el campo de entrenamiento, el tiro al aire ya no abate y que los tiros a nivel siguen acertando en primera y en tercera persona. Es una comprobación jugada (criterio `revision`).
- **Guardados anteriores (corrección):** el formato 16 y los anteriores, desde el 3, **sí se cargan**: `SaveGame.Load` acepta cada versión hasta la actual y solo lee la pendiente si el guardado es del formato 17. La primera versión de esta nota decía lo contrario sin haberlo probado. La prueba está en `SaveCompatibilityTests`:
  - un guardado real generado en `64fbbba` (`tests/Frente.Core.Tests/Saves/vega_ofensiva_f16.save`, hecho con `herramientas/guardado`) carga y da las mismas huellas que en ese commit, al cargarlo y tras 200 pasos;
  - un guardado nuevo conserva la pendiente y continúa igual.
- Al cargar, nadie controla ningún soldado hasta que el juego vuelve a ocupar la plaza. Así funcionaba ya antes.
- La dispersión sigue siendo solo horizontal: no hay error vertical aleatorio.
- La altura solo se comprueba en el punto donde está el blanco. Una loma entre el tirador y el blanco no corta la bala.
- La cámara en primera persona tiene un balanceo de hasta unos 4 cm al andar, que el núcleo no conoce. Queda dentro de la holgura de 0,1 m.
