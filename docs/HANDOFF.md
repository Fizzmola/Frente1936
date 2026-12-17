# Relevo

> Lo actualiza el gestor. Si difiere de Git, prevalece Git.

- **Tarea / estado:** F03-015 Granada de mano en el núcleo · HECHA
- **Último agente:** sesión interactiva (remoto)
- **Rama:** `task/F03-015-granada-de-mano-en-el-nucleo` · checkpoint anterior `c9fa7ed3bfaa`
- **Última sincronización conocida:** pendiente (no comprobado)
- **Objetivo:** La clase de asalto lleva dos granadas por vida: se lanzan en arco, estallan tras una mecha y dañan en un radio que los muros tapan. Los bots las usan contra enemigos conocidos a cubierto. Medir el efecto en las partidas autónomas.
- **Resumen:** Granada de mano para Asalto: dos por vida, lanzamiento de 5 a 30 m detenido por muros altos, mecha de 4 s, daño 110 hasta 2 m que cae a 0 a 7 m, muros altos que tapan y 35 % tras cobertura baja agachado; supresión a 12 m. Bots: solo contra enemigos conocidos y parapetados a 9-26 m, sin compañeros cerca, cada 12 s. Estado v6. Medido: Pueblo 600 partidas 52,7 % (antes 51,3), Conquista 32 201-199, Ofensiva 100-100, atasco a la baja; 1,9 de 25 heridos por granada son propios. 59/59 del núcleo, compilación Unity, 13/13 de datos. Perfil CRITICO (Opus, sesión principal). Pendiente: se ve y se oye en F03-016.
- **Motivo del resultado:** —
- **Pendiente:** —
- **Limitaciones:** —
- **Bloqueos:** ninguno

## Archivos modificados

- `docs/AI_BASELINE.md`
- `docs/VALIDATION.md`
- `src/Frente.Core/BotBrain.cs`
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

Siguiente tarea seleccionable: F03-016 · perfil NORMAL
