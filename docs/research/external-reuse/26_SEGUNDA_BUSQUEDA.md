# Segunda búsqueda: juegos de las dos guerras mundiales, mecánicas y recursos

Fecha: 2026-12-24. Estado: **PROPUESTA**. No se ha copiado nada al juego. Datos completos en `second_search.json`.

## Qué se ha mirado de verdad

| Paso | Cantidad |
|---|---|
| Repositorios distintos encontrados en GitHub, GitLab y Codeberg | 6.046 |
| Proyectos descargados sin ejecutar, con licencia y contenido revisados | 68 |
| Modelos de Sketchfab con licencia consultada | 707, de ellos 601 CC BY o CC0 |
| Catálogos sin cuenta | Poly Haven (522 modelos, 877 texturas), ambientCG, OpenGameArt |

De los 68 se ha revisado licencia, versión y lista de archivos. **Solo se ha leído código** de penetración, retroceso y, en parte, asomarse/trepar y apoyo de pies. De los juegos GPL solo se han leído la descripción y los nombres de archivo. Nada se ha probado en Unity. No se han buscado archivos de museos, itch.io, Freesound, Quaternius ni Mixamo en esta ronda.

## Qué le falta hoy a Frente 1936

Comprobado buscando en el código de `task/mejoras-reutilizacion-externa` (`d15609c`). No aparece: asomarse, contener la respiración, balas que atraviesan materiales, golpe cuerpo a cuerpo, calentamiento de ametralladora, aturdimiento por explosión, marcas de bala, rayos de luz, sombreado de rincones en pantalla, pies ajustados al suelo ni eco según el lugar. La alambrada y la trinchera son decorado: ni frenan ni están excavadas.

Ya existe y **no hay que copiarlo**: saltar obstáculos, tumbarse, cansancio, supresión, rendición, prismáticos, marcar enemigos, retroceso por arma, trazadoras, silbido de balas, humo visual, arrastrar y vendar heridos.

## 1. Código que se puede copiar o adaptar

Hay que conservar el aviso de licencia y anotarlo en `docs/ASSET_LICENSES.md`.

| Para qué | Proyecto y versión | Licencia | Cómo encaja |
|---|---|---|---|
| Balas que atraviesan madera, chapa o yeso | Lakamfo/PenetrationSystem `ecad8fe` | MIT | Tabla por material: grosor máximo, daño que queda y coste. Se reescribe en C# dentro del núcleo, con valores de juego |
| Asomarse y trepar | awnagel/Godot-Thief-Controller `83fd800` | MIT | Lógica pequeña; se adapta a C# |
| Retroceso con muelle | AceSpectre/GodotProceduralRecoil `8e03387` | MIT | 40 líneas; comparar con el nuestro antes de cambiar nada |
| Tacto de arma y perfiles | WynnSystems907/COBRA-FPS-Feelkit `f87f4f1` | MIT | Tiene un perfil «WW2» para comparar valores |
| Movimiento suave de cámara y arma | keijiro/ProceduralMotion `9c8a477` | Unlicense | Solo presentación |
| Pies y manos en su sitio | ditzel/SimpleIK `c3af974` | MIT | Dos archivos, sin paquetes |
| Pies sobre cuestas y escalones | plonkabartosz/IKFootPlacement `fc44257` | MIT | Exige el paquete Animation Rigging; preferible SimpleIK |
| Rayos de luz y niebla con volumen | SlightlyMad/VolumetricLights `d20b6f9` | BSD-3 | Hecho para el dibujado de Unity que usamos; medir coste |
| Rincones más oscuros | keijiro/MiniEngineAO `3dd1ed3` | MIT | Mismo caso; medir coste |
| Niebla y humo a ras de suelo | MirzaBeig/GPU-Fog-Particles `324e6ce` | Unlicense | Trae versión para nuestro dibujado |
| Muros y muebles que se rompen | dgreenheck/OpenFracture `6d0ddff` | MIT | Usarlo para preparar trozos antes, no durante la batalla |
| Reducir modelos pesados | Whinarn/UnityMeshSimplifier `53fdb31` | MIT | Trabaja dentro de Unity: puede evitar instalar Blender para el olivo |
| Muchos soldados lejanos | codewriter-packages/Mesh-Animation `3c7406d` | MIT | Animación guardada en textura; medir antes de adoptar |
| Eco según calle o habitación | ValveSoftware/steam-audio `b93101c` | Apache-2.0 | Grande y con binarios; dejar para el final |
| Vehículos y aviones futuros | brihernandez/PhysicsTankExample `4d8290e`, adrenak/tork `17ae632`, gasgiant/Aircraft-Physics `141f252` | MIT | Fases F07 y F09 |

## 2. Juegos de los que solo se cogen ideas

Son GPL: copiar su código obligaría a revisar la licencia de todo el juego. Se programa desde cero.

- **cmorterud/bellum-magnum** (Primera Guerra Mundial, hasta 64 contra 64 con bots). Es el más parecido al nuestro. Ideas: cargar a la bayoneta al toque de silbato; alambrada que frena, suena y se corta; disparo de corrección y después fuego de toda la batería; aturdimiento por explosión cercana; herido que se arrastra y puede ser vendado; órdenes a la sección mirando un punto; refuerzos limitados en los dos últimos minutos; defensa por oleadas con pausas para construir; bengalas de noche; instrucción guiada.
- **nk3nny/LambsDanger** (IA de infantería). Ideas: estados claros de reaccionar, esconderse, fijar, flanquear y asaltar; revisar edificios; avisar a otras escuadras; pánico y huida.
- **acemod/ACE3 y ACE-Anvil**. Ideas: apoyar el arma en un muro, calentamiento, pitido en los oídos, cortar alambrada, cavar.
- **openmoh/openmohaa**. Ideas: soldados que usan esquinas, devuelven granadas y patrullan.
- **spring1944**. Ideas: miedo, suministro de munición y tripulaciones. Sus recursos son CC BY-NC: no sirven.
- **yvt/openspades**. Ideas: cavar y construir de forma simple.

## 3. Modelos aprovechables (CC BY; hay que citar al autor)

Descargarlos exige la sesión del usuario en Sketchfab. La licencia es la que declara quien lo subió.

| Uso | Modelo, autor y caras |
|---|---|
| Carro de combate | T-26, Jorma Rysky, 2.544; T-26, Gigiart, 3.763; BT-5, Call_ada, 5.792 |
| Blindado | BA-3/6, Bung Wrag, 34.914: hay que reducirlo |
| Aviones | I-16, vit4ce, 10.544; He 111, meminbiyikli, 21.790 |
| Camión | Opel Blitz, Ravrt, 5.241 |
| Artillería | WW1 Artillery, Lukas Bobor, 7.926; cañón de 75 mm, kisotsu, 18.748 |
| Ametralladoras | Maxim, tomasz0p0, 10.488; Lewis, TastyTony, 14.398; Vickers, Janovich, 28.921 |
| Fusiles y granada | Lebel con bayoneta, Janovich, 9.952; Kar98k, Danya, 10.699; granada de palo, Danya, 3.612 |
| Equipo | Casco Adrian, Janovich, 10.048; Chauchat y casco, Tinus, 16.325; cartuchera, Janovich, 22.588 |
| Campo | Sacos, Evan, 5.824; caja de munición, remidoes3d, 9.528; pala y cizalla, Janovich |

El uso de cada modelo en España en 1936-1939 está **por verificar**, salvo tomarlo como marcador. Un Kar98k no es un Mauser español modelo 1893 o 1916; no apareció ninguno de esos dos apto, ni Hotchkiss ni Astra.

Sin cuenta, desde OpenGameArt y con CC0: soldado con esqueleto (`rigged-lowpoly-ww2-soldier`, nisu), fusil Lee Enfield (Lucian Pavel) y avión Li-2 (mfonasd). Desde Poly Haven, CC0: `old_military_crate`, `wooden_military_crate`, `ammo_box`, `vintage_radio_transceiver`, `portable_searchlight`, `wooden_lantern_01`, toneles, escaleras, hachas y muebles viejos.

## 4. Texturas y sonidos

- **Poly Haven y ambientCG (CC0):** barro, barro con rodadas, tierra quemada, escombro, yeso dañado, muro roto, teja de barro, adoquín, nieve, cuero, tela, óxido, churretes y huellas. Conviene elegir pocas y reducirlas: el estilo del juego es sencillo.
- **OpenGameArt CC0:** lluvia (`rain-loopable`), pala (`shovel-sound`), golpes de metal (`metal-impact-sounds`), disparos (`gunshot-sounds`).
- **OpenGameArt CC BY 3.0:** quejidos (`11-male-human-paindeath-sounds`), gritos (`aargh-male-screams`), explosiones (`2-high-quality-explosions`), motor pesado (`engine-loop-heavy-vehicletank`).

## 5. Descartado

| Recurso | Motivo |
|---|---|
| T-26 de heska075 | Su autor dice que lo sacó de World of Tanks Blitz |
| Hellisotherpeople/fog-of-war | Su licencia prohíbe usarlo con Claude; código no leído y copia borrada |
| gdquest-demos/godot-4-FPS-arms | Código MIT, pero modelos CC BY-NC-SA |
| Easy-Red-2-Realism-Overhaul, HavenM | Uso personal o archivos de un juego comercial |
| CS2-Smoke-Grenades, Formations, ArmoredVehicleController, ContactShadows, StandardTriplanar, antagonistic-controller, ConfederateAI | Sin licencia o con condiciones restrictivas |
| Modelos de operation-steel-tide | CC0, pero son armas modernas |

## 6. Orden recomendado

1. **Combate, sin descargas:** asomarse, contener la respiración, golpe o bayoneta, aturdimiento por explosión y marcas de bala.
2. **Trinchera:** alambrada que frena y se corta; balas que atraviesan madera y puertas; calentamiento de ametralladora. Cambia las reglas: exige repetir las pruebas de IA y mantener los guardados antiguos.
3. **Bots:** carga al silbato y revisión de casas, medidas contra la referencia actual.
4. **Gráficos:** rayos de luz, rincones oscuros y pies en las cuestas, cada uno con ajuste para apagarlo y medido.
5. **Modelos y sonidos:** primero lo CC0 sin cuenta; después Sketchfab.
6. **Vehículos, aviones y eco avanzado:** en su fase.
