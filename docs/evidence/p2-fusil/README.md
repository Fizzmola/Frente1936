# P2 · Línea A, fusil (rama `task/P2-fusil`)

Copia `Frente1936-p2-fusil`, creada desde `d45392d`. Un commit local por cambio, sin push ni integración. Ningún agente ha abierto Unity (ADR 0005): lo que sigue se ha medido con .NET y con Blender sin interfaz. **Nada de esto es una validación en Unity.**

## Commits

| Tarea | Commit | Qué cambia |
|---|---|---|
| P2-13 | `b5eaad6` | La vaina sale por la ventana del cajón. Antes salía por el alza, 21 cm por delante y en la línea de mira. Incluye la herramienta `armero` |
| P2-01 | `db4b40c` | Decisión: la malla procedural sirve. Medidas, render y defectos en [p2-01-malla.md](p2-01-malla.md) |
| P2-02 | `26686b4` | Sin modelo nuevo. La caja tapa la rendija de 4,5–5 mm bajo el cañón y el alza ya no flota |
| P2-03 | `ee763db` | La mano derecha llega a la bola de la manilla sin saltos y la sigue durante el giro y el retroceso del cerrojo |
| P2-04 | `29e27e9` | El peine lleva los cartuchos tumbados hacia la boca. La mano izquierda va a la cartuchera, trae el peine y empuja |
| P2-05 | `e7d2aca` | Un solo fogonazo por disparo en primera persona. Se reutiliza `firstPerson` del arreglo del humo |
| P2-11 | sin commit | Solo comprobación. Ver más abajo |
| README | el commit que contiene este archivo | — |

## Herramientas

- `herramientas/armero` compila el **`Gunsmith.cs` real** contra una API de Unity mínima pero con cuentas de verdad: vectores, cuaterniones y jerarquía de transformaciones. Comandos:
  - `stats`: triángulos y medidas.
  - `obj <carpeta> [reposo|cerrojo|peine]`: exporta a OBJ, con las manos como cubos.
  - `checks`: expulsión, mano en la manilla, saltos por fotograma a 60 Hz, peine y rendijas.
  - Para medir otra versión: `-p:Fuente=<ruta de Gunsmith.cs>`.
- `tools/blender/render_arma.py` renderiza un OBJ con Blender 5.3.1 (`-b`, motor Workbench). Muestra forma y proporción, no el aspecto en Unity.

## Salida real de las pruebas

Última ejecución, sobre `e7d2aca`:

```
dotnet test tests/Frente.Core.Tests -c Release
Correctas! - Con error: 0, Superado: 203, Omitido: 0, Total: 203 - Frente.Core.Tests.dll (net10.0)

dotnet build tests/Unity.CompileCheck -c Release
    0 Advertencia(s)
    0 Errores

dotnet test ... --filter AimHeight     (arreglo de la mira de P1, a7e338a)
Correctas! - Con error: 0, Superado: 8, Omitido: 0, Total: 8
```

Cada commit pasó las dos primeras antes de hacerse. Resultados de `armero checks`:

- `checks_d45392d.txt`, base: **24 comprobaciones fuera**.
  - *Corrección:* el mensaje del commit P2-04 dice 17. Esa cifra era anterior a añadir la comprobación de saltos de la mano izquierda.
- `checks_p2-13.txt`, `checks_p2-02.txt`, `checks_p2-03.txt`: estados intermedios.
- `checks_p2-04.txt`: **«todo dentro de lo esperado»**.

| Medida (Mauser; Mosin, mosquetón y fusil con visor iguales salvo lo indicado) | Antes (`d45392d`) | Después |
|---|---|---|
| Expulsión de la vaina | z = 0,24, encima del alza, a 3,5° de la línea de mira | z = 0,03, ventana del cajón |
| Rendija lateral entre la caja y el cañón | 5,0 mm (Mosin 4,5) | 0,0 mm |
| Separación entre la mano y la bola con el cerrojo en marcha | 28,6 mm | 0,0 mm |
| Mayor salto de la mano derecha por fotograma: disparo / recarga | 78,1 / 76,9 mm | 16 / 16 mm |
| Mayor salto de la mano izquierda por fotograma, en la recarga | 464 mm | 48 mm (gesto de 0,24 s) |
| Cartuchos del peine | de pie, con la bala hacia arriba | tumbados, con la bala hacia la boca |

Renders: `render/mauser_lado_d45392d.png` y `render/mauser_peine_d45392d.png`, frente a `render/mauser_lado_p2.png` y `render/mauser_peine_p2.png`. Los cubos de color piel marcan dónde están las manos.

## P2-11 · Comprobación de los arreglos de mira y humo que ya estaban en la base

- **Mira** (`a7e338a`): `PlayerInput` envía la pendiente de la cámara (`AimSlope`) y las 8 pruebas `AimHeightTests` pasan. No se ha tocado.
- **Humo** (`991c658`): `ShowShot` sigue sin dibujar el humo para el soldado en primera persona. P2-05 reutiliza esa misma variable (`firstPerson`) para el fogonazo, sin duplicar la lógica.
- **No se ha encontrado otro fallo de efectos demostrable sin Unity.** Se revisó si el humo tapa la cruz en tercera persona: con la cámara de hombro (0,55 m a la derecha, 0,35 m arriba y 1,6 m atrás), el humo queda a unos 13° del centro y crece hasta unos 6° de radio angular. Por cálculo no tapa la cruz; se puede confirmar en Play.

## Pendiente y decisiones para el usuario

1. **Mano derecha en la manilla con el arma encarada, en primera persona.** `ClearOfSight` baja cualquier mano que tape la mira, también mientras acciona el cerrojo. Así la mano queda por debajo de la manilla levantada en vez de cogerla. Si se prefiere ver la mano en la manilla, aunque tape un poco la mira medio segundo, basta con no aplicar `ClearOfSight` a la mano derecha mientras se mueve el cerrojo. Es una decisión visual y no se ha cambiado.
2. **Fuentes de los largos reales** (Mauser 1893, Mosin 1891, mosquetón 1916): siguen POR VERIFICAR en `data/history/catalogo.tsv`.
3. **P2-02 no entrega .blend ni FBX**, porque no hacía falta un modelo nuevo (P2-01). Si más adelante se quiere un fusil importado, el candidato registrado es el paquete CC BY 4.0 de TastyTony y Pichuliru. No trae Mauser 1893 y obliga a recalibrar los puntos en Play.
4. **Fuera de alcance, visto de pasada:** `game/Assets/Resources/Vega/Vega.meta` está dentro de la carpeta `Vega` en lugar de a su lado. No se ha tocado (otra línea de trabajo).

## Qué mirar en Unity

Abre **Entrenamiento**, clase **Fusilero**. Desactiva Gizmos.

### Primera persona

1. Dispara sin apuntar y después apuntando. A los 0,5 s la vaina debe salir del cajón, por detrás del alza, hacia la derecha. Antes salía de la madera, por delante del alza.
2. Tras cada disparo, la mano derecha va a la manilla sin saltar, la levanta, tira, empuja, baja y vuelve a la empuñadura. Los golpes de sonido coinciden igual que antes. Apuntando, mira el punto 1 de «Pendiente».
3. Pulsa **R**. La mano izquierda baja a la cartuchera, sube con el peine, con los cartuchos tumbados hacia la boca, lo apoya en el cajón y empuja con el pulgar mientras suenan los dos roces.
4. Por cada disparo debe verse un solo fogonazo, en la boca del arma que se ve, sin un segundo destello más a la derecha o más abajo. Con el visor del tirador debe seguir viéndose el fogonazo.

### Tercera persona

5. Mira de lado a un fusilero, a 2–5 m. No debe verse el fondo por una rendija entre el cañón y la madera, y el alza debe apoyar en el cañón.
6. Con un recluta IA disparando o recargando, la mano derecha sigue la manilla y la izquierda trae el peine sin teletransportes.
7. Repítelo con el Mosin (republicano) y con el mosquetón (sanitario).

## Estado del árbol

Cada cambio está en su commit. `git status` al cerrar: limpio.
