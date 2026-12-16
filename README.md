# Frente 1936

FPS/TPS independiente ambientado en la Guerra Civil española. Objetivo a largo plazo: batallas de 500 contra 500 con IA local. La guía completa está en [CLAUDE.md](CLAUDE.md).

**Estado:** existe el gestor de desarrollo automático. Todavía no hay juego, motor elegido ni medidas de rendimiento.

## Primera vez en Windows

1. Instala lo que falte. Todo es gratuito:

   ```bat
   winget install --id Git.Git
   winget install --id Python.Python.3.13 --scope user
   winget install --id GitHub.cli
   ```

2. Inicia sesión: `gh auth login`, `claude auth login` y, para tener relevo, `codex login`.
3. Desactiva los créditos de uso adicional en los ajustes de Claude y de ChatGPT. El gestor no puede ver ese ajuste.
4. Ejecuta `SETUP.bat`. Prueba el gestor, registra el hardware, ofrece crear el remoto privado y hace una llamada mínima por modelo.
5. Ejecuta `START.bat`.

## Uso

| Comando | Efecto |
|---|---|
| `START.bat` | Trabaja solo, hasta 5 tareas o 90 minutos |
| `START.bat --dry-run` | Enseña lo que haría sin llamar a modelos ni cambiar nada |
| `STATUS.bat` | Tarea, modelo, pruebas, bloqueos y sincronización |
| `PAUSE.bat` | Para al cerrar la tarea actual |
| `STOP.bat` | Para al terminar el intento actual y guarda el avance |
| `RESUME.bat` | Continúa desde el último checkpoint |
| `RESUME.bat F01-001` | Reabre una tarea bloqueada |
| `APPROVE.bat F00-004` | Aprueba una tarea que espera tu revisión |
| `tools\orchestrator\run.bat integrate` | Avanza `main` hasta el trabajo verificado |

Cada tarea usa su rama `task/...`, que nace de la anterior. `main` solo avanza con `integrate`. Los límites y las fases están en `tools/orchestrator/config.json`; los modelos, en `docs/models.json`.

## Pruebas

```bat
py -3 -m unittest discover -s tests/orchestrator
```
