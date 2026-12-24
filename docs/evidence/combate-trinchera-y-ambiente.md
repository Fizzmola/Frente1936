# Combate cercano, alambradas y ambiente (24-12-2026)

Rama `task/mejoras-reutilizacion-externa`. Código propio: de los repositorios revisados se tomaron ideas, no código ni recursos.

## Qué hay de nuevo

| Bloque | Cambio | Cómo se prueba |
|---|---|---|
| Combate | Asomarse por una esquina: el cuerpo sigue a cubierto y solo se expone la cabeza | **Alt izq. + A / D** |
| Combate | Contener la respiración al apuntar quieto (5 s de aire; después cansa) | **Mayús** con la mira |
| Combate | Culatazo a menos de 2 m; por la espalda hace el doble | **J**, o disparar sin balas con el enemigo encima |
| Combate | Aturdimiento por explosión cercana: pitido, sonido apagado y peor puntería | Granada a menos de 8 m |
| Combate | Marcas de bala en muros altos (90, se reutilizan) | Partículas en Media o más |
| Trinchera | Alambradas que frenan y hacen ruido; las cortan el Ingeniero (4 s) y las explosiones | Pueblo de pruebas, Entrenamiento y Campo de pruebas |
| Trinchera | Las balas de fusil atraviesan madera con la mitad de daño | Vallas de madera |
| Trinchera | Las armas automáticas de apoyo se recalientan y hay que esperar | Ráfagas largas |
| Bots | Carga al silbato del mando si no ven enemigo; registro de casas; cortan alambradas | Conquista y Asalto |
| Gráficos | Niebla baja y rayos de sol en todos los mapas, con ajuste | Ajustes → «Niebla baja y rayos de sol» |
| Gráficos | Los pies se apoyan en las cuestas | Tercera persona en Arén |
| Interfaz | Bajo fuego, los bordes se oscurecen de forma gradual, no con un marco | Recibir fuego |

El guardado pasa a la versión 23; las anteriores siguen cargando. La orden de escenario `wire x y ancho alto` coloca una alambrada.

## Comprobado

- Pruebas del núcleo: **447 de 447**.
- Compilación y ejecución reales en Windows con Unity **6000.7.1f1** (el proyecto está fijado en 6000.3.23f1). Capturas revisadas de alambrada, asomo, marcas, recalentamiento, aturdimiento y pies en una cuesta de Arén.
- La prueba de bots expuestos en la calle usaba 2 semillas y dio 80,5 por mil con límite 80. Con 24 semillas la media es 78,4, y 77,3 sin carga ni alambradas: el efecto es de alrededor de 1 por mil. La prueba usa ahora 6 semillas; el límite no cambia, pero el margen es pequeño.
- Equilibrio en 30 semillas, victorias del bando 0 con carga y sin ella: Asalto 10 9/8, Ofensiva 14/13, Frente 14/17, Pueblo 19/21.
- Coste de niebla y rayos en el Pueblo, calidad Alta, 1280 × 720, Radeon 860M integrada, dos pasadas de 10 s: 9,88 ms de media frente a 9,64 ms sin ellos (unos 0,2 ms). Muestra corta.

Corregido de paso: disparar a menos de 2 m de un muro no dibujaba impacto ni polvo.

## Sin comprobar o sin hacer

- Nadie lo ha jugado con las manos ni ha oído los sonidos nuevos. Falta medirlo en el sobremesa.
- El culatazo en tercera persona reutiliza el gesto de lanzar; no hay animación propia. Los bots casi nunca llegan a golpear.
- La sombra de contacto de los rincones ya existía; no se ha cambiado.
- Pendiente: artillería con corrección, bengalas, oleadas con construcción y refuerzos limitados al final. Vehículos y aviación, en su fase.

## Recursos libres añadidos (24-12-2026)

- Voces al recibir un tiro y al caer, explosión de mortero, motor del camión, golpes de metal al cortar alambre y pala. Caja abierta con latas para el Apoyo; caja, lata o radio sobre las pilas de los campamentos de Arén. [Autores y licencias](../ASSET_LICENSES.md).
- **Texturas recuperadas.** Las fichas `.meta` de 17 texturas antiguas (cal, adoquín, madera, teja, camión, carteles, humo) eran mínimas y Unity 6000.7.1f1 las importaba como cubo de reflejos: el juego usaba el color de reserva. Ahora llevan la ficha completa. Comprobado en capturas de Entrenamiento, Belchite, Arén, Pueblo y Vega. No se sabe si pasaba también en 6000.3.23f1.
- Rendimiento en Arén (1280 × 720, Alta, Radeon 860M, 10 s): 14,1 ms antes; 14,3 y 14,5 ms después. Diferencia pequeña y muestra corta.
- Los créditos del juego decían que no había recursos de terceros; ahora citan a los autores que lo exigen.
- Los sonidos cargan en el ejecutable, pero **nadie los ha escuchado en partida**: falta ajustar volúmenes.
