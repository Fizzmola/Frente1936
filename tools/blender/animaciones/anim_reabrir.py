import bpy, sys, os
A = sys.argv[sys.argv.index("--") + 1:]
bpy.ops.wm.open_mainfile(filepath=A[1])
ref = {b.name: b.matrix_local.copy() for b in [o for o in bpy.data.objects if o.type == "ARMATURE"][0].data.bones}
bpy.ops.wm.open_mainfile(filepath=A[0])
rig = [o for o in bpy.data.objects if o.type == "ARMATURE"][0]
bones = {b.name: b.matrix_local for b in rig.data.bones}
same = set(bones) == set(ref) and all(max(abs(a - b) for ra, rb in zip(bones[n], ref[n]) for a, b in zip(ra, rb)) < 1e-5 for n in bones)
meshes = [o for o in bpy.data.objects if o.type == "MESH"]
nomat = [o.name for o in meshes if not o.data.materials or any(m is None for m in o.data.materials) or len(o.data.polygons) == 0]
imgs = [i for i in bpy.data.images if i.source == "FILE"]
bad = [i.filepath for i in imgs if not (os.path.exists(bpy.path.abspath(i.filepath)) and (i.has_data or i.size[0] > 0))]
clips = [a for a in bpy.data.actions if "__" not in a.name]
props = [a for a in bpy.data.actions if "__" in a.name]
mk = sum(len(a.pose_markers) for a in clips)
print("REABIERTO", os.path.basename(A[0]), "| clips", len(clips), "| acciones de piezas", len(props), "| eventos", mk, "| huesos", len(bones),
      "| rig igual al de referencia:", same, "| mallas", len(meshes), "sin material/vacías", nomat, "| texturas", len(imgs), "fallan", bad,
      "| rutas absolutas", [i.filepath for i in imgs if not i.filepath.startswith("//")])
