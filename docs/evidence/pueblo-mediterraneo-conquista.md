# Pueblo Mediterráneo · segundo trazado de Conquista

**Entrada:** JUGAR en Alfa 0.5.0. El mapa también aparece en Partida personalizada. [Planta del núcleo](../img/pueblo_mediterraneo_planta.png).

| Sector | Coordenadas | Recorrido |
|---|---|---|
| Molino | (108, 27) | Camino norte, caseríos de la era y salida a la Plaza por dos senderos |
| Plaza | (108, 58) | Calle central, pozo y capilla, con callejones a ambos lados |
| Huertas | (108, 98) | Acceso sur, bancales bajos y dos almacenes por los que se puede atravesar |

Las tres banderas quedan equidistantes de las líneas de aparición oeste y este. Se comprueba que las 64 plazas son distintas, están fuera de las zonas de captura, quedan inicialmente fuera del alcance de disparo rival y tienen camino a cada bandera. Las diez casas de labor tienen dos puertas y un recorrido probado entre ellas.

El casco CC0 se desplazó hacia el centro, con el molino al norte, más caseríos junto a los accesos y olivos con huella de colisión. Se quitaron los paños del antiguo muelle. Las 66 huellas del modelo exportado se cotejaron con el escenario. Se añadió relieve a los accesos y se cambió la capa de tierra y las parcelas. Las partidas guardadas con el trazado anterior usan sus propias huellas para el dibujo provisional. [Origen y licencia](../ASSET_LICENSES.md#pueblo-mediterraneo--casco-de-cal-plaza-y-molino).

## Resultados en el núcleo

Reservas iguales de 160 por bando. Las primeras capturas promedian entre 39 y 53 segundos.

| Semillas | Republicanos | Nacionales | Terminadas |
|---|---:|---:|---:|
| 57–80 | 10 | 14 | 24/24 |
| 81–104 | 13 | 11 | 24/24 |
| **Total** | **23** | **25** | **48/48** |

| Sector | Partidas con al menos una captura de cada bando |
|---|---:|
| Molino | 33/48 |
| Plaza | 32/48 |
| Huertas | 41/48 |

```powershell
dotnet run --project src/Frente.Headless -c Release -- game/Assets/StreamingAssets/Scenarios/pueblo_mediterraneo.scenario 57 48
dotnet test tests/Frente.Core.Tests
dotnet build tests/Unity.CompileCheck
```

La malla de 291.972 triángulos usa 12 grupos de material. Se verificaron los índices, las coordenadas y la orientación de las superficies horizontales. La compilación de firmas de Unity dio 0 errores y 0 avisos. Quedan por validar el aspecto, el rendimiento y el recorrido a pie en el editor. En cámara libre, F6 muestra la Plaza, F7 la vista general, F8 el Molino y F10 las Huertas.

## Revisión de presentación

Se localizaron 2.148 muestras enterradas de 51.488 en los caminos, con una profundidad máxima de 0,258 m. Ahora cada cinta sigue los triángulos visibles del terreno. Se comprobó la interpolación de las cintas corregidas en 251.750 muestras, sin puntos enterrados. Los postes siguen la cota local y se omiten al coincidir con una colisión. La tela se orienta en diagonal para verse desde ambos accesos y la vista de mapas usa círculos de captura.
