# Arén real

Rama `task/mapa-aren-real`, desde `c7a1857`. El casco de Arén a escala 1:1 como mapa de Conquista 32 contra 32, 450 × 370 m. El mapa `aren` anterior no cambia.

## Qué es seguro y qué no

| Grado | Qué |
|---|---|
| Documentado | Contornos, número de plantas, año y vía pública (Catastro), relieve (IGN), parte de las calles y caminos (OpenStreetMap) |
| Plausible | Alturas según las plantas, tejados a dos aguas, árboles vistos en la foto aérea, tierra donde hoy hay asfalto, edificios de 1936 según el año del Catastro (76 posteriores retirados), trazado y altura de las ruinas, bancales |
| Inventado | Rocas, matas, almiares y bosque lejano uno a uno; fachadas, materiales, ventanas, las 20 puertas e interiores, muebles, empedrado completo de las dos plazas, sectores y batalla |

El año del Catastro es aproximado en las casas antiguas: muchas figuran con la misma fecha redonda.

## Revisión del 23-12-2026: calles, castillo y alrededores

- **Calles:** el relieve de 5 m dejaba jorobas y escalones, y las casas con puerta metían su suelo llano en la calle. Ahora la calle se alisa a lo largo y se descartan las casas que dejarían más de 1,05 m de salto. El firme ya no cambia a trozos: casco empedrado y carretera de tierra.
- **Castillo:** dos zonas sobre la cresta, como las describe J. Bolòs en la [Catalunya Romànica](https://www.enciclopedia.cat/catalunya-romanica/castell-dareny-de-noguera): recinto de poniente con torre de 10,5 × 5,5 m y cisterna, y muralla de levante con bestorre junto a San Martín, del que queda el muro de poniente. Medidas y grosores, de esa fuente; posición, leída en la ortofoto; alturas trozo a trozo y pasos abiertos, inventados. Según la fuente, hacia 1875 ya estaba destruido.
- **Ladera y afueras:** roca, bosque y campos salen de la ortofoto PNOA actual; los bancales de poniente y los campos donde hoy hay barrios nuevos, del vuelo de 1956. No hay foto aérea de 1936: el bosque de entonces era seguramente menor.
- **Pasadizo de la Calle del Sol:** la boca sur estaba tapiada por un cuerpo bajo del Catastro; ahora se cruza. Se detectó comparando a ojo con Street View (solo consulta: no se copia ni se calca nada de Google).
- **Edificios con carácter:** iglesia (rosetón, portada, esquinas de sillares), torre (reloj, dos pisos de campanas, corona de hierro), dos soportales en la Plaza Mayor, casas almagre con marcos azules, casa baja con cochera en San Martín y su huerto. Modelos propios y aproximados, hechos por código tras mirar el pueblo actual en Street View; sin imágenes, texturas ni medidas de Google. El huerto se colocó con la ortofoto PNOA. Es el aspecto de hoy: el reloj, los colores, los árboles de la plaza y la verja pueden ser posteriores a 1936.
- **Sexto sector, Castillo.** Para equilibrarlo, los bandos despliegan en x = 40 y x = 440.

## Qué cambia en el núcleo

- Órdenes `ruina` (muro con grosor), `cortado` (borde que no se cruza, no tapa y no protege), muebles `roca` y `almiar`, y franja de despliegue opcional en `base`.
- Órdenes `soportal` (lado, arcos y fondo: se pisa entre los pilares) y `cerca` (tapia con pilares y alambre), muebles `verja` y `surcos` (estos se pisan), y estilos `almagre` y `cochera`.

- Obstáculos de contorno irregular (`Plantas.cs`), con vista, choque y deslizamiento sobre fachadas giradas.
- Rejilla fina para callejones de 2 m, solo en mapas con esas plantas. Los demás conservan su cálculo.
- Relieve medido (`cotas`) y suelo por metro (`firme`).

## Comprobado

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
