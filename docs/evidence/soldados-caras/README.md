# Soldados y caras rehechos (25-12-2026)

Rama `task/aren-salidas-pequenas`, unida con `c15eb64` de `task/pista-avion-tanque`. Unity 6000.7.1f1. Candidata para jugar: **nadie la ha jugado a mano todavía**.

![Caras antes y ahora; otras clases de pie y tumbadas](capturas.jpg)

![Retratos de clase nuevos](retratos.jpg)

## Qué cambia

- **Caras:** cráneo, pómulos, nariz, labios, ojos con párpados y orejas nuevos. Cada modelo tiene rasgos propios: afeitado, bigote, perilla o barba pintados en la piel, sin bloques pegados.
- **Cuerpo:** cuello, hombros, pecho, cintura, piernas y antebrazos con forma. Casco y gorras más bajos y encajados.
- **Manos:** dedos más finos y pulgar opuesto; el arma se sujeta con la palma.
- **Menú y despliegue:** las fotos fijas de los soldados viejos se sustituyen por retratos hechos en el juego. En el despliegue salen con el uniforme del bando elegido; en la portada, con el republicano.

Vale para todos los mapas. Los archivos de modelo no cambian: la forma la da el importador (`Escultor.cs`, `MallaFina.cs`). Las caras son inventadas.

## Cómo repetirlo

- Reimportar y construir: método `Frente.Editor.GaleriaImportador.SoldadosYConstruir`.
- Ver los soldados: `Frente1936.exe -soldados -modelos CARPETA`.
- Rehacer los retratos: `Frente1936.exe -heroes -modelos CARPETA` y copiar los PNG a `Resources/UI/Heroes`.

## Medidas

AMD Radeon 860M integrada, 1920 × 1080, `aren_grande`, dos cámaras, con soldados activos, 8 s por cámara. «Antes» es `d15a54c`; «ahora» incluye también la unión con la otra rama, así que la diferencia no es solo de los soldados.

| Tanda | Antes | Ahora |
|---|---|---|
| 1 | 34 | 29 |
| 2 | 39 | 31 |
| 3 | 31 | 37 |

Medias de 35 y 32 FPS: el ruido entre tandas es mayor que la diferencia. No se descarta una pérdida pequeña, y sigue por debajo de 60 FPS en esta gráfica.

Pruebas del núcleo: 476 de 476 (.NET 9), ya con las dos ramas unidas.

## Límites

- Revisado en capturas de pie, agachado, tumbado y desde unos 54 m. **No se han visto en movimiento** la recarga ni la carrera con las manos nuevas.
- La primera persona usa otras manos, que no se han cambiado.
- Queda una franja fina de manta en el hombro de algunas clases y una juntura visible en el casco muy de cerca.
- La forma de las armas no se ha tocado.
