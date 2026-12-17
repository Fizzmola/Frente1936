# Relevo

> Lo actualiza el gestor. Si difiere de Git, prevalece Git.

- **Tarea / estado:** F03-027 Cal y adoquines CC0 en el Belchite provisional · HECHA
- **Último agente:** Codex (pc)
- **Rama:** `task/F03-027-cal-y-adoquines-cc0-en-el-belchite-provi` · checkpoint anterior `3044c74b557f`
- **Última sincronización conocida:** pendiente (no comprobado)
- **Objetivo:** Importar dos texturas de color de Poly Haven a 1K verificadas y usarlas en la Plaza, la iglesia y las fachadas de las casas abiertas del Belchite provisional. Reusar las mallas estáticas y sus UV en metros. Registrar licencias y rutas de prueba.
- **Resumen:** Dos mapas de color CC0 originales a 1024 x 1024 de Poly Haven: cal con piedra vista en nave y fachadas, y adoquines en el disco de la Plaza. MD5 de catálogo y SHA-256 verificados. Reutiliza UV en metros y materiales estáticos. No toca escenarios ni el núcleo. CompileCheck 0/0. Pendiente revisar presentación en Unity con F6/F7. Camión F03-022 permanece en su checkpoint.
- **Motivo del resultado:** —
- **Pendiente:** —
- **Limitaciones:** —
- **Bloqueos:** ninguno

## Archivos modificados

- `docs/ASSET_LICENSES.md`
- `docs/BELCHITE.md`
- `docs/VALIDATION.md`
- `game/Assets/Resources/Belchite/PolyHavenCobbles.jpg`
- `game/Assets/Resources/Belchite/PolyHavenCobbles.jpg.meta`
- `game/Assets/Resources/Belchite/PolyHavenPlaster.jpg`
- `game/Assets/Resources/Belchite/PolyHavenPlaster.jpg.meta`
- `game/Assets/Scripts/BattlefieldView.cs`

## Comprobaciones reales

- `dotnet test tests/Frente.Core.Tests` → 0
- `dotnet build tests/Unity.CompileCheck` → 0
- `{python} -m unittest discover -s tests/benchmarks` → 0

## Siguiente acción

Continuar con la siguiente tarea desbloqueada.

Siguiente tarea seleccionable: F03-022 · perfil CRITICO
