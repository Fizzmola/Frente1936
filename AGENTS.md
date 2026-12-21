# Frente 1936 — entrada de Codex

Lee `CLAUDE.md` completo: es la guía maestra común y vinculante de este proyecto. Claude Code es desarrollador principal; Codex es desarrollador de relevo con las mismas capacidades y criterios de aceptación. No limitarse a revisar.

Antes de editar, sigue «Cómo abordar una tarea corta» de `CLAUDE.md`: entrada superior de `docs/HANDOFF.md`, cabecera de `docs/STATUS.md`, la tarea por su ID en `docs/BACKLOG.json` y ADR relevantes; verifica Git local y remoto. Continúa la rama y microtarea activa, preservando cambios del usuario. Un solo escritor a la vez. La rama de integración es `develop`; `main` solo la avanza el usuario con `INTEGRATE.bat`.

Prioridad del producto: primera batalla jugable e IA convincente antes que número de combatientes. Lee en `docs/GAME_DESIGN.md` y `docs/TECHNICAL_DESIGN.md` solo lo que necesite la tarea.

Aplica el perfil de modelo indicado por la tarea (NORMAL por defecto, esfuerzo medio si disponible). No uses APIs de pago ni cambies modelos sin soporte del cliente. Implementa, prueba, registra evidencia, actualiza el handoff y crea un checkpoint; sube al remoto si está autorizado. No finjas pruebas ni sincronización. Termina el proceso hijo al cerrar la microtarea; el orquestador iniciará la siguiente automáticamente si está en modo activo y no hay bloqueos. No implementar campaña estratégica.

En una sesión interactiva (no lanzada por el gestor) sigue `.claude/skills/relevo/SKILL.md`; para probar e informar, `.claude/skills/playtest/SKILL.md`. Léelas como archivos. Si te lanza el gestor, no uses la de relevo: él hace los commits.

Si trabajas en remoto sin acceso al PC, no declares haber medido su GPU ni ejecutado allí el juego. Deja instrucciones reproducibles para la prueba local.

## Investigación de otros juegos

Si se te encarga, escribe las conclusiones en `docs/research/` con fuente y fecha, sin copiar código ni recursos. Incluye una tabla con las columnas de `docs/PROPOSALS.md` y estado `PROPUESTA`. No edites `PROPOSALS.md` ni `GAME_DESIGN.md`: se actualizan cuando el usuario aprueba. Hasta entonces una idea no genera tareas.
