# Arreglos tras la revisión de soldados y vehículos (25-12-2026)

Rama `task/pista-avion-tanque`. Visto en capturas del ejecutable; no se ha jugado a mano.

- **Manos.** La izquierda rodea el guardamanos en todas las armas largas y la derecha la empuñadura. El código seguía encogiendo y colocando la mano de caja antigua.
- **Lanzacohetes.** Va sobre el hombro, con una mano en cada empuñadura, y al recargar sale un cohete. Antes atravesaba el casco y la izquierda cogía el aire.
- **Tirantes y bandoleras.** Se tienden de nuevo sobre la guerrera, de un solo ancho. **Manta terciada:** rollo de verdad.
- **Casco** sin costura, **mirada** con menos blanco y **arrugas** más suaves.
- **Portada:** cambia de bando cada ocho segundos.
- **Vehículos:** seis mal apoyados (dos en `aren_grande`, dos en `aren_1936` y dos en `aren_real`) pasan a suelo llano. `tools/medir/inclinados` mide la inclinación de cada uno y propone sitio.
- **Matorrales:** el borde se deshace más cerca de la cámara.

Comprobar las manos: `Frente1936.exe -posturas CARPETA -manos [-arma NOMBRE] [-bando 0|1]`.
Tras traer la rama hay que reimportar los soldados con `Frente.Editor.GaleriaImportador.SoldadosYConstruir`.
Pruebas: 476 de 476. FPS en `aren_grande` (1440p, Alta, cuatro puntos): 53 con los cambios y 54 sin ellos, dentro del ruido; una sola pareja válida, porque en las demás otra aplicación ocupaba la gráfica.
