# Recursos gratuitos de Poly Haven

**El usuario aprobó los 16 y se descargaron el 25-12-2026** con `tools/recursos/descargar_polyhaven.py` (huellas comprobadas). En el repositorio
solo están las versiones convertidas de los que se usan; los originales, no. Sin usar: `clay_roof_tiles_02` (es casi la misma teja que ya hay) y
`shrub_04` (al simplificarlo pierde las hojas). Qué se hizo con cada uno: [ASSET_LICENSES.md](ASSET_LICENSES.md).

Datos leídos el 2026-12-25 del catálogo público de Poly Haven
(https://polyhaven.com, licencia CC0 en todo su catálogo: https://polyhaven.com/license), que ya es el origen de varias texturas del juego.
Los tamaños son los que declara el catálogo: texturas, suma de color, relieve, oclusión, aspereza y altura a 2K en JPG; modelos, FBX con
texturas a 2K; cielos, HDR a 4K. Al importar algo hay que anotarlo en `ASSET_LICENSES.md`.

| Para qué | Recurso (`polyhaven.com/a/…`) | Autor | Tamaño | Nota |
|---|---|---|---|---|
| Muros de piedra | `rustic_stone_wall` | Dimitrios Savva | 14,0 MB | |
| Tejados | `clay_roof_tiles_02` | Amal Kumar | 11,4 MB | |
| Empedrado | `cobblestone_floor_08` | Rob Tuytel | 9,4 MB | |
| Barro de los caminos | `brown_mud_leaves_01` | Rob Tuytel | 18,3 MB | |
| Suelo quemado de los hoyos | `burned_ground_01` | Rob Tuytel | 9,8 MB | |
| Escombros de las ruinas | `rubble` | Amal Kumar | 12,7 MB | |
| Caja militar | `old_military_crate` | Jack Mavar | 13,3 MB | 10.476 polígonos |
| Caja de madera | `wooden_crate_01` | James Ray Cock | 11,6 MB | 6.576 polígonos |
| Tonel | `wine_barrel_01` | James Ray Cock | 6,3 MB | 10.820 polígonos |
| Matorral | `shrub_04` | Rico Cilliers | 6,0 MB | 47.813 polígonos: hay que simplificarlo |
| Tronco caído | `dead_tree_trunk` | Rob Tuytel | 21,6 MB | 101.802 polígonos: hay que simplificarlo |
| Peñasco | `rock_face_01` | Dario Barresi | 13,5 MB | 20.174 polígonos |
| Cielo nublado de montaña | `fouriesburg_mountain_cloudy` | Dimitrios Savva, Jarod Guest | 24,3 MB | |
| Cielo cubierto (lluvia) | `overcast_soil_puresky` | Jarod Guest, Sergej Majboroda | 16,9 MB | |
| Noche con luna | `rogland_moonlit_night` | Greg Zaal | 26,5 MB | |
| Atardecer | `farm_sunset` | Dimitrios Savva, Jarod Guest | 26,6 MB | |

Total: unos 242 MB antes de comprimir para el juego.

Descartados: `island_tree_01` (3,7 millones de polígonos) y `tree_small_02` (4,7 millones): no sirven para un bosque.

**Sin candidato comprobado todavía:** voces de la escuadra en español, uniformes y armas españolas de los años treinta. Lo que hay en el juego
de eso está hecho aquí, y así seguirá salvo que aparezca una fuente con licencia clara.
