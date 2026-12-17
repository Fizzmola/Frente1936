# Frente 1936

FPS/TPS independiente ambientado en la Guerra Civil española, con IA local. Primero, una batalla de 32 contra 32 divertida y con bots convincentes; la escala crece después. La guía está en [CLAUDE.md](CLAUDE.md) y el diseño en [docs/GAME_DESIGN.md](docs/GAME_DESIGN.md).

**Estado de la alfa 0.3:** la simulación juega sola Conquista, Ofensiva y Asalto, guarda y carga batallas y lee escenarios desde archivos, con pruebas en .NET. La candidata incorpora entrenamiento guiado y prepara la build 0.3.0. Quedan la prueba interactiva en Unity, la build de Windows y la medición de 32 contra 32. [Estado y pruebas](docs/VALIDATION.md)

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

## Abrir el juego en Unity

1. Instala desde Unity Hub la versión 6000.3 LTS.
2. Añade la carpeta `game/` y ábrela.
3. Pulsa Play en la escena vacía: el menú aparece solo.

Build: menú **Frente 1936 → Compilar para Windows**. El juego queda en `build/windows/`. GitHub no lo compila porque la licencia gratuita no cubre procesos automáticos: [ADR 0005](docs/decisions/0005-unity-en-ci.md).

Si la consola pide reiniciar por la entrada clásica, cierra y abre Unity una vez.

| Control | Acción |
|---|---|
| WASD, ratón | Moverse y mirar |
| Botón izquierdo, derecho | Disparar, apuntar |
| R, C, Mayús | Recargar, agacharse, correr |
| N (mantener) | Vendarse estando inmóvil con menos del 60 % de salud |
| Tab, M | Pasar a otro soldado, elegirlo en una lista |
| T, Y, H | Siendo jefe: escuadra al sector que miras, conmigo, plan general |
| V, F | Primera o tercera persona, observar |
| G, B, 1 a 3 | Observando: cámara automática, vista general, velocidad |
| F1 | Ver qué intenta cada bot |
| F5, F9 | Guardar y cargar |
| Esc o P | Pausa |

Rendimiento: `BENCHMARK.bat`, con la build hecha. Crear o cambiar mapas: [docs/SCENARIOS.md](docs/SCENARIOS.md).

## Ver una batalla sin Unity

```bat
dotnet run --project src/Frente.Headless -- 10 48 1 battle10.json
dotnet run --project src/Frente.Headless -- 32 11 1 battle32.json
```

Abre `tools/battle_viewer/index.html` y carga un archivo. Para `3d.html`, copia ambos archivos junto a él y sirve la carpeta con `py -3 -m http.server`.

## Pruebas

```bat
py -3 -m unittest discover -s tests/orchestrator
dotnet test tests/Frente.Core.Tests
py -3 -m unittest discover -s tests/benchmarks
```
