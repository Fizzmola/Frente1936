# -*- coding: utf-8 -*-
"""Lo justo de bpy, bmesh y mathutils para fabricar las armas de tools/blender sin tener Blender, y un escritor de FBX."""
import math
import struct
import sys
import types
import zlib


class Vector:
    __slots__ = ("c",)

    def __init__(self, c): self.c = tuple(float(q) for q in c)
    x = property(lambda s: s.c[0])
    y = property(lambda s: s.c[1])
    z = property(lambda s: s.c[2])
    def __iter__(self): return iter(self.c)
    def __len__(self): return len(self.c)
    def __getitem__(self, i): return self.c[i]
    def __add__(self, o): return Vector(a + b for a, b in zip(self.c, o))
    def __sub__(self, o): return Vector(a - b for a, b in zip(self.c, o))
    def __neg__(self): return Vector(-a for a in self.c)
    def __mul__(self, k): return Vector(a * k for a in self.c)
    __rmul__ = __mul__
    def __truediv__(self, k): return Vector(a / k for a in self.c)
    def dot(self, o): return sum(a * b for a, b in zip(self.c, o))
    def cross(self, o):
        a, b = self.c, tuple(o)
        return Vector((a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]))
    length = property(lambda s: math.sqrt(sum(a * a for a in s.c)))
    def normalized(self):
        k = self.length
        return self / k if k > 1e-12 else self
    def copy(self): return Vector(self.c)


class Matrix:
    def __init__(self, f): self.f = [list(q) for q in f]

    @staticmethod
    def Rotation(a, _n, eje):
        c, s = math.cos(a), math.sin(a)
        return Matrix({"X": [[1, 0, 0], [0, c, -s], [0, s, c]], "Y": [[c, 0, s], [0, 1, 0], [-s, 0, c]], "Z": [[c, -s, 0], [s, c, 0], [0, 0, 1]]}[eje])

    def __matmul__(self, o):
        if isinstance(o, Vector):
            return Vector(sum(a * b for a, b in zip(r, o)) for r in self.f)
        return Matrix([[sum(self.f[i][k] * o.f[k][j] for k in range(3)) for j in range(3)] for i in range(3)])


def orienta(verts, caras):
    """Da a todas las caras de un sólido cerrado el mismo giro, hacia fuera."""
    de = {}
    for i, c in enumerate(caras):
        for a, b in zip(c, c[1:] + c[:1]):
            de.setdefault((min(a, b), max(a, b)), []).append(i)
    hechas = [False] * len(caras)
    for s in range(len(caras)):
        if hechas[s]:
            continue
        isla, pila = [s], [s]
        hechas[s] = True
        while pila:
            i = pila.pop()
            c = caras[i]
            lados = set(zip(c, c[1:] + c[:1]))
            for a, b in list(lados):
                for j in de[(min(a, b), max(a, b))]:
                    if hechas[j]:
                        continue
                    d = caras[j]
                    if (a, b) in zip(d, d[1:] + d[:1]):
                        caras[j] = d[::-1]
                    hechas[j] = True
                    isla.append(j)
                    pila.append(j)
        vol = 0.0
        for i in isla:
            c = caras[i]
            for k in range(1, len(c) - 1):
                vol += Vector(verts[c[0]]).dot(Vector(verts[c[k]]).cross(verts[c[k + 1]]))
        if vol < 0:
            for i in isla:
                caras[i] = caras[i][::-1]
    return caras


def triangula(verts, c):
    """Recorte de orejas para una cara de muchos lados, aunque sea cóncava."""
    if len(c) == 3:
        return [c]
    n = Vector((0, 0, 0))
    for i in range(1, len(c) - 1):
        n = n + (Vector(verts[c[i]]) - Vector(verts[c[0]])).cross(Vector(verts[c[i + 1]]) - Vector(verts[c[0]]))
    eje = max(range(3), key=lambda k: abs(n[k]))
    u, w = [(1, 2), (2, 0), (0, 1)][eje]
    if n[eje] < 0:
        u, w = w, u
    p = {i: (verts[i][u], verts[i][w]) for i in c}

    def area(a, b, d): return (p[b][0] - p[a][0]) * (p[d][1] - p[a][1]) - (p[b][1] - p[a][1]) * (p[d][0] - p[a][0])
    r, q = [], list(c)
    while len(q) > 3:
        mejor, nota = None, None
        for k in range(len(q)):
            a, b, d = q[k - 1], q[k], q[(k + 1) % len(q)]
            s = area(a, b, d)
            if s <= 1e-14:
                if nota is None and abs(s) <= 1e-14:
                    mejor = mejor if mejor is not None else k
                continue
            if any(e not in (a, b, d) and p[e] not in (p[a], p[b], p[d]) and area(a, b, e) >= 0 and area(b, d, e) >= 0 and area(d, a, e) >= 0 for e in q):
                continue
            largo = (p[a][0] - p[d][0]) ** 2 + (p[a][1] - p[d][1]) ** 2
            if nota is None or largo < nota:
                mejor, nota = k, largo
        k = 0 if mejor is None else mejor
        r.append([q[k - 1], q[k], q[(k + 1) % len(q)]])
        del q[k]
    return r + [q]


class _Bm:
    """bmesh de un solo sólido."""
    def __init__(self):
        self.puntos, self.polis = [], []
        self.verts = types.SimpleNamespace(new=self._v, index_update=lambda: None)
        self.faces = types.SimpleNamespace(new=self._f)
    def _v(self, co):
        v = types.SimpleNamespace(co=Vector(co), index=len(self.puntos))
        self.puntos.append(v)
        return v
    def _f(self, vs): self.polis.append([v.index for v in vs])
    def free(self): pass


def instala():
    """Pone los módulos de mentira donde los buscan armas.py y armas_taller.py."""
    bpy = types.ModuleType("bpy")
    mu = types.ModuleType("mathutils")
    mu.Vector, mu.Matrix = Vector, Matrix
    sys.modules.update({"bpy": bpy, "mathutils": mu, "bmesh": types.ModuleType("bmesh")})


# ---- FBX binario 7.4 --------------------------------------------------------------------------------------------
class I64(int):
    pass


def _prop(p):
    if isinstance(p, bool): return b"C" + struct.pack("<?", p)
    if isinstance(p, I64): return b"L" + struct.pack("<q", p)
    if isinstance(p, int): return b"I" + struct.pack("<i", p)
    if isinstance(p, float): return b"D" + struct.pack("<d", p)
    if isinstance(p, str): p = p.encode("utf-8")
    if isinstance(p, bytes): return b"S" + struct.pack("<I", len(p)) + p
    t, datos = p
    crudo = struct.pack("<%d%s" % (len(datos), t), *datos)
    z = zlib.compress(crudo, 9)
    return t.encode() + struct.pack("<III", len(datos), 1, len(z)) + z


def _nodo(n, en):
    nombre, props, hijos = n
    pp = b"".join(_prop(p) for p in props)
    cab = 13 + len(nombre)
    cuerpo, o = b"", en + cab + len(pp)
    for h in hijos:
        b = _nodo(h, o)
        cuerpo += b
        o += len(b)
    if hijos:
        cuerpo += b"\0" * 13
        o += 13
    return struct.pack("<III", o, len(props), len(pp)) + bytes([len(nombre)]) + nombre.encode() + pp + cuerpo


def escribe_fbx(ruta, mallas, colores):
    """mallas: [(nombre, vértices, caras, material de cada cara)…], en los ejes de Blender y metros."""
    def P(n, t, s, f, *v): return ("P", [n, t, s, f] + list(v), [])
    def capa(tipo): return ("LayerElement", [], [("Type", [tipo], []), ("TypedIndex", [0], [])])
    ident = [1000]

    def nuevo():
        ident[0] += 1
        return I64(ident[0])
    objetos, union, mats = [], [], {}
    for nombre, _, _, ms in mallas:
        for m in ms:
            if m not in mats:
                mats[m] = nuevo()
    for m, i in mats.items():
        objetos.append(("Material", [i, m.encode() + b"\0\1Material", ""], [("Version", [102], []), ("ShadingModel", ["phong"], []), ("MultiLayer", [0], []),
            ("Properties70", [], [P("DiffuseColor", "Color", "", "A", *[float(q) for q in colores[m]])])]))
    for nombre, v, caras, ms in mallas:
        g, o = nuevo(), nuevo()
        lista = sorted(set(ms))
        idx = []
        for c in caras:
            idx += list(c[:-1]) + [-c[-1] - 1]
        objetos.append(("Geometry", [g, nombre.encode() + b"\0\1Geometry", "Mesh"], [("GeometryVersion", [124], []), ("Vertices", [("d", [float(q) for p in v for q in p])], []),
            ("PolygonVertexIndex", [("i", idx)], []),
            ("LayerElementMaterial", [0], [("Version", [101], []), ("Name", [""], []), ("MappingInformationType", ["ByPolygon"], []), ("ReferenceInformationType", ["IndexToDirect"], []),
                ("Materials", [("i", [lista.index(m) for m in ms])], [])]),
            ("Layer", [0], [("Version", [100], []), capa("LayerElementMaterial")])]))
        objetos.append(("Model", [o, nombre.encode() + b"\0\1Model", "Mesh"], [("Version", [232], []), ("Properties70", [], [
            P("Lcl Rotation", "Lcl Rotation", "", "A", -90.0, 0.0, 0.0), P("Lcl Scaling", "Lcl Scaling", "", "A", 1.0, 1.0, 1.0), P("DefaultAttributeIndex", "int", "Integer", "", 0)]),
            ("MultiLayer", [0], []), ("MultiTake", [0], []), ("Shading", [True], []), ("Culling", ["CullingOff"], [])]))
        union += [("C", ["OO", o, I64(0)], []), ("C", ["OO", g, o], [])] + [("C", ["OO", mats[m], o], []) for m in lista]
    ajustes = [P(n, "int", "Integer", "", q) for n, q in (("UpAxis", 1), ("UpAxisSign", 1), ("FrontAxis", 2), ("FrontAxisSign", 1), ("CoordAxis", 0), ("CoordAxisSign", 1), ("OriginalUpAxis", -1), ("OriginalUpAxisSign", 1))]
    ajustes += [P("UnitScaleFactor", "double", "Number", "", 100.0), P("OriginalUnitScaleFactor", "double", "Number", "", 100.0)]
    quien = "Frente 1936, tools/armas"
    raiz = [("FBXHeaderExtension", [], [("FBXHeaderVersion", [1003], []), ("FBXVersion", [7400], []), ("EncryptionType", [0], []), ("Creator", [quien], [])]),
            ("FileId", [b"\x28\xb3\x2a\xeb\xb6\x24\xcc\xc2\xbf\xc8\xb0\x2a\xa9\x2b\xfc\xf1"], []), ("CreationTime", ["1970-01-01 10:00:00:000"], []), ("Creator", [quien], []),
            ("GlobalSettings", [], [("Version", [1000], []), ("Properties70", [], ajustes)]),
            ("Documents", [], [("Count", [1], []), ("Document", [I64(900), "Scene", "Scene"], [("RootNode", [I64(0)], [])])]), ("References", [], []),
            ("Definitions", [], [("Version", [100], []), ("Count", [1 + 2 * len(mallas) + len(mats)], [])] + [("ObjectType", [t], [("Count", [n], [])]) for t, n in (("GlobalSettings", 1), ("Geometry", len(mallas)), ("Model", len(mallas)), ("Material", len(mats)))]),
            ("Objects", [], objetos), ("Connections", [], union)]
    b = b"Kaydara FBX Binary  \x00\x1a\x00" + struct.pack("<I", 7400)
    for n in raiz:
        b += _nodo(n, len(b))
    b += b"\0" * 13 + b"\xfa\xbc\xab\x09\xd0\xc8\xd4\x66\xb1\x76\xfb\x83\x1c\xf7\x26\x7e" + b"\0" * 4
    b += b"\0" * ((16 - len(b) % 16) or 16) + struct.pack("<I", 7400) + b"\0" * 120 + b"\xf8\x5a\x8c\x6a\xde\xf5\xd9\x7e\xec\xe9\x0c\xe3\x75\x8f\x29\x0b"
    with open(ruta, "wb") as f:
        f.write(b)
