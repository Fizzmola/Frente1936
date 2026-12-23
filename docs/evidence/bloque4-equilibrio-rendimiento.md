# Bloque 4: territorio y rendimiento (23-12-2026)

Rama `task/mapas-bloque3-calidad`. **Todo medido sin gráficos; falta Unity.**

## Territorio en Conquista

El bando con menos sectores pierde refuerzos cada 10 s (antes 20) según su desventaja. Al acabar el tiempo, tener todo el mapa vale una dotación completa. 16 batallas en cuatro mapas, antes → después: bajas 283–434 → 228–379, victorias 9–7 → 9–7, remontadas 2 → 3. Casi todas siguen acabando por agotamiento, pero ahora parte la decide el terreno. Son pocas batallas: indican tendencia, no equilibrio.

Ofensiva y Asalto ya se deciden por objetivos y no se han cambiado. Con 4 batallas por mapa: Ofensiva de pruebas 2 de 4 para el ataque, Arén 1936 2 de 4, Asalto 3 de 4 y **Vega 4 de 4**; esta última conviene vigilarla. La partida corta ya está en el menú: «Escaramuza».

## Tirones

`dotnet run -c Release --project src/Frente.Headless -- bench ESCENARIO [semilla] [minutos]` da el coste por paso y los peores.

| Mapa (semilla 21, 5 min) | Media | p99 | Peor paso, sin contar el arranque |
|---|---|---|---|
| Arén 1936, antes | 0,62 ms | 15,1 ms | 60 ms |
| Arén 1936, después | 0,40 ms | 7,8 ms | 39 ms |
| Comarca, antes | 0,32 ms | 2,6 ms | 12,5 ms |
| Comarca, después | 0,30 ms | 1,9 ms | 9,3 ms |

- **Causa en Arén:** muchos bots buscaban ruta en el mismo paso. Ahora se reparte, la búsqueda abre menos casillas y los destinos encerrados se buscan desde el destino.
- **El tirón de 91 ms de la Comarca no sale de la simulación** en esta medida. La sospecha es la carga de modelos en plena batalla: armas, piezas y equipo se cargan ahora al empezar. **Sin confirmar.**
- Cada parón de más de 50 ms queda en el registro del jugador como `[TIRÓN]`, con el tiempo de simulación y si hubo recogida de memoria.

## Pruebas

268 pruebas dirigidas sin fallos. Una del camión confundía escuadras del mismo número de bandos distintos: se corrigió la prueba, no el juego. No se ha pasado la serie completa.

## Por comprobar en Unity

FPS de Comarca y Arén 1936 en 32 contra 32 a 1440p, y las líneas `[TIRÓN]` de `Player.log`.

## Ampliaciones, por orden recomendado

Ninguna está aprobada.

| Orden | Ampliación | Valor | Coste | Depende de |
|---|---|---|---|---|
| 1 | Frente dinámico y supervivencia | Alto | Bajo-medio | Reglas y sectores actuales |
| 2 | Día y noche, lluvia y niebla, con efecto en la visión de los bots | Alto | Medio | Percepción actual |
| 3 | Logística: camión de suministros y fortificaciones | Alto | Medio | Camión, sacos y cajas ya hechos |
| 4 | Pueblo con río y puentes | Alto | Medio | Motor de mapas; uno cada vez |
| 5 | Prototipo LAN cooperativo | Alto | Alto | Núcleo autoritativo; conviene antes que los blindados |
| 6 | Blindado ligero con tripulación de bots | Alto | Alto | Armas contra carro y destrucción |
| 7 | Belchite documentado | Alto | Alto | Fuentes y licencias |
| 8 | Repeticiones y cámara cinematográfica | Medio | Medio | Semillas y eventos |
| 9 | Comandante y operaciones históricas | Medio | Medio | Órdenes y mapas históricos |
| 10 | Valle, pueblo de montaña y ciudad | Medio | Alto | Lo aprendido en el 4 |
| 11 | Editor y mods | Medio | Alto | Formato de mapa estable |
| 12 | Aviación, PvP y servidor doméstico; 100 contra 100 o más | Medio | Muy alto | 5, 6 y mediciones |
