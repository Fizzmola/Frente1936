# Prompts de Frente 1936

El prompt de arranque ya se ejecutó; está en el primer commit.

## Continuación o relevo (Claude Code o Codex)

Continúa Frente 1936 desde el repositorio existente. Lee CLAUDE.md y sigue `.claude/skills/relevo/SKILL.md`; de docs/BACKLOG.json lee solo tu tarea. Verifica Git local y remoto; recupera la rama y tarea activa, preservando los cambios del usuario y del otro agente. Si quedó incompleta, continúa esa misma tarea; si no, toma la siguiente desbloqueada. Usa el perfil de modelo recomendado. Implementa una microtarea, ejecuta pruebas, documenta resultados reales, actualiza HANDOFF y STATUS, guarda checkpoint y sincroniza la rama remota si está autorizado. Termina la ejecución individual al cerrar la microtarea o ante un bloqueo real; si te invocó el orquestador, devuelve el resultado estructurado para que este continúe. No amplíes alcance ni rehagas trabajo sin motivo.

## Pausa voluntaria antes de cambiar de agente

No empieces otra tarea. Guarda el estado recuperable de la actual, ejecuta las comprobaciones que procedan, registra qué queda pendiente, actualiza HANDOFF y STATUS, crea un checkpoint seguro y sincroniza la rama remota si tienes acceso. Indica rama, último commit comprobado y siguiente acción. No marques como HECHA una tarea incompleta.
