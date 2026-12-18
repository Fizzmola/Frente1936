# Relevo

> Si este documento difiere de Git, prevalece Git.

- **Tarea / estado:** Revisión 7 de Pueblo de la Vega · bloque funcional en código; revisión visual y navegación local pendientes
- **Último agente:** Kimi (sesión interactiva local)
- **Rama:** `fix/revision-jugable-pueblo`
- **Base heredada:** `5e8fe2a` · Arén permanece independiente y sin cambios
- **Última sincronización conocida:** remoto comprobado en la base heredada antes de guardar esta revisión
- **Objetivo:** Cerrar un bloque visual jugable del mapa principal real (216 × 150 m): entrada → Plaza → patio → Huerta, reutilizando recursos CC0 ya integrados y sin gasto adicional.
- **Resumen:** Iglesia y ayuntamiento reconocibles, pozo sobre su cobertura real, mercado, dos interiores señalados, caminos continuos, patio y Huerta, luz neutra y cámaras F6/F7/F8/F10. Ficha y texto del menú actualizados. Ver [informe y recorrido pendiente](evidence/revision7-vega.md).
- **Pendiente:** Recorrido real en Unity, capturas comparables, corrección dirigida de los puntos de atasco, build de Windows y benchmark. No declarar verificado nada de ello por compilar.
- **Limitaciones:** No se ha ejecutado Unity por la política del ADR 0005. Las simulaciones no prueban aspecto, control en primera persona ni FPS.
- **Bloqueos:** F01-001 sigue abierta. La Vega mantiene 7,33 % de atasco agregado en 57–68: no se ha conseguido una mejora válida; la esquina de la Huerta está localizada, no resuelta.

## Archivos principales

- `game/Assets/Scripts/BattlefieldView.Vega.cs`: presentación específica del tramo
- `game/Assets/Scripts/BattlefieldView.cs`, `BattlefieldView.Town.cs`: integración, luz, caminos y mercado
- `game/Assets/StreamingAssets/Scenarios/pueblo_de_la_vega.scenario`: ficha, acabado del pozo y cámaras
- `src/Frente.Core/Simulation.cs`: notificación de diagnóstico opcional, sin influencia en reglas
- `src/Frente.Headless/StuckReport.cs`, `Program.cs`: diagnóstico reproducible de atascos
- `tests/Frente.Core.Tests/VegaRouteTests.cs`: conectividad a pie, puertas, pozo, metadatos y camiones
- `docs/evidence/revision7-vega.md`, `SCENARIOS.md`

## Comprobaciones reales

- `dotnet test tests/Frente.Core.Tests --no-restore` → **149 superadas, 0 fallidas**
- `dotnet build tests/Unity.CompileCheck --no-restore` → **0 errores, 0 avisos**
- `dotnet run -c Release --project src/Frente.Headless -- game/Assets/StreamingAssets/Scenarios/pueblo_de_la_vega.scenario 57 12` → **12 batallas completas, 7–5**; 2,00 viajes completos y 1,92 regresos por partida; 12 huellas idénticas a la base
- `... -- stuck ... 57 12 30` → **7,33 % de atasco agregado**, mismas huellas; diagnóstico sin alterar la batalla
- Experimentos de IA y anclaje descartados y retirados; `BotBrain.cs` y `Pathfinder.cs` sin diferencias respecto de la base.

## Siguiente acción

Abrir `game/` en Unity 6000.3.23f1 y seguir el recorrido de `docs/evidence/revision7-vega.md`: F6/F7 para comparar a pie y aéreo, entrar al ayuntamiento y a la casa del patio, continuar a la Huerta, conducir hasta `(54,126)` y observar al Ingeniero junto a `(116,118)`. Guardar capturas reales antes/después si están disponibles. Después aislar la aproximación a la esquina `(108,116)–(114,116.3)` con la semilla 60 y comparar las mismas 12 semillas. Mantener F01-001 pendiente hasta prueba visual, build y benchmark.
