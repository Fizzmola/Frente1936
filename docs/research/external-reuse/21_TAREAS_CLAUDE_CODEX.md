# 21 · Tareas para Claude y Codex

Tareas propuestas, independientes y con prueba. No están en la cola oficial. Al aprobar una, se copia a `docs/BACKLOG.json`.

- **Rama base:** la que resulte de RX-001. Hoy, `task/aren-calidad-rendimiento` en `05ef2f391a71005559fe8020c85630c9a08e5f40`.
- **Rama de trabajo:** `task/RX-NNN-descripcion`. No tocar `main` ni `develop`.
- **Comprobar siempre:** estado de Git antes de empezar y que nadie más trabaje en esos archivos.

## P0 · Asegurar la base

### RX-001 · Ver la candidata en Unity y fijar la base

| Campo | Valor |
|---|---|
| Problema | Más de 160 commits y muchas ramas sin integrar; casi todo figura como «sin ver en Unity». |
| Objetivo | Una sola rama aprobada de la que partan las demás tareas. |
| Solución | El usuario juega 15 minutos con lista de comprobación; el agente corrige lo bloqueante, decide con el usuario Unity 6000.3 o 6000.7 y ejecuta la serie completa. |
| Archivos | `docs/HANDOFF.md`, `docs/STATUS.md`, `game/ProjectSettings/ProjectVersion.txt` |
| Referencia | - |
| Licencia | - |
| Depende de | - |
| Riesgos | Aparecer fallos acumulados de varias ramas. |
| Tamaño y perfil | Media · COMPLEJO · Usuario + Claude |
| Ahorro estimado | Evita repetir trabajo sobre ramas distintas; no se cuantifica |
| Pruebas | Serie completa de Frente.Core.Tests, Unity.CompileCheck, compilación de Windows y una batalla de cada modo |
| Se acepta si | 0 errores en consola, serie completa superada y decisión del usuario escrita en HANDOFF |
| Marcha atrás | No se borra ninguna rama; volver al SHA anterior |
| Dónde | pc |

### RX-002 · Medir la deformación de mallas en la gráfica

| Campo | Valor |
|---|---|
| Problema | ProjectSettings tiene gpuSkinning: 0 y meshDeformation: 0 (CPU). Los soldados son el mayor coste medido y Unity recomienda GPUBatched con muchas mallas con huesos. |
| Objetivo | Saber cuánto se gana con un cambio de configuración. |
| Solución | Tres compilaciones iguales (CPU, GPU, GPUBatched) y el recorrido aren_real_64_tour. Quedarse con la mejor. |
| Archivos | `game/ProjectSettings/ProjectSettings.asset`, `game/Assets/Editor/BuildTool.cs` |
| Referencia | Documentación de Unity: PlayerSettings.meshDeformation |
| Licencia | - |
| Depende de | RX-001 |
| Riesgos | Que no mejore: el coste también incluye la evaluación de clips y el agarre en C#. Posibles diferencias con el sombreador Figura. |
| Tamaño y perfil | Pequeña · COMPLEJO · Claude |
| Ahorro estimado | Puede evitar o aplazar RX-014 |
| Pruebas | Tres repeticiones por caso, capturas iguales a 5, 20 y 60 m, PruebaSoldados |
| Se acepta si | Hilo principal o p95 al menos un 5 % mejor, sin diferencias visibles; si no, se deja como está y se anota |
| Marcha atrás | Volver los dos valores a 0 |
| Dónde | pc |

### RX-003 · Sanitarios de la IA que reaniman

| Campo | Valor |
|---|---|
| Problema | CanRevive y RevivalPatient exigen medic.ControllerId != Soldier.AiController: ningún bot puede reanimar. |
| Objetivo | Que un sanitario bot acuda y reanime con las mismas reglas y límites que el jugador. |
| Solución | Elegir al caído más próximo a menos de 20 m, sin fuego reciente, que nadie atienda ya, con desempate por identificador; acercarse, arrodillarse 3 s y abandonar si vuelve el fuego. |
| Archivos | `src/Frente.Core/Simulation.FieldAid.cs`, `src/Frente.Core/BotBrain.cs`, `tests/Frente.Core.Tests/FieldKitsTests.cs` |
| Referencia | trotor/no-mans-forest, Combat/FirstAidSystem.cs (ChoosePatient y Approach) |
| Licencia | MIT: conservar aviso si se copia código; aquí basta reescribir la regla |
| Depende de | RX-001 |
| Riesgos | Cambia el equilibrio y alarga partidas; guardados deben seguir cargando. |
| Tamaño y perfil | Pequeña · NORMAL · Claude o Codex |
| Ahorro estimado | Diseño de reglas ya resuelto: entre un 20 y un 40 % de la tarea |
| Pruebas | Reanima en calma; no acude bajo fuego; dos sanitarios no van al mismo; respeta una vez por vida; guardar y cargar a mitad; 50 batallas por mapa principal |
| Se acepta si | Reanimaciones de bots mayores que 0, reparto de victorias dentro del margen anterior y atasco sin subir |
| Marcha atrás | Regla desactivable en Rules; revertir el commit |
| Dónde | cualquiera |

### RX-004 · Portátil capaz de ejecutar las pruebas

| Campo | Valor |
|---|---|
| Problema | Los proyectos de prueba piden net10.0 y en el portátil solo está el SDK 9.0.302. |
| Objetivo | Poder verificar cambios fuera del sobremesa. |
| Solución | Instalar el SDK de .NET 10 (gratuito) con permiso del usuario. Alternativa: apoyarse en GitHub Actions. |
| Archivos | `docs/LOCAL_ENVIRONMENT.md` |
| Referencia | - |
| Licencia | - |
| Depende de | - |
| Riesgos | Ninguno sobre el juego. |
| Tamaño y perfil | Pequeña · LIGERO · Usuario + Claude |
| Ahorro estimado | Evita copias temporales para .NET 9 |
| Pruebas | dotnet test completo en el portátil |
| Se acepta si | Mismas pruebas superadas que en GitHub Actions |
| Marcha atrás | Desinstalar el SDK |
| Dónde | portátil |


## P1 · Mejorar la batalla

### RX-010 · Detección acumulada

| Campo | Valor |
|---|---|
| Problema | Perception.Notices decide por azar cada vez: o ve o no ve. No influyen la experiencia ni el movimiento del observado de forma acumulada. |
| Objetivo | Detectar sin reconocer, y reconocer con el tiempo. |
| Solución | Contador por pareja observador-objetivo que sube según distancia, postura, movimiento y experiencia, y baja al perderlo. Umbral bajo: sospecha; alto: reconocido. |
| Archivos | `src/Frente.Core/Perception.cs`, `src/Frente.Core/Soldier.cs`, `src/Frente.Core/StateCodec.cs` |
| Referencia | no-mans-forest, Vision/VisionRules.cs; easy-red-2-ai solo como lista de fallos |
| Licencia | MIT |
| Depende de | RX-001 |
| Riesgos | Toca toda la IA y el formato de guardado. |
| Tamaño y perfil | Media · CRITICO · Claude |
| Ahorro estimado | Tabla de factores y umbrales de partida: 20-35 % |
| Pruebas | PerceptionTests nuevas, auditoría de omnisciencia, repetibilidad, guardado anterior, 200 batallas |
| Se acepta si | Se tarda más en reconocer a quien está agachado o quieto que a quien corre; cambios de acción por minuto con un aumento máximo del 5 % |
| Marcha atrás | Interruptor en Rules |
| Dónde | cualquiera |

### RX-011 · Calma, sospecha, alarma y aviso a voces

| Campo | Valor |
|---|---|
| Problema | No hay niveles de alerta ni sorpresa: un soldado tranquilo reacciona igual que uno en combate. |
| Objetivo | Que una patrulla sorprendida tarde en reaccionar y avise. |
| Solución | Estados con retardo de 2 s desde calma y 1 s desde sospecha; aviso 1 s después a quien esté a menos de 50 m; vuelta a calma en 30 s. Reutilizar los 35 m de la compartición actual. |
| Archivos | `src/Frente.Core/BotBrain.cs`, `src/Frente.Core/Squad.cs`, `src/Frente.Core/Soldier.cs`, `game/Assets/Scripts/BattleAudio.cs` |
| Referencia | no-mans-forest, AI/AlertnessSystem.cs |
| Licencia | MIT |
| Depende de | RX-010 |
| Riesgos | Exceso de voces; pasividad de los defensores. |
| Tamaño y perfil | Media · COMPLEJO · Claude |
| Ahorro estimado | 20-35 % |
| Pruebas | Escenario fijo de flanqueo, aviso oído y no oído, guardado |
| Se acepta si | El flanqueo por sorpresa da ventaja medible y ningún bot sabe más de lo oído |
| Marcha atrás | Interruptor en Rules |
| Dónde | cualquiera |

### RX-012 · Oír pasos, carreras y motores

| Campo | Valor |
|---|---|
| Problema | El oído de la IA solo recoge disparos a 120 m. |
| Objetivo | Que correr delate y agacharse sirva. |
| Solución | Ruido por postura y velocidad, con la mitad de alcance tras un muro y posición imprecisa. Emitir como mucho dos veces por segundo. |
| Archivos | `src/Frente.Core/Perception.cs`, `src/Frente.Core/Simulation.cs` |
| Referencia | no-mans-forest (30 m al paso, 15 con sigilo, 60 corriendo); zone-interdite (superficies) |
| Licencia | MIT / solo idea |
| Depende de | RX-010 |
| Riesgos | Coste cuadrático si se comprueba en cada paso. |
| Tamaño y perfil | Pequeña · NORMAL · Claude o Codex |
| Ahorro estimado | 15-30 % |
| Pruebas | Correr a la espalda despierta; ir agachado, no; coste del banco con 200 |
| Se acepta si | p95 de simulación con 200 sin subir más de un 10 % |
| Marcha atrás | Interruptor en Rules |
| Dónde | cualquiera |

### RX-013 · Desglosar el coste de un soldado

| Campo | Valor |
|---|---|
| Problema | Se sabe que los soldados cuestan, no qué parte: clips, agarre en C#, mallas, sombras o piezas. |
| Objetivo | Decidir con datos entre afinar lo actual y hornear texturas. |
| Solución | Marcadores del perfilador por bloque y modos -apagar para agarre, clips, sombras y armas. |
| Archivos | `game/Assets/Scripts/FiguraAnimada.cs`, `game/Assets/Scripts/FrameBenchmark.cs` |
| Referencia | easy-red-2-ai, formato de medición por subsistemas (idea) |
| Licencia | Solo idea |
| Depende de | RX-002 |
| Riesgos | Que los marcadores alteren la medida. |
| Tamaño y perfil | Pequeña · COMPLEJO · Claude |
| Ahorro estimado | Evita una semana de trabajo a ciegas; no cuantificado |
| Pruebas | Recorrido de 60 s con cada bloque apagado, tres repeticiones |
| Se acepta si | Tabla que explique al menos el 80 % del coste de los soldados |
| Marcha atrás | Quitar marcadores |
| Dónde | pc |

### RX-014 · Soldados lejanos con animación horneada

| Campo | Valor |
|---|---|
| Problema | Cada soldado lejano mantiene huesos, clips y varias mallas en el hilo principal. |
| Objetivo | Que, a partir de cierta distancia, se dibujen juntos. |
| Solución | Hornear entre 12 y 16 clips por modelo; dibujar con Graphics.DrawMeshInstanced; mantener el soldado actual a menos de 35-60 m; arma y casco dentro de la malla lejana. |
| Archivos | `game/Assets/Scripts/FiguraAnimada.cs`, `game/Assets/Scripts/BattlefieldView.cs`, `game/Assets/Resources/Grafica/Figura.shader`, `game/Assets/Editor/` |
| Referencia | chenjd/Render-Crowd-Of-Animated-Characters (Built-in); alpershin/unity-vat-baker (tabla de clips, fundido); ForeverZack/Unity-Gpu-Skinning-Tool (huesos) |
| Licencia | MIT los tres: conservar avisos |
| Depende de | RX-013 |
| Riesgos | Saltos al cambiar de versión, memoria de texturas, sombras y equipo distinto por clase. |
| Tamaño y perfil | Grande · CRITICO · Claude |
| Ahorro estimado | 30-50 % del horneador y su editor |
| Pruebas | Capturas en la distancia de cambio, memoria, 64 y 200 combatientes |
| Se acepta si | Coste de los soldados a más de 60 m reducido a la mitad y sin saltos visibles en vídeo |
| Marcha atrás | Ajuste gráfico que vuelve al sistema actual |
| Dónde | pc |

### RX-015 · Comprobar que el sonido repetido ha desaparecido

| Campo | Valor |
|---|---|
| Problema | La causa encontrada (eco en cada disparo) está corregida en código, pero nadie lo ha oído. |
| Objetivo | Cerrar o reabrir el fallo con pruebas. |
| Solución | Escuchar menú, despliegue y batalla; usar la traza de sonidos cada 10 s; añadir un aviso si un mismo corte suena más de N veces por segundo. |
| Archivos | `game/Assets/Scripts/BattleAudio.cs` |
| Referencia | - |
| Licencia | - |
| Depende de | RX-001 |
| Riesgos | Otra fuente: truenos lejanos, fuego o voces en bucle. |
| Tamaño y perfil | Pequeña · NORMAL · Usuario + Claude |
| Ahorro estimado | - |
| Pruebas | Diez minutos de batalla y cinco de menú con traza |
| Se acepta si | El usuario confirma que no se oye y la traza no muestra repeticiones anómalas |
| Marcha atrás | Quitar el aviso |
| Dónde | pc |

### RX-016 · Pasos grabados por superficie

| Campo | Valor |
|---|---|
| Problema | Los pasos son sintéticos, con dos tomas por suelo. |
| Objetivo | Pasos creíbles en tierra, piedra, madera y hierba. |
| Solución | Cuatro a seis tomas por superficie, sin repetir la última, tono ±4 % y el volumen por postura que ya existe. |
| Archivos | `game/Assets/Scripts/BattleAudio.cs`, `game/Assets/Resources/Audio/`, `docs/ASSET_LICENSES.md` |
| Referencia | S01 Fantozzi y S02 Kenney |
| Licencia | CC0 |
| Depende de | RX-015 |
| Riesgos | Desajuste entre pie y sonido. |
| Tamaño y perfil | Pequeña · NORMAL · Claude o Codex |
| Ahorro estimado | Grabaciones ya hechas: 50-70 % |
| Pruebas | Escucha por superficie; ninguna toma dos veces seguidas |
| Se acepta si | El usuario distingue los suelos con los ojos cerrados |
| Marcha atrás | Volver a la síntesis, que queda de reserva |
| Dónde | pc |

### RX-017 · Asomarse y contener la respiración

| Campo | Valor |
|---|---|
| Problema | El núcleo no tiene inclinación ni control de la respiración; los clips de asomarse ya existen y no se usan en batalla. |
| Objetivo | Que el jugador use mejor las esquinas y el tiro lejano. |
| Solución | Desplazar el ojo hasta 0,35 m si hay sitio, con el cuerpo expuesto en el mismo lado; contener la respiración gasta fatiga. |
| Archivos | `src/Frente.Core/Simulation.Aim.cs`, `src/Frente.Core/Rules.cs`, `game/Assets/Scripts/PlayerInput.cs`, `game/Assets/Scripts/CameraRig.cs` |
| Referencia | zone-interdite (idea) |
| Licencia | Solo idea |
| Depende de | RX-001 |
| Riesgos | Ver sin ser visto; teclas ocupadas. |
| Tamaño y perfil | Media · COMPLEJO · Claude |
| Ahorro estimado | 10-20 % |
| Pruebas | El asomado puede recibir impactos; no atraviesa muros; guardado; captura 1P y 3P |
| Se acepta si | Simetría entre lo que se ve y lo que se expone comprobada por prueba |
| Marcha atrás | Interruptor en Rules |
| Dónde | cualquiera |

### RX-018 · Comparar Mono con IL2CPP

| Campo | Valor |
|---|---|
| Problema | BuildTool fija Mono «hasta que haya medidas». Ya las hay y limita el hilo principal. |
| Objetivo | Saber si compensa. |
| Solución | Instalar el módulo IL2CPP (gratuito, con permiso) y medir el mismo recorrido. |
| Archivos | `game/Assets/Editor/BuildTool.cs` |
| Referencia | - |
| Licencia | - |
| Depende de | RX-002 |
| Riesgos | Compilación más lenta y ocupar disco. |
| Tamaño y perfil | Pequeña · NORMAL · Claude |
| Ahorro estimado | - |
| Pruebas | Tres repeticiones; cargar un guardado antiguo |
| Se acepta si | Mejora del hilo principal de al menos un 10 % para adoptarlo en las versiones de entrega |
| Marcha atrás | Volver a Mono2x |
| Dónde | pc |


## P2 · Calidad y contenido

### RX-020 · Arrastrar a un herido

| Campo | Valor |
|---|---|
| Problema | Los caídos solo se reaniman donde caen. |
| Objetivo | Llevarlos a cubierto. |
| Solución | Primero solo el jugador; después los bots, con humo o sin enemigos a la vista. Hace falta un clip propio de arrastre. |
| Archivos | `src/Frente.Core/Simulation.FieldAid.cs`, `src/Frente.Core/BotBrain.cs`, `game/Assets/Scripts/FiguraAnimada.cs` |
| Referencia | no-mans-forest, Combat/CarrySystem.cs |
| Licencia | MIT |
| Depende de | RX-003 |
| Riesgos | Soldados atascados en puertas con la carga. |
| Tamaño y perfil | Media · COMPLEJO · Claude |
| Ahorro estimado | 25-40 % de las reglas |
| Pruebas | Puertas, escaleras, muerte del que arrastra, guardado |
| Se acepta si | Sin subir el atasco en Vega y Arén |
| Marcha atrás | Interruptor en Rules |
| Dónde | cualquiera |

### RX-021 · Contraataque y peinado

| Campo | Valor |
|---|---|
| Problema | El mando recupera sectores, pero no espera a la calma, no calcula ventaja ni registra una zona. |
| Objetivo | Defensas más creíbles. |
| Solución | Contraatacar tras 10 s de calma con ventaja 3 a 2 y 60 s de espera entre intentos; dos soldados investigan disparos lejanos; peinar por cuadros de 20 m. |
| Archivos | `src/Frente.Core/Commander.cs`, `src/Frente.Core/Squad.cs` |
| Referencia | no-mans-forest, AI/EnemyCommander.cs y AI/SearchBehavior.cs |
| Licencia | MIT |
| Depende de | RX-011 |
| Riesgos | Romper el equilibrio medido en AI_BASELINE. |
| Tamaño y perfil | Media · CRITICO · Claude |
| Ahorro estimado | 25-40 % |
| Pruebas | 400 batallas de front_32 y 100 por mapa |
| Se acepta si | Remontadas iguales o más, victorias por bando entre 45 y 55 % |
| Marcha atrás | Interruptor en Rules |
| Dónde | cualquiera |

### RX-022 · Invariantes de las armas

| Campo | Valor |
|---|---|
| Problema | Las estadísticas se ajustan a mano sin red de seguridad. |
| Objetivo | Impedir valores absurdos. |
| Solución | El daño no crece con la distancia; apuntar y agacharse nunca empeoran; ninguna arma domina en todo. |
| Archivos | `tests/Frente.Core.Tests/`, `src/Frente.Core/Weapon.cs` |
| Referencia | Wire-and-Rifles, WeaponProfilesTests.cs (solo la idea) |
| Licencia | Solo idea |
| Depende de | - |
| Riesgos | Pruebas demasiado rígidas. |
| Tamaño y perfil | Pequeña · LIGERO · Codex |
| Ahorro estimado | 50 % del diseño de casos |
| Pruebas | La propia prueba |
| Se acepta si | Todas las armas actuales pasan o se justifica la excepción |
| Marcha atrás | Borrar la prueba |
| Dónde | cualquiera |

### RX-023 · Hojas de contacto y auditor ampliado

| Campo | Valor |
|---|---|
| Problema | El auditor ya detecta 14 tipos de fallo, pero lo visual depende de abrir Unity. |
| Objetivo | Una imagen por edificio y mapa que se compare sola. |
| Solución | Generar láminas con el visor existente y comparar con la anterior; añadir al auditor hueco sin dintel, edificio flotante y pasillo menor de 0,9 m. |
| Archivos | `src/Frente.Headless/`, `tools/visor/`, `src/Frente.Core/MapAudit.cs` |
| Referencia | zone-interdite (hojas de contacto); sierra-roja (mission_validator) |
| Licencia | Solo idea |
| Depende de | - |
| Riesgos | Falsos avisos. |
| Tamaño y perfil | Media · NORMAL · Claude o Codex |
| Ahorro estimado | 10-20 %; mucho ahorro posterior de capturas |
| Pruebas | 18 mapas, con el tiempo de cada uno |
| Se acepta si | Detecta tres fallos introducidos a propósito |
| Marcha atrás | Herramienta aparte: no afecta al juego |
| Dónde | cualquiera |

### RX-024 · Casas aragonesas por ficha de datos

| Campo | Valor |
|---|---|
| Problema | Los generadores actuales llevan medidas en el código. |
| Objetivo | Crear una casa nueva escribiendo su ficha. |
| Solución | Ficha JSON con huella, plantas, huecos, cubierta, alero, solana y materiales; cálculo sin Blender para poder probarlo; salida con las colisiones actuales. |
| Archivos | `tools/blender/casa_aragonesa.py`, `tools/blender/edificios_rurales.py` |
| Referencia | p-schulz/osm_building_grammar (grammar.py); zone-interdite (idea de ficha) |
| Licencia | Apache-2.0: conservar avisos si se copia |
| Depende de | RX-023 |
| Riesgos | Sustituir casas aprobadas: solo se aplica a nuevas. |
| Tamaño y perfil | Grande · COMPLEJO · Claude |
| Ahorro estimado | 25-40 % |
| Pruebas | Regenerar dos casas actuales con la misma huella, puertas y colisión |
| Se acepta si | Tres casas nuevas sin tocar código y auditor sin fallos graves |
| Marcha atrás | No se toca lo existente |
| Dónde | cualquiera |

### RX-025 · Desgaste de fachadas y tejas

| Campo | Valor |
|---|---|
| Problema | Muros correctos pero uniformes. |
| Objetivo | Humedad en zócalos, desconchados y tejas variadas. |
| Solución | Mezcla por máscara según altura y orientación; tejas comparadas en la misma vista. |
| Archivos | `game/Assets/Resources/Foto/`, `game/Assets/Resources/Grafica/Muro.shader`, `tools/texturas/` |
| Referencia | E02, E03 y E04 de Poly Haven; máscaras propias |
| Licencia | CC0 |
| Depende de | RX-001 |
| Riesgos | Más muestras por píxel. |
| Tamaño y perfil | Media · NORMAL · Claude |
| Ahorro estimado | 30-50 % en texturas |
| Pruebas | Capturas día y nublado; coste de gráfica |
| Se acepta si | El usuario prefiere la nueva en comparación directa y cuesta menos de 0,3 ms |
| Marcha atrás | Ajuste que apaga la máscara |
| Dónde | pc |

### RX-026 · Vegetación española

| Campo | Valor |
|---|---|
| Problema | Copas procedurales correctas; faltan especies reconocibles. |
| Objetivo | Olivo, encina, chopo y matorral con tres niveles. |
| Solución | Simplificar a unos 3.000, 800 y 150 triángulos y usar el dibujo por tandas actual. |
| Archivos | `game/Assets/Resources/Grafica/Follaje.shader`, `game/Assets/Scripts/BattlefieldView.Copas.cs` |
| Referencia | F01 (olivos CC0) y F03 de Poly Haven |
| Licencia | CC0 |
| Depende de | RX-014 |
| Riesgos | Triángulos y transparencias. |
| Tamaño y perfil | Media · NORMAL · Claude |
| Ahorro estimado | 40-60 % del modelado |
| Pruebas | Vista de bosque en Media y Alta |
| Se acepta si | Sin perder más de un 3 % de FPS medio en el recorrido |
| Marcha atrás | Volver a las copas actuales |
| Dónde | pc |

### RX-027 · Mejorar el camión actual

| Campo | Valor |
|---|---|
| Problema | Carrocería genérica de los años 40, motor sintético. |
| Objetivo | Un camión creíble para 1936-1938. |
| Solución | Cambiar malla y sonido sin tocar Vehicle.cs: misma caja de 6 × 2,2 m; ruedas, volante, polvo y marchas. |
| Archivos | `game/Assets/Scripts/BattlefieldView.Trucks.cs`, `game/Assets/Scripts/BattleAudio.cs` |
| Referencia | G01 GAZ-AA Truck de rajibkc |
| Licencia | CC BY 4.0: acreditar |
| Depende de | RX-001 |
| Riesgos | Que la malla no tenga ruedas separadas. |
| Tamaño y perfil | Media · NORMAL · Claude |
| Ahorro estimado | 50-70 % del modelado |
| Pruebas | TransportTests, VehicleTests y vista desde los ocho asientos |
| Se acepta si | Nadie atraviesa la carrocería y el usuario la aprueba |
| Marcha atrás | Volver a la malla Grab3D |
| Dónde | pc |

### RX-028 · Prueba de iluminación en espacio lineal

| Campo | Valor |
|---|---|
| Problema | El proyecto está en espacio Gamma (m_ActiveColorSpace: 0). |
| Objetivo | Saber si la luz mejora lo suficiente para reajustar los sombreadores. |
| Solución | Rama de prueba con cinco vistas fijas en Gamma y lineal, sin reajustar el resto. |
| Archivos | `game/ProjectSettings/ProjectSettings.asset`, `game/Assets/Resources/Grafica/` |
| Referencia | Documentación de Unity |
| Licencia | - |
| Depende de | RX-001 |
| Riesgos | Todos los colores cambian; reajuste largo. |
| Tamaño y perfil | Media · COMPLEJO · Claude |
| Ahorro estimado | - |
| Pruebas | Diez capturas y medida |
| Se acepta si | Decisión del usuario con las parejas de imágenes |
| Marcha atrás | Descartar la rama |
| Dónde | pc |


## P3 · Decisiones técnicas

### RX-030 · Rejilla para percepción y vecinos

| Campo | Valor |
|---|---|
| Problema | Cada bot recorre a todos los adversarios. |
| Objetivo | Escalar por encima de 200. |
| Solución | Celdas de 16 m recalculadas por paso y consulta por radio. |
| Archivos | `src/Frente.Core/Perception.cs`, `src/Frente.Core/World.cs` |
| Referencia | project-frontline (idea) |
| Licencia | Solo idea |
| Depende de | RX-010 |
| Riesgos | Cambiar el orden de recorrido rompería la repetibilidad. |
| Tamaño y perfil | Media · CRITICO · Claude |
| Ahorro estimado | 10-20 % |
| Pruebas | Misma huella de batalla antes y después; banco con 200 y 500 |
| Se acepta si | 500 combatientes al menos un 30 % más rápido y 64 sin empeorar |
| Marcha atrás | Interruptor |
| Dónde | cualquiera |

### RX-031 · Trozos al romper muros

| Campo | Valor |
|---|---|
| Problema | La rotura cambia de estado con polvo. |
| Objetivo | Fragmentos preparados que caen. |
| Solución | Hornear entre 8 y 14 trozos por pieza; caída sin física de juego y desaparición en 6 s. |
| Archivos | `game/Assets/Scripts/BattlefieldView.Breakables.cs`, `game/Assets/Editor/` |
| Referencia | sinanata/unity-mesh-fracture, MeshFragmenter y FragmentCache |
| Licencia | MIT |
| Depende de | RX-001 |
| Riesgos | Tirones en explosiones múltiples. |
| Tamaño y perfil | Media · NORMAL · Claude |
| Ahorro estimado | 40-60 % |
| Pruebas | Diez roturas a la vez |
| Se acepta si | Sin picos de más de 2 ms |
| Marcha atrás | Ajuste de partículas |
| Dónde | pc |

### RX-032 · Decidir si se pasa a URP

| Campo | Valor |
|---|---|
| Problema | Unity ha declarado obsoleto el canal integrado en 6.5, aunque lo mantiene al menos durante 6.7 LTS. |
| Objetivo | Una decisión escrita con medidas. |
| Solución | Copia del proyecto, URP, cuatro sombreadores convertidos y un mapa; contar trabajo restante y FPS. |
| Archivos | `docs/decisions/` |
| Referencia | Estrategia de canales de Unity para 2026 |
| Licencia | - |
| Depende de | RX-014, RX-028 |
| Riesgos | Diez sombreadores propios por reescribir. |
| Tamaño y perfil | Grande · CRITICO · Claude |
| Ahorro estimado | - |
| Pruebas | Mismas cinco vistas y recorrido |
| Se acepta si | ADR firmado por el usuario |
| Marcha atrás | Descartar la copia |
| Dónde | pc |

### RX-033 · Encontrar el primer tic que diverge

| Campo | Valor |
|---|---|
| Problema | Las pruebas dicen que dos batallas difieren, no cuándo. |
| Objetivo | Depurar la IA en minutos. |
| Solución | Huella cada N tics, comparación por bisección y volcado de campos distintos. |
| Archivos | `src/Frente.Headless/`, `src/Frente.Core/StateCodec.cs` |
| Referencia | EpochSim y no-mans-forest, Core/StateHash.cs |
| Licencia | MIT |
| Depende de | - |
| Riesgos | Coste de calcular la huella. |
| Tamaño y perfil | Pequeña · NORMAL · Codex |
| Ahorro estimado | 30-50 % |
| Pruebas | Introducir una diferencia en el tic 777 y localizarla |
| Se acepta si | Señala tic, soldado y campo |
| Marcha atrás | Herramienta aparte |
| Dónde | cualquiera |

### RX-034 · Zanjas localizadas

| Campo | Valor |
|---|---|
| Problema | Solo hay sacos y roturas. |
| Objetivo | Pozos de tirador en puntos preparados. |
| Solución | Puntos definidos en el escenario con tres estados, como las barricadas; nada de terreno libre. |
| Archivos | `src/Frente.Core/World.cs`, `src/Frente.Core/Edificios.cs` |
| Referencia | Wire-and-Rifles, TerrainDigManager (idea: lista de operaciones) |
| Licencia | Solo idea |
| Depende de | RX-001 |
| Riesgos | Navegación y cobertura. |
| Tamaño y perfil | Media · COMPLEJO · Claude |
| Ahorro estimado | 10-20 % |
| Pruebas | Rutas, línea de visión y guardado |
| Se acepta si | Los bots las usan |
| Marcha atrás | Quitar los puntos del escenario |
| Dónde | cualquiera |


## P4 · Multijugador

### RX-040 · Dos procesos en el mismo PC

| Campo | Valor |
|---|---|
| Problema | No hay red. |
| Objetivo | Demostrar servidor autoritativo con el núcleo actual. |
| Solución | El cliente envía Intent; el servidor avanza a 20 Hz y devuelve instantáneas; interpolación en el cliente. |
| Archivos | `src/ (proyecto nuevo Frente.Net)` |
| Referencia | LiteNetLib; fsharp-of-duty como idea; docs/TECHNICAL_DESIGN.md |
| Licencia | MIT |
| Depende de | RX-033 |
| Riesgos | Abrirlo antes de tener una partida sólida. |
| Tamaño y perfil | Grande · CRITICO · Claude |
| Ahorro estimado | 60-80 % del transporte; nada de la sincronización |
| Pruebas | Pérdida del 5 % y 100 ms simulados |
| Se acepta si | Dos jugadores acaban una partida con la misma huella en el servidor |
| Marcha atrás | Proyecto aparte |
| Dónde | cualquiera |

### RX-041 · LAN y cooperativo contra bots

| Campo | Valor |
|---|---|
| Problema | - |
| Objetivo | Hasta cuatro jugadores. |
| Solución | Predicción del propio movimiento, sustitución por bot al desconectar y reconexión. |
| Archivos | `src/Frente.Net` |
| Referencia | RavenM y Glitshy/Lag-Compensation |
| Licencia | MIT |
| Depende de | RX-040 |
| Riesgos | Trampas y retardo. |
| Tamaño y perfil | Grande · CRITICO · Claude |
| Ahorro estimado | 15-30 % |
| Pruebas | Dos PC reales |
| Se acepta si | Una hora sin desincronizar |
| Marcha atrás | - |
| Dónde | cualquiera |


## Candidatos de reutilización

| Candidato | Categoría | Origen | Archivo | Licencia | Hoy | Mejora | Dificultad | Riesgo | Prioridad | Decisión | Tarea |
|---|---|---|---|---|---|---|---|---|---|---|---|
| CANDIDATO 001 | IA | trotor/no-mans-forest | Combat/FirstAidSystem.cs | MIT | Solo el jugador reanima | Sanitarios bot útiles | Baja | Bajo | P0 | Adaptar | RX-003 |
| CANDIDATO 002 | Rendimiento | Unity 6 | PlayerSettings.meshDeformation | - | Deformación en CPU | Descargar el procesador | Baja | Bajo | P0 | Medir | RX-002 |
| CANDIDATO 003 | IA | trotor/no-mans-forest | Vision/VisionRules.cs | MIT | Detección por azar | Detectar antes de reconocer | Media | Medio | P1 | Adaptar | RX-010 |
| CANDIDATO 004 | IA | trotor/no-mans-forest | AI/AlertnessSystem.cs | MIT | Sin niveles de alerta | Sorpresa y aviso a voces | Media | Medio | P1 | Adaptar | RX-011 |
| CANDIDATO 005 | IA | trotor/no-mans-forest | Vision/VisionRules.cs (ruido) | MIT | Solo se oyen disparos | Pasos y carreras | Baja | Bajo | P1 | Adaptar | RX-012 |
| CANDIDATO 006 | Animación | chenjd/Render-Crowd-Of-Animated-Characters | AnimMapBaker.cs | MIT | Todos con huesos | Multitud lejana barata | Alta | Medio | P1 | Adaptar tras medir | RX-014 |
| CANDIDATO 007 | Animación | alpershin/unity-vat-baker | Editor/VatBaker.cs | MIT | - | Tabla de clips y fundido | Alta | Medio | P1 | Adaptar tras medir | RX-014 |
| CANDIDATO 008 | Sonido | Fantozzi | Footsteps (Grass/Sand & Stone) | CC0 | Pasos sintéticos | Grabación real | Baja | Bajo | P1 | Importar cuando se apruebe | RX-016 |
| CANDIDATO 009 | IA | trotor/no-mans-forest | Combat/CarrySystem.cs | MIT | Sin evacuación | Llevar a cubierto | Media | Medio | P2 | Adaptar | RX-020 |
| CANDIDATO 010 | IA | trotor/no-mans-forest | AI/EnemyCommander.cs, SearchBehavior.cs | MIT | Mando sin cálculo de ventaja | Contraataque y peinado | Media | Alto | P2 | Adaptar | RX-021 |
| CANDIDATO 011 | Pruebas | NikolasGeorge/Wire-and-Rifles-WW1 | WeaponProfilesTests.cs | Sin licencia | Sin invariantes | Red de seguridad | Baja | Bajo | P2 | Solo idea | RX-022 |
| CANDIDATO 012 | Edificios | p-schulz/osm_building_grammar | grammar.py | Apache-2.0 | Medidas en código | Casas por ficha | Alta | Medio | P2 | Adaptar | RX-024 |
| CANDIDATO 013 | Flujo de arte | niko202390/zone-interdite | docs/ASSET_PIPELINE.md | Sin licencia | Normas dispersas | Una norma única y láminas | Baja | Bajo | P2 | Solo idea | RX-023 |
| CANDIDATO 014 | Texturas | Poly Haven | clay_roof_tiles_02, damaged_plaster, brown_mud_dry | CC0 | Muros uniformes | Desgaste creíble | Media | Bajo | P2 | Importar cuando se apruebe | RX-025 |
| CANDIDATO 015 | Vegetación | Stuffin3D.com | Ocho olivos | CC0 | Sin olivo reconocible | Paisaje aragonés | Media | Medio | P2 | Probar | RX-026 |
| CANDIDATO 016 | Vehículos | rajibkc | GAZ-AA Truck | CC BY 4.0 | Camión genérico | Modelo histórico | Media | Medio | P2 | Probar | RX-027 |
| CANDIDATO 017 | Destrucción | sinanata/unity-mesh-fracture | MeshFragmenter.cs | MIT | Cambio de estado con polvo | Trozos | Media | Medio | P3 | Adaptar | RX-031 |
| CANDIDATO 018 | Rendimiento | rokasdev1/project-frontline | Rejilla espacial | Sin licencia | O(N²) | Más de 200 | Media | Medio | P3 | Solo idea | RX-030 |
| CANDIDATO 019 | Herramientas | Echways/EpochSim | Bisección de divergencias | MIT | Sin localizar divergencias | Depurar antes | Baja | Bajo | P3 | Adaptar la idea | RX-033 |
| CANDIDATO 020 | Terreno | NikolasGeorge/Wire-and-Rifles-WW1 | TerrainDigManager.cs | Sin licencia | Sin zanjas | Zanjas reproducibles | Media | Alto | P3 | Solo idea | RX-034 |
| CANDIDATO 021 | Red | RevenantX/LiteNetLib | LiteNetLib | MIT | Sin red | Transporte resuelto | Media | Medio | P4 | Dependencia futura | RX-040 |
| CANDIDATO 022 | Red | HelgeSverre/fsharp-of-duty | Movement.fs, RenderInterpolation.fs | Sin licencia | - | Orden de trabajo de la red | Alta | Medio | P4 | Solo idea | RX-040 |
| CANDIDATO 023 | Armas | MaX3Dd y TastyTony | Mosin M91, DP-28, MP 28 | CC BY 4.0 | 44 mallas propias | Detalle en primera persona | Media | Medio | P3 | Comparar en la galería | - |
