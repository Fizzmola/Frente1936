# Arén: calidad gráfica y rendimiento (en curso)

Rama `task/aren-calidad-rendimiento`, sobre `bbb81f7`. Estado: **WIP**, 23-12-2026.

## Encargo

Convertir Arén (Real y 1936) en el mapa principal y de más calidad: ambientación bélica cinematográfica con identidad propia y 60 FPS estables a 1440p en 32 contra 32. Sin eliminar edificios ni reducir el mapa, sin inventar edificios, conservando huellas y alturas. No tocar otros mapas, modos, multijugador ni blindados. No repetir las 261 pruebas anteriores: solo pruebas dirigidas. Compilar una vez al final. No integrar en `main` ni `develop`.

## Hecho

- **Soldados:** solo se actualizan los clips en uso, las piezas ocultas se apagan, los lejanos (más de 45 m) no recalculan el agarre y su sombra se corta según la calidad (25/40/60/90 m).
- **Medición** (`FrameBenchmark.cs`): recorrido repetible por los sectores (`-view tour`), `-calidad`, `-sombras`, `-apagar`, `-capturas`; CSV por fotograma y resumen `.txt` con lo que limita.
- `benchmarks/analyze.py` lee el CSV nuevo y el antiguo.
- `tools/medir/medir.sh`: mide el C# actual sobre una copia de una build de Windows, sin abrir el editor. Recién escrito, **sin validar**.

## Mediciones

`aren_real`, recorrido, 64 combatientes, 2560 × 1440, calidad Muy alta, semilla 7, RTX 4080 SUPER y Ryzen 9 7900X3D. Build del usuario con solo el C# sustituido.

| Prueba | FPS | 1 % peor | Hilo principal | p99 | Llamadas | Triángulos |
|---|---|---|---|---|---|---|
| Antes (12 + 50 s) | 120 | 52 | 8,16 ms | 14,8 ms | 3.771 | 3,57 M |
| Antes (5 + 16 s) | 116 | 42 | 8,42 ms | 18,0 ms | 3.785 | 3,56 M |
| **Soldados optimizados (5 + 16 s)** | **160** | **51** | 6,05 ms | 12,6 ms | 3.243 | 3,23 M |
| Antes, sin soldados | 263 | 94 | 3,62 ms | 6,7 ms | 2.269 | 3,26 M |
| Antes, sin plantas | 170 | 56 | 5,79 ms | 12,5 ms | 3.175 | 2,11 M |
| Antes, sin sombras | 123 | 43 | 7,95 ms | 16,3 ms | 3.420 | 2,84 M |

- Limita el **hilo principal**, no la gráfica. Una sola medida tras el cambio.
- El 1 % peor **no ha mejorado de forma clara**: los pasos de simulación llegan a unos 21 ms (p99 de 12 a 18 ms).
- Unos 890 MB de memoria de C#, sin causa confirmada. Peor punto: «Vista general» (116 FPS, 5,4 M triángulos).
- Sin tiempos de gráfica: la build no lleva `enableFrameTimingStats`.

## Comprobado y sin comprobar

- `dotnet build tests/Unity.CompileCheck`: 0 errores y 0 avisos. `py -3 -m unittest tests.benchmarks.test_benchmarks`: 8 correctas.
- **Sin compilar en Unity ni revisar a la vista** los soldados lejanos tras el cambio. `tools/visor` sin comprobar con los guiones nuevos.

## Siguiente, por orden

1. **Vegetación** (`BattlefieldView.PuebloCampo.cs`): árboles lejanos en mallas por celda e instancias solo cerca; hierba en una malla por celda de 8 m; siembra con presupuesto de tiempo; `EnCasa` con filtro previo por caja. Hay unos 41.500 árboles y unas 600 llamadas de hierba.
2. **Memoria:** soltar listas de construcción al acabar `FinishBuild` y medir qué baja.
3. **Muebles interiores** en capa propia con corte a unos 45–60 m, y detalle de edificios según calidad.
4. **Picos de simulación** y tirones por carga de recursos; partículas y efectos.
5. **Aspecto** (`LuzPueblo`, `Luz.cginc`, `Muro`, `Terreno`, `Planta`, `Cielo`, `Camara`): adoquín quemado al sol, muros oscuros y uniformes, contraventanas y cielo saturados, campos planos, árboles lejanos repetidos; transición calle-tierra-hierba y contacto edificio-suelo.
6. **Niveles Bajo/Medio/Alto/Ultra** con diferencias reales (`Prefs.Preset` solo cambia `Quality` por ahora) y controles de sombras, vegetación, distancia de detalle y efectos en `SettingsPanel`.
7. **Diagnóstico:** que `BuildTool` active `PlayerSettings.enableFrameTimingStats`; casos de Arén en `benchmarks/spec.json`.
8. **Cierre:** medir `aren_real` y `aren_1936`, compilar una vez en Unity y entregar cambios, problemas corregidos, mejoras visuales, antes/después, instrucciones, rama y limitaciones.

## Retomar en otro PC

`git fetch`, `git switch task/aren-calidad-rendimiento` y seguir por el punto 1. En el primer PC quedan sin subir los ajustes y `.meta` que genera Unity: no hacen falta para continuar, Unity los vuelve a crear.
