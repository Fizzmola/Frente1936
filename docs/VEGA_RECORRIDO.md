# Pueblo de la Vega · recorrido de Conquista

Este avance parte de `be65ee8` e incorpora los ajustes locales de huellas y guardado de calles. La referencia de diseño es Omer de Enlisted, con una calle principal para vehículos y pasos de flanqueo por patios e interiores. Vega conserva su propia planta y los hitos de pueblo aragonés. [Enlisted · Omer](https://enlisted.net/en/news/show/189-expanding-the-front-line-en/)

- **A pie.** Era → Plaza → patio de labor → casa de labor → Huerta. Los escalones del patio son peatonales. El callejón de la iglesia corta el paso directo con la barricada cerrada y lo recupera al abrirla.
- **Vehículos.** La Ronda enlaza con la Era, gira hacia el sur junto a la Plaza y deja margen al camión antes del vallado de la Huerta. El final queda dentro del sector. La prueba toma los puntos del mismo trazado que dibuja el juego.
- **Interiores.** La iglesia ofrece un paso desde la Plaza al callejón. El ayuntamiento conecta la Plaza con la Ronda. La casa de labor está en el atajo de la Huerta. El mobiliario de este paso y la vegetación se comprueban contra el ancho de las rutas.

## Comparación en Unity

Abre el escenario Pueblo de la Vega 32 contra 32 en Conquista y entra en cámara libre. Repite las dos tomas con la misma orientación en cada revisión.

| Tecla | Punto | Qué mirar |
|---|---|---|
| F6 | Plaza, `(109, 81)`, 1,70 m sobre el suelo, rumbo 188° | Portada de la iglesia, borde de la Plaza y claridad del giro de la Ronda. Luego cruza al ayuntamiento y sal por su puerta lateral. |
| F10 | Bajada a la Huerta, `(79, 105.5)`, 1,70 m sobre el suelo, rumbo 14° | Paso junto al patio, escalones peatonales y llegada baja. Recorre después el interior de la casa de labor. |

Las 12 pruebas dirigidas de Vega y las 157 del núcleo pasan en .NET. El chequeo de compilación de Unity pasó con cero avisos. La prueba de camión sigue el trazado mediante un controlador de prueba y usa la colisión del vehículo. Queda comprobar en Play la conducción, el regreso y el desembarco de la IA, además de la lectura del pueblo desde el suelo.
