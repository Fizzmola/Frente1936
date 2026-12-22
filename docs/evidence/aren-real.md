# Arén real

Rama `task/mapa-aren-real`, desde `c7a1857`. El casco de Arén a escala 1:1 como mapa de Conquista 32 contra 32, 420 × 270 m. El mapa `aren` anterior no cambia.

## Qué es seguro y qué no

| Grado | Qué |
|---|---|
| Documentado | Contornos, número de plantas, año y vía pública (Catastro), relieve (IGN), parte de las calles y caminos (OpenStreetMap) |
| Plausible | Alturas según las plantas, tejados a dos aguas, árboles vistos en la foto aérea, tierra donde hoy hay asfalto, edificios de 1936 según el año del Catastro (64 posteriores retirados) |
| Inventado | Fachadas, materiales, ventanas, las 26 puertas e interiores, muebles, empedrado completo de las dos plazas, sectores y batalla |

El año del Catastro es aproximado en las casas antiguas: muchas figuran con la misma fecha redonda.

## Qué cambia en el núcleo

- Obstáculos de contorno irregular (`Plantas.cs`), con vista, choque y deslizamiento sobre fachadas giradas.
- Rejilla fina para callejones de 2 m, solo en mapas con esas plantas. Los demás conservan su cálculo.
- Relieve medido (`cotas`) y suelo por metro (`firme`).

## Comprobado

- Pruebas del núcleo: 321/321 (305 anteriores y 16 de `ArenRealTests`). CompileCheck: 0 errores y 0 avisos.
- Compilación con Unity 6000.3.23f1: 0 errores. Partida abierta sin excepciones, con capturas de calles, plazas, iglesia e interiores.
- 32 batallas de bots, semillas 1 a 32: 17–15. Atasco del 5 al 12 %. Todas acaban por tiempo.
- 1920 × 1080, primera persona, 30 s, RTX 4080 SUPER: 6,1 ms de media y 10,4 ms el p99. La Vega, igual: 8,3 y 13,0 ms.

## Pendiente

- Recorrido a mano y elección del mapa desde el menú.
- Medida en un equipo modesto.
- Los bots no han usado los interiores: 0 s por minuto en la batalla de semilla 1 (medida antes de mover tres banderas).

## Regenerar

`python tools/escenario_aren_real.py carpeta_datos`, con `pueblo.json` y `terreno.json`. Esos datos no están en el repositorio.
