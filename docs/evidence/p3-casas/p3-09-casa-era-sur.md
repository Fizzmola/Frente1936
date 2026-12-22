# P3-09 · Revisión de una casa existente: era sur (58, 84)

Fecha: 22-12-2026. Rama `task/P3-casas-vega`, desde `d45392d`. Coste: 0 €. **Nada visto en Unity** (ADR 0005).

## Cómo se revisó

Una prueba temporal recorrió las 31 puertas de las 15 casas con puerta de la Vega (Conquista y Ofensiva comparten `vega_layout.inc`). Para cada puerta midió: hueco en el núcleo, línea transitable a 1,5 m a cada lado del muro, casilla interior dentro de la casa, camino hasta la casilla interior y hasta la Plaza, y diferencia de cota del suelo a 1,5 m a cada lado.

## Problema reproducido

La puerta este de la casa de la era sur, `x1@5`, en (70, 89), daba a un callejón de 3 m contra la fachada cerrada (73, 84):

| x en y = 89 | 68 | 69 | 70 (muro) | 70,5 | 71 | 71,5 | 72 | 73 |
|---|---|---|---|---|---|---|---|---|
| Suelo (m) | 3,65 | 3,65 | 3,65 | 4,11 | 4,57 | 5,04 | 5,50 | 5,50 |

La casa asienta en su terraza a 3,65 m. Su vecina, a 5,50 m. Con 3 m entre ambas, la rejilla de 2 m pasa de una a otra en un solo tramo: **1,85 m de subida en 2 m, a la salida de la puerta.** El núcleo no limita pendientes y los bots pasaban, pero era un talud de unos 43° delante de un vano. Ninguna calle marcada usaba esa puerta.

No tiene arreglo de terreno sin rehacer las terrazas del pueblo: dos plataformas a 1,85 m de diferencia y 3 m de separación necesitan un muro o una escalera. Se mueve la puerta.

## Cambio

- `vega_layout.inc`: `house 58 84 12 10 y0@6 x1@5` → `house 58 84 12 10 y0@6 y1@6`. La segunda puerta pasa al muro sur, hacia el patio de 4 m frente a la casa (64, 98). Umbral: 0,33 m en 3 m. La casa sigue teniendo dos puertas y sigue siendo un paso.
- `VegaRouteTests.EveryDoorHasALevelReachableThreshold`: para todas las puertas, umbral ≤ 0,8 m, hueco libre, casilla interior y camino desde fuera hasta dentro y hasta la Plaza. **Falla con el escenario anterior** (`casa (58,84) puerta x1@5: el umbral salva 1,39 m`) y pasa con el nuevo.

## Medido

- `dotnet test tests/Frente.Core.Tests` → 204/204 (203 antes + la nueva).
- `dotnet build tests/Unity.CompileCheck` → 0 errores, 0 avisos. No es una validación en Unity.
- `src/Frente.Headless`, antes (`d45392d`) y después, victorias bando 0–bando 1:

| Semillas | Conquista antes | Conquista después | Ofensiva antes | Ofensiva después |
|---|---|---|---|---|
| 57–62 | 3–3 | 5–1 | 4–2 | 5–1 |
| 63–80 | 8–10 | 13–5 | 16–2 | 16–2 |
| 81–120 | 21–19 | 20–20 | — | — |
| **Total** | **32–32** | **38–26** | **20–4** | **21–3** |

Atasco medio, semillas 63–80: Conquista 3,3 % → 3,0 %; Ofensiva 4,1 % → 4,0 %. Tiempo dentro de casas: 2,77 → 2,94 s por bot y minuto (Conquista). Todas las partidas terminan con motivo. Con 64 semillas, 38–26 no es una diferencia significativa (binomial, p ≈ 0,17), pero conviene vigilarla. El desequilibrio de la Ofensiva es previo a este cambio.

## Otros hallazgos, sin cambiar

- **Escuela (72, 16), puerta sur `y1@6`:** umbral de 0,63 m en 3 m. Más al sur, entre y = 32 y 34, el suelo sube de 2,77 a 4,92 m, y por ahí pasa el camino de y = 33. Es el mismo efecto de terraza contra la loma que ya advertía la revisión 10. No bloquea la navegación, pero se verá en Unity como un talud brusco. Corregirlo toca el algoritmo de terrazas de todo el pueblo: queda para la fase del pueblo definitivo.
- **Casa (82, 84), puerta oeste:** da a un callejón de 2 m contra la casa (73, 84). Transitable para el buscador y para un cuerpo de 0,4 m; estrecho.

## Qué mirar en Unity

Desde la base oeste, en la Era, rodea la casa de la era sur por el sur: la puerta debe estar en el muro sur, frente al patio, y el muro este debe ser ciego. Entra por la puerta norte, desde la Ronda, y sal por la sur sin escalones visibles.
