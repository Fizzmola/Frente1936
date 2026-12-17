# Relevo

> Lo actualiza el gestor. Si difiere de Git, prevalece Git.

- **Tarea / estado:** F03-020 Barricada en Unity: rotura, polvo y sonido · HECHA
- **Último agente:** sesión interactiva (remoto)
- **Rama:** `task/F03-020-barricada-en-unity-rotura-polvo-y-sonido` · checkpoint anterior `9c970d537150`
- **Última sincronización conocida:** pendiente (no comprobado)
- **Objetivo:** Barricada procedimental (vigas, sacos, carro, puerta) que se rompe con polvo, sonido y escombros planos que no bloquean, y estado visual coherente con la colisión.
- **Resumen:** Barricada procedimental propia (sacos, postes, vigas, puerta, rueda) dentro de su caja; estados entera/dañada (3 niveles)/rota con escombros planos/rehecha derivados de Broken y Health cada frame; impacto, rotura y reconstrucción con polvo, astillas, sacudida y sonidos por código; minimapa en naranja. Unity 0/0, 68/68 núcleo, 13/13 benchmark. Visual y sonido pendientes en Unity.
- **Motivo del resultado:** —
- **Pendiente:** —
- **Limitaciones:** —
- **Bloqueos:** ninguno

## Archivos modificados

- `docs/VALIDATION.md`
- `game/Assets/Scripts/BattleAudio.cs`
- `game/Assets/Scripts/BattlefieldView.cs`
- `game/Assets/Scripts/CameraRig.cs`
- `game/Assets/Scripts/Hud.cs`

## Comprobaciones reales

- `dotnet test tests/Frente.Core.Tests` → 0
- `dotnet build tests/Unity.CompileCheck` → 0
- `{python} -m unittest discover -s tests/benchmarks` → 0

## Siguiente acción

Continuar con la siguiente tarea desbloqueada.

Siguiente tarea seleccionable: F03-021 · perfil COMPLEJO
