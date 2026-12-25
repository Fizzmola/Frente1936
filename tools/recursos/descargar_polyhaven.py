"""Descarga los recursos CC0 aprobados de Poly Haven y comprueba su huella. Uso: python tools/recursos/descargar_polyhaven.py CARPETA"""
import hashlib, json, os, sys, urllib.request
from concurrent.futures import ThreadPoolExecutor

TEXTURAS = "rustic_stone_wall clay_roof_tiles_02 cobblestone_floor_08 brown_mud_leaves_01 burned_ground_01 rubble".split()
MODELOS = "old_military_crate wooden_crate_01 wine_barrel_01 shrub_04 dead_tree_trunk rock_face_01".split()
CIELOS = "fouriesburg_mountain_cloudy overcast_soil_puresky rogland_moonlit_night farm_sunset".split()
MAPAS = {"diffuse": "color", "diff": "color", "nor_gl": "relieve", "ao": "oclusion", "rough": "aspereza", "displacement": "altura"}


def pide(url):
    if not url.startswith(("https://api.polyhaven.com/", "https://dl.polyhaven.org/")):
        raise ValueError("origen inesperado: " + url)
    return urllib.request.urlopen(urllib.request.Request(url, headers={"User-Agent": "asset-downloader/1.0"}), timeout=60).read()


def lista(nombre):
    f = json.loads(pide("https://api.polyhaven.com/files/" + nombre))
    if nombre in CIELOS:
        yield nombre + ".hdr", f["hdri"]["4k"]["hdr"]
    elif nombre in MODELOS:
        m = f["fbx"]["2k"]["fbx"]
        yield nombre + ".fbx", m
        for ruta, d in m.get("include", {}).items():
            yield os.path.basename(ruta), d
    else:
        for clave, d in f.items():
            if clave.lower() in MAPAS and "2k" in d and "jpg" in d["2k"]:
                yield MAPAS[clave.lower()] + ".jpg", d["2k"]["jpg"]


def baja(tarea):
    destino, d = tarea
    if not (os.path.exists(destino) and hashlib.md5(open(destino, "rb").read()).hexdigest() == d["md5"]):
        datos = pide(d["url"])
        if hashlib.md5(datos).hexdigest() != d["md5"]:
            return "HUELLA MAL " + destino
        with open(destino, "wb") as s:
            s.write(datos)
    return "%-28s %-46s %6.1f MB" % (os.path.basename(os.path.dirname(destino)), os.path.basename(destino), os.path.getsize(destino) / 1e6)


if __name__ == "__main__":
    tareas = []
    for n in TEXTURAS + MODELOS + CIELOS:
        os.makedirs(os.path.join(sys.argv[1], n), exist_ok=True)
        tareas += [(os.path.join(sys.argv[1], n, a), d) for a, d in lista(n)]
    print("total %.0f MB" % (sum(d["size"] for _, d in tareas) / 1e6))
    if sum(d["size"] for _, d in tareas) > 350e6:
        sys.exit("mucho más de lo aprobado: no se descarga")
    with ThreadPoolExecutor(4) as hilos:
        for r in hilos.map(baja, tareas):
            print(r)
