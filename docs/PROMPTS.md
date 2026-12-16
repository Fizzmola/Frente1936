# Prompts de Frente 1936

## Arranque (Claude Code, una vez)

Lee íntegramente CLAUDE.md y AGENTS.md. Eres el desarrollador principal de Frente 1936. Codex será desarrollador de relevo cuando se agote tu cuota y podrá continuar cualquier tarea. GitHub privado será nuestra única fuente de verdad compartida. Te autorizo a crear o reutilizar exclusivamente el repositorio privado Fizzmola/Frente1936 si tienes acceso a esa cuenta, y a subir los archivos del proyecto y checkpoints a sus ramas, sin publicar nada ni subir secretos o datos personales. Si no tienes acceso, prepara Git local y explica el bloqueo. No crees un segundo repositorio ni cambies la visibilidad.

Usa Sonnet como perfil NORMAL si está disponible. Empieza por F00-001 y continúa con F00-A01 a F00-A04, cada una con su checkpoint, para implementar y probar la automatización. No instales motores ni construyas mapas aún. Al terminar el gestor, muestra sus pruebas, los bloqueos y cómo iniciar START.bat. No lances un bucle autónomo real hasta que el usuario lo inicie. No uses APIs de pago.

## Continuación o relevo (Claude Code o Codex)

Continúa Frente 1936 desde el repositorio existente. Lee CLAUDE.md, AGENTS.md, docs/STATUS.md, docs/BACKLOG.json y docs/HANDOFF.md. Verifica Git local y remoto; recupera la rama y tarea activa, preservando los cambios del usuario y del otro agente. Si quedó incompleta, continúa esa misma tarea; si no, toma la siguiente desbloqueada. Usa el perfil de modelo recomendado. Implementa una microtarea, ejecuta pruebas, documenta resultados reales, actualiza HANDOFF y STATUS, guarda checkpoint y sincroniza la rama privada si está autorizado. Termina la ejecución individual al cerrar la microtarea o ante un bloqueo real; si te invocó el orquestador, devuelve el resultado estructurado para que este continúe. No amplíes alcance ni rehagas trabajo sin motivo.

## Pausa voluntaria antes de cambiar de agente

No empieces otra tarea. Guarda el estado recuperable de la actual, ejecuta las comprobaciones que procedan, registra qué queda pendiente, actualiza HANDOFF y STATUS, crea un checkpoint seguro y sincroniza la rama privada si tienes acceso. Indica rama, último commit comprobado y siguiente acción. No marques como HECHA una tarea incompleta.
