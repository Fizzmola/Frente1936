# P3 · Casas de La Vega (rama `task/P3-casas-vega`, desde `d45392d`)

Fecha: 22-12-2026. Copia `C:\Users\<usuario>\Documents\Frente1936-p3-casas`. Un commit local por paso. Sin push, sin integrar en develop. Coste: **0 €**. No se ha descargado ni instalado nada. **Ningún agente ha abierto Unity** (ADR 0005). Las pruebas de .NET, la compilación contra firmas mínimas, la simulación sin interfaz y Blender sin interfaz no validan nada en Unity.

## Commits

| Commit | Paso | Detalle |
|---|---|---|
| `4a45508` | P3-09 · revisión de una casa existente | [p3-09-casa-era-sur.md](p3-09-casa-era-sur.md) |
| `e057b90` | P3-01 y P3-02 · casa aragonesa, módulos, pajar y fuente | [RECURSOS.md](RECURSOS.md) |
| `a45cddf` | P3-03 · entrada e interior, comprobados contra el núcleo | [p3-03-entrada-interior.md](p3-03-entrada-interior.md) |
| `76b25f4` | P3-04 y P3-05 · tramo de calle con la fuente como referencia | [p3-04-05-tramo-calle.md](p3-04-05-tramo-calle.md) |
| `589fe75` | P4-09 · revisión del recorrido despliegue → Era → Plaza, sin cambios | [p4-09-recorrido-era-plaza.md](p4-09-recorrido-era-plaza.md) |
| este | Este resumen | |

## Hecho

- **P3-09.** Una auditoría de las 31 puertas de la Vega reprodujo un problema: la puerta este de la casa de la era sur (58, 84) daba a un talud de 1,85 m en 2 m contra la terraza de la casa vecina. La puerta pasa al muro sur (umbral de 0,33 m). Prueba nueva `EveryDoorHasALevelReachableThreshold`: falla con el escenario anterior y pasa con el nuevo. En 64 semillas, la Conquista pasa de 32–32 a 38–26 (p ≈ 0,17, no significativo).
- **P3-01/02.** `tools/blender/casa_aragonesa.py` genera en Blender 5.3.1 una biblioteca de 11 módulos y monta con ellos la casa de labor (10 × 8 m, dos plantas y falsa, tejado a dos aguas), un pajar (8 × 8 m, tejado a un agua) y una fuente de pilar. Diseño propio. Las texturas son CC0 y ya estaban en el repositorio; sus licencias y SHA-256 están comprobados en `RECURSOS.md`.
- **P3-03.** La casa tiene una portada de medio punto de 3 m, un zaguán pasante, la puerta del corral, una escalera maciza y un hogar con cadiera (cobertura baja). El script lanza 348 rayos contra la malla: **0 discrepancias** con los muros del núcleo y 3,08 / 2,50 m de altura libre en las puertas. Cinco pruebas de .NET leen esas medidas.
- **P3-04/05.** Un escenario aparte, `tramo_casa_aragonesa.scenario`: pajar, casa y pajar a una calle recta que remata en la fuente. La Vega no cambia: sus huellas con las semillas 57–62 son idénticas. En Unity, los ropajes `aragonesa`, `pajar` y `fuente` colocan los FBX.
- **P4-09.** Del despliegue a la Era los caminos son directos y llanos, y no hay atascos en ese tramo. Los únicos problemas reproducibles son los taludes de terraza en la subida a la Plaza, de 34–37°. Ensanchar la transición los empeora, así que no se cambia nada: quedan para el pueblo definitivo.

## Archivos generados

| Qué | Ruta |
|---|---|
| Script de Blender | `tools/blender/casa_aragonesa.py` |
| `.blend` (módulos, piezas y tramo) | `art/casas/casa_aragonesa.blend` |
| Medidas para las pruebas | `art/casas/medidas.json` |
| FBX | `game/Assets/Resources/CasaAragonesa/CasaAragonesa.fbx`, `PajarAragones.fbx`, `FuenteAragonesa.fbx` |
| Renders (Blender, no Unity) | `docs/evidence/p3-casas/render_casa.png`, `render_interior.png`, `render_tramo.png`, `render_tramo_aereo.png` |
| Planta del tramo (desde los datos) | `docs/evidence/p3-casas/plano_tramo.png` |
| Escenario del tramo | `game/Assets/StreamingAssets/Scenarios/tramo_casa_aragonesa.scenario` |
| Código de Unity | `game/Assets/Scripts/BattlefieldView.Aragonesa.cs` (+ ganchos en `BattlefieldView.cs` y `BattlefieldView.Scenario.cs`) |

Para regenerar todo: `C:\Users\<usuario>\Herramientas\blender-5.3.1-windows-x64\blender.exe -b --factory-startup -P tools/blender/casa_aragonesa.py`. Tarda unos 6 s. Con `-- --sin-render` no rehace los PNG. El FBX va sin metadatos ni fecha. Ningún archivo generado guarda la carpeta del usuario.

## Salida real de las comprobaciones (en `589fe75`)

```
dotnet test tests/Frente.Core.Tests
Correctas! - Con error: 0, Superado: 212, Omitido: 0, Total: 212, Duración: 57 s - Frente.Core.Tests.dll (net10.0)

dotnet build tests/Unity.CompileCheck
    0 Advertencia(s)
    0 Errores
```

En `d45392d` eran 203. Las 9 nuevas: `EveryDoorHasALevelReachableThreshold`, 5 de `AragoneseHouseTests` y 3 de `AragoneseStreetTests`.

`Frente.Headless`, victorias bando 0–bando 1:

| | `d45392d` | Esta rama |
|---|---|---|
| Vega Conquista, semillas 57–120 | 32–32 | 38–26 |
| Vega Ofensiva, semillas 57–80 | 20–4 | 21–3 |
| Tramo aragonés, semillas 57–80 | — | 7–17 (banco de presentación, no mapa equilibrado) |

Todas las partidas terminan con motivo.

## Pendiente

- **Todo lo visual, en Unity:** orientación y escala del FBX, materiales, sombras, el talud que sigue junto a la escuela (72, 16) y la subida Era → Plaza.
- **El FBX puede salir girado 180°.** Se arregla en el escenario sin tocar código: añade `180` al final de las líneas `dress`. Si sale reflejado, hay que corregir el script.
- **Taludes de terraza del pueblo** (escuela, subida a la Plaza, casa (64, 98)): necesitan revisar el asentamiento de las casas de ladera. Fase del pueblo definitivo.
- **Fuentes históricas:** los rasgos aragoneses de la casa están sin contrastar con ninguna fuente del repositorio. Tratarlos como aproximación plausible.
- El tramo favorece al bando este (7–17).

## Qué mirar en Unity

Abre **`C:\Users\<usuario>\Documents\Frente1936-p3-casas\game`** en Unity 6000.3.23f1 (o la candidata que reúna las ramas, si existe). Deja que importe los tres FBX y comprueba que Console no da errores. Desactiva **Gizmos**.

**Tramo de la casa:** Partida personalizada → Conquista → mapa **«Tramo de calle aragonesa (P3)»**.

1. **F6 Calle:** la calle recta con la casa a la izquierda y la fuente de pilar al fondo del eje.
2. **F10 Portada:** fachada encalada con zócalo y esquinas de piedra, portada de medio punto, rejas abajo, balcón en el centro, ventanucos de la falsa y alero de canecillos. La portada debe mirar a la calle. Si mira al corral, añade `180` a las líneas `dress`.
3. **F8 Zaguán:** dentro de la casa, mirando a la calle. Vigas por encima de la cabeza, escalera a la derecha, cadiera y hogar a la izquierda. Cruza a pie de la portada a la puerta del corral sin chocar con nada visible. Comprueba que no atraviesas la escalera ni la cadiera y que la cámara en tercera persona no se mete en las vigas.
4. **F7 General:** los pajares con tejado a un agua a los lados de la casa, sin piezas flotando ni hundidas.

**Vega, P3-09:** en la Conquista de la Vega, rodea la casa de la era sur (58, 84). La segunda puerta está ahora en el muro sur, frente al patio, y el muro este es ciego.
