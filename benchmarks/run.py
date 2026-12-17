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
            "-window-mode", "exclusive",
            "-benchmark", caso["escenario"], "-side", str(caso["por_bando"]), "-view", caso["vista"],
            "-seed", str(spec["semilla"]), "-warmup", str(spec["calentamiento_s"]),
            "-seconds", str(spec["medicion_s"]), "-output", str(salida)]


def validar_repeticion(salida, spec, caso):
    """Comprueba que el CSV corresponde al caso solicitado y contiene la captura completa."""
    metadatos = {}
    with salida.open(encoding="utf-8-sig") as csv:
        for linea in csv:
            if not linea.startswith("#"):
                break
            campos = linea[1:].strip().split(";")
            metadatos.update(zip(campos[::2], campos[1::2]))
    ancho, alto = spec["resolucion"]
    esperados = {
        "resolucion": f"{ancho}x{alto}",
        "modo_pantalla": "ExclusiveFullScreen",
        "escenario": caso["escenario"],
        "combatientes": str(caso["por_bando"] * 2),
        "vista": caso["vista"],
        "semilla": str(spec["semilla"]),
        "calentamiento_s": f"{spec['calentamiento_s']:g}",
        "duracion_s": f"{spec['medicion_s']:g}",
    }
    for campo, valor in esperados.items():
        real = metadatos.get(campo, "sin registrar")
        if real != valor:
            raise ValueError(f"{campo}: {real}; se esperaba {valor}")
    tiempos = analyze.leer(salida)
    margen_redondeo = len(tiempos) * 0.0005 + 0.001
    if sum(tiempos) + margen_redondeo < spec["medicion_s"] * 1000:
        raise ValueError("la captura terminó antes de la duración solicitada")


def medir_repeticion(juego, spec, caso, salida):
    try:
        subprocess.run(orden(juego, spec, caso, salida), check=True,
                       timeout=spec["calentamiento_s"] + spec["medicion_s"] + 120)
        validar_repeticion(salida, spec, caso)
    except subprocess.TimeoutExpired:
        motivo = "la ejecución agotó el tiempo"
    except subprocess.CalledProcessError as e:
        motivo = f"el ejecutable terminó con código {e.returncode}"
    except (OSError, ValueError) as e:
        motivo = str(e)
    else:
        return None
    if salida.exists():
        salida.rename(salida.with_suffix(".csv.invalid"))
    return f"- {salida.name}: {motivo}"


def main():
    spec = json.loads((RAIZ / "benchmarks/spec.json").read_text(encoding="utf-8"))
    p = argparse.ArgumentParser()
    p.add_argument("--exploratorios", action="store_true")
    p.add_argument("--caso", choices=[caso["id"] for caso in spec["casos"]])
    a = p.parse_args()
    juego = RAIZ / "build/windows/Frente1936.exe"
    if not juego.exists():
        print(f"No existe {juego}. Compílalo antes desde Unity: Frente 1936 > Compilar para Windows.")
        return 1
    carpeta = RAIZ / "benchmarks/results" / datetime.datetime.now().strftime("%Y%m%d-%H%M%S-%f")
    carpeta.mkdir(parents=True)
    avisos = []
    for caso in spec["casos"]:
        if a.caso and caso["id"] != a.caso:
            continue
        if caso["exploratorio"] and not a.exploratorios and not a.caso:
            continue
        for n in range(1, spec["repeticiones"] + 1):
            salida = carpeta / f"{caso['id']}.{n}.csv"
            print(f"{caso['id']}, repetición {n}. No uses el PC mientras mide.")
            aviso = medir_repeticion(juego, spec, caso, salida)
            if aviso:
                print(aviso)
                avisos.append(aviso)
    texto = analyze.informe(carpeta, spec)
    if avisos:
        texto += "\n### Repeticiones descartadas\n\n" + "\n".join(avisos) + "\n"
    (carpeta / "resumen.md").write_text(texto, encoding="utf-8")
    print(texto)
    return 1 if avisos else 0


if __name__ == "__main__":
    sys.exit(main())
