"""Resume los CSV de tiempos por fotograma. Uso: py -3 benchmarks/analyze.py CARPETA"""
import json
import statistics
import sys
from pathlib import Path


def leer(ruta):
    """Tiempos en ms. Lanza ValueError si el archivo no es válido."""
    lineas = [x.strip() for x in Path(ruta).read_text(encoding="utf-8").splitlines()]
    datos = [x for x in lineas if x and not x.startswith("#")]
    if not datos or datos[0].split(";")[0] != "ms":
        raise ValueError("falta la cabecera 'ms'")
    # La primera columna es el fotograma; las demás son detalle de cada parte.
    tiempos = [float(x.split(";")[0]) for x in datos[1:]]
    if len(tiempos) < 100:
        raise ValueError(f"solo {len(tiempos)} fotogramas")
    if any(not 0 < t < 60000 for t in tiempos):
        raise ValueError("hay tiempos imposibles")
    return tiempos


def percentil(ordenados, fraccion):
    return ordenados[min(len(ordenados) - 1, int(len(ordenados) * fraccion))]


def resumir(tiempos):
    o = sorted(tiempos)
    peor = o[-max(1, len(o) // 100):]
    return {
        # FPS medio real: fotogramas entre tiempo total, no la media de los FPS.
        "fps": 1000.0 * len(o) / sum(o),
        "p50": percentil(o, 0.50), "p95": percentil(o, 0.95), "p99": percentil(o, 0.99),
        "low1": 1000.0 / statistics.fmean(peor),
    }


def informe(carpeta, spec):
    """Mediana entre repeticiones. Lo que falta se declara; nunca se rellena."""
    filas = ["| Caso | Repeticiones | FPS | p50 ms | p95 ms | p99 ms | 1 % low | Variación | Meta |",
             "|---|---|---|---|---|---|---|---|---|"]
    avisos = []
    for caso in spec["casos"]:
        hechas = []
        for ruta in sorted(Path(carpeta).glob(caso["id"] + ".*.csv")):
            try:
                hechas.append(resumir(leer(ruta)))
            except ValueError as e:
                avisos.append(f"- {ruta.name}: descartado, {e}")
        if not hechas:
            filas.append(f"| {caso['id']} | 0 | NO MEDIDO | | | | | | |")
            continue
        m = {k: statistics.median(h[k] for h in hechas) for k in hechas[0]}
        fps = [h["fps"] for h in hechas]
        variacion = (max(fps) - min(fps)) / m["fps"] * 100
        meta = "cumple" if m["p95"] <= spec["meta_ms"] else "no cumple"
        if len(hechas) < spec["repeticiones"]:
            meta = "provisional"
        filas.append(f"| {caso['id']} | {len(hechas)} | {m['fps']:.1f} | {m['p50']:.2f} | {m['p95']:.2f} | {m['p99']:.2f} "
                     f"| {m['low1']:.1f} | {variacion:.0f} % | {meta} |")
        if variacion > 10:
            avisos.append(f"- {caso['id']}: las repeticiones difieren un {variacion:.0f} %. Repite la medida.")
    return "\n".join(filas + ([""] + avisos if avisos else [])) + "\n"


if __name__ == "__main__":
    if len(sys.argv) != 2:
        sys.exit(__doc__)
    esquema = json.loads((Path(__file__).parent / "spec.json").read_text(encoding="utf-8"))
    print(informe(sys.argv[1], esquema))
