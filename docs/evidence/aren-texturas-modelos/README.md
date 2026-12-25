# Arén: texturas propias, modelos y fachadas (25-12-2026)

Rama `task/aren-salidas-pequenas`. Unity 6000.7.1f1. Candidata para jugar: **nadie la ha jugado a mano todavía**.

![Tanque, soldado, calle y pueblo, antes y después; plaza en el mapa de 1936](capturas.jpg)

## Qué cambia

- **Texturas nuevas** (`tools/texturas/nuevas_aren.ps1`): tres revocos distintos, asfalto sin las grietas largas, hojas con sombra entre ellas y relieve, rayas y churretes de chapa.
- **Vehículos, tanques y aviones:** cantos redondeados y gastados, rincones oscuros, abolladuras y juntas. La torre del tanque ya no sale cubierta de barro. Tanque con faros enrejados, eslabones de repuesto, lona y cubo.
- **Soldados y armas:** tela con arrugas cruzadas y trama visible, mono menos azul, metal y madera con más grano. **La forma del cuerpo, la cara y las armas no se ha cambiado.**
- **Casas:** muchas enlucidas quedan sin marco de sillares y con alféizar fino; muchas de piedra, con madero por dintel; balcones de losa delgada, ventanucos de desván y bajos pintados. Almagre más tostado y museo color miel.
- **Defectos:** hojas que se desvanecen antes al acercarse y un solo cable fino bajo el alero, en menos casas.

Vale para `aren_grande`, `aren_real` y `aren_1936`.

## Medidas

AMD Radeon 860M integrada, 1920 × 1080, Alta, cinco cámaras de `aren_grande`, sin soldados. Versión anterior (`7aaea26`) y nueva alternadas:

| Tanda | Antes | Ahora |
|---|---|---|
| 1 | 53 | 47 |
| 2 | 52 | 54 |
| 3 (PC ocupado) | 36 | 40 |

Sin diferencia clara: el ruido es mayor que ella. Otras medidas sueltas del día dieron de 12 a 44 FPS con el equipo ocupado y no sirven para comparar.

Pruebas del núcleo: 467 de 467 (.NET 9). El núcleo no se ha tocado.

## Límites

- Las fachadas siguen **reglas** sacadas de una foto de la Plaza Mayor; no se ha copiado casa por casa. Fuera de la plaza, qué casa lleva qué remate es inventado.
- La foto es actual: no prueba cómo era el pueblo en 1936.
- Pegado a un árbol, las hojas ya se ven llenas (comprobado en un ciruelo de `aren_real`); no se ha mirado cada especie.
- Los churretes de humedad aún se ven algo rectangulares.
