# -*- coding: utf-8 -*-
"""Frente 1936 · Taller de armas: piezas macizas con las que tools/blender/armas.py monta cada modelo.

Ejes de trabajo, los mismos del juego (Gunsmith.cs): x a la derecha del tirador, y arriba, z hacia la boca, en metros,
con el origen junto al disparador. Al crear la malla se pasa a Blender (x, y, z) -> (-x, -z, y), que es como el juego
espera los FBX de Galeria/Armas.
"""
import os
import math

import bmesh
import bpy
from mathutils import Matrix, Vector

COLORES = {
    "arma_acero": (0.17, 0.18, 0.20), "arma_pavonado": (0.07, 0.075, 0.09), "arma_gris": (0.30, 0.31, 0.32),
    "arma_niquel": (0.52, 0.53, 0.53), "arma_madera": (0.36, 0.20, 0.10), "madera_clara": (0.52, 0.34, 0.17),
    "madera_oscura": (0.19, 0.105, 0.06), "madera_rojiza": (0.38, 0.145, 0.07), "baquelita": (0.10, 0.06, 0.045),
    "laton": (0.72, 0.52, 0.22), "cuero": (0.27, 0.16, 0.085), "lona": (0.42, 0.36, 0.24), "cuerda": (0.55, 0.47, 0.32),
    "hueco": (0.012, 0.012, 0.014), "pintura_caja": (0.27, 0.29, 0.19), "granada_oliva": (0.22, 0.26, 0.15), "hueso": (0.70, 0.64, 0.50),
    "mira_blanca": (0.85, 0.82, 0.70),
}
ACERO, PAVON, GRIS, NIQUEL = "arma_acero", "arma_pavonado", "arma_gris", "arma_niquel"
LATON, CUERO = "laton", "cuero"


def material(nombre):
    m = bpy.data.materials.get(nombre)
    if m is None:
        m = bpy.data.materials.new(nombre)
        c = COLORES[nombre] + (1.0,)
        m.diffuse_color = c
        m.use_nodes = True
        b = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
        b.inputs["Base Color"].default_value = c
        metal = nombre.startswith("arma_") and nombre != "arma_madera" or nombre == "laton"
        b.inputs["Metallic"].default_value = 0.55 if metal else 0.0
        b.inputs["Roughness"].default_value = 0.45 if metal else 0.7
    return m


def a_blender(p):
    return Vector((-p[0], -p[2], p[1]))


class Arma:
    """Un arma en construcción: sólidos por pieza («Cuerpo», «Cerrojo», «Cargador»…) y los puntos que usa el juego."""

    def __init__(self, clave, familia, madera="arma_madera"):
        self.clave, self.familia, self.madera = clave, familia, madera
        self.pieza = "Cuerpo"
        self.piezas = {}
        self.miras = []        # sólidos que forman las miras: la comprobación de la línea de mira los permite
        self.boca = self.alza = self.punto = None
        self.der = (0.008, -0.05, -0.085)
        self.izq = (0.0, -0.035, 0.22)
        self.pivote = None     # eje de la pieza móvil
        self.manilla = None
        self.carga = None      # donde carga la mano izquierda
        self.salida = None     # hacia donde sale el cargador
        self.vaina = None
        self.pivote_carga = (0.0, 0.0, 0.0)
        self.modo = "fijo"     # cerrojo, palanca, corredera, cargador o fijo
        self.agarre = "fusil"  # cómo va la mano derecha: «fusil» (garganta) o «pistolete»

    # ---- sólidos ------------------------------------------------------------------------------------------
    def solido(self, mat, verts, caras, mira=False):
        bm = self.piezas.get(self.pieza)
        if bm is None:
            bm = self.piezas[self.pieza] = {"v": [], "f": [], "m": [], "mira": []}
        t = bmesh.new()
        vs = [t.verts.new(a_blender(v)) for v in verts]
        for c in caras:
            if len(set(c)) >= 3:
                try:
                    t.faces.new([vs[i] for i in c])
                except ValueError:
                    pass
        bmesh.ops.recalc_face_normals(t, faces=t.faces)
        t.verts.index_update()
        base = len(bm["v"])
        bm["v"] += [v.co.copy() for v in t.verts]
        for f in t.faces:
            bm["f"].append([base + v.index for v in f.verts])
            bm["m"].append(mat)
            bm["mira"].append(mira)
        t.free()

    def perfil(self, mat, zy, ancho, bisel=0.004, x=0.0, mira=False):
        """Perfil lateral [(z, y)…] extruido a lo ancho con los cantos biselados (admite perfiles cóncavos)."""
        n = len(zy)
        area = sum(zy[i][0] * zy[(i + 1) % n][1] - zy[(i + 1) % n][0] * zy[i][1] for i in range(n))
        p = [Vector(q) for q in (zy if area > 0 else zy[::-1])]
        h = ancho / 2
        bisel = min(bisel, h * 0.8)
        dentro = []
        for i in range(n):
            a, b, c = p[i - 1], p[i], p[(i + 1) % n]
            d1, d2 = (b - a).normalized(), (c - b).normalized()
            n1, n2 = Vector((-d1.y, d1.x)), Vector((-d2.y, d2.x))
            m = n1 + n2
            m = m / max(0.35, m.dot(n1)) if m.length > 1e-6 else n1
            dentro.append(b + m * bisel)
        anillos = [(x - h, dentro), (x - h + bisel, p), (x + h - bisel, p), (x + h, dentro)] if bisel > 0 else [(x - h, p), (x + h, p)]
        verts = [(xx, q[1], q[0]) for xx, ps in anillos for q in ps]
        k = len(anillos)
        caras = [[r * n + i, r * n + (i + 1) % n, (r + 1) * n + (i + 1) % n, (r + 1) * n + i] for r in range(k - 1) for i in range(n)]
        caras += [list(range(n)), list(range((k - 1) * n, k * n))]
        self.solido(mat, verts, caras, mira)

    def caja(self, mat, c, s, bisel=0.0015, giro=(0, 0, 0), mira=False):
        """Caja centrada en c, de tamaño s, con los cantos matados; giro en grados."""
        R = Matrix.Rotation(math.radians(giro[1]), 3, "Y") @ Matrix.Rotation(math.radians(giro[0]), 3, "X") @ Matrix.Rotation(math.radians(giro[2]), 3, "Z")
        hx, hy, hz = s[0] / 2, s[1] / 2, s[2] / 2
        b = min(bisel, hx * 0.6, hy * 0.6, hz * 0.6)
        esq = [(hx - b, hy), (hx, hy - b), (hx, -hy + b), (hx - b, -hy), (-hx + b, -hy), (-hx, -hy + b), (-hx, hy - b), (-hx + b, hy)]
        verts = [tuple(Vector(c) + R @ Vector((q[0], q[1], z))) for z in (-hz, hz) for q in esq]
        caras = [[i, (i + 1) % 8, 8 + (i + 1) % 8, 8 + i] for i in range(8)] + [list(range(8)), list(range(8, 16))]
        self.solido(mat, verts, caras, mira)

    def tubo(self, mat, a, b, ra, rb=None, n=10, hueco=0.0, mira=False):
        """Tubo o cono de a a b. Con «hueco» (radio interior) se ve a través."""
        rb = ra if rb is None else rb
        a, b = Vector(a), Vector(b)
        eje = (b - a).normalized()
        u = eje.cross(Vector((0, 1, 0)) if abs(eje.y) < 0.9 else Vector((1, 0, 0))).normalized()
        w = eje.cross(u)
        an = [(i + 0.5) * 2 * math.pi / n for i in range(n)]

        def aro(c, r):
            return [tuple(c + (u * math.cos(t) + w * math.sin(t)) * r) for t in an]
        if hueco > 0:
            hb = hueco * rb / ra
            aros = [aro(a, ra), aro(b, rb), aro(b, hb), aro(a, hueco)]
            caras = [[r * n + i, r * n + (i + 1) % n, ((r + 1) % 4) * n + (i + 1) % n, ((r + 1) % 4) * n + i] for r in range(4) for i in range(n)]
        else:
            aros = [aro(a, ra), aro(b, rb)]
            caras = [[i, (i + 1) % n, n + (i + 1) % n, n + i] for i in range(n)] + [list(range(n)), list(range(n, 2 * n))]
        self.solido(mat, [v for r in aros for v in r], caras, mira)

    def torno(self, mat, eje, zr, n=12, x=0.0):
        """Pieza torneada a lo largo de z: [(z, radio)…] alrededor de la altura «eje»."""
        verts, k = [], len(zr)
        for z, r in zr:
            verts += [(x + math.cos((i + 0.5) * 2 * math.pi / n) * r, eje + math.sin((i + 0.5) * 2 * math.pi / n) * r, z) for i in range(n)]
        caras = [[r * n + i, r * n + (i + 1) % n, (r + 1) * n + (i + 1) % n, (r + 1) * n + i] for r in range(k - 1) for i in range(n)]
        self.solido(mat, verts, caras + [list(range(n)), list(range((k - 1) * n, k * n))])

    def bola(self, mat, c, r, mira=False):
        verts, n = [], 8
        for f in (-60, -20, 20, 60):
            rr, y = r * math.cos(math.radians(f)), r * math.sin(math.radians(f))
            verts += [(c[0] + rr * math.cos(i * math.pi / 4), c[1] + y, c[2] + rr * math.sin(i * math.pi / 4)) for i in range(n)]
        caras = [[k * n + i, k * n + (i + 1) % n, (k + 1) * n + (i + 1) % n, (k + 1) * n + i] for k in range(3) for i in range(n)]
        self.solido(mat, verts, caras + [list(range(n)), list(range(24, 32))], mira)

    def varilla(self, mat, puntos, r, n=6, mira=False):
        """Varilla continua que pasa por los puntos: codos cerrados, sin tramos sueltos."""
        P = [Vector(p) for p in puntos]
        verts, ref = [], None
        for i, p in enumerate(P):
            d1 = (p - P[i - 1]).normalized() if i else (P[1] - p).normalized()
            d2 = (P[i + 1] - p).normalized() if i < len(P) - 1 else d1
            t = (d1 + d2).normalized() if (d1 + d2).length > 1e-6 else d1
            if ref is None:
                ref = t.cross(Vector((1, 0, 0)) if abs(t.x) < 0.9 else Vector((0, 1, 0))).normalized()
            u = (ref - t * ref.dot(t)).normalized()
            ref, w = u, t.cross(u)
            k = 1.0 / max(0.5, t.dot(d1))
            for j in range(n):
                an = (j + 0.5) * 2 * math.pi / n
                verts.append(tuple(p + (u * math.cos(an) + w * math.sin(an)) * r * (1 + (k - 1) * 0.5)))
        m = len(P)
        caras = [[r0 * n + i, r0 * n + (i + 1) % n, (r0 + 1) * n + (i + 1) % n, (r0 + 1) * n + i] for r0 in range(m - 1) for i in range(n)]
        self.solido(mat, verts, caras + [list(range(n)), list(range((m - 1) * n, m * n))], mira)

    def cinta(self, mat, zy, ancho, grueso=0.003, x=0.0):
        """Correa o fleje: sigue la línea [(z, y)…] con ese ancho (a lo largo de x) y grosor."""
        P = [Vector(q) for q in zy]
        a, b = [], []
        for i, p in enumerate(P):
            d = ((P[i + 1] if i < len(P) - 1 else p) - (P[i - 1] if i else p)).normalized()
            m = Vector((-d.y, d.x)) * grueso / 2
            a.append(tuple(p + m))
            b.append(tuple(p - m))
        self.perfil(mat, a + b[::-1], ancho, 0.0, x)

    # ---- piezas comunes -----------------------------------------------------------------------------------
    def guardamonte(self, z0=-0.055, z1=0.03, y=-0.04, hondo=0.034, gatillos=1, mat=PAVON):
        """Guardamonte continuo metido 6 mm en la caja, y su disparador."""
        t = y + 0.006
        self.varilla(mat, [(0, t, z0), (0, y - hondo * 0.75, z0 + 0.007), (0, y - hondo, z0 + min(0.024, (z1 - z0) * 0.35)), (0, y - hondo, z1 - min(0.022, (z1 - z0) * 0.35)),
                           (0, y - hondo * 0.7, z1 - 0.004), (0, t, z1)], 0.0032)
        for i in range(gatillos):
            z = (z0 + z1) / 2 - 0.004 + i * 0.018
            self.varilla(GRIS, [(0, t, z), (0, y - hondo * 0.42, z + 0.002), (0, y - hondo * 0.8, z + 0.008)], 0.0027)

    def cantonera(self, z, y0, y1, ancho=0.044, mat=PAVON):
        self.perfil(mat, [(z - 0.007, y0 + 0.002), (z - 0.007, y1 - 0.002), (z + 0.004, y1), (z + 0.004, y0)], ancho, 0.003)

    def abrazadera(self, z, y, ry, rx=None, largo=0.014, mat=ACERO):
        """Abrazadera que rodea cañón y caja (centro en y, medio alto ry, medio ancho rx)."""
        self.caja(mat, (0, y, z), (2 * (rx or ry), 2 * ry, largo), 0.007)

    def alza_muesca(self, z, base, ys, mat=PAVON, x=0.0, ancho=0.022, hueco=0.0085, hoja=0.0):
        """Alza abierta: base sobre el arma y chapa con muesca en U; ys es la altura de la línea de mira."""
        fondo = ys - 0.0065
        if hoja > 0:
            self.perfil(ACERO, [(z - 0.004, base - 0.003), (z - 0.004, fondo - 0.001), (z + 0.006, fondo - 0.001), (z + hoja, base + 0.004), (z + hoja, base - 0.003)], ancho * 0.7, 0.001, x, True)
        self.caja(mat, (x, (base - 0.003 + fondo) / 2, z), (ancho, fondo - base + 0.003, 0.005), 0.0006, mira=True)
        lado = (ancho - hueco) / 2
        for s in (-1, 1):
            self.caja(mat, (x + s * (hueco + lado) / 2, ys - 0.0035, z), (lado, 0.0075, 0.005), 0.0006, mira=True)
        self.alza = (x, ys, z)

    def alza_dioptrio(self, z, base, ys, mat=PAVON, r=0.0055, x=0.0):
        """Alza de anilla (dioptrio) sobre su pie."""
        self.tubo(mat, (x, ys, z - 0.003), (x, ys, z + 0.003), r + 0.0045, n=14, hueco=r, mira=True)
        self.caja(mat, (x, (base - 0.003 + ys - r - 0.001) / 2, z), (0.013, ys - r + 0.002 - base, 0.007), 0.001, mira=True)
        self.alza = (x, ys, z)

    def punto_mira(self, z, base, ys, tipo="hoja", mat=PAVON, x=0.0):
        """Punto de mira: hoja, orejas (protegida a los lados), túnel (anillo) o perla de escopeta."""
        if tipo == "perla":
            self.varilla(mat, [(x, base - 0.002, z), (x, ys - 0.002, z)], 0.0016, mira=True)
            self.bola("mira_blanca", (x, ys - 0.0005, z), 0.0029, mira=True)
        else:
            self.caja(ACERO, (x, base + 0.0005, z), (0.013, 0.007, 0.022) if self.familia not in ("pistola", "revolver") else (0.009, 0.004, 0.014), 0.001, mira=True)
            self.perfil(mat, [(z - 0.006, base), (z + 0.007, base), (z + 0.003, ys), (z - 0.003, ys)], 0.0034, 0.0, x, True)
        if tipo == "orejas":
            for s in (-1, 1):
                self.varilla(mat, [(x + s * 0.0055, base, z), (x + s * 0.0125, base + (ys - base) * 0.55, z), (x + s * 0.0125, ys + 0.004, z)], 0.0019, mira=True)
        if tipo == "tunel":
            self.tubo(mat, (x, ys - 0.001, z - 0.009), (x, ys - 0.001, z + 0.009), 0.0145, n=14, hueco=0.0122, mira=True)
        self.punto = (x, ys, z)

    def visor(self, z0, z1, ys, r=0.0125, campana=0.019, monturas=(), base=0.034, mat=PAVON, torretas=True):
        """Visor hueco con su retícula: también se puede mirar por él. Va atornillado al arma por sus monturas."""
        L = z1 - z0
        paso = [(z0, campana * 0.9), (z0 + L * 0.14, campana * 0.9), (z0 + L * 0.22, r), (z1 - L * 0.3, r), (z1 - L * 0.18, campana), (z1, campana)]
        n = 14
        verts, m = [], len(paso)
        for quita in (0.0, 0.0022):
            for z, rr in paso:
                verts += [(math.cos((i + 0.5) * 2 * math.pi / n) * (rr - quita), ys + math.sin((i + 0.5) * 2 * math.pi / n) * (rr - quita), z) for i in range(n)]
        caras = []
        for c in range(2):
            caras += [[(c * m + k) * n + i, (c * m + k) * n + (i + 1) % n, (c * m + k + 1) * n + (i + 1) % n, (c * m + k + 1) * n + i] for k in range(m - 1) for i in range(n)]
        for k in (0, m - 1):
            caras += [[k * n + i, k * n + (i + 1) % n, (m + k) * n + (i + 1) % n, (m + k) * n + i] for i in range(n)]
        self.solido(mat, verts, caras, True)
        zr = z0 + L * 0.5
        self.caja(PAVON, (0, ys - r * 0.5, zr), (0.0009, r, 0.0009), 0.0, mira=True)
        for s in (-1, 1):
            self.caja(PAVON, (s * (r * 0.6 + 0.001), ys, zr), (r * 0.8, 0.0009, 0.0009), 0.0, mira=True)
        for z in monturas:
            self.tubo(ACERO, (0, ys, z - 0.007), (0, ys, z + 0.007), r + 0.003, n=14, hueco=r - 0.0005, mira=True)
            self.caja(ACERO, (0, (base - 0.004 + ys - r) / 2, z), (0.016, ys - r - base + 0.006, 0.016), 0.002, mira=True)
        if torretas:
            self.tubo(mat, (0, ys + r - 0.002, zr), (0, ys + r + 0.009, zr), 0.0065, n=10, mira=True)
            self.tubo(mat, (r - 0.002, ys, zr), (r + 0.009, ys, zr), 0.0065, n=10, mira=True)
        self.alza, self.punto = (0, ys, z0 + 0.01), (0, ys, z1)

    def canon(self, z0, z1, y=0.02, r0=0.0115, r1=0.0085, n=10, mat=ACERO, corona=True):
        self.tubo(mat, (0, y, z0), (0, y, z1), r0, r1, n)
        if corona:
            self.tubo("hueco", (0, y, z1 - 0.002), (0, y, z1 + 0.0004), r1 * 0.5, n=8)
        self.boca = (0, y, z1)

    def camisa(self, z0, z1, y, r, filas=6, n=12, mat=ACERO, agujero=0.009, lados=(0, 90, 180)):
        """Camisa del cañón con filas de respiraderos (rebajes oscuros a ras)."""
        self.tubo(mat, (0, y, z0), (0, y, z1), r, n=n)
        for i in range(filas):
            z = z0 + (z1 - z0) * (i + 0.5) / filas
            for g in lados:
                a = math.radians(g)
                d = Vector((math.cos(a), math.sin(a), 0))
                self.tubo("hueco", Vector((0, y, z)) + d * (r * 0.8), Vector((0, y, z)) + d * (r * 0.995 + 0.0008), agujero * 0.62, n=8)

    def cerrojo(self, y=0.021, z0=-0.115, z1=0.055, manilla="recta", z=-0.03, mat=GRIS, r=0.0088):
        """Cerrojo móvil con manilla recta, doblada, de tirón o corta."""
        antes, self.pieza = self.pieza, "Cerrojo"
        self.tubo(mat, (0, y, z0 + 0.018), (0, y, z1), r, n=10)
        self.tubo(PAVON, (0, y, z0), (0, y, z0 + 0.022), r * 0.72, r * 0.95, n=10)
        fin = {"recta": (0.062, y - 0.004, z - 0.006), "doblada": (0.047, y - 0.042, z - 0.012), "larga": (0.076, y - 0.014, z - 0.012),
               "tiron": (0.052, y + 0.002, z - 0.004), "corta": (0.043, y - 0.024, z - 0.02)}[manilla]
        medio = (0.026, y - 0.001, z) if manilla != "doblada" else (0.034, y - 0.007, z - 0.002)
        self.varilla(mat, [(0.002, y, z), medio, fin], 0.0044)
        self.bola(mat, fin, 0.0098 if manilla == "larga" else 0.0082)
        self.pieza = antes
        self.modo, self.pivote, self.manilla = "cerrojo", (0, y, z), fin
        self.vaina = (0.014, y + 0.01, 0.03)

    def cargador(self, mat, zy, ancho, bisel=0.0025, x=0.0, base=True):
        """Cargador recto o curvo según su perfil; pieza móvil."""
        antes, self.pieza = self.pieza, "Cargador"
        self.perfil(mat, zy, ancho, bisel, x)
        if base:
            ys = sorted(zy, key=lambda q: q[1])[:2]
            (z0, y0), (z1, y1) = sorted(ys)
            self.perfil(PAVON, [(z0 - 0.003, y0 - 0.004), (z1 + 0.003, y1 - 0.004), (z1 + 0.003, y1 + 0.003), (z0 - 0.003, y0 + 0.003)], ancho + 0.005, 0.001, x)
        self.pieza = antes
        bajo = min(zy, key=lambda q: q[1])
        self.modo = "cargador"
        if self.carga is None:
            self.carga = (x, bajo[1] + 0.02, sum(q[0] for q in zy) / len(zy))
            self.salida = (0, -0.13, 0)

    def bipode(self, z, y, largo=0.28, abre=0.13, inclina=0.05, mat=ACERO):
        self.tubo(PAVON, (0, y, z - 0.012), (0, y, z + 0.012), 0.017, n=10)
        for s in (-1, 1):
            pie = (s * abre, y - largo, z + inclina)
            self.varilla(mat, [(s * 0.008, y - 0.008, z), (s * abre * 0.55, y - largo * 0.52, z + inclina * 0.52), pie], 0.0056)
            self.caja(PAVON, (pie[0], pie[1] - 0.002, pie[2]), (0.03, 0.007, 0.036), 0.002)

    def correa(self, z0, y0, z1, y1, mat=CUERO, ancho=0.022, x=0.0, cae=0.012):
        """Portafusil tensado bajo el arma entre dos anillas sujetas a la caja."""
        for z, y in ((z0, y0), (z1, y1)):
            self.varilla(PAVON, [(x - 0.011, y + 0.007, z), (x - 0.013, y - 0.008, z), (x + 0.013, y - 0.008, z), (x + 0.011, y + 0.007, z)], 0.0021)
        n = 10
        pts = []
        for i in range(n + 1):
            t = i / n
            pts.append((z0 + (z1 - z0) * t, y0 - 0.008 + (y1 - y0) * t - cae * 4 * t * (1 - t)))
        self.cinta(mat, pts, ancho, 0.003, x)

    def asa(self, z0, z1, y, alto=0.04, x=0.0, lado=0.0, mat=ACERO):
        """Asa de transporte; con «lado» va abatida hacia ese costado para no tapar la mira."""
        self.varilla(mat, [(x, y - 0.006, z0), (x + lado, y + alto, z0 + 0.018), (x + lado, y + alto, z1 - 0.018), (x, y - 0.006, z1)], 0.0045)
        self.tubo(self.madera, (x + lado, y + alto, z0 + 0.024), (x + lado, y + alto, z1 - 0.024), 0.009, n=10)

    # ---- salida -------------------------------------------------------------------------------------------
    def objetos(self, coleccion):
        salen = []
        for nombre, d in self.piezas.items():
            me = bpy.data.meshes.new("%s_%s" % (self.clave, nombre))
            me.from_pydata(d["v"], [], d["f"])
            mats = sorted(set(d["m"]))
            for m in mats:
                me.materials.append(material(m))
            for p, m in zip(me.polygons, d["m"]):
                p.material_index = mats.index(m)
            at = me.attributes.new("mira", "INT", "FACE")
            for i, v in enumerate(d["mira"]):
                at.data[i].value = int(v)
            me.update()
            o = bpy.data.objects.new("%s_%s" % (nombre, self.clave), me)
            coleccion.objects.link(o)
            salen.append(o)
        return salen


def sin_ruta_personal(ruta):
    """Blender guarda en .fbx y .blend la ruta absoluta, con el nombre de usuario, y el repositorio es público: se tapa
    con el mismo número de letras, porque los dos formatos llevan las longitudes."""
    import zstandard
    usuario = os.path.basename(os.path.expanduser("~")).encode()
    with open(ruta, "rb") as f:
        antes = f.read()
    comprimido = antes[:4] == b"\x28\xb5\x2f\xfd"
    datos = antes
    if comprimido:
        datos = zstandard.ZstdDecompressor().stream_reader(antes, read_across_frames=True).read()
    limpio = datos
    for barra in (b"\\", b"/"):
        limpio = limpio.replace(b"Users" + barra + usuario, b"Users" + barra + b"_" * len(usuario))
    if limpio == datos:
        return False
    with open(ruta, "wb") as f:
        f.write(zstandard.ZstdCompressor(level=9).compress(limpio) if comprimido else limpio)
    return True
