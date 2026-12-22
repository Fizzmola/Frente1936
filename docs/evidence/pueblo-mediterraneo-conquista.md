# Pueblo Mediterráneo · carretera, mercado y acequia

**Entrada:** JUGAR en Alfa 0.5.0, Conquista 32 contra 32. [Planta del núcleo](../img/pueblo_mediterraneo_planta.png).

| Sector | Coordenadas | Recorrido |
|---|---|---|
| Molino | (103, 28) | Camino de carros desde la carretera, explanada del molino y dos senderos hacia el pueblo |
| Plaza | (108, 58) | Carretera de oeste a este, mercado junto al pozo y capilla al fondo |
| Huertas | (113, 99) | Camino de servicio al sur, bancales y almacenes. Tres puentes peatonales cruzan la acequia hacia el pueblo |

Las rutas norte y sur salen de la carretera y vuelven a ella. Los almacenes de la salida sur de la Plaza tienen recorridos marcados por dentro y puertas hacia el camino y hacia el patio. Las diez casas transitables conservan dos salidas practicables. Los obstáculos del mercado y el molino proceden de las huellas de las mallas. [Escena original y licencia](../ASSET_LICENSES.md#pueblo-mediterraneo--casco-de-cal-plaza-y-molino).

Se añadieron 63 colocaciones de 18 modelos de Kayque Rotondo. Seis fachadas y dos tapias reemplazan piezas del trazado, sobre las mismas huellas. Los caminos, puentes y puntos de aparición conservan su geometría de juego. El paisaje exterior se completa con casas, graneros, árboles y rocas. [Origen y licencia del paisaje](../ASSET_LICENSES.md#paisaje-rural-kayque-rotondo--caminos-y-parcelas-de-pueblo-mediterráneo).

El mapa táctico, el despliegue y la vista de mapas muestran los caminos, el cauce y las zonas circulares de captura. Se verificaron los tres puentes a pie, el bloqueo en el cauce entre ellos y el camino desde cada uno de los 64 puntos de aparición hasta cada bandera. Los dos equipos quedan inicialmente fuera del alcance de tiro del rival. Se comprobaron 265.725 muestras de las cintas de camino sin puntos enterrados.

## Resultados en el núcleo

Las 48 partidas terminaron con 160 refuerzos por bando.

| Semillas | Republicanos | Nacionales | Terminadas |
|---|---:|---:|---:|
| 57–80 | 12 | 12 | 24/24 |
| 81–104 | 11 | 13 | 24/24 |
| **Total** | **23** | **25** | **48/48** |

```powershell
dotnet run --project src/Frente.Headless -c Release -- game/Assets/StreamingAssets/Scenarios/pueblo_mediterraneo.scenario 57 48
dotnet test tests/Frente.Core.Tests
dotnet build tests/Unity.CompileCheck
```

La compilación de firmas de Unity dio 0 errores y 0 avisos. El aspecto, el rendimiento y el recorrido a pie en Unity siguen pendientes. En cámara libre, F6 muestra la Plaza, F7 la vista general, F8 el Molino y F10 las Huertas.
