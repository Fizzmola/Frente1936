# Unión con los aviones de la IA, hoyos que se hunden y menos tirones (25-12-2026)

Rama `task/pista-avion-tanque`. Une `origin/task/aren-salidas-pequenas` (`7aaea26`, `d15a54c` y `31667fc`; los dos últimos solo cambian la imagen).

## Qué cambia

- **Unión**: caminos de tanques, aviones y tanques de la IA, tapias y trastos que se rompen, junto con el castillo y el asalto. Guardado en **versión 27**: las dos ramas usaban la 26 para datos distintos, así que las partidas de la 26 se rechazan con un aviso.
- **Los hoyos hunden el suelo** en el núcleo (`World.SinkCraters`, `PitAt`) y en la imagen (`Hoyos.cginc` abre el suelo; `Hoyo.shader` dibuja el cuenco). Los caminos ya calculados usan el suelo original (`World.Soil`).
- **Los árboles caen en los demás mapas** (`BattlefieldView.Arboleda.cs`). Es solo imagen: no frenan ni tapan. Los árboles importados de Blender del Pueblo Mediterráneo no están comprobados.
- **Cañón del castillo** sobre un allanado: ya no queda torcido. La IA espera 8 s más entre disparos. Alcanza alrededor del 58 % de las calles probadas; desde ningún punto del borde llega al centro de la Iglesia ni de la Plaza Mayor, porque el terreno y las casas tapan el tiro.
- **Cierre corregido**: un camión que reventaba al tumbar un árbol paraba la batalla.

## Tirones

Al caer una casa se recorría el mapa entero (2,7 millones de casillas) por cada trozo de muro. Ahora se mira solo alrededor, y las carreteras a las plazas de los tanques se calculan al cargar.

`aren_grande`, semilla 101, 8 minutos: pasos de más de 50 ms, de 33 a 1 (el primero); el peor, de 2432 a 203 ms. Parte de esa bajada es que el medidor pasó a precalcular carreteras, como ya hacía el juego. La partida sale idéntica (misma huella) y 60 de 60 comparaciones con el recuento completo coinciden.

## FPS

2560 × 1440, Alta, resolución interna automática, gráfica integrada Radeon 860M, `aren_grande`.

El PC da cifras distintas según la hora: la misma escena dio 65 de media a media tarde y 54 por la noche. Solo valen las comparaciones alternadas. Alternando una versión anterior de `task/aren-salidas-pequenas` (de las 16:07, sin soldados nuevos) con esta: 55 y 54 frente a 53 y 54. **No hay diferencia medible, ni mejora ni pérdida.**

Por zonas, en la última medida: plaza 49, calle 70, Sobrecastell 52, avión 90, tanque 47, campo 52, fuente vieja 32, valle 31. **Solo la calle y la vista desde el avión pasan de 60.**

## Pruebas

476 de 476: 469 en ocho grupos y las 7 de `AragoneseStreetTests` y `FleetBattleTests`, que el reparto se saltaba por no llamarse como su archivo.

## Equilibrio (republicanos–nacionales)

| Modo | Refuerzos | Resultado |
|---|---|---|
| Conquista `aren_grande` | 225 y 400 | 15–17 (semillas 101–116 y 201–216) |
| Asalto `aren_grande_ofensiva` | 205 y 320 | 22–26 (101–116, 201–216 y 301–316) |

Con refuerzos iguales, los caminos nuevos y los vehículos favorecen mucho a la República.

## Repetir

`Frente1936.exe -combate DIR` (Arén), `-combate DIR -canon` (castillo) y `-combate DIR -mapa pueblo_de_la_vega` (árboles y hoyo en otro mapa).

## Pendiente

Jugarlo a mano. Compilar con 6000.3.23f1, que no está instalado. El suelo solo se abre a menos de 256 m del jugador.
