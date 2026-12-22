"""Validación sin Unity del soldado de referencia (P2-09 / P2-10).

Importa game/Assets/Art/Soldados/SoldadoReferencia.fbx en una escena vacía de
Blender y comprueba lo que se puede comprobar fuera del motor:

- huesos obligatorios de un avatar Humanoid de Unity, con su jerarquía;
- que no haya huesos hoja añadidos por el exportador;
- malla enlazada a la armadura, grupos de vértices = huesos y pesos normalizados;
- clips presentes, fotogramas y duración, y que los ciclos cierren el bucle;
- altura y número de triángulos.

No importa el FBX en Unity ni configura el avatar: eso queda para el editor.

    blender.exe -b --factory-startup -P tools/blender/validar_soldado.py -- <raíz del repositorio>

Escribe docs/evidence/p2-soldados/validacion.json y sale con código 1 si algo falla.
"""

import json
import os
import sys

import bpy

FPS = 30

# Huesos que Unity exige para un avatar Humanoid y su padre esperado.
REQUIRED = {
    "Hips": None,
    "Spine": "Hips",
    "Head": "Neck",
    "LeftUpperLeg": "Hips", "LeftLowerLeg": "LeftUpperLeg", "LeftFoot": "LeftLowerLeg",
    "RightUpperLeg": "Hips", "RightLowerLeg": "RightUpperLeg", "RightFoot": "RightLowerLeg",
    "LeftUpperArm": "LeftShoulder", "LeftLowerArm": "LeftUpperArm", "LeftHand": "LeftLowerArm",
    "RightUpperArm": "RightShoulder", "RightLowerArm": "RightUpperArm", "RightHand": "RightLowerArm",
}
# Opcionales en Humanoid, presentes en este rig.
OPTIONAL = {
    "Chest": "Spine", "UpperChest": "Chest", "Neck": "UpperChest",
    "LeftShoulder": "UpperChest", "RightShoulder": "UpperChest",
    "LeftToes": "LeftFoot", "RightToes": "RightFoot",
}
CLIPS = {
    # nombre: (fotogramas, bucle)
    "Reposo": (60, True),
    "Paso": (32, True),
    "Carrera": (20, True),
    "Giro_Izquierda": (30, False),
    "Giro_Derecha": (30, False),
}
MAX_TRIS = 3000


def clip_name(action_name):
    # El importador nombra las tomas "Objeto|Acción".
    return action_name.split("|")[-1]


def bind(arm, action):
    arm.animation_data.action = action
    ad = arm.animation_data
    if hasattr(ad, "action_suitable_slots"):
        slots = list(ad.action_suitable_slots)
        if slots:
            ad.action_slot = slots[0]


def pose_snapshot(arm):
    return {pb.name: pb.matrix.copy() for pb in arm.pose.bones}


def max_delta(a, b):
    worst = 0.0
    for k in a:
        m = a[k] - b[k]
        worst = max(worst, max(abs(v) for row in m for v in row))
    return worst


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    root = os.path.abspath(argv[0] if argv else os.getcwd())
    fbx = os.path.join(root, "game", "Assets", "Art", "Soldados", "SoldadoReferencia.fbx")
    errors, notes = [], []
    report = {"fbx": os.path.relpath(fbx, root).replace("\\", "/"), "blender": bpy.app.version_string}

    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.render.fps = FPS
    bpy.ops.import_scene.fbx(filepath=fbx, use_anim=True, ignore_leaf_bones=False, automatic_bone_orientation=False)

    arms = [o for o in bpy.data.objects if o.type == "ARMATURE"]
    meshes = [o for o in bpy.data.objects if o.type == "MESH"]
    if len(arms) != 1:
        errors.append("se esperaba 1 armadura, hay %d" % len(arms))
    if len(meshes) != 1:
        errors.append("se esperaba 1 malla, hay %d" % len(meshes))
    arm = arms[0]
    mesh = meshes[0]
    report["armadura"] = arm.name
    report["malla"] = mesh.name

    # --- Huesos -----------------------------------------------------------
    bones = {b.name: (b.parent.name if b.parent else None) for b in arm.data.bones}
    report["huesos"] = bones
    for name, parent in list(REQUIRED.items()) + list(OPTIONAL.items()):
        if name not in bones:
            (errors if name in REQUIRED else notes).append("falta el hueso %s" % name)
        elif bones[name] != parent:
            errors.append("%s cuelga de %s, se esperaba %s" % (name, bones[name], parent))
    extra = sorted(set(bones) - set(REQUIRED) - set(OPTIONAL))
    if extra:
        errors.append("huesos inesperados (¿hojas del exportador?): %s" % ", ".join(extra))
    roots = [n for n, p in bones.items() if p is None]
    if roots != ["Hips"]:
        errors.append("la raíz del esqueleto debe ser solo Hips; hay %s" % roots)

    # --- Malla y pesos ----------------------------------------------------
    mods = [m for m in mesh.modifiers if m.type == "ARMATURE" and m.object == arm]
    if not mods:
        errors.append("la malla no tiene modificador de armadura hacia %s" % arm.name)
    groups = {g.index: g.name for g in mesh.vertex_groups}
    unknown = sorted(set(groups.values()) - set(bones))
    if unknown:
        errors.append("grupos de vértices sin hueso: %s" % unknown)
    unweighted, bad_sum, max_influences = 0, 0, 0
    for v in mesh.data.vertices:
        ws = [g.weight for g in v.groups if g.weight > 0]
        max_influences = max(max_influences, len(ws))
        if not ws:
            unweighted += 1
        elif abs(sum(ws) - 1.0) > 0.01:
            bad_sum += 1
    if unweighted:
        errors.append("%d vértices sin peso" % unweighted)
    if bad_sum:
        errors.append("%d vértices con pesos que no suman 1" % bad_sum)
    if max_influences > 4:
        errors.append("hay vértices con %d influencias (Unity usa 4 por defecto)" % max_influences)
    mesh.data.calc_loop_triangles()
    tris = len(mesh.data.loop_triangles)
    report["triangulos"] = tris
    report["vertices"] = len(mesh.data.vertices)
    report["influencias_max_por_vertice"] = max_influences
    report["materiales"] = [m.name for m in mesh.data.materials]
    if tris > MAX_TRIS:
        errors.append("%d triángulos superan el tope de referencia %d" % (tris, MAX_TRIS))

    # --- Dimensiones en reposo -------------------------------------------
    arm.animation_data_create()
    arm.animation_data.action = None
    for pb in arm.pose.bones:
        pb.matrix_basis.identity()
    bpy.context.view_layer.update()
    dg = bpy.context.evaluated_depsgraph_get()
    ev = mesh.evaluated_get(dg)
    zs = [(ev.matrix_world @ v.co).z for v in ev.data.vertices]
    xs = [(ev.matrix_world @ v.co).x for v in ev.data.vertices]
    height = max(zs) - min(zs)
    report["altura_m"] = round(height, 4)
    report["envergadura_m"] = round(max(xs) - min(xs), 4)
    report["pie_min_z_m"] = round(min(zs), 4)
    report["escala_objetos"] = {o.name: [round(s, 4) for s in o.scale] for o in (arm, mesh)}
    if not 1.70 <= height <= 1.85:
        errors.append("altura %.3f m fuera de 1,70–1,85 m (¿escala?)" % height)
    if abs(min(zs)) > 0.02:
        errors.append("los pies no apoyan en z = 0 (%.3f m)" % min(zs))

    # --- Clips ------------------------------------------------------------
    found = {}
    for act in bpy.data.actions:
        found.setdefault(clip_name(act.name), act)
    report["acciones_importadas"] = sorted(a.name for a in bpy.data.actions)
    clips = {}
    for name, (frames, loop) in CLIPS.items():
        act = found.get(name)
        if act is None:
            errors.append("falta el clip %s" % name)
            continue
        start, end = act.frame_range
        dur_frames = end - start
        info = {
            "accion": act.name,
            "inicio": round(start, 3),
            "fin": round(end, 3),
            "fotogramas": round(dur_frames, 3),
            "segundos": round(dur_frames / FPS, 4),
            "bucle_esperado": loop,
        }
        if abs(dur_frames - frames) > 0.01:
            errors.append("%s dura %.2f fotogramas, se esperaban %d" % (name, dur_frames, frames))
        bind(arm, act)
        scene = bpy.context.scene
        scene.frame_set(int(round(start)))
        a = pose_snapshot(arm)
        change = 0.0
        for q in (0.25, 0.5, 0.75):
            scene.frame_set(int(round(start + dur_frames * q)))
            change = max(change, max_delta(a, pose_snapshot(arm)))
        scene.frame_set(int(round(end)))
        b = pose_snapshot(arm)
        info["cambio_max_en_cuartos"] = round(change, 4)
        info["diferencia_inicio_fin"] = round(max_delta(a, b), 5)
        if info["cambio_max_en_cuartos"] < 1e-3:
            errors.append("%s no mueve ningún hueso" % name)
        if loop and info["diferencia_inicio_fin"] > 1e-3:
            errors.append("%s no cierra el bucle (%.5f)" % (name, info["diferencia_inicio_fin"]))
        if name.startswith("Giro"):
            hips = arm.pose.bones["Hips"]
            scene.frame_set(int(round(end)))
            fwd = hips.matrix.to_3x3() @ arm.data.bones["Hips"].matrix_local.to_3x3().inverted()
            yaw = fwd.to_euler().z
            info["giro_cadera_grados"] = round(yaw * 57.29578, 2)
            target = 90.0 if name.endswith("Izquierda") else -90.0
            if abs(info["giro_cadera_grados"] - target) > 2.0:
                errors.append("%s gira %.1f°, se esperaban %.0f°" % (name, info["giro_cadera_grados"], target))
        clips[name] = info
    report["clips"] = clips
    report["errores"] = errors
    report["notas"] = notes
    report["resultado"] = "CORRECTO" if not errors else "FALLO"

    out = os.path.join(root, "docs", "evidence", "p2-soldados", "validacion.json")
    with open(out, "w", encoding="utf-8") as fh:
        json.dump(report, fh, ensure_ascii=False, indent=2)
    print("VALIDACION", report["resultado"])
    for e in errors:
        print("  ERROR:", e)
    sys.stdout.flush()
    if errors:
        sys.exit(1)


if __name__ == "__main__":
    main()
