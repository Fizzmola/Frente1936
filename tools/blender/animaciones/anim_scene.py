# -*- coding: utf-8 -*-
"""Escena base de un archivo de animaciones: Fusilero de muestra_siete_clases (rig intacto) + copias de armas.

Las copias de las armas se reflejan en X dentro del archivo de animación: los modelos se hicieron con el marco de Unity
(derecha del tirador = +X) y el soldado de Blender tiene su derecha en -X; así el cerrojo queda a la derecha del soldado.
Los .blend originales no se tocan. Las piezas hijas (peine, cargador, bípode...) se vuelven objetos sueltos con el pivote
en el centro de su caja y guardan en "offset_en_arma" su posición en el arma.
"""
import bpy
import os
from mathutils import Matrix, Vector

ART = None
SOLDIER_SRC = "clases_armas_equipo/muestra_siete_clases.blend"


def setup(root):
    global ART
    ART = os.path.join(root, "art")
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    sc.render.fps = 30
    sc.name = "Animaciones"
    return sc


def collection(name, parent=None):
    c = bpy.data.collections.new(name)
    (parent or bpy.context.scene.collection).children.link(c)
    return c


def load_soldier(clase="Fusilero"):
    path = os.path.join(ART, SOLDIER_SRC)
    with bpy.data.libraries.load(path, link=False) as (src, dst):
        dst.objects = [n for n in src.objects if n.startswith(clase + "_")]
    col = collection("Soldado_" + clase)
    rig = None
    for o in dst.objects:
        if o is None:
            continue
        col.objects.link(o)
        if o.type == "ARMATURE":
            rig = o
    for o in list(col.objects):
        if "_Arma_" in o.name:
            bpy.data.objects.remove(o)
    rig.location = (0, 0, 0)
    rig.animation_data_create()
    rig.animation_data.action = None
    bpy.context.view_layer.update()
    return rig, col


def load_weapon(rel, key, col, mirror=True):
    """Devuelve {clave: objeto}; la principal es 'key', las hijas 'key_<sufijo>'."""
    path = os.path.join(ART, rel)
    with bpy.data.libraries.load(path, link=False) as (src, dst):
        dst.objects = list(src.objects)
    objs = [o for o in dst.objects if o is not None and o.type == "MESH"]
    for o in dst.objects:
        if o is not None and o.type != "MESH":
            bpy.data.objects.remove(o)
    for o in objs:
        col.objects.link(o)
    bpy.context.view_layer.update()
    roots = [o for o in objs if o.parent is None or o.parent not in objs]
    multi = len(roots) > 1                     # conjunto de piezas sueltas (trípode, mortero): se conserva el origen común
    main = min(roots, key=lambda o: len(o.name))
    out = {}
    mw = {o: o.matrix_world.copy() for o in objs}
    for o in objs:
        o.parent = None
        me = o.data.copy()
        o.data = me
        me.transform(mw[o])
        if mirror:
            me.transform(Matrix.Scale(-1, 4, (1, 0, 0)))
            me.flip_normals()
        o.matrix_world = Matrix.Identity(4)
        o.animation_data_clear()
        o["atrezo_anim"] = 1
        if o is main:
            o.name = key
            out[key] = o
        else:
            vs = [v.co for v in me.vertices]
            c = (Vector((min(v.x for v in vs), min(v.y for v in vs), min(v.z for v in vs))) +
                 Vector((max(v.x for v in vs), max(v.y for v in vs), max(v.z for v in vs)))) / 2
            if multi:
                c = Vector()
            elif "bipode" in o.name.lower():
                c.z = max(v.z for v in vs)          # bisagra arriba
            me.transform(Matrix.Translation(-c))
            suf = o.name.split("_")[-1].lower()
            o.name = key + "_" + suf
            o["offset_en_arma"] = tuple(c)
            out[o.name] = o
    return out


def offset(o):
    return Matrix.Translation(Vector(o["offset_en_arma"]))


def new_prop(name, col, mat_from=None, verts=None, faces=None):
    me = bpy.data.meshes.new(name)
    me.from_pydata(verts, [], faces)
    me.update()
    if mat_from is not None and mat_from.data.materials:
        me.materials.append(mat_from.data.materials[0])
    o = bpy.data.objects.new(name, me)
    col.objects.link(o)
    o["atrezo_anim"] = 1
    return o


def save(path):
    bpy.context.view_layer.update()
    for m in list(bpy.data.materials):
        if m.users == 0:
            bpy.data.materials.remove(m)
    for i in list(bpy.data.images):
        if i.users == 0:
            bpy.data.images.remove(i)
    for o in bpy.data.objects:
        if o.animation_data:
            o.animation_data.action = None
    blocks = set(bpy.data.scenes) | set(bpy.data.collections) | set(bpy.data.objects) | set(bpy.data.meshes) \
        | set(bpy.data.materials) | set(i for i in bpy.data.images if i.source == "FILE") | set(bpy.data.actions) \
        | set(bpy.data.armatures)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    tmp = path + ".tmp"
    bpy.data.libraries.write(tmp, blocks, path_remap="RELATIVE_ALL", compress=False)
    assert os.path.expanduser("~").encode("utf-8") not in open(tmp, "rb").read(), "el .blend guarda la carpeta del usuario"
    os.replace(tmp, path)


def load_objects(rel, names, col, key_map=None, mirror=False, recenter="center"):
    """Copia objetos sueltos de otro .blend (granadas, equipo); pivote en el centro de su caja ('center') o la base ('base')."""
    path = os.path.join(ART, rel)
    with bpy.data.libraries.load(path, link=False) as (src, dst):
        dst.objects = [n for n in src.objects if n in names]
    out = {}
    for o in dst.objects:
        if o is None:
            continue
        col.objects.link(o)
        bpy.context.view_layer.update()
        me = o.data.copy()
        o.data = me
        me.transform(o.matrix_world)
        o.parent = None
        o.matrix_world = Matrix.Identity(4)
        if mirror:
            me.transform(Matrix.Scale(-1, 4, (1, 0, 0)))
            me.flip_normals()
        vs = [v.co for v in me.vertices]
        mn = Vector((min(v.x for v in vs), min(v.y for v in vs), min(v.z for v in vs)))
        mx = Vector((max(v.x for v in vs), max(v.y for v in vs), max(v.z for v in vs)))
        c = (mn + mx) / 2
        if recenter == "base":
            c.z = mn.z
        me.transform(Matrix.Translation(-c))
        o.animation_data_clear()
        o["atrezo_anim"] = 1
        o.name = (key_map or {}).get(o.name, o.name)
        out[o.name] = o
    return out


def brass():
    m = bpy.data.materials.get("laton") or bpy.data.materials.get("Laton")
    if m is None:
        m = bpy.data.materials.new("laton_anim")
        m.diffuse_color = (0.72, 0.55, 0.22, 1)
    return m


def cylinder_prop(name, col, length, r, mat, n=6):
    """Cartucho o vaina: cilindro a lo largo de -Y (como el arma), con el pivote en el culote."""
    import math
    verts, faces = [], []
    for y in (0.0, -length):
        for i in range(n):
            a = 2 * math.pi * i / n
            verts.append((r * math.cos(a), y, r * math.sin(a)))
    for i in range(n):
        j = (i + 1) % n
        faces.append((i, j, n + j, n + i))
    faces.append(tuple(range(n - 1, -1, -1)))
    faces.append(tuple(range(n, 2 * n)))
    me = bpy.data.meshes.new(name)
    me.from_pydata(verts, [], faces)
    me.update()
    me.materials.append(mat)
    o = bpy.data.objects.new(name, me)
    col.objects.link(o)
    o["atrezo_anim"] = 1
    return o


def extreme(o, axis, sign):
    """Vértice extremo de una malla (por ejemplo, la bola del cerrojo = mínimo en X)."""
    vs = [v.co for v in o.data.vertices]
    return (min if sign < 0 else max)(vs, key=lambda v: v[axis]).copy()


def add_markers(name, events):
    act = bpy.data.actions[name]
    for f, n in sorted(events.items()):
        m = act.pose_markers.new(n)
        m.frame = int(f)


def split_part(o, name, test, pivot):
    """Separa de la copia del arma las caras cuyos vértices cumplen test(co) en un objeto nuevo con el pivote dado."""
    import bmesh
    bm = bmesh.new()
    bm.from_mesh(o.data)
    faces = [f for f in bm.faces if all(test(v.co) for v in f.verts)]
    me2 = bpy.data.meshes.new(name)
    bm2 = bmesh.new()
    vmap = {}
    for f in faces:
        vs = []
        for v in f.verts:
            if v not in vmap:
                vmap[v] = bm2.verts.new(v.co - Vector(pivot))
            vs.append(vmap[v])
        nf = bm2.faces.new(vs)
        nf.material_index = f.material_index
    bm2.to_mesh(me2)
    bm2.free()
    bmesh.ops.delete(bm, geom=faces, context="FACES_ONLY")
    loose = [v for v in bm.verts if not v.link_faces]
    bmesh.ops.delete(bm, geom=loose, context="VERTS")
    bm.to_mesh(o.data)
    bm.free()
    for m in o.data.materials:
        me2.materials.append(m)
    o2 = bpy.data.objects.new(name, me2)
    o.users_collection[0].objects.link(o2)
    o2["atrezo_anim"] = 1
    o2["offset_en_arma"] = tuple(pivot)
    return o2, len(faces)


def box_prop(name, col, mn, mx, mat):
    x0, y0, z0 = mn
    x1, y1, z1 = mx
    v = [(x0, y0, z0), (x1, y0, z0), (x1, y1, z0), (x0, y1, z0), (x0, y0, z1), (x1, y0, z1), (x1, y1, z1), (x0, y1, z1)]
    f = [(0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]
    me = bpy.data.meshes.new(name)
    me.from_pydata(v, [], f)
    me.update()
    me.materials.append(mat)
    o = bpy.data.objects.new(name, me)
    col.objects.link(o)
    o["atrezo_anim"] = 1
    return o
