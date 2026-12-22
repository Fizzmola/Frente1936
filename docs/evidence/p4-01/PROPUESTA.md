# P4-01 · Propuesta de zonas para casas aragonesas y utilería en La Vega

Fecha: 22-12-2026. Rama `task/P4-01-plano-vega`, desde `5a487a6` (candidata P2). **Es solo una propuesta.** `pueblo_de_la_vega*.scenario` y `vega_layout.inc` no cambian. **Nada visto en Unity** (ADR 0005). Es un plano de trabajo y no sustituye al pueblo definitivo, que tiene su propia fase.

![Zonas de la propuesta sobre la Conquista](plano_vega_propuesta.png)

Las zonas están en [`zonas_propuesta.txt`](zonas_propuesta.txt) y se dibujan con:

```
py -3 -I tools/plano_vega.py game/Assets/StreamingAssets/Scenarios/pueblo_de_la_vega.scenario docs/evidence/p4-01/plano_vega_propuesta.png --titulo "PUEBLO DE LA VEGA / PROPUESTA P4-01" --zonas docs/evidence/p4-01/zonas_propuesta.txt
```

Coordenadas en metros del núcleo: x hacia el este, y hacia el sur, con la esquina noroeste de cada huella (`x y ancho fondo`). Las piezas son las de P3: `aragonesa` (10 × 8 m), `pajar` (8 × 8 m) y `fuente` (pilón de 3,2 × 1,4 m con pilar de 0,8 × 0,8 m), descritas en [`art/casas/medidas.json`](../../../art/casas/medidas.json). Además se reutilizan `steps`, `cover` y `wall`, que ya usa el escenario. **Coste: 0 €. No hay recursos nuevos.**

## Lo que dice el plano

- **Todos los taludes de más de 30° son bordes de terraza de casa.** La ladera natural de la meseta (`mesa 111 70 45 64 5.5`) no pasa de 23,5°, que es el máximo de la curva de suavizado: 5,5 m × 1,5 / 19 m. Hay 161 casillas de 2 m de más de 30° en 13 zonas, y 9 de esas zonas están a menos de 1 m de una calle ([taludes_conquista.txt](taludes_conquista.txt)). Conquista y Ofensiva comparten las mismas.
- Las cotas que da `plano_vega.py` coinciden con las del núcleo publicadas en P3-09, con una diferencia de 0,01 m o menos (prueba `test_reproduce_las_cotas_del_nucleo`).
- **Hallazgo nuevo: la calle este.** El borde norte de la calzada de la calle este (y = 80) cruza dos bordes de terraza de la casa (158, 68), que asienta a 3,39 m entre la meseta (5,5 m) y el campo (0 m). En y = 79–80 el suelo baja 2,1 m en 4 m entre x = 154 y 158 (1,34 m en los dos primeros) y 2,2 m en 2 m entre x = 170 y 172. Por ahí pasan el camión nacional y los que llegan de la base este. Ni P3-09 ni P4-09 lo habían señalado.

## Zonas

| Zona | Qué se pone | Coordenadas (`x y ancho fondo`) | Problema que resolvería | Riesgo y comprobación |
|---|---|---|---|---|
| **Z1** · Entrada este | Fila de pajar, casa aragonesa y pajar con las fachadas a la calle este. La casa lleva la portada en `y1@5` y la puerta del corral en `y0@5`, como en el tramo P3. | `house 174 70 8 8` + `dress pajar`; `house 182 70 10 8 y1@5 y0@5` + `dress aragonesa`; `house 192 70 8 8` + `dress pajar` | (1) **Probar la casa de P3 en el mapa real sobre suelo llano.** El suelo está a 0,00–0,04 m, lejos de los taludes, así que el FBX se puede comprobar sin el problema de las terrazas. (2) La entrada nacional solo tiene dos carros de cobertura (`cover 140 86`, `cover 152 78.5`), mientras que la Era tiene cuatro almiares. La Conquista va 38–26 a favor del bando 0 en 64 semillas, aunque no es significativo (p ≈ 0,17). | Cambia las líneas de tiro de la calle este y el equilibrio. Hay que repetir `Frente.Headless` con las semillas 57–120. La prueba `AragoneseHouseTests` (línea 235) exige hoy que la Vega no use piezas aragonesas: habría que cambiarla de forma deliberada. Queda a 2 m del borde de la calzada y a 4 m de la línea de base (x = 204). |
| **Z2** · Entrada oeste | Fuente de pilar: pilón `cover` y pilar `wall`, como en P3-05. | `cover 33 66 3.2 1.4` + `dress fuente 33 66 3.2 1.4`; pilar `wall 34.2 65.2 0.8 0.8` | Da una referencia para orientarse desde la base oeste. Desde (12, 75), por la Ronda, el pilar de 3,9 m queda a unos 24 m y marca dónde gira la calzada hacia la Era (x = 39). Ahora la Era se reconoce por los almiares, que son bajos. | Es una cobertura más junto al despliegue del bando 0, el que ya gana más: compensar con Z1. Fuera de la calzada (borde en y = 71,8) y fuera del sector de la Era. Misma prueba de `AragoneseHouseTests` que en Z1. |
| **Z3** · Subida Era → Plaza (punto 2) | Escalera de piedra ante la puerta oeste de la casa (60, 59) y pretiles bajos a los lados, en el borde de su terraza. | `dress steps 56.5 63.5 3 3`; `cover 56.2 57 0.6 5.5`; `cover 56.2 67.5 0.6 3.5` | La puerta `x0@6`, en (60, 65), da a un talud de unos 42° hacia la Era: el suelo pasa de 2,43 m a 4,25 m entre x = 56 y 58. El umbral pasa la prueba de P3-09 (≤ 0,8 m a 1,5 m), pero más abajo hay un escalón de tierra. La escalera y los pretiles hacen que se lea como un bancal construido y no como un error del terreno. | `steps` es de suelo y no cambia la navegación. Los pretiles sí son cobertura: deben quedar a un cuerpo (0,4 m) del almiar `cover 54 63`. Hoy la separación es de 0,54 m en diagonal. El arreglo de fondo (asentar la casa sin un salto de 2,3 m) es del pueblo definitivo. |
| **Z4** · Escuela (72, 16) (punto 1) | Escalera desde la puerta sur de la escuela hasta el Camino de los Corrales. | `dress steps 76.5 30.4 3 2.6` | La puerta `y1@6`, en (78, 30), sale a 1,94 m y el camino de y = 33 cruza la ladera: 2,77 m en y = 32 y 4,92 m en y = 34. Es un talud de hasta 50° a lo ancho del camino. | La escalera solo resuelve la salida de la puerta. **El camino en sí sigue en talud.** Moverlo o asentar la escuela a la cota de la meseta es del pueblo definitivo. No se propone un pretil en y = 34,6, porque quedaría a 0,1 m del camino. |
| **Z5** · Casa (64, 98) (punto 3) | Escalera de piedra de la puerta este al Pasaje de la Labor. | `dress steps 75.4 101.5 3 3` | Es el pico de 37° que P4-09 midió en la fase 2 de la Ofensiva. La puerta `x1@5`, en (75, 103), sale a 3,08 m, nivel que se mantiene hasta x = 76, y en x = 78 el suelo ya está a 4,60 m. Es el mismo caso de la puerta movida en P3-09, pero aquí la puerta da al pasaje y conviene mantenerla. | Solo es visual. Habría que comprobar en Play que la escalera coincide con el escalón del suelo. Si no basta, la alternativa es la de P3-09: mover la puerta al muro sur, que ya tiene `y1@6`, y dejar el este ciego. |
| **Z6** · Calle este junto a la casa (158, 68) | **Sin pieza.** Solo se marca para la fase del pueblo definitivo. | Borde norte de la calzada, x = 154–174, y = 78–80 | Hay dos caídas de más de 2 m en el borde de la calzada del camión nacional (hallazgo nuevo, arriba). | Probé a añadir pretiles (`cover 154 78.6 3.6 0.8`): se pisan con el carro `cover 152 78.5` y quedan a menos de un cuerpo de la casa y de la calzada. La solución es asentar la casa (158, 68) a la cota de la meseta o sacarla al llano. Eso toca las terrazas y queda para el pueblo definitivo. |
| **Z7** · Corrales del sureste | La casa aragonesa sustituye a la casa cerrada (146, 120), de 9 × 12 m y sin puertas. | `house 146 122 10 8 y0@5 y1@5` + `dress aragonesa 146 122 10 8` (en lugar de `house 146 120 9 12`) | La planta dice que «el resto son fachadas cerradas»: esta casa es un bloque sin uso junto al Puesto de Socorro. Con la casa aragonesa habría un interior con dos puertas en suelo llano (0,09 m) y un paso norte–sur entre la almazara y el campo. | Cambia la navegación del flanco sur. Hay que pasar `EveryDoorHasALevelReachableThreshold`, `VegaRouteTests` y `Frente.Headless`, y cambiar la misma prueba de `AragoneseHouseTests` que en Z1. |

### Utilería: dónde y por qué

- **Z3, Z4 y Z5** son la utilería que más valor tiene ahora: escaleras y pretiles que explican los bordes de terraza en los tres puntos conflictivos de los recorridos principales. Se pueden aplicar sin tocar el algoritmo de terrazas.
- **No se propone más utilería en la Plaza ni en la Era.** La Plaza ya tiene pozo, abrevadero, sacos y mostrador. En la Era, la revisión P4-09 relacionó un pico de atascos con bots junto a los almiares (semilla 68), así que más piezas pequeñas ahí lo empeorarían.
- Reglas para cualquier pieza nueva, como en VEGA_RECORRIDO: rectángulo real, fuera de los obstáculos y a un cuerpo (0,4 m) de cualquier calle, umbral o paso interior. Solo recursos ya registrados.

## Orden sugerido si se aprueba

1. **Z3, Z4 y Z5** (solo `steps` y dos `cover`). Es el menor riesgo y no cambia el equilibrio de forma apreciable. Comprobar con `VegaRouteTests`, `VegaFurnitureFits` y Play.
2. **Z1 y Z2 juntas**, para no inclinar el equilibrio hacia un solo bando. Comparar con `Frente.Headless`, Conquista con las semillas 57–120, contra `5a487a6`.
3. **Z7**, solo después de ver en Unity la casa de Z1.
4. **Z6** y el fondo de Z3 y Z4, en la fase del pueblo definitivo: revisar cómo asientan las casas de ladera (`World.TerraceHouses`).

## Fuentes y límites

- Datos: `vega_layout.inc` en `5a487a6`, `docs/evidence/p3-casas/p3-09-casa-era-sur.md` y `p4-09-recorrido-era-plaza.md`, y `docs/VEGA_RECORRIDO.md`.
- Ninguna coordenada de esta propuesta se ha probado en el núcleo como escenario. Se comprobaron contra la planta actual con `plano_vega.py`, que mide si se pisan con casas, obstáculos y calles y lee el suelo y los taludes. La prueba `test_zonas_de_la_propuesta` comprueba Z1 y Z2.
- Los rasgos aragoneses de las piezas de P3 siguen **sin contrastar con fuentes históricas** del repositorio (P3, «Pendiente»). Son una aproximación plausible.
