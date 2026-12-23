"""Abre los dos pasos junto a la capilla del Pueblo Mediterráneo sin volver a importar el modelo.

  python -I tools/paso_plaza_mediterraneo.py

Aparta 1,2 m de la capilla las dos manzanas que la encerraban: mueve sus mallas en casco.bytes y sus huellas en
pueblo_mediterraneo_casco.inc a la vez, porque la vista solo usa el modelo si las dos cosas coinciden. Hay que
pasarlo una vez después de tools/importar_pueblo_mediterraneo.mjs; si ya está hecho, no toca nada.
"""
import glob
import gzip
import os
import struct
import sys

RAIZ = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "game", "Assets")
MALLA = glob.glob(os.path.join(RAIZ, "Resources", "PuebloMediterraneo", "casco.*"))
MALLA = next(m for m in MALLA if not m.endswith(".meta"))
CASCO = os.path.join(RAIZ, "StreamingAssets", "Scenarios", "pueblo_mediterraneo_casco.inc")
PASO = 1.2
# Huella vieja (x, y) -> desplazamiento; el pueblo es simétrico respecto a x = 108.
MUEVE = {(95.48, 66.03): -PASO, (100.48, 66.03): -PASO, (111.48, 66.03): PASO, (115.48, 66.03): PASO}
ZONAS = [(95.2, 104.85, -PASO), (111.15, 120.8, PASO)]

lineas = open(CASCO, encoding="utf-8").read().split("\n")
cambios = 0
for i, l in enumerate(lineas):
    p = l.split()
    if len(p) == 5 and p[0] == "wall" and (float(p[1]), float(p[2])) in MUEVE:
        p[1] = "%.2f" % (float(p[1]) + MUEVE[(float(p[1]), float(p[2]))])
        lineas[i] = " ".join(p)
        cambios += 1
if cambios == 0:
    sys.exit("el paso ya está abierto")
if cambios != 4:
    sys.exit("no reconozco las cuatro casas: %d" % cambios)

d = bytearray(gzip.decompress(open(MALLA, "rb").read()))
magia, materiales, huellas = struct.unpack_from("<iii", d, 0)
if magia != 0x32304D50:
    sys.exit("otra versión de malla")
o = 12
hechas = 0
for _ in range(huellas):
    x, y, w, h = struct.unpack_from("<iiii", d, o)
    if (x / 100, y / 100) in MUEVE:
        struct.pack_into("<i", d, o, x + round(MUEVE[(x / 100, y / 100)] * 100))
        hechas += 1
    o += 16
movidos = 0
for _ in range(materiales):
    nv, ni, _t = struct.unpack_from("<iii", d, o)
    o += 12 + 12
    base = o
    v = [struct.unpack_from("<fff", d, base + k * 32) for k in range(nv)]
    ind = struct.unpack_from("<%di" % ni, d, base + nv * 32)
    padre = list(range(nv))

    def raiz(a):
        while padre[a] != a:
            padre[a] = padre[padre[a]]
            a = padre[a]
        return a
    iguales = {}
    for k, q in enumerate(v):
        c = tuple(round(e, 3) for e in q)
        if c in iguales:
            padre[raiz(k)] = raiz(iguales[c])
        else:
            iguales[c] = k
    for k in range(0, ni, 3):
        a = raiz(ind[k])
        padre[raiz(ind[k + 1])] = a
        padre[raiz(ind[k + 2])] = a
    grupos = {}
    for k in range(nv):
        grupos.setdefault(raiz(k), []).append(k)
    for g in grupos.values():
        x0, x1 = min(v[k][0] for k in g), max(v[k][0] for k in g)
        y0, y1 = min(120 - v[k][2] for k in g), max(120 - v[k][2] for k in g)
        cx, cy = (x0 + x1) / 2, (y0 + y1) / 2
        for a, b, paso in ZONAS:
            # Piezas de esas casas y lo que llevan colgado; el pavimento de la plaza no.
            if a < cx < b and 65.4 < cy < 71.2 and x1 - x0 < 7 and y1 - y0 < 7:
                for k in g:
                    struct.pack_into("<f", d, base + k * 32, v[k][0] + paso)
                movidos += len(g)
    o = base + nv * 32 + ni * 4
if hechas != 4 or o != len(d):
    sys.exit("la malla no cuadra: %d huellas, %d de %d bytes" % (hechas, o, len(d)))
open(MALLA, "wb").write(gzip.compress(bytes(d), 9, mtime=0))
open(CASCO, "w", encoding="utf-8", newline="\n").write("\n".join(lineas))
print("paso abierto: 4 casas y %d vértices movidos" % movidos)
