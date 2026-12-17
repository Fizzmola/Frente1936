# Relevo

> Lo actualiza el gestor. Si difiere de Git, prevalece Git.

- **Tarea / estado:** F03-024 Sector provisional de Belchite: plaza, calle en ruinas y patios · HECHA
- **Último agente:** Codex (pc)
- **Rama:** `task/F03-024-sector-provisional-de-belchite-plaza-cal` · checkpoint anterior `b2894d21d041`
- **Última sincronización conocida:** pendiente (no comprobado)
- **Objetivo:** Escenario jugable de Conquista con una plaza reconocible presidida por una iglesia, una calle en ruinas (muros rotos y escombros) y una ruta por patios e interiores (casas huecas). Geometría provisional, nivel de confianza C, marcada como no reconstrucción; el recorte y la fecha siguen siendo decisión del usuario.
- **Resumen:** Belchite provisional de confianza C, Conquista 32 contra 32, plaza, calle en ruinas y paso por patio e interior. 73/73 núcleo y CompileCheck sin avisos. Headless semillas 1–200: Belchite 99–101 y 3,32 % de atasco; Pueblo 104–96 y 3,46 %. Pase visual pendiente, con cámaras F6/F7. Candidatos CC0 revisados en BELCHITE.md, pendientes de importación. Camión preservado en 4d5890f y relevo original enlazado desde STATUS.
- **Motivo del resultado:** —
- **Pendiente:** —
- **Limitaciones:** —
- **Bloqueos:** ninguno

## Archivos modificados

- `docs/AI_BASELINE.md`
- `docs/BELCHITE.md`
- `docs/SCENARIOS.md`
- `game/Assets/StreamingAssets/Scenarios/belchite_plaza.scenario`
- `game/Assets/StreamingAssets/Scenarios/belchite_plaza.scenario.meta`
- `tests/Frente.Core.Tests/ScenarioTests.cs`

## Comprobaciones reales

- `dotnet test tests/Frente.Core.Tests` → 0
- `dotnet build tests/Unity.CompileCheck` → 0
- `{python} -m unittest discover -s tests/benchmarks` → 0

## Siguiente acción

Continuar con la siguiente tarea desbloqueada.

Siguiente tarea seleccionable: F03-022 · perfil CRITICO
