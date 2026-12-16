# Relevo

> Lo actualiza el gestor. Si difiere de Git, prevalece Git.

- **Tarea / estado:** F02-011 Órdenes del jugador a su escuadra · HECHA
- **Último agente:** claude (sesión remota)
- **Rama:** `task/F02-011-ordenes` · checkpoint anterior `f4c36639b2c4`
- **Última sincronización conocida:** GitHub, desde la sesión remota
- **Objetivo:** Quien lleva al jefe puede ordenar atacar, defender o reunirse. La escuadra obedece o explica por qué no puede (GAME_DESIGN.md, nivel 5).
- **Resumen:** El jefe ordena ir a un sector, reunirse o volver al plan. La orden dura 90 s, se guarda con la batalla y se explica si no se puede.
- **Motivo del resultado:** —
- **Pendiente:** —
- **Limitaciones:** Los controles no se han probado en Unity.
- **Bloqueos:** ninguno

## Archivos modificados

- ninguno

## Comprobaciones reales

- `dotnet test en GitHub Actions, Linux y Windows` → 0

## Siguiente acción

Lo primero es que el usuario abra game/ en Unity 6.3 y corregir lo que falle (F01-001). Sin Unity: F02-010.

Siguiente tarea seleccionable: F02-010 · perfil CRITICO
