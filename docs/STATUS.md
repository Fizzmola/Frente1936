# Estado

<!-- AUTO -->
- Actualizado: 2026-12-16T20:01:46+01:00
- Rama de trabajo: `task/F01-002-manejo-fps`
- Tarea: F04-001 · HECHA
- Hechas: F00-001, F00-A01, F00-A02, F00-A03, F00-A04, F00-A07, F00-A08, F00-005, F01-004, F02-001, F02-002, F02-003, F02-004, F00-002, F00-004, F00-003, F02-005, F02-006, F04-001
- Bloqueadas: F00-A05, F00-A06, F01-001
- Última sincronización conocida: GitHub, desde la sesión remota
<!-- /AUTO -->

## Realidad del proyecto

- La simulación en C# juega sola Conquista, Ofensiva y Asalto, hasta 32 contra 32, con pruebas en .NET en Linux y Windows. Guarda y carga batallas exactas y lee los mapas de archivos.
- Munición, recarga y apuntado funcionan igual para el jugador y la IA.
- `game/` es ya un FPS completo en código: menú con modos, primera y tercera persona, apuntado, retroceso, recarga, sonido propio, marcador, minimapa, guardado y medida de rendimiento. **No se ha abierto todavía en Unity**, así que tendrá fallos por corregir.
- IA: los asaltos son coordinados, pero en 32 contra 32 las batallas se deciden pronto. Medidas en [AI_BASELINE.md](AI_BASELINE.md).
- Rendimiento del juego: sin medir. Simulación sola: ver [PERFORMANCE.md](PERFORMANCE.md).
- Belchite: inventario de fuentes y requisitos en [BELCHITE.md](BELCHITE.md).
- Repositorio público por decisión del usuario: <https://github.com/Fizzmola/Frente1936>. La campaña estratégica está excluida.

## Bloqueos

| Bloqueo | Qué lo resuelve |
|---|---|
| Abrir, corregir y compilar el juego | Instalar Unity 6.3 LTS y ejecutar RESUME.bat F01-001 |
| Suscripciones de Claude y Codex, y relevo real | SETUP.bat en el PC |

## Siguiente

En el PC, F01-001. Sin Unity, F02-007 y F02-008.
