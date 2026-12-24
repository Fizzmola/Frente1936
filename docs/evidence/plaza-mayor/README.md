# Plaza Mayor, armas, IA, minimapa y horizonte de Arén (24-12-2026)

Rama `task/aren-calidad-rendimiento`. Estado: **WIP, a la espera del visto bueno del usuario a la Plaza Mayor** antes de llevar el aspecto al resto del pueblo.

## Plaza Mayor

![Antes a la izquierda, después a la derecha](antes_despues.jpg)

- **Cámaras fijas:** `tools/medir/camaras.ps1` (tres a la altura de los ojos, dos a un metro de un muro y una aérea). `-Fps` mide con 64 combatientes.
- **Suelo:** losa irregular con junta de tierra y paños de adoquín largo, como en la plaza de hoy; canto rebajado y desniveles de milímetros. En `aren_1936` sigue el empedrado.
- **Volumen:** pilares y arcos de sillares sueltos, esquinas irregulares, jambas y alféizares de una pieza, portones de tablas con herrajes, viguetas y tejas una a una.
- **Materiales:** aspereza y reflejo propios de hierro, losa, adoquín y madera; cal con grano. Antes todos compartían la misma aspereza mínima.
- **Luz:** cada punto guarda cuánto cielo ve; los soportales se oscurecen hacia el fondo.
- **Desgaste:** agua bajo balcones y alféizares, humedad y tierra al pie.
- **Sin cambios** en plantas, alturas, calles, rutas ni colisiones: solo dibujo (`BattlefieldView.PlazaMayor.cs`).
- **Referencia:** Street View (panorama de julio de 2016), solo mirado. Texturas CC0 de Poly Haven: [licencias](../../ASSET_LICENSES.md).

FPS en Alta, 1920 × 1080, 64 combatientes, portátil Radeon 860M, dos pasadas alternas de 18 s. No es el PC de referencia.

| Cámara | Antes | Ahora |
|---|---|---|
| Media | 74 y 74 | 70 y 70 (−5 %) |
| Ojos, este | 69 y 69 | 64 y 63 |
| Ojos, oeste | 68 y 68 | 66 y 66 |
| Ojos, norte | 63 y 62 | 58 y 61 |
| Muro de cal | 83 y 84 | 91 y 92 |
| Muro de piedra | 83 y 82 | 78 y 78 |
| Aérea | 78 y 78 | 62 y 62 (**−21 %**, por las tejas) |

**No cumple todavía:** la vista aérea pierde más del 10 %; el revoco repite desconchados parecidos; las contraventanas y persianas siguen con la madera antigua; la fuente y la peana del mástil no se han rehecho. No se han mirado una a una Baja, Media y Ultra.

## Armas

![De cadera, apuntando, acción abierta y tres momentos de la recarga](armas.jpg)

- Cerrojo del jugador: de 1,5 a 1,0 s entre tiros en el fusil normal (0,85 a 1,25 s según el arma). **Los bots conservan su ritmo.** Imagen, vaina y sonido van con esa cadencia.
- Recarga: peine de cinco cuyos cartuchos entran uno a uno, o cartuchos sueltos si faltan menos; en el resto sale el cargador, entra otro y se monta el arma. Antes el peine «entraba» en el guardamanos.
- Manos de una sola pieza con dedos articulados. Revisión: `tools/medir/armas.ps1`.
- En tercera persona se usan los clips de antes; solo se ajusta la duración del cerrojo. Las mallas de las armas no se han remodelado.

## IA en Arén

`tools/medir/andar`, siete minutos y ocho semillas (7, 21, 33, 48, 55, 60, 71, 82):

| | Antes | Ahora |
|---|---|---|
| Quietos mirando una pared a menos de 3 m | 18,8 % | 7,9 % |
| Segundos dando vueltas, en total | 2.995 | 1.787 |
| Cambios bruscos de dirección cada 100 m | 1,07 | 1,26 |

- El punto de reunión cae en el camino real, los puestos se eligen por lo que se anda, una orden de ataque se mantiene un minuto y se vigila hacia la calle. Solo en mapas con plantas reales.
- Los cambios bruscos **no mejoran**. Los bots siguen entrando poco en las casas (menos del 1 % del tiempo). Un paso suelto puede llegar a 30–95 ms al replanear, medido con cuatro partidas a la vez; no se midió antes.
- No se ha medido el equilibrio entre bandos en batallas completas.

## Minimapa, árboles y cuadrados

- Minimapa: 150 m alrededor del jugador, flecha con cono de visión, casas con puerta más claras, objetivos lejanos en el borde. El mapa entero sigue en el táctico.
- Cuadrados flotando: eran 40 cubos de «polvo» que seguían a la cámara y las marcas de compañeros a través de las paredes.
- Árboles: raíz más honda en ladera, altura igual a la del suelo que se dibuja fuera del mapa, y copa lejana cerrada.

## Berganuy y Sobrecastell

- `tools/aren_horizonte.py` alarga el valle 2,2 km al oeste con el MDT25 del IGN y pone 56 casas y 24 tramos de camino de OpenStreetMap. Sobrecastell queda a unos 960 m de la Plaza y Berganuy a unos 3,1 km.
- **Es paisaje: se ve, no se pisa.** La zona jugable sigue en 1130 × 890 m. Alturas, fachadas y suelo del oeste, aproximados.
- En Alta y Ultra la bruma acaba a 3,9 km en vez de 1,4 o 2 km.

## Comprobado

409 pruebas del núcleo (.NET 9, `tools/medir/pruebas9`), 24 del banco de medidas, `Unity.CompileCheck` y Unity 6000.7.1f1 sin errores. **Sin compilar con 6000.3.23f1 ni medir en el PC de referencia, y sin jugar una partida a mano.**
