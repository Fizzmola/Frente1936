# Arén hasta la N-230 y rehecho gráfico (23-12-2026)

Rama `task/aren-nacional-y-graficos`. **CANDIDATA: sin compilar ni ver en Unity.**

![Vistas del visor propio](visor.jpg)

Imagen del **visor propio, no de Unity**: iglesia, colegio, aula, Plaza Mayor, vista alta y N-230.

## Mapa

- 1130 × 890 m; llega a la N-230. Ocho sectores: Mayor, Iglesia, Colegio, Granjas, Cementerio, Ribagorza, Nacional y Castillo.
- Están todos los edificios del Catastro del recinto, también los posteriores a 1936 que antes se retiraban. El pueblo es por eso el **actual**, no el de 1936.

| Certeza | Qué |
|---|---|
| Documentado | Contornos, plantas y uso (Catastro); relieve (IGN); trazado de la N-230 |
| Deducido | Que ese edificio sea el colegio: uso público en el Catastro, Calle Escuelas y ortofoto |
| Inventado | Fachadas, ventanas, porche, rótulo, mástil, interior y mobiliario del colegio; materiales y detalles de las casas; hierba y árboles uno a uno |

## Gráficos

- Materiales fotográficos CC0 con relieve, rugosidad y profundidad ([licencias](../../ASSET_LICENSES.md)).
- Huecos de ventana reales, también por dentro; carpintería, contraventanas, tejas de alero, albardillas y piedras de esquina.
- Fachada propia del colegio.
- Cuatro especies de árbol con tres niveles de detalle, y pradera alrededor de la cámara según la calidad elegida.
- Terreno mezclado por zonas, luz nueva para muros, suelo y plantas, y cielo más claro.
- La vista inicial de los mapas muy grandes enseña el pueblo y no el término entero.

## Comprobado

| Prueba | Resultado |
|---|---|
| Núcleo | 381/381 (49 de Arén) |
| Orquestador y mediciones (Python) | 131 correctas, 1 omitida |
| Batallas de bots, semillas 100 a 803 | 32: 14–18, atasco medio 0,41 %, 380 bajas, 24 min de media |
| C# contra las bibliotecas de Unity 6000.3.23f1 | 0 errores |
| Sombreadores con el compilador de Direct3D (`tools/visor/sombreadores.py`) | Sin errores; no pasa por el generador de sombreadores de Unity |

## Pendiente

- Verlo y recorrerlo en Unity, y medir FPS y memoria. Son 5,6 millones de vértices de pueblo y campo, y entre 2,4 y 3,9 millones de triángulos a la vista en los puntos mirados: **el rendimiento no está medido**.
- Los personajes y las armas no cambian en esta rama; los demás mapas, solo en el cielo, los cristales y el color de la cámara.

## Repetir las imágenes

`dotnet build tools/visor -c Release -p:Python=ruta_de_python`, después `Visor.exe aren_real carpeta nombre:x,y,altura,rumbo,cabeceo` y `python tools/visor/fotos.py carpeta nombre`.

El visor ejecuta el código que construye el pueblo sobre un sustituto de UnityEngine y traduce a WebGL los sombreadores del juego. Sirve para ver formas, materiales y luz. **No valida Unity**: ni sombras reales, ni rendimiento, ni interfaz, soldados o efectos.
