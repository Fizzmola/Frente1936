# Estado

<!-- AUTO -->
- Actualizado: 2026-12-17T09:34:31+01:00
- Rama de trabajo: `task/F03-008-heridas-y-vendaje`
- Tarea: F03-008 · HECHA
- Hechas: F00-001, F00-A01, F00-A02, F00-A03, F00-A04, F00-A05, F00-A06, F00-A07, F00-A08, F00-005, F01-004, F02-001, F02-002, F02-003, F02-004, F00-002, F00-004, F00-003, F02-005, F02-006, F04-001, F02-007, F02-008, F02-009, F03-004, F02-010, F02-011, F00-A10, F03-005, F03-006, F03-007, F02-012, F02-013, F03-008
- Bloqueadas: F01-001
- Última sincronización conocida: pendiente (no comprobado)
<!-- /AUTO -->

## Realidad del proyecto

- La simulación en C# juega sola Conquista, Ofensiva y Asalto, con pruebas en .NET en Linux y Windows. Hay batallas completas medidas de 10, 32, 50 y 100 por bando.
- IA: el mando adapta su plan y guarda lo conquistado. La bola de nieve casi desaparece en mapas con profundidad y sigue en parte con sectores en paralelo: [AI_BASELINE.md](AI_BASELINE.md).
- Armas, clases, bandos y mapas son datos: [SCENARIOS.md](SCENARIOS.md).
- `game/` (alfa 0.2, commit dd75525): menú principal propio con batalla de fondo, partida personalizada (modo, mapa, bando, tamaño, escuadras, duración, refuerzos, dificultad, clase, función, semilla, preajustes, solo bots), pantalla de despliegue, configuración persistente con teclas reasignables, perfil con rangos e historial, soldados articulados con uniformes por bando, casas encaladas, ruinas, parapetos, arbolado, cielo procedural, HUD en tres niveles, pausa y resultados. Cuerpo a tierra y dificultad de la IA en el núcleo.
- La alfa 0.2 funcionó en Unity 6000.3.23f1, según confirmó el usuario. La versión 0.3 incorpora el campo de entrenamiento guiado y las medallas.
- Rendimiento del juego: sin medir. Simulación sola: ver [PERFORMANCE.md](PERFORMANCE.md).
- Unity no se compila en GitHub por las condiciones de su licencia gratuita: [ADR 0005](decisions/0005-unity-en-ci.md).
- Repositorio público por decisión del usuario: <https://github.com/Fizzmola/Frente1936>. La campaña estratégica está excluida.

## Bloqueos

| Bloqueo | Qué lo resuelve |
|---|---|
| Prueba interactiva de la candidata 0.3, ejecutable y rendimiento | Unity 6000.3.23f1, menú de build y caso `batalla_64_player`, según [VALIDATION.md](VALIDATION.md) |

## Siguiente

Comprobar el campo de tiro y Conquista 32 contra 32 en Unity 6000.3.23f1, compilar el ejecutable desde el menú y ejecutar `BENCHMARK.bat --caso batalla_64_player`. Registrar el resultado antes de cerrar F01-001 y retomar F03-001.

## Alfa 0.3 (17-12-2026, en curso)

- Hecho: armas con manos y animaciones, soldados articulados, escenario con más detalle y sonidos, medallas y estadísticas por clase, y catálogo histórico (`data/history`, [HISTORICAL_RESEARCH.md](HISTORICAL_RESEARCH.md)).
- F02-010 ya estaba implementada en `7f31672`. La repetición de 100 partidas confirmó 17,11 cambios por bot y minuto y un 84 % de acierto del líder a mitad de partida. La cola refleja el cierre.
- F03-005 usa la tipografía de la interfaz de Unity y añade dianas 3D originales, órdenes de práctica desde el despliegue y un instructor que reinicia los ejercicios al cargar o iniciar otra sesión. Revisión interactiva pendiente.
- F03-006 comprobó la hoja 0440 y dejó un plan de contraste de fuentes para Belchite. El recorte y la fecha jugable siguen por decidir. [Preparación de Belchite](BELCHITE.md)
- F03-007 prepara la build como 0.3.0 y comprueba que las mediciones de Windows coincidan con el protocolo solicitado. El proceso de build y la primera medición de GPU siguen pendientes. [Protocolo de rendimiento](PERFORMANCE.md)
- F02-013 reduce la exposición de la IA en las calles de Pueblo. Las mediciones y sus límites están en [AI_BASELINE.md](AI_BASELINE.md).
- F03-008 añade el vendaje para jugador e IA, con una tecla reasignable y una barra en el HUD. Los reclutas empiezan heridos en el campo de entrenamiento para practicarlo. La validación interactiva sigue pendiente.
