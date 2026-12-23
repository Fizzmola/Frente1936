# Mejoras sacadas de la investigación externa (24-12-2026)

Rama `task/mejoras-reutilizacion-externa`, creada desde `58e76d9`. No está en `develop`.

## Estado de los 20 puntos

| Punto | Estado |
|---|---|
| 1 a 6. Sanitarios que reaniman, detección gradual, alarma, pasos oídos, arrastre, contraataque y registro | Hechos, con pruebas y batallas comparadas |
| 7. Deformar soldados en la gráfica | Medido, sin ventaja demostrable; no se cambia el ajuste |
| 8. Animación precalculada para soldados lejanos | No se hace: colocar soldados cuesta unos 1,7 ms de un hilo principal de 10 ms |
| 9 y 10. Casas por ficha y láminas de edificios | Hechos: `fichas_casas.scenario` y `tools/visor/laminas.py` |
| 11. Cascotes al romper muros | Hecho; falta verlo en el juego |
| 12. Tejas y desconchados | No se añade nada: el juego ya usaba esas texturas o equivalentes |
| 13 a 15. Olivos, camión GAZ-AA, Mosin, DP-28 y MP 28 | Pendientes: Sketchfab exige que el usuario inicie sesión para descargar |
| 16 y 17. Pasos, impactos y explosión | Hechos; falta oírlos |
| 18 y 19. Invariantes de armas y primer paso divergente | Hechos |
| 20. LiteNetLib | Prueba local en `tools/red`, fuera del juego |

## Comprobado

- Serie completa del núcleo: **435 superadas, 0 fallos**, compilada con .NET 9 en el portátil. El proyecto pide .NET 10, que se comprueba en GitHub.
- Unity 6000.7.1f1, en una copia: compila con **0 errores**. El proyecto sigue fijado en 6000.3.23f1, sin probar aquí.
- El juego compilado abre el muestrario de casas y Pueblo Mediterráneo, y termina la medida sin excepciones en el registro. En las capturas se ven las casas por ficha.
- Una partida guardada en formato 21 se carga en el 22 y continúa igual.

## Soldados en la gráfica

Arén 1936, 64 combatientes, 1280 × 720, calidad baja, 15 s, tres pasadas alternadas. Portátil con Ryzen AI 7 350 y Radeon 860M, con otros programas abiertos.

| Deformación | Milisegundos por fotograma en cada pasada | Mediana |
|---|---|---:|
| Procesador (actual) | 12,1 · 20,9 · 10,8 | 12,1 |
| Gráfica | 11,5 · 18,3 · 11,4 | 11,5 |
| Gráfica, por lotes | 18,6 · 10,6 · 11,3 | 11,3 |

La diferencia entre pasadas (hasta 10 ms) supera con mucho la que hay entre variantes (0,8 ms). No sirve para elegir; conviene repetirla en el sobremesa con la RTX 4080.

## Pendiente

- Jugar: arrastrar a un herido con la tecla de usar, voz de alarma, cascotes, pasos, impactos y explosión.
- Al unir con `task/aren-calidad-rendimiento` (comprobado contra `551bdb6`) hay **un choque** en `BattlefieldView.Pueblo.cs`, en el bucle de ventanas de los pisos altos. Hay que conservar los dos cambios: las ventanas del museo y las persianas azules de esa rama, y `tipo` (la ficha) de esta.
