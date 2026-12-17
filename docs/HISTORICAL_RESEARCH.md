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

## Vestimenta y equipo visibles en el Pueblo (F03-035)

Referencias consultadas el 17-12-2026. **Confianza B para las tipologías de casco**, usando el [catálogo de tocados del Muséu del Pueblu d’Asturies](https://redmeda-bibliotecadigital.s3.eu-de.cloud-object-storage.appdomain.cloud/museopa_2020_elsombrero.pdf#page=207) y el [inventario de cascos Adrian y Trubia del Ministerio de Defensa](https://publicaciones.defensa.gob.es/media/downloadable/files/links/b/o/bod_20251126_231-al.pdf#page=40). La [colección de uniformidad del Museo del Ejército](https://ejercito.defensa.gob.es/museo/colecciones/uniformidad/) es una referencia de prendas y fornituras. Estas fuentes sirven para orientar formas generales. La asignación a una unidad concreta exige cotejar fotografías de la época y del lugar.

**Confianza C para el aspecto del Pueblo.** La combinación de prendas, las paletas de caqui, oliva y azul y la distribución de los accesorios por bando y función son decisiones jugables. Para distinguir clases se usa esta silueta provisional:

| Clase | Rasgo que se ve en tercera persona |
|---|---|
| Fusilero | Macuto estrecho y manta corta encima |
| Apoyo | Caja ancha de munición a la espalda, con dos correas |
| Asalto | Bolsa compacta al costado derecho |
| Sanitario | Bolsa clara a la izquierda y brazalete existente |
| Ingeniero | Pala diagonal a la espalda y bolsa de herramientas |

Las piezas se hicieron sobre la figura articulada existente. Se revisaron [Kenney Survivors](https://kenney.nl/assets/animated-characters-survivors) y [Quaternius Ultimate Modular Men](https://quaternius.com/packs/ultimatemodularcharacters.html) como candidatos CC0. Integrar sus cuerpos requeriría adaptar las animaciones y preparar prendas de época. Para esta pasada se reutilizó la [caja CC0 de Kenney ya importada](ASSET_LICENSES.md#kenney-survival-box--caja-de-madera-y-paleta). Las referencias de museos se usaron como documentación. El arte del juego no contiene copias de sus imágenes.
