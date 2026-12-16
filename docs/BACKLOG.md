# Cola de tareas

> Vista generada desde `BACKLOG.json`. No editar a mano.

| ID | Estado | Prioridad | Perfil | Tarea | Depende de | Bloqueos |
|---|---|---|---|---|---|---|
| F00-001 | HECHA | 1 | NORMAL | Auditoría inicial, Git y documentación base | — | — |
| F00-A01 | PENDIENTE | 1 | NORMAL | Cola, selector puro y perfiles | F00-001 | — |
| F00-A02 | PENDIENTE | 1 | NORMAL | Adaptadores Claude y Codex | F00-A01 | — |
| F00-A03 | PENDIENTE | 1 | NORMAL | Bucle acotado, bloqueo, checkpoints y comandos | F00-A02 | — |
| F00-A04 | PENDIENTE | 1 | CRITICO | Prueba integral con CLI simuladas | F00-A03 | — |
| F00-A05 | BLOQUEADA | 1 | NORMAL | Validación en el PC Windows | F00-A04 | Requiere el PC del usuario: ejecutar SETUP.bat |
| F00-002 | PENDIENTE | 1 | COMPLEJO | Protocolo común de benchmark | F00-A04, F00-A05 | — |
| F00-003 | PENDIENTE | 2 | NORMAL | Analizador de resultados de benchmark | F00-002 | — |
| F00-004 | PENDIENTE | 2 | CRITICO | ADR provisional del primer motor a medir | F00-002 | — |
| F01-001 | BLOQUEADA | 3 | COMPLEJO | Proyecto mínimo del primer motor | F00-003, F00-004 | Falta instalar el motor aprobado en F00-004; después: RESUME.bat F01-001 |
| F01-002 | PENDIENTE | 3 | CRITICO | Benchmark de renderizado de entidades | F01-001 | — |
| F01-003 | PENDIENTE | 3 | CRITICO | Benchmark de estado y navegación | F01-002 | — |

## F00-A01 · Cola, selector puro y perfiles

Esquema de cola, selector determinista y configuración de perfiles.

**Fuera de alcance:** Invocar modelos o tocar Git.

**Aceptación:**

- (pruebas) Prioridades, dependencias, ciclos y recuperación probados

## F00-A02 · Adaptadores Claude y Codex

Argumentos seguros, salida estructurada, acceso solo por suscripción y clasificación de errores y cuota.

**Fuera de alcance:** Claves de API y modos sin permisos.

**Aceptación:**

- (pruebas) Errores y cuota simulados; salida real sin sesión reconocida

## F00-A03 · Bucle acotado, bloqueo, checkpoints y comandos

Bucle con límites, bloqueo exclusivo, diario local, relevo, Git y comandos de Windows.

**Fuera de alcance:** Ejecución permanente e inicio con Windows.

**Aceptación:**

- (pruebas) Interrupción, cambios sin commit, cuota, permisos y límites probados

## F00-A04 · Prueba integral con CLI simuladas

Probar el flujo completo en repositorios desechables y documentar qué quedó realmente probado.

**Fuera de alcance:** Declarar probadas la cuota real, Windows o los modelos reales.

**Aceptación:**

- (pruebas) Las pruebas del gestor pasan
- (archivo) Alcance real de las pruebas

## F00-A05 · Validación en el PC Windows

Ejecutar SETUP.bat: pruebas en Windows, auditoría de hardware, remoto privado y verificación real de modelos.

**Fuera de alcance:** Instalar software o motores.

**Aceptación:**

- (archivo) Entorno real registrado

**Notas:** La cierra SETUP.bat; no la ejecuta un agente.

## F00-002 · Protocolo común de benchmark

Definir el protocolo común de la sección 3.1: cuatro casos separados (render, simulación y navegación, IA de juego, partida representativa), escalas 100/250/500/1000, semillas, cámara, calentamiento, medición, repeticiones y métricas; y una especificación JSON legible por cualquier motor.

**Fuera de alcance:** Crear escenas, elegir motor, ejecutar mediciones o fijar umbrales definitivos.

**Aceptación:**

- (archivo) Protocolo reproducible
- (archivo) Especificación común
- (pruebas) La especificación se valida automáticamente

## F00-003 · Analizador de resultados de benchmark

Herramienta Python estándar que lea tiempos por fotograma en CSV, calcule FPS medio, p50/p95/p99 y 1% low, combine repeticiones y exporte JSON y Markdown.

**Fuera de alcance:** Gráficos, dependencias externas y datos inventados presentados como medidas.

**Aceptación:**

- (archivo) Analizador
- (pruebas) Percentiles y casos límite comprobados con datos calculados a mano

## F00-004 · ADR provisional del primer motor a medir

Contrastar Unity, Unreal y Godot con documentación oficial vigente y LOCAL_ENVIRONMENT.md; proponer cuál medir primero, versión LTS exacta, licencia, tamaño de instalación y pasos manuales.

**Fuera de alcance:** Cerrar la elección definitiva, instalar nada o citar rendimiento no medido.

**Aceptación:**

- (archivo) ADR con fuentes y fecha de consulta
- (humano) Elegir el motor que se instalará para la primera medición

## F01-001 · Proyecto mínimo del primer motor

Crear en game/ el proyecto mínimo del motor aprobado, con versiones fijadas, escena vacía y build Windows reproducible por línea de comandos.

**Fuera de alcance:** Personajes, mapas, IA y recursos definitivos.

**Aceptación:**

- (archivo) Instrucciones de build
- (humano) Abrir el proyecto y comprobar la build en el PC

## F01-002 · Benchmark de renderizado de entidades

Implementar el caso 1 del protocolo con dos equipos de figuras simplificadas a 100/250/500/1000 y exportación CSV.

**Fuera de alcance:** Presentarlo como batalla funcional; IA, combate y arte final.

**Aceptación:**

- (humano) Ejecutar la build en la RTX 4080 y revisar los CSV

## F01-003 · Benchmark de estado y navegación

Implementar el caso 2: estado individual y movimiento con obstáculos, separado de la presentación, con partición espacial y semilla.

**Fuera de alcance:** Decisiones de combate, animación y mapa histórico.

**Aceptación:**

- (humano) Ejecutar la build en el PC y revisar resultados
