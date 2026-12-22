# P4-09 (adelanto) · Recorrido del despliegue a la Era y a la Plaza

Fecha: 22-12-2026. Sobre `76b25f4` (con P3-09 aplicado). **Sin cambios de código:** no encontré un problema del recorrido que se pueda arreglar con un cambio pequeño sin tocar el pueblo entero. Nada visto en Unity.

## Caminos del buscador

`herramientas/ruta_vega.cs` (fuera de la suite) pide el camino al `Pathfinder` y lo recorre cada 0,5 m. Mide el rodeo frente a la línea recta, la holgura mínima a cualquier obstáculo y la pendiente máxima del suelo.

| Escenario | Desde → hasta | Largo | Rodeo | Holgura mín. | Pendiente máx. |
|---|---|---|---|---|---|
| Ofensiva | Aparición de la fase 1 (8, 118) → Era | 61,7 m | 1,02 | 4,24 m | 1° |
| Conquista | Base oeste (12, 75) → Era | 34,8 m | 0,99 | 6,00 m | 1° |
| Conquista | Base oeste (12, 40) → Era | 48,4 m | 1,02 | 1,00 m (en 39, 67) | 1° |
| Conquista | Base oeste (12, 110) → Era | 52,1 m | 1,01 | 3,00 m | 1° |
| Conquista | Era → Plaza | 65,7 m | 1,02 | 2,00 m | **34°** en (56,5, 73) |
| Ofensiva | Línea de la fase 2 (70, 60) → Plaza | 61,3 m | 1,39 | 1,50 m | 13° |
| Ofensiva | Línea de la fase 2 (70, 100) → Plaza | 53,9 m | 1,14 | 1,00 m | **37°** en (76,5, 103) |

El despliegue hasta la Era es directo, llano y con holgura. Ningún tramo pasa por un hueco más estrecho que una puerta.

## Atascos

`Frente.Headless stuck`, semillas 57–68: 3,81 % en Ofensiva y 3,00 % en Conquista. Entre el despliegue y la Era el peso es **0** en las 30 primeras posiciones de ambos modos. Junto a la Era se concentra el 32–38 % del peso, pero el 83 % viene de la semilla 68 y a partir del minuto 10 (tics 12.000–15.000): bots que investigan o se cubren junto a los almiares, sin ningún obstáculo a 0,8 m. No es un problema del recorrido de llegada.

## Lo que sí se reproduce: taludes de terraza en la subida a la Plaza

Los dos picos de pendiente son el mismo efecto de terraza que P3-09 encontró en la casa de la era sur. En (56–58, 70–73) el suelo pasa de 2,5 a 4,7 m en 2 m, en el borde de la terraza de la casa (60, 59) sobre la ladera del casco. En (76,5, 103) pasa lo mismo junto a la casa (64, 98). El núcleo no limita pendientes, así que los bots no lo notan. En Unity se verá como un escalón de tierra junto a la calzada.

**Probé ensanchar la transición** (`TerraceBlend` de 3 a 5 m): la pendiente de la Era a la Plaza empeora a 37° y la de la fase 2 baja a 25°. La rejilla de 2 m y las terrazas vecinas se pisan entre sí. No hay arreglo de una constante: hace falta revisar cómo se asientan las casas de la ladera, y eso toca todo el pueblo. Lo dejo para la fase del pueblo definitivo, sin aplicar.

## Qué mirar en Unity

En la Conquista de la Vega, sal de la base oeste por la Ronda hasta la Era y sube hacia la Plaza pegado al norte de la calzada, junto a la casa (60, 59). Busca un escalón de tierra brusco entre x = 56 y 58. En la Ofensiva, en la fase 2, mira lo mismo al este de la casa (64, 98).
