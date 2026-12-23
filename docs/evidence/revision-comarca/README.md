# Revisión de la Comarca de la Galería y del ruido repetido (23-12-2026)

Rama `fix/revision-comarca-ruido`, desde `4ebbc79`. **Unity no se ha abierto:** aspecto y sonido están pendientes de Play.

## Ruido repetido

- **Causa:** `BattleAudio.OnEvent` lanzaba el sonido «Eco» por cada disparo a más de 25 m, siempre con el mismo tono y sin la rebaja de volumen del menú. La batalla de fondo del menú lo repetía unas 300–375 veces por minuto, 7–8 dB(A) por encima de los propios disparos. Además, el cañoneo lejano sonaba desde el primer fotograma.
- **Cuándo empieza:** en el menú, hacia los 14 s, con el primer disparo de la batalla de fondo. No hay suscripciones duplicadas.
- **Arreglo:** en el menú solo suenan viento y pájaros. En partida, un eco cada 2,5 s como mucho y con tono variable. Los disparos no cambian: 232 antes y 232 después en la misma batalla de 45 s; los ecos pasan de 180 a 12.
- **Medido** repitiendo fuera de Unity lo que el código manda a cada fuente, con 3 semillas. No es una escucha real.
- **Comprobación rápida:** menú de Unity *Frente 1936 → Sonido → Registrar emisores en la consola*. Cada 10 s escribe `[Sonido] menú|despliegue|batalla` y qué ha sonado.

## Edificios

| Defecto | Antes | Después |
|---|---|---|
| Rendijas entre hastial y teja (hasta 0,22 m² por vertiente) | 17 modelos | cerradas (≤ 0,01 m²) |
| Portones de pajar que no se abrían | 21 pajares | se entra |
| Granero con el portón tapado por paredes invisibles | 1 | se entra |
| Murete invisible en la puerta de la casa estrecha | 100 casas | paso libre de 1,5 m |
| Casa baja con corral, molino y estación sin puertas practicables | 24, 1 y 1 | se entra |
| Se veía el reverso del muro junto a las puertas | varios modelos | cara interior añadida |
| Estación y molino flotando 0,73 y 0,43 m | 2 | apoyados en su cota |
| Casas hundidas por arriba en cuesta (hasta 0,94 m) | 7 | a media cota, con zócalo |

Edificios con algún aviso, por sector (antes → después): Plaza 6 → 4, Estación 8 → 3, Era 10 → 4, Huerta 2 → 0, Masada 8 → 4, Bodega 12 → 7. Los que quedan son las casas en cuesta de la última fila (la auditoría mide el terreno y no el zócalo), las 12 casas escalonadas, cuya mitad trasera es un bancal macizo, los 2 hornos y la bodega excavada, macizos en parte por diseño. No hay edificios solapados.

Ruinas, tapiales caídos, chimeneas, pórticos y lavadero abierto son intencionados y no se han tocado. Los `.blend` de origen tampoco: si se vuelve a exportar un modelo hay que pasar `tools/galeria_fbx.py`.

## Arroyo y acequia

![Antes y después](agua-antes-despues.png)

- **Antes:** el arroyo no se veía (la lámina estaba bajo un terreno sin excavar), se cortaba en x = 270, y cinco ramales rectos de acequia acababan en mitad del campo.
- **Ahora:** arroyo continuo de este a oeste con cauce excavado. La acequia (450 m) toma el agua sobre un azud, rodea casas y pasarelas, cruza enterrada la única calle, da un ramal de 12 m al molino y desagua en el arroyo.
- Las 307 casas y las 69 calles siguen en su sitio. Se recortaron campos y se retiraron matas en el trazado.

## Comprobado

- Núcleo: 333/333, con 4 pruebas nuevas en `ComarcaAguaTests`. CompileCheck: 0 errores y 0 avisos; no sustituye a Unity.
- El atasco de los bots, que había subido del 33 % al 40 % al abrir las puertas, queda en el 2 %. Ver abajo.

## Atasco de los bots

- **Causa:** la rejilla de paso es de 2 m con los muros inflados 0,9 m, y una puerta de 1,5 m no cabe. Los bots tenían el destino a la vista y ninguna ruta. Arén ya usaba una rejilla fina para sus callejones.
- **Arreglo:** la rejilla fina se usa también en los mapas con paredes medidas (`pared`), hoy solo este. Además, una casilla encerrada entre muros ya no vale como origen ni destino (`World.Isolated`).

| 20 minutos, 32 contra 32 | Atasco | Victorias bando 0 – bando 1 |
|---|---|---|
| Antes de la revisión (12 batallas) | 33 % | 2–10 |
| Con las puertas abiertas (12) | 40 % | 0–12 |
| Con rejilla fina (12) | 11 % | 5–7 |
| Y sin casillas encerradas (32) | 2 % | 3–29 |

- El bando 1 ganaba casi siempre. Corregido después: ver «Equilibrio de bandos».
- **Otros mapas:** siete dan la misma huella que antes con la semilla 3 (Vega, Vega Ofensiva, Pueblo Galería, Pueblo Mediterráneo, Village 32, Arén antiguo y Belchite). La versión de Arén real de esta rama baja del 7,6 % al 2 % en 8 batallas; la rama `fix/revision-aren-real` no se ha tocado.
- **Coste:** una batalla completa simulada pasa de 2,5 a 3,5 s, una sola medida.
- 3 pruebas nuevas en `ComarcaBotsTests`.

## Equilibrio de bandos

- **Causa:** el terreno, no el código. Con las bases cruzadas y el orden de sectores invertido seguía ganando quien salía del este (24 de 32). Quitar el relieve no cambiaba nada.
  - La bandera de la Plaza estaba en x=218, 8 m hacia el este del centro de la plaza (de 186 a 234).
  - El oeste cruza más casas: su escuadra de la Plaza andaba unos 28 m más que la del este y llegaba 7 s después.
- **Arreglo, en el generador:** bandera de la Plaza en x=210 y salida del oeste en x=24 (antes 6). No se mueve ninguna casa, calle ni cobertura.

| 20 minutos, 32 contra 32 | Bando 0 | Bando 1 | Empates |
|---|---|---|---|
| Antes, semillas 1–32 | 3 | 29 | 0 |
| Después, semillas 1–32 | 13 | 19 | 0 |
| Después, semillas 1001–1256, no usadas para ajustar | 135 | 120 | 1 |

- **Cada cambio por separado no basta** (128 batallas): solo la base en 24, 50–75; solo la bandera, 31–95.
- **Efecto secundario:** el bando 0 toma ahora primero la Plaza y la Huerta en casi todas las batallas, y el bando 1 lo recupera después.
- **Descartado:** quitar casas sueltas. Lo que parecía ayudar con unas semillas casi desaparecía con otras.
- **Regla cambiada:** la prueba `FlagsAreAsFarForBothSides` exigía la misma distancia a pie (±15 m) para los dos bandos. Ahora es `TheWestWalksLessButNotByMuch`: el oeste puede tener hasta 50 m menos de camino.
- Medido entre bots; con un jugador humano no está comprobado.
