# Relevo

> Lo actualiza el gestor. Si difiere de Git, prevalece Git.

- **Tarea / estado:** F03-032 Pistola secundaria en el núcleo para Apoyo y Sanitario · HECHA
- **Último agente:** sesión interactiva (remoto)
- **Rama:** `task/F03-032-pistola-secundaria-en-el-nucleo-para-apo` · checkpoint anterior `9534c12951d3`
- **Última sincronización conocida:** pendiente (no comprobado)
- **Objetivo:** Apoyo y Sanitario llevan una pistola provisional además del arma larga: cambio de arma por intención, munición y recarga propias, guardado, y bots que la sacan a corta distancia cuando el arma larga está vacía o recargando.
- **Resumen:** Pistola provisional (8 cartuchos) para Apoyo y Sanitario en el núcleo: cambio de arma por intención, cartuchos separados, guardado v11, escenario 'sidearm'; bots la sacan a ≤20 m con el arma larga vacía o recargando (16,8 cambios y 2,9 bajas por partida). Ajustes destapados: esquiva de granada propia a 9,5 m y Apoyo sin salir a la obra con amenaza recordada en 20 s. Pueblo 600 partidas 53,3 % bando 0, atasco 3,43 %. 100/100 pruebas.
- **Motivo del resultado:** —
- **Pendiente:** —
- **Limitaciones:** —
- **Bloqueos:** ninguno

## Archivos modificados

- `docs/AI_BASELINE.md`
- `docs/VALIDATION.md`
- `src/Frente.Core/BotBrain.cs`
- `src/Frente.Core/Scenario.cs`
- `src/Frente.Core/Simulation.cs`
- `src/Frente.Core/Soldier.cs`
- `src/Frente.Core/StateCodec.cs`
- `src/Frente.Core/Weapon.cs`
- `tests/Frente.Core.Tests/BattleTests.cs`
- `tests/Frente.Core.Tests/WeaponSwitchTests.cs`

## Comprobaciones reales

- `dotnet test tests/Frente.Core.Tests` → 0
- `dotnet build tests/Unity.CompileCheck` → 0
- `{python} -m unittest discover -s tests/benchmarks` → 0

## Siguiente acción

Continuar con la siguiente tarea desbloqueada.

Siguiente tarea seleccionable: F03-033 · perfil NORMAL
