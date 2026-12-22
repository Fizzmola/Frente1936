# P3-06 a P3-08 · Utilería y casas (rama `task/P3-06-08-utileria-casas`, desde `5a487a6`)

Fecha: 22-12-2026. Copia `C:\Users\<usuario>\Documents\Frente1936-p3-utileria`. Un commit local por cambio. Sin push, sin integrar en develop. Coste: **0 €**. No se ha descargado ni instalado nada. **Ningún agente ha abierto Unity** (ADR 0005). Las pruebas de .NET, la compilación contra firmas mínimas, la simulación sin interfaz y Blender sin interfaz no validan nada en Unity.

Los identificadores P3-06, P3-07 y P3-08 no están en `docs/BACKLOG.json`; la especificación vino en el encargo de la sesión.

## Commits

| Commit | Paso |
|---|---|
| `3ecc532` | P3-06 · utilería low-poly con cobertura según su altura |
| `84fe570` | P3-07 · variantes de casa con los mismos módulos |
| `5768222` | P3-07 · casa de esquina con fachada propia y hojas de puerta abatidas contra el muro |
| `b48634f` | P3-08 · tramo con las variantes y la utilería |
| este | Este resumen |

## Hecho

- **P3-06 · utilería.** `tools/blender/utileria_aragonesa.py` genera seis piezas originales: carro, barriles, sacos, abrevadero, leñera y tinajas (84 a 996 triángulos). Importa `casa_aragonesa.py` y reutiliza su geometría, sus materiales, su exportación y `mod_tejado_un_agua`; no copia nada. La cobertura sale de la altura real de la malla, con una regla tomada de los cuerpos del núcleo:
  - **baja** (`cover`) de 0,70 m (el pilón de la fuente de P3) a 1,52 m (10 cm bajo los ojos de pie): protege al agachado y deja ver por encima al que está de pie. Carro 1,40, tinajas 1,13, barriles 0,955, sacos 0,889, abrevadero 0,70.
  - **alta** (`wall`) desde 1,80 m (el cuerpo de pie): tapa la vista. Leñera, 2,208.
  - Descartados con motivo: el banco de madera (no protege y el núcleo no tiene un obstáculo que corte el paso sin dar cobertura) y el poyo de 0,5 m (bajo el mínimo). Anotado en `medidas.json`.
  `Scenario.SolidDress` admite los seis tipos y `BattlefieldView.Aragonesa.cs` coloca cada FBX sobre su cuerpo.
- **P3-07 · variantes.** `casa_aragonesa.py` monta dos casas solo con su biblioteca de módulos y uno nuevo compartido, `mod_forjado`. Un decorador anota qué módulos usa cada pieza (`modules` y `module_library` en `art/casas/medidas.json`); la prueba exige que las variantes no usen nada fuera de la biblioteca.
  - **Casa baja con corral** (`casabaja`, 8 × 7 m): una planta y falsa, puerta a la calle y al corral; corral de 8 × 6 m con tapia de 2 m (muro alto) y portón de 3 m sin dintel.
  - **Casa de esquina** (`esquina`, 9 × 9 m): dos plantas y falsa, fachada asimétrica con la portada a un lado (`y1@3`), dos balcones y falsa ciega; puerta adintelada al callejón (`x1@4.5`) y medianera ciega.
  - Rayos contra cada malla por los muros del núcleo y las tapias: **0 discrepancias** en 498 y 366 muestras, recorridos de puerta a centro libres, alturas libres de 2,40 a 2,955 m. Una prueba negativa (puerta o tapia desplazadas en el JSON) da 27 a 51 discrepancias.
  - Las hojas abiertas a 90° tapaban el recorrido en diagonal de la portada de la esquina. Las variantes llevan ahora las hojas abatidas contra el muro (`hojas="pared"`). La casa de labor de P3 no cambia.
- **P3-08 · colocación.** Escenario aparte `game/Assets/StreamingAssets/Scenarios/tramo_utileria_aragonesa.scenario` («Tramo con utilería aragonesa (P3-08)», 96 × 48 m, Conquista 8 contra 8). Cuatro fachadas distintas a la calle (casa baja, pajar, casa de labor y casa de esquina), utilería en la acera sur y en la boca del callejón, leñera y tinajas en el corral, camino de atrás y callejón. No toca `pueblo_de_la_vega*.scenario`, `vega_layout.inc` ni `tramo_casa_aragonesa.scenario` (una prueba lo comprueba y la simulación del tramo de P3 da lo mismo que en su README).

## Archivos

| Qué | Ruta |
|---|---|
| Script de la utilería (y renders de P3-07 y P3-08) | `tools/blender/utileria_aragonesa.py` |
| `.blend` de la utilería | `art/utileria/utileria_aragonesa.blend` |
| Medidas de la utilería | `art/utileria/medidas.json` |
| FBX de la utilería | `game/Assets/Resources/UtileriaAragonesa/Carro.fbx`, `Barriles.fbx`, `Sacos.fbx`, `Abrevadero.fbx`, `Lenera.fbx`, `Tinajas.fbx` |
| Script de las casas (módulos y variantes) | `tools/blender/casa_aragonesa.py` |
| `.blend` de las casas (biblioteca, piezas y variantes) | `art/casas/casa_aragonesa.blend` |
| Medidas de las casas | `art/casas/medidas.json` |
| FBX de las variantes | `game/Assets/Resources/CasaAragonesa/CasaBajaAragonesa.fbx`, `CasaEsquinaAragonesa.fbx` |
| Renders (Blender, no Unity) | `docs/evidence/p3-utileria/render_utileria.png`, `render_variantes.png`, `render_variantes_corral.png`, `render_tramo_utileria.png`, `render_tramo_utileria_aereo.png`, `render_tramo_utileria_corral.png` |
| Planta del tramo (desde los datos) | `docs/evidence/p3-utileria/plano_tramo_utileria.png` |
| Escenario | `game/Assets/StreamingAssets/Scenarios/tramo_utileria_aragonesa.scenario` |
| Código | `src/Frente.Core/Scenario.cs` (8 tipos nuevos en `SolidDress`), `game/Assets/Scripts/BattlefieldView.Aragonesa.cs`, `BattlefieldView.Scenario.cs` (1 línea) |
| Pruebas | `tests/Frente.Core.Tests/AragonesePropTests.cs` (3), `AragoneseVariantTests.cs` (4), `AragoneseUtilityStreetTests.cs` (5) |
| Procedencia | [RECURSOS.md](RECURSOS.md) |

Para regenerar, desde la raíz:

```
C:\Users\<usuario>\Herramientas\blender-5.3.1-windows-x64\blender.exe -b --factory-startup -P tools/blender/casa_aragonesa.py -- --sin-render
C:\Users\<usuario>\Herramientas\blender-5.3.1-windows-x64\blender.exe -b --factory-startup -P tools/blender/utileria_aragonesa.py
py -I tools/plano_escenario.py game/Assets/StreamingAssets/Scenarios/tramo_utileria_aragonesa.scenario docs/evidence/p3-utileria/plano_tramo_utileria.png 8
```

La geometría y los JSON salen idénticos en cada ejecución. Los FBX y los `.blend` cambian algunos bytes (identificadores internos del exportador) aunque la geometría sea la misma, así que solo se han subido los que cambiaron de verdad: los tres FBX de P3 son los del commit `5a487a6`. Ningún archivo generado contiene la carpeta del usuario (comprobado con `grep`).

## Salida real de las comprobaciones (en `b48634f`)

```
dotnet test tests/Frente.Core.Tests -c Release
Correctas! - Con error:     0, Superado:   238, Omitido:     0, Total:   238, Duración: 16 s - Frente.Core.Tests.dll (net10.0)

dotnet test tests/Frente.Core.Tests -c Release --filter "FullyQualifiedName~Aragonese"
Correctas! - Con error:     0, Superado:    20, Omitido:     0, Total:    20, Duración: 63 ms - Frente.Core.Tests.dll (net10.0)

dotnet build tests/Unity.CompileCheck -c Release --no-incremental
    0 Advertencia(s)
    0 Errores
```

En `5a487a6` eran 226. Las 12 nuevas: 3 de `AragonesePropTests`, 4 de `AragoneseVariantTests` y 5 de `AragoneseUtilityStreetTests`.

Blender 5.3.1 (`--version`: «Blender 5.3.1, build date 2026-12-08»), extracto de la salida (sin el campo `method`):

```
MEDIDA_BAJA {"wall_samples": 498, "wall_mismatches": 0, "door_clear_height": {"y0@4": 2.4, "y1@4": 2.4, "porton@4": 99.0}, "passage_free": true, "problems": []}
MEDIDA_ESQUINA {"wall_samples": 366, "wall_mismatches": 0, "door_clear_height": {"x1@4.5": 2.5, "y1@3": 2.955}, "passage_free": true, "problems": []}
CASA_ARAGONESA_OK {"casa_aragonesa": 5380, "pajar_aragones": 1840, "fuente_aragonesa": 176, "casa_baja_corral": 3532, "casa_esquina": 5188}
UTILERIA_OK {"carro": 996, "barriles": 612, "sacos": 392, "abrevadero": 84, "lenera": 528, "tinajas": 416}
```

(`porton@4: 99.0` significa que el rayo vertical no toca nada: el portón no tiene dintel.)

`Frente.Headless`, semillas 57–80, 24 partidas por escenario:

| | Tramo de P3 (`tramo_casa_aragonesa`) | Tramo nuevo (`tramo_utileria_aragonesa`) |
|---|---|---|
| Victorias bando 0–bando 1 | 7–17 (igual que en el README de P3) | 4–20 |
| Partidas que terminan con motivo | 24 de 24 | 24 de 24 («sin combatientes ni refuerzos») |
| Duración media | 161 s | 137 s |
| Atasco medio | 4,3 % | 3,6 % |
| Decisiones a cubierto | 28,6 % | 35,7 % |
| Dentro de casas (s por bot y minuto) | 5,95 | 5,74 |

Los bots usan la utilería como cobertura (de 28,6 a 35,7 % de decisiones a cubierto). El tramo nuevo, como el de P3, es un banco de presentación y favorece aún más al bando este; no se ha intentado equilibrar.

## Pendiente y riesgos

- **Todo lo visual, en Unity:** escala, orientación y materiales de los ocho FBX nuevos; sombras; que la cámara en tercera persona no atraviese las tapias ni los aleros bajos de la casa baja.
- **Orientación.** Los FBX se exportan como los de P3. Si la casa de labor sale girada 180°, las variantes y la utilería también: añade `180` (o suma 180 al giro existente) al final de cada `dress` del tramo. Si algo sale **reflejado**, hay que corregir el script.
- **Leñera y tinajas giradas 90°** en el corral: si quedan atravesadas respecto a su huella (la leñera sobresaliendo de la tapia), el giro de Unity va en el otro sentido y hay que poner `270` en esas dos líneas.
- **Hojas de puerta de la casa de labor (P3).** Siguen abiertas a 90° y sobresalen 1,45 m hacia dentro junto a las jambas; el núcleo no las ve. Con la portada centrada no tapan el zaguán, pero un soldado que gire nada más entrar puede rozarlas. Se arregla con `hojas="pared"` en su llamada, a costa de cambiar su FBX; no lo he hecho para no tocar la pieza de P3.
- **El carro** cuenta como cobertura baja en toda su huella, también en la punta de las varas (decisión de juego: el núcleo solo tiene rectángulos).
- **Fuentes históricas:** la utilería y las variantes son aproximaciones plausibles, sin fuente concreta en el repositorio.
- El tramo nuevo favorece al bando este (4–20).

## Qué mirar en Unity

Abre **`C:\Users\<usuario>\Documents\Frente1936-p3-utileria\game`** en Unity 6000.3.23f1 (o la candidata que reúna las ramas, si existe). Deja que importe los ocho FBX nuevos y comprueba que Console no da errores. Desactiva **Gizmos**.

Partida personalizada → Conquista → mapa **«Tramo con utilería aragonesa (P3-08)»**.

1. **F6 Calle:** a la izquierda, la casa baja (puerta adintelada, rejas, ventanucos), el pajar, la casa de labor y la casa de esquina (portada a un lado y dos balcones); al fondo, la fuente. A la derecha, el carro, los barriles, los sacos y el abrevadero en la acera. Ninguna fachada debe repetirse.
2. **F8 Corral:** desde el camino de atrás, el portón abierto, la puerta trasera de la casa baja y, por ella, la calle. La leñera a un lado y las tinajas al otro, pegadas a las tapias y paralelas a ellas.
3. **F10 Esquina:** la puerta del callejón en el lateral de la casa de esquina, con ventanas arriba, y los barriles en la boca del callejón.
4. **F7 General:** nada flotando ni hundido; las tapias del corral cierran sin huecos salvo el portón.
5. **A pie:** cruza de la calle al camino de atrás por la casa baja (puerta, casa, puerta del corral, portón) sin chocar con nada visible; entra por la portada de la casa de esquina y sal por el callejón. Agáchate detrás de los sacos y de los barriles mirando a la portada de la casa de labor: agachado, deben cubrirte casi entero y, de pie, debes ver por encima; detrás de la leñera no se debe ver nada.
