# Pueblo Mediterráneo · Conquista 32 contra 32

**Entrada:** JUGAR en Alfa 0.5.0. El mapa también aparece en Partida personalizada. [Planta del núcleo](../img/pueblo_mediterraneo_planta.png).

La plaza central está en (108, 75). La Era (65, 74) y los Corrales (151, 74) quedan a la misma distancia del centro. Las bases se sitúan en x=10 y x=206. Los 64 puestos están fuera de las zonas de captura, en suelo libre y a más de 185 m de los puestos rivales. Se puede llegar a cada bandera desde cada puesto. Hay un camino central y dos flanqueos, por el norte (y≈52) y por el sur (y≈98).

Se reutilizan los edificios, los adoquines, la capilla y el molino de la escena CC0. El casco conserva la capilla en el eje y repite en espejo las huellas de los dos accesos. Las fachadas importadas son macizas. Las cuatro casas de labor hechas para el escenario tienen dos puertas y se pueden atravesar. [Origen y licencia](../ASSET_LICENSES.md#pueblo-mediterraneo--casco-de-cal-plaza-y-molino).

## Equilibrio

En las primeras 24 simulaciones el casco original dio 10–14 para Republicanos y Nacionales. Al reflejar las huellas, la ventaja cambió de lado y el resultado fue 22–2. Se reflejaron los accesos del casco en la versión jugable y se ajustó la reserva a 160–176 tras probar 160, 168, 176, 184 y 192 para el segundo bando. Con 160–160 y el casco simétrico, el primer bando ganó 19 de 24.

| Semillas | Republicanos | Nacionales | Terminadas |
|---|---:|---:|---:|
| 57–80 | 11 | 13 | 24/24 |
| 81–104 | 11 | 13 | 24/24 |

```powershell
dotnet run --project src/Frente.Headless -c Release -- game/Assets/StreamingAssets/Scenarios/pueblo_mediterraneo.scenario 57 48
dotnet test tests/Frente.Core.Tests
dotnet build tests/Unity.CompileCheck
```

La malla exportada contiene 207.908 triángulos en 12 grupos de material. Se verificaron los índices, las coordenadas y la orientación de las superficies horizontales. La compilación de firmas de Unity dio 0 errores y 0 avisos. Quedan por validar el aspecto, el rendimiento y el recorrido a pie en el editor. En cámara libre, F6 muestra la Plaza, F7 la planta desde el norte, F8 el Molino y F10 la Capilla.
