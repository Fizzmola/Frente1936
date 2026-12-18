# Recursos ya descargados para la Vega — selección mínima y evaluación

Fecha: 18-12-2026. Rama: `fix/revision-jugable-pueblo`. Coste añadido: **0 €**.
Se leyeron los dos `catalogo.json` indicados por el usuario y las licencias dentro de los paquetes. **No se descargó contenido nuevo**, no se instaló software y no se cambió el plan ni el modelo.

## Bloque de presentación seleccionado

| Recurso | Autor y licencia | Qué se usa | Qué no se importa |
|---|---|---|---|
| [Grab3D Vintage Truck](https://grab3d.com/models/vehicles/vintage-truck/) | Grab3D, **CC0 1.0**. `vintage-truck-license.txt` comprobado. | `vintage-truck.glb`, SHA-256 `091e548927630616b367b765eb8a808c834cf2d606725e4b96b0f268bf1ac5db`: carrocería y portón, más sus dos imágenes base. | Ruedas originales, vidrio separado, FBX duplicado, mapas normales/metálicos no usados, paquetes y sonidos. |
| [Poly Haven Roof 09](https://polyhaven.com/a/roof_09) | Rob Tuytel, **CC0**. Ficha consultada el 18-12-2026: textura de 4 m. | `roof_09_diff_1k.jpg`, SHA-256 `6baaf5dca30d14566791ad6603e3b3dbd69b76990fd8d1314efc35dd2655e818`. | Normales, roughness, desplazamiento y versiones de más resolución. |
| [Poly Haven Plastered Stone Wall](https://polyhaven.com/a/plastered_stone_wall) | Rob Tuytel, **CC0**. Ficha consultada: textura de 2,5 m. | `plastered_stone_wall_diff_1k.jpg`, SHA-256 `b86e9a408aac5b493c31a4ec221e5022b0b704d2f51596006f7d6840a6a3300a`. | Mapas no usados y archivos grandes. |

Los hashes de las imágenes de Poly Haven coinciden con `origenes.json` dentro del ZIP local `vega-recursos-cc0.zip` (SHA-256 `524a63d4c3420fc8a79e75693000bd831eb7f76ea83d5da67f70aceeeff28317`). La licencia del vehículo queda también junto al recurso importado y todo se registra en `ASSET_LICENSES.md`.

### Adaptación del vehículo, no identificación histórica

El propio GLB lo describe como **«vintage pickup truck (1940s style)»**, sin marca ni texto. Es una **camioneta estilizada**, no un camión militar documentado para Frente 1936. Se adapta provisionalmente con pintura oliva y sin insignias. No se le atribuye fabricante, unidad, año de fabricación ni presencia histórica concreta.

- +Z hacia el morro, Y arriba; el convertidor documenta el cambio de sistema de coordenadas y revisa triángulos y normales.
- Se mantienen el chasis lógico de **6 × 2,2 m**, la conducción de bicicleta, la ocupación de ocho plazas, las colisiones y los dropoffs del núcleo.
- Se conservan los pivotes móviles de ruedas del juego y se alinean con los ejes medidos en el GLB: originales ±0,78/0,80 m, z = 1,672/−1,428 m, radio 0,40 m. La carrocería se alarga a 5,96 m y se eleva 0,038 m para mantener los pasos de rueda alineados; el radio no se escala.
- La carrocería conserva su cabina hueca, asiento, salpicadero y volante. Se omite la superficie de vidrio para no añadir un material transparente no soportado por el shader simple del juego.
- Los ojos del conductor se ajustan a su cabina baja. Las poses visuales de los pasajeros se alinean con los bancos importados; sus plazas lógicas, capacidad y reglas no cambian.
- Los dos OBJ se montan como dos mallas estáticas, **sin colisión importada**. Si no están disponibles, aparece el modelo procedural anterior en vez de un vehículo invisible.
- El portón conserva su proporción respecto a la caja y queda ajustado a su borde. **La orientación del OBJ, las juntas de caja/portón, el asiento y la vista del conductor son comprobaciones pendientes en Unity.**

Conversión reproducible:

```powershell
py -3 tools/importar_camioneta_vega.py <vintage-truck.glb> game/Assets/Resources/Vega
powershell -NoProfile -ExecutionPolicy Bypass -File tools/adaptar_pintura_camioneta.ps1 game/Assets/Resources/Vega
```

El segundo comando procesa una copia en la carpeta del juego y no cambia la política global de PowerShell. No es necesario volver a ejecutarlo después de cada compilación.

## DP 28 y Mosin Nagant — evaluación, todavía no integración

`ultimate-low-poly-guns-ww2.zip` tiene SHA-256 `6f005060f759c9e6cdb02ffb1cea8b935909c8694e45ff0a114748002df96dd5` y el catálogo local lo declara **CC BY 4.0**, con crédito a **TastyTony y Pichuliru**. Se extrajeron a una carpeta temporal únicamente:

- `Guns/World War 2/LMGs/DP 28.blend`: 1.263.064 bytes.
- `Guns/World War 2/Rifles/Mosin Nagant.blend`: 809.756 bytes.
- `PichuliruPalette.png`: 332 bytes, PNG RGBA de 8 × 8.

**Atribución provisional registrada:** *Ultimate Low Poly Guns World War 2*, TastyTony y Pichuliru, [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/), paquete publicado en [OpenGameArt](https://opengameart.org/node/129908), con adaptaciones todavía no incorporadas. Si se integra cualquier malla, habrá que conservar esta atribución y detallar los cambios realizados.

Los dos archivos tienen cabecera `BLENDER-v293`, de **64 bits y little endian**. La lectura acotada de bloques confirma un objeto `OBDP27`/`OBMosin`, otro objeto `.Rig` y una malla `ME` en cada archivo. Los nombres de huesos o la orientación no constituyen puntos de mira verificables. No hay Blender ni bibliotecas de Blender instalados. Unity requiere exportar esos archivos a un formato compatible o disponer de Blender para el flujo propietario; no se van a copiar directamente al proyecto.

### Qué exige una integración válida

1. Leer y revisar las mallas, materiales y la paleta; no aceptar todo el paquete ni sus archivos no usados.
2. Confirmar dimensiones, orientación y separación de cerrojo/cargador/bípode. Las animaciones y puntos de agarre **no pueden deducirse del nombre del arma**.
3. Exportar solo DP y Mosin a OBJ/FBX con conversión documentada; revisar UV, caras, normales y tamaño.
4. Medir `Muzzle`, `Sight`, `RightHand`, `LeftHand`, `MagHand` y `BoltHand` en el espacio del arma. Ajustar las dos manos y el alza en Play, con el cuerpo fuera del centro de visión al apuntar.
5. Conectar las piezas móviles a `Gunsmith.Work` sin cambiar daño, cadencia, munición, IA ni reglas. La DP debe conservar el disco y su bípode; el Mosin, cerrojo y peine.
6. Conservar los créditos CC BY 4.0, explicar modificaciones y enlazar la licencia. La simple descarga o lectura binaria **no equivale a una evaluación visual completada**.

Estado: **evaluación estructural preliminar registrada; exportación y revisión visual pendientes**. No se han integrado las armas ni se afirma que miras y manos estén alineadas. La siguiente tarea separada es exportar selectivamente DP/Mosin y medir sus puntos en primera persona.

## Otros paquetes revisados, sin importación en este bloque

| Paquete | Licencia y autoría | Decisión |
|---|---|---|
| OpenSplinePlacer | **MIT**, RobProductions (2026). `LICENSE` comprobado. | No se copia: necesita `UnityEngine.Splines` y `UnityEngine.Mathematics`, ausentes del proyecto, y las calles ya vienen del escenario compartido. |
| ConvexColliderCreator | **MIT**, Justin Couch (2020). | No necesario: la colisión del vehículo es autoritativa en el núcleo. Importarlo no mejoraría esa separación. |
| Randomation Vehicle Physics | **MIT**, Justin Couch (2021); sonidos con licencias separadas. | No se importa código, modelos ni sonido. No se sustituye la conducción ni se mezclan físicas. |
| Quaternius Medieval Village y Universal Animation Library 2 | **CC0**, según sus `License.txt`; Quaternius. | Reservados: no se añade una aldea distinta ni un rig/animación sin necesidad para este bloque. |
| Mobiliario Kenney | **CC0** y ya integrado selectivamente. | Se mantienen los muebles existentes; no se reimporta un kit completo. |
| `etlegacy-source.zip` | GPL-3.0-or-later. | Fuera de este bloque: no se mezcla código GPL ni recursos de otro juego. |

Estas decisiones evitan convertir una prueba pequeña en una importación masiva o en un cambio de arquitectura.
