# Frente 1936 · Informe ejecutivo de investigación

16 de diciembre de 2026 · Diseño para revisión de producto y Claude Code

## Decisión propuesta

**Construir primero una batalla que funcione sin el jugador.** Empezar con 20 combatientes totales en un campo de pruebas y apuntar a 32 vs 32 para la primera versión, siempre que el mapa urbano, la IA y el rendimiento lo sostengan. Probar 100 como siguiente escalón. Llevar 200, 500 y 1.000 a una pista experimental. El documento de arranque todavía menciona 1.000 en varias puertas de desarrollo. La decisión de producto más reciente convierte 500 vs 500 en un experimento opcional.

**Primera versión jugable.** Belchite de 1937, un recorte urbano reconocible, República y sublevados jugables, FPS/TPS, Conquista, Ofensiva con dos fases y Asalto como su preset corto. Bots en ambos equipos, cambio entre miembros de escuadra, órdenes con confirmación, cámara de espectador, presets y perfil local. Windows y partida completamente offline. La aviación, los blindados, el terreno modificable y la red doméstica tienen un lugar posterior en el plan.

## Qué respalda esta decisión

| Hallazgo | Decisión que informa |
|---|---|
| Running with Rifles deja que el jugador sea un soldado dentro de una batalla en marcha. Ravenfield convierte la partida con IA en un sandbox. | Tratar al jugador como un controlador más y ejecutar pruebas sin intervención humana. [Running with Rifles](https://store.steampowered.com/app/270150/RUNNING_WITH_RIFLES/) · [Ravenfield](https://store.steampowered.com/app/636480/Ravenfield/) |
| Enlisted permite tomar el control de otros soldados vivos. Angels Fall First lleva escenarios por objetivos al juego offline y online. | Reutilizar entidades y reglas, con una transición de control coherente y verificable. [Enlisted](https://enlisted.net/en/about/squads/) · [Angels Fall First](https://store.steampowered.com/app/367270/) |
| Battlefield 1 articula fases. Tannenberg hace legible la elección de sectores conectados. | Construir primero fases asimétricas dentro de un solo mapa y posponer encadenar escenarios. [EA Operations](https://www.ea.com/games/battlefield/news/battlefield-1-operations-mode) · [Tannenberg](https://store.steampowered.com/app/633460/) |
| Bannerlord publica un benchmark guionizado hasta 1.000 agentes. Battle Cry of Freedom anuncia 800 bots para un modo concreto y BattleBit anuncia hasta 254 jugadores. | Medir cuadro, CPU, GPU, decisiones, ciclos de navegación y funcionamiento de partida por separado. Ninguna cifra externa permite saber directamente qué mueve el PC en Belchite. [TaleWorlds](https://www.mynewsdesk.com/uk/bastion-uk/pressreleases/taleworlds-entertainment-announce-mount-and-blade-ii-bannerlord-benchmark-tool-3141932) · [Battle Cry of Freedom](https://store.steampowered.com/app/1358710/Battle_Cry_of_Freedom/) · [BattleBit](https://store.steampowered.com/app/671860/BattleBit_Remastered/) |
| Se han localizado cartografía IGN de 1927, documentación PARES y fotografías del Archivo Coyne. La cobertura del fotoplano histórico exacto y determinados derechos siguen abiertos. | Modelar por capas y documentar evidencia A/B/C. Usar ruinas y fotografías posteriores para contraste con cronología explícita. [Cartoteca](https://www.ign.es/web/catalogo-cartoteca/resources/html/036695.html) · [PARES](https://pares.cultura.gob.es/ParesBusquedas20/catalogo/description/6583555) · [DARA](https://dara.aragon.es/opac/app/item/arfo?i=367145) |

## Petición al primer informe de Claude

1. Estado comprobado de F00, acceso al repositorio y decisiones registradas del motor. Indicar modelo de CPU y datos de benchmark existentes.
2. Qué se puede ejecutar hoy sin red y cómo se verifica que Conquista completa partidas sin humanos. Proponer seguimiento por semillas y registrar causas de final.
3. Qué tareas son necesarias para transferencia de escuadra, Ofensiva/Asalto y Belchite. Mantener esas tareas dentro de la primera versión y los 1.000 agentes fuera de sus puertas de aceptación.
4. Dejar constancia de lo que cambió respecto al documento anterior y proponer incorporación tras revisión. Para multijugador futuro, conservar autoridad y contratos de estado desde el principio.

## Índice

| Documento | Contenido |
|---|---|
| [COMPETITOR_ANALYSIS.md](COMPETITOR_ANALYSIS.md) | 25 referencias y cuatro tipos de evidencia, con limitaciones y adaptaciones concretas. |
| [FEATURE_MATRIX.md](FEATURE_MATRIX.md) | Comparación de juegos y prioridades por valor, coste, dependencias y fase. |
| [AI_RESEARCH.md](AI_RESEARCH.md) | Diseño local por capas, percepción, navegación, diagnóstico e invariantes de bots. |
| [GAME_MODES.md](GAME_MODES.md) | Reglas, victoria, refuerzos, duración y compatibilidad por modo. |
| [PLAYER_PROGRESSION.md](PLAYER_PROGRESSION.md) | Perfil, especializaciones, historial, cuentas y consistencia. |
| [SELF_HOSTED_MULTIPLAYER.md](SELF_HOSTED_MULTIPLAYER.md) | Offline, LAN, dedicado, acceso privado y presupuesto de red. |
| [HISTORICAL_RESOURCES.md](HISTORICAL_RESOURCES.md) | Fuentes, procedencia, licencias y reconstrucción de Belchite. |
| [PERFORMANCE_RESEARCH.md](PERFORMANCE_RESEARCH.md) | Comparación de motores, referencias cuantitativas y protocolo de prueba. |
| [FEATURE_PROPOSALS.md](FEATURE_PROPOSALS.md) | Catálogo P0–P3, primera versión y 24 microtareas provisionales. |

El alcance fue documental. Se revisaron fichas, manuales, parches, fuentes históricas, discusiones comunitarias, referencias audiovisuales y código abierto público. No se midió el hardware del usuario ni se implementaron funciones. GitHub devolvió 404 tanto por el conector como en el navegador. La entrega conserva los diez Markdown independientes para que puedan revisarse e incorporarse posteriormente a la rama prevista `research/game-design`.
