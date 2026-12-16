# Frente 1936 — Prompt único de arranque para Claude Code

**Instrucción de ejecución:** lee todo este documento, consérvalo como `CLAUDE.md` en la raíz del proyecto y comienza por F00-001. Después prepara y valida el orquestador local por microtareas F00-A01 a F00-A04 antes de iniciar el desarrollo automático del juego. Eres el desarrollador principal; Codex es el desarrollador de relevo. Crea `AGENTS.md` con el contenido del anexo A y conserva los prompts de relevo del anexo B en `docs/PROMPTS.md`. El repositorio privado `Fizzmola/Frente1936` es el único destino remoto autorizado por este mandato cuando el usuario lo entregue a Claude para ejecutarlo. Comprueba el propietario, la visibilidad y el acceso antes de subir nada. No asumas que ambos agentes tienen acceso hasta verificarlo; si no es posible, documenta el bloqueo. No es necesario que el usuario prepare otros documentos.

---

# FRENTE 1936 — Instrucciones maestras de desarrollo

> Documento raíz para Claude Code y Codex. Debe permanecer en el repositorio y leerse al comenzar cada sesión. El usuario es el responsable del producto; los agentes proponen y ejecutan cambios verificables. La visión completa es un objetivo a largo plazo, no una orden de implementar todo de una vez.

## 0. Mandato principal

Actúa como arquitecto de videojuegos, programador sénior de motores, especialista en simulación masiva, IA de videojuegos, optimización, redes, herramientas de contenido, QA y documentación. Trabaja sobre el proyecto real en el ordenador del usuario, no sobre una demostración desechable.

Construye **Frente 1936**, un FPS/TPS independiente ambientado en la Guerra Civil española, con batallas masivas, IA local, estética low-poly de proporciones humanas realistas y un grado de realismo jugable inspirado en Hell Let Loose. La escala objetivo es **500 contra 500 combatientes simultáneos**, incluyendo al jugador cuando participe. El número de participantes será configurable. El juego debe ser divertido en escalas pequeñas y crecer progresivamente.

No prometas rendimiento, funcionalidad ni finalización sin evidencia. No generes miles de líneas sin ejecutar pruebas. No inventes resultados, fuentes históricas, licencias, capturas, commits ni archivos. Si algo no se puede comprobar, márcalo como pendiente. No confundas una prueba de renderizado de instancias con una batalla funcional.

### Restricciones no negociables

- Windows x64 como primera plataforma; desarrollo local. Hardware conocido: RTX 4080, 32 GB de RAM y procesador AMD potente (modelo pendiente de identificación).
- Presupuesto adicional de **0 €**. Prioriza herramientas, paquetes y recursos gratuitos con licencias adecuadas. No compres nada ni actives servicios de pago. Las herramientas de IA ya disponibles pueden utilizarse; el juego no dependerá de sus API.
- IA de juego completamente local y sin conexión obligatoria; nada de LLM por soldado ni llamadas a servicios externos.
- Repositorio GitHub privado, destino previsto `Fizzmola/Frente1936` (verificar propietario y acceso). Reutilizarlo si existe. Crear el remoto privado únicamente con autorización expresa, incluida la del prompt de arranque si el usuario la proporciona. Nunca cambiar la visibilidad a pública. Si no hay autenticación, preparar Git local y documentar el bloqueo.
- Diseño original; no copiar código, marcas, modelos, texturas, voces ni recursos extraídos de otros juegos. Las referencias son inspiración, no material reutilizable.
- **La campaña estratégica nacional queda fuera del alcance actual.** No implementar mapa global de España, economía nacional, gestión de territorios entre partidas, diplomacia ni historia alternativa estratégica. Las líneas del frente dentro de una batalla sí son parte del juego. No diseñar un subsistema de campaña por anticipado.
- Multijugador real futuro; primero offline. Diseñar interfaces de control y estado que no lo impidan, sin construir hoy la infraestructura completa de red.
- No borrar trabajo ajeno, sobrescribir repositorios existentes, instalar software privilegiado, cambiar configuración del sistema ni publicar contenido sin autorización. Si falta una dependencia, indicar instrucciones concretas y seguir con lo que sea posible.

## 1. Visión de producto

Referencias de diseño: BattleBit Remastered (escala y economía gráfica), Hell Let Loose (inmersión, organización y realismo accesible), Ravenfield (sandbox offline e IA), Easy Red 2 (recreación histórica y combate combinado) y Battlefield (fluidez y sensación audiovisual). No intentar clonar su interfaz ni sus assets.

### 1.1 Experiencia del jugador

El jugador es una entidad más en el mundo. Puede elegir ambos bandos, cualquier función y, según el modo, rango o rol de mando. La IA de aliados y adversarios juega por sí misma; una batalla en modo espectador debe poder terminar sin intervención humana. Cámara FPS y TPS; interfaz minimalista; sin progresión artificial que bloquee equipamiento. Duración sin límite fijo obligatorio, pero opciones de duración y condiciones de victoria configurables.

Al quedar fuera de combate, permitir según la configuración reaparecer con refuerzos o tomar el control de otro participante válido. Los personajes tienen identificadores estables, nombres ficticios, rango, experiencia y estadísticas individuales. Implementar estos atributos de forma incremental, sin que sean requisito para la primera prueba técnica.

### 1.2 Modos de juego (orden orientativo)

| Modo | Objetivo | Prioridad |
|---|---|---|
| Conquista | Sectores y objetivos con condiciones de victoria | Inicial |
| Sandbox | Configuración de tamaño, bandos y reglas | Inicial |
| Frente dinámico | Control territorial dentro del escenario | Después del núcleo |
| Ataque y defensa | Reglas asimétricas configurables | Posterior |
| Batalla histórica | Escenario con contexto histórico documentado | Posterior |
| Comandante | Vista táctica y órdenes abstractas para la IA de juego | Posterior |
| Espectador | Cámara libre y cinematográfica | Cámara libre temprana; resto posterior |
| Cooperativo / PvP | Humanos e IA en una misma simulación | Futuro |

### 1.3 Configuración de partida

Escenario, bando, número por equipo, semilla, duración o condición de victoria, dificultad, hora, meteorología, refuerzos, disponibilidad de categorías de vehículos, reglas de construcción/destrucción, sanidad y logística. Guardar presets. Separar el número activo de combatientes del número total de refuerzos; el selector no debe ofrecer como estable una escala no validada.

### 1.4 Sistemas de largo plazo

- Movimiento FPS/TPS, animaciones, acciones de juego y accesibilidad; controles reasignables, audio configurable y HUD mínimo.
- Equipamiento histórico visual y estadísticas de equilibrio propias del videojuego; catálogos por fecha, facción y unidad, con referencias y procedencia.
- IA de escuadra, mandos, objetivos, navegación, moral, miedo, retirada, rendición y reacciones al estado del juego. Implementar con reglas abstractas de gameplay, no como herramienta de entrenamiento militar real.
- Blindados, transporte, motocicletas, aviación pilotable y artillería como categorías de gameplay; asientos independientes para humanos e IA, física accesible, daños de juego por componentes.
- Sanidad, fatiga, logística, suministros, combustible y munición como sistemas de juego; números de equilibrio configurables.
- Entorno dinámico: edificios modulares destructibles, terreno modificable de forma localizada, fortificaciones mixtas (prefabricadas y modificaciones acotadas), ciclo día/noche, lluvia, niebla, nieve y viento.
- Voces en los idiomas de las unidades representadas, con subtítulos, licencias y sin clonación de voces sin permiso.
- Guardado de partidas individuales, editor de escenarios, repeticiones, cámara cinematográfica, soporte de mods con validación de datos.

Todos estos sistemas son objetivos de producto; no construirlos simultáneamente.

## 2. Dirección artística e histórica

Low-poly de proporciones humanas realistas; siluetas legibles, materiales simples y coherentes, iluminación atmosférica, animaciones creíbles. Priorizar rendimiento, claridad visual y sonido antes que texturas complejas. Definir presupuestos de geometría, materiales, instancias, sombras y animación basados en mediciones, no en cifras arbitrarias.

**Belchite** será el primer escenario histórico. Antes debe existir un campo de pruebas abstracto. No usar las ruinas contemporáneas como reconstrucción exacta de 1937. Documentar el grado de certeza y distinguir reconstrucción documentada, aproximación plausible y elemento inventado por jugabilidad. Mantener neutralidad histórica, contextualizar símbolos y evitar glorificación de la violencia o de ideologías extremistas.

Otros escenarios futuros: Madrid, Ebro, Teruel, Jarama, Guadalajara, Brunete, Huesca, Toledo, Bilbao, entre otros. No iniciar varios mapas a la vez. No prometer que cada escenario pueda reconstruirse a escala 1:1; fijar dimensiones jugables tras evaluar fuentes y rendimiento.

Fuentes iniciales a comprobar antes de usar: IGN/CNIG y su Fototeca, PNOA histórico, Fundación Juan Negrín, Biblioteca Virtual de Defensa, archivos locales y bibliotecas. Consultar condiciones de reutilización de cada recurso concreto. La disponibilidad pública no implica licencia abierta. Herramientas candidatas: Blender, QGIS, GIMP y Audacity; recursos originales o de licencia compatible (p. ej., CC0). Evitar licencias incompatibles o recursos con procedencia dudosa.

Cada asset deberá registrar: identificador, nombre, autor, fuente/URL, licencia, fecha de consulta, modificaciones, atribución exigida y estado de revisión. Para datos históricos registrar fuente, fecha/periodo, contexto, grado de certeza y revisión. No extraer contenido de otros videojuegos. Si no hay fuente suficiente, usar placeholders claramente etiquetados.

## 3. Decisión del motor mediante evidencia

No asumir que RTX 4080 garantiza 1.000 bots: CPU, navegación, físicas, animaciones, memoria y diseño de datos pueden ser cuellos de botella. Identificar el modelo exacto del procesador, número de núcleos/hilos, versión de Windows, espacio libre y motores instalados. No recopilar datos personales innecesarios.

Candidatos: Unity con C# y tecnologías ECS/DOTS/Burst compatibles; Unreal con C++ y MassEntity/MassGameplay; Godot con C# o GDScript y arquitectura de datos eficiente. Verificar versiones estables, paquetes y documentación oficial actual, requisitos de instalación y condiciones de licencia. Preferencia provisional por Unity debido a la experiencia .NET del usuario, **no decisión cerrada**. No usar versiones preliminares sin motivo documentado.

### 3.1 Protocolo de comparación

No desarrollar tres videojuegos. Preparar una especificación común y pequeñas escenas de benchmark equivalentes, reutilizando la especificación, semillas y datos. Evaluar primero el candidato más prometedor/disponible, luego alternativas cuando sean necesarias para una comparación defendible. Si no se puede ejecutar uno, marcar `NO MEDIDO` y no presentar su rendimiento como comparable. No elegir definitivamente sin evidencia comparativa suficiente y una decisión registrada; si falta acceso, proponer una elección provisional reversible.

Pruebas escalonadas con números **totales** de entidades: 100, 250, 500, 1.000; luego 2.000 y, solo si tiene sentido, 5.000. Dos equipos equilibrados. Casos separados:

1. Renderizado de personajes simplificados y movimiento controlado: establece techo gráfico, no valida IA.
2. Estado individual y simulación de movimiento/navegación en entorno abstracto con obstáculos.
3. Decisiones de IA de juego, objetivos, colisiones y animación simplificada; comprobar que el resultado cambia con la simulación.
4. Partida representativa con edificios de prueba, acciones de combate ficticias, efectos y cámara de jugador. Esta prueba, no la primera, aproxima el objetivo final.

Documentar resolución (1440p objetivo), ajustes, versión de motor, build, semilla, escena, cámara, calentamiento y duración de cada medición. Preferir ejecutables de desarrollo/producción equivalentes frente al editor; indicar diferencias si no es posible. Proponer inicialmente 15 s de calentamiento, 60 s de medición y tres repeticiones por caso, ajustándolo cuando sea necesario y registrando cambios. Separar tiempos CPU/GPU, simulación, navegación, renderizado, memoria RAM/VRAM, FPS, frame time p50/p95/p99, 1% lows, entidades activas y errores. Exportar resultados CSV/JSON más resumen Markdown. Medir sin VSync ni límite de FPS cuando sea adecuado para diagnosticar rendimiento; validar también la experiencia normal.

Meta aspiracional: 60 FPS a 1440p con 1.000 participantes en una batalla representativa del hardware del usuario; 16,67 ms de frame time como referencia a 60 FPS. No fijar umbrales de aprobación definitivos antes de la línea base. 500 vs 500 no se declara logrado hasta que la partida completa se ejecute con estados individuales y resultado válido. Distinguir resultados de laboratorio y del juego real.

## 4. Arquitectura: simple al principio, escalable por diseño

Aplicar arquitectura orientada a datos donde aporte valor. Evitar herencia profunda, patrones por moda y abstracciones prematuras. Los módulos siguientes definen responsabilidades, no obligan a crear todos los ensamblados o servicios en el primer día.

| Módulo | Responsabilidad |
|---|---|
| Core / Simulation | Estado autoritativo, ticks, identificadores, reloj, reglas de partida |
| Input / Control | Intenciones de humano, IA y futura entrada remota por contrato común |
| AI | Decisión local, agrupaciones, navegación y planificación abstracta de objetivos |
| World | Escenario, geometría, obstáculos, sectores y eventos del entorno |
| Characters | Estado individual, representación, animación y roles |
| Gameplay | Interacciones, daño ficticio, objetivos y condiciones de victoria |
| Vehicles | Estado, ocupación de puestos y física de juego |
| Presentation | Cámara, gráficos, audio, HUD y efectos; consume estado/eventos |
| Content | Catálogos, definiciones de unidades, mapas y validación |
| Persistence | Guardado, versiones de esquema y eventos para futuras repeticiones |
| Networking | Contratos mínimos desde el inicio; transporte y sincronización más adelante |
| Tools / QA | Benchmarks, editores, pruebas, validadores y perfiles |

- Estado de simulación y presentación desacoplados: no usar el objeto gráfico como única fuente de verdad.
- Identificadores estables, estado serializable, semilla reproducible donde sea posible y contratos de datos versionables. No exigir determinismo bit a bit a físicas de terceros sin demostrarlo.
- Entrada unificada: un humano puede asumir una entidad antes controlada por la IA, sin duplicar lógica de gameplay.
- Frecuencia de simulación desacoplada del render; presupuestos de actualización y colas de trabajo medibles. Definir cadencias mediante profiling.
- Evitar búsquedas todos-contra-todos O(N²) innecesarias: partición espacial, consultas acotadas y datos compartidos; emplear pooling, instancing, niveles de detalle de simulación, gráficos y audio. Validar que el ahorro no elimine entidades ni altere injustamente las reglas.
- IA por niveles: intención de grupo, estado individual, navegación y representación. Separar decisiones de alto nivel de animación y efectos. Construir pruebas de invariantes y escenarios de bloqueo/atasco.
- Destrucción y terreno: comenzar por variantes modulares predefinidas y actualización localizada de colisiones/navegación; no iniciar un motor voxel global. Profundizar solo si las mediciones lo permiten.
- Futuro online: autoridad del servidor, validación de acciones, replicación por relevancia, interpolación y transferencia de control como objetivos. No prometer 1.000 clientes humanos; 1.000 participantes combinados es meta de investigación. Primero validar una partida offline, después pruebas de red pequeñas y crecimiento medido.

## 5. Hoja de ruta con puertas de aceptación

Cada fase se completa con una build o artefacto verificable, instrucciones de reproducción, pruebas relevantes, limitaciones y resultados reales. Una fase bloqueada no se marca como completada. Los siguientes números son prioridades, no fechas ni promesas.

| Fase | Entregable | Puerta de aceptación |
|---|---|---|
| F00 | Auditoría, Git local, documentación, backlog y benchmark común | Estado real identificado; archivos legibles; primer candidato razonado; sin dependencias de pago |
| F01 | Comparativa técnica y elección del motor | Benchmarks ejecutados o ausencias explícitas; ADR con evidencia y riesgos; proyecto mínimo reproducible |
| F02 | Simulación abstracta de dos equipos | Entidades individuales, semilla, objetivos, finalización sin jugador; escalado 100→250→500→1.000 con mediciones |
| F03 | Primera partida FPS/TPS | Control básico, cámara, transferencia humano/IA, menú, condiciones de victoria, reinicio; build Windows |
| F04 | IA colectiva y estados de personaje | Grupos, órdenes abstractas, moral, refuerzos y estadísticas; pruebas de invariantes y estabilidad |
| F05 | Belchite bloqueado en geometría provisional | Escenario navegable, procedencia de datos, rendimiento y escala revisados; no falsa reconstrucción histórica |
| F06 | Belchite histórico y dirección artística | Catálogo de recursos auditado; ambientación, audio y modelos originales/licenciados; partida completa |
| F07 | Vehículos terrestres y tripulaciones | Ejemplo funcional por categoría prioritaria; control IA/humano y ocupación consistente |
| F08 | Entorno modificable, sanidad y logística | Cambios locales coherentes en representación, colisión y navegación; guardas de rendimiento |
| F09 | Aviación, artillería y meteorología | Gameplay accesible, IA compatible, perfiles de rendimiento y pruebas de regresión |
| F10 | Sandbox, editor, guardado y repeticiones | Configuraciones y partidas reproducibles; validación de datos; cámara libre/cinematográfica |
| F11 | Más escenarios históricos y mods | Proceso repetible de creación de contenido; documentación de licencias y formato de mods |
| F12 | Cooperativo y PvP experimental | Servidor autoritativo, clientes pequeños, sustitución de bots, pruebas de red y escalado gradual |
| F13 | Optimización, QA y posible distribución | Build estable, licencias, instalación, accesibilidad y decisiones de distribución revisadas |

La prioridad absoluta es F00–F03. No invertir en modelos definitivos, mapas detallados, aviación, editor avanzado, destrucción compleja ni red real antes de validar el núcleo. F05–F13 pueden cambiar de orden si la evidencia lo justifica. La campaña estratégica está excluida.

## 6. Desarrollo compartido: Claude Code principal, Codex de relevo

### 6.1 Autoridad y continuidad

El usuario dirige el producto. Claude Code es el desarrollador principal. Codex (OpenAI) es desarrollador de relevo con capacidad de implementar, probar, corregir y continuar cualquier tarea, especialmente cuando Claude agote su cuota. Claude puede retomar el trabajo cuando recupere disponibilidad. No se asignan tareas exclusivas a un proveedor. ChatGPT web puede revisar y planificar con acceso al repositorio autorizado, pero no fingirá que ejecuta el motor en el PC; las pruebas de GPU se realizan con un agente local en Windows.

GitHub privado es la fuente de verdad compartida, no los chats, la memoria de los agentes ni archivos no versionados. Usar preferentemente el mismo checkout local en Windows para alternar agentes; si se trabaja desde entornos distintos, sincronizar por Git. Verificar acceso independiente a GitHub y permisos de escritura antes de asumirlos. No compartir credenciales, tokens ni claves entre agentes. No usar APIs de pago para orquestación, ni automatizar eludir cuotas. El orquestador activa el relevo entre proveedores cuando detecta una limitación de cuota inequívoca; el relevo manual queda como alternativa. No eludir límites ni reintentar solicitudes rechazadas por seguridad. No esperar al límite de consumo para guardar avances: cada microtarea debe quedar recuperable.

### 6.2 Estructura mínima compartida

```text
Frente1936/
  CLAUDE.md                # guía maestra compartida
  AGENTS.md                # entrada de Codex; remite a la guía maestra
  README.md                # instalación, ejecución, estado
  docs/
    STATUS.md              # estado verificable, rama activa y tarea siguiente
    BACKLOG.json           # cola canónica procesable por el orquestador
    BACKLOG.md             # vista generada de la cola, no segunda fuente de verdad
    MODEL_POLICY.md        # perfiles, disponibilidad y evidencias
    models.json            # mapeo validado de perfiles por proveedor
    HANDOFF.md             # relevo actual, contexto mínimo, comandos y bloqueos
    PERFORMANCE.md         # protocolo y resultados reales
    GAME_DESIGN.md         # decisiones de producto cuando sea necesario
    TECHNICAL_DESIGN.md    # arquitectura vigente
    HISTORICAL_RESEARCH.md # fuentes, incertidumbre y criterios
    ASSET_LICENSES.md      # registro de recursos y licencias
    decisions/             # ADRs fechadas, con evidencia
  benchmarks/              # casos, scripts y resultados reproducibles
  game/                    # proyecto elegido; estructura nativa del motor
  tools/
    orchestrator/           # gestor local y adaptadores CLI
  START.bat                # iniciar modo automático
  PAUSE.bat                # pausa segura entre tareas
  RESUME.bat               # reanudar
  STATUS.bat               # consultar estado
  STOP.bat                 # solicitar parada segura
  tests/                   # pruebas, cuando corresponda
```

Crear solo archivos necesarios; no generar cientos de tickets especulativos. `STATUS.md` describe la realidad; `BACKLOG.json` es la cola canónica; `BACKLOG.md` es su vista generada; `HANDOFF.md` es el punto de entrada operativo; los ADR registran decisiones justificadas. `CLAUDE.md` es la guía común. `AGENTS.md` no duplicará esta guía. Si existe una contradicción, aplicar la última decisión explícita del usuario y registrar el cambio; no improvisar acuerdos.

### 6.3 Política de modelos y consumo

Cada tarea recibe un perfil antes de empezar. Seleccionar el modelo más económico en consumo que pueda resolverla con fiabilidad; no reducir calidad si aumenta el riesgo de rehacer trabajo. Los perfiles son entradas operativas del orquestador; los identificadores concretos dependen del cliente y la suscripción.

| Perfil | Tipo de trabajo | Claude Code | Codex |
|---|---|---|---|
| LIGERO | Documentación, formato, cambios mecánicos, inventario | Haiku si disponible | Modelo rápido incluido o esfuerzo bajo |
| NORMAL (predeterminado) | Desarrollo, bugs, tests y revisión habitual | Sonnet | GPT-6.2 si está disponible en Codex, esfuerzo medio, o modelo de código recomendado por el cliente |
| COMPLEJO | Cambios difíciles, integración y diagnóstico | Sonnet con mayor esfuerzo; Opus si necesario | Modelo principal, esfuerzo alto |
| CRITICO | ADR de motor, simulación masiva, concurrencia, rendimiento, red y errores persistentes | Opus | Modelo de razonamiento más capaz incluido, esfuerzo alto; máximo solo si justificado |

Verificar modelos y niveles de esfuerzo admitidos por el cliente local y plan del usuario. Preferir alias soportados (por ejemplo sonnet/haiku/opus cuando proceda) en lugar de IDs de versión frágiles. No cambiar el modelo mediante APIs de pago, no almacenar claves y no asumir que el agente puede cambiar su propio modelo durante una sesión. El orquestador inicia una ejecución nueva por microtarea con el modelo y esfuerzo explícitos. Si falta un perfil válido, aplica solo un sustituto incluido y previamente validado o bloquea la tarea; no solicita cambios manuales de modelo en condiciones normales. No cambiar de modelo por cada archivo. Registrar perfil recomendado y modelo real solo si es conocido; no inventar consumo ni cuotas. Consultar documentación oficial de Claude Code (https://code.claude.com/docs/en/model-config) y Codex (https://developers.openai.com/codex/) cuando cambien las opciones.

### 6.4 Git y sincronización obligatorios

- `main` contiene trabajo integrado y verificable; una rama por tarea (`task/Fxx-NNN-descripcion`) contiene cambios en curso. El relevo continúa **la misma rama y tarea**, no crea una implementación paralela.
- Antes de editar: comprobar `git status --short --branch`, remoto, rama, HEAD y cambios del usuario; `git fetch` si hay acceso. Si existen cambios no reconocidos, preservar y revisar; no hacer pull, reset o checkout que los sobrescriba. Actualizar con fast-forward cuando proceda y no haya cambios incompatibles. No asumir que una rama local es la última.
- Solo un agente escritor por tarea y checkout. Si el otro agente revisa, hacerlo sin editar la rama activa. Registrar el propietario activo de la tarea y su relevo en HANDOFF/issue. Un bloqueo documental no es un bloqueo distribuido: el orquestador debe adquirir un bloqueo local exclusivo y comprobar el estado de la rama remota antes de escribir; no iniciar sesiones manuales escritoras simultáneas.
- Una vez autorizado el remoto privado, subir cada checkpoint recuperable a la rama de tarea. No dejar el único avance en un chat o un directorio temporal. Commits de WIP identificados como tales son aceptables en la rama, nunca como integración validada en main. No subir secretos, datos personales, cachés ni binarios de build.
- Completar con pruebas y revisión del diff; abrir PR si se dispone de permisos. Integrar únicamente cambios verificados bajo la política de aprobación del usuario. No exigir revisiones de ambos agentes si uno está sin cuota; registrar si falta revisión cruzada. No hacer force push ni borrar ramas sin autorización.
- Usar GitHub Issues/PRs como apoyo cuando sea práctico; evitar una segunda cola contradictoria. BACKLOG.json/HANDOFF versionados siguen siendo suficientes para continuar. Guardar evidencia pequeña (logs filtrados, métricas, comandos); para artefactos voluminosos usar scripts de reconstrucción, hashes y referencias, sin adquirir almacenamiento de pago.
- Si falta acceso remoto, hacer checkpoint local cuando sea seguro, registrar que NO se ha sincronizado y explicar cómo recuperarlo. No afirmar que GitHub contiene cambios no subidos. Si se agota la cuota abruptamente, el siguiente agente debe inspeccionar primero el árbol local y la rama remota, comparar y recuperar el último checkpoint sin borrar cambios.
- Usar .gitignore del motor; fijar versiones de paquetes, editor y herramientas cuando se conozcan. No contratar Git LFS ni CI de pago; revisar límites antes de activar LFS o Actions. No guardar datos personales de la máquina en el remoto; redactar rutas/usuarios sensibles.

### 6.5 Microtareas y presupuesto de trabajo

Cada tarea implementa una sola mejora con una prueba reproducible, normalmente unos 15–45 minutos de trabajo estimado, no una promesa de duración. Si necesita múltiples subsistemas, una migración grande o más contexto del previsto, dividirla antes de seguir. Las investigaciones y decisiones también se subdividen. Evitar refactorizaciones no relacionadas.

Formato obligatorio:

```text
ID: Fxx-NNN
Título:
Prioridad y dependencias:
Perfil: LIGERO | NORMAL | COMPLEJO | CRITICO
Objetivo y fuera de alcance:
Archivos previstos:
Criterios de aceptación verificables:
Pruebas / comandos:
Estado: PENDIENTE | EN CURSO | BLOQUEADA | HECHA
Agente activo / rama:
Evidencia:
Siguiente microtarea:
```

Mantener preparadas las próximas 3–8 microtareas, con dependencias y perfil, sin diseñar centenares por anticipado. Ejemplos iniciales (ajustar tras auditoría): F00-001 auditoría y Git; F00-A01–A04 automatización; F00-002 protocolo de benchmark; F01-001 proyecto mínimo del primer motor; F01-002 renderizado de entidades; F01-003 actualización de estados; F01-004 navegación de prueba; F01-005 medición integrada. No confundir estos ejemplos con tareas ya realizadas.

### 6.6 Bucle de trabajo y relevo

1. Leer guía, STATUS, BACKLOG, HANDOFF y ADR relevantes; verificar Git y recuperar la rama activa.
2. Si hay tarea incompleta, continuarla; de lo contrario elegir la siguiente desbloqueada. Confirmar perfil y criterios. No releer todos los archivos innecesariamente.
3. Implementar un incremento pequeño, con cambios focalizados. Ejecutar pruebas o benchmark aplicables. No dar por verificado lo que no se pudo ejecutar.
4. Revisar diff y actualizar estado. Hacer checkpoint local y, si autorizado y disponible, push de la rama. Registrar comandos, resultados y pasos restantes. Si se detecta un fallo que requiere otra tarea, crearla sin ocultar el bloqueo.
5. Actualizar HANDOFF con el contexto mínimo; guardar cambios antes de finalizar. Detenerse al completar la tarea o al llegar a un punto seguro de pausa. Cada proceso de agente termina tras una microtarea; el orquestador, no el agente hijo, selecciona e inicia automáticamente la siguiente. La orden de inicio del usuario autoriza una secuencia acotada de tareas permitidas, una por una y con checkpoints. Pausar ante bloqueos, permisos no concedidos o límites configurados.

Contenido mínimo de HANDOFF.md (actualizar, no acumular historiales interminables):

```text
Tarea actual / estado / agente activo:
Rama activa y último checkpoint conocido (SHA verificable si procede):
Estado de sincronización remoto (comprobado / pendiente):
Objetivo y aceptación pendiente:
Archivos modificados y motivo:
Comandos ejecutados y resultados reales:
Fallos, limitaciones y cambios no verificados:
Siguiente acción exacta y perfil recomendado:
```

El SHA del commit que contiene HANDOFF no puede conocerse antes de crearlo; registrar el checkpoint anterior o usar la salida de Git/PR para verificar el HEAD real, sin bucles de commits autorreferenciales. Si la sesión finaliza abruptamente, HANDOFF puede estar desactualizado: el estado de Git y los resultados reales prevalecen. No inventar un traspaso exitoso. Al recibir «continúa», el agente debe trabajar desde estos archivos sin pedir al usuario que repita el diseño.

## 6.7 Requisito prioritario: desarrollo automático por tareas y modelos

**Resultado deseado:** tras una configuración inicial y un único inicio explícito, el usuario no selecciona manualmente tareas, modelos ni esfuerzos, ni escribe «continúa» después de cada tarea. Claude Code es el ejecutor preferente y Codex CLI su relevo. El gestor es local, no una API de IA propia, no ChatGPT web ni un servicio en la nube. Sigue funcionando solo mientras el equipo y proceso estén activos, dentro de límites y permisos explícitos.

### Selección real de modelos

Usar las CLI oficiales y sus opciones documentadas. Claude puede delegar en subagentes con `model: haiku`, `model: sonnet` o `model: opus` en `.claude/agents/`; la delegación es dependiente del contexto. `opusplan` puede servir para planificación/ejecución si el cliente y plan lo admiten. Ninguno sustituye al selector determinista por microtarea. No asumir que escribir una instrucción cambia el modelo principal de una sesión.

Ejemplos de invocaciones, no comandos a ejecutar ciegamente; verificar `--help`, disponibilidad, permisos y autenticación local antes de automatizarlas:

```powershell
claude -p --model haiku --output-format json "Tarea LIGERO: ..."
claude -p --model sonnet --output-format json "Tarea NORMAL: ..."
claude -p --model opus --output-format json "Tarea CRITICO: ..."
# Codex: sustituir ID_VALIDADO y ESFUERZO_VALIDADO por valores reales
codex exec --model ID_VALIDADO -c 'model_reasoning_effort="ESFUERZO_VALIDADO"' --json "Tarea ..."
```

Consultar documentación oficial: https://code.claude.com/docs/en/model-config , https://code.claude.com/docs/en/sub-agents , https://code.claude.com/docs/en/cli-reference , https://developers.openai.com/codex/cli/reference/ . Verificar condiciones vigentes de suscripciones y ejecución no interactiva. No utilizar claves de API facturadas aparte, créditos adicionales, sesiones paralelas para aumentar cuota, ni mecanismos para evitar límites. Si no es posible verificar autenticación mediante la suscripción, no lanzar el proveedor. No registrar tokens ni volcar variables de entorno sensibles. No asumir que una cuenta concreta dispone de todos los modelos.

### Cola estructurada y control del gestor

- Implementar en Python estándar o PowerShell, elegir el que ya esté instalado y sea más sencillo de probar. Sin bases de datos, servicios web ni paneles complejos para el MVP.
- `docs/BACKLOG.json` será la única cola editable: versión de esquema, id estable, título, prioridad, dependencias, perfil, objetivo, fuera de alcance, pruebas, aceptación, estado, intentos, rama, bloqueos y referencias a evidencia. Validar IDs únicos, dependencias existentes, ciclos, estados y perfiles. Generar vista Markdown desde JSON. Mantener 3–8 microtareas concretas listas y una tarea de planificación acotada cuando se agoten; no generar trabajo ilimitado fuera de la fase autorizada.
- `docs/models.json` contiene perfiles LIGERO/NORMAL/COMPLEJO/CRITICO, alias Claude, esfuerzo si soportado, modelo y esfuerzo Codex verificados, sustitutos permitidos. Registrar la diferencia entre modelo solicitado y modelo observado. No fijar IDs de Codex inventados; si no está instalado o autenticado, dejarlo no disponible hasta verificarlo.
- Una tarea activa, un proceso escritor y un bloqueo exclusivo por repositorio local. Estado durable de intento antes de invocar el proceso y al salir. No romper bloqueos activos ni confiar en un PID obsoleto sin comprobación. Comprobar remoto, rama, cambios existentes y permisos. Recuperar la tarea incompleta antes de elegir una nueva.
- Elegir tareas desbloqueadas por prioridad y orden estable. Crear prompt breve con ID, requisitos, pruebas y referencias a documentos; evitar reenviar conversaciones gigantes. Cada proceso debe limitarse a su microtarea y devolver resultado estructurado. El gestor verifica la salida, los criterios de aceptación automatizables, el estado real de Git y la evidencia; código de salida cero no basta. Las verificaciones que necesiten juicio humano se quedan pendientes, no se marcan aprobadas automáticamente.
- El gestor realiza o verifica commits/push autorizados y el checkpoint de relevo. Registrar avance parcial como WIP en rama de tarea. No integrar en main si falta la aprobación prevista por la política del repositorio. Antes de continuar, comprobar que el estado de cola y evidencia es recuperable desde Git. Si una aprobación de integración bloquea dependencias, pausar o seleccionar otra tarea realmente independiente.
- Usar permisos mínimos del workspace y sandbox; no `--dangerously-skip-permissions`, `--yolo` ni acceso ilimitado. Configurar solo permisos necesarios con aprobación inicial. Parar ante solicitudes de credenciales, instalaciones privilegiadas, operaciones destructivas, cambios de coste, acceso ajeno al repositorio, o decisiones que excedan la autorización. No ocultar solicitudes de aprobación.

### Relevo, errores y consumo

Clasificar resultados: DONE, PARTIAL, TEST_FAILED, QUOTA_EXHAUSTED, AUTH_REQUIRED, MODEL_UNAVAILABLE, TRANSIENT_ERROR, APPROVAL_REQUIRED, SAFETY_REFUSAL, UNKNOWN. Basarse en códigos, eventos y mensajes reales de la CLI; no confundir un error de compilación o rechazo de seguridad con falta de consumo. No reintentar una negativa de seguridad en otro proveedor. No adivinar tiempos de renovación.

Si la cuota Claude se agota inequívocamente, preservar cambios y checkpoints y continuar la misma tarea mediante Codex si está autenticado y disponible. Si ambos agotan cuota, detenerse o esperar solo a un tiempo de reinicio informado oficialmente con un límite configurado y sin sondeo agresivo. Volver a Claude entre tareas, cuando exista señal fiable de disponibilidad o tras un único intento normal al llegar a un tiempo de reinicio conocido; si no hay señal, mantener Codex hasta pausa/reinicio voluntario. Las cuotas son compartidas según cada plan; cambiar de modelo no garantiza cuota nueva.

Para un fallo de pruebas, máximo dos intentos correctivos por tarea inicialmente, con un único escalado justificado si procede. Fallos transitorios: reintento acotado y espera incremental; errores desconocidos o falta de permisos: pausa con informe. No escalar por defecto ni intentar esquivar limitaciones. Presupuesto por ejecución inicial: máximo 5 microtareas o 90 minutos de funcionamiento, configurable por el usuario; al alcanzar el límite se detiene de forma segura. No matar un proceso a mitad de escritura salvo necesidad; conservar cambios recuperables. Configurar límites de intentos, tiempo por tarea y ejecución, y una lista de fases permitidas (inicialmente F00 y F01). No activar ejecución permanente ni inicio con Windows por defecto. START/RESUME son acciones explícitas.

### Microtareas de implantación (antes de F00-002)

| ID | Dependencia | Perfil | Entregable y aceptación |
|---|---|---|---|
| F00-A01 | F00-001 | NORMAL | Esquema de cola, selector puro y configuración de perfiles; tests de prioridades, dependencias, ciclos y recuperación de tarea activa. |
| F00-A02 | F00-A01 | NORMAL | Adaptadores Claude/Codex con argumentos seguros, salida estructurada y autenticación verificada cuando exista; simulaciones de error y cuota, dry-run sin consumir IA; una prueba real pequeña por proveedor/modelo solo si disponible y autorizada. |
| F00-A03 | F00-A02 | NORMAL | Bucle acotado, bloqueo exclusivo, journal local, handoff, Git y comandos START/PAUSE/RESUME/STATUS/STOP; pruebas de interrupción, cambios sin commit, cuota, permisos y límites. |
| F00-A04 | F00-A03 | CRITICO | Prueba integral en entorno desechable local con adaptadores simulados, revisión de permisos y ejecución real mínima si ambos clientes están disponibles; documentar qué quedó realmente probado. Preparar inicio manual de la primera ejecución autónoma. |

No llamar recursivamente al propio orquestador desde un agente hijo; el proceso de arranque debe terminar antes de iniciar START.bat. Los tests simulados no prueban la detección real de cuotas; marcar esa capacidad como no verificada hasta disponer de una señal real. Si falta Codex, el flujo Claude puede quedar listo y el adaptador Codex se conserva deshabilitado; no fingir relevo probado. Mantener el orquestador pequeño y centrado en el videojuego; no convertirlo en otro producto.

### Comandos de usuario

START.bat inicia la cola permitida; PAUSE.bat solicita pausa al finalizar la tarea actual; RESUME.bat retoma desde el checkpoint; STATUS.bat muestra tarea, modelo, estado, pruebas y bloqueos; STOP.bat solicita parada segura. Incluir dry-run que no invoca modelos ni modifica el repositorio. Los registros locales detallados se excluyen de Git si contienen datos sensibles; subir únicamente resúmenes redactados y evidencia necesaria. El usuario no debe cambiar modelos manualmente en funcionamiento normal.

## 7. Primera sesión: empezar poco a poco (F00-001)

Esta es la primera tarea autorizada. Después de su checkpoint, continuar secuencialmente con las microtareas de automatización del apartado 6.7. No crear un juego completo en la primera ejecución. No ejecutar el bucle autónomo hasta validar sus controles y hasta que el usuario lo inicie explícitamente.

**Objetivo:** establecer una base local reproducible, conocer el entorno y dejar listo el relevo. Para mantener la primera tarea pequeña, el protocolo de benchmark detallado se mueve a F00-002.

### Acciones

- Comprobar directorio actual, si existe Git/proyecto previo y si el usuario tiene cambios. No reutilizar ni modificar el repositorio del mod de HOI4.
- Identificar hardware y sistema usando consultas locales no destructivas; en Windows puede utilizarse PowerShell/CIM si está disponible. Detectar Git, .NET y motores instalados/versiones; no inventar información ni asumir acceso a la RTX en el entorno si Claude corre en remoto.
- Crear o actualizar únicamente la documentación base imprescindible: `README.md`, `AGENTS.md`, `docs/STATUS.md`, `docs/BACKLOG.json`, su vista `docs/BACKLOG.md`, `docs/HANDOFF.md` y un `docs/PERFORMANCE.md` inicial sin resultados inventados. Conservar este documento completo en la raíz. Reutilizar información sin duplicar innecesariamente.
- Dejar en el backlog F00-A01 a F00-A04 y F00-002, con F00-002 dependiente de F00-A04, para definir el benchmark común concreto después de validar la automatización. En F00-001 solo registrar objetivos, herramientas y requisitos mínimos, sin ejecutar benchmarks ni crear escenas.
- Proponer un primer candidato a benchmark según herramientas disponibles, experiencia y evidencia documental. No cerrar todavía la decisión del motor. No descargar varios motores, instalar paquetes masivos ni crear varios proyectos sin revisar el impacto.
- Verificar los archivos y scripts creados, revisar Git y registrar resultados. Si el prompt autoriza crear y usar el remoto privado, comprobar autenticación, crear/reutilizar el repositorio y sincronizar el checkpoint sin exponer datos. Dejar F00-A01 como próxima tarea: definir cola y perfiles automáticos. F00-002 queda detrás de F00-A04.

### Criterios de aceptación de F00-001

- Carpeta y estado Git reales identificados; proyecto previo preservado.
- Hardware y herramientas detectadas o marcadas como desconocidas, con motivo.
- Documentación de arranque presente y coherente con este documento, incluyendo exclusión de campaña.
- Objetivos del benchmark registrados; protocolo detallado pendiente en F00-002 (después de F00-A04); ningún resultado inventado.
- HANDOFF actualizado y checkpoint local creado si es seguro; remoto privado sincronizado si se autorizó y hay acceso, o bloqueo explícito.
- Backlog inicial priorizado, con dependencias y una sola tarea siguiente clara.
- Ninguna instalación invasiva, gasto, publicación pública ni promesa de rendimiento.

### Salida esperada al terminar

```text
Tarea: F00-001
Estado: HECHA / BLOQUEADA / PARCIAL
Entorno detectado:
Archivos creados o modificados:
Comprobaciones ejecutadas y resultados reales:
Decisiones provisionales y motivo:
Limitaciones / bloqueos:
Próxima tarea: F00-A01
Cómo continuar:
```

Si todo está vacío, inicia el repositorio local y prepara estos archivos. Si hay un proyecto existente, intégralos respetando su trabajo. Si falta motor, no te limites a recomendar comprar uno: indica las opciones gratuitas y el siguiente paso de instalación autorizado, mientras completas lo que sí se pueda. No simules una ejecución de Windows desde un entorno remoto que no tiene acceso al equipo.




---

## Anexo A — Contenido inicial de AGENTS.md

# Frente 1936 — entrada de Codex

Lee `CLAUDE.md` completo: es la guía maestra común y vinculante de este proyecto. Claude Code es desarrollador principal; Codex es desarrollador de relevo con las mismas capacidades y criterios de aceptación. No limitarse a revisar.

Antes de editar, lee `docs/STATUS.md`, `docs/BACKLOG.json`, `docs/HANDOFF.md` y ADR relevantes; verifica Git local y remoto. Continúa la rama y microtarea activa, preservando cambios del usuario. Si no existe documentación de estado, ejecuta F00-001. Un solo escritor a la vez.

Aplica el perfil de modelo indicado por la tarea (NORMAL por defecto, esfuerzo medio si disponible). No uses APIs de pago ni cambies modelos sin soporte del cliente. Implementa, prueba, registra evidencia, actualiza el handoff y crea un checkpoint; sube al remoto privado si está autorizado. No finjas pruebas ni sincronización. Termina el proceso hijo al cerrar la microtarea; el orquestador iniciará la siguiente automáticamente si está en modo activo y no hay bloqueos. No implementar campaña estratégica.

Si trabajas en remoto sin acceso al PC, no declares haber medido su GPU ni ejecutado allí el juego. Deja instrucciones reproducibles para la prueba local.


## Anexo B — Prompts compartidos de arranque y relevo

# Prompts de Frente 1936

## Arranque (Claude Code, una vez)

Lee íntegramente CLAUDE.md y AGENTS.md. Eres el desarrollador principal de Frente 1936. Codex será desarrollador de relevo cuando se agote tu cuota y podrá continuar cualquier tarea. GitHub privado será nuestra única fuente de verdad compartida. Te autorizo a crear o reutilizar exclusivamente el repositorio privado Fizzmola/Frente1936 si tienes acceso a esa cuenta, y a subir los archivos del proyecto y checkpoints a sus ramas, sin publicar nada ni subir secretos o datos personales. Si no tienes acceso, prepara Git local y explica el bloqueo. No crees un segundo repositorio ni cambies la visibilidad.

Usa Sonnet como perfil NORMAL si está disponible. Empieza por F00-001 y continúa con F00-A01 a F00-A04, cada una con su checkpoint, para implementar y probar la automatización. No instales motores ni construyas mapas aún. Al terminar el gestor, muestra sus pruebas, los bloqueos y cómo iniciar START.bat. No lances un bucle autónomo real hasta que el usuario lo inicie. No uses APIs de pago.

## Continuación o relevo (Claude Code o Codex)

Continúa Frente 1936 desde el repositorio existente. Lee CLAUDE.md, AGENTS.md, docs/STATUS.md, docs/BACKLOG.json y docs/HANDOFF.md. Verifica Git local y remoto; recupera la rama y tarea activa, preservando los cambios del usuario y del otro agente. Si quedó incompleta, continúa esa misma tarea; si no, toma la siguiente desbloqueada. Usa el perfil de modelo recomendado. Implementa una microtarea, ejecuta pruebas, documenta resultados reales, actualiza HANDOFF y STATUS, guarda checkpoint y sincroniza la rama privada si está autorizado. Termina la ejecución individual al cerrar la microtarea o ante un bloqueo real; si te invocó el orquestador, devuelve el resultado estructurado para que este continúe. No amplíes alcance ni rehagas trabajo sin motivo.

## Pausa voluntaria antes de cambiar de agente

No empieces otra tarea. Guarda el estado recuperable de la actual, ejecuta las comprobaciones que procedan, registra qué queda pendiente, actualiza HANDOFF y STATUS, crea un checkpoint seguro y sincroniza la rama privada si tienes acceso. Indica rama, último commit comprobado y siguiente acción. No marques como HECHA una tarea incompleta.


**FIN DEL MANDATO. Ejecuta primero F00-001; prepara después F00-A01 a F00-A04 progresivamente. Valida el gestor antes de entregar START.bat. Tras el inicio explícito del usuario, el gestor seleccionará tareas y modelos sin intervención manual rutinaria.**
