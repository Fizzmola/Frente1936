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
| F03-017 | HECHA | 2 | CRITICO | Casa con interior y dos accesos en el núcleo | F03-016 | — |
| F03-018 | HECHA | 2 | NORMAL | Interior de la casa en Unity | F03-017 | — |
| F03-019 | HECHA | 2 | CRITICO | Barricada rompible en el núcleo | F03-017 | — |
| F03-020 | HECHA | 2 | NORMAL | Barricada en Unity: rotura, polvo y sonido | F03-019, F03-018 | — |
| F03-021 | HECHA | 2 | COMPLEJO | Apoyo reconstruye la barricada una vez por partida | F03-020 | — |
| F03-022 | PENDIENTE | 3 | CRITICO | Camión de transporte en el núcleo | F03-021 | — |
| F03-023 | PENDIENTE | 3 | NORMAL | Camión en Unity: subir, conducir y bajar | F03-022 | — |
| F03-024 | PENDIENTE | 3 | COMPLEJO | Sector provisional de Belchite: plaza, calle en ruinas y patios | F03-021 | — |
| F03-025 | PENDIENTE | 3 | NORMAL | Belchite en Unity: ruinas, iglesia y puntos de cámara | F03-024, F03-020 | — |
| F03-026 | PENDIENTE | 3 | COMPLEJO | Los bots usan el camión para llevar la escuadra al borde del pueblo | F03-022, F03-024 | — |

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

## F03-022 · Camión de transporte en el núcleo

Vehículo con estado autoritativo: posición, rumbo, velocidad, asientos (conductor y pasajeros). Subir y bajar junto a él, conducir con acelerador y giro, choque con obstáculos y soldados sin atravesarlos, pasajeros que viajan con él. Orden de escenario 'truck'. Guardado. Misma regla para jugador e IA.

**Fuera de alcance:** Daños, combustible, otros vehículos, física de terceros.

**Aceptación:**

- (pruebas) Un jugador sube, conduce por el Pueblo sin atravesar muros y baja en un sitio libre; los pasajeros viajan con él; sobrevive a guardar y cargar; las batallas sin camión no cambian.
- (revision) En Unity, subir, conducir y bajar (F03-023).

**Notas:** Bloque 3 pedido por el usuario el 2026-12-17: primer sector de Belchite y camión de transporte. Primero subir, conducir y bajar en una partida normal.

## F03-023 · Camión en Unity: subir, conducir y bajar

Camión low-poly procedimental de la época, ruedas que giran, cámara de conducción en tercera persona, teclas de subir/bajar y de conducción, avisos en el HUD, motor por código.

**Fuera de alcance:** Interior detallado, daños visuales.

**Aceptación:**

- (pruebas) Compila contra las firmas de Unity y las pruebas del núcleo pasan.
- (revision) En Unity, en una partida normal del Pueblo: subir al camión, conducir de la base al borde del pueblo y bajar.

**Notas:** Bloque 3 pedido por el usuario el 2026-12-17: primer sector de Belchite y camión de transporte. Primero subir, conducir y bajar en una partida normal.

## F03-024 · Sector provisional de Belchite: plaza, calle en ruinas y patios

Escenario jugable de Conquista con una plaza reconocible presidida por una iglesia, una calle en ruinas (muros rotos y escombros) y una ruta por patios e interiores (casas huecas). Geometría provisional, nivel de confianza C, marcada como no reconstrucción; el recorte y la fecha siguen siendo decisión del usuario.

**Fuera de alcance:** Reconstrucción histórica, varias plantas, edificios girados.

**Aceptación:**

- (pruebas) Válido y justo (pruebas de escenario), victorias entre 45 y 55 %, atasco comparable al Pueblo, los bots cruzan patios e interiores.
- (revision) En Unity, recorrer la plaza, la calle en ruinas y la ruta por patios.

**Notas:** Bloque 3 pedido por el usuario el 2026-12-17: primer sector de Belchite y camión de transporte. Primero subir, conducir y bajar en una partida normal.

## F03-025 · Belchite en Unity: ruinas, iglesia y puntos de cámara

Aspecto de ruina para el escenario provisional: muros con remate roto, escombros, iglesia con torre, sin tejados en lo derruido, cámaras F6/F7.

**Fuera de alcance:** Modelos definitivos, texturas fotográficas.

**Aceptación:**

- (pruebas) Compila contra las firmas de Unity y las pruebas del núcleo pasan.
- (revision) En Unity, fotos F6/F7 de la plaza y de la calle en ruinas.

**Notas:** Bloque 3 pedido por el usuario el 2026-12-17: primer sector de Belchite y camión de transporte. Primero subir, conducir y bajar en una partida normal.

## F03-026 · Los bots usan el camión para llevar la escuadra al borde del pueblo

Una escuadra sube al camión en su base, un bot conduce hasta un punto de desembarco al borde del pueblo y todos bajan y siguen con su orden. El camión vuelve o se queda.

**Fuera de alcance:** Convoyes, varios vehículos por bando, ataque desde el camión.

**Aceptación:**

- (pruebas) En partidas autónomas el camión transporta escuadras sin atascarse y el equilibrio queda entre 45 y 55 %.
- (revision) En Unity, en espectador, ver una escuadra bot llegar en camión.

**Notas:** Bloque 3 pedido por el usuario el 2026-12-17: primer sector de Belchite y camión de transporte. Primero subir, conducir y bajar en una partida normal.
