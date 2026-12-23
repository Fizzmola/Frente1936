# Candidata reunida (23-12-2026)

Rama `fix/revision-jugable-pueblo`. **Unity no se ha abierto** (ADR 0005): falta compilar y jugar.

## Qué se ha unido

| Origen | Qué aporta | Cómo |
|---|---|---|
| `task/mapa-aren-real` (`45cf5da`) | Todo lo anterior: armas, soldados, casas, Vega, Arén, IA y armas de apoyo | avance directo |
| `task/candidata-galeria-apoyo` (`8b9c5e9`) | Comarca corregida y efectos nuevos en la galería | unión sin conflictos |
| `fix/revision-comarca-ruido` (`d311955`, `dff7a07`) | Puertas transitables para los bots y equilibrio de la Comarca | commits sueltos |
| `fix/revision-aren-real` (`34adb27`) | 61 cuerpos de edificio que faltaban en Arén | portado al generador nuevo y regenerado |

- La IA nueva ya descartaba los patios cerrados (`World.SealPockets`), así que `Isolated` y `Enclosed`, que hacían lo mismo, no se incorporan. Al aparecer se comprueba también que el sitio tenga salida.
- El trabajo sin guardar de la Vega del 18-12 está en `respaldo/vega-wip-2026-12-23`. La Vega actual es posterior y no lo usa.
- Fuentes y plano de las casas repuestas: [revision-aren](revision-aren/README.md), escrito para la rama de origen.
- No se han unido las ramas de preparación `P0-03`, `P0-07`, `P0-08-10` ni `P1-04`: no se han revisado aquí.

## Equilibrio con todo unido

32 contra 32, simulación sin Unity. Victorias Republicanos–Nacionales.

| Mapa | Batallas | Resultado | Atasco medio |
|---|---|---|---|
| Comarca | 32 (semillas 1–32) | 16–16 | 1,1 % |
| Arén, salida en x = 46 | 32 (1–32) | 23–8 y un empate | 1,3 % |
| Arén, salida en x = 34 (elegida) | 96 (1–32 y 101–164) | 51–45 | 1,0 % |

Las casas nuevas de Arén desequilibraban el mapa; por eso la salida republicana pasa de x = 46 a x = 34. La Vega no cambia de mapa y no se ha vuelto a medir.

## Comprobado

- Núcleo: 371 de 371.
- `Unity.CompileCheck` y compilación contra los ensamblados de Unity 6000.3.23f1: 0 errores.
- `tests/benchmarks`: 24 de 24. `tests/orchestrator`: 108 en verde, una de ellas omitida.

## Pendiente

Compilar desde **Frente 1936 → Compilar para Windows** y jugar: aspecto, sonido, animaciones y rendimiento.
