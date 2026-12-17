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

Recibida el 2026-12-16 y cruzada con el plan en [research/README.md](research/README.md).

## Reaparecer en sectores propios no disputados

`PROPUESTA` (17-12-2026). Redactada en la nube mientras F01-001 espera la prueba en Unity. Se implementa y se mide sin Unity: núcleo, `Frente.Headless` y las semillas de AI_BASELINE.

**Problema jugable.** Hoy todos reaparecen en la base de su bando (`Simulation.Spawn`). Al morir, el jugador camina todo el mapa para volver a la batalla. Ganar sectores solo da puntos y quita refuerzos al rival; no cambia por dónde se combate.

**Propuesta.** Al reaparecer, el humano y los bots pueden aparecer en un sector propio que no esté disputado: sin enemigos vivos dentro de su radio más un margen configurable, por defecto 25 m. Si no hay ninguno, aparecen en la base. Los bots eligen el sector propio más cercano al objetivo de su escuadra; el jugador lo elige en la pantalla de despliegue, con la base como opción por defecto.

- **Igual para los dos bandos.** La condición sale de la regla de partida, no del conocimiento de un bot, igual que la captura de sectores. Ningún bot recibe información nueva: el sector propio solo indica dónde aparece.
- **Configurable.** Nueva opción de partida, `reaparicion_en_sectores`, desactivada por defecto hasta medirla. Va en los presets y en la instantánea de partida.
- **Fuera de alcance.** Puntos de reunión de escuadra, vehículos, interfaz de mapa definitiva y cambios en la IA de mando.

**Riesgo principal: bola de nieve.** Quien tiene más sectores aparece más cerca del frente. Por eso se mide antes de activarla.

**Medición en la nube** (mismas semillas, con la opción desactivada y activada):

| Medida | Lote | Criterio para aceptarla |
|---|---|---|
| Segundos desde la reaparición hasta llegar a un sector disputado o entrar en contacto | front_32 y conquest_32, semillas 1–100 | Baja de forma clara; es la mejora jugable |
| Líder a mitad | front_32, 1–400 | No sube más de 3 puntos (hoy 77 %) |
| Victorias por bando | front_32, conquest_32 y village_32 | Siguen entre 45 y 55 % |
| Cambios de sector por partida | front_32 y conquest_32 | No bajan |
| Atasco | village_32, 61–260 | No sube más de 0,2 puntos (hoy 3,4 %) |
| Auditoría de omnisciencia y pruebas del núcleo | — | En verde |

Si no cumple el criterio de líder a mitad, se prueba una sola variante: solo se puede aparecer en sectores que se tienen desde hace al menos 60 s. Si tampoco cumple, la propuesta se descarta y los resultados quedan en AI_BASELINE.

**Microtareas, si se aprueba** (todas en la nube):

1. **Opción y regla** (NORMAL). Regla de reaparición, opción en configuración, presets e instantánea. Pruebas: simetría entre bandos, sector disputado rechazado, caída a la base y una partida cargada que continúa igual.
2. **Métrica** (LIGERO). Tiempo de vuelta al combate en `Frente.Headless` y línea base con la opción desactivada.
3. **Medición y decisión** (CRITICO). Lotes de la tabla, AI_BASELINE y, si procede, la variante de 60 s.
4. **Despliegue del jugador** (NORMAL, revisión en Unity). Elegir sector en el HUD de despliegue. El código y la compilación contra las firmas se hacen en la nube; el aspecto queda para la próxima prueba en el PC.
