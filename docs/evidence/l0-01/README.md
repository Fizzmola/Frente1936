# L0-01 · Campo de pruebas plano

Rama `task/L0-01-mapa-plano`, desde `5a487a6` (candidata P2). Sin push ni integración en `develop`. Unity no se ha ejecutado (ADR 0005): todo lo visual está por ver.

## Qué había

- `training.scenario`: el Campo de entrenamiento. Llano, blancos quietos a 50, 100, 150 y 200 m, ejercicios del `TrainingCoach` y reclutas que empiezan heridos. Sus coberturas se dibujan al azar (sacos, piedra o carro) y `JumpTests` usa sus coordenadas. No tiene ventana, puerta, rampa ni cámaras.
- `conquest_10`: el campo de pruebas abstracto del núcleo (`TestField.Create()`), para batallas simétricas de bots, no para medir.
- `tramo_casa_aragonesa.scenario`: modelo de cámaras F6–F10 y de ficha de menú.

No había un mapa plano con piezas de medida. `training.scenario` se deja intacto y el campo nuevo reutiliza su modo: los blancos los coloca el núcleo, sin código nuevo.

## Qué se ha hecho

**`game/Assets/StreamingAssets/Scenarios/campo_de_pruebas.scenario`**, «Campo de pruebas plano», mapa «Campo de pruebas plano (L0)», en modo entrenamiento, de 310 × 120 m:

| Pieza | Dónde (x, y) | Cuerpo del núcleo | Medida dibujada |
|---|---|---|---|
| Línea de tiro | x 80 | base del bando 0, sin cuerpo | franja de cal |
| Blancos | x 130, 180, 230, 280 (±1) | 6 blancos quietos por distancia | marcas a 25, 50, 100, 150 y 200 m |
| Muro | 56, 96, 0,4 × 8 | `wall` (tapa la vista, no se salta) | 2,4 m, franjas a 1 y 2 m |
| Parapeto | 56, 76, 0,6 × 6 | `cover` (protege, deja ver, se salta) | 1,0 m |
| Escalón | 56, 56, 1 × 4 | `cover` | 0,5 m |
| Ventana | 36, 84, 0,4 × 1,2, entre dos muros | `cover` (alféizar) | alféizar 0,9 m, hueco 1,2 × 1,2 m, dintel a 2,1 m |
| Puerta | casa 32, 50, 8 × 6, puertas `x0@3` y `x1@3` | `house` | 3,0 m de ancho (`House.DoorWidth`), 2,2 m libres |
| Rampa | meseta en 24, 22: llano 3 m, falda 11 m | `mesa` | 1,5 m de alto, pendiente máxima menor de 17° |
| Soldado de referencia | cuadro 62–68 × 28–34 | sin cuerpo | franja de cal de 6 × 6 m |

La puerta es la estándar del juego (3 m, para que la rejilla de 2 m y los bots pasen), no la de una casa real. La ventana es un hueco: el núcleo ve el alféizar como cobertura baja, deja ver y disparar por encima y el jugador puede franquearlo. Los bots no saltan y no la usan como paso.

**Núcleo (`src/Frente.Core/Scenario.cs`):**

- Nuevo `FlatRange` con las alturas que dibuja Unity: muro 2,4, parapeto 1,0, escalón 0,5, alféizar 0,9, dintel 2,1, ancho de ventana 1,2 y paso libre de puerta 2,2.
- Ropajes nuevos: `marca` (suelo) y `muro`, `parapeto`, `escalon` y `ventana` (cuerpo).
- Validación: una pieza baja sobre un `wall`, o `muro` sobre un `cover`, se rechaza con motivo.
- No cambia ninguna batalla. `10 48 3` da la misma salida con y sin el cambio (md5 `44d19ca78a3854cb3f94b7fde1ae55f1`), y `32 11 2` coincide en semilla, ganador, segundos, motivo y bajas.

**Unity (`game/Assets/Scripts`), solo comprobado contra `Unity.CompileCheck`:**

- `BattlefieldView.FlatRange.cs`: cada pieza a su altura fija sobre la huella del núcleo. Un escenario con estas piezas se dibuja sin camino entre sectores, matorral, cráteres ni ropa tendida.
- `BattlefieldView.cs`: `DoorClear` toma el valor de `FlatRange.DoorClear`, también 2,2 m.
- `MainMenu.cs` y `GameSession.cs`: la página Campo de entrenamiento tiene el botón «Campo de pruebas plano (L0)».
- `docs/SCENARIOS.md`: explica los ropajes nuevos.

## Commits

| SHA | Cambio |
|---|---|
| `f23d4b9` | Escenario, `FlatRange`, ropajes, validación y pruebas |
| `d625e3f` | Dibujo en Unity, botón del menú y `DoorClear` |
| el de este archivo | Esta evidencia |

## Pruebas (salida real)

`tests/Frente.Core.Tests/FlatRangeTests.cs`, 6 pruebas:

- `TheRangeIsAFlatTrainingMapWithInspectionCameras`: modo entrenamiento, nombre, línea de tiro en x 80 y cámaras Pista, Galeria, Ventana y Referencia primero. Las cámaras bajas no quedan dentro de un obstáculo, la galería es llana y sin obstáculos, y el archivo se escribe y se vuelve a leer igual.
- `APieceOnTheWrongKindOfBodyIsRejected`: piezas sobre el cuerpo equivocado o sin cuerpo.
- `TargetsStandOnTheMarkedDistances`: seis blancos a ±1 m de cada marca de 50, 100, 150 y 200 m; los reclutas en la línea de tiro.
- `DeclaredHeightsAgreeWithWhatTheCoreReads`:
  - El muro supera la altura de un soldado de pie y corta la vista.
  - El parapeto queda entre los ojos de un soldado tumbado (0,42 m) y los de uno agachado (1,08 m); deja ver y da cobertura.
  - La ventana mide 1,2 m entre dos muros, con el alféizar bajo los ojos de un soldado agachado y el dintel sobre los de uno de pie. Se ve a través de ella, pero no del muro de al lado, y no es ruta.
  - La puerta mide 3 m. Su paso de 2,2 m coincide con `art/casas/medidas.json`, y la ruta cruza la casa.
  - La rampa sube 1,5 m. El suelo de la galería y de la zona de referencia está a 0 m.
- `ThePlayerVaultsTheStepTheParapetAndTheWindowButNotTheWall`: con Espacio se cruzan escalón, parapeto y ventana. El arco del franqueo, 1,1 m, supera cada altura. El muro no se cruza.
- `AHeadlessDrillRunsToTheEnd`: la práctica entera (30 min) termina sin interfaz. Los reclutas abaten blancos y los blancos no disparan.

```
dotnet test tests/Frente.Core.Tests -c Release
Correctas! - Con error:     0, Superado:   232, Omitido:     0, Total:   232, Duración: 16 s - Frente.Core.Tests.dll (net10.0)
(antes de L0-01: 226; +6)

dotnet build tests/Unity.CompileCheck -c Release
    0 Advertencia(s)
    0 Errores

dotnet run --project src/Frente.Headless -c Release -- game/Assets/StreamingAssets/Scenarios/campo_de_pruebas.scenario 1 2
semilla;ganador;segundos;motivo;bajas;disparos;acierto%;...
1;1;1800;fin del tiempo;816;11273;29;0;0;9;0;0;0;911;0;0;0;0;6118503543660853411
2;1;1800;fin del tiempo;830;12162;29;0;0;8;0;0;0;909;0;0;0;0;-446512643022947979

dotnet run --project src/Frente.Headless -c Release -- 10 48 3   (igual que en 5a487a6)
48;1;471;sin combatientes ni refuerzos;104
49;1;506;sin combatientes ni refuerzos;100
50;0;482;sin combatientes ni refuerzos;96
dotnet run --project src/Frente.Headless -c Release -- 32 11 2   (igual que en 5a487a6)
11;0;567;sin combatientes ni refuerzos;372
12;0;592;sin combatientes ni refuerzos;360
```

No se ha tocado Python, así que no se ha ejecutado `py -m unittest discover -s tests/benchmarks`. Blender tampoco hacía falta: las piezas son primitivas.

## Cómo llegar al mapa en Unity

1. Abre en Unity Hub la carpeta **`C:\Users\<usuario>\Documents\Frente1936-l0-mapa-plano\game`**, o la candidata que reúna esta rama. Espera a que importe y comprueba que la consola no da errores.
2. Pulsa Play. En el menú principal, entra en **Campo de entrenamiento**.
3. Pulsa **«Campo de pruebas plano (L0)»**, el tercer botón. Apareces en la línea de tiro (x 80), con la galería al este y la pista detrás, al oeste.
4. Pulsa **F** (Observar la batalla; mira la tecla en Ajustes si la cambiaste) para pasar a la cámara libre. Después:
   - **F6 Pista:** la pista desde arriba, mirando al oeste. Se ven el muro, el parapeto, el escalón, la ventana, la casa y la rampa.
   - **F7 Galería:** a la altura de los ojos en la línea de tiro, mirando a los blancos y las marcas.
   - **F8 Ventana:** delante de la ventana, a la altura de los ojos de un soldado de pie. El hueco va de 0,9 a 2,1 m.
   - **F10 Referencia:** el cuadro de cal de 6 × 6 m donde se coloca el soldado de referencia.
   Hay dos cámaras más, Puerta y Rampa, pero las teclas solo llegan a las cuatro primeras.
5. Vuelve a tu soldado con la misma tecla.

## Qué hay que mirar en Play

- Las piezas a su altura: el muro tapa a un soldado de pie, el parapeto llega a la cintura y el escalón a la rodilla. Las franjas del muro deben quedar a 1 y 2 m.
- Con Espacio se cruzan el escalón, el parapeto y la ventana, y no se cruza el muro. Cruza también la casa de puerta a puerta.
- Sube la rampa andando y comprueba que el soldado no flota ni se hunde. Con la meseta, todo el suelo pasa a ser malla de relieve.
- Las marcas de cal deben quedar bajo los blancos, sin parpadeo de profundidad.
- El `TrainingCoach` también sale aquí porque el modo es el de entrenamiento. Decide si molesta.

## Pendiente o por decidir

- **Visual:** nada se ha visto en Unity.
- **Sin blancos a 25 m.** El núcleo coloca los blancos cada 50 m (`Simulation.Spawn`). La de 25 m es solo una marca. Para tener blancos ahí habría que cambiar el núcleo.
- **Alturas sin colisión vertical.** El núcleo es 2D: el escalón no se pisa, se franquea, y las alturas de `FlatRange` solo las dibuja Unity. Las pruebas comprueban que encajan con las reglas del núcleo, no una colisión 3D.
- **Error previo, sin tocar:** `SolidDressingAt(cx, cy)` (`BattlefieldView.cs`) compara la esquina del ropaje con el centro del obstáculo. Casi nunca coincide, así que el cuerpo de un ropaje sólido puede dibujarse dos veces. Las piezas de L0 lo evitan con `DrawnByFlatRange`.
