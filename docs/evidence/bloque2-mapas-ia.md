# Bloque 2: mapas e IA (23-12-2026)

Rama `task/mapas-ia-bloque2`, sobre `08b35cc`. Comprobado en .NET y contra las firmas de Unity. **Nada se ha visto en Unity.**

## Mapas

| Mapa | Cambios | Avisos del auditor | Victorias bando 0 – 1 |
|---|---|---|---|
| Arén actual | Todos los edificios de hoy, tierra y asfalto; laderas intransitables cortadas | 0 graves, 80 | 9 – 7 |
| Arén 1936 | Mismo generador, sin construcciones ni asfalto modernos. Ambientación, no reconstrucción | 0 graves, 75 | 6 – 10 |
| Arén actual, Ofensiva | Seis fases de la carretera a la Plaza; apariciones de Ribagorza igualadas | 0 graves, 70 | 4 – 4 |
| Arén 1936, Ofensiva | Igual | 0 graves, 65 | 7 – 9 |
| Comarca | Calleja y salas aisladas, macizos, atrezo y tonos por barrio, puertas alineadas | 0 graves, 2 | 1 – 2 |
| Vega | Cuatro caminos enlazados, taludes tendidos, paleta por barrio, campiña al horizonte | 0 | 2 – 1 |
| Vega, Ofensiva | Igual | 0 | 2 – 1 |
| Mediterráneo | Dos pasos junto a la capilla unen Plaza y Huertas; talud y rejilla fina | 0 | 11 – 13 |
| Belchite | Sin fallos. Sigue como histórico provisional | 0 | 1 – 2 |

Los avisos de Arén son patios pequeños sin salida y huecos entre muros reales: se dejan cerrados. Los dos de la Comarca son mobiliario.

El menú agrupa los mapas por su orden `clase`: jugables, históricos, experimentales y entrenamiento.

**Varias plantas:** no se añaden. El núcleo tiene una sola altura de suelo por punto: ni rutas, ni visión, ni disparos distinguen pisos. Haría falta una tarea propia.

## IA

- **Puertas y pasos estrechos:** nadie se aposta en ellos ni se empuja al cruzarlos (`World.IsNarrow`).
- **Interiores:** un puesto dentro de una casa solo cuenta si deja ver hacia el frente.
- **Indecisión:** conserva la cobertura mientras le proteja, descansa entre coberturas y solo sale uno por escuadra a comprobar una posición.
- **Altura:** las rutas evitan cuestas fuertes y los puestos prefieren terreno alto.
- **Ánimo:** el jefe cercano rehace a los suyos; aislarse bajo el fuego desgasta. Cada soldado tiene un carácter fijo, igual en los dos bandos.
- **Retirada y rendición:** se repliega hacia su escuadra. Se entrega quien está sin ánimo, herido o sin munición, solo y con dos enemigos a la vista; si los suyos llegan en 6 s, vuelve a la lucha. Es raro: de 0 a 2 por partida.
- **Sanitario y mando:** atiende a cualquier compañero con menos de 60 de salud; el mando no recae en él si hay otro.
- **Dificultad:** cambia puntería, tiempo de reacción y disciplina al saltar. No cambia lo que el enemigo sabe. Bajas del enemigo en 120 batallas de 10 contra 10: 1204, 1370 y 1521.
- **Transportes:** revisados y sin cambios; en la Vega salen 2 o 3 por partida y llegan.

Vueltas sin avanzar, por partida y con las semillas 21 y 22 (antes → después): Comarca 169 → 94, Vega 160 → 81, Mediterráneo 89 → 65, Arén 81 → 91, campo de pruebas 46 → 66. Mejora en los pueblos; en Arén y en campo abierto sube algo y queda por afinar.

Equilibrio en el campo simétrico, con 400 batallas y las mismas semillas: 220 – 180 antes y después. Con otras 400, 202 – 198.

Rendimiento con 64 soldados: de 0,13 a 0,18 ms por paso, con un presupuesto de 50 ms. No hacía falta un índice espacial.

Las partidas guardadas pasan al formato 21; las anteriores se siguen cargando.

## Por comprobar en Unity

1. Arén actual y 1936: suelo de tierra, laderas, portillos y FPS.
2. Comarca: tonos y atrezo por barrio; la cámara no debe quedar dentro de las copas.
3. Vega: tonos nuevos de fachada, campiña del horizonte, taludes y los cuatro caminos.
4. Mediterráneo: las cuatro casas apartadas junto a la capilla y los dos pasos.
5. Menú: la lista agrupada cabe a 1280 × 720 y la etiqueta sale en Partida personalizada.
6. IA: soldados cruzando puertas; un prisionero desaparece sin dejar cuerpo y falta su animación de brazos en alto.
7. Heredadas: puertas de pajares y casas estrechas, y cámara en interiores.
