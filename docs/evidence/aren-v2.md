# Arén v2 (25-12-2026)

Petición: «haz todo eso plis pero guarda el mapa actual y crea dos mapas v2 con todo esto nuevo».
`aren_grande_v2` y `aren_pequeno_v2` (y sus dos `_ofensiva`) los escribe `tools/aren_v2.py` a partir de los actuales, que no se tocan.
Todo lo nuevo del núcleo depende de `Simulation.Modern`; en los demás mapas las batallas salen idénticas.

## Qué hay

- **Combate:** deslizarse, apoyar el arma, arrastrar y levantar compañeros, supresión en vista y puntería, retroceso según apoyo, balas que
  silban, impactos según el material, agujeros en fachadas, eco según lo cerrada que sea la calle.
- **Escuadra:** al caer se sigue con el compañero vivo más cercano; N y número para elegir; cualquiera da órdenes; punto de reunión (J);
  avisos de la escuadra por escrito.
- **Tiempo:** despejado, lluvia, niebla, atardecer y noche, elegible en Personalizada.
- **Vehículos:** coche blindado y cañón antitanque.
- **Aspecto:** impactos y mugre en muros, tierra en el empedrado, suelo y ropa mojados, piel y tela corregidas, y cuatro tocados propios
  (`Tocados.cs`). Los tocados siguen siluetas de época de memoria, sin fuente consultada: aproximación plausible, no reconstrucción.
- **Destrozos:** incendios de casas y ruinas con esquinas en pie y muros ennegrecidos.

## Qué no hay

- Voces de la escuadra: no hay grabaciones con licencia; van por escrito.
- Boquetes por los que se pueda pasar: las brechas de una casa tocada son solo dibujo. La casa pierde el tejado y luego cae entera.
- Texturas y modelos de fuera: solo la lista [RECURSOS_GRATUITOS.md](../RECURSOS_GRATUITOS.md), sin descargar nada.
- Armas en primera persona: sin rehacer.

## Cómo se revisa

`Frente1936.exe -combate CARPETA -v2 aren_grande_v2` juega sola la secuencia (reunión, deslizamiento, supresión, arrastre, incendio,
derrumbe y relevo), guarda capturas y anota en el registro si cada cosa ha ocurrido.

## Resultados

- **Pruebas completas:** 499. En la pasada completa, 492 bien y 7 mal, todas por esperar el formato de guardado 27 (ahora es 28). Corregida la
  prueba, `SaveIntegrityTests` pasa 17/17. Después solo ha cambiado el dibujo.
- **Mapas de siempre:** `aren_real`, `aren_1936` y `aren_grande_ofensiva`, dos semillas y 9.000 pasos cada una: huella idéntica con el núcleo
  anterior y el nuevo.
- **FPS** (1440p, escala 100 %, 24 s, dos vueltas alternas; media de los ocho sitios): `aren_grande` 58 y 67; `aren_grande_v2` 68 y 68. La
  primera vuelta de `aren_grande` salió baja sin causa conocida, así que lo prudente es decir que van igual. Por sitios en v2: avión 117, calle
  79, campo 74, Sobrecastell y tanque 65, plaza 51–54, fuente 45–47 y valle 43–44. **No se llega a 60 en plaza, fuente ni valle.** No se ha
  medido `aren_pequeno_v2`.
- **Partida automática** en `aren_grande_v2`: reunión, deslizamiento, supresión, arrastre (2,3 m), incendio con llamas, ruina y relevo, bien.
- **Visto en capturas:** `aren_pequeno_v2` despejado, con niebla y al atardecer; el grande también con lluvia y de noche.

**Sin comprobar:** el sonido (eco, silbidos), levantar con E, elegir compañero con N y número, el selector de tiempo del menú y jugarlo a mano.
