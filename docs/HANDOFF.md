# Relevo

> Lo actualiza el gestor. Si difiere de Git, prevalece Git.

- **Tarea / estado:** F03-019 Barricada rompible en el núcleo · HECHA
- **Último agente:** sesión interactiva (remoto)
- **Rama:** `task/F03-019-barricada-rompible-en-el-nucleo` · checkpoint anterior `f0065e208367`
- **Última sincronización conocida:** pendiente (no comprobado)
- **Objetivo:** Obstáculo con resistencia que las granadas (y el fuego sostenido, si se decide) rompen y que al romperse deja de bloquear: colisión, visión y navegación se actualizan solo en su zona. Una barricada en un paso del Pueblo que, rota, abre una ruta a la Plaza. Los bots usan el paso abierto.
- **Resumen:** Barricada rompible (orden barricade, 100 de resistencia, granada la daña con DamageAt); rota abre paso, vista y navegación rehaciendo solo su zona (12 m), idéntico al mapa sin ella; guardado v7. Asaltos bot la rompen (1,4 por partida) y los bots se apartan de granadas propias (heridos propios 1,6→0,3). Pueblo 303/600 (50,5 %), atasco +0,09 como mucho; Conquista 53-47; Ofensiva 101-99. 68/68 núcleo, Unity 0/0. Visual pendiente (F03-020).
- **Motivo del resultado:** —
- **Pendiente:** —
- **Limitaciones:** —
- **Bloqueos:** ninguno

## Archivos modificados

- `docs/AI_BASELINE.md`
- `docs/VALIDATION.md`
- `game/Assets/Scripts/CameraRig.cs`
- `game/Assets/Scripts/Hud.cs`
- `game/Assets/StreamingAssets/Scenarios/village_32.scenario`
- `src/Frente.Core/BotBrain.cs`
- `src/Frente.Core/Scenario.cs`
- `src/Frente.Core/Simulation.cs`
- `src/Frente.Core/StateCodec.cs`
- `src/Frente.Core/World.cs`
- `src/Frente.Headless/Program.cs`
- `tests/Frente.Core.Tests/ScenarioTests.cs`

## Comprobaciones reales

- `dotnet test tests/Frente.Core.Tests` → 0
- `dotnet build tests/Unity.CompileCheck` → 0
- `{python} -m unittest discover -s tests/benchmarks` → 0

## Siguiente acción

Continuar con la siguiente tarea desbloqueada.

Siguiente tarea seleccionable: F03-020 · perfil NORMAL
