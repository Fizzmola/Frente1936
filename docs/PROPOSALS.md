# Propuestas

Solo lo `APROBADA` es requisito. Estados: `PROPUESTA`, `APROBADA`, `DESCARTADA`. Solo el usuario cambia el estado; hasta entonces no genera tareas. Las valoraciones son estimaciones de diseño, no mediciones.

## Funcionalidades

Ordenadas por fase recomendada.

| Idea | Valor | Complejidad | Depende de | Rendimiento | Fase | Comentario | Estado |
|---|---|---|---|---|---|---|---|
| Cambiar de soldado vivo | Alto | Baja | Controlador asignable | Nulo | F03 | Viene casi gratis con la arquitectura; parte de la primera batalla | APROBADA |
| Diagnóstico visual de la IA | Alto | Baja | Traza de decisiones | Solo al activarlo | F02–F03 | Sin ella no se puede mejorar la IA | APROBADA |
| Semillas reproducibles | Alto | Baja | Reloj y azar del núcleo | Nulo | F02 | Ya es requisito del núcleo | APROBADA |
| Presets de partidas | Medio | Baja | Configuración serializable | Nulo | F03 | Empezar con archivos, sin editor | APROBADA |
| Refuerzos configurables | Alto | Baja | Reglas modulares | Nulo | F03 | Pieza de Conquista | APROBADA |
| Partidas asimétricas | Alto | Baja | Refuerzos y reglas | Nulo | F04 | Necesaria para Asalto | PROPUESTA |
| Control de escuadras propias | Alto | Media | IA de escuadra y órdenes | Bajo | F04 | Junto a las órdenes contextuales | PROPUESTA |
| Informes posbatalla | Medio | Baja | Eventos | Bajo | F04 | Es la base del perfil | PROPUESTA |
| Estadísticas por unidad | Medio | Baja | Informes | Bajo | F04 | Subproducto del informe | PROPUESTA |
| Campo de entrenamiento | Medio | Baja | F03 | Bajo | F04 | Reutiliza el campo de pruebas | PROPUESTA |
| Guardado y carga de batallas | Medio | Media | Instantánea completa | Pausa al guardar | F10 | Preparar la instantánea; la interfaz después | PROPUESTA |
| Evolución temporal del frente | Medio | Media | Informes | Bajo | F10 | Visualización de datos ya guardados | PROPUESTA |
| Repeticiones | Medio | Alta | Eventos y semilla | Tamaño de archivo | F10 | Depende de cuánto se repita una batalla | PROPUESTA |
| Cámaras cinematográficas | Bajo | Media | Espectador | Bajo | F10 | Mejora de presentación | PROPUESTA |
| Editor de escenarios | Alto | Alta | Formato de mapa estable | Bajo en partida | F10 | Antes, archivos y editor del motor | PROPUESTA |
| Herramientas de administración | Medio | Media | Servidor | Nulo | F12 | Sin sentido sin red | PROPUESTA |
| Soporte para mods | Alto | Alta | Formatos versionados y validación | Variable | F11 | Solo datos al principio; sin código ajeno | PROPUESTA |

**Aprobadas el 2026-12-16:** cambiar de soldado, diagnóstico visual, presets y refuerzos. Las semillas ya eran requisito del núcleo. Las cinco tienen una primera versión.

## Referencias facilitadas por el usuario

Los juegos y sus ideas proceden del usuario; no se han verificado aquí. Se toman ideas, nunca código ni recursos.

| Juego | Idea de interés | Dónde encajaría |
|---|---|---|
| Easy Red 2 | Recreación histórica, combate combinado y editor | F06, F07 y F10 |
| Ravenfield | Batallas offline configurables | F03 |
| Enlisted | Escuadras y cambio instantáneo de soldado | F03–F04 |
| Hell Let Loose | Inmersión, roles y mando | F04 |
| BattleBit Remastered | Rendimiento, destrucción y comunicación | F08, F12 y F13 |
| Running with Rifles | Batallas autónomas | F02 |
| Angels Fall First | Mismos escenarios offline y en red con bots | Arquitectura |
| Arma Reforger | Director y editor en directo | F12, a evaluar |
| Foxhole | Logística y cooperación | F08 |
| Battlefield 1 e Isonzo | Ofensivas y operaciones por fases | F04 (Asalto) y F06 |
| Tannenberg | Control territorial dinámico | Tras F05 |
| Squad 44 | Organización de escuadras | F04 |
| Battle Cry of Freedom | Escala histórica | F13 |
| Total Conflict: Resistance | Alternar soldado y comandante | Tras F04 |

## Investigación de Codex

Pendiente de recibir. Sus informes irán a `docs/research/`; sus ideas se revisarán y se añadirán a estas tablas.
