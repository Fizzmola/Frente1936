# F03-038 · Disparos grabados del resto del arsenal

Fecha: 18-12-2026. Rama: `task/F03-038-sonido-resto-armas`, desde F03-037 (`9507b61`). Coste añadido: **0 €**. Misma biblioteca CC0 y mismo importador que [F03-037](f03-037-sonido-armas.md).

## Qué suena con cada clase

| Clase | Arma en juego | Grabación (aproximación) |
|---|---|---|
| Fusilero, Francotirador | Mauser, Mosin, fusil con visor | Mosin Nagant *(F03-037)* |
| Asalto | Naranjero, MP28 | Carl Gustav M45 *(F03-037)* |
| Sanitario, Ingeniero, Oficial | Mosquetón | **Springfield 1917**: cerrojo, más seco y corto que el Mosin |
| Apoyo | DP (República), ZB 26 (nacionales) | **AK-47 tiro a tiro**: más grave y pesado que el subfusil |
| Pistola (Apoyo y Sanitario, tecla X) | Pistola | **Colt 1911** |

Las cinco armas usan toma cercana (tuya o a menos de 30 m) y de media distancia, con dos variantes alternas. La síntesis queda de reserva para cada pareja que falte. El DP y el ZB 26 comparten grabación: se distinguen del subfusil, pero no entre sí. Retroceso, daño y cadencia no cambian.

Las aproximaciones y sus motivos están en [ASSET_LICENSES.md](../ASSET_LICENSES.md#free-firearm-sound-library--disparos-de-todas-las-armas). Ninguna es la grabación del arma de 1936.

## Comprobado

- Hay 20 clips (2 MB). Los 12 nuevos tienen un solo disparo con el pico al principio. En las tomas de media distancia hay un rebote entre 100 y 140 ms: es el reflejo del lugar de grabación, porque las tomas originales están separadas al menos 1 s. La pistola lejana se recortó a 0,9 s para no rozar la toma siguiente.
- `tools/importar_disparos.py` regenera los 20 archivos idénticos byte a byte; los 8 de F03-037 no cambian.
- `dotnet build tests/Unity.CompileCheck` → **0 errores, 0 avisos**. `dotnet test tests/Frente.Core.Tests` → **162/162**; el núcleo no cambia.
- **No comprobado:** la escucha en Unity, el volumen relativo entre armas y la saturación con el fusil ametrallador disparando mucho.

## Ruta corta en Entrenamiento

1. Abre `game/` en Unity, deja importar `Resources/Audio/Weapons` y revisa que Console no muestre errores.
2. **Entrenamiento**, clase **Apoyo**: dispara ráfagas largas. Debe sonar grave y pesado, distinto del subfusil, sin acumular colas que saturen. Pulsa **X** y dispara la pistola: es seca y corta.
3. Pulsa **M** y despliega como **Sanitario**: el mosquetón debe distinguirse del fusil del Fusilero. Compáralo después desplegando como Fusilero.
4. Junto a los reclutas IA, escucha las cinco armas cerca y luego a más de 30 m.
5. Anota qué arma suena demasiado fuerte o floja. Los volúmenes son iguales para todas (pico 0,8), así que es probable que haya que ajustar alguno.
