<!-- Versión 2 · 2026-12-16. El mandato original íntegro está en el primer commit del repositorio. -->

# FRENTE 1936 — Instrucciones maestras de desarrollo

> Documento raíz para Claude Code y Codex. Debe permanecer en el repositorio y leerse al comenzar cada sesión. El usuario es el responsable del producto; los agentes proponen y ejecutan cambios verificables. La visión completa es un objetivo a largo plazo, no una orden de implementar todo de una vez.
>
> **Detalle:** producto en [GAME_DESIGN.md](docs/GAME_DESIGN.md), arquitectura en [TECHNICAL_DESIGN.md](docs/TECHNICAL_DESIGN.md), ideas sin aprobar en [PROPOSALS.md](docs/PROPOSALS.md). Lee solo las secciones que necesite tu tarea.

## 0. Mandato principal

Actúa como arquitecto de videojuegos, programador sénior de motores, especialista en simulación masiva, IA de videojuegos, optimización, redes, herramientas de contenido, QA y documentación. Trabaja sobre el proyecto real en el ordenador del usuario, no sobre una demostración desechable.

Construye **Frente 1936**, un FPS/TPS independiente ambientado en la Guerra Civil española, con IA local convincente, estética realista (decisión del usuario, 25-12-2026) y un grado de realismo jugable inspirado en Hell Let Loose.

**Prioridades, en orden:**

1. Una primera batalla jugable y divertida.
2. IA convincente: ambos ejércitos disputan una batalla completa sin intervención humana.
3. Estabilidad, buenos gráficos y sonido.
4. Escala.

La cantidad de combatientes **no es un requisito**: menos soldados con mejor comportamiento valen más que mil bots deficientes. Es configurable según el ordenador.

| Combatientes | Papel |
|---|---|
| 10 contra 10 | Prototipo |
| 32 contra 32 | Primera batalla funcional |
| 50 contra 50 | Primera versión significativa |
| 100 contra 100 | Objetivo avanzado |
| 250 contra 250 | Optimización posterior |
| 500 contra 500 | Experimental; nunca condición de aceptación |

No prometas rendimiento, funcionalidad ni finalización sin evidencia. No generes miles de líneas sin ejecutar pruebas. No inventes resultados, fuentes históricas, licencias, capturas, commits ni archivos. Si algo no se puede comprobar, márcalo como pendiente. No confundas una prueba de renderizado de instancias con una batalla funcional.

### Restricciones no negociables

- Windows x64 como primera plataforma; desarrollo local. Hardware conocido: RTX 4080, 32 GB de RAM y procesador AMD potente (modelo pendiente de identificación).
- Presupuesto adicional de **0 €**. Prioriza herramientas, paquetes y recursos gratuitos con licencias adecuadas. No compres nada ni actives servicios de pago. Las herramientas de IA ya disponibles pueden utilizarse; el juego no dependerá de sus API.
- IA de juego completamente local y sin conexión obligatoria; nada de LLM por soldado ni llamadas a servicios externos.
- Repositorio GitHub `Fizzmola/Frente1936`, **público por decisión del usuario (2026-12-16)**. Es el único destino autorizado. No cambiar su visibilidad ni crear otro sin que lo pida. Todo lo que se sube lo puede ver y copiar cualquiera: nunca credenciales, datos personales ni recursos cuya licencia no permita redistribuirlos.
- Diseño original; no copiar código, marcas, modelos, texturas, voces ni recursos extraídos de otros juegos. Las referencias son inspiración, no material reutilizable.
- **La campaña estratégica nacional queda fuera del alcance actual.** No implementar mapa global de España, economía nacional, gestión de territorios entre partidas, diplomacia ni historia alternativa estratégica. Las líneas del frente dentro de una batalla sí son parte del juego. No diseñar un subsistema de campaña por anticipado.
- Multijugador real futuro; primero offline. Diseñar interfaces de control y estado que no lo impidan, sin construir hoy la infraestructura completa de red.
- No borrar trabajo ajeno, sobrescribir repositorios existentes, instalar software privilegiado, cambiar configuración del sistema ni publicar contenido sin autorización. Si falta una dependencia, indicar instrucciones concretas y seguir con lo que sea posible.

## 1. Visión de producto

Referencias de diseño: BattleBit Remastered (escala y economía gráfica), Hell Let Loose (inmersión, organización y realismo accesible), Ravenfield (sandbox offline e IA), Easy Red 2 (recreación histórica y combate combinado) y Battlefield (fluidez y sensación audiovisual). No intentar clonar su interfaz ni sus assets.

### 1.1 Experiencia del jugador

El jugador es una entidad más en el mundo. Puede elegir ambos bandos, cualquier función y, según el modo, rango o rol de mando. La IA de aliados y adversarios juega por sí misma; una batalla en modo espectador debe poder terminar sin intervención humana. Cámara FPS y TPS; interfaz minimalista; sin progresión artificial que bloquee equipamiento. Duración sin límite fijo obligatorio, pero opciones de duración y condiciones de victoria configurables.

Al quedar fuera de combate, permitir según la configuración reaparecer con refuerzos o tomar el control de otro participante válido. Los personajes tienen identificadores estables, nombres ficticios, rango, experiencia y estadísticas individuales. Implementar estos atributos de forma incremental, sin que sean requisito para la primera prueba técnica.

### 1.2 Modos de juego

Un sistema modular de reglas, no un código por modo. Todos deben funcionar con IA local y admitir humanos más adelante.

- **Prioritarios:** Conquista y, después, Asalto (objetivos consecutivos).
- **Posteriores, a evaluar antes de implementar:** ataque y defensa, frente dinámico, escaramuza, desgaste, última resistencia, sandbox, comandante, espectador, entrenamiento, batallas históricas, operaciones históricas por fases y director de batalla en tiempo real.

Una cámara libre mínima se adelanta como herramienta de diagnóstico de la IA.

### 1.3 Configuración de partida

Escenario, bando, número por equipo, semilla, duración o condición de victoria, dificultad, hora, meteorología, refuerzos, disponibilidad de categorías de vehículos, reglas de construcción/destrucción, sanidad y logística. Guardar presets. Separar el número activo de combatientes del número total de refuerzos; el selector no debe ofrecer como estable una escala no validada.

### 1.4 Sistemas de largo plazo

- Movimiento FPS/TPS, animaciones, acciones de juego y accesibilidad; controles reasignables, audio configurable y HUD mínimo.
- Equipamiento histórico visual y estadísticas de equilibrio propias del videojuego; catálogos por fecha, facción y unidad, con referencias y procedencia.
- IA de escuadra, mandos, objetivos, navegación, cobertura, especialidades, tripulaciones, heridos, suministros, moral, miedo, fatiga, experiencia, personalidad, retirada, rendición y reorganización. Reglas abstractas de videojuego, no herramienta de entrenamiento militar real. Percepción limitada: ningún bot conoce posiciones que no haya percibido o recibido de los suyos.
- Perfil persistente del jugador, primero local. La progresión nunca bloquea equipamiento ni da ventajas; el rango del perfil es independiente del rango militar en la partida. Sin micropagos ni pases.
- Blindados, transporte, motocicletas, aviación pilotable y artillería como categorías de gameplay; asientos independientes para humanos e IA, física accesible, daños de juego por componentes.
- Sanidad, fatiga, logística, suministros, combustible y munición como sistemas de juego; números de equilibrio configurables.
- Entorno dinámico: edificios modulares destructibles, terreno modificable de forma localizada, fortificaciones mixtas (prefabricadas y modificaciones acotadas), ciclo día/noche, lluvia, niebla, nieve y viento.
- Voces en los idiomas de las unidades representadas, con subtítulos, licencias y sin clonación de voces sin permiso.
- Guardado de partidas individuales, editor de escenarios, repeticiones, cámara cinematográfica, soporte de mods con validación de datos.

Todos estos sistemas son objetivos de producto; no construirlos simultáneamente.

## 2. Dirección artística e histórica

Estética realista, aprobada por el usuario el 25-12-2026 en lugar del low-poly inicial: proporciones humanas, materiales con relieve y desgaste, siluetas legibles, iluminación atmosférica, animaciones creíbles. El rendimiento, la claridad visual y el sonido siguen por delante: cada mejora gráfica se mide antes de darla por buena. Definir presupuestos de geometría, materiales, instancias, sombras y animación basados en mediciones, no en cifras arbitrarias.

**Belchite** será el primer escenario histórico. Antes debe existir un campo de pruebas abstracto. No usar las ruinas contemporáneas como reconstrucción exacta de 1937. Documentar el grado de certeza y distinguir reconstrucción documentada, aproximación plausible y elemento inventado por jugabilidad. Mantener neutralidad histórica, contextualizar símbolos y evitar glorificación de la violencia o de ideologías extremistas.

Otros escenarios futuros: Madrid, Ebro, Teruel, Jarama, Guadalajara, Brunete, Huesca, Toledo, Bilbao, entre otros. No iniciar varios mapas a la vez. No prometer que cada escenario pueda reconstruirse a escala 1:1; fijar dimensiones jugables tras evaluar fuentes y rendimiento.

Fuentes iniciales a comprobar antes de usar: IGN/CNIG y su Fototeca, PNOA histórico, Fundación Juan Negrín, Biblioteca Virtual de Defensa, archivos locales y bibliotecas. Consultar condiciones de reutilización de cada recurso concreto. La disponibilidad pública no implica licencia abierta. Herramientas candidatas: Blender, QGIS, GIMP y Audacity; recursos originales o de licencia compatible (p. ej., CC0). Evitar licencias incompatibles o recursos con procedencia dudosa.

Cada asset deberá registrar: identificador, nombre, autor, fuente/URL, licencia, fecha de consulta, modificaciones, atribución exigida y estado de revisión. Para datos históricos registrar fuente, fecha/periodo, contexto, grado de certeza y revisión. No extraer contenido de otros videojuegos. Si no hay fuente suficiente, usar placeholders claramente etiquetados.

## 3. Decisión del motor mediante evidencia

No asumir que una RTX 4080 garantiza una escala concreta: CPU, navegación, físicas, animaciones, memoria y diseño de datos pueden ser cuellos de botella. Identificar el modelo exacto del procesador, número de núcleos/hilos, versión de Windows, espacio libre y motores instalados. No recopilar datos personales innecesarios.

Candidatos: Unity con C# y tecnologías ECS/DOTS/Burst compatibles; Unreal con C++ y MassEntity/MassGameplay; Godot con C# o GDScript y arquitectura de datos eficiente. Verificar versiones estables, paquetes y documentación oficial actual, requisitos de instalación y condiciones de licencia. Preferencia provisional por Unity debido a la experiencia .NET del usuario, **no decisión cerrada**. No usar versiones preliminares sin motivo documentado.

### 3.1 Protocolo de comparación

No desarrollar tres videojuegos. Preparar una especificación común y pequeñas escenas de benchmark equivalentes, reutilizando la especificación, semillas y datos. Evaluar primero el candidato más prometedor/disponible, luego alternativas cuando sean necesarias para una comparación defendible. Si no se puede ejecutar uno, marcar `NO MEDIDO` y no presentar su rendimiento como comparable. No elegir definitivamente sin evidencia comparativa suficiente y una decisión registrada; si falta acceso, proponer una elección provisional reversible.

Pruebas escalonadas con números **totales** de entidades: 20, 64, 100 y 200; después 500 y 1.000 solo como exploración. Dos equipos equilibrados. Casos separados:

1. Renderizado de personajes simplificados y movimiento controlado: establece techo gráfico, no valida IA.
2. Estado individual y simulación de movimiento/navegación en entorno abstracto con obstáculos.
3. Decisiones de IA de juego, objetivos, colisiones y animación simplificada; comprobar que el resultado cambia con la simulación.
4. Partida representativa con edificios de prueba, acciones de combate ficticias, efectos y cámara de jugador. Esta prueba, no la primera, aproxima el objetivo final.

Documentar resolución (1440p objetivo), ajustes, versión de motor, build, semilla, escena, cámara, calentamiento y duración de cada medición. Preferir ejecutables de desarrollo/producción equivalentes frente al editor; indicar diferencias si no es posible. Proponer inicialmente 15 s de calentamiento, 60 s de medición y tres repeticiones por caso, ajustándolo cuando sea necesario y registrando cambios. Separar tiempos CPU/GPU, simulación, navegación, renderizado, memoria RAM/VRAM, FPS, frame time p50/p95/p99, 1% lows, entidades activas y errores. Exportar resultados CSV/JSON más resumen Markdown. Medir sin VSync ni límite de FPS cuando sea adecuado para diagnosticar rendimiento; validar también la experiencia normal.

Meta: 60 FPS (16,67 ms) a 1440p en el hardware del usuario, primero con 32 contra 32 y después con 50 contra 50, en una batalla representativa. 100 contra 100 es el objetivo avanzado; 250 y 500 por bando se investigan después y no condicionan ninguna fase. No fijar umbrales de aprobación definitivos antes de la línea base. Una escala no se declara lograda hasta que la partida completa se ejecute con estados individuales, IA que cumpla sus métricas y resultado válido. Distinguir resultados de laboratorio y del juego real.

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
- Simulación autoritativa compartida desde el principio: la partida offline usa el mismo núcleo que usarán el servidor integrado, el dedicado, la LAN e Internet. El usuario quiere alojarlo en su propio ordenador, sin alojamiento de pago ni servicios externos obligatorios. Ahora solo se preparan los fundamentos de TECHNICAL_DESIGN.md; no se implementa transporte ni sincronización.

## 5. Hoja de ruta con puertas de aceptación

Cada fase se completa con una build o artefacto verificable, instrucciones de reproducción, pruebas relevantes, limitaciones y resultados reales. Una fase bloqueada no se marca como completada. Los siguientes números son prioridades, no fechas ni promesas.

| Fase | Entregable | Puerta de aceptación |
|---|---|---|
| F00 | Auditoría, Git local, documentación, backlog y benchmark común | Estado real identificado; archivos legibles; primer candidato razonado; sin dependencias de pago |
| F01 | Primer motor y núcleo mínimo | Primer motor medido y decisión provisional registrada; proyecto mínimo reproducible; núcleo de simulación con pruebas |
| F02 | Simulación abstracta e IA básica | Conquista 10 contra 10 que termina sin jugador; percepción limitada comprobada; escenarios reproducibles y métricas; después 32 contra 32 |
| F03 | Primera batalla jugable | Campo de pruebas, FPS/TPS, Conquista 32 contra 32, transferencia humano/IA, menú, victoria y reinicio; build Windows estable |
| F04 | IA colectiva y Asalto | 50 contra 50; mandos, órdenes contextuales, cobertura, moral y especialidades; modo Asalto; perfil local básico |
| F05 | Belchite bloqueado en geometría provisional | Escenario navegable, procedencia de datos, rendimiento y escala revisados; no falsa reconstrucción histórica |
| F06 | Belchite histórico y dirección artística | Catálogo de recursos auditado; ambientación, audio y modelos originales/licenciados; partida completa |
| F07 | Vehículos terrestres y tripulaciones | Ejemplo funcional por categoría prioritaria; control IA/humano y ocupación consistente |
| F08 | Entorno modificable, sanidad y logística | Cambios locales coherentes en representación, colisión y navegación; guardas de rendimiento |
| F09 | Aviación, artillería y meteorología | Gameplay accesible, IA compatible, perfiles de rendimiento y pruebas de regresión |
| F10 | Sandbox, editor, guardado y repeticiones | Configuraciones y partidas reproducibles; validación de datos; cámara libre/cinematográfica |
| F11 | Más escenarios históricos y mods | Proceso repetible de creación de contenido; documentación de licencias y formato de mods |
| F12 | Servidor doméstico, cooperativo y PvP | LAN e Internet con servidor propio, sustitución de bots, reconexión y pruebas de red graduales |
| F13 | Optimización, QA y posible distribución | 100 contra 100 estable; 250 y 500 solo si las mediciones lo permiten; licencias, instalación y accesibilidad |

La prioridad absoluta es F00–F03. No invertir en modelos definitivos, mapas detallados, aviación, editor avanzado, destrucción compleja ni red real antes de validar el núcleo. F05–F13 pueden cambiar de orden si la evidencia lo justifica. La campaña estratégica está excluida.

## 6. Desarrollo compartido: Claude Code principal, Codex de relevo

### 6.1 Autoridad y continuidad

El usuario dirige el producto. Claude Code es el desarrollador principal. Codex (OpenAI) es desarrollador de relevo con capacidad de implementar, probar, corregir y continuar cualquier tarea, especialmente cuando Claude agote su cuota. Claude puede retomar el trabajo cuando recupere disponibilidad. No se asignan tareas exclusivas a un proveedor. ChatGPT web puede revisar y planificar con acceso al repositorio autorizado, pero no fingirá que ejecuta el motor en el PC; las pruebas de GPU se realizan con un agente local en Windows.

GitHub es la fuente de verdad compartida, no los chats, la memoria de los agentes ni archivos no versionados. Usar preferentemente el mismo checkout local en Windows para alternar agentes; si se trabaja desde entornos distintos, sincronizar por Git. Verificar acceso independiente a GitHub y permisos de escritura antes de asumirlos. No compartir credenciales, tokens ni claves entre agentes. No usar APIs de pago para orquestación, ni automatizar eludir cuotas. El orquestador activa el relevo entre proveedores cuando detecta una limitación de cuota inequívoca; el relevo manual queda como alternativa. No eludir límites ni reintentar solicitudes rechazadas por seguridad. No esperar al límite de consumo para guardar avances: cada microtarea debe quedar recuperable.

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
    GAME_DESIGN.md         # producto: batalla, IA, modos, perfil
    TECHNICAL_DESIGN.md    # arquitectura vigente y métricas de IA
    PROPOSALS.md           # ideas clasificadas, sin aprobar
    VALIDATION.md          # qué está probado de verdad y qué solo simulado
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
  APPROVE.bat              # aprobar una tarea que espera al usuario
  INTEGRATE.bat            # pasar develop a main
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

- `main` está protegida: solo avanza cuando el usuario ejecuta `INTEGRATE.bat`. `develop` es la rama de integración: el gestor lleva a ella cada tarea que cumple su aceptación y no rompe las pruebas anteriores, sin intervención. Una rama por tarea (`task/Fxx-NNN-descripcion`) contiene cambios en curso. El relevo continúa **la misma rama y tarea**, no crea una implementación paralela.
- Antes de editar: comprobar `git status --short --branch`, remoto, rama, HEAD y cambios del usuario; `git fetch` si hay acceso. Si existen cambios no reconocidos, preservar y revisar; no hacer pull, reset o checkout que los sobrescriba. Actualizar con fast-forward cuando proceda y no haya cambios incompatibles. No asumir que una rama local es la última.
- Solo un agente escritor por tarea y checkout. Si el otro agente revisa, hacerlo sin editar la rama activa. Registrar el propietario activo de la tarea y su relevo en HANDOFF/issue. Un bloqueo documental no es un bloqueo distribuido: el orquestador debe adquirir un bloqueo local exclusivo y comprobar el estado de la rama remota antes de escribir; no iniciar sesiones manuales escritoras simultáneas.
- Subir cada checkpoint recuperable a la rama de tarea. No dejar el único avance en un chat o un directorio temporal. Commits de WIP identificados como tales son aceptables en la rama, nunca como integración validada en main. No subir secretos, datos personales, cachés ni binarios de build.
- Una tarea bloqueada deja su código en su rama y `develop` solo recibe el estado de la cola, para continuar con otra independiente. Criterio `humano`: decisión importante, detiene a las tareas dependientes. Criterio `revision`: comprobación visual posterior, solo condiciona el paso a `main`; va siempre acompañado de otro comprobable.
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

Mantener preparadas las próximas 3–8 microtareas, con dependencias y perfil, sin diseñar centenares por anticipado. La cola vigente está en `docs/BACKLOG.json`.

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

Para un fallo de pruebas, máximo dos intentos correctivos por tarea inicialmente, con un único escalado justificado si procede. Fallos transitorios: reintento acotado y espera incremental; errores desconocidos o falta de permisos: pausa con informe. No escalar por defecto ni intentar esquivar limitaciones. Presupuesto por ejecución inicial: máximo 5 microtareas o 90 minutos de funcionamiento, configurable por el usuario; al alcanzar el límite se detiene de forma segura. No matar un proceso a mitad de escritura salvo necesidad; conservar cambios recuperables. Configurar límites de intentos, tiempo por tarea y ejecución, y una lista de fases permitidas (de F00 a F03). No activar ejecución permanente ni inicio con Windows por defecto. START/RESUME son acciones explícitas.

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

## 6.8 Trabajo alterno entre el PC y la nube

GitHub es la única fuente de verdad: el PC no tiene por qué estar encendido. El hook `SessionStart` (`.claude/settings.json` → `tools/sesion_inicio.sh`) trae GitHub al abrir cada sesión y dice qué tarea toca; en la nube instala además .NET 10 si falta.

- **Entorno.** `gestor.py` lo detecta (`CLAUDE_CODE_REMOTE=true` o no Windows → nube; `FRENTE_ENTORNO` lo fuerza). Las tareas con `"entorno": "pc"` en `BACKLOG.json` (Unity, GPU, suscripciones) solo se eligen en el PC.
- **Reclamo.** Una tarea está ocupada si su rama `task/…` está en GitHub sin integrar y ha cambiado hace menos de `hibrido.horas_reclamo` (4 h). Pasado ese tiempo está interrumpida y cualquier sesión la retoma en esa misma rama.
- **Sesión interactiva (nube o PC):** `python tools/orchestrator/gestor.py siguiente` → `empezar [ID]` (crea o retoma la rama, la marca EN CURSO y la sube) → trabajo con commit + `git push` de la rama tras cada paso verificable → `cerrar ID --resumen "..."` (pruebas reales, cola, HANDOFF, STATUS, integración en develop y subida).
- **Modelos dentro de una sesión interactiva.** El modelo principal lo fija la sesión; el reparto se hace delegando, sin cambiar nada a mano:
  - Subagentes de `.claude/agents/`: `ligero` (Haiku), `normal` (Sonnet) y `critico` (Opus), los perfiles de `docs/models.json`. Se cargan cuando la sesión se abre en la carpeta del repositorio, en el PC o en la nube. Desde otra carpeta, la herramienta de subagentes acepta el mismo modelo como parámetro.
  - `python tools/orchestrator/gestor.py delegar PERFIL "encargo"` (o `@archivo`): elige con la tabla y los modelos verificados por `SETUP.bat`, igual que `START.bat`, y si Claude se queda sin cuota sigue con Codex (suscripción de ChatGPT). `--proveedor codex` fuerza Codex; `--solo-lectura` sirve para revisiones. No toca la cola ni Git: la sesión revisa el diff, prueba y confirma.
  - Si la cuota de Claude se agota a mitad de una sesión interactiva, esa sesión se detiene. El relevo automático solo continúa con `START.bat`, que debe estar en marcha en el PC.
- **Gestor automático en el PC (START.bat):** se salta lo que tiene otra sesión, sube la rama al empezar cada intento y, antes de integrar, une lo que otra sesión haya subido a develop. `BACKLOG.json` se combina tarea a tarea, nunca como texto.
- No escribir dos sesiones en la misma tarea. Si `empezar` no puede subir la rama, otra sesión se adelantó: `siguiente` otra vez.

## 7. Arranque y validación

F00-001 y F00-A01 a F00-A04 están hechas: no se repiten. `docs/VALIDATION.md` distingue lo probado de verdad de lo simulado; nadie convierte una prueba simulada en real sin ejecutarla. `SETUP.bat` realiza las comprobaciones en el PC y cierra F00-A05 y F00-A06.

Los prompts de relevo están en `docs/PROMPTS.md` y la entrada de Codex en `AGENTS.md`. Las conclusiones de la investigación de Codex sobre otros juegos se guardan en `docs/research/`; son propuestas hasta que el usuario las apruebe (`docs/PROPOSALS.md`).
