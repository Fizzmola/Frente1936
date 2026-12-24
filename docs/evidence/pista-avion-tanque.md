# Pista de aterrizaje, avión y tanque; unión de Arén y armas (25-12-2026)

Rama `task/pista-avion-tanque`: une `219a6e4` (armas y escuadra pesada) y `440a040` (mapa grande de Arén) y añade lo de abajo.

![Avión, tanque y hangar](../img/pista_avion_tanque.png)

## Añadido en `aren_grande`

- **Pista** de tierra de 340 × 30 m junto a la A-2614, entre la base nacional y Sobrecastell, con explanada, acceso a la carretera, balizas y manga de viento. Lugar «Pista de aterrizaje» en el mapa. **Inventada**: no consta ningún aeródromo allí. El terreno se mueve 0,8 m como mucho y se quitan 58 árboles y rocas. La hace `tools/pista_aterrizaje.py`, que va después de `aren_norte.py` y `aren_berganuy.py`.
- **Avión**: caza monoplano genérico de los años treinta. Dos unidades, una dentro del hangar de lona.
- **Tanque**: carro ligero genérico con torre y cañón.
- Los modelos son originales, por código (`BattlefieldView.Aerodromo.cs`), sin marca, escudos ni matrículas. **Están aparcados**: chocan y dan cobertura, pero no se conducen, no disparan ni se destruyen.

## Revisión de la unión

| Hallazgo | Arreglo |
|---|---|
| Las dos ramas usaban la versión 23 del guardado para datos distintos | Versión 24, con las dos ampliaciones |
| La escuadra pesada podía irse de expedición a los pueblos | Excluida |
| Con la escuadra pesada, el mapa grande pasaba de 6–10 a 1–15 (republicanos–nacionales, 16 semillas) | Refuerzos republicanos de 220 a 270: 15–17 en 32 semillas |
| La prueba de rehacer barricadas dependía de semillas que ya no lo mostraban | Semillas nuevas; ocurre en 3–5 de cada 80 partidas en las tres versiones |

La pista no cambia las batallas: mismas 16 partidas, idénticas, con ella y sin ella.

## Comprobado

- Serie completa del núcleo, 446/446, antes de cambiar los refuerzos; después, 90/90 de Arén, escenarios y pista. Nueva `PistaTests`: llana, despejada, y lo aparcado choca.
- Compila con Unity 6000.7.1f1 y está visto en capturas del ejecutable.
- 2560 × 1440 en una Radeon 860M integrada: 64 FPS en la cabecera de la pista y 87 en la explanada (1 % peor: 50 y 58). Una sola medida de 16 s.

## Sin comprobar

- Jugarlo a mano, y compilar con 6000.3.23f1.
- Hacia el minuto 22 los republicanos se quedan casi sin gente en las partidas miradas (con 220 refuerzos) y el final es un paseo nacional. No se ha tocado.
