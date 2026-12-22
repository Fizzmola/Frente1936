# P2-09 · Inventario de recursos y licencias para el soldado

Fecha: 22-12-2026. Rama `task/P2-soldados`, base `d45392d`. No se descargó ni instaló nada. Fuentes del inventario: `game/Assets` completo, `docs/ASSET_LICENSES.md`, `docs/evidence/*` y los `tools/importar_*`.

## 1. Personajes, rigs, animaciones y avatares que ya había

**Ninguno.** En `game/Assets` no hay FBX, `.blend`, glTF, `.anim`, `.controller`, `Avatar` ni `.mask`. No hay recursos externos de personajes registrados en `docs/ASSET_LICENSES.md`.

Los soldados del juego se construyen por código en `BattlefieldView.CreateFigure` (`game/Assets/Scripts/BattlefieldView.cs`). Se montan con primitivas de `Shapes.cs` y pivotes con nombre en español: `Postura`, `Cadera`, `Tronco`, `Muslo`, `Pierna`, `Cabeza`, `Brazo derecho`/`Brazo izquierdo`, `Antebrazo`, `Mano` y `Arma`. `Animate` los mueve también por código. **Ningún script carga un rig ni busca nombres de huesos.** Tampoco hay `Animator`, `HumanBodyBones` ni `Resources.Load` de personajes, así que el rig nuevo no tiene que respetar ningún nombre impuesto por el juego.

Lo que sí se reutiliza del código existente:

- **Paleta:** los colores del uniforme caqui del Ejército Popular, la piel y el correaje salen de `BattlefieldView.Dress`.
- **Proporciones de referencia:** cadera a 0,95 m y cabeza a unos 1,70 m, con `Height` entre 0,94 y 1,06. El modelo nuevo usa la misma cadera, 0,95 m.
- **Equipo:** bandolera, cartucheras, cantimplora y manta enrollada, por analogía con `ClassGear`. Toda la geometría es nueva.

Correspondencia orientativa entre los pivotes del código y los huesos nuevos, por si más adelante se sustituye la figura procedimental:

| Pivote en `CreateFigure` | Hueso del rig |
|---|---|
| `Cadera` | `Hips` |
| `Tronco` | `Spine` (+ `Chest`, `UpperChest`) |
| `Cabeza` | `Head` (con `Neck` intermedio) |
| `Muslo` / `Pierna` | `Left/RightUpperLeg` / `Left/RightLowerLeg` |
| `Brazo …` / `Antebrazo` / `Mano` | `Left/RightUpperArm` / `Left/RightLowerArm` / `Left/RightHand` |
| `Arma` | sin hueso; el arma la sigue construyendo `Gunsmith` |

## 2. Recursos 3D existentes (ninguno es un personaje)

Licencias según `docs/ASSET_LICENSES.md`. No se han vuelto a verificar en línea en esta tarea.

| Recurso | Archivos en `game/Assets/Resources` | Autor | Licencia | Relación con P2-09 |
|---|---|---|---|---|
| `kenney-survival-box` | `Belchite/KenneyBox.obj`, `KenneySurvivalPalette.png` | Kenney | CC0 1.0 | Ninguna |
| `kenney-furniture-kit` | `KenneyBench/Table/Cupboard.obj` | Kenney | CC0 1.0 | Ninguna |
| `kenney-fantasy-town-kit` | `KenneyTown/*.obj`, `KenneyTownPalette.png`, `License.txt` | Kenney | CC0 1.0 | Ninguna |
| `kenney-particle-pack` | `KenneyBlastFlame/Smoke.png` | Kenney | CC0 1.0 | Ninguna |
| `kernelcad-field-props` | `SandbagWall`, `WoodenBarrel`, `TableLantern`, `WaterTrough` `.obj`, `FieldPropsPalette.png` | KernelCAD | CC0 1.0 | Ninguna |
| `byzmod3d-mauser-c96` | `MauserC96.obj`, `MauserC96Palette.png` | byzmod3d | CC0 1.0 | Ninguna; arma secundaria |
| `grab3d-vintage-truck` | `Vega/VegaVintageBody/Tailgate.obj/.jpg`, `VintageTruck-License.txt` | Grab3D | CC0 1.0 | Ninguna |
| `pueblo-mediterraneo` | `PuebloMediterraneo/casco.bytes`, `superficie*.png` | 3D Assets | CC0 1.0 | Ninguna |
| `paisaje-rural-kayque-rotondo` | `PuebloMediterraneo/paisaje_rural*` | Kayque Rotondo | CC0 1.0 | Ninguna |
| Texturas de Poly Haven | `PolyHavenGunstock/Timber.jpg`, `Belchite/PolyHaven*.jpg`, `Vega/*_diff_1k.jpg` | Rob Tuytel, Charlotte Baglioni / Poly Haven | CC0 1.0 | Ninguna |
| Carteles | `ClinicSign`, `SchoolSign`, `TownHallSign` `.png` | sin entrada propia en `ASSET_LICENSES.md` (añadidos en `2d14702`) | **sin registrar** | Ninguna; se anota para revisarlo aparte |
| Audio de armas y puerta | `Audio/**/*.wav` | Free Firearm Sound Library, SpringySpringo, BMacZero, looneybits | CC0 1.0 | Ninguna |

**Evaluado y no integrado:** `tastytony-pichuliru-ultimate-low-poly-guns-ww2`, con licencia CC BY 4.0. Son armas con rig propio, no personajes, y no se usan aquí.

## 3. Recurso nuevo de esta tarea

| Campo | Valor |
|---|---|
| Identificador | `frente1936-soldado-referencia` |
| Nombre | Soldado de referencia low-poly (P2-09/P2-10) |
| Autor | Proyecto Frente 1936. Lo genera el script `tools/blender/soldado_referencia.py`, escrito por un agente de Claude Code en esta rama |
| Fuente | El propio script. **No parte de ningún modelo, rig, textura ni animación externos**, ni de otros juegos |
| Herramienta | Blender 5.3.1 (`C:\Users\<usuario>\Herramientas\blender-5.3.1-windows-x64\blender.exe`), en modo `-b` |
| Licencia | Sin licencia de terceros, porque es una creación propia. El repositorio **no tiene archivo `LICENSE`**: la licencia de distribución del proyecto la decide el usuario y aquí no se inventa |
| Fecha | 22-12-2026 |
| Archivos | `art/soldados/SoldadoReferencia.blend`, `game/Assets/Art/Soldados/SoldadoReferencia.fbx`, `docs/evidence/p2-soldados/render_*.png`, `hoja_clips.png` |
| Modificaciones | Ninguna. Es la primera versión |
| Atribución exigida | Ninguna |
| Estado de revisión | **Pendiente en Unity:** importación Humanoid, escala, orientación y clips |

**Diseño:**

- **Uniforme:** guerrera caqui, bombacho, polainas de tela, botas y correaje en Y con cartucheras.
- **Equipo:** cantimplora, morral, macuto y manta enrollada.
- **Casco:** cúpula baja de acero con ala ancha y plana. La variante opcional tiene cúpula alta y ala corta (`render_casco_variante.png`). Es una forma genérica dibujada para este proyecto, no copia de un modelo concreto.
- **Sin símbolos:** no lleva insignias, emblemas ni símbolos políticos.
- **Uso:** es una referencia estilizada, no una reconstrucción documentada de un uniforme concreto de 1936.
