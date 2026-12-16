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
| F00-A08 | HECHA | 1 | NORMAL | Exigir configuración compartida completa | F00-A07 | — |
| F00-005 | HECHA | 1 | CRITICO | Actualización del plan maestro | F00-A07 | — |
| F01-004 | BLOQUEADA | 1 | NORMAL | Solución .NET mínima del núcleo | F00-A06 | ESPERA_DOTNET: código escrito y ejecutado en Java; falta dotnet test. Lo cierra SETUP.bat |
| F02-001 | PENDIENTE | 3 | COMPLEJO | Instantánea serializable con versión | F01-004 | — |
| F02-002 | PENDIENTE | 3 | COMPLEJO | Escenarios y presets desde datos | F01-004 | — |
| F02-003 | BLOQUEADA | 1 | CRITICO | Percepción limitada y memoria | F01-004 | ESPERA_DOTNET: código escrito y ejecutado en Java; falta dotnet test. Lo cierra SETUP.bat |
| F02-004 | BLOQUEADA | 1 | CRITICO | Primera Conquista 10 contra 10 sin jugador | F02-003 | ESPERA_DOTNET: código escrito y ejecutado en Java; falta dotnet test. Lo cierra SETUP.bat |
| F00-002 | PENDIENTE | 2 | NORMAL | Protocolo común de benchmark | F00-A05, F00-005 | — |
| F00-004 | HECHA | 2 | CRITICO | ADR provisional del primer motor a medir | — | — |
| F00-003 | PENDIENTE | 3 | NORMAL | Analizador de resultados de benchmark | F00-002 | — |
| F01-001 | BLOQUEADA | 1 | COMPLEJO | Proyecto mínimo del primer motor | F00-004, F01-004 | Falta instalar Unity 6.3 LTS (ADR 0004); después: RESUME.bat F01-001 |
| F01-002 | PENDIENTE | 3 | CRITICO | Benchmark de renderizado de entidades | F01-001, F00-003 | — |
| F02-005 | PENDIENTE | 1 | CRITICO | Escuadras que remontan y deciden con firmeza | F02-004 | — |
| F03-001 | PENDIENTE | 1 | COMPLEJO | Ver la batalla 10 contra 10 en Unity | F01-001 | — |
| F03-002 | PENDIENTE | 2 | COMPLEJO | Control en primera y tercera persona | F03-001 | — |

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

## F01-004 · Solución .NET mínima del núcleo

Crear src/Frente.Core (.NET Standard 2.1, sin dependencias) y tests/Frente.Core.Tests con una prueba real del reloj de paso fijo. Seguir ADR 0003.

**Fuera de alcance:** IA, mundo, motor y paquetes no imprescindibles para las pruebas.

**Aceptación:**

- (pruebas) dotnet test termina correctamente

**Notas:** El código ya existe: comprobarlo y corregir solo lo que falle con .NET.

## F02-001 · Instantánea serializable con versión

Estado, controladores, intenciones y semilla ya existen. Falta guardar y cargar una instantánea completa con número de versión (TECHNICAL_DESIGN, sección 2) y continuar la batalla con idéntico resultado.

**Fuera de alcance:** Red, combate, navegación e IA.

**Aceptación:**

- (pruebas) Guardar, cargar y continuar da la misma huella que no interrumpir

## F02-002 · Escenarios y presets desde datos

El campo de pruebas, la navegación y las coberturas ya existen en código. Cargar mapa, fuerzas, refuerzos, semilla y duración desde archivos de datos validados, y convertir en archivos los escenarios de prueba.

**Fuera de alcance:** Percepción, combate y mapa histórico.

**Aceptación:**

- (pruebas) El campo de pruebas cargado da la misma huella que el actual; los datos no válidos se rechazan con un mensaje claro

## F02-003 · Percepción limitada y memoria

Visión con ángulo, distancia y obstáculos, sonido simple y memoria que envejece. La decisión solo recibe el conocimiento del bot, nunca el estado global.

**Fuera de alcance:** Táctica de escuadra y combate.

**Aceptación:**

- (pruebas) Escenarios de contacto oculto y última posición conocida; 0 decisiones con información no percibida

**Notas:** El código ya existe: comprobarlo y corregir solo lo que falle con .NET.

## F02-004 · Primera Conquista 10 contra 10 sin jugador

Combate abstracto, decisión individual por utilidad con cobertura, reglas modulares con Conquista como primera combinación, y ejecutable de consola que juega la batalla e informa de resultado y motivos. Dividir si excede una microtarea.

**Fuera de alcance:** Gráficos, vehículos, moral, mandos y escalas mayores.

**Aceptación:**

- (pruebas) Con una batería de semillas, todas las batallas terminan con resultado válido; algún bot responde a un sector perdido

**Notas:** El código ya existe: comprobarlo y corregir solo lo que falle con .NET.

## F00-002 · Protocolo común de benchmark

Definir el protocolo de CLAUDE.md, sección 3.1, con escalas totales 20/64/100/200 y 500/1000 solo exploratorias, y una especificación JSON sencilla legible por cualquier motor.

**Fuera de alcance:** Crear escenas, elegir motor, medir o fijar umbrales definitivos.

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

## F01-001 · Proyecto mínimo del primer motor

Crear en game/ el proyecto mínimo de Unity 6.3 LTS con la versión fijada, el núcleo Frente.Core cargado y una build de Windows reproducible por línea de comandos.

**Fuera de alcance:** Personajes, mapas y recursos definitivos.

**Aceptación:**

- (archivo) Instrucciones de build
- (humano) Abrir el proyecto y comprobar la build en el PC

## F01-002 · Benchmark de renderizado de entidades

Implementar el caso 1 del protocolo con figuras simplificadas a las escalas de la especificación y exportación CSV.

**Fuera de alcance:** Presentarlo como batalla funcional; IA, combate y arte final.

**Aceptación:**

- (humano) Ejecutar la build en la RTX 4080 y revisar los CSV

## F02-005 · Escuadras que remontan y deciden con firmeza

Corregir los defectos de la línea base: pocas remontadas, demasiados cambios de acción y posible ventaja del bando 0 en 32 contra 32. Medir antes y después con las mismas semillas.

**Fuera de alcance:** Subir aciertos o dar información oculta para lograrlo; moral, sanidad y vehículos.

**Aceptación:**

- (pruebas) Todas las pruebas, incluida la auditoría de omnisciencia
- (archivo) Tabla comparativa con al menos 400 semillas por escala
- (revision) Ver una batalla en el visor

## F03-001 · Ver la batalla 10 contra 10 en Unity

Representar el campo de pruebas y a los soldados con figuras simples a partir del estado del núcleo, con interpolación y cámara libre. La simulación no depende de la escena.

**Fuera de alcance:** Modelos definitivos, jugador, sonido y efectos.

**Aceptación:**

- (humano) Ver la batalla en el PC

## F03-002 · Control en primera y tercera persona

Controlar a un soldado vivo enviando intenciones al núcleo, cambiar entre primera y tercera persona y pasar a otro soldado vivo del mismo bando.

**Fuera de alcance:** Físicas propias del jugador, armas detalladas y red.

**Aceptación:**

- (humano) Jugar una batalla y valorar el control
