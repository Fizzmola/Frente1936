# Relevo

> Lo actualiza el gestor. Si difiere de Git, prevalece Git.

- **Tarea / estado:** F03-006 Comprobar la cartografía de partida para Belchite · HECHA
- **Último agente:** Codex (pc)
- **Rama:** `task/F03-006-comprobar-la-cartografia-de-partida-para` · checkpoint anterior `28b1260eb47d`
- **Última sincronización conocida:** pendiente (no comprobado)
- **Objetivo:** Comprobar la hoja del fotoplano de 1927 y documentar un itinerario cartográfico verificable para la geometría provisional posterior a F03.
- **Resumen:** Confirmada ausencia de resultados para 0440 en el catálogo CNIG del vuelo de 1927 con control positivo 0212. Identificadas y registradas la hoja MTN50 de Belchite, la ficha del plano de Regiones Devastadas, el anexo patrimonial del BOA y el próximo contraste de 1945-1946. Solo documentación e inventario, sin incorporar archivos cartográficos. 7/7 pruebas de datos en Windows.
- **Motivo del resultado:** —
- **Pendiente:** —
- **Limitaciones:** —
- **Bloqueos:** ninguno

## Archivos modificados

- `data/belchite/inventory.json`
- `docs/BELCHITE.md`

## Comprobaciones reales

- `{python} -m unittest discover -s tests/benchmarks` → 0
- `dotnet test tests/Frente.Core.Tests` → 0
- `dotnet build tests/Unity.CompileCheck` → 0

## Siguiente acción

Continuar con la siguiente tarea desbloqueada.

Siguiente tarea seleccionable: F03-007 · perfil NORMAL
