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
| F03-011 | PENDIENTE | 1 | NORMAL | Pueblo legible: calle principal, Plaza y puntos de cámara | F03-010 | — |
| F03-012 | PENDIENTE | 1 | NORMAL | Sprint, postura y apuntado con ayuda visible | F03-011 | — |
| F03-013 | PENDIENTE | 1 | CRITICO | Clase Sanitario en el núcleo | F03-010 | — |
| F03-014 | PENDIENTE | 1 | NORMAL | Sanitario jugable en Unity | F03-013, F03-012 | — |
| F03-015 | PENDIENTE | 1 | CRITICO | Granada de mano en el núcleo | F03-013 | — |
| F03-016 | PENDIENTE | 1 | NORMAL | Granada jugable: modelo, sonido y lanzamiento | F03-015, F03-014 | — |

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

## F03-011 · Pueblo legible: calle principal, Plaza y puntos de cámara

Que al entrar en village_32 se distingan el camino de tierra de la calle principal, las paredes encaladas y la zona de captura de la Plaza. Mejorar fachadas, suelo, luz y decoración sin cambiar rutas ni coberturas. Añadir puntos de cámara al escenario (orden 'camera') y dos en el Pueblo para comparar versiones.

**Fuera de alcance:** Interiores, destrucción, nuevas coberturas o muros, Belchite.

**Aceptación:**

- (pruebas) La orden camera se lee, se valida, se escribe y no cambia la simulación (misma huella). village_32 conserva obstáculos y sectores.
- (revision) En Unity, Pueblo de pruebas: los dos puntos de cámara muestran calle principal y Plaza con camino, cal y zona de captura distinguibles.

**Notas:** Bloque 1 pedido por el usuario el 2026-12-17: Pueblo renovado, controles, clases y un arma nueva.

## F03-012 · Sprint, postura y apuntado con ayuda visible

Revisar cómo se sienten el sprint, el cambio de postura y el apuntado en primera y tercera persona y dejar los controles visibles en pantalla, con las teclas asignadas reales.

**Fuera de alcance:** Nuevas acciones, reglas de movimiento del núcleo salvo un error claro.

**Aceptación:**

- (pruebas) El proyecto compila contra las firmas de Unity y las pruebas del núcleo siguen pasando.
- (revision) En Unity: sprint, agacharse, tumbarse y apuntar se notan y la ayuda muestra las teclas reasignadas.

**Notas:** Bloque 1 pedido por el usuario el 2026-12-17: Pueblo renovado, controles, clases y un arma nueva.

## F03-013 · Clase Sanitario en el núcleo

Añadir la clase medic: venda a compañeros cercanos y deja a quien atiende con más vida que el vendaje propio. Los bots sanitarios atienden a heridos de su escuadra que conocen. Medir el efecto en las partidas autónomas.

**Fuera de alcance:** Reanimar caídos, camillas, interfaz de Unity.

**Aceptación:**

- (pruebas) Un sanitario venda a un compañero quieto a su lado; no a enemigos ni a lejanos; instantáneas y escenarios con la clase. Victorias entre 45 y 55 % y atasco sin subir más de 0,2 puntos en los lotes de AI_BASELINE.
- (revision) En Unity, un bot sanitario atiende a un herido cercano.

**Notas:** Bloque 1 pedido por el usuario el 2026-12-17: Pueblo renovado, controles, clases y un arma nueva.

## F03-014 · Sanitario jugable en Unity

Elegir Sanitario al desplegar, vendar a un compañero con la tecla de vendaje y verlo en la figura, el HUD y el sonido.

**Fuera de alcance:** Reglas nuevas del núcleo.

**Aceptación:**

- (pruebas) Compila contra las firmas de Unity y las pruebas del núcleo pasan.
- (revision) En Unity: desplegar como Sanitario, vendar a un compañero y ver el brazalete y el aviso.

**Notas:** Bloque 1 pedido por el usuario el 2026-12-17: Pueblo renovado, controles, clases y un arma nueva.

## F03-015 · Granada de mano en el núcleo

La clase de asalto lleva dos granadas por vida: se lanzan en arco, estallan tras una mecha y dañan en un radio que los muros tapan. Los bots las usan contra enemigos conocidos a cubierto. Medir el efecto en las partidas autónomas.

**Fuera de alcance:** Otras clases o explosivos, destrucción de muros.

**Aceptación:**

- (pruebas) El daño respeta radio y muros, no se lanza sin granadas, la instantánea la conserva y ningún bot apunta a enemigos que no conoce. Victorias entre 45 y 55 % y atasco sin subir más de 0,2 puntos.
- (revision) En Unity, un bot de asalto lanza una granada contra un parapeto.

**Notas:** Bloque 1 pedido por el usuario el 2026-12-17: Pueblo renovado, controles, clases y un arma nueva.

## F03-016 · Granada jugable: modelo, sonido y lanzamiento

Modelo procedimental de granada en la mano y en vuelo, animación de lanzamiento, mecha, explosión con polvo y sonido generado, y tecla propia.

**Fuera de alcance:** Recursos externos de pago o sin licencia clara.

**Aceptación:**

- (pruebas) Compila contra las firmas de Unity y las pruebas del núcleo pasan.
- (revision) En Unity: lanzar una granada como Asalto, verla volar y estallar, y oírla.

**Notas:** Bloque 1 pedido por el usuario el 2026-12-17: Pueblo renovado, controles, clases y un arma nueva.
