# Pistas, tanques, aviones, antitanque y destrozos (25-12-2026)

Rama `task/pista-avion-tanque`. Lo de este apartado sustituye a lo que diga la primera versión, más abajo.

![Despliegue en vehículo, tanque, avión, paracaídas, lanzacohetes y mina](../img/combate_vehiculos.jpg)

## Qué hay

- **Dos pistas** en `aren_grande`, una junto a cada salida, con dos aviones y un tanque cada una. Inventadas. Las hace `tools/pista_aterrizaje.py`.
- **Zonas de salida exclusivas**: el otro bando no entra ni hace daño a quien está dentro. Dos por bando, de 42 a 50 m de radio.
- **Vehículo al desplegar**: fila de tarjetas en el menú; se sale ya montado. Dice por qué no se puede («ocupado», «vuelve en 40 s»).
- **Tanque**: cañón, ametralladora y ayudante; más blando por detrás. **Avión**: despega, ametralla, suelta dos bombas y se salta en paracaídas.
- **Ingeniero**: lanzacohetes y tres minas antitanque. El fusil antitanque sigue en el francotirador.
- **Explosiones**: casas que se derrumban, árboles que se parten y caen, hoyos que cubren.
- **IA**: conduce tanques, los repone en su explanada, sale en ellos como refuerzo y ataca los del enemigo.

## Fallos encontrados al revisarlo

| Fallo | Arreglo |
|---|---|
| Los aviones aparcaban mirando a una tienda | Miran al tramo largo de la pista |
| Una explosión a ras de suelo mataba al que bajaba en paracaídas | Cuenta la altura |
| El tanque de la IA se quedaba sin proyectiles y fuera de juego | Vuelve a su explanada a reponerse |
| Los refuerzos entran por el frente y nadie cogía el tanque repuesto | Hasta dos por oleada salen dentro |
| Con la mina en la mano se veían las balas de la carabina | Se ven las minas que quedan |

## Equilibrio

32 batallas completas sin jugador (semillas 1–32), 32 contra 32, 30 minutos: **19 republicanas y 13 nacionales** con 330 y 270 refuerzos. Con los 270 y 320 de antes y los tanques en marcha, 3 y 13 en 16. Los refuerzos se ajustaron con las semillas 1–16 (9–7); las 17–32 dieron 10–6. Todas acaban por tiempo.

## Comprobado

- Serie completa del núcleo, 458/458, con `CombateVehiculosTests` nueva.
- Compila con Unity 6000.7.1f1. Revisión guiada en el ejecutable (`Frente1936.exe -combate CARPETA`), en varias tandas.
- 2560 × 1440, Alta, Radeon 860M integrada, ocho cámaras fijas, una medida: **40 FPS** de media (24 en la fuente vieja, 61 en la pista nacional), 15 en el 1 % peor. No llega a 60. No hay comparación en igualdad de condiciones con la versión anterior. Simulación, 1 ms por paso.

## Límites

- **Sin jugarlo a mano**, y sin compilar con 6000.3.23f1.
- La IA no pilota aviones y sus coches no tienen en cuenta los árboles al elegir camino.
- Los hoyos se ven y cubren, pero la malla del terreno no se hunde. Los árboles que caen son los de los mapas de Arén.
- El lanzacohetes es un anacronismo: no existía en 1936–1939. Ver [ASSET_LICENSES.md](../ASSET_LICENSES.md).

---

# Primera versión: pista de aterrizaje, avión y tanque; unión de Arén y armas (25-12-2026)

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
