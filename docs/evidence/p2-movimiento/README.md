# P2 · Línea B · Movimiento (P2-07 y P2-12)

Rama `task/P2-movimiento`, creada desde `d45392d`. Carpeta de Unity: `C:\Users\<usuario>\Documents\Frente1936-p2-movimiento\game`.

Según el ADR 0005, aquí no se ha ejecutado Unity. Lo comprobado son las pruebas del núcleo (`dotnet test`), la compilación de `game/` contra firmas mínimas (`tests/Unity.CompileCheck`) y las baterías sin interfaz. **Eso no valida nada en Unity**: todo lo visual queda pendiente para Play.

## Problemas reproducidos (P2-07)

Los dos son del jugador. Se reprodujeron en `d45392d` con una prueba de sondeo en el entrenamiento, en campo abierto en (60, 30), sin azar:

| Transición | Medido en `d45392d` | Esperado |
|---|---|---|
| **A · Agachado → salto.** Ctrl izq. y Mayús mantenidos, Espacio | 0,90 m en 0,6 s por el suelo; **3,12 m** en los 0,6 s del salto | Que saltar no sea más rápido que andar agachado |
| **B · Tumbado → carrera.** 1 s tumbado y después Mayús con movimiento | **2,60 m** en el primer medio segundo (5,2 m/s desde el primer paso) | Que no corra mientras la vista aún lo levanta (BattlefieldView tarda 1/2,2 ≈ 0,45 s) |

Causas:
- A: `s.Crouched = (...) && !Airborne(s)`. En el aire deja de contar como agachado, así que `running` y `limit` pasan a ser los de estar de pie.
- B: `s.Prone` cambia en un solo paso y `limit` pasa a 5,2 m/s en el mismo paso.

Las dos pruebas `BeforeP207…` de `tests/Frente.Core.Tests/MovementTransitionTests.cs` mantienen el comportamiento antiguo (regla `Original`) como referencia y fallarían si alguien lo cambiase sin querer.

Los soldados de la IA no se ven afectados: no saltan ni se tumban. Las seis baterías de la CI dan exactamente el mismo CSV, byte a byte, en `d45392d` y en esta rama (ver abajo).

## Variantes

Cada transición tiene su regla, que se puede elegir. Hay una constante para las partidas nuevas y un campo de `Simulation` por partida. El campo no se guarda: es una opción de prueba.

| Variante | Regla | Qué hace | Medido (0,6 s de salto / 0,45 s al levantarse) |
|---|---|---|---|
| A0 | `CrouchJumpRule.Original` | Como antes | 3,12 m |
| **A1 (por defecto)** | `CrouchJumpRule.KeepTakeoffSpeed` | En el aire conserva la velocidad de agachado; la altura y el franqueo no cambian | 0,90 m, igual que por el suelo |
| A2 | `CrouchJumpRule.NoCrouchedJump` | Con Ctrl izq. mantenido no salta ni franquea, como tumbado. Soltar Ctrl y pulsar Espacio a la vez sí salta | No despega |
| B0 | `ProneRiseRule.Original` | Como antes | 2,34 m en 0,45 s |
| **B1 (por defecto)** | `ProneRiseRule.Crawl` | Durante 0,45 s (`RiseTicks = 9`) va a velocidad de tumbado y no corre; luego corre | 0,315 m; después 5,2 m/s |
| B2 | `ProneRiseRule.Ramp` | Durante 0,45 s la velocidad sube en rampa de 0,7 m/s hasta la pedida | 1,44 m; después 5,2 m/s |

### Cómo elegirlas en Unity

Cambia la constante, guarda y deja que Unity recompile (el núcleo es el paquete local `com.frente.core`):

- A: `src/Frente.Core/Simulation.Jump.cs`, línea 34: `DefaultCrouchJump = CrouchJumpRule.KeepTakeoffSpeed;` (o `Original`, o `NoCrouchedJump`).
- B: `src/Frente.Core/Simulation.cs`, línea 167: `DefaultProneRise = ProneRiseRule.Crawl;` (o `Original`, o `Ramp`).

## P2-12 · Postura y estado del arma

Revisado:
- **Corregido (sin ver en Unity):** el HUD usaba `PlayerInput.Stance`, que solo mira la postura que alternan C y Z. Con Ctrl izq. mantenido el núcleo agacha al soldado, pero el panel de salud y la línea de estado decían «DE PIE». Ahora `Stance` cuenta esa tecla igual que `SubmitIntent`. Montado, la línea de estado dice «Conduciendo» o «Pasajero», como el panel, en vez de una postura. Solo está comprobado que compila contra firmas mínimas.
- **Sin cambios, ya distinguido:** el estado del arma. «Apuntando» sale en la línea de estado (`rig.Aiming`, que ya excluye correr y recargar, igual que el núcleo); «RECARGANDO…» sale siempre en el panel de munición, también en modo inmersivo; en reposo no se muestra nada. En los demás soldados, `BattlefieldView.Animate` baja el arma al recargar y la sube al apuntar o tras disparar.

Pendiente, anotado y sin tocar:
1. **Tirarse cuerpo a tierra corriendo:** la silueta de impacto pasa a la de tumbado (0,2 m) en el mismo paso, mientras la vista tarda 0,45 s en tumbarlo. Es la misma transición que B en sentido contrario. No se cambia para dejar una sola transición por variante.
2. **Con B1 y B2** el soldado ya no cuenta como tumbado al empezar a levantarse: el impacto y la altura de los ojos son los de pie durante esos 0,45 s. Hay que ver en Play si se nota.
3. **Con A1** la vista lo pone de pie en el aire (`Crouched` sigue siendo falso en el aire, como antes) aunque avance a velocidad de agachado. Falta ver si choca.
4. La línea de estado no dice «recargando»: lo dice el panel de munición. No se duplica.
5. La IA cambia de agachado a correr en un paso; la vista lo suaviza en 0,25 s. No se ha visto un problema y no se toca.

## Recorrido para comparar en Unity

En el entrenamiento, con las teclas por defecto. Sin azar: las pruebas usan la misma escena, `Scenarios/training.scenario`.

1. **A (salto agachado):** en campo abierto, mantén Ctrl izq. + Mayús + W y pulsa Espacio varias veces seguidas.
   - A0: avanza a saltos mucho más rápido que agachado.
   - A1: no gana distancia.
   - A2: no salta.
2. **A con el parapeto:** ve al parapeto bajo del ejercicio de franquear (núcleo: x 30-38, y 54-56).
   - Agachado con Ctrl y Espacio: con A2 no lo cruza; con A0 y A1 sí.
   - De pie, Espacio lo cruza siempre.
3. **B (levantarse):** pulsa Z, espera 1 s y luego Mayús + W. Observa si el cuerpo arranca a correr antes de estar de pie.
   - B0: arranca en el acto.
   - B1: se arrastra 0,45 s.
   - B2: acelera poco a poco.
   - Repite levantándote con Espacio y con C.
4. **P2-12:** mantén Ctrl izq.: el panel de salud y la línea de estado deben decir «AGACHADO»; al soltar, «DE PIE». Sube a un camión con Ctrl mantenido: la línea de estado debe decir «CONDUCIENDO» o «PASAJERO».

Prueba automática equivalente: `dotnet test tests/Frente.Core.Tests -c Release --filter "FullyQualifiedName~MovementTransition"`.

## Commits

| Hash | Contenido |
|---|---|
| `efbd36e` | P2-07 A1: el salto agachado conserva la velocidad de agachado (y regla `Original`) |
| `d82b8c9` | P2-07 A2: alternativa en la que agachado no se salta |
| `7178643` | P2-07 B1: al levantarse de tumbado no se corre de inmediato (y regla `Original`) |
| `67c80b9` | P2-07 B2: alternativa con rampa al levantarse |
| `ad90481` | P2-12: el HUD dice «Agachado» con Ctrl izq. mantenido |

Este README va en un commit aparte, después de esos cinco.

## Salida real de las pruebas

Base `d45392d`, antes de tocar nada:

```
Correctas! - Con error:     0, Superado:   203, Omitido:     0, Total:   203, Duración: 15 s - Frente.Core.Tests.dll (net10.0)
```

Sondeo en `d45392d` + la prueba nueva, antes del arreglo (el sondeo se escribió con `Assert.Fail` para leer las cifras):

```
Con error Frente.Core.Tests.MovementTransitionTests.ProbeProneToRun [32 ms]
   primer medio segundo 2,59999999999998
Con error Frente.Core.Tests.MovementTransitionTests.ProbeCrouchHeldJump [6 ms]
   suelo 0,9000000000000341 aire 3,1200000000000188
```

Tras `ad90481` (`dotnet test tests/Frente.Core.Tests -c Release`, `dotnet build tests/Unity.CompileCheck -c Release`, `dotnet build src/Frente.Headless -c Release`):

```
Correctas! - Con error:     0, Superado:   211, Omitido:     0, Total:   211, Duración: 15 s - Frente.Core.Tests.dll (net10.0)
Unity.CompileCheck:  0 Advertencia(s)  0 Errores
Frente.Headless:     0 Errores
```

Pruebas nuevas (salida con `verbosity=normal`):

```
Correctas Frente.Core.Tests.MovementTransitionTests.BeforeP207ACrouchedJumpCrossedThreeTimesTheGround
Correctas Frente.Core.Tests.MovementTransitionTests.A1KeepsTheCrouchedSpeedInTheAir
Correctas Frente.Core.Tests.MovementTransitionTests.A1LeavesTheStandingRunningJumpAlone
Correctas Frente.Core.Tests.MovementTransitionTests.A2RefusesTheCrouchedJumpAndTheVault
Correctas Frente.Core.Tests.MovementTransitionTests.BeforeP207RisingFromProneRanAtFullSpeedAtOnce
Correctas Frente.Core.Tests.MovementTransitionTests.B1CrawlsWhileGettingUpAndThenRuns
Correctas Frente.Core.Tests.MovementTransitionTests.B2RampsFromProneToRunningSpeed
Correctas Frente.Core.Tests.MovementTransitionTests.TheDefaultRuleIsTheOneNewMatchesUse
```

Baterías de la CI (`Frente.Headless`), ejecutadas en `d45392d` (extraído con `git archive` a una carpeta temporal) y en `ad90481`. Última línea de cada una, idéntica en las dos; los seis CSV comparados con `cmp` son idénticos:

```
b10: vuelta rápida Engage -> TakeCover -> Engage: 1 %
b32: vuelta rápida Advance -> Hold -> Advance: 1 %
ofensiva: vuelta rápida Advance -> Hold -> Advance: 3 %
asalto: vuelta rápida Advance -> Hold -> Advance: 1 %
pueblo: vuelta rápida TakeCover -> Hold -> TakeCover: 1 %
frente: vuelta rápida Hold -> Withdraw -> Hold: 1 %
```

No ejecutado:
- `python -m unittest discover -s tests/benchmarks`: en este PC no hay Python en el PATH.
- `front_32.scenario@50`, `@100` y `bench`: no se ejecutaron, por tiempo.
