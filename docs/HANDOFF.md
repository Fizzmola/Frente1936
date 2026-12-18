# Relevo

> Si este documento difiere de Git, prevalece Git.

- **Tarea / estado:** Revisión 6 de Arén · checkpoint recuperable; revisión visual pendiente
- **Último agente:** Kimi (sesión interactiva local)
- **Rama:** `fix/revision-jugable-pueblo` · checkpoint heredado `54a1e5e` subido
- **Última sincronización conocida:** comprobada al guardar el checkpoint de esta revisión
- **Objetivo:** Continuar el mapa de Arén desde el registro, sin confundirlo con el concepto Pueblo de la Vega V2 ni duplicar sistemas.
- **Resumen:** Implementado `include` seguro, ficha de mapas, agua y puentes validados, relieve compartido, atrezo de Arén y separación entre paso peatonal y de camiones. Arén es provisional (360 × 260 m, cinco sectores, 76 cuerpos, 37 accesibles). Ver [informe](evidence/revision6-aren.md).
- **Pendiente:** Revisión visual y sonora en Unity, build de Windows y benchmark; no declararlas verificadas por compilar.
- **Limitaciones:** No se ha ejecutado Unity por la política del ADR 0005. Muestra autónoma corta, no evaluación de equilibrio ni FPS.
- **Bloqueos:** F01-001 sigue abierta a la espera de prueba interactiva, build y benchmark.

## Archivos principales

- `src/Frente.Core/Scenario.cs`, `src/Frente.Core/World.cs`, `src/Frente.Headless/Program.cs`
- `game/Assets/Scripts/GameSession.cs`, `CameraRig.cs`, `Shapes.cs`, `BattlefieldView.cs`, `BattlefieldView.Scenario.cs`, `Hud.Plan.cs`, `MainMenu.cs`
- `game/Assets/StreamingAssets/Scenarios/aren.scenario`, `aren_layout.inc` y `.meta`
- `tests/Frente.Core.Tests/TerrainTests.cs`, `Frente.Core.Tests.csproj`
- `docs/SCENARIOS.md`, `docs/evidence/revision6-aren.md`, `docs/STATUS.md`

## Comprobaciones reales

- `dotnet test tests/Frente.Core.Tests --no-restore` → **145 superadas, 0 fallidas**
- `dotnet build tests/Unity.CompileCheck --no-restore` → **0 errores, 0 avisos**
- `dotnet run -c Release --project src/Frente.Headless -- game/Assets/StreamingAssets/Scenarios/aren.scenario 1 8` → **8 batallas completas, 3–5**; 1,50 viajes y 1,50 vueltas de camión por partida

## Siguiente acción

Abrir Arén en Unity y seguir la ruta manual del informe: altura, tres puentes, acceso peatonal y de camiones, interiores y ausencia de duplicados. Conservar F01-001 pendiente hasta prueba visual, build y benchmark.
