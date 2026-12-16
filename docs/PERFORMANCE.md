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
| 20 | 0,05 ms | 0,11 ms | 0,21 ms | 30 B |
| 64 | 0,06 ms | 0,17 ms | 0,32 ms | 101 B |
| 100 | 0,07 ms | 0,12 ms | 0,20 ms | 154 B |
| 200 | 0,18 ms | 0,29 ms | 0,40 ms | 256 B |
| 500 | 1,10 ms | 1,32 ms | 2,40 ms | 700 B |
| 1.000 | 4,03 ms | 5,01 ms | 21,36 ms | 1,6 KB |

Cada paso dispone de 50 ms, pero ocurre dentro de un fotograma: hasta 200 combatientes el coste es pequeño. En 1.000 ya aparecen picos. Unity usa otro entorno de ejecución y puede dar cifras distintas.

Repetir: `dotnet run -c Release --project src/Frente.Headless -- bench`.
