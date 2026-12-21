# P0-07: navegación de C# (LSP) y puntos de entrada de las pruebas

2026-12-21 · base `f01a04c846abe91c7539e6166127377c93a55199` (`develop`) · rama `task/P0-07-lsp-pruebas` en un worktree aparte.
Encargo directo del usuario, fuera de la cola, como P0-03. El juego no cambia.

**Estado: Por revisar.** Falta comprobar la navegación desde una sesión nueva de Claude con el plugin. La sesión se abrió, pero la cuota la cortó (ver abajo).

## Prerrequisito P0-03

Hecha en la rama local `task/P0-03-claude-md-permisos` (`954f416`), **sin integrar en `develop` ni subir**. Su evidencia está en el índice de ese worktree pero sin commit. No bloquea esta tarea: P0-07 no depende de sus denegaciones ni de sus skills. Se usa su convención `py -3` para Python.

## Navegación de C#

| | Antes | Después |
|---|---|---|
| Herramienta LSP en la sesión de Claude | Ninguna | Sigue sin haberla: el plugin no se ha activado (ver abajo) |
| Servidor `csharp-ls` | No instalado | 0.30.0, herramienta global de .NET (`dotnet tool install --global csharp-ls`) |
| `.sln` y `.csproj` de Unity en `game/` | No existen: el editor no los ha generado y no hay paquete de IDE | Sin cambios. No hacen falta (ver abajo) |

Receta: plugin oficial `csharp-lsp@claude-plugins-official`, que lanza `csharp-ls` para los `.cs`.

Comprobación real con `tools/lsp_sonda.py`, un cliente LSP mínimo que manda `initialize`, `didOpen`, `textDocument/definition` y `textDocument/references` y muestra lo que devuelve el servidor:

```text
py -3 tools/lsp_sonda.py . src/Frente.Headless/Program.cs 26 Read
Consulta: src/Frente.Headless/Program.cs:26:30 símbolo 'Read'  (5.6–10.4 s)
definition:
  -> src\Frente.Core\Scenario.cs:242:38  public static ScenarioResult Read(string text, Func<string, string> include)
references: 16   (Headless, StuckReport y las pruebas CandidateTests, TerrainTests, VegaRouteTests…)

py -3 tools/lsp_sonda.py . game/Assets/Scripts/GameSession.cs 34 Simulation
definition: las partes de `partial class Simulation` en src/Frente.Core (Simulation.Spot.cs:21, Simulation.Transport.cs:11…)
references: 364
```

- Sin `.sln`, `csharp-ls` carga los cuatro `.csproj` de la raíz. Los scripts de `game/Assets` se resuelven a través de `tests/Unity.CompileCheck`, que los compila con un comodín. No hace falta regenerar el proyecto de Unity, y abrir el editor de forma automática no está permitido (ADR 0005).
- Límite: CompileCheck no tiene los ensamblados de UnityEngine. La navegación a `MonoBehaviour`, `Transform` y similares no está probada. La de los símbolos del proyecto sí.

## Pruebas: comandos reales y resultados

| Suite | Comando | Resultado |
|---|---|---|
| Núcleo | `dotnet test tests/Frente.Core.Tests` | **172 superadas, 0 fallos, 0 omitidas**, 58 s (net10.0) |
| Compilación de Unity sin editor | `dotnet build tests/Unity.CompileCheck` | **0 avisos, 0 errores**, 3 s |
| Gestor | `py -3 -m unittest discover -s tests/orchestrator` | **108 pruebas, OK, 1 omitida**, 144 s |

## EditMode y PlayMode

- `com.unity.test-framework` **no está instalado**: no aparece en `game/Packages/manifest.json` ni en `Library/PackageCache` de la copia principal.
- En `game/` no hay pruebas de Unity: no hay ningún `asmdef` de pruebas ni uso de `NUnit`, `UnityTest` o `UnityEngine.TestTools`.
- Estado: **EditMode y PlayMode no existen**, así que no se han ejecutado. No se añade el paquete: lo resolvería el editor, que este encargo no abre, y sin pruebas que ejecutar no aporta nada.

## Qué está probado y qué no

- Prueba del núcleo: hecha (172/172).
- Arranque en Unity: no hecho. CompileCheck solo demuestra que el C# compila.
- Prueba jugada: no hecha. Este encargo no toca el juego.

## Reproducir en otro equipo

1. .NET SDK 10.
2. `dotnet tool install --global csharp-ls`
3. `dotnet test tests/Frente.Core.Tests` y `dotnet build tests/Unity.CompileCheck`.
4. `py -3 tools/lsp_sonda.py . src/Frente.Headless/Program.cs 26 Read` debe llevar a `Scenario.cs:242`.

## Prueba desde una sesión nueva de Claude (2026-12-21)

- Plugin activado solo en esta copia: `claude plugin install csharp-lsp@claude-plugins-official --scope local`. Queda en `.claude/settings.local.json`, que git ignora y no se sube.
- Sesión: `claude -p --model sonnet --output-format stream-json --verbose --allowedTools LSP --disallowedTools "Bash,Grep,Glob,Read,PowerShell,Edit,Write"`, con el encargo de ir a la definición de `Scenario.Read` en `Program.cs:26` y buscar sus referencias.
- Arranque: CLI 2.1.317 y modelo `claude-sonnet-5-5`. Cargó el plugin `csharp-lsp` 1.0.0 y la herramienta `LSP` estaba disponible.
- Resultado: **error 429 `rate_limit`**, límite semanal hasta el 23 de diciembre a las 13:00 (Europe/Madrid), en el primer turno y sin llamar a ninguna herramienta. No hay rutas devueltas por Claude. No se reintenta con otro modelo: la cuota es la misma.
- Para cerrar la tarea: repetir la misma orden cuando se renueve la cuota. Debe usar `LSP` (`goToDefinition` y `findReferences`), llegar a `src/Frente.Core/Scenario.cs:242` y devolver al menos dos referencias.

## Siguiente paso

1. Hecho solo en esta copia; falta la comprobación con Claude. Para otras copias: activar el plugin `csharp-lsp@claude-plugins-official`. Hay que decidir el alcance: con `--scope project` también lo cargarían los agentes del gestor, y fallaría en la nube si no se instala antes `csharp-ls`. Hace falta abrir una sesión nueva para comprobarlo.
2. Si se quieren pruebas de EditMode, crear una tarea para el PC: añadir `com.unity.test-framework` desde el editor, crear un `asmdef` de pruebas y escribir una prueba mínima.
