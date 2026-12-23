"""Equipo que se lleva en la mano: vendas, jeringuilla, caja de curas, caja de munición, martillo y prismáticos.

Copia (sin tocar los .blend originales) las piezas que ya existen, modela la jeringuilla, guarda
art/equipo_mano/equipo_mano.blend y exporta:
  game/Assets/Resources/Galeria/EnMano/<Clave>.fbx   cada útil centrado en su origen (primera persona)
  game/Assets/Resources/Galeria/Piezas/04_Sanitario_Jeringuilla.fbx  con los ejes del vendaje animado (tercera persona)

Uso: blender -b --factory-startup -P tools/blender/equipo_mano.py -- <raíz del repositorio>
"""
import os
import sys
import math

import bpy
import bmesh
from mathutils import Vector, Matrix

# Los mismos ajustes que tools/blender/exportar_galeria.py (que no se importa: exporta al cargarse).
FBX = dict(apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y",
           use_mesh_modifiers=False, mesh_smooth_type="FACE", add_leaf_bones=False)


def sin_ruta_personal(path):
    """Tapa el nombre de usuario de las rutas que guarda el FBX, con el mismo número de letras."""
    usuario = os.path.basename(os.path.expanduser("~")).encode()
    with open(path, "rb") as f:
        b = f.read()
    n = b
    for barra in (b"\\", b"/"):
        n = n.replace(b"Users" + barra + usuario, b"Users" + barra + b"_" * len(usuario))
    if n != b:
        with open(path, "wb") as f:
            f.write(n)

ROOT = sys.argv[sys.argv.index("--") + 1]
ART = os.path.join(ROOT, "art")
OUT = os.path.join(ROOT, "game", "Assets", "Resources", "Galeria")

# Clave en el juego: (archivo de origen, objeto)
FUENTES = {
    "Vendas": ("animaciones_soldado/04_granadas_reacciones_clases.blend", "Sanitario_Vendaje"),
    "Martillo": ("animaciones_soldado/04_granadas_reacciones_clases.blend", "Ingeniero_Martillo"),
    "CajaMunicion": ("animaciones_soldado/04_granadas_reacciones_clases.blend", "Apoyo_Caja_Municion"),
    "CajaCuras": ("equipo/equipo_sanitario.blend", "Sanitario_Botiquin"),
    "Prismaticos": ("equipo/equipo_campo.blend", "Campo_Prismaticos"),
}


def vaciar():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def copiar(blend, nombre):
    """Añade una copia del objeto (y sus materiales) del .blend de origen; el original no se guarda."""
    path = os.path.join(ART, blend)
    with bpy.data.libraries.load(path, link=False) as (src, dst):
        dst.objects = [nombre]
    o = dst.objects[0]
    if o is None:
        raise RuntimeError("falta %s en %s" % (nombre, blend))
    bpy.context.scene.collection.objects.link(o)
    o.parent = None
    o.animation_data_clear()
    o.data = o.data.copy()
    return o


def centrar(o):
    """Aplica rotación y escala y deja el origen en el centro de la caja de la malla."""
    m = o.data
    m.transform(Matrix.LocRotScale(None, o.matrix_world.to_quaternion(), o.matrix_world.to_scale()))
    o.matrix_world = Matrix.Identity(4)
    vs = [v.co for v in m.vertices]
    c = Vector(((min(v.x for v in vs) + max(v.x for v in vs)) / 2, (min(v.y for v in vs) + max(v.y for v in vs)) / 2,
                (min(v.z for v in vs) + max(v.z for v in vs)) / 2))
    m.transform(Matrix.Translation(-c))


def material(nombre, color, rough=0.6, metal=0.0, alpha=1.0):
    mat = bpy.data.materials.get(nombre) or bpy.data.materials.new(nombre)
    mat.use_nodes = True
    b = mat.node_tree.nodes.get("Principled BSDF")
    b.inputs["Base Color"].default_value = (*color, 1.0)
    b.inputs["Roughness"].default_value = rough
    b.inputs["Metallic"].default_value = metal
    if alpha < 1.0:
        b.inputs["Alpha"].default_value = alpha
    mat.diffuse_color = (*color, alpha)
    return mat


def cilindro(bm, y0, y1, r0, r1, lados, mat_idx):
    """Tronco de cono a lo largo de Y, de y0 a y1, con tapas."""
    abajo, arriba = [], []
    for i in range(lados):
        a = 2 * math.pi * i / lados
        abajo.append(bm.verts.new((math.cos(a) * r0, y0, math.sin(a) * r0)))
        arriba.append(bm.verts.new((math.cos(a) * r1, y1, math.sin(a) * r1)))
    for i in range(lados):
        j = (i + 1) % lados
        bm.faces.new((abajo[i], abajo[j], arriba[j], arriba[i])).material_index = mat_idx
    bm.faces.new(list(reversed(abajo))).material_index = mat_idx
    bm.faces.new(arriba).material_index = mat_idx


def caja(bm, centro, medida, mat_idx):
    cx, cy, cz = centro
    sx, sy, sz = (m / 2 for m in medida)
    v = [bm.verts.new((cx + x * sx, cy + y * sy, cz + z * sz)) for x in (-1, 1) for y in (-1, 1) for z in (-1, 1)]
    for f in ((0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)):
        bm.faces.new([v[i] for i in f]).material_index = mat_idx


def jeringuilla():
    """Jeringuilla de vidrio y metal de los años treinta, 16 cm, a lo largo de Y con la aguja hacia +Y."""
    me = bpy.data.meshes.new("Sanitario_Jeringuilla")
    o = bpy.data.objects.new("Sanitario_Jeringuilla", me)
    bpy.context.scene.collection.objects.link(o)
    for m in (material("jeringa_vidrio", (0.72, 0.84, 0.86), 0.15, 0.0, 0.55),
              material("jeringa_metal", (0.62, 0.62, 0.6), 0.35, 0.9),
              material("jeringa_liquido", (0.86, 0.72, 0.36), 0.3),
              material("jeringa_aguja", (0.82, 0.82, 0.84), 0.2, 1.0)):
        me.materials.append(m)
    bm = bmesh.new()
    cilindro(bm, -0.030, 0.050, 0.0105, 0.0105, 8, 0)   # cuerpo de vidrio
    cilindro(bm, 0.010, 0.048, 0.0085, 0.0085, 8, 2)    # líquido dentro
    cilindro(bm, -0.033, -0.026, 0.0118, 0.0118, 8, 1)  # virola trasera
    cilindro(bm, 0.046, 0.054, 0.0118, 0.0118, 8, 1)    # virola delantera
    cilindro(bm, 0.054, 0.066, 0.0080, 0.0030, 8, 1)    # cono del pivote
    cilindro(bm, 0.066, 0.104, 0.0012, 0.0008, 4, 3)    # aguja
    caja(bm, (0.0, -0.031, 0.0), (0.052, 0.004, 0.012), 1)  # aletas para los dedos
    cilindro(bm, -0.068, -0.026, 0.0035, 0.0035, 6, 1)  # vástago del émbolo
    cilindro(bm, -0.074, -0.068, 0.0110, 0.0110, 8, 1)  # apoyo del pulgar
    bm.to_mesh(me)
    bm.free()
    return o


def exportar(o, path):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT")
    o.select_set(True)
    bpy.context.view_layer.objects.active = o
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={"MESH"}, bake_anim=False,
                             path_mode="COPY", embed_textures=False, **FBX)
    sin_ruta_personal(path)


def main():
    vaciar()
    objs = {}
    for clave, (blend, nombre) in FUENTES.items():
        o = copiar(blend, nombre)
        centrar(o)
        o.name = clave
        objs[clave] = o
    j = jeringuilla()
    objs["Jeringuilla"] = j
    # Ordenados en fila para verlos juntos al abrir el .blend; se exportan uno a uno desde el origen.
    blend = os.path.join(ART, "equipo_mano", "equipo_mano.blend")
    os.makedirs(os.path.dirname(blend), exist_ok=True)
    for clave, o in objs.items():
        exportar(o, os.path.join(OUT, "EnMano", clave + ".fbx"))
        print("ENMANO|%s|%s" % (clave, tuple(round(d, 3) for d in o.dimensions)))
    exportar(j, os.path.join(OUT, "Piezas", "04_Sanitario_Jeringuilla.fbx"))
    for i, o in enumerate(objs.values()):
        o.location.x = i * 0.5
    bpy.ops.file.make_paths_relative()
    bpy.ops.wm.save_as_mainfile(filepath=blend, relative_remap=True)
    print("GUARDADO", blend)


main()
