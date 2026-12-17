> Investigación de recursos, 17-12-2026. Estado: PROPUESTA. Ningún recurso de esta lista se ha integrado todavía. Cada integración debe registrarse en [ASSET_LICENSES.md](../ASSET_LICENSES.md).

# Assets gratuitos candidatos para Frente1936 (FPS low poly, Guerra Civil, Unity 6)

Verificado el 2026-12-17 abriendo las fichas oficiales (curl/WebFetch). "Verificado" = leido en la ficha. Lo que no pude comprobar se marca **NO VERIFICADO**.

## AVISOS GENERALES (leer primero)

1. **Quaternius: contradiccion entre fichas y licencia.** Cada ficha de pack dice "License CC0", pero https://quaternius.com/license.html (texto actual) dice: "You just can't resell or redistribute the assets themselves as assets." y en 3a): no se puede "extract, repackage, sublicense, sell, or otherwise redistribute the Assets (in original or modified form) as a standalone asset, asset pack... whether alone or bundled with other assets". Anade: "It does not restrict distributing a completed Product that merely incorporates the Assets". Un repo publico de un juego es, razonablemente, un "Product"; pero un repo con los FBX/OBJ sueltos en una carpeta, o un `.unitypackage` con ellos, podria leerse como redistribucion de assets. **Recomendacion:** (a) preferir Kenney/OGA CC0 puros donde haya alternativa; (b) con Quaternius, integrarlos dentro del proyecto Unity (prefabs/escenas), no incluir los ZIP originales ni carpetas "raw", y escribir a Quaternius (contacto indicado en su página de licencia) para confirmar que el repo cuenta como Product. Esta es una zona gris, no una prohibicion clara.
2. **Kenney: enlaces de descarga.** El boton "Download" no apunta a un ZIP estatico. La pagina llama a `https://kenney.nl/download-link/<hex>` donde `<hex>` = hex ASCII de `assets/<slug>`; devuelve JSON con una URL firmada que caduca (verificado: `{"url":"https://kenney.nl/download/<hex>/<firma>?expires=..."}`). Requiere cabecera `Referer: https://kenney.nl/assets/<slug>` y `Accept: application/json`. Reproducible:
   `h=$(printf "assets/castle-kit" | xxd -p | tr -d '\n'); curl -s -H "Referer: https://kenney.nl/assets/castle-kit" -H "Accept: application/json" https://kenney.nl/download-link/$h` -> abrir el campo `url`. Alternativa: boton de la ficha (hay "Continue without donating"). Licencia Kenney: todas las fichas listadas muestran "CC0 License" con enlace a creativecommons.org/publicdomain/zero/1.0/. Formatos de los kits 3D de Kenney: la ficha no los lista; habitualmente FBX/OBJ/GLB (**NO VERIFICADO**; comprobar al descargar).
3. **OpenGameArt** bloquea WebFetch (403) pero responde a curl con User-Agent normal. Las URL de ZIP de abajo salen del HTML de cada ficha. Algunas fichas OGA llevan varias licencias; solo cuento las que permiten el uso.
4. Kenney "Particle Pack" ya integrado: no se repite.
5. No se encontro ningun modelo CC0/CC-BY gratuito especifico de Mauser 98/mosqueton, DP-28, MP28/Bergmann ni uniforme republicano/nacional de 1936. Habra que usar sustitutos genericos (Lee-Enfield, Mosin, ametralladora generica) o modelar los especificos (Blender) a partir de los CC0 como base.

---

## 1. Pueblo rural / edificios / muros / vegetacion

| Nombre | Autor | Ficha | Descarga | Version/fecha | Licencia verificada | Formato | Piezas utiles y uso | Encaje 1936 |
|---|---|---|---|---|---|---|---|---|
| Medieval Village Pack | Quaternius | https://quaternius.com/packs/medievalvillage.html | Carpeta Drive (boton Download): https://drive.google.com/drive/folders/18T92VcNldHG0ugWo1u0hSJGDLua-n7o5?usp=sharing | n/d | Ficha: "License CC0"; ver AVISO 1 | FBX, OBJ, Blend (44 modelos) | Casas, iglesia, molino, establo, carro, pozo, vallas: pueblo, iglesia, ayuntamiento, patios, props | **Bueno.** Piedra/madera sin fantasia obvia; casas medievales rurales pasan por pueblo de Castilla/Aragon con retexturizado (encalado, teja). Evitar torres/elementos muy "fantasy". |
| Medieval Village MegaKit (version Standard gratuita) | Quaternius | https://quaternius.com/packs/medievalvillagemegakit.html | https://quaternius.itch.io/medieval-village-megakit | n/d | Ficha: "CC0 (Public Domain)... Free to use in personal, educational and commercial projects". Version Standard = parte gratuita | FBX, OBJ, glTF, Blend (304 piezas modulares; solo parte en Standard) | Paredes, suelos, escaleras, tejados, puertas, ventanas, enredaderas: casas modulares, ayuntamiento, escuela | **Muy bueno** para construir edificios propios a medida; estetica medieval europea sobria. Standard incompleto: verificar que traiga lo necesario. |
| Modular Medieval Building Pack | Quaternius | https://quaternius.com/packs/modularmedievalbuildings.html | https://drive.google.com/drive/folders/1WCmnrS1fYQLYfRwztVErgAOyWXdJiVIo?usp=sharing | n/d | Ficha: "CC0" | FBX/OBJ/Blend (contar: **NO VERIFICADO**) | Edificios modulares | Complementa al anterior |
| Farm Buildings Pack | Quaternius | https://quaternius.com/packs/farmbuildings.html | https://drive.google.com/drive/folders/1gdZ39vcLML_ULU5sHirkKQ-gEkk458Ak?usp=sharing | n/d | Ficha: "License CC0" | FBX, OBJ, Blend (13 modelos) | Granjas, graneros, silos: cortijos, puesto sanitario rural, patios | Bueno, neutral |
| Ultimate Modular Ruins Pack | Quaternius | https://quaternius.com/packs/ultimatemodularruins.html | https://drive.google.com/drive/folders/1ETp2ldaHaP0BkS4FBmkT-g9Yf88T_cIX?usp=sharing | n/d | Ficha: "License CC0" | FBX, OBJ, Blend (90 modelos) | Muros rotos, arcos, columnas: edificios bombardeados, cobertura, muros | Bueno para ruinas/bombardeo; algo de aire "dungeon" |
| Fantasy Town Kit | Kenney | https://kenney.nl/assets/fantasy-town-kit | `https://kenney.nl/download-link/6173736574732f66616e746173792d746f776e2d6b6974` (ver AVISO 2) | v2.0, 3-ago-2025 (orig. 3-jun-2022) | "CC0 License" (enlace a CC0 1.0) | formato **NO VERIFICADO** (160 assets) | Muros, casas, tejados, ventanas, puertas, vallas: pueblo base | Medio-bueno: estilo plano muy simple; "fantasy" solo en el nombre (etiquetas medieval/wall/town/building) |
| Castle Kit | Kenney | https://kenney.nl/assets/castle-kit | `https://kenney.nl/download-link/6173736574732f636173746c652d6b6974` | v2.0 | "CC0 License" (75 assets) | NO VERIFICADO | Muros de piedra, puertas, torres: muros de patio, campanario (adaptar), fortines | Medio: castillo, util para muros y tapias |
| Nature Kit | Kenney | https://kenney.nl/assets/nature-kit | `https://kenney.nl/download-link/6173736574732f6e61747572652d6b6974` | 29-abr-2020 | "CC0 License" (330 assets) | NO VERIFICADO | Arboles, arbustos, rocas, troncos | Bueno, neutral |
| Modular Buildings | Kenney | https://kenney.nl/assets/modular-buildings | `https://kenney.nl/download-link/6173736574732f6d6f64756c61722d6275696c64696e6773` | v2.1 | "CC0 License" (100 assets) | NO VERIFICADO | Edificios modulares (probablemente urbanos); revisar si hay estilo valido | Por comprobar |
| Survival Kit | Kenney | https://kenney.nl/assets/survival-kit | `https://kenney.nl/download-link/6173736574732f737572766976616c2d6b6974` | v2.0 | "CC0 License" (80 assets) | NO VERIFICADO | Cajas, barriles, tiendas, fogatas: campamentos, puestos sanitarios | Bueno |
| Ultimate Nature Pack | Quaternius | https://quaternius.com/packs/ultimatenature.html | https://drive.google.com/drive/folders/1-Kl0L_Jg8awbh0S5T-z3zxh4mVlnxTpa?usp=sharing | n/d | "License CC0" | FBX, OBJ, Blend (150 modelos) | Arboles, arbustos, rocas, hierba, flores: vegetacion y rocas | Bueno; para olivos usar arboles bajos y retocar |
| Stylized Nature MegaKit (Standard) | Quaternius | https://quaternius.com/packs/stylizednaturemegakit.html | https://quaternius.itch.io/stylized-nature-megakit | n/d | Ficha: "CC0" | FBX, OBJ, glTF, Blend (116 modelos) | 40 arboles, 35 plantas, 27 rocas, hierba | Estilo "Ghibli" mas colorido: menos neutro |
| Modular Village (coleccion) | Keith at Fertile Soil Productions | https://opengameart.org/content/modular-village | https://opengameart.org/sites/default/files/modular_village_collection.zip | n/d | OGA: "License(s): CC0" | **NO VERIFICADO** (0,65 MB) | Casas, barriles, cajas | Medio |
| Medieval Church | Daniel Andersson | https://opengameart.org/content/medieval-church | https://opengameart.org/sites/default/files/75990_Church1Upload_blend.zip | n/d | OGA: "CC0" (nota: sin credito obligatorio, "would be nice") | Blend (9,2 MB) | Iglesia: iglesia/ermita del pueblo | Medio; convertir de Blend a FBX para Unity |
| Medieval Church Interior | AnyRPG | https://opengameart.org/content/medieval-church-interior | https://opengameart.org/sites/default/files/church.blend | n/d | OGA: "CC0" | Blend (9,7 MB) | Interior de iglesia (bancos, altar): ver notas de contenido **NO VERIFICADO** | Bueno si se retoca |
| Medieval House Pack / Old Medieval House | Daniel Andersson / Spiral | https://opengameart.org/content/medieval-house-pack , https://opengameart.org/content/old-medieval-house | .../75519_House1Upload_blend.zip (y House2, House3) ; .../Old_Medieval_Shack_House_.7z | 2014 / 2019 | OGA: "CC0" ambos | Blend / 7z | Casas sueltas | Medio; "Old Shack" muy rustica |

Kits "ciudad" Kenney (City Kit Suburban/Commercial/Roads, 2.0-2.2, CC0) son de epoca moderna: descartar salvo carreteras.

## 1b. Escombros, bombardeo, defensas (WWI/WWII compatibles con 1936)

| Nombre | Autor | Ficha | Descarga | Licencia verificada | Formato | Uso | Encaje |
|---|---|---|---|---|---|---|---|
| Destroyed City Assets | Fleurman | https://opengameart.org/content/destroyed-city-assets | https://opengameart.org/sites/default/files/Destroyed_City_Assets.zip | OGA: "CC0" | **NO VERIFICADO** (12,9 MB) | Edificios y escombros: bombardeo | Bueno (posbelico/moderno: revisar) |
| Simple Sandbags | JamesWhite | https://opengameart.org/content/simple-sandbags | https://opengameart.org/sites/default/files/sandbag_model_1.zip | "CC0" | zip 132 KB | Sacos de arena: trincheras, puestos | **Muy bueno** |
| Barbed Wire | JamesWhite | https://opengameart.org/content/barbed-wire | https://opengameart.org/sites/default/files/barbed_wire_double_sided_model.zip | "CC0" | zip 226 KB | Alambrada | **Muy bueno** |
| Free Wooden Crates / Weapon Box pack | varios | https://opengameart.org/content/free-wooden-crates | (ver ficha) | no revisado: **NO VERIFICADO** | - | Cajas de municion | Revisar licencia |
| Low Poly Cart | xTerryx | https://opengameart.org/content/low-poly-cart | https://opengameart.org/sites/default/files/cart_model.blend (+colors.png) | "CC0" | Blend | Carro | Bueno |
| Destroyed Walls | LFA | https://opengameart.org/content/destroyed-walls-3d-models | https://opengameart.org/sites/default/files/destroyedwalls_by_lfa.zip | **CC-BY 3.0** (atribucion a LFA) | zip 3,4 MB | Muros destruidos | Muy bueno, con atribucion |
| 3D Apocalyptic Building / City | Majadroid | https://opengameart.org/content/3d-apocalyptic-building-city-cc0 | https://opengameart.org/sites/default/files/lowpoly-apocalyptic-buildings-by-majadroid.zip | "CC0" | FBX+Blend (38 MB; descarga algo grande: no descargado) | Edificios en ruinas | Medio (estetica moderna) |

## 2. Interiores

| Nombre | Autor | Ficha | Descarga | Licencia | Formato | Uso | Encaje |
|---|---|---|---|---|---|---|---|
| Ultimate House Interior Pack | Quaternius | https://quaternius.com/packs/ultimatehomeinterior.html | https://drive.google.com/drive/folders/1SNK9PwPi8xqqxmpU5xEZeiQjB26C1oX6?usp=sharing | "License CC0" | FBX/OBJ/Blend (123 modelos) | Puertas, ventanas, camas, mesas, estanterias, cocina: casas, puesto sanitario, escuela | Bueno (algo moderno, elegir piezas sobrias) |
| Ultimate Furniture Pack | Quaternius | https://quaternius.com/packs/ultimatefurniture.html | https://drive.google.com/drive/folders/1n85oUi0RN5ZUXEIMKA-AnBsPErVXWcma?usp=sharing | "License CC0" | FBX/OBJ/Blend (20 modelos) | Camas, sillas, mesas | Bueno |
| Furniture Kit | Kenney | https://kenney.nl/assets/furniture-kit | `https://kenney.nl/download-link/6173736574732f6675726e69747572652d6b6974` | "CC0 License" (140 assets) | NO VERIFICADO | Muebles, estanterias, escritorios (pupitres: reutilizar mesa+silla) | Bueno |
| 3TD Furniture Pack | Ron Kapaun | https://opengameart.org/content/3td-furniture-pack | https://opengameart.org/sites/default/files/3TD_FurniturePack.zip | "CC0" (credito apreciado) | .dae, 3 MB | Muebles clasicos | Bueno (estilo antiguo) |
| Graveyard Kit | Kenney | https://kenney.nl/assets/graveyard-kit | `https://kenney.nl/download-link/6173736574732f6772617665796172642d6b6974` | "CC0 License" (90 assets, v5.0) | NO VERIFICADO | Cruces, lapidas, cementerio | Util para cementerio del pueblo |
| Medieval Church Interior (arriba) | AnyRPG | | | CC0 | Blend | Bancos/altar de iglesia | |

No hallado: pupitres de escuela especificos ni bancos de iglesia sueltos CC0 verificados.

## 3. Armas y personajes

| Nombre | Autor | Ficha | Descarga | Licencia verificada | Formato | Uso | Encaje 1936 |
|---|---|---|---|---|---|---|---|
| Bolt action Rifle: Lee Enfield | Lucian Pavel | https://opengameart.org/content/bolt-action-rifle-lee-enfield | https://opengameart.org/sites/default/files/Lee%20Enfield.zip | OGA: "CC0" (tags "world war 1 world war 2 bolt action") | zip 14,3 MB (formato **NO VERIFICADO**; poligonos: posiblemente no-low-poly) | Fusil de cerrojo en mano/suelo | Muy bueno como sustituto de Mauser/mosqueton (cerrojo, madera); Lee-Enfield real tambien aparece en el conflicto en cantidades limitadas |
| Various Small Arms (incl. Mosin, M1911) | Tabasco | https://opengameart.org/content/various-small-arms-assault-rifles-sniper-pistol | https://opengameart.org/sites/default/files/smallarms.zip | OGA: "CC-BY 3.0, CC0" (doble licencia; usar CC0) | zip 402 KB; tags ak47 m4 svd g3a3 l85a1 m1911 mosin | Mosin y pistola M1911 utiles; resto modernos: descartar | Mosin muy bueno (URSS aporto Mosin a la Republica); M1911 bueno |
| Your average Mosin | Septh | https://opengameart.org/content/your-average-mosin | https://opengameart.org/sites/default/files/mosin_files.zip | **CC-BY 3.0** ("Credit me or something") | zip 1,4 MB, low poly hand-painted rigged | Mosin con rig FPS | Bueno con atribucion a Septh |
| Machine Gun | Harrison1 | https://opengameart.org/content/machine-gun | https://opengameart.org/sites/default/files/MachineGun.zip | "CC0" | zip 565 KB (formato NO VERIFICADO) | Ametralladora generica: sustituto de DP-28/Maxim | Medio; revisar silueta |
| 3D Weapons pack | mehrasaur | https://opengameart.org/content/3d-weapons-pack | https://opengameart.org/sites/default/files/weapons_pack_guns_0.zip | "CC0" | .blend + .obj/.mtl, 1,8 MB (contenidos exactos NO VERIFICADOS) | Armas low poly | Revisar |
| Ultimate Guns Pack | Quaternius | https://quaternius.com/packs/ultimategun.html y https://opengameart.org/content/low-poly-guns-pack | https://opengameart.org/sites/default/files/ultimate_gun_pack_by_quaternius.zip (7,4 MB) | OGA y ficha: "CC0" | FBX/OBJ/Blend (40 armas) | Pistolas, escopeta, subfusiles: utiles las clasicas/genericas | Moderno en su mayoria; usar solo piezas neutrales |
| Rigged Lowpoly WW2 Soldier | nisu | https://opengameart.org/content/rigged-lowpoly-ww2-soldier | https://opengameart.org/sites/default/files/lowpolysoldier.zip | "CC0" (tags german soldier ww2) | zip 407 KB, rigged | Enemigo / NPC con retexturizado de uniforme | Bueno (cambiar uniforme y casco: el casco alemán ww2 no encaja en 1936; Stahlhelm ligero vale para ambos bandos tras retextura) |
| Ultimate Animated Character Pack | Quaternius | https://quaternius.com/packs/ultimatedanimatedcharacter.html | https://drive.google.com/drive/folders/1sNi1AfenfPRrvRt5yfaj5QMMd6KKcUJ5?usp=sharing | "License CC0" | FBX/OBJ/Blend (52 modelos, animados) | Civiles/soldados con animaciones | Medio: variedad moderna/fantasia; filtrar |
| Ultimate Modular Men Pack | Quaternius | https://quaternius.com/packs/ultimatemodularcharacters.html | https://drive.google.com/drive/folders/1USAAquX2JJWuA2m6zol0KUkFe3UkZ8zX?usp=sharing | "CC0" | FBX/OBJ/glTF/Blend, 11 personajes de 4 piezas, 24 animaciones | Soldados/civiles mezclando piezas (cabeza/torso/piernas) | **Muy bueno**: modular = uniformes distintos por bando |
| Low Poly Modern Soldier (rigged) | erik90mx | https://opengameart.org/content/low-poly-modern-soldier-rigged | https://opengameart.org/sites/default/files/soldier.zip | "CC0" | zip 1,5 MB | Soldado generico | Medio (moderno) |
| Animated Guns Pack | Quaternius | https://quaternius.com/packs/animatedguns.html | https://drive.google.com/drive/folders/1ICYTdMXQqhkhrh8Fzjx9D0ozJuONwtC4?usp=sharing | "CC0" | FBX/OBJ/Blend (6 armas animadas: pistola, revolver, escopeta, francotirador, P90) | Animacion de arma en primera persona | Util solo revolver/pistola/escopeta |
| Blaster Kit | Kenney | https://kenney.nl/assets/blaster-kit | `...download-link/6173736574732f626c61737465722d6b6974` | "CC0 License" (v2.1, 40 assets) | NO VERIFICADO | Sci-fi: **descartar** | No encaja |

DESCARTADOS: Browning BAR 1918 (CC-BY-SA 3.0 + GPL2: complica), Truck WW2 aleman (GPL/CC-BY-SA), Low poly rifle mrpoly (LGPL), Mixamo (no redistribuible), Victor Carrasco mini pack WWII (licencia no verificada), CGTrader (de pago).

## 4. HUD, iconos, sonido

| Nombre | Autor | Ficha | Descarga | Licencia | Detalle | Encaje |
|---|---|---|---|---|---|---|
| Game Icons | Kenney | https://kenney.nl/assets/game-icons | `https://kenney.nl/download-link/6173736574732f67616d652d69636f6e73` | "CC0 License" (105 assets) | Iconos HUD | Bueno |
| Crosshair Pack | Kenney | https://kenney.nl/assets/crosshair-pack | `https://kenney.nl/download-link/6173736574732f63726f7373686169722d7061636b` | "CC0 License" (200 assets, v1.1) | Miras | Bueno |
| UI Pack | Kenney | https://kenney.nl/assets/ui-pack | `.../download-link/` + hex de `assets/ui-pack` | "CC0 License" (430 assets, v2.0) | Botones/paneles | Estilo moderno: usar con retinte |
| Impact Sounds | Kenney | https://kenney.nl/assets/impact-sounds | `https://kenney.nl/download-link/6173736574732f696d706163742d736f756e6473` | "CC0 License" (130 assets) | Impactos: puertas, madera, metal | Bueno |
| Gunshots | kurt | https://opengameart.org/content/gunshots | https://opengameart.org/sites/default/files/22%20Pistol.wav (y Magnum.wav, Black Powder.wav, Unkown.wav) | OGA: "CC0" (sin credito necesario) | WAV sueltos | Bueno |
| Gunshot Sounds | Tabasco | https://opengameart.org/content/gunshot-sounds | https://opengameart.org/sites/default/files/sounds.zip (5,5 MB) | "CC0" (tags Historical, Battle) | WAV | Revisar contenido al descargar |
| Escombros/debris | - | No hay pack CC0 de Kenney de escombros; ver Destroyed City Assets y Destroyed Walls (CC-BY) arriba | | | | |

## 5. Codigo abierto (Unity)

Licencias leidas del API de GitHub (`license.spdx_id`), a 2026-12-17:

| Repo | Licencia | Ultimo push | Estrellas | Notas |
|---|---|---|---|---|
| https://github.com/Hertzole/gold-player | MIT | 2026-06-26 | 193 | Controlador de jugador general, mantenido: **primera opcion** |
| https://github.com/dyrdadev/first-person-controller-for-unity | MIT | 2025-01-23 | 48 | Paquete instalable por URL git: bueno para Unity 6 |
| https://github.com/atil/fpscontroller | MIT | 2023-07-29 | 121 | Estilo Quake (strafe jump); no para Unity 6 sin probar |
| https://github.com/unitycoder/UnityAdvancedFPSCharacterController | MIT | 2023-01-01 | 8 | Alternativa sin Rigidbody |
| https://github.com/kennux/OsFPS | MIT | 2018-12-26 | 26 | Archivado: referencia |
| https://github.com/Unity-Technologies/FPSSample | NOASSERTION | 2025-10-23 | 5142 | Licencia propia de Unity: **no usar** |

No investigue minimapa/construccion en detalle (prioridad baja).

## RECOMENDACIONES PRIORITARIAS

1. Quaternius Medieval Village Pack (CC0 per ficha; ver AVISO 1) - casas/iglesia/molino/carro/pozo: https://drive.google.com/drive/folders/18T92VcNldHG0ugWo1u0hSJGDLua-n7o5
2. Quaternius Ultimate Nature Pack - vegetacion y rocas: https://drive.google.com/drive/folders/1-Kl0L_Jg8awbh0S5T-z3zxh4mVlnxTpa
3. Kenney Furniture Kit + Quaternius Ultimate House Interior - interiores/escuela/puesto sanitario (alternativa 100 % CC0 Kenney sin dudas de licencia): https://kenney.nl/assets/furniture-kit y https://drive.google.com/drive/folders/1SNK9PwPi8xqqxmpU5xEZeiQjB26C1oX6
4. OGA Lee Enfield (CC0), Sandbags (CC0), Barbed Wire (CC0), Rigged WW2 Soldier (CC0): https://opengameart.org/sites/default/files/Lee%20Enfield.zip , .../sandbag_model_1.zip , .../barbed_wire_double_sided_model.zip , .../lowpolysoldier.zip
5. Quaternius Ultimate Modular Men - soldados/civiles modulares con animaciones: https://drive.google.com/drive/folders/1USAAquX2JJWuA2m6zol0KUkFe3UkZ8zX
6. OGA Various Small Arms (Mosin + M1911, elegir licencia CC0): https://opengameart.org/sites/default/files/smallarms.zip ; mas Mosin rigged CC-BY 3.0: https://opengameart.org/sites/default/files/mosin_files.zip
7. Kenney Game Icons + Crosshair Pack + Impact Sounds (CC0 verificado): https://kenney.nl/assets/game-icons , https://kenney.nl/assets/crosshair-pack , https://kenney.nl/assets/impact-sounds ; OGA Gunshots: https://opengameart.org/content/gunshots
8. Kenney Castle Kit / Fantasy Town Kit (CC0 verificado en ficha, sin ambiguedad Quaternius) para muros y casas simples: https://kenney.nl/assets/castle-kit , https://kenney.nl/assets/fantasy-town-kit ; controlador FPS: https://github.com/Hertzole/gold-player (MIT)

## Unity Asset Store ("solo importacion local por el usuario")

No busque la Asset Store (EULA estandar prohibe redistribuir en repo publico). Si se quiere algo de alli, registrarlo aparte con pasos de importacion local via Package Manager y anadir esa carpeta a .gitignore.
