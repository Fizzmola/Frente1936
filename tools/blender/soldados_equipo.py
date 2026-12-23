# -*- coding: utf-8 -*-
"""Frente 1936 · Remates del uniforme que se aplican al exportar los soldados (lo usa exportar_galeria.py).

Los .blend no se tocan. Aquí se quitan los objetos de muestra que quedaban pegados al personaje (caja y gorra en el
suelo), se ponen tirantes a las mochilas, se ciñe la bandolera del sanitario y se visten por bando las cuatro clases
que compartían uniforme. Las correas se calculan sobre la ropa de cada uno y heredan sus pesos: se doblan con ella.
"""
import bpy
import math
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from mathutils.kdtree import KDTree

# clase del bando -> (clase de la que sale el equipo, soldado de bando del que sale la ropa)
VARIANTES = {
    "Rep_Apoyo": ("Apoyo", "Rep_Fusilero"), "Rep_Asalto": ("Asalto", "Rep_Fusilero"),
    "Rep_Explorador": ("Explorador_Gorro", "Rep_Fusilero"), "Rep_Oficial": ("Oficial", "Rep_Fusilero"),
    "Sub_Apoyo": ("Apoyo", "Sub_Fusilero"), "Sub_Asalto": ("Asalto", "Sub_Fusilero"),
    "Sub_Explorador": ("Explorador", "Sub_Fusilero"), "Sub_Oficial": ("Oficial", "Sub_Fusilero"),
}
ROPA = ("Prenda", "Pantalon", "Polainas")


def material(nombre, color):
    m = bpy.data.materials.get(nombre) or bpy.data.materials.new(nombre)
    m.use_nodes = True
    m.diffuse_color = (*color, 1)
    m.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (*color, 1)
    m.node_tree.nodes["Principled BSDF"].inputs["Roughness"].default_value = 0.9
    return m


def pieza(kids, nombre):
    return next((o for o in kids if o.name.split(".")[0].endswith("_" + nombre)), None)


class Cuerpo:
    """Superficie de la ropa en coordenadas del rig (en origen) y pesos de sus vértices."""

    def __init__(self, partes):
        vs, fs, self.pesos = [], [], []
        for o in partes:
            base = len(vs)
            nombres = {g.index: g.name for g in o.vertex_groups}
            for v in o.data.vertices:
                vs.append(o.matrix_world @ v.co)
                self.pesos.append({nombres[g.group]: g.weight for g in v.groups if g.weight > 0})
            fs += [[base + i for i in p.vertices] for p in o.data.polygons]
        self.arbol = BVHTree.FromPolygons(vs, fs)
        self.cerca = KDTree(len(vs))
        for i, v in enumerate(vs):
            self.cerca.insert(v, i)
        self.cerca.balance()
        self.vs = vs

    def piel(self, desde, hacia):
        """Punto de fuera de la ropa que se encuentra viniendo de «desde», con su normal hacia fuera."""
        d = (hacia - desde).normalized()
        p, n, _, _ = self.arbol.ray_cast(desde, d)
        return (p, -d) if p is not None else None

    def vuelta(self, centro, u, v, a0, a1, n):
        """Camino ceñido en el plano (u, v) alrededor de «centro», de a0 a a1 grados."""
        r = []
        for i in range(n + 1):
            a = math.radians(a0 + (a1 - a0) * i / n)
            d = u * math.cos(a) + v * math.sin(a)
            q = self.piel(centro + d * 0.6, centro)
            if q:
                r.append(q)
        return r


def malla(rig, plantilla, nombre, vs, fs, mat, cuerpo, tronco=False):
    me = bpy.data.meshes.new(nombre)
    me.from_pydata(vs, [], fs)
    me.materials.append(mat)
    uv = me.uv_layers.new(name="UVMap")
    for l in me.loops:
        c = me.vertices[l.vertex_index].co
        uv.data[l.index].uv = (c.x * 4 + c.y * 4, c.z * 4)
    o = bpy.data.objects.new(nombre, me)
    bpy.context.scene.collection.objects.link(o)
    o.parent = rig
    o.matrix_world = plantilla.matrix_world.copy()
    inv = o.matrix_world.inverted()
    for g in plantilla.vertex_groups:
        o.vertex_groups.new(name=g.name)
    for v in me.vertices:
        w = v.co.copy()
        v.co = inv @ w
        pesos = cuerpo.pesos[cuerpo.cerca.find(w)[1]]
        if tronco:  # lo rígido y grueso no sigue al brazo: al bajarlo levantaría un pico
            fijo = {}
            for g, p in pesos.items():
                g = "UpperChest" if "Arm" in g or "Shoulder" in g else g
                fijo[g] = fijo.get(g, 0) + p
            pesos = fijo
        total = sum(pesos.values()) or 1
        for g, p in pesos.items():
            o.vertex_groups[g].add([v.index], p / total, "REPLACE")
    m = o.modifiers.new("Armature", "ARMATURE")
    m.object = rig
    me.validate()
    me.update()
    return o


def cinta(camino, ancho, grueso, cerrada=False, tubo=0):
    """Correa plana (o rollo, con «tubo» lados) que sigue un camino de (punto, normal)."""
    vs, fs, n = [], [], len(camino)
    lados = tubo or 4
    for i, (p, nor) in enumerate(camino):
        a = camino[(i - 1) % n][0] if cerrada or i else p
        b = camino[(i + 1) % n][0] if cerrada or i < n - 1 else p
        t = (b - a).normalized()
        s = t.cross(nor).normalized()
        nor = s.cross(t).normalized()
        if tubo:
            c = p + nor * ancho * 0.42
            vs += [c + (s * math.cos(k * math.tau / lados) + nor * math.sin(k * math.tau / lados)) * ancho / 2 for k in range(lados)]
        else:
            vs += [p + s * ancho / 2 - nor * 0.004, p - s * ancho / 2 - nor * 0.004, p - s * ancho / 2 + nor * grueso, p + s * ancho / 2 + nor * grueso]
    for i in range(n if cerrada else n - 1):
        j = (i + 1) % n
        fs += [(i * lados + k, i * lados + (k + 1) % lados, j * lados + (k + 1) % lados, j * lados + k) for k in range(lados)]
    if not cerrada:
        fs += [tuple(range(lados)), tuple((n - 1) * lados + k for k in reversed(range(lados)))]
    return vs, fs


def alisar(camino, veces=2):
    """La ropa tiene bolsillos y pliegues: la correa va tensa por encima, no se mete en ellos."""
    for _ in range(veces):
        nuevo = [camino[0]]
        for i in range(1, len(camino) - 1):
            p, n = camino[i]
            m = (camino[i - 1][0] + camino[i + 1][0]) / 2
            fuera = (m - p).dot(n)
            nuevo.append((p + n * max(0.0, fuera), n))
        camino = nuevo + [camino[-1]]
    return camino


def terciada(cuerpo, hombro, cadera):
    """Vuelta completa del hombro a la cadera contraria."""
    centro = (hombro + cadera) / 2
    u = (hombro - cadera).normalized()
    c = cuerpo.vuelta(centro, u, Vector((0, -1, 0)), 0, 360, 28)[:-1]
    return alisar(c + c[:1], 3)[:-1]


def arreglar(rig, kids, clave):
    """Devuelve las piezas que se exportan."""
    fuera = [o for o in kids if o.name.split(".")[0].endswith(("_Suelo", "_Repuesto"))]
    kids = [o for o in kids if o not in fuera]
    prenda = pieza(kids, "Prenda")
    cuerpo = Cuerpo([o for o in kids if o.name.split(".")[0].endswith(tuple("_" + r for r in ROPA))])
    cuero = pieza(kids, "Cinturon").data.materials[0]

    macuto = pieza(kids, "Macuto") or pieza(kids, "Macuto_Ancho")
    if macuto:
        w = [macuto.matrix_world @ v.co for v in macuto.data.vertices]
        alto, bajo = max(p.z for p in w) - 0.05, min(p.z for p in w) + 0.05
        for lado in (-1, 1):
            # De lo alto del macuto, por encima del hombro y por el pecho, y bajo el brazo hasta su esquina de abajo.
            c = cuerpo.vuelta(Vector((lado * 0.105, 0, 1.3)), Vector((0, 1, 0)), Vector((0, 0, 1)), 38, 205, 13)
            c = [q for q in c if q[0].z > 1.19]
            for k in range(1, 7):
                t = k / 6
                z = 1.19 + (bajo - 1.19) * t
                d = Vector((lado * math.sin(math.radians(35 + 130 * t)), -math.cos(math.radians(35 + 130 * t)), 0))
                q = cuerpo.piel(Vector((lado * 0.02, 0, z)) + d * 0.32, Vector((lado * 0.02, 0, z)))
                if q:
                    c.append(q)
            vs, fs = cinta(alisar(c), 0.034, 0.007)
            kids.append(malla(rig, prenda, "%s_Tirante_%s" % (clave, "D" if lado < 0 else "I"), vs, fs, cuero, cuerpo))

    bandolera = pieza(kids, "Bandolera")
    if bandolera:
        kids.remove(bandolera)
        bolsa = pieza(kids, "Bolsa")
        w = [bolsa.matrix_world @ v.co for v in bolsa.data.vertices]
        z0, z1 = min(p.z for p in w), max(p.z for p in w)
        pierna = max(p.x for p in cuerpo.vs if z0 < p.z < z1 and p.x < 0.3)
        mueve = Vector((pierna + 0.004 - min(p.x for p in w), 0.02 - (min(p.y for p in w) + max(p.y for p in w)) / 2, 0.03))
        inv = bolsa.matrix_world.inverted().to_3x3()
        for v in bolsa.data.vertices:
            v.co += inv @ mueve
        c = terciada(cuerpo, Vector((-0.1, 0, 1.49)), Vector((0.19, 0, 0.99)))
        vs, fs = cinta(c, 0.04, 0.007, True)
        kids.append(malla(rig, prenda, clave + "_Bandolera_C", vs, fs, cuero, cuerpo))

    if clave.endswith("_Asalto"):
        # Manta terciada, del hombro izquierdo a la cadera derecha: deja libre el derecho para encarar.
        gris = material("Soldado_Manta_" + clave[:3], (0.36, 0.33, 0.29) if clave[0] == "R" else (0.33, 0.3, 0.2))
        c = terciada(cuerpo, Vector((0.105, 0, 1.49)), Vector((-0.19, 0, 1.0)))
        vs, fs = cinta(c, 0.085, 0, True, 6)
        kids.append(malla(rig, prenda, clave + "_Manta", vs, fs, gris, cuerpo, True))
    if clave.endswith("_Oficial"):
        c = terciada(cuerpo, Vector((0.1, 0, 1.49)), Vector((-0.17, 0, 1.03)))
        vs, fs = cinta(c, 0.028, 0.006, True)
        kids.append(malla(rig, prenda, clave + "_Correaje", vs, fs, cuero, cuerpo))
    if clave in ("Rep_Asalto", "Rep_Apoyo"):
        rojo = material("Soldado_Panuelo_" + clave[4:], (0.45, 0.07, 0.05) if clave == "Rep_Asalto" else (0.5, 0.42, 0.28))
        cuello = Cuerpo([pieza(kids, "Piel"), pieza(kids, "Cabeza"), prenda])
        c = cuello.vuelta(Vector((0, -0.005, 1.512)), Vector((1, 0, 0)), Vector((0, -1, 0)), 0, 360, 14)[:-1]
        c = [(p, n) for p, n in c if (p - Vector((0, 0, p.z))).length < 0.13]
        vs, fs = cinta(c, 0.05, 0.016, True)
        kids.append(malla(rig, prenda, clave + "_Panuelo", vs, fs, rojo, cuerpo))
    for o in fuera:
        bpy.data.objects.remove(o)
    return kids


def vestir(rig, kids, clave, origen, ruta_bandos):
    """Cambia la ropa de «kids» por la del bando y tiñe el tocado de tela. «rig» ya está en el origen."""
    viejas = [o for o in kids if o.name.split(".")[0].endswith(tuple("_" + r for r in ROPA))]
    plantilla = viejas[0]
    kids = [o for o in kids if o not in viejas]
    with bpy.data.libraries.load(ruta_bandos) as (de, a):
        a.objects = [n for n in de.objects if n.startswith(origen + "_") and n.split("_")[-1] in ROPA]
    for o in a.objects:
        bpy.context.scene.collection.objects.link(o)
        o.parent = rig
        o.matrix_parent_inverse = plantilla.matrix_parent_inverse.copy()
        o.matrix_basis = plantilla.matrix_basis.copy()
        for m in o.modifiers:
            if m.type == "ARMATURE":
                m.object = rig
        o.name = clave + "_" + o.name.split(".")[0].split("_")[-1]
        kids.append(o)
    for o in viejas:
        bpy.data.objects.remove(o)
    tela = pieza(kids, "Prenda").data.materials[0]
    tocado = pieza(kids, "Tocado")
    for i, m in enumerate(tocado.data.materials):
        if m.name.split(".")[0] in ("Soldado_Guerrera", "Soldado_Pantalon"):
            tocado.data.materials[i] = tela
    bpy.context.view_layer.update()
    return kids
