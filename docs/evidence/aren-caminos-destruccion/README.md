# Arén: caminos, IA de aviones y tanques, destrucción y aspecto (25-12-2026)

Rama `task/aren-salidas-pequenas`. Unity 6000.7.1f1. Candidata para jugar: **nadie la ha jugado a mano todavía**.

![Plaza antes y después; carretera antes y piscina nueva; cementerio y fuente vieja; pueblo y bombas en el cementerio](capturas.jpg)

## Qué cambia

- **Caminos:** cuatro nuevos en `aren_grande`, sobre los trazos rojos del usuario, con talud suave. Un tanque los recorre sin salirse; cuesta máxima, 32 %. Órdenes nuevas del escenario: `camino` y `explanada`.
- **Aviones:** la IA despega, ataca, vuelve y aterriza. Vida de 260 a 420, bombas de 2 a 6 y munición de 400 a 600.
- **Tanques:** la IA los elige al desplegar, conduce y dispara. Tanques y camiones rápidos derriban tapias.
- **Destrucción:** se rompen tapias por trozos, vallas, trastos, tumbas y nichos; las casas aguantan menos y, antes de caer, pierden parte del tejado. Hoyos mayores y hasta 160. Todo se guarda (versión 26).
- **Fuente vieja, cementerio y polideportivo:** rehechos. La fuente, a ojo a partir de fotografías; cementerio y pista, con su contorno de OpenStreetMap e interior inventado.
- **Pueblo:** franja central de losa en las calles y losa en las plazas, más macetas, parras y trepadoras, y pilar propio en las esquinas de dos arcos.
- **Gráficos:** copas de hoja más menuda, cipreses de hojas, ciruelos que ya no salen negros, suelo cercano más definido y más contraste.

## Medidas

Portátil con AMD Radeon 860M integrada, 1920 × 1080, calidad Alta, mismas nueve cámaras de `aren_grande`, sin dibujar soldados. Una sola medida por versión: diferencias pequeñas son ruido.

| | Antes (`419ded7`) | Ahora |
|---|---|---|
| FPS medios | 56 | 56 |
| FPS del 1 % peor | 18 | 24 |

Con soldados y combate no se ha medido.

## Pruebas

- Núcleo: **467 de 467** (.NET 9). Nuevas: caminos con tanque, aviones de la IA (15 minutos simulados: 19 despegues, 7 aterrizajes, 22 bombas, ningún choque propio) y tapias y trastos rotos tras guardar y cargar.
- Batallas de IA (republicanos–nacionales): `aren_grande` 7–5 en 12, `aren_real` 5–7 en 12, `aren_1936` 11–7 en 18.
- Unity compila sin errores; capturas revisadas de los dos mapas y de bombas sobre el cementerio.

## Límites

- El mapa pequeño no tiene pistas ni aviones.
- El equilibrio de los mapas se ha corregido solo con refuerzos desiguales (`aren_real` 260–180, `aren_1936` 250–185, `aren_grande` 285–315). Las Ofensivas no se han vuelto a medir.
- No hay fotos públicas del polideportivo ni del cementerio.
- Dentro de una copa, pegado a las hojas, se notan los recortes.
