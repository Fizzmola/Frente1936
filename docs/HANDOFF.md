# Relevo

> Lo actualiza el gestor. Si difiere de Git, prevalece Git.

- **Tarea / estado:** F03-016 Granada jugable: modelo, sonido y lanzamiento · HECHA
- **Último agente:** sesión interactiva (remoto)
- **Rama:** `task/F03-016-granada-jugable-modelo-sonido-y-lanzamie` · checkpoint anterior `3cf8d6b13a1c`
- **Última sincronización conocida:** pendiente (no comprobado)
- **Objetivo:** Modelo procedimental de granada en la mano y en vuelo, animación de lanzamiento, mecha, explosión con polvo y sonido generado, y tecla propia.
- **Resumen:** Granada jugable: tecla G (reasignable), distancia por inclinación de cámara (8 m al frente, 30 m a +35°, 5 m mirando abajo), marcador de caída con recorte por muro, contador y ayuda solo para Asalto; modelo procedimental, arco parabólico y reposo con humo de mecha; gesto de lanzar en tercera y primera persona; destello, polvo, escombros y sacudida de cámara; explosión y espoleta generadas por código. 59/59 del núcleo, compilación Unity, 13/13 de datos. Implementado por el subagente normal (Sonnet) y revisado. Todo lo visual y sonoro, pendiente en Unity: ruta en VALIDATION.md.
- **Motivo del resultado:** —
- **Pendiente:** —
- **Limitaciones:** —
- **Bloqueos:** ninguno

## Archivos modificados

- `docs/VALIDATION.md`
- `game/Assets/Scripts/BattleAudio.cs`
- `game/Assets/Scripts/BattlefieldView.cs`
- `game/Assets/Scripts/CameraRig.cs`
- `game/Assets/Scripts/HeldWeapon.cs`
- `game/Assets/Scripts/Hud.cs`
- `game/Assets/Scripts/PlayerInput.cs`
- `game/Assets/Scripts/Prefs.cs`

## Comprobaciones reales

- `dotnet test tests/Frente.Core.Tests` → 0
- `dotnet build tests/Unity.CompileCheck` → 0
- `{python} -m unittest discover -s tests/benchmarks` → 0

## Siguiente acción

Continuar con la siguiente tarea desbloqueada.

Siguiente tarea seleccionable: ninguna; revisar bloqueos
