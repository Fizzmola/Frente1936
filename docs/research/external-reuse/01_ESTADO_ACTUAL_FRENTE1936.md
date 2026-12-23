# 01 · Estado actual de Frente 1936

Lectura del código y la documentación en el commit `9045fde` de `task/aren-calidad-rendimiento`. Después entró `05ef2f3`, que solo cambia Arén (iglesia, casas de las plazas y texturas). **No se ha ejecutado ninguna prueba, compilación ni partida para este informe.** Los resultados citados son los que ya constan en `docs/`.

Algunos archivos citados solo existen en esa rama candidata, no en `develop`.

## Situación del repositorio

- La candidata va más de 160 commits por delante de `develop` y hay unas 25 ramas de tarea sin integrar. Es el mayor riesgo del proyecto: casi todo figura como «sin ver en Unity».
- El proyecto está fijado en Unity 6000.3.23f1, pero la última compilación conocida se hizo con 6000.7.1f1.
- El código suma 55.483 líneas de C#; 13.763 son del núcleo, independiente de Unity.

## Equipo usado para la investigación

Portátil con Ryzen AI 7 350, gráfica Radeon 860M y 31 GB de RAM. **No es el equipo de referencia** (Ryzen 9 7900X3D y RTX 4080 SUPER).

| Herramienta | Estado |
|---|---|
| Python 3.13, `gh`, ripgrep, Unity 6000.7.1f1 | Disponibles |
| SDK de .NET | Solo 9.0.302. Las pruebas piden .NET 10 y aquí no se pueden ejecutar sin cambios |
| Blender, Node, Codex y Claude en línea de comandos | No encontrados en el PATH |
| Conectores | Navegador, documentación y artefactos. No hay conector de Unity ni de Blender |

## Tres datos técnicos que condicionan todo

1. **Canal de render integrado (Built-in), no URP.** `GraphicsSettings.asset` no tiene ningún canal asignado y los sombreadores propios son de superficie. Casi todos los proyectos gráficos encontrados son para URP: sus sombreadores no sirven sin reescribirlos.
2. **Mallas deformadas en el procesador.** `ProjectSettings.asset` tiene `gpuSkinning: 0` y `meshDeformation: 0`. Los soldados son el mayor coste medido y limita el hilo principal. Es lo más barato de probar (RX-002).
3. **Espacio de color Gamma** (`m_ActiveColorSpace: 0`). Afecta a cómo se ve la luz. Cambiarlo obligaría a reajustar todos los materiales (RX-028).

## Inventario por sistema

Calidad: **A** sólido y probado; **B** funciona, con huecos conocidos; **C** básico; **-** no existe.

| Sistema | Archivos | Qué hay | Pendiente o problema | Pruebas | Calidad | Riesgo de sustituirlo |
|---|---|---|---|---|---|---|
| Simulación | `Simulation*.cs`, `Rng.cs` | Pasos fijos a 20 Hz, repetible, sin Unity | Localizar divergencias | `BattleTests` y otras | A | Muy alto |
| Guardado | `StateCodec.cs`, `SaveFile.cs` | Formato versionado con huella; lee versiones antiguas | - | Cuatro archivos `Save*` | A | Muy alto |
| IA individual | `BotBrain.cs`, `BotWatch.cs` | Utilidad, coberturas, supresión, granadas, brechas y armas de apoyo | Sin niveles de alerta ni sorpresa | `FootAiTests`, `BotPositioningTests` | B | Muy alto |
| Escuadras y mando | `Squad.cs`, `Commander.cs`, `TacticalPicture.cs` | Avance con cobertura, sucesión de mando, flancos, presión o asalto, guarnición | Contraataque sin cálculo de ventaja; sin peinado | `SquadBehaviourTests`, `GarrisonTests` | B | Alto |
| Percepción | `Perception.cs` | Memoria con confianza, oído con error y aviso a 35 m; auditoría de omnisciencia | Ver es todo o nada; solo oye disparos; coste cuadrático | `SpotTests`, `BotWatchTests` | B | Alto |
| Navegación | `Pathfinder.cs` | Rejilla, puertas, esquinas y anchura | Picos en Arén, ya reducidos | `DoorwayTests`, `CornerEscapeTests` | B | Alto |
| Moral, fatiga y rendición | `Simulation.Morale.cs`, `Soldier.cs` | Personalidad, cohesión, jefe cercano, bajas, rendición y rescate | - | Cubiertas en IA a pie | A | Alto |
| Sanidad | `Simulation.FieldAid.cs` | Vendaje, botiquín y reanimación | **Los bots no pueden reanimar.** Sin evacuación | `FieldKitsTests` | C | Bajo |
| Clases y refuerzos | `Rules.cs`, `Scenario.cs` | Siete clases, refuerzos y apariciones seguras | - | `RespawnTests`, `PhaseSpawnTests` | A | Medio |
| Modos | `Scenario.cs`, `Rules.cs` | Conquista, Ofensiva, Asalto y entrenamiento | Espectador y director más completos | `ScenarioTests` | B | Alto |
| Armas | `Weapon.cs`, `Simulation.Aim.cs`, `Simulation.Support.cs` | Fusiles, automáticas, mortero, ametralladora y lanzallamas | Sin invariantes de equilibrio | `WeaponHandlingTests`, `SupportWeaponsTests` | A | Alto |
| Movimiento | `Simulation.cs`, `Simulation.Jump.cs` | Posturas, salto, franqueo y fatiga | Sin asomarse ni contener la respiración | `JumpTests`, `MovementTransitionTests` | B | Alto |
| Cámara | `CameraRig.cs` | Primera, tercera, libre, automática y de conducción; ceñida en interiores | Ver en Unity | Sin prueba automática | B | Medio |
| Arma en primera persona | `HeldWeapon.cs`, `Gunsmith.cs` | Brazos resueltos, miras reales, cerrojo, peine, bala a bala, vainas y peso | Ver en Unity | Compilación | A | Alto |
| Soldados | `FiguraAnimada.cs`, `tools/blender/` | Esqueleto propio de 22 huesos y 106 clips por capas | Coste en el hilo principal | `PruebaSoldados` | A | Muy alto |
| Edificios | `Edificios.cs`, `Resources/Galeria/Edificios` | 61 mallas de edificios y piezas, con colisiones e interiores | Medidas dentro del código del generador | `AragoneseHouseTests` y variantes | A | Alto |
| Mapas | 21 escenarios, `MapAudit.cs` | Arén real con Catastro y relieve; auditor de 14 comprobaciones | Lo visual se revisa a mano | `MapAuditTests`, `ArenRealTests` | A | Muy alto |
| Destrucción y construcción | `Simulation.Breakables.cs` | Muros con estados que cambian rutas; sacos y reparación | Sin trozos ni zanjas | `BreakableTests`, `EngineerTests` | B | Medio |
| Vehículos | `Vehicle.cs`, `Simulation.Transport.cs` | Camión de ocho plazas con conductor bot | Malla genérica y motor sintético | `VehicleTests`, `TransportTests` | B | Medio |
| Sonido | `BattleAudio.cs` | 32 voces con prioridad, distancia, interiores; disparos CC0 | Pasos y explosiones sintéticos; falta escucharlo | Traza manual | B | Medio |
| Gráficos | `Resources/Grafica/`, `Horizonte.cs`, `Reescalado.cs` | Diez sombreadores, oclusión propia y resolución interna variable | Gamma; canal integrado en retirada | Capturas | B | Alto |
| Interfaz | `Hud.cs`, `MainMenu.cs`, `Look.cs` | Menús, mapa táctico, perfil y ajustes | Ver en Unity | Capturas | B | Medio |
| Medidas | `FrameBenchmark.cs`, `benchmarks/` | Recorrido repetible y CSV | Falta el desglose por soldado | 8 pruebas | B | Bajo |
| Red | `Intent`, `PlayerSeat.cs` | Solo los cimientos | Todo lo demás | - | - | - |

## Lo que no hay que rehacer

El núcleo, el guardado, la moral, el manejo del arma, el esqueleto y sus clips, los edificios aragoneses y el auditor de mapas están **por encima** de casi todo lo encontrado fuera. Ningún repositorio analizado justifica sustituirlos.

## Fallos anteriores que pediste revisar

| Fallo | Estado según el repositorio |
|---|---|
| Ruido repetido parecido a un disparo | Causa encontrada: el eco de las lomas sonaba en cada disparo, unas cinco veces por segundo. Ahora se espacia 2,5 s y cambia de tono. Falta oírlo (RX-015) |
| Cerrojo y recarga | Clips y sonidos propios con peine y bala a bala. Falta verlo en Unity |
| Posturas y transiciones | Clips de paso entre de pie, agachado y tumbado. Falta verlo en Unity |
| Puertas y edificios de los mapas | Auditor sin fallos graves en 18 mapas, según `docs/evidence/mapas-motor.md` |
