# P4-01 · Plano de trabajo de La Vega (rama `task/P4-01-plano-vega`, desde `5a487a6`)

Fecha: 22-12-2026. Copia `C:\Users\<usuario>\Documents\Frente1936-p4-plano-vega`. Un commit local por cambio. Sin push y sin integrar en develop. Coste: **0 €**. No se ha descargado ni instalado nada. **Ningún agente ha abierto Unity** (ADR 0005). Los planos se generan desde los datos y **no son capturas de Unity**. Es un plano de trabajo y no sustituye al pueblo definitivo, que tiene su propia fase.

## Commits

| Commit | Qué |
|---|---|
| `9a2119f` | `tools/plano_vega.py` reescrito y `tests/benchmarks/test_plano_vega.py` |
| `faa5fd6` | Planos de Conquista y Ofensiva, con la lista de taludes |
| `9eb1ddd` | Opción `--zonas`, zonas de la propuesta y plano con la propuesta |
| `3e0b7d2` | [PROPUESTA.md](PROPUESTA.md) |
| este | Este resumen |

`pueblo_de_la_vega*.scenario`, `vega_layout.inc`, `src/` y `game/` no cambian: `git diff --stat 5a487a6 -- game/ src/` sale vacío.

## Hecho

1. **`plano_vega.py` no servía para el escenario actual.** Leía solo el `.scenario`, que desde F03-040 contiene `include vega_layout.inc`, así que no dibujaba ni casas ni calles. Los rótulos y recorridos eran los de la revisión 8, escritos a mano. Ahora:
   - expande los `include`;
   - recalcula el relieve con el mismo algoritmo que `World.SetRelief` + `World.TerraceHouses` (meseta, terrazas de casa y rejilla de 2 m en float32);
   - dibuja calles con su anchura real (calzada, camino, umbral e interior), casas con puertas y sus coordenadas, muros, coberturas, vallas y barricada;
   - dibuja objetivos con su radio y su orden en la Ofensiva, bases de los dos bandos, líneas de las fases 2 y 3, la aparición de la fase 1 (8, 118), camiones y desembarcos;
   - dibuja curvas de nivel cada metro, las casillas de más de 30° en rojo rayado, los cinco puntos conflictivos conocidos y la puerta movida en P3-09;
   - añade escala de 50 m, norte, coordenadas cada 20 m, leyenda y aviso de que no es una captura de Unity.

   Con `--zonas` dibuja encima las zonas de una propuesta. En la salida estándar imprime las zonas de talud y su distancia a la calle más cercana.
2. **Planos actualizados.** Conquista y Ofensiva comparten trazado. Cambian los despliegues y las fases.
3. **Propuesta** de siete zonas con coordenadas y el problema que resuelve cada una: [PROPUESTA.md](PROPUESTA.md).

## Planos (PNG)

| Plano | Ruta |
|---|---|
| Conquista | `docs/evidence/p4-01/plano_vega_conquista.png` |
| Ofensiva | `docs/evidence/p4-01/plano_vega_ofensiva.png` |
| Conquista con las zonas de la propuesta | `docs/evidence/p4-01/plano_vega_propuesta.png` |

Para regenerarlos (`S=game/Assets/StreamingAssets/Scenarios`):

```
py -3 -I tools/plano_vega.py $S/pueblo_de_la_vega.scenario docs/evidence/p4-01/plano_vega_conquista.png
py -3 -I tools/plano_vega.py $S/pueblo_de_la_vega_ofensiva.scenario docs/evidence/p4-01/plano_vega_ofensiva.png
py -3 -I tools/plano_vega.py $S/pueblo_de_la_vega.scenario docs/evidence/p4-01/plano_vega_propuesta.png --titulo "PUEBLO DE LA VEGA / PROPUESTA P4-01" --zonas docs/evidence/p4-01/zonas_propuesta.txt
```

Cada uno tarda unos 2 s. Los planos antiguos de `docs/img/vega_planta_*.png` no se tocan.

## Hallazgos

- **Puntos conflictivos conocidos, situados en el plano:**
  1. la escuela (72, 16), con el camino de y = 33 en talud;
  2. la subida de la Era a la Plaza junto a la casa (60, 59);
  3. la casa (64, 98) en la fase 2 de la Ofensiva;
  4. el talud de 1,85 m entre (58, 84) y (73, 84);
  5. el callejón de 2 m de la casa (82, 84).

  La puerta movida en P3-09 está en el muro sur de (58, 84), en (64, 94).
- **Taludes:** 161 casillas de más de 30° en 13 zonas, y 9 de ellas a menos de 1 m de una calle ([taludes_conquista.txt](taludes_conquista.txt), [taludes_ofensiva.txt](taludes_ofensiva.txt)). Todas son bordes de terraza de casa. La ladera natural de la meseta no pasa de 23,5°.
- **Nuevo:** el borde norte de la calle este cruza dos bordes de terraza de la casa (158, 68), con caídas de más de 2 m en x = 154–158 y x = 170–172. Está en el recorrido del camión nacional. Queda anotado en la propuesta como Z6, para el pueblo definitivo.
- La pendiente de una casilla es la de su gradiente medio. Las cifras de P4-09 (34° y 37°) se midieron a lo largo del camino. Las de este plano son las de la dirección más empinada de cada casilla, así que pueden salir más altas en el mismo sitio.

## Salida real de las comprobaciones (en `3e0b7d2`)

```
dotnet test tests/Frente.Core.Tests -c Release
Correctas! - Con error:     0, Superado:   226, Omitido:     0, Total:   226, Duración: 16 s - Frente.Core.Tests.dll (net10.0)

dotnet build tests/Unity.CompileCheck -c Release
    0 Advertencia(s)
    0 Errores

py -3 -m unittest discover -s tests/benchmarks
Ran 24 tests in 5.695s
OK
```

De las 24 pruebas de Python, 11 son nuevas y están en `test_plano_vega.py`; las 13 restantes ya existían. Las nuevas comprueban:
- la expansión del `include`, y la base y las fases de la Ofensiva;
- la puerta de P3-09;
- las cotas del núcleo publicadas en P3-09: (68–73, 89) y escuela (78, 32/34), con una diferencia de 0,006 m o menos;
- que cada punto de talud tiene una casilla de más de 30° a menos de 2 m;
- que el PNG es válido;
- que las zonas Z1 y Z2 de la propuesta no pisan ninguna casa ni calle.

`Unity.CompileCheck` compila contra firmas mínimas: **no es una validación en Unity**.

## Pendiente

- **Revisión visual en Unity** de los taludes del plano: la escuela, la subida Era → Plaza, la casa (64, 98) y el borde de la calle este junto a (158, 68). Usa las rutas de [p4-09-recorrido-era-plaza.md](../p3-casas/p4-09-recorrido-era-plaza.md) y, para la calle este, sal de la base este por la calzada y mira el borde norte entre x = 154 y 172.
- **Decidir la propuesta.** Nada se aplica sin aprobación. Si se aprueba, el orden sugerido está en PROPUESTA.md.
- `docs/evidence/revision8-vega.md` sigue citando la versión antigua de `plano_vega.py` para `vega_planta_revision8.png`. Ese plano histórico no se regenera.
