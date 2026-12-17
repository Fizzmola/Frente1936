# Relevo

> Lo actualiza el gestor. Si difiere de Git, prevalece Git.

- **Tarea / estado:** F03-026 Los bots usan el camión para llevar la escuadra al borde del pueblo · HECHA
- **Último agente:** sesión interactiva (remoto)
- **Rama:** `task/F03-026-los-bots-usan-el-camion-para-llevar-la-e` · checkpoint anterior `0a0f8f225f18`
- **Última sincronización conocida:** pendiente (no comprobado)
- **Objetivo:** Una escuadra sube al camión en su base, un bot conduce hasta un punto de desembarco al borde del pueblo y todos bajan y siguen con su orden. El camión vuelve o se queda.
- **Resumen:** Los bots llevan a su escuadra en camión: suben en la base, uno conduce hasta un desembarco al borde del pueblo (dropoff), frena, bajan y siguen su orden a pie. Si se atasca, hay contacto o pasan 90 s, para y bajan donde esté. Un camión aparcado tapa sus casillas a los que van a pie y se rodea por su costado. Guardado v10. Pueblo 600 partidas: 317-283 (52,8 %), atasco 3,62 % (antes 3,44), 2,36 transportes completos y 0,46 cortados por partida. Seis escenarios sin camión con la huella idéntica a develop. 7 pruebas nuevas (TransportTests), 89/89. Pendiente verlo en Unity (STATUS, punto 12).
- **Motivo del resultado:** —
- **Pendiente:** —
- **Limitaciones:** —
- **Bloqueos:** ninguno

## Archivos modificados

- `docs/AI_BASELINE.md`
- `docs/VALIDATION.md`
- `game/Assets/StreamingAssets/Scenarios/village_32.scenario`
- `src/Frente.Core/BotBrain.cs`
- `src/Frente.Core/Pathfinder.cs`
- `src/Frente.Core/Scenario.cs`
- `src/Frente.Core/Simulation.Transport.cs`
- `src/Frente.Core/Simulation.cs`
- `src/Frente.Core/Squad.cs`
- `src/Frente.Core/StateCodec.cs`
- `src/Frente.Core/Vehicle.cs`
- `src/Frente.Core/World.cs`
- `src/Frente.Headless/Program.cs`
- `tests/Frente.Core.Tests/ScenarioTests.cs`
- `tests/Frente.Core.Tests/TransportTests.cs`

## Comprobaciones reales

- `dotnet test tests/Frente.Core.Tests` → 0
- `dotnet build tests/Unity.CompileCheck` → 0
- `{python} -m unittest discover -s tests/benchmarks` → 0

## Siguiente acción

Continuar con la siguiente tarea desbloqueada.

Siguiente tarea seleccionable: F03-028 · perfil COMPLEJO
