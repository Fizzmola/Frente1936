# Revisión 8: casco compacto y relieve de Pueblo de la Vega

Fecha: 18-12-2026. Rama: `fix/revision-jugable-pueblo`.

## Motivo y alcance

Se incorpora la crítica de la planta anterior: elevarla y amueblarla no bastaba para que pareciera un pueblo. Este bloque reordena el tramo principal alrededor de **fachadas que definen calles y una Plaza**, manzanas irregulares, patios de labor y campos detrás.

No se sustituye Arén ni se descarga contenido. Se reutilizan los recursos ya registrados en `ASSET_LICENSES.md`, con **0 € de desembolso adicional**. La fuente estructural consultada es la [página municipal del Pueblo Viejo de Belchite](https://belchite.es/que-ver/pueblo-viejo/), que describe la muralla formada por edificios adosados y el arco que enlaza el exterior con la plaza Goya. Es inspiración urbana, **no una reconstrucción de Belchite ni una fuente para afirmar que la planta coincide con un pueblo real**.

## Estructura implementada

- **Plaza delimitada por fachadas:** iglesia al norte, viviendas adosadas al este, ayuntamiento y vivienda al sur y fachada oeste continua. El Callejón de la Iglesia y las salidas de la Ronda conectan el recinto con las manzanas siguientes.
- **Era rural:** objetivo desplazado a `(47,72)`, junto al acceso oeste y fuera de la alineación Plaza–Huerta. Las viviendas y el pajar bordean un espacio abierto.
- **Relieve compartido:** `mesa 111 70 45 64 5.5`. Plaza e iglesia a 5,5 m; era y Huerta por debajo de 1 m. La misma rejilla alimenta visión, presentación, soldados, camiones y cámaras. La pendiente no es una muralla ni una colisión rectangular inventada.
- **Huerta baja:** objetivo en `(94,128)`, fuera del eje central y en el patio de labor. Bancales, cierres y cobertura están en esa misma zona; los surcos siguen el relieve.
- **Dos accesos al objetivo:** Ronda central para camiones y peatones; Pasaje de la Labor con escalones visuales de 2,2 m y marcador `PedestrianOnly`. La casa de labor conserva las puertas sur `(90,114)` y este `(96,113)`.
- **Interiores con función:** iglesia accesible con portada sur y salida este, bancos laterales, pasillo central y altar; ayuntamiento con dos entradas y mostrador; casa de labor con mesa, banco, caja y farol, sin cerrar el paso.
- **Suelo y tejados:** malla por huella con altura en cada esquina para cimientos y muros; techo plano con vigas en las casas accesibles. No se alternan mallas sobre la cabeza al cruzar una puerta.
- **Presentación existente conservada:** pozo sobre su cobertura real, mercado Kenney, paleta y luz neutra, muros y vallas destructibles. Cámaras **F6 Calle**, **F7 General aérea**, **F8 Iglesia** y **F10 Patio**.

![Planta de la revisión 8](../img/vega_planta_revision8.png)

La imagen es una **composición editorial del escenario**, no una captura de Unity. Incluye nombres, cotas, objetivos, ruta para camiones y atajo peatonal. Se regenera sin dependencias externas con:

```powershell
py -3 tools/plano_vega.py game/Assets/StreamingAssets/Scenarios/pueblo_de_la_vega.scenario docs/img/vega_planta_revision8.png
```

## Pruebas ejecutadas

- `dotnet test tests/Frente.Core.Tests --no-restore` → **152 superadas, 0 fallidas**. Las siete pruebas de `VegaRouteTests` comprueban conexiones entrada–Plaza–patio–Huerta, puertas reales, pozo como cobertura baja, relieve, visión, metadatos y ambos camiones. La revisión de Arén confirma que sus tres pasos permanecen: el ferroviario y la pasarela siguen siendo solo peatonales.
- `dotnet build tests/Unity.CompileCheck --no-restore` → **0 errores, 0 avisos** contra firmas mínimas. No es una ejecución de Unity.
- `dotnet run -c Release --project src/Frente.Headless -- game/Assets/StreamingAssets/Scenarios/pueblo_de_la_vega.scenario 57 6` → **6 batallas completas, 6–0 para el bando 0**. Resultados redondeados de atasco: **12, 17, 15, 12, 13 y 9 %**. Camiones: **1,33 viajes completos y 0,67 regresos** por partida; **1,82 s por bot y minuto dentro de casas** (frente a 0,83 en la muestra de 12 de la revisión 7).
- La comparación directa de atasco usa métricas de la nueva disposición: **13,0 % de media porcentual frente a 7,25 %** en las semillas 57–62 de la revisión 7. El aumento de uso de interiores no demuestra una mejora de navegación ni de equilibrio. **6–0 no es un resultado equilibrado y requiere revisión, no celebración.**

Durante el trabajo se detectó y se retiró una regresión de `Scenario.CreateWorld` que habría eliminado las pasarelas peatonales de Arén al añadir `steps`. La batería final conserva Arén y sus puentes. Las expectativas de visión se comprobaron con un perfil real de meseta, no con una suposición de que toda loma bloquea toda línea de ojos.

## Pendiente en Unity y en navegación

**No se ha ejecutado Unity por el flujo del proyecto (ADR 0005).** No hay capturas de Play ni se afirma que el aspecto esté aprobado. El plano no sustituye una revisión de fachadas, interiores o control en primera persona.

1. Abrir `game/` en Unity 6000.3.23f1 y jugar **Pueblo de la Vega → Conquista 32 contra 32**.
2. **F7 General:** comprobar que las fachadas forman manzanas y una Plaza reconocible, que la Huerta está detrás y que las casas no flotan. **F6 Calle:** recorrer la Ronda desde la era hasta la Plaza y bajar a la Huerta.
3. **F8 Iglesia:** entrar por `(106,61)`, pasar por el pasillo central y salir por `(115,54)`. Comprobar altar, bancos, techos y ausencia de portales falsos.
4. **Ayuntamiento y casa de labor:** recorrer sus dos puertas y revisar mobiliario, pendiente de suelo y techo. **F10 Patio:** bajar por los escalones y llegar al objetivo `(94,128)`.
5. **Camión:** desde la base republicana, recorrer la calle hasta la Plaza y continuar por la Ronda hasta `(94,128)`. Repetir con el nacional. No intentar el Pasaje de la Labor con el vehículo.
6. **Navegación:** revisar especialmente los nuevos puntos de atasco y el equilibrio de la muestra 6–0. El bloque no cierra esa mejora; requiere una medida dirigida con semillas comparables antes de otra ampliación.
7. Guardar capturas reales antes/después si están disponibles. Build de Windows, benchmark y F01-001 siguen pendientes.

## Cambios principales

- `pueblo_de_la_vega.scenario`: manzanas agrupadas, relieve, objetivos, puertas y pasos.
- `Scenario.cs`: `steps` como acabado de paso peatonal, conservando las pasarelas de Arén.
- `BattlefieldView.cs`, `.Vega.cs`, `.Scenario.cs`, `.Breakables.cs` y `Shapes.cs`: apoyo de huellas, interiores diferenciados, techos planos y atrezo sobre pendiente.
- `tools/plano_vega.py` y `docs/img/vega_planta_revision8.png`: planta editorial reproducible.
- `VegaRouteTests.cs` y `TerrainTests.cs`: rutas, relieve, interiores y conservación de Arén.
