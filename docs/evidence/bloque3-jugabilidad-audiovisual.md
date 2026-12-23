# Bloque 3: jugabilidad y calidad audiovisual (23-12-2026)

Rama `task/mapas-bloque3-calidad`, sobre `079034a`. **Nada de esto se ha visto ni oído en Unity.**

## Qué cambia

- **Soldados:** la rendición se ve: brazos en alto, arma al suelo y prisionero que se va andando. Poses propias al cruzar puertas, saltar, ir sentado o conducir, y al recibir un impacto según la dirección.
- **Cámara:** se acerca y se centra en interiores, puertas y callejones; no entra en copas ni en el suelo; en postura baja y libre mide la altura desde el terreno.
- **Primera persona:** encare, retroceso y balanceo según el peso de cada arma; se recoge ante una pared y acusa la caída.
- **Ajustes:** volumen aparte para armas, vehículos y acciones. Accesibilidad: balanceo, sacudida, tamaño del HUD y apuntar alternando.
- **Sonido:** filtro por distancia e interior, prioridad de voces, tono por arma, pasos según suelo y agua localizada.
- **Ruido repetitivo:** el bucle del viento tenía un salto en la costura, unas 13 veces mayor que su paso medio, cada 8 s y también en el menú. Corregido. Es la causa más probable, **por confirmar de oído**. Además se atenuó el segundo golpe grabado en seis disparos lejanos.
- **Guardado:** las estadísticas personales se perdían al cargar. Ya se guardan; las partidas antiguas siguen abriéndose, sin ellas.
- **Mapas:** pantalla por categorías con imagen, plano, dimensiones, desnivel, modos, soldados recomendados y descripción. La imagen se toma en el propio juego la primera vez que se abre cada mapa.
- **Menú principal:** batalla de fondo con 12 por bando y límite de 60 FPS.
- **Pueblo Mediterráneo:** tonos de cal, madera y barro; zócalos, aleros de teja, toldos, mercado con género y lavadero cubierto sobre la acequia. Sin cambios de colisión.
- **Error corregido en ese mapa:** los muros de las cuatro casas junto a la capilla habían quedado 1,2 m fuera de sus tejados y una repisa cruzaba cada paso.

## IA: vueltas sin avanzar

Suma de las semillas 21 y 22, antes → después: campo de pruebas 211 → 78, Mediterráneo 130 → 88, Arén 1936 186 → 186, Arén actual 182 → 168. En Arén casi todo viene de cambios de orden del mando entre sectores lejanos; se probaron dos ajustes del mando y se descartaron porque no mejoraban. No se ha vuelto a medir el equilibrio entre bandos.

## Comprobado

- 133 pruebas dirigidas (IA, escuadras, guardado y escenarios), sin fallos. No se ha repetido la serie completa.
- `tests/Unity.CompileCheck` sin errores, y el código del juego, sin los scripts de editor, contra los ensamblados de Unity 6000.3.23f1.
- El Mediterráneo se ha mirado en `tools/visor`, que no es Unity: sirve para encajes y proporciones, no para luz ni rendimiento.

## Cierre del bloque (segunda tanda)

- **Soldados:** ropa y equipo propios de cada bando, correas ceñidas, manta y mochila que siguen al tronco, y sin piezas sueltas en el suelo. Vistos en Blender en pose T, apuntando, corriendo y agachados.
- **Armas:** revisadas en Blender en manos del soldado, sin fallos de agarre ni miras. Sin renderizar: ametralladora con trípode y mortero.
- **Interiores:** hogar, alacena, arcón, cantarera, sacos, vigas, quinqué, pizarra y retablo. Solo visual. Vistos en `tools/visor`.
- **Polvo, humo e impactos:** partículas suaves, distintas en muro y suelo. **Sin ver.**
- **Sonido:** martillo, sacos, cartuchos, tapa, hierro y recargas. **Sin oír.**
- **Arén:** los bots dan cerca de una media vuelta por soldado y partida, al cambiar el mando de objetivo. No se toca.

## Por comprobar en Unity

1. **Menú, en silencio:** dos minutos escuchando si queda algún golpe repetido.
2. **Mapas:** categorías, que las imágenes se generen (pueden salir con menos vegetación) y que todo quepa a 1280 × 720.
3. **Mediterráneo:** plaza, mercado, los dos pasos junto a la capilla y el lavadero; FPS.
4. **Cámara en tercera persona:** casas, puertas, olivos y laderas.
5. **Primera persona:** arma ante una pared, al caer y al cambiar de postura; diferencias entre pistola, fusil y ametralladora.
6. **Soldados:** puertas, saltos, camión, impactos y una rendición (es rara: de 0 a 2 por partida).
7. **Sonido:** pasos en tierra, piedra y casa; filtro interior; agua de la acequia; cada volumen por separado.
8. **Ajustes:** tamaño del HUD y apuntar alternando.
9. **Guardado:** guardar con bajas propias, cargar y comprobar que siguen ahí.
10. **Soldados, de cerca:** todas las clases de cada bando, corriendo, agachados y tumbados.
11. **Interiores:** que ningún mueble tape una puerta o una ventana.
12. **Polvo e impactos** en tapia, piedra y tierra; humo al alejarse.
13. **Herramientas:** martillo, sacos, cajas de munición y recargas.
