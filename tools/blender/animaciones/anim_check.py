# -*- coding: utf-8 -*-
"""Renders de revisión de animaciones (en memoria, no guarda el .blend).

blender -b --factory-startup -P anim_check.py -- <archivo.blend> <carpeta> <prefijo> <clip:frac,frac;clip:frac...> [vistas] [tam]
Vistas: side (perfil derecho), f34, back, front. Cada clip se muestra en las fracciones pedidas de su duración.
"""
import bpy, math, os, sys
from mathutils import Vector

A = sys.argv[sys.argv.index("--") + 1:]
SRC, OUT, PRE, SPEC = A[0], A[1], A[2], A[3]
VIEWS = (A[4] if len(A) > 4 else "side,f34").split(",")
SIZE = int(A[5]) if len(A) > 5 else 360
bpy.ops.wm.open_mainfile(filepath=SRC)
sc = bpy.context.scene
os.makedirs(OUT, exist_ok=True)
rig = [o for o in bpy.data.objects if o.type == "ARMATURE"][0]
props = [o for o in bpy.data.objects if o.get("atrezo_anim")]
sc.render.engine = "BLENDER_WORKBENCH"
sc.display.shading.light = "STUDIO"
sc.display.shading.color_type = "MATERIAL"
sc.display.shading.show_shadows = False
sc.render.resolution_x = sc.render.resolution_y = SIZE
sc.render.film_transparent = False
w = bpy.data.worlds.new("w"); sc.world = w
cam = bpy.data.objects.new("CamRev", bpy.data.cameras.new("CamRev")); sc.collection.objects.link(cam); sc.camera = cam
cam.data.type = "ORTHO"; cam.data.ortho_scale = 2.3
gm = bpy.data.meshes.new("suelo"); gm.from_pydata([(-3, -3, 0), (3, -3, 0), (3, 3, 0), (-3, 3, 0)], [], [(0, 1, 2, 3)])
g = bpy.data.objects.new("SueloRev", gm); sc.collection.objects.link(g)
mat = bpy.data.materials.new("suelo_rev"); mat.diffuse_color = (0.55, 0.53, 0.48, 1); gm.materials.append(mat)
VIEW = {"side": (90, 0), "f34": (-35, 0), "back": (180, 0), "front": (0, 0), "top": (60, 55)}


def set_action(o, act):
    o.animation_data_create()
    o.animation_data.action = act
    if act is not None and hasattr(o.animation_data, "action_slot") and act.slots:
        o.animation_data.action_slot = act.slots[0]


res = []
for item in SPEC.split(";"):
    name, fr = item.split(":")
    act = bpy.data.actions[name]
    set_action(rig, act)
    used = []
    for o in props:
        a2 = bpy.data.actions.get("%s__%s" % (name, o.name))
        set_action(o, a2)
        o.hide_render = a2 is None
        if a2:
            used.append(o)
    f0, f1 = act.frame_range
    for t in fr.split(","):
        f = round(f0 + (f1 - f0) * float(t))
        sc.frame_set(int(f))
        bpy.context.view_layer.update()
        hips = rig.matrix_world @ rig.pose.bones["Hips"].head
        for v in VIEWS:
            yaw, el = VIEW[v]
            a, e = math.radians(yaw), math.radians(el)
            # El soldado mira a -Y: "front" pone la cámara en -Y.
            d = Vector((-math.sin(a) * math.cos(e), -math.cos(a) * math.cos(e), math.sin(e)))
            tgt = Vector((hips.x, hips.y, max(0.75, hips.z * 0.85 + 0.15)))
            cam.location = tgt + d * 8
            cam.rotation_euler = (-d).to_track_quat("-Z", "Y").to_euler()
            fn = os.path.join(OUT, "%s_%s_f%03d_%s.png" % (PRE, name, f, v))
            sc.render.filepath = fn
            bpy.ops.render.render(write_still=True)
            res.append(fn)
print("RENDERS", len(res))
