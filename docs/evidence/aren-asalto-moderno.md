# Arén: asalto moderno (24-12-2026)

Rama `task/aren-asalto-moderno`. CANDIDATA para jugar. Solo cambia Arén 1936 (Conquista y Ofensiva); las reglas nuevas están apagadas en los demás mapas salvo que su escenario las pida.

## Qué hay

| Bloque | Contenido |
|---|---|
| Movimiento | Inercia, deslizarse corriendo, trepar tapias, inclinación |
| Vehículos | Autoametralladora con conductor y torreta, daños y reparación; camión oliva |
| Reaparición | Puesto del Ingeniero (K), con existencias y destruible; cambio rápido de soldado al caer |
| Ofensiva | Siete fases, de la carretera al castillo |
| Bots | Avance por parejas, salida escalonada, vistazos, blindado y puestos propios |
| Hora y tiempo | Tarde, niebla, lluvia, amanecer y noche. Cambian también lo lejos que ven los bots (100, 60, 78, 92 y 50 %) |
| Apoyos del oficial | Mortero, humo, pasada de avión y bengala (L elige, O pide), con espera por bando. Los oficiales bot también los piden, solo con lo que saben |
| Ambiente | Campana al tomar la iglesia, voces escritas de compañeros, puntos por ayudar (no desbloquean nada) |
| Destrozos | Embudos, desconchones y cascotes de los proyectiles. Son visuales: no abren paso ni cambian la cobertura |
| Pueblo | Barricadas en seis callejones, más contraventanas verde agua y fachadas ocres, revoco sin grietas repetidas |

Órdenes de escenario nuevas: `apoyos` y `tiempo 0-4`. Guardado versión 24; las anteriores siguen cargando.

## Comprobado

- Núcleo: 464 pruebas bien, 0 mal.
- Unity 6000.7.1f1 (copia; el proyecto sigue fijado en 6000.3.23f1): compila sin errores. Capturas sin excepciones de noche, lluvia, plazas, castillo, barricadas, avión, bombas, humo y bengala.
- Equilibrio, cinco batallas de bots por modo: Conquista 2 republicanos / 3 nacionales; Ofensiva 3 defensa / 2 ataque. Muestra pequeña.
- Rendimiento a 1920 x 1080, calidad Alta, 40 s, misma semilla: 41,9 ms de media frente a 39,7 ms de la versión anterior. Limita la gráfica. **Medida con otra partida abierta en el mismo equipo**, así que solo vale la diferencia, no los FPS absolutos.

## Sin comprobar

- Nadie lo ha jugado con ratón y teclado ni ha oído los sonidos nuevos (campana, lluvia, avión, deslizarse).
- La niebla y el amanecer no se han revisado en captura con la versión final.
- El generador `tools/escenario_aren_real.py` se ha actualizado, pero no ejecutado (falta numpy en el equipo).

## No hecho

Moto con sidecar, mulas de munición, repetición final, elección de escuadras distintas, orden de cubrir una casa, reparto de casas al asaltar y derrumbe de casas y tejados que cambie la partida.

## Certeza histórica

La autoametralladora, el avión, las barricadas, la campana a rebato y el despliegue son **inventados por jugabilidad**, con aspecto plausible de la época. Los modelos y sonidos nuevos son propios, generados por código. Las fotografías actuales de Arén solo se han mirado como referencia: no están en el repositorio ni se usan como textura. No se encontraron fotos de los años treinta identificadas con seguridad.
