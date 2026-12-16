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
| F00-A06 | BLOQUEADA | 1 | NORMAL | Sincronización, Codex y relevo real | F00-A05 | Requiere el PC del usuario, gh y codex con sesión: ejecutar SETUP.bat |
| F00-A07 | HECHA | 1 | CRITICO | Integración automática en develop | F00-A04 | — |
| F00-A08 | HECHA | 1 | NORMAL | Exigir configuración compartida completa | F00-A07 | — |
| F00-005 | HECHA | 1 | CRITICO | Actualización del plan maestro | F00-A07 | — |
| F01-004 | HECHA | 1 | NORMAL | Solución .NET mínima del núcleo | F00-004 | — |
| F02-001 | HECHA | 3 | COMPLEJO | Instantánea serializable con versión | F01-004 | — |
| F02-002 | HECHA | 3 | COMPLEJO | Escenarios y presets desde datos | F01-004 | — |
| F02-003 | HECHA | 1 | CRITICO | Percepción limitada y memoria | F01-004 | — |
| F02-004 | HECHA | 1 | CRITICO | Primera Conquista 10 contra 10 sin jugador | F02-003 | — |
| F00-002 | HECHA | 2 | NORMAL | Protocolo común de benchmark | F00-005 | — |
| F00-004 | HECHA | 2 | CRITICO | ADR provisional del primer motor a medir | — | — |
| F00-003 | HECHA | 3 | NORMAL | Analizador de resultados de benchmark | F00-002 | — |
| F01-001 | BLOQUEADA | 1 | COMPLEJO | Proyecto mínimo del primer motor | F00-004, F01-004 | Falta instalar Unity 6.3 LTS (ADR 0004); después: RESUME.bat F01-001 |
| F01-002 | PENDIENTE | 3 | CRITICO | Benchmark de renderizado de entidades | F01-001, F00-003 | — |
| F02-005 | HECHA | 1 | CRITICO | Escuadras que remontan y deciden con firmeza | F02-004 | — |
| F03-001 | PENDIENTE | 1 | COMPLEJO | Afinar la batalla 3D en Unity | F01-001 | — |
| F03-002 | PENDIENTE | 2 | COMPLEJO | Control en primera y tercera persona | F03-001 | — |
| F02-006 | HECHA | 1 | CRITICO | 32 contra 32 con remontadas y bots más estables | F02-005 | — |
| F03-003 | PENDIENTE | 2 | COMPLEJO | Primera build jugable | F03-002 | — |
| F04-001 | HECHA | 2 | CRITICO | Ofensiva por fases y Asalto | F02-006 | — |
| F02-007 | PENDIENTE | 2 | CRITICO | Ataque repartido entre varios objetivos | F02-006 | — |
| F02-008 | PENDIENTE | 2 | CRITICO | Frenar la bola de nieve en 32 contra 32 | F02-006 | — |

## F00-A05 · Validación real en el PC Windows

Ejecutar SETUP.bat: pruebas del gestor en Windows, hardware, sesión de Claude Code y modelos por perfil.

**Fuera de alcance:** Instalar software o motores.

**Aceptación:**

- (archivo) Entorno real registrado
- (archivo) Resultados reales separados de los simulados

**Notas:** La cierra SETUP.bat; no la ejecuta un agente.

## F00-A06 · Sincronización, Codex y relevo real

Comprobar que todas las ramas tienen el mismo SHA en GitHub, que Codex responde con los modelos previstos y que el relevo entre agentes reales conserva código, rama y tarea.

**Fuera de alcance:** Agotar una cuota a propósito o usar API facturada.

**Aceptación:**

- (archivo) SHA, modelos observados y ensayo de relevo

**Notas:** La cierra SETUP.bat. La cuota del ensayo es forzada.

## F01-001 · Proyecto mínimo del primer motor

El proyecto de game/ ya está escrito: batalla, cámaras, control, relevo, menú e interfaz. Abrirlo en Unity 6.3 LTS, corregir lo que falle, guardar los .meta y ajustes generados y producir la build con Frente.Editor.BuildTool.BuildWindows.

**Fuera de alcance:** Personajes, mapas y recursos definitivos.

**Aceptación:**

- (archivo) Instrucciones de build
- (humano) Abrir el proyecto y comprobar la build en el PC

**Notas:** Solo se ha compilado contra firmas mínimas de la API (tests/Unity.CompileCheck).

## F01-002 · Benchmark de renderizado de entidades

La medida ya está escrita (FrameBenchmark.cs y BENCHMARK.bat). Ejecutarla con la build en el PC, revisar los resultados y añadir tiempos separados de CPU y GPU.

**Fuera de alcance:** Presentarlo como batalla funcional; IA, combate y arte final.

**Aceptación:**

- (humano) Ejecutar la build en la RTX 4080 y revisar los CSV

## F03-001 · Afinar la batalla 3D en Unity

Con el proyecto ya abierto: corregir escala, animación provisional, luz y lectura de bandos, y medir 10 contra 10 y 32 contra 32 en el PC.

**Fuera de alcance:** Modelos definitivos, jugador, sonido y efectos.

**Aceptación:**

- (humano) Ver la batalla en el PC

## F03-002 · Control en primera y tercera persona

Con el control ya escrito: ajustar cámara, puntería, respuesta y cambio de soldado jugando partidas reales.

**Fuera de alcance:** Físicas propias del jugador, armas detalladas y red.

**Aceptación:**

- (humano) Jugar una batalla y valorar el control

## F03-003 · Primera build jugable

Menú, interfaz, ajustes de cámara y volumen, y build de Windows que arranque sin red (RGD-14 y RGD-17).

**Fuera de alcance:** Arte definitivo.

**Aceptación:**

- (humano) Jugar una Conquista completa en cada bando

## F02-007 · Ataque repartido entre varios objetivos

Con dos sectores activos en una fase, el mando atacante debe repartir fuerzas o tomarlos en orden sin quedarse a medias. Escenario de prueba: offensive_32 con la primera fase «Uno Dos».

**Fuera de alcance:** Ayudas al atacante, cambios de mapa.

**Aceptación:**

- (pruebas) El ataque gana entre 10 y 20 de 30 partidas en esa variante, sin empeorar Conquista

## F02-008 · Frenar la bola de nieve en 32 contra 32

Quien va ganando a mitad de partida gana el 95 % de las veces. Probar reglas honestas e iguales para ambos: distancia de las bases, ritmo de refuerzos y desgaste por sectores. Medir cada una por separado.

**Fuera de alcance:** Ventajas ocultas al bando que pierde.

**Aceptación:**

- (archivo) Tabla por cambio con 400 semillas
