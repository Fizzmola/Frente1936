# Relevo

> Lo actualiza el gestor. Si difiere de Git, prevalece Git.

- **Tarea / estado:** F03-008 Heridas y vendaje · HECHA
- **Último agente:** Codex (pc)
- **Rama:** `task/F03-008-heridas-y-vendaje` · checkpoint anterior `c916fa66deee`
- **Última sincronización conocida:** pendiente (no comprobado)
- **Objetivo:** Un herido por debajo del 60 % puede vendarse (tecla configurable, 4 s inmóvil, recupera hasta el 70 %), igual para jugador y bots; el HUD muestra la herida y el progreso.
- **Resumen:** Vendaje con N reasignable, 4 s inmóvil por debajo del 60 por ciento, recuperación hasta 70 y cancelación al moverse o recibir un impacto. IA usa pausas seguras y entrenamiento empieza al 55. Pasaron 41 pruebas del núcleo, 8 de datos, compilación .NET contra ensamblados Unity y lectura real de guardado v3. En 400 partidas de Pueblo, bando 0 pasa de 52 a 54 por ciento, primer lote 55,5 y segundo con más atasco. Ofensiva 98-102, atasco 3,5. Revisión Unity pendiente: desplegar en entrenamiento y mantener N. Continúan pendientes la build, el benchmark y las capturas del PR #2. Propuestas de clases y entorno guardadas en docs/research.
- **Motivo del resultado:** —
- **Pendiente:** —
- **Limitaciones:** —
- **Bloqueos:** ninguno

## Archivos modificados

- `README.md`
- `docs/AI_BASELINE.md`
- `docs/TECHNICAL_DESIGN.md`
- `docs/VALIDATION.md`
- `docs/research/2026-12-17-clases-y-escuadras.md`
- `docs/research/2026-12-17-entorno-jugable.md`
- `game/Assets/Scripts/Hud.cs`
- `game/Assets/Scripts/MainMenu.cs`
- `game/Assets/Scripts/PlayerInput.cs`
- `game/Assets/Scripts/Prefs.cs`
- `src/Frente.Core/BotBrain.cs`
- `src/Frente.Core/Simulation.cs`
- `src/Frente.Core/Soldier.cs`
- `src/Frente.Core/StateCodec.cs`
- `tests/Frente.Core.Tests/BattleTests.cs`
- `tests/Frente.Core.Tests/ScenarioTests.cs`

## Comprobaciones reales

- `dotnet test tests/Frente.Core.Tests` → 0
- `dotnet build tests/Unity.CompileCheck` → 0
- `{python} -m unittest discover -s tests/benchmarks` → 0

## Siguiente acción

Continuar con la siguiente tarea desbloqueada.

Siguiente tarea seleccionable: F03-009 · perfil LIGERO
