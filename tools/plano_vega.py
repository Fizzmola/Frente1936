"""Plano editorial de Pueblo de la Vega, con etiquetas de la revisión 8.

Uso: python -I tools/plano_vega.py <escenario> <salida.png>
Combina la geometría dibujada por tools/plano_escenario.py con una composición editorial.
No simula capturas de Unity ni modifica el escenario.
"""
import math
import struct
import sys
import zlib
from pathlib import Path

K = 4
W, H = 1240, 760
OX, OY = 70, 100
COL = {
    "bg": (231, 225, 208), "ink": (46, 53, 48), "muted": (94, 103, 88),
    "ground": (185, 179, 146), "house": (151, 119, 81), "wall": (79, 77, 65),
    "door": (213, 217, 190), "field": (150, 168, 112), "blue": (52, 88, 127),
    "truck": (139, 76, 48), "foot": (41, 103, 87), "accent": (154, 105, 46),
}
FONT = {
    "A": ["01110", "10001", "10001", "11111", "10001", "10001", "10001"],
    "B": ["11110", "10001", "10001", "11110", "10001", "10001", "11110"],
    "C": ["01111", "10000", "10000", "10000", "10000", "10000", "01111"],
    "D": ["11110", "10001", "10001", "10001", "10001", "10001", "11110"],
    "E": ["11111", "10000", "10000", "11110", "10000", "10000", "11111"],
    "F": ["11111", "10000", "10000", "11110", "10000", "10000", "10000"],
    "G": ["01111", "10000", "10000", "10111", "10001", "10001", "01110"],
    "H": ["10001", "10001", "10001", "11111", "10001", "10001", "10001"],
    "I": ["111", "010", "010", "010", "010", "010", "111"],
    "J": ["00111", "00010", "00010", "00010", "10010", "10010", "01100"],
    "K": ["10001", "10010", "10100", "11000", "10100", "10010", "10001"],
    "L": ["10000", "10000", "10000", "10000", "10000", "10000", "11111"],
    "M": ["10001", "11011", "10101", "10101", "10001", "10001", "10001"],
    "N": ["10001", "11001", "11001", "10101", "10011", "10011", "10001"],
    "O": ["01110", "10001", "10001", "10001", "10001", "10001", "01110"],
    "P": ["11110", "10001", "10001", "11110", "10000", "10000", "10000"],
    "Q": ["01110", "10001", "10001", "10001", "10101", "10010", "01101"],
    "R": ["11110", "10001", "10001", "11110", "10100", "10010", "10001"],
    "S": ["01111", "10000", "10000", "01110", "00001", "00001", "11110"],
    "T": ["11111", "00100", "00100", "00100", "00100", "00100", "00100"],
    "U": ["10001", "10001", "10001", "10001", "10001", "10001", "01110"],
    "V": ["10001", "10001", "10001", "10001", "10001", "01010", "00100"],
    "W": ["10001", "10001", "10001", "10101", "10101", "11011", "10001"],
    "X": ["10001", "10001", "01010", "00100", "01010", "10001", "10001"],
    "Y": ["10001", "10001", "01010", "00100", "00100", "00100", "00100"],
    "Z": ["11111", "00001", "00010", "00100", "01000", "10000", "11111"],
    "0": ["01110", "10001", "10011", "10101", "11001", "10001", "01110"],
    "1": ["010", "110", "010", "010", "010", "010", "111"],
    "2": ["01110", "10001", "00001", "00010", "00100", "01000", "11111"],
    "3": ["11110", "00001", "00001", "01110", "00001", "00001", "11110"],
    "4": ["00010", "00110", "01010", "10010", "11111", "00010", "00010"],
    "5": ["11111", "10000", "10000", "11110", "00001", "00001", "11110"],
    "6": ["01110", "10000", "10000", "11110", "10001", "10001", "01110"],
    "7": ["11111", "00001", "00010", "00100", "01000", "01000", "01000"],
    "8": ["01110", "10001", "10001", "01110", "10001", "10001", "01110"],
    "9": ["01110", "10001", "10001", "01111", "00001", "00001", "01110"],
    ".": ["0", "0", "0", "0", "0", "0", "1"],
    ",": ["00", "00", "00", "00", "00", "01", "10"],
    "-": ["0000", "0000", "0000", "1111", "0000", "0000", "0000"],
    "+": ["00000", "00100", "00100", "11111", "00100", "00100", "00000"],
    "/": ["00001", "00001", "00010", "00100", "01000", "10000", "10000"],
    ":": ["0", "1", "0", "0", "0", "1", "0"],
    "(": ["001", "010", "100", "100", "100", "010", "001"],
    ")": ["100", "010", "001", "001", "001", "010", "100"],
}


def image():
    return bytearray(COL["bg"] * W * H)


def setpixel(px, x, y, color):
    if 0 <= x < W and 0 <= y < H:
        px[(y * W + x) * 3:(y * W + x) * 3 + 3] = bytes(color)


def rect(px, x0, y0, x1, y1, color):
    for y in range(max(0, int(y0)), min(H, int(y1))):
        for x in range(max(0, int(x0)), min(W, int(x1))):
            setpixel(px, x, y, color)


def line(px, x0, y0, x1, y1, color, width=1):
    steps = max(1, int(math.hypot(x1 - x0, y1 - y0) * 2))
    for i in range(steps + 1):
        t = i / steps
        x = round(x0 + (x1 - x0) * t)
        y = round(y0 + (y1 - y0) * t)
        rect(px, x - width // 2, y - width // 2, x + width // 2 + 1, y + width // 2 + 1, color)


def text(px, x, y, value, color=None, scale=2):
    color = color or COL["ink"]
    cursor = x
    for char in value.upper():
        if char == " ":
            cursor += 4 * scale
            continue
        glyph = FONT.get(char)
        if glyph is None:
            cursor += 4 * scale
            continue
        for row, bits in enumerate(glyph):
            for col, bit in enumerate(bits):
                if bit == "1":
                    rect(px, cursor + col * scale, y + row * scale, cursor + (col + 1) * scale, y + (row + 1) * scale, color)
        cursor += (len(glyph[0]) + 1) * scale


def xy(x, y):
    return OX + round(x * K), OY + round(y * K)


def path(px, points, color, width=2):
    for a, b in zip(points, points[1:]):
        line(px, *xy(*a), *xy(*b), color, width)


def circle(px, x, y, radius, color, width=1):
    for i in range(360):
        a = math.radians(i)
        b = math.radians(i + 1)
        line(px, *xy(x + math.cos(a) * radius, y + math.sin(a) * radius), *xy(x + math.cos(b) * radius, y + math.sin(b) * radius), color, width)


def house(px, w):
    x, y, sx, sy = map(float, w[1:5])
    rect(px, *xy(x, y), *xy(x + sx, y + sy), COL["house"])
    for edge, offset in (d.split("@") for d in w[5:]):
        offset = float(offset)
        if edge == "x0":
            rect(px, *xy(x - 0.35, y + offset - 1.5), *xy(x + 0.35, y + offset + 1.5), COL["door"])
        elif edge == "x1":
            rect(px, *xy(x + sx - 0.35, y + offset - 1.5), *xy(x + sx + 0.35, y + offset + 1.5), COL["door"])
        elif edge == "y0":
            rect(px, *xy(x + offset - 1.5, y - 0.35), *xy(x + offset + 1.5, y + 0.35), COL["door"])
        else:
            rect(px, *xy(x + offset - 1.5, y + sy - 0.35), *xy(x + offset + 1.5, y + sy + 0.35), COL["door"])


def write_png(path, px):
    raw = b"".join(b"\x00" + bytes(px[y * W * 3:(y + 1) * W * 3]) for y in range(H))
    def chunk(kind, data):
        return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data) & 0xffffffff)
    with open(path, "wb") as f:
        f.write(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", W, H, 8, 2, 0, 0, 0))
                + chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b""))


def main():
    src, out = sys.argv[1], sys.argv[2]
    items = [line.split("#")[0].split() for line in Path(src).read_text(encoding="utf-8-sig").splitlines()]
    items = [w for w in items if w]
    px = image()
    text(px, 52, 24, "PUEBLO DE LA VEGA / PLANTA DE LA REVISION 8", scale=3)
    text(px, 54, 58, "CASCO COMPACTO, PATIOS Y RELIEVE JUGABLE / NO ES UNA RECONSTRUCCION HISTORICA", COL["muted"], 1)
    rect(px, 52, 82, 932, 678, COL["ground"])
    for x in range(0, 217, 10):
        line(px, *xy(x, 0), *xy(x, 150), (170, 164, 133))
    for y in range(0, 151, 10):
        line(px, *xy(0, y), *xy(216, y), (170, 164, 133))
    for w in items:
        if w[0] in ("dress",) and w[1] in ("field", "beds", "olives", "orchard", "vines"):
            rect(px, *xy(*map(float, w[2:4])), *xy(float(w[2]) + float(w[4]), float(w[3]) + float(w[5])), COL["field"])
    for w in items:
        if w[0] == "wall":
            x, y, sx, sy = map(float, w[1:5])
            rect(px, *xy(x, y), *xy(x + sx, y + sy), COL["wall"])
        elif w[0] == "house":
            house(px, w)
    for w in items:
        if w[0] == "sector":
            circle(px, float(w[2]), float(w[3]), float(w[4]), COL["blue"], 1)
    # Recorridos publicados: calzada principal, acceso de labor y salida de Huerta.
    path(px, [(8, 75), (52, 77), (96, 77), (111, 76), (132, 83.5), (164, 83.5), (208, 83)], COL["truck"], 3)
    path(px, [(111, 76), (111, 99), (111, 122), (94, 128), (94, 146)], COL["truck"], 3)
    path(px, [(106, 76), (96, 88), (80, 96), (77, 105), (77, 111), (82, 112), (90, 114), (96, 113), (94, 128)], COL["foot"], 2)
    # Nombres, cotas y leyenda editorial.
    text(px, 342, 270, "IGLESIA", COL["ink"], 2)
    text(px, 338, 299, "COTA +5,5 M", COL["muted"], 1)
    text(px, 350, 392, "PLAZA", COL["blue"], 3)
    text(px, 336, 423, "POZO Y MERCADO", COL["muted"], 1)
    text(px, 510, 486, "AYUNTAMIENTO", COL["ink"], 2)
    text(px, 126, 360, "ERA RURAL", COL["ink"], 2)
    text(px, 115, 386, "COTA BAJA", COL["muted"], 1)
    text(px, 320, 586, "HUERTA", COL["ink"], 2)
    text(px, 306, 612, "COTA BAJA", COL["muted"], 1)
    text(px, 150, 512, "PATIO DE LABOR", COL["ink"], 1)
    text(px, 677, 252, "CORTIJO", COL["muted"], 1)
    text(px, 32, 690, "VERDE / PEATONAL", COL["foot"], 2)
    text(px, 280, 690, "MARRON / CAMION", COL["truck"], 2)
    text(px, 557, 690, "AZUL / OBJETIVOS", COL["blue"], 2)
    text(px, 784, 690, "F6 CALLE / F7 AEREA", COL["muted"], 1)
    # Panel lateral: recorrido y lectura del relieve.
    rect(px, 958, 82, 1206, 678, (218, 215, 196))
    text(px, 978, 104, "DOS ACCESOS", COL["ink"], 3)
    text(px, 978, 148, "A / RONDA", COL["truck"], 2)
    text(px, 978, 175, "CAMION Y PEATONES", COL["muted"], 1)
    text(px, 978, 199, "PENDIENTE SUAVE", COL["muted"], 1)
    text(px, 978, 240, "B / PASAJE LABOR", COL["foot"], 2)
    text(px, 978, 267, "SOLO PEATONES", COL["muted"], 1)
    text(px, 978, 291, "ESCALONES 2,2 M", COL["muted"], 1)
    text(px, 978, 334, "COTAS DEL NUCLEO", COL["ink"], 2)
    text(px, 978, 364, "PLAZA +5,5 M", COL["muted"], 2)
    text(px, 978, 390, "ERA 0,1 M", COL["muted"], 2)
    text(px, 978, 416, "HUERTA 0,2 M", COL["muted"], 2)
    text(px, 978, 462, "INTERIORES", COL["ink"], 2)
    text(px, 978, 489, "IGLESIA: 2 PUERTAS", COL["muted"], 1)
    text(px, 978, 513, "AYTO: 2 PUERTAS", COL["muted"], 1)
    text(px, 978, 537, "LABOR: 2 PUERTAS", COL["muted"], 1)
    text(px, 978, 583, "AREN NO CAMBIA", COL["muted"], 1)
    text(px, 978, 607, "RECURSOS CC0 EXISTENTES", COL["muted"], 1)
    text(px, 978, 631, "PLANO, NO CAPTURA UNITY", COL["muted"], 1)
    write_png(out, px)


if __name__ == "__main__":
    main()
