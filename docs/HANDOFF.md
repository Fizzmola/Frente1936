# Relevo

> Lo actualiza el gestor. Si difiere de Git, prevalece Git.

- **Tarea / estado:** F03-029 IA a pie: corregir casos torpes reproducibles en el Pueblo · HECHA
- **Último agente:** sesión interactiva (remoto)
- **Rama:** `task/F03-029-ia-a-pie-corregir-casos-torpes-reproduci` · checkpoint anterior `5bc65d57e587`
- **Última sincronización conocida:** pendiente (no comprobado)
- **Objetivo:** Reproducir con semilla y motivo uno o dos comportamientos torpes visibles de los bots a pie en el Pueblo (amontonarse, dar vueltas ante un paso cerrado, quedarse expuestos o ignorar la orden), corregirlos con las reglas existentes y comparar la misma semilla antes y después.
- **Resumen:** IA a pie: con una amenaza conocida o recordada (20 s), el bot va a la casilla protegida más cercana a su puesto en vez de al puesto descubierto, y el Apoyo que va a rehacer la barricada no da media vuelta por una amenaza solo recordada. Semillas 61-66: idas y vueltas avanzar/cubrirse 665 -> 395, al rehacer 13 -> 0 (FootAiTests). Pueblo 600 partidas: expuesto 4,59 -> 4,35 s, a cubierto 33,7 -> 37,1 %, atasco 3,62 -> 3,44 %, rehechas 0,11 -> 0,33; 1000 partidas 53,3 % bando 0. Otros cuatro escenarios con más cobertura. Ver STATUS punto 13 (semilla 61, Plaza).
- **Motivo del resultado:** —
- **Pendiente:** —
- **Limitaciones:** —
- **Bloqueos:** ninguno

## Archivos modificados

- `docs/AI_BASELINE.md`
- `docs/VALIDATION.md`
- `src/Frente.Core/BotBrain.cs`
- `tests/Frente.Core.Tests/FootAiTests.cs`

## Comprobaciones reales

- `dotnet test tests/Frente.Core.Tests` → 0
- `dotnet build tests/Unity.CompileCheck` → 0
- `{python} -m unittest discover -s tests/benchmarks` → 0

## Siguiente acción

Continuar con la siguiente tarea desbloqueada.

Siguiente tarea seleccionable: F03-030 · perfil NORMAL
