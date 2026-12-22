# F03-044 · Vega entera: entradas, fases de la Ofensiva y coberturas por zona

Fecha: 20-12-2026. Rama: `task/vega-mapa-completo`, sobre el pase visual del usuario `2c5bf61` (`task/vega-pase-visual-completo`, ahora también en GitHub). Coste: **0 €**. No se han añadido recursos externos: solo geometría propia y materiales ya registrados.

![Planta de la Vega](../img/vega_planta_f03044.png)

## Revisión desde las dos entradas (`Frente.Headless`, semillas 57–62)

| Entrada | Qué encontré | Qué cambié |
|---|---|---|
| **Oeste (República)**: era y llegada a la Plaza | La calle de la era guía bien a la Plaza. La era era un claro sin protección y en Ofensiva caía en menos de 1 minuto. | 4 **almiares** (cobertura baja real) alrededor de la era, fuera de la calzada y del desembarco. Uno que juntaba bots en el paso se movió a (54, 63). |
| **Este (nacionales)** | No había calle: los nacionales entraban por campo abierto y su camión cruzaba el secano. Difícil de leer y sin forma. | **Calle este** de 5,5 m entre las manzanas orientales (y = 82,8), desde el borde hasta el adoquín de la Plaza, con rodadas. Es simétrica de la era. Tiene dos coberturas laterales (x = 140 y x = 152) y el camión nacional llega por ella a su desembarco (164, 83). |

## Ofensiva Era → Plaza → Huerta

| Hallazgo | Causa | Cambio |
|---|---|---|
| La Huerta caía en unos 35 s y la Era a menudo en menos de 1 min | La fase avanzaba en cuanto el atacante tomaba el sector; los 45 s de «asegurado» no llegaban a pesar | Orden nueva de escenario **`hold N`** (núcleo): hay que sostener cada objetivo N segundos para pasar de fase. La Vega usa `hold 30`; los demás escenarios no cambian |
| La Huerta no ofrecía dónde pelear | Solo bancales pintados | 2 **bancales de piedra seca** (cobertura baja real), sin cerrar el atajo ni la Ronda |
| El camión del defensor nunca servía | Aparcado en x = 208 mientras los defensores nacen junto al frente | El camión nacional y sus desembarcos pasan **solo a Conquista** |

| Fase (6 semillas) | Antes | Después |
|---|---|---|
| Era, abierta, almiares | 33–151 s | **69–184 s** |
| Plaza, urbana, edificios | 43–345 s | **210–360 s** |
| Huerta, baja, bancales | ~35 s en 3 de 6 | **60–286 s** |

## Antes y después (mismas semillas)

| | Conquista 57–62 | Conquista 63–68 | Ofensiva 57–62 |
|---|---|---|---|
| Victorias 0–1 antes | 2–4 | 3–3 | 4–2 |
| Victorias 0–1 después | 2–4 | 5–1 | 4–2 |
| Atasco antes | 4,0 % | — | 5,3 % |
| Atasco después | **4,7 %** | **4,7 %** | **5,5 %** |
| Duración después | 583–711 s | — | 354–655 s (antes 277–470 s) |
| Camiones que llegan por partida | 2,17 → 1,33 | — | 0 → 0,17 |

- **Conquista:** sobre las 12 semillas queda 7–5. Sin las coberturas de la calle este llegó a 9–3, y se añadieron por eso.
- **Exposición en calle:** baja de 7,05 a 5,3 s por bot y minuto.
- **Todas las partidas terminan con motivo.**
- **Camión de la Ofensiva:** sigue cortándose casi siempre. Su desembarco de la era cae dentro del sector en disputa y el transporte se corta con enemigos cerca. Queda como siguiente mejora, no resuelta.

## Coherencia entre lo que se ve y el núcleo

- Almiares, bancales y coberturas de la calle este son **coberturas del núcleo**. Unity las dibuja sobre su rectángulo exacto (`VegaCoverProp`, por zona con `VegaZoneAt`).
- `vega_layout.inc` valida: ninguna calle exterior toca un obstáculo, los desembarcos dejan sitio al camión y hay camino desde cada base a cada sector.
- Pruebas: `VegaRouteTests` sigue la cadena de la Ronda desde la era y comprueba la calle este con el camión nacional. `CandidateTests` comprueba la Ofensiva.
- **Límite conocido:** los olivos, frutales y matas del pase visual son solo imagen; un soldado puede atravesar un tronco. Darles colisión exigiría bloquear casillas de 2 m de la rejilla y cambiaría la navegación del campo; no se ha hecho.

## Coste de presentación añadido

- 4 almiares con 3 piezas cada uno, y 2 bancales con un muro y entre 6 y 8 piedras.
- 2 calzadas nuevas con sus rodadas (4 cintas).
- Menos de 60 piezas estáticas, agrupadas por material como el resto. Sin texturas ni mallas nuevas.

## Pruebas

- `dotnet test tests/Frente.Core.Tests` → **172/172**.
- `dotnet build tests/Unity.CompileCheck` → **0 errores, 0 avisos**.

## Ruta corta de Play (para capturas comparables)

Abre `C:\Users\<usuario>\Documents\Frente1936-vega\game` en Unity 6000.3.23f1. Usa la Conquista de la Vega para las vistas y la Ofensiva (botón JUGAR) para las fases.

| # | Punto | Cámara | Qué comparar |
|---|---|---|---|
| 1 | **Vista general** | F7 | Las dos entradas, era al oeste y calle este, convergen en la Plaza; la Ronda baja a la Huerta. El olivar y el secano encuadran el pueblo. |
| 2 | **Base oeste**, a pie hacia el este | primera persona | La era, con sus almiares a los lados de la calzada, y la iglesia por encima de los tejados. |
| 3 | **Base este**, a pie hacia el oeste | primera persona | La calle este entre manzanas, los carros a los lados y el adoquín de la Plaza al fondo. |
| 4 | **Plaza** | F6 | La portada de la iglesia, el ayuntamiento y la salida de la calle este. |
| 5 | **Bajada a la Huerta** | F10 | El portillo, la casa de labor y los dos bancales de piedra. |
| 6 | **Camión** (Conquista) | sube con E en la base oeste | Por la Ronda hasta la Huerta: el giro final y el desembarco. Repite con el camión nacional por la calle este hasta (164, 83). |
| 7 | **Ofensiva** | JUGAR | Tres fases distintas. La era se pelea entre almiares; la Plaza es la fase larga; la Huerta exige sostener 30 s junto a los bancales. |

**Pendiente de ver en Unity:** el aspecto de almiares y bancales, la lectura de la calle este desde el suelo, el giro del camión y el rendimiento con todo el pase visual. Ninguna de estas cosas se ha visto todavía.
