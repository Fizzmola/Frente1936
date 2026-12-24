# -*- coding: utf-8 -*-
"""Frente 1936 · Las armas con acabado fino, sin necesidad de Blender.

python tools/armas/fabricar.py [clave,clave…]

Parte de las mismas recetas que tools/blender/armas.py (medidas, miras, manos y ejes no cambian: las animaciones siguen
valiendo) y sustituye las piezas básicas por otras con más forma: madera redondeada que se estrecha en la garganta y hacia la
punta, cajón de mecanismos abierto por arriba con su puente y su guía de peine, cerrojo con extractor y tetones, cañones con
los cantos rebajados, flejes en vez de alambres, tornillos y nervios. Cada FBX lleva dentro, con el nombre acabado en «_bajo»,
la forma sencilla de siempre: es la que se ve de lejos. Formas genéricas: aproximaciones de juego.
"""
import math
import os
import sys

AQUI = os.path.dirname(os.path.abspath(__file__))
sys.path[:0] = [AQUI, os.path.join(os.path.dirname(AQUI), "blender")]
import sin_blender as sb  # noqa: E402

sb.instala()
import armas_taller as taller  # noqa: E402
import armas  # noqa: E402

RAIZ = os.path.dirname(os.path.dirname(AQUI))
ACERO, PAVON, GRIS = taller.ACERO, taller.PAVON, taller.GRIS
V = sb.Vector
Base = taller.Arma


def es_madera(m): return m.startswith("madera") or m in ("arma_madera", "baquelita")


def solido(self, mat, verts, caras, mira=False):
    d = self.piezas.setdefault(self.pieza, {"v": [], "f": [], "m": [], "mira": []})
    vs = [(-p[0], -p[2], p[1]) for p in verts]
    limpias = []
    for c in caras:
        r = []
        for i in c:
            if i not in r:
                r.append(i)
        if len(r) >= 3:
            limpias.append(r)
    k = len(d["v"])
    d["v"] += vs
    for c in sb.orienta(vs, limpias):
        for t in sb.triangula(vs, c):
            d["f"].append([k + i for i in t])
            d["m"].append(mat)


Base.solido = solido


def redondea(p, corte, angulo, pasos=4, chico=0.0015):
    """Cambia las esquinas suaves de un contorno por curvas; las vivas solo se matan un poco."""
    r, n = [], len(p)
    for i in range(n):
        a, b, c = V(p[i - 1]), V(p[i]), V(p[(i + 1) % n])
        d1, d2 = b - a, c - b
        l1, l2 = d1.length, d2.length
        if l1 < 1e-6 or l2 < 1e-6:
            continue
        g = math.degrees(math.acos(max(-1, min(1, d1.normalized().dot(d2.normalized())))))
        if g < 4:
            r.append(b)
            continue
        k = min(corte if g <= angulo else chico, l1 * 0.45, l2 * 0.45)
        e, s = b - d1.normalized() * k, b + d2.normalized() * k
        m = pasos if g <= angulo else 2
        for j in range(m + 1):
            t = j / m
            r.append(e * ((1 - t) ** 2) + b * (2 * t * (1 - t)) + s * (t * t))
    return r


def trocea(p, largo):
    r = []
    for i in range(len(p)):
        a, b = p[i], p[(i + 1) % len(p)]
        k = max(1, int(math.ceil((b - a).length / largo)))
        r += [a + (b - a) * (j / k) for j in range(k)]
    return r


def lejania(q, p):
    """Distancia al contorno y dirección desde el punto más cercano."""
    mejor, cerca = 1e9, None
    for i in range(len(p)):
        a, b = p[i], p[(i + 1) % len(p)]
        ab = b - a
        t = max(0.0, min(1.0, (q - a).dot(ab) / max(1e-16, ab.dot(ab))))
        s = a + ab * t
        d = (q - s).length
        if d < mejor:
            mejor, cerca = d, s
    return mejor, cerca


def mete(p, q, desde, hasta):
    """Lleva hacia dentro los puntos q de la distancia «desde» a «hasta»; donde no hay sitio se quedan en el eje."""
    n, r = len(q), []
    for i in range(n):
        o = q[i]
        d1, d2 = p[i] - p[i - 1], p[(i + 1) % n] - p[i]
        m = V((-d1.normalized().y - d2.normalized().y, d1.normalized().x + d2.normalized().x)).normalized()
        d0 = lejania(o, p)[0] if desde > 0 else 0.0
        c = o + m * (hasta - desde)
        d, cerca = lejania(c, p)
        if d < hasta * 0.97 and d > 1e-7:
            e = cerca + (c - cerca).normalized() * hasta
            de = lejania(e, p)[0]
            if de > d:
                c, d = e, de
        r.append(c if d > d0 + (hasta - desde) * 0.3 else o)
    return r


class Fina(Base):
    def perfil(self, mat, zy, ancho, bisel=0.004, x=0.0, mira=False):
        n = len(zy)
        area = sum(zy[i][0] * zy[(i + 1) % n][1] - zy[(i + 1) % n][0] * zy[i][1] for i in range(n))
        p = [V(q) for q in (zy if area > 0 else zy[::-1])]
        h, madera = ancho / 2, es_madera(mat) and not mira and ancho > 0.026
        if bisel <= 0 or mira:
            return Base.perfil(self, mat, zy, ancho, bisel, x, mira)
        largo = max(q.x for q in p) - min(q.x for q in p)
        if madera:
            p = trocea(redondea(p, 0.022, 62), 0.02)
            r = min(max(bisel, 0.0125), h * 0.72)
            capas = [(h - r + r * math.sin(t), r * (1 - math.cos(t))) for t in (0, math.pi / 8, math.pi / 4, math.pi * 3 / 8, math.pi / 2)]
            if largo > 0.28:
                capas += [(h, r * 1.45), (h, r * 1.9)]
        else:
            p = redondea(p, 0.006, 50, 3, 0.0008)
            r = min(bisel, h * 0.8)
            capas = [(h - r, 0.0), (h - r * 0.29, r * 0.29), (h, r)]
        anillos, q, antes = [], p, 0.0
        for xx, d in capas:
            if d > antes:
                q = mete(p, q, antes, d)
                antes = d
            anillos.append((xx, q))
        zfin = max(q.x for q in p)

        def talle(z):
            # Culata llena, garganta fina, cajón ancho y punta más estrecha.
            if not madera or largo < 0.28 or min(q.x for q in p) > -0.3:
                return 1.0
            def s(a, b):
                t = max(0.0, min(1.0, (z - a) / (b - a)))
                return t * t * (3 - 2 * t)
            k = 1.03 - 0.23 * s(-0.36, -0.15) + (0.2 if zfin > 0.05 else 0.03) * s(-0.11, -0.055)
            return k - (0.09 * s(0.14, zfin) if zfin > 0.2 else 0.0)
        n = len(p)
        verts = []
        todos = [(-1, xx, ps) for xx, ps in reversed(anillos)] + [(1, xx, ps) for xx, ps in anillos]
        for lado, xx, ps in todos:
            verts += [(x + lado * xx * talle(u.x), u.y, u.x) for u in ps]
        k = len(todos)
        caras = [[a * n + i, a * n + (i + 1) % n, (a + 1) * n + (i + 1) % n, (a + 1) * n + i] for a in range(k - 1) for i in range(n)]
        self.solido(mat, verts, caras + [list(range(n)), list(range((k - 1) * n, k * n))], mira)

    def caja(self, mat, c, s, bisel=0.0015, giro=(0, 0, 0), mira=False):
        if bisel < 0.0008 or min(s) < 0.0035:
            return Base.caja(self, mat, c, s, bisel, giro, mira)
        R = sb.Matrix.Rotation(math.radians(giro[1]), 3, "Y") @ sb.Matrix.Rotation(math.radians(giro[0]), 3, "X") @ sb.Matrix.Rotation(math.radians(giro[2]), 3, "Z")
        hx, hy, hz = s[0] / 2, s[1] / 2, s[2] / 2
        b = min(bisel, hx * 0.8, hy * 0.8)
        fin = min(0.0012, hz * 0.3, b)
        m = 3 if b > 0.003 else 1

        def aro(quita, z):
            r = []
            for cx, cy, g in ((1, 1, 0), (-1, 1, 90), (-1, -1, 180), (1, -1, 270)):
                for j in range(m + 1):
                    t = math.radians(g + 90.0 * j / m)
                    rr = max(b - quita, 0.0002)
                    r.append(((hx - b) * cx + rr * math.cos(t), (hy - b) * cy + rr * math.sin(t), z))
            return r
        aros = [aro(fin, -hz), aro(0, -hz + fin), aro(0, hz - fin), aro(fin, hz)]
        if hz > 0.005:
            aros[2:2] = [aro(0, -hz + fin + 0.0015), aro(0, hz - fin - 0.0015)]
        ka = len(aros)
        n = len(aros[0])
        verts = [tuple(V(c) + R @ V(q)) for a in aros for q in a]
        caras = [[k * n + i, k * n + (i + 1) % n, (k + 1) * n + (i + 1) % n, (k + 1) * n + i] for k in range(ka - 1) for i in range(n)]
        self.solido(mat, verts, caras + [list(range(n)), list(range((ka - 1) * n, ka * n))], mira)

    def tubo(self, mat, a, b, ra, rb=None, n=10, hueco=0.0, mira=False):
        rb = ra if rb is None else rb
        gordo = max(ra, rb)
        lados = n if n <= 4 else 56 if gordo > 0.04 else 28 if gordo > 0.012 else 20 if gordo > 0.0065 else 12
        a, b = V(a), V(b)
        L = (b - a).length
        c = min(0.0009, ra * 0.18, rb * 0.18, L * 0.2)
        if mat == "hueco" or n <= 4 or L < 0.0012:
            return Base.tubo(self, mat, a, b, ra, rb, lados, hueco, mira)
        eje = (b - a).normalized()
        u = eje.cross(V((0, 1, 0)) if abs(eje.y) < 0.9 else V((1, 0, 0))).normalized()
        w = eje.cross(u)
        an = [(i + 0.5) * 2 * math.pi / lados for i in range(lados)]
        aros = [(0, ra - c), (c, ra), (L - c, rb), (L, rb - c)]
        if gordo > 0.0065 and L > 0.009:
            aros[2:2] = [(c + 0.002, ra + (rb - ra) * 0.002 / L), (L - c - 0.002, rb + (ra - rb) * 0.002 / L)]
        if hueco > 0:
            hb = hueco * rb / ra
            aros += [(L, hb), (0, hueco)]
        verts = [tuple(a + eje * z + (u * math.cos(t) + w * math.sin(t)) * r) for z, r in aros for t in an]
        k = len(aros)
        caras = [[r * lados + i, r * lados + (i + 1) % lados, ((r + 1) % k) * lados + (i + 1) % lados, ((r + 1) % k) * lados + i] for r in range(k if hueco > 0 else k - 1) for i in range(lados)]
        if hueco <= 0:
            caras += [list(range(lados)), list(range((k - 1) * lados, k * lados))]
        self.solido(mat, verts, caras, mira)

    def torno(self, mat, eje, zr, n=12, x=0.0):
        # Un aro de apoyo junto a cada canto: el desgaste se queda en el canto y no se corre por toda la pieza.
        s = [zr[0]]
        for (z0, r0), (z1, r1) in zip(zr, zr[1:]):
            if z1 - z0 > 0.007:
                s += [(z0 + 0.002, r0 + (r1 - r0) * 0.002 / (z1 - z0)), (z1 - 0.002, r1 + (r0 - r1) * 0.002 / (z1 - z0))]
            s.append((z1, r1))
        Base.torno(self, mat, eje, s, 28, x)

    def bola(self, mat, c, r, mira=False):
        n, F = 16, [-75, -50, -25, 0, 25, 50, 75]
        verts = [(c[0] + r * math.cos(math.radians(f)) * math.cos(i * 2 * math.pi / n), c[1] + r * math.sin(math.radians(f)), c[2] + r * math.cos(math.radians(f)) * math.sin(i * 2 * math.pi / n)) for f in F for i in range(n)]
        caras = [[k * n + i, k * n + (i + 1) % n, (k + 1) * n + (i + 1) % n, (k + 1) * n + i] for k in range(len(F) - 1) for i in range(n)]
        self.solido(mat, verts, caras + [list(range(n)), list(range((len(F) - 1) * n, len(F) * n))], mira)

    def varilla(self, mat, puntos, r, n=6, mira=False):
        P = [V(p) for p in puntos]
        s = [P[0]]
        for i in range(1, len(P) - 1):
            a, b, c = P[i - 1], P[i], P[i + 1]
            k = min((b - a).length * 0.42, (c - b).length * 0.42, 0.014)
            e, f = b - (b - a).normalized() * k, b + (c - b).normalized() * k
            s += [e * ((1 - t) ** 2) + b * (2 * t * (1 - t)) + f * (t * t) for t in (0, 0.25, 0.5, 0.75, 1)]
        Base.varilla(self, mat, s + [P[-1]], r, 10 if r < 0.004 else 14, mira)

    # ---- piezas con nombre --------------------------------------------------------------------------------
    def fleje(self, mat, zy, ancho, grueso):
        p = [V(zy[0])]
        for i in range(1, len(zy) - 1):
            a, b, c = V(zy[i - 1]), V(zy[i]), V(zy[i + 1])
            k = min((b - a).length * 0.45, (c - b).length * 0.45, 0.016)
            e, f = b - (b - a).normalized() * k, b + (c - b).normalized() * k
            p += [e * ((1 - t) ** 2) + b * (2 * t * (1 - t)) + f * (t * t) for t in (0, 0.2, 0.4, 0.6, 0.8, 1)]
        self.cinta(mat, p + [V(zy[-1])], ancho, grueso)

    def tornillo(self, c, eje, r=0.0034, mat=GRIS):
        """Cabeza de tornillo con su ranura, asomando un poco."""
        d = V(eje)
        c = V(c)
        self.tubo(mat, tuple(c - d * 0.002), tuple(c + d * 0.0009), r)
        t = [0.0008, 0.0008, 0.0008]
        largo = 1 if abs(d.x) > 0.5 or abs(d.z) > 0.5 else 2
        t[largo] = r * 1.7
        self.caja("hueco", tuple(c + d * 0.0007), t, 0.0)

    def guardamonte(self, z0=-0.055, z1=0.03, y=-0.04, hondo=0.034, gatillos=1, mat=PAVON):
        t = y + 0.006
        self.fleje(mat, [(z0, t), (z0 + 0.007, y - hondo * 0.75), (z0 + min(0.024, (z1 - z0) * 0.35), y - hondo), (z1 - min(0.022, (z1 - z0) * 0.35), y - hondo), (z1 - 0.004, y - hondo * 0.7), (z1, t)], 0.0125, 0.0032)
        for i in range(gatillos):
            z = (z0 + z1) / 2 - 0.004 + i * 0.018
            self.fleje(GRIS, [(z - 0.002, t), (z, y - hondo * 0.3), (z + 0.001, y - hondo * 0.6), (z + 0.009, y - hondo * 0.86)], 0.0072, 0.0044)

    def cantonera(self, z, y0, y1, ancho=0.044, mat=PAVON):
        self.perfil(mat, [(z - 0.007, y0 + 0.002), (z - 0.007, y1 - 0.002), (z + 0.004, y1), (z + 0.004, y0)], ancho * 1.03, 0.004)
        for k in (0.2, 0.8):
            self.tornillo((0, y0 + (y1 - y0) * k, z - 0.007), (0, 0, -1), 0.0042)

    def abrazadera(self, z, y, ry, rx=None, largo=0.014, mat=ACERO):
        rx = rx or ry
        self.caja(mat, (0, y, z), (2 * rx - 0.002, 2 * ry - 0.001, largo), 0.0115)
        if largo < 0.03:
            self.tornillo((rx - 0.001, y - 0.004, z), (1, 0, 0), min(0.0032, largo * 0.3))

    def alza_muesca(self, z, base, ys, mat=PAVON, x=0.0, ancho=0.022, hueco=0.0085, hoja=0.0):
        Base.alza_muesca(self, z, base, ys, mat, x, ancho, hueco, hoja)
        if hoja > 0.03:
            # Corredera del alza y sus muescas de distancia.
            alto = base + (ys - 0.0075 - base) * 0.52
            self.caja(PAVON, (x, alto, z + hoja * 0.45), (ancho * 0.7 + 0.007, 0.0065, 0.008), 0.0015, mira=True)
            for s in (-1, 1):
                self.caja(ACERO, (x + s * ancho * 0.36, base + 0.001, z + hoja * 0.5), (0.0028, 0.007, hoja * 0.95), 0.0008, mira=True)

    def canon(self, z0, z1, y=0.02, r0=0.0115, r1=0.0085, n=10, mat=ACERO, corona=True):
        L = z1 - z0
        def r(k): return r0 + (r1 - r0) * k
        self.torno(mat, y, [(z0, r(0)), (z0 + L * 0.5, r(0.5)), (z1 - 0.0035, r1), (z1 - 0.0012, r1 * 0.94), (z1, r1 * 0.74)])
        if corona:
            self.tubo("hueco", (0, y, z1 - 0.002), (0, y, z1 + 0.0004), r1 * 0.46, n=8)
        self.boca = (0, y, z1)

    def camisa(self, z0, z1, y, r, filas=6, n=12, mat=ACERO, agujero=0.009, lados=(0, 90, 180)):
        Base.camisa(self, z0, z1, y, r, filas, n, mat, agujero, tuple(g + 45 for g in (0, 90, 180, 270)) if len(lados) > 2 else lados)
        for i in range(filas):
            z = z0 + (z1 - z0) * (i + 0.5) / filas
            for g in (45, 135, 225, 315) if len(lados) > 2 else lados:
                d = V((math.cos(math.radians(g)), math.sin(math.radians(g)), 0))
                self.tubo(mat, tuple(V((0, y, z)) + d * (r * 0.9)), tuple(V((0, y, z)) + d * (r + 0.0009)), agujero * 0.74, n=14, hueco=agujero * 0.6)

    def cerrojo(self, y=0.021, z0=-0.115, z1=0.055, manilla="recta", z=-0.03, mat=GRIS, r=0.0088):
        antes, self.pieza = self.pieza, "Cerrojo"
        # Cuerpo pulido con sus tetones, extractor largo a la derecha y manguito del percutor escalonado.
        self.torno(mat, y, [(z0 + 0.03, r * 0.97), (z0 + 0.031, r), (z1 - 0.012, r), (z1 - 0.011, r * 0.9), (z1 - 0.001, r * 0.9), (z1, r * 0.8)])
        for s in (-1, 1):
            self.caja(mat, (0, y + s * r * 0.9, z1 - 0.018), (0.0062, 0.0042, 0.011), 0.0008)
        self.perfil(PAVON, [(z + 0.022, y - 0.0022), (z + 0.022, y + 0.0022), (z1 - 0.004, y + 0.0028), (z1 - 0.002, y), (z1 - 0.004, y - 0.0028)], 0.0026, 0.0006, r + 0.0002)
        self.torno(PAVON, y, [(z0, r * 0.42), (z0 + 0.0015, r * 0.56), (z0 + 0.008, r * 0.58), (z0 + 0.0095, r * 0.98), (z0 + 0.021, r * 1.08), (z0 + 0.0225, r * 1.24), (z0 + 0.029, r * 1.24), (z0 + 0.0305, r * 1.02)])
        for i in range(10):
            g = i * math.pi / 5
            self.caja(PAVON, (math.cos(g) * r * 0.99, y + math.sin(g) * r * 0.99, z0 + 0.0152), (0.0016, 0.0016, 0.0095), 0.0)
        fin = {"recta": (0.062, y - 0.004, z - 0.006), "doblada": (0.047, y - 0.042, z - 0.012), "larga": (0.076, y - 0.014, z - 0.012),
               "tiron": (0.052, y + 0.002, z - 0.004), "corta": (0.043, y - 0.024, z - 0.02)}[manilla]
        medio = (0.026, y - 0.001, z) if manilla != "doblada" else (0.034, y - 0.007, z - 0.002)
        self.caja(mat, (r + 0.001, y, z), (0.009, 0.0115, 0.016), 0.003)
        self.varilla(mat, [(r, y, z), medio, fin], 0.0046)
        self.bola(mat, fin, 0.0104 if manilla == "larga" else 0.0092)
        self.pieza = antes
        self.modo, self.pivote, self.manilla = "cerrojo", (0, y, z), fin
        self.vaina = (0.014, y + 0.01, 0.03)

    def cargador(self, mat, zy, ancho, bisel=0.0025, x=0.0, base=True):
        Base.cargador(self, mat, zy, ancho, bisel, x, base)
        ys = [q[1] for q in zy]
        if max(ys) - min(ys) < 0.05 or len(zy) > 4:
            return
        antes, self.pieza = self.pieza, "Cargador"
        arriba = sorted(zy, key=lambda q: -q[1])[:2]
        abajo = sorted(zy, key=lambda q: q[1])[:2]
        (a0, a1), (b0, b1) = sorted(arriba), sorted(abajo)
        for k in (0.3, 0.7):
            # Nervios embutidos en la chapa.
            t = (a0[0] + (a1[0] - a0[0]) * k, a0[1] + (a1[1] - a0[1]) * k)
            f = (b0[0] + (b1[0] - b0[0]) * k, b0[1] + (b1[1] - b0[1]) * k)
            s = (t[0] + (f[0] - t[0]) * 0.25, t[1] + (f[1] - t[1]) * 0.25)
            i = (t[0] + (f[0] - t[0]) * 0.9, t[1] + (f[1] - t[1]) * 0.9)
            self.perfil(mat, [(s[0] - 0.0028, s[1]), (s[0] + 0.0028, s[1]), (i[0] + 0.0028, i[1]), (i[0] - 0.0028, i[1])], ancho + 0.0026, 0.0012, x)
        self.pieza = antes


def recamara_fina(a, z0=-0.065, z1=0.12, r=0.0165, y=0.02, mat=ACERO):
    """Cajón de mecanismos: puente trasero hueco, ventana abierta por arriba y anillo delantero macizo."""
    a.torno(mat, y, [(z1 - 0.046, r * 0.93), (z1 - 0.045, r), (z1 - 0.006, r), (z1 - 0.004, r * 0.95), (z1, r * 0.86)])
    a.tubo(mat, (0, y, z0), (0, y, z0 + 0.034), r * 0.99, n=12, hueco=0.0094)
    # Canal entre los dos: por la derecha baja más, que es por donde salta la vaina.
    zs = (z0 + 0.032, z1 - 0.044)
    g = [math.radians(-212 + k * 222 / 24.0) for k in range(25)]
    fuera, dentro = r * 0.985, 0.0106
    aro = [(math.cos(t) * fuera, y + math.sin(t) * fuera) for t in g] + [(math.cos(t) * dentro, y + math.sin(t) * dentro) for t in reversed(g)]
    n, m = len(aro), 25
    verts = [(p[0], p[1], z) for z in zs for p in aro]
    a.solido(mat, verts, [[i, (i + 1) % n, n + (i + 1) % n, n + i] for i in range(n)] + [[e * n + i, e * n + i + 1, e * n + n - 2 - i, e * n + n - 1 - i] for e in (0, 1) for i in range(m - 1)])
    a.caja("hueco", (0, 0.0118, (zs[0] + zs[1]) / 2), (0.0125, 0.0012, zs[1] - zs[0] - 0.004), 0.0)
    for s in (-1, 1):
        # Guía del peine sobre el puente.
        a.caja(mat, (s * 0.0088, y + r * 0.86, z0 + 0.029), (0.0046, 0.0062, 0.01), 0.0012)
    a.caja(mat, (-r - 0.0008, y - 0.001, z0 + 0.02), (0.0052, 0.0115, 0.034), 0.0018)
    a.tornillo((-r - 0.0034, y - 0.001, z0 + 0.03), (-1, 0, 0), 0.0028)
    a.perfil(mat, [(z0 - 0.03, -0.022), (z0 - 0.024, -0.01), (z0 + 0.004, y - 0.006), (z0 + 0.004, -0.022)], 0.0145, 0.002)


def caja_fina(a, zb, fin, *p, **k):
    caja_base(a, zb, fin, *p, **k)
    ancho = k.get("ancho", 0.042)
    # Pasador que ata la madera y chapa de los tornillos bajo el cajón.
    a.tubo(PAVON, (-ancho / 2 - 0.0004, -0.012, 0.098), (ancho / 2 + 0.0004, -0.012, 0.098), 0.0042)
    panza = k.get("panza", 0.044)
    a.perfil(PAVON, [(-0.066, -panza + 0.004), (-0.062, -panza - 0.0022), (0.128, -panza * 0.93 - 0.0022), (0.134, -panza * 0.8)], 0.0165, 0.0015)
    a.tornillo((0, -panza * 0.93 - 0.0024, 0.118), (0, -1, 0), 0.0042)


def _visor():
    """El mismo visor de siempre con más lados, para que el aro no se vea como un polígono."""
    import inspect
    import textwrap
    codigo = textwrap.dedent(inspect.getsource(Base.visor)).replace("n = 14\n", "n = 36\n")
    ambito = dict(vars(taller))
    exec(codigo, ambito)
    return ambito["visor"]


Fina.visor = _visor()


def ventana(a, x, y, z, alto, largo):
    """Ventana de expulsión a la derecha, con su marco."""
    a.caja(GRIS, (x - 0.0005, y, z), (0.0022, alto + 0.004, largo + 0.004), 0.0)
    a.caja("hueco", (x, y, z), (0.0022, alto, largo), 0.0)


def remates(a):
    """Lo que las recetas no traen: ventanas, tapas y tornillos de cada cajón."""
    c = a.clave
    if c == "fusil_cerrojo_peine":
        a.caja("hueco", (0, 0.0348, 0.012), (0.0165, 0.0012, 0.07), 0.0)
        for s in (-1, 1):
            a.caja(ACERO, (s * 0.0095, 0.036, -0.03), (0.0045, 0.006, 0.009), 0.0012)
            a.tornillo((s * 0.016, 0.02, 0.09), (s, 0, 0))
    elif c == "subfusil_madera_largo":
        a.torno(PAVON, 0.022, [(-0.101, 0.011), (-0.099, 0.0135), (-0.094, 0.0145), (-0.0935, 0.0188), (-0.082, 0.0192), (-0.08, 0.0182)])
        ventana(a, 0.0165, 0.028, 0.075, 0.012, 0.034)
    elif c in ("subfusil_tambor", "carabina_pistolete", "fusil_semiauto_ancho"):
        x = 0.0205 if c == "fusil_semiauto_ancho" else 0.0178
        ventana(a, x, 0.028, 0.085, 0.011, 0.038)
        for s in (-1, 1):
            for z in (-0.05, 0.005):
                a.tornillo((s * x, 0.006, z), (s, 0, 0))
    elif c in ("subfusil_compacto", "subfusil_tubular"):
        ventana(a, 0.0178, 0.027, 0.055, 0.011, 0.03)


caja_base = armas.caja
FINAS = {"caja": caja_fina, "recamara": recamara_fina}
BASES = {n: getattr(armas, n) for n in FINAS}


def fabrica(clave, fina):
    familia, madera, f = armas.ARMAS[clave]
    for n in FINAS:
        setattr(armas, n, (FINAS if fina else BASES)[n])
    a = (Fina if fina else Base)(clave, familia, madera)
    f(a)
    if fina:
        a.pieza = "Cuerpo"
        remates(a)
    return a


def mallas(a, sufijo=""):
    moviles = [n for n in ("Cerrojo", "Cargador") if n in a.piezas and a.familia != "fija"]
    r = []
    for nombre, de in [("Cuerpo", [n for n in a.piezas if n not in moviles])] + [(n, [n]) for n in moviles]:
        v, f, m = [], [], []
        for n in de:
            d = a.piezas[n]
            f += [[len(v) + i for i in c] for c in d["f"]]
            m += d["m"]
            v += d["v"]
        r.append((nombre + sufijo, v, f, m))
    return r


def main():
    pedidas = sys.argv[1].split(",") if len(sys.argv) > 1 else list(armas.ARMAS)
    for clave in pedidas:
        fina, baja = fabrica(clave, True), fabrica(clave, False)
        for q in ("alza", "punto", "boca", "der", "izq", "pivote", "manilla", "pivote_carga", "carga", "salida", "vaina", "modo", "agarre"):
            assert getattr(fina, q) == getattr(baja, q), (clave, q)
        ruta = os.path.join(RAIZ, "game", "Assets", "Resources", "Galeria", "Armas", clave + ".fbx")
        ms = mallas(fina) + mallas(baja, "_bajo")
        sb.escribe_fbx(ruta, ms, taller.COLORES)
        print("%-30s %6d caras finas, %5d de lejos" % (clave, sum(len(m[2]) for m in ms if not m[0].endswith("_bajo")), sum(len(m[2]) for m in ms if m[0].endswith("_bajo"))))


if __name__ == "__main__":
    main()
