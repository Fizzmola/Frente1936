# 07 · Animaciones

**Conclusión:** no faltan animaciones, sobra coste. Tenemos 106 clips hechos para estas armas; ninguna biblioteca libre encontrada los cubre. El trabajo está en verlos en Unity y en abaratar a los soldados lejanos.

## Bibliotecas externas

| Recurso | Licencia | Contenido útil | Decisión |
|---|---|---|---|
| Universal Animation Library, Quaternius | CC0 en la ficha; su página general prohíbe redistribuir sueltos | Marcha, nado, sentarse, trepar. Sin clips de fusil en la muestra leída | Referencia de ritmo; preguntar antes de subir |
| Human Soldier Animations FREE, Kevin Iglesias | EULA estándar de Asset Store | Soldado con fusil, 17,3 MB | **No** se puede subir al repositorio público |
| Mixamo | Condiciones de Adobe | Muy amplio | No redistribuir archivos sueltos |
| CMU Mocap | Sin confirmar: la web oficial no respondió | Marcha natural | Aparcado |

## Lo que cuesta un soldado

En el equipo de referencia, con 64 combatientes en Arén: 120 FPS antes de optimizarlos, 160 después y 263 con los soldados apagados. Es decir, siguen siendo el mayor margen de mejora conocido. Limita el hilo principal.

Causas posibles, **sin desglosar todavía**:

1. Deformación de mallas en el procesador (`meshDeformation: 0`).
2. Evaluación del componente `Animation` con piernas y torso mezclados.
3. Agarre de manos en C#.
4. Varias mallas y materiales por soldado.
5. Sombras.

## Plan por distancia

| Distancia | Hoy | Propuesta |
|---|---|---|
| 0 a 14-60 m, según calidad | Malla detallada con clips y agarre | Igual |
| Hasta unos 60 m | Malla sencilla con clips; sin agarre desde 45 m | Igual, con deformación en la gráfica |
| Más lejos | Malla sencilla con clips | Animación horneada en textura y dibujo por tandas |

## Qué método de horneado

| Método | Memoria | Fundido | Encaje |
|---|---|---|---|
| Vértices en textura (chenjd, alpershin) | Crece con vértices × fotogramas | Sencillo entre dos clips | Bien si la malla lejana baja de unos 1.500 vértices |
| Huesos en textura (Unity-Gpu-Skinning-Tool) | Muy baja con 22 huesos | Mejor calidad | **Preferible:** nuestros vértices tienen como máximo dos influencias |

Cálculo orientativo con 22 huesos, 16 clips de 30 fotogramas y matrices de 3 × 4 en media precisión: 22 × 480 × 3 texeles × 8 bytes, unos **0,25 MB por esqueleto**. Con 1.500 vértices, posición y normal: 1.500 × 480 × 2 × 8, unos **11,5 MB por modelo**.

## Orden

RX-002 (un ajuste), RX-013 (desglose) y solo entonces RX-014 (horneado). Si los dos primeros bastan para 50 contra 50, el tercero se aplaza.
