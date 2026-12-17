# Relevo

> Lo actualiza el gestor. Si difiere de Git, prevalece Git.

- **Tarea / estado:** F02-013 Combate en calles · HECHA
- **Último agente:** Claude Opus (sesión interactiva) (pc)
- **Rama:** `task/F02-013-combate-en-calles` · checkpoint anterior `3517cf265b5e`
- **Última sincronización conocida:** pendiente (no comprobado)
- **Objetivo:** En village_32 los bots prefieren esquinas y fachadas a cruzar calles abiertas, y cruzan corriendo cuando no hay más remedio.
- **Resumen:** Expuesto en calle en village_32 (200 semillas) 6,00 -> 4,48 s por bot y minuto (-25 %); atasco 3,4 -> 3,4 %; victorias 116-84 -> 103-97 (400 semillas: 56 -> 52 %). Conquista 51-49 -> 46-54, atasco 3,1 -> 3,0 %. Ofensiva 109-91 -> 94-106, atasco 3,3 -> 3,4 %: vigilar. Pruebas 37/37. Unity: Editor.log muestra Play en una copia de Codex en b3c2325, sin errores y sin build; prueba interactiva, build y rendimiento sin confirmar.
- **Motivo del resultado:** —
- **Pendiente:** prueba manual en Unity de develop (lista de `docs/VALIDATION.md`), build de Windows y `BENCHMARK.bat --caso batalla_64_player`; F01-001 sigue abierta por la build. Evidencia visual del PR #2 antes de integrarlo (procedimiento en `docs/VALIDATION.md`).
- **Limitaciones:** medición solo con `src/Frente.Headless`; no se ha visto en Unity. En Ofensiva el atasco sube de 3,3 a 3,4 % y el ataque gana 94 de 200 (antes 109).
- **Bloqueos:** ninguno

## Archivos modificados

- `docs/AI_BASELINE.md`
- `docs/VALIDATION.md`
- `src/Frente.Core/BotBrain.cs`
- `src/Frente.Core/Pathfinder.cs`
- `src/Frente.Core/Simulation.cs`
- `src/Frente.Core/Soldier.cs`
- `src/Frente.Core/Squad.cs`
- `src/Frente.Core/World.cs`
- `src/Frente.Headless/Program.cs`
- `tests/Frente.Core.Tests/ScenarioTests.cs`

## Comprobaciones reales

- `dotnet test tests/Frente.Core.Tests` → 0
- `{python} -m unittest discover -s tests/benchmarks` → 0
- `dotnet build tests/Unity.CompileCheck` → 0

## Siguiente acción

Si el usuario aporta la prueba de Unity: registrar el commit probado y corregir primero los fallos reproducibles. Si no, F03-008 (perfil NORMAL). El PR #2 se integra solo con capturas comparadas.

Siguiente tarea seleccionable: F03-008 · perfil NORMAL
