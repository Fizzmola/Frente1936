# Preparación de Belchite

El sector provisional sirve para validar una partida antes de fijar el lugar y la fecha del mapa histórico. Las fuentes y los pasos están en [el dossier](research/2026-12-16-codex/documentos/HISTORICAL_RESOURCES.md).

## Hecho

- **Inventario:** `data/belchite/inventory.json` reúne las fuentes del dossier y del contraste cartográfico. Las pruebas exigen licencia, evidencia de derechos, atribución y fecha para aprobar un recurso.
- **Formato del mapa:** calles, casas, tapias, sectores y fases se escriben en un `.scenario`.
- **Combate en calles:** la IA juega un pueblo abstracto sin atascarse más que en campo abierto (`village_32`).

## Sector de juego provisional (F03-024)

`belchite_plaza.scenario` es un mapa de Conquista de 200 × 144 m para 32 contra 32. Los tres objetivos son Calle, Plaza y Patios. La planta simétrica, los patios, las casas y la posición reservada para la iglesia son de confianza C. Los muros separados de la calle dejan pasos entre las ruinas. En la casa del patio oeste se entra por (64, 57) y se sale por (82, 57) hacia la calle y la plaza.

En Unity, abre **Belchite - sector provisional (no reconstrucción histórica)** en Partida personalizada. En cámara libre, **F6** encuadra la plaza y el campanario, **F7** el patio oeste con sus cajas y **F8** la calle en ruinas. Sigue el paso por la casa y el desvío de la calle en primera y tercera persona. La fachada, la torre y los muros desmochados son provisionales y respetan la planta del escenario.

### Recursos comunitarios candidatos para la pasada gráfica

Licencias verificadas en la fuente el 17-12-2026. Los recursos listados cuestan 0 € y se pueden redistribuir. El Belchite provisional ya incluye la caja de Kenney y los mapas de color a 1K de Poly Haven. La procedencia y el uso de cada pieza importada están en el [registro de recursos](ASSET_LICENSES.md).

| Recurso | Autor | Licencia | Dónde probarlo |
|---|---|---|---|
| [Plaster Stone Wall 01](https://polyhaven.com/a/plaster_stone_wall_01) | Charlotte Baglioni / Poly Haven | CC0 | Mapa de color importado en la nave de la iglesia y fachadas de las casas abiertas |
| [Cobblestone 01](https://polyhaven.com/a/cobblestone_01) | Rob Tuytel / Poly Haven | CC0 | Mapa de color importado en el disco de la Plaza |
| [Survival Kit](https://kenney.nl/assets/survival-kit) | Kenney | CC0 | Caja importada para el patio oeste. Barril y cubo como candidatos |
| [Fantasy Props MegaKit, versión gratuita](https://quaternius.itch.io/fantasy-props-megakit) | Quaternius | CC0 | Evaluar piezas de madera o mobiliario de la edición gratuita que encajen con el estilo |

## Confianza de cada elemento

| Nivel | Significado |
|---|---|
| A | Dos indicios compatibles o una medida con origen claro |
| B | Una fuente clara, o reconstrucción con la duda escrita |
| C | Inventado para jugar |

## Base cartográfica comprobada el 17 de diciembre de 2026

- **Vuelo CHE de 1927.** El catálogo descargable devuelve cero resultados al filtrar por hoja MTN50 0440. La consulta de control con la hoja 0212 devuelve Campo y coincide con el identificador de la ficha citada en el dossier. La conclusión se limita al catálogo público consultado. [Consulta 0440](https://centrodedescargas.cnig.es/CentroDescargas/buscar.do?filtro.codFamilia=FPLEB&filtro.numeroHoja=0440) · [Control 0212](https://centrodedescargas.cnig.es/CentroDescargas/buscar.do?filtro.codFamilia=FPLEB&filtro.numeroHoja=0212) · [Ficha de Campo](https://centrodedescargas.cnig.es/CentroDescargas/detalleArchivo?sec=11711876)
- **Relieve y accesos.** El CNIG ofrece el fichero `MTN50-0440-1927-NNN-BELCHITE.ZIP` a escala 1:50.000. La ficha declara condiciones compatibles con CC BY 4.0 y exige reconocer la procedencia. La escala sirve para el entorno y los accesos generales. [Ficha y licencia](https://centrodedescargas.cnig.es/CentroDescargas/detalleArchivo?sec=13467)
- **Manzanas y monumentos.** El plano de los cascos nuevo y viejo del Archivo Histórico Provincial de Zaragoza carece de fecha y su ficha declara CC BY-NC-SA 4.0. Puede consultarse como referencia, con la reproducción y el trazado derivados fuera del proyecto. El anexo II del Decreto 230/2001 aporta un segundo plano esquemático para localizar San Martín de Tours. Ambos requieren contraste con evidencias de época antes de asignarles certeza histórica. [Plano AHPZ](https://dara.aragon.es/opac/app/item/ahpz?ft=archive%3A1&i=340117&vm=mv) · [Anexo II del BOA](https://www.boa.aragon.es/cgi-bin/EBOA/BRSCGI?CMD=VEROBJ&MLKOB=402450003232&type=pdf#page=3)
- **Contraste de posguerra.** Buscar el Pueblo Viejo en la Fototeca Digital con la capa Americano Serie A 1945–1946. Registrar pasada, fotograma y fecha si hay cobertura. El IGN indica que estos fotogramas se consultan en el visor y que las peticiones se dirigen a CECAF o CEGET. [Series históricas del IGN](https://pnoa.ign.es/pnoa-imagen/fotogramas-y-ortofotos-historicas)

## Antes de dibujar el mapa

1. Consultar el fotograma de posguerra y el parcelario AHPZ de 1946, signatura `ES/AHPZ - A/CARP 000339/0006`. Cotejar San Martín, las calles y los bordes de manzana con una fotografía fechada o un plano de época. Registrar fuente, fecha y confianza por elemento. [Parcelario en el catálogo DARA](https://dara.aragon.es/opac/app/results?ft=place%3ABelchite&st=.2.5.10.56.69.350270&vm=mv)
2. Elegir el día o la ventana dentro del 24 de agosto al 6 de septiembre de 1937. **Decisión del usuario.**
3. Elegir el recorte. El dossier propone San Martín de Tours como referencia, tres sectores y entre 350 y 500 m de lado. **Decisión del usuario.**
4. Antes de rehacer el sector como un lugar histórico, registrar los ajustes necesarios para el núcleo plano por separado de las observaciones históricas.

## Lo que le falta al juego

- Entrar en edificios y combatir en varias plantas: el núcleo es plano.
- Edificios que no estén alineados con los ejes.
- Daños en el terreno.
