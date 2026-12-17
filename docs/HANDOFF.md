# Relevo

> Lo actualiza el gestor. Si difiere de Git, prevalece Git.

- **Tarea / estado:** F03-030 Repaso de básicos del jugador: movimiento, posturas, apuntado, miras, recarga y sonido · HECHA
- **Último agente:** sesión interactiva (remoto)
- **Rama:** `task/F03-030-repaso-de-basicos-del-jugador-movimiento` · checkpoint anterior `dc101df38d40`
- **Última sincronización conocida:** pendiente (no comprobado)
- **Objetivo:** Revisar en el código de Unity y del núcleo el movimiento, las posturas, el apuntado, las miras, la recarga y su sonido; corregir incoherencias comprobables (velocidades, transiciones, avisos, sonido que falta) y dejar un recorrido corto para el editor.
- **Resumen:** Repaso de básicos (subagente normal): la pulsación de recargar ya no se pierde si el arma aún cicla tras disparar; la ayuda solo dice «corriendo» por encima de 3,5 m/s; la mira se atenúa mientras recarga; los pasos propios suenan más bajos agachado y tumbado. Alturas de cámara, bloqueo de apuntar y avisos revisados sin cambios. Compila contra Unity y 90/90 pruebas. Ver STATUS punto 14.
- **Motivo del resultado:** —
- **Pendiente:** —
- **Limitaciones:** —
- **Bloqueos:** ninguno

## Archivos modificados

- `docs/VALIDATION.md`
- `game/Assets/Scripts/BattleAudio.cs`
- `game/Assets/Scripts/Hud.cs`
- `game/Assets/Scripts/PlayerInput.cs`

## Comprobaciones reales

- `dotnet test tests/Frente.Core.Tests` → 0
- `dotnet build tests/Unity.CompileCheck` → 0
- `{python} -m unittest discover -s tests/benchmarks` → 0

## Siguiente acción

Continuar con la siguiente tarea desbloqueada.

Siguiente tarea seleccionable: F03-031 · perfil COMPLEJO
