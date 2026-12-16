"""Ejecuta la build del juego con los casos de spec.json y resume los resultados.

Uso: py -3 benchmarks/run.py [--exploratorios] [--caso ID]
Solo biblioteca estándar. No cambia nada fuera de la carpeta results.
"""
import argparse
import datetime
import json
import subprocess
import sys
from pathlib import Path

import analyze

RAIZ = Path(__file__).resolve().parent.parent


def orden(juego, spec, caso, salida):
    ancho, alto = spec["resolucion"]
    return [str(juego), "-screen-width", str(ancho), "-screen-height", str(alto), "-screen-fullscreen", "1",
            "-benchmark", caso["escenario"], "-side", str(caso["por_bando"]), "-view", caso["vista"],
            "-seconds", str(spec["medicion_s"]), "-output", str(salida)]


def main():
    p = argparse.ArgumentParser()
    p.add_argument("--exploratorios", action="store_true")
    p.add_argument("--caso")
    a = p.parse_args()
    spec = json.loads((RAIZ / "benchmarks/spec.json").read_text(encoding="utf-8"))
    juego = RAIZ / "build/windows/Frente1936.exe"
    if not juego.exists():
        print(f"No existe {juego}. Compílalo antes desde Unity: Frente 1936 > Compilar para Windows.")
        return 1
    carpeta = RAIZ / "benchmarks/results" / datetime.datetime.now().strftime("%Y%m%d-%H%M%S")
    carpeta.mkdir(parents=True)
    for caso in spec["casos"]:
        if a.caso and caso["id"] != a.caso:
            continue
        if caso["exploratorio"] and not a.exploratorios and not a.caso:
            continue
        for n in range(1, spec["repeticiones"] + 1):
            salida = carpeta / f"{caso['id']}.{n}.csv"
            print(f"{caso['id']}, repetición {n}. No uses el PC mientras mide.")
            try:
                subprocess.run(orden(juego, spec, caso, salida), timeout=spec["calentamiento_s"] + spec["medicion_s"] + 120)
            except subprocess.TimeoutExpired:
                print("  No terminó a tiempo.")
    texto = analyze.informe(carpeta, spec)
    (carpeta / "resumen.md").write_text(texto, encoding="utf-8")
    print(texto)
    return 0


if __name__ == "__main__":
    sys.exit(main())
