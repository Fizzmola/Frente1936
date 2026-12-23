# Informe técnico para Codex (23-12-2026)

Estado del juego para continuar el trabajo sin releer todo. Las normas están en [CLAUDE.md](../CLAUDE.md) y [AGENTS.md](../AGENTS.md); si algo difiere de Git, prevalece Git.

## 1. Punto de partida

| Qué | Valor |
|---|---|
| Versión descrita | `origin/fix/revision-visual` (`afd8a3f`): la candidata `94eae93` más la revisión visual |
| Integración | 133 commits por delante de `develop` (`f01a04c`, 20-12). `main` está en `ce2a1d0` (16-12) |
| Copias locales | `Frente1936` contiene los mismos cambios **sin confirmar** sobre `94eae93`; `../Frente1936-revision-visual` es la rama limpia |
| Cola | 79 tareas: 73 hechas, 5 pendientes, 1 bloqueada (F01-001) |
| Fase | Final de F03: falta que el usuario compile y juegue |

Antes de escribir, comprueba rama y cambios: varias sesiones han usado la carpeta `Frente1936`. En ella hay archivos sin seguimiento anteriores a la revisión que **no** se deben confirmar sin preguntar: `game/Assets/Resources/{Belchite,KenneyTown,Vega}/Materials*`, `game/Assets/Resources/Materials*`, `Vega.meta` y `Vega/VegaVintageTruck.obj*`.

`docs/STATUS.md` está anticuado: habla de F03-043 y F03-044. En la candidata, F03-044 y F03-046 están hechas y la indecisión es **F03-045**; en `develop` esa misma tarea todavía se llama F03-044.

## 2. Qué funciona

- **Modos:** Conquista, Ofensiva por fases (Asalto = una fase), entrenamiento, espectador y cámara libre.
- **Jugador:** primera y tercera persona, siete clases, 28 armas principales, pistola, granadas, curas, reanimación, munición, sacos y barricadas, marcado, mapa táctico, cambio de soldado y camión.
- **Órdenes:** sector, seguir, cubrirse aquí y plan general.
- **Persistencia:** guardado de batalla, perfil, medallas, historial y estadísticas.
- **No existe:** red, blindados, aviación, meteorología, ciclo día/noche, logística, editor, mods ni voces. El Asalto en Arén tampoco.

## 3. Mapa del código

Regla central: **el núcleo decide y Unity solo dibuja**. El jugador y la IA envían la misma intención.

| Zona | Archivos | Responsabilidad |
|---|---|---|
| `src/Frente.Core` (12.000 líneas, C# 9, netstandard2.1, avisos = errores) | `Simulation.cs` y parciales | Paso fijo de 20 Hz. Parciales: `Aim`, `Ammo`, `Breakables`, `FieldAid`, `Garrison`, `Jump`, `Spot`, `Support` (trípode, mortero, lanzallamas), `Transport` |
| | `Perception.cs` | Único paso de la verdad a lo que sabe cada bot. Vista de 65 m |
| | `BotBrain.cs` | Decisión individual: `Hold`, `Advance`, `TakeCover`, `Engage`, `Suppress`, `Investigate`, `Withdraw` |
| | `Squad.cs`, `Commander.cs` | Saltos, relevo del mando, reparto entre sectores |
| | `World.cs`, `Pathfinder.cs`, `Plantas.cs`, `StreetPlan.cs` | Obstáculos, coberturas, rutas A*, edificios con planta real, calles |
| | `Scenario.cs`, `Rules.cs`, `Weapon.cs` | Lectura de mapas, reglas y arsenal |
| | `SaveFile.cs`, `StateCodec.cs` | Guardado versionado |
| `game/Assets/Scripts` (22.000 líneas) | `GameSession.cs`, `PlayerInput.cs`, `CameraRig.cs` | Partida, entrada y cámaras |
| | `BattlefieldView*.cs` | Dibujo del mapa: `Pueblo` (Arén), `Galeria` y `Campo` (Comarca), `Vega`, `Trucks`, `Fuego`, `Breakables` |
| | `FiguraAnimada.cs`, `Gunsmith.cs`, `HeldWeapon*.cs` | Soldados animados, armas montadas, primera persona |
| | `Hud*.cs`, `Look.cs`, `MainMenu.cs`, `Prefs.cs` | Interfaz IMGUI, estilo, menú, teclas y ajustes |
| | `BattleAudio.cs`, `Particulas.cs` | Sonido y partículas |
| | `Pantallazos.cs`, `FrameBenchmark.cs` | Capturas y rendimiento por línea de comandos |
| `src/Frente.Headless` | `Program.cs`, `BotReport.cs`, `StuckReport.cs`, `AuditReport.cs` | Batallas sin gráficos, diagnósticos y auditor de mapas (`auditar`) |
| `tests` | `Frente.Core.Tests`, `Unity.CompileCheck`, `benchmarks`, `orchestrator` | 373 pruebas del núcleo; compilación de los scripts contra firmas de Unity |

## 4. Armas

Definidas en `Arsenal`, dentro de `src/Frente.Core/Weapon.cs`. Los valores son de juego y los nombres, genéricos. Los dos bandos comparten números.

| Clase | Arma (cargador · daño · alcance útil en m) |
|---|---|
| Fusilero | Fusil 5 · 40–90 · 150; Carabina de palanca 7 · 35–62 · 110; Cerrojo largo 5 · 45–95 · 160; Peine 10 · 38–85 · 140; Semiautomático 8 · 32–60 · 120 |
| Apoyo | Fusil ametrallador 20 · 40–90 · 150; Cinta 50 · 35–80 · 150; Lateral 25 · 42–90 · 150; Trípode 100 · 45–90 · 150; Mortero 1 · de 35 a 220 m |
| Asalto | Subfusil 30 · 22–38 · 40; Corredera 5 · 8 × 9–16 · 25; Tambor 50 · 22–36 · 40; Tubular 20 · 20–34 · 35; Recortada 2 · 9 × 10–18 · 18 |
| Sanitario | Mosquetón 5 · 40–90 · 110; Plegable 5 · 38–80 · 90; Pistolete 10 · 28–50 · 80 |
| Ingeniero | Carabina 5 · 40–90 · 110; Dos cañones 2 · 9 × 10–17 · 25; Caballería 5 · 38–82 · 100; Lanzallamas 100 · 7–11 por pulso · 18 |
| Francotirador | Visor 5 · 70–100 · 150; Tirador 5 · 55–95 · 150; Pesado 1 · 95–120 · 180 |
| Oficial | Carabina de mando 5 · 40–90 · 110; Palanca corta 7 · 33–60 · 100; Subfusil plegable 25 · 21–36 · 38 |

Trípode, mortero y lanzallamas son solo del jugador. `Shown("clave")` elige la malla de `Resources/Galeria/Armas`. La imagen de la interfaz sale de `Resources/UI/Armas` y `UI/ArmasColor`; se generan con `tools/blender/iconos_interfaz.py`.

## 5. Mapas

| Archivo | Contenido | Cómo se modifica |
|---|---|---|
| `aren_real` | 450 × 370 m, 6 sectores, Conquista | Generado por `tools/escenario_aren_real.py`; **no editar a mano** |
| `comarca_galeria` | 440 × 300 m, 6 sectores, 296 edificios huecos | Generado por `tools/escenario_comarca_galeria.py`; **no editar a mano** |
| `pueblo_de_la_vega` y `pueblo_de_la_vega_ofensiva` | 216 × 150 m, 3 sectores | A mano; planta común en `vega_layout.inc` |
| Otros 14 | Pruebas, tramos y versiones anteriores | Formato en [SCENARIOS.md](SCENARIOS.md) |

**Hay tres clases de edificio con interior y no son equivalentes para el código:**

| Orden del mapa | Dónde se usa | Representación | ¿La ve `World.InsideHouse`? |
|---|---|---|---|
| `house` | Vega | `World.Houses` | Sí |
| `casa` | Arén | `World.Plantas` con `Hollow` | Sí |
| `edificio … hueco` | Comarca | `Scenario.Dresses` con `Hollow`, más muros `pared` | **No** |

## 6. Medidas actuales

Simulación sin Unity, 32 contra 32, salvo el Asalto. Resultado: bando 0 (Republicanos) – bando 1 (Nacionales).

| Escenario | Semillas | Resultado | Vueltas rápidas |
|---|---|---|---|
| Vega, Conquista | 1–40 | 24–16 | 18–19 % |
| Vega, Ofensiva | 1–40 | 25–15 | 21 % |
| `assault_10` | 1–30 | 12–18 | 20 % |
| `assault_10` | 301–340 | 12–28 | sin anotar |
| `aren` (antiguo) | 301–340 | 10–30 | sin anotar |
| Arén real | 1–32 y 101–164 | 51–45 | 15 % (semillas 57–59) |
| Comarca | 1–32 | 16–16 | 17 % (semillas 57–59) |

«Vuelta rápida»: el bot pasa de A a B y vuelve a A en menos de 2 s.

**Tiempo dentro de edificios**, medido con un programa temporal que reconoce las tres clases:

| Mapa | Segundos por bot y minuto | Edificios pisados por grupo de batallas |
|---|---|---|
| Comarca (8 batallas) | 7,6–7,8; máximo, porque la huella incluye patios | 185–187 de 296 en cada grupo de 4 |
| Arén real (8 batallas) | 1,0–1,1 | 16–17 de 20 en cada grupo de 4 |
| Vega (3 batallas) | 2,9 | 15 de 22 |

**Rendimiento**, RTX 4080 SUPER, 2560 × 1440, una sola medida de 18 s (media / p99): Arén 6,7 / 10,5 ms; Vega 9,0 / 13,9; Comarca 11,3 / 16,4, con un tirón de 91 ms. Es provisional: el protocolo pide tres repeticiones de 60 s.

## 7. Defectos conocidos

1. **La métrica «dentro de casas» de `Frente.Headless` da un 0,00 falso en Arén y la Comarca.** `Simulation.cs` suma `IndoorDecisions` solo con `World.Houses`. No la uses para juzgar esos mapas.
2. **`World.InsideHouse` no reconoce los edificios de la Comarca.** Consecuencias posibles en ese mapa: disparar el mortero bajo techo (`Simulation.Support.cs:81`), proyectiles que no estallan en el tejado (`Simulation.cs:997`) y soldados que aparecen dentro de un edificio (`Simulation.cs:1579`). Es una deducción leyendo el código; falta reproducirlo.
3. **La IA no distingue interiores.** `BotBrain`, `Squad` y `Commander` no consultan las casas: los bots entran por ruta o cobertura, no para defenderlas.
4. **Ametralladora con trípode a la espalda:** caja y cinta flotan; es una sola malla.
5. **`Mortero_Cargar`:** el macuto atraviesa la ropa.
6. **Salida de la Comarca:** las copas tapan la cámara en tercera persona.

## 8. Sin comprobar

Nadie ha compilado esta versión en Unity. Faltan por ver u oír: bandas oscuras del suelo (`Camara.shader`), imágenes nuevas de armas, casas repuestas de Arén, edificios corregidos de la Comarca, sonido y disparo de cada arma.

## 9. Trabajo recomendado

Son propuestas, salvo F03-045, que ya está en la cola. El usuario decide el orden.

| Orden | Tarea | Perfil | Terminada cuando |
|---|---|---|---|
| 1 | Reconocer los tres tipos de interior en `InsideHouse` e `IndoorDecisions` | NORMAL | Una prueba por tipo; la Comarca deja de dar 0,00; suite completa en verde |
| 2 | **F03-045**, indecisión | COMPLEJO | El límite actual (menos del 20 % en Vega 57–59) **ya se cumple: 17 %**, y el ataque gana 12 de 30 en el Asalto (se pide 5–25). Falta la suite sobre el cierre y que el usuario decida cerrarla o bajar el límite |
| 3 | Defender edificios a propósito | COMPLEJO | Bots apostados en casas del sector propio, sin más atasco ni desequilibrio. Depende de la 1 |
| 4 | Equilibrio de la Vega | NORMAL | Victorias entre 45 y 55 % en al menos 96 batallas por modo |
| 5 | Tirón de 91 ms en la Comarca | CRITICO | Causa localizada y tres medidas de 60 s sin repetirlo; las ejecuta el usuario |
| 6 | Vegetación y salida de la Comarca | NORMAL | Cambios en el generador; cámara despejada en la salida |
| 7 | Asalto en Arén, del Cruce al Castillo | COMPLEJO | Termina sin jugador y ninguno de los bandos gana más de 25 de 30 |

En F03-045 no pruebes otra vez una permanencia mínima global: F03-043 demostró que rompe el transporte, las obras y la exposición en la calle. Las parejas más frecuentes son `Hold`/`TakeCover` y `Advance`/`TakeCover`.

Retirar el Arén antiguo está pendiente de que lo decida el usuario. Lo usan `SaveRoundTripTests.cs` y `TerrainTests.cs`.

## 10. Comandos

Desde la raíz, en PowerShell. En este PC, Python es `py -3`.

```powershell
dotnet test tests/Frente.Core.Tests -c Release
```

```powershell
dotnet build tests/Unity.CompileCheck
```

```powershell
py -3 -m unittest discover -s tests/benchmarks
```

```powershell
dotnet run -c Release --project src/Frente.Headless -- game/Assets/StreamingAssets/Scenarios/pueblo_de_la_vega.scenario 57 3
```

Los dos números finales son la semilla inicial y la cantidad de batallas. La salida compilada va a `artifacts/bin`, no a `bin` de cada proyecto. Para muchas semillas, compila una vez y lanza varios procesos con rangos distintos.

Con una build ya hecha, desde su carpeta:

```powershell
.\Frente1936.exe -pantallas C:\capturas -escenario aren_real -clase 1 -variante 0 -vistas
```

```powershell
.\Frente1936.exe -benchmark aren_real -view player -warmup 15 -seconds 60 -output resultado.csv
```

## 11. Límites al trabajar

- **No abras ni ejecutes el editor de Unity** ([ADR 0005](decisions/0005-unity-en-ci.md)). El usuario compila con *Frente 1936 → Compilar para Windows*; versión 6000.3.23f1.
- La IA nunca lee posiciones que no haya percibido: pasa por `BotView`.
- Un campo nuevo del estado debe entrar en `StateCodec`; `SaveRoundTripTests` compara guardar y continuar.
- Cambiar la IA o un mapa altera el equilibrio: mide antes y después con las mismas semillas.
- Recursos externos: solo con licencia redistribuible y registrados en [ASSET_LICENSES.md](ASSET_LICENSES.md).
- El repositorio es público: nada de rutas personales, credenciales ni datos privados.
- Distingue siempre lo probado en .NET de lo visto en Unity.
