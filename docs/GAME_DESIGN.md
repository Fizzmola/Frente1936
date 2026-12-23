# Diseño del juego

Estado: aprobado por el usuario el 2026-12-16, salvo lo marcado como pendiente. Las ideas pendientes están en [PROPOSALS.md](PROPOSALS.md).

Las [prioridades vigentes de producto](PRODUCT_PRIORITIES.md) orientan la siguiente etapa de la batalla jugable y recogen las ideas aún por evaluar.

Orden aprobado: motor → simulación autónoma → escuadras → control del jugador → Conquista → Asalto → batalla jugable → Belchite.

## 1. Primera batalla jugable

Es el objetivo inmediato (F03). Está terminada cuando:

- Se juega **Conquista, 32 contra 32**, en un campo de pruebas abstracto con tres sectores y cobertura.
- El jugador elige bando, entra en primera o tercera persona y puede ocupar a un soldado controlado por la IA.
- Sin jugador, la misma batalla termina con un resultado válido.
- Hay menú, reinicio, HUD mínimo y build de Windows.
- No requiere conexión.

Quedan fuera: Belchite, vehículos, sanidad, logística, destrucción, progresión y red.

Camino: núcleo sin gráficos 10 contra 10 → 32 contra 32 sin gráficos → representación en el motor → jugador.

## 2. Escala

La tabla de escalas está en CLAUDE.md, sección 0. El selector del juego solo ofrece como estable una escala medida en ese ordenador; las demás se muestran como experimentales.

## 3. Inteligencia artificial

Se juzga por lo que se ve jugar. Cada nivel se construye sobre el anterior y debe superar sus escenarios de prueba.

| Nivel | Comportamiento visible | Fase |
|---|---|---|
| 1. Individuo | Percibe, recuerda, se mueve, busca cobertura y actúa contra lo que ha percibido | F02 |
| 2. Objetivos | Ataca, defiende y reacciona cuando un sector cambia de manos | F02 |
| 3. Escuadra | Se mueve agrupada, reparte funciones, comparte información y sustituye al mando caído | F02–F04 |
| 4. Mando | Reparte escuadras entre objetivos, reserva fuerzas y cambia de plan cuando no funciona | F04 |
| 5. Órdenes del jugador | Interpreta «ahí» según el contexto: ir, defender, cubrirse. Confirma o explica por qué no puede | F04 |
| 6. Carácter | Moral, fatiga, experiencia y personalidad alteran las decisiones, sin volverlas aleatorias | F04 |
| 7. Especialidades | Funciones, atención a heridos y suministros | F04 y F08 |
| 8. Vehículos | Ocupa puestos y coopera como tripulación | F07 |

Reglas:

- **Sin omnisciencia.** Un bot solo usa lo que ha visto, oído o recibido de los suyos, y esa información envejece.
- **La dificultad no hace trampas.** Cambia reacción, coordinación y precisión, nunca la información disponible.
- **Se puede explicar.** Cada decisión guarda su motivo para el diagnóstico visual.
- **Ver lleva tiempo.** A un enemigo lejano, agachado o de lado se le detecta poco a poco; oír pasos o disparos pone alerta y hace mirar, sin dar la posición exacta. Quien descubre a alguien avisa a los suyos.
- **Los caídos cuentan.** El sanitario bot reanima y, si hace falta, arrastra al herido a cubierto. El jugador arrastra manteniendo la tecla de usar.
- **Recuperar lo perdido.** El mando contraataca un sector recién perdido solo con ventaja, y al tomar un sector la escuadra lo registra.
- Son algoritmos de videojuego locales. No hay modelos de lenguaje.

## 4. Modos

Un modo combina piezas reutilizables: objetivos, propiedad de sectores, refuerzos, tiempo, fases y condición de victoria.

| Modo | Combinación | Momento |
|---|---|---|
| Conquista | Sectores simultáneos, refuerzos y puntuación | F02–F03 |
| Ofensiva | Sectores por fases, atacante y defensor | Hecho en el núcleo |
| Asalto | Ofensiva de una fase | Hecho en el núcleo |
| Entrenamiento | Objetivos de práctica, sin derrota | Tras F03 |
| Escaramuza, desgaste, última resistencia, ataque y defensa | Variaciones de las mismas piezas | Evaluar tras Asalto |
| Sandbox y espectador | Configuración abierta y cámara | F10; cámara mínima en F03 |
| Frente dinámico | Sectores conectados que mueven la línea | Evaluar tras F05 |
| Batallas y operaciones históricas | Asalto por fases con contexto documentado | Desde F06 |
| Comandante | Las órdenes del nivel 4 desde una vista táctica | Tras F04 |
| Director en tiempo real | Un humano modifica la batalla en curso | Evaluar en F12 |

La campaña estratégica nacional sigue excluida.

## 5. Perfil y progresión

Local al principio (F04). Podrá vincularse al servidor doméstico (F12).

- **Identidad:** nombre, experiencia, nivel y rango del perfil.
- **Especialidades:** experiencia por función y por vehículo.
- **Historial:** batallas, victorias, derrotas, tiempo, objetivos, asistencias y estadísticas.
- **Reconocimiento:** medallas, condecoraciones y cooperación. Se valora ayudar y cumplir objetivos tanto como las bajas.
- **Personalización:** aspectos coherentes con unidad y fecha.
- **Clasificaciones:** privadas, entre amigos.

Reglas: nada bloquea armas ni vehículos ni da ventaja. El **rango del perfil** refleja experiencia; el **rango militar** es el puesto en una partida y no depende del anterior. Sin micropagos ni pases.

Pendiente de decidir: si las partidas sandbox con reglas alteradas dan experiencia. Recomendación: guardarlas en el historial, sin experiencia.

## 6. Escenarios

Campo de pruebas abstracto y, después, Belchite. Las reglas históricas y de licencias están en CLAUDE.md, sección 2.
