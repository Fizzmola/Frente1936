# Relevo

> Lo actualiza el gestor. Si difiere de Git, prevalece Git.

- **Tarea / estado:** F03-017 Casa con interior y dos accesos en el núcleo · HECHA
- **Último agente:** sesión interactiva (remoto)
- **Rama:** `task/F03-017-casa-con-interior-y-dos-accesos-en-el-nu` · checkpoint anterior `6db8b83df41c`
- **Última sincronización conocida:** pendiente (no comprobado)
- **Objetivo:** Una orden de escenario para casas huecas: muros finos con huecos de puerta que el núcleo convierte en obstáculos, y una casa de la calle principal del Pueblo abierta con dos accesos y una ruta útil hacia la Plaza. Navegación, visión y cobertura coherentes dentro y fuera.
- **Resumen:** Orden house con muros altos de 0,4 m y puertas de 3 m; World.Houses para la presentación. En el Pueblo, el bloque 97 40 14 18 es una casa hueca con puertas oeste (calle lateral) y este (calle principal); la reflejada para el otro bando. La ruta más corta entre ambas calles la atraviesa. Medido en 600 partidas del Pueblo: 54,2 % (antes 52,7), atasco +0,08 como mucho, 0,18 s dentro por bot y minuto. 62/62 del núcleo, compilación Unity, 13/13 de datos. Perfil CRITICO (Opus). En Unity se ve como tapias hasta F03-018.
- **Motivo del resultado:** —
- **Pendiente:** —
- **Limitaciones:** —
- **Bloqueos:** ninguno

## Archivos modificados

- `docs/AI_BASELINE.md`
- `docs/VALIDATION.md`
- `game/Assets/StreamingAssets/Scenarios/village_32.scenario`
- `src/Frente.Core/Scenario.cs`
- `src/Frente.Core/Simulation.cs`
- `src/Frente.Core/World.cs`
- `src/Frente.Headless/Program.cs`
- `tests/Frente.Core.Tests/ScenarioTests.cs`

## Comprobaciones reales

- `dotnet test tests/Frente.Core.Tests` → 0
- `dotnet build tests/Unity.CompileCheck` → 0
- `{python} -m unittest discover -s tests/benchmarks` → 0

## Siguiente acción

Continuar con la siguiente tarea desbloqueada.

Siguiente tarea seleccionable: F03-018 · perfil NORMAL
