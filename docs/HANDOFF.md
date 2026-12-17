# Relevo

> Lo actualiza el gestor. Si difiere de Git, prevalece Git.

- **Tarea / estado:** F03-021 Apoyo reconstruye la barricada una vez por partida · HECHA
- **Último agente:** sesión interactiva (remoto)
- **Rama:** `task/F03-021-apoyo-reconstruye-la-barricada-una-vez-p` · checkpoint anterior `25979eeb036c`
- **Última sincronización conocida:** pendiente (no comprobado)
- **Objetivo:** El soldado de Apoyo, junto a una barricada rota y sin enemigos encima, puede rehacerla una vez por partida con una acción que tarda unos segundos; los bots de Apoyo lo hacen si defienden ese paso.
- **Resumen:** Apoyo rehace una barricada rota (5 s quieto, ≤2,5 m, hueco vacío) una vez por bando y partida; misma regla jugador/IA; bots de Apoyo la rehacen si defienden el paso (0,1 por partida). Guardado v8. Pueblo 302/600 (50,3 %), atasco +0,06. 72/72 núcleo, Unity 0/0, 13/13 benchmark. Visual pendiente en Unity.
- **Motivo del resultado:** —
- **Pendiente:** —
- **Limitaciones:** —
- **Bloqueos:** ninguno

## Archivos modificados

- `docs/AI_BASELINE.md`
- `docs/VALIDATION.md`
- `game/Assets/Scripts/Hud.cs`
- `game/Assets/Scripts/PlayerInput.cs`
- `src/Frente.Core/BotBrain.cs`
- `src/Frente.Core/Simulation.cs`
- `src/Frente.Core/Soldier.cs`
- `src/Frente.Core/StateCodec.cs`
- `src/Frente.Core/World.cs`
- `src/Frente.Headless/Program.cs`
- `tests/Frente.Core.Tests/ScenarioTests.cs`

## Comprobaciones reales

- `dotnet test tests/Frente.Core.Tests` → 0
- `dotnet build tests/Unity.CompileCheck` → 0
- `{python} -m unittest discover -s tests/benchmarks` → 0

## Siguiente acción

**Bloque 2 cerrado** (F03-017 a F03-021, develop `6238710`). La prueba visual está en el recorrido de `docs/STATUS.md`. F01-001 sigue abierta hasta registrar la prueba en Unity, la build y el benchmark.

**F03-022 (camión en el núcleo) EN CURSO, interrumpida por decisión del usuario.** Checkpoint WIP `4d5890f` en `task/F03-022-camion-de-transporte-en-el-nucleo`, subido. Belchite (F03-024/025) queda para la siguiente sesión.

- **Qué funciona:** compila. Las 72 pruebas anteriores pasan y Unity compila con 0 errores. Pero el camión no tiene ninguna prueba propia ni aparece en ningún escenario.
  - `src/Frente.Core/Vehicle.cs`: pose, velocidad, volante, 8 asientos, caja de 6 × 2,2 m y choque con tres círculos.
  - Una entrada `Intent` con `Use` (pulsación), `Drive` y `Turn`.
  - En `Simulation`, `Mount`/`Dismount` (de su bando, casi parado, a 2,5 m; conductor primero; bajada en un sitio libre) y `Drive`, un modelo de bicicleta que se para al tocar un muro, a alguien a pie u otro camión.
  - Los pasajeros viajan en su asiento.
  - Los soldados a pie chocan con el camión (`Simulation.Collides`).
  - Al morir se libera el asiento. Sucesos `Mounted` (14) y `Dismounted` (15). Métricas `Mounts`, `Dismounts` y `VehicleMeters`.
  - Guardado en formato 9 (`World.Vehicles`, más `Riding`/`Seat` del soldado).
- **Falta:**
  1. Orden de escenario `truck x y rumbo bando`: rumbo como las cámaras (0 hacia +y, 90 hacia +x; en el núcleo, radianes = π/2 − rumbo), reflejo con rumbo + 180 y el otro bando, validación dentro del mapa y libre, como mucho 8. Rellenar `world.Vehicles` en `Scenario.CreateWorld` y `Write`.
  2. Bots montados: si un bot viaja y el camión está parado, que baje (`Use`). Sin eso, un bot que hereda el asiento al cambiar de soldado se queda sentado. Hacerlo al principio de `BotBrain.Decide`.
  3. `Spawn` debe dejar `Riding = Seat = -1` por si acaso.
  4. Pruebas en `tests/Frente.Core.Tests/VehicleTests.cs`:
     - subir, conducir por el Pueblo sin atravesar muros y bajar en un sitio libre;
     - los pasajeros siguen al camión;
     - el camión no atraviesa a nadie;
     - guardar y cargar en marcha da la misma huella;
     - un escenario sin camión no cambia (huella igual a develop).
  5. Un camión por bando en `village_32` junto a la base. Medir el atasco con `src/Frente.Headless`, porque los bots no ven el camión en la rejilla.
- **Cómo retomarlo:**
  1. `python3 tools/orchestrator/gestor.py empezar F03-022`, que retoma la misma rama.
  2. Hacer los pasos 1–5.
  3. `cerrar F03-022`.
  4. Seguir con F03-023 (Unity, perfil NORMAL).

Perfil recomendado: CRITICO (sesión principal).
