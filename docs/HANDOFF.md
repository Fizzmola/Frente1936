# Relevo

> Lo actualiza el gestor. Si difiere de Git, prevalece Git.

- **Tarea / estado:** F03-031 Mapa grande con planta común, leyenda y órdenes de jefe sobre sectores · HECHA
- **Último agente:** sesión interactiva (remoto)
- **Rama:** `task/F03-031-mapa-grande-con-planta-comun-leyenda-y-o` · checkpoint anterior `bc4a54d0f76f`
- **Última sincronización conocida:** pendiente (no comprobado)
- **Objetivo:** Mapa grande durante la partida con tecla reasignable distinta de M (despliegue): escuadra propia, sector disputado, orden activa, camiones y pasos abiertos o cerrados; el jefe elige un sector en el mapa y da la orden existente. Minimapa, despliegue y mapa grande comparten planta y leyenda.
- **Resumen:** Mapa táctico (J, reasignable) con planta y leyenda comunes al minimapa, despliegue y mapa grande; el jefe ordena pulsando un sector con el mismo OrderSquad; TacticalPicture en el núcleo con 4 pruebas; corregido el color invertido de la barra de captura. CompileCheck 0/0, 94/94 pruebas.
- **Motivo del resultado:** —
- **Pendiente:** —
- **Limitaciones:** —
- **Bloqueos:** ninguno

## Archivos modificados

- `docs/VALIDATION.md`
- `game/Assets/Scripts/CameraRig.cs`
- `game/Assets/Scripts/Hud.Plan.cs`
- `game/Assets/Scripts/Hud.Plan.cs.meta`
- `game/Assets/Scripts/Hud.cs`
- `game/Assets/Scripts/PlayerInput.cs`
- `game/Assets/Scripts/Prefs.cs`
- `src/Frente.Core/Simulation.Transport.cs.meta`
- `src/Frente.Core/TacticalPicture.cs`
- `src/Frente.Core/TacticalPicture.cs.meta`
- `src/Frente.Core/Vehicle.cs.meta`
- `tests/Frente.Core.Tests/TacticalPictureTests.cs`

## Comprobaciones reales

- `dotnet test tests/Frente.Core.Tests` → 0
- `dotnet build tests/Unity.CompileCheck` → 0
- `{python} -m unittest discover -s tests/benchmarks` → 0

## Siguiente acción

Continuar con la siguiente tarea desbloqueada.

Siguiente tarea seleccionable: F03-028 · perfil COMPLEJO
