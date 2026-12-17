# Estado

<!-- AUTO -->
- Actualizado: 2026-12-17T10:32:42+00:00
- Rama de trabajo: `task/F03-016-granada-jugable-modelo-sonido-y-lanzamie`
- Tarea: F03-016 · HECHA
- Hechas: F00-001, F00-A01, F00-A02, F00-A03, F00-A04, F00-A05, F00-A06, F00-A07, F00-A08, F00-005, F01-004, F02-001, F02-002, F02-003, F02-004, F00-002, F00-004, F00-003, F02-005, F02-006, F04-001, F02-007, F02-008, F02-009, F03-004, F02-010, F02-011, F00-A10, F03-005, F03-006, F03-007, F02-012, F02-013, F03-008, F03-009, F03-010, F00-A11, F00-A12, F03-011, F03-012, F03-013, F03-014, F03-015, F03-016
- Bloqueadas: F01-001
- Última sincronización conocida: pendiente (no comprobado)
<!-- /AUTO -->

## Alfa 0.3.0

- **Jugabilidad y presentación.** Entrenamiento con dianas 3D, instructor y vendaje. El despliegue y la reaparición usan las preferencias de función, escuadra y clase. En batalla hay armas con manos y animaciones, soldados articulados, trincheras visuales y adoquines. El perfil recoge medallas y estadísticas por clase.
- **IA.** Conquista, Ofensiva y Asalto se ejecutan sin gráficos. F02-010 reduce las dudas, F02-012 coordina los avances y F02-013 reduce la exposición en las calles de Pueblo. Las variantes, los resultados y el efecto del vendaje sobre el equilibrio están en [AI_BASELINE.md](AI_BASELINE.md).
- **Belchite.** El catálogo histórico y el contraste de fuentes están preparados. El recorte y la fecha jugable siguen por decidir. [Preparación de Belchite](BELCHITE.md) · [Catálogo histórico](HISTORICAL_RESEARCH.md)

## Validación de la candidata

| Comprobación | Estado |
|---|---|
| Pruebas automáticas y compilación contra las firmas de Unity | Pasadas. Ver [VALIDATION.md](VALIDATION.md) |
| Play en Unity 6000.3.23f1 | El registro acredita un arranque en `b3c2325`. El recorrido completo sobre el `develop` actual queda pendiente |
| Ejecutable de Windows | Pendiente. Es el requisito abierto de F01-001 |
| Rendimiento del juego en el PC | Pendiente. El benchmark de simulación se recoge aparte en [PERFORMANCE.md](PERFORMANCE.md) |
| Miras FPS del PR #2 | Pendientes de capturas comparadas en Unity. El parche sigue en borrador |

## Siguiente prueba

En Unity 6000.3.23f1, abrir `game/` desde una copia actualizada de `develop` y completar [el recorrido de prueba](VALIDATION.md#recorrido-de-prueba-en-unity). Si funciona, generar el ejecutable desde **Frente 1936 → Compilar para Windows** y ejecutar `BENCHMARK.bat --caso batalla_64_player`. Registrar el commit, la build y el resultado para cerrar F01-001 y retomar F03-001.
