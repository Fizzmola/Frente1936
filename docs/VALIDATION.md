# Qué está probado

## Real

### En el PC del usuario

<!-- AUTO -->
Todavía nada: falta ejecutar `SETUP.bat`.
<!-- /AUTO -->

### En la sesión remota de Linux (2026-12-16)

| Comprobación | Resultado |
|---|---|
| Git: ramas, checkpoints, recuperación, integración y conflictos | Correcto, con Git real |
| Claude Code 2.1.348 acepta los argumentos del gestor | Correcto, sin sesión iniciada |
| Acceso a `Fizzmola/Frente1936` | Correcto desde la sesión remota; falta comprobarlo desde el PC |
| Conexión con el PC | Sin conexión, en cuatro intentos |
| Creación del repositorio desde la sesión | GitHub lo rechaza: la sesión solo accede a repositorios existentes y habilitados |
| Núcleo de simulación | Ejecutado **traducido mecánicamente de C# a Java 21**: 11 pruebas y 800 batallas completas. No es una prueba con .NET |
| Visor de batallas | Comprobado en Chromium, en tamaño de móvil y de escritorio |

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
