# -*- coding: utf-8 -*-
"""Cruces entre cuerpo y piezas en cada clip (cada 2 fotogramas). No guarda nada."""
import bpy, sys, json
from mathutils.bvhtree import BVHTree
A = sys.argv[sys.argv.index("--") + 1:]
bpy.ops.wm.open_mainfile(filepath=A[0])
sc = bpy.context.scene
rig = [o for o in bpy.data.objects if o.type == "ARMATURE"][0]
BODY = [o for o in bpy.data.objects if o.parent == rig and o.type == "MESH" and o.name.split("_", 1)[1] in ("Prenda", "Piel", "Pantalon", "Polainas", "Botas", "Cabeza")]
ACC = [o for o in bpy.data.objects if o.parent == rig and o.type == "MESH" and o not in BODY and o.name.split("_", 1)[1] not in ("Cinturon", "Tocado")]
props = [o for o in bpy.data.objects if o.get("atrezo_anim")]
CENT = {}
def tree(o):
    dg = bpy.context.evaluated_depsgraph_get(); ev = o.evaluated_get(dg); me = ev.to_mesh(); mw = o.matrix_world
    vs = [mw @ v.co for v in me.vertices]
    CENT[o.name] = [sum((vs[i] for i in p.vertices), vs[0] * 0) / len(p.vertices) for p in me.polygons]
    t = BVHTree.FromPolygons(vs, [tuple(p.vertices) for p in me.polygons]); ev.to_mesh_clear(); return t
def hands_pos():
    out = []
    for s in ("Left", "Right"):
        pb = rig.pose.bones[s + "Hand"]
        out += [rig.matrix_world @ pb.head, rig.matrix_world @ pb.tail]
    return out
def setact(o, a):
    o.animation_data_create(); o.animation_data.action = a
    if a is not None and hasattr(o.animation_data, "action_slot") and a.slots: o.animation_data.action_slot = a.slots[0]
res = {}
for act in [a for a in bpy.data.actions if "__" not in a.name]:
    setact(rig, act)
    used = []
    for o in props:
        a2 = bpy.data.actions.get("%s__%s" % (act.name, o.name)); setact(o, a2)
        if a2: used.append(o)
    f0, f1 = (int(x) for x in act.frame_range)
    worst = {}
    for f in sorted(set(list(range(f0, f1 + 1, 2)) + [f1])):
        sc.frame_set(f)
        bts = [(b, tree(b)) for b in BODY]
        for o in used + ACC:
            if o in used and o.scale.x == 0: continue
            t = tree(o); n = 0; parts = set()
            for b, bt in bts:
                if o in used and b.name.split("_", 1)[1] in ("Piel", "Cabeza"):
                    continue          # manos que agarran y mejilla sobre la culata: contacto buscado
                pairs = t.overlap(bt)
                if o in used:     # puños de la manga junto a la mano que agarra: contacto buscado
                    hp = hands_pos()
                    pairs = [pq for pq in pairs if min((CENT[b.name][pq[1]] - h).length for h in hp) > 0.13]
                k = len(pairs)
                if k: n += k; parts.add(b.name.split("_", 1)[1])
            if n > worst.get(o.name, (0,))[0]: worst[o.name] = (n, f, sorted(parts))
    res[act.name] = {k: v for k, v in worst.items() if v[0] > 20}
json.dump(res, open(A[1], "w", encoding="utf-8"), ensure_ascii=False, indent=1)
tot = {k: v for k, v in res.items() if v}
print("CRUCES", A[0].split("/")[-1], "clips con cruces:", len(tot), "de", len(res))
for k, v in tot.items():
    print("  ", k, {p: (x[0], x[1], "+".join(x[2])) for p, x in sorted(v.items(), key=lambda kv: -kv[1][0])[:3]})
