# Relevo

> Lo actualiza el gestor. Si difiere de Git, prevalece Git.

- **Tarea / estado:** F03-010 Respetar el puesto elegido al desplegar · HECHA
- **Último agente:** Codex (pc)
- **Rama:** `task/F03-010-respetar-el-puesto-elegido-al-desplegar` · checkpoint anterior `64ffc1131144`
- **Última sincronización conocida:** pendiente (no comprobado)
- **Objetivo:** Aplicar las preferencias de función, escuadra y clase al desplegar y reaparecer, con alternativa si el puesto está ocupado. Mostrar las plazas completas de la escuadra en la lista.
- **Resumen:** Despliegue inicial y reaparición respetan primero función, luego escuadra y clase, con alternativa si el puesto está ocupado. La selección manual y Tab conservan el relevo. La lista divide las plazas en filas al reducir el ancho. 44/44 del núcleo, 13/13 de datos, compilación contra firmas y ensamblados de Unity 6000.3.23f1. La revisión manual en Unity sigue pendiente junto a F01-001, la build y las capturas del PR #2. Véase VALIDATION.md.
- **Motivo del resultado:** —
- **Pendiente:** —
- **Limitaciones:** —
- **Bloqueos:** ninguno

## Archivos modificados

- `docs/VALIDATION.md`
- `game/Assets/Scripts/GameSession.cs`
- `game/Assets/Scripts/Hud.cs`
- `src/Frente.Core/PlayerSeat.cs`
- `tests/Frente.Core.Tests/BattleTests.cs`

## Comprobaciones reales

- `dotnet test tests/Frente.Core.Tests` → 0
- `dotnet build tests/Unity.CompileCheck` → 0
- `{python} -m unittest discover -s tests/benchmarks` → 0

## Siguiente acción

Continuar con la siguiente tarea desbloqueada.

Siguiente tarea seleccionable: ninguna; revisar bloqueos
