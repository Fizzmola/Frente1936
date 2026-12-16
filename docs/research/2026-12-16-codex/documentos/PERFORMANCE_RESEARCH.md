# Frente 1936 · Motores, rendimiento y escalado

Consulta: 16 de diciembre de 2026. Hardware declarado: RTX 4080, 32 GB RAM y procesador AMD sin modelo confirmado. **Resultados propios de la partida: sin medir.** Los rangos, cargas y perfiles son objetivos de prueba. La disponibilidad del proveedor, las licencias y las versiones se revisan de nuevo cuando se decida el motor.

## Recuentos externos y significado

| Referencia | Qué se comprobó en la fuente | Qué permite inferir |
|---|---|---|
| TaleWorlds, Bannerlord | Benchmark anunciado con tope configurable de 1.000 soldados, tropa y cámara con trayectoria guionizada. | Conviene un recorrido repetible como prueba de carga. No existe equivalencia directa con IA autónoma en Belchite. |
| Flying Squirrel, Battle Cry of Freedom | Ficha de Commander Battle anuncia hasta 800 bots por servidor. | Un modo bajo órdenes grupales es una referencia de estructura. Se desconocen coste, latencia, hardware y tasa de actualización comparables. |
| BattleBit | Ficha comercial anuncia hasta 254 jugadores humanos en multijugador. | Su dirección visual es una referencia para una multitud de jugadores en red. |
| Arma 3 | Bohemia documenta Headless Client para descargar simulación de IA hacia un cliente separado. | Instrumentar servidor y juego por separado. Probar la distribución solo si aparece un cuello de botella que pueda beneficiarse. |
| Unity y Unreal | Muestras públicas y documentación de ECS/Mass, lotes, representación y LOD. | Demuestran técnicas y conceptos. Un recuento de multitudes visuales pertenece a la prueba gráfica. |

Fuentes: [Nota de TaleWorlds](https://www.mynewsdesk.com/uk/bastion-uk/pressreleases/taleworlds-entertainment-announce-mount-and-blade-ii-bannerlord-benchmark-tool-3141932) · [Battle Cry of Freedom](https://store.steampowered.com/app/1358710/Battle_Cry_of_Freedom/) · [BattleBit](https://store.steampowered.com/app/671860/BattleBit_Remastered/) · [Arma Headless Client](https://community.bohemia.net/wiki/Arma_3%3A_Headless_Client?useskin=darkvector) · [Muestras ECS de Unity](https://github.com/Unity-Technologies/EntityComponentSystemSamples) · [Epic MassGameplay](https://dev.epicgames.com/documentation/en-us/unreal-engine/overview-of-mass-gameplay-in-unreal-engine).

## Motores candidatos

| Motor | Herramientas que encajan | Coste o incertidumbre | Presupuesto y decisión |
|---|---|---|---|
| Unity | C#, Burst, Jobs y Entities para procesamiento por lotes. Profiler y Memory Profiler para instrumentación. Candidato inicial por experiencia .NET y documentación de transformación orientada a datos. | Integrar animación, física y datos de navegación con dos representaciones puede costar más que el ahorro. Adoptar ECS por subsistema medido. | Unity Personal anuncia un umbral de 200.000 USD bajo condiciones de elegibilidad. Revisar términos al distribuir. Primer candidato provisional si Claude no ha registrado una decisión. |
| Unreal | MassEntity/MassGameplay, representación y LOD, Unreal Insights y herramientas de animación/red. | Coste de integración y aprendizaje C++ y de controlar el que añade cada Actor completo. Verificar el estado de los componentes y las versiones exactas antes de usarlos. | Epic publica condiciones de regalías a partir de 1 millón USD de ingresos brutos vitalicios por producto sujeto a su licencia. Confirmar excepciones y obligaciones al publicar. |
| Godot | C# o GDScript, NavigationServer, MultiMesh para instancias visuales, APIs de servidores y profiler. Código del motor bajo MIT. | MultiMesh no aporta comportamiento o animación esquelética automáticamente. Muchos nodos, avoidance y consultas de malla pueden dominar. Revisar límites de hilo del SceneTree y servidores. | Opción abierta con atribución. Comparar el coste de implementar un modelo de datos compacto y tooling. |
| Bevy, Recast y otras bibliotecas | Bevy ofrece ECS en Rust como alternativa de prototipo. Recast/Detour separa navegación, consultas y gestión local de multitudes. | Adoptar un motor menos familiar supone crear integraciones, editores o canal de contenido. Recast complementa el motor si aporta una función mediblemente ausente. | Evaluar un microcaso comparable si falla la primera opción. |

Fuentes: [Unity Entities 1.4](https://docs.unity3d.com/Packages/com.unity.entities@1.4/manual/index.html) · [Elegibilidad de Unity Personal](https://unity.com/es/pages/license-compliance) · [Epic MassEntity](https://dev.epicgames.com/documentation/en-us/unreal-engine/overview-of-mass-entity-in-unreal-engine) · [Epic licencias](https://www.unrealengine.com/license) · [Godot MIT](https://godotengine.org/license/) · [Navegación](https://docs.godotengine.org/en/stable/tutorials/navigation/navigation_optimizing_performance.html) · [MultiMesh](https://docs.godotengine.org/en/stable/tutorials/performance/using_multimesh.html) · [Hilos](https://docs.godotengine.org/en/stable/tutorials/performance/thread_safe_apis.html) · [Bevy](https://github.com/bevyengine/bevy) · [Recast](https://github.com/recastnavigation/recastnavigation).

## Instrumentación para decidir

| Tarea | Riesgo | Medida y primera palanca |
|---|---|---|
| Decisiones de IA, percepción y coordinación | Controles recalculados, consultas todos contra todos, picos por fases | Ms CPU p95/p99 por planificación y percepción, candidatos/rechazos por tick. Partición espacial y reevaluación escalonada. |
| Navegación masiva | Mapas fragmentados, caminos imposibles costosos, embudos y recálculo tras cambios | Búsquedas por segundo, cola p95, fallos y tiempo hasta recuperar. Grafo por regiones, validación de objetivos y recálculo localizado. |
| Animación | Esqueletos, mezcla, piel, IK y actualizaciones fuera de cámara | CPU/GPU de animación, huesos y personajes visibles. LOD de animación, compartir estados donde proceda. |
| Render | Sombras, transparencias, personajes y llamadas de dibujo | Ms GPU, draw calls, instancias, VRAM y cobertura en zonas densas. Agrupar materiales y degradar sombras y efectos por distancia. |
| Físicas y destrucción | Ragdolls activos, muchos contactos o una reconstrucción global de malla | Ms, cuerpos despiertos, estados de zona y picos por daño. Piezas modulares, colisiones simples y vida limitada de efectos. |
| Paralelismo | Bloqueo del hilo principal, sincronización y reparto desequilibrado | Ocupación por hilo, esperas y tiempo de publicación del frame. Datos de entrada inmutables por lote, sincronización en puntos definidos. |
| Memoria | Recolección, cachés ilimitadas o crecimiento durante reinicios | RSS, memoria asignada por tick, pausas de GC, VRAM y ejecución continua. Preasignar colecciones cuando lo justifique la medición y limitar cachés. |
| Servidor y red | Saturación de subida o ticks incumplidos en equipo anfitrión | Tiempo por tick, bytes/s por cliente, RTT, pérdida, entidades relevantes. Prioridades por relevancia, interpolación y perfiles separados. |

## Pruebas escalonadas

| Combatientes totales | A/B equilibrado | Objetivo | Condición de avance orientativa |
|---|---|---|---|
| 20 | 10 vs 10 | Ver una partida completa y diagnosticar atascos con un mapa abstracto | Controles, IA y reglas pasan las invariantes antes de aumentar carga. |
| 64 | 32 vs 32 | Objetivo para la primera versión jugable con geometría representativa de Belchite | Confirmar estabilidad, jugabilidad, actividad de objetivos y frame time. Reducir la cifra anunciada si el mapa se juega mejor con menos. |
| 100 | 50 vs 50 | Escalón candidato para un preset superior | Medir calidad de IA, navegación y saturación de cuadros frente a la línea base. |
| 200 | 100 vs 100 | Estrés de embudos, concentración visible y estado lejano | Confirmar que el LOD conserva resultados y que se puede diagnosticar el subsistema limitante. |
| 500 | 250 vs 250 | Experimento de escala y memoria de sesión | Empezar en carga controlada. Llegar a partida representativa solo si merece la pena. |
| 1.000 | 500 vs 500 | Techo experimental, opcional | Distinguir prueba visual, simulación completa y prueba en red. Ninguna es requisito de salida. |

Ejecutar cuatro grupos de pruebas por escalón relevante. **A** es una cámara programada con carga gráfica. **B** mezcla estado y navegación sin render. **C** completa una partida de bots con reglas y objetivos. **D** es una partida completa con edificios, sonido, colisiones y una vista representativa. Después del hito online se añade **E**, carga con servidor autónomo y clientes. Las cifras de A o B se etiquetan por su categoría.

Configuración común inicial: Windows y build fuera del editor, hardware y controlador registrados, resolución 1440p, calidad fija, posición de cámara y semilla. Calentar 15 s, medir 60 s y repetir tres veces como mínimo, además de tres partidas completas y una sesión continua de reinicios. Informar frame time p50/p95/p99, 1% low, memoria RAM/VRAM, ms por subsistema e incidencias. Separar coste de servidor, cliente anfitrión y cliente remoto. Registrar concurrencia efectiva de agentes con estado, agentes detallados y visibles.

A 60 FPS el presupuesto nominal de cuadro es 16,67 ms. Meta inicial de diagnóstico a 64 agentes, p95 ≤ 16,7 ms y p99 ≤ 25 ms a 1440p con el preset objetivo, además de ausencia de bloqueos y sesiones completas. Si todavía falta una línea base, esos valores son hipótesis de producto, no cifras publicables. Hacer pruebas A/B sin cambiar más de un elemento, con validación de jugabilidad y variantes de cámara cerca y lejos. Revisar el resultado de cada prueba en función del modelo exacto de CPU, todavía pendiente.
