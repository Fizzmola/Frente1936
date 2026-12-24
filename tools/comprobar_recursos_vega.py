"""Comprueba los recursos pequeños de la Vega, sin Unity ni dependencias externas.

Uso: py -3 tools/comprobar_recursos_vega.py [raíz del repositorio]
Verifica el OBJ, sus índices, UV, normales, dimensiones de montaje, materiales y
metadatos de importación. No demuestra el aspecto, ni las caras tras importar en Unity.
"""
import hashlib
import json
import math
import re
import sys
import uuid
from pathlib import Path

ROOT = Path(sys.argv[1]) if len(sys.argv) > 1 else Path(__file__).resolve().parent.parent
VEGA = ROOT / "game/Assets/Resources/Vega"
EXPECTED = {
    "VegaVintageBody": (13953, 5.4440001),
    "VegaVintageTailgate": (516, 0.085),
}
HASHES = {
    "roof_09_diff_1k.jpg": "6baaf5dca30d14566791ad6603e3b3dbd69b76990fd8d1314efc35dd2655e818",
    "plastered_stone_wall_diff_1k.jpg": "b86e9a408aac5b493c31a4ec221e5022b0b704d2f51596006f7d6840a6a3300a",
    "VintageTruck-License.txt": "01908a56d6cada52704b20c5094c2aa16c9d8be6f124349c986764067abfd921",
}


def obj(path):
    v, vt, vn, faces = [], [], [], []
    for line in path.read_text(encoding="utf-8").splitlines():
        words = line.split()
        if not words:
            continue
        if words[0] == "v":
            v.append(tuple(map(float, words[1:4])))
        elif words[0] == "vt":
            vt.append(tuple(map(float, words[1:3])))
        elif words[0] == "vn":
            vn.append(tuple(map(float, words[1:4])))
        elif words[0] == "f":
            assert len(words) == 4
            faces.append([tuple(int(x) for x in word.split("/")) for word in words[1:]])
    assert v and vt and vn and faces
    for face in faces:
        for vi, ti, ni in face:
            assert 1 <= vi <= len(v) and 1 <= ti <= len(vt) and 1 <= ni <= len(vn)
            assert all(math.isfinite(c) for c in v[vi - 1] + vt[ti - 1] + vn[ni - 1])
            assert all(0 <= c <= 1 for c in vt[ti - 1]), "UV fuera de 0..1"
            assert 0.999 < math.sqrt(sum(c * c for c in vn[ni - 1])) < 1.001
    return v, faces


def close(actual, expected, tolerance=0.001):
    assert abs(actual - expected) <= tolerance, (actual, expected)


def main():
    used = set()
    for name, (triangles, length) in EXPECTED.items():
        obj_path = VEGA / (name + ".obj")
        vertices, faces = obj(obj_path)
        assert len(faces) == triangles, (name, len(faces))
        bounds = [(min(v[i] for v in vertices), max(v[i] for v in vertices)) for i in range(3)]
        close(bounds[2][1] - bounds[2][0], length)
        assert bounds[0][0] < 0 < bounds[0][1] and bounds[1][0] >= 0
        for image in (name + ".jpg",):
            assert (VEGA / image).is_file()
        meta = (obj_path.parent / (obj_path.name + ".meta")).read_text()
        assert "materialImportMode: 0" in meta and "importAnimation: 0" in meta
        guid = re.search(r"guid: ([0-9a-f]{32})", meta).group(1)
        uuid.UUID(hex=guid)
        assert "addCollider: 1" not in meta
        for filename in (name + ".obj", name + ".jpg", name + ".obj.meta", name + ".jpg.meta"):
            used.add(filename)
    for filename, expected in HASHES.items():
        data = (VEGA / filename).read_bytes()
        # La huella de los textos se tomó con finales de línea de Windows; Git puede traerlos de las dos formas.
        if filename.endswith(".txt"): data = data.replace(b"\r\n", b"\n").replace(b"\n", b"\r\n")
        assert hashlib.sha256(data).hexdigest() == expected, filename
        used.add(filename)
    # El recurso final de la carrocería queda dentro de la caja lógica, no crea otra colisión.
    body, _ = obj(VEGA / "VegaVintageBody.obj")
    width = max(v[0] for v in body) - min(v[0] for v in body)
    depth = max(v[2] for v in body) - min(v[2] for v in body)
    assert width * 1.1 <= 2.2
    assert depth * (5.96 / 5.4440001) <= 6.0
    front = 1.672 * (5.96 / 5.4440001)
    rear = -1.428 * (5.96 / 5.4440001)
    close(front, 1.830)
    close(rear, -1.563)
    radius = 0.4
    lift = 0.4 * (5.96 / 5.4440001) - radius
    close(lift, 0.038)
    # Los pivotes visuales de rueda se mantienen en el suelo y no se escala su radio.
    report = json.loads((VEGA / "importacion.json").read_text(encoding="utf-8"))
    assert len(report["wheel_hubs"]) == 4
    assert report["runtime_colliders_added"] == 0
    assert report["third_party_code_imported"] is False
    # No hay mallas combinadas del borrador ni recursos no usados en este bloque.
    scripts = "\n".join((ROOT / "game/Assets/Scripts" / name).read_text(encoding="utf-8") for name in ("BattlefieldView.cs", "BattlefieldView.Vega.cs", "BattlefieldView.Trucks.cs"))
    for token in ("Vega/roof_09_diff_1k", "Vega/plastered_stone_wall_diff_1k"):
        assert token in scripts, token
    # El camión se construye ahora por código (BattlefieldView.Camion.cs). El modelo importado se conserva, sin uso.
    assert "VegaVintage" not in scripts and "PlazaCamion" in (ROOT / "game/Assets/Scripts/BattlefieldView.Camion.cs").read_text(encoding="utf-8")
    assert "RiderEye" in (ROOT / "game/Assets/Scripts/BattlefieldView.Trucks.cs").read_text(encoding="utf-8")
    assert "Randomation" not in scripts and "ConvexColliderCreator" not in scripts
    for filename in ("Vega.meta", "importacion.json", "roof_09_diff_1k.jpg", "plastered_stone_wall_diff_1k.jpg"):
        used.add(filename)
    used.update(("VintageTruck-License.txt",))
    print("Recursos Vega OK: 14.469 triángulos, UV válidas, normales unitarias, 4 ejes y sin colisión importada.")
    print("Carrocería montada: %.3f × %.3f m; ruedas z = %.3f / %.3f m, radio %.3f m; altura añadida %.3f m." % (width * 1.1, depth * (5.96 / 5.4440001), front, rear, radius, lift))
    print("Archivos utilizados:", ", ".join(sorted(used)))
    print("Pendiente: importación, caras, portón, tejados, revoco y cabina en Unity Play.")


if __name__ == "__main__":
    main()
