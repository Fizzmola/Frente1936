# Relevo

> Lo actualiza el gestor. Si difiere de Git, prevalece Git.

- **Tarea / estado:** F03-009 Documentar la alfa 0.3 · HECHA
- **Último agente:** Codex (pc)
- **Rama:** `task/F03-009-documentar-la-alfa-0-3` · checkpoint anterior `ef72e65b0a23`
- **Última sincronización conocida:** pendiente (no comprobado)
- **Objetivo:** BACKLOG.md, AI_BASELINE.md y STATUS.md reflejan lo hecho en la alfa 0.3 con las cifras medidas, sin repetir lo que ya digan.
- **Resumen:** Alfa 0.3.0 documentada con el estado comprobado de IA, build y Unity. Se corrige el bloqueo obsoleto de instalación y se mantiene F01-001 abierta para la comprobación manual de la build. El recorrido de VALIDATION.md queda listo para probar vendaje, Pueblo 32 contra 32, ejecutable offline y benchmark. Compromisos de prueba del PR #2 pendientes de capturas. 8/8 de datos, cola y enlaces locales verificados.
- **Motivo del resultado:** —
- **Pendiente:** prueba manual en Unity sobre la copia principal en develop, build de Windows y `BENCHMARK.bat --caso batalla_64_player` (recorrido en `docs/VALIDATION.md`). Sin ellas F01-001 sigue BLOQUEADA, y F03-001, F03-002, F03-003 y F01-002 no se pueden elegir. Capturas comparadas del PR #2.
- **Limitaciones:** —
- **Bloqueos:** ninguno

## Archivos modificados

- `docs/AI_BASELINE.md`
- `docs/VALIDATION.md`

## Comprobaciones reales

- `{python} -m unittest discover -s tests/benchmarks` → 0
- `dotnet test tests/Frente.Core.Tests` → 0
- `dotnet build tests/Unity.CompileCheck` → 0

## Siguiente acción

Revisión del 17-12 sobre `cf1de52`: no hay prueba nueva. El único registro del editor es el de la copia de Codex en `b3c2325`, y no hay build, `Player.log` ni benchmark. Tras la prueba del usuario, ejecutar `py -3 tools/evidencia_unity.py` y registrar su salida y el resultado que dé el usuario. Si Play y el ejecutable están comprobados, cerrar F01-001 con el gestor y empezar F03-001. Si hay un fallo reproducible, corregirlo antes.

Siguiente tarea seleccionable: ninguna; revisar bloqueos
