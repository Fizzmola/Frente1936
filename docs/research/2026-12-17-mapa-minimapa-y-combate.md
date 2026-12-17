# Referencias para el mapa y el combate de Frente 1936

Fuentes consultadas el 17 de diciembre de 2026. La adaptación mantiene una interfaz, una planta de mapa y un arte propios. Los recursos comunitarios se revisan por pieza conforme al [inventario de licencias](../ASSET_LICENSES.md). El presupuesto adicional sigue en 0 €.

## Qué aporta cada juego

| Juego | Qué estudiar | Adaptación para el Pueblo |
|---|---|---|
| **Battlefield 6** | Marcas contextuales y clases complementarias. DICE describe rutas nuevas tras romper elementos del mapa y caminos exteriores que siguen disponibles cuando se disputa el centro. [Órdenes y marcas](https://www.ea.com/games/battlefield/battlefield-6/news/squad-tactics-how-to-win-in-battlefield) · [Ejemplo de rutas](https://www.ea.com/games/battlefield/battlefield-6/news/battlefield-6-community-update-blastpoint-introduces-cairo-bazaar-and-br-solos) | Que cada clase tenga una acción de cooperación clara. Una orden de escuadra visible en el mapa y una brecha que abra una opción adicional sin decidir toda la captura. |
| **Battlefield V** | La vista previa muestra puntos donde colocar fortificaciones. Construir cambia la cobertura disponible durante un asalto. [Fortificaciones](https://www.ea.com/games/battlefield/news/how-to-build-fortifications-in-battlefield-5) | Probar dos ubicaciones previstas y dos piezas distintas. Los sacos protegen al defensor desde un lado. Una barricada corta el paso y obliga a elegir otra entrada. |
| **Hell Let Loose** | Mapas de sector que hacen visible hacia dónde se mueve el frente. Los desarrolladores han descrito marcas de mando y recursos que vinculan retaguardia y frente. [Sectores y marcas](https://store.steampowered.com/news/posts/?appids=686810&enddate=1551886761&feed=steam_community_announcements) · [Recursos de Ingeniero](https://store.steampowered.com/news/posts/?appids=686810&enddate=1565882044&feed=steam_community_announcements) | Cuadrícula de coordenadas, sector disputado visible con trama y orden de la escuadra junto al destino. Empezar por una caja física de suministros y un trayecto corto de camión. |
| **BattleBit Remastered** | Escenarios low-poly destructibles. El desarrollador ha descrito mapas donde romper una pared conecta zonas y se limita el número de plantas visitables por claridad. [Ficha del juego](https://store.steampowered.com/app/671860/BattleBit_Remaster?l=english) · [Cambios de mapas](https://steamcommunity.com/app/671860/allnews/) | Piezas con estados visibles y escombros que el jugador pueda interpretar. Medir el rendimiento con toda la zona de prueba alterada durante una partida 32 contra 32. |
| **Easy Red 2** | Escuadras con distintas funciones, juego individual y misiones configurables con editor. [Ficha del desarrollador](https://store.steampowered.com/app/1324780/Easy_Red_2/) · [Dossier de Corvostudio](https://easyred2.com/presskit) | Mantener el núcleo offline y probar que al cambiar de soldado se entiende su papel y su objetivo. Reutilizar el sistema de escenarios para una práctica corta en el mismo sitio. |
| **Enlisted** | Vista previa orientable y peticiones visibles de munición o punto de reunión. [Notas de ingeniería](https://enlisted.net/en/news/show/209/current/) | Al colocar una defensa, mostrar hacia qué lado protege y por qué queda bloqueada. Dejar que un compañero pida munición o una reparación y que la petición se cierre cuando alguien la atienda. |

## Estado comprobado de nuestro mapa

El [HUD](../../game/Assets/Scripts/Hud.cs) ya dibuja un minimapa de escenario completo a escala reducida, con terreno, sectores, tropas propias, camiones y barricadas en pie. El adversario se ve a través del conocimiento del soldado y su confianza. Una barricada rota deja de dibujarse. La pantalla de despliegue tiene su propio mapa seleccionable de escuadras y **M** está asignada a despliegue. Las órdenes existentes permiten ir al sector que miras, seguirte o volver al plan. Esta base permite mejorar ambos mapas conservando las teclas guardadas y el sistema de órdenes. [Teclas](../../game/Assets/Scripts/Prefs.cs) · [Órdenes](../../game/Assets/Scripts/PlayerInput.cs)

### Diseño propuesto

- **Minimapa para orientarte mientras juegas.** Vista cercana, norte fijo por defecto y tamaño ajustable. Flecha propia, posición de la escuadra, borde del objetivo más próximo y una marca de orden. Los aliados fuera del área pueden quedar resumidos en el borde. El contacto enemigo visto se desvanece. Un sonido sin localización precisa se representa con un área aproximada.
- **Mapa grande durante la partida.** Abrir y cerrar con una acción reasignable que conviva con **M** para despliegue. Simulación en curso, tiempo y refuerzos visibles, sector activo marcado también con forma y trama. Cuadrícula ligera, leyenda, escala y encuadre del mapa completo. Las vistas de mapa grande, despliegue y minimapa usan la misma planta y la misma leyenda.
- **Órdenes sobre el mapa.** Como jefe, seleccionar un sector y enviar la orden existente. Mostrar el destino hasta que se cumpla, se cancele o cambie. La siguiente mejora sería marcar «paso cerrado» y «necesito suministros». La IA recibe el mismo mensaje que el jugador. El mapa de espectador conserva acceso a ambos bandos y muestra claramente que está en ese modo.
- **Destrucción visible en cada escala.** Una brecha queda como un corte legible en la línea del muro. Una barricada reconstruida o una defensa nueva tiene un símbolo distinto al del muro fijo. Los tres se representan con datos del núcleo. Comprobar guardado y carga, acceso de los bots y lectura del mapa a 1080p y 1440p.

## Propuestas para la cola cuando se aprueben

Valor, complejidad y rendimiento son estimaciones.

| Idea | Valor | Complejidad | Depende de | Rendimiento | Fase | Comentario | Estado |
|---|---|---|---|---|---|---|---|
| Planta común para minimapa, mapa táctico y despliegue | Alto | Media | HUD actual y coordenadas del núcleo | Medir coste de dibujar cada vista | F03 | Limitar el área del minimapa y evitar que el mapa completo se salga de la pantalla en escenarios rectangulares. | PROPUESTA |
| Estado de captura legible sin depender del color | Alto | Baja | Propietario y disputa de sectores | Bajo previsto | F03 | Añadir borde, trama y letra de objetivo. En el mapa grande se ve qué sector necesita ayuda y cuál es la orden actual. | PROPUESTA |
| Órdenes y señales con caducidad | Alto | Media | Órdenes de escuadra y conocimiento | Medir volumen de señales | F03–F04 | El jefe usa las órdenes actuales. Los jugadores pueden pedir ayuda o indicar un paso y reciben confirmación al ser atendidos. | PROPUESTA |
| Arsenal básico con respuesta audiovisual clara | Alto | Media | Cámara, animación y mezcla de audio | Medir efectos | F03 | Revisar las miras, confirmar recarga y cambio de arma, y comparar un fusil, un arma de Apoyo y una pistola candidata en las mismas posturas. | PROPUESTA |
| Vestimenta identificable por función | Alto | Media | Modelo y animación de soldado | Medir instancias y sombras | F03–F06 | Comparar siluetas a pie de calle. Usar bolsa, herramientas y munición para distinguir funciones con referencias históricas por bando. | PROPUESTA |
| Ingeniero, saco y barricada en anclajes previstos | Alto | Media | Barricadas y colisiones existentes | Medir actualización local | F08 | Previsualizar, validar el hueco y consumir suministros solo al construir. Apoyo conserva la reparación de la barricada actual. | PROPUESTA |
| Brecha con cobertura residual | Alto | Alta | Estados del muro, guardado y navegación | Medir en 32 contra 32 | F08 | Probar el mismo tramo intacto, con brecha y con defensas añadidas. El escombro visible puede conservar cobertura baja cuando la simulación también la representa. | PROPUESTA |
| Ruta de abastecimiento en camión | Medio | Media | Transporte F03-026 y construcción | Medir atascos | F07–F08 | Llevar una caja delimitada desde base a un punto de entrega. Medir cuántas entregas se convierten en defensas utilizadas. | PROPUESTA |
| Informe corto de la partida | Medio | Baja | Sucesos de captura, rotura y construcción | Bajo previsto | F04 | Mostrar tres momentos decisivos y la semilla. Distinguir ayudar, reparar y transportar a alguien de sumar bajas. | PROPUESTA |

## Primera prueba propuesta en el Pueblo

Una partida 32 contra 32 con **Norte, Plaza y Sur**. La calle central ofrece un recorrido directo. El patio y la casa abierta ofrecen un recorrido más protegido. La calle exterior deja un recorrido para el camión y un acceso a pie. El primer bloque prueba una sola plaza, una casa, un callejón y un punto de entrega. El resto del mapa aporta contexto.

1. Desplegar y, mirando el minimapa, orientarse hacia la Plaza. Abrir el mapa grande y comprobar que la orden, el nombre del sector y las calles coinciden.
2. Entrar por el patio. Abrir una brecha en el cierre existente y seguir a un bot que tome la nueva ruta. Comprobar cómo aparece la brecha en ambos mapas.
3. Llevar suministros y elegir entre sacos que protejan la salida o una barrera que cierre un paso. Seguir el desvío de un bot tras construir. Comprobar que queda otro acceso practicable al objetivo.
4. Guardar y cargar. Comprobar que mapa, colisiones y ruta siguen coincidiendo. Comparar equilibrio, atascos y frame time con el tramo intacto, abierto y reconstruido.

Tras afinar los básicos en Unity, el primer incremento recomendado es la cartografía compartida y una orden en el mapa grande. La construcción nueva y los suministros pueden aprovechar después esa misma lectura del terreno. El primer objetivo de la revisión es que una persona encuentre a su escuadra, lea la ruta disponible y sepa qué objetivo está disputado sin explicación previa.
