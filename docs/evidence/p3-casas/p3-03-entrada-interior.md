# P3-03 · Entrada e interior de la casa aragonesa

Fecha: 22-12-2026. **Nada visto en Unity** (ADR 0005). Render de Blender, no captura del juego: [render_interior.png](render_interior.png). La lámpara del render solo existe en Blender.

## Qué hay

| Pieza | Medidas | En el núcleo |
|---|---|---|
| Portada de medio punto con dovelas (calle, borde `y1@5`) | Hueco de 3 m; arranque a 1,9 m, clave a 3,4 m | Hueco de puerta de 3 m (`House.DoorWidth`) |
| Puerta de corral adintelada (borde `y0@5`) | Hueco de 3 m, dintel a 2,5 m | Hueco de 3 m |
| Zaguán pasante | 2,2 m libres entre la escalera y la cadiera, vigas a 2,96 m | Recorrido `interior` de puerta a puerta |
| Escalera de obra contra el muro oeste | 1,1 × 6,0 m, 16 peldaños hasta el forjado | `wall` (macizo): el núcleo no tiene planta alta |
| Hogar con cadiera contra el muro este | 2 × 2 m, respaldo a 1,15 m | `cover` (cobertura baja) |
| Ventanas | Postigos interiores cerrados | Muro: no se ve ni se dispara a través |
| Hojas de la portada y del corral | Abiertas hacia dentro, pegadas a las jambas | No estrechan el paso |

## Cómo se comprueba

1. **En Blender, sobre la malla montada** (`measure_against_core` en `tools/blender/casa_aragonesa.py`): 348 rayos horizontales a 0,3, 1,0 y 1,7 m, cada 0,25 m, en los cuatro muros. Donde el núcleo pone muro, la malla tapa; en la banda de paso de cada puerta (a 0,45 m de cada jamba), está libre. **0 discrepancias.** Altura libre medida hacia arriba en esa banda: **3,08 m** en la portada y **2,50 m** en el corral. El zaguán está libre de puerta a puerta. El resultado se escribe en `art/casas/medidas.json`.
2. **En .NET** (`tests/Frente.Core.Tests/AragoneseHouseTests.cs`, 5 pruebas), con ese JSON:
   - el script usa el mismo grueso de muro, ancho de puerta, holgura de cuerpo y altura de pie que el núcleo;
   - las dos puertas miden 3 m y dejan al menos 2,2 m libres (el `DoorClear` de Unity, más que 1,8 m de soldado + 0,1 m de margen);
   - 0 discrepancias en los rayos y zaguán libre;
   - el buscador de caminos va de la calle al zaguán y al corral; `WalkableLine` cruza recto por el eje y a 0,95 m a cada lado;
   - la escalera es maciza y la cadiera da cobertura baja frente a quien entra por la portada;
   - las ventanas bajas son muro para el núcleo y no dan línea de visión; la portada sí;
   - el pajar es una fachada cerrada, sin puertas.

## Límites

- La prueba compara la malla con el núcleo, no con lo que hará Unity: falta ver en Play la orientación del FBX, la escala de importación y si la cámara en tercera persona choca con las vigas.
- La escalera no lleva a ninguna parte jugable. Es honesto con el núcleo, pero alguien puede intentar subir.
- El umbral de piedra sobresale 3 cm. No cuenta en el núcleo.
