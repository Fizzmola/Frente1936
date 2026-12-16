"""Resume en una línea por archivo las baterías de Frente.Headless."""
import hashlib
import statistics as st
import sys


def resumen(ruta):
    with open(ruta, encoding="utf-8-sig") as f:
        lineas = [x.strip().split(";") for x in f]
    cab = lineas[0]
    filas = [dict(zip(cab, x)) for x in lineas[1:] if len(x) == len(cab)]
    n = len(filas)

    def media(c):
        return st.mean(float(x[c]) for x in filas)

    def mediana(c):
        return st.median(float(x[c]) for x in filas)
    ganadas = [sum(x["ganador"] == str(b) for x in filas) for b in (0, 1)]
    huella = hashlib.sha256("".join(x["huella"] for x in filas).encode()).hexdigest()[:16]
    extra = "".join(f" {c}={media(c):.2f}" for c in cab if c not in (
        "semilla", "ganador", "segundos", "motivo", "bajas", "disparos", "huella"))
    return (f"{ruta}: partidas={n} victorias={ganadas[0]}-{ganadas[1]} empates={n - sum(ganadas)} "
            f"por_tiempo={sum('tiempo' in x['motivo'] for x in filas)} duracion={mediana('segundos'):.0f}s "
            f"bajas={mediana('bajas'):.0f}{extra} huella_conjunta={huella}")


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8")
    for r in sys.argv[1:]:
        print(resumen(r))
