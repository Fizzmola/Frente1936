# Relevo

> Lo actualiza el gestor. Si difiere de Git, prevalece Git.

- **Tarea / estado:** F03-018 Interior de la casa en Unity · HECHA
- **Último agente:** sesión interactiva (remoto)
- **Rama:** `task/F03-018-interior-de-la-casa-en-unity` · checkpoint anterior `3dacdb7a28b1`
- **Última sincronización conocida:** pendiente (no comprobado)
- **Objetivo:** Dibujar la casa hueca: muros con grosor, suelo, vanos de puerta, techo que no tape la cámara en tercera persona y luz interior más tenue. Que lo que se ve coincida con la colisión del núcleo.
- **Resumen:** Casa hueca dibujada desde House.Walls() (planta exacta de la colisión), muros encalados 3,6 m con zócalo, dinteles y jambas, suelo de barro, mobiliario pegado a las paredes, tejado propio por casa que se oculta con la cámara o el jugador dentro; cámara limitada a 2,6 m dentro. Compilación Unity 0/0, 62/62 núcleo, 13/13 benchmark. Visual pendiente en Unity.
- **Motivo del resultado:** —
- **Pendiente:** —
- **Limitaciones:** —
- **Bloqueos:** ninguno

## Archivos modificados

- `docs/VALIDATION.md`
- `game/Assets/Scripts/BattlefieldView.cs`
- `game/Assets/Scripts/CameraRig.cs`

## Comprobaciones reales

- `dotnet test tests/Frente.Core.Tests` → 0
- `dotnet build tests/Unity.CompileCheck` → 0
- `{python} -m unittest discover -s tests/benchmarks` → 0

## Siguiente acción

Continuar con la siguiente tarea desbloqueada.

Siguiente tarea seleccionable: F03-019 · perfil CRITICO
