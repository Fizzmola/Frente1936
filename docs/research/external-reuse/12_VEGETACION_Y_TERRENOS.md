# 12 · Vegetación y terreno

**Conclusión:** el dibujo de plantas ya está bien resuelto. Falta que se reconozcan las especies.

| Id | Recurso | Autor | Licencia | Color | Triángulos | Encaje | Prioridad | Nota |
|---|---|---|---|---|---|---|---|---|
| F01 | [Ocho olivos](https://sketchfab.com/3d-models/mediterranean-olive-tree-8d26873797884b8288eb1aa1a2d8361a) | Stuffin3D.com | CC0 1.0 | AMARILLO | 27.731 | Alto en el Bajo Aragón; en Arén, solo si se documenta | P2 | De 18.000 a 29.000 triángulos: hay que hacer niveles de detalle. Confirmar cómo se hicieron. |
| F02 | [Nature Kit](https://kenney.nl/assets/nature-kit) | Kenney | CC0 1.0 | VERDE | - | Bajo: estilo muy plano | P3 | - |
| F03 | [shrub_01 a 04, grass_medium_01 y 02, tree_small_02](https://polyhaven.com/a/shrub_03) | Poly Haven | CC0 1.0 | VERDE | - | Medio | P2 | Medir triángulos al descargar. |

## Estado

Copas y hierba se dibujan por tandas. En Arén, agrupar redujo las llamadas de plantas entre un 65 y un 80 % en las cuatro vistas contadas, con los mismos triángulos. No hace falta un sistema de hierba externo; los más conocidos (ColinLeung, InfiniteGrass) son para URP.

## Especies por zona

Propuesta de trabajo. Debe contrastarse con fuentes antes de llamarla reconstrucción.

| Zona | Dominantes | Ribera |
|---|---|---|
| Arén (Ribagorza) | Carrasca, quejigo, boj, almendro | Chopo, sauce, zarza |
| Belchite y Bajo Aragón | Olivo, viña, romero, esparto, cereal | Tamariz, caña |
| Vega | Huerta, frutales, nogal | Chopo, caña |

## Presupuesto por árbol

| Distancia | Triángulos |
|---|---|
| Cerca | hasta 3.000 |
| Media | 800 |
| Lejos | 150 o una imagen plana |

Los olivos CC0 de Stuffin3D.com tienen entre 18.000 y 29.000 triángulos. Sirven como origen para simplificar.

## Terreno

- Relieve del IGN (CC BY 4.0) ya usado en Arén; mismo proceso para Belchite.
- Zanjas solo en puntos preparados (RX-034), nunca terreno libre. Wire and Rifles confirma que guardar una lista de operaciones facilita guardado y red.
- El barro y las roderas pueden ser visuales, sin cambiar la colisión.
