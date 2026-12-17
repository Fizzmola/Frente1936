# Prioridades de la próxima etapa

Dirección marcada por el usuario tras revisar la alfa. El objetivo es que un mapa principal sostenga partidas que apetezca repetir. Las prioridades orientan el trabajo de Codex y Claude desde `develop`. La ejecución sigue la [cola del gestor](BACKLOG.md).

Las [referencias de Battlefield, Hell Let Loose, BattleBit y juegos de la Segunda Guerra Mundial](research/2026-12-17-mapa-minimapa-y-combate.md) detallan las propuestas de mapa táctico, minimapa, escuadras, fortificaciones y un primer tramo jugable del Pueblo.

## Criterio de trabajo para Claude y Codex

- **Battlefield como referencia principal de jugabilidad.** Usar patrones conocidos de Conquista, órdenes de escuadra, mapa grande, minimapa, clases y fortificaciones cuando resuelvan la necesidad. Adaptarlos a la escala del Pueblo, los bots y la época, con mapas, interfaz y arte propios.
- **Reutilización primero.** Buscar en el código actual y en bibliotecas públicas antes de crear un recurso. Si un modelo, sonido, animación o componente ya encaja, incorporar solo la pieza necesaria. Comprobar la licencia de redistribución, registrar origen y modificaciones y mantener el presupuesto adicional de **0 €**. El inventario ya tiene precedentes con Kenney y Poly Haven.
- **Pruebas proporcionales al cambio.** Claude ejecuta una comprobación corta y pertinente durante el trabajo. Para presentación, compilar y dejar un recorrido visual concreto. Para reglas, usar pruebas dirigidas y unas pocas semillas si hace falta. Reservar las simulaciones largas para cambios que afecten a IA, navegación, equilibrio o rendimiento y necesiten esa medida. Ejecutar las regresiones obligatorias del gestor al integrar el bloque.
- **Agrupar por resultado visible.** Un solo recorrido por bloque de juego, checkpoints recuperables en GitHub y registro breve de qué se probó. Mantener el desarrollo híbrido, la selección automática de modelos y el uso de perfiles de la cola.

## Lo que pide el usuario

| Prioridad | Resultado que se pueda comprobar al jugar |
|---|---|
| Mejorar los básicos y las mecánicas | Movimiento, sprint, posturas, apuntado y recarga predecibles en primera y tercera persona. Las miras se leen y el sonido ayuda a reconocer lo que pasa. El jugador entiende cómo desplegar, capturar y cambiar de puesto. |
| IA de escuadra convincente | El usuario percibe a los bots como poco inteligentes. Dar prioridad a que reaccionen a lo que ven u oyen, aprovechen las rutas y ayuden a su escuadra en la partida principal. |
| Añadir armamento y clases | Pulir primero la presentación de las armas actuales. Añadir al menos un arma cuyo uso se distinga y ampliar las clases con herramientas que aporten a la escuadra. |
| Vestimenta de los soldados | Mejorar proporciones, uniformes y equipo visible. Distinguir bandos y funciones por silueta y accesorios. Documentar la referencia histórica de cada apariencia. |
| Un mapa principal antes de ampliar | Una partida completa en el mapa principal, con bases, objetivos, rutas alternativas e interiores útiles. Añadir escenarios cuando esa partida esté pulida. |
| Vehículos por etapas | Partir del camión que ya existe. Afianzar la conducción y el transporte de la IA antes de añadir otros tipos, cada uno con una función jugable. |
| Destrucción, construcción e interiores | Dar prioridad a que el entorno cambie las rutas. Romper, construir y reconstruir piezas localizadas. Modelos, colisión, navegación, IA y guardado reflejan el mismo estado. |
| Reutilizar el trabajo de la comunidad | Revisar modelos, materiales, sonidos, animaciones y soluciones técnicas existentes antes de crear algo equivalente. Verificar que la licencia del recurso concreto permita su uso y redistribución, registrar origen, versión y cambios en [el inventario](ASSET_LICENSES.md), e integrar solo las piezas que encajen. Presupuesto adicional de **0 €**. |

## Orden de trabajo recomendado

1. **Pulir una partida en el Pueblo.** Usar el Pueblo actual como mapa principal inicial y completar un recorrido manual en Unity. Probar movimiento y armas, clases, la casa, la barricada y el camión. Usar lo visto para ordenar las correcciones y registrar la build de Windows y el benchmark de F01-001.
2. **Hacer que se distingan los soldados.** Revisar las miras y las manos de las armas actuales. Mejorar un conjunto de vestimenta y accesorios por función. Después incorporar un arma nueva y una clase que tenga una tarea clara en ese mismo mapa.
3. **Convertir la destrucción en una decisión de partida.** Partir de la casa y la barricada existentes. Añadir un punto donde romper un cierre conecte dos rutas y otro donde se pueda colocar una defensa nueva durante la partida. Comprobar el cambio con un jugador y con bots de ambos bandos.
4. **Dar al transporte una función.** Completar el recorrido de escuadra de F03-026, desde subir en base hasta desembarcar y continuar a pie. Elegir el siguiente vehículo según la necesidad que se vea en la partida. Desarrollar Belchite y otros mapas sobre lo aprendido en el principal. El lugar y la fecha de la reconstrucción histórica de Belchite siguen pendientes de decisión.

## Revisión tras la primera partida del 17 de diciembre

El jugador ve un Pueblo difícil de entender, clases poco claras, una ametralladora de disco incómoda, miras de subfusil ilegibles y un camión que gira al revés y apenas deja ver desde la cabina. Esta prueba cualitativa sirve para ordenar correcciones. La build y el benchmark de F01-001 siguen pendientes.

1. **Redibujar el Pueblo a escala de una escuadra.** El escenario actual distribuye los edificios en dos hileras espejadas y une Norte, Plaza y Sur con una recta. Dar a cada sector un sitio reconocible desde el suelo. Tomar la Plaza como cruce central, probar una era en un extremo y un patio de corrales en el otro. Dibujar primero un croquis con ambas bases, los tres objetivos y las conexiones visibles también en el mapa táctico.
2. **Hacer que cada recorrido sirva para algo.** Calle principal legible, un paso a cubierto por casa o patio y una ronda exterior por la que de verdad se llegue en camión. Usar lo que ya hay: la casa conecta dos rutas y la barricada convierte un callejón cerrado en un atajo. Colocar los sacos de forma que defiendan el paso sin sellar su única salida. Probar a pie desde cada base y revisar un desembarco por bando antes de medir equilibrio.
3. **Dar una tarea visible a cada clase.** Fusilero para ocupar el terreno, Apoyo para cubrir y recomponer un paso, Asalto para entrar en patios, Sanitario para recuperar compañeros e Ingeniero para defender un acceso que el equipo ya controla. En despliegue debe verse qué lleva y cuándo conviene elegir cada una. Revisar por separado arma, herramienta y silueta. Se mantiene la plantilla actual durante la primera prueba del nuevo mapa.
4. **Probar armas y camión antes del siguiente lote de contenido.** Con Asalto, centrar el punto del subfusil dentro de la muesca. Con Apoyo republicano, comprobar que el disco no tapa la línea al apuntar y al tumbarse. En una recta, W debe llevar el morro hacia delante y A/D girarlo al lado indicado. Comprobar salida y marcha atrás desde la cabina y desde fuera.

## Qué debe mejorar en los bots

El primer objetivo es corregir los fallos visibles en **Pueblo de pruebas, Conquista 32 contra 32**. Antes de cambiar el comportamiento, reproducir los peores casos en espectador y guardar semilla, situación y motivo de decisión. Las situaciones concretas de abajo son criterios de prueba, pendientes de contrastar en partida.

- **Moverse con propósito.** Si un paso está bloqueado, buscar otra ruta y mantenerla el tiempo suficiente para avanzar. En los cruces cercanos a un objetivo, evitar quedarse quietos en grupo o alternar entre dos destinos.
- **Reaccionar y cooperar.** Ante una amenaza percibida, los bots cercanos buscan protección y la escuadra reparte funciones de avance y cobertura. Los sanitarios, Apoyos y Asaltos usan sus herramientas cuando hay una necesidad observable y abandonan la acción si deja de tener sentido.
- **Leer los cambios del escenario.** Una brecha abre una ruta y una defensa vuelve a cerrarla. Comprobar la respuesta de los bots al romper y reconstruir la barricada, al perder un sector y al recibir una orden diferente durante el trayecto.
- **Jugar sin información oculta.** Atacar, defender y cambiar de ruta con la percepción y los avisos que ya usa el núcleo. El jugador puede seguir al bot en espectador y ver por qué ha cambiado de plan.

Claude debe reproducir primero uno o dos casos que se noten, corregirlos con las reglas existentes y comparar las mismas semillas. Medir atascos, cambios de destino repetidos y tiempo de reacción cuando sean pertinentes, junto con el equilibrio si el cambio afecta a ambos bandos. La comprobación complementaria es una partida en espectador que permita ver la diferencia. [Mediciones anteriores](AI_BASELINE.md) · [Objetivos de IA](GAME_DESIGN.md#3-inteligencia-artificial)

## Ideas para evaluar

| Idea | Primera prueba en el mapa principal |
|---|---|
| **Ingeniero de campaña** | Puede colocar sacos o una barricada en puntos marcados. Apoyo conserva la reparación de la barricada existente. Una pala o una bolsa de herramientas distingue al Ingeniero en tercera persona. |
| **Pistola secundaria** | Una sola pistola provisional en un par de clases. Probar si cambiar a ella al vaciar el arma larga aporta una decisión que se note. Revisar miras, recarga, sonido, FPS/TPS y guardados. La variante histórica se elige con fuentes. |
| **Suministros de fortificación** | Una caja transportada por el camión permite montar defensas en un punto durante la partida. Probar si compensa llevar suministros a una calle o reservarlos para el objetivo. |
| **Vehículo ligero de enlace** | Más pequeño y con menos plazas que el camión. Tendría sentido si sirve para mover jugadores entre los extremos del mapa. Un blindado ligero queda como candidato posterior si el mapa admite otro papel distinto. |
| **Patio con dos estados** | Un cierre roto abre un atajo y una posición de construcción cercana protege el patio sin clausurar todas las salidas. Comprobar qué ruta toma la IA en cada estado. |
| **Uniformes identificables a distancia** | Comparar siluetas con tres accesorios bien diferenciados, por ejemplo una bolsa sanitaria, herramientas y equipo de Apoyo. Añadir variedad por bando después de comprobar que las clases se distinguen en movimiento. |
| **Ejercicio corto en el mapa principal** | Reutilizar la casa y la barricada para practicar despliegue, cambio de puesto, conducción y reconstrucción en unos minutos antes de entrar a Conquista. |

Para cada incremento, anotar qué se ve o se juega distinto, cómo reproducirlo, qué comprobaron las pruebas automáticas y qué falta probar en el editor. Mantener el desarrollo híbrido, la selección automática de modelos y los checkpoints en GitHub. `main` sigue reservada a la integración del usuario.
