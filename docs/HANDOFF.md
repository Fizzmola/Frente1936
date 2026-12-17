# Relevo

> Lo actualiza el gestor. Si difiere de Git, prevalece Git.

- **Tarea / estado:** F03-023 Camión en Unity: subir, conducir y bajar · HECHA
- **Último agente:** sesión interactiva (remoto)
- **Rama:** `task/F03-023-camion-en-unity-subir-conducir-y-bajar` · checkpoint anterior `e25d66698ea7`
- **Última sincronización conocida:** pendiente (no comprobado)
- **Objetivo:** Camión low-poly procedimental de la época, ruedas que giran, cámara de conducción en tercera persona, teclas de subir/bajar y de conducción, avisos en el HUD, motor por código.
- **Resumen:** Camión procedimental de los años 30 (cabina, caja con o sin lona, ruedas que giran y viran, pintura por bando sin símbolos), pasajeros sentados; Act.Use reasignable (E) para subir/bajar; W/S acelerar/frenar, A/D girar (convención del núcleo comprobada); cámara de conducción 9 m detrás y 4 m arriba; avisos, velocímetro y ayuda en el HUD; camión propio en el minimapa; motor sintetizado y puerta. 82/82, Unity 0/0, 13/13. Visual, sonido y entrada pendientes en Unity.
- **Motivo del resultado:** —
- **Pendiente:** —
- **Limitaciones:** —
- **Bloqueos:** ninguno

## Archivos modificados

- `docs/VALIDATION.md`
- `game/Assets/Scripts/BattleAudio.cs`
- `game/Assets/Scripts/BattlefieldView.Trucks.cs`
- `game/Assets/Scripts/BattlefieldView.Trucks.cs.meta`
- `game/Assets/Scripts/BattlefieldView.cs`
- `game/Assets/Scripts/CameraRig.cs`
- `game/Assets/Scripts/Hud.cs`
- `game/Assets/Scripts/Look.cs`
- `game/Assets/Scripts/PlayerInput.cs`
- `game/Assets/Scripts/Prefs.cs`
- `tests/Unity.CompileCheck/UnityApi.cs`

## Comprobaciones reales

- `dotnet test tests/Frente.Core.Tests` → 0
- `dotnet build tests/Unity.CompileCheck` → 0
- `{python} -m unittest discover -s tests/benchmarks` → 0

## Siguiente acción

Continuar con la siguiente tarea desbloqueada.

Siguiente tarea seleccionable: F03-026 · perfil COMPLEJO
