# Estado

<!-- AUTO -->
- Actualizado: 2026-12-19T13:00:00+01:00
- Rama de trabajo: `develop` (integrada desde `task/F03-040-candidata-enlisted`)
- Tarea: F03-043 · HECHA (diagnóstico) · siguiente F03-044
- Hechas: F00-001, F00-A01, F00-A02, F00-A03, F00-A04, F00-A05, F00-A06, F00-A07, F00-A08, F00-005, F01-004, F02-001, F02-002, F02-003, F02-004, F00-002, F00-004, F00-003, F02-005, F02-006, F04-001, F02-007, F02-008, F02-009, F03-004, F02-010, F02-011, F00-A10, F03-005, F03-006, F03-007, F02-012, F02-013, F03-008, F03-009, F03-010, F00-A11, F00-A12, F03-011, F03-012, F03-013, F03-014, F03-015, F03-016, F03-017, F03-018, F03-019, F03-020, F03-021, F03-022, F03-023, F03-024, F03-025, F03-026, F03-027, F03-028, F03-029, F03-030, F03-031, F03-032, F03-033, F03-034, F03-035, F03-036, F03-037, F03-038, F03-039, F03-040, F03-041, F03-042, F03-043
- Bloqueadas: F01-001
- Última sincronización conocida: develop subido a GitHub en esta sesión
<!-- /AUTO -->

## Arén v2 · candidata

En `task/aren-v2`, sin integrar: [aren-v2.md](evidence/aren-v2.md).

## Gráficos · candidata

En `task/pista-avion-tanque`, sin integrar: [graficos-modernos.md](evidence/graficos-modernos.md).

## Pistas, tanques, aviones, antitanque y destrozos · candidata

En `task/pista-avion-tanque`, sin integrar: [pista-avion-tanque.md](evidence/pista-avion-tanque.md).

## Bloques 3 y 4 · candidata

En `task/mapas-bloque3-calidad`, sin integrar y sin ver en Unity: [bloque3-jugabilidad-audiovisual.md](evidence/bloque3-jugabilidad-audiovisual.md) y [bloque4-equilibrio-rendimiento.md](evidence/bloque4-equilibrio-rendimiento.md).

## Alfa 0.5.0 · candidata F03-040

**Jugar** abre la **Ofensiva de la Vega**: Era → Plaza → Huerta. La Conquista sigue en Partida personalizada sobre el mismo trazado (`vega_layout.inc`). Fusilero y Asalto pueden elegir al desplegar una **carabina de palanca** o una **escopeta de corredera**. El jefe tiene la orden **«Cubríos aquí» (U)**. Todas las armas suenan con grabaciones CC0. Detalle, pruebas y ruta en Unity: [f03-040-candidata.md](evidence/f03-040-candidata.md). **F03-041:** la IA ya entra por todas las puertas y no se cubre dentro de fachadas cerradas. Con F03-042 el atasco baja al 4–5 % (era del 13 %) ([detalle](evidence/f03-041-atascos-vega.md)). **Pendiente:** revisión en Unity antes de pasar a `main`.

## Alfa 0.3.0

### Candidata de Pueblo de la Vega

**Jugar** abre el Pueblo de la Vega. El plano nuevo separa la era, la plaza y la huerta, conecta las bases con caminos laterales y deja un callejón rompible como atajo. El mapa grande señala la iglesia, la escuela, el ayuntamiento y el puesto de socorro. El Pueblo de pruebas anterior queda en **Partida personalizada** para comparar recorridos y seguir abriendo guardados.

| Clase por bando en 32v32 | Equipo y función |
|---|---|
| 18 Fusileros | Fusil, pistola C96 y autovendaje. Es el puesto habitual. |
| 4 Apoyos | DP o ZB según bando, pistola y reconstrucción de barricadas. Al apuntar tumbado, baja la dispersión del arma larga. |
| 2 Asaltos | Subfusil, pistola y dos granadas. |
| 2 Sanitarios | Mosquetón, pistola y vendajes. **G** dejando de moverte suelta una caja con tres curas de hasta 20 puntos, solo para aliados y con tope de 75 de vida. Se agota en 24 s o al consumir las cargas. **N** junto a un aliado caído durante tres segundos le devuelve 45 de vida. Cada sanitario puede hacerlo una vez por vida y el mismo caído solo vuelve una vez antes de reaparecer en base. |
| 1 Ingeniero | Carabina, pistola, pala y martillo en el equipo, y una granada para abrir paso. **N** construye sacos desde sus anclajes. |
| 1 Francotirador | Fusil con visor, pistola y prismáticos con **B**. La puntería del jugador se aplica al disparo en el mismo paso del núcleo. |
| 1 Armas pesadas | Ametralladora con trípode, mortero o lanzallamas, a elegir al desplegar, y dos Fusileros de escolta. Escuadra propia, una por bando y solo desde 32 soldados; si cae, su puesto tarda unos 3 min en volver. Las demás cifras de la tabla son anteriores a esta clase. |
| 4 Oficiales | Carabina, pistola y prismáticos con **B**. Cada oficial manda su escuadra y usa las órdenes de sector, seguimiento y plan general. |

Las cajas y reanimaciones están disponibles para el jugador. Los bots sanitarios conservan el vendaje. El guardado de esta candidata es formato 13 y cada campo nuevo se omite al leer guardados de versiones anteriores.

**Prueba corta en Unity.** Entra en una partida nueva. **F6/F7** en cámara libre para ver la calle y la plaza. **F8** entra a la Escuela y **F10** muestra la obra próxima a la Plaza. Pulsa **M** para desplegar otra clase, **X** para ver la C96 y **J** para localizar los edificios. Para comprobar el tiro, prueba un golpe de ratón seguido de un disparo apuntado y usa el visor del Francotirador en primera persona. El disparo sigue usando la simulación horizontal y la cobertura del núcleo.

**Primera medida.** Semillas 1–12, Conquista 32 contra 32. 4–8 en victorias, 6,67 % de media en la columna entera de atasco y 1,17 barricadas rotas por partida. Se conservó la planta con menor atasco de las dos que se compararon. Estas doce partidas completadas son una primera muestra. La revisión de las fachadas, interiores, efectos y sensación de control sigue pendiente en Play.

- **Jugabilidad y presentación.** Entrenamiento con dianas 3D, instructor y vendaje. El despliegue y la reaparición usan las preferencias de función, escuadra y clase. En batalla hay armas con manos y animaciones, soldados articulados, trincheras visuales y adoquines. El perfil recoge medallas y estadísticas por clase.
- **IA.** Conquista, Ofensiva y Asalto se ejecutan sin gráficos. F02-010 reduce las dudas, F02-012 coordina los avances y F02-013 reduce la exposición en las calles de Pueblo. Las variantes, los resultados y el efecto del vendaje sobre el equilibrio están en [AI_BASELINE.md](AI_BASELINE.md).
- **Belchite.** El catálogo histórico y el contraste de fuentes están preparados. El recorte y la fecha jugable siguen por decidir. [Preparación de Belchite](BELCHITE.md) · [Catálogo histórico](HISTORICAL_RESEARCH.md)

## Validación de la candidata

| Comprobación | Estado |
|---|---|
| Pruebas automáticas y compilación contra las firmas de Unity | Pasadas. Ver [VALIDATION.md](VALIDATION.md) |
| Play en Unity 6000.3.23f1 | El registro acredita un arranque en `b3c2325`. El recorrido completo sobre el `develop` actual queda pendiente |
| Ejecutable de Windows | Pendiente. Es el requisito abierto de F01-001 |
| Rendimiento del juego en el PC | Pendiente. El benchmark de simulación se recoge aparte en [PERFORMANCE.md](PERFORMANCE.md) |
| Miras FPS del PR #2 | Pendientes de capturas comparadas en Unity. El parche sigue en borrador |

## Recorrido de prueba en Unity: bloques 1 y 2 y camión (18-12-2026)

**Versión que hay que probar: `develop` con F03-028 y F03-035 integradas.** Incluye el Pueblo renovado, interiores, barricadas, transporte en camión con regreso a base, Belchite provisional, IA a pie, mapa táctico, pistola, Ingeniero y equipo visible por clase. Se han ejecutado pruebas del núcleo, compilación contra las firmas de Unity y partidas autónomas. La revisión visual y sonora sigue pendiente en el editor. Empieza en Conquista 32 contra 32 y sigue el recorrido en orden.

1. **Arranque.** Abrir `game/` desde el `develop` actualizado con Unity 6000.3.23f1 → Play → **Pueblo de pruebas** (Conquista 32 contra 32) → bando Republicanos.
2. **Fotos.** Con la cámara libre o en espectador, pulsar **F6** «Calle» y **F7** «Plaza» y hacer una captura en cada una. *Verificar:* camino de tierra, cal con zócalo, disco de captura, luz, la casa hueca y la barricada naranja en el minimapa.
3. **Controles.** Desplegar como Fusilero.
   - Correr por la calle principal, agacharse, tumbarse y apuntar.
   - *Verificar:* la ayuda inferior muestra las teclas reales, y F2 la reduce u oculta.
4. **Sanitario.** Cambiar a Sanitario en el despliegue y buscar a un compañero herido (cruz roja).
   - Mantener la tecla de vendar 3 s.
   - *Verificar:* el aviso, la barra, el sonido, el brazalete y el mosquetón.
5. **Granada.** Desplegar como Asalto y pulsar **G** mirando hacia la Plaza a dos distancias.
   - *Verificar:* el arco, el reposo con humo, la explosión, el polvo, la sacudida y el contador. La tercera granada no sale.
6. **Casa con dos accesos.** Desde la calle lateral oeste, entre Norte y Plaza, entrar por la **puerta oeste** (x 97, y 49). Recorrer el interior en primera y en tercera persona y salir por la **puerta este** a la calle principal.
   - *Verificar:*
     - El tejado se oculta dentro.
     - Los dinteles y las jambas se ven.
     - No se atraviesan muros visibles ni hay muros invisibles.
     - La cámara no sube por encima de 2,6 m dentro.
7. **Barricada.** Ir con el Asalto al **callejón oeste de la Plaza**, entre las dos manzanas al oeste de ella (x 80, y 62–70). Lanzar una granada a unos 10 m.
   - *Verificar:*
     - El impacto y la rotura, con polvo grande, astillas, escombros planos y el sonido de madera.
     - El modelo cabe en su caja.
     - Se cruza el hueco sin tropezar con nada invisible.
     - **F5/F9** guardar y cargar con la barricada rota.
8. **Rehacerla.** Desplegar como **Apoyo**, ir junto a la barricada rota y mantener la tecla de vendar 5 s, quieto.
   - *Verificar:*
     - La barra, los golpes de martillo y el polvo; el modelo vuelve y el paso se cierra.
     - El aviso «Tu bando ya rehízo esta barricada» al intentarlo otra vez.
     - Con alguien en el hueco no deja.
9. **Bots.** En espectador, seguir con **Tab** a un Sanitario, a un Asalto y a un Apoyo.
   - *Verificar* los motivos «atiende a un herido», «lanza una granada», «rompe una barricada», «espera a que estalle la granada», «se aparta de una granada de los suyos» y, más raro (≈0,1 por partida), «rehace la barricada».

10. **Camión.** En la misma partida, como Republicano, ir detrás de la base, al oeste: es el punto (4, 80) del núcleo. Pulsar **E** para subir; el primero en subir conduce.
    - **W/S** aceleran y frenan (con S parado se va marcha atrás). **A/D** giran.
    - Conducir hacia el este hasta el borde del pueblo, el callejón oeste de la Plaza (≈ 68, 67). Frenar y pulsar **E** para bajar.
    - *Verificar:*
      - el modelo y las ruedas, que giran y viran en el sentido correcto;
      - la cámara de conducción y el velocímetro en km/h;
      - el motor y la puerta;
      - que se para ante muros y soldados sin atravesarlos, y que en marcha no deja bajar;
      - que un compañero que suba viaja sentado;
      - que **F5/F9** en marcha conservan el camión.
    - Si **E** choca con «Cámara libre: subir», reasignarla en Ajustes.
11. **Belchite provisional.** En Partida personalizada, en cámara libre: **F6** (Plaza), **F7** (Patio) y **F8** (Ruinas).
12. **Transporte de escuadra (F03-026), en espectador.** Nueva partida en el **Pueblo de pruebas** (Conquista 32 contra 32), en modo **espectador**.
    1. Mirar el camión republicano detrás de la base, al oeste (≈ 4, 80). Suele salir en el primer minuto o cuando reaparece una escuadra junto a él. El nacional está reflejado al este (≈ 236, 80).
    2. Cuando unos soldados vayan hacia él con el motivo «va al camión», seguir a uno con **Tab**. Seguir al conductor (el primero en subir) permite ver la conducción.
    3. *Verificar,* en este orden:
       - los motivos «va al camión», «sube al camión» y «espera en el camión» (o «espera al volante a su escuadra»);
       - el camión arranca con el motor y el conductor dice «conduce el camión» (o «maniobra con el camión» si da marcha atrás); los demás dicen «viaja en el camión» y van sentados;
       - el camión rodea casas y coberturas por la calle abierta del oeste hasta el borde del pueblo, frente a Norte (63, 47), Plaza (63, 67) o Sur (63, 97);
       - frena («frena para bajar»), los de la caja bajan con el golpe de puerta («baja del camión») y el conductor baja el último, con el camión quieto;
       - la escuadra sigue a pie hacia su sector sin volver a subir;
     - tras completar el desembarco, el conductor vuelve con el camión vacío (punto 20). Si el viaje se corta, baja con la escuadra y el camión queda como un obstáculo que los demás rodean.
    4. Si hay contacto con el enemigo durante el viaje, el camión para y bajan donde esté. Es lo esperado.
    5. **F5/F9** con el camión en marcha: al cargar, el viaje sigue igual.

13. **IA a pie (F03-029): se cubren junto a su puesto.** En **Partida personalizada**: Pueblo de pruebas, Conquista 32 contra 32, modo **espectador**, semilla **61** y el resto por defecto.
    1. Pulsar **F1** para ver el motivo de cada bot cercano.
    2. Llevar la cámara libre al borde nordeste de la **Plaza**, a unos 6 m al este y 5 m al norte del centro del sector.
    3. Entre el segundo 45 y el 70, mirar al **Apoyo** republicano que pelea allí.
    4. *Verificar:* se queda a cubierto («cubre la última posición conocida», «mantiene su puesto», «dispara…») en vez de ir y volver cada 1–2 s entre «avanza…» y «busca una posición protegida».
    5. En general, durante un par de minutos en la Plaza: los bots bajo amenaza se detienen tras muros y esquinas cerca de su sitio y no van y vienen por la calle.
    6. Para comparar con el comportamiento anterior, la misma semilla en el commit `f77011a` muestra el vaivén.

14. **Básicos del jugador (F03-030).** En el **Pueblo de pruebas**, desplegar como Fusilero.
   - Disparar y pulsar **R** justo después del tiro; repetirlo con el arma de cerrojo. *Verificar:* la recarga empieza en cuanto el arma puede, sin repetir la tecla; suena el cerrojo y el HUD dice «RECARGANDO…».
   - Mientras recarga, mirar la mira. *Verificar:* se atenúa y vuelve al terminar.
   - Mantener correr agachado o sin aliento. *Verificar:* la ayuda no dice «corriendo» si no se corre de verdad.
   - Andar, agacharse y tumbarse en primera y tercera persona. *Verificar:* la cámara baja con suavidad y los pasos suenan más suaves cuanto más baja la postura.
15. **Mapa táctico y órdenes desde el mapa (F03-031).** En el **Pueblo de pruebas**, desplegar como **jefe** (★) de una escuadra.
   - Pulsar **J**. *Verificar:* se abre el mapa grande, el soldado se queda quieto, el ratón queda libre y la batalla sigue. Se ven tu escuadra con borde claro, tú en dorado, los camiones, los sectores (disputados con marco que parpadea), los pasos cerrados en naranja y los abiertos con marco verde. En el panel, la orden activa y la leyenda.
   - Pulsar un sector activo. *Verificar:* aviso «Escuadra, al sector X»; el panel dice «Orden: sector X (90 s)» y una línea dorada de puntos va de la escuadra al sector. Probar los botones **Conmigo** y **Plan**.
   - Cerrar con **J** o **Esc**. *Verificar:* el minimapa usa los mismos colores y tiene la misma leyenda debajo; el despliegue (**M**) también. Al capturar, la barra de captura tiene el color de tu bando, no el del enemigo.
   - Desplegar sin ser jefe y pulsar un sector. *Verificar:* «solo el jefe puede dar órdenes». En espectador, **J** muestra los dos bandos y el objetivo de cada escuadra.
   - En Opciones → Controles, cambiar «Mapa táctico» a otra tecla. *Verificar:* la nueva abre el mapa.
16. **Pistola de los bots (F03-032), en espectador.** Partida personalizada: Pueblo de pruebas, Conquista 32 contra 32, modo **espectador**, semilla **61**.
   - Hacia el segundo **247**, seguir a los Nacionales junto al sector **Sur** (cámara libre o **Tab** hasta un Apoyo de la escuadra 2). *Verificar:* con **F1**, el Apoyo dispara desde cobertura con la pistola; si se le sigue, el HUD dice «PISTOLA» y cuenta 8 cartuchos. Hacia el segundo 250 vuelve al fusil ametrallador.
   - Desde F03-033 el bot se ve con la pistola en la mano (punto 17), no con el arma larga.
17. **Pistola del jugador (F03-033).** Partida personalizada: Pueblo de pruebas, Conquista, desplegar como **Apoyo** (o Sanitario).
   - Pulsar **X** (o la rueda del ratón). *Verificar:* el arma larga baja, se ve la pistola y sube; suena un clic; el HUD pone «PISTOLA» y debajo, en pequeño, «X: <arma larga> <cartuchos>». Durante medio segundo no se dispara.
   - Disparar la pistola, tiro a tiro. *Verificar:* el sonido es más seco y corto que el del fusil ametrallador, y el retroceso de la vista, menor. Con el botón derecho se apunta por su alza.
   - Gastar el cargador y recargar con **R**. *Verificar:* sale el cargador por abajo, entra otro y la corredera se monta. Pulsar **X** a mitad de la recarga la cancela.
   - Volver al arma larga con **X**. Repetir en tercera persona (**V**): la pistola va a dos manos, más adelantada.
   - Con un Fusilero o Asalto, **X** no hace nada y la ayuda de controles no lo menciona.
   - Seguir a un bot que saque la pistola (punto 16). *Verificar:* se ve con la pistola, no con el arma larga.
   - En Opciones → Controles, cambiar «Cambiar de arma» a otra tecla. *Verificar:* la nueva la cambia.

18. **Ingeniero y sacos terreros (F03-034).** Partida personalizada: Pueblo de pruebas, Conquista 32 contra 32, modo **espectador**, semilla **61**.
   - Pulsa **F1** y sigue con **Tab** a un Ingeniero cerca de un sector propio. Desde la cámara libre, busca las estacas con cuerda junto a la calle principal.
   - *Verificar:* el Ingeniero se acerca, se queda agachado junto a la obra y aparece el parapeto de sacos con polvo. La calle sigue siendo transitable y los soldados rodean los sacos.
   - En una nueva partida, despliega como **Ingeniero**. Acércate a un anclaje libre y mantén la **tecla de vendar** durante 8 s, quieto. Comprueba el aviso, el progreso, la pala, los sacos y que el mismo punto no se pueda construir otra vez. Con **F5/F9**, guarda y carga cuando esté construido.

19. **Vestimenta y equipo (F03-035).** En espectador, observa las cinco clases de cada bando a unos **30 m** de espaldas y de perfil mientras se mueven. Identifica al Fusilero por el macuto con manta, al Apoyo por la caja, a Asalto por la bolsa baja a la derecha, al Sanitario por la bolsa clara y al Ingeniero por la pala. Acércate y comprueba que las piezas siguen al torso al agacharse y tumbarse. Las referencias están en [HISTORICAL_RESEARCH.md](HISTORICAL_RESEARCH.md#vestimenta-y-equipo-visibles-en-el-pueblo-f03-035).

20. **Vuelta del camión (F03-028).** En espectador, Pueblo de pruebas, semilla **3**, repite el paso 12. Tras un desembarco completo, activa los motivos de IA con **F1** y sigue al conductor con **Tab**. Los pasajeros siguen a pie. El conductor vuelve hacia su base con la caja vacía, aparca, baja y deja el camión disponible para otra escuadra. Comprueba el sonido de la puerta al bajar y que al guardar durante el regreso y cargar, el viaje continúa.

Resultados esperados y límites de cada punto: [VALIDATION.md](VALIDATION.md), secciones F03-011 a F03-034. Las medidas de la IA están en [AI_BASELINE.md](AI_BASELINE.md).

**Primera partida del 17-12:** se han comunicado problemas de lectura del Pueblo y las clases, de miras en la DP y el subfusil y de conducción y visibilidad del camión. El rediseño está descrito en [prioridades](PRODUCT_PRIORITIES.md#revisión-tras-la-primera-partida-del-17-de-diciembre). La partida, build de Windows y benchmark completos siguen pendientes.

**Comprobación de las correcciones:** al desplegar, escoger Asalto y Apoyo republicano y apuntar de pie y tumbado. El punto delantero debe verse entre las orejas del alza del subfusil y por encima del disco de la DP. En el camión, entrar mirando desde un lado. La cámara debe quedar orientada hacia el parabrisas, y A/D deben girar las ruedas y el morro hacia el lado correspondiente al avanzar. Repetir en tercera persona. Las correcciones compilan contra las firmas de Unity. Queda por verlas en el editor.

**Otros puntos pendientes de verificar en el editor:**

- **Pueblo habitable y tirador.** En esta rama de prueba hay seis edificios accesibles, con Escuela al norte, Ayuntamiento al sur y Puesto de Socorro en el lado este, junto a Sur. La iglesia con campanario está al oeste de la Plaza y reutiliza el modelo de Belchite. Es un hito exterior. Busca los cuatro nombres en el mapa grande o los letreros en la calle. Los tejados se mantienen al entrar y salir. En Conquista 32 contra 32 se puede desplegar como Ingeniero en cualquier escuadra y como Francotirador en las de seis. En primera persona, mantén el botón derecho para usar el visor. El reemplazo de las mallas del arsenal por el paquete histórico sigue en preparación.
- **Navegación de la revisión.** En las semillas 57–68, las puertas finales mantuvieron el promedio de la columna entera de atasco en 3,75 %, frente al 4,08 % de la rama de prueba anterior, y el reparto fue 7–5. Es una muestra corta. La primera colocación se descartó por atasco en torno al 13 %. Se movieron los accesos a centros de celda y se separó la entrada de la Escuela de los sacos de Norte.

- **Muebles y construcción del Pueblo.** En Conquista, pasa a cámara libre. **F8** entra a la casa oeste y mira a la mesa. Alrededor están los bancos y la alacena. **F7** muestra la Plaza con dos bancos nuevos al pie de las coberturas. **F10** mira al anclaje de sacos de Plaza. La caja desaparece al construirse el muro. Ninguna de estas piezas decorativas añade colisión.
- **Atrezo de campaña y cabina.** En la misma partida, **F8** muestra el farol sobre la mesa y el barril en el rincón. **F7** muestra los abrevaderos junto a la cobertura. Construye en **F10** para ver el muro de sacos nuevo. Conduce en primera persona y comprueba que la cabina queda libre del arma y la retícula. Al bajar deben volver. Todos estos cambios compilan contra firmas de Unity y quedan pendientes de comprobar en el editor.

- **DP automática.** Despliega como Apoyo republicano. Mantén el botón izquierdo durante un segundo, suelta y comprueba que cesa el fuego. El jugador tiene una cadencia fija de cinco disparos por segundo. El HUD indica el modo y el disco, la palanca y el sonido tienen un pase nuevo. Siete pruebas dirigidas y compilación contra firmas de Unity superadas. Pendiente el aspecto y el sonido en Play.

- Que el tejado de la casa no se estire.
- Que la rueda y la puerta de la barricada estén bien orientadas.
- Que el polvo de la rotura no se recorte en combates muy cargados (tope de efectos).
- Que el mobiliario de la casa no se solape con los soldados.
- Que el morro del camión, corto para respetar la caja de 6 m del núcleo, no quede raro.
- Que el `.meta` escrito a mano para `BattlefieldView.Trucks.cs` se importe bien.
- Que una preferencia de teclas antigua tome **E** para el camión.

- **Revisión 6, Arén** (18-12-2026, rama `fix/revision-jugable-pueblo`).
  - Hecho: planta compartida `aren_layout.inc`, `include` seguro y expandido al guardar; ficha de mapas; río con tres pasos peatonales validados; relieve compartido por visión y presentación; agua y atrezo en Unity; paso de camiones solo por el puente de piedra; 76 cuerpos de edificio, 37 accesibles.
  - Verificado: **145/145 pruebas**, compilación contra firmas de Unity sin avisos y ocho batallas autónomas completas (3–5).
  - Pendiente: revisión visual y sonora de Arén en Unity, especialmente altura, puentes, interiores y duplicados. No es una reconstrucción histórica ni el concepto V2 de 600 m. Ruta y límites: [informe de revisión 6](evidence/revision6-aren.md).

## Bloques siguientes

- **Bloque 2, interiores y destrucción:** hecho en la nube (F03-017 a F03-021). Falta la revisión visual del recorrido anterior.
- **Bloque 3, Belchite y primer vehículo:** el sector provisional de Belchite ya tiene campanario, ruinas y cajas comunitarias CC0. En Partida personalizada usa **F6** (Plaza), **F7** (Patio) y **F8** (Ruinas) en cámara libre. Pendiente de ver en Unity. El camión ya funciona en la nube (F03-022 y F03-023): subir, conducir y bajar, con su presentación en Unity. Los bots ya llevan a su escuadra en camión hasta el borde del pueblo (F03-026). Se ve en el punto 12 y está pendiente de ver en Unity.
- **Bloque A del usuario, IA a pie y combate básico** (17-12-2026): F03-029 corrige el ir y venir entre puesto y cobertura y el Apoyo que da media vuelta al rehacer (punto 13). Sigue F03-030, repaso de movimiento, posturas, apuntado, miras, recarga y sonido.
- **Bloque B del usuario, mapa, minimapa y órdenes** (17-12-2026): F03-031 añade el mapa táctico (**J**) con la planta y la leyenda comunes y las órdenes desde el mapa (punto 15).
- **Bloque C del usuario, armas, clases y vestimenta:** pistola de Apoyo y Sanitario (puntos 16 y 17), Ingeniero con sacos terreros (punto 18) y equipo visible de las cinco clases (punto 19).
- **Reaparición por sectores:** sigue como propuesta, aplazada a petición del usuario.

- **Revisión 5, desarrollo integral** (17-12-2026, rama `fix/revision-jugable-pueblo`).
  - Hecho:
    - munición limitada con caja del Apoyo y recogida de caídos;
    - marcas con Q para todos y órdenes solo para el jefe;
    - ficha de clase en el despliegue;
    - muros y vallas destructibles por estados, con reparación del Ingeniero;
    - Fantasy Town Kit de Kenney (CC0) en muros, vallas y plaza;
    - Pueblo de la Vega rehecho, sin simetría y equilibrado (49 de 96 partidas para la geografía oeste).
  - Pendiente:
    - ver la Vega nueva en Unity;
    - bajar el atasco de la Vega (8,42 %; la anterior daba 6,75 %);
    - Sanitario IA que no rescate bajo fuego directo;
    - Asalto que entre en edificios;
    - más kits CC0 (Nature, Castle, Survival);
    - acabado del bloque D.
  - Recorrido de prueba: [VALIDATION.md](VALIDATION.md#revisión-5-cooperación-marcas-destrucción-y-kenney-town-17-12-2026-rama-fixrevision-jugable-pueblo).

## Siguiente prueba

En Unity 6000.3.23f1, completar el recorrido de arriba y [el recorrido general](VALIDATION.md#recorrido-de-prueba-en-unity). Si funciona, generar el ejecutable desde **Frente 1936 → Compilar para Windows** y ejecutar `BENCHMARK.bat --caso batalla_64_player`. Registrar el commit, la build y el resultado para cerrar F01-001 y retomar F03-001. **F01-001 sigue abierta hasta que se registren el resultado de la prueba, la build y el benchmark.**
