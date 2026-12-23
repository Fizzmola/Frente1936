# 09 · Texturas y materiales

**Conclusión:** hay material de sobra. Lo que falta es variedad dentro de un mismo muro, no más texturas.

| Id | Recurso | Autor | Licencia | Color | Triángulos | Encaje | Prioridad | Nota |
|---|---|---|---|---|---|---|---|---|
| E01 | [Free Stylized Trimsheet - Wood and Metal](https://sketchfab.com/3d-models/free-stylized-trimsheet-wood-and-metal-0dc2436c5bec4b01935707d419d14f9a) | remidoes3d | CC BY 4.0 | AMARILLO | 10 | Medio: estilo de dibujo | P3 | No casa con los materiales fotográficos actuales. |
| E02 | [clay_roof_tiles, clay_roof_tiles_02 y _03](https://polyhaven.com/a/clay_roof_tiles_02) | Poly Haven | CC0 1.0 | VERDE | - | Alto | P2 | Comparar con nuestra teja antes de sustituirla. |
| E03 | [damaged_plaster y clay_plaster](https://polyhaven.com/a/damaged_plaster) | Poly Haven | CC0 1.0 | VERDE | - | Alto | P2 | - |
| E04 | [brown_mud, brown_mud_dry, gravel_road, grass_path_2](https://polyhaven.com/a/brown_mud_dry) | Poly Haven | CC0 1.0 | VERDE | - | Alto | P2 | - |
| E05 | [Materiales de revoco (35 resultados)](https://ambientcg.com/list?q=plaster) | ambientCG | CC0 1.0 | VERDE | - | Alto | P3 | - |

## Qué tenemos

`Resources/Foto` incluye revocos, mampostería, sillarejo, ladrillo, teja, empedrado, madera, tierra, roca y pasto, con relieve y máscara. Hay versiones propias para Arén.

## Mejoras propuestas (RX-025)

1. **Zócalo húmedo:** oscurecer los primeros 40 a 80 cm con un borde irregular.
2. **Desconchados:** dejar ver la mampostería bajo el revoco con una máscara de ruido, más en esquinas y bajo aleros.
3. **Teja envejecida:** comparar `clay_roof_tiles_02` con la nuestra, con piezas desplazadas y verdín al norte.
4. **Caminos:** barro seco y roderas junto a las acequias.

Todo puede ir en `Muro.shader` con una sola textura de máscaras por canal, para no multiplicar materiales.

## Normas

- CC0 siempre que exista. Poly Haven y ambientCG publican todo en CC0.
- 1K de lejos y 2K en lo que el jugador toca. 4K solo para originales, fuera del juego.
- La lámina de recortes de remidoes3d es de estilo dibujado y no casa con materiales fotográficos.

Zone Interdite genera sus texturas con numpy: ruido periódico, relieve a partir de altura y oclusión por cavidad. La técnica es conocida y reproducible; su código no tiene licencia, así que se escribiría desde cero.
