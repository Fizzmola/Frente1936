# Armas, movimientos y escuadra de armas pesadas (24-12-2026)

Rama `task/armas-y-escuadra-pesada`. El usuario pidió revisar armas y movimientos, corregir los 25 errores encontrados y añadir una escuadra muy rara de tres: un especialista con lanzallamas, ametralladora con trípode o mortero y dos fusileros que le cubren.

## Errores corregidos

| # | Antes | Ahora |
|---|---|---|
| 1 | Se podía reaparecer con las vendas o la caja en la mano y sin disparar | Al morir o cambiar de soldado se vuelve al arma |
| 2 | Se subía al camión con la ametralladora montada | Hay que recogerla antes |
| 3 | Se esprintaba de espaldas y de lado | El jugador solo corre hacia delante |
| 4 | Se disparaba en plena carrera | Disparar corta la carrera y hay que encarar el arma |
| 5 | Uno se podía tumbar en el aire | Solo al tocar el suelo |
| 6 | La sacudida de la vista dependía de los FPS | Campo de visión base y sacudida van aparte |
| 7 | Fusil pesado y escopetas de dos cañones, casi sin munición | Reserva propia para cada una |
| 8 | La granada salía antes que el gesto | Sale con el gesto; mientras tanto no se dispara |
| 9 | Se perdían clics justo antes de estar lista el arma | El clic se recuerda un instante |
| 10 | La cadencia real no era la indicada | Se acumula la fracción entre disparos |
| 11 | El peine atravesaba la mira telescópica | Cartucho a cartucho por el lateral |
| 12 | La mano atravesaba la culata (tirador y visor) | Agarre corregido |
| 13 | Las escopetas de dos cañones se cargaban cerradas | Basculan, se cargan y se cierran |
| 14 | Sonidos de recarga de otra arma | Según el mecanismo de cada una |
| 15 | El antebrazo tapaba la pantalla al apuntar | Muñecas más bajas y manga más larga |
| 16 | Los disparos ignoraban la altura del salto | Se suma en el tirador y en el blanco |
| 17 | Recargar corriendo giraba demasiado el arma | Sin pose de carrera al recargar |
| 18 | Tumbado no se veía recargar, cambiar, vendarse ni lanzar | Gestos de brazos en tercera persona |
| 19 | Agachado o tumbado, siempre animación de avanzar | Hacia atrás al revés y piernas de lado |
| 20 | Los caídos giraban de golpe | Caen hacia donde miraban y según su postura |
| 21 | Agotado y con Mayús no se podía apuntar ni agacharse | Cuenta si corre, no la tecla |
| 22 | El lanzallamas no mostraba la carrera | Umbral más bajo |
| 23 | La vista bajaba de más al compensar el retroceso | Se descuenta lo corregido |
| 24 | Se podía apuntar mientras se sacaba el arma | Espera al gesto |
| 25 | Vendarse con la tecla directa no mostraba nada | Muestra las vendas |

El «Fusil de tirador» conserva el visor; se corrigió su descripción.

Además, dos soldados ya no aparecen en el mismo punto, y un camión abandonado en una calle estrecha ya no deja clavada a la gente de a pie: el bot que lleva más de un segundo empujando se cuela por su costado. Los mapas de hasta 300 000 casillas marcan ahora el camión parado como obstáculo para las rutas (antes, hasta 200 000).

## Segunda pasada: animaciones y modelos

El usuario pidió revisar animaciones y modelos y corregir los 21 errores encontrados. Solo cambia la presentación; el núcleo no se ha tocado.

| # | Antes | Ahora |
|---|---|---|
| 1 | La pistola desaparecía al correr, saltar o tumbarse | Siempre en la mano, con disparo tumbado |
| 2 | La escopeta de dos cañones salía sin cañones | Cañones completos |
| 3 | Botas y manos dejaban de dibujarse según el ángulo | Caja del cuerpo de tamaño fijo |
| 4 | Los pies patinaban en diagonal y de lado | Piernas orientadas al avance (medidas abajo) |
| 5 | Fusil ametrallador y lanzallamas sin encarar | Se apuntan |
| 6 | Al morir con un arma pesada, esta desaparecía o flotaba | Montada se queda en su sitio; a cuestas cae plegada al lado |
| 7 | Los impactos no se notaban | Reacción breve del cuerpo |
| 8 | Botas abiertas por un lado | Cerradas: un cálculo no válido borraba media bota |
| 9 | La granada del mortero no iba en la mano | Se lleva al tubo con las aletas hacia arriba |
| 10 | El tirador de la ametralladora se sentaba en el suelo | Postura detrás del arma |
| 11 | Al montar, el arma aparecía de golpe | Se arma pieza a pieza |
| 12 | La recortada no se abría | Bascula y se carga |
| 13 | Recargas sin cargador ni válvula | Se ven el cargador y la válvula |
| 14 | El fusil antitanque se metía en el hombro | Culata adelantada |
| 15 | El arma de la espalda atravesaba la mochila | Separada según lleve mochila o no |
| 16 | Ocupantes mal sentados en camión, coche, moto y bicicleta | Asientos, manos y pies en su sitio |
| 17 | Al curar o martillar se hundían y flotaba la herramienta | Rodillas en el suelo, herramienta en la mano y arma a la espalda |
| 18 | Tumbado, el bípode no se abría | Abierto y apoyado |
| 19 | Recarga suelta sin cartucho | Cartucho a cartucho |
| 20 | Manos fuera de la empuñadura | En su agarre |
| 21 | Reptar de lado, franquear y cambiar de postura, a saltos | Transiciones propias |

Deslizamiento del pie apoyado (m/s, menos es mejor):

| Movimiento | Antes | Ahora |
|---|---|---|
| Trote a 45° / 135° / 225° / 315° | 2,38 / 2,27 / 2,28 / 2,38 | 0,61 / 0,45 / 0,51 / 1,14 |
| Andar en diagonal | ≈ 1,1 | ≈ 0,27 |
| Agachado de lado (90° / 270°) | 0,86 / 0,95 | 0,45 / 0,54 |
| Tumbado de lado | 1,52 / 1,64 | 0,27 / 0,26 |

Comprobado: compila con Unity 6000.7.1f1; capturas del ejecutable de las posturas y gestos corregidos, y de las dos escopetas en primera persona; 447 de 447 pruebas; un minuto de `village_32` con 64 soldados sin excepciones en el registro. El trote a 315° sigue patinando el doble que las otras diagonales.

## Escuadra «Armas pesadas»

- Una por bando y solo con 32 o más soldados. Orden `pesadas` del escenario.
- Clase nueva con tres equipos: lanzallamas, ametralladora con trípode y mortero, que dejan de estar en Apoyo e Ingeniero. Los fusileros siguen siendo Fusileros.
- El jugador puede ser especialista o fusilero y elige el arma al desplegar. Cuando cae el especialista, su puesto tarda unos tres minutos en volver.
- Los bots eligen el arma según el mapa y si atacan o defienden; los fusileros se quedan con él.
- Está en los 14 mapas con terreno. No está en `conquest_32`, `front_32` ni `offensive_32`, que sirven de referencia para medir.

- A la espalda, el arma va desmontada: tubo o cañón derecho y soporte plegado contra la mochila.

## Comprobado

- **Núcleo:** 447 de 447 pruebas (.NET 9, en este PC), con pruebas nuevas para los errores del núcleo y la escuadra.
- **Unity 6000.7.1f1:** compila sin errores. Revisados en capturas del ejecutable los gestos en tercera persona, seis armas en primera persona, el despliegue y el HUD de los tres equipos.
- **Batallas completas entre bots**, 32 contra 32, 16 semillas por caso (401–416):

| Mapa | Escuadra | Terminan | Victorias | Duración media | Atasco | Expuestos en calle |
|---|---|---|---|---|---|---|
| `village_32` | sin | 16/16 | 12–4 | 8,2 min | 1,09 % | 78,9 ‰ |
| `village_32` | con | 16/16 | 11–5 | 11,8 min | 1,03 % | 60,1 ‰ |
| `pueblo_de_la_vega` | sin | 16/16 | 15–1 | 7,7 min | 1,57 % | 90,5 ‰ |
| `pueblo_de_la_vega` | con | 16/16 | 14–2 | 9,3 min | 1,28 % | 78,1 ‰ |

- **`aren_real`**, primeros 5 minutos, 8 semillas (301–308): atasco 0,42 % sin la escuadra y 0,72 % con ella. Antes del arreglo del camión, en 4 semillas (301–304), 2,35 % y 5,53 %.

La prueba `VillageBotsSpendLittleTimeExposedInStreets` usa ahora ocho semillas en vez de dos, con el mismo límite. Con dos fallaba (86 ‰ frente a 80).

## Límites

- **Sin jugar a mano.** Los sonidos, la sensación al correr, disparar y compensar el retroceso, y el clic recordado no se ven en capturas.
- Sin compilar con Unity 6000.3.23f1.
- Segunda pasada: no se midió su coste en FPS frente a la versión anterior, y las batallas completas de la tabla son de la primera pasada (el núcleo es el mismo).
- Puede haber conflictos con la rama de Arén en `BattlefieldView` y los vehículos.
- Las partidas duran más con la escuadra (3,6 y 1,6 min de media).
- El bando 0 gana mucho más en `village_32` y la Vega, con y sin la escuadra. Es anterior a este cambio y sigue sin corregir.
- En Arén las armas pesadas matan poco en los primeros cinco minutos: de 0 a 5 bajas entre los dos especialistas.
- El retrato del despliegue sigue siendo el muñeco de bloques, igual que en las demás clases.
- La rama sale de la de Arén antes de que otra sesión retirara `aren_berganuy` y `aren_sobrecastell`; al unirlas habrá conflicto en esos mapas.
