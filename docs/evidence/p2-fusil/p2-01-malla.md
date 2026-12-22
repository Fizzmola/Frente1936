# P2-01 · ¿Sirve la malla actual del fusil?

**Decisión: sí, sirve para P2.** No hace falta un modelo nuevo en Blender. Hay que corregir defectos concretos del generador, y eso se hace en `Gunsmith.cs` (P2-02 a P2-04).

## Qué es la malla actual

- No es un recurso importado. `Gunsmith.cs` genera el fusil en código, con perfiles extruidos, tubos y cajas, y lo mismo hace con las otras 10 armas. Lo usan el jugador en primera persona (`HeldWeapon`) y los soldados en tercera (`BattlefieldView`).
- **Procedencia y licencia:** el código es original del proyecto. No hay malla, textura ni medidas copiadas de otro juego. La veta de la madera es `PolyHavenGunstock.jpg`, CC0, y ya figura en `docs/ASSET_LICENSES.md`.
- Hay piezas móviles separadas: cerrojo y peine. Los puntos de agarre, mira, boca y expulsión están en `GunModel`. Las animaciones de cerrojo y recarga (`Gunsmith.Work`) y los sonidos de F03-039 dependen de esa estructura.

## Datos medidos

Salen de `herramientas/armero`, que compila el `Gunsmith.cs` real (`stats_d45392d.txt`).

| Modelo | Triángulos | Madera / acero / oscuro / latón | Largo | Alto | Ancho |
|---|---|---|---|---|---|
| Mauser 1893 | 504 | 72 / 260 / 72 / 100 | 1,236 m | 0,176 m | 0,052 m |
| Mosin-Nagant 1891 | 508 | 60 / 276 / 72 / 100 | 1,301 m | 0,176 m | 0,052 m |
| Mosquetón | 504 | 72 / 260 / 72 / 100 | 1,051 m | 0,176 m | 0,052 m |
| Con visor | 700 | 60 / 412 / 128 / 100 | 1,301 m | 0,255 m | 0,055 m |

- Los 100 triángulos de latón son el peine. Solo se ven durante la recarga.
- **Largos de referencia:** 1.235 mm para el Mauser español de 1893, unos 1.300 mm para el Mosin 1891 y unos 1.050 mm para el mosquetón de 1916. Son datos de conocimiento general, **no verificados con fuente** en este trabajo. `data/history/catalogo.tsv` mantiene `ARM-MAUSER-1893` y `ARM-MOSIN-1891` como POR VERIFICAR. La diferencia medida es de 1 mm o menos frente a esas cifras.
- El presupuesto es de unos 500 triángulos por fusil, con 4 materiales compartidos e instanciables. Encaja con el low-poly del proyecto y con 64–200 soldados en pantalla. Un modelo con más detalle no aporta nada a la distancia habitual en tercera persona.

## Por qué no un modelo nuevo

1. **Riesgo:** un FBX importado exigiría recalibrar en Play `Muzzle`, `Sight`, manos, cerrojo y peine, y eso solo puede hacerlo el usuario con Unity (ADR 0005). El fusil procedural ya tiene esos puntos coherentes y se pueden medir sin Unity.
2. **Coherencia:** las 11 armas comparten estilo y materiales. Cambiar solo una rompería el conjunto.
3. **Alternativa registrada:** el paquete CC BY 4.0 de TastyTony y Pichuliru (Mosin y DP) sigue en evaluación (`ASSET_LICENSES.md`). No incluye el Mauser 1893, que es el fusil principal. No se ha usado aquí.

## Defectos que sí hay que corregir

Vistos en `render/mauser_lado_d45392d.png` y `render/mauser_peine_d45392d.png`, y medidos con `armero checks`:

| Defecto | Medida | Dónde se corrige |
|---|---|---|
| Rendija entre la caja y el cañón, vista de lado: se ve el fondo a través del arma | 5,0 mm Mauser y mosquetón, 4,5 mm Mosin; más una holgura de 4 mm bajo el alza | P2-02 |
| La vaina salía por el alza, 21 cm por delante del cajón | z = 0,24 frente al cajón, que acaba en 0,13 | P2-13 (hecho) |
| La mano derecha salta 78 mm en un fotograma al ir a la manilla y se separa hasta 29 mm de la bola | `checks` | P2-03 |
| Los cartuchos del peine están de pie, con la bala hacia arriba, en vez de apuntar a la boca | latón 0,055 m de alto por 0,050 m de largo | P2-04 |

Renders: `tools/blender/render_arma.py` con Blender 5.3.1 sin interfaz y motor Workbench. Muestran forma y proporción, no el aspecto en Unity.
