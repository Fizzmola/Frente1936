# -*- coding: utf-8 -*-
"""Mide todos los fotogramas de todos los clips de un lote. No guarda el .blend.

blender -b --factory-startup -P anim_auditoria.py -- <lote.blend> <salida.json>
manoD/manoI: distancia (m) de la palma a la superficie visible más cercana de un arma o pieza (máximo y mínimo del clip)
suelo: punto más bajo del cuerpo (máx. que flota, máx. que se hunde) · arma_suelo: lo que se hunde el arma
cañon: guiñada y cabeceo del arma respecto al frente (-Y) · cierre: salto entre último y primer fotograma de un bucle
salto_hueso / salto_pieza: mayor cambio en un fotograma · muneca: mayor doblez de la muñeca · patina: arrastre del pie de apoyo
"""
import bpy, sys, json, math, time
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
A = sys.argv[sys.argv.index("--") + 1:]
T0 = time.time()
bpy.ops.wm.open_mainfile(filepath=A[0])
sc = bpy.context.scene
rig = [o for o in bpy.data.objects if o.type == "ARMATURE"][0]
props = [o for o in bpy.data.objects if o.get("atrezo_anim")]
body = [o for o in bpy.data.objects if o.parent == rig and o.type == "MESH" and o.name.split("_", 1)[1] in ("Prenda", "Piel", "Pantalon", "Polainas", "Botas", "Cabeza")]
# Skinning propio con numpy: mucho más rápido que evaluar el depsgraph por malla.
SK = []
for o in body:
    n = len(o.data.vertices)
    co = np.ones((n, 4)); tmp = np.empty(n * 3); o.data.vertices.foreach_get("co", tmp); co[:, :3] = tmp.reshape(-1, 3)
    co = co @ np.array(o.matrix_world).T
    w = {}
    for v in o.data.vertices:
        for g in v.groups:
            if g.weight > 0: w.setdefault(o.vertex_groups[g.group].name, []).append((v.index, g.weight))
    SK.append((o.name, co, {b: (np.array([i for i, _ in l]), np.array([x for _, x in l])) for b, l in w.items() if b in rig.data.bones}))
RI = {b.name: np.array((rig.matrix_world @ b.matrix_local).inverted()) for b in rig.data.bones}
PV, TREE = {}, {}
for o in props:
    n = len(o.data.vertices); tmp = np.empty(n * 3); o.data.vertices.foreach_get("co", tmp); PV[o.name] = tmp.reshape(-1, 3)
    TREE[o.name] = BVHTree.FromPolygons([v.co for v in o.data.vertices], [tuple(p.vertices) for p in o.data.polygons])
LARGAS = ("Fusil", "Fusil_Bayoneta", "Subfusil", "Escopeta", "Escopeta2", "Apoyo", "Pistola", "Revolver")


def setact(o, a):
    o.animation_data_create(); o.animation_data.action = a
    if a is not None and a.slots: o.animation_data.action_slot = a.slots[0]


res = {}
for act in sorted([a for a in bpy.data.actions if "__" not in a.name], key=lambda a: a.name):
    setact(rig, act); used = []
    for o in props:
        a2 = bpy.data.actions.get("%s__%s" % (act.name, o.name)); setact(o, a2)
        if a2: used.append(o)
    f0, f1 = (int(x) for x in act.frame_range)
    fr = []
    for f in range(f0, f1 + 1):
        sc.frame_set(f)
        P = {pb.name: rig.matrix_world @ pb.matrix for pb in rig.pose.bones}
        low = {}
        for nm, co, ws in SK:
            out = np.zeros((len(co), 3)); tot = np.zeros(len(co))
            for b, (ix, wt) in ws.items():
                m = np.array(P[b]) @ RI[b]
                out[ix] += (co[ix] @ m.T)[:, :3] * wt[:, None]; tot[ix] += wt
            ok = tot > 1e-6
            low[nm.split("_", 1)[1]] = float((out[ok, 2] / tot[ok]).min())
        vis = {o.name: o.matrix_world.copy() for o in used if o.scale.x > 0.5}
        d = {"P": P, "low": min(low.values()), "bajo": min(low, key=low.get), "vis": vis}
        for s in ("Right", "Left"):
            m = P[s + "Hand"]; r = m.to_3x3(); palm = m.translation + (r @ Vector((0, 1, 0))).normalized() * 0.075
            best = (9.0, "")
            for n, w in vis.items():
                h = TREE[n].find_nearest(w.inverted() @ palm)
                if h[0] is not None and h[3] < best[0]: best = (h[3], n)
            d[s] = best
            fa = P[s + "LowerArm"].to_3x3() @ Vector((0, 1, 0)); hd = r @ Vector((0, 1, 0))
            d["mu" + s] = math.degrees(fa.angle(hd))
        d["wlow"] = min(((PV[n] @ np.array(w.to_3x3()).T + np.array(w.translation))[:, 2].min(), n) for n, w in vis.items()) if vis else (9, "")
        fr.append(d)
    r = {"n": f1, "bucle": bool(act.get("bucle")), "capa": act.get("capa")}
    for s, k in (("Right", "manoD"), ("Left", "manoI")):
        v = [d[s][0] for d in fr]; i = int(np.argmax(v)); r[k] = [round(max(v), 3), i, round(min(v), 3), fr[i][s][1]]
        v = [d["mu" + s] for d in fr]; r["muneca" + k[-1]] = [round(max(v)), int(np.argmax(v))]
    v = [d["low"] for d in fr]; r["suelo"] = [round(max(v), 3), int(np.argmax(v)), round(min(v), 3), int(np.argmin(v)), fr[int(np.argmin(v))]["bajo"]]
    i = min(range(len(fr)), key=lambda i: fr[i]["wlow"][0]); r["arma_suelo"] = [round(float(fr[i]["wlow"][0]), 3), i, fr[i]["wlow"][1]]
    can = {}
    for i, d in enumerate(fr):
        for n in LARGAS:
            if n in d["vis"]:
                x = d["vis"][n].to_3x3() @ Vector((0, -1, 0))
                can.setdefault(n, []).append((round(math.degrees(math.atan2(x.x, -x.y))), round(math.degrees(math.asin(max(-1, min(1, x.z)))))))
    r["canon"] = {n: [v[0], v[len(v) // 2], v[-1]] for n, v in can.items()}
    def dif(a, b):
        h = max(((math.degrees(a["P"][n].to_quaternion().rotation_difference(b["P"][n].to_quaternion()).angle), n) for n in a["P"]), key=lambda t: t[0])
        h = (min(h[0], 360 - h[0]), h[1])
        t = max(((a["P"][n].translation - b["P"][n].translation).length, n) for n in a["P"])
        c = [n for n in a["vis"] if n in b["vis"]]
        p = max([((a["vis"][n].translation - b["vis"][n].translation).length, n) for n in c] or [(0, "")])
        return h, t, p
    ds = [dif(fr[i], fr[i + 1]) for i in range(len(fr) - 1)]
    for j, k in ((0, "giro_hueso"), (1, "salto_hueso"), (2, "salto_pieza")):
        i = max(range(len(ds)), key=lambda i: ds[i][j][0]); r[k] = [round(ds[i][j][0], 3), i, ds[i][j][1]]
    if r["bucle"]:
        c = dif(fr[0], fr[-1]); r["cierre"] = [round(c[0][0], 1), round(c[1][0], 3), round(c[2][0], 3)]
        # Pie de apoyo: recorrido hacia atrás (+Y) de la punta que está más baja en cada fotograma.
        v = []
        for i in range(len(fr) - 1):
            s = min(("Left", "Right"), key=lambda s: fr[i]["P"][s + "Toes"].translation.z)
            a = fr[i]["P"][s + "Toes"].translation; b = fr[i + 1]["P"][s + "Toes"].translation
            v.append(((b.y - a.y) * 30, (b.x - a.x) * 30))
        r["vel_apoyo"] = [round(float(np.mean([x[0] for x in v])), 2), round(float(min(x[0] for x in v)), 2), round(float(max(x[0] for x in v)), 2), round(float(np.mean([x[1] for x in v])), 2)]
    res[act.name] = r
json.dump(res, open(A[1], "w", encoding="utf-8"), ensure_ascii=False)
print("AUDITORIA", A[0].replace("\\", "/").split("/")[-1], len(res), "clips en %.0f s" % (time.time() - T0))
