# Relevo

> Lo actualiza el gestor. Si difiere de Git, prevalece Git.

- **Tarea / estado:** F03-028 El camión vacío vuelve a su base tras el desembarco · HECHA
- **Último agente:** Codex (pc)
- **Rama:** `task/F03-028-el-camion-vacio-vuelve-a-su-base-tras-el` · checkpoint anterior `823abbfc03f5`
- **Última sincronización conocida:** pendiente (no comprobado)
- **Objetivo:** Tras bajar la escuadra, un bot del bando (o el propio conductor, que luego vuelve a pie) devuelve el camión vacío a la base para otro viaje, sin cruzar el frente ni quedarse atascado.
- **Resumen:** El conductor devuelve el camión vacío a la base, marcha atrás para dejarlo orientado hacia el Pueblo, reaprovechando rutas, dirección, asientos y guardado. Sonido de puerta CC0 de looneybits con procedencia registrada. En 360 partidas del Pueblo, 2,96 viajes completos y 2,80 vueltas por partida, equilibrio 53,3 % y atasco 3,61 %. Los siete escenarios sin camión mantienen las huellas en dos semillas. 8/8 TransportTests. Unity visual y sonido pendientes, punto 20.
- **Motivo del resultado:** —
- **Pendiente:** —
- **Limitaciones:** —
- **Bloqueos:** ninguno

## Archivos modificados

- `docs/AI_BASELINE.md`
- `docs/ASSET_LICENSES.md`
- `game/Assets/Resources/Audio.meta`
- `game/Assets/Resources/Audio/TruckDoor.wav`
- `game/Assets/Resources/Audio/TruckDoor.wav.meta`
- `game/Assets/Scripts/BattleAudio.cs`
- `src/Frente.Core/Simulation.Transport.cs`
- `src/Frente.Core/Simulation.cs`
- `src/Frente.Core/Vehicle.cs`
- `src/Frente.Headless/Program.cs`
- `tests/Frente.Core.Tests/TransportTests.cs`

## Comprobaciones reales

- `dotnet test tests/Frente.Core.Tests` → 0
- `dotnet build tests/Unity.CompileCheck` → 0
- `{python} -m unittest discover -s tests/benchmarks` → 0

## Siguiente acción

Continuar con la siguiente tarea desbloqueada.

Siguiente tarea seleccionable: ninguna; revisar bloqueos
