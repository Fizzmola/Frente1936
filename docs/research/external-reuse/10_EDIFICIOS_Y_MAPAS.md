# 10 · Edificios y mapas

**Conclusión:** mantener Arén, Vega y Comarca. Invertir en revisar mejor lo que ya se genera.

| Id | Recurso | Autor | Licencia | Color | Triángulos | Encaje | Prioridad | Nota |
|---|---|---|---|---|---|---|---|---|
| H01 | [Spanish Civil War Trench (Sierra de Guadarrama) y otros cinco](https://sketchfab.com/3d-models/spanish-civil-war-trench-sierra-de-guadarrama-d3fe1a7ca32e49c88fdbe46cd0f45010) | PabloGdeL | CC BY 4.0 | AMARILLO | 499.999 | Muy alto | P2 | Estado actual de las ruinas, no de 1937. De 0,5 a 1,2 millones de triángulos: medir y modelar encima, no importar. |
| H02 | [Trench set](https://sketchfab.com/3d-models/trench-set-f91624a4e7bd4832ba06f8f7f3ff45e5) | Richi_n12 | CC BY 4.0 | AMARILLO | 17.518 | Medio: estilo del frente occidental | P3 | - |
| H03 | [Stylized World War 1 - Western Front](https://assetstore.unity.com/packages/3d/environments/historic/stylized-world-war-1-western-front-227269) | Asset Store | Unity Asset Store EULA estándar | ROJO | - | Bajo | - | Unos 15 $ según el buscador; presupuesto 0 €. |
| H04 | [Buildify](https://paveloliva.gumroad.com/l/buildify) | Pavel Oliva | Gratis, también comercial; no vender el grafo ni derivados | AMARILLO | - | Bajo | P3 | No cumple la búsqueda en GitHub (paveloliva/buildify da 404). Nuestros edificios son más propios de Aragón. |
| M01 | [Edificios INSPIRE](https://www.catastro.hacienda.gob.es/webinspire/documentos/Licencia.pdf) | Dirección General del Catastro | Licencia propia (julio de 2016) | AMARILLO | - | Huellas actuales; hay que retirar lo posterior a 1936 | P2 | Autoriza el uso, incluso comercial, si se transforma. Prohíbe difundir por Internet los datos originales: nunca subir el GML. |
| M02 | [MDT, LiDAR y ortofotos PNOA](https://www.ign.es/resources/licencia/Condiciones_licenciaUso_IGN.pdf) | IGN / CNIG | CC BY 4.0 | VERDE | - | Relieve útil; construcciones actuales | P2 | Atribuir como «Obra derivada de…». |
| M03 | [OpenStreetMap](https://www.openstreetmap.org/copyright) | Colaboradores de OSM | ODbL 1.0 | AMARILLO | - | Actual | P3 | Una base de datos derivada mantiene ODbL. |

## Método de validación de mapas

Sirve para cualquier pueblo. Las filas con «Sí» ya existen en `MapAudit.cs` o en sus pruebas.

| Comprobación | Automática hoy | Falta |
|---|---|---|
| Edificio que falta respecto al catastro | Sí, en Arén | - |
| Edificio desaparecido entre versiones | Sí | - |
| Edificios solapados | Sí | - |
| Flotan o se hunden | Sí, por cota | Imagen de cada caso |
| Puerta bloqueada o estrecha | Sí | Hueco sin dintel visible |
| Interior inalcanzable | Sí | - |
| Patio cerrado | Sí | - |
| Calle cortada | Sí | Pasillo menor de 0,9 m |
| Puente cruzable | Sí | - |
| Acequia sin paso | Sí | Continuidad del agua y sentido de la pendiente |
| Cuesta de más de 45 grados | Sí | - |
| Colisión distinta de lo que se ve | Sí, por huella | Comparar silueta y colisión en una lámina |
| Aspecto | No | Láminas y comparación de imágenes (RX-023) |

Orden de trabajo: datos, trazado, auditor, láminas, partida de bots, Unity. Abrir Unity el último ahorra la mayor parte del tiempo de revisión.

## Catastro: una condición importante

La licencia del Catastro (julio de 2016) permite usar los datos, también con fines comerciales, **si se transforman**. Prohíbe difundir por Internet la información original. Nuestros `.inc` están recortados, simplificados y con lo posterior a 1936 retirado, según `ASSET_LICENSES.md`. No se han encontrado archivos GML originales en el repositorio. Hay que mantenerlo así.

## Fortificaciones reales

Los modelos fotogramétricos de PabloGdeL recogen trincheras, búnkeres y observatorios de Guadarrama en CC BY 4.0. Son la mejor referencia de medidas encontrada. Muestran el estado actual y pesan entre 0,5 y 1,2 millones de triángulos: conviene medir y modelar encima, no importarlos.
