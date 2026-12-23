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
