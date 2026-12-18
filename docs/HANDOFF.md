# Relevo

> Si este documento difiere de Git, prevalece Git.

- **Tarea / estado:** Revisión 8 de Pueblo de la Vega · casco compacto y relieve funcional en código; revisión visual y equilibrio pendientes
- **Último agente:** Kimi (sesión interactiva local)
- **Rama:** `fix/revision-jugable-pueblo`
- **Base heredada:** `1a41937` · Arén independiente y conservado
- **Última sincronización conocida:** remoto comprobado en `1a4193759b1e3b9af486d1246edd46eb9a62d874` antes del bloque
- **Objetivo:** Dar forma de pueblo al tramo principal: manzanas irregulares, Plaza cerrada por fachadas, era rural y Huerta baja, con dos accesos y relieve compartido.
- **Resumen:** Plaza delimitada por fachadas adosadas; era `(47,72)`, casco a 5,5 m y Huerta `(94,128)` abajo. Iglesia y ayuntamiento accesibles, casa de labor, pozo y mercado. Ronda para camiones y Pasaje de la Labor solo peatonal. Planta editorial publicada y detalles en [el informe](evidence/revision8-vega.md).
- **Pendiente:** Revisión real en Unity, capturas comparables, equilibrio y atascos de la nueva planta, build de Windows y benchmark. No declarar nada visual probado por compilar.
- **Limitaciones:** Unity no ejecutado por la política del ADR 0005. La planta editorial no es una captura de Play.
- **Bloqueos:** F01-001 sigue abierta. Muestra corta de seis partidas: **6–0**, atasco medio **13,0 %** frente a **7,25 %** en las mismas semillas 57–62 de la base; uso de interiores sube a 1,82 s por bot y minuto. No se ha resuelto equilibrio ni navegación.

## Archivos principales

- `game/Assets/StreamingAssets/Scenarios/pueblo_de_la_vega.scenario`: planta compacta, cotas, puertas y atajo
- `game/Assets/Scripts/BattlefieldView.Vega.cs`: iglesia, ayuntamiento y casa de labor
- `game/Assets/Scripts/Shapes.cs`, `BattlefieldView.cs`: apoyo de huellas, caminos, surcos y techos
- `game/Assets/Scripts/BattlefieldView.Scenario.cs`: escalones visuales y `PedestrianOnly`
- `src/Frente.Core/Scenario.cs`: `steps`, conservando pasarelas de Arén
- `tools/plano_vega.py` y `docs/img/vega_planta_revision8.png`: planta con nombres, cotas y recorridos
- `tests/Frente.Core.Tests/VegaRouteTests.cs`, `TerrainTests.cs`
- `docs/evidence/revision8-vega.md`, `SCENARIOS.md`

## Comprobaciones reales

- `dotnet test tests/Frente.Core.Tests --no-restore` → **152 superadas, 0 fallidas**; Arén conserva sus pasos
- `dotnet build tests/Unity.CompileCheck --no-restore` → **0 errores, 0 avisos**
- `dotnet run -c Release --project src/Frente.Headless -- game/Assets/StreamingAssets/Scenarios/pueblo_de_la_vega.scenario 57 6` → **6 batallas completas, 6–0**; 1,33 viajes completos y 0,67 regresos por partida
- Regresión de pasarelas detectada durante el bloque, corregida y cubierta por la batería completa.
- Sin capturas de Unity. No se ha ejecutado Play.

## Siguiente acción

Abrir `game/` en Unity 6000.3.23f1 y seguir el recorrido del informe: F7 para estructura aérea, F6 a pie desde era a Plaza, F8 iglesia, ayuntamiento, F10 patio y Huerta, y camión hasta `(94,128)`. Comparar estructura, techos y pendientes, sin presentar la planta editorial como captura. Después revisar con semillas fijas el aumento de atasco y el resultado 6–0 antes de ampliar otro tramo.
