"""Dibuja la planta de un escenario (.scenario) en un PNG, sin dependencias.

Uso: python -I tools/plano_escenario.py <escenario> <salida.png> [píxeles por metro, 4 por defecto] [x0 y0 x1 y1]

Con las cuatro últimas cifras recorta la ventana indicada en metros del núcleo.

Norte arriba (y del núcleo hacia abajo). Colores: casas huecas en marrón con sus puertas, bloques macizos en gris
oscuro, coberturas bajas en gris claro, muros destructibles en naranja (más claro si están dañados, rayado si
medio derruidos, sin relleno si destruidos), vallas en amarillo, barricadas en rojo, sacos en ocre, sectores en
azul, referencias en blanco, camiones y desembarcos en verde. Calles: calzada en marrón oscuro, caminos en ocre y
pasos interiores o umbrales en verde azulado, todos con su anchura real. Cuadrícula cada 10 m.
"""
import math
import os
import struct
import sys
import zlib

DOOR = 3.0
WALL = 0.4


def png(path, w, h, px):
    raw = b"".join(b"\x00" + bytes(px[y * w * 3:(y + 1) * w * 3]) for y in range(h))
    def chunk(t, d):
        return struct.pack(">I", len(d)) + t + d + struct.pack(">I", zlib.crc32(t + d) & 0xffffffff)
    with open(path, "wb") as f:
        f.write(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 2, 0, 0, 0))
                + chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b""))


def main():
    src, out = sys.argv[1], sys.argv[2]
    k = float(sys.argv[3]) if len(sys.argv) > 3 else 4.0
    window = tuple(map(float, sys.argv[4:8])) if len(sys.argv) > 7 else None
    items = []
    size = (100.0, 100.0)
    mirror = False
    def expanded(path):
        # F03-040: las plantas compartidas ('include archivo.inc') se leen desde la carpeta del escenario.
        for raw in open(path, encoding="utf-8-sig"):
            words = raw.split("#")[0].split()
            if len(words) == 2 and words[0] == "include":
                yield from expanded(os.path.join(os.path.dirname(path), words[1]))
            else:
                yield raw

    for line in expanded(src):
        w = line.split("#")[0].split()
        if not w:
            continue
        if w[0] == "size":
            size = (float(w[1]), float(w[2]))
        elif w[0] == "symmetry":
            mirror = True
        items.append(w)
    W, H = int(size[0] * k), int(size[1] * k)
    px = bytearray([150, 140, 105] * W * H)

    def rect(x0, y0, x1, y1, c, hatch=False, frame=False):
        a, b = int(round(x0 * k)), int(round(y0 * k))
        e, f = max(a + 1, int(round(x1 * k))), max(b + 1, int(round(y1 * k)))
        for y in range(max(0, b), min(H, f)):
            for x in range(max(0, a), min(W, e)):
                if hatch and (x + y) % 4 > 1:
                    continue
                if frame and a < x < e - 1 and b < y < f - 1:
                    continue
                i = (y * W + x) * 3
                px[i:i + 3] = bytes(c)

    def circle(cx, cy, r, c):
        for t in range(720):
            x = int((cx + r * math.cos(t * math.pi / 360)) * k)
            y = int((cy + r * math.sin(t * math.pi / 360)) * k)
            if 0 <= x < W and 0 <= y < H:
                px[(y * W + x) * 3:(y * W + x) * 3 + 3] = bytes(c)

    for gx in range(0, int(size[0]) + 1, 10):
        rect(gx, 0, gx + 0.25 / k * 4 * 0.25, size[1], (140, 130, 98))
    for gy in range(0, int(size[1]) + 1, 10):
        rect(0, gy, size[0], gy + 0.25 / k * 4 * 0.25, (140, 130, 98))

    def ribbon(ax, ay, bx, by, width, c):
        length = math.hypot(bx - ax, by - ay)
        if length < 1e-6:
            return
        ux, uy = (bx - ax) / length, (by - ay) / length
        half = width / 2
        x0, x1 = int((min(ax, bx) - half) * k), int((max(ax, bx) + half) * k) + 1
        y0, y1 = int((min(ay, by) - half) * k), int((max(ay, by) + half) * k) + 1
        for y in range(max(0, y0), min(H, y1)):
            for x in range(max(0, x0), min(W, x1)):
                mx, my = (x + 0.5) / k - ax, (y + 0.5) / k - ay
                along = mx * ux + my * uy
                if 0 <= along <= length and abs(mx * -uy + my * ux) <= half:
                    px[(y * W + x) * 3:(y * W + x) * 3 + 3] = bytes(c)

    def streets(inside):
        for w in items:
            if w[0] != "street":
                continue
            area = w[7] if len(w) > 7 else "exterior"
            if (area != "exterior") != inside:
                continue
            ax, ay, bx, by, width = map(float, w[1:6])
            colour = (45, 125, 120) if inside else (105, 72, 45) if w[6] == "road" else (214, 190, 130)
            for a, b, c, d in copies(ax, ay, bx, by):
                ribbon(a, b, c, d, width, colour)

    def copies(x0, y0, x1, y1):
        yield x0, y0, x1, y1
        if mirror:
            yield size[0] - x1, size[1] - y1, size[0] - x0, size[1] - y0

    def house(x0, y0, x1, y1, doors):
        walls = {"y0": (x0, y0, x1, y0 + WALL), "y1": (x0, y1 - WALL, x1, y1), "x0": (x0, y0, x0 + WALL, y1), "x1": (x1 - WALL, y0, x1, y1)}
        rect(x0, y0, x1, y1, (176, 160, 120))
        for edge, (a, b, c, d) in walls.items():
            gaps = [o for e, o in doors if e == edge]
            along = edge in ("y0", "y1")
            start = a if along else b
            end = c if along else d
            cuts = sorted((start + o - DOOR / 2, start + o + DOOR / 2) for o in gaps)
            pos = start
            for g0, g1 in cuts + [(end, end)]:
                if g0 > pos:
                    if along:
                        rect(pos, b, g0, d, (95, 60, 35))
                    else:
                        rect(a, pos, c, g0, (95, 60, 35))
                pos = g1

    streets(False)
    for w in items:
        t = w[0]
        if t in ("edificio", "decorado"):
            # Modelo de la galería: 'edificio|decorado clave x y ancho fondo [giro]'. El edificio es macizo; el
            # decorado (empedrado, acequia, arbolado) se pisa y solo se enmarca.
            x, y, sx, sy = map(float, w[2:6])
            for a, b, c, d in copies(x, y, x + sx, y + sy):
                if t == "edificio":
                    rect(a, b, c, d, (120, 84, 60))
                else:
                    rect(a, b, c, d, (120, 150, 90), frame=True)
            continue
        if t in ("wall", "cover", "barricade", "sandbags", "breakable"):
            x, y, sx, sy = map(float, w[1:5])
            for a, b, c, d in copies(x, y, x + sx, y + sy):
                if t == "wall":
                    rect(a, b, c, d, (70, 68, 64))
                elif t == "cover":
                    rect(a, b, c, d, (200, 198, 190))
                elif t == "barricade":
                    rect(a, b, c, d, (200, 40, 30))
                elif t == "sandbags":
                    rect(a, b, c, d, (150, 110, 40), frame=True)
                else:
                    state = w[6] if len(w) > 6 else "intact"
                    col = (230, 120, 30) if w[5] == "wall" else (240, 220, 60)
                    if w[5] == "fence" and min(sx, sy) >= 0.6:
                        col = (120, 110, 95)
                    if state == "damaged":
                        col = tuple(min(255, v + 40) for v in col)
                    rect(a, b, c, d, col, hatch=state == "partial", frame=state == "destroyed")
        elif t == "house":
            x, y, sx, sy = map(float, w[1:5])
            doors = [(d.split("@")[0], float(d.split("@")[1])) for d in w[5:]]
            house(x, y, x + sx, y + sy, doors)
            if mirror:
                flip = {"x0": "x1", "x1": "x0", "y0": "y1", "y1": "y0"}
                md = [(flip[e], (sy if e in ("x0", "x1") else sx) - o) for e, o in doors]
                house(size[0] - x - sx, size[1] - y - sy, size[0] - x, size[1] - y, md)
    streets(True)
    for w in items:
        if w[0] == "sector":
            circle(float(w[2]), float(w[3]), float(w[4]), (40, 70, 200))
        elif w[0] == "landmark":
            rect(float(w[1]) - 0.7, float(w[2]) - 0.7, float(w[1]) + 0.7, float(w[2]) + 0.7, (255, 255, 255))
        elif w[0] in ("truck", "dropoff"):
            x, y = float(w[1]), float(w[2])
            for a, b, c, d in copies(x - 1, y - 1, x + 1, y + 1):
                rect(a, b, c, d, (30, 150, 50) if w[0] == "truck" else (120, 230, 120))
        elif w[0] == "base":
            for bx in w[1:3]:
                rect(float(bx) - 1, 0, float(bx) + 1, size[1], (60, 90, 160), hatch=True)
    if window:
        a, b = max(0, int(window[0] * k)), max(0, int(window[1] * k))
        e, f = min(W, int(window[2] * k)), min(H, int(window[3] * k))
        px = bytearray(b"".join(bytes(px[(y * W + a) * 3:(y * W + e) * 3]) for y in range(b, f)))
        W, H = e - a, f - b
    png(out, W, H, px)


if __name__ == "__main__":
    main()
