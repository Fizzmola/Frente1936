# Vega · revisión 10: casas bien asentadas, cubiertas y alturas

Fecha: 20-12-2026. Rama: `task/vega-casas-rehechas`, sobre `e805f86` (`task/vega-calles-e-interiores`, ahora también en GitHub). Coste: **0 €**. Sin recursos nuevos.

> El encargo llegó cortado: faltaban unas 100 líneas en mitad del texto. Este bloque responde a lo visible: tejados mal montados, casas torcidas, la misma caja repetida, calles sin relación con las fachadas y huecos. **Nada se ha visto aún en Unity** (ADR 0005).

## Causas encontradas en el código

1. **Casas torcidas.** 12 de las 22 casas estaban sobre la rampa del casco, con desniveles entre esquinas de hasta 5 m. Muros, suelos y aleros seguían el terreno esquina a esquina (`Footprint`) y se deformaban en paralelogramos. Por dentro, el suelo era una rampa.
2. **Tejados desencajados.** El tejado a dos aguas y las chimeneas se colocaban a la altura del centro, mientras el alero seguía la pendiente.
3. **Cielo a través del tejado.** Las casas de la Vega no tenían techo interior. El tejado es un prisma con caras hacia fuera y, desde dentro, no tapa.
4. **La misma caja.** Todas las casas tenían una planta, la misma pendiente y la chimenea en el centro.

## Cambios

| Dónde | Qué |
|---|---|
| **Núcleo** (`World.TerraceHouses`) | Cada casa asienta en una **terraza plana** a la media de sus esquinas, con 1 m plano alrededor y 3 m de transición a la ladera. El terreno visible, la línea de visión y la altura de los soldados salen de la misma rejilla. Peor desnivel dentro de una casa: **5 m → 0,12 m**. |
| **Unity** (`LevelFootprint`, `AtLevel`) | Muros, dinteles, ventanas, aleros, tejados, chimeneas, balcones y letreros a la **cota de la casa**: aristas horizontales y jambas verticales. El suelo interior sigue el terreno. |
| **Casas** (`VegaHouseDetails`) | Planta alta en 9 de las 20 casas, con imposta y ventanas altas con contraventanas. Cornisa de piedra o madera, sillares en las esquinas de las casas de cal y adobe, pendiente variable, chimenea desplazada sobre la cumbrera y **techo de vigas interior**. |
| **Calle** | Camino del **puesto de socorro** desde la Ronda hasta su puerta norte: antes ninguna de sus puertas tocaba calle (13 m). |
| **Ofensiva** | `hold 45`. Con las terrazas, `hold 30` dejaba 6–0 al ataque. |

## Por edificio

| Casa (x, y) | Uso | Desnivel antes | Plantas | Notas |
|---|---|---|---|---|
| (97, 49) | Iglesia | 0 | propia | La portada da al adoquín de la Plaza (10 m de la calle más cercana) |
| (118, 88) | Ayuntamiento | 0 | propia | Las dos puertas tocan calle |
| (121, 49), (121, 66) | Este de la Plaza | 0 | 2 | Puertas a 2–9 m: dan a la Plaza |
| (82, 59) | Oeste de la Plaza | 0 | 2 | |
| (60, 59) | Era norte | 1,76 m | 2 | Terraza |
| (58, 84) | Era sur | 4,27 m | 2 | Terraza; era la más torcida de la era |
| (64, 98) | Patio de labor | 4,95 m | 2 | Terraza |
| (72, 16) | Escuela | 5,07 m | 2 | Terraza; la peor del pueblo |
| (134, 30) | Cortijo | 2,75 m | 2 | Terraza |
| (128, 124) | Puesto de socorro | 1,85 m | 2 | Terraza y camino nuevo |
| (86, 108) | Casa de labor | 2,59 m | 1 | Terraza |
| (146, 104) | Almazara | 4,88 m | 1 | Terraza |
| (137, 66) | Taller | 0 | 1 | |
| (82, 84) | Esquina era-patio | 0 | 1 | |
| (74, 61), (73, 84), (76, 38), (135, 88) | Fachadas cerradas | 0–0,25 m | 1 | |
| (148, 89), (158, 68), (146, 120) | Fachadas cerradas | 0,36–3,92 m | 1 | Terraza |

## Medido

- `dotnet test tests/Frente.Core.Tests` → **175/175**. `RaisedCenterAndLowCountry` pasa a exigir más de 2 m en (146, 109) en vez de más de 2,5 m: la almazara asienta en su terraza a 2,23 m, a media ladera.
- `dotnet build tests/Unity.CompileCheck` → **0 errores, 0 avisos**.
- Semillas 57–62, antes (tu commit `e805f86`) y después:

| | Conquista | Ofensiva |
|---|---|---|
| Antes | 4–2, atasco 5,0 % | 2–4, atasco 5,7 % |
| Después | 4–2, atasco 5,0 % | 4–2, atasco 6,3 % (`hold 45`) |

- Todas las partidas terminan con motivo.
- **Coste añadido:** unas 500 piezas estáticas (recrecidos, ventanas altas, sillares, cornisas y techos) agrupadas por material. Las piezas con relieve son mallas `LevelFootprint` propias. Sin texturas ni mallas importadas. **Rendimiento sin medir.**

## Pendiente y riesgos

- **Sin ver en Unity:** que las terrazas no dejen taludes demasiado bruscos junto a las casas de la ladera (escuela, almazara, patio de labor y era sur); que las ventanas altas no choquen con los huecos de la planta baja; que los techos de vigas no tapen la vista desde la cámara en tercera persona dentro de las casas.
- **Problemas que siguen, identificados:**
  - Las casas de la Plaza (121, 49), (121, 66) y (82, 59) tienen puertas laterales que dan a patios sin camino marcado.
  - El norte entre la escuela y el cortijo sigue siendo un espacio de corrales abiertos poco compuesto.
  - Los árboles no tienen colisión.
- **No he añadido muros de corral nuevos para cerrar huecos:** cambiarían la navegación y exigirían otra tanda de medidas.

## Ruta de Play

Abre `C:\Users\<usuario>\Documents\Frente1936-vega\game` en Unity 6000.3.23f1, en la Conquista de la Vega.

1. **F7, vista general:** la silueta con casas de una y dos plantas, la iglesia y el ayuntamiento por encima. Los tejados no deben tener aristas inclinadas.
2. **Era, desde la base oeste:** las casas (58, 84) y (60, 59) asentadas en sus terrazas, con zócalo visible en el lado bajo y aleros horizontales.
3. **Escuela (72, 16):** era la más torcida. Rodéala de cerca: jambas verticales, alero recto y talud corto alrededor.
4. **Patio de labor y bajada (F10):** casa (64, 98) y almazara (146, 104) desde abajo.
5. **Dentro de una casa de dos plantas,** por ejemplo (121, 66): techo de vigas y no el cielo.
6. **Puesto de socorro:** desde la Ronda, sigue el camino nuevo hasta su puerta norte.
7. Captura cualquier deformación que veas e indica la casa por sus coordenadas, de esta tabla o de la planta `docs/img/vega_planta_f03044.png`.
