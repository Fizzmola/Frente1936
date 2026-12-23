# 19 · Licencias y procedencia

Revisión técnica de buena fe, no asesoramiento jurídico. Datos completos en `licenses.csv`.

## Colores

| Color | Significado | Qué se puede hacer |
|---|---|---|
| VERDE | CC0, MIT, BSD, Zlib, Apache o equivalente, con procedencia clara | Usar, conservando avisos |
| AMARILLO | Permitido con condiciones: atribución, mezcla de licencias o algo por comprobar | Usar tras cumplir la condición |
| NARANJA | Sin licencia o derechos dudosos | Solo leer; no copiar |
| ROJO | GPL, no comercial o prohibición de redistribuir | No meter en el juego ni en el repositorio |
| RECHAZADO | Contenido ajeno mal licenciado o inadecuado | Nada |

## Cinco reglas para este proyecto

1. **El repositorio es público.** Todo archivo subido se está redistribuyendo. «Gratis» o «se puede usar en juegos» no basta.
2. **Sin licencia significa todos los derechos reservados.** Afecta a Wire and Rifles, Zone Interdite, fsharp-of-duty, Project Frontline, Sierra Roja y el mod de Easy Red 2.
3. **Asset Store nunca al repositorio.** El EULA estándar no permite redistribuir. Varios repositorios encontrados lo incumplen; no se extrae nada de ellos.
4. **Ir siempre a la fuente.** Frontline 1944 da por CC BY un Mosin que en su ficha es CC BY-NC.
5. **Desconfiar de quien sube.** Un modelo extraído de un juego no pasa a ser CC BY porque alguien lo etiquete así.

## Casos delicados

| Caso | Situación | Decisión |
|---|---|---|
| Quaternius | La ficha dice CC0; su página general prohíbe redistribuir los recursos | Usar la publicación de OpenGameArt, guardar la ficha y preguntar antes de subir originales |
| Never Retreat | Declara MIT; un proyecto hermano dice que el autor original solo permitió uso no comercial | No copiar |
| dday | README GPL y licencia limitada de id a la vez | No copiar |
| Janovich | Reconoce que no modeló la pieza | Averiguar el autor de la malla |
| Catastro | Prohíbe difundir los datos originales | Subir solo datos transformados |
| MPFB2 y MakeHuman | Programa GPL, recursos CC0 | Usar como herramienta externa |
| osm_building_grammar | Apache-2.0 | Conservar LICENSE y NOTICE y señalar cambios |
| CMU Mocap | Fuentes contradictorias, web sin respuesta | No usar hasta leer la página oficial |

## GPL

Copiar código GPL en el juego obligaría a publicar el juego completo bajo GPL. ET: Legacy, BlenderGIS y el wargame quedan como lectura o herramienta externa.

## Al incorporar algo

Registrar en `ASSET_LICENSES.md`: identificador, autor, enlace, licencia, fecha, cambios y atribución. Para código, copiar además el texto de la licencia en `docs/licencias/` y citar el archivo de origen en una línea de comentario. Los créditos del juego deben mostrar todos los CC BY.

## Atención a lo que ya hay

El catálogo actual está bien llevado. Antes de una distribución pública conviene revisar que los créditos visibles en el juego incluyan todas las entradas CC BY y las del IGN.
