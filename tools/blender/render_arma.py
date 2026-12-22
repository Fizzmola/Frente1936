"""Render de comprobación de un arma exportada a OBJ (Blender sin interfaz).

Uso:
  blender.exe -b --factory-startup -P tools/blender/render_arma.py -- <arma.obj> <salida.png> [lado|tres_cuartos|arriba] [ancho] [alto]

El OBJ sale de docs/evidence/p2-fusil/herramientas/armero (comando obj) o de tools/blender/fusil_mauser.py.
Ejes del OBJ: y arriba, z hacia la boca, x a la izquierda del tirador (Unity con x invertida).
Motor Workbench con el color de cada material: sirve para ver forma y proporciones, no el aspecto en Unity.
"""
import math
import sys

import bpy
from mathutils import Vector

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
if len(argv) < 2:
    raise SystemExit(__doc__)
source, target = argv[0], argv[1]
view = argv[2] if len(argv) > 2 else "lado"
width = int(argv[3]) if len(argv) > 3 else 1600
height = int(argv[4]) if len(argv) > 4 else 560

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
bpy.ops.wm.obj_import(filepath=source, forward_axis="NEGATIVE_Z", up_axis="Y")
objects = [o for o in scene.objects if o.type == "MESH"]
if not objects:
    raise SystemExit("El OBJ no tiene mallas: " + source)

# Caja que envuelve todo lo importado (coordenadas de Blender: z arriba, la boca hacia -y).
lo = Vector((1e9, 1e9, 1e9))
hi = Vector((-1e9, -1e9, -1e9))
for o in objects:
    for corner in o.bound_box:
        p = o.matrix_world @ Vector(corner)
        lo = Vector((min(lo.x, p.x), min(lo.y, p.y), min(lo.z, p.z)))
        hi = Vector((max(hi.x, p.x), max(hi.y, p.y), max(hi.z, p.z)))
center = (lo + hi) / 2
size = hi - lo

camera_data = bpy.data.cameras.new("Camara")
camera_data.type = "ORTHO"
camera = bpy.data.objects.new("Camara", camera_data)
scene.collection.objects.link(camera)
scene.camera = camera
distance = 3.0
if view == "arriba":
    direction = Vector((-0.02, 0.0, 1.0)).normalized()
elif view == "tres_cuartos":
    # Desde la derecha del tirador (x negativa en Blender), algo por detrás y por encima.
    direction = Vector((-1.0, 0.55, 0.6)).normalized()
else:
    direction = Vector((-1.0, 0.0, 0.0))
camera.location = center + direction * distance
camera.rotation_euler = (-direction).to_track_quat("-Z", "Y").to_euler()
aspect = width / height
camera_data.ortho_scale = max(size.y, size.z * aspect, size.x * aspect) * 1.08
camera_data.clip_end = 20.0

scene.render.engine = "BLENDER_WORKBENCH"
shading = scene.display.shading
shading.light = "STUDIO"
shading.color_type = "MATERIAL"
shading.show_object_outline = True
shading.show_cavity = True
scene.render.resolution_x = width
scene.render.resolution_y = height
scene.render.resolution_percentage = 100
scene.render.film_transparent = False
world = bpy.data.worlds.new("Fondo")
scene.world = world
world.color = (0.86, 0.86, 0.84)
scene.view_settings.view_transform = "Standard"
scene.render.image_settings.file_format = "PNG"
scene.render.image_settings.color_mode = "RGB"
scene.render.image_settings.compression = 100
scene.render.filepath = target
bpy.ops.render.render(write_still=True)
print("RENDER", target, "triangulos", sum(len(o.data.polygons) for o in objects),
      "caja_m", round(size.x, 3), round(size.y, 3), round(size.z, 3))
