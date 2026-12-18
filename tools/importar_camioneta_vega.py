"""Extrae dos mallas de la camioneta Grab3D Vintage Truck (CC0) y dos texturas usadas.

Uso: py -3 tools/importar_camioneta_vega.py <vintage-truck.glb> game/Assets/Resources/Vega

No abre Unity ni necesita paquetes. El GLB se convierte a dos OBJ para el importador
nativo: OBJ conserva el sistema diestro del GLB (+Z morro, Y arriba). El importador
OBJ de Unity hace su propia conversión a coordenadas zurdas; no se invierte X una
segunda vez ni se cambia el orden de las caras. Las transformaciones de los nodos se
hornean; las ruedas se excluyen para conservar las ruedas móviles, asientos y
colisiones ya existentes del juego.

El resultado es una adaptación visual provisional de estilo años 40, no una
identificación histórica de un camión concreto de 1936.
"""
import hashlib
import json
import struct
import sys
from pathlib import Path

GLB_SHA256 = "091e548927630616b367b765eb8a808c834cf2d606725e4b96b0f268bf1ac5db"
GUID_SEED = "frente1936-vega-vintage-truck-"


def guid(name):
    return hashlib.md5((GUID_SEED + name).encode("utf-8")).hexdigest()


def vectors(doc, binary, primitive, name):
    accessor = doc["accessors"][primitive["attributes"][name]]
    view = doc["bufferViews"][accessor["bufferView"]]
    start = view.get("byteOffset", 0) + accessor.get("byteOffset", 0)
    stride = view.get("byteStride", 12 if name != "TEXCOORD_0" else 8)
    fmt = "fff" if name != "TEXCOORD_0" else "ff"
    assert accessor["componentType"] == 5126 and not accessor.get("normalized", False)
    return [struct.unpack_from("<" + fmt, binary, start + i * stride) for i in range(accessor["count"])]


def indices(doc, binary, primitive):
    accessor = doc["accessors"][primitive["indices"]]
    assert accessor["componentType"] == 5123, "se esperan índices unsigned short"
    view = doc["bufferViews"][accessor["bufferView"]]
    start = view.get("byteOffset", 0) + accessor.get("byteOffset", 0)
    return struct.unpack_from("<%dH" % accessor["count"], binary, start)


def transform(v, translation):
    # OBJ conserva el sistema diestro del GLB: Unity OBJ realiza su conversión.
    return (v[0] + translation[0], v[1] + translation[1], v[2] + translation[2])


def convert_mesh(doc, binary, node, name):
    assert "matrix" not in node and "rotation" not in node and "scale" not in node
    mesh = doc["meshes"][node["mesh"]]
    assert len(mesh["primitives"]) == 1, "una sola superficie por pieza"
    primitive = mesh["primitives"][0]
    assert primitive.get("mode", 4) == 4
    translation = node.get("translation", (0, 0, 0))
    position = vectors(doc, binary, primitive, "POSITION")
    normal = vectors(doc, binary, primitive, "NORMAL")
    uv = vectors(doc, binary, primitive, "TEXCOORD_0")
    corners = []
    for tri in range(0, len(indices(doc, binary, primitive)), 3):
        face = []
        for index in indices(doc, binary, primitive)[tri:tri + 3]:
            p = transform(position[index], translation)
            n = normal[index]
            face.append((p, n, uv[index]))
        corners.append((face[0], face[1], face[2]))
    lines = [
        "# Grab3D Vintage Truck, CC0 1.0. tools/importar_camioneta_vega.py",
        "# Adaptacion provisional a Frente 1936; origen en el centro del chasis.",
        "o " + name,
    ]
    for face in corners:
        for p, n, t in face:
            lines.extend(("v %.7f %.7f %.7f" % p, "vt %.7f %.7f" % t, "vn %.7f %.7f %.7f" % n))
    for i in range(len(corners)):
        a = i * 3 + 1
        lines.append("f %d/%d/%d %d/%d/%d %d/%d/%d" % (a, a, a, a + 1, a + 1, a + 1, a + 2, a + 2, a + 2))
    bounds = [(min(p[j] for f in corners for p, _, _ in f), max(p[j] for f in corners for p, _, _ in f)) for j in range(3)]
    return "\n".join(lines) + "\n", bounds


def write_metadata(out, names, images):
    for name in names:
        (out / (name + ".obj.meta")).write_text(
            "fileFormatVersion: 2\nguid: %s\nModelImporter:\n  externalObjects: {}\n  materials:\n    materialImportMode: 0\n  animationType: 0\n  importAnimation: 0\n" % guid(name),
            encoding="utf-8", newline="\n")
    for filename in images:
        (out / (filename + ".meta")).write_text(
            "fileFormatVersion: 2\nguid: %s\nTextureImporter:\n  externalObjects: {}\n  mipmaps:\n    enableMipMap: 1\n    sRGBTexture: 1\n  textureSettings:\n    filterMode: 2\n    aniso: 4\n    wrapU: 0\n    wrapV: 0\n    wrapW: 0\n  maxTextureSize: 2048\n" % guid(filename),
            encoding="utf-8", newline="\n")
    (out / "Vega.meta").write_text("fileFormatVersion: 2\nguid: %s\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n" % guid("folder"), encoding="utf-8", newline="\n")


def main():
    if len(sys.argv) != 3:
        raise SystemExit(__doc__)
    source, out = Path(sys.argv[1]), Path(sys.argv[2])
    raw = source.read_bytes()
    digest = hashlib.sha256(raw).hexdigest()
    if digest != GLB_SHA256:
        raise SystemExit("SHA-256 inesperado: " + digest)
    if raw[:4] != b"glTF":
        raise SystemExit("No es GLB")
    length, kind = struct.unpack_from("<II", raw, 12)
    if kind != 0x4E4F534A:
        raise SystemExit("Falta el bloque JSON")
    doc = json.loads(raw[20:20 + length])
    binary = raw[20 + length + 8:]
    out.mkdir(parents=True, exist_ok=True)
    pieces = (("vintage-truck_body", "VegaVintageBody"), ("vintage-truck_tailgate", "VegaVintageTailgate"))
    bounds = {}
    for node_name, name in pieces:
        node = next(n for n in doc["nodes"] if n.get("name") == node_name)
        text, bounds[name] = convert_mesh(doc, binary, node, name)
        (out / (name + ".obj")).write_text(text, encoding="utf-8", newline="\n")
    images = []
    for image_index, filename in ((1, "VegaVintageBody.jpg"), (4, "VegaVintageTailgate.jpg")):
        image = doc["images"][image_index]
        view = doc["bufferViews"][image["bufferView"]]
        start = view.get("byteOffset", 0)
        data = binary[start:start + view["byteLength"]]
        if data[:2] != b"\xff\xd8":
            raise SystemExit("La textura seleccionada no es JPEG")
        (out / filename).write_bytes(data)
        images.append(filename)
    write_metadata(out, [name for _, name in pieces], images)
    wheels = []
    for node in doc["nodes"]:
        if "_wheel_" not in node.get("name", ""):
            continue
        wheels.append({"name": node["name"], "unity_hub_m": transform(node["translation"], (0, 0, 0))})
    report = {
        "source": doc["asset"],
        "sha256": digest,
        "license": "CC0-1.0",
        "attribution": "Grab3D Vintage Truck; adaptacion provisional de estilo anos 40",
        "meshes": bounds,
        "wheel_hubs": wheels,
        "triangle_count": 14469,
        "runtime_colliders_added": 0,
        "third_party_code_imported": False,
    }
    (out / "importacion.json").write_text(json.dumps(report, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(json.dumps(report, ensure_ascii=False, indent=2))


if __name__ == "__main__":
    main()
