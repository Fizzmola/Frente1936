# Estado

<!-- AUTO -->
- Actualizado: 2026-12-17T01:11:45+01:00
- Rama de trabajo: `task/F02-010-menos-dudas-con-el-mando-adaptable`
- Tarea: F02-010 · HECHA
- Hechas: F00-001, F00-A01, F00-A02, F00-A03, F00-A04, F00-A05, F00-A06, F00-A07, F00-A08, F00-005, F01-004, F02-001, F02-002, F02-003, F02-004, F00-002, F00-004, F00-003, F02-005, F02-006, F04-001, F02-007, F02-008, F02-009, F03-004, F02-010, F02-011, F00-A10
- Bloqueadas: F01-001
- Última sincronización conocida: pendiente (no comprobado)
<!-- /AUTO -->

## Realidad del proyecto

- La simulación en C# juega sola Conquista, Ofensiva y Asalto, con pruebas en .NET en Linux y Windows. Hay batallas completas medidas de 10, 32, 50 y 100 por bando.
- IA: el mando adapta su plan y guarda lo conquistado. La bola de nieve casi desaparece en mapas con profundidad y sigue en parte con sectores en paralelo: [AI_BASELINE.md](AI_BASELINE.md).
- Armas, clases, bandos y mapas son datos: [SCENARIOS.md](SCENARIOS.md).
- `game/` (alfa 0.2, commit dd75525): menú principal propio con batalla de fondo, partida personalizada (modo, mapa, bando, tamaño, escuadras, duración, refuerzos, dificultad, clase, función, semilla, preajustes, solo bots), pantalla de despliegue, configuración persistente con teclas reasignables, perfil con rangos e historial, soldados articulados con uniformes por bando, casas encaladas, ruinas, parapetos, arbolado, cielo procedural, HUD en tres niveles, pausa y resultados. Cuerpo a tierra y dificultad de la IA en el núcleo.
- La versión anterior abrió y funcionó en Unity 6000.3.23f1. La alfa 0.2 compila contra las firmas de Unity; en el editor, su primer Play falló al arrancar (estilos IMGUI fuera de `OnGUI`) y está corregido, **pendiente de volver a probar**.
- Pendiente marcado en el propio menú: Campo de entrenamiento guiado, medallas.
- Rendimiento del juego: sin medir. Simulación sola: ver [PERFORMANCE.md](PERFORMANCE.md).
- Unity no se compila en GitHub por las condiciones de su licencia gratuita: [ADR 0005](decisions/0005-unity-en-ci.md).
- Repositorio público por decisión del usuario: <https://github.com/Fizzmola/Frente1936>. La campaña estratégica está excluida.

## Bloqueos

| Bloqueo | Qué lo resuelve |
|---|---|
| Probar la alfa 0.2 y compilar el ejecutable (cierra F01-001) | El usuario pulsa Play y luego «Frente 1936 → Compilar para Windows» |
| Suscripciones de Claude y Codex, y relevo real | SETUP.bat en el PC |

## Siguiente

Probar la alfa 0.2 en Unity y corregir lo que salga; build de Windows y BENCHMARK. Después, F02-010 y equilibrio de Ofensiva.

## Alfa 0.3 (17-12-2026, en curso)

- La alfa 0.2 se probó en Unity y funciona (confirmado por el usuario).
- Hecho: armas con manos y animaciones, soldados articulados, escenario con más detalle y sonidos; F02-010 cerrada; campo de entrenamiento; medallas y estadísticas por clase; catálogo histórico (`data/history`, [HISTORICAL_RESEARCH.md](HISTORICAL_RESEARCH.md)).
- Pendiente de Unity: pulsar Play, revisar visualmente armas, brazos y posturas, compilar para Windows y medir 32 contra 32.