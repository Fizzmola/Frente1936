# Relevo

> Lo actualiza el gestor. Si difiere de Git, prevalece Git.

- **Tarea / estado:** F03-021 Apoyo reconstruye la barricada una vez por partida · HECHA
- **Último agente:** sesión interactiva (remoto)
- **Rama:** `task/F03-021-apoyo-reconstruye-la-barricada-una-vez-p` · checkpoint anterior `25979eeb036c`
- **Última sincronización conocida:** pendiente (no comprobado)
- **Objetivo:** El soldado de Apoyo, junto a una barricada rota y sin enemigos encima, puede rehacerla una vez por partida con una acción que tarda unos segundos; los bots de Apoyo lo hacen si defienden ese paso.
- **Resumen:** Apoyo rehace una barricada rota (5 s quieto, ≤2,5 m, hueco vacío) una vez por bando y partida; misma regla jugador/IA; bots de Apoyo la rehacen si defienden el paso (0,1 por partida). Guardado v8. Pueblo 302/600 (50,3 %), atasco +0,06. 72/72 núcleo, Unity 0/0, 13/13 benchmark. Visual pendiente en Unity.
- **Motivo del resultado:** —
- **Pendiente:** —
- **Limitaciones:** —
- **Bloqueos:** ninguno

## Archivos modificados

- `docs/AI_BASELINE.md`
- `docs/VALIDATION.md`
- `game/Assets/Scripts/Hud.cs`
- `game/Assets/Scripts/PlayerInput.cs`
- `src/Frente.Core/BotBrain.cs`
- `src/Frente.Core/Simulation.cs`
- `src/Frente.Core/Soldier.cs`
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

Siguiente tarea seleccionable: ninguna; revisar bloqueos
