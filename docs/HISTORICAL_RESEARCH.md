# Investigación histórica

El catálogo recoge qué había, o pudo haber, en Belchite entre el 24 de agosto y el 6 de septiembre de 1937. El juego no lo lee: es documentación para decidir modelos, uniformes y mapas. Una prueba (`tests/benchmarks`) comprueba que ningún `.cs` carga estos archivos.

## Archivos

| Archivo | Contenido |
|---|---|
| `data/history/catalogo.tsv` | 38 elementos en nueve categorías: armas, vehículos, blindados, aviación, artillería, uniformes, unidades, arquitectura y atmósfera |
| `data/history/fuentes.tsv` | Registro de fuentes: archivo, URL, fecha de consulta y estado de derechos |
| `data/belchite/inventory.json` | Recursos candidatos para el mapa (fotoplanos, fotografías), con licencia y atribución |

Se editan con cualquier hoja de cálculo; el separador es el tabulador.

## Campos del catálogo

- **relevancia_belchite.** `DOCUMENTADA` (una fuente lo sitúa en el pueblo), `PROBABLE`, `POR VERIFICAR` o `IMPROBABLE` (hay un motivo concreto para dudar, como una fecha de fabricación).
- **confianza.** `A`, `B` o `C`, como en [BELCHITE.md](BELCHITE.md), o `SIN EVALUAR`.
- **fuentes.** Identificadores de `fuentes.tsv` separados por `;`.
- **representacion_juego.** Qué lo representa hoy en el juego, siempre provisional.
- **estado.** `POR VERIFICAR`, `VERIFICADO` o `DESCARTADO`. La prueba no deja marcar `VERIFICADO` sin fuentes y sin confianza A o B.

## Estado a 17 de diciembre de 2026

Todo está `POR VERIFICAR` con confianza `SIN EVALUAR`. El catálogo ordena lo que hay que comprobar; no afirma nada todavía. Las fuentes son las del [dossier](research/2026-12-16-codex/documentos/HISTORICAL_RESOURCES.md).

Dudas que afectan al juego actual:

1. **Naranjero.** Si empezó a fabricarse después de agosto de 1937, el asalto republicano necesita otra arma en Belchite.
2. **Mono azul.** En 1937 las milicias ya estaban militarizadas. El uniforme de milicia podría no corresponder al sector.
3. **ZB vz. 26.** El juego se lo da al apoyo nacional como hipótesis.
4. **Unidades.** Hace falta el orden de batalla de ambos bandos antes de poner nombres a escuadras o divisiones.

## Cómo verificar un elemento

1. Buscar dos indicios compatibles: un documento y una fotografía datada, o dos documentos independientes.
2. Añadir cada fuente nueva a `fuentes.tsv` con la fecha de consulta y sus derechos.
3. Cambiar `confianza`, `relevancia_belchite` y `estado`, y dejar en `nota` lo que sigue abierto.
4. Si cambia lo que se ve en el juego, actualizar `Gunsmith.ModelFor` o `BattlefieldView.Dress`. Es el único punto donde la historia toca el código, y nunca cambia las reglas de combate.

Los datos de juego (daño, cadencia, alcance) siguen en los `.scenario`. Son valores de diseño, no medidas históricas.
