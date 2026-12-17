# Relevo

> Lo actualiza el gestor. Si difiere de Git, prevalece Git.

- **Tarea / estado:** F03-025 Belchite en Unity: ruinas, iglesia y puntos de cámara · HECHA
- **Último agente:** Codex (pc)
- **Rama:** `task/F03-025-belchite-en-unity-ruinas-iglesia-y-punto` · checkpoint anterior `699895f41234`
- **Última sincronización conocida:** pendiente (no comprobado)
- **Objetivo:** Aspecto de ruina para el escenario provisional: muros con remate roto, escombros, iglesia con torre, sin tejados en lo derruido, cámaras F6/F7.
- **Resumen:** Belchite provisional: iglesia con campanario en su huella, calle de muros desmochados, escombros bajos y dos cajas CC0 de Kenney con la paleta original. Cámaras F6 Plaza, F7 Patio y F8 Ruinas. Verificada licencia del ZIP y geometría/UV/normales/caras/paleta. 12 partidas conservan huellas y métricas de 56a169e. CompileCheck 0/0. Pendiente comprobar importación y presentación en Play de Unity. Camión sigue en 4d5890f y relevo original enlazado desde STATUS.
- **Motivo del resultado:** —
- **Pendiente:** —
- **Limitaciones:** —
- **Bloqueos:** ninguno

## Archivos modificados

- `docs/ASSET_LICENSES.md`
- `docs/BELCHITE.md`
- `docs/VALIDATION.md`
- `game/Assets/Resources.meta`
- `game/Assets/Resources/Belchite.meta`
- `game/Assets/Resources/Belchite/KenneyBox.obj`
- `game/Assets/Resources/Belchite/KenneyBox.obj.meta`
- `game/Assets/Resources/Belchite/KenneySurvivalPalette.png`
- `game/Assets/Resources/Belchite/KenneySurvivalPalette.png.meta`
- `game/Assets/Scripts/BattlefieldView.cs`
- `game/Assets/StreamingAssets/Scenarios/belchite_plaza.scenario`
- `tests/Unity.CompileCheck/UnityApi.cs`

## Comprobaciones reales

- `dotnet test tests/Frente.Core.Tests` → 0
- `dotnet build tests/Unity.CompileCheck` → 0
- `{python} -m unittest discover -s tests/benchmarks` → 0

## Siguiente acción

Continuar con la siguiente tarea desbloqueada.

Siguiente tarea seleccionable: F03-022 · perfil CRITICO
