# Pueblo de la Vega · recorrido de Conquista

Este avance parte de `be65ee8` e incorpora los ajustes locales de huellas y guardado de calles. La referencia de diseño es Omer de Enlisted, con una calle principal para vehículos y pasos de flanqueo por patios e interiores. Vega conserva su propia planta y los hitos de pueblo aragonés. [Enlisted · Omer](https://enlisted.net/en/news/show/189-expanding-the-front-line-en/)

- **A pie.** Era → Plaza → patio de labor → casa de labor → Huerta. Los escalones del patio son peatonales. El callejón de la iglesia corta el paso directo con la barricada cerrada y lo recupera al abrirla.
- **Vehículos.** La Ronda enlaza con la Era, gira hacia el sur junto a la Plaza y deja margen al camión antes del vallado de la Huerta. El final queda dentro del sector. La prueba toma los puntos del mismo trazado que dibuja el juego.
- **Interiores.** La iglesia ofrece un paso desde la Plaza al callejón. El ayuntamiento conecta la Plaza con la Ronda. La casa de labor está en el atajo de la Huerta. Los tres declaran su recorrido interior en el escenario.

## Bloque Plaza y bajada a la Huerta

![Planta de la Plaza y la bajada, generada desde el escenario](img/vega_plaza_bajada.png)

Planta de `x 60–140, y 40–145` creada con `py -3 -I tools/plano_escenario.py game/Assets/StreamingAssets/Scenarios/pueblo_de_la_vega.scenario docs/img/vega_plaza_bajada.png 6 60 40 140 145`. Muestra la Ronda en marrón oscuro, los caminos en ocre y los pasos interiores en verde azulado. Las coberturas aparecen en gris claro y la barricada en rojo. **Es un plano generado desde los datos, no una captura de Unity.**

| Zona | Cambio | Dónde se nota |
|---|---|---|
| Iglesia | Muros de sillería y nave de 6,6 m con tejado a dos aguas. El campanario de 4 × 4 m queda fuera del muro norte y es macizo en el núcleo (`wall 97 45 4 4`). Portada enmarcada en revoco claro con óculo. Hay bancos a ambos lados del pasillo y el cruce hacia la puerta del Callejón queda libre. | Se ve por encima de las casas desde la Plaza. Antes, el fuste del campanario era solo imagen y estaba dentro de la nave. |
| Ayuntamiento | Dos plantas de revoco pétreo. El letrero, el balcón con barandilla y el frontón con reloj dan a la puerta de la Plaza. Dentro hay un mostrador, que es una cobertura baja real (`cover 126 91 4 1`), a un lado del vestíbulo. | Antes, el letrero no aparecía porque se buscaba en una pared sin puerta. El balcón miraba a la Huerta y las contraventanas tapaban la puerta lateral. |
| Resto del pueblo | Las casas pasan a cal; el revoco pétreo queda en las fachadas de la Plaza. | La Plaza contrasta con las calles. |
| Ronda | Lleva dos rodadas oscuras a 1,7 m en todas sus calzadas. | Señalan que es una vía de camiones. |
| Atajo peatonal | Siete peldaños con mamperlán, encintado bajo de piedra y un portillo de madera en lo alto de la escalera. | El atajo se reconoce como escalera, no como rampa. |
| Casa de labor | Pasillo de tierra marcado en el suelo, mesa en la esquina norte y sacos con cajas contra el muro este, que son una cobertura baja real (`cover 93 115.5 2.6 1`). | Es un punto de paso y de defensa junto al atajo. |
| Plaza | El pozo se dibuja sobre su cobertura real. El abrevadero de la entrada nordeste usa el modelo existente. Se retiran el abrevadero que caía en la Ronda y el banco que pisaba la calzada. | La calzada queda despejada. |

Todo el mobiliario se coloca con su rectángulo real. Debe quedar fuera de obstáculos y a un cuerpo (0,4 m) de cualquier calle, umbral o paso interior. Solo se reutilizan recursos ya registrados, como las mallas Kenney, la caja, el abrevadero, el letrero, la teja y el revoco. **Coste: 0 €. Arén no cambia.**

## Comprobaciones

- `dotnet test tests/Frente.Core.Tests --filter VegaRouteTests` → **13/13**. Se añadió `InteriorRoutesAreClearAndEachLandmarkOffersLowCover`.
- `dotnet test tests/Frente.Core.Tests` → **158/158**.
- `dotnet build tests/Unity.CompileCheck` → **0 errores, 0 avisos**. No es una validación en Unity.
- La colocación de bancos, mesas, cajas y del atrezo de la Plaza se probó con una prueba temporal que replica `VegaFurnitureFits` sobre el mundo real. Ningún mueble colocado toca un recorrido. La prueba no se guardó.
- `dotnet run -c Release --project src/Frente.Headless -- <escenario> 57 6`, con el escenario de `90d1c92` y con el nuevo:

| | Victorias 0–1 | Atasco medio | Dentro de casas (s/bot·min) |
|---|---|---|---|
| `90d1c92` | 5–1 | 11,7 % (12, 13, 12, 11, 10, 12) | 1,50 |
| Este bloque | 4–2 | 11,7 % (15, 12, 11, 9, 12, 11) | 1,64 |

Las seis batallas terminan en ambos casos. Con seis partidas no se puede afirmar una mejora de navegación ni de equilibrio.

## Ruta corta en Unity

Abre `game/` en Unity 6000.3.23f1, sin errores en Console, y lanza **Pueblo de la Vega 32 contra 32 · Conquista**. Anota el commit. Repite las tomas con la misma orientación en cada revisión.

| Tecla | Punto | Qué mirar |
|---|---|---|
| F6 | Plaza, `(109, 81)`, 1,70 m sobre el suelo, rumbo 188° | La iglesia de piedra con el campanario por encima del tejado. Gira a la derecha: el ayuntamiento debe mostrar el letrero legible, sin texto invertido, el balcón y el reloj hacia ti. Entra por su puerta, rodea el mostrador y sal por la puerta lateral a la Ronda sin chocar con nada visible. |
| F8 | Iglesia, `(106, 55)` | El pasillo de losas, los bancos fuera del paso y la puerta este hacia la barricada. Comprueba que no se ve el campanario dentro de la nave. |
| F10 | Bajada a la Huerta, `(79, 105.5)`, 1,70 m sobre el suelo, rumbo 14° | El portillo y los peldaños. Baja hasta la casa de labor, cruza su interior por el pasillo de tierra hasta la salida este y agáchate tras los sacos. Desde la Plaza, sigue luego la Ronda: las rodadas deben distinguirla del atajo. |

Pendiente: guardar capturas reales de F6, F8 y F10, y comprobar en Play la conducción de la IA, el desembarco y el regreso del camión. Las pruebas de .NET no demuestran el aspecto, la orientación del letrero ni la ausencia de huecos en los recrecidos de muros.

## Pase visual de la Vega completa

Aplicado sobre `develop` en `f01a04c`. Conquista y Ofensiva reutilizan la misma presentación.

| Zona | Qué revisar en Play |
|---|---|
| Acceso oeste y Era | Desde la base oeste, seguir las rodadas hasta la era empedrada. El carro y la paja quedan a un lado de la calzada. |
| Corrales, escuela y cortijo | Recorrer el norte desde el acceso oeste hasta el cortijo oriental. Comparar cal y revoco ocre, zócalos y tejados. Entrar en la escuela por la puerta señalizada. |
| Plaza y callejones | Con F6 en cámara libre, verificar el adoquín junto al pozo, la lectura de la portada y los pasos limpios desde la Plaza al Callejón. |
| Patios, Ronda y Huerta | Con F10, seguir el atajo peatonal por el portillo y la casa de labor. Pasar por las hortalizas bajas hasta el puesto de socorro. Repetir la bajada en camión por la Ronda. |
| Acceso este y horizonte | Con F7, comprobar que el olivar y el secano encuadran el pueblo y que los desembarcos y los caminos se distinguen. Bajar a pie y comprobar visibilidad a ras de suelo. |

Las ocho parcelas, los cultivos y los acabados son de presentación. La textura del terreno se genera una vez y las piezas estáticas usan la agrupación por material existente. Se reutilizan las texturas y mallas ya registradas.

Verificado en una copia del commit: 172/172 pruebas del núcleo, `Unity.CompileCheck` sin errores ni avisos y compilación contra las bibliotecas instaladas de Unity 6000.3.23f1 sin errores (un aviso preexistente en `HeldWeapon`). Pendientes la revisión en Play, la comparación de capturas a pie y la medición de rendimiento.

## Vega entera (F03-044)

Entrada este, Ofensiva con objetivos sostenidos y coberturas por zona. Antes y después por semilla, y ruta de Play: [f03-044-vega-mapa-completo.md](evidence/f03-044-vega-mapa-completo.md).

## Segunda pasada · calles e interiores de escala multijugador

Parte de `25898a0`. La calle este y las fases de Ofensiva del bloque anterior siguen siendo la base del mapa. Referencias y decisiones de diseño en [Diseño de mapas multijugador](research/diseno-multijugador-vega.md).

- **Calzada principal.** Era, Plaza, calle este y Ronda siguen admitiendo vehículos. Los pasos laterales forman recorridos peatonales alrededor del casco.
- **Camino de los Corrales.** Desde la Era se enlaza con la escuela y el Callejón de la Iglesia. El recorrido sigue al cortijo y entra por el taller a la calle este. El cortijo tiene dos puertas, piso de tierra y un pesebre que actúa como cobertura.
- **Senda de la Acequia.** Desde la Era baja por los corrales del oeste hasta el pasaje de la Casa de Labor y la Huerta. Desde la Ronda, el patio y la almazara ofrecen un regreso a pie a la calle este. La almazara tiene suelo de piedra y una prensa sobre la cobertura del núcleo.
- **Taller.** Tres accesos, suelo de tablas, banco de trabajo, puerta pintada y alero bajo. En un ensayo, el taller pegado a la manzana concentró los atascos en Conquista. Separarlo y abrir una salida norte corrigió la mayor parte del problema.

### Simulación comparada

| Medida | Base `25898a0` | Esta revisión |
|---|---|---|
| Conquista, semillas 57–68, victorias 0–1 | 7–5 | 7–5 |
| Ofensiva, semillas 57–68, victorias 0–1 | 8–4 | 6–6 |
| Ofensiva, semillas 69–74, victorias 0–1 | 5–1 | 5–1 |
| Conquista, semillas 57–62, decisiones de viaje sin progreso | 4,89 % | 5,09 % |
| Ofensiva, semillas 57–62, decisiones de viaje sin progreso | 5,50 % | 5,76 % |

En Ofensiva, el despliegue defensor de la Plaza pasó de x=160 a x=148 en la manzana oriental. Con las entradas nuevas, dejarlo en x=160 dio 11–1 al atacante en las primeras doce semillas. Se mantienen los 30 s de captura sostenida y los refuerzos. En la variante final el camión atacante promedió 0,17 llegadas por partida en doce semillas. Sigue pendiente resolver ese desembarco.

### Comprobación en Unity

1. **F7.** Ubica las dos calzadas y comprueba que las sendas norte y sur vuelven a la calle oriental.
2. **Desde la Era.** Gira al norte por los corrales, pasa por el Callejón de la Iglesia y atraviesa el cortijo en dirección al taller. Sal por el banco de trabajo hacia la calle este. Comprueba que se distingue el acceso de la tercera puerta.
3. **Desde la Huerta.** Vuelve por la Ronda hasta el patio de la almazara. Entra por el oeste, rodea la prensa y sal hacia la calle este. Repite a pie desde la Era por el pasaje de labor.
4. **F6 y F10.** Revisa el aspecto desde el suelo, el contraste de los tres interiores nuevos y la continuidad visual de adoquines, tierra y umbrales. La comprobación de Play sigue pendiente por ADR 0005.

## Revisión 10: casas asentadas y cubiertas

Terrazas bajo las casas de la ladera, muros y tejados a cota, planta alta en 9 casas y techo interior. Detalle por edificio y ruta de Play: [vega-revision10-casas.md](evidence/vega-revision10-casas.md).
