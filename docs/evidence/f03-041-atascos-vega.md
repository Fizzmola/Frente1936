# F03-041 · Atascos de la Vega: puertas, fachadas cerradas y coberturas

Fecha: 19-12-2026. Rama: `task/F03-041-atascos-vega`, desde `develop` (`a450d12`). Coste: **0 €**.

## Causas encontradas con `Frente.Headless stuck`

1. **Puertas cerradas para el buscador de caminos.** Los muros se inflan 0,9 m en la rejilla de 2 m. En una puerta de 3 m quedan 1,2 m de paso. Si su centro caía en coordenada par (72, 106…), ningún centro de casilla quedaba dentro y la puerta no existía para la IA, aunque un cuerpo de 0,4 m cabe de sobra. Los bots elegían destinos dentro de la casa y empujaban la pared. Afectaba, entre otras, a la portada de la iglesia hacia la Plaza y a la casa este de la Plaza.
2. **Fachadas cerradas transitables.** El interior de una casa sin puertas figuraba libre: la IA elegía allí coberturas inalcanzables.
3. **La misma cobertura para varios.** Nadie reservaba la casilla, y varios bots se empujaban junto al pozo de la Plaza.
4. **Mapa.** Una valla a 0,3 m de la puerta sur de la casa del patio (64, 98) la tapaba. El fallo 1 lo ocultaba.

## Cambios

- `World.Houses` abre en la rejilla las casillas del vano donde cabe un cuerpo, a un cuerpo de cada jamba y sin otro obstáculo, y cierra el interior de las casas sin puertas. Se rehace también al romper o rehacer barricadas y muros.
- `BotBrain.CoverNear` penaliza (−1,5 por compañero) la casilla que otro ocupa o tiene como cobertura. Con −3 el Asalto 10 contra 10 bajaba a 4 de 30 victorias del ataque, por debajo del límite de 5.
- `vega_layout.inc`: fuera la valla que tapaba la puerta.
- Ofensiva de la Vega reequilibrada: fase 2 con bases en 70 y 160, fase 3 con el defensor en 130, y 180 refuerzos para el atacante.

## Resultados (`Frente.Headless`, semillas 57 en adelante)

| | Atasco antes | Atasco después | Victorias 0–1 (6 semillas) |
|---|---|---|---|
| Conquista | 13,4 % (3 semillas) | **6,3 %** (3 semillas); 6–10 % por partida en 6 | 3–3 |
| Ofensiva | 13,3 % | **9,1 %** (3 semillas); 7–11 % por partida en 6 | 3–3 (antes del reequilibrio, 1–5) |

El tiempo dentro de casas sube de 1,6 a 2,1 s por bot y minuto en Conquista y a 3,3 en Ofensiva: los edificios con función se usan.

- `dotnet test tests/Frente.Core.Tests` → **172/172**, con `DoorwayTests`: puerta en coordenada par transitable y fachada cerrada maciza.
- `dotnet build tests/Unity.CompileCheck` → **0 avisos**.

**Pendiente en Unity:** ver a los bots entrar por la portada de la iglesia y por las casas de la Plaza sin atravesar ni empujar muros. Ruta: espectador (cámara libre, F6 y F8) en la Conquista de la Vega.
