# Relevo

> Lo actualiza el gestor. Si difiere de Git, prevalece Git.

- **Tarea / estado:** F03-022 Camión de transporte en el núcleo · HECHA
- **Último agente:** sesión interactiva (remoto)
- **Rama:** `task/F03-022-camion-de-transporte-en-el-nucleo` · checkpoint anterior `84201f2a20df`
- **Última sincronización conocida:** pendiente (no comprobado)
- **Objetivo:** Vehículo con estado autoritativo: posición, rumbo, velocidad, asientos (conductor y pasajeros). Subir y bajar junto a él, conducir con acelerador y giro, choque con obstáculos y soldados sin atravesarlos, pasajeros que viajan con él. Orden de escenario 'truck'. Guardado. Misma regla para jugador e IA.
- **Resumen:** Camión de transporte: orden truck (rumbo como cámaras, reflejado), uno por bando detrás de la base del Pueblo; subir/bajar del propio bando casi parado, conductor primero, 8 asientos; bicicleta 11 m/s que se para ante muros, camiones y gente a pie; pasajeros en su asiento sin disparar; bots que quedan montados bajan al parar; guardado v9. 9 pruebas nuevas, 82/82, Unity 0/0. Sin camión: huella idéntica a develop en 5 escenarios; Pueblo: 600 partidas idénticas (atasco 3,44 %).
- **Motivo del resultado:** —
- **Pendiente:** —
- **Limitaciones:** —
- **Bloqueos:** ninguno

## Archivos modificados

- `docs/AI_BASELINE.md`
- `docs/VALIDATION.md`
- `game/Assets/StreamingAssets/Scenarios/village_32.scenario`
- `src/Frente.Core/BotBrain.cs`
- `src/Frente.Core/Scenario.cs`
- `src/Frente.Core/Simulation.cs`
- `src/Frente.Core/Soldier.cs`
- `src/Frente.Core/StateCodec.cs`
- `src/Frente.Core/Vehicle.cs`
- `src/Frente.Core/World.cs`
- `tests/Frente.Core.Tests/VehicleTests.cs`

## Comprobaciones reales

- `dotnet test tests/Frente.Core.Tests` → 0
- `dotnet build tests/Unity.CompileCheck` → 0
- `{python} -m unittest discover -s tests/benchmarks` → 0

## Siguiente acción

Continuar con la siguiente tarea desbloqueada.

Siguiente tarea seleccionable: F03-023 · perfil NORMAL
