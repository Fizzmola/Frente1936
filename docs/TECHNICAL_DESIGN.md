# Diseño técnico

Estado: existe la primera versión del núcleo, sin gráficos. Falta compilarla con .NET. Unity es el primer motor a medir ([ADR 0004](decisions/0004-first-engine-candidate.md)).

| Archivo de `src/Frente.Core` | Contenido |
|---|---|
| `Simulation.cs` | Paso fijo de 20 Hz, controladores, disparos simultáneos, métricas |
| `Perception.cs` | Único paso de la verdad al conocimiento de cada bot |
| `BotBrain.cs` | Decisión por utilidad. Recibe `BotView`, que no da acceso a los adversarios |
| `Squad.cs`, `Commander.cs` | Saltos alternos, reunión, repliegue, relevo del mando y reparto de sectores |
| `Rules.cs` | Piezas de Conquista y presets |
| `World.cs`, `Pathfinder.cs` | Campo de pruebas simétrico, coberturas y A* |

Cómo ver una batalla: `dotnet run --project src/Frente.Headless -- 10 8 1 battle.json` y abrir el archivo en `tools/battle_viewer/index.html`. Cambia `10` por `32` para la batalla grande; `8` es la semilla.

## 1. Decisión provisional: núcleo separado del motor

La simulación y la IA se escriben en C# sin dependencias gráficas, en `src/Frente.Core`. Razones, alternativas y condiciones para revertirlo: [ADR 0003](decisions/0003-engine-independent-core.md).

```text
 Jugador ─┐                     ┌─> Presentación (motor): cámara, animación, sonido, HUD
 IA ──────┼─> Intenciones ─> Núcleo ─> Estado + eventos ─> Persistencia e informes
 Red* ────┘      (validadas)    └─> Diagnóstico y métricas          * futuro
```

## 2. Reglas que evitan reescribir el juego para red

1. **Autoridad única.** Solo el núcleo cambia el estado. Offline, el núcleo se ejecuta dentro del juego; con servidor, en otro proceso.
2. **Intenciones, no órdenes directas.** Humano, IA y red envían la misma estructura. El núcleo las valida.
3. **Participante ≠ soldado.** Un soldado tiene un controlador asignable: IA, jugador local o remoto. Entrar, salir, reconectar o cambiar de soldado es reasignar el controlador.
4. **Paso fijo.** La simulación avanza con su propio reloj, independiente de los fotogramas.
5. **Identificadores estables.** Nunca referencias a objetos del motor en el estado.
6. **Instantánea completa.** El estado se puede serializar con versión. Sirve para guardar, depurar e incorporarse a una partida.
7. **Aleatoriedad del núcleo.** Una semilla y un generador propio. Se promete repetir la batalla con la misma build y máquina; nada más hasta comprobarlo.
8. **Información por bando.** Lo que conoce cada bando está separado de la verdad global. Hoy evita la omnisciencia; mañana limita lo que recibe un cliente.

No se construye ahora: transporte, predicción, contraseñas, administración, votaciones ni voz.

## 3. Módulos iniciales

| Módulo | Contenido en F02 |
|---|---|
| Simulación | Reloj, entidades, eventos, semilla |
| Mundo | Plano con obstáculos, cobertura y sectores; consultas con partición espacial |
| Reglas | Piezas componibles; Conquista es la primera combinación |
| IA | Percepción, memoria, decisión individual, escuadra |
| Diagnóstico | Traza de decisiones y métricas |

El combate inicial es abstracto: alcance, visibilidad, cobertura, probabilidad y daño ficticio configurable. La balística visible llega con el motor.

## 4. IA

| Capa | Responsabilidad | Cadencia |
|---|---|---|
| Percepción | Visión con ángulo, distancia y obstáculos; sonido; memoria con antigüedad y confianza | Escalonada entre bots |
| Individuo | Elige por utilidad entre opciones válidas: avanzar, cubrirse, actuar, ayudar, replegarse | Varias veces por segundo |
| Escuadra | Objetivo común, funciones, información compartida, relevo del mando | Más lenta |
| Mando | Asigna escuadras a sectores según lo que su bando conoce | La más lenta |

Las cadencias concretas se fijan midiendo. Para evitar indecisión, una decisión se mantiene salvo que otra la supere con margen o cambie la situación.

Utilidad para decidir y acciones pequeñas para ejecutar: es más fácil de explicar y ajustar que un árbol único grande.

## 5. Escenarios reproducibles

Cada escenario es un archivo con mapa, fuerzas, semilla, duración y lo que debe ocurrir. Se ejecutan sin gráficos.

| Escenario | Comprueba |
|---|---|
| Contacto oculto | Nadie reacciona a un adversario no percibido |
| Última posición conocida | Se busca donde se vio, y se olvida con el tiempo |
| Pasillo y obstáculo | No hay atascos permanentes |
| Cobertura disponible | Se usa si compensa; no se abandona el objetivo por ella |
| Sector perdido | Alguna escuadra responde |
| Mando caído | La escuadra sigue funcionando |
| Fuerzas iguales | Ningún bando gana de forma sistemática en un mapa simétrico |
| Batalla completa | Termina con resultado válido sin intervención |

Hoy están en `BattleTests.cs` y cubren contacto oculto, última posición, obstáculos, mando caído y batalla completa. La auditoría de omnisciencia mueve a los adversarios desconocidos y exige que la decisión no cambie. Faltan como archivos de datos.

## 6. Métricas

**Invariantes: cualquier fallo rechaza el cambio.** Decisiones basadas en información no percibida: 0. Estados inválidos o errores: 0. Misma semilla y build, mismo resultado.

**Se miden y se comparan con la línea base:**

| Calidad | Rendimiento |
|---|---|
| Batallas terminadas sobre iniciadas | Coste por paso: p50, p95 y p99 |
| Tiempo sin progreso por bot | Coste por capa de IA |
| Tiempo hasta responder a un sector perdido | Memoria asignada por paso |
| Tiempo en cobertura estando amenazado | Combatientes activos |
| Cohesión de escuadra | |
| Cambios de decisión por minuto | |
| Victorias por bando en mapa simétrico | |
| Órdenes cumplidas, rechazadas y motivo | |

### Línea base (2026-12-16, 400 semillas por escala)

Obtenida con el código traducido a Java, no con .NET: hay que repetirla.

| | 10 contra 10 | 32 contra 32 |
|---|---|---|
| Batallas terminadas | 400 de 400 | 400 de 400 |
| Victorias por bando | 206 – 194 | 224 – 176 |
| Duración mediana | 311 s | 329 s |
| Bajas medianas | 92 | 339 |
| Acierto de disparo | 15 % | 17 % |
| Decisiones sin progreso al moverse | 5,9 % | 5,1 % |
| A cubierto estando amenazado | 38 % | 38 % |
| Cambios de acción por bot y minuto | 30 | 26 |
| Cambios de sector por partida | 5,1 | 3,7 |
| Vuelcos de ventaja por partida | 0,54 | 0,20 |

Defectos conocidos: quien toma ventaja casi nunca la pierde, sobre todo en 32 contra 32; los bots cambian de idea demasiado; y en esa escala queda una posible ventaja pequeña del bando 0, aún sin explicar.

Los umbrales se fijan después de medir la línea base. Una métrica buena no demuestra que la IA sea divertida: hace falta jugar.

## 7. Persistencia del perfil (F04)

- **Formato:** JSON local con número de versión. Basta para un jugador y se puede inspeccionar.
- **Fuente:** cada batalla genera un informe inmutable con identificador único. El perfil se calcula a partir de los informes, así se puede reconstruir y una batalla no cuenta dos veces.
- **Escritura:** archivo temporal y sustitución atómica; copias rotativas y exportación manual.
- **Migraciones:** una función por versión, probada con archivos antiguos reales. Antes de migrar se hace copia. Una versión futura desconocida se abre solo para lectura.
- **Servidor futuro:** los resultados los firma el núcleo autoritativo del servidor. Los perfiles local y de servidor se vinculan; no se mezclan estadísticas sin verificar. La base de datos del servidor se decidirá en F12.

## 8. Rendimiento

Protocolo y mediciones en [PERFORMANCE.md](PERFORMANCE.md). Orden de trabajo: medir, reducir consultas, escalonar decisiones y, solo después, migrar partes concretas a tecnologías específicas del motor.
