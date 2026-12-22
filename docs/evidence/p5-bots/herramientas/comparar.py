"""P5-14: compara dos carpetas de medidas (antes y después) semilla a semilla.

Cada carpeta tiene, por escenario, <escenario>.csv (salida normal de Frente.Headless) y
buscar_<escenario>.txt (salida de 'bots-buscar'). Uso:
    py comparar.py carpeta_antes carpeta_despues pueblo_de_la_vega pueblo_de_la_vega_ofensiva village_32
La diferencia es después menos antes, con su intervalo del 95 % (media ± 1,96 errores típicos, pares por semilla).
"""
import math
import statistics as st
import sys


def battery(path):
    rows = [l.rstrip('\n').split(';') for l in open(path, encoding='utf-8', errors='replace') if l[:1].isdigit()]
    return {int(r[0]): r for r in rows if len(r) >= 19}


def search(path):
    per = {}
    for line in open(path, encoding='utf-8'):
        p = line.rstrip('\n').split(';')
        if len(p) == 10 and p[0].isdigit():
            per[int(p[0])] = [int(x) for x in p[4:]]
    return per


def paired(name, a, b):
    d = [b[k] - a[k] for k in a]
    m = st.mean(d)
    se = st.stdev(d) / math.sqrt(len(d)) if len(d) > 1 else 0.0
    worse = sum(1 for x in d if x > 0)
    better = sum(1 for x in d if x < 0)
    print(f"  {name}: antes {st.mean(a.values()):.2f} · después {st.mean(b.values()):.2f} · dif {m:+.2f} ± {1.96 * se:.2f} (IC95)"
          f" · semillas más/menos/igual {worse}/{better}/{len(d) - worse - better}")


def main():
    before, after = sys.argv[1], sys.argv[2]
    for sc in sys.argv[3:]:
        a = battery(f"{before}/{sc}.csv")
        b = battery(f"{after}/{sc}.csv")
        print(f"== {sc} · {len(a)} semillas ({min(a)}–{max(a)})")
        print("  victorias bando 0/bando 1: antes", sum(1 for r in a.values() if r[1] == '0'), sum(1 for r in a.values() if r[1] == '1'),
              "· después", sum(1 for r in b.values() if r[1] == '0'), sum(1 for r in b.values() if r[1] == '1'))
        print("  huellas iguales:", sum(1 for k in a if a[k][18] == b[k][18]))
        paired("atasco %", {k: int(a[k][7]) for k in a}, {k: int(b[k][7]) for k in b})
        paired("duración s", {k: int(a[k][2]) for k in a}, {k: int(b[k][2]) for k in b})
        pa = search(f"{before}/buscar_{sc}.txt")
        pb = search(f"{after}/buscar_{sc}.txt")
        names = ["parado episodios", "parado s", "vueltas episodios", "vueltas s", "agrupado episodios", "agrupado s"]
        for i, n in enumerate(names):
            paired(n, {k: pa[k][i] for k in pa}, {k: pb[k][i] for k in pb})


if __name__ == "__main__":
    main()
