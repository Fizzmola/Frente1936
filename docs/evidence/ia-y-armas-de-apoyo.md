# IA más suelta y armas de apoyo

Rama `task/ia-y-armas-de-apoyo`, desde `d536913`. **CANDIDATA: probada en .NET; no se ha jugado en Unity.**

## IA

- Cada soldado avanza por su carril y las escuadras se separan entre sí; en las coberturas se reparten.
- Con miedo se cubren y siguen disparando en vez de huir. Retirarse exige perder dos tercios de la escuadra.
- Disparan andando a corta distancia (no en calles), lanzan granadas y se apartan de las enemigas y del fuego.
- Al huir menos, la defensa con reservas casi infinitas era imposible de tomar. `offensive_32` y `assault_10` tienen ahora reservas defensivas limitadas (115 y 45).

Cuatro semillas por escenario, antes → después:

| Escenario | Con un compañero a menos de 3 m | Asustados |
|---|---|---|
| village_32 | 55,0 % → 33,3 % | 7,2 % → 2,4 % |
| pueblo_de_la_vega | 57,6 % → 36,0 % | sin anotar |
| pueblo_de_la_vega_ofensiva | 69,2 % → 47,9 % | 22,2 % → 11,5 % |
| front_32 | 41,5 % → 27,9 % | sin anotar |
| conquest_10 | 33,7 % → 17,9 % | sin anotar |

Victorias bando 0–bando 1, antes → después (40 semillas): village_32 22-18 → 19-21; conquest_10 23-17 → 20-20; pueblo_mediterraneo 27-13 → 17-23; pueblo_de_la_vega 27-13 → 31-9; front_32 22-18 → 29-11. **La Vega y front_32 quedan más desequilibrados que antes.** La Vega en Ofensiva pasa de 34-6 a 9-21 (30 semillas).

## Armas

Solo para el jugador: la IA no las usa. Se eligen con ‹ › al desplegar. Montar y desmontar: **X**.

| Arma | Clase | Uso | Límites |
|---|---|---|---|
| Ametralladora con trípode | Apoyo | 100 cartuchos; muy estable montada | Solo dispara montada; arco de 35° a cada lado; 2,5 s en montar y 1,5 en desmontar; sin correr ni saltar |
| Mortero | Apoyo | Montado, un clic abre el mapa de tiro; otro clic dispara ahí | De 35 a 220 m; tarda de 3,5 a 6 s en caer; se desvía más cuanto más lejos; bajo techo no dispara |
| Lanzallamas | Ingeniero | Mantener el clic; alcance de 18 m | Quema a los dos bandos; el suelo arde 8 s; se corre menos |

Ardiendo, tumbarse apaga la ropa antes.

## Efectos

`Particulas.cs` genera fuego, humo, chispas y tierra sin recursos externos; `Efectos/Fuego.shader` los dibuja. Las explosiones y granadas siguen el relieve (antes salían siempre a cota 0). Sonidos sintetizados.

## Comprobado

- 344 de 344 pruebas (nueve nuevas en `SupportWeaponsTests.cs`).
- `Unity.CompileCheck` y compilación contra los ensamblados reales de Unity 6000.3.23f1: 0 errores.
- El sombreador compila con el compilador de Direct3D y los `CGIncludes` de Unity, con y sin niebla.
- Las llamas y explosiones se miraron en una imagen dibujada fuera de Unity con las mismas partículas.

## Pendiente de ver en Unity

Colocación del arma en primera persona, animaciones del servidor, arma a la espalda, mapa de tiro, volumen de los sonidos y rendimiento con muchos fuegos. El mortero y el lanzallamas no tienen imagen propia en el despliegue.

## Segunda pasada de la IA (2026-12-23)

Medido con 3 batallas de 10 min por mapa (simulación sin Unity). «Antes» es `54001ae`.

| Mapa | Compañero a <3 m | Ir y venir | Atascos | Quietos >10 s |
|---|---|---|---|---|
| Arén | 68 → 35 % | 4,9 → 3,9 % | 6,5 → 1,2 % | 43 → 19 % |
| Pueblo de la Vega | 57 → 33 % | 10,3 → 6,8 % | 2,8 → 2,0 % | 16 → 21 % |
| village_32 | 53 → 33 % | 8,0 → 5,9 % | 2,3 → 1,8 % | 18 → 20 % |
| front_32 | 42 → 25 % | 11,0 → 4,8 % | 2,1 → 1,3 % | 19 → 22 % |

- Arén tenía 39 zonas cerradas (patios sin puerta) que servían de puesto o cobertura: `World.SealPockets` las descarta.
- Los carriles de la primera pasada empeoraban el ir y venir en Arén (7,3 %) y los atascos (10 %): se sustituyen por rutas propias (`Pathfinder.Taste`).
- Cobertura por distancia andada (`Survey`), estable, sin premiar el retroceso y de cara al enemigo si está cerca.
- La defensa se reparte: media escuadra en los accesos y vigilancia hacia fuera. En mapas grandes el mando ya no deja a casi todos guardando.
- Retirada (`Withdraw`): 0 % redondeado en los cuatro mapas (antes 0,2-2,8 %).

Victorias (bando 0-bando 1): offensive_32 16-14, assault_10 23-37, Vega ofensiva 16-14, conquest_10 26-14, conquest_32 19-21, village_32 19-21, Vega 24-16, front_32 19-21, Arén 4-8. Refuerzos ajustados en offensive_32 (85/115) y Vega (160/173; ofensiva 180/135).

Paso de simulación, media: Arén 0,28 → 0,27 ms; village_32 0,06 → 0,15 ms. 353 pruebas y `Unity.CompileCheck` correctos. **Sin ver en Unity.**
