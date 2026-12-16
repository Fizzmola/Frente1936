# Frente 1936 · Matriz comparativa y prioridades

Consulta de referencias: 16 de diciembre de 2026. La tabla resume características verificadas documentalmente. **✓** indica evidencia directa. **~** indica caso limitado a un modo, entrenamiento, administración o evidencia parcial. **·** indica que esta revisión no atribuye la función. Las fuentes y matices de cada juego están en [COMPETITOR_ANALYSIS.md](COMPETITOR_ANALYSIS.md).

| Juego | Solo local o bots | Escuadra/órdenes a IA | Sectores o fases | Editor / director / servidor configurable | Logística / funciones de apoyo | Rasgo aprovechable |
|---|---|---|---|---|---|---|
| Easy Red 2 | ✓ | ✓ | ✓ | ✓ | ~ | Misiones y autoría compartidas |
| Ravenfield | ✓ | ~ | ✓ | ✓ | · | Sandbox de IA |
| Hell Let Loose | · | · | ✓ | ~ | ✓ | Sectores legibles |
| BattleBit | · | · | ✓ | ~ | ~ | Legibilidad de mucha gente |
| Enlisted | ~ | ✓ | ✓ | ✓ | ~ | Relevo en escuadra |
| Running with Rifles | ✓ | ~ | ✓ | ~ | ~ | Jugador integrado en una batalla activa |
| Angels Fall First | ✓ | ~ | ✓ | ✓ | ~ | Objetivos offline y online |
| Battle Cry of Freedom | ~ | ✓ | ✓ | ✓ | ~ | Órdenes de grupo y modos con IA |
| Arma Reforger | ~ | ~ | ✓ | ✓ | ✓ | Director en tiempo real |
| Foxhole | · | · | ✓ | · | ✓ | Logística con resultado visible |
| Total Conflict: Resistance | ✓ | ✓ | ~ | ~ | ✓ | Vista de grupo y de soldado |
| Battlefield 1 | ~ | · | ✓ | ~ | ~ | Transición por fases |
| Tannenberg | ✓ | · | ✓ | ~ | ~ | Grafo de sectores |
| Isonzo | ✓ | · | ✓ | ~ | ~ | Ofensiva guiada por terreno |
| Squad 44 | · | · | ✓ | ~ | ✓ | Logística por rol |
| Rising Storm 2 | · | · | ✓ | ~ | ~ | Asimetría por fecha |
| Red Orchestra 2 | ~ | · | ✓ | ~ | ~ | Entrenamiento y control territorial |
| Verdun | ✓ | · | ✓ | ~ | ~ | Bots privados configurables |
| Day of Infamy | ✓ | · | ✓ | ~ | ~ | Modos reutilizados en práctica |
| Insurgency: Sandstorm | ~ | · | ✓ | ✓ | ~ | Cooperativo por objetivos |
| Battlefield 1942 | ✓ | · | ✓ | ~ | ~ | Conquista con vehículos |
| Battlefield 2 | ✓ | · | ✓ | ✓ | ~ | LAN cooperativa con bots |
| Battlefield 2042 Portal | ~ | · | ✓ | ✓ | ~ | IA fija frente a relleno de plazas |
| Mount & Blade II: Bannerlord | ✓ | ✓ | ~ | ~ | · | Benchmark de carga repetible |
| Arma 3 | ✓ | ✓ | ~ | ✓ | ✓ | Misiones y autoridad de IA |

## Decisión por capacidad

**V / C / R** significan valor, complejidad e impacto probable en rendimiento de ejecución. A = alto, M = medio, B = bajo. R refleja presión potencial en el peor caso y queda pendiente de medición. Los hitos de esta investigación son propuestas y se alinean con las puertas F00–F13 del plan de Claude.

| Capacidad | V/C/R | Dependencia principal | Prioridad | Puerta propuesta |
|---|---|---|---|---|
| Simulación y fin de partida autónomo | A/M/M | Reloj, entidades y estado | P0 | F02 |
| Navegación y recuperación de atasco | A/A/A | Geometría de prueba y métricas | P0 | F02 |
| Control FPS/TPS y entrada unificada | A/M/M | Estado e identificadores | P0 | F03 |
| Conquista con tickets y reloj | A/M/B | Objetivos y refuerzo | P0 | F02–F03 |
| Sandbox básico y espectador | A/M/B | Datos de escenario y cámara | P0 | F03 |
| Órdenes simples y relevo de escuadra | A/A/M | Entrada unificada, objetivos | P0–P1 | F03–F04 |
| Ofensiva y Asalto como variante corta | A/M/M | Objetivos por fase y rutas | P1 | F04–F05 |
| Belchite compacto | A/A/A | Fuentes, arte, navegación, cámara | P1 | F05–F06 |
| Segunda fuente de decisión por escuadra | A/M/M | Telemetría y órdenes | P1 | F04 |
| Sonido espacial, minimapa y reportes | A/M/M | Eventos y presentación | P1 | F04–F06 |
| Perfil, historial local y ayuda contextual | M/M/B | Resultado validado y persistencia | P1 | F04–F06 |
| Sanidad accesible y suministros simples | M/M/M | Roles y eventos | P2 | F08 |
| Transporte y primeros puestos de tripulación | A/A/A | Asientos, navegación y entidad compartida | P2 | F07 |
| Blindado, construcción y destrucción modular | A/A/A | Transporte, actualización local de ruta | P2 | F07–F08 |
| Meteo visual, fatiga y moral ampliada | M/M/M | Arte, presets, telemetría de IA | P2 | F08–F09 |
| Frente dinámico y operaciones históricas | A/A/M | Modos, mapa y fuentes | P2 | F06–F10 |
| Guardado, editor, repeticiones y mods de datos | A/A/M | Esquemas, versiones, snapshots | P2 | F10–F11 |
| LAN, dedicado, reemplazo de bots y reconexión | A/A/A | Autoridad, relevancia y persistencia | P2 | F12 |
| Voz y hosting privado por Internet | M/A/A | Red estable, identidad y permisos | P2 | F12 |
| Aviación pilotable y artillería como sistema de juego | M/A/A | Controles, tripulación, audio, perf. | P3 | F09 tras validar vehículos |
| Director de batalla, cámaras de cine | M/A/M | Editor de datos, roles, registro | P3 | F10–F12 |
| 200–1.000 agentes | M/A/A | Partida representativa validada | P3 | Escalado experimental |
| Economía nacional, micropagos y ventajas por nivel | B/A/A | Contrarias al alcance y al diseño | Descartada | Fuera de los hitos |

P0 protege el bucle jugable y las herramientas para comprobarlo. P1 completa la primera versión que merece jugarse. P2 y P3 son propuestas sujetas a una puerta de aceptación previa. Si el mapa urbano rompe la IA o degrada los tiempos de cuadro, mejorar rutas y presentación antes de elevar el número de soldados.
