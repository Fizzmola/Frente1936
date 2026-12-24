# Qué está probado

## Real

### En el PC del usuario

<!-- AUTO -->
Última ejecución de SETUP.bat: 2026-12-16T23:33:58+01:00

| Comprobación real | Resultado |
|---|---|
| Pruebas del gestor en Windows | Ran 103 tests in 129.427s · OK |
| Ramas en GitHub con el mismo SHA | 4 ramas con el mismo SHA |
| claude · haiku · low | DONE · observado claude-haiku-5-5 |
| claude · sonnet · medium | DONE · observado claude-sonnet-5-5 |
| claude · sonnet · high | DONE · observado claude-sonnet-5-5 |
| claude · opus · medium | DONE · observado claude-opus-5-5 |
| claude · opus · high | DONE · observado claude-opus-5-5 |
| codex · gpt-6.1-terra · low | DONE |
| codex · gpt-6.2-sol · low | DONE |
| codex · gpt-6.2-sol · medium | DONE |
| codex · gpt-6.2-sol · high | DONE |
| codex · gpt-6.2-astra · high | DONE |
| Relevo con agentes reales y cuota forzada | correcto: mismo código, rama y tarea; integrado en develop |
<!-- /AUTO -->

### En el PC del usuario, desde una sesión de Claude Code (2026-12-16)

Ryzen 9 7900X3D, 32 GB, RTX 4080 SUPER, Windows 11, .NET SDK 10.0.405, Python 3.13.

| Comprobación | Resultado |
|---|---|
| `dotnet test tests/Frente.Core.Tests` | 31 de 31 |
| `dotnet build tests/Unity.CompileCheck` | Correcto, sin avisos |
| Pruebas del gestor, con las 10 nuevas del trabajo alterno PC/nube | 102 de 102 |
| `tools/sesion_inicio.sh` con Git Bash | Muestra entorno, rama y tarea siguiente |

### En GitHub Actions (máquinas de GitHub, no el PC del usuario)

Se repite en cada subida a `develop` o `task/**`. Gratis en repositorios públicos. Flujo: `.github/workflows/validate.yml`.

| Comprobación | Linux | Windows |
|---|---|---|
| El C# original compila con .NET 10, sin avisos | Correcto | Correcto |
| Pruebas del núcleo | Correcto | Correcto |
| 400 batallas de 10 contra 10 y 400 de 32 contra 32 | Correcto | Correcto, misma huella |
| 400 batallas en Frente 32, 100 de 50 por bando y 40 de 100 por bando | Correcto | Correcto, misma huella |
| 100 Ofensivas, 200 Asaltos y 100 batallas en el pueblo de pruebas | Correcto | Correcto |
| Una batalla cargada continúa igual que la original | Correcto | Correcto |
| Escenarios imposibles y guardados dañados se rechazan | Correcto | Correcto |
| Herramientas de rendimiento e inventario de Belchite | Correcto | Correcto |
| 92 pruebas del gestor | — | Correcto |
| `STATUS.bat` y `START.bat --dry-run` | — | Correcto |
| `game/` compila contra firmas mínimas de Unity | Correcto | Correcto |

La primera medición, hecha con una traducción a Java, se repitió con .NET: las 800 batallas dieron la misma huella.

### En la sesión remota

| Comprobación | Resultado |
|---|---|
| Git: ramas, checkpoints, recuperación, integración y conflictos | Correcto |
| Claude Code 2.1.348 acepta los argumentos del gestor | Correcto, sin sesión iniciada |
| Visores 2D y 3D | Comprobados en Chromium, móvil y escritorio |

### Primera sesión real en la nube (17-12-2026, F00-A11)

| Comprobación | Resultado |
|---|---|
| El hook se ejecuta al abrir la sesión y dice qué tarea toca | Correcto |
| Instalador oficial de .NET | Falla: el proxy rechaza `builds.dotnet.microsoft.com` |
| .NET desde los repositorios de Ubuntu, sin .NET previo | Correcto: 10.0.116 en 26 s, desde el hook |
| `gh repo view` (GraphQL) | Vetado en la nube; el gestor pasa a `gh api repos/...` (REST) |
| `git push` a `develop` y a `task/F00-A11-…` por el proxy de Git | Correcto |
| Pruebas del núcleo con .NET 10.0.116 en Linux | 44 de 44 sobre `d726b53` |
| Pruebas del gestor | 107 de 107 |

F00-A12 (misma máquina, reanudada; no es una sesión nueva):

| Comprobación | Resultado |
|---|---|
| SessionStart al reanudar | Se ejecutó solo: «Entorno: nube · GitHub: actualizado» |
| `dotnet --list-sdks` | `10.0.116 [/usr/lib/dotnet/sdk]` |
| `gestor.py empezar` con `gh` normal | Consulta GitHub por REST y sube la rama |
| El hook exige el SDK 10, no cualquier `dotnet` | Prueba con órdenes falsas: solo runtime u otro SDK → instala; SDK 10 → nada; `~/.dotnet` sin SDK 10 no tapa el del sistema. Falla con el script anterior |

## Sin probar

- **Alfa 0.3:** quedan la prueba interactiva de la candidata, la build de Windows y las mediciones de fotogramas.
- **Nube:** que en una sesión **nueva** (máquina recién creada) SessionStart instale el SDK 10 sin intervención. Se probó ejecutando el hook a mano tras desinstalar .NET y reanudando una sesión, no abriendo una nueva.

## Solo simulado

- Respuestas de Claude y Codex durante una tarea.
- Cuota agotada, errores transitorios, modelos no disponibles y rechazos.
- Relevo entre agentes.
- Cierre de las validaciones de Windows.

## Qué añade SETUP.bat

`dotnet test` del núcleo, pruebas en Windows, hardware, sesión y modelo observado de cada agente, comparación de SHA con GitHub y un **ensayo de relevo**: Claude y Codex reales, en un repositorio desechable, con la cuota agotada **forzada** por el gestor.

Claude y Codex no acceden a GitHub por separado: trabajan sobre la misma carpeta y el gestor sincroniza. Así ninguno necesita credenciales.

## Solo se sabrá cuando ocurra

Que el gestor reconozca una cuota agotada real. Al suceder, conservar el registro de `.orchestrator/logs` y anotarlo aquí.

## Alfa 0.3 (17-12-2026)

| Prueba | Resultado |
|---|---|
| Alfa 0.2 en Unity | Funciona, según el usuario |
| `Unity.CompileCheck` | 0 errores (stubs; no es Unity real) |
| Pruebas del núcleo | 34 de 34 |
| Pruebas de datos (Python) | 7 de 7 |
| F02-010, 32 contra 32, semillas 1-100 | cambios por bot y minuto: de 20,1 a 17,1; líder a mitad: 84 % |
| Regresión, 200 semillas | Pueblo 100-100, Ofensiva 95-105 |
| Unity, build de Windows, rendimiento | NO PROBADO |

### Candidata F03-005

- El registro local del editor muestra avisos recurrentes de IMGUI al cargar `Bahnschrift SemiBold Condensed` en el menú, incluido el acceso al campo de entrenamiento. La candidata usa la fuente de la propia interfaz de Unity.
- En Windows, `dotnet build tests/Unity.CompileCheck -c Release` dio 0 errores y 0 avisos. Una compilación local con .NET y los ensamblados instalados de Unity 6000.3.23f1 dio 0 errores y un aviso preexistente por un campo sin uso en `HeldWeapon`. Ambas comprobaron la compilación, con la ejecución en el editor pendiente.
- `dotnet test tests/Frente.Core.Tests -c Release` pasó 34/34 en la base recuperada, incluida la prueba de blancos quietos, sin disparos y con reaparición. El gestor repite las regresiones al integrar.

| Prueba manual en Unity 6000.3.23f1 | Resultado esperado |
|---|---|
| Pulsar Play y abrir Campo de entrenamiento, Perfil y Configuración | Textos legibles y sin avisos de carga de Bahnschrift en la consola |
| Entrar al campo y desplegar como jefe (★) | Dianas 3D sin armas. Al abatirlas, desaparecen y regresan en la siguiente tanda para la que sean elegibles |
| Completar ejercicios con las teclas asignadas, cambiar de soldado y reiniciar | El cambio cuenta después del despliegue. Una sesión nueva empieza con 0 de 12 |
| Probar Conquista 32 contra 32 desde ambos bandos y alternar FPS/TPS | Posturas, brazos, miras, recarga y cambio de plaza visibles; una partida termina y permite volver al menú |
| Compilar desde el editor, arrancar el ejecutable offline y ejecutar `BENCHMARK.bat --caso batalla_64_player` | Menú y partida en Windows, con CSV y resumen de tres repeticiones |

### Evidencia de Unity encontrada el 17-12-2026

Revisada en `%LOCALAPPDATA%\Unity\Editor\Editor.log`, que solo guarda la última sesión del editor:

| Qué | Dato |
|---|---|
| Editor | Unity 6000.3.23f1 |
| Proyecto abierto | Una copia en la carpeta de Codex (`...\novedades-de-hoi4-chatgpt-conversation-6aec4c5b\Frente1936\game`), **no** la copia principal `Documents\Frente1936` |
| Commit de esa copia | `b3c2325` (F03-007), sin cambios locales cuando se revisó el registro |
| Play | Se entró una vez en modo Play. El registro no muestra excepciones ni errores de compilación |
| Build de Windows | No hay rastro de ninguna build |

Esto prueba que el editor abrió y ejecutó la candidata, no que se completara la lista de comprobación de arriba: no hay resultado del usuario. **Prueba interactiva, build y rendimiento siguen sin confirmar.** Para la próxima prueba, abrir la copia principal en develop y anotar aquí el commit.

### Nueva búsqueda de evidencia sobre `cf1de52` (17-12-2026, después de F03-009)

No hay prueba manual de la candidata actual:

| Qué se buscó | Encontrado |
|---|---|
| `Editor.log` y `Editor-prev.log` | Sin cambios desde el 17-12 a la 01:47. Es la misma sesión de arriba: copia de Codex en `b3c2325` |
| `Library` de la copia principal | Última escritura el 17-12 a la 01:41, antes de F02-012, F02-013 y F03-008 |
| `build/windows/Frente1936.exe` en las dos copias | No existe |
| `Player.log` del ejecutable | No existe |
| `benchmarks/results/` | No existe: el benchmark no se ha ejecutado |

`tools/evidencia_unity.py` (nuevo) da lo mismo y confirma por el reflog que el registro corresponde a `b3c2325`, aunque esa copia esté ahora en `cf1de52`.

**F01-001 sigue BLOQUEADA**, y F03-001, F03-002, F03-003 y F01-002 dependen de ella. El gestor no ofrece ninguna tarea en este entorno hasta que se haga el recorrido de abajo.

### Candidata F03-007

- La comprobación de compilación pasa con las firmas mínimas de CI y con los ensamblados instalados de Unity 6000.3.23f1. La segunda conserva un aviso preexistente en `HeldWeapon`.
- Las pruebas de Python comprueban los argumentos del protocolo y el rechazo de capturas cortas o con resolución distinta. La verificación con un ejecutable de Windows sigue pendiente.

### PR #2 (`task/alpha04-visual-fps`, f493d0a) frente a develop 174d291

Comprobado sin Unity el 17-12-2026:

- Solo cambia `game/Assets/Scripts/HeldWeapon.cs`, que develop no ha tocado desde b3c2325. Fusiona sin conflictos, y la fusión compila contra las firmas mínimas (`Unity.CompileCheck`: 0 errores). No está integrado.
- Distancia del alza al ojo con el arma al hombro (`0.13 + Sight.z` antes; `max(0.13, 0.18 − Sight.z) + Sight.z` después). La cámara recorta a 0,03 m (`CameraRig`).

| Arma (`Gunsmith`) | `Sight.z` | Antes | PR #2 |
|---|---|---|---|
| Fusil de cerrojo | 0,18 | 0,31 m | 0,31 m (igual) |
| Degtiariov DP | −0,11 | **0,02 m: dentro del recorte** | 0,18 m |
| ZB vz. 26 | −0,08 | 0,05 m | 0,18 m |
| Subfusil | −0,02 | 0,11 m | 0,18 m |

El cálculo explica el recorte de las ametralladoras, pero no prueba el aspecto: el cajón y la culata quedan detrás del alza y pueden seguir cortándose.

**Evidencia visual pendiente (manual, ADR 0005).** En Unity 6000.3.23f1, sobre la copia principal:

1. En develop, abrir Conquista 32 y apuntar (botón derecho) con cada una de las 4 armas, de pie, agachado y tumbado. Hacer una captura de cada caso.
2. Cambiar a `task/alpha04-visual-fps`, repetir las mismas capturas y comparar: mira visible y sin corte, el arma no tapa media pantalla, y el retroceso y el balanceo no la meten en la cámara.
3. Anotar aquí el commit de cada lado y el resultado. Si es correcto, el PR puede integrarse en develop.

### Candidata F03-008

- En Windows pasaron las 41 pruebas del núcleo y las 8 pruebas de datos y benchmark. Las cuatro pruebas nuevas cubren duración, límite de salud, cancelación por movimiento o impacto, decisión de la IA y guardado durante el vendaje.
- Compila con las firmas mínimas de CI y con los ensamblados instalados de Unity 6000.3.23f1. La comprobación con los ensamblados conserva el aviso preexistente en `HeldWeapon`.
- Un guardado de formato 3, generado con el núcleo de `060cf47`, se abre en el mismo paso y con la misma huella. El vendaje empieza sin progreso en ese formato. Al volver a guardar se escribe el formato 4.

**Revisión manual pendiente.** En el campo de entrenamiento, desplegar y mantener **N** sin moverse durante cuatro segundos. El HUD debe mostrar el progreso y la salud debe pasar del 55 % al 70 %. Reiniciar y probar que al moverse se cancela el progreso. Reasignar la tecla en Configuración y repetir.

## Recorrido de prueba en Unity

1. Abrir `game/` desde la copia actualizada de `develop` con Unity **6000.3.23f1**. Anotar el SHA de `git rev-parse --short HEAD` y pulsar **Play**. El pie del menú debe mostrar **Alfa 0.3.0**.
2. Entrar en **Campo de entrenamiento** y desplegar. Confirmar que se ven las dianas 3D y el instructor. Mantener **N** sin moverse y comprobar la barra y el cambio de salud. Reiniciar y probar la cancelación al caminar.
3. En **Partida personalizada**, elegir **Conquista**, **Pueblo de pruebas** y **32 por bando**. Comprobar el cambio entre FPS y TPS y observar cómo las escuadras se mueven entre calles y fachadas. Anotar el mapa, el bando, la semilla y los pasos si aparece un fallo.
4. Salir de Play y elegir **Frente 1936 → Compilar para Windows**. Abrir `build/windows/Frente1936.exe` y comprobar que el menú y una partida arrancan sin conexión. [Instrucciones de build](BUILD.md)
5. Cerrar el juego y ejecutar `BENCHMARK.bat --caso batalla_64_player` desde la raíz. Guardar el resumen de `benchmarks/results/` con las tres repeticiones y los ajustes de la prueba. [Protocolo](PERFORMANCE.md)
6. Ejecutar `py -3 tools/evidencia_unity.py` desde la copia principal. Resume, por separado, lo que muestran los registros del editor, la build y el benchmark, y da el commit vigente cuando Unity escribió su registro, sacado del reflog aunque la copia haya avanzado después. No da la prueba por buena: el resultado lo anota el usuario.

### Candidata F03-010

- En el núcleo, la elección de puesto se aplica al entrar y al reaparecer. Las pruebas incluyen jefe sin escuadra marcada, plaza alternativa cuando los jefes están ocupados, selección directa y relevo con Tab.
- **Revisión manual pendiente.** En Partida personalizada, elegir **Función → Jefe** y desplegar sin marcar una escuadra. Debe aparecer «jefe de escuadra» en el HUD y poder dar la orden «Conmigo». Reabrir el despliegue, cambiar la preferencia a **Fila** y comprobar que la siguiente reaparición ofrece un soldado de fila cuando haya plaza. Estrechar la vista Game y verificar que se pueden seleccionar todas las plazas de una escuadra al desplazarse por la lista.

## F03-011: Pueblo legible (17-12-2026)

### Comprobado en la nube (sin Unity)

- Núcleo: nueva orden `camera nombre x y altura rumbo inclinación` en `Scenario` (lista `Cameras`). Se valida (números, dentro del mapa, nombre único, máximo 8, altura 0-200 m, inclinación -90 a 90) y se escribe en `Scenario.Write`. No se refleja con `symmetry` ni entra en el mundo. Convención: x e y en coordenadas del núcleo, rumbo en grados con 0 hacia +y del núcleo y 90 hacia +x, inclinación positiva hacia abajo.
- Pruebas reales: `CamerasAreReadWrittenAndValidated` (lee, reescribe igual y rechaza fuera de mapa, repetida, incompleta, inclinación imposible y más de 8) y `VillageCamerasDoNotChangeTheBattle` (`village_32` con y sin cámaras da la misma huella tras 600 ticks con la misma semilla; la cámara a ras de suelo no cae dentro de un obstáculo).
- `village_32.scenario` no cambia muros, coberturas ni sectores; solo añade dos cámaras: «Calle» (120, 152, 1,7 m, rumbo 180, inclinación 0) y «Plaza» (146, 104, 14 m, rumbo 227, inclinación 22).
- El código de Unity (`BattlefieldView`, `CameraRig`, `Hud`, `Shapes`) compila contra las firmas mínimas (`dotnet build tests/Unity.CompileCheck`). Se añadieron `Mathf.Sign` y los operadores `==`/`!=` de `Vector3` a `UnityApi.cs`.
- Los resultados de las pruebas del núcleo, de compilación y de benchmarks están en el informe de la tarea; no se ha ejecutado Unity.

### Pendiente en Unity (nada visual está comprobado)

Camino de tierra ancho en el eje norte-sur, discos de captura con borde de piedras y cal, zócalo añil u ocre, marcos de puerta, faroles, macetas, balcones, cuerdas de ropa, luz algo más baja y cálida (afecta a todos los mapas), teclas F6/F7/F8/F10 de cámara y rendimiento (número de piezas nuevas). Las teclas son F6, F7, F8 y F10 y no F5 a F8 porque F5 y F9 ya guardan y cargan la batalla.

### Ruta corta de prueba en Unity

1. Play → Partida personalizada → **Pueblo de pruebas** → Conquista, 32 por bando → entrar como espectador (o desplegar y pulsar la tecla de cámara libre).
2. En cámara libre pulsar **F6** («Calle», a la altura de los ojos, en la entrada sur mirando a la Plaza). Mirar: el camino de tierra más claro y ancho con rodadas, sin ir de oeste a este; fachadas encaladas con zócalo añil u ocre; marcos de puerta, faroles, macetas y balcones solo en las casas pegadas a la calle; cuerdas de ropa a unos 4 m entre fachadas enfrentadas; sombras legibles y cal sin quemar.
3. Pulsar **F7** («Plaza», 14 m, en diagonal). Mirar: los tres discos de captura (Norte, Plaza, Sur) más claros que el camino, con borde de piedras y cal; la Plaza es el mayor. Comparar con las casas de las calles laterales, más piedra y más ruinas.
4. Volver a un soldado y confirmar que las rutas y coberturas siguen como antes y que nada decorativo estorba el paso. Anotar fotogramas por segundo antes y después si se aprecia caída.

## F03-012: sprint, postura y apuntado (17-12-2026)

### Hallazgos de la auditoría (lectura de código, sin Unity)

- Alturas de ojos 1,62 / 1,08 / 0,42 m (de pie / agachado / tumbado) con `Lerp(…, dt * 8)`, FOV con `Lerp(…, dt * 11)` y seguimiento de espectador con `dt * 9`: suavizado que depende de los fotogramas (a 30 fps se siente más lento que a 144).
- El balanceo se aplicaba también tumbado (0,7 m/s superaba el umbral de 0,5), era igual al andar que al correr y entraba de golpe; además movía la cabeza en tercera persona.
- Incoherencia con el núcleo: la cámara hacía zoom de apuntado mientras se recargaba, pero `Simulation.Apply` ignora `Aim` con `ReloadUntil > 0`. La mira y el arma (`HeldWeapon`) ya contaban con la recarga; la cámara no.
- Correr cancela apuntar (cámara e intención) y al soltar vuelve solo: coherente. Apuntar tumbado y agachado funciona (el núcleo limita a 1,4 m/s o menos).
- Sin aliento (`Winded`) ya tenía barra y texto en el HUD, pero ninguna señal en la vista.
- Los controles no estaban visibles durante el control de un soldado (solo la ayuda de espectador).

### Cambios

- `CameraRig.cs`: altura de ojos, FOV y seguimiento de espectador con `1 - Mathf.Exp(-k * dt)`; `Aiming` falso durante la recarga (como el núcleo); balanceo solo en primera persona, 0 tumbado, 0,012 agachado, 0,025 andando, 0,04 corriendo, 0,004 apuntando, con transición suave; jadeo leve (±0,008 m, 9 rad/s) con `Winded`. No se tocan velocidades ni reglas.
- `Hud.cs` (`ControlsHelp`): bloque inferior central con la postura actual (+ corriendo / apuntando / sin aliento) y las teclas reales leídas con `Keys.Name`. Interfaz **Completa**: dos líneas (moverse, correr, agacharse, tumbarse, apuntar, disparar, recargar, vendar, otro soldado, vista, desplegar, órdenes); **Reducida**: una línea corta; **Inmersiva**: nada. La tecla «Cambiar la interfaz» (F2 por defecto) ya recorre los tres modos y sirve para ocultarla. Se oculta al abrir el despliegue.
- Sin cambios en el núcleo ni en `UnityApi.cs` (solo `Mathf.Exp` y `Mathf.Sin`, que ya existían).

### Pruebas reales ejecutadas en la nube

- `dotnet test tests/Frente.Core.Tests`: Passed 46, Failed 0.
- `dotnet build tests/Unity.CompileCheck`: correcto, 0 advertencias, 0 errores.
- `python3 -m unittest discover -s tests/benchmarks`: 13 tests, OK.
- No se ha ejecutado Unity: nada de lo siguiente está comprobado visualmente.

### Ruta corta de prueba en Unity (pendiente)

1. Menú → Partida personalizada → **Pueblo de pruebas** → Conquista → desplegar en un soldado (primera persona).
2. Debajo del centro de la pantalla debe verse la ayuda de dos líneas con las teclas, y encima el texto «DE PIE». Mirar que no tape salud ni munición.
3. Correr (Mayús izq.) por la calle principal: el FOV se abre un poco, hay balanceo algo mayor y aparece «· corriendo». Seguir corriendo hasta quedarse «sin aliento»: jadeo ligero y aviso en la ayuda.
4. Agacharse (C) y tumbarse (Z): la vista baja con suavidad, sin saltos; tumbado no hay balanceo. Probar con el límite de fotogramas en 30 y en 144 y comparar que la bajada dura lo mismo.
5. Apuntar con el botón derecho (de pie, agachado y tumbado): zoom suave, balanceo casi nulo, «· apuntando». Mantenerlo y pulsar R: el zoom se quita durante la recarga y vuelve al acabar.
6. Pulsar F2 dos veces: Reducida (una línea) e Inmersiva (sin ayuda). Reasignar «Correr» y «Agacharse» en Ajustes y comprobar que la ayuda muestra las teclas nuevas. Cambiar a tercera persona (V): sin balanceo de cabeza.

## F03-013: clase Sanitario en el núcleo (17-12-2026)

Comprobado en la nube:

| Prueba | Resultado |
|---|---|
| `dotnet test tests/Frente.Core.Tests` | 52 de 52: vendaje a compañero en 3 s hasta 100, solo sanitarios, nunca a enemigos ni a más de 2 m, se interrumpe si el herido se aleja o muere, el bot acude y atiende y no lo hace con fuego encima, y el vendaje sobrevive a guardar y cargar a mitad |
| `dotnet build tests/Unity.CompileCheck` | 0 errores, 0 avisos. La clase cabe en menús, HUD y perfil (cuatro clases) |
| Partidas autónomas | Ver [AI_BASELINE.md](AI_BASELINE.md#f03-013-clase-sanitario-17-12-2026) |

Guardados: el formato de estado pasa a la versión 5 y se siguen leyendo los de la 3 y la 4. La lectura de la 4 se apoya en que cada campo nuevo se lee solo si el guardado lo tiene; no se ha probado con un archivo real de la versión 4.

Pendiente en Unity (F03-014 añade lo jugable: aviso, figura y sonido):

1. Menú → Pueblo de pruebas → espectador. Activar el diagnóstico de la IA y seguir (Tab) a un soldado marcado «Sanitario».
2. Tras un tiroteo, comprobar que en algún momento muestra «acude a un herido» y después «atiende a un herido» junto a un compañero, y que este se levanta con la vida casi llena.
3. En el despliegue, la clase «Sanitario» aparece en el selector, y en el perfil hay una cuarta fila de clase.

## F03-014: Sanitario jugable (17-12-2026)

Qué se hizo (solo presentación Unity; el núcleo no cambia):
- `Hud.cs`: indicación «[tecla] Vendar a <clase> (quieto)» con la tecla real cuando el jugador sanitario tiene un compañero atendible (`Sim.Patient`); la barra de vendaje usa `MedicDuration` (3 s) si es sanitario y muestra la clase del herido; cruz roja sobre los compañeros de escuadra con vida < 60 a menos de 40 m; avisos «Has vendado a …» y «Te ha vendado un sanitario» (distingue `B >= 0`); `ClassMark` con cuatro clases.
- `BattlefieldView.cs`: brazalete blanco con cruz roja en el brazo izquierdo y bolsa de cura con cruz en la cadera para los sanitarios de ambos bandos; mientras venda a otro se agacha y baja la cabeza.
- `Gunsmith.cs`: nuevo modelo `Mosqueton` (variante corta del Mauser: cañón y guardamanos recortados), asignado a la clase sanitario en ambos bandos.
- `BattleAudio.cs`: disparo de mosquetón (variante más seca y corta) y sonido de venda generado por código al completarse un vendaje.

Pruebas reales (nube):
- `dotnet build tests/Unity.CompileCheck`: 0 advertencias, 0 errores.
- `dotnet test tests/Frente.Core.Tests`: 52 superadas, 0 fallos.
- `python3 -m unittest discover -s tests/benchmarks`: 13 pruebas, OK.

NO probado (requiere Unity): nada visual ni sonoro está verificado; las proporciones del brazalete, la bolsa, el mosquetón y la pose agachada pueden necesitar ajuste. El sanitario no gira hacia el herido, solo se agacha y baja la cabeza.

Ruta corta en Unity: Menú → Pueblo de pruebas → Conquista → elegir clase Sanitario en el despliegue → buscar a un compañero herido (vida < 60 para la cruz; < 85 para poder vendarlo, a ≤ 2 m) → comprobar la cruz roja sobre él, la indicación con la tecla de vendar, la barra de 3 s, el aviso «Has vendado a …» y el sonido de venda; en tercera persona, mirar brazalete, bolsa y mosquetón (más corto que el Mauser).

## F03-015: granada de mano en el núcleo (17-12-2026)

Comprobado en la nube:

| Prueba | Resultado |
|---|---|
| `dotnet test tests/Frente.Core.Tests` | 59 de 59. Vuelo y caída donde se apunta, mecha de 4 s, daño según la distancia, muro alto que detiene el lanzamiento y tapa la onda, dos por vida con pausa entre lanzamientos, solo la clase de asalto las lleva, una baja propia no cuenta y la granada en el aire sobrevive a guardar y cargar. El bot solo lanza contra un enemigo que conoce, parapetado, y nunca con compañeros cerca del punto de caída |
| `dotnet build tests/Unity.CompileCheck` | 0 errores, 0 avisos |
| Partidas autónomas | Ver [AI_BASELINE.md](AI_BASELINE.md#f03-015-granada-de-mano-17-12-2026) |

Los guardados pasan a la versión 6 de estado: los de 3, 4 y 5 se siguen leyendo campo a campo, sin probar con archivos reales anteriores.

Pendiente en Unity: F03-016 le da modelo, lanzamiento, explosión y sonido. Hasta entonces, los eventos `GrenadeThrown` y `Explosion` no se dibujan y un bot de asalto puede herir sin que se vea la granada.

## F03-016: granada jugable (17-12-2026)

Qué se hizo (solo presentación Unity; el núcleo no cambia):
- `Prefs.cs` / `PlayerInput.cs`: nueva acción `Act.Grenade` («Lanzar granada»), al final del enum para no desordenar las teclas guardadas; aparece sola en la lista de teclas de `SettingsPanel`. Tecla por defecto **G**: en modo jugador no la usa ninguna otra acción; en `CameraRig.Spectate` G alterna la cámara automática, pero ese método solo corre sin soldado (`Seat == null`), así que no choca. Se envía `Intent.Throw` solo en el fotograma de pulsación y solo si `Sim.CanThrow(soldado)`.
- Distancia (`PlayerInput.GrenadeDistance(pitch)`), con «arriba» = −`Pitch`: mirando al frente 8 m; sube linealmente hasta 30 m a +35° hacia arriba (más arriba se queda en 30); baja linealmente hasta 5 m a 20° hacia abajo. El núcleo la limita a 5–30 y la recorta si hay un muro alto.
- `Hud.cs`: «Granadas: N [G]» sobre la munición (solo clase de asalto); la ayuda de controles añade la tecla solo para Asalto; al apuntar con granadas, marcador cuadrado en el suelo con la distancia (misma fórmula y recorte por muro que el núcleo).
- `BattlefieldView.cs`: granada procedimental (cuerpo oval, cinturón, cuello, palanca y anilla; sin marcas) en un grupo de 8 objetos reutilizados que se coloca cada fotograma leyendo `Sim.Grenades`; vuela en parábola de From a X/Y (sale a 1,5 m, altura máxima 0,25×distancia) y reposa en el suelo con humo de mecha hasta `ExplodeTick`. Gesto de lanzar de 0,5 s en las figuras (brazo atrás y adelante). Explosión: destello con luz, nube de polvo y tierra que sube y se disipa, 12 escombros con gravedad que reposan en el suelo.
- `HeldWeapon.cs`: en primera persona el arma y los brazos bajan y vuelven 0,5 s al lanzar.
- `CameraRig.cs`: sacudida suave al cuadrado de la cercanía (nula a 45 m), solo sobre la rotación final: no desvía la puntería.
- `BattleAudio.cs`: explosión generada por código (golpe grave + ruido que decae) en 3D con la misma atenuación que los disparos, más un trueno propio atenuado si está a menos de 40 m; tintineo metálico de la espoleta al lanzar.

Pruebas reales (nube):
- `dotnet build tests/Unity.CompileCheck`: 0 advertencias, 0 errores.
- `dotnet test tests/Frente.Core.Tests`: 59 de 59.
- `python3 -m unittest discover -s tests/benchmarks`: 13 pruebas, OK.

NO probado (requiere Unity): nada visual ni sonoro está verificado. Proporciones y tamaño de la granada (1,4 veces la real), altura del arco, color y volumen del polvo, intensidad de la sacudida, el gesto del brazo y el volumen de la explosión pueden necesitar ajuste. La compilación contra los stubs no comprueba el comportamiento real de Unity (p. ej. que `Light` en el destello o el borrado de objetos por tiempo funcionen como se espera).

Ruta corta en Unity: Menú → Pueblo de pruebas → Conquista → elegir clase Asalto en el despliegue → mirar hacia la Plaza y pulsar G a ras de horizonte, y otra vez mirando más arriba. Comprobar: contador «Granadas: 2» → 1 → 0, marcador en el suelo al apuntar (botón derecho), vuelo en arco, reposo con humo, explosión con destello, polvo, escombros y sonido, sacudida si se queda cerca, y que la tercera no sale. Probar también la reasignación de la tecla en Ajustes y una clase distinta (sin contador ni tecla en la ayuda). En espectador (Observar desde el menú o sin soldado): seguir con Tab a un bot de asalto hasta que lance y ver el mismo ciclo.

## F03-017: casa con interior en el núcleo (17-12-2026)

Comprobado en la nube:

| Prueba | Resultado |
|---|---|
| `dotnet test tests/Frente.Core.Tests` | 62 de 62. La orden `house` se lee, se valida y se reescribe; se recorre de puerta a puerta; los muros tapan paso y vista y las puertas no; la reflejada coincide; la ruta de la calle lateral a la principal la atraviesa; y en una batalla real los bots entran sin quedar dentro de un muro |
| `dotnet build tests/Unity.CompileCheck` | 0 errores, 0 avisos |
| Partidas autónomas | Ver [AI_BASELINE.md](AI_BASELINE.md#f03-017-casa-con-interior-en-el-pueblo-17-12-2026) |

Pendiente en Unity: hasta F03-018, los muros de la casa se dibujan como tapias de piedra de 2,4 m sin tejado. Lo que se ve coincide con la colisión, pero aún no parece una casa. Prueba: en el Pueblo, ir a la calle lateral oeste, a la altura de la casa entre Norte y Plaza (puerta en x 97, y 49), entrar y salir por la puerta este a la calle principal. La del otro bando es la reflejada.

## F03-018: interior de la casa (17-12-2026)

**Qué se hizo (solo presentación; el núcleo no cambia).**
- `BattlefieldView.Build` ya no dibuja con `Building()` los obstáculos altos que coinciden (coordenadas iguales, tolerancia 1e-6) con algún tramo de `House.Walls()` de `World.Houses`; cada casa hueca se dibuja con `BuildHouse`.
- Muros: cada tramo de `House.Walls()` a 3,6 m, repartido en dos cajas pegadas (exterior encalado con zócalo añil u ocre hasta 0,9 m; capa interior de 10 cm de encalado más gris). Dintel de pared por encima de 2,2 m y viga de madera sobre cada hueco; jambas de 10 cm y 2 cm de relieve en las caras del muro (nunca en el paso). Ventanas ciegas (planos oscuros de 2 cm) en los tramos de muro de al menos 2,5 m.
- Suelo de baldosa de barro de 3 cm. Mobiliario (alacena, banco, cántaros) a menos de 0,3 m de las paredes, a más de 1 m de cada puerta y de las esquinas; nada en el centro.
- Tejado a dos aguas y chimenea en un objeto propio por casa (fuera de los lotes estáticos); `UpdateRoofs` lo oculta si la cámara está dentro de la planta (`House.Inside`) a menos de 5 m de altura o si el soldado del jugador está dentro. Luz interior: no se baja la luz ambiente; se justifica porque, con el tejado visible desde fuera, proyecta sombra, y al entrar se oculta (cambiar el ambiente globalmente afectaría a todo el mapa y complica sin ganancia medida).
- `CameraRig.KeepOutOfWalls`: los muros finos ya son obstáculos altos normales, así que la cámara en tercera persona se acerca igual; dentro de una casa se limita su altura a 2,6 m (bajo el dintel y sin pasar sobre el tejado oculto).

**Cómo se garantiza que lo dibujado coincide con la colisión.** Los muros, dinteles y viga se construyen con las mismas coordenadas de `House.Walls()` (planta exacta; las dos cajas de cada muro suman la misma planta, sin salientes); los huecos son los que deja el núcleo. Lo único que sobresale (jambas, ventanas ciegas: 2 cm) está sobre las caras del muro, no en los huecos. El mobiliario (profundidad 0,3 m) no tiene colisión en el núcleo: un soldado (radio 0,4 m) puede solaparse visualmente con él; se aceptó por la restricción de 0,3 m y no ocupa el paso ni las puertas.

**Pruebas reales (nube, sin Unity).**
- `dotnet build tests/Unity.CompileCheck`: compilación correcta, 0 advertencias, 0 errores.
- `dotnet test tests/Frente.Core.Tests`: 62 superadas, 0 fallidas.
- `python3 -m unittest discover -s tests/benchmarks`: 13 pruebas, OK.
- No verificado: nada de lo visual (compila contra firmas mínimas, no se ejecutó en Unity).

**Ruta corta en Unity (pendiente de comprobar, nada marcado como probado).** Pueblo de pruebas, calle lateral oeste entre Norte y Plaza; entrar por la puerta oeste (x 97, y 49), recorrer el interior en primera y tercera persona, salir por la puerta este a la calle principal. Comprobar: el tejado se oculta al entrar y reaparece al salir; dinteles y viga sobre ambas puertas; baldosa y muros interiores más sucios; mobiliario pegado a la pared sin tapar puertas; no se atraviesan muros visibles ni hay muros invisibles (probar también la casa reflejada); en tercera persona la cámara no atraviesa muros ni dinteles; el tejado (material de tejas en malla sin UV en metros) no se ve estirado; sin parpadeos de z-fighting en suelo y bases de muro.

## F03-019: barricada rompible en el núcleo (17-12-2026)

Comprobado en la nube con pruebas reales (`dotnet test tests/Frente.Core.Tests`, 68/68):

- **Entera bloquea.** Una barricada entera bloquea paso, vista, línea de marcha y navegación. Rota, deja de bloquearlos y acorta la ruta del callejón. Al rehacerla vuelve exactamente al mapa de partida (`BarricadeBlocksWholeAndOpensOnlyItsZoneWhenBroken`).
- **Solo cambia su zona.** Romperla rehace menos del 10 % de las celdas del mapa. Lo rehecho coincide celda a celda con calcular el mapa entero sin ella.
- **Rotura con granada.** Una granada lanzada contra ella la rompe, y el suceso `BarricadeBroken` nombra a quien la lanzó. Una a unos 5 m solo la daña (`BarricadeHit`).
- **Guardado.** El estado roto sobrevive a guardar y cargar, con la misma huella antes y 600 tics después (`GrenadeBreaksTheBarricadeAndTheBreachSurvivesSaving`).
- **Partida real.** En una partida real de 4 min, nadie pisa la caja de una barricada entera y los bots cruzan el hueco cuando está rota (`BotsUseTheOpenBreachAndNeverWalkThroughAWholeBarricade`). Los Asaltos bot la rompen solos sin herir a los suyos (`AssaultBotsBreachTheBarricadeWithoutHurtingTheirOwn`).
- **Medidas.** Están en `docs/AI_BASELINE.md`: Pueblo 50,5 % en 600 partidas y 1,4 barricadas rotas por partida.

Unity: el minimapa, el mapa grande y la cámara en tercera persona ignoran una barricada rota. Compila contra las firmas, con 0 avisos. **No probado en el editor.** El dibujo propio de la barricada, que desaparezca al romperse, el polvo y el sonido son F03-020. Hasta entonces se dibuja como una tapia que no desaparece.

## F03-020: barricada en Unity (17-12-2026)

**Qué se hizo.** `BattlefieldView` ya no dibuja el cuerpo de una barricada como tapia de piedra: `Build` salta los obstáculos que son `world.Barricades[i].Body` (comparación por referencia) y crea un objeto propio por barricada, fuera de los lotes estáticos. Modelo procedimental: sacos terreros a todo lo ancho, postes y vigas cruzadas en las dos caras, puerta arrancada y rueda de carro volcado. Hasta 2,3 m de alto. Al romperse se oculta entero y aparecen escombros planos (tablas, sacos reventados, arena; ≤ 0,25 m). `BattleAudio` suma golpe de madera, rotura con crujidos y derrumbe, y martilleo/arrastre al rehacerla (todo sintetizado). `CameraRig` sacude la vista con la rotura a unos 25 m. El minimapa y el mapa grande dibujan en naranja las barricadas en pie.

**Cómo se garantiza que lo dibujado coincide con la colisión.**
- El modelo se construye con la caja del núcleo (X0..X1, Y0..Y1, centro por `ToWorld`) y se orienta por su eje largo; todas las piezas quedan a 6 cm del borde como mínimo, sin giros que las saquen de ella; la sacudida es de 2,5 cm.
- El estado sale de `Barricade.Broken` (= `Body.Open`) y `Barricade.Health`, revisado cada frame, no de los sucesos: una barricada rota al cargar partida sale ya con escombros. Roto: modelo oculto, escombros visibles. Entero: modelo completo. Dañada: nivel 1 con vida < 100, 2 con < 66 y 3 con < 33, que tumba vigas, la puerta y la rueda y deja astillas sobre los sacos, siempre dentro de la caja. Rehecha (`Broken` falso): vuelve el modelo y se quitan escombros.
- Los suelos de escombros no tienen colisión (el núcleo ignora la caja abierta) y miden menos que un tobillo; las astillas y tablas voladoras son efectos que desaparecen solos.
- Las losetas de adoquín tampoco cuentan la barricada como casa.

**Pruebas reales (nube, sin Unity).**
- `dotnet test tests/Frente.Core.Tests`: 68/68 correctas.
- `dotnet build tests/Unity.CompileCheck`: compila, 0 avisos, 0 errores. No hizo falta añadir firmas nuevas.
- `python3 -m unittest discover -s tests/benchmarks`: 13 pruebas, OK.

**No probado.** Nada visual ni sonoro se ha visto ni oído: no hay Unity en la nube. Pendiente: que el modelo cabe de verdad en la caja a la vista, que los escombros no parecen obstáculo, el aspecto del polvo y su duración, el volumen y timbre de los sonidos y la sacudida de cámara. Los 6 cm de holgura y las alturas son cálculos de código, no medidas en pantalla.

**Ruta corta en Unity (pendiente de comprobar, nada marcado como probado).** Pueblo de pruebas, bando Republicanos, clase Asalto. Ir al callejón oeste de la Plaza (x 80, y 62–70; entre las manzanas al oeste de la Plaza) y mirar la barricada: debe ocupar exactamente su caja, sin salirse. Lanzar una granada (G) a unos 10 m: ver y oír el impacto (astillas, polvo pequeño, golpe seco); repetir hasta que se rompa: nube grande de polvo que tarda unos segundos en asentarse, tablas que saltan, crujido y derrumbe, sacudida de cámara si se está cerca; el modelo desaparece y quedan escombros planos. Cruzar el hueco: comprobar que no queda nada invisible que bloquee ni nada visible que no bloquee, y que los escombros se pueden pisar. Probar también la reflejada (x 158–160, y 90–98). Minimapa: barricada en naranja en pie y sin ella al romperse. F5 y F9 guardar y cargar con la barricada rota: debe volver rota, con escombros y sin modelo. Mirar una barricada dañada (una granada a unos 5 m solo la daña): debe verse alguna viga o la puerta caída.

## F03-021: Apoyo rehace la barricada una vez por bando (17-12-2026)

Comprobado en la nube con pruebas reales (`dotnet test tests/Frente.Core.Tests`, 72/72; `dotnet build tests/Unity.CompileCheck`, 0 avisos):

- **Rehacer con Apoyo.** Apoyo la rehace tras 5 s quieto. Vuelve a bloquear paso y navegación, con la resistencia completa. Su bando no puede rehacerla otra vez; el otro bando puede, una vez (`SupportRebuildsTheBarricadeOncePerSide`).
- **Quién y dónde.** Un Fusilero no puede rehacerla. Con alguien en el hueco no se rehace y el progreso se queda a cero. Lejos de la barricada tampoco se puede (`OnlySupportRebuildsAndNeverWithSomeoneInTheGap`).
- **Guardado.** Guardar a mitad de la reconstrucción conserva el progreso, y la partida cargada sigue igual que la original. Lo rehecho también se guarda (`RebuildingSurvivesSavingMidway`).
- **Bots.** En partidas reales, un Apoyo bot rehace la barricada que defiende su escuadra (`SupportBotsRebuildTheBarricadeTheyDefend`, desde la semilla 75). Las medidas están en `docs/AI_BASELINE.md`.

Unity, compilado pero **no probado en el editor**:

- Con Apoyo, la tecla de vendar, si no hay que vendarse, rehace la barricada.
- El aviso explica por qué sí o por qué no: bando que ya la rehízo, alguien en el hueco, demasiado lejos. Durante la reconstrucción se ve una barra de progreso de 5 s.
- La ayuda de controles lo menciona.
- La reaparición de la barricada, con su polvo y golpes de martillo, es de F03-020.

Ruta corta en el editor:

1. Pueblo de pruebas, Republicanos.
2. Romper la barricada del callejón oeste de la Plaza (x 80, y 62–70) con una granada de Asalto.
3. Cambiar a Apoyo en el despliegue, o tomar un Apoyo con la transferencia.
4. Ponerse al lado de la barricada rota y mantener la tecla de vendar 5 s, quieto.
5. Comprobar la barra, el sonido y que el modelo vuelve. El paso queda cerrado.
6. Repetirlo para ver el aviso «Tu bando ya rehízo esta barricada».
7. Probar con un compañero dentro del hueco.

## F03-025: aspecto del Belchite provisional (17-12-2026)

La iglesia ocupa su huella anterior, con una nave, puerta rematada en arco y campanario. La fachada mira hacia la plaza. Los otros muros altos muestran remates irregulares y escombros bajos. Las casas transitables conservan sus dos puertas y el tejado que se oculta en el interior. El patio oeste muestra dos instancias de una [caja CC0 de Kenney](ASSET_LICENSES.md).

**Comprobado fuera del editor.** `dotnet build tests/Unity.CompileCheck` pasa con 0 errores y avisos. El OBJ conserva posiciones, UV, normales y caras del archivo original. La paleta de 512 × 512 se conserva íntegra. Doce partidas headless con las mismas semillas conservan exactamente las huellas y las métricas de `56a169e`.

**Recorrido pendiente en Unity.** Abre Belchite provisional en Partida personalizada. Desde cámara libre o espectador, comprueba los tres encuadres:

1. **F6, Plaza.** La puerta de la iglesia y el campanario se ven desde la plaza. Comprueba que se distingue el hueco de la campana.
2. **F7, Patio.** Busca dos cajas de madera al pie del muro, a la izquierda de la puerta. Comprueba que se ven los colores de su paleta. Entra por la puerta oeste y sal por la este.
3. **F8, Ruinas.** Comprueba que se ven los perfiles rotos y los escombros bajos. Recorre los pasos entre muros y verifica que las cajas decorativas quedan fuera de la ruta habitual.

## F03-027: materiales comunitarios de Belchite (17-12-2026)

Se importaron dos mapas de color CC0 a 1024 × 1024. Se comprobaron los MD5 del catálogo de Poly Haven y se registraron los SHA-256 en [el inventario](ASSET_LICENSES.md). La cal se aplica al exterior de las casas huecas y a la nave de la iglesia. El adoquín queda dentro de la Plaza, cuyo borde sigue marcando la captura. Ambos usan las UV en metros del render de escenario.

**Pendiente en Unity.** En Belchite, compara el adoquín desde **F6** y en primera persona. Con **F7**, mira la cal de cerca y comprueba que siga distinta del zócalo de color y del material interior al cruzar el umbral. Regresa al Pueblo de pruebas y comprueba sus materiales habituales. Las pruebas automáticas comprueban el núcleo y la compilación contra firmas de Unity.

## F03-022: camión de transporte en el núcleo (18-12-2026)

Comprobado en la nube con pruebas reales (`tests/Frente.Core.Tests/VehicleTests.cs`, 9 pruebas; 82/82 en total):

- **Escenario.** El camión se lee, se refleja, se valida y se escribe. Se rechazan el bando 2, uno encima de un muro, uno fuera del mapa y dos solapados.
- **Subir, conducir y bajar.** Un jugador sube, acelera por encima de 8 m/s y choca con un muro sin atravesarlo: el morro se queda en x ≤ 60. Después baja en un sitio libre junto al camión.
- **Quién puede subir.** Solo los de su bando, cerca de él y con el camión casi parado. En marcha nadie sube ni baja.
- **Pasajeros.** Viajan en su asiento en cada tic y no disparan aunque lo pidan. Bajan por su costado cuando el camión para.
- **Choques con soldados.** Se para antes de alguien a pie y nadie atraviesa el camión andando.
- **Recorrido.** Por el Pueblo va de la base (4, 80) al borde del pueblo (68, 67) por la calle abierta del oeste, sin tocar muros ni a nadie.
- **Guardado.** Guardar en marcha y cargar da la misma huella y la misma posición 200 tics después.
- **Bots y bajas.** Un bot que se queda en el asiento baja en cuanto el camión se para. Al morir se libera el asiento.

Unity: **sin cambios aún.** El camión no se dibuja ni se controla hasta F03-023.

## F03-023: camión en Unity (18-12-2026)

**Qué se hizo.** El camión del núcleo (F03-022) se dibuja, se conduce y se oye en Unity. No se tocó `src/Frente.Core`.

- **Modelo** (`BattlefieldView.Trucks.cs`, procedimental low-poly de los años 30; no hay recurso CC0 de época accesible desde la nube, así que no se importó nada): cabina con parabrisas inclinado, ventanillas, techo y salpicadero, morro con capó, radiador, faros y parachoques, guardabarros, caja de tablas con portón y testero, bancos, lona en los camiones pares y descubierto en los impares, cuatro ruedas con radios (traseras dobles). Huella dentro de la caja de 6 × 2,2 m del núcleo (centro = X, Y) y unos 2,6 m de alto con lona. Pintura distinta por bando (verde oliva apagado y arena parda), sin símbolos. El morro es corto (unos 0,5 m): los asientos del núcleo fijan la cabina y la caja dentro de los 6 m.
- **Estado y movimiento.** Un objeto por camión, interpolado entre pasos como los soldados. Las ruedas giran con `Speed` y las delanteras giran con `Steer`. Los soldados montados se dibujan sentados en su asiento (muslos horizontales, sin animación de andar) y miran como el camión.
- **Entrada** (`PlayerInput`, `Prefs`). Nueva acción `Act.Use` («Subir o bajar del camión»), reasignable, tecla por defecto **E**, que envía `Use` en la pulsación (con latch, para no perderla entre dos pasos). Conductor: avanzar → `Drive` +1, retroceder → `Drive` −1, A → `Turn` +1, D → `Turn` −1. Pasajero: no mueve. Montado no envía `Fire`, `Throw`, vendaje ni recarga.
- **Cámara.** Tercera persona: 9 m detrás y 4 m arriba del camión, mira a 1,5 m sobre él, rumbo suavizado (constante 3 s⁻¹), con `KeepOutOfWalls`. Primera persona: desde el asiento, y la vista gira con el camión en las curvas.
- **HUD.** «[E] Subir al camión» cuando `MountableBy` no es null; montado «[E] Bajar», «Frena para bajar» (más de 1,5 m/s) o «No hay sitio para bajar» (`ExitPoint` null); velocímetro en km/h con barra y «R» en marcha atrás; ayuda de controles de conducción y de pasajero; camiones propios en el minimapa (todos si se observa).
- **Sonido** (`BattleAudio`, `Synth.Engine`). Motor sintetizado (bucle de 1 s con armónicos y latido a 22 Hz, tono de 0,8 a 2,1 veces según la velocidad) en 3D sobre cada camión con conductor, con la misma caída con la distancia que los demás sonidos; golpe de puerta al subir o bajar (`Mounted`, `Dismounted`); sin pasos de soldado mientras se va montado.

**Decisiones.**

- **Tecla.** E es también la de «Cámara libre: subir». No chocan en la práctica: la cámara libre solo se usa sin soldado y `Use` solo se lee con soldado. Si el jugador quiere separarlas, ambas se reasignan en Ajustes. Las preferencias guardadas antiguas se guardan por nombre (`tecla_<Act>`) y la acción nueva se añade al final del enum: una preferencia sin `tecla_Use` toma el valor por defecto (E). No se ha ejecutado en Unity; se deduce del código de `Prefs.Load`.
- **Convención de giro, comprobada leyendo el núcleo** (`Simulation.Drive`): `Turn` positivo da `Steer` positivo y `Heading += velocidad / batalla · tan(Steer) · dt`, es decir, el rumbo aumenta (antihorario en x, y del núcleo = a la izquierda) con el camión avanzando. Por eso A (izquierda) = `Turn` +1. En Unity el rumbo `h` del núcleo es el vector (cos h, 0, −sin h), igual que para los soldados (`LookX`, `−LookY`), y la guiñada es `atan2(cos h, −sin h)`: h = 0 (este) → 90°, h = 90° (norte, −z) → 180°. Las ruedas delanteras giran `−Steer` en y porque una guiñada positiva en Unity es a la derecha. Es una comprobación de código y aritmética, no de pantalla.

**Pruebas reales, ejecutadas en la nube.**

- `dotnet test tests/Frente.Core.Tests`: 82 superadas, 0 fallos.
- `dotnet build tests/Unity.CompileCheck`: 0 avisos, 0 errores (se añadieron los stubs `Mathf.LerpAngle`, `Transform.TransformPoint`, `AudioSource.isPlaying` y `AudioSource.Stop`).
- `python3 -m unittest discover -s tests/benchmarks`: 13 superadas.

**No comprobado: nada visual ni sonoro se da por probado.** El modelo, la altura de los pasajeros sentados, la cámara, el velocímetro y el sonido no se han visto ni oído. Tampoco se ha cargado una preferencia antigua en Unity.

**Ruta corta en Unity (pendiente).** Pueblo de pruebas, Conquista 32 contra 32, bando Republicanos:

1. Al desplegar, ve detrás de la base, al oeste (x 4, y 80 del núcleo). Debe verse un camión, y «[E] Subir al camión» al acercarte (a menos de 2,5 m).
2. **E** para subir: el soldado queda sentado al volante, suena la puerta y arranca el motor al ralentí. Alterna primera y tercera persona (V).
3. Conduce con W hacia el este por el borde del pueblo (x ≈ 68, y ≈ 67, callejón oeste de la Plaza). A gira a la izquierda y D a la derecha; las ruedas delanteras deben acompañar. El tono del motor sube con la velocidad y el velocímetro llega hasta unos 40 km/h.
4. Comprueba que no atraviesa muros y que se para ante soldados a pie.
5. Frena (S). Con más de 1,5 m/s debe decir «Frena para bajar»; parado, **E** baja y suena la puerta.
6. Repite con un compañero en la caja (un bot con el camión parado): debe viajar sentado en su asiento. Hazlo también desde el bando Nacionales.

## F03-026: los bots llevan a su escuadra en camión (18-12-2026)

**Qué se hizo** (núcleo; Unity sin cambios, porque el camión ya se dibuja desde el estado):

- **Desembarcos.** Nueva orden de escenario `dropoff x y bando`, reflejada al otro bando. Se valida que quepa un camión y que haya ruta de camión desde cada camión de ese bando.
  - En el Pueblo hay tres por bando al borde del pueblo, frente a los callejones de Norte, Plaza y Sur: (63, 47), (63, 67) y (63, 97).
  - Van en coordenadas impares, en el centro de su casilla, para que el reflejo caiga en la casilla reflejada. Con 64 el bando 1 llegaba 2 m antes y ganaba el bando 0 (56 %).
- **Decisión.** Cada segundo, cada camión parado, libre y vacío busca una escuadra de su bando. Tiene que tener orden y estar a 35 m o menos del camión, sin contacto cercano, con tres o más vivos y todos bots. Solo sale si el desembarco más cercano a su objetivo le ahorra 50 m o más y hay ruta de camión.
- **Secuencia.**
  1. El conductor (el más cercano que no es el jefe) sube primero y los demás después.
  2. Sale cuando están todos, o a los 25 s si van al menos dos.
  3. Conduce por una rejilla de camión (1,7 m de holgura) y frena en las curvas y al llegar.
  4. A 4 m del desembarco frena. Los de la caja saltan por debajo de 1 m/s y el conductor, con el camión quieto.
  5. La escuadra sigue a pie con la misma orden. El transporte no la cambia.
- **Si algo sale mal.**
  - Si se queda parado queriendo avanzar, da 1,5 s de marcha atrás con el volante al revés. Al cuarto atasco, a los 90 s o con enemigos cerca, para y baja donde esté, al primer sitio libre alrededor del camión.
  - Al subir, se anula si muere el conductor, hay amenaza o alguien se lleva el camión.
- **Camión aparcado.** Parado y sin conductor, tapa a los que van a pie las casillas a menos de 0,9 m de su caja (recálculo local) y las líneas rectas que las cruzan. Contra su costado girado, el soldado se desliza a lo largo de él en vez de quedarse clavado.
  - Sin esto, los camiones aparcados en los callejones doblaban el atasco: del 3,4 % al 7,0 %.
  - El estado de aparcado se deduce al final de cada tic y al cargar, así que no se guarda.
- **Guardado.** Formato 10: la fase de transporte de la escuadra, el camión, el conductor, el desembarco y la ruta.
- **Medidas.** Nuevas métricas en el resumen de `Frente.Headless`: camiones decididos, que salen, que llegan, cortados, anulados al subir, soldados llevados y marchas atrás. Evento `TransportEnded` (16).

**Pruebas reales, en la nube** (`tests/Frente.Core.Tests/TransportTests.cs`, 7 pruebas; 89/89 en total):

- **Secuencia completa en el Pueblo**, semilla 3.
  - Una escuadra sube, conduce, frena y baja junto al desembarco (menos de 6 m).
  - Al acabar, el camión está quieto y vacío, nadie baja dentro de algo y la escuadra conserva la orden.
  - En 15 s ya no hay motivos del camión y al menos la mitad se ha alejado más de 3 m.
  - En todos los tics, cada asiento y su soldado coinciden.
- **Camino cortado.** Cinco soldados quietos (controlados como jugadores) cortan la ruta. El camión da marcha atrás, corta el viaje (`TransportEnded` con B = 1) y todos bajan en sitio libre, con los asientos libres. Después siguen a pie.
- **Guardar a mitad de viaje** y cargar da la misma huella y los mismos transportes 600 tics después.
- **Camión aparcado.** Tapa su casilla y la línea recta que lo cruza. Al subir el conductor, la casilla se libera.
- **Sin desembarcos**, los camiones no se mueven: ni transportes ni subidas en 2 minutos.
- **Validación.** Se rechaza un desembarco junto a una cobertura donde no cabe el camión.
- **Tres semillas** de 3 minutos: al menos dos transportes completos y asientos coherentes.

**Pruebas anteriores ajustadas.** Los transportes cambian las partidas del Pueblo y tres pruebas dependían de una semilla concreta. Se ajustaron sin aflojar lo que comprueban:
- Cruzar la barricada: solo cuenta si estaba entera, porque los bots pueden romperla antes.
- Rehacer la barricada: en la segunda partida se retira al bando 0 para que nadie dispare al constructor.
- Asalto que abre la barricada: se comprueba que esa explosión no hiere a nadie de su bando. Antes se exigía cero heridos propios en toda la partida, pero alguna otra granada lo hace de vez en cuando, igual que antes (0,2–0,3 por partida).

**Regresión.** Seis escenarios sin camión tienen la misma huella conjunta que `develop` en las mismas semillas: Belchite y Conquista 32 con 40 partidas cada uno, Ofensiva y Frente con 40, Asalto 10 con 60 y la Conquista 32 contra 32 sin escenario con 60. Las medidas del Pueblo están en [AI_BASELINE.md](AI_BASELINE.md#f03-026-los-bots-llevan-a-su-escuadra-en-camión-18-12-2026).

**Pendiente en Unity:** verlo en espectador; es el punto 12 del recorrido de [STATUS.md](STATUS.md). No se ha visto en pantalla.

**Recursos comunitarios.** No se importó ninguno. Desde la nube no se llega a Kenney, OpenGameArt ni Poly Haven, y el camión ya es procedimental. Si aparece uno de época con licencia CC0 o compatible, se importa desde el PC y se registra en [ASSET_LICENSES.md](ASSET_LICENSES.md).

## F03-029: IA a pie, casos torpes del Pueblo (18-12-2026)

**Qué se hizo** (`BotBrain.cs`, sin cambios en Unity ni en el formato de guardado):
- Con una amenaza conocida o recordada (20 s), el bot va a la casilla protegida más cercana a su puesto de formación en vez de al puesto descubierto. Así deja de ir y volver entre el puesto y una cobertura.
- El Apoyo que ya va a rehacer la barricada no da media vuelta por una amenaza que solo recuerda.
- Detalle y medidas en [AI_BASELINE.md](AI_BASELINE.md#f03-029-ia-a-pie-casos-torpes-del-pueblo-18-12-2026).

**Pruebas reales, en la nube.**
- `FootAiTests`: en las semillas 61–66, 6 min, las idas y vueltas entre avanzar y cubrirse pasan de 665 a 395 (límite 500) y las del Apoyo al rehacer, de 13 a 0 (límite 3).
- 90/90 en total y compilación contra las firmas de Unity.
- 1000 partidas del Pueblo y 550 de otros cuatro escenarios, con las medidas en AI_BASELINE.

**Pendiente en Unity:** el punto 13 del recorrido de [STATUS.md](STATUS.md). No se ha visto en pantalla.

## F03-030: repaso de básicos del jugador (18-12-2026)

**Qué se revisó** (leyendo código, sin Unity): `Simulation.Apply` y `HandleWeapon` (velocidades 3,0 / 5,2 / 1,5 / 0,7 m/s, apuntado, recarga, fatiga), `PlayerInput`, `CameraRig` (altura de ojos por postura, FOV, balanceo, apuntado), `HeldWeapon`, `Hud` y `BattleAudio`. Coinciden con el núcleo: alturas de cámara por postura en primera y tercera persona, el bloqueo de apuntar corriendo o recargando, el aviso «RECARGANDO…», el sonido de cerrojo al recargar y «SIN ALIENTO».

**Qué se corrigió** (solo Unity; el núcleo y el formato de guardado no cambian):
- `PlayerInput.cs`: el núcleo ignora la recarga mientras el arma cicla (`Tick < NextShotTick`) y la pulsación se perdía sin aviso, sobre todo con cerrojo. Ahora la pulsación espera hasta que el núcleo puede aceptarla.
- `Hud.cs`: la ayuda decía «corriendo» con solo mantener la tecla y moverse (también agachado o sin aliento). Ahora exige velocidad real mayor de 3,5 m/s.
- `Hud.cs`: la mira se atenúa mientras se recarga, porque el núcleo no deja disparar.
- `BattleAudio.cs`: los pasos propios suenan más bajos agachado (0,18) y tumbado (0,12) que andando (0,30).

**Pruebas reales, en la nube.** `dotnet build tests/Unity.CompileCheck`: 0 errores, 0 avisos. `dotnet test tests/Frente.Core.Tests`: 90/90. No hay prueba nueva del núcleo porque no se tocó.

**Pendiente en Unity:** todo lo visual y sonoro. Nada se ha visto ni oído. Se dejó sin cambiar y por mirar: la sensación de la transición de postura, el sonido de recarga con el arma de cerrojo y si los valores de volumen de los pasos se oyen bien. Punto 14 del recorrido de [STATUS.md](STATUS.md).

## F03-031: mapa táctico, planta común y órdenes desde el mapa (18-12-2026)

**Qué cambia.**
- Núcleo: `TacticalPicture.cs` lee el estado del mapa sin cambiar la simulación: de quién es un sector y hacia quién se inclina; si está disputado (los dos bandos dentro, o el control a medias); si un paso está abierto o cerrado; qué sector hay bajo un punto; y el texto de la orden activa. El formato de guardado no cambia.
- Unity: `Hud.Plan.cs` dibuja la misma planta y la misma leyenda en el minimapa, el despliegue y el nuevo mapa táctico. La planta muestra:
  - tu escuadra con borde claro y tú en dorado;
  - los camiones;
  - los sectores, con marco parpadeante si se disputan;
  - los pasos cerrados (naranja) y abiertos (marco verde);
  - la orden de tu escuadra (línea dorada);
  - del enemigo, solo lo que tu soldado sabe.
- Nueva acción reasignable «Mapa táctico», **J** por defecto, añadida al final de las teclas guardadas. Con el mapa abierto:
  - el soldado se queda quieto, sin disparar ni girar;
  - el jefe envía la escuadra pulsando un sector, con la misma llamada `OrderSquad` que la orden por mirada;
  - las teclas de orden **Y** y **H** y los botones Conmigo y Plan siguen valiendo.
- Corregido: la barra de captura y las fichas de sector del marcador usaban el color del bando contrario. En el núcleo, el control negativo es del bando 0.

**Pruebas reales, en la nube.**
- `dotnet build tests/Unity.CompileCheck`: 0 errores, 0 avisos.
- `dotnet test tests/Frente.Core.Tests`: 94/94.
- `TacticalPictureTests`, 4 pruebas nuevas:
  - el control negativo es del bando 0;
  - el clic solo elige sectores activos;
  - una orden dada desde el mapa y otra dada mirando el sector llevan, tras 200 tics, a la misma suma de comprobación. Rechazan lo mismo y con el mismo motivo. El texto de la orden y la vuelta al plan son correctos;
  - pasos abiertos y cerrados, y sectores disputados.

**Pendiente en Unity:** nada se ha visto. Hay que revisar:
- que la leyenda bajo el minimapa no tape otros elementos a 1080p y 1440p;
- que el clic en el mapa no se cuele como disparo al cerrarlo;
- que el `.meta` escrito a mano de `Hud.Plan.cs` y los de `TacticalPicture.cs`, `Vehicle.cs` y `Simulation.Transport.cs` se importen bien.

Punto 15 del recorrido de [STATUS.md](STATUS.md).

## F03-032: pistola secundaria en el núcleo (18-12-2026)

**Qué cambia.**
- Apoyo y Sanitario llevan pistola (`Weapon.Pistol`, `Arsenal.GetSidearm`).
- Cambiar de arma es una intención (`Intent.SwitchWeapon`), con las mismas reglas para jugador e IA. Cada arma guarda sus cartuchos. Sacarla cuesta 12 tics sin disparar y pierde la recarga a medias. No se cambia de arma montado.
- El escenario puede quitar o redefinir la pistola:
  - `sidearm 0|1|both clase none`;
  - o con los mismos campos que `weapon`.

  `Scenario.Write` escribe la pistola de cada clase.
- Guardado en formato 11: arma en la mano, cartuchos de la otra y paso del último cambio. Una partida en formato 10 se carga con el arma larga en la mano y la pistola llena.
- Nuevo suceso `WeaponSwitch` y medidas `WeaponSwitches` y `SidearmShots`.
- Ajustes de IA: los bots sacan la pistola a corta distancia. Además, la esquiva de granadas propias empieza a 9,5 m y el Apoyo no sale hacia la obra si recuerda una amenaza en 20 s. Detalle y medidas en [AI_BASELINE.md](AI_BASELINE.md#f03-032-pistola-secundaria-de-apoyo-y-sanitario-18-12-2026).

**Pruebas reales, en la nube.**
- `dotnet test tests/Frente.Core.Tests`: 100/100.
- `dotnet build tests/Unity.CompileCheck`: 0 errores.
- `WeaponSwitchTests`, 6 pruebas nuevas:
  - solo Apoyo y Sanitario llevan pistola;
  - cada arma guarda sus cartuchos, el cambio anula la recarga y no se dispara hasta sacarla;
  - la pistola vacía se recarga a 8;
  - la pistola en la mano sobrevive al guardado, y al reaparecer se vuelve con el arma larga y las dos cargadas;
  - el escenario quita o redefine la pistola, también al volver a escribirlo y leerlo;
  - en el Pueblo los bots cambian de arma y disparan la pistola.
- Partidas automáticas en la nube: 600 del Pueblo y 150 de Conquista 32 contra 32. El bando 0 gana el 53,3 % del Pueblo; atasco del 3,43 %.

**Pendiente en Unity:** F03-033 añade la tecla, el modelo de la pistola, la mira, el sonido y la recarga. Hasta entonces, el jugador no puede cambiar de arma. Un bot con la pistola en la mano sigue mostrando el arma larga, aunque el HUD de quien se sigue dice «PISTOLA» y 8 cartuchos. Punto 16 de [STATUS.md](STATUS.md).

## F03-033: la pistola en Unity (17-12-2026)

**Qué cambia.** Solo Unity; el núcleo no se toca.
- Acción reasignable «Cambiar de arma», **X** por defecto, al final de `Act` para no mover las teclas guardadas. La rueda del ratón también cambia (con el ratón capturado). Pulsación latcheada, como granada y uso: no se envía en menús, con el mapa abierto ni montado (`CanSwitch`).
- Modelo `Pistola` en `Gunsmith.cs`: armazón, cachas, corredera, cargador y alza, hechos con primitivas propias. Es genérico y provisional: la variante histórica se elegirá con fuentes. Ninguna marca ni recurso externo.
- Primera persona (`HeldWeapon.cs`): todos los modelos se precrean; se muestra el de `Gunsmith.ModelOf`. La mira, la posición de cadera y de carrera tienen valores propios para la pistola.
- Tercera persona (`BattlefieldView.cs`): cada figura crea la pistola la primera vez que se saca (no cada fotograma) y activa o desactiva modelos. Posturas de arma corta a dos manos.
- Sacar y guardar: durante los 12 tics de `DrawTicks`, el arma baja, el modelo cambia a mitad del gesto y sube. En primera y tercera persona.
- Sonido (`BattleAudio.cs`): disparo de pistola procedural, más corto y seco; sin cerrojo ni eco de fusil de cerrojo. Clic procedural al cambiar de arma (el de otros, bajo). La recarga reutiliza el sonido existente.
- HUD: la otra arma y sus cartuchos bajo la munición; la ayuda de controles menciona la tecla solo si la clase lleva pistola. El retroceso de la vista con pistola es 1,5 (fusil 2,2, ráfaga 0,7).
- `UnityApi.cs` (CompileCheck): stubs de `Input.mouseScrollDelta` y `GameObject.GetComponentInChildren<T>(bool)`.

**Pruebas reales, en la nube.**
- `dotnet build tests/Unity.CompileCheck`: 0 errores, 0 avisos.
- `dotnet test tests/Frente.Core.Tests`: 100/100.

**Pendiente en Unity (nada de esto se ha visto ni oído).** Punto 17 de [STATUS.md](STATUS.md).
- Que el modelo de la pistola se vea bien: proporciones, orientación de las caras y materiales.
- Que el alza quede delante del ojo al apuntar y que las manos agarren la empuñadura sin atravesarla, en primera y tercera persona.
- Que el gesto de sacar y guardar se lea bien y el cambio de modelo no parpadee.
- Que el disparo de pistola suene distinto al del fusil y el clic sea audible.
- Que la corredera, el cargador y las manos de la recarga se muevan de forma creíble.
- Que la rueda del ratón no cambie de arma sin querer.
- Que el HUD de munición con la segunda línea no se solape con otros elementos.
- Que el soldado propio no vea su pistola de tercera persona al estar en primera persona.

## F03-034: Ingeniero y sacos terreros (17-12-2026)

El Ingeniero tiene carabina y pala. Puede construir en anclajes libres con la tecla de vendar, permaneciendo quieto durante 8 s. Cada anclaje se construye una vez. Los sacos son cobertura baja y actualizan la zona correspondiente de la rejilla. La obra en progreso y el parapeto terminado se conservan al guardar y cargar. Los bots eligen anclajes junto a sectores propios y se apartan de la tarea si ven una amenaza. El Apoyo mantiene la reparación de la barricada anterior.

Las pruebas dirigidas comprueban la colocación, la duración, el guardado, el recálculo local, el paso libre por el eje de la calle y que un bot construye en una partida del Pueblo. La comparación de anclajes y los resultados de las partidas completas están en [AI_BASELINE.md](AI_BASELINE.md#f03-034-ingeniero-y-sacos-terreros-17-12-2026).

**Pendiente en Unity.** En el [punto 18 del recorrido](STATUS.md), comprobar el Ingeniero en despliegue, la pala, las estacas, el aviso de construcción, el polvo, la apariencia de los sacos, la colisión y la recarga de la partida. En espectador, con la semilla 61, seguir un Ingeniero y comprobar que construye cerca de un sector propio.

## Revisión 3 del Pueblo de la Vega (17-12-2026, rama `fix/revision-jugable-pueblo`)

### Qué dice el registro de Unity de la prueba del usuario

`Editor.log` de las 20:37 abre la **copia de Codex** (`Documents\Codex\…\Frente1936\game`), no la principal. El historial de esa copia sitúa las sesiones de Play entre `f52ab87` y `d9d5d9d`.

| Sesión de Play | Commit según el historial | Errores |
|---|---|---|
| 1 | anterior a `f52ab87` | 13 548 `NullReferenceException` en `HeldWeapon.LateUpdate` y 29 511 avisos |
| 2 a 5 | `f52ab87` … `a84d95a` | 162 364 `IndexOutOfRangeException` en `Hud.SquadPanel`. Cortaba el HUD, incluido el hitmarker, en cada fotograma |
| 6 | `d9d5d9d` | Ninguna excepción. 598 avisos `null texture passed to GUI.DrawTexture` en `Look.cs:151/159` y seis «Component at index 1 could not be loaded» de los OBJ. Sesión corta: no acredita tiros ni hitmarker |

### Causas encontradas sin Unity y corregidas

- **Tiro en tercera persona.** La cámara va 0,55 m a la derecha del soldado y el núcleo traza el disparo desde el soldado. Con la cruz sobre un enemigo a 20 m, la recta del cañón le pasaba a 0,55 m, más que su anchura (0,38 m de pie). El tiro contaba como fallo y no había hitmarker. Ahora el cañón apunta a lo que hay bajo la cruz: el primer enemigo visible o el primer muro (`Simulation.ConvergeAim`).
- **Ingeniero y Francotirador inalcanzables.** Al elegir plaza, la escuadra pesaba más que la clase. Solo hay un Ingeniero (escuadra 2) y un Francotirador (escuadra 4), así que se perdían frente a cualquier puesto de la escuadra anterior. Elegir clase en el despliegue ya la prioriza (`PlayerSeat.ClassFirst`), y el panel muestra plazas libres y ocupadas por clase.
- **Avisos de textura nula.** Los degradados de `Look` se recrean si una recarga de scripts los destruye.
- **«Component at index 1».** El proyecto no incluye el módulo de animación y Unity descartaba el `Animator` de cada OBJ. Los OBJ se importan ahora sin animación.
- **Tejado que desaparece.** La cámara en tercera persona sube al mirar abajo y podía quedar dentro del alero, que sobresale 0,35 m. Desde dentro, Unity no dibuja las caras del prisma. La cámara se mantiene bajo el alero a menos de 0,6 m de un muro alto.

### Comprobado

- `dotnet test tests/Frente.Core.Tests`: 120 de 120. Seis pruebas nuevas en `ClassAndAimTests` cubren la convergencia de la mira, el Ingeniero, el Francotirador, el Asalto y el Sanitario elegidos desde otra escuadra, y las siete clases del entrenamiento.
- `dotnet build tests/Unity.CompileCheck` sin errores. `python -m unittest discover -s tests/benchmarks`: OK.
- Vega, Conquista 32 contra 32, semillas 1–12: 7 a 5 en victorias y 6,67 % de atasco, igual que la muestra anterior (4 a 8, 6,67 %).

### Ruta de cinco minutos en Unity

Abre la **copia principal**, `C:\Users\34659\Documents\Frente1936\game`, con la rama `fix/revision-jugable-pueblo` actualizada. El menú debe decir **«Alfa 0.3.0 · Pueblo de la Vega · revisión 3»**.

1. **Hitmarker.** **Jugar** → Republicanos → desplegar como Fusilero. En tercera persona, pon la cruz sobre un enemigo a 20–40 m y dispara. *Esperado:* X blanca al herirle, roja y aviso «Enemigo abatido» al abatirle, nada al fallar o si el muro tapa. Repite en primera persona. En la consola no debe aparecer ninguna excepción.
2. **Ingeniero y Francotirador.** Pulsa **M**. Bajo la lista aparece «Plazas libres: Fusilero 17/18 · … · Ingeniero 1/1 · Francotirador 1/1». Cambia la clase a Ingeniero: la línea verde dice «Libre: Ingeniero en la escuadra 2 (plaza única)». En partida, el cambio se guarda para la próxima reaparición. Para probarlo al momento: **Entrenamiento** → **M** → Ingeniero → Desplegar. Mantén la tecla de vendar junto a la caja de obra (x 40, y 44) para levantar sacos. Después elige Francotirador, apunta con el visor a un blanco y dispara: debe salir la X.
3. **Plaza y accesos.** **Jugar**, **F7** «Plaza». *Esperado:* luz menos amarilla, Plaza adoquinada, Era de paja con anillo de losas al norte y Huerta de surcos al sur. En el marcador superior, las fichas E, P y H llevan el nombre debajo, sin cortes. Pulsa **J**: las placas oscuras rotulan Escuela, Iglesia, Ayuntamiento y Puesto de Socorro.
4. **Tejado.** En tercera persona, camina pegado a una fachada mirando hacia abajo. *Esperado:* el tejado no desaparece.
5. **Borde.** Vista libre (**F6**/**F7**), sube y mira al límite del mapa. *Esperado:* contorno irregular de tierra, sin rectángulo.

### Pendiente en Play o sin hacer

- Confirmar en Play el hitmarker, el visor del Francotirador y que no salen avisos de importación ni de textura nula.
- La carga de demolición del Ingeniero, que sustituiría a la granada provisional, no está hecha.
- El rediseño completo de la planta, las calles y los interiores está pendiente, igual que la integración de recursos de la investigación de `docs/research/2026-12-17-assets-comunitarios.md`.
- Las capturas de antes y después: los agentes no ejecutan Unity (ADR 0005). Las capturas «antes» que mencionaba el usuario no llegaron a esta sesión.

## Revisión 4: controles de Battlefield 6, salto, hitmarker y camión (17-12-2026, rama `fix/revision-jugable-pueblo`)

Estado: **compilado y probado fuera de Unity**. Nada de esta sección se ha observado aún en Unity.

### Qué se ha cambiado

| Tema | Causa encontrada | Cambio |
| --- | --- | --- |
| X de impacto descentrada | `GUIUtility.RotateAroundPivot` recibe el pivote en píxeles de pantalla, pero el HUD dibuja con `GUI.matrix` escalada a 900 px de alto. La X solo quedaba centrada con 900 px de alto. | `Hud.HitMark` traza las diagonales sin girar la matriz. El centro es el mismo que el de la mira (`width/2`, `height/2` en unidades del HUD) a cualquier resolución, en primera y tercera persona y con visor. Blanca al acertar, roja al abatir, nada al fallar. |
| Esquema de teclas | El esquema anterior era propio (J mapa, X pistola, M despliegue, B prismáticos). | Esquema de Battlefield 6 por defecto: WASD, Mayús, Ctrl mantenido y C alterno para agacharse, Z tumbarse, Espacio saltar o franquear, R, 1 arma, 2 pistola, 3 y 4 equipo de clase, G granada, B modo de disparo, E usar o camión, Q o botón central marca (mantener abre las órdenes), M mapa, Tab marcador, Esc pausa y, tras caer, Espacio despliega. En el camión: W, S, A/D, C cámara y E bajar. Las instalaciones antiguas migran solas las teclas que el jugador no había cambiado. Hay un botón «Restablecer el esquema Battlefield 6». |
| Ranuras 3 y 4 | Cada clase usaba su herramienta con una tecla distinta. | Misma regla para todas: 3 son las vendas (con reanimación en el Sanitario); 4 es la herramienta de la clase (caja de curas, herramientas de Apoyo, pala del Ingeniero, prismáticos del Francotirador y del Oficial). Se elige la ranura y se usa con el clic izquierdo. |
| Salto y franqueo | No existían. | `Simulation.Jump.cs`: una pulsación da un salto de 0,6 s. Delante de una valla, parapeto o muro bajo (obstáculo no alto) se franquea si hay sitio al otro lado y nada alto por medio. Los muros altos, las casas y los camiones no se franquean. Tumbado o en el aire no se salta. La IA no salta. |
| El camión parecía ir marcha atrás | La IA volvía a la base marcha atrás todo el camino. | Sale marcha atrás como mucho 6 s, solo si la base queda a la espalda, y vuelve de frente. Cámara de cabina más alta y adelantada, mirando al capó; salpicadero con relojes y palanca. |
| La mano tapaba la mira del subfusil | El pulgar de la mano de apoyo, girado 25°, llegaba a la altura del alza. | Mano más baja (y −0,065) y menos girada (8°). |
| Visor lento | La sensibilidad al apuntar (0,75) se sumaba a la reducción por campo de visión. | 1,0 por defecto. |

### Comprobaciones hechas

- `dotnet test tests/Frente.Core.Tests`: 123 de 123, con 3 pruebas nuevas de salto en `JumpTests.cs` (franquea el parapeto bajo y aterriza fuera de colisión; no atraviesa un muro alto; mantener la tecla da un solo salto y tumbado no se salta).
- `dotnet build tests/Unity.CompileCheck`: 0 errores y 0 advertencias.
- `tests/benchmarks`: OK.
- Pueblo de la Vega, semillas 1 a 12: 7–5 y atasco medio del 6,50 % (antes 6,67 %). `VillageBotsSpendLittleTimeExposedInStreets` sigue por debajo de 80 por mil. Con el camión de vuelta de frente todo el camino llegaba a 82,3; por eso se mantiene una salida corta marcha atrás.

### Ruta de cinco minutos en Unity

1. Menú: el pie dice «revisión 4». En Configuración › Controles aparece «Restablecer el esquema Battlefield 6».
2. Entrenamiento: corre con Mayús, agáchate con C y con Ctrl mantenido, túmbate con Z y levántate con Espacio.
3. Corre hacia el parapeto bajo y pulsa Espacio: debe cruzarlo. Contra el muro alto, solo salta.
4. Apunta con el botón derecho y acierta a una diana: la X sale sobre la mira, blanca al acertar y roja al abatir. Repite en tercera persona (V) y con otra resolución.
5. Recarga con R, saca la pistola con 2, vuelve con 1 y abre el mapa con M.
6. En el Pueblo de la Vega, sube al camión con E, cambia la cámara con C y conduce con W, S y A/D. Baja con E.
7. Como Francotirador, mira por el visor y comprueba que el disparo va al centro. Pulsa 4 y mantén el clic para los prismáticos.

Qué anotar si algo falla: la resolución, la vista (primera, tercera o visor) y la línea de `Editor.log`.

## Revisión 5: cooperación, marcas, destrucción y Kenney Town (17-12-2026, rama `fix/revision-jugable-pueblo`)

Commits: `2f022ae` (munición y caja del Apoyo), `6f67f6b` (marcas con Q y ficha de clase), `f531d20` (muros y vallas destructibles), `a0a18d0` (Fantasy Town Kit de Kenney).

**Comprobado sin Unity (real):**
- `dotnet test tests/Frente.Core.Tests`: 136 de 136. Nuevas: `AmmoTests` (6), `SpotTests` (2) y `BreakableTests` (5).
- `dotnet build tests/Unity.CompileCheck`: sin errores.
- `python -m unittest discover -s tests/benchmarks`: OK.
- Sin interfaz, Vega 32v32, semillas 1 a 12: 6-6 y atasco del 6,75 % (revisión 4: 7-5 y 6,50 %).
- En esas 12 partidas, 46 cambios de estado de muros y vallas y 8 reparaciones hechas por Ingenieros IA.
- En la Vega, 10 semillas antes de las marcas: 46 cajas de munición, 275 cargadores repartidos y 893 recogidos de caídos.
- `VillageBotsSpendLittleTimeExposedInStreets` y `VillageBotsDoNotShuttleBetweenTheirSlotAndNearbyCover` siguen dentro del límite. Por eso los avisos del francotirador IA llegan solo a 35 m y con poca certeza.

**Sin probar en Unity.** Nada de lo visual de esta revisión se ha visto aún: modelos del kit, variantes de destrucción, ficha de clase, marcas en pantalla y sonidos.

**Recorrido en Unity 6000.3.23f1** (Pueblo de la Vega, Conquista 32v32):
1. **Menú.** El pie dice «revisión 5».
2. **Despliegue.** Cambia «Clase». Debajo de la lista aparece una ficha con:
   - el nombre de la clase y su función;
   - el arma principal y sus cargadores de reserva, y la secundaria;
   - el equipo de las ranuras 3 y 4, y las granadas;
   - la habilidad especial.

   Con «Cualquiera», un texto breve sustituye a la ficha. Comprueba que no tapa el botón DESPLEGAR a 1280×720 ni a 1920×1080.
3. **Munición.** Dispara hasta vaciar.
   - El panel muestra «/ reserva» y, sin nada, «SIN MUNICIÓN» en rojo. La pistola muestra «/ —».
   - Pasa junto a un caído: recoges un cargador una sola vez.
4. **Apoyo.** Juega de Apoyo, elige la ranura 4 y pulsa el botón izquierdo del ratón.
   - Aparece una caja de madera. Los compañeros cercanos reciben cargadores (el Asalto, granadas; el Ingeniero, material).
   - La caja se repone en 60 s.
5. **Marcas.** Mira a un enemigo a menos de 150 m y pulsa Q.
   - Sale «¡Enemigo marcado!» y un recuadro rojo sobre él durante 8 s.
   - Si eres jefe y no miras a nadie, Q da la orden de sector. Mantener Q abre las órdenes solo si eres jefe. Si no lo eres, sale el aviso de que solo el jefe da órdenes.
6. **Muros y vallas.** En la Vega, las cercas bajas son destructibles.
   - Lanza granadas a una: pasa de entera a dañada (tramos rotos o piedras caídas) y a destruida (escombros).
   - Debe levantarse polvo y sonar a derrumbe. En el minimapa, la pieza destruida queda con borde verde.
   - Comprueba que se puede pasar por el hueco y que antes no.
7. **Ingeniero.** Junto a una cerca destruida aparece «[ranura 4] Rehacer la valla (quieto, 6 s · material 2)».
   - Al terminar vuelve entera y el material baja a 1.
   - Rota otra vez, sale «Tu bando ya rehízo la valla».
   - Sin material, pide la caja al Apoyo.
8. **Kenney Town.** Revisa las cercas, los dos puestos y faroles de la plaza, los carros, la roca y los árboles:
   - la escala y la orientación son correctas;
   - nada flota ni se hunde;
   - nada atraviesa paredes;
   - los colores planos de la paleta se ven bien con el filtro de punto.

   Haz capturas de lo que no encaje.

### Revisión 5 · Pueblo de la Vega rehecho

![Planta de la Vega](img/vega_planta_revision5.png)

Planta generada con `python -I tools/plano_escenario.py game/Assets/StreamingAssets/Scenarios/pueblo_de_la_vega.scenario docs/img/vega_planta_revision5.png`.

**Qué cambia**
- La planta se ha rehecho desde cero y ya no es simétrica. Cada bando entra por su propia calle mayor: los republicanos por el oeste, a y 77; los nacionales por el este, a y 83,5.
- Al norte, la era con escuela, pajar, granero, corral de piedra seca y casa de labor. En el centro, la plaza con la iglesia (y su torre), el ayuntamiento, el pozo y el mercado. Al sur, la huerta con huertos cercados, almacén y puesto de socorro.
- Rutas: callejones de 3 m y casas con dos puertas dan rutas alternativas.
- Ruinas: tres casas en ruinas empiezan medio derruidas o destruidas. Para ello, `breakable` admite ahora un estado inicial: `damaged`, `partial` o `destroyed`.
- Las barricadas están en los dos pasos que comparten ambos bandos: el callejón de la iglesia y la salida de la plaza a la huerta.
- Atrezo de Kenney y caminos de tierra propios de la Vega.
- No hay posiciones elevadas jugables: el núcleo es 2D y la torre de la iglesia es solo imagen.

**Medido sin interfaz (real)**
- **Equilibrio:** se midió con el mapa normal y con el mapa girado 180° para separar la planta del bando.
  - En la primera versión, la geografía oeste ganaba el 71 %.
  - Las variantes muestran que el desequilibrio venía de las barricadas en las calles mayores y de la casa con puerta a la plaza en el lado oeste.
  - Final: la geografía oeste gana 49 de 96 partidas. En el mapa real, los republicanos ganan 25 de 48.
- **Semillas 1 a 12:**
  - victorias 6-6;
  - atascos 8,42 % (la Vega anterior daba 6,75 %);
  - tiempo dentro de casas: 1,05 s por bot y minuto (antes 0,44);
  - expuesto en la calle: 5,31 (antes 5,50);
  - 51 cambios de estado de muros y vallas y 31 reparaciones.
- 141 pruebas del núcleo correctas. Nuevas: estado inicial de las ruinas y planta de la Vega.

**Recorrido en Unity**
1. Partida rápida en la Vega, con cámara libre y vista general. Comprueba:
   - que las calles mayores, los callejones y los caminos coinciden con los huecos entre edificios;
   - que la iglesia queda al norte de la plaza y la escuela, el ayuntamiento y el puesto de socorro tienen sus rótulos e interiores;
   - que las tres ruinas se ven medio derruidas o en escombros, y los huertos con bancales.
2. Las cámaras con nombre del escenario son Calle, Plaza, Interior y Ruina. Comprueba que encuadran algo con sentido.
3. Juega una partida como nacional y otra como republicano. Comprueba:
   - que los camiones llegan a sus desembarcos;
   - que se puede entrar en la plaza por la calle mayor, por los callejones y a través de las casas;
   - que las barricadas centrales se pueden romper.

## Revisión 8: casco compacto y relieve de la Vega (18-12-2026)

La planta se reorganiza alrededor de fachadas adosadas, Plaza definida por edificios, era rural y Huerta baja, respondiendo a la crítica de que la anterior no parecía un pueblo. Incluye relieve compartido, dos accesos e interiores de iglesia, ayuntamiento y casa de labor. **152 pruebas superadas**, compilación contra firmas de Unity con **0 errores y 0 avisos** y seis batallas completas. Arén conserva sus pasarelas. Detalles y planta: [revision8-vega.md](evidence/revision8-vega.md).

**Unity no se ha ejecutado.** La planta editorial no es una captura de Play. Muestra corta 57–62: **6–0** y atasco medio **13,0 %**, peor que la base; uso de interiores 1,82 s por bot y minuto. No se afirma equilibrio ni mejora de IA. Revisión visual, navegación dirigida, build de Windows, benchmark y F01-001 pendientes.

## Revisión 7: tramo de la Vega (18-12-2026)

Bloque implementado en la planta principal, entrada → Plaza → patio → Huerta, con iglesia, ayuntamiento, pozo, mercado, dos interiores señalados y luz neutra. **149 pruebas superadas**, compilación contra firmas de Unity con **0 errores y 0 avisos** y 12 batallas de Vega (semillas 57–68) con huellas idénticas a la base. El atasco agregado es **7,33 %**: no hay mejora de IA que se pueda afirmar. Arén no ha cambiado.

El informe [revision7-vega.md](evidence/revision7-vega.md) contiene la muestra completa, las pruebas descartadas y el recorrido pendiente. **Unity no se ha ejecutado**: faltan comprobar en Play el aspecto, los interiores y techos, F6/F7/F8/F10, el recorrido a pie, el camión hasta `(54,126)` y la esquina de obra de la Huerta. No hay capturas simuladas. Build de Windows, benchmark y F01-001 siguen pendientes.

## Arén: Sobrecastell, vehículos y Berganuy (24-12-2026, rama `task/aren-calidad-rendimiento`)

- **Real:** 431 pruebas del núcleo superadas (.NET 9, ejecutadas en cuatro grupos), banco y gestor en verde, compilación contra firmas con 0 errores y compilación de Windows con Unity 6000.7.1f1. Batallas completas entre bots en `aren_berganuy` y `aren_sobrecastell`, con los dos bandos usando los vehículos.
- **No comprobado:** partida jugada a mano, compilación con Unity 6000.3.23f1 (la del proyecto) y rendimiento en otro equipo.
- Medidas y límites en [aren-sobrecastell](evidence/aren-sobrecastell/README.md).

## Arén: mapa grande y optimización (24-12-2026, rama `task/aren-calidad-rendimiento`)

- **Real:** serie entera del núcleo (427 pruebas, .NET 9, en seis grupos), banco (24), gestor (108, una omitida), compilación contra firmas con 0 errores y compilación de Windows con Unity 6000.7.1f1. Batallas idénticas antes y después de comprimir rutas en tres mapas. FPS medidos alternando la versión anterior y la nueva, sin otros juegos abiertos.
- **No comprobado:** partida jugada a mano, Unity 6000.3.23f1 y rendimiento en el PC de referencia.
- Medidas y límites en [aren-grande](evidence/aren-grande/README.md).
