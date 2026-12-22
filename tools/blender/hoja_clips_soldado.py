"""Hoja de contactos de los clips del soldado de referencia (P2-10).

Abre art/soldados/SoldadoReferencia.blend, renderiza seis fotogramas de cada
acción (perfil para los ciclos, tres cuartos alto para los giros) y los une en
docs/evidence/p2-soldados/hoja_clips.png. Sirve para revisar las poses sin
Unity; no sustituye la revisión en Play.

    blender.exe -b --factory-startup -P tools/blender/hoja_clips_soldado.py -- <raíz del repositorio>
"""

import math
import os
import sys
import tempfile

import bpy
import numpy as np
from mathutils import Vector

COLS = 6
W, H = 300, 400


def aim(cam, yaw_deg, dist, height, target_z=0.9):
    a = math.radians(yaw_deg)
    pos = Vector((math.sin(a) * dist, -math.cos(a) * dist, height))
    cam.location = pos
    cam.rotation_euler = (Vector((0, 0, target_z)) - pos).to_track_quat("-Z", "Y").to_euler()


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    root = os.path.abspath(argv[0] if argv else os.getcwd())
    bpy.ops.wm.open_mainfile(filepath=os.path.join(root, "art", "soldados", "SoldadoReferencia.blend"))
    scene = bpy.context.scene
    arm = bpy.data.objects["Soldado"]
    cam = scene.camera
    scene.render.resolution_x = W
    scene.render.resolution_y = H
    arm.show_in_front = False
    names = ["Reposo", "Paso", "Carrera", "Giro_Izquierda", "Giro_Derecha"]
    tmp = tempfile.mkdtemp(prefix="hoja_soldado_")
    sheet = np.zeros((H * len(names), W * COLS, 4), dtype=np.float32)
    for row, name in enumerate(names):
        action = bpy.data.actions[name]
        arm.animation_data.action = action
        if hasattr(arm.animation_data, "action_suitable_slots"):
            slots = list(arm.animation_data.action_suitable_slots)
            if slots:
                arm.animation_data.action_slot = slots[0]
        start, end = int(action.frame_range[0]), int(action.frame_range[1])
        giro = name.startswith("Giro")
        if giro:
            aim(cam, 0, 7.5, 4.0)
        else:
            aim(cam, 90, 6.4, 1.0)
        for col in range(COLS):
            frame = start + round((end - start) * col / (COLS - 1 if giro else COLS))
            scene.frame_set(frame)
            path = os.path.join(tmp, "%s_%02d.png" % (name, col))
            scene.render.filepath = path
            bpy.ops.render.render(write_still=True)
            img = bpy.data.images.load(path)
            px = np.empty(W * H * 4, dtype=np.float32)
            img.pixels.foreach_get(px)
            px = px.reshape((H, W, 4))
            # Las imágenes de Blender empiezan por abajo: la fila 0 de la hoja va arriba.
            y0 = (len(names) - 1 - row) * H
            sheet[y0:y0 + H, col * W:(col + 1) * W] = px
            bpy.data.images.remove(img)
            print("HOJA", name, frame)
    out = bpy.data.images.new("hoja_clips", W * COLS, H * len(names), alpha=True)
    out.pixels.foreach_set(sheet.ravel())
    dest = os.path.join(root, "docs", "evidence", "p2-soldados", "hoja_clips.png")
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.compression = 100
    out.save_render(dest, scene=scene)
    print("HOJA_OK", dest)


if __name__ == "__main__":
    main()
