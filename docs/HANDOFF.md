# Relevo

> Lo actualiza el gestor. Si difiere de Git, prevalece Git.

- **Tarea / estado:** F02-010 Menos dudas con el mando adaptable · HECHA
- **Último agente:** Codex (pc)
- **Rama:** `task/F02-010-menos-dudas-con-el-mando-adaptable` · checkpoint anterior `a735193a552b`
- **Última sincronización conocida:** pendiente (no comprobado)
- **Objetivo:** Los cambios de acción subieron de 16,8 a 19,8 por bot y minuto en 32 contra 32. Localizar qué acciones alternan y reducirlo sin perder remontadas.
- **Resumen:** Reconciliación del cambio existente en 7f31672, sin cambios de IA. Windows Release, 32 contra 32, semillas 1 a 100: 100 resultados, 54–46, 17,11 cambios por bot y minuto y 84 % de acierto del líder a mitad, ambos dentro de los límites. Se encola F03-005 para corregir los fallos de presentación detectados en el registro local de Unity.
- **Motivo del resultado:** —
- **Pendiente:** —
- **Limitaciones:** —
- **Bloqueos:** ninguno

## Archivos modificados

- ninguno

## Comprobaciones reales

- `dotnet test tests/Frente.Core.Tests` → 0
- `{python} -m unittest discover -s tests/benchmarks` → 0

## Siguiente acción

Continuar con la siguiente tarea desbloqueada.

Siguiente tarea seleccionable: F03-005 · perfil NORMAL
