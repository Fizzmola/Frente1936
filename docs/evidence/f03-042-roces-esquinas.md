# F03-042 · Roces en esquinas y oscilación junto a obstáculos

Fecha: 19-12-2026. Rama: `task/F03-042-roces-esquinas`, desde F03-041 (`3baa368`). Coste: **0 €**.

## Causas (`Frente.Headless stuck`, semillas 57–59)

1. **Avance de punto sin comprobar la recta.** A menos de 1,2 m de un punto del camino, el soldado pasaba al siguiente aunque la recta desde su posición cortara una esquina. El enderezado ya lo comprobaba; este avance no.
2. **Oscilación dentro del margen de 0,9 m.** En una casilla marcada como ocupada por el margen de un muro, aunque sin tocarlo, el soldado se apartaba hacia la casilla libre más cercana, que podía estar al otro lado, y el camino lo devolvía. El ejemplo medido es la esquina de una casa cerrada en (157, 89).
3. **Sin salida tras no avanzar.** Tras 2 s parado, solo se recalculaba el mismo camino.

## Cambios (`BotBrain.Travel`)

- Un punto se da por alcanzado si está a menos de 0,5 m, o a menos de 1,2 m y con la recta al siguiente punto libre.
- Si no hay avance en 2 s, primero vuelve al centro de su casilla y luego sigue el camino nuevo.
- Dentro del margen de un obstáculo ya no se aparta si el siguiente punto se alcanza en línea recta.
- **Asalto 10 contra 10:** el ataque pasa de 30 a 50 refuerzos y de 8 a 10 minutos. Con la IA mejorada, la defensa ganaba 26 de 30 (fuera del rango 5–25). Ahora el ataque gana 10 de 30.

## Resultados

| | Atasco F03-041 | Atasco F03-042 | Victorias 0–1 (6 semillas) |
|---|---|---|---|
| Vega · Conquista | 6,3 % | **4,2 %** | 2–4 |
| Vega · Ofensiva | 9,1 % | **4,8 %** | 4–2 |

Al empezar la sesión, ambas estaban en el 13 %. `dotnet test tests/Frente.Core.Tests` → **172/172**. `Unity.CompileCheck` → **0 avisos**.

**Pendiente en Unity:** en espectador, los bots doblan esquinas y rodean casas sin quedarse rozando ni yendo y viniendo.
