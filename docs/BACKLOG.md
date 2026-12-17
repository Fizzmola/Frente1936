# Cola de tareas

> Vista generada desde `BACKLOG.json`. No editar a mano.

| ID | Estado | Prioridad | Perfil | Tarea | Depende de | Bloqueos |
|---|---|---|---|---|---|---|
| F00-001 | HECHA | 1 | NORMAL | Auditoría inicial, Git y documentación base | — | — |
| F00-A01 | HECHA | 1 | NORMAL | Cola, selector puro y perfiles | F00-001 | — |
| F00-A02 | HECHA | 1 | NORMAL | Adaptadores Claude y Codex | F00-A01 | — |
| F00-A03 | HECHA | 1 | NORMAL | Bucle acotado, bloqueo, checkpoints y comandos | F00-A02 | — |
| F00-A04 | HECHA | 1 | CRITICO | Prueba integral con CLI simuladas | F00-A03 | — |
| F00-A05 | HECHA | 1 | NORMAL | Validación real en el PC Windows | F00-A04 | — |
| F00-A06 | HECHA | 1 | NORMAL | Sincronización, Codex y relevo real | F00-A05 | — |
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
| F02-007 | HECHA | 2 | CRITICO | Ataque repartido entre varios objetivos | F02-006 | — |
| F02-008 | HECHA | 2 | CRITICO | Frenar la bola de nieve en 32 contra 32 | F02-006 | — |
| F02-009 | HECHA | 2 | CRITICO | Armas, clases y bandos en datos | F02-002 | — |
| F03-004 | HECHA | 2 | CRITICO | Despliegue, configuración de partida y espectador | F01-004 | — |
| F02-010 | HECHA | 2 | CRITICO | Menos dudas con el mando adaptable | F02-007 | — |
| F02-011 | HECHA | 2 | CRITICO | Órdenes del jugador a su escuadra | F03-004 | — |
| F00-A10 | HECHA | 1 | COMPLEJO | Trabajo alterno entre el PC y la nube | F00-A07 | — |
| F03-005 | HECHA | 1 | NORMAL | Estabilizar el entrenamiento de la alfa 0.3 | F02-010, F03-004, F02-011 | — |
| F03-006 | HECHA | 1 | NORMAL | Comprobar la cartografía de partida para Belchite | F03-005 | — |
| F03-007 | HECHA | 1 | NORMAL | Hacer verificable la medición de la alfa 0.3 | F03-006 | — |
| F02-012 | PENDIENTE | 2 | CRITICO | Escuadras que se cubren al avanzar | F02-010 | — |
| F02-013 | PENDIENTE | 2 | COMPLEJO | Combate en calles | F02-010 | — |
| F03-008 | PENDIENTE | 2 | NORMAL | Heridas y vendaje | — | — |
| F03-009 | PENDIENTE | 2 | LIGERO | Documentar la alfa 0.3 | F03-007 | — |

## F01-001 · Proyecto mínimo del primer motor

El proyecto de game/ ya está escrito: batalla, cámaras, control, relevo, menú e interfaz. Abrirlo en Unity 6.3 LTS, corregir lo que falle, guardar los .meta y ajustes generados y producir la build con Frente.Editor.BuildTool.BuildWindows.

**Fuera de alcance:** Personajes, mapas y recursos definitivos.

**Aceptación:**

- (archivo) Instrucciones de build
- (humano) Abrir el proyecto y comprobar la build en el PC

**Entorno:** solo en el PC del usuario.

**Notas:** El usuario abre y compila desde el editor. Los agentes no ejecutan Unity (ADR 0005).

## F01-002 · Benchmark de renderizado de entidades

La medida ya está escrita (FrameBenchmark.cs y BENCHMARK.bat). Ejecutarla con la build en el PC, revisar los resultados y añadir tiempos separados de CPU y GPU.

**Fuera de alcance:** Presentarlo como batalla funcional; IA, combate y arte final.

**Aceptación:**

- (humano) Ejecutar la build en la RTX 4080 y revisar los CSV

**Entorno:** solo en el PC del usuario.

## F03-001 · Afinar la batalla 3D en Unity

Con el proyecto ya abierto: corregir escala, animación provisional, luz y lectura de bandos, y medir 10 contra 10 y 32 contra 32 en el PC.

**Fuera de alcance:** Modelos definitivos, jugador, sonido y efectos.

**Aceptación:**

- (humano) Ver la batalla en el PC

**Entorno:** solo en el PC del usuario.

## F03-002 · Control en primera y tercera persona

Con el control ya escrito: ajustar cámara, puntería, respuesta y cambio de soldado jugando partidas reales.

**Fuera de alcance:** Físicas propias del jugador, armas detalladas y red.

**Aceptación:**

- (humano) Jugar una batalla y valorar el control

**Entorno:** solo en el PC del usuario.

## F03-003 · Primera build jugable

Menú, interfaz, ajustes de cámara y volumen, y build de Windows que arranque sin red (RGD-14 y RGD-17).

**Fuera de alcance:** Arte definitivo.

**Aceptación:**

- (humano) Jugar una Conquista completa en cada bando

**Entorno:** solo en el PC del usuario.

## F02-012 · Escuadras que se cubren al avanzar

Que la mitad de la escuadra que avanza solo se levante mientras la otra mitad tiene un enemigo conocido al que suprimir, y que las órdenes del jugador (al sector, conmigo) se cumplan antes que el plan general.

**Fuera de alcance:** Información que los bots no tengan por su percepción; cambiar armas o daños.

**Aceptación:**

- (pruebas) Prueba nueva de cobertura mutua; con src/Frente.Headless, 32 contra 32 y semillas 1-100, sin empeorar cambios de acción por bot y minuto (17,1) ni atasco (3,3 %), y equilibrio en village_32 y offensive_32 con 200 semillas entre 45 y 55 %.

**Notas:** Alfa 0.3, añadida desde la sesión interactiva del 17-12-2026.

## F02-013 · Combate en calles

En village_32 los bots prefieren esquinas y fachadas a cruzar calles abiertas, y cruzan corriendo cuando no hay más remedio.

**Fuera de alcance:** Entrar en edificios: el núcleo es plano.

**Aceptación:**

- (pruebas) Prueba nueva; en village_32 con 200 semillas baja el tiempo expuesto en calle y no sube el atasco ni se rompe el equilibrio (45-55 %).

**Notas:** Alfa 0.3, añadida desde la sesión interactiva del 17-12-2026.

## F03-008 · Heridas y vendaje

Un herido por debajo del 60 % puede vendarse (tecla configurable, 4 s inmóvil, recupera hasta el 70 %), igual para jugador y bots; el HUD muestra la herida y el progreso.

**Fuera de alcance:** Médicos, desangrado o curación instantánea.

**Aceptación:**

- (pruebas) Pruebas del núcleo del vendaje (duración, tope, interrupción al moverse o recibir un impacto) y el juego compila.
- (revision) En Unity, vendarse en el campo de entrenamiento y ver el progreso en el HUD.

**Notas:** Alfa 0.3, añadida desde la sesión interactiva del 17-12-2026.

## F03-009 · Documentar la alfa 0.3

BACKLOG.md, AI_BASELINE.md y STATUS.md reflejan lo hecho en la alfa 0.3 con las cifras medidas, sin repetir lo que ya digan.

**Fuera de alcance:** Cambiar código.

**Aceptación:**

- (pruebas) Los documentos citan solo cifras que estén en VALIDATION.md o en la evidencia de BACKLOG.json.

**Notas:** Alfa 0.3, añadida desde la sesión interactiva del 17-12-2026.
