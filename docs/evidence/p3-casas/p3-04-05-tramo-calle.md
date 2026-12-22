# P3-04 y P3-05 · Tramo de calle con la casa y una fuente como referencia

Fecha: 22-12-2026. **Nada visto en Unity** (ADR 0005). Renders de Blender, no capturas del juego: [render_tramo.png](render_tramo.png) (a pie, desde el arranque de la calle) y [render_tramo_aereo.png](render_tramo_aereo.png). Planta generada desde el escenario: [plano_tramo.png](plano_tramo.png).

## Qué es

Un **escenario aparte**, `game/Assets/StreamingAssets/Scenarios/tramo_casa_aragonesa.scenario` («Tramo de calle aragonesa (P3)», 96 × 48 m, Conquista 8 contra 8). No incluye `vega_layout.inc`; la Vega y su Ofensiva no cambian (una prueba lo comprueba y las huellas de la Vega con las semillas 57–62 son idénticas antes y después de este commit).

- **Fila norte:** pajar (18, 12), casa de labor (26, 12) y pajar (36, 12), adosados, con la fachada a la calle.
- **Calle** recta de 6 m en y = 23,6, de x = −6 a 56.
- **Referencia de orientación (P3-05):** fuente de pilar en el eje de la calle (59,4–62,6, 22,1–24,3). El pilar mide 3,9 m: desde el arranque de la calle se ve al fondo. Pilón = `cover`, pilar = `wall`.
- **Vuelta por detrás:** zaguán → corral → callejón este (x = 48) → calle.
- **Objetivos:** Portada (31, 23,6) y Fuente (61, 23,6).

## Cambios de código

| Dónde | Qué |
|---|---|
| `src/Frente.Core/Scenario.cs` | `SolidDress` admite `aragonesa`, `pajar` y `fuente`. Como los demás ropajes sólidos, deben coincidir con una casa o una cobertura. El núcleo no los usa para nada más. |
| `game/Assets/Scripts/BattlefieldView.Aragonesa.cs` (nuevo) | Carga los FBX de `Resources/CasaAragonesa`, los coloca en el centro de su huella con el giro del `dress` y asigna los materiales por el sufijo del objeto. Si falta el FBX, se dibuja lo procedural de siempre. |
| `BattlefieldView.cs` (+3 líneas), `BattlefieldView.Scenario.cs` (+6) | Ganchos: no levantar la casa procedural ni dibujar como cajas la escalera, la cadiera, el pilón y el pilar cuando hay pieza. |

## Comprobado

- `AragoneseStreetTests` (3 pruebas): las huellas, puertas, escalera, cadiera, pilón y pilar del escenario son las de `art/casas/medidas.json`; calles sin cruces; zaguán transitable; camino calle → zaguán → corral → fuente; el pilar remata el eje y se ve desde el arranque; cámaras fuera de los muros; la Vega no usa las piezas nuevas; el escenario se reescribe sin error.
- `dotnet build tests/Unity.CompileCheck` → 0 errores, 0 avisos. **No es una validación en Unity.**
- `Frente.Headless`, semillas 57–80: las 24 partidas terminan («sin combatientes ni refuerzos»), duración media 161 s, atasco medio 4,3 %, 5,95 s por bot y minuto dentro de casas. **Victorias 7–17 para el bando 1** (este). Probé otras bases (4/92: 0–12; 10/82 y 4/88: 3–9; 16/76: 5–7 en 12 semillas) y dejé 16/76. Este escenario es un banco de presentación, no un mapa equilibrado.

## Riesgos para Unity

1. **Orientación del FBX.** Exportado con forward = Z y up = Y, contando con que Unity invierte X. Si la portada mira al corral en vez de a la calle, cambia el giro de `dress aragonesa 26 12 10 8` a `dress aragonesa 26 12 10 8 180` (y lo mismo en los pajares y la fuente). Si sale **reflejada** (balcón y escalera cambiados de lado), el problema es otro: avísame.
2. **Escala.** Si la casa sale 100 veces mayor o menor, revisa *Scale Factor* y *Convert Units* en el importador del FBX.
3. **Materiales.** El FBX va sin texturas; si se ven grises o rosas, `AragoneseMaterial` no encontró la textura en `Resources`.
4. **Sombras y caras.** Sin comprobar normales ni sombras en el sombreador del juego.
