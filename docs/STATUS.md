# Estado

<!-- AUTO -->
- Actualizado: 2026-12-16T23:08:43+01:00
- Rama de trabajo: `develop`
- Tarea: F00-A05 · BLOQUEADA
- Hechas: F00-001, F00-A01, F00-A02, F00-A03, F00-A04, F00-A07, F00-A08, F00-005, F01-004, F02-001, F02-002, F02-003, F02-004, F00-002, F00-004, F00-003, F02-005, F02-006, F04-001, F02-007, F02-008, F02-009, F03-004, F02-011, F00-A10
- Bloqueadas: F00-A05, F00-A06, F01-001
- Última sincronización conocida: NO sincronizado: git -c: error: src refspec refs/heads/main does not match any
error: failed to push some refs to 'https://github.com/Fizzmola/Frente1936.git'
<!-- /AUTO -->

## Realidad del proyecto

- La simulación en C# juega sola Conquista, Ofensiva y Asalto, con pruebas en .NET en Linux y Windows. Hay batallas completas medidas de 10, 32, 50 y 100 por bando.
- IA: el mando adapta su plan y guarda lo conquistado. La bola de nieve casi desaparece en mapas con profundidad y sigue en parte con sectores en paralelo: [AI_BASELINE.md](AI_BASELINE.md).
- Armas, clases, bandos y mapas son datos: [SCENARIOS.md](SCENARIOS.md).
- `game/` tiene menú de configuración, despliegue, órdenes a la escuadra, primera y tercera persona, espectador con cámara automática, guardado y medida. **No se ha abierto todavía en Unity**, así que tendrá fallos por corregir.
- Rendimiento del juego: sin medir. Simulación sola: ver [PERFORMANCE.md](PERFORMANCE.md).
- Unity no se compila en GitHub por las condiciones de su licencia gratuita: [ADR 0005](decisions/0005-unity-en-ci.md).
- Repositorio público por decisión del usuario: <https://github.com/Fizzmola/Frente1936>. La campaña estratégica está excluida.

## Bloqueos

| Bloqueo | Qué lo resuelve |
|---|---|
| Abrir, corregir y compilar el juego | El usuario instala Unity 6.3 LTS, abre `game/` y pasa los errores |
| Suscripciones de Claude y Codex, y relevo real | SETUP.bat en el PC |

## Siguiente

En el PC, F01-001. Sin Unity, F02-010.
