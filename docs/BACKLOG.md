# Cola de tareas

> Vista generada desde `BACKLOG.json`. No editar a mano.

| ID | Estado | Prioridad | Perfil | Tarea | Depende de | Bloqueos |
|---|---|---|---|---|---|---|
| F00-001 | HECHA | 1 | NORMAL | Auditoría inicial, Git y documentación base | — | — |
| F00-A01 | HECHA | 1 | NORMAL | Cola, selector puro y perfiles | F00-001 | — |
| F00-A02 | HECHA | 1 | NORMAL | Adaptadores Claude y Codex | F00-A01 | — |
| F00-A03 | HECHA | 1 | NORMAL | Bucle acotado, bloqueo, checkpoints y comandos | F00-A02 | — |
| F00-A04 | HECHA | 1 | CRITICO | Prueba integral con CLI simuladas | F00-A03 | — |
| F00-A05 | BLOQUEADA | 1 | NORMAL | Validación real en el PC Windows | F00-A04 | Requiere el PC del usuario: ejecutar SETUP.bat |
| F00-A06 | BLOQUEADA | 1 | NORMAL | Sincronización privada, Codex y relevo real | F00-A05 | Requiere el PC del usuario, gh y codex con sesión: ejecutar SETUP.bat |
| F00-A07 | HECHA | 1 | CRITICO | Integración automática en develop | F00-A04 | — |
| F00-005 | PENDIENTE | 1 | CRITICO | Actualización del plan maestro | F00-A07 | — |
| F01-004 | BLOQUEADA | 1 | NORMAL | Solución .NET mínima del núcleo | F00-A06 | FALTA_DOTNET: instalar el SDK de .NET y repetir SETUP.bat |
| F02-001 | PENDIENTE | 1 | COMPLEJO | Estado, intenciones y semilla | F01-004 | — |
| F02-002 | PENDIENTE | 1 | COMPLEJO | Campo de pruebas y movimiento | F02-001 | — |
| F02-003 | PENDIENTE | 1 | CRITICO | Percepción limitada y memoria | F02-002 | — |
| F02-004 | PENDIENTE | 1 | CRITICO | Primera Conquista 10 contra 10 sin jugador | F02-003 | — |
| F00-002 | PENDIENTE | 2 | NORMAL | Protocolo común de benchmark | F00-A05, F00-005 | — |
| F00-004 | PENDIENTE | 2 | CRITICO | ADR provisional del primer motor a medir | F00-002 | — |
| F00-003 | PENDIENTE | 3 | NORMAL | Analizador de resultados de benchmark | F00-002 | — |
| F01-001 | BLOQUEADA | 2 | COMPLEJO | Proyecto mínimo del primer motor | F00-004, F01-004 | Falta instalar el motor aprobado en F00-004; después: RESUME.bat F01-001 |
| F01-002 | PENDIENTE | 3 | CRITICO | Benchmark de renderizado de entidades | F01-001, F00-003 | — |

## F00-A05 · Validación real en el PC Windows

Ejecutar SETUP.bat: pruebas del gestor en Windows, hardware, sesión de Claude Code y modelos por perfil.

**Fuera de alcance:** Instalar software o motores.

**Aceptación:**

- (archivo) Entorno real registrado
- (archivo) Resultados reales separados de los simulados

**Notas:** La cierra SETUP.bat; no la ejecuta un agente.

## F00-A06 · Sincronización privada, Codex y relevo real

Comprobar que todas las ramas tienen el mismo SHA en GitHub, que Codex responde con los modelos previstos y que el relevo entre agentes reales conserva código, rama y tarea.

**Fuera de alcance:** Agotar una cuota a propósito o usar API facturada.

**Aceptación:**

- (archivo) SHA, modelos observados y ensayo de relevo

**Notas:** La cierra SETUP.bat. La cuota del ensayo es forzada.

## F00-005 · Actualización del plan maestro

Incorporar la escala configurable, la prioridad de la IA, modos, arquitectura para servidor doméstico, perfiles y propuestas clasificadas.

**Fuera de alcance:** Implementar esos sistemas.

**Aceptación:**

- (archivo) Diseño
- (archivo) Arquitectura y métricas de IA
- (archivo) Ideas clasificadas

## F01-004 · Solución .NET mínima del núcleo

Crear src/Frente.Core (.NET Standard 2.1, sin dependencias) y tests/Frente.Core.Tests con una prueba real del reloj de paso fijo. Seguir ADR 0003.

**Fuera de alcance:** IA, mundo, motor y paquetes no imprescindibles para las pruebas.

**Aceptación:**

- (pruebas) dotnet test termina correctamente

**Notas:** SETUP.bat la desbloquea al detectar el SDK.

## F02-001 · Estado, intenciones y semilla

Entidades con identificador estable, controlador asignable separado del soldado, intenciones validadas, eventos, generador aleatorio propio e instantánea serializable con versión (TECHNICAL_DESIGN, sección 2).

**Fuera de alcance:** Red, combate, navegación e IA.

**Aceptación:**

- (pruebas) Misma semilla, mismo resultado; instantánea guardada y cargada sin diferencias; cambio de controlador sin perder estado

## F02-002 · Campo de pruebas y movimiento

Mundo plano con obstáculos, cobertura y sectores cargado desde datos; navegación y partición espacial; escenario de pasillo y obstáculo.

**Fuera de alcance:** Percepción, combate y mapa histórico.

**Aceptación:**

- (pruebas) Nadie atraviesa obstáculos; 20 bots llegan a su destino; sin atascos permanentes en los escenarios

## F02-003 · Percepción limitada y memoria

Visión con ángulo, distancia y obstáculos, sonido simple y memoria que envejece. La decisión solo recibe el conocimiento del bot, nunca el estado global.

**Fuera de alcance:** Táctica de escuadra y combate.

**Aceptación:**

- (pruebas) Escenarios de contacto oculto y última posición conocida; 0 decisiones con información no percibida

## F02-004 · Primera Conquista 10 contra 10 sin jugador

Combate abstracto, decisión individual por utilidad con cobertura, reglas modulares con Conquista como primera combinación, y ejecutable de consola que juega la batalla e informa de resultado y motivos. Dividir si excede una microtarea.

**Fuera de alcance:** Gráficos, vehículos, moral, mandos y escalas mayores.

**Aceptación:**

- (pruebas) Con una batería de semillas, todas las batallas terminan con resultado válido; algún bot responde a un sector perdido
- (revision) Leer el informe de una batalla y decir si el comportamiento parece razonable

## F00-002 · Protocolo común de benchmark

Definir el protocolo de CLAUDE.md, sección 3.1, con escalas totales 20/64/100/200 y 500/1000 solo exploratorias, y una especificación JSON sencilla legible por cualquier motor.

**Fuera de alcance:** Crear escenas, elegir motor, medir o fijar umbrales definitivos.

**Aceptación:**

- (archivo) Protocolo reproducible
- (archivo) Especificación común
- (pruebas) La especificación se valida automáticamente

## F00-004 · ADR provisional del primer motor a medir

Contrastar Unity, Unreal y Godot con documentación oficial vigente, LOCAL_ENVIRONMENT.md y ADR 0003; proponer cuál medir primero, versión LTS exacta, licencia, tamaño de instalación y pasos manuales.

**Fuera de alcance:** Cerrar la elección definitiva, instalar nada o citar rendimiento no medido.

**Aceptación:**

- (archivo) ADR con fuentes y fecha de consulta
- (humano) Elegir el motor que se instalará para la primera medición

## F00-003 · Analizador de resultados de benchmark

Herramienta Python estándar que lea tiempos por fotograma en CSV, calcule FPS medio, p50/p95/p99 y 1% low, combine repeticiones y exporte JSON y Markdown.

**Fuera de alcance:** Gráficos, dependencias externas y datos inventados presentados como medidas.

**Aceptación:**

- (archivo) Analizador
- (pruebas) Percentiles y casos límite comprobados con datos calculados a mano

## F01-001 · Proyecto mínimo del primer motor

Crear en game/ el proyecto mínimo del motor aprobado, con versiones fijadas, el núcleo cargado y build Windows reproducible por línea de comandos.

**Fuera de alcance:** Personajes, mapas y recursos definitivos.

**Aceptación:**

- (archivo) Instrucciones de build
- (humano) Abrir el proyecto y comprobar la build en el PC

## F01-002 · Benchmark de renderizado de entidades

Implementar el caso 1 del protocolo con figuras simplificadas a las escalas de la especificación y exportación CSV.

**Fuera de alcance:** Presentarlo como batalla funcional; IA, combate y arte final.

**Aceptación:**

- (humano) Ejecutar la build en la RTX 4080 y revisar los CSV
