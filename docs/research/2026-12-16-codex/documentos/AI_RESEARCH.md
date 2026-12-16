# Frente 1936 · IA local para partidas autónomas

Consulta: 16 de diciembre de 2026. La arquitectura y los umbrales de este documento son propuestas de diseño. Las órdenes, percepciones y decisiones se describen como estados y acciones abstractas de videojuego.

## Investigación y elección

| Técnica | Ventaja y límite | Uso propuesto |
|---|---|---|
| Máquina de estados jerárquica | Transiciones trazables y baratas. Puede crecer en reglas cruzadas si cada estado decide sobre todo. | Ciclo del agente: activo, temporalmente incapacitado, fuera de combate o pendiente de refuerzo. Subestados para ejecutar una orden. |
| Utility AI | Pondera oportunidades y explica puntuaciones. Si se evalúa todo continuamente aparecen coste y oscilaciones. | Elegir asignación de escuadra entre objetivo accesible, mantenimiento de posición, reagrupar y recuperación. Umbral de cambio y un tiempo mínimo de compromiso. |
| Árbol de comportamiento | Ofrece reutilización y orden de prioridades. Un árbol general demasiado grande oculta por qué no se ejecutó la tarea. | Reservarlo para vínculos complejos como tareas de tripulación si los estados actuales se vuelven difíciles de mantener. |
| Malla de navegación y grafo | La malla resuelve rutas locales. El grafo de regiones permite calcular asignaciones y accesibilidad de sectores con menos solicitudes. | Grafo por mapa, rutas locales acotadas, versiones por región y validación antes de exportar. |
| ECS y niveles de detalle | El acceso por lotes facilita paralelizar y limitar costes. Cambiar precisión según distancia puede sesgar capturas y colisiones. | Separar estado y presentación. Adoptar estructura de datos y cadencias por métricas, manteniendo los resultados que afectan a objetivos. |

Fuentes: [Dill y Mark, Utility Theory, GDC](https://gdcvault.com/play/1012410/Improving-AI-Decision-Modeling-Through) · [Isla, Halo 2, GDC, actas](https://www.gamedeveloper.com/programming/gdc-2005-proceeding-handling-complexity-in-the-i-halo-2-i-ai) · [Recast, Detour y DetourCrowd](https://github.com/recastnavigation/recastnavigation) · [Godot, coste de navegación](https://docs.godotengine.org/en/stable/tutorials/navigation/navigation_optimizing_performance.html).

## Capas, datos y decisiones

1. **Reglas de partida.** Una simulación registra sectores, relojes, refuerzos y participantes. Las reglas se evalúan aunque no haya cámara ni jugador. Para los bots, el marcador público expone propietarios y objetivos permitidos. El servidor de reglas conoce los estados reales.
2. **Asignación de equipo y escuadra.** El equipo fija plazas de actividad por objetivo y conserva una reserva mínima si el preset la habilita. Una escuadra puntúa objetivos con distancia estimada, accesibilidad, obligación de la fase, saturación de aliados y percepción comunicada. El director de reglas solo anuncia hechos que son públicos. Una orden humana válida recibe acuse visible, caducidad y motivo si queda bloqueada.
3. **Ejecución individual.** Cada participante tiene identificador, pertenencia y rol, controlador vigente, estado de juego, objetivo, ruta y temporizador de recuperación. IA y jugador emiten el mismo tipo de intención. Un identificador de control cambia cuando se transfiere una plaza. Una intención obsoleta queda descartada por las reglas de la simulación.
4. **Representación.** FPS y TPS leen la misma entidad. Cambiar cámara simula la misma acción. La interpolación, audio y animaciones se actualizan con presupuestos independientes.

### Percepción y dificultad

| Elemento | Propuesta | Invariante |
|---|---|---|
| Observación visual | Consultas espaciales acotadas, oclusión, memoria de última observación y confianza que decae | El bot conoce una posición solo tras un estímulo permitido |
| Sonido de juego | Evento localizado con alcance y certeza reducidos, filtrado por reglas de distancia/entorno | Un sonido oculto inicia una evaluación de la zona con identidad desconocida |
| Comunicación | Resumen entre miembros con marca de tiempo, región y caducidad | La escuadra no recibe información desde la cámara del jugador ni del conocimiento interno del servidor |
| Dificultad | Modificar tiempos de reacción, coherencia de órdenes y memoria dentro de límites medidos | Las reglas, los obstáculos y el coste por refuerzo se mantienen |
| Moral y experiencia | P2, recuperación con el grupo y cambios graduales en prioridad de reagrupar. La experiencia reduce indecisión en roles de IA | La penalización decae y conserva una salida de recuperación. La progresión humana nunca modifica estadísticas de combate |
| Fatiga | P2, fatiga de movimiento de juego y recuperación legible | Los dos controladores respetan las mismas reglas de movilidad |

Primera pasada de diagnóstico: decisión de escuadra a 1–2 Hz, evaluación individual cercana a 4–8 Hz y lejana a 1–2 Hz. Se trata de valores iniciales de prueba, con fases escalonadas por agente. Eventos urgentes disparan reevaluación. El estado individual, tickets y ocupación permanecen activos a todas las distancias. Dar prioridad de calidad de simulación a disputas y a entidades que puedan interactuar con el jugador, con histéresis de entrada y salida.

### Navegación, especialistas y entorno

- Resolver primero accesibilidad del objetivo por región. Las consultas locales se reparten entre cuadros. Limitar peticiones concurrentes, cachear tramos comunes por versión y usar anclas de entrada diferenciadas para evitar acumulación.
- Registrar avance útil de ruta. Si el agente lleva un intervalo sin avanzar, intentar otra conexión válida. Con varios fallos, devolver la tarea a la escuadra y diagnosticar el motivo. Un estado temporal de espera debe tener salida. Usar evitación local solo cuando la densidad lo requiera.
- Definir una interfaz de interacción que exponga disponibilidad, reserva con caducidad y resultado. El conductor de un transporte y los pasajeros comparten ocupación atómica de asientos. Probar la navegación terrestre y la transferencia humana antes de un segundo vehículo. Un especialista de suministros puede usar la misma clase de reserva con un objetivo de entrega.
- En construcción o daño modular, cambiar versiones por región y encolar nuevas solicitudes, conservando rutas válidas que no atraviesan la zona. Probar pérdida de camino en ambas direcciones. Las condiciones meteorológicas comienzan como aspecto visual, después podrán modificar percepción o movilidad mediante parámetros comunes.
- En partidas asimétricas, la adaptación sale de objetivos, refuerzos y funciones disponibles en el preset. La dificultad de la IA es un ajuste independiente. Probar el mismo escenario con cámaras, tamaños y bandos cruzados.

## Cómo detectar que está fallando

| Fallo | Instrumentación | Prueba reproducible |
|---|---|---|
| Sigue al jugador o espera a que capture | Cambios de sector, intención y ocupación por bando | 30 semillas por modo principal, observador sin entrada. Las partidas terminan por reglas y muestran actividad de objetivos. |
| Todos van al mismo punto | Número de grupos por objetivo, rutas repetidas, cola por enlace | Cuatro grupos compitiendo por dos accesos. El reparto responde al aforo y a cambios de propietario. |
| Recalcula o cambia de idea cada instante | Motivo, duración anterior, coste y cola de consultas | Alternar una señal cerca del umbral. Fijar un techo razonado tras la línea base. |
| Conoce rivales ocultos | Identidad, fuente, tiempo y casco de oclusión en el registro del agente | Agente aislado tras un muro de prueba y sin información compartida. Cero intenciones dirigidas a una entidad desconocida. |
| Bloqueo, ida y vuelta o ruta desaparecida | Tiempo inmóvil, posición, versión de región, reintentos y abortos | Puerta que cambia de estado y escalera de geometría variable. El grupo recupera progreso o emite fallo antes del tiempo máximo de la prueba. |
| Ventaja por cámara o LOD | Diferencia de puntuación, capturas, ocupación y resultados por conjunto de semillas | Comparar seguimiento cercano y cámara lejana con mapas y reglas iguales. Investigar cambios sistemáticos más allá del ruido observado. |
| Relevo sobre una plaza inválida | Propietario y época de control por entidad y tick | Cambio simultáneo cuando un miembro deja de estar activo. Hay un solo controlador, una resolución visible y ningún ticket duplicado. |
| Una escuadra inutiliza a su bando | Cobertura, actividad de grupos, tiempo sin decisión válida | Agente especialista ausente, ruta de grupo fallida y retirada de líder en escenarios separados. La partida conserva objetivos accesibles. |

Guardar versión de build, hash de escenario, preset, semilla y entradas. Mantener generadores de azar separados por reglas, asignación y presentación. Una semilla facilita reproducir una prueba dentro de la misma build. Las físicas, el paralelismo y las diferencias entre motores pueden cambiar el resultado. Comparar invariantes y distribuciones donde las trazas completas diverjan. El informe pospartida debe mostrar final, tiempo, objetivos, refuerzos y episodios de atasco, con exportación técnica aparte.

**Propuesta de aceptación inicial.** 30 partidas sin jugador por cada modo principal. Cero bloqueos, partidas sin resultado, tickets negativos o entidades con doble controlador. En las semillas de un mapa equilibrado revisar cambios de sector, objetivos disputados y motivos de finalización. El final por reloj es válido si hubo actividad y las reglas lo explican.
