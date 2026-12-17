# Relevo

> Lo actualiza el gestor. Si difiere de Git, prevalece Git.

- **Tarea / estado:** F03-012 Sprint, postura y apuntado con ayuda visible · HECHA
- **Último agente:** sesión interactiva (remoto)
- **Rama:** `task/F03-012-sprint-postura-y-apuntado-con-ayuda-visi` · checkpoint anterior `0482b508c23f`
- **Última sincronización conocida:** pendiente (no comprobado)
- **Objetivo:** Revisar cómo se sienten el sprint, el cambio de postura y el apuntado en primera y tercera persona y dejar los controles visibles en pantalla, con las teclas asignadas reales.
- **Resumen:** Altura de ojos, FOV y seguimiento con suavizado independiente de los fotogramas; no se apunta recargando, como en el núcleo; balanceo solo en primera persona, mayor al correr, casi nulo apuntando y ninguno tumbado; jadeo leve sin aliento. Ayuda de controles con teclas reales (Keys.Name), postura y estados; F2 la reduce u oculta según el modo de HUD. Sin cambios en la simulación. 46/46 del núcleo, compilación contra firmas de Unity, 13/13 de datos. Implementado por el subagente normal (Sonnet) y revisado. Pendiente en Unity: ruta en VALIDATION.md.
- **Motivo del resultado:** —
- **Pendiente:** —
- **Limitaciones:** —
- **Bloqueos:** ninguno

## Archivos modificados

- `docs/VALIDATION.md`
- `game/Assets/Scripts/CameraRig.cs`
- `game/Assets/Scripts/Hud.cs`

## Comprobaciones reales

- `dotnet test tests/Frente.Core.Tests` → 0
- `dotnet build tests/Unity.CompileCheck` → 0
- `{python} -m unittest discover -s tests/benchmarks` → 0

## Siguiente acción

Continuar con la siguiente tarea desbloqueada.

Siguiente tarea seleccionable: F03-013 · perfil CRITICO
