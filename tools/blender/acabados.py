# -*- coding: utf-8 -*-
"""Frente 1936 · Acabados de los modelos: texturas, vetas, sillería y tejas con relieve.

Regenerar las texturas:  blender -b --factory-startup -P tools/blender/acabados.py
Uso desde los exportadores:  acabar(objetos, clave)

Las texturas se guardan en game/Assets/Resources/Acabados. La mampostería, la sillería, la caliza, la tierra, el
hormigón, el balasto y la paja se calculan aquí, sin imágenes ajenas; la cal, la madera, la teja y el empedrado son
correcciones de las fotos CC0 de Poly Haven que ya usa el proyecto. Todas se repiten sin costura.
"""
import bmesh
import bpy
import math
import os
import sys
import zlib
from collections import defaultdict
from mathutils import Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from reparar_modelos import despegar, doble_cara  # noqa: E402

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
RES = os.path.join(ROOT, "game", "Assets", "Resources")
DIR = os.path.join(RES, "Acabados")

# Encalado de cada edificio: un pueblo no tiene todas las casas del mismo color.
CAL = {
    "Casas__casa_baja_corral": "cal_ocre", "Casas__casa_esquina": "cal_rosada", "Casas__pajar_aragones": "cal_tierra",
    "Casas__casa_escalonada": "cal_ocre", "Casas__casa_labranza_L": "cal_ocre", "Casas__casa_pasadizo": "cal_rosada",
    "Casas__casa_galeria_madera": "cal_rosada", "Plaza_Era_Huerta__taberna": "cal_rosada",
    "Plaza_Era_Huerta__granero": "cal_tierra", "Interiores_Paisaje__taller_carpinteria": "cal_ocre",
    "Calles_Molino_Ruinas__kit_ruinas_tapiales": "cal_tierra", "Estacion_Socorro__estacion_rural": "cal_ocre",
    "Edificios_Rurales__palomar": "cal_ocre", "Edificios_Rurales__masada_torre": "cal_tierra",
    "Edificios_Rurales__horno_pan": "cal_rosada", "Edificios_Rurales__cuartel_rural": "cal_ocre",
}
# material -> (textura, metros que cubre una repetición si hay que proyectarla; None = conserva sus UV)
TEX = {"cal": ("cal_blanca", None), "piedra": ("mamposteria", None), "caliza": ("caliza", 1.5), "silleria": ("silleria", 2.4),
       "teja": ("teja", None), "madera": ("madera", None), "traviesa": ("madera", None), "suelo": ("empedrado", None),
       "tierra": ("tierra", 3.0), "hormigon": ("hormigon", 2.4), "balasto": ("balasto", 1.2), "paja": ("paja", 1.0)}
TABLAS = 12                                                             # tablas por repetición de la madera (2 m)
JUNTAS = [x / 1024 * 4.0 for x in (60, 155, 250, 345, 440, 535, 628, 722, 812, 903, 995)]     # canales de la foto de teja (4 m)


# ==== Texturas ==================================================================================================
def _texturas():
    import numpy as np
    N = 1024
    rng = np.random.default_rng(1936)
    yy, xx = np.mgrid[0:N, 0:N].astype(np.float32) / N

    def ruido(beta, sx=1.0, sy=1.0):
        """Ruido 1/f periódico (media 0, desviación 1); sx y sy lo estiran."""
        f = np.fft.fft2(rng.standard_normal((N, N)))
        k = np.fft.fftfreq(N) * N
        r = np.sqrt((k[None, :] * sx) ** 2 + (k[:, None] * sy) ** 2)
        r[0, 0] = 1
        f = f / r ** beta
        f[0, 0] = 0
        n = np.real(np.fft.ifft2(f))
        return (n / n.std()).astype(np.float32)

    def leer(ruta):
        im = bpy.data.images.load(os.path.join(RES, ruta))
        a = np.empty(im.size[0] * im.size[1] * 4, np.float32)
        im.pixels.foreach_get(a)
        return a.reshape(im.size[1], im.size[0], 4)[:, :, :3]

    def guardar(nombre, a):
        im = bpy.data.images.new(nombre, N, N)
        b = np.ones((N, N, 4), np.float32)
        b[:, :, :3] = np.clip(a, 0, 1)
        im.pixels.foreach_set(b.ravel())
        im.filepath_raw = os.path.join(DIR, nombre + ".jpg")
        im.file_format = "JPEG"
        im.save(quality=88)
        print("TEXTURA", nombre, [round(float(x), 2) for x in np.clip(a, 0, 1).mean((0, 1))])

    def luz(h, fuerza):
        """Sombreado suave del relieve, con la luz arriba a la izquierda (y crece hacia arriba)."""
        gx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * 0.5
        gy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * 0.5
        return np.clip(1 + fuerza * (gx * 0.6 - gy), 0.55, 1.35)[:, :, None]

    def paso(a, b, x):
        t = np.clip((x - a) / (b - a), 0, 1)
        return t * t * (3 - 2 * t)

    def fabrica(sitios, p, torcer):
        """Piedras de tamaño propio (x, y, ancho, alto): devuelve cuál toca a cada píxel y lo lejos que está la junta."""
        ax, ay = xx + torcer * ruido(1.6), yy + torcer * ruido(1.6)
        d1 = np.full((N, N), 9e9, np.float32)
        d2 = d1.copy()
        quien = np.zeros((N, N), np.int32)
        for i, (x, y, w, h) in enumerate(sitios):
            dx = np.abs((ax - x + 0.5) % 1 - 0.5) / w
            dy = np.abs((ay - y + 0.5) % 1 - 0.5) / h
            d = (dx ** p + dy ** p) ** (1 / p)
            cerca = d < d1
            d2 = np.where(cerca, d1, np.minimum(d2, d))
            quien[cerca] = i
            d1 = np.where(cerca, d, d1)
        return quien, d2 - d1

    def hiladas(altos, por_hilada, holgura):
        """Sitios en hiladas de alto y despiece irregulares."""
        altos = np.array(altos) / sum(altos)
        y, s = 0.0, []
        for alto in altos:
            n = int(rng.integers(por_hilada[0], por_hilada[1] + 1))
            w = rng.uniform(1 - holgura, 1 + holgura, n)
            w /= w.sum()
            x = rng.uniform()
            for q in w:
                s.append(((x + q / 2) % 1, y + alto / 2, q / 2, alto / 2))
                x += q
            y += alto
        return s

    def pintar(sitios, quien, edge, tonos, var, mortero, j0, j1, grano, relieve):
        tonos = np.array(tonos, np.float32)
        c = tonos[rng.integers(0, len(tonos), len(sitios))] * (1 + rng.normal(0, var, (len(sitios), 1)))
        n1, n2 = ruido(1.1), ruido(1.8)
        piedra = c[quien] * (1 + grano * n1 + 0.05 * n2)[:, :, None]
        m = np.array(mortero, np.float32) * (1 + 0.05 * ruido(0.7) + 0.05 * n2)[:, :, None]
        k = paso(j0, j1, edge)
        h = paso(j0, j1 * 2.6, edge) * relieve + 0.45 * n1
        return (m * (1 - k[:, :, None]) + piedra * k[:, :, None]) * luz(h, 0.13)

    # mampostería: 2,5 m por repetición, piedra caliza y arenisca de tamaños mezclados
    s = hiladas(rng.uniform(0.75, 1.3, 11), (6, 9), 0.4)
    q, e = fabrica(s, 3.2, 0.0045)
    guardar("mamposteria", pintar(s, q, e, [(.68, .60, .48), (.63, .56, .46), (.72, .63, .49), (.60, .55, .47), (.67, .57, .44)],
                                  0.05, (.76, .69, .57), 0.05, 0.19, 0.055, 9))
    # sillería: 2,4 m, seis hiladas de 40 cm
    s = hiladas([1] * 6, (3, 4), 0.18)
    q, e = fabrica(s, 14, 0.0008)
    guardar("silleria", pintar(s, q, e, [(.74, .67, .55), (.70, .63, .52), (.77, .69, .56)], 0.035, (.62, .55, .45), 0.012, 0.04, 0.035, 5))
    n1, n2, n3 = ruido(1.0), ruido(1.9), ruido(0.4)
    guardar("caliza", np.array((.73, .66, .54), np.float32) * (1 + 0.045 * n1 + 0.045 * n2 + 0.02 * n3)[:, :, None] * luz(n1, 0.08))

    # encalados: la foto de enfoscado con las piedras vistas suavizadas para que no se note la repetición
    f = leer("Belchite/PolyHavenPlaster.jpg")
    rel = f / f.mean((0, 1))
    manchas = (1 + 0.03 * ruido(1.9))[:, :, None]
    for nombre, tono, k in (("cal_blanca", (.90, .87, .80), .30), ("cal_ocre", (.85, .74, .55), .34),
                            ("cal_rosada", (.83, .68, .56), .34), ("cal_tierra", (.74, .62, .47), .50)):
        guardar(nombre, np.array(tono, np.float32) * (1 + k * (rel - 1)) * manchas)

    # madera: las tablas de la foto, recortadas y puestas a un ancho regular, con juntas finas en vez de franjas negras
    f = leer("PolyHavenTimber.jpg")
    izq = [55, 139, 223, 309, 396, 481, 567, 652, 738, 824, 909, 137]
    out = np.zeros((N, N, 3), np.float32)
    for x in range(N):
        t = (x + 0.5) / N * TABLAS
        i = int(t)
        a = t - i
        u = izq[i] + 2 + a * 63
        u0 = int(u)
        col = f[:, u0] * (1 - (u - u0)) + f[:, u0 + 1] * (u - u0)
        col = np.roll(col, 97 * i, 0)                                    # nudos a distinta altura en cada tabla
        borde = min(a, 1 - a) * N / TABLAS
        out[:, x] = col * (0.30 if borde < 1.2 else 0.72 if borde < 2.6 else 1.0) * (0.90 + 0.2 * ((i * 7) % 5) / 4)
    gris = out.mean(2, keepdims=True)
    out = (gris + (out - gris) * 0.62) * np.array((1.16, 1.18, 1.24), np.float32) * (1 + 0.05 * ruido(1.2, 8, 0.4))[:, :, None]
    guardar("madera", out)

    f = leer("Vega/roof_09_diff_1k.jpg")
    gris = f.mean(2, keepdims=True)
    guardar("teja", (gris + (f - gris) * 1.35) * np.array((1.30, 1.16, 1.06), np.float32))
    guardar("empedrado", leer("Belchite/PolyHavenCobbles.jpg") * np.array((1.28, 1.22, 1.12), np.float32))

    n1, n2, n3 = ruido(1.0), ruido(1.7), ruido(0.5)
    china = np.clip(ruido(0.75) - 1.7, 0, 1)
    guardar("tierra", np.array((.66, .55, .40), np.float32) * (1 + 0.05 * n1 + 0.07 * n2 + 0.03 * n3 + 0.22 * china)[:, :, None] * luz(n1, 0.10))
    tabla = np.floor(yy * 12)
    junta = np.abs((yy * 12) % 1 - 0.5) > 0.485
    tono = rng.normal(0, 0.022, 12)[tabla.astype(int) % 12]
    poros = np.clip(ruido(0.5) - 2.3, 0, 1)
    guardar("hormigon", np.array((.66, .64, .59), np.float32) * (1 + tono + 0.03 * ruido(1.2, 0.4, 5) + 0.04 * ruido(1.8) - 0.10 * junta - 0.35 * poros)[:, :, None])
    s = hiladas([1] * 17, (15, 18), 0.5)
    s = [(x, y + rng.normal(0, .012), w * rng.uniform(.8, 1.3), h * rng.uniform(.8, 1.3)) for x, y, w, h in s]
    q, e = fabrica(s, 2.0, 0.004)
    guardar("balasto", pintar(s, q, e, [(.60, .57, .52), (.52, .50, .47), (.66, .61, .54), (.48, .45, .41)], 0.09, (.30, .28, .25), 0.03, 0.22, 0.05, 9))
    hebra = ruido(1.0, 14, 0.6)
    guardar("paja", np.array((.82, .69, .40), np.float32) * (1 + 0.09 * ruido(0.6, 14, 0.6) + 0.03 * hebra)[:, :, None])


# ==== Geometría =================================================================================================
def _imagen(nombre):
    return bpy.data.images.load(os.path.join(DIR, nombre + ".jpg"), check_existing=True)


def _base(m):
    return m.name.split(".")[0] if m else ""


def _vestir(m, clave):
    """Pone al material su textura."""
    tex = TEX[_base(m)][0]
    if tex == "cal_blanca":
        tex = CAL.get(clave, tex)
    m.use_nodes = True
    nt = m.node_tree
    b = next((n for n in nt.nodes if n.type == "BSDF_PRINCIPLED"), None)
    if b is None:
        return
    t = next((n for n in nt.nodes if n.type == "TEX_IMAGE"), None) or nt.nodes.new("ShaderNodeTexImage")
    t.image = _imagen(tex)
    nt.nodes.active = t
    nt.links.new(t.outputs["Color"], b.inputs["Base Color"])


def _ejes(n):
    """Ejes de un plano: horizontal y pendiente arriba."""
    a = Vector((0, 0, 1)).cross(n)
    a = a.normalized() if a.length > 1e-3 else Vector((1, 0, 0))
    return a, n.cross(a)


def _regiones(caras, M, N3):
    """Grupos de caras coplanares que se tocan (aunque no compartan vértices): [(caras, normal)]."""
    planos = defaultdict(list)
    for f in caras:
        n = (N3 @ f.normal).normalized()
        d = n.dot(M @ f.verts[0].co)
        planos[(round(n.x, 2), round(n.y, 2), round(n.z, 2), round(d / 0.004))].append((f, n))
    res = []
    for L in planos.values():
        a, b = _ejes(L[0][1])
        caja = []
        for f, _ in L:
            p = [M @ v.co for v in f.verts]
            x, y = [q.dot(a) for q in p], [q.dot(b) for q in p]
            caja.append((min(x), max(x), min(y), max(y)))
        padre = list(range(len(L)))

        def raiz(i):
            while padre[i] != i:
                padre[i] = padre[padre[i]]
                i = padre[i]
            return i
        orden = sorted(range(len(L)), key=lambda i: caja[i][0])
        for k, i in enumerate(orden):
            for j in orden[k + 1:]:
                if caja[j][0] > caja[i][1] + 0.012:
                    break
                if caja[j][2] < caja[i][3] + 0.012 and caja[i][2] < caja[j][3] + 0.012:
                    padre[raiz(j)] = raiz(i)
        g = defaultdict(list)
        for i in range(len(L)):
            g[raiz(i)].append(i)
        for ids in g.values():
            res.append(([L[i][0] for i in ids], L[0][1],
                        max(caja[i][1] for i in ids) - min(caja[i][0] for i in ids),
                        max(caja[i][3] for i in ids) - min(caja[i][2] for i in ids)))
    return res


def _ranura(me, nombre):
    for i, m in enumerate(me.materials):
        if _base(m) == nombre:
            return i
    m = bpy.data.materials.get(nombre) or bpy.data.materials.new(nombre)
    me.materials.append(m)
    return len(me.materials) - 1


def _proyectar(f, uv, M, n, metros, giro=None):
    """UV a escala real sobre el plano de la cara; en las verticales, v es la altura."""
    if abs(n.z) > 0.7:
        a, b = (Vector((1, 0, 0)), Vector((0, 1, 0))) if giro is None else giro
    else:
        a, b = _ejes(n)
    for l in f.loops:
        p = M @ l.vert.co
        l[uv].uv = (p.dot(a) / metros, p.dot(b) / metros)


def _isla_cara(f):
    """Caras vecinas del mismo plano y material, por aristas."""
    vistas, pila = {f}, [f]
    while pila:
        g = pila.pop()
        for e in g.edges:
            for h in e.link_faces:
                if h not in vistas and h.material_index == f.material_index and h.normal.dot(f.normal) > 0.9995:
                    vistas.add(h)
                    pila.append(h)
    return vistas


def _vetas(caras, uv, M, N3):
    """La veta sigue el largo de cada pieza y las piezas estrechas salen de una sola tabla."""
    hechas = set()
    for f in caras:
        if f in hechas:
            continue
        isla = _isla_cara(f)
        hechas |= isla
        n = (N3 @ f.normal).normalized()
        P = [M @ v.co for g in isla for v in g.verts]
        mejor = None
        for g in isla:
            for e in g.edges:
                d = M @ e.verts[1].co - M @ e.verts[0].co
                if d.length < 1e-5 or all(h in isla for h in e.link_faces) and len(e.link_faces) > 1:
                    continue
                d.normalize()
                w = n.cross(d)
                x, y = [p.dot(d) for p in P], [p.dot(w) for p in P]
                L, S = max(x) - min(x), max(y) - min(y)
                if mejor is None or L * S < mejor[0] - 1e-6:
                    mejor = (L * S, L, S, d, w, min(x), min(y))
        if mejor is None:
            continue
        _, L, S, d, w, x0, y0 = mejor
        if S > L:
            L, S, d, w, x0, y0 = S, L, w, d, y0, x0
        if S > 1.3:
            if abs(n.z) < 0.7:
                continue                                                 # portones y tabiques: tabla vertical, como estaban
        azar = zlib.crc32(("%.2f %.2f %.2f" % tuple(P[0])).encode())
        tabla = 1.0 / TABLAS
        ancho = 2.0 * tabla
        for g in isla:
            for l in g.loops:
                p = M @ l.vert.co
                s, t = p.dot(w) - y0, p.dot(d) - x0
                if S < 0.30:
                    k = min(1.0, 0.86 * ancho / max(S, 1e-4))            # cabe en una tabla sin tocar las juntas
                    u = (azar % TABLAS + 0.07) * tabla + s * k / 2.0
                else:
                    c = max(1, round(S / ancho))                         # un número entero de tablas
                    u = (azar % TABLAS) * tabla + s / S * c * tabla
                l[uv].uv = (u, t / 2.0 + (azar >> 8) % 97 / 97)


def _casco(pts):
    pts = sorted(set((round(x, 5), round(y, 5)) for x, y in pts))
    if len(pts) < 3:
        return pts

    def media(q):
        r = []
        for p in q:
            while len(r) > 1 and (r[-1][0] - r[-2][0]) * (p[1] - r[-2][1]) - (r[-1][1] - r[-2][1]) * (p[0] - r[-2][0]) <= 1e-9:
                r.pop()
            r.append(p)
        return r[:-1]
    return media(pts) + media(pts[::-1])


def _area(p):
    return abs(sum(p[i][0] * p[(i + 1) % len(p)][1] - p[(i + 1) % len(p)][0] * p[i][1] for i in range(len(p)))) / 2


def _tejas(bm, caras, uv, M, N3, alto=0.075):
    """Cobijas curvas sobre cada faldón, alineadas con la foto: un arco por canal, cerrado en el alero y en los bordes."""
    Mi = M.inverted()
    for grupo, n, _, _ in _regiones(caras, M, N3):
        if not 0.45 < n.z < 0.996:
            continue
        a, b = _ejes(n)
        d = n.dot(M @ grupo[0].verts[0].co)
        polis = [[((M @ v.co).dot(a), (M @ v.co).dot(b)) for v in f.verts] for f in grupo]
        casco = _casco([p for q in polis for p in q])
        total = sum(_area(q) for q in polis)
        ma = grupo[0].material_index
        for f in grupo:
            for l in f.loops:
                p = M @ l.vert.co
                l[uv].uv = (p.dot(a) / 4, p.dot(b) / 4)
        if len(casco) > 2 and abs(_area(casco) - total) < 0.01 * total:
            polis = [casco]
        for q in polis:
            q = _casco(q)
            if len(q) < 3 or _area(q) < 0.8:
                continue
            x0, x1 = min(p[0] for p in q), max(p[0] for p in q)
            if x1 - x0 < 0.7 or max(p[1] for p in q) - min(p[1] for p in q) < 0.6:
                continue

            def cuerda(x):
                ys = []
                for i in range(len(q)):
                    (ax, ay), (bx, by) = q[i], q[(i + 1) % len(q)]
                    if min(ax, bx) - 1e-6 <= x <= max(ax, bx) + 1e-6:
                        if abs(bx - ax) < 1e-6:
                            ys += [ay, by]
                        else:
                            ys.append(ay + (by - ay) * (x - ax) / (bx - ax))
                return min(ys), max(ys)
            juntas = []
            k = math.floor(x0 / 4) - 1
            while k * 4 < x1 + 4:
                juntas += [k * 4 + j for j in JUNTAS]
                k += 1
            cortes = {x0, x1} | {p[0] for p in q}
            perfil = {}

            def altura(x):
                for i in range(len(juntas) - 1):
                    if juntas[i] <= x <= juntas[i + 1]:
                        t = (x - juntas[i]) / (juntas[i + 1] - juntas[i])
                        return 0.014 + alto * max(0.0, math.sin(math.pi * t)) ** 0.75
                return 0.014
            for i in range(len(juntas) - 1):
                w = juntas[i + 1] - juntas[i]
                cortes |= {x for x in (juntas[i], juntas[i] + 0.17 * w, juntas[i] + 0.5 * w, juntas[i] + 0.83 * w) if x0 < x < x1}
            xs = []
            for x in sorted(cortes):
                if not xs or x - xs[-1] > 0.004:
                    xs.append(x)
            xs[-1] = x1
            fila = []
            for x in xs:
                y0, y1 = cuerda(x)
                h = altura(x)
                fila.append([bm.verts.new(Mi @ (a * x + b * y + n * (d + z))) for y, z in ((y0, h), (y1, h), (y0, 0.0), (y1, 0.0))] + [x, y0, y1, h])

            def cara(vs, co):
                if len({tuple(round(c, 5) for c in v.co) for v in vs}) < 3:
                    return
                f = bm.faces.new(vs)
                f.material_index = ma
                for l, (u, v) in zip(f.loops, co):
                    l[uv].uv = (u / 4, v / 4)
            for p, r in zip(fila, fila[1:]):
                cara([p[0], r[0], r[1], p[1]], [(p[4], p[5]), (r[4], r[5]), (r[4], r[6]), (p[4], p[6])])
                cara([p[2], r[2], r[0], p[0]], [(p[4], p[5]), (r[4], r[5]), (r[4], r[5] + r[7]), (p[4], p[5] + p[7])])        # alero
                cara([r[3], p[3], p[1], r[1]], [(r[4], r[6]), (p[4], p[6]), (p[4], p[6] + p[7]), (r[4], r[6] + r[7])])        # cumbrera
            p, r = fila[0], fila[-1]
            if p[6] - p[5] > 0.01:
                cara([p[3], p[2], p[0], p[1]], [(p[4], p[6]), (p[4], p[5]), (p[4] + .02, p[5]), (p[4] + .02, p[6])])
            if r[6] - r[5] > 0.01:
                cara([r[2], r[3], r[1], r[0]], [(r[4], r[5]), (r[4], r[6]), (r[4] - .02, r[6]), (r[4] - .02, r[5])])


# Piezas que venían con alguna cara mirando hacia dentro: en el juego se veían huecas.
DEL_REVES = ("Marquesina_Postes", "Vagon_Techo", "Valla_Esquina", "Iglesia_Campana", "Botella_Incendiaria", "Herramienta_Hacha")


def _enderezar(me):
    bm = bmesh.new()
    bm.from_mesh(me)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(me)
    bm.free()


# Suelos cuyo canto quedaba a ras de la fachada: se meten un centímetro.
CANTOS = {"Ayuntamiento_Soportales_Suelo": (1, -6.0, 0.012), "Galeria_Patio_Suelo": (1, 10.0, -0.012)}


def _cantos(o, M):
    for nombre, (eje, donde, cuanto) in CANTOS.items():
        if o.name.startswith(nombre):
            d = Vector((0, 0, 0))
            d[eje] = cuanto
            for v in o.data.vertices:
                if abs((M @ v.co)[eje] - donde) < 0.009:
                    v.co += M.to_3x3().inverted() @ d


def _ala_labranza(o, M):
    """Los muros del ala acababan a nivel: por el patio dejaban un hueco bajo el tejado y por el este lo atravesaban.
    Su coronación pasa a seguir la pendiente del faldón."""
    partes = {"Ala_Fachada_Calle": 2.95, "Ala_Muro_Este": 2.95, "Ala_Fachada_Patio": 2.95, "Ala_Esquinales": 9.0}
    tope = next((z for n, z in partes.items() if o.name.startswith(n)), None)
    if tope is None:
        return
    Mi = M.inverted()
    muro = {i for f in o.data.polygons if _base(o.data.materials[f.material_index]) == "cal" for i in f.vertices}
    for v in o.data.vertices:
        p = M @ v.co
        techo = 3.775 - 0.15 * (p.x - 0.5) + 0.004
        if p.z > techo or v.index in muro and p.z > tope:
            v.co = Mi @ Vector((p.x, p.y, techo))
    o.data.update()
    N3 = M.to_3x3().inverted().transposed()
    bm = bmesh.new()
    bm.from_mesh(o.data)
    bm.normal_update()
    uv = bm.loops.layers.uv.active
    for f in bm.faces:
        if _base(o.data.materials[f.material_index]) == "cal" and f.calc_area() > 1e-6:
            _proyectar(f, uv, M, (N3 @ f.normal).normalized(), 2.0)
    bm.to_mesh(o.data)
    bm.free()


def _materiales(me, M, N3):
    bm = bmesh.new()
    bm.from_mesh(me)
    uv = bm.loops.layers.uv.active or bm.loops.layers.uv.new("UVMap")
    por = defaultdict(list)
    for f in bm.faces:
        if f.calc_area() > 1e-9 and f.material_index < len(me.materials):
            por[_base(me.materials[f.material_index])].append(f)
    # piedra: los paños son mampostería; esquinas, cercos, pilares y repisas, caliza labrada
    for mat, limite in (("piedra", 0.55), ("sillar", 0.75)):
        if not por[mat]:
            continue
        for grupo, n, w, h in _regiones(por[mat], M, N3):
            if min(w, h) < limite:
                destino = "caliza"
            elif mat == "sillar":
                destino = "silleria"
            else:
                continue
            i = _ranura(me, destino)
            for f in grupo:
                f.material_index = i
                _proyectar(f, uv, M, n, TEX[destino][1])
    for mat in ("tierra", "hormigon", "balasto", "paja"):
        for f in por[mat]:
            _proyectar(f, uv, M, (N3 @ f.normal).normalized(), TEX[mat][1])
    # el tejado visto desde abajo es tablazón, no teja
    abajo = [f for f in por["teja"] if (N3 @ f.normal).normalized().z < -0.4 and f.calc_area() > 0.15]
    if abajo:
        i = _ranura(me, "madera")
        for f in abajo:
            f.material_index = i
            _proyectar(f, uv, M, (N3 @ f.normal).normalized(), 2.0)
    _vetas(por["madera"] + por["traviesa"], uv, M, N3)
    bm.to_mesh(me)
    bm.free()
    _limpiar(me)
    me.update()


def _relieve(me, M, N3):
    i = next((i for i, m in enumerate(me.materials) if _base(m) == "teja"), None)
    if i is None:
        return
    bm = bmesh.new()
    bm.from_mesh(me)
    uv = bm.loops.layers.uv.active
    _tejas(bm, [f for f in bm.faces if f.material_index == i and f.calc_area() > 1e-9 and (N3 @ f.normal).normalized().z > 0.45], uv, M, N3)
    bm.to_mesh(me)
    bm.free()
    me.update()


def acabar(objs, clave=""):
    """Aplica los acabados a las mallas de un modelo. Cada malla se trata una sola vez; el color de la cal, en cada llamada."""
    objs = [o for o in objs if o.type == "MESH" and len(o.data.polygons)]
    nuevas = {}
    for o in objs:
        if o.name.startswith(("Muestra_Cocina_Muros", "Muestra_Dormitorio_Muros")) and not o.data.get("acabada"):
            o.location.y -= 0.4                                          # estaban a 40 cm del suelo, del hogar y de la cama
            bpy.context.view_layer.update()
        if not o.data.get("acabada"):
            o.data["acabada"] = 1
            nuevas[o.data.name] = o
    ejes = {n: (o.matrix_world.copy(), o.matrix_world.to_3x3().inverted().transposed()) for n, o in nuevas.items()}
    for n, o in nuevas.items():
        _cantos(o, ejes[n][0])
        if clave == "Casas__casa_labranza_L":
            _ala_labranza(o, ejes[n][0])
        if any(k in o.name for k in DEL_REVES):
            _enderezar(o.data)
            doble_cara([o], abiertas=0.0)
        if any(_base(m) in TEX or _base(m) == "sillar" for m in o.data.materials):
            _materiales(o.data, *ejes[n])
    con_huesos = any(o.vertex_groups for o in objs)
    if nuevas and not con_huesos and not clave.endswith("fortificacion_comunicaciones"):     # alambrada: miles de hilos
        menudo = clave.startswith("Utileria_Equipo") and not clave.endswith(("utileria_aragonesa", "en_banco"))
        if menudo:
            despegar([o for o in objs if any(_base(m) in TEX for m in o.data.materials)], paso=0.0012, amin=2e-6, mismas=True)
        else:
            for paso in (0.006, 0.0043):                                 # el segundo paso deshace los empates del primero
                despegar(objs, paso=paso, mismas=True)
            despegar(objs, vueltas=1, mismas=True)                       # y lo que quede comparte textura: no puede parpadear
    for n in nuevas:
        _relieve(bpy.data.meshes[n], *ejes[n])
    for m in {m for o in objs for m in o.data.materials if m}:
        if _base(m) in TEX:
            _vestir(m, clave)


def _limpiar(me):
    """Quita las ranuras de material que se han quedado sin caras."""
    usados = {p.material_index for p in me.polygons}
    for i in reversed(range(len(me.materials))):
        if i not in usados and len(me.materials) > 1:
            me.materials.pop(index=i)


def separar(objs):
    """Un objeto por material, con el nombre <pieza>_<material>: así los reconoce el juego en partida."""
    raiz, coleccion, M = objs[0].name.rsplit("_", 1)[0], objs[0].users_collection[0], objs[0].matrix_world.copy()
    mallas = {}
    for o in objs:
        for i, m in enumerate(o.data.materials):
            t = bmesh.new()
            t.from_mesh(o.data)
            bmesh.ops.delete(t, geom=[f for f in t.faces if f.material_index != i], context="FACES")
            for f in t.faces:
                f.material_index = 0
            parte = bpy.data.meshes.new("parte")
            t.to_mesh(parte)
            t.free()
            if _base(m) not in mallas:
                mallas[_base(m)] = (m, bmesh.new())
            mallas[_base(m)][1].from_mesh(parte)
            bpy.data.meshes.remove(parte)
    for o in objs:
        bpy.data.objects.remove(o)
    res = []
    for nombre in sorted(mallas):
        m, bm = mallas[nombre]
        me = bpy.data.meshes.new(raiz + "_" + nombre)
        me.materials.append(m)
        me["acabada"] = 1
        bm.to_mesh(me)
        bm.free()
        o = bpy.data.objects.new(me.name, me)
        o.matrix_world = M
        coleccion.objects.link(o)
        res.append(o)
    return res


if __name__ == "__main__":
    os.makedirs(DIR, exist_ok=True)
    _texturas()
