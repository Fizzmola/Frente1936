# Motor de mapas y auditor (23-12-2026)

Rama `task/mapas-motor`. Sin abrir Unity.

## Qué cambia

- **Recintos.** `Edificios.cs` da una vista común a `house`, plantas de Arén y modelos de la galería. `World.RecintoAt`, `InsideHouse`, `Covered` y `OpenGround` la usan en IA, apariciones, guarniciones, mortero, proyectiles y cámara.
- **Pisos.** Cada edificio guarda la cota de sus plantas. Todavía no se sube: no hay escaleras ni navegación por alturas.
- **Auditor.** `MapAudit.cs` recorre el mapa con el cuerpo de un soldado y las colisiones de la partida.
- **Colisiones de la galería** (`tools/galeria_fbx.py` y `ColisionesGaleria.cs`, mismos cambios en los dos):
  - El herraje de la hoja retirada quedaba de poste invisible en la puerta de los 19 pajares.
  - La celda de 0,25 m estrechaba las puertas; los cantos vuelven a la obra real.
  - El basamento de la casa escalonada es macizo.
- **Arén.** Ocho portillos de 2,4 m en tapias de fincas y corrales cerrados (`PORTILLOS`). Su posición exacta es una suposición, no un dato del Catastro.
- **Guardado.** Escribir la Comarca tardaba unos 6 s por una búsqueda repetida; ahora menos de 1.

## Comprobado

| Prueba | Resultado |
|---|---|
| Auditoría de los 18 mapas contra `5f478ac` | 0 graves (antes 2), ningún edificio desaparecido |
| Edificios de la Comarca sin sitio para los bots o cerrados | De 35 a 7 |
| 204 pruebas dirigidas | Todas pasan. La serie completa no se ha ejecutado |
| `Unity.CompileCheck` | 0 errores, 0 avisos |
| Una batalla en Comarca | Termina en 914 s, atasco 1 %, 8,67 s en interiores por bot y minuto |
| Una batalla en Arén | Termina en 1319 s, atasco 1 %, 0,67 s en interiores por bot y minuto |

Una batalla por mapa no dice nada del equilibrio, y en la Comarca han cambiado las puertas.

## Pendiente

- Ver en Unity las puertas de pajares y casas estrechas, los portillos de Arén y la cámara en interiores.
- El script de editor `ColisionesGaleria.cs` compila, pero no se ha ejecutado: el archivo actual sale de la versión en Python.
- Medir el equilibrio de la Comarca con varias semillas.
- Bots sin sitio en palomar, bodega, fortín, `muestra_patio` y una `casa_galeria_madera`. En los dos hornos, un banco del modelo estrecha la entrada.
- Habitaciones cerradas: iglesia (20 m²), bodega (30 m²) y escuela (10 m²) de la Comarca.
- Arén: laderas de más de 45° transitables, sobre todo al noreste. Cortarlas cambia rutas y equilibrio. Quedan corrales sin salida, el mayor de 126 m².
- Comarca: la calleja alta (153, 197) se dibuja suelta, aunque se llega andando.
