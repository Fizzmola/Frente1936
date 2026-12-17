# Escenarios

Cada `.scenario` de `game/Assets/StreamingAssets/Scenarios/` aparece solo en el menú. Se edita con el Bloc de notas y se valida al abrir el juego: si algo es imposible, se avisa con la línea y el motivo.

| Archivo | Qué es |
|---|---|
| `front_32` | Cinco sectores escalonados. El más disputado; recomendado |
| `conquest_10`, `conquest_32` | Campo de pruebas, sectores en paralelo |
| `village_32` | Pueblo abstracto, para probar combate en calles antes de Belchite |
| `belchite_plaza` | Conquista 32 contra 32 con plaza, ruinas y patios. Geometría provisional de juego |
| `offensive_32` | Ofensiva en tres fases |
| `assault_10` | Asalto: una sola fase |

## Órdenes

Distancias en metros. `x` va de oeste a este e `y` de norte a sur. La primera orden debe ser `version 1`.

| Orden | Significado |
|---|---|
| `name Texto` | Nombre en el menú |
| `size 240 160` | Ancho y alto. Debe ir antes de `base` |
| `symmetry 180` | Copia los obstáculos girados, para mapas iguales para ambos |
| `wall x y ancho alto` | Muro o casa: tapa la vista |
| `cover x y ancho alto` | Tapia baja: cubre, pero se ve por encima |
| `sector Nombre x y radio` | Objetivo. Nombre de una palabra |
| `base 10 230` | Posición de las bases en Conquista |
| `force 0 32 200` | Bando, soldados y refuerzos |
| `minutes 20` | Duración. En Ofensiva, por fase |
| `mode conquest` o `mode offensive attacker 0` | Modo |
| `phase 10 190 Uno Dos` | Bases de cada bando y sectores que hay que tomar |

| `side 0 Azul` | Nombre del bando, solo para mostrar |
| `squad rifle support rifle assault rifle rifle` | Clase de cada puesto de la escuadra |
| `weapon both rifle 5 3 1.5 0.012 40 90 150 Fusil` | Arma de una clase: bando, clase, cartuchos, recarga y segundos entre disparos, dispersión, daño mínimo y máximo, alcance útil y nombre |

Los nombres históricos van solo aquí. La lógica conoce clases y números, así que cambiar un nombre no altera la batalla.

Para otro tamaño, añade `@50` al archivo: 50 soldados por bando y los refuerzos en proporción. En el juego se elige en el menú.

Probar sin Unity: `dotnet run -c Release --project src/Frente.Headless -- ruta.scenario 1 30`.

## Reglas de la Ofensiva

El defensor empieza con todos los sectores y solo se disputan los de la fase actual. Al tomarlos, el frente avanza y el atacante recibe un soldado de refuerzo por plaza. Gana el ataque si completa las fases. Gana la defensa si se agota el tiempo o el atacante se queda sin soldados. Un sector mantenido 45 segundos queda asegurado y ya no se puede recuperar. Con un objetivo en disputa hay hasta un minuto de prórroga.
