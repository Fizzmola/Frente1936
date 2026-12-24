"""Convierte los glTF de Poly Haven (CC0) elegidos en OBJ de una sola malla para Frente 1936.

Uso: py -3 -I tools/importar_cajas_militares.py CARPETA_PH game/Assets/Resources/Militar

Aplica la posición y el giro de cada pieza, centra la base en el origen y escribe el OBJ. Unity
invierte X al leer un OBJ, así que se escribe tal cual, sin espejo previo. Solo la biblioteca
estándar de Python.
"""
import json
import os
import struct
import sys

# destino: (carpeta, piezas elegidas por su final de nombre, material o None)
PIEZAS = {
    "CajaAbierta": ("old_military_crate", ("_b",)),
    "CajaCerrada": ("old_military_crate", ("lid_a", "loop_a", "latch_a", "crate_a")),
    "LataMunicion": ("ammo_box", ("",)),
    "Radio": ("vintage_radio_transceiver", ("transceiver", "_dial")),
    "RadioAccesorios": ("vintage_radio_transceiver", ("_cable", "_antenna", "antenna_plug_a", "antenna_plug_b")),
}


def read(doc, blob, index):
    a = doc["accessors"][index]
    view = doc["bufferViews"][a["bufferView"]]
    code, size = {5126: ("f", 4), 5125: ("I", 4), 5123: ("H", 2)}[a["componentType"]]
    n = {"SCALAR": 1, "VEC2": 2, "VEC3": 3}[a["type"]]
    step = view.get("byteStride", n * size)
    start = view.get("byteOffset", 0) + a.get("byteOffset", 0)
    return [struct.unpack_from("<%d%s" % (n, code), blob, start + i * step) for i in range(a["count"])]


def turn(q, v):
    x, y, z, w = q
    cx, cy, cz = y * v[2] - z * v[1] + w * v[0], z * v[0] - x * v[2] + w * v[1], x * v[1] - y * v[0] + w * v[2]
    return (v[0] + 2 * (y * cz - z * cy), v[1] + 2 * (z * cx - x * cz), v[2] + 2 * (x * cy - y * cx))


base = {}
for name, (folder, ends) in PIEZAS.items():
    path = os.path.join(sys.argv[1], folder)
    with open(os.path.join(path, folder + ".gltf"), encoding="utf-8") as f:
        doc = json.load(f)
    with open(os.path.join(path, doc["buffers"][0]["uri"]), "rb") as f:
        blob = f.read()
    places, normals, uvs, faces = [], [], [], []
    for node in doc["nodes"]:
        if "mesh" not in node or not node["name"].endswith(ends):
            continue
        q, t = node.get("rotation", (0, 0, 0, 1)), node.get("translation", (0, 0, 0))
        for p in doc["meshes"][node["mesh"]]["primitives"]:
            first = len(places) + 1
            places += [tuple(a + b for a, b in zip(turn(q, v), t)) for v in read(doc, blob, p["attributes"]["POSITION"])]
            normals += [turn(q, v) for v in read(doc, blob, p["attributes"]["NORMAL"])]
            uvs += read(doc, blob, p["attributes"]["TEXCOORD_0"])
            order = [i[0] + first for i in read(doc, blob, p["indices"])]
            faces += [order[i:i + 3] for i in range(0, len(order), 3)]
    low = [min(v[k] for v in places) for k in range(3)]
    high = [max(v[k] for v in places) for k in range(3)]
    # Los accesorios de la radio conservan el origen del cuerpo para que encajen.
    if name == "RadioAccesorios":
        middle = base["Radio"]
    else:
        middle = base[name] = ((low[0] + high[0]) / 2, low[1], (low[2] + high[2]) / 2)
    os.makedirs(sys.argv[2], exist_ok=True)
    with open(os.path.join(sys.argv[2], name + ".obj"), "w", newline="\n") as f:
        f.write("# Poly Haven, CC0. Ver docs/ASSET_LICENSES.md\no %s\n" % name)
        f.writelines("v %.4f %.4f %.4f\n" % tuple(a - b for a, b in zip(v, middle)) for v in places)
        f.writelines("vt %.4f %.4f\n" % (u, 1 - v) for u, v in uvs)
        f.writelines("vn %.3f %.3f %.3f\n" % v for v in normals)
        f.writelines("f %s\n" % " ".join("%d/%d/%d" % (i, i, i) for i in face) for face in faces)
    print(name, len(faces), "triángulos", [round(b - a, 2) for a, b in zip(low, high)])
