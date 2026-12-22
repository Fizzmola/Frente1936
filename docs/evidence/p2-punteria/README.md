# P2-06 · Puntería e impacto (línea D)

Rama `task/P2-punteria`, creada desde `d45392d`. Sin Unity (ADR 0005): solo `dotnet test` y
`Unity.CompileCheck`, que compila `game/` contra firmas mínimas. **Nada de esto es una validación en Unity.**

## 1. Arreglo de la altura de la mira (ya en la base)

| Commit | Qué hace |
|---|---|
| `a7e338a` P1-04 | El jugador envía la pendiente de la cámara (`Intent.HasAimSlope`/`AimSlope`, formato 17). `Shoot` solo da el blanco si la bala pasa a la altura de su cuerpo (`PassesAtBodyHeight`); `GroundReach` acorta la bala que baja. En tercera persona `PlayerInput` recalcula la pendiente de los ojos al punto bajo la cruz. IA y camión no la envían. |
| `991c658` P1 humo | Solo presentación (`BattlefieldView`): sin humo propio en primera persona y polvo del impacto sobre el relieve. Sin pruebas automáticas posibles. |

`4b001f6` (rama `task/P1-04-mira-con-altura`, solo consultada) tiene el mismo mensaje que `a7e338a`.

Pruebas: `tests/Frente.Core.Tests/AimHeightTests.cs`, 8/8 correctas. Lo que cubren y lo que no:

- Cubierto: tiro a +30° no acierta; pecho igual que la mira plana (mismo resultado y checksum); cabeza y pies cuentan;
  0,6 m sobre la cabeza y al suelo antes del blanco fallan; el blanco agachado es más bajo; la pendiente viaja en el códec.
- No cubierto por pruebas: el cálculo de tercera persona en `PlayerInput.cs` (es Unity); que la IA siga igual se ve
  solo de forma indirecta (`AimingAtTheChestGivesTheSameBattleAsTheOldFlatAim` compara checksums de la partida entera);
  `GroundReach` no tiene prueba propia del punto final del evento `Shot`.

## 2. Recorrido del disparo al hitmarker

1. `PlayerInput.SubmitIntent` → `Simulation.Submit` copia dirección, `Fire` y pendiente.
2. `Simulation.Step` → `Apply` → `Shoot` (Simulation.cs ~1290). Recorre solo soldados **vivos del otro bando**
   (`t.Side == shooter.Side || !t.Alive` se salta), exige línea de visión, anchura y altura. Sin víctima: solo `Shot`
   hasta `World.Reach` (la superficie). Tras cobertura puede bloquearse (`continue`, sin `Hit`). Con víctima:
   `PendingDamage += daño > 0` y evento `Hit (A=víctima, B=tirador)`.
3. Granadas (`Detonate`): `Hit` también a aliados, siempre con daño > 0.
4. En el mismo `Step`, después, `Wound` resta `PendingDamage` de la vida o llama a `Kill`.
5. `GameSession.Update` despacha los eventos tras cada `Step`. `Hud.OnEvent`: marcador solo si `e.B` es el soldado del
   jugador, la víctima es de otro bando y `DamageConfirmed` (vida por debajo de la vista en el fotograma anterior, o
   caído). Así se descartan granadas propias contra aliados y cualquier `Hit` que no quite vida.

## 3. Fallo reproducido

**Ninguno.** Escribí `tests/Frente.Core.Tests/HitConfirmationTests.cs` (6 pruebas) para fijar lo que el HUD espera del
núcleo y todas pasan sobre la base sin tocar el código:

- `AHitOnTheTargetAlwaysTakesHealthInTheSameStep`: el `Hit` del jugador a 30 m quita vida o derriba en el mismo paso.
- `AShotIntoAWallGivesNoHit`: blanco tras el muro del campo (x 168-172): sin `Hit`, vida intacta, `Shot` acaba en el muro.
- `AnAllyInTheLineOfFireIsNeverHit`: aliado entre tirador y blanco: sin `Hit` ni daño. El núcleo no tiene opción de
  fuego amigo para balas; no hay nada que activar.
- `AFallenBodyIsNeverHit`: cuerpo caído (puesto a mano: `Alive=false`, sin reaparición) en la línea: sin `Hit`.
- `EveryHitInABattleTakesHealth` (conquest_10 y village_32, semillas 1936-1938, 1500 pasos): todo `Hit` cae en alguien
  vivo al empezar el paso y le quita vida; entre aliados solo con una granada del autor estallada en ese paso.

Por lo tanto no se cambió código del juego ni del núcleo.

Observación sin reproducir: por lectura, el lector de escenarios admite `handling ... queda 0` y un `daño_min 0`, con lo
que un arma editada podría dar `Hit` con 0 de daño (el HUD lo filtraría, pero sonaría y saldría la sangre). Lo intenté
con una prueba temporal (no incluida) añadiendo `handling 0 officer weapon ... 1 2 0` al campo de entrenamiento y la
víctima **sí** perdió vida, así que no quedó demostrado; ningún arma incluida tiene daño 0. Queda como duda, no como fallo.

## 4. Salida real de las pruebas

```
$ dotnet test tests/Frente.Core.Tests -c Release --filter "AimHeightTests|HitConfirmationTests" (verbosidad normal)
  Correctas Frente.Core.Tests.AimHeightTests.TheSlopeTravelsWithTheIntent [152 ms]
  Correctas Frente.Core.Tests.HitConfirmationTests.AShotIntoAWallGivesNoHit [184 ms]
  Correctas Frente.Core.Tests.AimHeightTests.ACrouchedTargetIsLowerThanAStandingOne [32 ms]
  Correctas Frente.Core.Tests.HitConfirmationTests.AnAllyInTheLineOfFireIsNeverHit [9 ms]
  Correctas Frente.Core.Tests.AimHeightTests.AimingAtTheChestGivesTheSameBattleAsTheOldFlatAim [20 ms]
  Correctas Frente.Core.Tests.AimHeightTests.HeadAndFeetStillCount(height: 1,6499999999999999) [18 ms]
  Correctas Frente.Core.Tests.AimHeightTests.HeadAndFeetStillCount(height: 0,14999999999999999) [12 ms]
  Correctas Frente.Core.Tests.AimHeightTests.AboveTheHeadOrIntoTheGroundMisses(height: -0,59999999999999998) [6 ms]
  Correctas Frente.Core.Tests.AimHeightTests.AboveTheHeadOrIntoTheGroundMisses(height: 2,3999999999999999) [6 ms]
  Correctas Frente.Core.Tests.AimHeightTests.ShootingIntoTheAirAlongTheTargetBearingNeverHits [8 ms]
  Correctas Frente.Core.Tests.HitConfirmationTests.EveryHitInABattleTakesHealth(file: "village_32.scenario") [941 ms]
  Correctas Frente.Core.Tests.HitConfirmationTests.EveryHitInABattleTakesHealth(file: "conquest_10.scenario") [142 ms]
  Correctas Frente.Core.Tests.HitConfirmationTests.AFallenBodyIsNeverHit [6 ms]
  Correctas Frente.Core.Tests.HitConfirmationTests.AHitOnTheTargetAlwaysTakesHealthInTheSameStep [6 ms]
Pruebas totales: 14
     Correcto: 14

$ dotnet test tests/Frente.Core.Tests -c Release
Correctas! - Con error:     0, Superado:   209, Omitido:     0, Total:   209, Duración: 15 s - Frente.Core.Tests.dll (net10.0)

$ dotnet build tests/Unity.CompileCheck -c Release
Compilación correcta.
    0 Advertencia(s)
    0 Errores
```

## 5. Commits

- `46caf93` P2-06: pruebas del impacto confirmado sin cambios en el núcleo
- El commit de este README (su hash lo da `git log -1` en la rama; no puede ir dentro de sí mismo).

## 6. Casos para comprobar en Unity (Play)

Primera persona:
1. Campo de entrenamiento, blanco a 50 m: disparo al pecho → marcador; a la cabeza y a los pies → marcador.
2. Mismo rumbo apuntando al cielo y al suelo delante del blanco → sin marcador, la estela termina en el suelo o al fondo.
3. Blanco tras el muro de x 168-172 → sin marcador; el polvo sale en el muro, apoyado en el relieve.
4. Aliado cruzándose en la línea de tiro → sin marcador y sin sangre en él.
5. Disparar a un cuerpo caído → sin marcador.
6. Granada propia que alcanza a un aliado → sin marcador; a un enemigo → marcador.
7. Escopeta a 5-10 m: un solo destello del marcador por disparo aunque acierten varios perdigones; el humo propio no tapa la mira.
8. Blanco tras cobertura baja: algunos disparos se bloquean y no deben dar marcador.

Tercera persona:
9. Repetir 1-3 con la cámara al hombro: el punto bajo la cruz decide altura y rumbo (cálculo de `PlayerInput`, sin prueba automática).
10. Blanco muy cerca (< 1,5 m del punto bajo la cruz, pegado a una pared): no se corrige la convergencia; comprobar que no dispara a un sitio absurdo.
11. Agachado y tumbado: la pendiente sale de la altura de ojos 1,08 y 0,42 m; comprobar que el tiro al pecho de un blanco de pie sigue acertando.
12. En el camión: no se envía pendiente; el puesto debe acertar como antes.
