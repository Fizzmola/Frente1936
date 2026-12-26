# Relevo

> Si este documento difiere de Git, prevalece Git.

- **Arén v2, grande y pequeño (25-12-2026). CANDIDATA para jugar** en `task/aren-v2`: **seguir desde aquí**. Dos mapas nuevos con su Ofensiva; los de siempre no cambian. Combate, escuadra, tiempo, blindado y antitanque, incendios, tocados y materiales. Guardado en versión 29. Plaza, fuente y valle siguen por debajo de 60 FPS a 1440p. Segunda tanda: los v2 empiezan con el pueblo castigado (orden `guerra`), columnas de humo, clase pesada más rápida y arreglo del humo y fuego que desaparecían en el mapa grande. Cierre con el mortero sin reproducir. Falta jugarlo a mano y oírlo. Tercera tanda: 14 de los 16 recursos CC0 de Poly Haven aprobados por el usuario, en muros, calles, barro, hoyos, escombros, cajas, toneles, peñas y cielos de los v2; mismo rendimiento. Para rehacerlos: `tools/recursos/descargar_polyhaven.py` y `Frente.Editor.PolyHavenImportador.Todo`. Cuarta tanda (26-12-2026): árboles de rama menuda, hierba en corros, terreno, fachadas, sacos e iglesia por dentro; 4-13 % más de coste, 30-33 FPS con la resolución interna al 60 %. Quinta tanda (26-12-2026): IA con puntería y movimiento más humanos, hoyos y brechas rehechos, y caras, cuello, pelo y tela de los soldados (reimportar con `Frente.Editor.GaleriaImportador.SoldadosYConstruir`; `FRENTE_SOLDADOS=Fusilero,…` limita a unos pocos). No integrar en `develop` ni `main`. [Detalle](evidence/aren-v2.md).

- **Arreglos tras la revisión de soldados y vehículos (25-12-2026). CANDIDATA para jugar** en `task/pista-avion-tanque`: **seguir desde aquí**. Manos que agarran cada arma, lanzacohetes al hombro, tirantes y manta rehechos, casco sin costura, mirada, portada que alterna bandos y seis vehículos en llano. 476/476. Tras traerla, reimportar los soldados con `Frente.Editor.GaleriaImportador.SoldadosYConstruir`. Falta jugarlo a mano. No integrar en `develop` ni `main`. Detalle: [arreglos-revision-soldados.md](evidence/arreglos-revision-soldados.md).

- **Soldados y caras rehechos (25-12-2026). CANDIDATA para jugar** en `task/pista-avion-tanque` (une `31667fc` de `task/aren-salidas-pequenas`). Tras traerla, reimportar los soldados con `Frente.Editor.GaleriaImportador.SoldadosYConstruir`. Cabezas, cuerpo y manos nuevos en todos los mapas, y retratos de clase nuevos, uno por bando, en menú y despliegue. 476/476 pruebas. Falta jugarlo a mano, ver las recargas en movimiento y compilar con 6000.3.23f1. No integrar en `develop` ni `main`. [Detalle y límites](evidence/soldados-caras/README.md).

- **Arén: texturas propias, modelos y fachadas (25-12-2026). CANDIDATA para jugar** en `task/aren-salidas-pequenas` (sobre `7aaea26`). Texturas nuevas, acabado de vehículos y ropa, y casas rematadas según una foto de la Plaza Mayor. 467/467 y FPS sin diferencia clara. Falta jugarlo a mano. No integrar en `develop` ni `main`. [Detalle y límites](evidence/aren-texturas-modelos/README.md).

- **Unión con los aviones de la IA, hoyos que se hunden y menos tirones (25-12-2026). CANDIDATA para jugar** en `task/pista-avion-tanque` (une `7aaea26` y `d15a54c` de `task/aren-salidas-pequenas`): guardado en versión 27. Refuerzos: `aren_grande` 225 y 400; `aren_grande_ofensiva` 205 y 320. Los árboles caen en todos los mapas (imagen). Unos 54 FPS de media en la gráfica integrada (fuente y valle, poco más de 30). Falta jugarlo a mano y compilar con 6000.3.23f1. No integrar en `develop` ni `main`. [Detalle](evidence/union-hoyos-tirones.md).

- **Bandera y cañón del castillo, y Asalto por sectores en Arén grande (25-12-2026). CANDIDATA para jugar** en `task/pista-avion-tanque`: Quien tiene la bandera del castillo tiene un cañón en el borde que mira al pueblo; lo usan jugador e IA. Mapa nuevo `aren_grande_ofensiva`: defiende la República, siete sectores de uno en uno. Guardado en versión 26. Refuerzos de `aren_grande`: 315 y 285. Falta jugarlo a mano y compilar con 6000.3.23f1. No integrar en `develop` ni `main`. [Detalle](evidence/castillo-canon-asalto.md).

- **Arén: caminos, aviones y tanques de la IA, más destrucción y pueblo más fiel (25-12-2026). CANDIDATA para jugar** en `task/aren-salidas-pequenas` (une `419ded7`): Cuatro caminos nuevos de vehículos en `aren_grande`; la IA pilota aviones y conduce tanques; avión con más vida (420) y 6 bombas; tapias, trastos, tumbas y casas que se rompen; fuente vieja, cementerio y polideportivo rehechos; calles, árboles y luz mejorados. Guardado versión 26. Al unir: `task/pista-avion-tanque` está cambiando los mismos archivos (bandera del castillo y Asalto por sectores). Falta jugarlo a mano. No integrar en `develop` ni `main`. [Detalle, medidas y límites](evidence/aren-caminos-destruccion/README.md).

- **Salidas cortas en Arén pequeño (25-12-2026). CANDIDATA para jugar** en `task/aren-salidas-pequenas` (sobre `c25227c`): `aren_real` y `aren_1936` salen de unos 50 m, como el mapa grande; la Ofensiva no cambia. 16 batallas por versión (republicanos–nacionales): `aren_real` de 4–12 a 8–8; `aren_1936` de 4–12 a 2–14, pendiente de equilibrar. Pruebas 464/465: falla `FleetBattleTests` con `aren_grande`, ya fallaba en `c25227c` (la prueba reserva 4 clases de vehículo y hay tanques). `plano_aren.py` dibuja cuadrícula (`--rejilla`) y zonas de salida. Falta jugarlo en Unity. Pendiente: trazado de la carretera desde la salida republicana.

- **Pistola, mortero y mapas con zoom (25-12-2026). WIP para jugar** en `task/mortero-mapa-tira` (sobre `cc96e6e`). La tira amarilla eran cartuchos apilados sin fin sobre el cargador (`Gunsmith.Municiona` se repetía en cada fotograma); el mortero se ve en brazos y montado en primera persona; los mapas táctico, de tiro y de despliegue se abren cerca y tienen zoom (`Hud.Zoom.cs`). Capturas: `Frente1936.exe -pantallas DIR -escenario aren_grande -clase 7 -variante 1 -mortero`. Compila con Unity 6000.7.1f1; falta jugarlo a mano y unirlo a `task/pista-avion-tanque`.

- **Gráficos en los demás mapas (25-12-2026). CANDIDATA para jugar** en `task/pista-avion-tanque`: **seguir desde aquí**. Fotos y relieve en casas y suelo, árboles de hojas y hierba en todos los mapas que no son Arén (`Obra.shader`, `BattlefieldView.Obra.cs`). Cuesta algo de FPS por las hojas. Falta jugarlo a mano y medir con el PC libre. No integrar en `develop` ni `main`. [Detalle](evidence/graficos-modernos.md).

- **Gráficos: luz, materiales y vegetación (25-12-2026). CANDIDATA para jugar** en `task/pista-avion-tanque`: **seguir desde aquí**. Sombras de nubes, revelado de película, chapa con desgaste, suelo con relieve y árboles con ramas. Mismos FPS que antes, dentro del ruido. Falta jugarlo a mano, repasar `tools/visor` y compilar con 6000.3.23f1. No integrar en `develop` ni `main`. [Detalle](evidence/graficos-modernos.md).

- **Pistas, tanque y avión que combaten, antitanque y destrozos (25-12-2026). CANDIDATA para jugar** en `task/pista-avion-tanque`: **seguir desde aquí**. Una pista por bando junto a su salida, zonas de salida exclusivas, vehículo elegible al desplegar, ingeniero con lanzacohetes y minas, casas que caen, árboles que se parten y hoyos. La IA conduce tanques; no pilota aviones. Refuerzos de `aren_grande`: 330 y 270. Falta jugarlo a mano y compilar con 6000.3.23f1. No integrar en `develop` ni `main`. [Detalle](evidence/pista-avion-tanque.md).

- **Armas, movimientos y escuadra de armas pesadas (24-12-2026). CANDIDATA para jugar** en `task/armas-y-escuadra-pesada` (sobre `eebeb07`). 25 errores corregidos y escuadra única por bando (especialista y dos fusileros). Segunda pasada: 21 errores de animaciones y modelos corregidos (solo presentación). 447/447 pruebas y compila con Unity 6000.7.1f1. **Falta jugarla a mano** y compilar con 6000.3.23f1. No integrar en `develop` ni `main`. [Detalle y límites](evidence/armas-y-escuadra-pesada.md).

- **Arén: un solo mapa grande con Sobrecastell y Berganuy (24-12-2026). WIP para jugar** en `task/aren-calidad-rendimiento`. `aren_grande` (4660 × 2340 m, seis banderas) sustituye a `aren_sobrecastell` y `aren_berganuy`; el mapa pequeño sigue siendo `aren_real`. Nacional con rayas y gasolinera, fuente vieja con lavadero y puente, Sobrecastell rehecho y una escuadra por bando dedicada a los pueblos lejanos. Guardado en versión 23. Optimizado sin quitar nada: de 61 a 65 FPS de media y 300 MB menos. Siguiente: bajar mallas y texturas (el proceso ocupa 4,35 GB). Falta jugarlo a mano y compilar con Unity 6000.3.23f1. [Detalle y lo que no cumple](evidence/aren-grande/README.md).

- **Arén: Berganuy, vehículos y tercera pasada de Sobrecastell (24-12-2026). WIP para jugar** en `task/aren-calidad-rendimiento`. Mapa nuevo `aren_berganuy` (4230 × 890 m); camiones, coches, motos y bicicletas que usan los dos bandos (parte de F07, adelantada por el usuario); arroyo, tres caminos y muros con sentido. Falta jugarlo a mano y compilar con Unity 6000.3.23f1. [Detalle y lo que no cumple](evidence/aren-sobrecastell/README.md).

- **Arén: pueblo entero, carga por zonas, armas nuevas y mapa jugable hasta Sobrecastell (24-12-2026). WIP para jugar** en `task/aren-calidad-rendimiento`. El usuario aprobó la Plaza Mayor y pidió el resto. Segunda pasada hecha: Sobrecastell con casas y calles, árboles, balcones, sombras con penumbra y 44 armas revisadas. Siguiente: que lo juegue; después, equilibrar el mapa grande (el norte gana 7 de 8). [Detalle, medidas y lo que no cumple](evidence/aren-sobrecastell/README.md); [Plaza Mayor](evidence/plaza-mayor/README.md)

- **Arén: calidad gráfica y rendimiento (23-12-2026). EN CURSO (WIP)** en `task/aren-calidad-rendimiento` (sobre `bbb81f7`). Hechos soldados, vegetación en menos llamadas, picos de rutas, aspecto, ajustes, banco de medidas y parte baja con una vega de cultivos y campamentos inventados, soldados, armas, materiales y luz con más definición, dibujo más rápido sin quitar nada (lo tapado por casas no se dibuja, resolución interna automática), y fachadas, muros, caras e iglesia de San Martín (con escalinata y soportales en su plaza), Plaza Mayor, calles y arco del castillo rehechos con el pueblo real como referencia. Compila y arranca con Unity 6000.7.1f1; falta compilar con 6000.3.23f1 y medir en el PC de referencia. **No integrar en `develop` ni `main`.** [Encargo, mediciones, lo pendiente y por dónde seguir](evidence/aren-calidad-rendimiento.md)

- **Bloque 4, primera parte, y cierre del bloque 3 (23-12-2026). CANDIDATA para jugar** en `task/mapas-bloque3-calidad`: territorio con más peso en Conquista, rutas repartidas sin tirones en Arén, soldados por bando, interiores, polvo y sonidos. 261 pruebas dirigidas. **Falta compilar, ver y oír en Unity.** Siguiente: que el usuario elija ampliaciones. [Detalle y orden propuesto](evidence/bloque4-equilibrio-rendimiento.md)

- **Bloque 3: jugabilidad y calidad audiovisual (23-12-2026). CANDIDATA** en `task/mapas-bloque3-calidad` (sobre `079034a`): rendición visible, cámara, primera persona, sonido, estadísticas en el guardado, pantalla de mapas y Pueblo Mediterráneo. 133 pruebas dirigidas y compilación contra Unity 6000.3.23f1. **Falta verlo y oírlo en Unity.** [Detalle, lo no hecho y lista de comprobación](evidence/bloque3-jugabilidad-audiovisual.md).

- **Bloque 2: mapas e IA (23-12-2026). CANDIDATA** en `task/mapas-ia-bloque2` (sobre `08b35cc`): Arén en cuatro variantes, Comarca, Vega y Mediterráneo corregidos, mapas clasificados en el menú e IA con ánimo, rendición y menos vueltas. Pasa toda la serie de pruebas y compila contra las firmas de Unity. **Falta verlo en Unity.** [Detalle y lista de comprobación](evidence/bloque2-mapas-ia.md).

- **Bloque 1: motor de mapas y auditor (23-12-2026). CANDIDATA** en `task/mapas-motor` (une `2908880` y `c769b14`). [Detalle y pendientes](evidence/mapas-motor.md).
  - Los tres tipos de edificio responden igual a qué es interior, macizo, patio, ruina o pasadizo (`Edificios.cs`, `World.RecintoAt`). La Comarca ya tiene interiores para la IA, el mortero y las apariciones.
  - Auditor común: `dotnet run -c Release --project src/Frente.Headless -- auditar game/Assets/StreamingAssets/Scenarios --antes develop`. Los 18 mapas, sin fallos graves.
  - Corregidas puertas con poste invisible o demasiado estrechas en la Comarca, y fincas cerradas en Arén.
  - Pasadas 204 pruebas dirigidas, no la serie completa. Compila contra las firmas de Unity. **Falta verlo en Unity.**

- **Arén hasta la N-230 y rehecho gráfico (23-12-2026). CANDIDATA** en `task/aren-nacional-y-graficos` (sobre `afd8a3f`): 1130 × 890 m, todos los edificios del Catastro, colegio, materiales fotográficos, vegetación y luz nuevas. 381/381 pruebas y 32 batallas 14–18. **Falta compilar, ver y medir FPS en Unity.** [Detalle](evidence/aren-grafica/README.md).

- **Revisión visual de la candidata (23-12-2026).** Arreglos de HUD, shader de cámara, letras de sector, cámara de la Vega e imágenes de armas; 373/373. **Falta compilar en Unity.** [Detalle](evidence/revision-visual-2026-12-23.md).

- **TODO REUNIDO (23-12-2026). CANDIDATA para jugar** en `fix/revision-jugable-pueblo`, carpeta principal `Frente1936`: armas, soldados, casas, Arén, IA nueva, armas de apoyo, galería, Comarca corregida y casas repuestas de Arén. Sustituye como punto de partida a `task/mapa-aren-real`, `task/mapa-pruebas-edificios`, `task/candidata-galeria-apoyo`, `fix/revision-comarca-ruido` y `fix/revision-aren-real`. **Sin compilar ni ver en Unity.** [Detalle](evidence/candidata-reunida-2026-12-23.md).

- **Galería y armas de apoyo reunidas. CANDIDATA** en `task/candidata-galeria-apoyo`: une `1c9049b` y `33f5d93` (Comarca corregida) y lleva a la galería de modelos las llamas, el mortero y las explosiones nuevas (`GaleriaFuego.cs`). 358 pruebas y compilación contra los ensamblados de Unity 6000.3.23f1 sin errores; **sin ver en Unity**.

- **IA más suelta y armas de apoyo. CANDIDATA** en `task/ia-y-armas-de-apoyo` (sobre `d536913`): menos amontonamiento y huidas, mortero con mapa de tiro, ametralladora con trípode, lanzallamas y explosiones nuevas. 344/344 en .NET; pendiente de jugar en Unity. [Detalle](evidence/ia-y-armas-de-apoyo.md).

- **Comarca y ruido del menú. CANDIDATA** en `fix/revision-comarca-ruido` (sobre `4ebbc79`): eco repetido, edificios, arroyo y acequia. Pendiente de ver y oír en Unity; el atasco de bots baja del 33 % al 2 %, y los bandos quedan igualados (135–120 en 256 batallas). [Detalle](evidence/revision-comarca/README.md).

- **Arén real, mapa nuevo. CANDIDATA** en `task/mapa-aren-real` (sobre `c7a1857`): el casco con plantas, calles y relieve medidos. Verificado en .NET y en Unity con capturas; pendiente el recorrido a mano. [Detalle](evidence/aren-real.md).

- **Vega, rutas e interiores de escala multijugador.** Continuación local sobre F03-044. Dos flanqueos y tres interiores transitables. Pendiente el recorrido visual en Play. [Detalle](VEGA_RECORRIDO.md#segunda-pasada--calles-e-interiores-de-escala-multijugador).

- **Pase visual de la Vega completa.** Era, Plaza, Ronda, Huerta, corrales y accesos en Conquista y Ofensiva. Verificados .NET y ensamblados de Unity 6000.3.23f1. Pendiente el recorrido visual en Play. [Detalle](VEGA_RECORRIDO.md#pase-visual-de-la-vega-completa).

- **Tarea actual: F03-046, Vega revisión 10. HECHA** en `task/vega-casas-rehechas` (sobre `e805f86`): terrazas en el núcleo, casas niveladas, cubiertas a cota, alturas distintas y techo interior. [Detalle por edificio y ruta de Play](evidence/vega-revision10-casas.md). El encargo llegó truncado; queda por confirmar lo que faltaba. `main` y `develop` esperan aprobación.
- **Anterior: F03-044, Vega entera. HECHA** en `task/vega-mapa-completo` (sobre el pase visual `2c5bf61`). Calle de entrada este, `hold 30` en la Ofensiva y coberturas en la era, la calle este y la Huerta. Resultados y ruta de Play: [f03-044-vega-mapa-completo.md](evidence/f03-044-vega-mapa-completo.md). `main` espera tu aprobación.
- **Informe de la sesión del 18 al 20 de diciembre:** [INFORME_SESION_2026-12-18_20.md](INFORME_SESION_2026-12-18_20.md). Siguiente: revisión en Unity, después `INTEGRATE.bat` y F03-044.
- **F03-043:** diagnóstico de indecisión (métrica). Sin cambios de juego.
- **F03-042, roces en esquinas. HECHA e integrada en `develop`.** Atasco de la Vega: Conquista 4,2 % y Ofensiva 4,8 %. Asalto 10 contra 10 con 50 refuerzos y 10 min: el ataque gana 10/30. [Detalle](evidence/f03-042-roces-esquinas.md).
- **Anterior: F03-041, atascos de la Vega.** Puertas transitables en la rejilla, fachadas cerradas macizas, coberturas sin amontonarse; atasco Conquista 6,3 % y Ofensiva 9,1 %, ambas 3–3 en 6 semillas. [Detalle](evidence/f03-041-atascos-vega.md).
- **Anterior: F03-040, CANDIDATA.** Vega en Ofensiva, combate, escuadras y dos armas. Implementada y probada en .NET; **pendiente de Unity**.
  - **Rama:** `task/F03-040-candidata-enlisted`, desde `286da36`. El commit de referencia es el último de la rama.
  - **Para jugarla:** abre `C:\Users\<usuario>\Documents\Frente1936-vega\game`. El menú debe decir **Alfa 0.5.0 · CANDIDATA F03-040**.
  - **Evidencia, resultados y ruta en Unity:** [f03-040-candidata.md](evidence/f03-040-candidata.md).
  - **Pruebas:** 168/168, CompileCheck 0 avisos. Seis pruebas dirigidas en `CandidateTests.cs`. Batallas cortas: Conquista 2–1 y Ofensiva 1–2, con atasco del 12 al 15 %.
  - **Decisiones:** la escopeta es solo del jugador; las casas sin función son fachadas cerradas; las apariciones nunca caen dentro de una casa (cambio del núcleo).
  - **Siguiente:** revisión en Unity con la ruta. Si se aprueba, integrar la cadena en `develop`.
  - **Copia principal:** conserva sus cambios locales sin guardar en `fix/revision-jugable-pueblo`.
- **Tarea anterior:** F03-039, cerrojo y recarga grabados de fusil y subfusil. Implementada; **pendiente de escucharla en Unity**.
  - **Rama:** `task/F03-039-recarga-cerrojo`, desde `5651d56`. Cadena sin integrar: Vega → F03-036 → F03-037 → F03-038 → F03-039.
  - **Qué cambia:** el cerrojo del fusil suena entre disparos y la recarga tiene sus golpes: peine en el fusil, cargador y montar en el subfusil. Cada pico cae en su fase de `Gunsmith.Work`, con el reloj de la animación, y se cancela si se corta la recarga o muere el soldado. Las grabaciones son CC0 de SpringySpringo y BMacZero; la biblioteca de los disparos no trae recargas.
  - **Revisión de Codex:** sin duplicados. El cierre se retrasó tras su aviso. Queda como limitación que un corte ya empezado no se puede interrumpir.
  - **Evidencia y ruta:** [f03-039-recarga-cerrojo.md](evidence/f03-039-recarga-cerrojo.md).
- **Tarea anterior:** F03-038, disparos grabados del resto del arsenal. Implementada; **pendiente de escucharla en Unity**.
  - **Rama:** `task/F03-038-sonido-resto-armas`, encima de F03-037. Las cuatro ramas de esta sesión van encadenadas (Vega → F03-036 → F03-037 → F03-038) y ninguna está integrada.
  - **Qué cambia:** el mosquetón suena con un Springfield 1917, el DP y el ZB 26 con un AK-47 tiro a tiro y la pistola con un Colt 1911. Todas las armas tienen ya grabación CC0, también en manos de los bots. Las aproximaciones están documentadas.
  - **Evidencia y ruta:** [f03-038-sonido-resto-armas.md](evidence/f03-038-sonido-resto-armas.md).
  - **Siguiente:** escuchar y ajustar volúmenes por arma. Luego, recarga y cerrojo grabados, que siguen sintetizados.
- **Tarea anterior:** F03-037, disparos grabados de fusil y subfusil. Implementada; **pendiente de escucharla en Unity**.
  - **Rama:** `task/F03-037-sonido-fusil-subfusil`, desde `a01235e` (F03-036). Ninguna de las tres ramas de esta sesión está integrada en `develop`.
  - **Qué cambia:** el fusil suena con un Mosin Nagant y el subfusil con un Carl Gustav M45, ambos grabados y CC0. Hay toma cercana (a menos de 30 m o tuya) y de media distancia, dos variantes de cada una, también para los bots. La síntesis sigue como respaldo. Retroceso y daño no cambian.
  - **Evidencia y ruta en Entrenamiento:** [f03-037-sonido-armas.md](evidence/f03-037-sonido-armas.md). Licencia y hashes en `ASSET_LICENSES.md`.
  - **Siguiente:** escuchar y ajustar volúmenes. Después, grabaciones para el fusil ametrallador, el mosquetón y la pistola; la misma biblioteca tiene candidatas, como la pistola 1911, que es una aproximación.
- **Tarea anterior:** F03-036, sensación de armas. Implementada y probada en .NET; **pendiente de Unity**.
  - **Rama:** `task/F03-036-sensacion-de-armas`, encima de `task/vega-recorrido-enlisted`; ninguna de las dos está integrada en `develop`.
  - **Qué cambia:** cada arma tiene subida, desvío, vuelta automática, estabilidad tras el disparo y recuperación. El subfusil (25→60 m, 70 %), la pistola y el fusil ametrallador pierden daño con la distancia. La orden `handling` del escenario guarda el perfil; las armas sin perfil conservan la regla anterior.
  - **Resultados:** núcleo 162/162 y compilación de Unity con 0 avisos. Asalto 10 contra 10: el ataque gana 5/30, igual que antes. Vega 57×6: 4–2, atasco del 10,8 %. Belchite: decisiones en interiores 252 frente a 380 de media en 6 semillas, con dispersión de 93 a 676; sin conclusión.
  - **Ruta corta en Unity:** abre Entrenamiento y dispara con fusil, subfusil, fusil ametrallador y pistola (**X**). El cerrojo debe subir unos 3° y volver más de la mitad solo. La ráfaga sube poco, acumula y vuelve un tercio. Tumbado y agachado patea menos.
  - **Siguiente bloque de armas:** sonido grabado CC0 que sustituya a la síntesis, con licencias en `ASSET_LICENSES.md`. Después, modelos y armas nuevas.
- **Bloque anterior:** Plaza y bajada a la Huerta de la Vega. Implementado y probado en .NET; **pendiente de Play**.
  - **Agente:** Claude Code, sesión interactiva en un worktree aparte.
  - **Rama:** `task/vega-recorrido-enlisted`, desde `90d1c92`.
  - **Cambios:** iglesia de sillería con campanario macizo fuera de la nave; ayuntamiento de dos plantas con letrero, balcón y reloj hacia la Plaza; mostrador y sacos como coberturas reales; recorridos interiores declarados; rodadas en la Ronda; escalera con portillo.
  - **Evidencia y ruta corta:** [VEGA_RECORRIDO.md](VEGA_RECORRIDO.md).
  - **Resultados:** 13/13 en Vega, 158/158 en el núcleo y compilación de Unity con 0 avisos. Las 6 batallas sin interfaz terminan con el mismo atasco medio que `90d1c92` (11,7 %).
  - **Siguiente acción:** en Unity, F6 → ayuntamiento → F8 → F10 con capturas reales. Después, conducción de la IA, desembarco y regreso del camión.
  - **Copia principal:** conserva los cambios locales sin guardar de `fix/revision-jugable-pueblo`. Este bloque no los toca.
- **Tarea / estado anterior:** Revisión 8 de Vega cerrada y sincronizada; bloque pequeño de recursos visuales preparado, pendiente de revisión real en Unity
- **Último agente:** Kimi (sesión interactiva local)
- **Rama:** `fix/revision-jugable-pueblo`
- **Checkpoint de Vega:** `624db60b5298ba82eb9b7fecdc83f49455293737`, local y remoto comprobados; incluye planta, relieve y evidencia de atascos
- **Bloque visual:** `002916c12facaa8141666e0bba295443bb747468`, subido y SHA local/remoto comprobado; implementación pendiente de revisión en Unity
- **Objetivo:** Aplicar teja y revoco CC0 a la Plaza y evaluar en Unity una camioneta Grab3D adaptada visualmente, sin alterar transporte, colisiones, Arén ni las reglas.
- **Resumen:** Dos mallas OBJ de carrocería/portón, 14.469 triángulos; texturas oliva y madera; ruedas y asientos ajustados a los datos del GLB; reserva procedural. Teja en tejados de la Vega y revoco limitado a fachadas de la Plaza. Recursos, créditos y ruta corta en [el informe](evidence/vega-recursos-visuales.md).
- **DP/Mosin:** evaluación estructural de los `.blend`, licencia CC BY 4.0 y atribución a **TastyTony y Pichuliru** registrada en [recursos](research/2026-12-18-recursos-vega.md). **No integrados; miras y manos pendientes de exportación y revisión en Play.** Las armas actuales no cambian.
- **Pendiente:** Importar en Unity y comprobar caras, portón, ruedas, manos del conductor, visión en cabina, revoco/teja, conducción hasta `(94,128)` y siete pasajeros. Guardar capturas reales; no simularlas.
- **Limitaciones:** Unity no ejecutado por ADR 0005. Las dos compilaciones no demuestran el aspecto ni la importación OBJ. F01-001, build Windows y benchmark siguen abiertos.
- **Bloqueos de Vega:** no se ha resuelto el atasco (**13,0 % frente a 7,25 %**) ni el 6–0 de la muestra corta. El cambio visual no se presenta como mejora de IA o equilibrio.
- **Archivos locales preservados:** `game/Assets/Resources/**/Materials*` sin seguimiento no se incluyen ni se borran. El OBJ combinado descartado no se publica.

## Archivos principales

- `game/Assets/Scripts/BattlefieldView.Trucks.cs`: dos mallas importadas, reserva, ruedas y poses visuales; `Vehicle` intacto
- `game/Assets/Scripts/CameraRig.cs`: punto de vista de la cabina seleccionada
- `game/Assets/Scripts/BattlefieldView.Vega.cs`, `BattlefieldView.cs`: materiales selectivos de Plaza
- `game/Assets/Resources/Vega/`: dos OBJ, dos JPG de camioneta, dos JPG de superficies, licencia y metadatos
- `tools/importar_camioneta_vega.py`, `adaptar_pintura_camioneta.ps1`, `comprobar_recursos_vega.py`
- `docs/ASSET_LICENSES.md`, `docs/evidence/vega-recursos-visuales.md`, `docs/research/2026-12-18-recursos-vega.md`
- Revisión 8: `docs/evidence/revision8-vega.md` y `docs/img/vega_planta_revision8.png`

## Comprobaciones reales

- Checkpoint revisión 8: **152 pruebas superadas, 0 fallidas**; compilación mínima sin avisos; seis batallas completas 6–0 y atasco documentado.
- `py -3 tools/comprobar_recursos_vega.py` → **correcto**: triángulos, índices, UV, normales, dimensiones, cuatro ejes y ausencia de colisión importada.
- `dotnet build tests/Unity.CompileCheck --no-restore` → **0 errores, 0 avisos**.
- Compilación temporal contra ensamblados instalados de Unity 6000.3.23f1 → **0 errores, 0 avisos**, sin ejecutar el editor ni importar los recursos.
- `git diff --check` → sin errores de espacios.
- Sin capturas de Unity, Play, build ni benchmark. No hay revisión visual aprobada.

## Siguiente acción

Abrir `game/` en Unity 6000.3.23f1 y seguir [la ruta corta](evidence/vega-recursos-visuales.md#ruta-corta-de-prueba-en-unity): F7/F6 para Plaza, exterior y cabina del camión, conducción por la Ronda a Huerta y capturas reales. Después revisar la navegación pendiente con semillas fijas. Para armas, crear un bloque separado de exportación selectiva y medición de miras/manos; no copiar el paquete completo.
