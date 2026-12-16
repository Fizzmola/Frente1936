# Frente 1936 · Análisis consolidado

16 de diciembre de 2026

## Qué construir primero

La prioridad es una batalla que empiece, dispute objetivos y termine con los dos bandos controlados por IA. El jugador entra en una escuadra de esa misma partida, puede asumir el control de otro miembro activo y tiene la opción de observar. Si la batalla se atasca al retirar al jugador, aumentar la cantidad de bots amplifica el problema.

El primer prototipo propuesto usa **20 combatientes en total** en un campo de pruebas. La primera versión jugable apunta a **32 contra 32** si Belchite, la IA y el rendimiento lo permiten. Conviene mantener una configuración de 10 contra 10 para probar el mapa con poca población. **500 contra 500 es un experimento opcional.** Cualquier requisito anterior de 1.000 combatientes debe actualizarse en el plan de arranque.

## Primera versión jugable

Un sector urbano reconocible de **Belchite en 1937**, con República y sublevados seleccionables, cámaras FPS/TPS, escuadras con bots, cambio de soldado, órdenes con confirmación, espectador, ajustes de partida y perfil local. La primera versión debe funcionar totalmente offline en Windows.

| Modo | Diseño inicial |
| --- | --- |
| **Conquista** | Tres sectores. El control territorial influye en los tickets. La partida termina por agotamiento o por reloj con reglas de desempate explícitas. |
| **Ofensiva** | Dos fases en un mismo mapa. El equipo atacante gana al completar la última. La defensa puede agotar el tiempo o los refuerzos del ataque. |
| **Asalto** | Variante corta de Ofensiva con una sola fase. Usa la misma implementación de reglas. |

Los perfiles guardan historial y contribuciones a objetivos. Rangos y reconocimientos pueden hacer visible el progreso manteniendo iguales las reglas de juego y el acceso al equipamiento. Vehículos, aviación, destrucción avanzada, editor y red doméstica quedan para fases posteriores.

## Qué tomar de otros juegos

| Referencia | Aplicación a Frente 1936 |
| --- | --- |
| **Running with Rifles** y **Ravenfield** | Batalla autónoma con IA y ajustes para jugarla en diferentes condiciones. |
| **Enlisted** | Cambio de control entre miembros activos de la escuadra conservando el estado del soldado. |
| **Battlefield 1** y **Tannenberg** | Objetivos claros al cambiar de fase y un frente que se entiende al mirar el mapa. |
| **Easy Red 2** y **Angels Fall First** | Escenarios reutilizables entre juego offline y cooperativo cuando llegue la red. |
| **Hell Let Loose**, **Foxhole** y **Arma Reforger** | Referencias para especializaciones, suministros y dirección de partidas en fases posteriores. |

## Qué comprobar antes de ampliar

1. **IA y reglas.** La propuesta es ejecutar 30 partidas con semillas distintas por cada modo principal, con cero humanos. Comprobar que terminan, que hay actividad en objetivos y que se registra el motivo del final. Detectar atascos, tickets negativos y soldados con doble controlador.
2. **Rendimiento.** Medir tiempos de cuadro, CPU, GPU, navegación, decisiones de IA y animación en el mismo escenario. Subir a 100 combatientes tras estabilizar el primer objetivo. Las cifras de otros juegos sirven para diseñar pruebas. El rendimiento de Belchite sigue pendiente de medición.
3. **Motor.** Unity es el primer candidato por la experiencia con C# y .NET. La elección sigue abierta. Comparar Unreal o Godot con una carga equivalente si las pruebas o el flujo de trabajo lo justifican.
4. **Belchite.** Empezar por un recorte jugable y clasificar cada elemento como documentado, inferido o adaptado para el juego. Usar cartografía, archivos y fotografías con sus fechas. Comprobar la licencia de cada recurso que se incorpore.
5. **Cooperativo.** Preparar desde el diseño una simulación local que pueda ejecutar un anfitrión. Tras validar el offline, pasar a LAN y después a un servidor doméstico. Probar el relevo por bots, las desconexiones y la reconexión antes de ampliar las sesiones.

## Qué pedir en el primer informe de Claude

- Estado comprobado de F00 y de la configuración en Windows, modelo de CPU y disponibilidad del repositorio.
- Qué se puede ejecutar ya, con una prueba reproducible y el resultado observado.
- Propuesta de motor y cómo compararlo en el campo de pruebas.
- Tareas para Conquista, Asalto/Ofensiva, relevo y Belchite, con dependencias y criterios de aceptación. Mantener la escala experimental fuera de los requisitos de entrega.

El trabajo anterior fue una investigación de diseño. La copia de arranque recoge el gestor de desarrollo y pruebas con CLI simuladas en Linux. El motor, la partida jugable y las mediciones en el PC del usuario siguen pendientes en el estado guardado.

## Documentos de respaldo

- [EXECUTIVE_SUMMARY.md](documentos/EXECUTIVE_SUMMARY.md) e [FEATURE_PROPOSALS.md](documentos/FEATURE_PROPOSALS.md). Resumen ejecutivo, alcance y tareas propuestas.
- [COMPETITOR_ANALYSIS.md](documentos/COMPETITOR_ANALYSIS.md) y [FEATURE_MATRIX.md](documentos/FEATURE_MATRIX.md). Análisis de 25 videojuegos y comparación de mecánicas.
- [AI_RESEARCH.md](documentos/AI_RESEARCH.md) y [GAME_MODES.md](documentos/GAME_MODES.md). IA, reglas y pruebas de partida.
- [PERFORMANCE_RESEARCH.md](documentos/PERFORMANCE_RESEARCH.md) e [HISTORICAL_RESOURCES.md](documentos/HISTORICAL_RESOURCES.md). Motores, rendimiento, fuentes históricas y mapa.
- [PLAYER_PROGRESSION.md](documentos/PLAYER_PROGRESSION.md) y [SELF_HOSTED_MULTIPLAYER.md](documentos/SELF_HOSTED_MULTIPLAYER.md). Perfil, estadísticas y multijugador doméstico.
