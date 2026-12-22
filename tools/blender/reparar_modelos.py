# -*- coding: utf-8 -*-
"""Frente 1936 · Repara defectos de montaje en los .blend y los guarda en su sitio.

blender -b --factory-startup -P tools/blender/reparar_modelos.py -- <archivo.blend> [...]

1. Chimeneas: los pies suben hasta tocar la caperuza (flotaba 10 cm).
2. Piezas sueltas: cada pieza separada menos de 9 cm del resto se arrima hasta tocar.
3. Caras coplanares visibles de distinto material (parpadean en el juego): la del material menos noble
   se retranquea unos milímetros.
4. Láminas de una sola cara: se les añade el reverso.
Se puede importar: casa_aragonesa.py usa `despegar` antes de exportar.
"""
import bpy
import bmesh
import os
import sys
from collections import defaultdict
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree
from mathutils.geometry import barycentric_transform

RANGO = {"tierra": 0, "cal": 1, "yeso": 1, "suelo": 2, "hormigon": 2, "piedra": 3, "teja": 4, "silleria": 4, "sillar": 5, "caliza": 5, "madera": 6, "hierro": 8}
# Separadas a propósito: munición, accesorios en el suelo, cinta de cartuchos, piezas de clips.
SUELTAS = ("proyectil", "Mortero", "Apoyo_Cargador", "Lanzallamas", "Botiquin_Suelo", "Vendaje_Suelo", "Caja_Municion_Suelo",
           "Repuesto", "Escopeta2_Canones", "Muelas", "Interior_Mesa", "Cocina_Mesa", "Banco_Portatil", "Interior_Hogar",
           "Cocina_Hogar", "lena", "Lenera", "Sacos", "Ametralladora_Pesada_Cinta", "Ametralladora_cinta", "Paso_Losas", "Hierbas", "Vista_")


def rango(m):
    return RANGO.get(m, 6)


def mat_name(me, i):
    m = me.materials[i] if len(me.materials) > i else None
    return m.name.split(".")[0] if m else ""


DIRS = ((1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1))
LOCAL = [False]  # en los .blend de animaciones cada pieza se mide en su propio eje, no donde la deja el fotograma


def matriz(o):
    return Matrix.Identity(4) if LOCAL[0] else o.matrix_world


class Malla:
    """Geometría en mundo de un conjunto de objetos, con el origen de cada vértice y cada cara."""

    def __init__(self, objs):
        bpy.context.view_layer.update()
        self.V, self.org, self.F, self.info = [], [], [], []
        for o in objs:
            me, M, b = o.data, matriz(o), len(self.V)
            for v in me.vertices:
                self.V.append(M @ v.co)
                self.org.append((o, v.index))
            for p in me.polygons:
                self.F.append(tuple(b + i for i in p.vertices))
                self.info.append((o, mat_name(me, p.material_index)))
        self.lado = max(max(v[i] for v in self.V) - min(v[i] for v in self.V) for i in range(3)) if self.V else 0

    def islas(self):
        par = {}
        key = {}

        def fd(x):
            while par[x] != x:
                par[x] = par[par[x]]
                x = par[x]
            return x
        vid = []
        for i, v in enumerate(self.V):
            k = (round(v.x, 4), round(v.y, 4), round(v.z, 4))
            vid.append(key.setdefault(k, i))
            par[i] = i
        for f in self.F:
            a = fd(vid[f[0]])
            for j in f[1:]:
                par[fd(vid[j])] = a
        out = defaultdict(list)
        for n, f in enumerate(self.F):
            out[fd(vid[f[0]])].append(n)
        return list(out.values())

    def mover(self, desplaz):
        """desplaz: {índice global de vértice: Vector en mundo}. Cada malla compartida se toca una sola vez."""
        hecho = set()
        dueno = {}
        for i, d in desplaz.items():
            o, vi = self.org[i]
            if dueno.setdefault(o.data.name, o.name) != o.name or (o.data.name, vi) in hecho:
                continue
            hecho.add((o.data.name, vi))
            o.data.vertices[vi].co += matriz(o).to_3x3().inverted() @ d
        for n in dueno:
            bpy.data.meshes[n].update()
        return len(hecho)


def chimeneas(objs):
    n = 0
    m = Malla(objs)
    mov = {}
    for isla in m.islas():
        if m.info[isla[0]][1] != "piedra":
            continue
        vs = {i for f in isla for i in m.F[f]}
        d = sorted(max(m.V[i][a] for i in vs) - min(m.V[i][a] for i in vs) for a in range(3))
        if abs(d[0] - 0.08) > 0.004 or abs(d[1] - 0.35) > 0.004 or abs(d[2] - 0.6) > 0.004:
            continue
        top = max(m.V[i].z for i in vs)
        mov.update({i: Vector((0, 0, 0.12)) for i in vs if m.V[i].z > top - 0.01})
        n += 1
    m.mover(mov)
    return n


def con_aristas(m, fs):
    """Vértices y puntos intermedios de las aristas: en cruces de listones lo más cercano no es un vértice."""
    out, visto = [], set()
    for f in fs:
        v = m.F[f]
        for a, b in zip(v, v[1:] + v[:1]):
            k = (min(a, b), max(a, b))
            if k in visto:
                continue
            visto.add(k)
            n = min(80, int((m.V[b] - m.V[a]).length / 0.03) + 1)
            out += [m.V[a].lerp(m.V[b], t / n) for t in range(n)]
    return out


def arrimar(objs, lim=0.09, vueltas=4):
    """Traslada cada grupo de islas suelto hasta el punto más cercano del resto."""
    total = 0
    for _ in range(vueltas):
        m = Malla(objs)
        if not m.V:
            break
        grande = m.lado > 3
        tol = 0.004 if not grande else 0.012
        zmin = min(v.z for v in m.V)
        isl = m.islas()
        cajas, arb = [], [None] * len(isl)
        for fs in isl:
            p = [m.V[i] for f in fs for i in m.F[f]]
            cajas.append([(min(q[a] for q in p) - tol, max(q[a] for q in p) + tol) for a in range(3)])

        def arbol(i):
            if arb[i] is None:
                arb[i] = BVHTree.FromPolygons(m.V, [m.F[f] for f in isl[i]])
            return arb[i]
        corr = {}

        def movido(i, d):
            k = (i, d)
            if k not in corr:
                ids = sorted({v for f in isl[i] for v in m.F[f]})
                pos = {v: n for n, v in enumerate(ids)}
                w = Vector(d) * tol
                corr[k] = BVHTree.FromPolygons([m.V[v] + w for v in ids], [tuple(pos[v] for v in m.F[f]) for f in isl[i]])
            return corr[k]
        g = list(range(len(isl)))

        def gf(x):
            while g[x] != x:
                g[x] = g[g[x]]
                x = g[x]
            return x

        def toca(i, j):
            if arbol(i).overlap(arbol(j)):
                return True
            # Contacto cara a cara (listón cruzado sobre otro): se ve desplazando una pieza la tolerancia.
            for d in DIRS:
                if movido(i, d).overlap(arbol(j)):
                    return True
            for a, b in ((i, j), (j, i)):
                for q in {v for f in isl[a] for v in m.F[f]}:
                    if arbol(b).find_nearest(m.V[q], tol)[0] is not None:
                        return True
                q = m.V[m.F[isl[a][0]][0]]
                if all(cajas[b][c][0] <= q[c] <= cajas[b][c][1] for c in range(3)):
                    c, s, d = 0, q.copy(), Vector((.123, .456, .881)).normalized()
                    while c < 50:
                        h = arbol(b).ray_cast(s, d)
                        if h[0] is None:
                            break
                        c += 1
                        s = h[0] + d * 1e-4
                    if c % 2:
                        return True
            return False
        orden = sorted(range(len(isl)), key=lambda i: cajas[i][0][0])
        for x, i in enumerate(orden):
            for j in orden[x + 1:]:
                if cajas[j][0][0] > cajas[i][0][1]:
                    break
                if gf(i) == gf(j) or any(cajas[j][a][0] > cajas[i][a][1] or cajas[i][a][0] > cajas[j][a][1] for a in (1, 2)):
                    continue
                if toca(i, j):
                    g[gf(i)] = gf(j)
        gr = defaultdict(list)
        for i in range(len(isl)):
            gr[gf(i)].append(i)
        grupos = sorted(gr.values(), key=lambda L: -sum(len(isl[i]) for i in L))
        mov = {}
        for L in grupos[1:]:
            fs = [f for i in L for f in isl[i]]
            if any(s in m.info[f][0].name for f in fs for s in SUELTAS):
                continue
            if grande and min(cajas[i][2][0] for i in L) < zmin + 0.12:
                continue
            dentro = set(L)
            resto = [m.F[f] for i in range(len(isl)) if i not in dentro for f in isl[i]]
            T = BVHTree.FromPolygons(m.V, resto)
            S = BVHTree.FromPolygons(m.V, [m.F[f] for f in fs])
            vs = {i for f in fs for i in m.F[f]}
            mejor = None
            caj = [(min(m.V[i][a] for i in vs) - lim, max(m.V[i][a] for i in vs) + lim) for a in range(3)]
            for q in con_aristas(m, fs):
                h = T.find_nearest(q, lim)
                if h[0] is not None and (mejor is None or h[3] < mejor[0]):
                    mejor = (h[3], h[0] - q)
            cerca = [f for i in range(len(isl)) if i not in dentro and all(cajas[i][a][0] < caj[a][1] and cajas[i][a][1] > caj[a][0] for a in range(3))
                     for f in isl[i]]
            for q in con_aristas(m, cerca):
                h = S.find_nearest(q, lim)
                if h[0] is not None and (mejor is None or h[3] < mejor[0]):
                    mejor = (h[3], q - h[0])
            if mejor is None or mejor[0] < tol:
                continue
            d = mejor[1] + mejor[1].normalized() * 0.002
            print("  ARRIMA %.1f cm %s" % (mejor[0] * 100, m.info[fs[0]][0].name))
            mov.update({i: d for i in vs})
            total += 1
        if not mov:
            break
        m.mover(mov)
    return total


def separar_materiales(objs):
    for me in {o.data for o in objs}:
        if len(me.materials) < 2:
            continue
        bm = bmesh.new()
        bm.from_mesh(me)
        for i in range(len(me.materials)):
            fs = [f for f in bm.faces if f.material_index == i]
            if fs and len(fs) < len(bm.faces):
                bmesh.ops.split(bm, geom=fs)
        bm.to_mesh(me)
        bm.free()


def area_comun(P, Q):
    """Área de la intersección de dos polígonos convexos en 2D."""
    def orienta(p):
        a = sum(p[i][0] * p[(i + 1) % len(p)][1] - p[(i + 1) % len(p)][0] * p[i][1] for i in range(len(p)))
        return p if a > 0 else p[::-1]
    P, Q = orienta(P), orienta(Q)
    out = P
    for i in range(len(Q)):
        a, b = Q[i], Q[(i + 1) % len(Q)]
        inp, out = out, []

        def s(p):
            return (b[0] - a[0]) * (p[1] - a[1]) - (b[1] - a[1]) * (p[0] - a[0])
        for j in range(len(inp)):
            p, q = inp[j], inp[(j + 1) % len(inp)]
            sp, sq = s(p), s(q)
            if sp >= 0:
                out.append(p)
            if (sp > 0 > sq) or (sp < 0 < sq):
                t = sp / (sp - sq)
                out.append((p[0] + (q[0] - p[0]) * t, p[1] + (q[1] - p[1]) * t))
        if len(out) < 3:
            return 0.0, None
    a = abs(sum(out[i][0] * out[(i + 1) % len(out)][1] - out[(i + 1) % len(out)][0] * out[i][1] for i in range(len(out)))) / 2
    return a, (sum(p[0] for p in out) / len(out), sum(p[1] for p in out) / len(out))


def uv_en(m, tri, uvs, t, p):
    """UV que le toca al punto p sobre el triángulo t."""
    a, b, c = (m.V[i] for i in tri[t])
    return barycentric_transform(p, a, b, c, *(Vector((q[0], q[1], 0)) for q in uvs[t]))


def despegar(objs, paso=0.006, vueltas=10, amin=8e-4, mismas=False):
    """
    Retranquea la cara perdedora de cada solape coplanar visible entre materiales distintos. Con mismas=True, también
    entre piezas del mismo material cuya textura no coincide en ese punto (dos tablas cruzadas, por ejemplo).
    """
    objs = [o for o in objs if o.type == "MESH" and len(o.data.polygons)]
    if not objs:
        return 0
    separar_materiales(objs)
    total = 0
    for vuelta in range(vueltas):
        m = Malla(objs)
        zmin = min(v.z for v in m.V)
        tri, due, uvs = [], [], []
        caras = [(o.data.uv_layers.active, p.loop_start) for o in objs for p in o.data.polygons]
        for n, f in enumerate(m.F):
            uv, l0 = caras[n]
            for k in range(1, len(f) - 1):
                tri.append((f[0], f[k], f[k + 1]))
                due.append(n)
                uvs.append([tuple(uv.data[l0 + i].uv) for i in (0, k, k + 1)] if uv and mismas else None)
        nor = []
        por_n = defaultdict(list)
        for t, (a, b, c) in enumerate(tri):
            c_ = (m.V[b] - m.V[a]).cross(m.V[c] - m.V[a])
            if c_.length < (2e-4 if paso > .003 else 1e-6):
                nor.append(None)
                continue
            c_.normalize()
            nor.append(c_)
            por_n[tuple(round(x, 2) + 0. for x in c_)].append((c_.dot(m.V[a]), t))
        T = BVHTree.FromPolygons(m.V, tri)
        isla_de = {}
        ext = {}
        for i, fs in enumerate(m.islas()):
            for f in fs:
                isla_de[f] = i
            ext[i] = {v for f in fs for v in m.F[f]}
        ar = defaultdict(list)
        for n, f in enumerate(m.F):
            for i in f:
                ar[i].append(n)
        pierde, calcar = {}, []
        for L in por_n.values():
            L.sort()
            n = nor[L[0][1]]
            u = n.orthogonal().normalized()
            w = n.cross(u)
            P = [[(m.V[i].dot(u), m.V[i].dot(w)) for i in tri[t]] for _, t in L]
            C = [(min(p[0] for p in q), max(p[0] for p in q), min(p[1] for p in q), max(p[1] for p in q)) for q in P]
            for i in range(len(L)):
                for j in range(i + 1, len(L)):
                    if L[j][0] - L[i][0] > 0.4 * paso:
                        break
                    fa, fb = due[L[i][1]], due[L[j][1]]
                    igual = m.info[fa][1] == m.info[fb][1]
                    if fa == fb or igual and (not mismas or uvs[L[i][1]] is None):
                        continue
                    a, b = C[i], C[j]
                    if min(a[1], b[1]) - max(a[0], b[0]) < paso / 6 or min(a[3], b[3]) - max(a[2], b[2]) < paso / 6:
                        continue
                    s, c = area_comun(P[i], P[j])
                    if s < amin:
                        continue
                    p = u * c[0] + w * c[1] + n * L[j][0]
                    h = T.ray_cast(p + n * paso / 2, n, .25 if paso > .003 else .012)
                    if h[0] is not None and h[1].dot(n) > 0:
                        continue
                    if n.z < -.9 and (p.z < zmin + .03 or p.z < .02):
                        continue
                    if igual:
                        d = uv_en(m, tri, uvs, L[i][1], p) - uv_en(m, tri, uvs, L[j][1], p)
                        if max(abs(x - round(x)) for x in d[:2]) < 0.01:
                            continue
                    ka = (rango(m.info[fa][1]), m.info[fa][1], m.info[fa][0].name, isla_de[fa], fa)
                    kb = (rango(m.info[fb][1]), m.info[fb][1], m.info[fb][0].name, isla_de[fb], fb)
                    pf, gf_ = (fa, fb) if ka < kb else (fb, fa)
                    if igual and vuelta == vueltas - 1:                  # empate que no se deshace: misma textura en las dos
                        ta, tb = L[i][1], L[j][1]
                        calcar.append((pf, tb if pf == fa else ta))
                        continue

                    def grosor(f):
                        q = [m.V[v].dot(n) for v in ext[isla_de[f]]]
                        return max(q) - min(q)
                    if grosor(pf) > 4 * paso:
                        pierde.setdefault((pf, 0), n)
                    else:
                        pierde.setdefault((gf_, 1), n)
        for f, t in calcar:
            uv, l0 = caras[f]
            for k, v in enumerate(m.F[f]):
                uv.data[l0 + k].uv = uv_en(m, tri, uvs, t, m.V[v])[:2]
        if not pierde:
            break
        mov, dado = {}, defaultdict(list)
        for (f, fuera), n in pierde.items():
            cola, visto = [f], {f}
            d0 = m.V[m.F[f][0]].dot(n)
            while cola:
                x = cola.pop()
                for v in m.F[x]:
                    if not any(abs(q.dot(n)) > .5 for q in dado[v]):
                        dado[v].append(n)
                        mov[v] = mov.get(v, Vector()) + n * (paso if fuera else -paso)
                    for y in ar[v]:
                        if y not in visto and all(abs(m.V[k].dot(n) - d0) < paso / 6 for k in m.F[y]):
                            visto.add(y)
                            cola.append(y)
        total += len(pierde)
        m.mover(mov)
    return total


def caja(o, mat, a, b):
    """Añade una caja (en mundo) a la malla de o, con UV por caja como el resto."""
    me = o.data
    bm = bmesh.new()
    bm.from_mesh(me)
    inv = matriz(o).inverted()
    vs = [bm.verts.new(inv @ Vector((x, y, z))) for z in (a[2], b[2]) for x, y in ((a[0], a[1]), (b[0], a[1]), (b[0], b[1]), (a[0], b[1]))]
    uv = bm.loops.layers.uv.active
    idx = next(i for i in range(len(me.materials)) if mat_name(me, i) == mat)
    for f in ((3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)):
        c = bm.faces.new([vs[i] for i in f])
        c.material_index = idx
        c.normal_update()
        if uv:
            e = max(range(3), key=lambda k: abs(c.normal[k]))
            for l in c.loops:
                q = [l.vert.co[k] for k in range(3) if k != e]
                l[uv].uv = (q[0], q[1])
    bm.to_mesh(me)
    bm.free()
    me.update()


def cinta_continua(o):
    """Los cartuchos de la cinta colgaban en el aire: tira de lona entre cada dos, y hasta la caja y el arma."""
    m = Malla([o])
    seg = []
    for fs in m.islas():
        if m.info[fs[0]][1] == "lona":
            vs = {i for f in fs for i in m.F[f]}
            seg.append([(min(m.V[i][k] for i in vs), max(m.V[i][k] for i in vs)) for k in range(3)])
    if len(seg) != 14:
        return
    seg.sort(key=lambda b: b[2][0])
    s = 1 if seg[0][0][0] > 0 else -1
    pri, ult = [list(x) for x in seg[0]], [list(x) for x in seg[-1]]
    pri[2] = [pri[2][0] - 0.022, pri[2][1] - 0.022]
    x = 0.047 * s
    ult[0] = [x - 0.004, x + 0.004]
    seg = [pri] + seg + [ult]
    me = o.data
    bm = bmesh.new()
    bm.from_mesh(me)
    inv = matriz(o).inverted()
    idx = next(i for i in range(len(me.materials)) if mat_name(me, i) == "lona")
    for a, b in zip(seg, seg[1:]):
        r = []
        for q in (a, b):
            cx, z = (q[0][0] + q[0][1]) / 2, q[2][0]
            r += [bm.verts.new(inv @ Vector((cx, y, zz))) for y, zz in ((q[1][0] + .001, z + .0005), (q[1][1] - .001, z + .0005), (q[1][1] - .001, z + .003), (q[1][0] + .001, z + .003))]
        nuevas = [bm.faces.new([r[i] for i in f]) for f in ((0, 1, 2, 3), (7, 6, 5, 4), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0))]
        for f in nuevas:
            f.material_index = idx
        bmesh.ops.recalc_face_normals(bm, faces=nuevas)
    bm.to_mesh(me)
    bm.free()
    me.update()


def especiales(objs):
    hechas = set()
    for o in objs:
        if o.data.name in hechas or o.data.get("reparada"):
            continue
        n = o.name
        if n in ("Ametralladora_Pesada_Cinta", "Ametralladora_cinta"):
            cinta_continua(o)
        elif n == "Molino_Interior_Muelas":
            # La tolva y la muela volandera no tenían apoyo: castillete de cuatro pies y eje.
            for y in (-0.76, 0.68):
                for x in (1.78, 2.54):
                    caja(o, "madera", (x, y, 0.69), (x + 0.08, y + 0.08, 1.66))
            for x in (1.78, 2.54):
                caja(o, "madera", (x + 0.005, -0.80, 1.58), (x + 0.075, 0.80, 1.65))
            caja(o, "madera", (2.15, -0.05, 0.90), (2.25, 0.05, 1.50))
        elif n in ("Interior_Mesa", "Muestra_Cocina_Mesa"):
            m = Malla([o])
            x0, x1 = min(v.x for v in m.V) + 0.07, max(v.x for v in m.V) - 0.07
            y = (min(v.y for v in m.V) + max(v.y for v in m.V)) / 2
            for x in (x0, x1 - 0.06):
                caja(o, "madera", (x, y - 0.28, 0.19), (x + 0.06, y + 0.28, 0.25))
        elif n == "Puesto_Ingeniero_Banco_Portatil":
            m = Malla([o])
            m.mover({i: Vector((0, 0, 0.182)) for fs in m.islas() for i in {v for f in fs for v in m.F[f]}
                     if max(m.V[v].z for f in fs for v in m.F[f]) < 0.23 and min(m.V[v].z for f in fs for v in m.F[f]) > 0.1})
        elif n == "Paso_Nivel_Tablero":
            for x in (24.85, 26.95, 29.05):  # durmientes bajo los tablones, que solo apoyaban en los bordes
                caja(o, "madera", (x, -15.36, 0.318), (x + 0.12, -12.64, 0.405))
        elif n == "Vagon_Bastidor":
            m = Malla([o])  # la hoja larga de cada ballesta llega a sus gemelas
            mov = {}
            for fs in m.islas():
                vs = {i for f in fs for i in m.F[f]}
                a, b = min(m.V[i].x for i in vs), max(m.V[i].x for i in vs)
                if m.info[fs[0]][1] == "hierro" and abs(b - a - 1.2) < 0.01:
                    mov.update({i: Vector((0.07 if m.V[i].x > (a + b) / 2 else -0.07, 0, 0)) for i in vs})
                elif m.info[fs[0]][1] == "hierro" and 0.7 < b - a < 1.1:
                    # hojas cortas: cada una baja hasta tocar la de debajo
                    z = min(m.V[i].z for i in vs)
                    k = round((z - 0.6) / 0.035)
                    mov.update({i: Vector((0, 0, -0.005 * k)) for i in vs})
            m.mover(mov)
        elif n in ("Interior_Hogar", "Muestra_Cocina_Hogar"):
            # Discos de testa sin grosor separados de los troncos: la testa se pinta en el propio tronco.
            me = o.data
            k = next((i for i in range(len(me.materials)) if mat_name(me, i) == "lena"), None)
            if k is None:
                continue
            bm = bmesh.new()
            bm.from_mesh(me)
            bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.material_index == k], context="FACES")
            bm.faces.ensure_lookup_table()
            zs = [(f, f.calc_center_median()) for f in bm.faces]
            for f, c in zs:
                if mat_name(me, f.material_index) == "madera" and 0.36 < (o.matrix_world @ c).z < 0.55 and abs(f.normal.x) > 0.9:
                    f.material_index = k
            bm.to_mesh(me)
            bm.free()
            me.update()
        else:
            continue
        o.data["reparada"] = 1  # repetir el script no añade piezas dos veces
        print("  A MEDIDA", n)
        hechas.add(o.data.name)


def doble_cara(objs, abiertas=0.25):
    """Láminas sin grosor (hierbas, testas, esferas de reloj): el juego solo dibuja un lado, así que llevan reverso."""
    total = 0
    objs = [o for o in objs if "Paso_Nivel_Accesos" not in o.name]     # su lado abierto apoya en el tablero: no se ve
    for me in {o.data for o in objs}:
        o = next(o for o in objs if o.data == me)
        m = Malla([o])
        caras = []
        for fs in m.islas():
            e = defaultdict(int)
            for f in fs:
                v = [tuple(round(c, 4) for c in m.V[i]) for i in m.F[f]]
                for a, b in zip(v, v[1:] + v[:1]):
                    e[frozenset((a, b))] += 1
            if sum(n == 1 for n in e.values()) >= max(3, abiertas * len(e)):
                caras += fs
        if not caras:
            continue
        bm = bmesh.new()
        bm.from_mesh(me)
        bm.faces.ensure_lookup_table()
        d = bmesh.ops.duplicate(bm, geom=[bm.faces[i] for i in caras])
        bmesh.ops.reverse_faces(bm, faces=[g for g in d["geom"] if isinstance(g, bmesh.types.BMFace)])
        bm.to_mesh(me)
        bm.free()
        me.update()
        total += len(caras)
    return total


def anillo(vs):
    """Vértices ordenados y centrados, para casar dos bordes iguales con distinto origen."""
    c = sum(vs, Vector()) / len(vs)
    return c, sorted(tuple(round(x, 3) + 0. for x in v - c) for v in vs)


def pasar_islas(o1, o2, elige, d):
    """Mueve de o1 a o2 las islas que cumplen elige(material, vértices); d = o2 - o1 entre los dos ejes locales."""
    m = Malla([o1])
    caras = [f for fs in m.islas() if elige(m.info[fs[0]][1], [m.V[i] for f in fs for i in m.F[f]]) for f in fs]
    me1, me2 = o1.data, o2.data
    b1, b2 = bmesh.new(), bmesh.new()
    b1.from_mesh(me1)
    b2.from_mesh(me2)
    b1.faces.ensure_lookup_table()
    u1, u2 = b1.loops.layers.uv.active, b2.loops.layers.uv.active
    vs = {}
    for n in caras:
        f = b1.faces[n]
        for v in f.verts:
            if v not in vs:
                vs[v] = b2.verts.new(v.co + d)
        g = b2.faces.new([vs[v] for v in f.verts])
        g.smooth = f.smooth
        g.material_index = next(i for i in range(len(me2.materials)) if mat_name(me2, i) == mat_name(me1, f.material_index))
        if u1 and u2:
            for a, b in zip(f.loops, g.loops):
                b[u2].uv = a[u1].uv
    bmesh.ops.delete(b1, geom=[b1.faces[n] for n in caras], context="FACES")
    bmesh.ops.remove_doubles(b2, verts=b2.verts, dist=2e-5)
    for b, me in ((b1, me1), (b2, me2)):
        b.to_mesh(me)
        b.free()
        me.update()
    print("  PIEZAS", o1.name, "->", o2.name, len(caras), "caras, desfase", tuple(round(x, 4) for x in d))


def recortes_de_clips():
    """Lote 03: los tubos de la escopeta se habían quedado en el cuerpo (al abrirla solo giraban las bocas) y el
    cargador del arma de apoyo arrastraba una testa del cuerpo."""
    ob = bpy.data.objects
    if "Escopeta2_Canones" in ob:
        a, b = ob["Escopeta2"], ob["Escopeta2_Canones"]
        ma, mb = Malla([a]), Malla([b])
        ta = [[ma.V[i] for i in {i for f in fs for i in ma.F[f]}] for fs in ma.islas() if ma.info[fs[0]][1] == "arma_acero"]
        tb = [[mb.V[i] for i in {i for f in fs for i in mb.F[f]}] for fs in mb.islas() if mb.info[fs[0]][1] == "arma_acero"]
        tubo = max((t for t in ta if min(v.y for v in t) < -0.6), key=lambda t: sum(v.x for v in t))
        boca = max(tb, key=lambda t: sum(v.x for v in t))
        y = min(v.y for v in tubo)
        c1, r1 = anillo([v for v in tubo if v.y < y + 1e-3])
        c2, r2 = anillo(boca)
        assert len(r1) == len(r2) and max(abs(p - q) for x, z in zip(r1, r2) for p, q in zip(x, z)) < 0.003, (r1, r2)
        pasar_islas(a, b, lambda m, vs: min(v.y for v in vs) < -0.6, c2 - c1)
    if "Apoyo_Cargador" in ob:
        a, b = ob["Apoyo_Cargador"], ob["Apoyo"]
        ma = Malla([a])
        disco = next([ma.V[i] for i in {i for f in fs for i in ma.F[f]}] for fs in ma.islas() if len(fs) == 2)
        c1, r1 = anillo(disco)
        bm = bmesh.new()
        bm.from_mesh(b.data)
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=2e-5)
        libres = {v for e in bm.edges if len(e.link_faces) == 1 for v in e.verts}
        d = None
        while libres:
            cola, an = [libres.pop()], []
            while cola:
                v = cola.pop()
                an.append(v.co.copy())
                for e in v.link_edges:
                    w = e.other_vert(v)
                    if len(e.link_faces) == 1 and w in libres:
                        libres.remove(w)
                        cola.append(w)
            c2, r2 = anillo(an)
            if len(r2) == len(r1) and max(abs(p - q) for x, z in zip(r1, r2) for p, q in zip(x, z)) < 0.002:
                d = c2 - c1
        bm.free()
        if d is None:
            print("  SIN PAREJA Apoyo_Cargador")
        else:
            pasar_islas(a, b, lambda m, vs: len(set(round(v.y, 3) for v in vs)) == 1, d)


def estirar_sacos(objs):
    """Los sacos apilados dejaban aire entre capas: cada uno crece hacia abajo hasta apoyar (la altura total no cambia)."""
    for o in objs:
        if "Sacos_saco" not in o.name:
            continue
        m = Malla([o])
        mov = {}
        for fs in m.islas():
            vs = {i for f in fs for i in m.F[f]}
            z0, z1 = min(m.V[i].z for i in vs), max(m.V[i].z for i in vs)
            if z0 < 0.05:
                continue
            for i in vs:
                mov[i] = Vector((0, 0, -(0.045 if z0 < 0.5 else 0.075) * (z1 - m.V[i].z) / (z1 - z0)))
        m.mover(mov)


def reparar(path):
    bpy.ops.wm.open_mainfile(filepath=path)
    nom = os.path.basename(path)
    esq = [o for o in bpy.data.objects if o.type == "ARMATURE"]
    pos = [(a.data, a.data.pose_position) for a in esq]
    for a, _ in pos:
        a.pose_position = "REST"
    # Un conjunto por colección de primer nivel: los juegos superpuestos no se estorban.
    gr = []
    sc = [c for c in bpy.data.collections if c.name not in ("Render", "Tramo") and any(o.type == "MESH" for o in c.objects)]
    LOCAL[0] = "animaciones_soldado" in path.replace("\\", "/")
    # Edificio o arma = un solo conjunto; lo demás son catálogos de piezas independientes, una colección cada una.
    entero = nom.startswith(("casa_e", "casa_p", "casa_l", "casa_g", "casa_s")) or nom in (
        "ayuntamiento_soportales.blend", "molino_agua.blend", "iglesia_campanario.blend", "taberna.blend", "granero.blend",
        "taller_carpinteria.blend", "carabina_tigre.blend")
    entero = entero or ("armas" in path.replace("\\", "/").split("/art/")[-1] and nom not in ("armas_blancas.blend", "granadas_explosivos.blend")
                        and not any(k in path for k in ("edificios", "herramientas" + os.sep, "herramientas/herramientas", "equipo_clases", "muestra_siete")))
    if LOCAL[0]:
        recortes_de_clips()
        gr = [[o] for o in bpy.data.objects if o.type == "MESH" and o.get("atrezo_anim")]
    elif nom in ("muestra_siete_clases.blend", "soldados_bandos.blend", "uniformes_base.blend"):
        gr = [[o for o in bpy.data.objects if o.type == "MESH" and o.parent == a] for a in esq]
    elif not entero:
        gr = [[o for o in c.objects if o.type == "MESH"] for c in sc]
    else:
        gr = [[o for o in bpy.data.objects if o.type == "MESH" and o.name not in ("Suelo", "SueloRev", "Suelo_Render")
               and not any(c.name == "Render" for c in o.users_collection)]]
    res = [0, 0, 0]
    tocadas = set()
    for objs in gr:
        if not objs:
            continue
        res[0] += chimeneas(objs)
        estirar_sacos(objs)
        especiales([o for o in objs if o.data.name not in tocadas])
        tocadas |= {o.data.name for o in objs}
        res[1] += arrimar(objs)
    for objs in gr:
        if not objs:
            continue
        if Malla(objs).lado > 2.5 and not esq:
            res[2] += despegar(objs)
        else:
            # Equipo y armas: retranqueo de 1 mm. La ropa y la piel no se tocan (malla suave con pesos).
            res[2] += despegar([o for o in objs if not any(k in o.name for k in ("Prenda", "Piel", "Soldado", "Pantalon", "Botas", "Cabeza", "Brazalete", "Casco", "Gorr"))
                                and Malla([o]).lado > 0.05], paso=0.0009, vueltas=3, amin=2e-5)
    dobles = doble_cara([o for objs in gr for o in objs])
    for a, p in pos:
        a.pose_position = p
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_mainfile(filepath=path)
    print("REPARADO", nom, "ENTERO" if entero else "PIEZAS", "chimeneas/pies", res[0], "arrimadas", res[1], "caras", res[2], "dobles", dobles)


if __name__ == "__main__":
    for f in sys.argv[sys.argv.index("--") + 1:]:
        reparar(os.path.abspath(f))
