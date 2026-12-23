# 22 · Automatización y ahorro de tokens

**Conclusión:** lo que más gasta es volver a leer archivos enormes y revisar imágenes a mano. Se ataca con índices, láminas y salidas cortas, no con más agentes.

## Dónde se va el consumo

| Causa | Dato del repositorio | Medida |
|---|---|---|
| Archivos muy grandes | `BattlefieldView.cs` 3.411 líneas, `BattlefieldView.Pueblo.cs` 2.520, `Scenario.cs` 1.849, `Hud.cs` 1.744 | Índice de funciones y leer por tramos |
| Documentos de seguimiento | `VALIDATION.md` 839 líneas, `BACKLOG.json` con más de 5.700 | Resumen al principio y archivo de lo antiguo |
| Relevo acumulado | `HANDOFF.md` guarda candidatas antiguas | Volver a lo previsto: solo lo vigente |
| Capturas repetidas | Cada ajuste visual pide varias vistas | Lámina única por cambio (RX-023) |
| Muchas ramas candidatas | Unas 25 | Fijar base (RX-001) |

## Herramientas propuestas

| Herramienta | Qué hace | Coste | Prioridad |
|---|---|---|---|
| Índice del código | Una página con archivo, responsabilidad y funciones públicas, regenerada por guion | Pequeño | P1 |
| Pruebas por área | Elegir qué pruebas lanzar según los archivos tocados; la serie completa queda para integrar | Pequeño | P1 |
| Lámina de edificios y mapas | Una imagen por cambio | Medio | P2, RX-023 |
| Bisección de divergencias | Señala el tic y el campo | Pequeño | P3, RX-033 |
| Resumen de medidas | `analyze.py` devuelve tres líneas y guarda el resto | Pequeño | P2 |
| Comprobador de licencias | Falla si aparece un recurso sin ficha en `ASSET_LICENSES.md` | Pequeño | P1 |

## Reparto entre agentes

| Trabajo | Perfil |
|---|---|
| Fichas de licencias, índices, tablas | LIGERO |
| Pruebas, texturas, sonido, camión | NORMAL |
| Generador de casas, láminas, asomarse | COMPLEJO |
| Percepción, animación horneada, red | CRITICO |

Un solo agente escribe en cada grupo de archivos. `BotBrain.cs`, `Perception.cs` y `StateCodec.cs` no deben tocarse desde dos ramas a la vez: casi todas las tareas de IA pasan por ellos.

## Hábitos que ahorran

- Buscar con filtro y leer el tramo, no el archivo.
- Guardar la salida larga en disco y mostrar el resumen.
- Encargos con archivos, prueba y criterio de aceptación ya escritos: el formato de [21](21_TAREAS_CLAUDE_CODEX.md) sirve tal cual.
- No repetir esta investigación: los datos están en `repositories.json` y `assets.json`, con commit y fecha.

## Conectores

No hace falta contratar nada. Para bajar recursos de Poly Haven y consultar licencias de Sketchfab bastan sus API públicas, comprobadas en esta investigación sin cuenta. Descargar modelos de Sketchfab sí pide una sesión: debe hacerlo el usuario.
