# F03-037 · Disparos grabados de fusil y subfusil

Fecha: 18-12-2026. Rama: `task/F03-037-sonido-fusil-subfusil`, desde `a01235e` (F03-036). Coste añadido: **0 €**.

## Qué cambia

- El fusil de cerrojo suena con un **Mosin Nagant** grabado y el subfusil (clase Asalto) con un **Carl Gustav M45**. Las grabaciones son CC0 de The Free Firearm Sound Library. Autor, licencia, hashes y forma de regenerarlas en [ASSET_LICENSES.md](../ASSET_LICENSES.md#free-firearm-sound-library--disparos-de-fusil-y-subfusil).
- Cada arma tiene dos tomas cercanas y dos de media distancia. Tus disparos y los de cualquier soldado a menos de 30 m usan la cercana; más lejos, la de media distancia. Las tomas se alternan con el tick del disparo, sin azar.
- Los bots usan exactamente el mismo sonido 3D que antes: misma posición, atenuación, variación de tono, eco y chasquido de bala cercana.
- **Respaldo:** si falta cualquier archivo de una pareja, suena la síntesis anterior. Mosquetón, fusil ametrallador, ZB 26 y pistola siguen sintetizados.
- **Sin cambios de juego:** retroceso, dispersión, cadencia y daño son los de F03-036. Solo cambian `BattleAudio.cs` y los recursos.

## Comprobado

- `dotnet build tests/Unity.CompileCheck` → **0 errores, 0 avisos**.
- `dotnet test tests/Frente.Core.Tests` → **162/162**; el núcleo no cambia.
- Cada clip tiene un solo disparo, con el pico al principio, sin un segundo ataque y con la cola apagándose. Regenerar con `tools/importar_disparos.py` da archivos idénticos, byte a byte.
- En el núcleo, durante el primer minuto de Entrenamiento, los reclutas IA disparan 82 veces con fusil y 52 con subfusil. Por tanto, se oyen en manos de bots sin preparar nada.
- **No comprobado:** la importación en Unity, el volumen relativo frente a los sonidos sintetizados y la mezcla con muchas voces a la vez.

## Ruta corta en Entrenamiento

1. Abre `game/` en Unity 6000.3.23f1, deja que importe `Resources/Audio/Weapons` y revisa que Console no muestre errores.
2. **Entrenamiento**, clase **Fusilero**. Dispara a una diana: debe sonar un estampido seco y grave, distinto del ruido anterior. Dispara cinco veces y fíjate en que alterna dos tomas.
3. Pulsa **M** y despliega como **Asalto**. Dispara ráfagas: chasquidos cortos y más agudos, claramente distintos del fusil. Comprueba que no se acumula una cola larga ni satura.
4. Quédate quieto junto a los reclutas IA que disparan a las dianas. A menos de 30 m deben sonar las tomas cercanas; aléjate más de 30 m y se oirán las de media distancia, más apagadas y con más sala.
5. Para comparar con la síntesis, cambia temporalmente el nombre de la carpeta `Resources/Audio/Weapons`, vuelve a lanzar y repite. Después restaura el nombre.
6. Anota el commit y si algún volumen hay que subir o bajar. No marques la mezcla como aprobada sin escucharla.
