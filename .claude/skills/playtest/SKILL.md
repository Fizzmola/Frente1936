---
name: playtest
description: Receta para probar Frente 1936 y contar qué se ha comprobado de verdad. Úsala al verificar un cambio del núcleo, de Unity, de un escenario o de la IA, y al preparar una prueba jugada para el usuario.
---
# Prueba de un cambio

Hay tres niveles. Informa de cada uno por separado; uno nunca sustituye a otro.

| Nivel | Quién | Qué demuestra |
|---|---|---|
| 1. Núcleo | Agente, en PC o nube | Reglas, IA y escenarios en .NET |
| 2. Arranque en Unity | Usuario pulsa Play; el agente lee el registro | Importa, entra en Play y no da errores |
| 3. Prueba jugada | Usuario | Recorrido, aspecto, sonido y control |

## 1. Núcleo

Desde la raíz del repositorio, lo que corresponda al cambio:

- `dotnet test tests/Frente.Core.Tests`
- `dotnet build tests/Unity.CompileCheck`. Compila contra firmas mínimas: **no** es una validación en Unity.
- IA o escenario: `dotnet run -c Release --project src/Frente.Headless -- RUTA.scenario SEMILLA PARTIDAS`, con las mismas semillas antes y después. Una muestra corta no demuestra equilibrio.

## 2. Arranque en Unity

El [ADR 0005](../../../docs/decisions/0005-unity-en-ci.md) impide que un agente ejecute Unity por su cuenta. La versión es la de `game/ProjectSettings/ProjectVersion.txt`; hay más de una instalada.

1. Di al usuario qué copia abrir (carpeta `game/` y rama) y qué debe leerse en el menú.
2. El usuario pulsa Play.
3. Lee `%LOCALAPPDATA%\Unity\Editor\Editor.log`: errores, excepciones y escenario cargado. En una build, el `Player.log` que indica `docs/BUILD.md`.

## 3. Prueba jugada

Entrega una ruta corta: modo y escenario, teclas (F6/F7 cámara libre, F8 y F10 accesos de Vega, M despliegue), qué mirar y qué resultado se espera. Pide capturas reales de Game View. Sin ellas, escribe «prueba jugada: no hecha».

Fuera del PC Windows, o sin ver Game View, deja esas instrucciones de reproducción y no declares nada de los niveles 2 y 3.

## Informe

SHA y rama, comandos con su resultado, evidencia antes/después si cambia el juego, una línea por nivel y lo que queda sin verificar.
