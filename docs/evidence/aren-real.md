# Arén real

> Ampliado y rehecho después: [Arén hasta la N-230](aren-grafica/README.md). Lo de aquí describe la versión de 450 × 370 m.

Rama `task/mapa-aren-real`, desde `c7a1857`. El casco de Arén a escala 1:1 como mapa de Conquista 32 contra 32, 450 × 370 m. El mapa `aren` anterior no cambia.

## Qué es seguro y qué no

| Grado | Qué |
|---|---|
| Documentado | Contornos, número de plantas, año y vía pública (Catastro), relieve (IGN), parte de las calles y caminos (OpenStreetMap) |
| Plausible | Alturas según las plantas, tejados a dos aguas, árboles vistos en la foto aérea, edificios de 1936 según el año del Catastro (72 posteriores retirados), trazado y altura de las ruinas, bancales |
| Inventado | Rocas, matas, almiares y bosque lejano uno a uno; fachadas, materiales, ventanas, las 20 puertas e interiores, muebles, empedrado completo de las dos plazas, sectores y batalla |

El año del Catastro es aproximado en las casas antiguas: muchas figuran con la misma fecha redonda.

## Revisión del 23-12-2026: calles, castillo y alrededores

- **Calles:** el relieve de 5 m dejaba jorobas y escalones, y las casas con puerta metían su suelo llano en la calle. Ahora la calle se alisa a lo largo y se descartan las casas que dejarían más de 1,05 m de salto. El firme ya no cambia a trozos: casco empedrado y carretera de tierra.
- **Castillo:** dos zonas sobre la cresta, como las describe J. Bolòs en la [Catalunya Romànica](https://www.enciclopedia.cat/catalunya-romanica/castell-dareny-de-noguera): recinto de poniente con torre de 10,5 × 5,5 m y cisterna, y muralla de levante con bestorre junto a San Martín, del que queda el muro de poniente. Medidas y grosores, de esa fuente; posición, leída en la ortofoto; alturas trozo a trozo y pasos abiertos, inventados. Según la fuente, hacia 1875 ya estaba destruido.
- **Ladera y afueras:** roca, bosque y campos salen de la ortofoto PNOA actual; los bancales de poniente y los campos donde hoy hay barrios nuevos, del vuelo de 1956. No hay foto aérea de 1936: el bosque de entonces era seguramente menor.
- **Pasadizo de la Calle del Sol:** la boca sur estaba tapiada por un cuerpo bajo del Catastro; ahora se cruza. Se detectó comparando a ojo con Street View (solo consulta: no se copia ni se calca nada de Google).
- **Edificios con carácter:** iglesia (rosetón, portada, esquinas de sillares), torre (reloj, dos pisos de campanas, corona de hierro), dos soportales en la Plaza Mayor, casas almagre con marcos azules, casa baja con cochera en San Martín y su huerto. Modelos propios y aproximados, hechos por código tras mirar el pueblo actual en Street View; sin imágenes, texturas ni medidas de Google. El huerto se colocó con la ortofoto PNOA. Es el aspecto de hoy: el reloj, los colores, los árboles de la plaza y la verja pueden ser posteriores a 1936.
- **Sexto sector, Castillo.** Para equilibrarlo, los bandos despliegan en x = 46 y x = 440.

## Pasadizos y arcos del casco (23-12-2026)

Las fuentes coinciden en que son lo propio de Arén: el [Ayuntamiento](https://www.xn--arn-cma.es/patrimonio) habla de pasos ocultos y plazas porticadas; [Casa Bernat](https://www.casabernat.es/actividades/cultura/el-municipio-de-aren/), de arcos que cruzan las calles como contrafuerte o como paso de casa a casa; [Joréate por Aragón](https://www.joreate.com/noguera-ribagorzana-el-rio-mas-oriental-de-aragon/) sitúa el Arco de San Simó en la entrada de la Calle Mayor. El [folleto municipal](http://www.areny.com/pdf/aren.pdf) lo llama Arco de Simó y lo numera en su plano.

| Elemento | Certeza |
|---|---|
| Arco de Simó, de la Calle Mayor a San Martín | Posición y planta: Catastro, rótulo «PJE+II» (pasaje y dos plantas). Boca redonda arriba y apuntada abajo, vistas en Street View. Que ese pasaje sea el Arco de Simó es deducción propia: cuadra con el texto y, solo a grandes rasgos, con el plano del folleto |
| Pasadizo de la Calle Castillo | Catastro («PJE+II») y Street View |
| Entrada de poniente a la Plaza Mayor | Street View; la planta es la parcela que cubre la calle en el Catastro |
| Plaza Mayor: tres arcos apuntados, arco de la casa blanca y pórtico de vigas | Folleto y Street View; medidas ajustadas para que quepa un soldado. Dos parcelas de 2,6 m comparten un arco |
| Arcos volados de la Calle Los Arcos (257, 240) y junto a Simó (247, 219) | Vistos en Street View; medidas aproximadas |
| Otros seis arcos volados | Sitio inventado: las fuentes dicen que abundan, no dónde |
| Portal con dovelas y escudo en Calle Mayor 3 | Que existe lo dice Joréate; forma y lugar exacto en la fachada, inventados |
| Canes de los aleros, esquinas de piedra, zócalos, faroles y tiestos | Ambientación inventada |

De Street View no se copia ni se calca nada. Faltan la Font Vella, que queda en el borde o fuera del mapa, y el pasadizo largo del camino de Iscles, que no se ha podido situar.

## Asfalto, manzana de la Calle Clemente y gráficos (23-12-2026)

- **A petición del usuario, dos cosas son de hoy y no de 1936:** el asfalto de la carretera (firme 3, leído del pavimento actual) y la manzana entre x 206 y 232, que el Catastro fecha en 1985 y 2012 y que dejaba un hueco de 26 m. Contorno y plantas, del Catastro; fachadas, inventadas.
- **Materiales:** relieve por mapas de normales, manchas que rompen la repetición, brillo leve, suelo con grano de cerca y tejas orientadas a la pendiente (antes iban al norte).
- **Vegetación:** copas y matas de hojas recortadas, hierba mecida por el viento. **Ventanas:** jambas, alféizar, carpintería y reflejo del cielo.
- **Cámara (todos los mapas):** sombra de contacto, resplandor, curva de color y cielo con nubes. En calidad mínima no se usa; en la siguiente, sin sombra de contacto. El suavizado de bordes máximo baja de 8 a 4 muestras.
- **Medida:** 1920 × 1080, 15 s, equipo libre: 5,2 ms de media y 9,9 ms el p99 (antes, 6,5 y 10,5 en 20 s). Con dos partidas abiertas a la vez y tandas alternas: 10,7 y 10,1 ms (antes, 15,0 y 14,7).
- **Equilibrio:** con la IA de `8960909`, 32 batallas (semillas 1 a 32) por cada salida republicana: x = 40, 12–20; 43, 10–22; 46, 20–12; 55, 23–9. Se queda en 46. Atasco medio del 1 % (10 % con la IA anterior). Pruebas: 353/353.

## Qué cambia en el núcleo

- Remate opcional de los soportales (`lado@arcos@fondo@apuntado` o `@dintel`), solo de dibujo, y muebles `arco`, `farol`, `maceta` y `portal`, que no estorban.

- Órdenes `ruina` (muro con grosor), `cortado` (borde que no se cruza, no tapa y no protege), muebles `roca` y `almiar`, y franja de despliegue opcional en `base`.
- Órdenes `soportal` (lado, arcos y fondo: se pisa entre los pilares) y `cerca` (tapia con pilares y alambre), muebles `verja` y `surcos` (estos se pisan), y estilos `almagre` y `cochera`.

- Obstáculos de contorno irregular (`Plantas.cs`), con vista, choque y deslizamiento sobre fachadas giradas.
- Rejilla fina para callejones de 2 m, solo en mapas con esas plantas. Los demás conservan su cálculo.
- Relieve medido (`cotas`) y suelo por metro (`firme`).

## Comprobado

- **Pasadizos y arcos (23-12-2026):** 340/340 pruebas (31 de `ArenRealTests`: los tres pasadizos nuevos se cruzan, los ocho arcos no estorban y se cabe en los soportales). 48 batallas, semillas 1 a 48: 18–29 y un empate (10–21 en las 32 primeras, 8–8 en las otras 16); no está claro si hay ventaja. Atasco medio del 9 %. 1920 × 1080, 20 s: 6,5 ms de media y 10,5 ms el p99.
- Pruebas del núcleo: 333/333 (26 de `ArenRealTests`). CompileCheck: 0 errores y 0 avisos.
- Unido a `task/mapa-pruebas-edificios`: 335/335 pruebas, 32 batallas 17–15 con atasco medio del 9 %, compilación de Unity sin errores, 6,8 ms de media y 10,3 ms el p99 a 1920 × 1080 (20 s). Arén, la Comarca y la Vega abren sin excepciones.
- Compilación con Unity 6000.3.23f1: 0 errores. Partida abierta sin excepciones, con capturas de calles, plazas, iglesia e interiores.
- 32 batallas de bots, semillas 1 a 32: 12–19 y un empate (19–13 en la versión anterior). Atasco medio del 9 %. Todas acaban por tiempo.
- 1920 × 1080, primera persona, 30 s, RTX 4080 SUPER: 6,8 ms de media y 10,8 ms el p99 (antes de la revisión, 6,1 y 10,4). La Vega, igual: 8,3 y 13,0 ms.

## Pendiente

- Recorrido a mano y elección del mapa desde el menú.
- Medida en un equipo modesto.
- Los bots no han usado los interiores: 0 s por minuto en la batalla de semilla 1 (medida antes de mover tres banderas).

## Regenerar

`python tools/escenario_aren_real.py carpeta_datos`, con `pueblo.json` y `terreno.json`. Esos datos no están en el repositorio; las dos ortofotos se descargan del IGN la primera vez.
