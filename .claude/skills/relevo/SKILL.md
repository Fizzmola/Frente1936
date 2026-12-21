---
name: relevo
description: Receta para empezar, retomar, pausar, delegar o cerrar una tarea de Frente 1936 en una sesión interactiva, y para escribir HANDOFF. No se usa si la sesión la lanzó el gestor.
---
# Relevo de una tarea

Las reglas están en `CLAUDE.md`, secciones 6.4 a 6.8. Aquí solo está el procedimiento.

**Si te lanzó el gestor** (`FRENTE_ORQUESTADOR_HIJO` definida o el encargo dice «Ejecuta SOLO la microtarea»), no sigas esta receta: no hagas commit, push ni cambios de rama, no llames al gestor y devuelve el resultado estructurado.

En el PC Windows usa `py -3`; en la nube, `python3`. Los ejemplos usan `py -3`.

## Empezar o retomar

1. `git status --short --branch`, `git log -1 --format=%H`, `git worktree list`. Hay varias copias: comprueba en cuál estás.
2. Lee la entrada superior de `docs/HANDOFF.md` y la cabecera de `docs/STATUS.md`. Si difieren de Git, prevalece Git.
3. No leas `docs/BACKLOG.json` entero (más de 250 KB): busca el ID de la tarea.
4. Según el origen del encargo:
   - **Tarea de la cola:** `py -3 tools/orchestrator/gestor.py siguiente` y luego `py -3 tools/orchestrator/gestor.py empezar ID`. Crea o retoma la rama, marca EN CURSO y la sube. Si no puede subirla, otra sesión se adelantó: vuelve a `siguiente`.
   - **Encargo directo del usuario fuera de la cola** (por ejemplo `P0-NN`): no uses `empezar` ni `cerrar` ni lo añadas a la cola. Trabaja en una rama propia y, si la copia tiene cambios ajenos, en un worktree aparte desde `origin/develop`.
5. Si hay cambios que no reconoces, consérvalos. Nada de pull, reset o checkout que los sobrescriba.

## Trabajar

Un incremento pequeño, su prueba, revisión del diff. En una tarea de la cola, commit y `git push` de la rama tras cada paso verificable. En un encargo directo, commit y push solo si el usuario los pide.

## Delegar una pieza

- Subagentes `ligero`, `normal` y `critico` de `.claude/agents/`.
- `py -3 tools/orchestrator/gestor.py delegar PERFIL "encargo"` (o `@archivo`). Usa los modelos verificados por `SETUP.bat` y pasa a Codex si Claude no tiene cuota. `--proveedor codex` lo fuerza; `--solo-lectura` sirve para revisar. No toca la cola ni Git: revisa tú el diff.

## Pausar

No empieces otra tarea. Ejecuta las pruebas que procedan, anota lo pendiente, guarda un checkpoint según «Trabajar» e indica rama, último commit comprobado y siguiente acción. No marques HECHA una tarea incompleta.

## Cerrar

- **Tarea de la cola:** `py -3 tools/orchestrator/gestor.py cerrar ID --resumen "..."`. Ejecuta las pruebas, actualiza cola, HANDOFF y STATUS, integra en `develop` y sube.
- **Encargo directo:** entrega el informe con los campos de abajo. No integres en `develop` sin permiso.
- `main` la avanza el usuario con `INTEGRATE.bat`.

Contenido mínimo de HANDOFF, que se actualiza y no acumula historiales:

```text
Tarea actual / estado / agente activo:
Rama activa y último checkpoint conocido (SHA verificable si procede):
Estado de sincronización remoto (comprobado / pendiente):
Objetivo y aceptación pendiente:
Archivos modificados y motivo:
Comandos ejecutados y resultados reales:
Fallos, limitaciones y cambios no verificados:
Siguiente acción exacta y perfil recomendado:
```

El SHA del commit que contiene HANDOFF no se conoce antes de crearlo: registra el checkpoint anterior. No hagas commits solo para corregirlo.
