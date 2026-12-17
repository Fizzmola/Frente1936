# Relevo

> Lo actualiza el gestor. Si difiere de Git, prevalece Git.

- **Tarea / estado:** F03-007 Hacer verificable la medición de la alfa 0.3 · HECHA
- **Último agente:** Codex (pc)
- **Rama:** `task/F03-007-hacer-verificable-la-medicion-de-la-alfa` · checkpoint anterior `2f4525cad150`
- **Última sincronización conocida:** pendiente (no comprobado)
- **Objetivo:** Asegurar que la primera medición de Windows respeta la resolución y el protocolo solicitados y que las ejecuciones incompletas se detectan.
- **Resumen:** La candidata muestra el número de versión del proyecto (0.3.0). La medición respeta resolución, cámara, calentamiento, duración y semilla; descarta ejecuciones inválidas y conserva su diagnóstico. Pruebas locales: 34/34 del núcleo, 8/8 de datos y benchmark, y compilación con firmas y ensamblados de Unity 6000.3.23f1. Siguiente paso: prueba interactiva según VALIDATION.md y build manual en Unity, después BENCHMARK.bat --caso batalla_64_player. Rendimiento y Play de la candidata pendientes.
- **Motivo del resultado:** —
- **Pendiente:** —
- **Limitaciones:** —
- **Bloqueos:** ninguno

## Archivos modificados

- `README.md`
- `benchmarks/run.py`
- `docs/BUILD.md`
- `docs/PERFORMANCE.md`
- `docs/VALIDATION.md`
- `game/Assets/Editor/BuildTool.cs`
- `game/Assets/Scripts/CameraRig.cs`
- `game/Assets/Scripts/FrameBenchmark.cs`
- `game/Assets/Scripts/GameSession.cs`
- `game/Assets/Scripts/Hud.cs`
- `game/Assets/Scripts/MainMenu.cs`
- `game/Assets/Scripts/PlayerInput.cs`
- `game/Assets/Scripts/Prefs.cs`
- `game/ProjectSettings/ProjectSettings.asset`
- `tests/benchmarks/test_benchmarks.py`

## Comprobaciones reales

- `{python} -m unittest discover -s tests/benchmarks` → 0
- `dotnet build tests/Unity.CompileCheck` → 0
- `dotnet test tests/Frente.Core.Tests` → 0

## Siguiente acción

Continuar con la siguiente tarea desbloqueada.

Siguiente tarea seleccionable: ninguna; revisar bloqueos
