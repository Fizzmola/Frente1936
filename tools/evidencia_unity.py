"""Reúne la evidencia de una prueba manual en Unity sin afirmar que haya ido bien.

Uso: py -3 tools/evidencia_unity.py [--json] [--localappdata RUTA] [--userprofile RUTA]
Solo biblioteca estándar y solo lectura. Separa lo que muestran los registros del
resultado de la prueba, que lo anota el usuario. Termina con código 0 aunque falten registros.
"""
import argparse
import datetime
import json
import os
import re
import shutil
import subprocess
import sys
from pathlib import Path

RAIZ = Path(__file__).resolve().parent.parent
EJEMPLOS = 5
RE_VERSION = re.compile(r"Version is '([^']+)'")
RE_PROYECTO = re.compile(r"Successfully changed project path to:\s*(.+?)\s*$")
RE_PLAY = "Reloading assemblies for play mode"
RE_CS = re.compile(r"error CS\d+")
RE_EXC = re.compile(r"Exception")
RE_BUILD = re.compile(r"Build completed with a result of|BuildPlayer(?!\.prefs)|Build Finished|Build succeeded|Build failed",
                      re.IGNORECASE)


def fecha(ruta):
    return datetime.datetime.fromtimestamp(ruta.stat().st_mtime).strftime("%Y-%m-%d %H:%M:%S")


def leer_lineas(ruta):
    return ruta.read_text(encoding="utf-8", errors="replace").splitlines()


def analizar_log_editor(ruta):
    if not ruta.is_file():
        return {"encontrado": False, "ruta": str(ruta)}
    lineas = leer_lineas(ruta)
    version = proyecto = None
    errores_cs, excepciones, builds = [], [], []
    play = 0
    for linea in lineas:
        if (m := RE_VERSION.search(linea)) and version is None:
            version = m.group(1)
        if m := RE_PROYECTO.search(linea):
            proyecto = m.group(1)
        if RE_PLAY in linea:
            play += 1
        if RE_CS.search(linea):
            errores_cs.append(linea.strip())
        elif RE_EXC.search(linea):
            excepciones.append(linea.strip())
        if RE_BUILD.search(linea):
            builds.append(linea.strip())
    return {"encontrado": True, "ruta": str(ruta), "modificado": fecha(ruta), "version": version,
            "proyecto": proyecto, "entradas_en_play": play,
            "errores_cs": len(errores_cs), "ejemplos_errores_cs": errores_cs[:EJEMPLOS],
            "excepciones": len(excepciones), "ejemplos_excepciones": excepciones[:EJEMPLOS],
            "lineas_build": len(builds), "ejemplos_build": builds[:EJEMPLOS]}


def buscar_git():
    git = shutil.which("git")
    if git:
        return git
    for c in (r"C:\Program Files\Git\cmd\git.exe", r"C:\Program Files\Git\bin\git.exe"):
        if Path(c).is_file():
            return c
    return None


def git(proyecto, *args):
    exe = buscar_git()
    if not exe:
        return None
    try:
        r = subprocess.run([exe, "-C", str(proyecto), *args], capture_output=True, text=True,
                           encoding="utf-8", errors="replace", timeout=60)
    except (OSError, subprocess.TimeoutExpired):
        return None
    return r.stdout.strip() if r.returncode == 0 else None


def misma_carpeta(a, b):
    try:
        return os.path.normcase(os.path.realpath(a)) == os.path.normcase(os.path.realpath(b))
    except OSError:
        return False


def analizar_copia(proyecto, raiz_actual, momento=None):
    info = {"ruta": str(proyecto) if proyecto else None, "existe": bool(proyecto and Path(proyecto).is_dir())}
    if not info["existe"]:
        return info
    info["misma_que_el_repositorio_actual"] = misma_carpeta(proyecto, raiz_actual)
    info["sha"] = git(proyecto, "rev-parse", "--short", "HEAD")
    # La copia puede haber avanzado después de la prueba: el commit de entonces sale del reflog.
    info["momento_del_registro"] = momento
    info["sha_en_el_registro"] = git(proyecto, "rev-parse", "--short", f"HEAD@{{{momento}}}") if momento else None
    estado = git(proyecto, "status", "--porcelain")
    info["archivos_modificados"] = None if estado is None else len([x for x in estado.splitlines() if x.strip()])
    cuenta = git(proyecto, "rev-list", "--left-right", "--count", "HEAD...origin/develop")
    info["adelante_detras_origin_develop"] = None
    if cuenta:
        partes = cuenta.split()
        if len(partes) == 2:
            info["adelante_detras_origin_develop"] = [int(partes[0]), int(partes[1])]
    return info


def exe_info(raiz):
    exe = Path(raiz) / "build/windows/Frente1936.exe"
    return {"ruta": str(exe), "existe": exe.is_file(), "modificado": fecha(exe) if exe.is_file() else None}


def ajustes_producto(proyecto):
    ruta = Path(proyecto) / "game/ProjectSettings/ProjectSettings.asset"
    if not ruta.is_file():
        return None, None
    texto = ruta.read_text(encoding="utf-8", errors="replace")
    c = re.search(r"^\s*companyName:\s*(.*?)\s*$", texto, re.MULTILINE)
    p = re.search(r"^\s*productName:\s*(.*?)\s*$", texto, re.MULTILINE)
    return (c.group(1) if c else None), (p.group(1) if p else None)


def analizar_player_log(proyecto, userprofile):
    empresa, producto = ajustes_producto(proyecto) if proyecto else (None, None)
    if not empresa or not producto:
        return {"encontrado": False, "motivo": "no se pudo leer companyName y productName"}
    ruta = Path(userprofile) / "AppData/LocalLow" / empresa / producto / "Player.log"
    if not ruta.is_file():
        return {"encontrado": False, "ruta": str(ruta)}
    lineas = leer_lineas(ruta)
    exc = [x.strip() for x in lineas if RE_EXC.search(x)]
    version = next((x.strip() for x in lineas if re.search(r"\b6000\.\d+\.\d+f\d+", x)), None)
    return {"encontrado": True, "ruta": str(ruta), "modificado": fecha(ruta), "excepciones": len(exc),
            "ejemplos_excepciones": exc[:EJEMPLOS], "version_unity": version}


def analizar_benchmark(raiz):
    base = Path(raiz) / "benchmarks/results"
    carpetas = sorted((d for d in base.iterdir() if d.is_dir()), key=lambda d: d.name) if base.is_dir() else []
    if not carpetas:
        return {"encontrado": False, "ruta": str(base)}
    c = carpetas[-1]
    archivos = sorted(c.iterdir())
    return {"encontrado": True, "carpeta": str(c), "modificado": fecha(c),
            "csv": [f.name for f in archivos if f.suffix == ".csv"],
            "invalidos": [f.name for f in archivos if f.name.endswith(".csv.invalid")],
            "resumen": (c / "resumen.md").is_file()}


def reunir(raiz, localappdata, userprofile):
    editor = Path(localappdata) / "Unity/Editor"
    logs = {"Editor.log": analizar_log_editor(editor / "Editor.log"),
            "Editor-prev.log": analizar_log_editor(editor / "Editor-prev.log")}
    origen = next((n for n, l in logs.items() if l.get("proyecto")), None)
    proyecto_log = logs[origen]["proyecto"] if origen else None
    momento = fecha(editor / origen) if origen else None
    proyecto = None
    if proyecto_log:
        p = Path(proyecto_log)
        proyecto = p.parent if p.name.lower() == "game" else p
    copia = analizar_copia(proyecto, raiz, momento)
    return {"editor": {"registros": logs, "copia_probada": copia},
            "build": {"en_copia_probada": exe_info(proyecto) if proyecto else None,
                      "en_repositorio_actual": exe_info(raiz),
                      "player_log": analizar_player_log(proyecto, userprofile)},
            "rendimiento": {"copia_probada": analizar_benchmark(proyecto) if proyecto else None,
                            "repositorio_actual": analizar_benchmark(raiz)},
            "resultado_manual": "pendiente de anotar por el usuario"}


def si_no(v):
    return "no encontrado" if v is None else str(v)


def lineas_log(nombre, l):
    if not l.get("encontrado"):
        return [f"- {nombre}: no encontrado ({l['ruta']})"]
    out = [f"- {nombre} (modificado {l['modificado']})",
           f"  - versión de Unity en el registro: {si_no(l['version'])}",
           f"  - ruta del proyecto en el registro: {si_no(l['proyecto'])}",
           f"  - entradas en Play: {l['entradas_en_play']}",
           f"  - líneas `error CS`: {l['errores_cs']}",
           f"  - líneas con excepciones: {l['excepciones']}",
           f"  - líneas de build en el registro: {l['lineas_build']}" +
           ("" if l["lineas_build"] else " (no consta build desde el editor)")]
    for clave in ("ejemplos_errores_cs", "ejemplos_excepciones", "ejemplos_build"):
        for e in l[clave]:
            out.append(f"    - {clave.replace('ejemplos_', '')}: {e[:200]}")
    return out


def lineas_exe(titulo, e):
    if e is None:
        return [f"- {titulo}: no encontrado (copia desconocida)"]
    if not e["existe"]:
        return [f"- {titulo}: no encontrado ({e['ruta']})"]
    return [f"- {titulo}: existe, modificado {e['modificado']} ({e['ruta']})"]


def lineas_bench(titulo, b):
    if b is None:
        return [f"- {titulo}: no encontrado (copia desconocida)"]
    if not b["encontrado"]:
        return [f"- {titulo}: no encontrado ({b['ruta']})"]
    return [f"- {titulo}: carpeta más reciente {b['carpeta']} (modificada {b['modificado']})",
            f"  - CSV: {len(b['csv'])} ({', '.join(b['csv']) or 'ninguno'})",
            f"  - CSV inválidos: {len(b['invalidos'])} ({', '.join(b['invalidos']) or 'ninguno'})",
            f"  - resumen.md: {'sí' if b['resumen'] else 'no'}"]


def markdown(d):
    ed, bu, re_ = d["editor"], d["build"], d["rendimiento"]
    out = ["## Editor", "", "Lo que muestran los registros:", ""]
    for n, l in ed["registros"].items():
        out += lineas_log(n, l)
    c = ed["copia_probada"]
    out += ["", "Copia indicada por el registro:", ""]
    if not c["ruta"]:
        out.append("- ruta del proyecto: no encontrado")
    elif not c["existe"]:
        out.append(f"- {c['ruta']}: la carpeta no existe")
    else:
        ad = c["adelante_detras_origin_develop"]
        out += [f"- carpeta: {c['ruta']}",
                f"- commit cuando se escribió el registro ({si_no(c['momento_del_registro'])}, según el reflog): "
                f"{si_no(c['sha_en_el_registro'])}",
                f"- commit actual de la copia: {si_no(c['sha'])}",
                f"- archivos modificados: {si_no(c['archivos_modificados'])}",
                "- respecto a origin/develop (sin fetch): " +
                ("no encontrado" if ad is None else f"{ad[0]} por delante, {ad[1]} por detrás"),
                "- misma carpeta que este repositorio: " + ("sí" if c["misma_que_el_repositorio_actual"] else "no")]
        if c["sha_en_el_registro"] and c["sha"] and c["sha_en_el_registro"] != c["sha"]:
            out.append("- AVISO: la copia ha cambiado de commit después de la prueba; vale el commit del registro.")
        if not c["misma_que_el_repositorio_actual"]:
            out.append("- AVISO: se probó otra copia.")
    out += ["", "## Build de Windows", ""]
    out += lineas_exe("build/windows/Frente1936.exe en la copia probada", bu["en_copia_probada"])
    out += lineas_exe("build/windows/Frente1936.exe en este repositorio", bu["en_repositorio_actual"])
    p = bu["player_log"]
    if not p["encontrado"]:
        out.append(f"- Player.log: no encontrado ({p.get('ruta') or p.get('motivo')})")
    else:
        out += [f"- Player.log (modificado {p['modificado']}): {p['ruta']}",
                f"  - versión de Unity en el registro: {si_no(p['version_unity'])}",
                f"  - líneas con excepciones: {p['excepciones']}"]
        out += [f"    - {e[:200]}" for e in p["ejemplos_excepciones"]]
    out += ["", "## Rendimiento", ""]
    out += lineas_bench("copia probada", re_["copia_probada"])
    out += lineas_bench("este repositorio", re_["repositorio_actual"])
    out += ["", "Resultado de la prueba manual: lo anota el usuario"]
    return "\n".join(out) + "\n"


def main():
    p = argparse.ArgumentParser()
    p.add_argument("--json", action="store_true")
    p.add_argument("--localappdata", default=os.environ.get("LOCALAPPDATA", ""))
    p.add_argument("--userprofile", default=os.environ.get("USERPROFILE", str(Path.home())))
    a = p.parse_args()
    datos = reunir(RAIZ, a.localappdata, a.userprofile)
    sys.stdout.reconfigure(encoding="utf-8")
    print(json.dumps(datos, ensure_ascii=False, indent=2) if a.json else markdown(datos))
    return 0


if __name__ == "__main__":
    sys.exit(main())
