# P0-08, P0-09 y P0-10: puerta de prueba, Blender → Unity y coste por modelo

2026-12-21/22 · base `f01a04c846abe91c7539e6166127377c93a55199` (`develop`) · rama `task/P0-08-10-puerta-modelos` en el worktree `Frente1936-p0-08-10`.
Encargo directo del usuario, fuera de la cola. Un bloque, con una sola ronda de validación en Unity. Vega y la copia principal no se han tocado.

## Resumen

| Tarea | Estado | Evidencia |
|---|---|---|
| P0-10 Repositorios y assets por licencia | **Hecha, con dos huecos.** Ferrite y WRAD no se han podido identificar | Inventario de abajo; puerta registrada en `ASSET_LICENSES.md` |
| P0-09 Blender, capturas y vídeo | **Hecha.** Núcleo, arranque en Unity y prueba visual del recurso | `p0-09/`: render, registro de Blender, captura del editor, tira del clip; MP4 local con hash |
| P0-08 Qué modelo compensa | **Parcial.** Comparación Codex hecha; Claude pendiente por cuota (429 hasta el 23-12 a las 13:00) | `p0-08/`: prompt y respuestas; tabla de abajo |

## Prerrequisitos

- **P0-04 (Codex como relevo)** no tiene rama ni evidencia en el repo. No bloquea: `codex login status` → «Logged in using ChatGPT» y `SETUP.bat` había verificado `gpt-6.1-terra|low` y `gpt-6.2-sol|low` el 16-12 (`.orchestrator/local.json`, local).
- **P0-02 (Unity, .NET y clientes)** no tiene rama ni evidencia. Se comprobó aquí: Unity 6000.3.23f1, .NET (172/172), Claude CLI 2.1.317 y Codex CLI 0.177.4.
- **«Receta Medición»:** no está en el repo. Según la memoria local, las recetas P0 están en la hoja de ruta externa (sección «Fuentes y comandos»), pero esa página responde **401** sin sesión y no se ha podido leer. Se usó el método de este documento; hay que contrastarlo con la receta cuando el usuario la pegue. Lo mismo vale para las URLs de Ferrite y WRAD.

## P0-10 · Inventario por problema

Catálogos leídos: `biblioteca-vega/catalogo.json` y `vega-vehiculos-armas-assets/catalogo.json`, en la carpeta local de descargas de Codex. Por cada recurso se separa lo que dice el autor de lo que hemos comprobado nosotros.

| Problema / piloto | Código | Recurso | Licencia (fuente) | Comprobado por nosotros | Referencia para el piloto |
|---|---|---|---|---|---|
| **Fusil** | ET: Legacy, solo para consulta | Ultimate Low Poly Guns WW2 (Mosin, DP 28) `6F005060…5DD5`; Lee-Enfield (Lucian Pavel) `BDA94CF5…5455` | CC BY 4.0, TastyTony y Pichuliru (catálogo y ficha OGA); Lee-Enfield CC0 (catálogo) | Hash y cabecera `.blend`; sin exportar | **Mosin de TastyTony/Pichuliru**, con la misma ruta de `tools/preparar_puerta_blender.py` y atribución CC BY |
| **Casa** | — | Quaternius Medieval Village 2020 `c38d8632…60fc`; Kenney Fantasy Town y Furniture (ya integrados) | CC0 según `License.txt` del paquete; la página actual de Quaternius limita la redistribución como paquete | Hash, `License.txt`; **Door_Straight exportada y vista en Unity** | **Door_Straight** (esta tarea) + tapias de Kenney Fantasy Town |
| **Plano** | `tools/plano_escenario.py`, `plano_vega.py` (propios); OpenSplinePlacer MIT `59C5C656…1563` | Texturas de Poly Haven `vega-recursos-cc0.zip` `524A63D4…8317` | CC0 (Poly Haven) / MIT | Hashes con `origenes.json`; OpenSplinePlacer necesita `UnityEngine.Splines`, que no está | **`tools/plano_escenario.py`** |
| **IA** | ET: Legacy `71C58EE5…ACEB0` | — | GPL-3.0-or-later (`COPYING.txt`) | Solo licencia. **No se mezcla código GPL** en un repo público con otra licencia | Núcleo propio `src/Frente.Core` y `docs/research/2026-12-16-codex/documentos/AI_RESEARCH.md` |
| **Validación visual** | Unity FPSSample (Unity Companion License, sin revisar a fondo) | Unity Recorder 5.1.7 (paquete de Unity) | Licencia del paquete de Unity | Instalado y grabando en esta copia | **Ruta P0-09**: Blender sin interfaz → menú `Frente 1936 → Pruebas → P0-09 Puerta` → Recorder; `tools/evidencia_unity.py` |
| Animación | — | Universal Animation Library 2 `4008EA20…2A68` | CC0 (`License.txt`) | Hash | Reservado |

- **Plantilla FPS C#:** la única candidata encontrada es Unity FPSSample (2018.3, sin mantenimiento). No se ha descargado ni se copia.
- **Ferrite y WRAD:** no aparecen en el repo, en los catálogos locales ni en la búsqueda web. **Pendiente:** el usuario tiene que dar la URL o el autor.
- **Visibilidad:** el encargo pide «conservar el repo privado», pero `Fizzmola/Frente1936` es **público** (`gh repo view` → PUBLIC), por decisión del 16-12 registrada en `CLAUDE.md`. No se ha cambiado nada. Todo lo que se registra aquí es redistribuible (CC0) o solo una referencia.

## P0-09 · Ruta Blender → Unity

Herramientas: Blender 5.3.1 portátil (`C:\Users\…\Herramientas`, SHA-256 del zip `7545c1e6…8005`, igual al publicado). Unity 6000.3.23f1. Recorder 5.1.7 (versión que recomienda el propio editor). No se usó Blender MCP: el modo `--background` con `bpy` es reproducible y lee primero el objeto.

```powershell
blender.exe --background --factory-startup --python tools/preparar_puerta_blender.py -- Door_Straight.blend SALIDA
```

| Comprobación | Blender (antes) | Blender (después) | Unity (Editor.log, `P0-09 UNITY`) |
|---|---|---|---|
| Tamaño | 0,501 × 0,708 × 0,296 m | 1,986 × 1,174 × 2,803 m (X, Y, Z arriba) | 1,986 × 2,803 × 1,174 m (X, Y arriba, Z) |
| Escala | 1 | factor 3,96 aplicado; hoja de madera 2,0 m | raíz (1, 1, 1); importador globalScale 1, useFileScale |
| Pivote | cara trasera, z = −0,04 | centro inferior (0, 0, 0) | pivote (0, 0, 0) = centro inferior (0, 0, 0) |
| Rotación | 0 | aplicada | raíz (0, 0, 0); frente hacia +Z |
| Normales | — | 0 caras giradas; 132 aristas abiertas (piezas sueltas del kit) | sin caras invisibles en el clip |
| Materiales | 5 (Stone_Light, Stone_Dark, Wood_Light, Wood, Metal) | 5 conservados | 1 renderer, 5 materiales; madera, hierro y piedra visibles |

Evidencia en `docs/evidence/p0-09/`:

- `PuertaQuaternius_render.png`: render Workbench junto a un cilindro de 1,80 m.
- `blender.log`: informe del script, con las rutas de trabajo redactadas.
- `unity-editor.png`: editor en Play, escena PruebaPuerta, jerarquía y Game View.
- `clip-fotogramas-1s-3s-5s.jpg`: fotogramas del clip a 1, 3 y 5 s; la puerta gira sobre su base sin desplazarse.
- **Clip:** `game/Recordings/Movie_001.mp4`, 64,4 s, 2560 × 1440, 1.931 fotogramas, H.264 con audio, 30,0 MB, SHA-256 `fa2dd5b64d6eaa01dd18604ed3e381a464d6cd1d1328dcc1b2923e82f8d196db`. **No se versiona** por tamaño: se queda en local. Duró más de lo previsto (8 s) porque se paró tarde.

Cambios de código:

- `game/Assets/Editor/PruebaPuertaP009.cs`: menú que monta la escena y registra las medidas.
- `game/Assets/Scripts/GiroPivote.cs`: giro a 45°/s, solo en la escena de prueba.
- `game/Assets/Scripts/GameSession.cs`: `Boot` no arranca el juego en escenas de `Assets/Pruebas/`. Es el único cambio que afecta al juego, y solo a esas escenas.
- `game/Packages/manifest.json` y `packages-lock.json`: Recorder 5.1.7. **Decisión pendiente:** mantenerlo al integrar o dejarlo solo en esta rama.
- `tests/Unity.CompileCheck/UnityApi.cs`: firmas mínimas nuevas (`Bounds`, `SceneManager`, `ModelImporter`…).
- `tools/preparar_puerta_blender.py` y `game/Assets/Pruebas/P0-09/` (FBX, licencia y escena).

Niveles:

- **Núcleo:** `dotnet test tests/Frente.Core.Tests` → 172/172. `dotnet build tests/Unity.CompileCheck` → 0 avisos, 0 errores. Compilación temporal de `game/Assets/**` contra las DLL de Unity 6000.3.23f1 → 0 avisos, 0 errores.
- **Arranque en Unity:** hecho por el usuario (ADR 0005). Import y Play sin `error CS` ni excepciones en `Editor.log`.
- **Prueba jugada:** no aplica. Es una escena de recurso, no del juego; el juego no se ha jugado.

Reproducir: abrir `game/` de esta copia en 6000.3.23f1 → menú `Frente 1936 → Pruebas → P0-09 Puerta` → *Window → General → Recorder → Recorder Window* → *Add Recorder → Movie* (Game View, H.264) → START y STOP RECORDING tras unos 8 s.

## P0-08 · Coste por resultado aceptado

Caso repetible, de solo lectura: extraer en JSON `id`, licencia y si la atribución es obligatoria de las 18 secciones con id de `docs/ASSET_LICENSES.md` en `f01a04c`. Hay una respuesta de referencia comprobable: 17 CC0 sin atribución obligatoria y 1 CC BY 4.0 con atribución.

Una sesión nueva por variante, cada una en un worktree limpio en el mismo SHA, con el mismo prompt (`p0-08/prompt.txt`) y la misma configuración. **Solo cambia el modelo.**

```powershell
codex exec --json -m MODELO -c 'model_reasoning_effort="low"' -s read-only -C WORKTREE -o respuesta.txt - < prompt.txt
```

| Variante | Calidad | Tiempo | Intentos / fallos | Entrada nueva | Caché | Salida | Herramientas | Suscripción (registro de Codex) | Estimación API* |
|---|---|---|---|---|---|---|---|---|---|
| gpt-6.1-terra, bajo | 18/18 | 18,1 s | 1 / 0 | 15.391 | 29.759 | 600 | 1 lectura | ventana de 5 h al 51 % al terminar | ≈ 0,020 $ |
| gpt-6.2-sol, bajo | 18/18 | 22,4 s | 1 / 0 | 20.301 | 63.120 | 672 | 2 lecturas (también CLAUDE.md) | ventana de 5 h al 52 % al terminar; semanal 24 % | ≈ 0,054 $ |
| Claude haiku / sonnet | **pendiente** | — | 0 / 1: 429 `usage_limit_reached` | 0 | 0 | 0 | — | «weekly limit · resets Dec 23, 1pm» | — |

\* Precio de lista de la API de OpenAI, consultado el 21-12-2026: terra 1 $/M de entrada, 0,05 $/M en caché y 5 $/M de salida; sol 2 $ / 0,10 $ / 10 $. Es solo una referencia: el uso real va contra la suscripción de ChatGPT, no se paga por API. Modelo observado = solicitado, según el `rollout-*.jsonl` de Codex. El porcentaje de la suscripción tiene granularidad del 1 % y no hay lectura previa a terra, así que no da un consumo por variante.

**Decisión con estos datos:** para inventarios y extracción de este tamaño (perfil LIGERO), gpt-6.1-terra con esfuerzo bajo da la misma calidad con un 25 % menos de entrada nueva, la mitad de caché y unas 2,7 veces menos coste estimado. Coincide con `docs/models.json`. Con un solo caso no hay varianza medida.

**Para cerrar P0-08:** repetir el mismo prompt en el mismo SHA con `claude -p --model haiku --output-format json` y con `--model sonnet`, cuando se renueve la cuota (23-12, 13:00). Anotar `usage` y `duration_ms`.

## Siguiente paso

1. Decidir si se integra la ruta P0-09 (script, menú, guarda en `Boot` y Recorder) o queda solo en esta rama.
2. P0-08: la prueba con Claude tras la renovación.
3. P0-10: URL o autor de Ferrite y WRAD. Después, primer piloto real: exportar el Mosin con `preparar_puerta_blender.py` adaptado.
