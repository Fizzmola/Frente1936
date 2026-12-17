# Relevo

> Lo actualiza el gestor. Si difiere de Git, prevalece Git.

- **Tarea / estado:** F03-013 Clase Sanitario en el núcleo · HECHA
- **Último agente:** sesión interactiva (remoto)
- **Rama:** `task/F03-013-clase-sanitario-en-el-nucleo` · checkpoint anterior `91ef50a003bf`
- **Última sincronización conocida:** pendiente (no comprobado)
- **Objetivo:** Añadir la clase medic: venda a compañeros cercanos y deja a quien atiende con más vida que el vendaje propio. Los bots sanitarios atienden a heridos de su escuadra que conocen. Medir el efecto en las partidas autónomas.
- **Resumen:** Clase medic (Sanitario) con mosquetón: venda a un compañero a 2 m en 3 s y lo deja con 100; el bot acude a heridos graves de su escuadra solo sin amenaza. Estado v5 (lee 3, 4 y 5). Nueva métrica de vendajes en Frente.Headless. Medido: Pueblo 100-100 y 102-98, Conquista 32 (400) 192-208, Ofensiva 109-91; atasco +0,02 a +0,20 puntos; unos 11 vendajes de sanitario por partida. A vigilar: líder a mitad en el Pueblo sube de 79,5 a 84-86 %. 52/52 del núcleo, compilación Unity, 13/13 de datos. Implementado con el perfil CRITICO (Opus, sesión principal).
- **Motivo del resultado:** —
- **Pendiente:** —
- **Limitaciones:** —
- **Bloqueos:** ninguno

## Archivos modificados

- `docs/AI_BASELINE.md`
- `docs/VALIDATION.md`
- `game/Assets/Scripts/GameSession.cs`
- `game/Assets/Scripts/Hud.cs`
- `game/Assets/Scripts/MainMenu.cs`
- `game/Assets/Scripts/Records.cs`
- `src/Frente.Core/BotBrain.cs`
- `src/Frente.Core/Rules.cs`
- `src/Frente.Core/Simulation.cs`
- `src/Frente.Core/Soldier.cs`
- `src/Frente.Core/StateCodec.cs`
- `src/Frente.Core/Weapon.cs`
- `src/Frente.Headless/Program.cs`
- `tests/Frente.Core.Tests/BattleTests.cs`
- `tests/Frente.Core.Tests/ScenarioTests.cs`

## Comprobaciones reales

- `dotnet test tests/Frente.Core.Tests` → 0
- `dotnet build tests/Unity.CompileCheck` → 0
- `{python} -m unittest discover -s tests/benchmarks` → 0

## Siguiente acción

Continuar con la siguiente tarea desbloqueada.

Siguiente tarea seleccionable: F03-014 · perfil NORMAL
