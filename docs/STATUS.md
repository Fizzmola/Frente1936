# Estado

<!-- AUTO -->
- Actualizado: 2026-12-16T18:42:18+01:00
- Rama de trabajo: `task/F01-001-unity`
- Tarea: F02-005 · HECHA
- Hechas: F00-001, F00-A01, F00-A02, F00-A03, F00-A04, F00-A07, F00-A08, F00-005, F01-004, F02-003, F02-004, F00-004, F02-005
- Bloqueadas: F00-A05, F00-A06, F01-001
- Última sincronización conocida: GitHub, desde la sesión remota
<!-- /AUTO -->

## Realidad del proyecto

- La simulación en C# compila y pasa sus pruebas con .NET en Linux y Windows. Dos bandos de bots completan Conquista, 10 contra 10 y 32 contra 32.
- La IA decide con más continuidad, tiene moral y fatiga, y coordina contraataques. En 32 contra 32 aún hay pocas remontadas: [AI_BASELINE.md](AI_BASELINE.md).
- `game/` contiene un proyecto de Unity con la batalla en 3D, cámara libre, primera y tercera persona, control, cambio de soldado, menú e interfaz. **No se ha abierto todavía en Unity.**
- `tools/battle_viewer/3d.html` muestra en 3D batallas grabadas del núcleo; `index.html` es el mapa de diagnóstico.
- No hay mediciones de rendimiento. Hardware indicado y sin comprobar: RTX 4080, 32 GB de RAM y procesador AMD.
- Repositorio público por decisión del usuario: <https://github.com/Fizzmola/Frente1936>. La campaña estratégica está excluida.

## Bloqueos

| Bloqueo | Qué lo resuelve |
|---|---|
| Abrir y compilar el juego | Instalar Unity 6.3 LTS y ejecutar RESUME.bat F01-001 |
| Suscripciones de Claude y Codex, y relevo real | SETUP.bat en el PC |

## Siguiente

F02-006 (remontadas en 32 contra 32) no depende de Unity. F01-001 y F03 sí. Asalto (F04-001) espera a la primera batalla jugable.
