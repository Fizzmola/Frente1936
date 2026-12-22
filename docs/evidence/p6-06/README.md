# P6-06 · Guardado de partidas

Rama `task/P6-06-guardado`, creada desde `5a487a6` (candidata P2). Sin push ni integración. Unity no se ha ejecutado (ADR 0005).

## Commits

| Commit | Qué hace |
|---|---|
| `90a9fee` | Prueba de ida y vuelta en 15 combinaciones de escenario y semilla, y guardado de referencia del formato 17 (`tests/Frente.Core.Tests/Saves/tramo_casa_f17.save`, generado con `5a487a6`) |
| `a65a3f7` | Formato 18: la huella cubre también el escenario, se rechazan datos sobrantes tras el estado, se aceptan saltos de línea CRLF y una versión desconocida se rechaza con su motivo |
| `91f87d4` | `GameSession`: los errores de permiso al guardar o cargar muestran el aviso en lugar de lanzar una excepción en `Update` |
| `0cb1576` | `SaveFile` (núcleo, sin Unity): reemplazo atómico del archivo y recuperación de un `.nuevo` válido, con `SaveFileTests` |
| `0864dcc` | `GameSession` usa `SaveFile`: F5 ya no borra el guardado antes de renombrar el nuevo; F9 y el menú recuperan el `.nuevo` |
| `00f324e` | Corrige el comentario de `SaveCompatibilityTests` sobre quién controla a cada soldado |

## 1. Cómo funciona el guardado

- Núcleo: `src/Frente.Core/StateCodec.cs` (`StateCodec`, `SaveGame`, `LoadResult`). Es texto con cuatro partes separadas por `\n=====\n`:
  1. la cabecera `FRENTE-1936-BATALLA <formato>`;
  2. el escenario completo (`Scenario.Write`), con la configuración y la semilla;
  3. el estado: una lista de enteros, con los `double` guardados bit a bit, escrita y leída por el mismo recorrido (`Sync`);
  4. una huella FNV-1a.
- Se cargan los formatos 3 a 18. Cada campo nuevo se lee solo si el formato lo tiene (`c.FormatVersion >= N`).
- Se guarda: tic, final y ganador, dificultad, bando humano, generador aleatorio, refuerzos, bases, bajas recientes, sectores, cada soldado (posición, salud, munición, intención, conocimiento del enemigo, mente, vendajes, ayudas, variante de arma), escuadras, mandos, reglas, granadas en vuelo, camiones, barricadas, sacos terreros y elementos rompibles.
- No se guarda:
  - el historial de sucesos (`Sim.Events`), por diseño;
  - `Intent.Jump`, que es una pulsación. En el juego `SubmitIntent` va justo antes de `Step`, así que entre dos pasos nunca queda un salto pendiente;
  - quién controla a cada soldado sí se guarda (`ControllerId`), pero el juego lo devuelve a la IA al cargar y abre el despliegue. El comentario de `SaveCompatibilityTests` que decía lo contrario está corregido en `00f324e`;
  - en el juego, la línea previa con el bando del jugador sí se guarda, pero el recuento de la partida (`Tally`: bajas, disparos y aciertos del jugador) empieza de cero al cargar. El historial registra solo lo ocurrido después de cargar. Queda anotado, no se ha cambiado.
- Pruebas que ya existían: `SaveCompatibilityTests` (formato 16 de `64fbbba`), `ScenarioTests.DamagedOrForeignSavesAreRejected`, y guardados a mitad de vendaje, granada, barricada, munición, camión, ingeniero o cambio de arma en otras clases de prueba.

## 2. Ida y vuelta

`SaveRoundTripTests.SavingAndLoadingDoesNotChangeWhatHappensNext`: simula `before` pasos, guarda, carga y sigue `after` pasos con el original y con el cargado. Al cargar exige la misma huella y el mismo texto guardado. Cada 50 pasos exige la misma huella, y al final el mismo texto guardado completo, que es más estricto que la huella.

| Escenario | Semilla | Antes | Después |
|---|---|---|---|
| pueblo_de_la_vega | 1936 / 7 | 300 / 900 | 600 |
| pueblo_de_la_vega_ofensiva | 1936 / 42 | 600 / 1500 | 600 |
| tramo_casa_aragonesa | 1936 / 3 | 300 / 50 | 600 / 900 |
| conquest_32, front_32, offensive_32, village_32, belchite_plaza, pueblo_mediterraneo, aren, assault_10 | 11, 5, 23, 5, 1937, 8, 2, 9 | 400 | 600 |
| training | 1 | 200 | 400 |

Resultado: no se ha reproducido ninguna divergencia ni pérdida de estado de la simulación. Las 15 combinaciones pasan con el código de `5a487a6` y con el formato 18.

## 3 y 4. Problemas reproducidos y corregidos (formato 18)

Se comprobó primero con una sonda, ya borrada, sobre `vega_ofensiva_f16.save` y el código de `5a487a6`:

| Caso | Antes (formato 17) | Ahora |
|---|---|---|
| Escenario cambiado en el archivo (`size 216 150` → `151`, o la semilla) | **cargaba sin aviso**: la huella solo cubría el estado | `el archivo está dañado` (formatos 18 en adelante) |
| Datos sobrantes tras el estado, con huella recalculada | **cargaba sin aviso** | `guardado incompleto o dañado` (formatos 18 en adelante) |
| Archivo pasado a CRLF | `no es una batalla guardada o está incompleta` | carga igual, también los formatos antiguos |
| Formato 2, 19 o 99 | `otra versión del juego` | `demasiado antigua` o `más nueva`, según el caso |
| Cabecera mal escrita (`18 `, `x`) | rechazada | rechazada (`otra versión del juego`) |
| Vacío, binario, sin separadores, cortado o con un dígito cambiado | rechazado | rechazado (pruebas nuevas) |

Compatibilidad:

- Los formatos 3 a 17 conservan la huella solo del estado y no se les exige el final exacto. Así no se rompe ningún `.save` existente.
- `vega_ofensiva_f16.save` (formato 16) y el nuevo `tramo_casa_f17.save` (formato 17, tic 300, soldado 0 llevado por el jugador con pendiente de mira) cargan con la huella medida en el commit que los escribió y siguen de forma determinista.
- La simulación no ha cambiado: el formato 18 escribe el mismo estado que el 17.

Salida real de `SaveIntegrityTests` **antes** del arreglo (pruebas escritas, código de `90a9fee`):

```
  Con error Frente.Core.Tests.SaveIntegrityTests.WindowsLineEndingsStillLoad [5 ms]
  Con error Frente.Core.Tests.SaveIntegrityTests.AnotherVersionIsRejectedWithItsReason(version: "2", ...) [11 ms]
  Con error Frente.Core.Tests.SaveIntegrityTests.AnotherVersionIsRejectedWithItsReason(version: "x", ...) [6 ms]
  Con error Frente.Core.Tests.SaveIntegrityTests.AnotherVersionIsRejectedWithItsReason(version: "19", ...) [7 ms]
  Con error Frente.Core.Tests.SaveIntegrityTests.AnotherVersionIsRejectedWithItsReason(version: "18 ", ...) [5 ms]
  Con error Frente.Core.Tests.SaveIntegrityTests.AnotherVersionIsRejectedWithItsReason(version: "99", ...) [5 ms]
  Con error Frente.Core.Tests.SaveIntegrityTests.AChangedScenarioInANewSaveIsRejected [5 ms]
  Con error Frente.Core.Tests.SaveIntegrityTests.LeftoverDataAfterTheStateIsRejected [4 ms]
  Con error Frente.Core.Tests.SaveIntegrityTests.TheFormatIs18AndANewSaveLoads [6 ms]
Con error! - Con error:     9, Superado:     7, Omitido:     0, Total:    16, Duración: 117 ms - Frente.Core.Tests.dll (net10.0)
```

En las versiones `x` y `18 ` falla la sustitución, porque la cabecera aún era la 17; con el formato 18 pasan.

`ScenarioTests.DamagedOrForeignSavesAreRejected` esperaba `otra versión del juego` para el formato siguiente. Ahora espera `una versión más nueva del juego`. El guardado se sigue rechazando.

## Salida de las pruebas después de los cambios (`00f324e`)

```
> dotnet test tests/Frente.Core.Tests -c Release
Correctas! - Con error:     0, Superado:   264, Omitido:     0, Total:   264, Duración: 17 s - Frente.Core.Tests.dll (net10.0)

> dotnet build tests/Unity.CompileCheck -c Release
    0 Advertencia(s)
    0 Errores
```

Antes de empezar, la base `5a487a6` daba `Superado: 226, Total: 226`. Simulaciones sin interfaz tras tocar el núcleo, con `dotnet run -c Release --project src/Frente.Headless -- <escenario> <semilla> <partidas>`:

```
pueblo_de_la_vega_ofensiva.scenario 1 2
1;0;455;objetivos tomados;191;1951;25;5;29;18;3;3;2;85;0;100;0;6;-2141822409183182452
2;0;570;objetivos tomados;260;2473;27;3;25;16;3;2;0;73;0;100;0;6;2543555075313602834
tramo_casa_aragonesa.scenario 1936 1
1936;1;124;sin combatientes ni refuerzos;38;294;33;5;28;25;1;1;0;72;100;0;0;4;6732160665093648643
```

## 5. Guardado y carga desde el juego (`game/Assets/Scripts`)

- **Teclas:** `F5` guarda y `F9` carga (`GameSession.Update`). No funcionan en el menú principal, en el modo de medición ni con la batalla terminada (`SaveBattle` no hace nada si `Sim.Finished`).
- **Menús:**
  - en la pausa (`Hud.cs`), «Guardar la batalla (F5)» y «Cargar la batalla (F9)», este desactivado si no hay guardado;
  - en el menú principal (`MainMenu.cs`), «Cargar batalla guardada», solo si existe el archivo.
- **Ruta:** `Application.persistentDataPath/batalla.guardado`. Con `companyName: DefaultCompany` y `productName: game`, en Windows es `%USERPROFILE%\AppData\LocalLow\DefaultCompany\game\batalla.guardado`. Solo hay una ranura.
  - La primera línea es el bando del jugador (`-1`, `0` o `1`) y después va el texto de `SaveGame.Save`.
  - `SaveFile.Write` escribe primero `batalla.guardado.nuevo` y lo cambia por el principal con `File.Replace`, o con `File.Move` si aún no existe. Nunca hay un instante sin guardado.
  - `HasSave` también cuenta un `.nuevo` suelto. `SaveFile.Read` usa el principal si existe; si falta y el `.nuevo` pasa `SaveFile.Playable` (bando válido y `SaveGame.Load` sin error), lo carga y lo deja como principal. Un `.nuevo` inválido se deja en disco y aparece «El guardado está dañado.».
- **Al cargar:**
  - el soldado del jugador vuelve a la IA y aparece la pantalla de despliegue;
  - el recuento de la partida empieza de cero;
  - la batalla sale de la pausa.
- **Riesgo corregido (`0cb1576`, `0864dcc`):** antes se hacía `File.Delete` y después `File.Move`. Si el juego se cerraba entre los dos, solo quedaba el `.nuevo` y `LoadBattle` no lo buscaba. `SaveFileTests` reproduce ese estado en disco (solo el `.nuevo`) y comprueba que se recupera, que uno inválido no se usa, que el principal manda sobre un `.nuevo` a medias y que no queda `.nuevo` tras guardar. La lógica vive en `src/Frente.Core/SaveFile.cs`, fuera de Unity; `GameSession` solo la llama.

## Para probar en Unity (pendiente, no hecho)

Abre la carpeta `game` de este worktree: `C:\Users\<usuario>\Documents\Frente1936-p6-guardado\game`.

1. Inicia La Vega · Ofensiva, despliega y juega unos segundos. Pulsa `F5` y comprueba el aviso «Batalla guardada.».
2. Muévete, pulsa `F9` y comprueba «Batalla cargada.». La pantalla de despliegue debe abrirse, y soldados, camiones y sectores deben volver a donde estaban al guardar.
3. Abre la pausa (`Esc`), pulsa «Cargar la batalla (F9)» y comprueba que el cursor y la entrada vuelven a la normalidad tras desplegar.
4. Vuelve al menú principal y pulsa «Cargar batalla guardada».
5. Repítelo en `tramo_casa_aragonesa` con el jugador dentro de la casa.
6. Compatibilidad: si tienes un `batalla.guardado` anterior a esta rama (formato 17 o anterior), debe seguir cargando. Si se edita a mano la línea `seed` o `size` de un guardado nuevo, debe aparecer «No se pudo cargar: el archivo está dañado.».
7. Recuperación: con el juego cerrado, renombra `batalla.guardado` a `batalla.guardado.nuevo` en `%USERPROFILE%\AppData\LocalLow\DefaultCompany\game`. Abre el juego: debe salir «Cargar batalla guardada» en el menú principal, cargar la batalla y volver a quedar solo `batalla.guardado`.
8. Opcional: marca la carpeta del guardado como de solo lectura y pulsa `F5`. Debe aparecer «No se pudo guardar: …» sin errores en la consola.
