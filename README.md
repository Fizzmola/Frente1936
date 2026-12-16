# Frente 1936

FPS/TPS independiente ambientado en la Guerra Civil española, con IA local. Primero, una batalla de 32 contra 32 divertida y con bots convincentes; la escala crece después. La guía está en [CLAUDE.md](CLAUDE.md) y el diseño en [docs/GAME_DESIGN.md](docs/GAME_DESIGN.md).

**Estado:** existe el gestor de desarrollo automático. Dos bandos de bots ya juegan solos una Conquista sin gráficos, pendiente de compilar con .NET. Todavía no hay motor, jugador ni medidas de rendimiento. Lo comprobado de verdad está en [docs/VALIDATION.md](docs/VALIDATION.md).

## Primera vez en Windows

1. Instala lo que falte. Todo es gratuito:

   ```bat
   winget install --id Git.Git
   winget install --id Python.Python.3.13 --scope user
   winget install --id GitHub.cli
   winget install --id Microsoft.DotNet.SDK.10
   ```

2. Inicia sesión: `gh auth login`, `claude auth login` y `codex login`. Claude Code y Codex CLI deben estar instalados.
3. El repositorio es público: usa en Git tu correo `noreply` de GitHub (Settings → Emails) para no publicar el personal.
4. Desactiva los créditos de uso adicional en los ajustes de Claude y de ChatGPT. El gestor no puede ver ese ajuste.
5. Ejecuta `SETUP.bat`. Prueba el gestor, registra el hardware, comprueba el repositorio de GitHub, hace una llamada mínima por modelo y ensaya el relevo entre Claude y Codex. Se puede repetir.
6. Ejecuta `START.bat`.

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
| `APPROVE.bat F00-004` | Aprueba una decisión o una revisión pendiente |
| `INTEGRATE.bat` | Pasa a `main` lo acumulado en `develop` |

Cada tarea usa su rama `task/...`. Al superar sus pruebas y las anteriores, pasa sola a `develop` y empieza la siguiente. `main` solo avanza cuando tú ejecutas `INTEGRATE.bat`. Los límites y las fases están en `tools/orchestrator/config.json`; los modelos, en `docs/models.json`.

## Ver una batalla

```bat
dotnet run --project src/Frente.Headless -- 10 8 1 battle.json
```

Abre `tools/battle_viewer/index.html` en el navegador y carga `battle.json`.

## Pruebas

```bat
py -3 -m unittest discover -s tests/orchestrator
dotnet test tests/Frente.Core.Tests
```
