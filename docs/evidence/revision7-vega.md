# Revisión 7: tramo jugable del Pueblo de la Vega

Fecha: 18-12-2026. Rama: `fix/revision-jugable-pueblo`.

## Alcance y límites

Bloque cerrado en el **mapa principal real**, `pueblo_de_la_vega.scenario` (216 × 150 m): **entrada republicana → Plaza → patio suroeste → Huerta**. Arén permanece como escenario independiente, sin cambios. `village_32.scenario` es otro mapa de pruebas y no se usó para ubicar los edificios ni para atribuir sus métricas a la Vega.

Se reutilizan los recursos ya registrados en `ASSET_LICENSES.md`: Kenney Fantasy Town, muebles, Survival Kit, KernelCAD y Poly Haven. No se ha descargado ni comprado ningún recurso. Coste adicional: **0 €**.

## Implementado

- Iglesia reconocible sobre la huella real `(97,49)–(115,61)`: nave de cal templada, zócalo, teja, portada hacia la Plaza y campanario integrado. La torre es solo imagen; no hay posición elevada jugable.
- Ayuntamiento en la casa accesible `(118,88)–(132,100)`: cornisa, contraventanas, balcón alto y frontón, sin cerrar sus dos puertas.
- Pozo sobre la cobertura baja existente `(106,73)–(108,75)`, con acabado `dress well`. No se duplica su cuerpo ni se crea una colisión decorativa. Dos puestos de mercado Kenney despejados de esa cobertura y del eje de paso.
- Dos interiores señalados: el ayuntamiento y la casa de paso del patio `(84,108)–(96,118)`. Se conservan los muebles existentes y se añaden mesa, banco, farol y caja solo cuando el espacio está libre. Los techos usan la lógica de ocultación al entrar que ya existía.
- Caminos continuos de entrada a Plaza y de Plaza a Huerta. El trazado suroeste pasa por el patio y por las dos puertas reales de la casa. La barricada de la iglesia corta visualmente su callejón; no se dibuja una carretera atravesando un muro.
- Vegetación baja y frutales en los bordes del patio y la Huerta, evitando obstáculos del núcleo. Luz de tarde neutra exclusiva de la Vega: el sol es más bajo y casi blanco, sin el tinte amarillo global. Los otros mapas conservan su ambiente.
- Ficha de mapa y texto del menú actualizados. Puntos de cámara: **F6 Entrada** (a pie), **F7 Tramo** (vista aérea), **F8 Interior**, **F10 Patio**.
- Diagnóstico opcional `Frente.Headless stuck`: agrupa los atascos ya registrados por `Simulation.Think` por zonas de 6 × 6 m, conservando semilla, tic, soldado, acción, destino, obstáculo cercano y motivo. La suscripción no altera decisiones, azar, colisiones ni guardados; no es una corrección de IA.

## Pruebas ejecutadas en el PC

- `dotnet test tests/Frente.Core.Tests --no-restore` → **149 superadas, 0 fallidas**. Las cuatro pruebas nuevas de `VegaRouteTests` comprueban el recorrido a pie, las puertas reales, el pozo como cobertura baja, la ficha y las cámaras, y las rutas de los dos camiones a todos sus desembarcos.
- `dotnet build tests/Unity.CompileCheck --no-restore` → **0 errores, 0 avisos** contra firmas mínimas. No es una ejecución de Unity.
- `dotnet run -c Release --project src/Frente.Headless -- game/Assets/StreamingAssets/Scenarios/pueblo_de_la_vega.scenario 57 12` → **12 batallas completas**, victorias **7–5**. Los resultados y las 12 huellas coinciden con la base tomada antes de los cambios.
- `dotnet run -c Release --project src/Frente.Headless -- stuck game/Assets/StreamingAssets/Scenarios/pueblo_de_la_vega.scenario 57 12 30` → las mismas 12 huellas; **906 967 decisiones de viaje, 66 480 de peso de atasco: 7,33 % agregado** (7,25 % si se promedian los porcentajes redondeados por partida).
- En esa muestra: **3,00 transportes decididos, 2,25 salidas, 2,00 viajes completos, 0,25 marchas atrás y 1,92 regresos** por partida; **0,83 s por bot y minuto dentro de casas**; 52 cambios de estado de muros/vallas y 25 reparaciones en total.

## Atascos: qué quedó localizado y qué no se afirma

La métrica **no mejora** respecto de la base. Los puntos más repetidos están en la calle nacional, la Plaza y la Huerta. La semilla 60 muestra un caso reproducible junto a la esquina del muro `(108,116)–(114,116.3)`: el soldado 46 alterna aproximadamente entre `(113.787,117.202)` y `(114.813,117.031)` mientras intenta ir a los sacos de la Huerta. Es una aproximación local a la esquina y al punto de obra, no una carretera visual que explique por sí sola el problema.

Se probaron y se retiraron: limitar la separación entre compañeros (rompió dos regresiones), aceptar una casilla bloqueada como llegada (no cambió ninguna huella), desactivar la separación en laboratorio (empeoró la semilla 68), una salida local de esquina que no encontraba salida, admitir llegada al borde en el buscador (no resolvió el caso) y mover el anclaje a `(121,119)` (resultado neutro, sin mejora). **No hay ninguno de esos experimentos en el bloque final.** Queda pendiente una corrección dirigida de esa aproximación y su comparación; no se presenta como resuelta.

## Recorrido pendiente en Unity, sin capturas simuladas

No se ha ejecutado Unity por el flujo del proyecto (ADR 0005). La compilación y el plano de escenario no demuestran el aspecto ni el control en primera persona. Abrir `game/` en Unity 6000.3.23f1, rama actual, y jugar **Pueblo de la Vega → Conquista 32 contra 32**:

1. **F6 Entrada:** recorrer a pie hacia la Plaza; comprobar calle continua, lectura de fachadas, vegetación, luz neutra y ausencia de una losa rectangular al mirar el borde.
2. **F7 Tramo:** comparar la vista aérea con F6. Deben reconocerse iglesia, ayuntamiento, pozo, patio y Huerta. Comprobar que ningún camino atraviesa edificios y que la barricada corta el callejón.
3. **Ayuntamiento y casa del patio:** entrar y salir por las dos puertas, comprobar techo, muebles, colisiones, ausencia de piezas incrustadas y lectura a la altura de los ojos. En la casa `(84,108)`, cruzar por la puerta sur `(90,114)` y la este `(96,113)` hacia la Huerta.
4. **F10 Patio:** revisar la salida al campo, plantas, frutales, pozo y mercado. Confirmar que la decoración no bloquea ni crea coberturas falsas.
5. **Camión:** conducir desde la base republicana hasta el desembarco suroeste `(54,126)` y repetir con el camión nacional hasta su desembarco. Revisar giros, cabina y desembarque a pie.
6. **Destrucción y obra:** romper la valla próxima a la Huerta y construir los sacos junto a `(116,118)`. Observar la aproximación del Ingeniero y la esquina del muro descrita arriba; guardar semilla, posición y resultado.
7. Guardar capturas **antes/después reales** de F6 y F7 si se dispone de ellas. Anotar excepciones, build de Windows y benchmark por separado. F01-001 permanece abierta.
