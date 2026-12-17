"""Importa piezas del Fantasy Town Kit 2.0 de Kenney (CC0) a game/Assets/Resources/KenneyTown/.

Uso: python -I tools/importar_kenney_town.py <kenney_fantasy-town-kit.zip> <carpeta de salida>

Cada OBJ se gira 90 grados sobre el eje vertical (el largo de las piezas de muro pasa al eje x), se centra en x y z,
se apoya en y = 0 y se escala a una caja de 1 x 1 x 1 m: el juego le da el tamaño real. Se quitan los colores de
vértice y la referencia al material (el juego usa la paleta `KenneyTownPalette.png`). Las normales se ajustan a la
nueva escala. Comprueba el SHA-256 del ZIP para que el resultado sea reproducible.
"""
import hashlib
import math
import os
import sys
import zipfile

ZIP_SHA256 = "1a7530c09f4d2fa2cdee259876f089334f8b1f27fa86a0c4f54ef86cdd8676ef"
PIECES = {
    "wall": "TownWall",
    "wall-broken": "TownWallBroken",
    "wall-half": "TownWallHalf",
    "wall-block-half": "TownStoneBlockHalf",
    "fence": "TownFence",
    "fence-broken": "TownFenceBroken",
    "cart": "TownCart",
    "cart-high": "TownCartHigh",
    "stall": "TownStall",
    "stall-bench": "TownStallBench",
    "lantern": "TownLantern",
    "tree-crooked": "TownTreeCrooked",
    "tree-high-round": "TownTreeRound",
    "rock-large": "TownRockLarge",
    "rock-wide": "TownRockWide",
    "rock-small": "TownRockSmall",
}
GUID_SEED = "frente1936-kenney-town-"


def guid(name):
    return hashlib.md5((GUID_SEED + name).encode("utf-8")).hexdigest()


def convert(text):
    vs, vns, out = [], [], []
    for line in text.splitlines():
        w = line.split()
        if not w:
            continue
        if w[0] == "v":
            x, y, z = map(float, w[1:4])
            vs.append((z, y, -x))
        elif w[0] == "vn":
            x, y, z = map(float, w[1:4])
            vns.append((z, y, -x))
    lo = [min(v[i] for v in vs) for i in range(3)]
    hi = [max(v[i] for v in vs) for i in range(3)]
    size = [max(hi[i] - lo[i], 1e-6) for i in range(3)]
    cx, cz = (lo[0] + hi[0]) / 2.0, (lo[2] + hi[2]) / 2.0
    vi = ni = 0
    out.append("# Fantasy Town Kit 2.0, Kenney (www.kenney.nl), CC0 1.0. Normalizado por tools/importar_kenney_town.py")
    for line in text.splitlines():
        w = line.split()
        if not w or w[0] in ("mtllib", "usemtl", "#"):
            continue
        if w[0] == "v":
            x, y, z = vs[vi]
            vi += 1
            out.append("v %.5f %.5f %.5f" % ((x - cx) / size[0], (y - lo[1]) / size[1], (z - cz) / size[2]))
        elif w[0] == "vn":
            x, y, z = vns[ni]
            ni += 1
            x, y, z = x * size[0], y * size[1], z * size[2]
            n = math.sqrt(x * x + y * y + z * z) or 1.0
            out.append("vn %.5f %.5f %.5f" % (x / n, y / n, z / n))
        else:
            out.append(line.strip())
    return "\n".join(out) + "\n"


def main():
    source, target = sys.argv[1], sys.argv[2]
    data = open(source, "rb").read()
    digest = hashlib.sha256(data).hexdigest()
    if digest != ZIP_SHA256:
        sys.exit("SHA-256 inesperado: " + digest)
    z = zipfile.ZipFile(source)
    os.makedirs(target, exist_ok=True)
    for piece, name in PIECES.items():
        text = z.read("Models/OBJ format/%s.obj" % piece).decode("utf-8")
        with open(os.path.join(target, name + ".obj"), "w", encoding="utf-8", newline="\n") as f:
            f.write(convert(text))
        with open(os.path.join(target, name + ".obj.meta"), "w", encoding="utf-8", newline="\n") as f:
            f.write("fileFormatVersion: 2\nguid: %s\nModelImporter:\n  externalObjects: {}\n  materials:\n    materialImportMode: 0\n  animationType: 0\n  importAnimation: 0\n" % guid(name))
    with open(os.path.join(target, "KenneyTownPalette.png"), "wb") as f:
        f.write(z.read("Models/OBJ format/Textures/colormap.png"))
    with open(os.path.join(target, "KenneyTownPalette.png.meta"), "w", encoding="utf-8", newline="\n") as f:
        f.write("fileFormatVersion: 2\nguid: %s\nTextureImporter:\n  externalObjects: {}\n  mipmaps:\n    enableMipMap: 0\n    sRGBTexture: 1\n  textureSettings:\n    filterMode: 0\n    wrapU: 1\n    wrapV: 1\n    wrapW: 1\n" % guid("palette"))
    with open(os.path.join(target, "License.txt"), "wb") as f:
        f.write(z.read("License.txt"))
    print("piezas:", len(PIECES))


if __name__ == "__main__":
    main()
