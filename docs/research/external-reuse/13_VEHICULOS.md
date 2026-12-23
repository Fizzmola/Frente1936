# 13 · Vehículos

**Conclusión:** antes de añadir otro vehículo, cambiar la malla y el sonido del camión. Sus reglas ya funcionan.

| Id | Recurso | Autor | Licencia | Color | Triángulos | Encaje | Prioridad | Nota |
|---|---|---|---|---|---|---|---|---|
| G01 | [GAZ-AA Truck](https://sketchfab.com/3d-models/gaz-aa-truck-6695044acf2e4b1592d61a4519f5b52a) | rajibkc | CC BY 4.0 | AMARILLO | 12.312 | Alto: suministro soviético a la República | P2 | Comprobar que abre puertas y ruedas por separado. |
| G02 | [GAZ_AA](https://sketchfab.com/3d-models/gaz_aa-33f3d39b147547339bbcb8ec2850eb30) | Pravda | CC BY 4.0 | AMARILLO | 4.574 | Alto | P3 | - |
| G03 | [T-26 soviet tank](https://sketchfab.com/3d-models/t-26-soviet-tank-83a73cfe272747bfbb6447f3fbd9b76d) | Jorma Rysky | CC BY 4.0 | AMARILLO | 2.544 | Alto | P4 | Blindados fuera de esta fase. |
| G04 | [BA-3/6 Soviet Armored car](https://sketchfab.com/3d-models/ba-36-soviet-armored-car-50a93f9cbd704300a1fbf451c33ae716) | Bung Wrag | CC BY 4.0 | AMARILLO | 34.914 | Alto | P4 | - |

## Qué conservar

`Vehicle.cs` tiene física de juego propia, ocho asientos, colisión por tres círculos y un conductor bot que frena en curvas y sale de atascos. No hay nada mejor entre lo analizado que además sea repetible.

## Mejora en orden (RX-027)

1. Malla GAZ-AA (12.312 triángulos, CC BY 4.0) dentro de la caja actual de 6 × 2,2 m. Comprobar primero que ruedas y puertas sean piezas separadas.
2. Motor por capas: ralentí, carga y rodadura, con cambio de marcha simulado. Hoy es un zumbido cuyo tono sube.
3. Inclinación de la carrocería al frenar y girar, solo visual.
4. Polvo según superficie y huellas cortas.
5. Volante y manos del conductor.

## Históricamente

El GAZ-AA encaja con el suministro soviético a la República. Para el otro bando haría falta otro modelo; no afirmar cuál sin fuente. `HISTORICAL_RESEARCH.md` es el sitio para cerrarlo.

Los blindados pertenecen a F07. Los modelos de T-26 y BA-3/6 quedan anotados, no recomendados ahora.
