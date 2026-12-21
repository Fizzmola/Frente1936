"""P0-09: prepara la puerta Door_Straight de Quaternius (CC0) para Unity con Blender, sin interfaz.

Uso (Blender 5.3.1 portátil, comprobado el 2026-12-21):
  blender.exe --background --factory-startup --python tools/preparar_puerta_blender.py -- ORIGEN.blend CARPETA_SALIDA

ORIGEN.blend es `Props/Blends/Door_Straight.blend` del paquete «Medieval Village Pack - Dec 2020»
(quaternius-medieval-village-2020.zip, SHA-256 c38d8632…60fc). No se copia el paquete.

Pasos, con el informe en la salida estándar (líneas «P0-09 …»):
  1. Lectura del objeto tal como llega: nombre, dimensiones, transformaciones, origen y materiales.
  2. Escala: la hoja de madera pasa a medir ALTURA_HOJA m. Se aplica la escala (queda en 1).
  3. Pivote: centro inferior de la caja (x e y centrados, z mínimo), en el origen del mundo.
  4. Normales: se recalculan hacia fuera y se cuenta cuántas caras cambian.
  5. Materiales: se conservan los cinco del autor con su color base.
  6. Exportación: FBX para Unity (Y arriba, -Z adelante, transformación horneada), .blend y render PNG.
"""
import math
import os
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector

ALTURA_HOJA = 2.0  # m. Hoja de puerta rural habitual; el marco de piedra queda por encima.


def informe(*partes):
    print("P0-09", *partes, flush=True)


def caja(obj, filtro=None):
    """Caja en coordenadas del mundo. filtro: índices de material a incluir."""
    m = obj.matrix_world
    pts = []
    for p in obj.data.polygons:
        if filtro is not None and p.material_index not in filtro:
            continue
        pts.extend(m @ obj.data.vertices[i].co for i in p.vertices)
    mn = Vector((min(v.x for v in pts), min(v.y for v in pts), min(v.z for v in pts)))
    mx = Vector((max(v.x for v in pts), max(v.y for v in pts), max(v.z for v in pts)))
    return mn, mx


def r(v):
    return tuple(round(x, 4) for x in v)


def main():
    args = sys.argv[sys.argv.index("--") + 1:]
    origen, salida = os.path.abspath(args[0]), os.path.abspath(args[1])
    os.makedirs(salida, exist_ok=True)
    bpy.ops.wm.open_mainfile(filepath=origen)

    mallas = [o for o in bpy.context.scene.objects if o.type == "MESH"]
    if len(mallas) != 1:
        raise SystemExit(f"Se esperaba una sola malla y hay {len(mallas)}")
    obj = mallas[0]
    bpy.context.view_layer.objects.active = obj
    for o in bpy.context.scene.objects:
        o.select_set(o is obj)

    # 1. Lectura del objeto seleccionado, antes de tocar nada.
    mn, mx = caja(obj)
    informe("antes objeto", obj.name, "malla", obj.data.name)
    informe("antes dimensiones", r(obj.dimensions), "escala", r(obj.scale),
            "rotacion_grados", r(math.degrees(a) for a in obj.rotation_euler), "posicion", r(obj.location))
    informe("antes caja_mundo min", r(mn), "max", r(mx))
    informe("antes vertices", len(obj.data.vertices), "caras", len(obj.data.polygons))
    nombres = [s.material.name if s.material else "-" for s in obj.material_slots]
    informe("antes materiales", nombres)
    otros = [f"{o.name}:{o.type}" for o in bpy.context.scene.objects if o is not obj]
    informe("antes otros_objetos", otros)

    # Transformaciones a la malla: escala 1, sin rotación.
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)

    # 2. Escala por la hoja de madera (materiales Wood y Wood_Light).
    madera = {i for i, n in enumerate(nombres) if n.startswith("Wood")}
    hmn, hmx = caja(obj, madera)
    alto_hoja = hmx.z - hmn.z
    factor = ALTURA_HOJA / alto_hoja
    informe("hoja_madera alto_original", round(alto_hoja, 4), "factor", round(factor, 4))
    obj.data.transform(Matrix.Scale(factor, 4))

    # 3. Pivote en el centro inferior.
    mn, mx = caja(obj)
    base = Vector(((mn.x + mx.x) / 2, (mn.y + mx.y) / 2, mn.z))
    obj.data.transform(Matrix.Translation(-base))
    obj.location = (0, 0, 0)
    obj.data.update()

    # 4. Normales hacia fuera.
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    antes = [f.normal.copy() for f in bm.faces]
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    giradas = sum(1 for f, n in zip(bm.faces, antes) if f.normal.dot(n) < 0)
    no_variedad = sum(1 for e in bm.edges if not e.is_manifold)
    bm.to_mesh(obj.data)
    bm.free()
    informe("normales caras_giradas", giradas, "aristas_no_variedad", no_variedad)

    # 5. Materiales del autor.
    for s in obj.material_slots:
        m = s.material
        color = None
        if m and m.use_nodes:
            bsdf = next((n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED"), None)
            if bsdf:
                color = r(bsdf.inputs["Base Color"].default_value[:3])
        informe("material", m.name if m else "-", "color_base", color)

    obj.name = "PuertaQuaternius"
    obj.data.name = "PuertaQuaternius"
    bpy.context.view_layer.update()
    mn, mx = caja(obj)
    informe("despues dimensiones", r(mx - mn), "escala", r(obj.scale))
    informe("despues caja_mundo min", r(mn), "max", r(mx), "pivote", r(obj.location))

    # 6. Exportación.
    fbx = os.path.join(salida, "PuertaQuaternius.fbx")
    bpy.ops.export_scene.fbx(
        filepath=fbx, use_selection=True, object_types={"MESH"},
        apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS",
        axis_forward="-Z", axis_up="Y", bake_space_transform=True,
        mesh_smooth_type="FACE", use_mesh_modifiers=True, add_leaf_bones=False,
        path_mode="STRIP", embed_textures=False)
    informe("exportado", fbx, os.path.getsize(fbx), "bytes")

    # Render de comprobación, con una figura de 1,80 m como referencia.
    bpy.ops.mesh.primitive_cylinder_add(radius=0.25, depth=1.8, location=(1.2, 0, 0.9))
    bpy.context.active_object.name = "Referencia_1m80"
    bpy.ops.object.camera_add(location=(3.6, -7.4, 2.0))
    cam = bpy.context.active_object
    cam.rotation_euler = (Vector((0.3, 0, 1.35)) - cam.location).to_track_quat("-Z", "Y").to_euler()
    bpy.context.scene.camera = cam
    bpy.ops.object.light_add(type="SUN", location=(2, -3, 5))
    bpy.context.active_object.rotation_euler = (math.radians(50), 0, math.radians(30))
    sc = bpy.context.scene
    sc.render.engine = "BLENDER_WORKBENCH"
    sc.display.shading.color_type = "MATERIAL"
    sc.render.resolution_x, sc.render.resolution_y = 960, 720
    png = os.path.join(salida, "PuertaQuaternius_render.png")
    sc.render.filepath = png
    bpy.ops.render.render(write_still=True)
    informe("render", png)

    blend = os.path.join(salida, "PuertaQuaternius.blend")
    bpy.ops.wm.save_as_mainfile(filepath=blend, compress=True)
    informe("blend", blend)


main()
