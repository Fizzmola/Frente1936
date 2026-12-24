# Investigación de reutilización externa

Empieza por el [resumen ejecutivo](00_RESUMEN_EJECUTIVO.md). Estado: **PROPUESTA**, a la espera de aprobación. No cambia el juego ni la cola oficial `docs/BACKLOG.json`.

## Archivos de datos

| Archivo | Contenido |
|---|---|
| `second_search.json` | Segunda búsqueda: 68 proyectos y 601 modelos ([informe 26](26_SEGUNDA_BUSQUEDA.md)) |
| `repositories.json` | Repositorios con commit, licencia, puntuación y decisión |
| `assets.json` | Recursos artísticos, sonoros y de datos |
| `reuse_candidates.json` | Candidatos numerados |
| `licenses.csv` | Una fila por repositorio y recurso |
| `implementation_backlog.json` | Tareas propuestas |

Las tablas de los informes 02, 03, 20, 21 y 24, y las de recursos, se generaron a partir de estos mismos datos. Si se corrige un dato, hay que cambiarlo en los dos sitios.

## Relevo

- **Rama:** `task/investigacion-reutilizacion-externa`, creada desde `develop` (`f01a04c`). Solo añade esta carpeta y su enlace en `docs/research/README.md`.
- **Código propio analizado:** `9045fde`, en `task/aren-calidad-rendimiento`.
- **Terminado:** los 26 informes y los cinco archivos de datos.
- **Pendiente de verificar:** la lista está en [23](23_VALIDACION_Y_BENCHMARKS.md#pendiente-de-verificar).
- **Siguiente acción:** el usuario elige tareas. Las aprobadas se pasan a `docs/BACKLOG.json` con su perfil y criterio.
- **Investigaciones anteriores que siguen valiendo:** [recursos comunitarios](../2026-12-17-assets-comunitarios.md), [entorno jugable](../2026-12-17-entorno-jugable.md) y [recursos de la Vega](../2026-12-18-recursos-vega.md).
