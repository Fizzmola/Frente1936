# Relevo

> Lo actualiza el gestor. Si difiere de Git, prevalece Git.

- **Tarea / estado:** F03-014 Sanitario jugable en Unity · HECHA
- **Último agente:** sesión interactiva (remoto)
- **Rama:** `task/F03-014-sanitario-jugable-en-unity` · checkpoint anterior `de8323e7c281`
- **Última sincronización conocida:** pendiente (no comprobado)
- **Objetivo:** Elegir Sanitario al desplegar, vendar a un compañero con la tecla de vendaje y verlo en la figura, el HUD y el sonido.
- **Resumen:** Sanitario jugable: indicación con la tecla real para vendar a un compañero, barra de 3 s con la clase del herido, cruces sobre heridos de la escuadra, avisos al vendar y al ser vendado; brazalete y bolsa de cura; postura agachada al atender; mosquetón (fusil corto) con disparo propio; sonido de venda generado. 52/52 del núcleo, compilación Unity, 13/13 de datos. Implementado por el subagente normal (Sonnet) y revisado. Visual y sonido pendientes en Unity: ruta en VALIDATION.md.
- **Motivo del resultado:** —
- **Pendiente:** —
- **Limitaciones:** —
- **Bloqueos:** ninguno

## Archivos modificados

- `docs/VALIDATION.md`
- `game/Assets/Scripts/BattleAudio.cs`
- `game/Assets/Scripts/BattlefieldView.cs`
- `game/Assets/Scripts/Gunsmith.cs`
- `game/Assets/Scripts/Hud.cs`

## Comprobaciones reales

- `dotnet test tests/Frente.Core.Tests` → 0
- `dotnet build tests/Unity.CompileCheck` → 0
- `{python} -m unittest discover -s tests/benchmarks` → 0

## Siguiente acción

Continuar con la siguiente tarea desbloqueada.

Siguiente tarea seleccionable: F03-015 · perfil CRITICO
