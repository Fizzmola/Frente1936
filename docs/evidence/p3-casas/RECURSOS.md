# P3 · Procedencia de los recursos de la casa aragonesa, el pajar y la fuente

Fecha: 22-12-2026. Coste: **0 €**. **No se ha descargado nada.** Solo se reutilizan archivos que ya estaban en el repositorio, con la licencia registrada en `docs/ASSET_LICENSES.md`. Las licencias se han cotejado con ese registro y los archivos con sus SHA-256, no con las webs de origen: esta sesión no navega.

## Geometría: original de Frente 1936

| Pieza | Archivo | Autor | Procedencia |
|---|---|---|---|
| Módulos (muro, portada, puerta de corral, ventana, balcón, ventanuco, imposta, esquinal, alero, tejado a dos aguas, tejado a un agua, hastial, chimenea) | `art/casas/casa_aragonesa.blend`, colección `Modulos` | Frente 1936, generado por `tools/blender/casa_aragonesa.py` | Diseño propio. Sin mallas importadas, sin kits, sin escaneos. |
| `CasaAragonesa` (10 × 8 m, 5.380 triángulos) | `game/Assets/Resources/CasaAragonesa/CasaAragonesa.fbx` | Ídem | Montada con los módulos. |
| `PajarAragones` (8 × 8 m, 1.840 triángulos) | `.../PajarAragones.fbx` | Ídem | Montado con los mismos módulos y el tejado a un agua. |
| `FuenteAragonesa` (pilón de 3,2 × 1,4 m, 176 triángulos) | `.../FuenteAragonesa.fbx` | Ídem | Diseño propio. La cartela es lisa, sin texto ni emblemas. |

Blender 5.3.1, instalación local del usuario, en modo sin interfaz. El FBX se exporta **sin texturas** (guardaría la ruta absoluta del disco) y sin metadatos. Unity asigna los materiales por el sufijo de cada objeto. Ninguno de los cuatro archivos generados contiene la carpeta del usuario: el script lo comprueba en el `.blend` y se ha verificado con `grep` en los FBX y los PNG.

### Lo documentado y lo inventado

El modelo es una **aproximación plausible** de casa de labor del Aragón rural, no la reconstrucción de un edificio concreto. No se ha consultado ninguna fuente histórica en este bloque y no se cita ninguna.

| Elemento | Grado |
|---|---|
| Muros encalados con zócalo y esquinas de piedra, alero de canecillos de madera, teja curva, falsa (granero bajo cubierta) con ventanucos, portada de medio punto con dovelas, balcón de hierro, zaguán pasante al corral, hogar con cadiera | Rasgos generales de la arquitectura popular aragonesa, **sin fuente concreta en este repositorio**. Pendiente de contrastar antes de llamarlos documentados. |
| Hueco de 3 m en las dos puertas | **Decisión de juego**: es el `House.DoorWidth` del núcleo. Una portada de carro de ese ancho es verosímil; la puerta del corral sería normalmente más estrecha. |
| Postigos interiores cerrados en todas las ventanas | **Decisión de juego**: el núcleo no deja ver ni disparar a través de los muros. |
| Escalera sin planta alta practicable | **Decisión de juego**: el núcleo tiene un solo nivel. La escalera es un obstáculo. |
| Proporciones (plantas de 3,3 y 2,7 m, falsa de 1 m, pendiente de 22°) | Inventadas, coherentes con las casas de dos plantas de la Vega (`HouseWallHeight` 3,6 m, remate a 6 m). |

## Texturas: CC0, ya en el repositorio

Ninguna se modifica. El `.blend` las enlaza con rutas relativas a `game/Assets/Resources/`. Unity las carga con `Resources.Load`, igual que el resto del juego.

| Uso | Archivo | Autor · licencia | SHA-256 comprobado hoy | Registro |
|---|---|---|---|---|
| `cal` y `sillar` (muros, fuente) | `Belchite/PolyHavenPlaster.jpg` | Charlotte Baglioni / Poly Haven · CC0 1.0 | `53f220d923dca17a209b64695c1edbdb7e3fa945a4e1965263dabeef75fa36e1` | `polyhaven-plaster-stone-wall-01` |
| `piedra` (zócalo, dovelas, esquinales, imposta) | `Vega/plastered_stone_wall_diff_1k.jpg` | Rob Tuytel / Poly Haven · CC0 1.0 | `b86e9a408aac5b493c31a4ec221e5022b0b704d2f51596006f7d6840a6a3300a` | `polyhaven-plastered-stone-wall` |
| `teja` | `Vega/roof_09_diff_1k.jpg` | Rob Tuytel / Poly Haven · CC0 1.0 | `6baaf5dca30d14566791ad6603e3b3dbd69b76990fd8d1314efc35dd2655e818` | `polyhaven-roof-09` |
| `madera` (canecillos, puertas, vigas, cadiera) | `PolyHavenTimber.jpg` | Rob Tuytel / Poly Haven · CC0 1.0 | `707666b21699215611bb55e8bcc919e607f58c049202f0fd700d334c59e0bddc` | `polyhaven-roof-planks` |
| `suelo` (losas del zaguán) | `Belchite/PolyHavenCobbles.jpg` | Rob Tuytel / Poly Haven · CC0 1.0 | `aab330227974aadbc477b2022351112f5696fa7048d99dc776c2e6f23f4e0d2a` | `polyhaven-cobblestone-01` |
| `hierro`, `agua`, `oscuro` | — | Colores planos | — | — |

Los cinco SHA-256 coinciden con los de `docs/ASSET_LICENSES.md` (y, para los dos de la Vega, con `origenes.json` según ese registro). CC0 no exige atribución; se conserva la del registro.

**Estado de revisión:** licencias comprobadas contra el registro; geometría propia; revisión visual en Unity **pendiente**.
