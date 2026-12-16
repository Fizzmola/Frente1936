# Estado

<!-- AUTO -->
- Actualizado: 2026-12-16T17:31:47+01:00
- Rama de trabajo: `task/F00-A09-repositorio-publico`
- Tarea: F02-004 · BLOQUEADA
- Hechas: F00-001, F00-A01, F00-A02, F00-A03, F00-A04, F00-A07, F00-A08, F00-005, F00-004
- Bloqueadas: F00-A05, F00-A06, F01-004, F02-003, F02-004, F01-001
- Última sincronización conocida: subido a GitHub el 2026-12-16 desde la sesión remota
<!-- /AUTO -->

## Realidad del proyecto

- Dos bandos de bots juegan solos una Conquista completa, 10 contra 10 y 32 contra 32, sin gráficos. Hay un visor cenital para verla e inspeccionar a cada bot.
- **Falta compilar y probar ese núcleo con .NET.** Se ha ejecutado traducido a Java; ver VALIDATION.md.
- No hay motor instalado, ni gráficos 3D, ni jugador, ni mediciones de rendimiento.
- Hardware indicado por el usuario y sin comprobar: RTX 4080, 32 GB de RAM y procesador AMD.
- El código está en <https://github.com/Fizzmola/Frente1936>, público por decisión del usuario.
- La campaña estratégica está excluida. El mod de HOI4 no se ha tocado.

## Bloqueos

| Bloqueo | Qué lo resuelve |
|---|---|
| PC sin conexión con la sesión remota | Ejecutar SETUP.bat en el PC |
| Motor | Instalar Unity según el ADR 0004 |

## Siguiente fase

Validar el núcleo con .NET, mejorar remontadas y escuadras (F02-005) y mostrar la batalla en Unity (F01-001, F03-001). Después, control del jugador (F03-002).
