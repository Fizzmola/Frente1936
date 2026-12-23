# 25 · Conclusiones

Respuestas directas a las 30 preguntas del encargo.

## Repositorios y código

1. **¿Qué repositorios son los mejores?** No Man's Forest (88 puntos), LiteNetLib (84), osm_building_grammar (75), unity-vat-baker (74) y Render-Crowd (72).
2. **¿Qué código se puede reutilizar tal cual?** Solo LiteNetLib, y no hasta el multijugador.
3. **¿Qué código se puede adaptar?** Las reglas de No Man's Forest (primeros auxilios, alerta, percepción, carga, contraataque), un horneador de animación, el fragmentador y parte de la gramática de edificios.
4. **¿Qué queda solo como referencia?** Zone Interdite, fsharp-of-duty, Project Frontline, Wire and Rifles, Sierra Roja, el mod de Easy Red 2 y ET: Legacy.
5. **¿Qué se descarta?** Broken Front, Trench Warfare, dday, WW1 Low Poly Modular Environment, CrystalAI y otros en [24](24_REPOSITORIOS_DESCARTADOS.md).
6. **¿Hay que sustituir algo nuestro?** No.

## Recursos

7. **¿Qué modelos de armas?** Mosin M91 de MaX3Dd, y DP-28 y MP 28 de TastyTony, los tres CC BY. Entran solo si ganan a los nuestros en la galería. No hay Mauser español libre.
8. **¿Qué soldados?** Los nuestros. MakeHuman (CC0) como base de caras si quieres más naturalidad.
9. **¿Qué animaciones?** Las nuestras: 106 clips. Fuera no hay un conjunto libre de fusil de cerrojo.
10. **¿Qué texturas?** Teja, revoco dañado y barro de Poly Haven, CC0.
11. **¿Qué edificios?** Los nuestros, con fichas de datos.
12. **¿Qué generador?** `casa_aragonesa.py` ampliado, con ideas de osm_building_grammar.
13. **¿Qué vegetación?** Olivos CC0 simplificados y matorral de Poly Haven.
14. **¿Qué sonidos?** Pasos de Fantozzi e impactos de Kenney, CC0.
15. **¿Qué vehículo?** Malla GAZ-AA de rajibkc, CC BY, con nuestra física.

## Mejoras por área

16. **IA:** sanitarios que reaniman, detección gradual, alarma y pasos audibles.
17. **Movimiento:** asomarse y contener la respiración.
18. **Combate:** pruebas de equilibrio, sin sistema nuevo.
19. **Mapas:** láminas automáticas junto al auditor.
20. **Gráficos:** probar espacio lineal y desgaste de muros.
21. **Rendimiento:** deformación en la gráfica, luego IL2CPP y desglose, y animación horneada si hace falta.

## Dinero y licencias

22. **¿Qué es gratis?** Todo lo recomendado.
23. **¿Qué es de pago?** Stylized World War 1, unos 15 dólares según el buscador. No se recomienda.
24. **¿Qué permite uso comercial?** Lo VERDE y lo AMARILLO, cumpliendo sus condiciones. No lo permite el Mosin de Arthur Nicaise.
25. **¿Qué no puede estar en el repositorio?** Asset Store, Mixamo, Sonniss, GPL, datos originales del Catastro y todo lo que no tenga licencia.

## Plan

26. **¿Qué hacer primero?** RX-001: ver la candidata. Después RX-002 y RX-003.
27. **¿Qué después?** Percepción y alerta, desglose del soldado y sonido de pasos.
28. **¿Qué no merece la pena ahora?** Red, URP, blindados, terreno libre, cambiar la navegación o la arquitectura de IA.
29. **¿Qué ahorra más trabajo?** Una base única, láminas automáticas, pruebas por área y encargos ya redactados.
30. **¿Cuál es el camino más rápido a una versión mejor?** Una sesión tuya de juego sobre la candidata, corregir lo que falle, activar la deformación en la gráfica si la medida lo confirma y dar a los sanitarios la reanimación. Son cambios pequeños sobre lo que ya existe.
