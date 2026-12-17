# Relevo

> Lo actualiza el gestor. Si difiere de Git, prevalece Git.

- **Tarea / estado:** F03-034 Clase Ingeniero con sacos terreros en puntos marcados · EN CURSO (WIP, checkpoint por falta de cuota)
- **Último agente:** Claude Code (sesión interactiva en la nube)
- **Rama:** `task/F03-034-clase-ingeniero-con-sacos-terreros-en-pu` · checkpoint de código `4999646` (más este commit de relevo)
- **Última sincronización conocida:** rama subida a GitHub; **no** integrada en develop
- **Objetivo:** Quinta clase, Ingeniero: carabina y pala; levanta sacos terreros (obstáculo bajo) en anclajes del escenario, 8 s quieto, una vez por anclaje; los bots lo usan cerca de su objetivo. Apoyo conserva la reparación de la barricada.
- **Resumen:** núcleo, Unity y pruebas hechos; falla un criterio de aceptación (atasco del Pueblo 3,94 % > 3,8 %).
- **Pendiente:** bajar el atasco, documentar y cerrar con el gestor.
- **Limitaciones:** nada visto en Unity.
- **Bloqueos:** ninguno

## Qué funciona

**Núcleo**
- Clase `Arsenal.Engineer = 4` con la carabina.
- `World.Sandbags`: anclajes que empiezan abiertos; el Ingeniero los cierra.
  - Obra codificada como `RebuildTarget = Simulation.SandbagTarget + índice`.
  - Suceso `SandbagsBuilt`; medidas `SandbagsBuilt` y `SandbagDecisions`.
  - Guardado v12.
- Orden `sandbags x y w h` en el escenario, con espejo.
- El Pueblo lleva el Ingeniero en cada escuadra y 3 anclajes por bando.
- IA en `BotBrain`: solo en un sector propio, sin enemigo visto, con el punto de trabajo en el centro de una celda libre.

**Unity**
- Nombre y marca de clase en Hud, MainMenu y Records.
- Mosquetón y pala a la espalda.
- Aviso «[tecla de vendar] Levantar sacos terreros» y ayuda de controles.
- `BattlefieldView`: muro de sacos de dos hileras al levantarse y estacas con cuerda mientras no; polvo con el suceso; se actualiza cada frame, también tras cargar.

## Comprobaciones reales

- `dotnet test tests/Frente.Core.Tests`: 106/106, incluidas las 6 de `EngineerTests` nuevas:
  - anclajes con espejo;
  - construcción a los 8 s y una sola vez, con el recálculo local de la rejilla;
  - solo el Ingeniero construye, nunca con alguien dentro y nunca lejos;
  - guardado a mitad de obra;
  - escritura y validación del escenario;
  - los bots construyen en la semilla 61.
- `dotnet build tests/Unity.CompileCheck`: 0 errores.
- Batería con `hl34`, compilado desde `4999646`:

| Escenario | Partidas | Victorias | Atasco | Antes (F03-032) |
|---|---|---|---|---|
| Pueblo, semillas 61, 261 y 461 (200 cada una) | 600 | 322-278 (53,7 %, dentro del 45–55 %) | **3,94 / 3,87 / 4,02 %** | 3,42–3,44 % |
| Conquista 32 contra 32, semilla 1 | 150 | 78-72 | 3,11 % | huella idéntica a F03-032 (d70b09819af1ca10): sin Ingeniero ni anclajes, no cambia |

## Qué falta

1. **Bajar el atasco del Pueblo a ≤ 3,8 %.** Probables culpables:
   - los sacos levantados estrechan calles (anclajes en x=113, y=22/76/131, de 1×5 m, y sus espejos);
   - el Ingeniero, quieto en su obra, cuenta como atascado.

   Medir con el atasco sin contar al que construye (`RebuildProgress > 0`), o con anclajes de 3–4 m o más pegados a la fachada. Volver a ejecutar la batería.
2. Documentar:
   - secciones F03-034 en `docs/AI_BASELINE.md` y `docs/VALIDATION.md`;
   - paso 18 en `docs/STATUS.md`: espectador, Pueblo, semilla 61; ver a un Ingeniero bot levantar sacos (`EngineerTests.BotEngineersBuildInTheVillage` da el primero antes de 4 min).
3. `python3 tools/orchestrator/gestor.py cerrar F03-034 --resumen "..."`, y después sincronizar la rama de sesión.

## Cómo retomarla

```bash
git fetch origin task/F03-034-clase-ingeniero-con-sacos-terreros-en-pu
git checkout task/F03-034-clase-ingeniero-con-sacos-terreros-en-pu
dotnet test tests/Frente.Core.Tests --filter EngineerTests
dotnet build -c Release src/Frente.Headless -o /tmp/hl
dotnet /tmp/hl/Frente.Headless.dll game/Assets/StreamingAssets/Scenarios/village_32.scenario 61 200 > v61.txt   # también 261 y 461
python3 tools/battery_summary.py v61.txt
```

## Siguiente acción

Terminar F03-034 (punto 1, después 2 y 3). Después, F03-035, vestimenta y accesorios por clase y bando: revisar primero recursos comunitarios con licencia compatible y 0 € (registrar cualquiera en `docs/ASSET_LICENSES.md`).

Conservar el recorrido de Unity de STATUS: mapa con **J** (punto 15), pistola con **X** (puntos 16 y 17) y, cuando esté listo, el Ingeniero (punto 18).

Siguiente tarea seleccionable: F03-034 · perfil CRITICO
