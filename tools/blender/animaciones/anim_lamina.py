# -*- coding: utf-8 -*-
"""Lámina etiquetada a partir de renders: blender -b -P anim_lamina.py -- "<glob>" <salida.png> <columnas> "<título>" "<subtítulo>" """
import bpy, sys, glob, os, re
A = sys.argv[sys.argv.index("--") + 1:]
files = sorted(glob.glob(A[0])); OUTP, COLS, TITLE, SUB = A[1], int(A[2]), A[3], A[4]
bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene
sc.render.engine = "BLENDER_WORKBENCH"; sc.display.shading.light = "FLAT"; sc.display.shading.color_type = "TEXTURE"
sc.view_settings.view_transform = "Standard"
FONT = bpy.data.fonts.load("C:/Windows/Fonts/arial.ttf") if os.path.exists("C:/Windows/Fonts/arial.ttf") else None
def mat_col(n, c):
    m = bpy.data.materials.new(n); m.diffuse_color = c; return m
WHITE, DARK, GREY = mat_col("b", (0.93, 0.92, 0.89, 1)), mat_col("t", (0.08, 0.08, 0.08, 1)), mat_col("g", (0.3, 0.3, 0.3, 1))
def text(body, x, y, size, mat):
    cu = bpy.data.curves.new("t", "FONT"); cu.body = body; cu.size = size
    if FONT: cu.font = FONT
    o = bpy.data.objects.new("t", cu); o.location = (x, y, 0.01); sc.collection.objects.link(o); o.data.materials.append(mat); return o
TW, TH, LAB = 1.0, 1.0, 0.09
rows = (len(files) + COLS - 1) // COLS
W, H = COLS * TW, rows * (TH + LAB) + 0.28
bg = bpy.data.meshes.new("bg"); bg.from_pydata([(0, 0, -0.01), (W, 0, -0.01), (W, -H, -0.01), (0, -H, -0.01)], [], [(0, 1, 2, 3)]); bg.materials.append(WHITE)
sc.collection.objects.link(bpy.data.objects.new("bg", bg))
text(TITLE, 0.03, -0.12, 0.09, DARK); text(SUB, 0.03, -0.22, 0.045, GREY)
for i, f in enumerate(files):
    r, c = divmod(i, COLS); x0, y0 = c * TW, -0.28 - r * (TH + LAB)
    img = bpy.data.images.load(f)
    m = bpy.data.materials.new("i%d" % i); m.use_nodes = True
    tex = m.node_tree.nodes.new("ShaderNodeTexImage"); tex.image = img
    m.node_tree.links.new(tex.outputs[0], m.node_tree.nodes["Principled BSDF"].inputs[0])
    me = bpy.data.meshes.new("p"); me.from_pydata([(x0 + 0.02, y0 - TH, 0), (x0 + TW - 0.02, y0 - TH, 0), (x0 + TW - 0.02, y0, 0), (x0 + 0.02, y0, 0)], [], [(0, 1, 2, 3)])
    uv = me.uv_layers.new(); [setattr(uv.data[k], "uv", v) for k, v in enumerate([(0, 0), (1, 0), (1, 1), (0, 1)])]
    me.materials.append(m); sc.collection.objects.link(bpy.data.objects.new("p", me))
    mm = re.match(r"^[a-z0-9]+_(.+)_f(\d{3})_[a-z0-9]+\.png$", os.path.basename(f))
    lab, fr = mm.group(1).replace("_", " "), mm.group(2)
    text("%s  (f%d)" % (lab, int(fr)), x0 + 0.04, y0 - TH - 0.06, 0.042, DARK)
cam = bpy.data.objects.new("c", bpy.data.cameras.new("c")); sc.collection.objects.link(cam); sc.camera = cam
cam.data.type = "ORTHO"; cam.data.ortho_scale = max(W, H); cam.location = (W / 2, -H / 2, 5)
sc.render.resolution_x = int(300 * W); sc.render.resolution_y = int(300 * H)
sc.render.filepath = OUTP; bpy.ops.render.render(write_still=True); print("LAMINA", OUTP, len(files))
