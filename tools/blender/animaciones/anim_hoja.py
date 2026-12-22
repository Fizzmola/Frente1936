# -*- coding: utf-8 -*-
"""Hoja de contacto de un lote: blender -b -P anim_hoja.py -- <lote.blend> <salida.png> <vista:side|f34> [columnas de clips] [clip,clip...]"""
import bpy, sys, os, math, tempfile, numpy as np
from mathutils import Vector
A = sys.argv[sys.argv.index("--") + 1:]
bpy.ops.wm.open_mainfile(filepath=A[0]); sc = bpy.context.scene
COL = int(A[3]) if len(A) > 3 else 3; SOLO = A[4].split(",") if len(A) > 4 else None
N = int(A[5]) if len(A) > 5 else 4; FR = [i / (N - 1) for i in range(N)] if N != 4 else (0.0, 0.3, 0.6, 1.0); S = int(A[6]) if len(A) > 6 else 170
rig = [o for o in bpy.data.objects if o.type == "ARMATURE"][0]; props = [o for o in bpy.data.objects if o.get("atrezo_anim")]
sc.render.engine = "BLENDER_WORKBENCH"; sc.display.shading.light = "STUDIO"; sc.display.shading.color_type = "MATERIAL"
sc.render.resolution_x = sc.render.resolution_y = S; sc.view_settings.view_transform = "Standard"; sc.display.render_aa = "5"
w = bpy.data.worlds.new("w"); w.color = (0.3, 0.32, 0.34); sc.world = w
cam = bpy.data.objects.new("c", bpy.data.cameras.new("c")); sc.collection.objects.link(cam); sc.camera = cam; cam.data.type = "ORTHO"; cam.data.ortho_scale = 2.15
gm = bpy.data.meshes.new("s"); gm.from_pydata([(-3, -3, 0), (3, -3, 0), (3, 3, 0), (-3, 3, 0)], [], [(0, 1, 2, 3)]); g = bpy.data.objects.new("s", gm); sc.collection.objects.link(g)
m = bpy.data.materials.new("s"); m.diffuse_color = (0.5, 0.48, 0.42, 1); gm.materials.append(m)
def setact(o, a):
    o.animation_data_create(); o.animation_data.action = a
    if a is not None and a.slots: o.animation_data.action_slot = a.slots[0]
clips = sorted([a for a in bpy.data.actions if "__" not in a.name and (SOLO is None or a.name in SOLO)], key=lambda a: a.name)
rows = (len(clips) + COL - 1) // COL; GAP = 6
out = np.ones((rows * (S + GAP), COL * (S * N + GAP), 4), dtype=np.float32); tmp = os.path.join(tempfile.mkdtemp(), "t.png")
yaw, el = {"side": (90, 4), "f34": (-35, 8), "izq": (-90, 4), "front": (0, 4), "back": (150, 10)}[A[2]]
a_, e_ = math.radians(yaw), math.radians(el); d = Vector((-math.sin(a_) * math.cos(e_), -math.cos(a_) * math.cos(e_), math.sin(e_)))
for i, act in enumerate(clips):
    setact(rig, act)
    for o in props:
        a2 = bpy.data.actions.get("%s__%s" % (act.name, o.name)); setact(o, a2); o.hide_render = a2 is None
    f0, f1 = act.frame_range
    for j, t in enumerate(FR):
        sc.frame_set(int(round(f0 + (f1 - f0) * t))); h = rig.matrix_world @ rig.pose.bones["Hips"].head
        c = Vector((h.x, h.y - 0.1, max(0.72, h.z * 0.8 + 0.18))); cam.location = c + d * 8; cam.rotation_euler = (-d).to_track_quat("-Z", "Y").to_euler()
        sc.render.filepath = tmp; bpy.ops.render.render(write_still=True)
        im = bpy.data.images.load(tmp); px = np.empty(S * S * 4, dtype=np.float32); im.pixels.foreach_get(px); bpy.data.images.remove(im)
        r, k = divmod(i, COL); y = (rows - 1 - r) * (S + GAP); x = k * (S * N + GAP) + j * S
        out[y:y + S, x:x + S] = px.reshape(S, S, 4)
im = bpy.data.images.new("o", out.shape[1], out.shape[0]); im.pixels.foreach_set(out.ravel()); im.filepath_raw = A[1]; im.file_format = "PNG"; im.save()
print("HOJA", A[1].replace("\\", "/").split("/")[-1], COL, "por fila:", " ".join(a.name for a in clips))
