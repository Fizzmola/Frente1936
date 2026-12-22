# P3-06 a P3-08 · Procedencia de la utilería y de las variantes de casa

Fecha: 22-12-2026. Coste: **0 €**. **No se ha descargado nada.** Solo se reutilizan archivos que ya estaban en el repositorio, con la licencia registrada en `docs/ASSET_LICENSES.md`. Las licencias se cotejan con ese registro y los archivos con su SHA-256, no con las webs de origen: esta sesión no navega.

## Geometría: original de Frente 1936

Todo lo genera `tools/blender/utileria_aragonesa.py` en Blender 5.3.1 (instalación local del usuario, sin interfaz). Sin mallas importadas, sin kits, sin escaneos. El script importa `tools/blender/casa_aragonesa.py` y reutiliza su geometría mínima (`Geo`), sus materiales, su exportación FBX y el módulo `mod_tejado_un_agua` (el tejadillo de la leñera). Las primitivas nuevas (`cylinder_z`, `lathe`, `ring_y`) están en el script.

| Pieza | `dress` | FBX | Huella (m) | Altura real (m) | Cobertura | Triángulos |
|---|---|---|---|---|---|---|
| Carro de labor de dos ruedas, con las varas en un caballete | `carro` | `game/Assets/Resources/UtileriaAragonesa/Carro.fbx` | 4,4 × 1,9 | 1,40 | baja (`cover`) | 996 |
| Tres barriles con aros de hierro | `barriles` | `.../Barriles.fbx` | 1,8 × 1,2 | 0,955 | baja | 612 |
| Pila de sacos en tres hiladas | `sacos` | `.../Sacos.fbx` | 2,0 × 1,0 | 0,889 | baja | 392 |
| Abrevadero de piedra | `abrevadero` | `.../Abrevadero.fbx` | 3,0 × 0,8 | 0,70 | baja | 84 |
| Leñera con tejadillo a un agua | `lenera` | `.../Lenera.fbx` | 2,4 × 1,2 | 2,208 | **alta** (`wall`) | 528 |
| Dos tinajas de barro, una con tapa | `tinajas` | `.../Tinajas.fbx` | 1,6 × 0,8 | 1,13 | baja | 416 |

Las alturas y las cajas salen de la malla (`art/utileria/medidas.json`). El `.blend` es `art/utileria/utileria_aragonesa.blend`.

### Lo documentado y lo inventado

Son **aproximaciones plausibles** de utillaje rural, no reproducciones de objetos concretos. No se ha consultado ninguna fuente histórica en este bloque y no se cita ninguna.

| Elemento | Grado |
|---|---|
| Carro de dos ruedas de radios con llanta de hierro, barriles de duelas con aros, sacos de arpillera, abrevadero de piedra, leña apilada bajo tejadillo, tinajas de barro | Objetos corrientes del campo en la primera mitad del siglo XX, **sin fuente concreta en este repositorio**. Pendiente de contrastar antes de llamarlos documentados. |
| Huella del carro con las varas incluidas | **Decisión de juego**: el núcleo solo tiene rectángulos. Toda la huella cuenta como cobertura baja, también la punta de las varas. |
| Regla de altura: baja de 0,70 a 1,52 m, alta desde 1,80 m | **Decisión de juego**, tomada de los cuerpos del núcleo (`Simulation.EyeHeight` y `BodyHeight`). Ver el README. |
| Banco de madera y poyo de piedra | **Descartados**: el poyo (0,5 m) queda por debajo de la cobertura baja mínima y el banco no protege, pero el núcleo no tiene un obstáculo que corte el paso sin dar cobertura. Anotado en `medidas.json` (`discarded`). |

## P3-07 · Variantes de casa: mismos módulos

Las genera `tools/blender/casa_aragonesa.py` (el script de P3), con los módulos de su biblioteca y uno nuevo, `mod_forjado` (vigas y entablado), compartido por las dos. Ninguna copia geometría de la casa de labor. El script registra qué módulos usa cada pieza (`modules` en `art/casas/medidas.json`) y la lista completa de la biblioteca (`module_library`).

| Pieza | `dress` | FBX | Huella (m) | Puertas del núcleo | Triángulos |
|---|---|---|---|---|---|
| Casa baja de una planta y falsa, con corral tapiado de 8 × 6 m (tapia de 2 m) y portón de 3 m | `casabaja` | `game/Assets/Resources/CasaAragonesa/CasaBajaAragonesa.fbx` | 8 × 7 (+ corral) | `y1@4`, `y0@4` y el portón | 3.532 |
| Casa de esquina de dos plantas y falsa, fachada asimétrica: portada a un lado, dos balcones y falsa ciega; puerta al callejón | `esquina` | `.../CasaEsquinaAragonesa.fbx` | 9 × 9 | `y1@3`, `x1@4.5` | 5.188 |

Las puertas de las variantes llevan las hojas abatidas contra la cara interior del muro (`hojas="pared"` en `mod_vano_portada` y `mod_vano_corral`): sobresalen 8 cm, menos que el radio del cuerpo. Las de la casa de labor de P3 siguen abiertas a 90° (`hojas="dentro"`, el valor por defecto, para no cambiar su FBX).

Mismas texturas que la casa de labor (tabla de `docs/evidence/p3-casas/RECURSOS.md`): `cal`, `piedra`, `teja`, `madera`, `suelo`, más `hierro` y `oscuro` en color plano. **Aproximación plausible**, sin fuente histórica concreta en el repositorio. El portón sin dintel y las tapias de 2 m son **decisión de juego**: el portón mide lo mismo que una puerta del núcleo y la tapia supera la altura de un hombre de pie, así que es un muro alto para el núcleo.

## Texturas: CC0, ya en el repositorio

Ninguna se modifica. El `.blend` las enlaza con rutas relativas. El FBX va **sin texturas** y sin metadatos; Unity asigna los materiales por el sufijo de cada objeto (`BattlefieldView.Aragonesa.cs`), igual que en P3.

| Uso | Archivo | Autor · licencia | SHA-256 comprobado hoy | Registro |
|---|---|---|---|---|
| `madera` (carro, barriles, leñera, tapa) | `PolyHavenTimber.jpg` | Rob Tuytel / Poly Haven · CC0 1.0 | `707666b21699215611bb55e8bcc919e607f58c049202f0fd700d334c59e0bddc` | `polyhaven-roof-planks` |
| `sillar` (abrevadero) | `Belchite/PolyHavenPlaster.jpg` | Charlotte Baglioni / Poly Haven · CC0 1.0 | `53f220d923dca17a209b64695c1edbdb7e3fa945a4e1965263dabeef75fa36e1` | `polyhaven-plaster-stone-wall-01` |
| `piedra` (base del abrevadero) | `Vega/plastered_stone_wall_diff_1k.jpg` | Rob Tuytel / Poly Haven · CC0 1.0 | `b86e9a408aac5b493c31a4ec221e5022b0b704d2f51596006f7d6840a6a3300a` | `polyhaven-plastered-stone-wall` |
| `teja` (tejadillo de la leñera) | `Vega/roof_09_diff_1k.jpg` | Rob Tuytel / Poly Haven · CC0 1.0 | `6baaf5dca30d14566791ad6603e3b3dbd69b76990fd8d1314efc35dd2655e818` | `polyhaven-roof-09` |
| `hierro`, `agua`, `oscuro`, `barro`, `saco`, `lena` | — | Colores planos | — | — |

Los cuatro SHA-256 coinciden con los de `docs/evidence/p3-casas/RECURSOS.md`, que los cotejó con `docs/ASSET_LICENSES.md`. CC0 no exige atribución; se conserva la del registro.

Ningún archivo generado contiene la carpeta del usuario: el script lo comprueba en el `.blend` y se ha verificado con `grep` en los FBX, el `.blend`, el JSON y el PNG.

**Estado de revisión:** licencias comprobadas contra el registro; geometría propia; revisión visual en Unity **pendiente**.
