# Qué está probado

## Real

### En el PC del usuario

<!-- AUTO -->
Última ejecución de SETUP.bat: 2026-12-16T23:33:58+01:00

| Comprobación real | Resultado |
|---|---|
| Pruebas del gestor en Windows | Ran 103 tests in 129.427s · OK |
| Ramas en GitHub con el mismo SHA | 4 ramas con el mismo SHA |
| claude · haiku · low | DONE · observado claude-haiku-5-5 |
| claude · sonnet · medium | DONE · observado claude-sonnet-5-5 |
| claude · sonnet · high | DONE · observado claude-sonnet-5-5 |
| claude · opus · medium | DONE · observado claude-opus-5-5 |
| claude · opus · high | DONE · observado claude-opus-5-5 |
| codex · gpt-6.1-terra · low | DONE |
| codex · gpt-6.2-sol · low | DONE |
| codex · gpt-6.2-sol · medium | DONE |
| codex · gpt-6.2-sol · high | DONE |
| codex · gpt-6.2-astra · high | DONE |
| Relevo con agentes reales y cuota forzada | correcto: mismo código, rama y tarea; integrado en develop |
<!-- /AUTO -->

### En el PC del usuario, desde una sesión de Claude Code (2026-12-16)

Ryzen 9 7900X3D, 32 GB, RTX 4080 SUPER, Windows 11, .NET SDK 10.0.405, Python 3.13.

| Comprobación | Resultado |
|---|---|
| `dotnet test tests/Frente.Core.Tests` | 31 de 31 |
| `dotnet build tests/Unity.CompileCheck` | Correcto, sin avisos |
| Pruebas del gestor, con las 10 nuevas del trabajo alterno PC/nube | 102 de 102 |
| `tools/sesion_inicio.sh` con Git Bash | Muestra entorno, rama y tarea siguiente |

### En GitHub Actions (máquinas de GitHub, no el PC del usuario)

Se repite en cada subida a `develop` o `task/**`. Gratis en repositorios públicos. Flujo: `.github/workflows/validate.yml`.

| Comprobación | Linux | Windows |
|---|---|---|
| El C# original compila con .NET 10, sin avisos | Correcto | Correcto |
| Pruebas del núcleo | Correcto | Correcto |
| 400 batallas de 10 contra 10 y 400 de 32 contra 32 | Correcto | Correcto, misma huella |
| 400 batallas en Frente 32, 100 de 50 por bando y 40 de 100 por bando | Correcto | Correcto, misma huella |
| 100 Ofensivas, 200 Asaltos y 100 batallas en el pueblo de pruebas | Correcto | Correcto |
| Una batalla cargada continúa igual que la original | Correcto | Correcto |
| Escenarios imposibles y guardados dañados se rechazan | Correcto | Correcto |
| Herramientas de rendimiento e inventario de Belchite | Correcto | Correcto |
| 92 pruebas del gestor | — | Correcto |
| `STATUS.bat` y `START.bat --dry-run` | — | Correcto |
| `game/` compila contra firmas mínimas de Unity | Correcto | Correcto |

La primera medición, hecha con una traducción a Java, se repitió con .NET: las 800 batallas dieron la misma huella.

### En la sesión remota

| Comprobación | Resultado |
|---|---|
| Git: ramas, checkpoints, recuperación, integración y conflictos | Correcto |
| Claude Code 2.1.348 acepta los argumentos del gestor | Correcto, sin sesión iniciada |
| Visores 2D y 3D | Comprobados en Chromium, móvil y escritorio |

## Sin probar

- **Unity:** la versión 0.1 se abrió y jugó en el editor (comprobado por el usuario). La alfa 0.2 compila contra las firmas de `tests/Unity.CompileCheck` (0 errores, 0 avisos) y el núcleo pasa 33/33 pruebas; el compilador real de Unity aceptó una versión intermedia, cuyo primer Play lanzó `ArgumentException` en `Look.Prepare` (GUI.skin fuera de `OnGUI`), ya corregido y **sin volver a probar**. No hay build de Windows ni medida de rendimiento en la RTX 4080.
- **PC del usuario:** SETUP.bat, Claude y Codex con sus suscripciones, y rendimiento en la RTX 4080.
- **Nube:** que el hook se ejecute al abrir una sesión remota, que instale .NET y que `empezar` suba la rama por el proxy de Git de Claude. Las pruebas lo simulan con dos clones y `FRENTE_ENTORNO`.

## Solo simulado

- Respuestas de Claude y Codex durante una tarea.
- Cuota agotada, errores transitorios, modelos no disponibles y rechazos.
- Relevo entre agentes.
- Cierre de las validaciones de Windows.

## Qué añade SETUP.bat

`dotnet test` del núcleo, pruebas en Windows, hardware, sesión y modelo observado de cada agente, comparación de SHA con GitHub y un **ensayo de relevo**: Claude y Codex reales, en un repositorio desechable, con la cuota agotada **forzada** por el gestor.

Claude y Codex no acceden a GitHub por separado: trabajan sobre la misma carpeta y el gestor sincroniza. Así ninguno necesita credenciales.

## Solo se sabrá cuando ocurra

Que el gestor reconozca una cuota agotada real. Al suceder, conservar el registro de `.orchestrator/logs` y anotarlo aquí.

## Alfa 0.3 (17-12-2026)

| Prueba | Resultado |
|---|---|
| Alfa 0.2 en Unity | Funciona, según el usuario |
| `Unity.CompileCheck` | 0 errores (stubs; no es Unity real) |
| Pruebas del núcleo | 34 de 34 |
| Pruebas de datos (Python) | 7 de 7 |
| F02-010, 32 contra 32, semillas 1-100 | cambios por bot y minuto: de 20,1 a 17,1; líder a mitad: 84 % |
| Regresión, 200 semillas | Pueblo 100-100, Ofensiva 95-105 |
| Unity, build de Windows, rendimiento | NO PROBADO |