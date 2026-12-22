"""Plano de trabajo de Pueblo de la Vega (P4-01), generado desde el escenario.

Uso: py -3 -I tools/plano_vega.py <escenario> <salida.png> [--titulo TEXTO] [--zonas ARCHIVO]

Lee el escenario y sus 'include' (vega_layout.inc) y dibuja, norte arriba y a escala:
- calles con su anchura real (calzada, caminos, umbrales e interiores), casas con sus puertas y muros;
- objetivos, líneas de despliegue, fases y apariciones de la Ofensiva, camiones y desembarcos;
- curvas de nivel cada metro y, en rojo rayado, las casillas de la rejilla de 2 m del núcleo con más de 30°;
- los puntos conflictivos conocidos (PUNTOS), numerados, y la puerta movida en P3-09;
- con --zonas, rectángulos de propuesta discontinuos ('ID x y ancho fondo texto' por línea, # comenta). Son un
  dibujo encima del plano: el escenario no cambia.

El relieve se recalcula con el mismo algoritmo que World.SetRelief y World.TerraceHouses: mesetas combinadas por
el máximo y una terraza plana por casa, guardada en float32. No admite 'symmetry'. Imprime en la salida estándar
los grupos de taludes y su distancia a la calle más próxima. No simula capturas de Unity ni modifica el escenario.
"""
import argparse
import math
import os
import struct
import sys
import unicodedata
import zlib
from array import array

CELDA = 2.0
MARGEN_TERRAZA, TRANSICION_TERRAZA = 1.0, 3.0
PUERTA = 3.0
MURO = 0.4
UMBRAL_TALUD = 30.0

K = 5
MX, MY = 64, 118
PANEL = 380
# Ventana del mapa en el lienzo (x0, y0, x1, y1); dibujar() la fija según el tamaño del escenario.
RECORTE = [0, 0, 10 ** 6, 10 ** 6]

COL = {
    "bg": (236, 231, 216), "ink": (40, 44, 40), "muted": (96, 100, 88),
    "bajo": (176, 178, 136), "alto": (222, 210, 170), "curva": (150, 140, 104),
    "campo": (150, 172, 110), "road": (104, 70, 44), "path": (212, 186, 124), "interior": (40, 128, 122),
    "casa": (178, 156, 118), "muro": (88, 56, 34), "puerta": (250, 246, 226), "macizo": (72, 70, 66),
    "cover": (206, 204, 196), "barricada": (200, 40, 30), "sacos": (150, 110, 40),
    "breakable": (226, 124, 36), "valla": (226, 204, 60), "talud": (205, 32, 32),
    "objetivo": (112, 56, 146), "bando0": (176, 46, 36), "bando1": (36, 62, 140),
    "ruta": (24, 24, 24), "panel": (224, 219, 200), "aviso": (180, 28, 28), "zona": (0, 112, 64),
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
    "@": ["01110", "10001", "10111", "10101", "10111", "10000", "01110"],
    "=": ["00000", "00000", "11111", "00000", "11111", "00000", "00000"],
    ">": ["10000", "01000", "00100", "00010", "00100", "01000", "10000"],
    "<": ["00001", "00010", "00100", "01000", "00100", "00010", "00001"],
    "%": ["11001", "11010", "00010", "00100", "01000", "01011", "10011"],
    "°": ["010", "101", "010", "000", "000", "000", "000"],
}

# Puntos conflictivos conocidos, con su fuente. Coordenadas del núcleo en metros (x este, y sur).
# tipo "talud": la prueba exige que haya una casilla de más de 30° a menos de 2 m.
PUNTOS = [
    (1, 78.0, 33.0, "talud", "ESCUELA (72,16): TALUD EN Y 32-34, CAMINO Y=33", "P3-09"),
    (2, 56.5, 73.0, "talud", "SUBIDA ERA-PLAZA: 34° JUNTO A CASA (60,59)", "P4-09"),
    (3, 76.5, 103.0, "talud", "FASE 2 OFENSIVA: 37° JUNTO A CASA (64,98)", "P4-09"),
    (4, 71.5, 89.0, "talud", "TALUD 1,85 M EN 2 M ENTRE (58,84) Y (73,84)", "P3-09"),
    (5, 81.0, 89.0, "estrecho", "CALLEJON DE 2 M A LA PUERTA OESTE DE (82,84)", "P3-09"),
]
# Puerta movida en P3-09: casa (58,84), de x1@5 (este, en 70,89) a y1@6 (sur, en 64,94).
PUERTA_P3_09 = (64.0, 94.0)

# Rótulos de los recorridos con nombre (VEGA_RECORRIDO.md), en metros.
ROTULOS = [
    (14, 70.5, "RONDA"), (114.5, 100, "RONDA"), (170, 79, "CALLE ESTE"), (36, 52, "CORRALES"),
    (125, 34, "CORRALES"), (41, 100, "ACEQUIA"), (128, 104, "ALMAZARA"), (96, 96, "PASAJE"),
    (119, 41, "CALLEJON"),
]


def plano(valor):
    """Mayúsculas sin acentos: la fuente de mapa de bits solo tiene ASCII y unos pocos signos."""
    out = []
    for ch in valor.upper():
        if ch in FONT or ch == " ":
            out.append(ch)
            continue
        base = unicodedata.normalize("NFD", ch)[0]
        out.append(base if base in FONT else " ")
    return "".join(out)


def ancho_texto(valor, escala):
    total = 0
    for ch in plano(valor):
        total += 4 * escala if ch == " " else (len(FONT[ch][0]) + 1) * escala
    return total


# ---- Lectura del escenario ------------------------------------------------------------------------------------

def leer(ruta):
    """Órdenes del escenario con sus 'include' expandidos, como Scenario.Read: rutas relativas a su carpeta."""
    out = []
    with open(ruta, encoding="utf-8-sig") as f:
        lineas = f.read().splitlines()
    for raw in lineas:
        w = raw.split("#")[0].split()
        if len(w) == 2 and w[0] == "include":
            out.extend(leer(os.path.join(os.path.dirname(ruta), w[1])))
        elif w:
            out.append(w)
    return out


class Escena:
    def __init__(self, ordenes):
        self.ordenes = ordenes
        self.ancho, self.alto = 100.0, 100.0
        self.casas, self.calles, self.mesas, self.sectores, self.hitos = [], [], [], [], []
        self.base, self.fases, self.apariciones, self.camiones, self.desembarcos = None, [], [], [], []
        self.modo, self.guarnicion, self.simetria, self.nombre = "", 0, False, ""
        for w in ordenes:
            t = w[0]
            if t == "size":
                self.ancho, self.alto = float(w[1]), float(w[2])
            elif t == "name":
                self.nombre = " ".join(w[1:])
            elif t == "symmetry":
                self.simetria = True
            elif t == "house":
                x, y, sx, sy = map(float, w[1:5])
                puertas = [(d.split("@")[0], float(d.split("@")[1])) for d in w[5:]]
                self.casas.append((x, y, x + sx, y + sy, puertas))
            elif t == "street":
                ax, ay, bx, by, anchura = map(float, w[1:6])
                self.calles.append((ax, ay, bx, by, anchura, w[6], w[7] if len(w) > 7 else "exterior"))
            elif t == "mesa":
                self.mesas.append(tuple(map(float, w[1:6])))
            elif t == "sector":
                self.sectores.append((w[1], float(w[2]), float(w[3]), float(w[4])))
            elif t == "landmark":
                self.hitos.append((float(w[1]), float(w[2]), " ".join(w[3:])))
            elif t == "base":
                self.base = (float(w[1]), float(w[2]))
            elif t == "phase":
                self.fases.append((float(w[1]), float(w[2]), " ".join(w[3:])))
            elif t == "phasespawn":
                self.apariciones.append((int(w[1]), int(w[2]), float(w[3]), float(w[4])))
            elif t == "truck":
                self.camiones.append((float(w[1]), float(w[2]), float(w[3]), int(w[4])))
            elif t == "dropoff":
                self.desembarcos.append((float(w[1]), float(w[2]), int(w[3])))
            elif t == "mode":
                self.modo = w[1]
            elif t == "garrison":
                self.guarnicion = int(w[1])

    def de(self, *tipos):
        return [w for w in self.ordenes if w[0] in tipos]


def puerta_en(casa, borde, desplazamiento):
    """Centro de una puerta: x0/x1 cuentan desde y0 a lo largo del muro; y0/y1, desde x0."""
    x0, y0, x1, y1, _ = casa
    if borde == "x0":
        return x0, y0 + desplazamiento
    if borde == "x1":
        return x1, y0 + desplazamiento
    if borde == "y0":
        return x0 + desplazamiento, y0
    return x0 + desplazamiento, y1


# ---- Relieve: réplica de World.SetRelief + World.TerraceHouses ------------------------------------------------

def mesa_en(m, x, y):
    mx, my, llano, base, altura = m
    d = math.sqrt((x - mx) * (x - mx) + (y - my) * (y - my))
    if d <= llano:
        return altura
    if d >= base:
        return 0.0
    t = 1.0 - (d - llano) / (base - llano)
    return altura * t * t * (3.0 - 2.0 * t)


def natural(mesas, x, y):
    h = 0.0
    for m in mesas:
        h = max(h, mesa_en(m, x, y))
    return h


class Relieve:
    def __init__(self, escena):
        if escena.simetria:
            raise ValueError("plano_vega no admite 'symmetry'")
        self.cols = int(escena.ancho / CELDA)
        self.filas = int(escena.alto / CELDA)
        self.paso = self.cols + 1
        self.h = array("f", [0.0] * (self.paso * (self.filas + 1)))
        self.vacio = not escena.mesas
        if self.vacio:
            return
        for r in range(self.filas + 1):
            for c in range(self.cols + 1):
                self.h[r * self.paso + c] = natural(escena.mesas, c * CELDA, r * CELDA)
        alcance = MARGEN_TERRAZA + TRANSICION_TERRAZA
        # Dos pasadas, como el núcleo: primero las transiciones y después las plataformas.
        for pasada in range(2):
            for x0, y0, x1, y1, _ in escena.casas:
                nivel = sum(natural(escena.mesas, px, py) / 4.0 for px, py in ((x0, y0), (x1, y0), (x1, y1), (x0, y1)))
                c0 = max(0, int(math.floor((x0 - alcance) / CELDA)))
                c1 = min(self.cols, int(math.ceil((x1 + alcance) / CELDA)))
                r0 = max(0, int(math.floor((y0 - alcance) / CELDA)))
                r1 = min(self.filas, int(math.ceil((y1 + alcance) / CELDA)))
                for r in range(r0, r1 + 1):
                    for c in range(c0, c1 + 1):
                        x, y = c * CELDA, r * CELDA
                        dx = max(0.0, max(x0 - x, x - x1))
                        dy = max(0.0, max(y0 - y, y - y1))
                        d = math.sqrt(dx * dx + dy * dy)
                        if d > alcance:
                            continue
                        if (pasada == 0) == (d <= MARGEN_TERRAZA):
                            continue
                        peso = 1.0 if d <= MARGEN_TERRAZA else 1.0 - (d - MARGEN_TERRAZA) / TRANSICION_TERRAZA
                        i = r * self.paso + c
                        self.h[i] = self.h[i] + (nivel - self.h[i]) * peso

    def suelo(self, x, y):
        """World.Ground: interpolación bilineal de la rejilla de 2 m."""
        if self.vacio:
            return 0.0
        fx = max(0.0, min(self.cols - 0.0001, x / CELDA))
        fy = max(0.0, min(self.filas - 0.0001, y / CELDA))
        c, r = int(fx), int(fy)
        u, v = fx - c, fy - r
        a, b = self.h[r * self.paso + c], self.h[r * self.paso + c + 1]
        d, e = self.h[(r + 1) * self.paso + c], self.h[(r + 1) * self.paso + c + 1]
        return (a * (1 - u) + b * u) * (1 - v) + (d * (1 - u) + e * u) * v

    def pendiente(self, c, r):
        """Pendiente media de la casilla (c, r) en grados: el gradiente en su centro, con las cuatro esquinas.

        Es la del plano que mejor se ajusta a la casilla. Las esquinas de la interpolación bilineal pueden dar más,
        pero no representan un tramo que se pise."""
        a, b = self.h[r * self.paso + c], self.h[r * self.paso + c + 1]
        d, e = self.h[(r + 1) * self.paso + c], self.h[(r + 1) * self.paso + c + 1]
        gx = ((b - a) + (e - d)) / (2 * CELDA)
        gy = ((d - a) + (e - b)) / (2 * CELDA)
        return math.degrees(math.atan(math.hypot(gx, gy)))

    def taludes(self, umbral=UMBRAL_TALUD):
        """Casillas con más pendiente que el umbral: {(c, r): grados}."""
        out = {}
        for r in range(self.filas):
            for c in range(self.cols):
                p = self.pendiente(c, r)
                if p > umbral:
                    out[(c, r)] = p
        return out


def grupos(taludes):
    """Agrupa casillas vecinas (8 vecinas) en zonas de talud."""
    pendientes, out = set(taludes), []
    while pendientes:
        semilla = pendientes.pop()
        pila, zona = [semilla], [semilla]
        while pila:
            c, r = pila.pop()
            for dc in (-1, 0, 1):
                for dr in (-1, 0, 1):
                    v = (c + dc, r + dr)
                    if v in pendientes:
                        pendientes.remove(v)
                        pila.append(v)
                        zona.append(v)
        out.append(zona)
    return out


def distancia_segmento(px, py, ax, ay, bx, by):
    dx, dy = bx - ax, by - ay
    l2 = dx * dx + dy * dy
    t = 0.0 if l2 < 1e-12 else max(0.0, min(1.0, ((px - ax) * dx + (py - ay) * dy) / l2))
    return math.hypot(px - ax - t * dx, py - ay - t * dy)


def resumen_taludes(escena, relieve):
    """Zonas de talud con su caja, su pendiente máxima y el borde de calle más próximo (0 = sobre la calle)."""
    tal = relieve.taludes()
    out = []
    for zona in grupos(tal):
        xs = [c * CELDA for c, _ in zona]
        ys = [r * CELDA for _, r in zona]
        maximo = max(tal[v] for v in zona)
        calle, nombre = 1e9, ""
        for c, r in zona:
            cx, cy = c * CELDA + 1.0, r * CELDA + 1.0
            for ax, ay, bx, by, anchura, clase, area in escena.calles:
                d = max(0.0, distancia_segmento(cx, cy, ax, ay, bx, by) - anchura / 2 - 1.0)
                if d < calle:
                    calle, nombre = d, clase if area == "exterior" else area
        out.append({"casillas": len(zona), "x0": min(xs), "y0": min(ys), "x1": max(xs) + CELDA, "y1": max(ys) + CELDA,
                    "max": maximo, "calle": calle, "clase": nombre})
    out.sort(key=lambda g: (g["calle"], -g["max"]))
    return tal, out


# ---- Lienzo -----------------------------------------------------------------------------------------------------

class Lienzo:
    def __init__(self, w, h, fondo):
        self.w, self.h = w, h
        self.px = bytearray(bytes(fondo) * (w * h))

    def punto(self, x, y, c):
        if 0 <= x < self.w and 0 <= y < self.h:
            i = (y * self.w + x) * 3
            self.px[i:i + 3] = bytes(c)

    def mezcla(self, x, y, c, a):
        if 0 <= x < self.w and 0 <= y < self.h:
            i = (y * self.w + x) * 3
            self.px[i:i + 3] = bytes(int(self.px[i + k] * (1 - a) + c[k] * a) for k in range(3))

    def rect(self, x0, y0, x1, y1, c):
        x0, x1 = max(0, int(round(x0))), min(self.w, int(round(x1)))
        y0, y1 = max(0, int(round(y0))), min(self.h, int(round(y1)))
        if x1 <= x0:
            return
        fila = bytes(c) * (x1 - x0)
        for y in range(y0, y1):
            i = (y * self.w + x0) * 3
            self.px[i:i + len(fila)] = fila

    def marco(self, x0, y0, x1, y1, c, grosor=1):
        self.rect(x0, y0, x1, y0 + grosor, c)
        self.rect(x0, y1 - grosor, x1, y1, c)
        self.rect(x0, y0, x0 + grosor, y1, c)
        self.rect(x1 - grosor, y0, x1, y1, c)

    def linea(self, x0, y0, x1, y1, c, grosor=1, trazo=0):
        largo = math.hypot(x1 - x0, y1 - y0)
        pasos = max(1, int(largo * 2))
        for i in range(pasos + 1):
            t = i / pasos
            if trazo and int(t * largo / trazo) % 2:
                continue
            x, y = round(x0 + (x1 - x0) * t), round(y0 + (y1 - y0) * t)
            self.rect(x - grosor // 2, y - grosor // 2, x + grosor // 2 + 1, y + grosor // 2 + 1, c)

    def circulo(self, x, y, radio, c, grosor=1, relleno=None):
        if relleno:
            for yy in range(int(y - radio), int(y + radio) + 1):
                medio = math.sqrt(max(0.0, radio * radio - (yy - y) ** 2))
                self.rect(x - medio, yy, x + medio + 1, yy + 1, relleno)
        n = max(24, int(radio * 8))
        for i in range(n):
            a, b = 2 * math.pi * i / n, 2 * math.pi * (i + 1) / n
            self.linea(x + math.cos(a) * radio, y + math.sin(a) * radio, x + math.cos(b) * radio, y + math.sin(b) * radio, c, grosor)

    def texto(self, x, y, valor, c, escala=1):
        cursor = x
        for ch in plano(valor):
            if ch == " ":
                cursor += 4 * escala
                continue
            glifo = FONT[ch]
            for fila, bits in enumerate(glifo):
                for col, bit in enumerate(bits):
                    if bit == "1":
                        self.rect(cursor + col * escala, y + fila * escala, cursor + (col + 1) * escala, y + (fila + 1) * escala, c)
            cursor += (len(glifo[0]) + 1) * escala
        return cursor - x

    def etiqueta(self, x, y, valor, c, escala=1, fondo=None):
        """Texto centrado en (x, y) con un recuadro claro detrás para que se lea sobre el mapa."""
        w, h = ancho_texto(valor, escala), 7 * escala
        x0, y0 = int(x - w / 2), int(y - h / 2)
        self.rect(x0 - 2, y0 - 2, x0 + w + 1, y0 + h + 2, fondo or COL["bg"])
        self.texto(x0, y0, valor, c, escala)

    def flecha(self, x0, y0, x1, y1, c, grosor=2, trazo=0):
        self.linea(x0, y0, x1, y1, c, grosor, trazo)
        a = math.atan2(y1 - y0, x1 - x0)
        for da in (2.6, -2.6):
            self.linea(x1, y1, x1 + math.cos(a + da) * 10, y1 + math.sin(a + da) * 10, c, grosor)

    def png(self, ruta):
        raw = b"".join(b"\x00" + bytes(self.px[y * self.w * 3:(y + 1) * self.w * 3]) for y in range(self.h))

        def trozo(tipo, datos):
            return struct.pack(">I", len(datos)) + tipo + datos + struct.pack(">I", zlib.crc32(tipo + datos) & 0xffffffff)
        with open(ruta, "wb") as f:
            f.write(b"\x89PNG\r\n\x1a\n" + trozo(b"IHDR", struct.pack(">IIBBBBB", self.w, self.h, 8, 2, 0, 0, 0))
                    + trozo(b"IDAT", zlib.compress(raw, 9)) + trozo(b"IEND", b""))


def xy(x, y):
    return MX + x * K, MY + y * K


def mezclar(a, b, t):
    return tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(3))


# ---- Dibujo -----------------------------------------------------------------------------------------------------

def cinta(lz, ax, ay, bx, by, anchura, c):
    largo = math.hypot(bx - ax, by - ay)
    if largo < 1e-6:
        return
    ux, uy = (bx - ax) / largo, (by - ay) / largo
    medio = anchura / 2
    px0, py0 = xy(min(ax, bx) - medio, min(ay, by) - medio)
    px1, py1 = xy(max(ax, bx) + medio, max(ay, by) + medio)
    for py in range(max(int(py0), RECORTE[1]), min(int(py1) + 1, RECORTE[3])):
        for px in range(max(int(px0), RECORTE[0]), min(int(px1) + 1, RECORTE[2])):
            mx, my = (px + 0.5 - MX) / K - ax, (py + 0.5 - MY) / K - ay
            a = mx * ux + my * uy
            if 0 <= a <= largo and abs(-mx * uy + my * ux) <= medio:
                lz.punto(px, py, c)


def suelo_y_curvas(lz, escena, relieve):
    w, h = int(escena.ancho * K), int(escena.alto * K)
    alto = max(relieve.h) if not relieve.vacio else 1.0
    alturas = [[relieve.suelo((x + 0.5) / K, (y + 0.5) / K) for x in range(w)] for y in range(h)]
    for y in range(h):
        fila = alturas[y]
        for x in range(w):
            v = fila[x]
            c = mezclar(COL["bajo"], COL["alto"], v / alto if alto > 0 else 0)
            nivel = math.floor(v)
            if (x + 1 < w and math.floor(fila[x + 1]) != nivel) or (y + 1 < h and math.floor(alturas[y + 1][x]) != nivel):
                c = COL["curva"]
            lz.punto(MX + x, MY + y, c)


def casa(lz, x0, y0, x1, y1, puertas):
    lz.rect(*xy(x0, y0), *xy(x1, y1), COL["casa"])
    muros = {"y0": (x0, y0, x1, y0 + MURO), "y1": (x0, y1 - MURO, x1, y1), "x0": (x0, y0, x0 + MURO, y1), "x1": (x1 - MURO, y0, x1, y1)}
    for borde, (a, b, c, d) in muros.items():
        a_lo_largo = borde in ("y0", "y1")
        inicio, fin = (a, c) if a_lo_largo else (b, d)
        cortes = sorted((inicio + o - PUERTA / 2, inicio + o + PUERTA / 2) for e, o in puertas if e == borde)
        pos = inicio
        for g0, g1 in cortes + [(fin, fin)]:
            if g0 > pos:
                if a_lo_largo:
                    lz.rect(*xy(pos, b), *xy(g0, d), COL["muro"])
                else:
                    lz.rect(*xy(a, pos), *xy(c, g0), COL["muro"])
            pos = g1
    for borde, o in puertas:
        px, py = puerta_en((x0, y0, x1, y1, puertas), borde, o)
        if borde in ("y0", "y1"):
            lz.rect(*xy(px - PUERTA / 2, py - 0.5), *xy(px + PUERTA / 2, py + 0.5), COL["puerta"])
        else:
            lz.rect(*xy(px - 0.5, py - PUERTA / 2), *xy(px + 0.5, py + PUERTA / 2), COL["puerta"])
    # Coordenadas de la esquina noroeste, como las cita la documentación: casa (58,84).
    rotulo = "%g,%g" % (x0, y0)
    if ancho_texto(rotulo, 1) + 6 < (x1 - x0) * K and (y1 - y0) * K > 20:
        cx, cy = xy((x0 + x1) / 2, y0)
        lz.texto(int(cx - ancho_texto(rotulo, 1) / 2), int(cy + 5), rotulo, COL["muro"], 1)


def obstaculos(lz, escena):
    for w in escena.de("dress"):
        if w[1] in ("field", "beds", "olives", "orchard", "vines"):
            x, y, sx, sy = map(float, w[2:6])
            lz.rect(*xy(x, y), *xy(x + sx, y + sy), COL["campo"])
        elif w[1] == "steps":
            x, y, sx, sy = map(float, w[2:6])
            x0, y0 = xy(x, y)
            x1, y1 = xy(x + sx, y + sy)
            for yy in range(int(y0), int(y1), 3):
                lz.rect(x0, yy, x1, yy + 1, COL["muro"])
    for w in escena.de("wall", "cover", "barricade", "sandbags", "breakable"):
        x, y, sx, sy = map(float, w[1:5])
        a, b = xy(x, y)
        c, d = xy(x + sx, y + sy)
        c, d = max(c, a + 2), max(d, b + 2)
        if w[0] == "wall":
            lz.rect(a, b, c, d, COL["macizo"])
        elif w[0] == "cover":
            lz.rect(a, b, c, d, COL["cover"])
            lz.marco(a, b, c, d, COL["muted"])
        elif w[0] == "barricade":
            lz.rect(a, b, c, d, COL["barricada"])
        elif w[0] == "sandbags":
            lz.marco(a, b, c, d, COL["sacos"], 2)
        else:
            estado = w[6] if len(w) > 6 else "intact"
            col = COL["breakable"] if w[5] == "wall" else COL["valla"]
            if estado == "destroyed":
                lz.marco(a, b, c, d, col)
            else:
                lz.rect(a, b, c, d, col)


def taludes(lz, tal):
    for (c, r), _ in tal.items():
        x0, y0 = xy(c * CELDA, r * CELDA)
        n = int(CELDA * K)
        for i in range(n):
            for j in range(n):
                if (i + j) % 4 < 2:
                    lz.punto(int(x0) + i, int(y0) + j, COL["talud"])
                else:
                    lz.mezcla(int(x0) + i, int(y0) + j, COL["talud"], 0.25)


def despliegues(lz, escena):
    """Líneas de base (aparición por bando), camiones, desembarcos y, en la Ofensiva, fases y apariciones."""
    alto = escena.alto
    if escena.base:
        for lado, bx in enumerate(escena.base):
            x0, y0 = xy(bx - 1.5, 0)
            x1, y1 = xy(bx + 1.5, alto)
            for yy in range(int(y0), int(y1)):
                for xx in range(int(x0), int(x1)):
                    if (xx + yy) % 6 < 3:
                        lz.punto(xx, yy, COL["bando%d" % lado])
            lz.etiqueta(xy(bx, 0)[0], y1 - 12, "BASE %d" % lado, COL["bando%d" % lado])
    for i, (b0, b1, nombre) in enumerate(escena.fases):
        if i == 0:
            continue
        for lado, bx in enumerate((b0, b1)):
            x0, y0 = xy(bx, 0)
            x1, y1 = xy(bx, alto)
            lz.linea(x0, y0, x1, y1, COL["bando%d" % lado], 2, 8)
            lz.etiqueta(x0, y0 + 14 + 14 * lado + 30 * (i - 1), "F%d %s" % (i + 1, "ATAQUE" if lado == 0 else "DEFENSA"), COL["bando%d" % lado])
    for fase, lado, x, y in escena.apariciones:
        cx, cy = xy(x, y)
        lz.circulo(cx, cy, 9, COL["bando%d" % lado], 2, COL["bg"])
        lz.etiqueta(cx + 34, cy, "F%d" % fase, COL["bando%d" % lado])
    for x, y, rumbo, lado in escena.camiones:
        cx, cy = xy(x, y)
        lz.rect(cx - 6, cy - 6, cx + 7, cy + 7, COL["bando%d" % lado])
        a = math.radians(rumbo)
        lz.linea(cx, cy, cx + math.sin(a) * 14, cy - math.cos(a) * 14, COL["bando%d" % lado], 3)
    for x, y, lado in escena.desembarcos:
        cx, cy = xy(x, y)
        lz.marco(cx - 6, cy - 6, cx + 7, cy + 7, COL["bando%d" % lado], 2)
        lz.rect(cx - 2, cy - 2, cx + 3, cy + 3, COL["bando%d" % lado])


def recorridos(lz, escena):
    """Recorridos principales (VEGA_RECORRIDO.md y P4-09): del despliegue a la Era y de la Era a la Plaza."""
    if escena.modo == "offensive":
        sale = [(8, 118), (40, 84)]
        rutas = [(sale, COL["bando0"])]
    else:
        rutas = [([(12, 75), (36, 75)], COL["bando0"]), ([(204, 82.8), (172, 82.8)], COL["bando1"])]
    rutas.append(([(58, 79.5), (98, 79.5)], COL["ruta"]))
    rutas.append(([(101, 86), (96, 86), (96, 103)], COL["ruta"]))
    for puntos, c in rutas:
        for a, b in zip(puntos, puntos[1:-1]):
            lz.linea(*xy(*a), *xy(*b), c, 3, 7)
        lz.flecha(*xy(*puntos[-2]), *xy(*puntos[-1]), c, 3, 7)


def sectores(lz, escena):
    orden = [f[2] for f in escena.fases] if escena.modo == "offensive" else []
    for nombre, x, y, r in escena.sectores:
        cx, cy = xy(x, y)
        lz.circulo(cx, cy, r * K, COL["objetivo"], 3)
        rotulo = "%s R %d M" % (nombre, r)
        if nombre in orden:
            rotulo = "%d %s" % (orden.index(nombre) + 1, rotulo)
        lz.etiqueta(cx, cy - r * K - 12, rotulo, COL["objetivo"], 2)
    for x, y, nombre in escena.hitos:
        cx, cy = xy(x, y)
        lz.rect(cx - 3, cy - 3, cx + 4, cy + 4, COL["ink"])
        lz.etiqueta(cx, cy + 13, nombre, COL["ink"])


def marcas(lz):
    px, py = xy(*PUERTA_P3_09)
    lz.circulo(px, py, 13, COL["interior"], 3)
    lz.etiqueta(px - 62, py + 4, "P3-09 PUERTA SUR", COL["interior"])
    for n, x, y, _, _, _ in PUNTOS:
        cx, cy = xy(x, y)
        lz.circulo(cx, cy, 10, COL["aviso"], 2, (255, 255, 255))
        lz.texto(int(cx - ancho_texto(str(n), 2) / 2) + 1, int(cy - 6), str(n), COL["aviso"], 2)
    for x, y, nombre in ROTULOS:
        lz.etiqueta(*xy(x, y), nombre, COL["road"] if nombre in ("RONDA", "CALLE ESTE") else COL["muted"], 1, COL["path"])


def leer_zonas(ruta):
    """Zonas de propuesta: 'ID x y ancho fondo texto libre' por línea."""
    out = []
    with open(ruta, encoding="utf-8-sig") as f:
        for raw in f.read().splitlines():
            w = raw.split("#")[0].split()
            if w:
                out.append((w[0], float(w[1]), float(w[2]), float(w[3]), float(w[4]), " ".join(w[5:])))
    return out


def dibujar_zonas(lz, lista):
    for ident, x, y, sx, sy, _ in lista:
        x0, y0 = xy(x, y)
        x1, y1 = xy(x + sx, y + sy)
        x1, y1 = max(x1, x0 + 3), max(y1, y0 + 3)
        for a, b, c, d in ((x0, y0, x1, y0), (x0, y1, x1, y1), (x0, y0, x0, y1), (x1, y0, x1, y1)):
            lz.linea(a, b, c, d, COL["zona"], 2, 4)
    vistos = set()
    for ident, x, y, sx, sy, _ in lista:
        if ident in vistos:
            continue
        vistos.add(ident)
        cx, cy = xy(x + sx / 2, y)
        lz.etiqueta(cx, cy - 9, ident, COL["zona"], 1, (255, 255, 255))


def marco_mapa(lz, escena):
    w, h = escena.ancho, escena.alto
    lz.marco(MX - 2, MY - 2, MX + w * K + 2, MY + h * K + 2, COL["ink"], 2)
    for x in range(0, int(w) + 1, 10):
        px, _ = xy(x, 0)
        lz.rect(px, MY - 8, px + 1, MY - 2, COL["ink"])
        lz.rect(px, MY + h * K + 2, px + 1, MY + h * K + 8, COL["ink"])
        if x % 20 == 0:
            lz.texto(int(px - ancho_texto(str(x), 1) / 2), MY - 18, str(x), COL["muted"])
    for y in range(0, int(h) + 1, 10):
        _, py = xy(0, y)
        lz.rect(MX - 8, py, MX - 2, py + 1, COL["ink"])
        if y % 20 == 0:
            lz.texto(MX - 12 - ancho_texto(str(y), 1), int(py - 3), str(y), COL["muted"])
    lz.texto(MX + w * K + 8, MY - 18, "X (M)", COL["muted"])
    lz.texto(MX - 40, MY + h * K + 4, "Y (M)", COL["muted"])
    # Escala: 50 m en tramos de 10.
    sx, sy = MX, MY + h * K + 22
    for i in range(5):
        lz.rect(sx + i * 10 * K, sy, sx + (i + 1) * 10 * K, sy + 8, COL["ink"] if i % 2 == 0 else COL["bg"])
    lz.marco(sx, sy, sx + 50 * K, sy + 8, COL["ink"])
    for i in range(0, 6):
        lz.texto(sx + i * 10 * K - 3, sy + 13, str(i * 10), COL["ink"])
    lz.texto(sx + 50 * K + 12, sy, "50 M  (1 M = %d PX, REJILLA DEL NUCLEO 2 M)" % K, COL["ink"])
    # Norte arriba: la y del núcleo crece hacia el sur.
    nx, ny = MX + w * K - 28, MY + 46
    lz.circulo(nx, ny, 22, COL["ink"], 2, COL["bg"])
    lz.linea(nx, ny + 14, nx, ny - 14, COL["ink"], 3)
    lz.linea(nx, ny - 16, nx - 7, ny - 4, COL["ink"], 3)
    lz.linea(nx, ny - 16, nx + 7, ny - 4, COL["ink"], 3)
    lz.texto(nx - 6, ny + 26, "N", COL["ink"], 2)


def panel(lz, escena, grupos_talud, tal, titulo):
    x0 = MX + int(escena.ancho * K) + 30
    lz.rect(x0, MY - 2, lz.w - 16, MY + int(escena.alto * K) + 2, COL["panel"])
    x = x0 + 14
    y = MY + 12
    lz.texto(x, y, "LEYENDA", COL["ink"], 2)
    y += 26
    muestras = [
        ("road", "CALZADA (CAMION Y PEATONES)"), ("path", "CAMINO A PIE"), ("interior", "UMBRAL O PASO INTERIOR"),
        ("casa", "CASA HUECA, MURO Y PUERTA (X,Y)"), ("macizo", "BLOQUE MACIZO"), ("cover", "COBERTURA BAJA"),
        ("breakable", "MURO DESTRUCTIBLE"), ("valla", "VALLA"), ("barricada", "BARRICADA"),
        ("campo", "HUERTA O CULTIVO"), ("talud", "TALUD > 30° (CASILLA DE 2 M)"), ("objetivo", "OBJETIVO Y RADIO"),
        ("bando0", "BANDO 0 REPUBLICANOS: BASE, CAMION"), ("bando1", "BANDO 1 NACIONALES: BASE, CAMION"),
        ("ruta", "RECORRIDO PRINCIPAL"), ("curva", "CURVA DE NIVEL CADA 1 M"),
    ]
    for clave, nombre in muestras:
        lz.rect(x, y, x + 22, y + 10, COL[clave])
        if clave == "casa":
            lz.marco(x, y, x + 22, y + 10, COL["muro"], 2)
            lz.rect(x + 8, y, x + 14, y + 2, COL["puerta"])
        lz.texto(x + 30, y + 2, nombre, COL["ink"])
        y += 16
    lz.texto(x, y + 2, "CUADRO VACIO / LLENO: DESEMBARCO / CAMION", COL["muted"])
    y += 26
    lz.texto(x, y, "PUNTOS CONOCIDOS", COL["aviso"], 2)
    y += 24
    for n, _, _, _, texto, fuente in PUNTOS:
        lz.texto(x, y, "%d." % n, COL["aviso"])
        lz.texto(x + 16, y, texto, COL["ink"])
        lz.texto(x + 16, y + 10, "FUENTE: %s" % fuente, COL["muted"])
        y += 24
    y += 6
    lz.texto(x, y, "TALUDES > 30° (NUCLEO)", COL["ink"], 2)
    y += 24
    sobre = [g for g in grupos_talud if g["calle"] <= 0.0]
    lz.texto(x, y, "%d CASILLAS EN %d ZONAS, %d A < 1 M DE CALLE" % (len(tal), len(grupos_talud), len(sobre)), COL["ink"])
    y += 14
    for g in grupos_talud[:8]:
        lz.texto(x, y, "X %d-%d Y %d-%d  %d°  %s" % (g["x0"], g["x1"], g["y0"], g["y1"], round(g["max"]),
                                                  "< 1 M DE CALLE" if g["calle"] <= 0.0 else "A %d M" % math.ceil(g["calle"])), COL["muted"])
        y += 12
    y = MY + int(escena.alto * K) - 34
    lz.texto(x, y, "PLANO DESDE LOS DATOS, NO CAPTURA DE UNITY", COL["aviso"])
    lz.texto(x, y + 12, "PLANO DE TRABAJO, NO EL PUEBLO DEFINITIVO", COL["muted"])
    lz.texto(x, y + 24, "TOOLS/PLANO_VEGA.PY", COL["muted"])


def dibujar(ruta, salida, titulo=None, zonas_propuesta=None):
    escena = Escena(leer(ruta))
    relieve = Relieve(escena)
    tal, zonas = resumen_taludes(escena, relieve)
    w = MX + int(escena.ancho * K) + 30 + PANEL
    h = MY + int(escena.alto * K) + 70
    RECORTE[:] = [MX, MY, MX + int(escena.ancho * K), MY + int(escena.alto * K)]
    lz = Lienzo(w, h, COL["bg"])
    lz.texto(MX - 12, 22, titulo or escena.nombre, COL["ink"], 3)
    lz.texto(MX - 10, 56, "P4-01 PLANO DE TRABAJO DESDE %s Y SUS INCLUDE / MODO %s" % (os.path.basename(ruta), escena.modo.upper()), COL["muted"])
    lz.texto(MX - 10, 70, "RELIEVE: MESA + TERRAZAS DE CASA DEL NUCLEO (WORLD.TERRACEHOUSES). NORTE ARRIBA.", COL["muted"])
    suelo_y_curvas(lz, escena, relieve)
    obstaculos(lz, escena)
    taludes(lz, tal)
    for ax, ay, bx, by, anchura, clase, area in escena.calles:
        if area == "exterior":
            cinta(lz, ax, ay, bx, by, anchura, COL["road"] if clase == "road" else COL["path"])
    for x0, y0, x1, y1, puertas in escena.casas:
        casa(lz, x0, y0, x1, y1, puertas)
    for ax, ay, bx, by, anchura, clase, area in escena.calles:
        if area != "exterior":
            cinta(lz, ax, ay, bx, by, anchura, COL["interior"])
    despliegues(lz, escena)
    recorridos(lz, escena)
    sectores(lz, escena)
    marcas(lz)
    if zonas_propuesta:
        dibujar_zonas(lz, zonas_propuesta)
        lz.texto(MX - 10, 84, "EN VERDE DISCONTINUO: ZONAS DE LA PROPUESTA P4-01. EL ESCENARIO NO CAMBIA.", COL["zona"])
    marco_mapa(lz, escena)
    panel(lz, escena, zonas, tal, titulo)
    lz.png(salida)
    return escena, relieve, tal, zonas


def main(argv=None):
    p = argparse.ArgumentParser(description="Plano de trabajo de Pueblo de la Vega desde el escenario.")
    p.add_argument("escenario")
    p.add_argument("salida")
    p.add_argument("--titulo")
    p.add_argument("--zonas", help="archivo de zonas de propuesta, dibujadas encima sin tocar el escenario")
    a = p.parse_args(argv)
    escena, _, tal, zonas = dibujar(a.escenario, a.salida, a.titulo, leer_zonas(a.zonas) if a.zonas else None)
    print("%s: %d casas, %d puertas, %d calles, %d objetivos" % (
        os.path.basename(a.escenario), len(escena.casas), sum(len(c[4]) for c in escena.casas), len(escena.calles), len(escena.sectores)))
    print("Taludes de mas de %d grados: %d casillas en %d zonas" % (UMBRAL_TALUD, len(tal), len(zonas)))
    for g in zonas:
        print("  x %5.1f-%5.1f  y %5.1f-%5.1f  %2d casillas  max %4.1f grados  %s" % (
            g["x0"], g["x1"], g["y0"], g["y1"], g["casillas"], g["max"],
            "a menos de 1 m de una calle (%s)" % g["clase"] if g["calle"] <= 0.0 else "a %.1f m de una calle" % g["calle"]))


if __name__ == "__main__":
    main(sys.argv[1:])
