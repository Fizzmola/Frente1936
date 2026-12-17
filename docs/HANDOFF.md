# Relevo

> Lo actualiza el gestor. Si difiere de Git, prevalece Git.

- **Tarea / estado:** F02-012 Escuadras que se cubren al avanzar · HECHA
- **Último agente:** Claude Opus (sesión interactiva) (pc)
- **Rama:** `task/F02-012-escuadras-que-se-cubren-al-avanzar` · checkpoint anterior `68cbe8007de6`
- **Última sincronización conocida:** pendiente (no comprobado)
- **Objetivo:** Que la mitad de la escuadra que avanza solo se levante mientras la otra mitad tiene un enemigo conocido al que suprimir, y que las órdenes del jugador (al sector, conmigo) se cumplan antes que el plan general.
- **Resumen:** Saltos cubiertos 61 -> 67 %; 32v32 cambios/bot/min 17,1 -> 16,8, atasco 3,3 -> 3,1 %, victorias 51-49; offensive_32 109-91; village_32 116-84 (61-260) y 108-92 (261-460), 56 % en 400 semillas frente a 52 % antes: vigilar en F02-013. Pruebas: 35/35 del núcleo.
- **Motivo del resultado:** —
- **Pendiente:** —
- **Limitaciones:** —
- **Bloqueos:** ninguno

## Archivos modificados

- `docs/AI_BASELINE.md`
- `src/Frente.Core/BotBrain.cs`
- `src/Frente.Core/Simulation.cs`
- `src/Frente.Core/Soldier.cs`
- `src/Frente.Headless/Program.cs`
- `tests/Frente.Core.Tests/BattleTests.cs`

## Comprobaciones reales

- `dotnet test tests/Frente.Core.Tests` → 0
- `{python} -m unittest discover -s tests/benchmarks` → 0
- `dotnet build tests/Unity.CompileCheck` → 0

## Siguiente acción

Continuar con la siguiente tarea desbloqueada.

Siguiente tarea seleccionable: F02-013 · perfil COMPLEJO
