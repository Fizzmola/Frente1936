# Rendimiento

Meta: 60 FPS (16,67 ms) a 1440p en el PC del usuario, primero con 32 contra 32 y después con 50 contra 50. 100 contra 100 es el objetivo avanzado. 250 y 500 por bando son exploratorios.

## Juego completo

**NO MEDIDO.** Hace falta la build de Windows y la RTX 4080.

1. Compila con **Frente 1936 → Compilar para Windows**.
2. Ejecuta `BENCHMARK.bat`. Hace tres repeticiones por caso, con 15 s de calentamiento y 60 s de medida, a pantalla completa y sin sincronización vertical. Son unos 45 minutos.
3. El resumen queda en `benchmarks/results/`.

`BENCHMARK.bat --caso batalla_64_player` mide solo 32 contra 32 en primera persona, en unos 4 minutos. `--exploratorios` añade 500 combatientes. Los casos están en `benchmarks/spec.json`.

Un caso cumple si el 95 % de los fotogramas baja de 16,67 ms. Si las repeticiones difieren más de un 10 %, se avisa.

Pendiente de añadir a la medida: tiempos separados de CPU y GPU, y memoria.

## Solo la simulación, sin gráficos

Máquina Linux compartida de GitHub Actions, .NET 10, campo de pruebas, un hilo. **No es el PC del usuario ni el juego.** Sirve para saber cómo crece el coste.

| Combatientes | Media | p95 | p99 | Memoria por paso |
|---|---|---|---|---|
| 20 | 0,05 ms | 0,08 ms | 0,26 ms | 44 B |
| 64 | 0,05 ms | 0,13 ms | 0,24 ms | 122 B |
| 100 | 0,06 ms | 0,11 ms | 0,19 ms | 173 B |
| 200 | 0,18 ms | 0,26 ms | 0,36 ms | 372 B |
| 500 | 1,10 ms | 1,52 ms | 2,25 ms | 1,5 KB |
| 1.000 | 4,11 ms | 5,40 ms | 7,74 ms | 2,7 KB |

**Hasta 200 combatientes la simulación no es el cuello de botella.** Lo será probablemente dibujar y animar figuras, que está sin medir.

Perfil con 200, en local: buscar cobertura y comprobar la línea de visión sumaban casi la mitad del tiempo. Ahora cada zona del mapa guarda sus obstáculos y los puestos de escuadra se calculan una vez. El coste medio bajó a la mitad y el pico al dar órdenes, de 7,8 a 2,4 ms, **sin cambiar ninguna batalla**. En la prueba de 1.000 de GitHub, el p99 pasó de 21 a 8 ms.

Lo siguiente, solo si hace falta pasar de 500: cada bot recorre a todos los adversarios al percibir, y ese coste crece con el cuadrado.

Repetir: `dotnet run -c Release --project src/Frente.Headless -- bench`.
