# Revisión visual de la candidata (23-12-2026)

Sobre `94eae93`, rama `fix/revision-jugable-pueblo`. **El editor de Unity no se ha abierto** (ADR 0005). Se ejecutó una copia temporal de la build de `45cf5da` con las DLL y los escenarios actuales: el código es el de ahora; mallas, texturas, iconos y shaders son los de esa build. Las casas repuestas de Arén y los edificios corregidos de la Comarca siguen sin verse.

## Comprobado

- Núcleo 373/373 (dos nuevas), `tests/benchmarks` 24/24, `tests/orchestrator` 108 con una omitida (antes de los arreglos), CompileCheck sin errores.
- Arén, Comarca y Vega, y las armas de las siete clases en primera y tercera persona: sin excepciones.
- `anim_auditoria.py` sobre los cuatro lotes: 0 clips fuera de tolerancia. `anim_cruces.py`: el macuto del Fusilero atraviesa la ropa en `Mortero_Cargar`.
- 2560 × 1440, primera persona, 18 s, una medida por mapa, RTX 4080 SUPER (media / p99): Arén 6,7 / 10,5 ms; Vega 9,0 / 13,9; Comarca 11,3 / 16,4, con un tirón de 91 ms.
- 18 escenarios × 12 batallas (semillas 201–212): atasco medio del 1 al 2,4 % en los mapas de batalla. Con 40 semillas (301–340), bando 0–bando 1: `aren` antiguo 10–30, `assault_10` 12–28, `pueblo_mediterraneo` 23–17.

## Corregido

| Fallo | Arreglo | Visto en el juego |
|---|---|---|
| Bandas oscuras horizontales en el suelo | `Camara.shader` leía la profundidad entre dos texeles; ahora, en el centro | No: compila con Direct3D y el cálculo da 0 filas malas (antes 42 de 720) |
| Sombreado del HUD, menú y despliegue con corte recto | Se desvanece por los lados | Sí |
| Dos sectores con la misma letra (Estación/Era, Cruce/Castillo) | Dos letras | Sí |
| «FRANCOTIRADOR» cortado; rótulos pisados en el plano | Texto ajustado; sin rótulo repetido | Sí |
| Cámara General de la Vega mirando al monte | Rumbo 144 | Sí |
| Mortero, lanzallamas y trípode sin imagen; el de plato con la de otro | Cuatro imágenes nuevas | No |
| Cipreses apoyados en la punta | Tronco | Sí, de lejos |

## Pendiente

- Compilar en Unity y mirar bandas, imágenes nuevas y edificios.
- La ametralladora a la espalda lleva la caja y la cinta flotando: es una sola malla.
