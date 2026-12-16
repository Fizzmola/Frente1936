# Frente 1936 · Catálogo, primera versión y backlog de investigación

Fecha: 16 de diciembre de 2026. Identificadores provisionales de propuesta. El backlog de Claude conserva sus propios identificadores. Cada tarea se podría mapear a una puerta F00–F13 al revisar el resultado.

## Propuestas de jugabilidad e inmersión

| Prioridad | Sistemas / ideas | Decisión concreta |
|---|---|---|
| P0 | **Batalla que termina sola**, Conquista, reloj, refuerzos, selección de ambos bandos, presets, FPS/TPS, espectador, compilación Windows y métricas | El humano usa una plaza de la misma simulación. Los bots mantienen y disputan sectores. Veinte combatientes son la primera prueba funcional. |
| P0 | **Sello de la partida**, depuración local y semilla compartible | Identificador con versión de build, escenario, preset y semilla. Un botón copia la configuración de un caso interesante. Un informe de error reproduce sus entradas cuando sea posible. |
| P1 | **Relevo de escuadra**, orden con acuse, perfil y resumen | Cambiar entre miembros activos con confirmación y motivo de fallo. La cámara conserva contexto. El mapa muestra avance de objetivos, derrumbes y participación por escuadras. |
| P1 | **Conquista y Ofensiva** con variante Asalto. Belchite y primera atmósfera | Un sector urbano reconocible por su geometría y sonido, estética low-poly de proporciones humanas, siluetas y animaciones de juego diferenciadas. Mostrar qué se disputa y por qué. |
| P1 | Movimiento/animación accesibles, audio y HUD | Reasignación, subtítulos, controles de volumen y FOV según cámara, ayudas de objetivos, interpolación de movimiento y feedback direccional. En primer persona priorizar legibilidad. En tercera, reglas de cámara restrictivas si pudiera producir información no disponible en PvP. |
| P1 | **Cuaderno del escenario** | Mapa histórico accesible antes y después de jugar, con edificios documentados y notas de incertidumbre. El usuario puede comparar fechas sin cambiar las reglas durante la partida. |
| P2 | Sanidad y fatiga legibles, moral recuperable y especialistas | Una acción breve de ayuda de juego, reservable por bot o humano, sin simular procedimientos médicos. Fatiga y moral modifican estados visibles con recuperación. Probar habilidades bajo el mismo preset. |
| P2 | Construcción por módulos, daño persistente en la batalla e interacción de edificios | Puertas y piezas de entorno con estados preparados, colisión, navegación y audio sincronizados. Los cambios persisten en un snapshot de partida. Evitar crear una malla reconstruida para todo el mapa por cada evento. |
| P2 | Transporte, tripulaciones, un blindado y física accesible | Primero un transporte con conductor y pasajeros. Un piloto de blindado usa puestos y daño abstracto por componentes. Modelos, equipamiento y variantes tienen registro por fecha. |
| P2 | Logística y **puesto de suministros** | Pequeña entrega local con efecto acotado y visible. Roles de IA pueden asumir tareas vacantes. Se valida su beneficio antes de añadir nuevas categorías de carga. |
| P2 | Frente dinámico, operaciones fechadas y asimetría | Ajustes independientes de bandos, límites y listas por fecha. Mapas pospartida reproducen cambios de sector. La operación queda dentro del escenario o un pequeño encadenado de episodios. |
| P2 | Guardado, editor y repetición | Editor de escenarios basado en datos primero. Valida rutas y puntos de aparición antes de guardar. La repetición inicial reproduce cronología y estados con instantáneas. Editor de batalla gráfico y generación parametrizada después. |
| P2 | Meteorología, iluminación y sonido espacial | Hora y niebla como presets visuales. Más adelante, viento y lluvia afectan audio y percepción de juego con parámetros compartidos. Añadir ambientes antes de multiplicar efectos. |
| P2 | Mods de datos, LAN, servidor en casa y perfiles de amigos | Esquemas versionados, listado explícito de dependencias, roles de administración y mapa. Red privada a coste adicional cero cuando lo permita la conexión. |
| P3 | Director, cinematográficas, mapas con deformación localizada, voz avanzada | Añadir con permisos, planos predefinidos y umbrales de rendimiento. Cámara y voz separadas de la autoridad de simulación. |
| P3 | Aviación pilotable, apoyo artillero como acción abstracta de juego y 500 vs 500 | Probar por separado con los mismos criterios de estabilidad y disponibilidad histórica. Investigar cuando haya una partida completa de escala menor y margen de CPU. |
| Descartada | Campaña estratégica nacional, economía persistente gigante, progresión con ventajas, pase de batalla, IA remota y extracción de assets | Coste o alcance incompatibles. El diseño histórico permite escenarios independientes y objetivos dentro de una batalla. |

## Qué debe entrar en la primera versión

**Primer corte técnico.** Campo abstracto, 20 combatientes totales con estado, dos equipos que completan Conquista, espectador, una build Windows y registro de semilla. Solo después se activa una entrada humana con cámara FPS/TPS. El cambio de controlador se prueba en el campo abstracto.

**Primera versión jugable.** Un recorte reconocible de Belchite 1937, una sección urbana compacta y dos accesos válidos a los objetivos principales. República y sublevados seleccionables. Conquista de tres sectores, Ofensiva de dos fases y Asalto como preset de una fase. Un rol base de infantería por bando, escuadras con órdenes de objetivo, mantener y reagrupar, transferencia entre miembros activos, menú de presets, espectador, perfil e historial básico. Primera densidad propuesta de 32 vs 32 si las pruebas la sostienen. Un preset de 10 vs 10 permite comprobar el diseño con poca población. Contexto del escenario con créditos verificables.

**Puertas de aceptación.**

- 30 semillas de cada modo principal con cero partidas bloqueadas y con resultado registrado. Ambas facciones y ambas cámaras conservan reglas y estado.
- Una partida humana por modo y bando. Verificar que se entiende dónde actuar, cuánto falta y por qué termina. Repetir con jugadores nuevos antes de congelar el diseño.
- Una instalación de Windows arranca, juega y guarda sin red. Dos guardados consecutivos y una actualización de versión mantienen el perfil y no duplican resultados.
- Captura de rendimiento a 20, 64 y, si sigue siendo útil, 100 agentes. El número ofrecido como estable se ajusta al peor caso representativo. Si a 64 se pierde claridad o rendimiento, publicar la densidad menor que haya pasado las pruebas.
- El croquis, los edificios e imágenes usados tienen registro de evidencia y licencia. Los elementos de diseño se identifican como aproximados.

## Backlog provisional por microtareas

**B/M/A** son complejidades baja, media y alta. Claude **Haiku** encaja en tareas acotadas y repetibles. **Sonnet** es la opción habitual de implementación. **Opus** se reserva a arquitectura, concurrencia e investigación compleja. Las familias se aplican a las versiones disponibles para Claude Code. Codex **medio** se usa en cambios acotados, **alto** en integración y **muy alto** en arquitectura, red o concurrencia. Los perfiles orientan el reparto de trabajo entre agentes. [Familias de Claude](https://platform.claude.com/docs/en/models/overview).

| ID | Objetivo | Dep. | Complejidad · Claude / Codex | Criterio de aceptación | Prueba necesaria |
|---|---|---|---|---|---|
| RGD-01 | Hacer ADR del motor y del protocolo común de benchmark | Auditoría F00 del proyecto | A · Opus / muy alto | Registra versión, hardware y motor candidato, con estado de las alternativas | Ejecutable mínimo y mediciones comparables donde esté disponible |
| RGD-02 | Definir preset de escenario con cotas y validación | RGD-01 | M · Sonnet / alto | Preset legible con sectores, tiempos y densidad por equipo | Guardar/releer, versión desconocida, sector sin ruta |
| RGD-03 | Definir estado, reloj y semilla | RGD-01 | M · Sonnet / alto | Identificadores únicos y paso de simulación reproducible dentro del alcance declarado | Reinicio, simulación sin render, invariantes |
| RGD-04 | Resolver control de sectores y tickets de Conquista | RGD-02, 03 | M · Sonnet / alto | Existe un único resultado y una causa | Empate, captura simultánea, tiempo y agotamiento |
| RGD-05 | Mover bots por un grafo de prueba y responder a atascos | RGD-02, 03 | A · Opus / alto | Agentes recorren rutas válidas y reportan recuperación o error | Obstáculo, cuello, objetivo inaccesible |
| RGD-06 | Repartir objetivos entre escuadras | RGD-04, 05 | A · Opus / alto | Ambos equipos capturan y disputan sin humano | 30 semillas, distribución de objetivos y cambio de propietario |
| RGD-07 | Añadir trazas de percepción y caducidad de memoria | RGD-03, 05 | M · Sonnet / alto | Cada objetivo de agente tiene estímulo permitido y hora | Oclusión, pista sonora e información caducada |
| RGD-08 | Añadir controles FPS/TPS y cámara espectador | RGD-03, 05 | M · Sonnet / alto | Las cámaras muestran el estado de una misma entidad | Cambio de cámara, reaparición y colisiones de cámara |
| RGD-09 | Transferir controlador de un soldado dentro de la escuadra | RGD-06, 08 | A · Opus / muy alto | Una plaza conserva estado con un solo controlador | Relevo simultáneo, soldado incapacitado, pérdida del último miembro |
| RGD-10 | Definir fases de Ofensiva y preset de Asalto | RGD-02, 04, 06 | M · Sonnet / alto | Completar fases y registrar victoria o defensa con la misma lógica | Dos fases, una fase, prórroga y agotamiento de recursos |
| RGD-11 | Preparar informe pospartida y capturar métricas | RGD-04, 06 | M · Sonnet / alto | Resultados de reglas y timings exportables por semilla | Dos ejecuciones conocidas, p95 y causa de final |
| RGD-12 | Inventariar fuentes y elegir recorte de Belchite | Ninguna dependencia de código | M · Sonnet / alto | Registro con procedencia, derechos, periodo y certeza de hitos | Contrastar dos hitos y auditar una licencia por activo propuesto |
| RGD-13 | Crear geometría provisional de Belchite | RGD-05, 12 | A · Sonnet / alto | Tres sectores medibles y dos accesos jugables por sector principal | Caminos, cámaras, ambas facciones y prueba de embudos |
| RGD-14 | Añadir menú de presets y ayudas de juego | RGD-02, 08, 10 | M · Sonnet / alto | Selector muestra población, reloj, bando y motivo al fallar la validación | Configuración editable, teclado, escala y errores |
| RGD-15 | Habilitar perfil e historial offline | RGD-04, 11 | M · Sonnet / alto | Perfil y resultados resisten reabrir y reintentar el cierre | Guardado interrumpido, importación opcional y duplicado |
| RGD-16 | Obtener la primera comparación 20/64/100 | RGD-11, 13 | M · Sonnet / alto | CSV/JSON con frame time, CPU, GPU, memoria, pérdidas y semilla o motivo de exclusión por prueba | Tres corridas fuera del editor más partidas completas |
| RGD-17 | Validar empaquetado y manual local mínimo | RGD-13–16 | B · Haiku / medio | Build Windows arranca con el adaptador de red desactivado y abre un preset | Instalación limpia, carga, perfil y salida |
| RGD-18 | Añadir orden de grupo con confirmación de interfaz | RGD-06, 08 | M · Sonnet / alto | Una orden tiene alcance, caducidad, acuse y mensaje al quedar bloqueada | Orden válida, objetivo cerrado, reemplazo de líder y caducidad |
| RGD-19 | Primer transporte con puestos | RGD-05, 09, 13 | A · Opus / alto | Dos controladores compatibles pueden reservar puestos distintos sin doble uso | Cambio de asiento, ruta, desconexión simulada y retirada |
| RGD-20 | Guardar y seguir una batalla en disco | RGD-03, 10, 15 | A · Sonnet / alto | Snapshot versionado recupera control y fase coherentes | Guardado corrupto o antiguo y cierre interrumpido |
| RGD-21 | Cambiar un módulo de edificio | RGD-05, 13, 20 | A · Sonnet / alto | Colisión, estado y navegación quedan sincronizados por región | Ruta cruzada y cambio concurrente con agentes cercanos |
| RGD-22 | Probar LAN con autoridad y réplica mínima | RGD-09, 10, 20 | A · Opus / muy alto | Dos clientes completan una partida con IA y estado coherente | Latencia, incompatibilidad, carga tardía y final |
| RGD-23 | Añadir dedicado, acceso privado y reconexión | RGD-15, 22 | A · Opus / muy alto | Sesión por LAN e Internet según conectividad, una identidad por plaza | 2–6 clientes, dos entradas concurrentes y restauración |
| RGD-24 | Probar 200, 500 y 1.000 por categoría | RGD-16 y decisión de producto | A · Opus / muy alto | Resultados etiquetados como gráfico, completo offline o completo red | Estrés de embudos, LOD, memoria y sesiones largas |

## Orden para revisar el plan de Claude

1. Contrastar RGD-01–11 y RGD-18 con su backlog real. Incorporar huecos tras su primer informe, con la escala experimental y el modo Ofensiva incluidos en las puertas correctas.
2. RGD-12 puede avanzar como investigación mientras el equipo desarrolla la simulación. Reservar cambios de código y arte final para las puertas ya autorizadas.
3. Antes de planificar logística larga, destrucción o red, comparar sensaciones y trazas de 20 y 64. Rescatar las ideas que se leen bien en pantalla y contribuyen al objetivo de partida.
