# Revisión 6: Arén, planta compartida, agua y relieve

Fecha: 18-12-2026. Rama: `fix/revision-jugable-pueblo`.

## Relación con el documento recibido

El documento `Frente1936_Mapa_y_Contexto.docx` contiene una **propuesta conceptual** llamada **Pueblo de la Vega V2** (600 × 600 m, 32 contra 32, tres sectores). No demuestra que sus cifras estén implementadas. Arén es otra planta, ya iniciada en el repositorio (360 × 260 m, cinco sectores), y no sustituye el Pueblo de la Vega existente. Arén es un diseño provisional, no una reconstrucción histórica documentada ni una aplicación literal del concepto de la imagen.

La planta tiene **76 cuerpos de edificio**, de los cuales **37 son casas accesibles**. La ficha usa esas cifras, no la propuesta anterior de «más de 70 / 40».

## Implementado

- `include` anidado con rutas relativas seguras, rechazo de ciclos, salidas de carpeta y archivos ausentes. Las plantas se validan junto al escenario raíz y se expanden al guardar.
- `map`, `about` y `feature` para agrupar escenarios y mostrar la ficha de mapas en el menú.
- Mesetas con una rejilla de altura compartida por visión, terreno, edificios, soldados, camiones y cámaras. Las lomas pueden ocultar la línea de visión.
- Agua que bloquea el paso y no da visión ni cobertura. Los puentes recortan solo su franja, sin modificar los datos originales.
- Pasarela y puente ferroviario transitables a pie, pero no para camiones, tanto en la rejilla como en colisión. El puente de piedra admite camiones.
- Presentación procedural del río, puentes, vías, tren, cultivos y acabados sólidos. Los edificios no se dibujan dos veces con su acabado.
- Consola y menú resuelven las plantas desde la carpeta del escenario. El formato de escenarios y guardados se documenta en `SCENARIOS.md`.

## Verificación ejecutada en el PC

- `dotnet test tests/Frente.Core.Tests --no-restore`: **145 superadas, 0 fallidas**. Incluye seis pruebas nuevas de plantas, agua, puentes, relieve, serialización y acceso de camiones.
- `dotnet build tests/Unity.CompileCheck --no-restore`: **0 errores y 0 avisos** (firmas mínimas; no es una ejecución de Unity).
- `dotnet run -c Release --project src/Frente.Headless -- game/Assets/StreamingAssets/Scenarios/aren.scenario 1 8`: **ocho batallas completas**, 3 victorias del bando 0 y 5 del bando 1. Promedio de 1,50 viajes completos y 1,50 regresos de camión por partida. Es una muestra corta, no una medida de equilibrio ni de rendimiento.

## Pendiente en Unity (no probado)

Abrir `game/` en Unity 6000.3.23f1, elegir **Mapas → Arén → Jugar en este mapa**, en Conquista y como espectador:

1. **F6 Estación, F7 Casco, F8 Puente y F10 Fábrica.** Confirmar que las cámaras usan la altura del suelo, los edificios no flotan ni están enterrados y los rótulos son legibles.
2. En el puente, observar el río y sus tres plataformas. A pie, cruzar cada una; intentar vadear fuera de ellas y comprobar que no se puede. Conducir solo el puente de piedra; los otros dos no admiten camiones.
3. Comparar el casco y la ermita desde una loma y desde el nivel bajo. Comprobar que una loma corta realmente la vista y que el soldado y el camión siguen la pendiente.
4. Entrar en la estación y en la ermita. Confirmar interiores, tejados, suelo y ausencia de edificios duplicados.
5. Revisar FPS/TPS, interiores, raíles y rendimiento en una batalla completa. La compilación no demuestra ninguno de estos puntos.

La revisión visual y sonora, la build de Windows y el benchmark siguen pendientes, igual que en F01-001.
