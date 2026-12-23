# 23 · Validación y medidas

## Qué se ha comprobado en esta investigación

| Comprobación | Resultado |
|---|---|
| Lectura del código propio en `9045fde` | Hecha por sistemas; no línea a línea |
| 12 repositorios obligatorios | Clonados sin binarios y leídos en el commit anotado. ET: Legacy y dday, solo estructura y funciones |
| Repositorios adicionales | 31 descargados o consultados y 44 clasificados por su ficha |
| Modelos de Frontline 1944 | 26 cabeceras GLB leídas |
| Licencias de Sketchfab | Consultadas en su API pública el 23-12-2026 |
| Poly Haven y ambientCG | Consultados en su API |
| Licencia del Catastro | Leída entera en el PDF oficial |
| Pruebas, compilación o Unity | **No ejecutadas** |
| Código externo | **No compilado ni ejecutado** |
| Descarga de modelos | **Ninguna** |

## Pruebas por tipo de cambio

| Cambio | Pruebas mínimas |
|---|---|
| Regla del núcleo | Prueba propia, guardado antiguo, repetibilidad y auditoría de omnisciencia |
| IA | Lo anterior y batallas en serie: 400 en `front_32`, 100 por mapa principal |
| Mapa | Auditor, lámina, 32 batallas y paseo en Unity |
| Animación o soldado | `PruebaSoldados`, vídeo a 5, 20 y 60 m, y medida |
| Gráficos | Cinco vistas fijas antes y después, y medida |
| Sonido | Traza y escucha del usuario |
| Recurso externo | Ficha, licencia guardada, triángulos, memoria y créditos |

## Protocolo de rendimiento

- Equipo de referencia, 2560 × 1440, sin sincronización vertical, versión compilada y no editor.
- 15 s de calentamiento, 60 s de medida, tres repeticiones, casos alternados para compensar la temperatura.
- Casos: `aren_real_64_tour`, `aren_1936_64_tour` y `batalla_64_player`.
- Dar siempre media, p95, p99, 1 % peor, hilo principal, llamadas y memoria.
- Se acepta un cambio de rendimiento si mejora el p95 o el hilo principal más de lo que varían las repeticiones.

## Criterios para la IA

| Medida | Criterio |
|---|---|
| Victorias por bando | Entre 45 y 55 % en mapas simétricos |
| Atasco | No aumenta respecto a la rama base |
| Cambios de acción por minuto | Aumento máximo del 5 % |
| Omnisciencia | Cero casos |
| Coste con 200 | p95 con un aumento máximo del 10 % |

## Pendiente de verificar

- Licencia de CMU Mocap: la página oficial no respondió.
- Condiciones oficiales de Mixamo: la página de Adobe devolvió error; se usó un resumen de buscador.
- Condiciones de Sonniss: mismo caso.
- Si `GPUBatched` acepta el sombreador `Figura` en el canal integrado.
- Si el GAZ-AA de rajibkc trae ruedas separadas.
- Cómo se hicieron los olivos de Stuffin3D.com.
- Tamaño de los GLB de Zone Interdite.
