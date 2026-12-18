# Vega: teja, revoco y camioneta de prueba visual

Fecha: 18-12-2026. Rama: `fix/revision-jugable-pueblo`. Base: revisión 8, `624db60b5298ba82eb9b7fecdc83f49455293737`.
Coste añadido: **0 €**. Solo archivos locales de los dos catálogos indicados por el usuario; no se descargó nada nuevo.

## Alcance implementado

- **Plaza:** revoco CC0 de Rob Tuytel/Poly Haven en la iglesia, ayuntamiento y tres viviendas que cierran el recinto; teja CC0 en los tejados de la Vega. Los interiores, puertas, caminos, cotas, colisiones y demás escenarios no cambian. **Arén no se modifica.**
- **Camioneta:** dos mallas OBJ del GLB CC0 de Grab3D (carrocería y portón), 14.469 triángulos y dos texturas. Repintado oliva sin insignias. Estilo años 40, **adaptación provisional, no vehículo histórico identificado de 1936**.
- **Transporte conservado:** la simulación, caja de 6 × 2,2 m, plazas lógicas, giro y rodadura de ruedas y conducción no cambian. No se importa Randomation, ConvexColliderCreator ni colisión de malla. Los asientos visuales y ojos se adaptan a la cabina del recurso; los otros siete pasajeros mantienen su bando, plaza y animación.
- **Escala:** carrocería de 5,96 × 2,178 m, ruedas de radio 0,40 m y ejes z = 1,830/−1,563 m. Altura visual +0,038 m. Dos mallas sin colisión. Reserva procedural si no se puede cargar el recurso.
- **Créditos:** Grab3D, Rob Tuytel/Poly Haven, TastyTony y Pichuliru registrados en `ASSET_LICENSES.md`. La licencia original de Grab3D acompaña al recurso.
- **Armas:** DP y Mosin se evalúan como archivos Blender separados, **no integrados**. Miras, manos y piezas móviles quedan pendientes de exportación y revisión; no se cambia `Gunsmith` ni las reglas.

Detalles de origen, hashes, adaptaciones y paquetes rechazados: [recursos de la Vega](../research/2026-12-18-recursos-vega.md).

## Comprobaciones ejecutadas

1. `py -3 tools/comprobar_recursos_vega.py`
   - **Correcto:** 14.469 triángulos, UV en 0–1, índices válidos y normales unitarias.
   - Carrocería montada 2,178 × 5,960 m; cuatro ejes documentados; sin colisión importada.
   - Teja y revoco conservan los SHA-256 de `origenes.json`.
2. `dotnet build tests/Unity.CompileCheck --no-restore` → **0 errores, 0 avisos**.
3. Compilación temporal, fuera del repositorio, contra los ensamblados instalados de **Unity 6000.3.23f1** → **0 errores, 0 avisos**. No se ejecutó el editor, importador ni Play.
4. `git diff --check` → sin errores de espacios.

Durante el trabajo se corrigieron: una malla combinada redundante, nombres C# duplicados, una doble inversión de coordenadas en la conversión OBJ, el radio de rueda, el portón sobredimensionado, la altura de pasajeros y la posición de los ojos del conductor. El OBJ combinado descartado no se publica.

**No hay capturas de Unity ni prueba visual completada.** La compilación no demuestra la orientación de caras, el portón, la lectura de materiales ni la comodidad del conductor. Tampoco hay build de Windows, benchmark ni cierre de F01-001. La revisión 8 mantiene abierta la revisión del atasco (13,0 % frente a 7,25 %) y del 6–0; este bloque visual no pretende resolverlos.

## Ruta corta de prueba en Unity

Abrir `game/` en **Unity 6000.3.23f1**, dejar importar los dos OBJ y sus JPG, y comprobar que no hay errores en Console. No se necesita ningún paquete nuevo ni Blender para la camioneta.

1. Ejecutar **Pueblo de la Vega → Conquista 32 contra 32**. Anotar el commit.
2. **F7 General:** observar la Plaza y los tejados. **F6 Calle:** comprobar revoco en fachadas de iglesia/ayuntamiento, textura no estirada, puertas libres y tejados estables.
3. Ir al camión republicano de `(8,75)`. Desde el exterior, comprobar:
   - morro apuntando al este, sin caras invisibles ni carrocería duplicada;
   - cuatro ruedas apoyadas, dentro de los pasos de rueda y sin atravesar la cabina;
   - portón unido a la caja, sin hueco evidente;
   - oliva apagado, madera y ausencia de insignias o vidrio opaco.
4. Subir con **E**, alternar primera/tercera persona. Desde el asiento, revisar manos, volante, salpicadero, techo y visión de la calzada. Girar a izquierda/derecha: las ruedas delanteras deben dirigir y todas rodar sin deslizar fuera de los guardabarros.
5. Conducir por la Ronda hasta **Huerta `(94,128)`**, no por el Pasaje de la Labor. Comprobar que subir/bajar con E y las siete plazas siguen funcionando.
6. Guardar capturas reales de F7, F6, exterior del camión y cabina. Registrar fallos y no marcar el bloque visual como aprobado sin ese resultado.

## Evaluación DP/Mosin pendiente

Se comprobaron las licencias y cabeceras de los `.blend` indicados: cada uno tiene malla y rig, con nombres `OBDP27` y `OBMosin`. No hay Blender instalado. **No se ha evaluado visualmente ni integrado ninguna malla.** Para avanzar se necesita exportar selectivamente DP/Mosin, conservar CC BY 4.0 y TastyTony/Pichuliru, medir puntos de mira/boca/manos y revisar animaciones en Play. No es aceptable deducir esa alineación de los nombres de objetos.

Los demás paquetes —OpenSplinePlacer, ConvexColliderCreator, Randomation, utilería, árboles y animaciones— se revisaron por licencia pero **no se importaron**. Sus módulos no son necesarios para esta prueba o exigirían paquetes y cambios de arquitectura fuera del alcance.
