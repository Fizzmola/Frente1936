# P2 · Línea C · Soldados (P2-09 → P2-10)

Fecha: 22-12-2026. Worktree `C:\Users\<usuario>\Documents\Frente1936-p2-soldados`, rama `task/P2-soldados`, base `d45392d`. Coste: 0 €. No se descargó ni instaló nada.

**Herramientas:** Blender 5.3.1 en `C:\Users\<usuario>\Herramientas\blender-5.3.1-windows-x64\blender.exe`, comprobado con `--version`. Se ejecutó solo en modo `-b`.

**Unity:** no se ha ejecutado, ni el editor ni en batch (ADR 0005). Ninguna comprobación de esta carpeta es una validación en Unity.

## Hecho

### P2-09 · Soldado de referencia

- **Inventario:** [RECURSOS.md](RECURSOS.md). En `game/Assets` no había personajes, rigs, animaciones ni avatares. Los soldados del juego se construyen por código en `BattlefieldView.CreateFigure`, y ningún script espera nombres de huesos. Se registran las licencias de todo lo que hay y del recurso nuevo.
- **Diseño:** modelo original, sin recursos externos.
  - **Uniforme:** guerrera caqui, bombacho, polainas, botas, correaje en Y, cartucheras, cantimplora, morral, macuto y manta.
  - **Casco:** cúpula baja con ala ancha y plana, sin insignias. La forma la decidió el usuario. Hay una variante seleccionable, descrita más abajo.
  - **Paleta:** la de `BattlefieldView.Dress`.
- **Proporciones:** humanas realistas, unas 7,6 cabezas.
  - Altura: 1,76 m sin casco y 1,796 m con casco.
  - Cadera a 0,95 m, igual que la figura del juego.
  - Hombros: 0,38 m entre articulaciones.
- **Geometría:** **1.498 triángulos**, 843 vértices y 9 materiales de color liso, sin texturas. Sombreado plano.
- **Script reproducible:** `tools/blender/soldado_referencia.py`.

### P2-10 · Rig y clips

- **Rig:** 22 huesos en pose T, con nombres que el mapeo automático Humanoid de Unity suele reconocer.
  - **Tronco:** `Hips` → `Spine` → `Chest` → `UpperChest` → `Neck` → `Head`.
  - **Brazos:** `Left/RightShoulder` → `UpperArm` → `LowerArm` → `Hand`.
  - **Piernas:** `Left/RightUpperLeg` → `LowerLeg` → `Foot` → `Toes`.
  - **Pesos:** sin huesos hoja, con un máximo de 2 influencias por vértice y normalizados.
  - **Ejes de flexión:** el codo está ligeramente atrasado y la rodilla adelantada, para marcar hacia dónde se doblan.
- **Clips:** a 30 fps y en el sitio, sin desplazamiento de raíz. Van todos en el mismo FBX:

| Clip | Fotogramas | Duración | Bucle |
|---|---|---|---|
| `Reposo` | 60 | 2,000 s | sí |
| `Paso` | 32 | 1,067 s | sí (zancada doble; ~1,3 m/s con paso de 0,7 m) |
| `Carrera` | 20 | 0,667 s | sí |
| `Giro_Izquierda` | 30 | 1,000 s | no (la cadera gira +90°) |
| `Giro_Derecha` | 30 | 1,000 s | no (la cadera gira −90°) |

- **Validación sin Unity:** `tools/blender/validar_soldado.py` reimporta el FBX en Blender y da **CORRECTO** ([validacion.json](validacion.json)).
  - Comprueba la jerarquía Humanoid obligatoria y opcional y que la única raíz sea `Hips`.
  - Comprueba los grupos de vértices y la suma de los pesos.
  - Mide la altura (1,796 m) y comprueba que los pies quedan en z = 0 y que los triángulos no pasan de 3.000 (hay 1.498).
  - En los clips, comprueba que existen, su duración y que los huesos se mueven. En los ciclos, que el bucle cierra (diferencia 0,0). En los giros, el ángulo final de la cadera (±90,0°).
- **Hoja de poses:** `tools/blender/hoja_clips_soldado.py` genera [hoja_clips.png](hoja_clips.png), con seis fotogramas de cada clip.

## Correcciones tras la revisión

- **Mandíbula.** En `render_tres_cuartos.png` sobresalía por delante de la boca y la barbilla un bloque de unos 3,5 cm: era la caja de la mandíbula de `build_soldier_mesh`, colocada en y = -0,058 con un ensanchamiento de 1,15. A esa altura, la cara de la elipse de la cabeza está en y ≈ -0,07. La caja pasa a y = -0,028, con un estrechamiento de 0,9, y queda dentro de la cabeza.
- **Hebilla del barboquejo.** Era un cubo de 1,2 cm que flotaba delante del cuello. Se ha quitado.
- **Resultado:** 1.498 triángulos (antes, 1.510). Se regeneraron el `.blend`, el FBX, los renders y la hoja de clips, y la validación vuelve a dar CORRECTO.

## Variante de casco (apagada por defecto)

- **Por defecto:** el FBX y el `.blend` llevan el casco de cúpula baja y ala ancha y plana. No se ha cambiado su forma.
- **Variante:** `add_helmet(..., alto=True)` en `tools/blender/soldado_referencia.py` genera un casco de cúpula más alta (0,128 m frente a 0,098 m) y ala corta (reborde de 0,113 × 0,131 m frente a 0,132 × 0,148 m).
- **Cómo se activa:** pon `CASCO_ALTO = True` en el script, o añade `--casco-alto` detrás de la raíz:
  `blender.exe -b --factory-startup -P tools/blender/soldado_referencia.py -- . --casco-alto`
  Con la variante, el modelo tiene 1.522 triángulos y 855 vértices; se probó generándolo en una carpeta temporal. Después hay que volver a pasar `hoja_clips_soldado.py` y `validar_soldado.py`.
- **Para elegir:** [render_casco_variante.png](render_casco_variante.png) compara los dos cascos en primer plano y en tres cuartos: a la izquierda el de por defecto y a la derecha la variante. El script lo genera siempre; la variante solo se usa para ese render y no se guarda en el `.blend` ni en el FBX.

## Rutas exactas

| Archivo | Ruta |
|---|---|
| `.blend` | `C:\Users\<usuario>\Documents\Frente1936-p2-soldados\art\soldados\SoldadoReferencia.blend` |
| FBX | `C:\Users\<usuario>\Documents\Frente1936-p2-soldados\game\Assets\Art\Soldados\SoldadoReferencia.fbx` |
| Render frente | `C:\Users\<usuario>\Documents\Frente1936-p2-soldados\docs\evidence\p2-soldados\render_frente.png` |
| Render perfil | `C:\Users\<usuario>\Documents\Frente1936-p2-soldados\docs\evidence\p2-soldados\render_perfil.png` |
| Render tres cuartos | `C:\Users\<usuario>\Documents\Frente1936-p2-soldados\docs\evidence\p2-soldados\render_tres_cuartos.png` |
| Render pose T | `C:\Users\<usuario>\Documents\Frente1936-p2-soldados\docs\evidence\p2-soldados\render_pose_t.png` |
| Comparación de cascos | `C:\Users\<usuario>\Documents\Frente1936-p2-soldados\docs\evidence\p2-soldados\render_casco_variante.png` |
| Hoja de clips | `C:\Users\<usuario>\Documents\Frente1936-p2-soldados\docs\evidence\p2-soldados\hoja_clips.png` |
| Datos de generación / validación | `generacion.json`, `validacion.json` en esta carpeta |

Regenerar todo desde la raíz del worktree, en este orden:

```
blender.exe -b --factory-startup -P tools/blender/soldado_referencia.py -- .
blender.exe -b --factory-startup -P tools/blender/hoja_clips_soldado.py -- .
blender.exe -b --factory-startup -P tools/blender/validar_soldado.py -- .
```

Los renders se hacen con Workbench, con luz de estudio y el color de los materiales.

## Commits

| Paso | Hash |
|---|---|
| P2-09 · modelo, inventario y renders | `1a07d2c` |
| P2-10 · rig, clips y validación | `ba585bf` |
| README inicial | `853fdc4` |
| Mandíbula integrada en la cabeza | `e9726e0` |
| Variante de casco alto, apagada | `b9943fb` |

No se tocó C#, así que no hacía falta ejecutar `dotnet build` ni `dotnet test`.

## Qué revisar en Unity

1. **Importación Humanoid.** Selecciona `Assets/Art/Soldados/SoldadoReferencia.fbx` y, en **Rig**, elige **Animation Type: Humanoid** y **Avatar Definition: Create From This Model**. Pulsa **Apply** y luego **Configure…**. Comprueba que todos los huesos obligatorios quedan en verde y que el mapeo no se inventa ninguno. Los dedos no tienen huesos, porque son opcionales. Puede que haga falta **Enforce T-Pose**, aunque el rig ya está en T.
2. **Escala.** En **Model**, el soldado debe medir unos **1,80 m con casco**. Compáralo con un cubo de 1 m y con una figura procedimental del juego, que mide 1,70–1,80 m según `Height`. Se exportó con `FBX_SCALE_ALL` y `apply_unit_scale`. Si aparece a escala 100 o 0,01, o rotado −90° en X, ajústalo en **Scale Factor** o **Bake Axis Conversion** y anótalo.
3. **Orientación.** El soldado debe mirar hacia **+Z** de Unity, con su izquierda hacia −X de Unity. No se ha comprobado fuera de Blender.
4. **Clips.** En **Animation** deben aparecer cinco tomas, probablemente con el nombre `Soldado|Reposo`, `Soldado|Paso`, etc. El importador de Blender les antepone el nombre del objeto.
   - **Bucle:** activa **Loop Time** en `Reposo`, `Paso` y `Carrera`. **Loop Pose** debería dar error de bucle casi nulo.
   - **Giros:** en `Giro_*`, la rotación está en la cadera. Decide si se aplica como root motion o con **Root Transform Rotation → Bake Into Pose**.
   - **Desplazamiento:** los ciclos van en el sitio. El juego mueve al soldado desde la simulación.
5. **Materiales.** Nueve materiales de color liso. Unity crea materiales a partir del FBX; revisa que los colores se leen y que las normales planas no salen invertidas.
6. **`.meta`.** El FBX va sin `.meta`. Unity lo genera al abrir el proyecto, y ese archivo nuevo saldrá sin commit en `git status`.

## Pendiente

- **Revisión en Unity:** todos los puntos de la lista anterior. No hay capturas de Unity ni Play.
- **Integración en el juego:** **no se ha hecho.** `BattlefieldView` sigue usando la figura procedimental y no hay Animator Controller ni prefab. Hará falta una tarea aparte para sustituir la figura, mapear los colores de bando y unidad, enganchar el `Arma` de `Gunsmith` a la mano derecha y conectar los clips a la velocidad de la simulación.
- **Animaciones que faltan:** apuntar, agacharse, cuerpo a tierra, recarga y caída. Faltan también versiones con arma, porque ahora los brazos van libres.
- **Variantes:** bando nacional, casco nacional, boina, gorrillo y oficial. Solo hay una variante republicana caqui.
- **Rendimiento:** comprobar el coste de la malla con skinning frente a la figura procedimental de muchas piezas, con medidas, no estimaciones.
- **Carteles:** `ClinicSign`, `SchoolSign` y `TownHallSign` no tienen entrada en `docs/ASSET_LICENSES.md`. Está anotado en RECURSOS.md y queda fuera de esta tarea.
