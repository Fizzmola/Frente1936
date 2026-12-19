# F03-039 · Cerrojo y recarga grabados de fusil y subfusil

Fecha: 19-12-2026. Rama: `task/F03-039-recarga-cerrojo`, desde `5651d56` (F03-038). Coste añadido: **0 €**.

## Origen

The Free Firearm Sound Library, la biblioteca de los disparos, **no incluye recargas**. Su hoja de datos solo lista disparos, y entre tomas hay silencio editado, sin la mecánica del arma. Por eso se usaron dos paquetes CC0 de OpenGameArt, registrados en [ASSET_LICENSES.md](../ASSET_LICENSES.md):

- **SpringySpringo:** el montaje de escopeta para el cerrojo y la recarga de fusil de asalto para el cargador del subfusil.
- **BMacZero:** dos cargas de peine.

Son grabaciones de airsoft y de otras armas, es decir, aproximaciones. Se descartó «Handling Guns», de Gary, que tiene cerrojos reales pero es CC BY-SA, fuera de lo pedido.

## Cuándo suena cada golpe

Los sonidos usan el mismo reloj que la animación (`Sim.Tick + Blend`, como `HeldWeapon`). El pico de cada corte cae en la fase de `Gunsmith.Work`. Los tiempos de la recarga son fracciones de `ReloadTicks`, así que siguen al arma si cambia su duración.

| Arma | Golpe | Pico | Fase animada en ese instante |
|---|---|---|---|
| Fusil (Mauser, Mosin), tras cada disparo | abrir | 0,33 s | manija levantada, cerrojo empezando a retroceder |
| | cerrar | 0,80 s | cerrojo adelante, manija bajando (termina a 0,85 s) |
| Fusil, recarga (3 s) | abrir | 7,5 % (0,23 s) | manija arriba |
| | peine | 42 % y 68 % (1,26 y 2,04 s) | principio y final del empuje de los cartuchos |
| | cerrar | 87,5 % (2,63 s) | cerrojo adelante, manija bajando (termina al 90 %) |
| Subfusil (Asalto), recarga (3 s) | sacar | 20 % (0,6 s) | cargador saliendo |
| | meter | 70 % (2,1 s) | cargador encajado |
| | montar | 82 % (2,46 s) | palanca atrás del todo |

Un golpe programado no suena si el soldado muere, si empieza otra batalla o si la recarga se corta, por ejemplo al cambiar a la pistola. El cerrojo de después del disparo tampoco suena si el soldado ya está recargando. Los bots a más de 40 m no programan mecánica. Mosquetón, fusil con visor, fusil ametrallador y pistola conservan la síntesis anterior. Disparos, retroceso y daño no cambian.

## Comprobado

- Las fórmulas de `Gunsmith.Work`, evaluadas en cada pico, dan las fases de la tabla.
- **Revisión de Codex**, solo lectura, sobre `a1a57a6`:
  - Confirmó que no hay sonidos duplicados: la síntesis de recarga solo suena si no hay grabación.
  - Señaló que el cierre se adelantaba 105 ms y 150 ms al final de la animación. Se corrigió moviendo el pico a mitad de la bajada de la manija.
  - Señaló que un corte ya empezado no se puede interrumpir. Se acepta como limitación: los cortes duran entre 0,17 y 0,33 s.
- `tools/importar_recargas.py` regenera los siete cortes idénticos byte a byte.
- `dotnet build tests/Unity.CompileCheck` → **0 errores, 0 avisos**. `dotnet test tests/Frente.Core.Tests` → **162/162**; el núcleo no cambia.
- **No comprobado en Unity:** la escucha, el volumen y la sincronía percibida.

## Ruta corta en Entrenamiento

1. Abre `game/` en Unity, deja que importe `Resources/Audio/Weapons` y revisa que Console no muestre errores.
2. **Entrenamiento**, clase **Fusilero**, primera persona. Dispara un tiro y no toques nada. Tras el estampido debe sonar un tirón (cerrojo atrás) y un golpe (cerrojo adelante) a la vez que la mano lo acciona. Repítelo cinco veces.
3. Vacía las cinco balas y deja que recargue, o pulsa **R**. Se oye: abrir, dos roces del peine mientras el pulgar empuja y cerrar al final.
4. Pulsa **M** y despliega como **Asalto**. Recarga: cargador fuera al principio, cargador dentro y montar casi al final. Compáralo con el fusil: el subfusil tiene un hueco largo en el centro, mientras que el fusil suena repartido.
5. Pulsa **R** en el fusil y cambia enseguida a otra clase, o muere a mitad. No debe sonar el resto de la recarga.
6. Junto a los reclutas IA que disparan a las dianas, a menos de 40 m, también se oye su cerrojo y su recarga.
