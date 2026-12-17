# Build de Windows

> Unity no se ejecuta de forma automática por las condiciones de su licencia gratuita ([ADR 0005](decisions/0005-unity-en-ci.md)). La build la lanza el usuario desde el editor.

## Requisitos

- Unity **6000.3.23f1** (6.3 LTS), instalado con Unity Hub. Sin módulos adicionales: el soporte de Windows con Mono va incluido. Enlace directo de instalación: `unityhub://6000.3.23f1/09d2ecc7fb28`.
- Licencia Unity Personal activa en Unity Hub.

## Pasos

1. Abrir `game/` con Unity 6000.3.23f1 (Unity Hub → Projects → Add → Add project from disk).
2. Esperar a que termine la importación. La consola no debe mostrar errores.
3. Menú **Frente 1936 → Compilar para Windows**.
4. El ejecutable `build/windows/Frente1936.exe` se genera en la raíz del repositorio. El menú muestra la versión del proyecto, 0.3.0 para esta candidata. La carpeta `build/` queda fuera de Git.

`BuildTool.BuildWindows` crea `Assets/Scenes/Main.unity` vacía si no existe: el juego se monta solo al cargar cualquier escena (`GameSession`, `RuntimeInitializeOnLoadMethod`). Usa Mono; IL2CPP se comparará cuando haya medidas.

## Comprobar

- Abrir `Frente1936.exe`: debe salir el menú y poder jugarse una partida sin conexión.
- Registro del juego: `%USERPROFILE%\AppData\LocalLow\Frente 1936\Frente 1936\Player.log`.
- Rendimiento: `BENCHMARK.bat` (ver [PERFORMANCE.md](PERFORMANCE.md)) o directamente
  `Frente1936.exe -benchmark conquest_32 -seconds 60 -output resultado.csv`.

## Registro del editor para diagnosticar

Para que un agente lea los errores, abrir el editor con `-logFile game/Logs/Editor-frente.log` o usar el registro estándar `%LOCALAPPDATA%\Unity\Editor\Editor.log`.
