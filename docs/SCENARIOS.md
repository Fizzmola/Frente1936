# Escenarios

Cada `.scenario` de `game/Assets/StreamingAssets/Scenarios/` aparece solo en el menú. Se edita con el Bloc de notas y se valida al abrir el juego: si algo es imposible, se avisa con la línea y el motivo.

| Archivo | Qué es |
|---|---|
| `front_32` | Cinco sectores escalonados. El más disputado; recomendado |
| `conquest_10`, `conquest_32` | Campo de pruebas, sectores en paralelo |
| `pueblo_de_la_vega` | Mapa principal provisional, 216 × 150 m: casco compacto, Plaza, era rural y Huerta baja. [Revisión 8 y planta](evidence/revision8-vega.md) |
| `village_32` | Pueblo abstracto de pruebas, 240 × 160 m; no es el mapa principal ni Arén |
| `belchite_plaza` | Conquista 32 contra 32 con plaza, ruinas y patios. Geometría provisional de juego |
| `offensive_32` | Ofensiva en tres fases |
| `assault_10` | Asalto: una sola fase |
| `aren` | Arén, diseño provisional no histórico: río, relieve, cinco sectores y tres puentes. Su planta compartida es `aren_layout.inc` |
| `aren_real_ofensiva` | El mismo Arén, en seis fases de la carretera a la Plaza Mayor |
| `aren_1936`, `aren_1936_ofensiva` | Arén ambientado en 1936: sin las construcciones ni el asfalto modernos. No es una reconstrucción |
| `comarca_galeria` | Pueblo y comarca con los modelos de la galería. Generado por `tools/escenario_comarca_galeria.py` |
| `pueblo_mediterraneo` | Pueblo con acequia, sencillo para las primeras partidas |
| `aren_real` | Arén entero, del castillo a la N-230, con calles, plantas y relieve medidos, 1130 × 890 m. Conquista 32 contra 32. Generado por `tools/escenario_aren_real.py`: no se edita a mano. [Detalle](evidence/aren-real.md) |

## Plantas compartidas

`include archivo.inc` inserta las órdenes de otra planta en ese punto. La ruta es relativa al archivo que contiene la orden y no puede salir de la carpeta de escenarios. Solo el `.scenario` raíz lleva `version 1`; una planta contiene órdenes, no otro escenario completo. Se permiten plantas anidadas y se rechazan ciclos, archivos ausentes y límites superados. El guardado conserva las órdenes expandidas, así que no necesita las plantas al cargar.

## Relieve, agua y ficha

| Orden | Significado |
|---|---|
| `include planta.inc` | Comparte geometría y metadatos entre varios modos |
| `map Nombre` | Agrupa los escenarios del mismo mapa en la ficha del menú |
| `about Texto` | Descripción provisional del mapa; no es una fuente histórica |
| `feature Texto` | Rasgo visible en la ficha; debe describir lo implementado, no una propuesta |
| `mesa x y radio_llano radio_base altura` | Meseta con pendiente; la misma altura se usa en visión y presentación |
| `water x y ancho alto` | Cauce infranqueable que no tapa la vista ni da cobertura |
| `dress tipo x y ancho alto [giro]` | Atrezo de suelo o acabado de una huella. Los tipos `bridge`, `railbridge` y `footbridge` abren el agua bajo la plataforma |

Un puente debe cruzar el cauce longitudinalmente y compartir una franja transitable con él. Puede conectar rectángulos contiguos. La infantería usa los tres tipos; los camiones solo pasan por `bridge`. `footbridge` y `railbridge` bloquean a los camiones en rejilla y en colisión, sin bloquear a los soldados. Un cuerpo con acabado sólido debe coincidir exactamente con un `wall`, `cover` o `house`.

`steps` declara un atajo peatonal de escalones o pasaje estrecho fuera de un río: bloquea la rejilla y el cuerpo del camión, pero no el del soldado. No crea agua ni abre un cauce. Se dibuja siguiendo el relieve compartido. `beds` marca bancales agrícolas.

Campo de pruebas (L0-01, `campo_de_pruebas.scenario`): `marca` es una franja de cal en el suelo, sin cuerpo. `muro` va sobre un `wall` y `parapeto`, `escalon` y `ventana` sobre un `cover`; el escenario se rechaza si no coinciden. Unity los dibuja con las alturas fijas de `FlatRange` (`src/Frente.Core/Scenario.cs`): muro 2,4 m, parapeto 1,0 m, escalón 0,5 m y ventana con alféizar a 0,9 m y dintel a 2,1 m. Un escenario con alguna de estas piezas se dibuja despejado, sin camino entre sectores, matorral ni cráteres.

## Pueblos con plantas reales

Para edificios girados o de contorno irregular. Los puntos van en metros, `x y x y…`, y no se combinan con `symmetry`.

| Orden | Significado |
|---|---|
| `solar estilo alero x y…` | Edificio macizo. Estilos: `mamposteria`, `revoco`, `ocre`, `blanco`, `silleria`, `campanario`, `corral`, `escuela` y `nave`. `alero` es la altura sobre el punto más bajo del terreno |
| `casa estilo alero lado@metros x y…` | Edificio en el que se entra: puerta de 1,9 m en ese lado, a esos metros de su esquina. El suelo se allana solo |
| `ficha nombre estilo clave=valor…` | Tipo de casa propio. Va antes de usarlo y luego `casa` o `solar` llevan su nombre en lugar del estilo |
| `pasadizo estilo alero x y…` | Paso cubierto: se dibuja encima de la calle y no estorba |
| `tapia alto x y…` | Muro por tramos. Desde 1,5 m tapa la vista |
| `mueble clase x y ancho fondo giro` | `mesa`, `banco`, `cama`, `arcon`, `tonel`, `hogar`, `altar`, `fuente`, `carro`, `lena` o `malecon` (guardacantón de carretera). Da cobertura baja |
| `arbol x y radio` | Solo se dibuja |
| `cotas d d d…` | Una fila del relieve cada 2 m, en decímetros |
| `firme metros clase…` | Una fila del suelo cada metro: 0 campo, 1 empedrado, 2 camino de tierra, 3 asfalto |

Claves de `ficha`; las que falten quedan como en su estilo: `paso` entre ventanas, `ancho` y `alto` de ventana, `bajo` y `piso` (altura de la planta baja y de cada piso), en metros; `balcones` y `contraventanas`, de 0 a 1; `tejado`, pendiente; `tono` y `marco`, color `r@g@b`. La ficha solo cambia el aspecto, no las colisiones. `fichas_casas.scenario` es el muestrario.

Para revisar edificios sin abrir Unity: `dotnet build tools/visor -c Release` y `python tools/visor/laminas.py fichas_casas carpeta --plantas 0-8`. Con `--antes otra_carpeta` señala los que han cambiado.

Si a una puerta no se puede llegar andando, el escenario se rechaza y dice cuál.

## Órdenes

Distancias en metros. `x` va de oeste a este e `y` de norte a sur. La primera orden debe ser `version 1`.

| Orden | Significado |
|---|---|
| `name Texto` | Nombre en el menú |
| `clase jugable` | Grupo del menú: `jugable`, `historico`, `experimental` o `entrenamiento` |
| `rejilla fina` | Afina la navegación para pasos de unos 2 m que no caen en la rejilla |
| `sinasfalto` | Calles y carreteras de tierra, para ambientar 1936 |
| `phasespawn 1 0 960 700` | Fase, bando y punto donde aparece ese bando durante la fase |
| `size 240 160` | Ancho y alto. Debe ir antes de `base` |
| `symmetry 180` | Copia los obstáculos girados, para mapas iguales para ambos |
| `wall x y ancho alto` | Muro o casa: tapa la vista |
| `cover x y ancho alto` | Tapia baja: cubre, pero se ve por encima |
| `sector Nombre x y radio` | Objetivo. Nombre de una palabra |
| `base 10 230` | Posición de las bases en Conquista. Con dos números más, la franja `y` de despliegue; con otros dos, la del segundo bando |
| `relevos` | Los refuerzos entran por un sector propio y no solo por la base |
| `force 0 32 200` | Bando, soldados y refuerzos |
| `minutes 20` | Duración. En Ofensiva, por fase |
| `mode conquest` o `mode offensive attacker 0` | Modo |
| `phase 10 190 Uno Dos` | Bases de cada bando y sectores que hay que tomar |

| `side 0 Azul` | Nombre del bando, solo para mostrar |
| `edificio Modelo x y ancho alto giro hueco 3 5.8` | Modelo de la galería. `hueco`: se entra y sus muros van en `pared`. Los números finales son las cotas de los pisos altos, medidas pero aún sin escaleras |
| `techo x y ancho alto` | Zona bajo techo de un edificio `hueco`. El resto de su huella es patio; sin ningún `techo` cuenta como abierto (mapas y partidas anteriores) |
| `squad rifle support rifle assault rifle rifle` | Clase de cada puesto de la escuadra |
| `weapon both rifle 5 3 1.5 0.012 40 90 150 Fusil` | Arma de una clase: bando, clase, cartuchos, recarga y segundos entre disparos, dispersión, daño mínimo y máximo, alcance útil y nombre |

Los nombres históricos van solo aquí. La lógica conoce clases y números, así que cambiar un nombre no altera la batalla.

Para otro tamaño, añade `@50` al archivo: 50 soldados por bando y los refuerzos en proporción. En el juego se elige en el menú.

Probar sin Unity: `dotnet run -c Release --project src/Frente.Headless -- ruta.scenario 1 30`.

Auditar un mapa o una carpeta: `dotnet run -c Release --project src/Frente.Headless -- auditar ruta [--antes revision_git] [--todo] [--plano carpeta]`. Busca solapes, puertas y calles cortadas, zonas y patios sin salida, sectores y fases inaccesibles, apariciones inválidas, pendientes y edificios desaparecidos. Sale con código 1 si hay algo grave. `--plano` dibuja un PNG.

## Reglas de la Ofensiva

El defensor empieza con todos los sectores y solo se disputan los de la fase actual. Al tomarlos, el frente avanza y el atacante recibe un soldado de refuerzo por plaza. Gana el ataque si completa las fases. Gana la defensa si se agota el tiempo o el atacante se queda sin soldados. Un sector mantenido 45 segundos queda asegurado y ya no se puede recuperar. Con un objetivo en disputa hay hasta un minuto de prórroga.
