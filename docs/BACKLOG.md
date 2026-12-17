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
| F01-001 | BLOQUEADA | 1 | COMPLEJO | Proyecto mínimo del primer motor | F00-004, F01-004 | Unity 6000.3.23f1 está instalado. Queda probar develop, generar la build de Windows y comprobar el ejecutable en el PC (docs/VALIDATION.md). |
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
| F02-012 | HECHA | 2 | CRITICO | Escuadras que se cubren al avanzar | F02-010 | — |
| F02-013 | HECHA | 2 | COMPLEJO | Combate en calles | F02-010 | — |
| F03-008 | HECHA | 2 | NORMAL | Heridas y vendaje | — | — |
| F03-009 | HECHA | 2 | LIGERO | Documentar la alfa 0.3 | F03-007 | — |
| F03-010 | HECHA | 2 | NORMAL | Respetar el puesto elegido al desplegar | F03-004, F02-011 | — |
| F00-A11 | HECHA | 1 | LIGERO | Arranque real en sesiones de la nube | F00-A10 | — |
| F00-A12 | HECHA | 1 | LIGERO | Exigir el SDK 10 de .NET en el arranque de la nube | F00-A11 | — |
| F03-011 | HECHA | 1 | NORMAL | Pueblo legible: calle principal, Plaza y puntos de cámara | F03-010 | — |
| F03-012 | HECHA | 1 | NORMAL | Sprint, postura y apuntado con ayuda visible | F03-011 | — |
| F03-013 | HECHA | 1 | CRITICO | Clase Sanitario en el núcleo | F03-010 | — |
| F03-014 | HECHA | 1 | NORMAL | Sanitario jugable en Unity | F03-013, F03-012 | — |
| F03-015 | HECHA | 1 | CRITICO | Granada de mano en el núcleo | F03-013 | — |
| F03-016 | HECHA | 1 | NORMAL | Granada jugable: modelo, sonido y lanzamiento | F03-015, F03-014 | — |
| F03-017 | PENDIENTE | 2 | CRITICO | Casa con interior y dos accesos en el núcleo | F03-016 | — |
| F03-018 | PENDIENTE | 2 | NORMAL | Interior de la casa en Unity | F03-017 | — |
| F03-019 | PENDIENTE | 2 | CRITICO | Barricada rompible en el núcleo | F03-017 | — |
| F03-020 | PENDIENTE | 2 | NORMAL | Barricada en Unity: rotura, polvo y sonido | F03-019, F03-018 | — |
| F03-021 | PENDIENTE | 2 | COMPLEJO | Apoyo reconstruye la barricada una vez por partida | F03-020 | — |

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

## F03-017 · Casa con interior y dos accesos en el núcleo

Una orden de escenario para casas huecas: muros finos con huecos de puerta que el núcleo convierte en obstáculos, y una casa de la calle principal del Pueblo abierta con dos accesos y una ruta útil hacia la Plaza. Navegación, visión y cobertura coherentes dentro y fuera.

**Fuera de alcance:** Plantas superiores, escaleras, destrucción.

**Aceptación:**

- (pruebas) La casa se recorre de un acceso al otro, los muros tapan la vista, el escenario sigue siendo justo y simétrico, y los bots la usan. Victorias del Pueblo entre 45 y 55 % y atasco sin subir más de 0,2 puntos.
- (revision) En Unity, entrar por un acceso y salir por el otro hacia la Plaza.

**Notas:** Bloque 2 pedido por el usuario el 2026-12-17: interiores y destrucción en el Pueblo.

## F03-018 · Interior de la casa en Unity

Dibujar la casa hueca: muros con grosor, suelo, vanos de puerta, techo que no tape la cámara en tercera persona y luz interior más tenue. Que lo que se ve coincida con la colisión del núcleo.

**Fuera de alcance:** Mobiliario detallado, plantas superiores.

**Aceptación:**

- (pruebas) Compila contra las firmas de Unity y las pruebas del núcleo pasan.
- (revision) En Unity, recorrer la casa en primera y tercera persona sin atravesar muros visibles ni chocar con muros invisibles.

**Notas:** Bloque 2 pedido por el usuario el 2026-12-17: interiores y destrucción en el Pueblo.

## F03-019 · Barricada rompible en el núcleo

Obstáculo con resistencia que las granadas (y el fuego sostenido, si se decide) rompen y que al romperse deja de bloquear: colisión, visión y navegación se actualizan solo en su zona. Una barricada en un paso del Pueblo que, rota, abre una ruta a la Plaza. Los bots usan el paso abierto.

**Fuera de alcance:** Destrucción de casas, terreno modificable.

**Aceptación:**

- (pruebas) Rota, deja de bloquear paso y vista y los bots la cruzan; entera, bloquea. Sobrevive a guardar y cargar. Solo se recalcula la navegación de su zona. Victorias del Pueblo entre 45 y 55 %.
- (revision) En Unity, romper la barricada con una granada y cruzar el paso.

**Notas:** Bloque 2 pedido por el usuario el 2026-12-17: interiores y destrucción en el Pueblo.

## F03-020 · Barricada en Unity: rotura, polvo y sonido

Barricada procedimental (vigas, sacos, carro, puerta) que se rompe con polvo, sonido y escombros planos que no bloquean, y estado visual coherente con la colisión.

**Fuera de alcance:** Física de restos.

**Aceptación:**

- (pruebas) Compila contra las firmas de Unity y las pruebas del núcleo pasan.
- (revision) En Unity, ver y oír cómo se rompe y comprobar que no queda nada invisible que bloquee.

**Notas:** Bloque 2 pedido por el usuario el 2026-12-17: interiores y destrucción en el Pueblo.

## F03-021 · Apoyo reconstruye la barricada una vez por partida

El soldado de Apoyo, junto a una barricada rota y sin enemigos encima, puede rehacerla una vez por partida con una acción que tarda unos segundos; los bots de Apoyo lo hacen si defienden ese paso.

**Fuera de alcance:** Construcción libre, otras fortificaciones.

**Aceptación:**

- (pruebas) No se reconstruye con alguien dentro del hueco, solo Apoyo, una vez por bando y partida, y sobrevive a guardar y cargar.
- (revision) En Unity, el ciclo completo: entrar, romper y reconstruir en el mismo paso.

**Notas:** Bloque 2 pedido por el usuario el 2026-12-17: interiores y destrucción en el Pueblo.
