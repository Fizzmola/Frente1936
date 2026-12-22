# -*- coding: utf-8 -*-
"""Frente 1936 · Edificios rurales nuevos, montados con código (diseño original, sin recursos externos).

blender -b --factory-startup -P tools/blender/edificios_rurales.py -- [nombre ...]

Escribe art/edificios_rurales/<nombre>.blend. Después, exportar_galeria.py los pasa a FBX (grupo Edificios_Rurales).
Reutiliza Geo, materiales, módulos y conversión de casa_aragonesa.py; las únicas texturas son las CC0 del repositorio.

Convenciones: metros, Z arriba, suelo en z = 0 y fachada principal mirando a -Y. Se entra en todos: los pasos miden al
menos 1,2 m de ancho y 2,1 m de alto, y las escaleras tienen huellas de 0,3 m y tabicas de menos de 0,21 m.
"""
import bpy
import math
import os
import sys
from mathutils import Matrix, Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import casa_aragonesa as ca  # noqa: E402
from casa_aragonesa import Geo, T, place  # noqa: E402
from reparar_modelos import despegar, doble_cara  # noqa: E402

OUT = os.path.join(ca.ROOT, "art", "edificios_rurales")
ca.MATS.update({
    "tierra": (None, 1.0, (0.42, 0.34, 0.22)),
    "hormigon": (None, 1.0, (0.52, 0.51, 0.47)),
    "bronce": (None, 1.0, (0.45, 0.33, 0.14)),
    "saco": (None, 1.0, (0.40, 0.33, 0.22)),
    "lena": (None, 1.0, (0.55, 0.40, 0.24)),
    "paja": (None, 1.0, (0.72, 0.60, 0.30)),
    "ceramica": (None, 1.0, (0.86, 0.86, 0.82)),
    "pizarra": (None, 1.0, (0.09, 0.13, 0.11)),
    "brasa": (None, 1.0, (0.75, 0.22, 0.05)),
})


# ==== Piezas ====================================================================================================
def H(x, w, z, h, tipo="ventana", arco=False, cerco="piedra", **k):
    """Hueco de un muro: x desde el arranque del paño, z desde el suelo."""
    return dict(x=x, w=w, z=z, h=h, tipo=tipo, arco=arco, cerco=cerco, **k)


def rejilla(g, mat, L, z0, z1, huecos, y0, y1):
    """Muro macizo menos los huecos rectangulares, en columnas que casan sin solaparse."""
    xs = sorted({0.0, L} | {h["x"] for h in huecos} | {h["x"] + h["w"] for h in huecos})
    for a, b in zip(xs, xs[1:]):
        if b - a < 1e-5:
            continue
        cortes = sorted((h["z"], h["z"] + h["h"]) for h in huecos if h["x"] < (a + b) / 2 < h["x"] + h["w"])
        z = z0
        for c0, c1 in cortes:
            if c0 > z and z < z1:
                g.box(mat, a, y0, z, b, y1, min(c0, z1))
            z = max(z, c1)
        if z < z1:
            g.box(mat, a, y0, z, b, y1, z1)


def muro(g, m, L, alto, huecos=(), mat="cal", t=T, z=0.0, zoc="piedra"):
    """Paño de muro con huecos, cercos, carpintería y zócalo. Marco local de casa_aragonesa: exterior en y = 0."""
    p = Geo()
    rejilla(p, mat, L, z, z + alto, huecos, 0.0, t)
    if zoc and z < 0.01:
        rejilla(p, zoc, L, 0.0, 0.7, [dict(h, x=h["x"] - 0.17, w=h["w"] + 0.34) if h["z"] < 0.7 and h["cerco"] else h for h in huecos], -0.05, 0.0)
    for h in huecos:
        hueco(p, h, mat, t)
    g.add(p, m)


def arco_pts(x, w, z, h, n=10, r=None):
    r0 = w / 2.0
    r = r or r0
    zc = z + h - r0
    return [(x + r0 + r * math.cos(math.pi - math.pi * k / n), zc + r * math.sin(math.pi - math.pi * k / n)) for k in range(n + 1)]


def hueco(p, h, mat, t):
    x, w, z, alto, tipo = h["x"], h["w"], h["z"], h["h"], h["tipo"]
    b, z1 = x + w, z + alto
    spring = z1 - (w / 2.0 if h["arco"] else 0.0)
    if h["arco"]:
        pts = arco_pts(x, w, z, alto)
        mitad = len(pts) // 2
        p.prism_xz(mat, pts[:mitad + 1] + [(x, z1)], 0.0, t)
        p.prism_xz(mat, pts[mitad:] + [(b, z1)], 0.0, t)
    c = h["cerco"]
    if c:
        s = 0.17
        base = z if z > 0.05 else 0.0
        p.box(c, x - s, -0.06, base, x, 0.0, spring)
        p.box(c, b, -0.06, base, b + s, 0.0, spring)
        if h["arco"]:
            i_, e_ = arco_pts(x, w, z, alto), arco_pts(x, w, z, alto, r=w / 2.0 + 0.24)
            for k in range(len(i_) - 1):
                p.prism_xz(c, [i_[k], e_[k], e_[k + 1], i_[k + 1]], -0.06, 0.0)
        else:
            p.box(c, x - s, -0.06, z1, b + s, 0.0, z1 + 0.2)
    if z > 0.05 and tipo != "tronera":
        p.box("piedra", x - 0.1, -0.1, z - 0.06, b + 0.1, 0.12, z + 0.02)
    if z <= 0.05:
        p.box("piedra", x, -0.06, -0.02, b, t, 0.03)
    if tipo in ("ventana", "reja"):
        y = t * 0.45
        p.box("oscuro", x, y, z + 0.02, b, y + 0.03, spring)
        for a0, a1 in ((x, x + 0.06), (b - 0.06, b), ((x + b) / 2 - 0.03, (x + b) / 2 + 0.03)):
            p.box("madera", a0, y - 0.03, z + 0.02, a1, y + 0.06, spring)
        for c0 in (z + 0.02, z + 0.02 + (spring - z) * 0.5, spring - 0.07):
            p.box("madera", x, y - 0.025, c0, b, y + 0.055, c0 + 0.06)
        if h["arco"]:
            p.prism_xz("madera", arco_pts(x, w, z, alto), y, y + 0.03)
        if tipo == "reja":
            n = max(3, int(w / 0.16))
            for i in range(n):
                q = x + w * (i + 0.5) / n
                p.box("hierro", q - 0.012, 0.03, z + 0.02, q + 0.012, 0.055, z1 if not h["arco"] else spring)
            for q in (z + alto * 0.25, z + alto * 0.7):
                p.box("hierro", x, 0.028, q, b, 0.057, q + 0.03)
    elif tipo == "puerta":      # una hoja abierta hacia dentro
        p.box("madera", x + 0.01, t - 0.02, 0.05, x + 0.07, t + w - 0.08, spring - 0.03)
        p.box("hierro", x + 0.07, t + w - 0.25, 1.0, x + 0.1, t + w - 0.15, 1.12)
    elif tipo == "porton":      # dos hojas abiertas hacia dentro
        for q in (x + 0.01, b - 0.08):
            p.box("madera", q, t - 0.02, 0.05, q + 0.07, t + w / 2.0 - 0.05, spring - 0.03)
    elif tipo == "cerrada":
        p.box("madera", x, t * 0.4, z + 0.03, b, t * 0.4 + 0.08, z1)
        for q in (0.2, 0.75):
            p.box("hierro", x + 0.03, t * 0.4 - 0.015, z + alto * q, b - 0.1, t * 0.4, z + alto * q + 0.07)


def cuerpo(g, W, D, alto, frente=(), atras=(), izq=(), der=(), mat="cal", t=T, z=0.0, cx=0.0, cy=0.0, zoc="piedra"):
    """Cuatro muros. izq/der: huecos medidos desde el fondo (izquierda) y desde la fachada (derecha), sin el grueso de esquina."""
    muro(g, place(cx - W / 2, cy - D / 2), W, alto, frente, mat, t, z, zoc)
    muro(g, place(cx + W / 2, cy + D / 2, 0, 180), W, alto, atras, mat, t, z, zoc)
    muro(g, place(cx - W / 2, cy + D / 2 - t, 0, -90), D - 2 * t, alto, izq, mat, t, z, zoc)
    muro(g, place(cx + W / 2, cy - D / 2 + t, 0, 90), D - 2 * t, alto, der, mat, t, z, zoc)


def esquinas(g, W, D, alto, cx=0.0, cy=0.0):
    for x, y, a in ((-1, -1, 0), (1, -1, 90), (1, 1, 180), (-1, 1, 270)):
        e = Geo()
        z, k = 0.0, 0
        while z < alto - 0.05:
            top = min(alto, z + 0.42)
            l, s = (0.62, 0.38) if k % 2 == 0 else (0.38, 0.62)
            e.box("piedra", -0.07, -0.07, z, l, 0.0, top - 0.02)
            e.box("piedra", -0.07, 0.0, z, 0.0, s, top - 0.02)
            z, k = top, k + 1
        g.add(e, place(cx + x * W / 2, cy + y * D / 2, 0, a))


def tejado(g, W, D, z, pitch=24.0, eje="x", mat="cal", t=T, cx=0.0, cy=0.0, ov=0.55, gov=0.3, z0=0.0):
    """Dos aguas apoyado de verdad: hastiales y durmiente llegan a la cara inferior de la teja. Devuelve la cumbrera."""
    if eje == "y":
        W, D = D, W
    r = Geo()
    tp = math.tan(math.radians(pitch))
    teja, zr = ca.mod_tejado_dos_aguas(W, D, z, pitch, ov=ov, gable_ov=gov)
    r.add(teja, Matrix.Identity(4))
    for s in (-1, 1):
        q = [(s * D / 2, z), (s * (D / 2 - t), z), (s * (D / 2 - t), z + t * tp)]
        r.prism_yz(mat, q, -W / 2 + t, W / 2 - t)
        a, b = (-W / 2, -W / 2 + t) if s < 0 else (W / 2 - t, W / 2)
        r.prism_yz(mat, [(-D / 2, z), (D / 2, z), (0.0, zr)], a, b)
        # canecillos
        n = max(2, int(W / 0.7))
        for i in range(n + 1):
            x = -W / 2 + 0.08 + (W - 0.16) * i / n
            y0, y1 = s * (D / 2 - 0.02), s * (D / 2 + ov - 0.14)
            zz = z - (ov - 0.14) * tp
            r.prism_yz("madera", [(y0, z - 0.14), (y1, zz - 0.1), (y1, zz + 0.01), (y0, z + 0.01)], x - 0.05, x + 0.05)
    # Cerchas vistas: tirante y pendolón
    n = max(1, int(W / 2.6))
    for i in range(1, n + 1):
        x = -W / 2 + W * i / (n + 1)
        r.box("madera", x - 0.08, -D / 2 + t - 0.05, z - 0.16, x + 0.08, D / 2 - t + 0.05, z + 0.02)
        r.box("madera", x - 0.06, -0.06, z + 0.02, x + 0.06, 0.06, zr + 0.02)
    g.add(r, place(cx, cy, 0, 0 if eje == "x" else 90))
    return zr


def cubierta_agua(g, W, D, zf, zb, ov=0.35, gov=0.25, cx=0.0, cy=0.0, mat="cal", t=T, lados=True, desde=None):
    """Un agua, alto en la fachada. Rellena los laterales en cuña desde la altura `desde`."""
    pend = (zf - zb) / D
    r = Geo()
    r.prism_yz("teja", [(-D / 2 - ov, zf + ov * pend), (-D / 2 - ov, zf + ov * pend + 0.14), (D / 2 + ov, zb - ov * pend + 0.14), (D / 2 + ov, zb - ov * pend)], -W / 2 - gov, W / 2 + gov)
    if lados:
        d = zb if desde is None else desde
        for a, b in ((-W / 2, -W / 2 + t), (W / 2 - t, W / 2)):
            r.prism_yz(mat, [(-D / 2, d), (D / 2, d), (D / 2, zb), (-D / 2, zf)] if zb - d > 1e-4 else [(-D / 2, d), (D / 2, d), (-D / 2, zf)], a, b)
    for i in range(max(2, int(W / 0.8)) + 1):
        x = -W / 2 + 0.1 + (W - 0.2) * i / max(2, int(W / 0.8))
        r.prism_yz("madera", [(-D / 2 - ov + 0.1, zf + (ov - 0.1) * pend - 0.12), (-D / 2 - ov + 0.1, zf + (ov - 0.1) * pend + 0.01),
                              (D / 2 + ov - 0.1, zb - (ov - 0.1) * pend + 0.01), (D / 2 + ov - 0.1, zb - (ov - 0.1) * pend - 0.12)], x - 0.05, x + 0.05)
    g.add(r, place(cx, cy))


def cil(g, mat, cx, cy, z0, z1, r0, r1=None, n=12):
    r1 = r0 if r1 is None else r1
    a = [(cx + r0 * math.cos(2 * math.pi * k / n), cy + r0 * math.sin(2 * math.pi * k / n), z0) for k in range(n)]
    b = [(cx + r1 * math.cos(2 * math.pi * k / n), cy + r1 * math.sin(2 * math.pi * k / n), z1) for k in range(n)]
    g.poly(mat, a[::-1])
    g.poly(mat, b)
    for i in range(n):
        j = (i + 1) % n
        g.poly(mat, [a[i], a[j], b[j], b[i]])


def cil_x(g, mat, x0, x1, cy, cz, r, n=10):
    pts = [(cy + r * math.cos(2 * math.pi * k / n), cz + r * math.sin(2 * math.pi * k / n)) for k in range(n)]
    g.prism_yz(mat, pts, x0, x1)


def torno(g, mat, cx, cy, perfil, n=12):
    """Sólido de revolución cerrado; perfil = [(radio, z), ...] de abajo arriba."""
    an = [[(cx + r * math.cos(2 * math.pi * k / n), cy + r * math.sin(2 * math.pi * k / n), z) for k in range(n)] for r, z in perfil]
    g.poly(mat, an[0][::-1])
    g.poly(mat, an[-1])
    for a, b in zip(an, an[1:]):
        for i in range(n):
            j = (i + 1) % n
            g.poly(mat, [a[i], a[j], b[j], b[i]])


def barril(g, cx, cy, z=0.0, r=0.33, alto=0.95):
    torno(g, "madera", cx, cy, [(r * .82, z), (r * .97, z + alto * .25), (r, z + alto / 2), (r * .97, z + alto * .75), (r * .82, z + alto)])
    for q in (0.1, 0.8):
        cil(g, "hierro", cx, cy, z + alto * q, z + alto * q + 0.05, r * .955)


def tonel(g, cx, cy, r=0.55, largo=1.2, turn=0):
    """Tonel tumbado sobre dos calzos, eje en Y."""
    p = Geo()
    n = 12
    an = [[(q * math.cos(2 * math.pi * k / n), y, 0.25 + r + q * math.sin(2 * math.pi * k / n)) for k in range(n)]
          for q, y in ((r * .84, -largo / 2), (r, -largo / 6), (r, largo / 6), (r * .84, largo / 2))]
    p.poly("madera", an[0])
    p.poly("madera", an[-1][::-1])
    for a, b in zip(an, an[1:]):
        for i in range(n):
            j = (i + 1) % n
            p.poly("madera", [a[j], a[i], b[i], b[j]])
    for y in (-largo * .36, largo * .30):
        p.prism_xz("hierro", [(r * .985 * math.cos(2 * math.pi * k / n), 0.25 + r + r * .985 * math.sin(2 * math.pi * k / n)) for k in range(n)], y, y + 0.06)
        p.box("madera", -r * .8, y - 0.03, 0.0, r * .8, y + 0.09, 0.36)
    g.add(p, place(cx, cy, 0, turn))


def mesa(g, cx, cy, w=1.6, d=0.8, h=0.76, turn=0):
    p = Geo()
    p.box("madera", -w / 2, -d / 2, h - 0.06, w / 2, d / 2, h)
    for sx in (-1, 1):
        for sy in (-1, 1):
            x, y = sx * (w / 2 - 0.1), sy * (d / 2 - 0.1)
            p.box("madera", x - 0.04, y - 0.04, 0.0, x + 0.04, y + 0.04, h - 0.06)
        p.box("madera", sx * (w / 2 - 0.1) - 0.025, -d / 2 + 0.14, 0.18, sx * (w / 2 - 0.1) + 0.025, d / 2 - 0.14, 0.24)
    g.add(p, place(cx, cy, SUELO, turn))


def banco(g, cx, cy, w=1.6, d=0.32, h=0.45, turn=0, respaldo=False):
    p = Geo()
    p.box("madera", -w / 2, -d / 2, h - 0.05, w / 2, d / 2, h)
    for s in (-1, 1):
        x = s * (w / 2 - 0.15)
        p.box("madera", x - 0.03, -d / 2 + 0.03, 0.0, x + 0.03, d / 2 - 0.03, h - 0.05)
        if respaldo:
            p.box("madera", x - 0.03, d / 2, 0.0, x + 0.03, d / 2 + 0.05, h + 0.42)
    if respaldo:
        p.box("madera", -w / 2, d / 2 - 0.03, h + 0.2, w / 2, d / 2, h + 0.4)
    g.add(p, place(cx, cy, SUELO, turn))


SUELO = 0.03


def solado(g, W, D, t=T, cx=0.0, cy=0.0, mat="suelo"):
    g.box(mat, cx - W / 2 + t, cy - D / 2 + t, -0.02, cx + W / 2 - t, cy + D / 2 - t, SUELO)


def campana(g, cx, cy, z, r=0.28):
    """Campana con yugo; z = altura del eje del yugo. Cuelga entre dos pilares separados en X."""
    torno(g, "bronce", cx, cy, [(r, z - 0.62), (r * .82, z - 0.5), (r * .62, z - 0.28), (r * .5, z - 0.12), (r * .25, z - 0.05)], 12)
    cil(g, "hierro", cx, cy, z - 0.72, z - 0.45, 0.035, n=6)


def espadana(g, cx, cy, z, ancho=1.7, alto=2.1, t=0.45, cruz=True, mat="piedra"):
    """Espadaña de un ojo con campana, desde la altura z."""
    p = Geo()
    ojo = 0.8
    muro(p, place(-ancho / 2, -t / 2), ancho, alto, [H((ancho - ojo) / 2, ojo, z + 0.45, 1.25, "nada", arco=True, cerco=None)], mat, t, z, None)
    p.prism_xz(mat, [(-ancho / 2 - 0.1, z + alto), (ancho / 2 + 0.1, z + alto), (0.0, z + alto + 0.6)], -t / 2 - 0.08, t / 2 + 0.08)
    yugo = z + 0.45 + 1.0
    p.box("madera", -ojo / 2 - 0.05, -0.07, yugo - 0.07, ojo / 2 + 0.05, 0.07, yugo + 0.09)
    campana(p, 0, 0, yugo)
    if cruz:
        p.box("hierro", -0.03, -0.03, z + alto + 0.5, 0.03, 0.03, z + alto + 1.35)
        p.box("hierro", -0.25, -0.025, z + alto + 1.0, 0.25, 0.025, z + alto + 1.06)
    g.add(p, place(cx, cy))


def chimenea(g, cx, cy, z0, z1, w=0.7):
    g.box("cal", cx - w / 2, cy - w / 2, z0, cx + w / 2, cy + w / 2, z1)
    g.box("piedra", cx - w / 2 - 0.06, cy - w / 2 - 0.06, z1 - 0.08, cx + w / 2 + 0.06, cy + w / 2 + 0.06, z1 + 0.04)
    for sx in (-1, 1):
        g.box("piedra", cx + sx * (w / 2 - 0.05) - 0.05, cy - w / 2 + 0.02, z1 + 0.04, cx + sx * (w / 2 - 0.05) + 0.05, cy + w / 2 - 0.02, z1 + 0.34)
    g.prism_yz("teja", [(cy - w / 2 - 0.12, z1 + 0.3), (cy + w / 2 + 0.12, z1 + 0.3), (cy, z1 + 0.56)], cx - w / 2 - 0.12, cx + w / 2 + 0.12)


def tapia(g, x0, y0, x1, y1, alto=1.9, t=0.4, mat="piedra"):
    """Tapia recta con albardilla de teja."""
    g.box(mat, x0, y0, 0.0, x1, y1, alto)
    if x1 - x0 > y1 - y0:
        c, _ = ca.mod_tejado_dos_aguas(x1 - x0, y1 - y0, alto - 0.03, 24.0, ov=0.1, gable_ov=0.0, thick=0.07)
        g.add(c, place((x0 + x1) / 2, (y0 + y1) / 2))
    else:
        c, _ = ca.mod_tejado_dos_aguas(y1 - y0, x1 - x0, alto - 0.03, 24.0, ov=0.1, gable_ov=0.0, thick=0.07)
        g.add(c, place((x0 + x1) / 2, (y0 + y1) / 2, 0, 90))


# ==== Edificios: cada uno devuelve {parte: Geo} =================================================================
def escuela_rural():
    """Escuela de una planta, 14 × 7 m: zaguán, aula con pupitres, pizarra y estufa, y cuarto del maestro."""
    W, D, Z = 14.0, 7.0, 3.6
    m, c, i, s = Geo(), Geo(), Geo(), Geo()
    v = lambda x: H(x, 1.3, 1.0, 1.9)
    cuerpo(m, W, D, Z, [v(1.0), v(3.3), v(5.6), H(8.6, 1.6, 0, 2.9, "porton", arco=True), v(11.6)],
           [v(1.3), H(3.9, 1.2, 0, 2.2, "puerta"), v(7.1), v(9.3), v(11.5)], [H(2.5, 1.2, 1.0, 1.9)], [H(2.5, 1.2, 1.0, 1.9)])
    esquinas(m, W, D, Z)
    zr = tejado(c, W, D, Z, 25)
    espadana(c, 2.4, -D / 2 + 0.3, Z - 0.02, ancho=1.9, alto=2.5, t=0.6, cruz=False)
    c.box("piedra", 1.2, -D / 2 - 0.05, 3.15, 3.6, -D / 2, 3.5)      # lápida sobre la puerta
    solado(s, W, D)
    # tabique entre el aula (izquierda) y el zaguán: paso de 1,2 m
    muro(i, place(1.0, D / 2 - T, 0, -90), D - 2 * T, Z - 0.16, [H(3.9, 1.2, 0, 2.2, "nada", cerco=None)], "cal", 0.15, 0, None)
    muro(i, place(4.0, D / 2 - T, 0, -90), D - 2 * T, Z - 0.16, [H(3.6, 1.2, 0, 2.2, "nada", cerco=None)], "cal", 0.15, 0, None)
    i.box("pizarra", -6.6, -1.3, 1.0, -6.56, 1.3, 2.2)
    for y0, y1, z0, z1 in ((-1.38, 1.38, 0.92, 1.0), (-1.38, 1.38, 2.2, 2.28), (-1.38, -1.3, 1.0, 2.2), (1.3, 1.38, 1.0, 2.2)):
        i.box("madera", -6.62, y0, z0, -6.53, y1, z1)
    i.box("madera", -6.6, -2.0, SUELO, -4.7, 2.0, 0.18)               # tarima
    p = Geo()
    mesa(p, 0, 0, 1.4, 0.7, turn=90)
    i.add(p, place(-5.4, 0.0, 0.15))
    for fx in (-3.4, -2.1, -0.8):
        for fy in (-2.0, 0.0, 2.0):
            mesa(i, fx, fy, 1.3, 0.5, 0.7, turn=90)
            banco(i, fx + 0.5, fy, 1.3, 0.3, 0.42, turn=90)
    cil(i, "hierro", 0.45, 2.65, SUELO, 0.9, 0.2)                     # estufa y tubo
    cil(i, "hierro", 0.45, 2.65, 0.9, 5.3, 0.06, n=8)
    mesa(i, 5.4, 0.6, 1.4, 0.7)
    banco(i, 5.4, 1.35, 1.0)
    i.box("madera", 4.3, 2.72, SUELO, 5.9, 3.08, 2.0)                 # armario
    for x in (4.72, 5.1, 5.48):
        i.box("oscuro", x - 0.01, 2.71, 0.12, x + 0.01, 2.72, 1.9)
    return {"Muros": m, "Cubierta": c, "Interior": i, "Suelo": s}


def ermita():
    """Ermita de una nave, 7 × 11 m, con contrafuertes, ábside ochavado, atrio y espadaña."""
    W, D, Z, t = 7.0, 11.0, 4.4, 0.6
    m, c, i, s = Geo(), Geo(), Geo(), Geo()
    vl = lambda x: H(x, 0.7, 2.2, 1.5, "ventana", arco=True)
    cuerpo(m, W, D, Z, [H(2.5, 2.0, 0, 3.0, "porton", arco=True)], [H(1.9, 3.2, 0, 3.9, "nada", arco=True, cerco=None)],
           [vl(2.3), vl(5.8)], [vl(3.3), vl(6.8)], "cal", t)
    m.box("sillar", -0.9, -D / 2 - 0.07, 4.55, 0.9, -D / 2 + 0.05, 4.63)
    for y in (-4.6, -1.2, 2.2, 5.0):
        for x in (-1, 1):
            a, b = x * W / 2, x * (W / 2 + 0.6)
            q = [(a, 0.0), (b, 0.0), (b, 2.8), (a, 3.7)]
            m.prism_xz("sillar", q, y - 0.35, y + 0.35)
    tejado(c, W, D, Z, 28, "y", "cal", t)
    espadana(c, 0, -D / 2 + 0.35, Z + 1.0, ancho=2.2, alto=2.6, t=0.7)
    # ábside: medio ochavo de radio 2,6 (cinco paños de muro, sin huecos entre ellos)
    n, R, r = 6, 2.6, 2.05
    y0 = D / 2
    ang = [math.pi * k / n for k in range(n + 1)]
    ex = [(R * math.cos(a), y0 + R * math.sin(a)) for a in ang]
    inn = [(r * math.cos(a), y0 + r * math.sin(a)) for a in ang]
    for k in range(n):
        a, b, d, e = ex[k], ex[k + 1], inn[k + 1], inn[k]
        ab, ar = [(*q, 0.0) for q in (a, b, d, e)], [(*q, 3.9) for q in (a, b, d, e)]
        m.poly("cal", ab[::-1])
        m.poly("cal", ar)
        for u in range(4):
            w = (u + 1) % 4
            m.poly("cal", [ab[u], ab[w], ar[w], ar[u]])
        # tejadillo: cuña con grueso
        a2, b2 = (a[0] * 1.13, y0 + (a[1] - y0) * 1.13), (b[0] * 1.13, y0 + (b[1] - y0) * 1.13)
        lo, hi = [(*a2, 3.82), (*b2, 3.82), (0, y0, 4.72)], [(*a2, 3.98), (*b2, 3.98), (0, y0, 4.9)]
        c.poly("teja", lo[::-1])
        c.poly("teja", hi)
        for u in range(3):
            w = (u + 1) % 3
            c.poly("teja", [lo[u], lo[w], hi[w], hi[u]])
        s.poly("suelo", [(inn[k][0], inn[k][1], SUELO + .12), (inn[k + 1][0], inn[k + 1][1], SUELO + .12), (0, y0, SUELO + .12)])
    s.box("piedra", -1.6, y0 - t, -0.02, 1.6, y0, SUELO + 0.12)
    # atrio delantero: cuatro pies derechos y un agua
    for x in (-3.0, -1.5, 1.5, 3.0):
        c.box("piedra", x - 0.2, -D / 2 - 2.5, 0.0, x + 0.2, -D / 2 - 2.1, 0.5)
        c.box("madera", x - 0.09, -D / 2 - 2.39, 0.5, x + 0.09, -D / 2 - 2.21, 3.0)
    c.box("madera", -3.4, -D / 2 - 2.4, 3.0, 3.4, -D / 2 - 2.2, 3.18)
    c.prism_yz("teja", [(-D / 2 - 2.8, 2.98), (-D / 2 - 2.8, 3.1), (-D / 2, 4.02), (-D / 2, 3.9)], -3.6, 3.6)
    for x in (-3.0, -1.5, 0.0, 1.5, 3.0):
        c.prism_yz("madera", [(-D / 2 - 2.7, 2.93), (-D / 2 - 2.7, 3.02), (-D / 2, 3.905), (-D / 2, 3.78)], x - 0.05, x + 0.05)
    s.box("suelo", -3.5, -D / 2 - 2.8, -0.02, 3.5, -D / 2 - 0.06, SUELO)
    solado(s, W, D, t)
    # interior: altar con gradas, cruz y bancos
    i.box("piedra", -2.2, 3.4, SUELO, 2.2, D / 2 - t, 0.15)
    i.box("sillar", -0.9, y0 + 0.5, 0.15, 0.9, y0 + 1.2, 1.1)
    i.box("piedra", -1.05, y0 + 0.4, 1.1, 1.05, y0 + 1.3, 1.2)
    i.box("madera", -0.05, y0 + 1.0, 1.2, 0.05, y0 + 1.1, 2.6)
    i.box("madera", -0.4, y0 + 1.01, 2.0, 0.4, y0 + 1.09, 2.1)
    for y in (-2.6, -1.4, -0.2, 1.0, 2.2):
        for x in (-1.75, 1.75):
            banco(i, x, y, 1.9, 0.35, 0.45, turn=180, respaldo=True)
    return {"Muros": m, "Cubierta": c, "Interior": i, "Suelo": s}


def horno_pan():
    """Horno comunal, 6 × 5 m, con la bóveda del horno asomando por detrás y chimenea alta."""
    W, D, Z = 6.0, 5.0, 2.9
    m, c, i, s = Geo(), Geo(), Geo(), Geo()
    cuerpo(m, W, D, Z, [H(1.0, 1.3, 0, 2.2, "puerta", cerco="piedra"), H(3.7, 1.0, 1.1, 1.0, "reja")], [],
           [H(1.6, 0.9, 1.2, 0.9)], [])
    tejado(c, W, D, Z, 24)
    # bóveda exterior de barro encalado sobre base de piedra
    cil(m, "piedra", 0.6, D / 2 + 1.36, 0.0, 1.0, 1.75, n=16)
    torno(m, "cal", 0.6, D / 2 + 1.36, [(1.6, 1.0), (1.55, 1.4), (1.3, 1.85), (0.9, 2.15), (0.4, 2.3), (0.1, 2.33)], 16)
    # frente interior del horno con la boca en arco
    fr = Geo()
    muro(fr, Matrix.Identity(4), 2.6, 2.3, [H(0.85, 0.9, 0.95, 0.75, "nada", arco=True, cerco="piedra")], "cal", 0.5, 0, None)
    fr.box("oscuro", 0.8, 0.42, 0.9, 1.8, 0.5, 1.75)
    fr.box("brasa", 0.95, 0.3, 0.97, 1.65, 0.42, 1.03)
    fr.box("piedra", 0.3, -0.35, 0.82, 2.3, 0.0, 0.93)
    for x in (0.4, 2.0):
        fr.box("piedra", x, -0.3, 0.0, x + 0.2, 0.0, 0.82)
    i.add(fr, place(-0.7, D / 2 - T - 0.5))
    # campana de humos hasta la chimenea
    i.prism_xz("cal", [(-0.7, 2.3), (1.9, 2.3), (1.0, 3.2), (0.2, 3.2)], D / 2 - T - 0.5, D / 2 - T)
    chimenea(c, 0.6, D / 2 - T - 0.25, 3.0, 5.6, 0.62)
    mesa(i, -1.7, -0.2, 0.8, 2.0, 0.85)
    for z in (0.7, 1.2, 1.7):                                          # estante de panes
        i.box("madera", 2.2, -1.6, z, 2.6, 1.2, z + 0.04)
        for k in range(5):
            torno(i, "paja", 2.4, -1.35 + 0.55 * k, [(0.13, z + 0.04), (0.16, z + 0.09), (0.09, z + 0.15)], 8)
    for y in (-1.6, 1.16):
        i.box("madera", 2.2, y, SUELO, 2.6, y + 0.05, 1.9)
    for k in range(3):                                                 # leña
        for q in range(4 - k):
            cil_x(i, "lena", 0.6, 1.7, -1.9 + 0.2 * q + 0.1 * k, SUELO + 0.1 + 0.17 * k, 0.1, 8)
    solado(s, W, D)
    return {"Muros": m, "Cubierta": c, "Interior": i, "Suelo": s}


def herreria():
    """Herrería, 8 × 6 m, de gran arco abierto, con fragua, yunque, banco y potro de herrar fuera."""
    W, D, Z = 8.0, 6.0, 3.5
    m, c, i, s = Geo(), Geo(), Geo(), Geo()
    cuerpo(m, W, D, Z, [H(0.9, 3.0, 0, 3.0, "porton", arco=True), H(5.4, 1.4, 1.1, 1.2, "reja")], [H(5.2, 1.2, 0, 2.2, "puerta")],
           [H(2.0, 1.0, 1.3, 1.0)], [], "piedra", zoc=None)
    tejado(c, W, D, Z, 24, mat="piedra")
    # fragua en la esquina del fondo a la derecha
    i.box("piedra", 2.0, 1.4, SUELO, 3.6, 2.6, 0.85)
    i.box("oscuro", 2.2, 1.55, 0.85, 3.4, 2.45, 0.9)
    i.box("brasa", 2.45, 1.75, 0.9, 3.15, 2.25, 0.97)
    for x in (2.0, 3.45):
        i.box("piedra", x, 1.4, 0.85, x + 0.15, 1.55, 1.9)
        i.box("piedra", x, 2.45, 0.85, x + 0.15, 2.6, 1.9)
    a, b = [(1.95, 1.35), (3.6, 1.35), (3.6, 2.6), (1.95, 2.6)], [(2.5, 1.7), (3.1, 1.7), (3.1, 2.3), (2.5, 2.3)]
    lo, hi = [(*q, 1.9) for q in a], [(*q, 3.0) for q in b]
    i.poly("cal", lo[::-1])
    i.poly("cal", hi)
    for k in range(4):
        j = (k + 1) % 4
        i.poly("cal", [lo[k], lo[j], hi[j], hi[k]])
    chimenea(c, 2.8, 2.0, 2.95, 5.9, 0.62)
    # fuelle, yunque sobre tajo, banco de trabajo y pila de temple
    i.prism_yz("madera", [(1.7, 0.75), (2.3, 0.75), (2.3, 1.1), (1.7, 1.3)], 0.9, 1.9)
    i.box("hierro", 1.88, 1.95, 0.9, 2.25, 2.05, 1.0)
    for x in (1.0, 1.7):
        i.box("madera", x, 1.95, SUELO, x + 0.08, 2.05, 0.76)
    cil(i, "madera", 1.6, 0.0, SUELO, 0.55, 0.26, n=10)
    i.box("hierro", 1.42, -0.1, 0.55, 1.78, 0.1, 0.62)
    i.box("hierro", 1.5, -0.06, 0.62, 1.7, 0.06, 0.72)
    i.prism_xz("hierro", [(1.35, 0.72), (1.85, 0.72), (1.85, 0.84), (1.3, 0.84), (1.05, 0.8)], -0.08, 0.08)
    mesa(i, 3.15, -0.7, 0.7, 2.0, 0.85)
    i.box("piedra", 0.2, 2.0, SUELO, 0.8, 2.55, 0.6)
    i.box("agua", 0.27, 2.07, 0.58, 0.73, 2.48, 0.615)
    for k, x in enumerate((-1.2, -0.9, -0.6)):                         # herramientas en la pared
        i.box("madera", x, D / 2 - T - 0.04, 1.3, x + 0.04, D / 2 - T, 1.9)
        i.box("hierro", x - 0.08, D / 2 - T - 0.07, 1.9, x + 0.12, D / 2 - T, 2.0)
    # potro de herrar
    for x in (5.0, 6.0):
        for y in (-3.4, -1.4):
            i.box("madera", x - 0.09, y - 0.09, 0.0, x + 0.09, y + 0.09, 2.1)
        i.box("madera", x - 0.06, -3.4, 1.1, x + 0.06, -1.4, 1.22)
    for y in (-3.4, -1.4):
        i.box("madera", 4.85, y - 0.07, 1.95, 6.15, y + 0.07, 2.09)
    solado(s, W, D)
    return {"Muros": m, "Cubierta": c, "Interior": i, "Suelo": s}


def lavadero():
    """Lavadero cubierto, 9 × 6 m: pila con losas de lavar inclinadas y tejado sobre pilares."""
    W, D, Z = 9.0, 6.0, 2.9
    m, c, s = Geo(), Geo(), Geo()
    s.box("suelo", -W / 2 - 0.2, -D / 2 - 0.2, -0.05, W / 2 + 0.2, D / 2 + 0.2, SUELO)
    muro(m, place(W / 2, D / 2, 0, 180), W, Z, [], "piedra", T, 0, None)
    for x in (-4.3, -1.45, 1.45, 4.3):
        m.box("piedra", x - 0.2, -D / 2, SUELO, x + 0.2, -D / 2 + 0.4, Z - 0.2)
        m.box("sillar", x - 0.27, -D / 2 - 0.07, Z - 0.35, x + 0.27, -D / 2 + 0.47, Z - 0.2)
    for x in (-4.3, 4.3):
        m.box("piedra", x - 0.2, -0.2, SUELO, x + 0.2, 0.2, Z - 0.2)
        m.box("sillar", x - 0.27, -0.27, Z - 0.35, x + 0.27, 0.27, Z - 0.2)
        c.box("madera", x - 0.13, -D / 2 + 0.34, Z - 0.2, x + 0.13, D / 2 - T, Z)
    c.box("madera", -W / 2, -D / 2 + 0.06, Z - 0.2, W / 2, -D / 2 + 0.34, Z)
    r = Geo()
    teja, zr = ca.mod_tejado_dos_aguas(W, D, Z, 22, ov=0.5, gable_ov=0.35)
    r.add(teja, Matrix.Identity(4))
    tp = math.tan(math.radians(22))
    for k in range(4):
        x = -4.3 + 8.6 * k / 3
        r.box("madera", x - 0.09, -D / 2 + 0.1, Z - 0.02, x + 0.09, D / 2 - 0.1, Z + 0.16)
        r.box("madera", x - 0.07, -0.07, Z + 0.16, x + 0.07, 0.07, zr + 0.02)
        for sg in (-1, 1):
            r.prism_yz("madera", [(sg * (D / 2 + 0.35), Z - 0.35 * tp - 0.13), (sg * (D / 2 + 0.35), Z - 0.35 * tp + 0.01), (0, zr + 0.01), (0, zr - 0.13)], x - 0.055, x + 0.055)
    r.prism_yz("piedra", [(D / 2, Z), (D / 2 - T, Z), (D / 2 - T, Z + T * tp)], -W / 2, W / 2)
    c.add(r, Matrix.Identity(4))
    # pila: vaso, agua y losas inclinadas en los dos lados largos
    x0, x1, y0, y1, h, w = -3.2, 3.2, -1.3, 1.1, 0.75, 0.25
    m.box("piedra", x0, y0, SUELO, x1, y0 + w, h)
    m.box("piedra", x0, y1 - w, SUELO, x1, y1, h)
    m.box("piedra", x0, y0 + w, SUELO, x0 + w, y1 - w, h)
    m.box("piedra", x1 - w, y0 + w, SUELO, x1, y1 - w, h)
    m.box("agua", x0 + w, y0 + w, SUELO, x1 - w, y1 - w, h - 0.18)
    for k in range(6):
        a = x0 + 0.3 + k * 1.0
        for sg, y in ((1, y0), (-1, y1)):
            m.prism_yz("sillar", [(y - sg * 0.12, h - 0.02), (y - sg * 0.12, h + 0.12), (y + sg * 0.5, h - 0.1), (y + sg * 0.5, h - 0.24)], a, a + 0.8)
    # caño en el muro del fondo
    m.box("sillar", -0.45, D / 2 - T - 0.25, SUELO, 0.45, D / 2 - T, 1.5)
    m.box("hierro", -0.04, 1.0, 1.05, 0.04, D / 2 - T - 0.25, 1.12)
    m.box("agua", -0.02, 0.78, h - 0.18, 0.02, 0.82, 1.06)
    m.box("hierro", -0.04, 0.78, 1.05, 0.04, 1.0, 1.12)
    for x in (-3.9, 3.9):
        m.box("piedra", x - 0.3, 1.2, SUELO, x + 0.3, 2.4, 0.48)
    return {"Obra": m, "Cubierta": c, "Suelo": s}


def palomar():
    """Palomar de torre, 5 × 5 m y 7 m de alto, con nidales por dentro y piqueras por fuera."""
    W, D = 5.0, 5.0
    m, c, i, s = Geo(), Geo(), Geo(), Geo()
    pq = [H(0.75 + 0.55 * k, 0.22, 5.35 + 0.5 * f, 0.28, "tronera", cerco=None) for k in range(7) for f in (0, 1)]
    cuerpo(m, W, D, 6.4, [H(1.8, 1.2, 0, 2.2, "puerta")] + pq, [], [H(1.7, 0.7, 3.2, 0.9)], [H(1.7, 0.7, 3.2, 0.9)])
    esquinas(m, W, D, 6.4)
    for z in (4.9,):                                                   # cornisa contra alimañas
        m.box("piedra", -W / 2 - 0.16, -D / 2 - 0.16, z, W / 2 + 0.16, -D / 2, z + 0.12)
        m.box("piedra", -W / 2 - 0.16, D / 2, z, W / 2 + 0.16, D / 2 + 0.16, z + 0.12)
        m.box("piedra", -W / 2 - 0.16, -D / 2, z, -W / 2, D / 2, z + 0.12)
        m.box("piedra", W / 2, -D / 2, z, W / 2 + 0.16, D / 2, z + 0.12)
    for f in (0, 1):
        m.box("madera", -W / 2 + 0.6, -D / 2 - 0.14, 5.29 + 0.5 * f, W / 2 - 0.6, -D / 2, 5.33 + 0.5 * f)
    # tejado a un agua con peto de los tres lados
    cubierta_agua(c, W, D, 7.5, 6.4, ov=0.35, gov=0.25)
    muro(m, place(-W / 2 + T, -D / 2), W - 2 * T, 1.1 - T * 0.22, [], "cal", T, 6.4, None)
    # nidales: retícula de yeso en los muros laterales y el fondo
    for turn in (0, 90, 270):
        n = Geo()
        L = 3.0
        for f in range(9):
            n.box("cal", -L / 2, 0.0, 0.8 + 0.4 * f, L / 2, 0.24, 0.84 + 0.4 * f)
        for k in range(9):
            for f in range(8):
                n.box("cal", -L / 2 + (L - 0.05) * k / 8, 0.0, 0.84 + 0.4 * f, -L / 2 + (L - 0.05) * k / 8 + 0.05, 0.24, 0.84 + 0.4 * f + 0.36)
        n.box("oscuro", -L / 2, -0.01, 0.8, L / 2, 0.0, 4.04)
        d = {0: (0, D / 2 - T, 180), 90: (-W / 2 + T, 0, -90), 270: (W / 2 - T, 0, 90)}[turn]
        i.add(n, place(d[0], d[1], 0, d[2]))
    cil(i, "madera", 0, 0, SUELO, 6.6, 0.09, n=8)                      # eje y escalera giratoria
    for z in (0.6, 3.6):
        i.box("madera", -0.04, -0.04, z, 1.1, 0.04, z + 0.08)
    for y in (-0.22, 0.22):
        i.box("madera", 1.02, y - 0.03, 0.25, 1.1, y + 0.03, 4.2)
    for k in range(12):
        i.box("madera", 1.04, -0.22, 0.4 + 0.32 * k, 1.08, 0.22, 0.44 + 0.32 * k)
    solado(s, W, D)
    return {"Muros": m, "Cubierta": c, "Interior": i, "Suelo": s}


def bodega_excavada():
    """Bodega excavada en un cerrillo: portada de piedra, galería abovedada de 3 × 7 m, toneles y zarcera."""
    m, c, i, s = Geo(), Geo(), Geo(), Geo()
    F = 6.0
    y0 = -4.5
    muro(m, place(-F / 2, y0), F, 3.3, [H(2.2, 1.6, 0, 2.5, "porton", arco=True)], "piedra", 0.5, 0, None)
    m.prism_xz("piedra", [(-F / 2, 3.3), (F / 2, 3.3), (0, 4.1)], y0, y0 + 0.5)
    r, _ = ca.mod_tejado_dos_aguas(0.7, F, 3.3, math.degrees(math.atan(0.8 / 3)), ov=0.12, gable_ov=0.05, thick=0.1)
    c.add(r, place(0, y0 + 0.25, 0, 90))
    for x in (-1, 1):                                                  # aletas que contienen la tierra
        m.prism_xz("piedra", [(x * 2.9, 0.0), (x * 5.75, 0.0), (x * 5.75, 0.8), (x * 4.7, 2.45), (x * 3.0, 3.4), (x * 2.9, 3.28)], y0 + 0.02, y0 + 0.48)
    # galería: muros y bóveda de sillería, cerrada al fondo
    b0, b1, R, e = y0 + 0.5, y0 + 6.9, 1.5, 0.3
    for x in (-1, 1):
        m.box("sillar", x * R, b0, 0.0, x * (R + e), b1, 1.2)
    n = 10
    for k in range(n):
        a, b = math.pi * k / n, math.pi * (k + 1) / n
        m.prism_xz("sillar", [(q * math.cos(w), 1.2 + q * 0.95 * math.sin(w)) for q, w in ((R, a), (R + e, a), (R + e, b), (R, b))], b0, b1)
    m.prism_xz("sillar", [(R + e, 0.0)] + [((R + e) * math.cos(math.pi * k / n), 1.2 + (R + e) * 0.95 * math.sin(math.pi * k / n)) for k in range(n + 1)] + [(-R - e, 0.0)], b1, b1 + 0.3)
    # cerro: malla de alturas que pasa siempre por encima de la galería (nunca la corta por dentro)
    xs = [-5.6, -5.1, -4.4, -3.6, -2.7, -1.8, -0.9, 0.0, 0.9, 1.8, 2.7, 3.6, 4.4, 5.1, 5.6]
    ys = [b0 + d for d in (0.0, 1.0, 2.0, 3.2, 4.6, 6.0, 7.2, 8.4, 9.4, 10.2, 10.8)]

    def punto(x, y, bajo=0.0):
        """Vértice del cerro; los que caen fuera de la planta se llevan a su borde, para que el pie no quede en sierra."""
        v = max(0.0, y - b0 - 1.5) / 9.3
        ro = (x / 5.6) ** 2 + v ** 2
        if ro >= 1.0:
            e_ = 1 / math.sqrt(ro)
            return x * e_, (b0 + 1.5 + v * 9.3 * e_) if v > 0 else y, -0.02 - bajo * 0.2
        return x, y, max(0.02, 3.85 * math.sqrt(1 - ro) * (1 + 0.035 * math.sin(2.1 * x + 1.3 * y)) - bajo) - (0.04 if bajo else 0.0)

    def dentro(x, y):
        return (x / 5.6) ** 2 + (max(0.0, y - b0 - 1.5) / 9.3) ** 2 < 1.0
    # Cáscara cerrada de 15 cm: una superficie abierta no tiene un «fuera» claro y en el juego desaparecía.
    lados = {}
    for x0, x1 in zip(xs, xs[1:]):
        for ya, yb in zip(ys, ys[1:]):
            q = [(x0, ya), (x1, ya), (x1, yb), (x0, yb)]
            if not any(dentro(*k) for k in q):
                continue
            for tri in ((0, 1, 2), (0, 2, 3)):
                m.poly("tierra", [punto(*q[k]) for k in tri])
                m.poly("tierra", [punto(*q[k], 0.15) for k in tri[::-1]])
            for k in range(4):
                e_ = (q[k], q[(k + 1) % 4])
                if lados.pop(e_[::-1], None) is None:
                    lados[e_] = 1
    for p, q in lados:
        m.poly("tierra", [punto(*p, 0.15), punto(*q, 0.15), punto(*q), punto(*p)])
    chimenea(c, 0.0, b1 - 1.6, 2.75, 4.7, 0.6)                          # zarcera de ventilación
    for k in range(3):
        tonel(i, -0.98 if k % 2 else 0.98, -2.0 + 1.35 * k, 0.45, 1.1, 0)
    tonel(i, -0.5, 1.75, 0.5, 1.0)
    barril(i, 1.1, 1.95, SUELO, 0.28, 0.8)
    s.box("suelo", -R, b0, -0.02, R, b1, SUELO)
    return {"Obra": m, "Remates": c, "Interior": i, "Suelo": s}


def cuartel_rural():
    """Casa cuartel de dos plantas, 14 × 9 m, con zaguán, cuerpo de guardia, calabozo y dormitorio arriba."""
    W, D, Z1, Z2 = 14.0, 9.0, 3.4, 6.6
    m, c, i, s = Geo(), Geo(), Geo(), Geo()
    r = lambda x: H(x, 1.1, 1.1, 1.4, "reja")
    v = lambda x: H(x, 1.0, Z1 + 0.9, 1.5)
    cuerpo(m, W, D, Z1, [r(1.2), r(3.6), H(6.1, 1.8, 0, 2.9, "porton", arco=True), r(9.3), r(11.7)], [r(1.2), H(6.3, 1.4, 0, 2.3, "puerta"), r(11.7)],
           [r(3.5)], [r(3.5)])
    cuerpo(m, W, D, Z2 - Z1, [v(1.25), v(3.65), H(6.4, 1.2, Z1 + 0.03, 2.3, "cerrada"), v(9.35), v(11.75)], [v(1.25), v(6.5), v(11.75)],
           [v(3.6)], [v(3.6)], z=Z1)
    esquinas(m, W, D, Z2)
    for y, a in ((-D / 2, 0), (D / 2, 180)):                            # imposta corrida entre plantas
        q = Geo()
        q.box("piedra", 0.1, -0.09, Z1 - 0.12, W - 0.1, 0.0, Z1 + 0.02)
        m.add(q, place(-W / 2 if a == 0 else W / 2, y, 0, a))
    b = Geo()                                                          # balcón principal
    b.box("piedra", -1.3, -0.95, Z1 - 0.16, 1.3, 0.0, Z1 + 0.03)
    for x in (-1.1, 0.96):
        b.prism_yz("piedra", [(-0.7, Z1 - 0.16), (0.0, Z1 - 0.16), (0.0, Z1 - 0.6)], x, x + 0.14)
    for k in range(21):
        x = -1.27 + 2.54 * k / 20
        b.box("hierro", x - 0.012, -0.92, Z1 + 0.03, x + 0.012, -0.896, Z1 + 1.0)
    for x in (-1.27, 1.27):
        for k in range(1, 6):
            b.box("hierro", x - 0.012, -0.9 + 0.15 * k, Z1 + 0.03, x + 0.012, -0.876 + 0.15 * k, Z1 + 1.0)
        b.box("hierro", x - 0.025, -0.93, Z1 + 1.0, x + 0.025, 0.0, Z1 + 1.04)
    b.box("hierro", -1.29, -0.93, Z1 + 1.0, 1.29, -0.88, Z1 + 1.045)
    cil(b, "madera", 0.0, -0.9, Z1 + 0.5, Z1 + 3.2, 0.03, n=8)          # asta desnuda
    m.add(b, place(0, -D / 2))
    zr = tejado(c, W, D, Z2, 23)
    chimenea(c, -4.5, 1.2, Z2 + 1.0, zr + 1.2)
    solado(s, W, D)
    # tabiques de planta baja a los lados del zaguán
    hall = 1.7
    for x, t0 in ((-hall - 0.15, 0), (hall, 0)):
        muro(i, place(x, D / 2 - T, 0, -90), D - 2 * T, Z1 - 0.26, [H(5.4, 1.2, 0, 2.2, "nada", cerco=None)], "cal", 0.15, 0, None) if x > 0 else \
            muro(i, place(x, D / 2 - T, 0, -90), D - 2 * T, Z1 - 0.26, [H(2.2, 1.2, 0, 2.2, "nada", cerco=None), H(5.4, 1.2, 0, 2.2, "nada", cerco=None)], "cal", 0.15, 0, None)
    # calabozo: reja de barrotes al fondo a la derecha
    for k in range(27):
        x = hall + 0.1 + k * 0.18
        if 3.0 < x < 4.15:
            continue
        i.box("hierro", x, 0.6, SUELO, x + 0.03, 0.63, Z1 - 0.26)
    for z in (0.3, 2.25):
        i.box("hierro", hall, 0.59, z, 3.02, 0.64, z + 0.05)
        i.box("hierro", 4.14, 0.59, z, W / 2 - T, 0.64, z + 0.05)
    i.box("hierro", 2.98, 0.585, 2.25, 4.18, 0.645, 2.31)
    banco(i, 5.4, 3.6, 2.0, 0.5)
    mesa(i, 4.2, -2.3, 1.5, 0.8)
    banco(i, 4.2, -1.6, 1.3)
    for k in range(6):                                                 # armero
        i.box("madera", 6.3, -1.4 + 0.22 * k, 0.12, 6.36, -1.34 + 0.22 * k, 1.3)
    i.box("madera", 6.25, -1.6, SUELO, 6.6, 0.0, 0.12)
    i.box("madera", 6.36, -1.6, 0.9, 6.6, 0.0, 1.0)
    mesa(i, -4.6, -2.0, 2.2, 0.9)
    for y in (-2.75, -1.25):
        banco(i, -4.6, y, 2.0)
    # escalera: sube por el fondo izquierdo hacia -X hasta el forjado
    ys = D / 2 - T - 1.2
    p = Geo()
    alt, x_ini, pel = Z1, -hall - 0.15, 15
    # quince peldaños a lo largo del muro del fondo y meseta en la esquina
    hu = 0.29
    for k in range(pel):
        xa = x_ini - 0.02 - k * hu
        p.box("piedra", xa - hu, ys, 0.0, xa, D / 2 - T, alt * (k + 1) / (pel + 1))
    i.add(p, Matrix.Identity(4))
    # forjado con hueco de escalera
    hx0, hx1, hy = x_ini - 0.02 - pel * hu, x_ini, ys - 0.05
    f0, f1 = Z1 - 0.12, Z1
    X0, X1, Y0, Y1 = -W / 2 + T, W / 2 - T, -D / 2 + T, D / 2 - T
    for a, b_, d, e in ((X0, Y0, X1, hy), (hx1, hy, X1, Y1), (X0, hy, hx0, Y1)):
        if d - a > 0.02:
            i.box("madera", a, b_, f0, d, e, f1)
    k = X0 + 0.35
    while k < X1:
        tope = hy if hx0 - 0.1 < k < hx1 + 0.1 else Y1
        i.box("madera", k - 0.07, Y0, f0 - 0.14, k + 0.07, tope, f0)
        k += 0.8
    for q in range(12):                                                # barandilla del hueco
        x = hx1 - 0.05 - q * (hx1 - hx0 - 0.1) / 11
        i.box("madera", x - 0.025, hy - 0.05, f1, x + 0.025, hy, f1 + 0.95)
    i.box("madera", hx0, hy - 0.06, f1 + 0.95, hx1, hy + 0.01, f1 + 1.02)
    # camas y taquillas
    for k in range(5):
        q = Geo()
        q.box("madera", -0.42, -0.95, 0.3, 0.42, 0.95, 0.38)
        for sx in (-0.4, 0.36):
            for sy in (-0.95, 0.91):
                q.box("hierro", sx, sy, 0.0, sx + 0.04, sy + 0.04, 0.85 if sy > 0 else 0.5)
        q.box("saco", -0.4, -0.93, 0.38, 0.4, 0.9, 0.52)
        i.add(q, place(-5.4 + 2.5 * k + (0.6 if k > 1 else 0), -2.95, f1, 180))
    for x in (2.6, 3.5, 4.4):
        i.box("madera", x, D / 2 - T - 0.45, f1, x + 0.8, D / 2 - T - 0.01, f1 + 1.8)
        i.box("oscuro", x + 0.39, D / 2 - T - 0.46, f1 + 0.1, x + 0.41, D / 2 - T - 0.45, f1 + 1.7)
    return {"Muros": m, "Cubierta": c, "Interior": i, "Suelo": s}


def masada_torre():
    """Masada fortificada: casa de 9 × 8 m, torre de 4,6 × 4,6 m con aspilleras y corral tapiado delante."""
    W, D, Z = 9.0, 8.0, 5.6
    m, c, i, s = Geo(), Geo(), Geo(), Geo()
    v = lambda x: H(x, 0.9, 3.6, 1.1)
    cuerpo(m, W, D, Z, [H(1.0, 1.0, 1.1, 1.1, "reja"), H(3.6, 1.8, 0, 2.7, "porton", arco=True), v(1.05), v(4.05), v(6.8), H(6.7, 1.0, 1.1, 1.1, "reja")],
           [H(3.8, 1.4, 0, 2.3, "puerta"), v(1.0), v(6.6)], [v(3.2)], [H(4.9, 1.3, 0, 2.2, "nada", cerco=None)])
    zr = tejado(c, W, D, Z, 23)
    chimenea(c, -2.4, 0.9, Z + 0.9, zr + 1.0)
    # torre adosada al lado derecho, a ras del fondo
    A, cx, cy, ZT = 4.6, W / 2 + 2.3, D / 2 - 2.3, 9.2
    asp = lambda x, z: H(x, 0.22, z, 0.8, "tronera", cerco=None)
    cuerpo(m, A, A, ZT, [asp(1.1, 3.9), asp(3.2, 3.9), asp(2.2, 7.3), H(1.7, 1.2, 0.0, 2.2, "puerta")], [asp(1.2, 1.2), asp(3.1, 1.2), asp(2.2, 7.3)],
           [H(0.7, 1.3, 0, 2.2, "nada", cerco=None), asp(1.8, 7.3)], [asp(1.8, 1.2), asp(1.8, 4.1), asp(1.8, 7.3)], "piedra", 0.5, cx=cx, cy=cy, zoc=None)
    esquinas(m, A, A, ZT, cx, cy)
    zt = tejado(c, A, A, ZT, 24, mat="piedra", t=0.5, cx=cx, cy=cy, ov=0.45)
    # planta alta de la torre con trampilla y escala
    x0, x1, y0, y1 = cx - 1.8, cx + 1.8, cy - 1.8, cy + 1.8
    for zf in (3.1, 6.3):
        i.box("madera", x0, y0, zf - 0.1, x1 - 1.0, y1, zf)
        i.box("madera", x1 - 1.0, y0, zf - 0.1, x1, y1 - 1.0, zf)
        for k in range(4):
            i.box("madera", x0 + 0.2 + 0.75 * k - 0.07, y0, zf - 0.26, x0 + 0.2 + 0.75 * k + 0.07, y1, zf - 0.1)
        for sx in (0.2, 0.7):
            i.box("madera", x1 - sx - 0.03, y1 - 0.14, zf - (3.07 if zf < 4 else 3.2), x1 - sx + 0.03, y1 - 0.08, zf + 0.9)
        for k in range(11):
            i.box("madera", x1 - 0.7, y1 - 0.13, zf - 2.85 + 0.28 * k, x1 - 0.2, y1 - 0.09, zf - 2.81 + 0.28 * k)
    # forjado y ajuar de la casa
    X0, X1, Y0, Y1 = -W / 2 + T, W / 2 - T, -D / 2 + T, D / 2 - T
    an_, pel, hu, z1 = 1.1, 14, 0.29, 3.0
    for k in range(pel):
        i.box("piedra", X0, Y1 - 0.3 - (k + 1) * hu, 0.0, X0 + an_, Y1 - 0.3 - k * hu, z1 * (k + 1) / (pel + 1))
    fin = Y1 - 0.3 - pel * hu
    i.box("madera", X0 + an_ + 0.05, Y0, z1 - 0.12, X1, Y1, z1)
    i.box("madera", X0, Y0, z1 - 0.12, X0 + an_ + 0.05, fin, z1)
    q = Y0 + 0.4
    while q < Y1:
        i.box("madera", (X0 + an_ + 0.05) if q > fin else X0, q - 0.07, z1 - 0.26, X1, q + 0.07, z1 - 0.12)
        q += 0.85
    for k in range(10):
        y = fin + 0.05 + k * (Y1 - fin - 0.1) / 9
        i.box("madera", X0 + an_ + 0.05, y - 0.025, z1, X0 + an_ + 0.1, y + 0.025, z1 + 0.95)
    i.box("madera", X0 + an_ + 0.04, fin, z1 + 0.95, X0 + an_ + 0.11, Y1, z1 + 1.02)
    mesa(i, 1.6, -1.6, 1.8, 0.8)
    for y in (-2.3, -0.9):
        banco(i, 1.6, y, 1.6)
    barril(i, 3.6, 3.1, SUELO)
    barril(i, 2.85, 3.2, SUELO)
    solado(s, W, D)
    solado(s, A, A, 0.5, cx, cy)
    s.box("suelo", W / 2 - T, 1.75, -0.02, W / 2 + 0.5, 3.1, SUELO - 0.002)
    # corral delantero con portón
    CX0, CX1, CY = -W / 2, W / 2 + A, -D / 2 - 7.0
    yt = cy - A / 2
    tapia(m, CX0, CY + 0.4, CX0 + 0.4, -D / 2)
    tapia(m, CX1 - 0.4, CY + 0.4, CX1, yt)
    tapia(m, CX0, CY, -1.5, CY + 0.4)
    tapia(m, 1.5, CY, CX1, CY + 0.4)
    for x in (-1.75, 1.75):
        m.box("sillar", x - 0.3, CY - 0.08, 0.0, x + 0.3, CY + 0.48, 2.35)
        m.box("piedra", x - 0.38, CY - 0.16, 2.35, x + 0.38, CY + 0.56, 2.5)
    for sx in (-1, 1):
        i.box("madera", sx * 1.45 - 0.04, CY + 0.42, 0.08, sx * 1.45 + 0.04, CY + 1.8, 1.9)
    m.box("piedra", 6.4, CY + 1.0, 0.0, 8.4, CY + 1.9, 0.55)            # abrevadero
    m.box("agua", 6.55, CY + 1.15, 0.5, 8.25, CY + 1.75, 0.565)
    s.box("tierra", CX0 + 0.4, CY + 0.4, -0.05, CX1 - 0.4, -D / 2, 0.0)
    s.box("tierra", W / 2, -D / 2, -0.05, CX1 - 0.4, yt, 0.0)
    return {"Muros": m, "Cubierta": c, "Interior": i, "Suelo": s}


def transformador():
    """Caseta de transformador eléctrico de los años treinta: torre de 3 × 3 m y 7 m con aisladores."""
    W, D, Z = 3.0, 3.0, 6.6
    m, c, i, s = Geo(), Geo(), Geo(), Geo()
    cuerpo(m, W, D, Z, [H(0.85, 1.3, 0, 2.3, "puerta"), H(1.0, 1.0, 4.6, 0.9, "tronera", cerco="piedra")], [H(1.0, 1.0, 4.6, 0.9, "ventana")],
           [H(0.7, 0.8, 3.0, 0.5, "reja")], [H(0.7, 0.8, 3.0, 0.5, "reja")], t=0.3)
    for z in (2.75, 6.2):
        for x0, y0, x1, y1 in ((-1.57, -1.57, 1.57, -1.5), (-1.57, 1.5, 1.57, 1.57), (-1.57, -1.5, -1.5, 1.5), (1.5, -1.5, 1.57, 1.5)):
            m.box("piedra", x0, y0, z, x1, y1, z + 0.16)
    tejado(c, W, D, Z, 26, t=0.3, ov=0.35, gov=0.25)
    # palomillas con aisladores en la fachada
    for z in (5.75,):
        i.box("hierro", -1.2, -1.95, z, 1.2, -1.87, z + 0.07)
        for x in (-0.9, 0.84):
            i.box("hierro", x, -1.9, z, x + 0.06, -1.45, z + 0.06)
        for x in (-1.0, 0.0, 1.0):
            cil(i, "hierro", x, -1.91, z + 0.07, z + 0.16, 0.015, n=6)
            torno(i, "ceramica", x, -1.91, [(0.05, z + 0.15), (0.075, z + 0.2), (0.05, z + 0.24), (0.07, z + 0.29), (0.03, z + 0.36)], 8)
    i.box("hierro", -0.55, 0.1, SUELO, 0.55, 0.95, 1.3)                # cuba del transformador
    for k in range(7):
        i.box("hierro", -0.5 + 0.155 * k, 0.03, 0.2, -0.44 + 0.155 * k, 0.1, 1.15)
    for x in (-0.3, 0.0, 0.3):
        torno(i, "ceramica", x, 0.5, [(0.07, 1.3), (0.05, 1.4), (0.07, 1.46), (0.03, 1.62)], 8)
        cil(i, "hierro", x, 0.5, 1.6, 4.9, 0.012, n=5)
    i.box("madera", -1.2, 0.44, 4.88, 1.2, 0.56, 4.98)
    solado(s, W, D, 0.3)
    return {"Muros": m, "Cubierta": c, "Aparatos": i, "Suelo": s}


def paridera():
    """Paridera de ganado: cobertizo de 12 × 5 m abierto al sur y corral de piedra de 12 × 8 m."""
    W, D = 12.0, 5.0
    m, c, i, s = Geo(), Geo(), Geo(), Geo()
    zf, zb = 3.1, 2.1
    muro(m, place(W / 2, D / 2, 0, 180), W, zb, [H(2.0, 0.3, 1.2, 0.35, "tronera", cerco=None), H(9.7, 0.3, 1.2, 0.35, "tronera", cerco=None)], "piedra", 0.5, 0, None)
    for a in (-W / 2, W / 2 - 0.5):
        m.box("piedra", a, -D / 2, 0.0, a + 0.5, D / 2 - 0.5, zb)
    cubierta_agua(c, W, D, zf, zb, ov=0.45, gov=0.2, mat="piedra", t=0.5)
    for k in range(1, 5):
        x = -W / 2 + W * k / 5
        c.box("piedra", x - 0.22, -D / 2 + 0.03, 0.0, x + 0.22, -D / 2 + 0.47, 0.45)
        c.box("madera", x - 0.1, -D / 2 + 0.15, 0.45, x + 0.1, -D / 2 + 0.35, zf - 0.33)
        c.box("madera", x - 0.1, -0.1, 0.0, x + 0.1, 0.1, zf - 0.86)
    c.box("madera", -W / 2 + 0.4, -D / 2 + 0.14, zf - 0.33, W / 2 - 0.4, -D / 2 + 0.36, zf - 0.13)
    c.box("madera", -W / 2 + 0.4, -0.11, zf - 0.86, W / 2 - 0.4, 0.11, zf - 0.6)
    yc = -D / 2 - 8.0
    tapia(m, -W / 2, yc + 0.5, -W / 2 + 0.5, -D / 2, 1.5, 0.5)
    tapia(m, W / 2 - 0.5, yc + 0.5, W / 2, -D / 2, 1.5, 0.5)
    tapia(m, -W / 2, yc, 1.8, yc + 0.5, 1.5, 0.5)
    tapia(m, 4.2, yc, W / 2, yc + 0.5, 1.5, 0.5)
    q = Geo()                                                          # cancela abierta
    for z in (0.25, 0.6, 0.95, 1.25):
        q.box("madera", 0.0, -0.02, z, 2.2, 0.02, z + 0.1)
    for x in (0.0, 2.1):
        q.box("madera", x, -0.05, 0.08, x + 0.1, 0.05, 1.45)
    i.add(q, place(1.84, yc + 0.54, 0, 80))
    for x in (-3.6, 0.0, 3.6):                                         # pesebres con heno
        i.box("madera", x - 1.1, 1.2, 0.35, x + 1.1, 1.9, 0.43)
        for y in (1.2, 1.84):
            i.box("madera", x - 1.1, y, 0.43, x + 1.1, y + 0.06, 0.75)
        for e in (-1.1, 1.04):
            i.box("madera", x + e, 1.26, 0.43, x + e + 0.06, 1.84, 0.75)
            for y in (1.25, 1.78):
                i.box("madera", x + e * 0.95, y, 0.0, x + e * 0.95 + 0.07, y + 0.07, 0.35)
        i.box("paja", x - 1.02, 1.27, 0.43, x + 1.02, 1.83, 0.68)
    torno(i, "paja", -4.6, 0.3, [(0.75, 0.0), (0.7, 0.5), (0.45, 1.0), (0.12, 1.3)], 10)
    i.box("piedra", -4.8, yc + 2.0, 0.0, -4.0, yc + 4.6, 0.5)           # abrevadero del corral
    i.box("agua", -4.65, yc + 2.15, 0.45, -4.15, yc + 4.45, 0.515)
    s.box("tierra", -W / 2 + 0.5, yc + 0.5, -0.05, W / 2 - 0.5, D / 2 - 0.5, 0.0)
    return {"Muros": m, "Cubierta": c, "Interior": i, "Suelo": s}


def fortin_hormigon():
    """Fortín de hormigón, 7 × 6 m, con troneras apaisadas a tres frentes y entrada trasera protegida en recodo."""
    W, D, Z, t = 7.0, 6.0, 2.4, 0.7
    m, c, i, s = Geo(), Geo(), Geo(), Geo()
    tr = lambda x, w=1.2: H(x, w, 1.25, 0.35, "tronera", cerco=None)
    cuerpo(m, W, D, Z, [tr(1.2), tr(4.6)], [H(0.9, 1.3, 0, 2.1, "nada", cerco=None)], [tr(1.7)], [tr(1.7)], "hormigon", t, zoc=None)
    # derrames escalonados y viseras de las troneras
    for x in (-1.7, 1.7):
        m.box("hormigon", x - 0.85, -D / 2 - 0.22, 1.64, x + 0.85, -D / 2, 1.78)
        m.box("hormigon", x - 0.85, -D / 2 - 0.16, 1.05, x + 0.85, -D / 2, 1.2)
    for sx in (-1, 1):
        a, b = (sx * W / 2, sx * (W / 2 + 0.22))
        m.box("hormigon", a, -0.85, 1.64, b, 0.85, 1.78)
    c.box("hormigon", -W / 2 - 0.3, -D / 2 - 0.3, Z, W / 2 + 0.3, D / 2 + 0.3, Z + 0.35)
    a, b = [(-3.3, -2.8), (3.3, -2.8), (3.3, 2.8), (-3.3, 2.8)], [(-2.3, -1.8), (2.3, -1.8), (2.3, 1.8), (-2.3, 1.8)]
    lo, hi = [(*q, Z + 0.35) for q in a], [(*q, Z + 0.7) for q in b]
    c.poly("tierra", lo[::-1])
    c.poly("tierra", hi)
    for k in range(4):
        j = (k + 1) % 4
        c.poly("tierra", [lo[k], lo[j], hi[j], hi[k]])
    cil(c, "hierro", 1.6, 0.8, Z + 0.4, Z + 1.15, 0.08, n=8)            # respiradero
    cil(c, "hierro", 1.6, 0.8, Z + 1.15, Z + 1.22, 0.15, n=8)
    # muro en recodo que cubre la entrada (queda en x = 1,3..2,6 por el fondo)
    m.box("hormigon", 0.9, D / 2 + 1.4, 0.0, 3.5, D / 2 + 1.9, 2.1)
    m.box("hormigon", 3.0, D / 2, 0.0, 3.5, D / 2 + 1.4, 2.1)
    # repisas de tiro interiores y banco
    yf = -D / 2 + t
    i.box("hormigon", -W / 2 + t, yf, 0.95, W / 2 - t, yf + 0.35, 1.08)
    for x in (-2.7, 0.0, 2.55):
        i.box("hormigon", x, yf, SUELO, x + 0.15, yf + 0.3, 0.95)
    for k in range(3):                                                 # cajas de munición
        i.box("madera", -2.6 + 0.62 * k, 1.7, SUELO, -2.05 + 0.62 * k, 2.1, 0.33)
    i.box("madera", -2.3, 1.7, 0.33, -1.75, 2.1, 0.63)
    # sacos terreros a los lados del frente
    for sx in (-1, 1):
        for f in range(3):
            for k in range(3 - f):
                x = sx * (W / 2 + 0.32 + 0.6 * k + 0.3 * f)
                z = 0.26 * f
                i.prism_xz("saco", [(x - 0.31, z + 0.07), (x - 0.22, z), (x + 0.22, z), (x + 0.31, z + 0.07), (x + 0.31, z + 0.2), (x + 0.22, z + 0.27), (x - 0.22, z + 0.27), (x - 0.31, z + 0.2)], -D / 2 - 0.1, -D / 2 + 0.35)
    s.box("hormigon", -W / 2 + t, -D / 2 + t, -0.05, W / 2 - t, D / 2 - t, SUELO)
    s.box("hormigon", 0.9, D / 2, -0.05, 3.0, D / 2 + 1.4, SUELO)
    return {"Muros": m, "Cubierta": c, "Interior": i, "Suelo": s}


EDIFICIOS = [escuela_rural, ermita, horno_pan, herreria, lavadero, palomar, bodega_excavada, cuartel_rural, masada_torre,
             transformador, paridera, fortin_hormigon]


def guardar(fn):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    sc.unit_settings.system = "METRIC"
    nom = fn.__name__
    col = bpy.data.collections.new("".join(p.capitalize() for p in nom.split("_")))
    sc.collection.children.link(col)
    objs = [ca.to_object("%s_%s" % (col.name, k), g, col) for k, g in fn().items() if g.polys]
    n = despegar(objs)
    doble_cara(objs)
    ruta = os.path.join(OUT, nom + ".blend")
    os.makedirs(OUT, exist_ok=True)
    sc.render.filepath = "//"
    datos = {sc, col} | set(objs) | {o.data for o in objs} | set(bpy.data.materials) | {i for i in bpy.data.images if i.source == "FILE"}
    if os.path.exists(ruta):
        os.remove(ruta)
    bpy.data.libraries.write(ruta, datos, path_remap="RELATIVE_ALL", compress=False)
    with open(ruta, "rb") as f:
        assert os.path.expanduser("~").encode("utf-8") not in f.read(), "el .blend guarda la carpeta del usuario"
    print("EDIFICIO", nom, "triángulos", ca.triangles(objs), "retranqueadas", n)


if __name__ == "__main__":
    pedidos = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    for fn in EDIFICIOS:
        if not pedidos or fn.__name__ in pedidos:
            guardar(fn)
