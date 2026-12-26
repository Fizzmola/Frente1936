# Registro de recursos externos

## `paisaje-rural-kayque-rotondo` — caminos y parcelas de Pueblo Mediterráneo

- **Autor:** Kayque Rotondo (kkyqr). **Licencia:** [CC0 1.0 Universal](https://creativecommons.org/publicdomain/zero/1.0/). [Repositorio original y catálogo de modelos](https://github.com/kayquer/nature-countryside-low-poly-3d-models).
- **Origen:** archivo de la rama `main` descargado de GitHub, SHA-256 `177310e643187ae246ea94645d7dd0928de7eb3f0a2496791a25cb9ae32ad091`. Se cotejaron el `LICENSE` del archivo y las fichas del catálogo.
- **Uso:** 18 modelos y 63 colocaciones. Seis fachadas y dos tapias aprovechan las huellas existentes. El resto de los edificios, los troncos y las rocas forman paisaje fuera del terreno jugable. Los arbustos bajos y los juncos de la acequia son decorativos. `tools/importar_paisaje_rural.mjs` enumera las piezas y sus posiciones, las reúne por textura y conserva colores por vértice, normales y UV.

## `pueblo-mediterraneo` — casco de cal, plaza y molino

- **Autor:** 3D Assets. **Licencia:** [CC0 1.0 Universal](https://creativecommons.org/publicdomain/zero/1.0/). [Ficha original](https://3dassets.dev/packs/greek-island-village-and-harbour).
- **Fuente:** [GLB de la escena montada](https://cdn.3dassets.dev/assets/37122/v1/model.glb). SHA-256 `92edd6a0de0747853ecd2eba6c1510c6ecafd0e2a25b25010795817294c971f5`.
- **Archivos importados:** `game/Assets/Resources/PuebloMediterraneo/`. El conversor `tools/importar_pueblo_mediterraneo.mjs` conserva el adoquín de la plaza, centra la capilla, lleva el molino al norte y coloca caseríos y olivos en los accesos. Retira el puerto y los barcos. Fija las poses, conserva las normales y UV, convierte las tres texturas a PNG y exporta las huellas peatonales al escenario. Los caminos rurales y las casas de labor son parte de Frente 1936.

## `kenney-survival-box` — caja de madera y paleta

- **Autor:** Kenney. **Licencia:** [CC0 1.0 Universal](https://creativecommons.org/publicdomain/zero/1.0/). Atribución voluntaria, registrada aquí.
- **Fuente:** [Survival Kit 2.0](https://kenney.nl/assets/survival-kit), [publicación de Kenney en OpenGameArt](https://opengameart.org/content/survival-kit). Licencia de la página y `License.txt` del ZIP comprobadas el 17-12-2026.
- **Archivo de origen:** `kenney_survival-kit.zip`, SHA-256 `c3586341b5932c87eb43d75d915434f47daed168b17ed36a03e8ca9977c7443e`. Se seleccionaron `Models/OBJ format/box.obj` y `Models/OBJ format/Textures/colormap.png`.
- **Archivos importados:** `game/Assets/Resources/Belchite/KenneyBox.obj` y `KenneySurvivalPalette.png`. El OBJ conserva geometría y UV. Se retiraron las declaraciones MTL y los colores de vértice, dado que la escena asigna la paleta directamente. La imagen se conserva tal cual. Las instancias se escalan y se tiñen ligeramente al dibujar el patio.
- **Reutilización en F03-035:** la misma malla y paleta se escalan para representar la caja de munición de Apoyo a la espalda, con correas procedimentales. Presentación pendiente en Unity, con F7 en Belchite y en el punto 19 del recorrido del Pueblo.

## `polyhaven-plaster-stone-wall-01` — cal y piedra vista

- **Autora:** Charlotte Baglioni / Poly Haven. **Licencia:** [CC0 1.0 Universal](https://creativecommons.org/publicdomain/zero/1.0/). Atribución voluntaria, registrada aquí. [Ficha y licencia](https://polyhaven.com/a/plaster_stone_wall_01)
- **Archivo:** `game/Assets/Resources/Belchite/PolyHavenPlaster.jpg`. Mapa original de color a 1024 × 1024, sin edición. SHA-256 `53f220d923dca17a209b64695c1edbdb7e3fa945a4e1965263dabeef75fa36e1`. [Descarga original](https://dl.polyhaven.org/file/ph-assets/Textures/jpg/1k/plaster_stone_wall_01/plaster_stone_wall_01_diff_1k.jpg)
- **Uso y revisión:** ligera variación de color en el material, con repetición cada 2,3 m en la nave y las fachadas. Licencia y archivo verificados el 17-12-2026. Presentación pendiente en Unity.

## `polyhaven-cobblestone-01` — adoquín de la plaza

- **Autor:** Rob Tuytel / Poly Haven. **Licencia:** [CC0 1.0 Universal](https://creativecommons.org/publicdomain/zero/1.0/). Atribución voluntaria, registrada aquí. [Ficha y licencia](https://polyhaven.com/a/cobblestone_01)
- **Archivo:** `game/Assets/Resources/Belchite/PolyHavenCobbles.jpg`. Mapa original de color a 1024 × 1024, sin edición. SHA-256 `aab330227974aadbc477b2022351112f5696fa7048d99dc776c2e6f23f4e0d2a`. [Descarga original](https://dl.polyhaven.org/file/ph-assets/Textures/jpg/1k/cobblestone_01/cobblestone_01_diff_1k.jpg)
- **Uso y revisión:** material de tono ligeramente más cálido, con repetición cada 2,4 m en el disco de la Plaza. Licencia y archivo verificados el 17-12-2026. Presentación pendiente en Unity.

## `looneybits-truck-door` — golpe de puerta del camión

- **Autor:** looneybits. **Licencia:** [CC0 1.0 Universal](https://creativecommons.org/publicdomain/zero/1.0/). [Ficha original](https://opengameart.org/content/cardoorsfx) consultada el 17-12-2026.
- **Origen:** `door_closing.wav` de [OpenGameArt](https://opengameart.org/sites/default/files/door_closing.wav). SHA-256 `0f5a47631d8705c583999998f75f4384d555fef3089a4ad61e0484800089576c`.
- **Uso:** `game/Assets/Resources/Audio/TruckDoor.wav`. Convertido a PCM mono de 16 bits a 44,1 kHz, conservando la duración de 0,713 s y bajando el pico a 0,70. Efecto genérico al subir o bajar del camión. Pendiente comprobar la mezcla en Unity.

## `polyhaven-roof-planks` — tablas envejecidas

- **Autor:** Rob Tuytel / Poly Haven. **Licencia:** [CC0 1.0 Universal](https://creativecommons.org/publicdomain/zero/1.0/). [Ficha original](https://polyhaven.com/a/roof_planks)
- **Archivo:** `game/Assets/Resources/PolyHavenTimber.jpg`. Mapa de color original a 1K, sin edición. SHA-256 `707666b21699215611bb55e8bcc919e607f58c049202f0fd700d334c59e0bddc`. [Descarga original](https://dl.polyhaven.org/file/ph-assets/Textures/jpg/1k/roof_planks/roof_planks_diff_1k.jpg)
- **Uso:** madera en marcos, muebles, barricadas y caja del camión. Se comparte un material con tinte cálido. En piezas estáticas, la textura se repite cada 1,5 m. Pendiente comprobar el aspecto en Unity.
- **Pueblo de pruebas:** reutiliza el adoquín de Belchite en la Plaza y la cal de Poly Haven en las fachadas que dan a la calle y en las casas con interior.

## `kenney-furniture-kit` — banco, mesa y alacena

- **Autor:** Kenney. **Licencia:** [CC0 1.0 Universal](https://creativecommons.org/publicdomain/zero/1.0/), verificada en la [ficha de Kenney](https://kenney.nl/assets/furniture-kit) y en el `License.txt` de Furniture Kit 2.0. [Copia del ZIP comprobada](https://github.com/WaviestSun/atelier-packs/releases/tag/packs-2)
- **Archivo de origen:** `kenney_furniture-kit.zip`, SHA-256 `e67652d0932cee41683f74711c03d3e192a2af9979ef8e6b237711f5482d46b0`. Se usaron `bench.obj`, `tableCross.obj` y `bookcaseClosedDoors.obj` de la carpeta OBJ.
- **Archivos importados:** `KenneyBench.obj`, `KenneyTable.obj` y `KenneyCupboard.obj` en `game/Assets/Resources/`. Dimensiones normalizadas con el origen en la base. Se conservan caras y UV, y se ajustan las normales a la nueva escala. Las referencias a materiales se sustituyen por la madera que usa el escenario.
- **Uso:** bancos en la plaza del Pueblo, mesa en sus dos casas accesibles y bancos y alacenas en los interiores. La caja CC0 de Survival Kit también marca dónde construir sacos y desaparece al terminarlos. Los muebles y la caja son decorativos.

## `kernelcad-field-props` — sacos terreros, barril, farol y abrevadero

Autor: KernelCAD. Licencia declarada en cada ficha [CC0 1.0 Universal](https://creativecommons.org/publicdomain/zero/1.0/). Se verificó el SHA-256 de los cuatro GLB con el identificador de su enlace oficial. Los OBJ se convierten aplicando la orientación original, centrando el origen en la base y normalizando la escala. Los colores de vértice pasan a una paleta PNG común para usar el shader existente.

| Ficha | SHA-256 del GLB original | Archivo | Uso |
|---|---|---|---|
| [Sandbags](https://kernelcad.com/catalog/props/sandbags/) | `6d63e6275eaeac67ed772e547314a4de8f6d54d5005bfa244ea66ebc7a1a111e` | `SandbagWall.obj` | Muro que se ve tras construir, ajustado a la planta y altura anteriores. |
| [Wooden barrel](https://kernelcad.com/catalog/props/barrel/) | `907dde97050d329a62b0446bbd86eb28851d532b2642661a0f6d2468b917a6b5` | `WoodenBarrel.obj` | Barril pegado a la pared del fondo de las dos casas del Pueblo. |
| [Lantern](https://kernelcad.com/catalog/props/lantern/) | `485a94660526ea5e60e05c011dc3864727267cba414dda7cb86f4aaa338b9b4b` | `TableLantern.obj` | Farol sobre cada mesa. |
| [Water trough](https://kernelcad.com/catalog/props/water-trough/) | `0b0d5b176fe8d14a15adc41496fba7e9a71b5db99ed34473e52710cfad2b4c4f` | `WaterTrough.obj` | Dos abrevaderos junto a las coberturas de la Plaza. |

Archivos en `game/Assets/Resources/` junto a `FieldPropsPalette.png`. Coste 0 €. Falta revisión visual en Unity.

## `polyhaven-fine-grained-wood` — culatas y guardamanos

- **Autor:** Rob Tuytel / Poly Haven. **Licencia:** [CC0 1.0 Universal](https://creativecommons.org/publicdomain/zero/1.0/). [Ficha original](https://polyhaven.com/a/fine_grained_wood)
- **Archivo:** `game/Assets/Resources/PolyHavenGunstock.jpg`, mapa de color a 1K. SHA-256 `d171f45ef01bc6e239b00dfaa4961bcd27f7d8e93e3962da3bd3d0ce703d802c`. [Descarga original](https://dl.polyhaven.org/file/ph-assets/Textures/jpg/1k/fine_grained_wood/fine_grained_wood_col_1k.jpg)
- **Uso:** la veta recorre longitudinalmente las superficies de madera de las armas. Cada modelo conserva su tono.

## `byzmod3d-mauser-c96` — pistola secundaria

- **Autor:** byzmod3d. **Licencia:** [CC0 1.0 Universal](https://creativecommons.org/publicdomain/zero/1.0/). [Ficha original](https://opengameart.org/content/ak-47-low-poly-weapon-pack-wip)
- **Origen:** `mauser_c96.obj`, SHA-256 `81dc10b2bf5002e7931f1d22b9047a642b054741b7efdbe2ddb73829be3b3677`. [Descarga original](https://opengameart.org/sites/default/files/mauser_c96.obj)
- **Adaptación:** `MauserC96.obj` se orienta hacia +z y `MauserC96Palette.png` colorea las tres superficies del original. Se alinearon manos, boca y punto de mira. La recarga muestra la mano sobre el depósito fijo. Aspecto y alineación pendientes de revisión en Play.

## `kenney-particle-pack` — fuego y humo

- **Autor:** Kenney. **Licencia:** [CC0 1.0 Universal](https://creativecommons.org/publicdomain/zero/1.0/) según la ficha y `License.txt`. [Ficha original](https://opengameart.org/content/particle-pack-80-sprites)
- **Origen:** `kenney_particlePack.zip` SHA-256 `163b839ba7f62f8a420da93a62beaa80013588d5d6b1eb30841e1a553635ad70`. [Descarga original](https://opengameart.org/sites/default/files/kenney_particlePack.zip)
- **Adaptación:** `fire_02.png` y `smoke_03.png` se convierten de intensidad a canal alfa para las capas `KenneyBlastFlame.png` y `KenneyBlastSmoke.png`. Se añaden a los efectos del juego cuando el núcleo produce una explosión.

## `kenney-fantasy-town-kit` — tapias, cercas, vallas, mercado, carros y piedras

- **Autor:** Kenney. **Licencia:** [CC0 1.0 Universal](https://creativecommons.org/publicdomain/zero/1.0/). Se verificó en la [ficha de Kenney](https://kenney.nl/assets/fantasy-town-kit) y en el `License.txt` del ZIP: «Fantasy Town Kit (2.0)», 03-08-2025. Se conserva una copia en `game/Assets/Resources/KenneyTown/License.txt`.
- **Descarga (17-12-2026):** enlace firmado de `https://kenney.nl/download-link/6173736574732f66616e746173792d746f776e2d6b6974`, con el método descrito en `docs/research/2026-12-17-assets-comunitarios.md`. Archivo `kenney_fantasy-town-kit.zip` de 3 854 691 bytes, SHA-256 `1a7530c09f4d2fa2cdee259876f089334f8b1f27fa86a0c4f54ef86cdd8676ef`. El ZIP no se sube al repositorio.
- **Conversión reproducible:** `python -I tools/importar_kenney_town.py <zip> game/Assets/Resources/KenneyTown`. Comprueba el SHA-256 y toma 16 OBJ de `Models/OBJ format/`: `wall`, `wall-broken`, `wall-half`, `wall-block-half`, `fence`, `fence-broken`, `cart`, `cart-high`, `stall`, `stall-bench`, `lantern`, `tree-crooked`, `tree-high-round`, `rock-large`, `rock-wide` y `rock-small`.
  - Cada pieza se gira 90° sobre el eje vertical, se centra, se apoya en el suelo y se normaliza a 1 × 1 × 1 m, con las normales ajustadas a esa escala.
  - Se quitan los colores de vértice y el `mtllib`. La paleta `Textures/colormap.png` se copia como `KenneyTownPalette.png`, sin mipmaps y con filtro de punto.
- **Uso:**
  - Muros y vallas destructibles (bloque C): tapia entera, con tramos rotos y medio derruida; cerca de piedra seca; valla de madera entera y rota; escombros con las rocas del kit.
  - Atrezo de la Vega: dos puestos de mercado, un banco y dos faroles en la plaza, dos carros en las eras, una roca y dos árboles en el campo. Cada pieza va por duplicado solo cuando el escenario tiene simetría; se omite si toca un obstáculo. Revisión 7: puestos despejados y mobiliario de los dos interiores señalados.
  - Las piezas son decorativas: la colisión y la vista las decide el núcleo.

## `grab3d-vintage-truck` — camioneta de transporte provisional

- **Autor:** Grab3D. **Licencia:** [CC0 1.0 Universal](https://creativecommons.org/publicdomain/zero/1.0/). Se comprobó el texto original de la licencia, que también queda en `game/Assets/Resources/Vega/VintageTruck-License.txt`.
- **Fuente:** [Vintage Truck](https://grab3d.com/models/vehicles/vintage-truck/), GLB `vintage-truck.glb` ya descargado. SHA-256 `091e548927630616b367b765eb8a808c834cf2d606725e4b96b0f268bf1ac5db`. No se descargó contenido nuevo el 18-12-2026.
- **Importación selectiva:** solo la carrocería y el portón se convirtieron a `VegaVintageBody.obj` y `VegaVintageTailgate.obj`, con sus imágenes base JPG. Se descartan el FBX duplicado, las ruedas importadas, la superficie de vidrio y los mapas no usados. Conversión reproducible: `py -3 tools/importar_camioneta_vega.py <glb> game/Assets/Resources/Vega`; después, repintado con `tools/adaptar_pintura_camioneta.ps1`.
- **Adaptación:** la textura salmón de la chapa se cambia a oliva apagado, conservando madera, goma, luces y cromados. Sin insignias, matrícula ni fabricante. El origen lo declara como **camioneta estilizada de los años 40**: es una aproximación visual provisional, no un vehículo histórico identificado de 1936.
- **Uso:** 14.469 triángulos entre carrocería y portón; longitud 5,96 m y anchura máxima 2,178 m. Se conservan la colisión de 6 × 2,2 m, las ocho plazas, el transporte y las cuatro ruedas móviles del juego. Ruedas de 0,40 m de radio alineadas con los ejes medidos en el GLB; altura visual de carrocería +0,038 m. La pose visual y los ojos del conductor se ajustan a su cabina hueca; las reglas de asientos no cambian. No se añaden colisionadores ni física de terceros. Si falta el recurso se conserva el modelo procedural como reserva.
- **Revisión:** pendiente en Unity, especialmente caras OBJ, unión del portón, ruedas, cabina, manos del conductor y conducción a la Huerta. No hay captura de Play ni prueba visual aprobada.

## `polyhaven-roof-09` — teja de la Plaza

- **Autor:** Rob Tuytel / Poly Haven. **Licencia:** [CC0 1.0 Universal](https://creativecommons.org/publicdomain/zero/1.0/). [Ficha](https://polyhaven.com/a/roof_09) consultada el 18-12-2026: textura de 4 m de ancho.
- **Archivo:** `game/Assets/Resources/Vega/roof_09_diff_1k.jpg`, mapa de color original a 1024 × 1024, sin edición. SHA-256 `6baaf5dca30d14566791ad6603e3b3dbd69b76990fd8d1314efc35dd2655e818`, coincide con `origenes.json` del ZIP local. [Descarga original](https://dl.polyhaven.org/file/ph-assets/Textures/jpg/1k/roof_09/roof_09_diff_1k.jpg).
- **Uso:** tejados de la Vega, con repetición de 4 m en la proyección horizontal. Tejados planos estables y tejas de iglesia/pozo. Arén y los demás escenarios mantienen sus materiales. Pendiente de comprobar la orientación y lectura en F6/F7.

## `polyhaven-plastered-stone-wall` — revoco de las fachadas de la Plaza

- **Autor:** Rob Tuytel / Poly Haven. **Licencia:** [CC0 1.0 Universal](https://creativecommons.org/publicdomain/zero/1.0/). [Ficha](https://polyhaven.com/a/plastered_stone_wall) consultada el 18-12-2026: textura de 2,5 m.
- **Archivo:** `game/Assets/Resources/Vega/plastered_stone_wall_diff_1k.jpg`, mapa de color original a 1024 × 1024, sin edición. SHA-256 `b86e9a408aac5b493c31a4ec221e5022b0b704d2f51596006f7d6840a6a3300a`, coincide con `origenes.json`. [Descarga original](https://dl.polyhaven.org/file/ph-assets/Textures/jpg/1k/plastered_stone_wall/plastered_stone_wall_diff_1k.jpg).
- **Uso:** tinte claro y repetición de 2,5 m en las fachadas de iglesia, ayuntamiento y viviendas que cierran la Plaza. No se aplica a Arén ni a todo el pueblo. El interior conserva su material y las puertas no cambian. Pendiente de revisión visual en Unity.

## `tastytony-pichuliru-ultimate-low-poly-guns-ww2` — DP 28 y Mosin, evaluación pendiente

- **Autores acreditados por el catálogo:** **TastyTony y Pichuliru**. **Licencia declarada:** [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). [Publicación](https://opengameart.org/node/129908), paquete `ultimate-low-poly-guns-ww2.zip` SHA-256 `6f005060f759c9e6cdb02ffb1cea8b935909c8694e45ff0a114748002df96dd5`. Se conserva también la paleta `PichuliruPalette.png` como referencia de evaluación.
- **Evaluación, no integración todavía:** se leen `LMGs/DP 28.blend` y `Rifles/Mosin Nagant.blend` en una carpeta temporal. Ambos tienen cabecera Blender 2.93 de 64 bits little endian, una malla y un rig. No hay Blender instalado; no se copia el paquete al juego. Los detalles y límites de la evaluación están en [recursos de la Vega](research/2026-12-18-recursos-vega.md).
- **Antes de usar cualquier malla:** exportar de forma verificable, conservar esta atribución y la licencia, documentar modificaciones y ajustar en Play `Muzzle`, `Sight`, ambas manos, cerrojo/cargador y bípode. **No se afirma que miras ni manos estén alineadas.** Las armas actuales permanecen sin cambios.

## `free-firearm-sound-library` — disparos de todas las armas

- **Autor:** Ben Jaszczak y su equipo (The Free Firearm Sound Library, proyecto financiado en Kickstarter en 2013). **Licencia:** [CC0 1.0 Universal](https://creativecommons.org/publicdomain/zero/1.0/). La ficha dice «Our team holds CC0 NO RIGHTS RESERVED for this library. It may be used without royalty or credit». Atribución voluntaria, registrada aquí.
- **Origen:** [ficha de OpenGameArt](https://opengameart.org/content/the-free-firearm-sound-library), subida por bart y consultada el 18-12-2026. La web original, `freefirearmsfx.com`, no se ha consultado; OpenGameArt aclara que no está afiliado al proyecto. Descarga: `Prepared SFX Library.7z`, 193.954.738 bytes, SHA-256 `cc1ab5a99a0a365105c7c5dd783f4b0b1fe90938114d3ceec53856bfe005f7d6`. **El archivo completo no se sube al repositorio.**
- **Archivos de origen usados**, según la hoja `Prepared Master Sheet.csv` incluida:

| Archivo | Descripción de la hoja | SHA-256 |
|---|---|---|
| `Mosin Nagant/M_21P.wav` | Mosin Nagant, cerrojo, 7,62 × 54, disparo, distancia cercana | `970ed2322ba61579dc8afaefb4f25e6ae791a3acb1e6e23372ea948cfe2a97b3` |
| `Mosin Nagant/M_26P.wav` | Igual, distancia media | `51261c62c8c1dce64cd700e948dda4794473797753457621b480eff54ba30445` |
| `Carl Gustav M45/G_31P.wav` | Carl Gustav M45, subfusil de 9 mm, disparo, distancia cercana | `5982c6c2fa44545b750ba6217ed57797a6a15c02f5c9943ac0e99e5f3ab2b158` |
| `Carl Gustav M45/G_20P.wav` | Igual, distancia media | `137630298417203c83f885402f1b5d10913c1b96ca0ad31fde50d30314bf3223` |
| `1917/B_24P.wav` | Springfield 1917, cerrojo, .30-06, disparo, distancia cercana | `6e0ec58bc70c39d68afdc7dc9e6d100ef6394eb7f4ab9671385d468b3b14b931` |
| `1917/B_16P.wav` | Igual, distancia media | `3ca70be2422b3ff36710952acb626f1dfef1c923e236c28474f8a77b7d229139` |
| `AK-47/C_28P.wav` | AK-47, 7,62 × 39, disparo suelto, distancia cercana | `e0934c1d79192d2216db62fdf6ab57bf9d5d585267af367a1cfb21f0972a537d` |
| `AK-47/C_31P.wav` | Igual, distancia media, último cartucho | `5c3261c3bdd7657fd07c141f1f683bef06c2e03da475f43f3943f755360a4994` |
| `1911/A_42P.wav` | Colt 1911, pistola semiautomática, .45, disparo, distancia cercana | `8e84438e771c157155a6a1ff47a6a7a7d81b6f39b185d41e426c57337a82254a` |
| `1911/A_34P.wav` | Igual, distancia media | `df95fc52049f3d1e4cf0a8c018fc0f0b4abded12de1d615a279422206c415935` |

- **Archivos importados**, en `game/Assets/Resources/Audio/Weapons/`. Son las dos primeras tomas de cada origen, en mono de 16 bits a 48 kHz, con pico a 0,8 y fundido final de 0,12 s:

| Archivo | Duración | SHA-256 |
|---|---|---|
| `RifleNear1.wav` | 1,4 s | `160408c741d40b225d46539ae1a2090e5b79a9cb0bff1655c7b70328f72865ff` |
| `RifleNear2.wav` | 1,4 s | `d925c2baa768313666685080754f1137727fb09c5cb9f60b9f65f329ecc0daf2` |
| `RifleFar1.wav` | 1,6 s | `63bc88a914cb4f2654b0579fe5df15a05dfc138048bed7823c23b1bc5582abeb` |
| `RifleFar2.wav` | 1,6 s | `9e089af4d133de7b92679e5a7c5349fffa157be110a857f285699216d7aacae2` |
| `SmgNear1.wav` | 0,55 s | `48a458ff05a959f87b704c17dd0f4b7072052c8c8b86ac848bb4d55618db705e` |
| `SmgNear2.wav` | 0,55 s | `0454296708a56d7b03560dd6e19561e94e4e8019d923c6c548c8b871c35c912a` |
| `SmgFar1.wav` | 0,75 s | `1075ec2cceb0d716e99d4d4279878bc45c2e65fdb088cf183e2abfadece031bc` |
| `SmgFar2.wav` | 0,75 s | `bfd9affffdeb41fa605e70267696ffc8055fa51005d62ecc0a6cd8c8b27e545a` |
| `CarbineNear1.wav` | 1,3 s | `d3acf7391a9f51698b079125ee745efd031555ce79929fee7a81ce2a9d4e2923` |
| `CarbineNear2.wav` | 1,3 s | `18d70e0004e285e704534d71cc27715f4c04ec0d56b45a58e1517b57d801a194` |
| `CarbineFar1.wav` | 1,5 s | `3b22563b539b6920caf24d5714bd3cca439e9d73a853136cad1ed9ebc1e357d7` |
| `CarbineFar2.wav` | 1,5 s | `dfd45bb862ae5d71e9960a2d1c2fcab8b4692969a3017652470bf776cfa63003` |
| `LmgNear1.wav` | 0,7 s | `2e1578781ae606fa8c3dd4a0f1864396a80d759cdcae33756a0f765a60cd16a3` |
| `LmgNear2.wav` | 0,7 s | `53192260b4397b5b4e5579217d8ae580a1e4173edd9cb51238c4167c3919d0d9` |
| `LmgFar1.wav` | 0,9 s | `355c58d1ab7e09fc0af466bb9f49e0cb6746ba569ffbcbbcd93d0d4de907b0cc` |
| `LmgFar2.wav` | 0,9 s | `7ccf224e3d2b2a68e881868bc395719b62e70d8f846b8763cfdf22df257a1231` |
| `PistolNear1.wav` | 0,8 s | `2d4e809617a1f76efe026c9fd261ef2e9de7ac2b4a613aa36d64496a4118c5d6` |
| `PistolNear2.wav` | 0,8 s | `ef43aaa3f2fad9c0f7be25af4375e133ba77f24515974aa07690ebbeee444f51` |
| `PistolFar1.wav` | 0,9 s | `8e40c32ade8c69a4acd7c9b65a48c0b5017590ace7e2f8925bcfa5a29bcb81f4` |
| `PistolFar2.wav` | 0,9 s | `49c4a8d51c9cc104ceaa1aa2200ad30e7e0c52bdc0e66ff9a87cd31bd9455397` |

Modificación del 2026-12-23 (bloque 3): en `CarbineFar2`, `CarbineNear1`, `RifleFar1`, `PistolFar1`, `ShotgunFar1` y `ShotgunFar2` se ha atenuado la cola tras el disparo, porque traía un segundo golpe audible como un disparo repetido. Mismo origen y licencia (CC0); los hash de las tablas son los de los archivos modificados.

- **Reproducción:** `py -3 -I tools/importar_disparos.py "<carpeta Prepared SFX Library>" game/Assets/Resources/Audio/Weapons`. Usa solo la biblioteca estándar y produce los mismos SHA-256.
- **Uso:** todas las armas, tanto del jugador como de los bots. Si falta alguna pareja de archivos, suena la síntesis de `BattleAudio`. Mezcla y volumen pendientes de revisión en Unity.
- **Aproximaciones sonoras, no grabaciones de las armas de 1936:**
  - **Mosin Nagant** → fusiles de cerrojo y visor. Se usó en la guerra.
  - **Carl Gustav M45** → subfusiles MP28 y Naranjero. Es posterior, pero también de 9 mm.
  - **Springfield 1917** → mosquetón y carabinas. Es de cerrojo y de la época, pero de otro calibre.
  - **AK-47 en tiro a tiro** → fusiles ametralladores DP y ZB 26. Es de calibre intermedio y muy posterior; se eligió porque la biblioteca no tiene ametralladoras de la época.
  - **Colt 1911** → pistola. Es de la época, pero de .45 en lugar de 7,63 o 9 mm Largo.

## `springyspringo-gun-reload-sounds` — cerrojo del fusil y cargador del subfusil

- **Autor:** SpringySpringo. **Licencia:** [CC0 1.0 Universal](https://creativecommons.org/publicdomain/zero/1.0/). La ficha dice «Free to use! But credit will be nice»; atribución registrada aquí. [Ficha de OpenGameArt](https://opengameart.org/content/gun-reload-sounds), consultada el 19-12-2026. Según el autor, son grabaciones de armas de airsoft.
- **Archivos de origen:**
  - `shotguncock_0.wav`, montaje de escopeta. SHA-256 `33e007321ba83301c861aef573f2c40b70bc62f8f24c0164877e6dd123e24371`.
  - `assaultriflereload1_0.wav`, recarga de fusil de asalto. SHA-256 `efb2d724d634eabe6ba8d3065686abca848bb7497d4d43a5e4aed5e5ea23016f`.
- **Archivos importados**, en `game/Assets/Resources/Audio/Weapons/`:

| Archivo | Corte del origen | SHA-256 |
|---|---|---|
| `RifleBoltOpen.wav` | montaje de escopeta, 0,03–0,205 s (tirón atrás) | `6cee3dfe1ee6501a9fb436c1ca92385b60114d544f5446d40290bb13ef92ede3` |
| `RifleBoltClose.wav` | montaje de escopeta, 0,205–0,46 s (empuje adelante) | `b79ecec224da4c845bd05ffc1347e09ed285a0df168920d990a6eca177a7c832` |
| `SmgMagOut.wav` | recarga, 0,13–0,40 s (cargador fuera) | `a00d3e2bc9e58351ef545b7c0db038951a87d4eca953229f41c5f0a220cda1c2` |
| `SmgMagIn.wav` | recarga, 1,02–1,19 s (cargador dentro) | `60191f1d00d0af9133ac82fc696e201acbcaef21a9b563776a4ac284e12cc13d` |
| `SmgCharge.wav` | recarga, 1,19–1,52 s (montar) | `a67526d992409be90c6564f252a0ff1e089dd1f882999a766782cfe07bfba025` |

- **Aproximación sonora:** son mecanismos de réplicas de airsoft, no de un Mauser, un Mosin, un MP28 ni un Naranjero. El montaje de escopeta sustituye al cerrojo porque es un deslizamiento de ida y vuelta.

## `bmaczero-gun-reload-sound-effects` — peine del fusil

- **Autor:** BMacZero. **Licencia:** [CC0 1.0 Universal](https://creativecommons.org/publicdomain/zero/1.0/). [Ficha de OpenGameArt](https://opengameart.org/content/gun-reload-sound-effects), consultada el 19-12-2026.
- **Archivos de origen:**
  - `clipload1.wav`. SHA-256 `1cdc10c50a26834ce7562a5f2925b9aa1118e3bb58a86fea80f34558bf2c5101`.
  - `clipload2.wav`. SHA-256 `a5441641e7e9ede24f3ac311642e06265c6f480e3b1ba4b92c19c81c3a5e4d86`.
- **Archivos importados:**
  - `RifleClip1.wav`: `clipload1.wav` completo. SHA-256 `fed9f35c72e7b0ca7e89f343ff3a11de66092e8334e9d76ab2fe9939b0e6120d`.
  - `RifleClip2.wav`: `clipload2.wav` completo. SHA-256 `3afc25ac0aebd2ab51796f253d1faf83c8f14b65d451a1434efb3df5765d2b4b`.

**Para los dos paquetes:** se convierten a mono de 16 bits a 44,1 kHz, con pico a 0,6 (por debajo de los disparos) y fundidos de 3 ms y 20 ms. Se regeneran con `py -3 -I tools/importar_recargas.py <carpeta con springy/ y bmac/> game/Assets/Resources/Audio/Weapons`. Si falta algún corte, la recarga de esa arma vuelve a la síntesis. Mezcla pendiente de revisión en Unity.

## F03-040 — disparos de la escopeta y la carabina de palanca; cartucho suelto

Proceden de las dos fuentes CC0 ya registradas arriba: `free-firearm-sound-library` (Ben Jaszczak y su equipo) y `bmaczero-gun-reload-sound-effects` (BMacZero). Se tratan igual que el resto: las dos primeras tomas, en mono de 16 bits y con pico normalizado. Se regeneran con `tools/importar_disparos.py` y `tools/importar_recargas.py`.

| Origen | Descripción | SHA-256 del origen |
|---|---|---|
| `Model 12/K_22P.wav` | Winchester Model 12, escopeta de corredera, calibre 12, distancia cercana | `ea19e9a0be4686054847a58b0a43f6be82fbe65345489f41aa02dbcf166d34d0` |
| `Model 12/K_17P.wav` | Igual, distancia media | `df18e60e5742bc18373ff46e5c471ef71849b138120d165f26104b249679ace0` |
| `Model 1894/L_23P.wav` | Winchester 1894, carabina de palanca, distancia cercana | `e2309b40f71f419e49566d0048001d3907de509accd5b6722eb5d11fa648ef3c` |
| `Model 1894/L_17P.wav` | Igual, distancia media | `f2d381043f74967786367d2b23f68a6d5a3fe74c26ff4d3a00002ab05e913117` |
| `bmac/singlebullet1.wav` | Un cartucho entrando | `422bb2b92072cf8ecb77fda83e70d27bdcb7fa8cee33415ef66985a8cc14dde2` |

| Archivo importado | SHA-256 |
|---|---|
| `ShotgunNear1.wav` | `4cf73f9216d89de7c062e8d0d662e0ab51c6baa1ee1df3ba6461093162aa25c4` |
| `ShotgunNear2.wav` | `d3d9ffbf6806b014ac5e5c0020f043d449d1308537fccf38ae186e8e514b7756` |
| `ShotgunFar1.wav` | `84393ea60c409f170a6521dd81feb53661713b8af29996f3542246ec05a3bb58` |
| `ShotgunFar2.wav` | `761c10f7cb94a608f745940e19dd97d5e24fb7965105710276257a8ac2308af6` |
| `LeverNear1.wav` | `ecc7c3b335a037b52684c7758822b987a9bc10cc3b69f0207cd8d6f96655ec88` |
| `LeverNear2.wav` | `e952873bf655f2cd1b0c6c85715d2eced6d7358394d66d6fee5aaae0f0cdefb3` |
| `LeverFar1.wav` | `40b037ffd6ec11daa171b549c8ed2f87433f2237dd9a9ba4b1ab3fda8e8ca306` |
| `LeverFar2.wav` | `c37a444bd094439beb46e6d31cd1f197b9bd87b52dc30030ad9f054e80cf66ec` |
| `ShellIn.wav` | `5d6dce4489209ba6f3f995ecc72c74493ed96c8f804c0a49cb9ab5cb07f33117` |

**Aproximación:** ni la escopeta ni la carabina de palanca son armas documentadas de un bando concreto en 1936. Son invenciones jugables con sonido de modelos de la época (1912 y 1894). Los modelos 3D están hechos por código en `Gunsmith`, sin recursos externos.

## `edificios-rurales` — doce edificios de diseño propio

- **Autoría:** modelos originales del proyecto, generados por código con `tools/blender/edificios_rurales.py`. No parten de modelos de terceros.
- **Archivos:** `art/edificios_rurales/*.blend` y `game/Assets/Resources/Galeria/Edificios/Edificios_Rurales__*.fbx`: escuela, ermita, horno de pan, herrería, lavadero, palomar, bodega excavada, cuartel rural, masada con torre, transformador, paridera y fortín.
- **Texturas:** las de `acabados-modelos` (siguiente ficha).
- **Uso:** solo en la Galería. Son edificios genéricos, no reproducciones de lugares concretos. Pendiente comprobar el aspecto en Unity.

## `acabados-modelos` — texturas de edificios, soldados y utilería

- **Archivos:** `game/Assets/Resources/Acabados/*.jpg`, 14 texturas de 1024 × 1024 que se repiten sin costura. Las genera `tools/blender/acabados.py`; las carpetas `.fbm` de la Galería llevan copias.
- **Diseño propio, calculadas por código sin imágenes ajenas:** `mamposteria`, `silleria`, `caliza`, `tierra`, `hormigon`, `balasto` y `paja`.
- **Derivadas de Poly Haven (CC0 1.0), ya registradas en este documento:** `cal_blanca`, `cal_ocre`, `cal_rosada` y `cal_tierra` (de `PolyHavenPlaster`), `madera` (de `PolyHavenTimber`), `teja` (de `roof_09_diff_1k`) y `empedrado` (de `PolyHavenCobbles`). Se han corregido color y contraste, y en la madera se han regularizado las tablas.
- **Uso:** Galería y casas aragonesas de la partida (`BattlefieldView.Aragonesa.cs`). Pendiente comprobar el aspecto en Unity.

## `aren-graficos` — relieve, asfalto, hojas y sombreadores

- **Archivos:** `Acabados/n_*.jpg`, `asfalto.jpg`, `ruido.jpg`, `hojas.png`, `hierba.png` y `game/Assets/Resources/Grafica/*.shader`.
- **Autoría:** originales del proyecto, por código (`tools/texturas_relieve.py`). Los `n_*` se calculan a partir de las texturas de `acabados-modelos` y heredan su origen (CC0 o propio).

## `aren-real` — cartografía del casco de Arén

- **Pasajes cubiertos (23-12-2026):** rótulos «PJE» leídos en el servicio WMS de la Dirección General del Catastro.
- **Archivos:** `aren_real.scenario`, `aren_real_casco.inc`, `aren_real_relieve.inc` y `game/Assets/Resources/Aren/` (`valle.txt`, `cubierta_cerca.txt`, `cubierta_lejos.txt` y `afueras.txt`; la cubierta y el arbolado se leen en la ortofoto PNOA del IGN, CC BY 4.0, sin incluir la imagen), generados por `tools/escenario_aren_real.py`.
- **Edificios, plantas, año, parcelas y vía pública:** Dirección General del Catastro. Datos descargados en diciembre de 2026 y modificados: recorte, simplificación, retirada de lo posterior a 1936 y alturas estimadas por número de plantas. No se incluyen números de portal ni referencias catastrales.
- **Relieve:** modelo digital del terreno, CC BY 4.0 ign.es. Remuestreado cada 2 m en el pueblo y cada 40 m en el valle.
- **Cuatro tejados que el Catastro no trae:** contornos del Instituto Geográfico Nacional a través de Overture Maps, ODbL 1.0. Un quinto, leído en la ortofoto PNOA (CC BY 4.0 ign.es). Consulta: 23-12-2026.
- **`docs/evidence/revision-aren/manzanas-sobre-ortofoto.jpg`:** ortofoto PNOA, CC BY 4.0 ign.es, con contornos del Catastro encima.
- **Calles y caminos:** © colaboradores de OpenStreetMap, ODbL 1.0 (https://www.openstreetmap.org/copyright). Lo derivado de esos datos conserva esa licencia.
- **No se ha usado** código de `noentiendox/pueblo-3d`, cuya licencia no permite uso comercial.
- **Diseño propio:** el dibujo de fachadas, tejados, muebles y árboles, por código en `BattlefieldView.Pueblo.cs`, con las texturas de `acabados-modelos`.

## `originales-blender` — fuentes de edificios, soldados, equipo y animaciones

- **Autoría:** modelos y animaciones del proyecto Frente 1936, hechos en Blender 5.3.1. Una revisión del 23-12-2026 no encontró en ellos rastros de paquetes de terceros. Texturas: las CC0 ya registradas aquí y las propias de `acabados-modelos`, enlazadas con ruta relativa.
- **Archivos:** los `.blend` y `.json` de `art/`. De las armas valen solo los de `art/armas`: los 43 originales anteriores que sustituyen no se publican. Los guiones de `tools/blender/animaciones` y parte de `exportar_galeria.py` aún nombran algunos de esos archivos antiguos, así que no se pueden volver a ejecutar enteros desde una copia limpia del repositorio.
- **Uso:** fuente de los FBX de `game/Assets/Resources/Galeria`.

## `muros-aren` — mampostería, revoco y ladrillo de Arén

- **Archivos:** `game/Assets/Resources/Foto/{,n_,m_}mamposteria_aren.jpg` , `{,n_,m_}revoco_aren.jpg` y `{,n_,m_}ladrillo_aren.jpg`, generados por `tools/texturas_aren.ps1`.
- **Autoría:** diseño propio por código (forma, color y junta de las piedras). También el aparejo del ladrillo. El grano sale de las texturas `caliza` y `roca` de `foto-aren` (rock_face_03, CC0 1.0).
- **Referencia:** el aspecto general se miró en Street View. No contienen ni derivan de ninguna imagen de Google.

## `foto-aren` — materiales fotográficos de Arén

- **Fuente:** [Poly Haven](https://polyhaven.com), descargados a 2K el 23-12-2026 con permiso del usuario. **Licencia:** [CC0 1.0 Universal](https://creativecommons.org/publicdomain/zero/1.0/) para todos; atribución voluntaria, registrada aquí.
- **Uso:** `game/Assets/Resources/Foto/`. **Modificaciones** (`tools/texturas/foto_aren.py`): tamaño y tono ajustados; oclusión, rugosidad y altura reunidas en una imagen (`m_`); hojas e hierba recortadas y recolocadas en un atlas. La cal mezcla dos materiales.
- **Revisión:** vistos en el visor propio; pendiente de ver en Unity.

| Recurso | Uso | Autoría | MD5 del color original |
|---|---|---|---|
| [castle_wall_slates](https://polyhaven.com/a/castle_wall_slates) | mampostería | Rob Tuytel | `abec73c50e2f2052d9c92f7ac10b8dbd` |
| [medieval_blocks_05](https://polyhaven.com/a/medieval_blocks_05) | sillarejo | Rob Tuytel | `fa2191fcd11a80eb189a2e65de893760` |
| [rock_face_03](https://polyhaven.com/a/rock_face_03) | caliza y roca | Dario Barresi y Rico Cilliers | `657add9e8a8dffaeed19bdfc58078b59` |
| [clay_roof_tiles_02](https://polyhaven.com/a/clay_roof_tiles_02) | teja | Amal Kumar | `0a1350644116c58a19908b22f569bf8e` |
| [weathered_brown_planks](https://polyhaven.com/a/weathered_brown_planks) | madera | Dimitrios Savva y Rico Cilliers | `31317a56abbee4fbf7018d9f41180827` |
| [cobblestone_floor_08](https://polyhaven.com/a/cobblestone_floor_08) | empedrado | Rob Tuytel | `56404e8a3cdf04c8697dbbc7f9ddd65c` |
| [dry_ground_rocks](https://polyhaven.com/a/dry_ground_rocks) | tierra | Rob Tuytel | `3106a1157ea4c6823b78494988ac0269` |
| [forrest_ground_01](https://polyhaven.com/a/forrest_ground_01) | pasto | Rob Tuytel | `18fa30c294be21805159ca6e73a5e5fa` |
| [aerial_grass_rock](https://polyhaven.com/a/aerial_grass_rock) | campo lejano | Rob Tuytel | `024018554c0002620127749d1f585f3d` |
| [asphalt_02](https://polyhaven.com/a/asphalt_02) | asfalto | Rob Tuytel | `336af399fd98a39ab986d8b3bf73b4ff` |
| [pine_bark](https://polyhaven.com/a/pine_bark) | corteza | Dimitrios Savva | `d10980446d36a65a73081cf61bc84992` |
| [white_rough_plaster](https://polyhaven.com/a/white_rough_plaster) | cal | Rob Tuytel | `e58c989d3b5452588a31b1d249d4e7e9` |
| [plastered_wall_04](https://polyhaven.com/a/plastered_wall_04) | desconchados de la cal | Rob Tuytel | `895416a6d0f0b41c8a53a3436bed5a05` |
| [island_tree_02](https://polyhaven.com/a/island_tree_02) | hojas de encina, chopo y almendro (`hojas.png`) | Rob Tuytel y Rico Cilliers | `3210126439a8423b3caba28de0f3c25f` |
| [shrub_03](https://polyhaven.com/a/shrub_03) | hojas (`hojas.png`) | Rico Cilliers | `27f9a6beb620a60bd5036e8d3bfff0af` |
| [shrub_02](https://polyhaven.com/a/shrub_02) | hojas de boj (`hojas.png`) | Rico Cilliers | `c236bcd930367aa3a96efa01e0e503be` |
| [grass_medium_01](https://polyhaven.com/a/grass_medium_01) | hierba (`hierba.png`) | Rob Tuytel y Rico Cilliers | `000814eb2149add70695cf71bfb52c4b` |

## Plaza Mayor de Arén: cinco materiales de Poly Haven

- **Fuente:** [Poly Haven](https://polyhaven.com), descargados a 4K el 24-12-2026 con permiso del usuario. **Licencia:** [CC0 1.0 Universal](https://creativecommons.org/publicdomain/zero/1.0/).
- **Archivos:** `game/Assets/Resources/Foto/{,n_,m_}NOMBRE.jpg`. **Modificaciones** (`tools/texturas/plaza_aren.ps1`): tamaño, luz media, tono y contraste; oclusión, aspereza y altura reunidas en `m_`.

| Original | Uso | MD5 del color original |
|---|---|---|
| [stone_pathway](https://polyhaven.com/a/stone_pathway) | `losa_aren` | `1bde937655850878e0a05eda0a9d9526` |
| [pavement_04](https://polyhaven.com/a/pavement_04) | `adoquin_aren` | `331177b0d18889ac91555d7be7f85dad` |
| [weathered_planks](https://polyhaven.com/a/weathered_planks) | `tabla_aren` | `8b6cf9442022646e8d94797afcc808cf` |
| [rock_face_03](https://polyhaven.com/a/rock_face_03) | `sillar_aren` | `50105980b509029b9040f43b1f6ddc71` |
| [painted_plaster_wall](https://polyhaven.com/a/painted_plaster_wall) | `cal_plaza_aren` | `7db04e0e455152cf79e112f5852c973d` |

## Horizonte de Arén hasta Berganuy

- **Relieve:** MDT25, [CC BY 4.0 ign.es](https://www.ign.es), por el WCS de `servicios.idee.es`, 24-12-2026. Remuestreado a 20 m en `Resources/Aren/valle.txt`.
- **Casas y caminos de Berganuy y Sobrecastell:** © colaboradores de [OpenStreetMap](https://www.openstreetmap.org/copyright), ODbL, por Overpass, 24-12-2026. En `Resources/Aren/afueras.txt`.
- **Mapa jugable `aren_grande` (Arén, Berganuy y Sobrecastell):** las mismas dos fuentes, en `Scenarios/aren_norte.inc`, `aren_oeste.inc`, `aren_grande*.inc` y `Resources/Aren/rayas.txt`; relieve remuestreado a 2 m. Lo derivado de OpenStreetMap conserva la ODbL. Sustituye a `aren_sobrecastell` y `aren_berganuy`, retirados. Alturas, fachadas, uso de cada edificio, cuál es la iglesia de Berganuy, fuente vieja, lavadero, puente, gasolinera, rótulos (genéricos, sin marcas), campos, muros y rocas son inventados o aproximados. Google Maps y Street View solo se miraron; no se copió ni se calcó nada.
- **Camión, coche, moto y bicicleta:** originales del proyecto, por código (`BattlefieldView.Camion.cs`, `BattlefieldView.Ligeros.cs`). El modelo importado `Vega/VegaVintage*` ya no se usa; se conserva con su licencia CC0.
- **Modelos de armas:** originales del proyecto, generados con `tools/armas/fabricar.py`. Sin mallas ajenas.

## Avión, tanque, hangar y manga de viento (25-12-2026)

- **Autoría:** originales del proyecto, por código (`game/Assets/Scripts/BattlefieldView.Aerodromo.cs`). Sin modelos, texturas ni marcas de terceros.
- **Certeza histórica:** genéricos de los años treinta, no reproducen un modelo concreto. La pista es inventada.

## Vehículos de combate, lanzacohetes, minas y destrozos (25-12-2026)

- **Autoría:** originales del proyecto. Lanzacohetes, mina, cohete, paracaídas, ruinas, hoyos y tocones, por código (`Gunsmith`, `HeldWeapon.Equipo`, `BattlefieldView.Acorazados.cs`, `BattlefieldView.Destrozos.cs`); `Resources/Grafica/Hoyo.shader`; iconos `Resources/UI/Armas/lanzacohetes.png` y `Resources/UI/ArmasColor/lanzacohetes.png`, dibujados con un programa propio. Sin material de terceros.
- **Certeza histórica:** el lanzacohetes es un **anacronismo aceptado por jugabilidad**: no hubo armas así en la guerra de 1936 a 1939 (el bazuca es de 1942). Las minas antitanque de serie, los paracaidistas de emergencia y el reparto de tanques y aviones por bando son también licencias de juego. Las franjas de color de tanques y aviones solo sirven para distinguir los bandos.

## Cañón de posición (25-12-2026)

- **Identificador:** `BattlefieldView.Canon.cs` (afuste, rueda, tubo y distintivos). **Autor:** proyecto Frente 1936, modelado por código. **Licencia:** la del proyecto. **Fuente:** ninguna externa; reutiliza los materiales y sonidos del tanque ya registrados.
- **Certeza histórica:** modelo genérico de los años treinta, no representa una pieza concreta. Que hubiera un cañón en el castillo de Arén es **inventado por jugabilidad**.

## `aren-recintos` — fuente vieja, cementerio y polideportivo de Arén

- **Archivos:** `Scenarios/aren_fuente.inc`, `aren_cementerio.inc`, `aren_polideportivo.inc` (generados por `tools/aren_recintos.py`) y `BattlefieldView.Recintos.cs`.
- **Contornos del cementerio y del polideportivo:** © colaboradores de [OpenStreetMap](https://www.openstreetmap.org/copyright), ODbL. Lo de dentro (nichos, tumbas, cipreses, pista, piscina) es inventado: no se encontraron fotos.
- **Fuente vieja:** diseño propio por código, a ojo, tras mirar fotografías publicadas. No se descargó ni copió ninguna. Se consultaron [el Ayuntamiento de Arén](https://www.xn--arn-cma.es/font-vella), [una crónica de la ruta de los dinosaurios](https://www.santiagonoguero.es/aren-ruta-de-los-dinosaurios/) y la ficha del [SIPCA](https://www.sipca.es). Medidas aproximadas.
- **Revisión:** 25-12-2026.

## `aren-texturas-propias` — revocos, asfalto, hojas y chapa

- **Archivos:** `game/Assets/Resources/Foto/{,n_,m_}revoco_liso_aren.jpg`, `revoco_tosco_aren`, `revoco_viejo_aren`, `asfalto_aren`; `hojas_aren.png`; `n_chapa.jpg` y `m_chapa.jpg`. Los genera `tools/texturas/nuevas_aren.ps1`.
- **Revocos y chapa:** originales del proyecto, hechos por código (ruido). Sin fuente externa.
- **Asfalto:** trozos sin grietas recolocados de [asphalt_02](https://polyhaven.com/a/asphalt_02) (Rob Tuytel, CC0), que ya estaba en el proyecto.
- **Hojas:** dibujadas por código dentro de la silueta de las ramas de `hojas.png` (island_tree_02, shrub_02 y shrub_03, CC0).
- **Fachadas:** criterio tomado mirando una fotografía de la Plaza Mayor publicada en [DescubreHuesca](https://descubrehuesca.com). No se copió la imagen ni se usa en el juego.
- **Revisión:** 25-12-2026.

## `soldados-caras-propias` — caras, cuerpos y retratos de clase

- **Archivos:** forma por código en `game/Assets/Editor/Escultor.cs` y `MallaFina.cs`; `game/Assets/Resources/UI/Heroes/*.png`, capturados en el propio juego.
- **Autoría:** originales del proyecto. Caras inventadas; no representan a nadie real. Sin material de terceros nuevo.
- **Revisión:** 25-12-2026.

## `polyhaven-v2` — superficies, modelos y cielos de los mapas v2

- **Fuente y licencia:** [Poly Haven](https://polyhaven.com), CC0 en todo su catálogo ([licencia](https://polyhaven.com/license)). No exige atribución. Consultados y descargados el 25-12-2026 con `tools/recursos/descargar_polyhaven.py`, huellas MD5 comprobadas.
- **Modificaciones:** las hace `game/Assets/Editor/PolyHavenImportador.cs`. Superficies: luz media y viveza ajustadas; oclusión, aspereza y altura juntas en `m_*`. Modelos: malla reducida, foto a 1K. Cielos: solo la mitad de arriba, de HDR a JPG.

| Archivo del juego | Recurso | Autor |
|---|---|---|
| `Foto/{,n_,m_}piedra_v2.jpg` | [rustic_stone_wall](https://polyhaven.com/a/rustic_stone_wall) | Dimitrios Savva |
| `Foto/{,n_,m_}canto_v2.jpg` | [cobblestone_floor_08](https://polyhaven.com/a/cobblestone_floor_08) | Rob Tuytel |
| `Foto/{,n_,m_}barro_v2.jpg` | [brown_mud_leaves_01](https://polyhaven.com/a/brown_mud_leaves_01) | Rob Tuytel |
| `Foto/{,n_,m_}quemado_v2.jpg` | [burned_ground_01](https://polyhaven.com/a/burned_ground_01) | Rob Tuytel |
| `Foto/{,n_,m_}cascotes_v2.jpg` | [rubble](https://polyhaven.com/a/rubble) | Amal Kumar |
| `Poli/caja_guerra.bytes`, `caja_abierta.bytes`, `Foto/*caja_guerra.jpg` | [old_military_crate](https://polyhaven.com/a/old_military_crate) | Jack Mavar |
| `Poli/caja_madera.bytes`, `Foto/*caja_madera.jpg` | [wooden_crate_01](https://polyhaven.com/a/wooden_crate_01) | James Ray Cock |
| `Poli/tonel.bytes`, `Foto/*tonel.jpg` | [wine_barrel_01](https://polyhaven.com/a/wine_barrel_01) | James Ray Cock |
| `Poli/tronco.bytes`, `Foto/*tronco.jpg` | [dead_tree_trunk](https://polyhaven.com/a/dead_tree_trunk) | Rob Tuytel |
| `Poli/penasco.bytes`, `Foto/*penasco.jpg` | [rock_face_01](https://polyhaven.com/a/rock_face_01) | Dario Barresi |
| `Cielo/despejado.jpg` | [fouriesburg_mountain_cloudy](https://polyhaven.com/a/fouriesburg_mountain_cloudy) | Dimitrios Savva, Jarod Guest |
| `Cielo/cubierto.jpg` | [overcast_soil_puresky](https://polyhaven.com/a/overcast_soil_puresky) | Jarod Guest, Sergej Majboroda |
| `Cielo/noche.jpg` | [rogland_moonlit_night](https://polyhaven.com/a/rogland_moonlit_night) | Greg Zaal |
| `Cielo/atardecer.jpg` | [farm_sunset](https://polyhaven.com/a/farm_sunset) | Dimitrios Savva, Jarod Guest |

- **Descargados y sin usar** (no están en el repositorio): clay_roof_tiles_02 (Amal Kumar) y shrub_04 (Rico Cilliers).
- **Certeza histórica:** ninguna. La caja militar lleva marcas genéricas, no de la guerra de 1936. El empedrado sustituye en los v2 a la losa que imitaba la Plaza Mayor de hoy.
- **Revisión:** 25-12-2026.

## `yute-v2` — arpillera de los sacos de los mapas v2

- **Archivos:** `game/Assets/Resources/Foto/{,n_,m_}yute_v2.jpg`. Dibujados por código con `tools/texturas/yute_v2.ps1`; original del proyecto, sin fuentes externas. 26-12-2026.
