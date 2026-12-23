# 03 · Comparativa técnica

Compara lo nuestro con lo mejor encontrado en cada área. El detalle de las tareas está en [21](21_TAREAS_CLAUDE_CODEX.md).

| Sistema | Estado actual | Origen y archivo | Mejora | Qué se pierde o arriesga | Licencia | Esfuerzo | Prioridad | Decisión | Prueba |
|---|---|---|---|---|---|---|---|---|---|
| IA | Solo el jugador reanima | trotor/no-mans-forest: Combat/FirstAidSystem.cs | Sanitarios bot útiles | Cambia el equilibrio y alarga partidas; guardados deben seguir cargando. | MIT | Baja | P0 | Adaptar (RX-003) | Reanima en calma; no acude bajo fuego; dos sanitarios no van al mismo; respeta una vez por vida; guardar y cargar a mitad; 50 batallas por mapa principal |
| Rendimiento | Deformación en CPU | Unity 6: PlayerSettings.meshDeformation | Descargar el procesador | Que no mejore: el coste también incluye la evaluación de clips y el agarre en C#. Posibles diferencias con el sombreador Figura. | - | Baja | P0 | Medir (RX-002) | Tres repeticiones por caso, capturas iguales a 5, 20 y 60 m, PruebaSoldados |
| IA | Detección por azar | trotor/no-mans-forest: Vision/VisionRules.cs | Detectar antes de reconocer | Toca toda la IA y el formato de guardado. | MIT | Media | P1 | Adaptar (RX-010) | PerceptionTests nuevas, auditoría de omnisciencia, repetibilidad, guardado anterior, 200 batallas |
| IA | Sin niveles de alerta | trotor/no-mans-forest: AI/AlertnessSystem.cs | Sorpresa y aviso a voces | Exceso de voces; pasividad de los defensores. | MIT | Media | P1 | Adaptar (RX-011) | Escenario fijo de flanqueo, aviso oído y no oído, guardado |
| IA | Solo se oyen disparos | trotor/no-mans-forest: Vision/VisionRules.cs (ruido) | Pasos y carreras | Coste cuadrático si se comprueba en cada paso. | MIT | Baja | P1 | Adaptar (RX-012) | Correr a la espalda despierta; ir agachado, no; coste del banco con 200 |
| Animación | Todos con huesos | chenjd/Render-Crowd-Of-Animated-Characters: AnimMapBaker.cs | Multitud lejana barata | Saltos al cambiar de versión, memoria de texturas, sombras y equipo distinto por clase. | MIT | Alta | P1 | Adaptar tras medir (RX-014) | Capturas en la distancia de cambio, memoria, 64 y 200 combatientes |
| Animación | - | alpershin/unity-vat-baker: Editor/VatBaker.cs | Tabla de clips y fundido | Saltos al cambiar de versión, memoria de texturas, sombras y equipo distinto por clase. | MIT | Alta | P1 | Adaptar tras medir (RX-014) | Capturas en la distancia de cambio, memoria, 64 y 200 combatientes |
| Sonido | Pasos sintéticos | Fantozzi: Footsteps (Grass/Sand & Stone) | Grabación real | Desajuste entre pie y sonido. | CC0 | Baja | P1 | Importar cuando se apruebe (RX-016) | Escucha por superficie; ninguna toma dos veces seguidas |
| IA | Sin evacuación | trotor/no-mans-forest: Combat/CarrySystem.cs | Llevar a cubierto | Soldados atascados en puertas con la carga. | MIT | Media | P2 | Adaptar (RX-020) | Puertas, escaleras, muerte del que arrastra, guardado |
| IA | Mando sin cálculo de ventaja | trotor/no-mans-forest: AI/EnemyCommander.cs, SearchBehavior.cs | Contraataque y peinado | Romper el equilibrio medido en AI_BASELINE. | MIT | Media | P2 | Adaptar (RX-021) | 400 batallas de front_32 y 100 por mapa |
| Pruebas | Sin invariantes | NikolasGeorge/Wire-and-Rifles-WW1: WeaponProfilesTests.cs | Red de seguridad | Pruebas demasiado rígidas. | Sin licencia | Baja | P2 | Solo idea (RX-022) | La propia prueba |
| Edificios | Medidas en código | p-schulz/osm_building_grammar: grammar.py | Casas por ficha | Sustituir casas aprobadas: solo se aplica a nuevas. | Apache-2.0 | Alta | P2 | Adaptar (RX-024) | Regenerar dos casas actuales con la misma huella, puertas y colisión |
| Flujo de arte | Normas dispersas | niko202390/zone-interdite: docs/ASSET_PIPELINE.md | Una norma única y láminas | Falsos avisos. | Sin licencia | Baja | P2 | Solo idea (RX-023) | 18 mapas, con el tiempo de cada uno |
| Texturas | Muros uniformes | Poly Haven: clay_roof_tiles_02, damaged_plaster, brown_mud_dry | Desgaste creíble | Más muestras por píxel. | CC0 | Media | P2 | Importar cuando se apruebe (RX-025) | Capturas día y nublado; coste de gráfica |
| Vegetación | Sin olivo reconocible | Stuffin3D.com: Ocho olivos | Paisaje aragonés | Triángulos y transparencias. | CC0 | Media | P2 | Probar (RX-026) | Vista de bosque en Media y Alta |
| Vehículos | Camión genérico | rajibkc: GAZ-AA Truck | Modelo histórico | Que la malla no tenga ruedas separadas. | CC BY 4.0 | Media | P2 | Probar (RX-027) | TransportTests, VehicleTests y vista desde los ocho asientos |
| Destrucción | Cambio de estado con polvo | sinanata/unity-mesh-fracture: MeshFragmenter.cs | Trozos | Tirones en explosiones múltiples. | MIT | Media | P3 | Adaptar (RX-031) | Diez roturas a la vez |
| Rendimiento | O(N²) | rokasdev1/project-frontline: Rejilla espacial | Más de 200 | Cambiar el orden de recorrido rompería la repetibilidad. | Sin licencia | Media | P3 | Solo idea (RX-030) | Misma huella de batalla antes y después; banco con 200 y 500 |
| Herramientas | Sin localizar divergencias | Echways/EpochSim: Bisección de divergencias | Depurar antes | Coste de calcular la huella. | MIT | Baja | P3 | Adaptar la idea (RX-033) | Introducir una diferencia en el tic 777 y localizarla |
| Terreno | Sin zanjas | NikolasGeorge/Wire-and-Rifles-WW1: TerrainDigManager.cs | Zanjas reproducibles | Navegación y cobertura. | Sin licencia | Media | P3 | Solo idea (RX-034) | Rutas, línea de visión y guardado |
| Red | Sin red | RevenantX/LiteNetLib: LiteNetLib | Transporte resuelto | Abrirlo antes de tener una partida sólida. | MIT | Media | P4 | Dependencia futura (RX-040) | Pérdida del 5 % y 100 ms simulados |
| Red | - | HelgeSverre/fsharp-of-duty: Movement.fs, RenderInterpolation.fs | Orden de trabajo de la red | Abrirlo antes de tener una partida sólida. | Sin licencia | Alta | P4 | Solo idea (RX-040) | Pérdida del 5 % y 100 ms simulados |
| Armas | 44 mallas propias | MaX3Dd y TastyTony: Mosin M91, DP-28, MP 28 | Detalle en primera persona | Coherencia con las armas propias | CC BY 4.0 | Media | P3 | Comparar en la galería | Comparación en la galería de modelos |

## Dónde lo nuestro es mejor

| Área | Comparado con | Por qué se mantiene lo nuestro |
|---|---|---|
| Animación de soldados | Wire and Rifles | El suyo alterna reposo y carrera; el nuestro mezcla piernas y torso con más de cien clips |
| Retroceso y manejo | Wire and Rifles, plantillas de FPS | Perfil por arma, peso, cerrojo, peine y recogida ante la pared |
| Conocimiento de los bots | No Man's Forest | Cada soldado sabe solo lo suyo; allí lo comparte el bando |
| Navegación | dday | Rejilla con puertas y anchura frente a nodos colocados a mano |
| IA por utilidad | CrystalAI | Reglas propias, observables y probadas |
| Pueblos reales | city3d, AuraLite, Terrakiln | Catastro, plantas, relieve medido y auditor de recorridos |
| Audio | Prime Audio System | Prioridades y distancia ya resueltas, sin dependencias |
