# Relevo

> Lo actualiza el gestor. Si difiere de Git, prevalece Git.

- **Tarea / estado:** F03-011 Pueblo legible: calle principal, Plaza y puntos de cámara · HECHA
- **Último agente:** sesión interactiva (remoto)
- **Rama:** `task/F03-011-pueblo-legible-calle-principal-plaza-y-p` · checkpoint anterior `e623e323f5ce`
- **Última sincronización conocida:** pendiente (no comprobado)
- **Objetivo:** Que al entrar en village_32 se distingan el camino de tierra de la calle principal, las paredes encaladas y la zona de captura de la Plaza. Mejorar fachadas, suelo, luz y decoración sin cambiar rutas ni coberturas. Añadir puntos de cámara al escenario (orden 'camera') y dos en el Pueblo para comparar versiones.
- **Resumen:** Orden camera en escenarios (solo presentación, misma huella) y dos puntos en el Pueblo: F6 Calle y F7 Plaza (F5/F9 ya guardan y cargan). Camino por el eje de los sectores (norte-sur en el Pueblo), disco de captura con borde de piedra y cal, casas de la calle y la Plaza encaladas con zócalo, marcos, balcones, faroles, macetas y ropa tendida pegados a fachadas o en alto; sol más bajo y cálido. Sin cambios en muros, coberturas ni sectores. 46/46 del núcleo, compilación contra firmas de Unity, 13/13 de datos. Implementado por el subagente normal (Sonnet) y revisado. Todo lo visual queda pendiente en Unity: ruta en VALIDATION.md.
- **Motivo del resultado:** —
- **Pendiente:** —
- **Limitaciones:** —
- **Bloqueos:** ninguno

## Archivos modificados

- `docs/VALIDATION.md`
- `game/Assets/Scripts/BattlefieldView.cs`
- `game/Assets/Scripts/CameraRig.cs`
- `game/Assets/Scripts/Shapes.cs`
- `game/Assets/StreamingAssets/Scenarios/village_32.scenario`
- `src/Frente.Core/Scenario.cs`
- `tests/Frente.Core.Tests/ScenarioTests.cs`
- `tests/Unity.CompileCheck/UnityApi.cs`

## Comprobaciones reales

- `dotnet test tests/Frente.Core.Tests` → 0
- `dotnet build tests/Unity.CompileCheck` → 0
- `{python} -m unittest discover -s tests/benchmarks` → 0

## Siguiente acción

Continuar con la siguiente tarea desbloqueada.

Siguiente tarea seleccionable: F03-012 · perfil NORMAL
