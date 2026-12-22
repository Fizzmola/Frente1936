"""P2-09 / P2-10: soldado low-poly de referencia, rig Humanoid y clips básicos.

Diseño original de Frente 1936: no copia ningún modelo, rig ni animación
externos. Todo sale de este script; volver a ejecutarlo regenera los mismos
archivos.

Uso (Blender 5.3.1, sin interfaz):

    blender.exe -b --factory-startup -P tools/blender/soldado_referencia.py -- <raíz del repositorio>

Salidas, relativas a la raíz:

    art/soldados/SoldadoReferencia.blend
    game/Assets/Art/Soldados/SoldadoReferencia.fbx
    docs/evidence/p2-soldados/render_frente.png
    docs/evidence/p2-soldados/render_perfil.png
    docs/evidence/p2-soldados/render_tres_cuartos.png
    docs/evidence/p2-soldados/render_pose_t.png
    docs/evidence/p2-soldados/render_casco_variante.png
    docs/evidence/p2-soldados/generacion.json

Casco: por defecto, cúpula baja y ala ancha y plana (decisión visual del
usuario). Con `--casco-alto` detrás de la raíz (o CASCO_ALTO = True) se
exporta en su lugar la variante de ala corta y cúpula más alta. Las dos se
comparan siempre en render_casco_variante.png.

Convenciones: metros, Z arriba en Blender, el soldado mira hacia -Y y su
izquierda es +X. Pose de reposo del rig: T. Los clips son "en el sitio"
(sin desplazamiento de la raíz); el giro rota la cadera.
"""

import json
import math
import os
import sys

import bmesh
import bpy
from mathutils import Euler, Matrix, Quaternion, Vector

FPS = 30

# Variante de casco seleccionable; apagada por defecto.
CASCO_ALTO = False

# ---------------------------------------------------------------------------
# Proporciones (varón adulto de 1,76 m sin casco; ~7,6 cabezas)
# ---------------------------------------------------------------------------
HIP_Z = 0.95          # articulación de la cadera (cabeza del hueso Hips)
LEG_X = 0.095         # separación de cada cadera respecto al centro
KNEE_Z = 0.51
ANKLE_Z = 0.095
SHOULDER_Z = 1.435
SHOULDER_X = 0.19     # biacromial ~0,38 m
ELBOW_X = 0.475       # húmero ~0,29 m
WRIST_X = 0.735       # antebrazo ~0,26 m
HAND_END_X = 0.92     # mano ~0,185 m

# Paleta tomada de BattlefieldView.Dress (uniforme caqui del Ejército Popular).
COLORS = {
    "Guerrera": (0.46, 0.40, 0.27),
    "Pantalon": (0.36, 0.32, 0.22),
    "Polainas": (0.40, 0.36, 0.26),
    "Botas": (0.20, 0.14, 0.09),
    "Piel": (0.80, 0.60, 0.46),
    "Cuero": (0.33, 0.22, 0.13),
    "Casco": (0.36, 0.36, 0.30),
    "Lona": (0.42, 0.36, 0.24),
    "Pelo": (0.10, 0.07, 0.05),
}
MATERIAL_ORDER = list(COLORS.keys())

# ---------------------------------------------------------------------------
# Huesos: nombres que Unity reconoce al configurar un avatar Humanoid.
# (cabeza, cola, padre)
# ---------------------------------------------------------------------------
def bone_table():
    t = {
        "Hips": ((0, 0, HIP_Z), (0, 0, 1.05), None),
        "Spine": ((0, 0, 1.05), (0, 0, 1.19), "Hips"),
        "Chest": ((0, 0, 1.19), (0, 0, 1.34), "Spine"),
        "UpperChest": ((0, 0, 1.34), (0, 0, 1.47), "Chest"),
        "Neck": ((0, -0.005, 1.47), (0, -0.01, 1.565), "UpperChest"),
        "Head": ((0, -0.01, 1.565), (0, -0.01, 1.76), "Neck"),
    }
    for side, s in (("Left", 1.0), ("Right", -1.0)):
        t[side + "Shoulder"] = ((0.035 * s, -0.005, 1.425), (SHOULDER_X * s, 0, SHOULDER_Z), "UpperChest")
        # Codo ligeramente atrasado y rodilla adelantada: marcan el sentido de flexión.
        t[side + "UpperArm"] = ((SHOULDER_X * s, 0, SHOULDER_Z), (ELBOW_X * s, 0.008, SHOULDER_Z), side + "Shoulder")
        t[side + "LowerArm"] = ((ELBOW_X * s, 0.008, SHOULDER_Z), (WRIST_X * s, 0, SHOULDER_Z), side + "UpperArm")
        t[side + "Hand"] = ((WRIST_X * s, 0, SHOULDER_Z), (HAND_END_X * s, 0, SHOULDER_Z), side + "LowerArm")
        t[side + "UpperLeg"] = ((LEG_X * s, 0, 0.93), (LEG_X * s, -0.01, KNEE_Z), "Hips")
        t[side + "LowerLeg"] = ((LEG_X * s, -0.01, KNEE_Z), (LEG_X * s, 0, ANKLE_Z), side + "UpperLeg")
        t[side + "Foot"] = ((LEG_X * s, 0, ANKLE_Z), (LEG_X * s, -0.125, 0.03), side + "LowerLeg")
        t[side + "Toes"] = ((LEG_X * s, -0.125, 0.03), (LEG_X * s, -0.2, 0.03), side + "Foot")
    return t


BONE_ORDER = [
    "Hips", "Spine", "Chest", "UpperChest", "Neck", "Head",
    "LeftShoulder", "LeftUpperArm", "LeftLowerArm", "LeftHand",
    "RightShoulder", "RightUpperArm", "RightLowerArm", "RightHand",
    "LeftUpperLeg", "LeftLowerLeg", "LeftFoot", "LeftToes",
    "RightUpperLeg", "RightLowerLeg", "RightFoot", "RightToes",
]


# ---------------------------------------------------------------------------
# Construcción de malla
# ---------------------------------------------------------------------------
class MeshBuilder:
    def __init__(self):
        self.verts = []
        self.weights = []
        self.faces = []
        self.mats = []

    def _add(self, co, w):
        self.verts.append(tuple(co))
        self.weights.append(dict(w))
        return len(self.verts) - 1

    def loft(self, rings, sides, axis="Z", caps=(True, True), mats=None, offset=0.0):
        """rings: [(centro, r1, r2, pesos)]. axis Z: r1 en X, r2 en Y. axis X: r1 en Y, r2 en Z."""
        idx = []
        for center, r1, r2, w in rings:
            c = Vector(center)
            ring = []
            for i in range(sides):
                a = 2 * math.pi * (i + offset) / sides
                if axis == "Z":
                    d = Vector((math.cos(a) * r1, math.sin(a) * r2, 0))
                else:
                    d = Vector((0, math.cos(a) * r1, math.sin(a) * r2))
                ring.append(self._add(c + d, w))
            idx.append(ring)
        for k in range(len(idx) - 1):
            m = mats[k] if mats else "Guerrera"
            a, b = idx[k], idx[k + 1]
            for i in range(sides):
                j = (i + 1) % sides
                self.faces.append((a[i], a[j], b[j], b[i]))
                self.mats.append(m)
        if caps[0]:
            self.faces.append(tuple(reversed(idx[0])))
            self.mats.append(mats[0] if mats else "Guerrera")
        if caps[1]:
            self.faces.append(tuple(idx[-1]))
            self.mats.append(mats[-1] if mats else "Guerrera")

    def box(self, center, size, w, mat, rot=(0, 0, 0), taper=1.0):
        """Caja; taper < 1 estrecha la cara superior (+Z)."""
        cx, cy, cz = center
        sx, sy, sz = (s / 2 for s in size)
        r = Euler(rot).to_matrix()
        ids = []
        for z in (-1, 1):
            k = taper if z > 0 else 1.0
            for y in (-1, 1):
                for x in (-1, 1):
                    p = r @ Vector((x * sx * k, y * sy * k, z * sz))
                    ids.append(self._add((cx + p.x, cy + p.y, cz + p.z), w))
        quads = [(0, 2, 3, 1), (4, 5, 7, 6), (0, 1, 5, 4), (2, 6, 7, 3), (0, 4, 6, 2), (1, 3, 7, 5)]
        for q in quads:
            self.faces.append(tuple(ids[i] for i in q))
            self.mats.append(mat)

    def ellipsoid(self, center, radii, w, mat, seg=8, rings=6, zmin=-1.0):
        """Elipsoide UV de baja resolución; zmin > -1 recorta la parte inferior (casco)."""
        cx, cy, cz = center
        rx, ry, rz = radii
        top = self._add((cx, cy, cz + rz), w)
        start = math.asin(max(-1.0, min(1.0, zmin))) if zmin > -1 else -math.pi / 2
        bands = []
        for i in range(1, rings):
            t = i / rings
            lat = math.pi / 2 - t * (math.pi / 2 - start)
            ring = []
            for j in range(seg):
                a = 2 * math.pi * j / seg
                ring.append(self._add((cx + math.cos(lat) * math.cos(a) * rx,
                                       cy + math.cos(lat) * math.sin(a) * ry,
                                       cz + math.sin(lat) * rz), w))
            bands.append(ring)
        for j in range(seg):
            k = (j + 1) % seg
            self.faces.append((top, bands[0][j], bands[0][k]))
            self.mats.append(mat)
        for b in range(len(bands) - 1):
            a1, a2 = bands[b], bands[b + 1]
            for j in range(seg):
                k = (j + 1) % seg
                self.faces.append((a1[j], a2[j], a2[k], a1[k]))
                self.mats.append(mat)
        if zmin > -1:
            self.faces.append(tuple(reversed(bands[-1])))
            self.mats.append(mat)
        else:
            bottom = self._add((cx, cy, cz - rz), w)
            last = bands[-1]
            for j in range(seg):
                k = (j + 1) % seg
                self.faces.append((bottom, last[k], last[j]))
                self.mats.append(mat)


def add_helmet(m, w, alto):
    if not alto:
        # Por defecto: cúpula baja y ala ancha y plana. Forma elegida por el usuario; no cambiarla.
        m.ellipsoid((0, -0.004, 1.698), (0.108, 0.124, 0.098), w, "Casco", seg=12, rings=5, zmin=0.0)
        m.loft([
            ((0, -0.004, 1.688), 0.132, 0.148, w),
            ((0, -0.004, 1.700), 0.128, 0.144, w),
        ], 12, mats=["Casco"])
    else:
        # Variante: cúpula más alta que baja hasta las sienes y ala corta, apenas un reborde.
        m.ellipsoid((0, -0.006, 1.676), (0.101, 0.118, 0.128), w, "Casco", seg=12, rings=6, zmin=0.0)
        m.loft([
            ((0, -0.006, 1.669), 0.113, 0.131, w),
            ((0, -0.006, 1.681), 0.108, 0.126, w),
        ], 12, mats=["Casco"])


def build_soldier_mesh(casco_alto=False):
    m = MeshBuilder()
    H = {"Hips": 1}
    # Tronco: de la entrepierna al cuello. Guerrera por encima de la cadera.
    m.loft([
        ((0, 0.0, 0.83), 0.135, 0.09, H),
        ((0, 0.0, 0.95), 0.178, 0.112, H),
        ((0, 0.0, 1.05), 0.168, 0.108, {"Hips": 0.5, "Spine": 0.5}),
        ((0, -0.004, 1.19), 0.172, 0.114, {"Spine": 0.5, "Chest": 0.5}),
        ((0, -0.012, 1.31), 0.188, 0.124, {"Chest": 1}),
        ((0, -0.006, 1.40), 0.196, 0.118, {"Chest": 0.3, "UpperChest": 0.7}),
        ((0, 0.0, 1.475), 0.165, 0.095, {"UpperChest": 0.8, "Neck": 0.2}),
    ], 10, mats=["Pantalon", "Guerrera", "Guerrera", "Guerrera", "Guerrera", "Guerrera"])
    # Faldón de la guerrera (sobre el pantalón) y cinturón.
    m.loft([
        ((0, 0.0, 0.875), 0.19, 0.124, H),
        ((0, 0.0, 1.0), 0.18, 0.115, H),
    ], 10, mats=["Guerrera"])
    m.loft([
        ((0, 0.0, 1.025), 0.176, 0.116, {"Hips": 0.6, "Spine": 0.4}),
        ((0, 0.0, 1.07), 0.174, 0.115, {"Hips": 0.4, "Spine": 0.6}),
    ], 10, mats=["Cuero"])
    # Cuello, cuello de la guerrera y cabeza.
    m.loft([
        ((0, -0.005, 1.45), 0.058, 0.06, {"UpperChest": 0.5, "Neck": 0.5}),
        ((0, -0.008, 1.52), 0.056, 0.058, {"Neck": 1}),
        ((0, -0.010, 1.58), 0.050, 0.054, {"Neck": 0.3, "Head": 0.7}),
    ], 8, mats=["Piel", "Piel"])
    m.loft([
        ((0, -0.004, 1.465), 0.078, 0.074, {"UpperChest": 0.6, "Neck": 0.4}),
        ((0, -0.006, 1.52), 0.068, 0.066, {"Neck": 1}),
    ], 8, mats=["Guerrera"])
    hd = {"Head": 1}
    m.ellipsoid((0, -0.012, 1.648), (0.078, 0.096, 0.112), hd, "Piel", seg=10, rings=7)
    # Mandíbula metida en la elipse de la cabeza: a z ≈ 1,56 la cara está en y ≈ -0,07,
    # así que la caja no debe pasar de ahí (antes sobresalía ~3,5 cm por delante de la boca).
    m.box((0, -0.028, 1.565), (0.09, 0.075, 0.055), hd, "Piel", taper=0.9)
    m.box((0, -0.108, 1.637), (0.024, 0.03, 0.045), hd, "Piel", rot=(0.2, 0, 0))  # nariz
    for s in (1, -1):
        m.box((0.079 * s, -0.008, 1.64), (0.018, 0.035, 0.05), hd, "Piel")       # orejas
    m.box((0, 0.045, 1.66), (0.15, 0.06, 0.09), hd, "Pelo")                      # nuca
    # Casco de acero genérico, diseño propio (ver add_helmet).
    add_helmet(m, hd, casco_alto)

    for side, s in (("Left", 1.0), ("Right", -1.0)):
        UL, LL, FT, TO = side + "UpperLeg", side + "LowerLeg", side + "Foot", side + "Toes"
        x = LEG_X * s
        # Pierna: pantalón bombacho hasta la rodilla y polainas de tela.
        m.loft([
            ((x, 0.0, 0.97), 0.085, 0.095, {"Hips": 1}),
            ((x, 0.0, 0.86), 0.088, 0.094, {"Hips": 0.3, UL: 0.7}),
            ((x, -0.004, 0.70), 0.080, 0.084, {UL: 1}),
            ((x, -0.010, 0.53), 0.060, 0.064, {UL: 0.5, LL: 0.5}),
            ((x, -0.008, 0.45), 0.056, 0.062, {LL: 1}),
            ((x, 0.004, 0.31), 0.051, 0.057, {LL: 1}),
            ((x, 0.0, 0.15), 0.041, 0.046, {LL: 1}),
            ((x, 0.0, 0.10), 0.041, 0.046, {LL: 0.5, FT: 0.5}),
        ], 8, mats=["Pantalon", "Pantalon", "Pantalon", "Polainas", "Polainas", "Polainas", "Polainas"])
        # Bota: talón y empeine al pie, puntera a los dedos.
        m.box((x, -0.02, 0.06), (0.098, 0.16, 0.12), {FT: 1}, "Botas", taper=0.85)
        m.box((x, -0.155, 0.04), (0.096, 0.11, 0.08), {TO: 1}, "Botas", taper=0.8)
        m.box((x, -0.06, 0.008), (0.104, 0.28, 0.016), {FT: 0.6, TO: 0.4}, "Cuero")  # suela

        SH, UA, LA, HA = side + "Shoulder", side + "UpperArm", side + "LowerArm", side + "Hand"
        # Brazo en T a lo largo de X.
        m.loft([
            ((0.11 * s, 0.0, 1.43), 0.065, 0.06, {"UpperChest": 0.5, SH: 0.5}),
            ((SHOULDER_X * s, 0.0, 1.432), 0.062, 0.064, {SH: 0.4, UA: 0.6}),
            ((0.33 * s, 0.004, SHOULDER_Z), 0.052, 0.054, {UA: 1}),
            ((ELBOW_X * s, 0.008, SHOULDER_Z), 0.045, 0.046, {UA: 0.5, LA: 0.5}),
            ((0.60 * s, 0.004, SHOULDER_Z), 0.043, 0.042, {LA: 1}),
            ((0.715 * s, 0.0, SHOULDER_Z), 0.036, 0.034, {LA: 1}),
            ((0.725 * s, 0.0, SHOULDER_Z), 0.029, 0.026, {LA: 0.6, HA: 0.4}),
            ((0.75 * s, 0.0, SHOULDER_Z), 0.029, 0.025, {LA: 0.3, HA: 0.7}),
        ], 8, axis="X", mats=["Guerrera", "Guerrera", "Guerrera", "Guerrera", "Guerrera", "Guerrera", "Piel"])
        # Mano plana, palma abajo, con pulgar adelantado.
        m.box((0.835 * s, -0.004, SHOULDER_Z - 0.004), (0.16, 0.072, 0.034), {HA: 1}, "Piel")
        m.box((0.785 * s, -0.052, SHOULDER_Z - 0.01), (0.055, 0.022, 0.022), {HA: 1}, "Piel", rot=(0, 0, -0.5 * s))
        # Charreteras de hombro (tela de la guerrera).
        m.box((0.15 * s, 0.0, 1.475), (0.1, 0.06, 0.012), {SH: 1}, "Guerrera")

    # Equipo: cartucheras, correaje en Y, cantimplora, morral y macuto.
    belt = {"Hips": 0.5, "Spine": 0.5}
    for s in (1, -1):
        m.box((0.085 * s, -0.122, 1.06), (0.09, 0.04, 0.066), belt, "Cuero")
        # Profundidades calculadas sobre la elipse del tronco a x = 0,09 m para que el cuero no flote.
        m.box((0.06 * s, -0.128, 1.30), (0.06, 0.012, 0.07), {"Chest": 1}, "Guerrera")    # bolsillos de pecho
        m.box((0.09 * s, -0.104, 1.135), (0.03, 0.012, 0.13), {"Spine": 0.6, "Chest": 0.4}, "Cuero")  # tirantes delanteros
        m.box((0.09 * s, -0.121, 1.26), (0.03, 0.012, 0.13), {"Chest": 1}, "Cuero")
        m.box((0.09 * s, -0.115, 1.385), (0.03, 0.012, 0.13), {"Chest": 0.3, "UpperChest": 0.7}, "Cuero")
        m.box((0.09 * s, 0.102, 1.25), (0.03, 0.012, 0.36), {"Chest": 1}, "Cuero")       # tirantes traseros
        m.box((0.09 * s, 0.0, 1.468), (0.032, 0.21, 0.012), {"UpperChest": 1}, "Cuero")  # sobre el hombro
    m.ellipsoid((0.175, 0.03, 0.98), (0.03, 0.055, 0.075), {"Hips": 1}, "Lona", seg=8, rings=4)   # cantimplora
    m.box((-0.165, 0.06, 0.98), (0.05, 0.15, 0.15), {"Hips": 1}, "Lona", taper=0.9)               # morral
    m.box((0.0, 0.16, 1.27), (0.26, 0.085, 0.25), {"Chest": 0.6, "UpperChest": 0.4}, "Lona", taper=0.92)  # macuto
    # Manta enrollada sobre el macuto, a lo ancho (eje X).
    m.loft([
        ((-0.15, 0.16, 1.425), 0.038, 0.038, {"UpperChest": 1}),
        ((0.15, 0.16, 1.425), 0.038, 0.038, {"UpperChest": 1}),
    ], 6, axis="X", mats=["Lona"])
    return m


# ---------------------------------------------------------------------------
# Escena
# ---------------------------------------------------------------------------
def make_materials():
    mats = {}
    for name in MATERIAL_ORDER:
        r, g, b = COLORS[name]
        mat = bpy.data.materials.new("Soldado_" + name)
        mat.diffuse_color = (r, g, b, 1.0)
        mat.roughness = 0.9
        mat.use_nodes = True
        bsdf = mat.node_tree.nodes.get("Principled BSDF")
        if bsdf is not None:
            bsdf.inputs["Base Color"].default_value = (r, g, b, 1.0)
            bsdf.inputs["Roughness"].default_value = 0.9
        mats[name] = mat
    return mats


def build_armature():
    table = bone_table()
    arm_data = bpy.data.armatures.new("SoldadoRig")
    arm_obj = bpy.data.objects.new("Soldado", arm_data)
    bpy.context.scene.collection.objects.link(arm_obj)
    bpy.context.view_layer.objects.active = arm_obj
    arm_obj.select_set(True)
    bpy.ops.object.mode_set(mode="EDIT")
    eb = arm_data.edit_bones
    for name in BONE_ORDER:
        head, tail, parent = table[name]
        b = eb.new(name)
        b.head = head
        b.tail = tail
        b.roll = 0.0
        if parent:
            b.parent = eb[parent]
            b.use_connect = False
    bpy.ops.object.mode_set(mode="OBJECT")
    arm_data.display_type = "STICK"
    return arm_obj


def build_mesh_object(arm_obj, mats, casco_alto=False, name="SoldadoReferencia"):
    mb = build_soldier_mesh(casco_alto)
    me = bpy.data.meshes.new(name + "Malla")
    me.from_pydata(mb.verts, [], mb.faces)
    me.update()
    for name in MATERIAL_ORDER:
        me.materials.append(mats[name])
    for poly, mname in zip(me.polygons, mb.mats):
        poly.material_index = MATERIAL_ORDER.index(mname)
        poly.use_smooth = False
    bm = bmesh.new()
    bm.from_mesh(me)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(me)
    bm.free()
    obj = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(obj)
    groups = {n: obj.vertex_groups.new(name=n) for n in BONE_ORDER}
    for vi, w in enumerate(mb.weights):
        total = sum(w.values())
        for bone, val in w.items():
            groups[bone].add([vi], val / total, "REPLACE")
    obj.parent = arm_obj
    mod = obj.modifiers.new("Armature", "ARMATURE")
    mod.object = arm_obj
    return obj


# ---------------------------------------------------------------------------
# Animación
# ---------------------------------------------------------------------------
def rx(d):
    return Quaternion((1, 0, 0), math.radians(d))


def ry(d):
    return Quaternion((0, 1, 0), math.radians(d))


def rz(d):
    return Quaternion((0, 0, 1), math.radians(d))


class Poser:
    """Escribe rotaciones expresadas en ejes de la armadura en reposo (ver README)."""

    def __init__(self, arm_obj):
        self.obj = arm_obj
        self.rest = {b.name: b.matrix_local.to_3x3() for b in arm_obj.data.bones}
        for pb in arm_obj.pose.bones:
            pb.rotation_mode = "QUATERNION"

    def clear(self):
        for pb in self.obj.pose.bones:
            pb.rotation_quaternion = Quaternion()
            pb.location = Vector()

    def rot(self, bone, q):
        r = self.rest[bone]
        local = (r.inverted() @ q.to_matrix() @ r).to_quaternion()
        self.obj.pose.bones[bone].rotation_quaternion = local

    def move(self, bone, delta):
        r = self.rest[bone]
        self.obj.pose.bones[bone].location = r.inverted() @ Vector(delta)

    def key(self, frame):
        for pb in self.obj.pose.bones:
            pb.keyframe_insert("rotation_quaternion", frame=frame, group=pb.name)
            if pb.name == "Hips":
                pb.keyframe_insert("location", frame=frame, group=pb.name)


def arms_down(p, swing_l=0.0, swing_r=0.0, elbow=10.0, down=74.0, out=0.0):
    """Brazos colgando. swing > 0 lleva el brazo hacia delante (-Y)."""
    p.rot("LeftShoulder", ry(4))
    p.rot("RightShoulder", ry(-4))
    p.rot("LeftUpperArm", rx(-swing_l) @ ry(down - out))
    p.rot("RightUpperArm", rx(-swing_r) @ ry(-(down - out)))
    p.rot("LeftLowerArm", rz(-elbow))
    p.rot("RightLowerArm", rz(elbow))
    p.rot("LeftHand", rx(-4))
    p.rot("RightHand", rx(-4))


def legs(p, side, thigh, knee, foot, toes=0.0, abduct=0.0):
    """thigh > 0 adelanta el muslo; knee > 0 flexiona; foot > 0 levanta la punta."""
    s = 1 if side == "Left" else -1
    p.rot(side + "UpperLeg", rx(-thigh) @ ry(-abduct * s))
    p.rot(side + "LowerLeg", rx(knee))
    p.rot(side + "Foot", rx(-foot))
    p.rot(side + "Toes", rx(toes))


def make_action(arm_obj, name, frames, pose_fn, cyclic):
    action = bpy.data.actions.new(name)
    action.use_fake_user = True
    arm_obj.animation_data_create()
    arm_obj.animation_data.action = action
    p = Poser(arm_obj)
    for f in range(frames + 1):
        p.clear()
        pose_fn(p, f / frames)
        p.key(f)
    action.use_frame_range = True
    action.frame_start = 0
    action.frame_end = frames
    action.use_cyclic = cyclic
    return action


def pose_reposo(p, t):
    w = 2 * math.pi * t
    p.move("Hips", (0, 0, -0.008 + 0.004 * math.sin(w)))
    p.rot("Spine", rx(1.5))
    p.rot("Chest", rx(-1.2 * math.sin(w)))
    p.rot("UpperChest", rx(-0.8 * math.sin(w)))
    p.rot("Neck", rx(2))
    p.rot("Head", rz(2.5 * math.sin(w)) @ rx(-1))
    arms_down(p, swing_l=2 + 1.0 * math.sin(w), swing_r=2 + 1.0 * math.sin(w), elbow=12)
    for side in ("Left", "Right"):
        legs(p, side, thigh=1.5, knee=4, foot=2.5, abduct=3)


def gait(p, t, run):
    w = 2 * math.pi * t
    sl = math.sin(w)
    cl = math.cos(w)
    if run:
        thigh_c, thigh_a, knee_base, knee_amp = 12, 36, 18, 85
        lean, bob, elbow, arm_amp, arm_c, yaw = 10, 0.035, 85, 32, 10, 6
        drop = -0.05
    else:
        thigh_c, thigh_a, knee_base, knee_amp = 7, 18, 4, 38
        lean, bob, elbow, arm_amp, arm_c, yaw = 3, 0.018, 16, 14, 2, 4
        drop = -0.02
    # Dos rebotes por ciclo: abajo en el apoyo doble, arriba en el apoyo simple.
    p.move("Hips", (0, 0, drop + bob * -math.cos(2 * w)))
    p.rot("Hips", rz(yaw * sl) @ rx(lean * 0.4))
    p.rot("Spine", rz(-yaw * 0.6 * sl) @ rx(lean * 0.4))
    p.rot("Chest", rz(-yaw * 0.6 * sl) @ rx(lean * 0.2))
    p.rot("Neck", rx(-lean * 0.5))
    p.rot("Head", rz(-yaw * 0.3 * sl) @ rx(-lean * 0.3))
    for side, phase in (("Left", 1.0), ("Right", -1.0)):
        s = phase * sl
        c = phase * cl
        # El muslo adelantado (s > 0) llega a +thigh_a; atrás, a -thigh_a·0.6.
        thigh = thigh_a * s if s > 0 else thigh_a * 0.6 * s
        thigh += thigh_c * 0.3
        swing = max(0.0, c)          # fase de vuelo: la pierna avanza
        knee = knee_base + knee_amp * swing ** 1.4
        if run and s < 0:
            knee += 10 * -s           # impulso trasero
        # Pie casi paralelo al suelo (punta arriba = muslo − rodilla + pie), dentro del rango del tobillo.
        foot = max(-25.0, min(18.0, knee - thigh)) + 8 * max(0.0, s - 0.6) / 0.4
        toes = 18 * max(0.0, -s) * (1 - swing) if not run else 22 * max(0.0, -s)
        legs(p, side, thigh, knee, foot, toes)
    arms_down(p, swing_l=arm_c - arm_amp * sl, swing_r=arm_c + arm_amp * sl, elbow=elbow, down=72 if not run else 66)


def pose_paso(p, t):
    gait(p, t, run=False)


def pose_carrera(p, t):
    gait(p, t, run=True)


def smooth(x):
    x = max(0.0, min(1.0, x))
    return x * x * (3 - 2 * x)


def pose_giro(direction):
    def fn(p, t):
        ang = 90.0 * smooth(t) * direction
        p.move("Hips", (0, 0, -0.012 - 0.012 * math.sin(math.pi * t)))
        p.rot("Hips", rz(ang))
        lead = 10 * math.sin(math.pi * min(1.0, t * 1.6)) * direction
        p.rot("Neck", rz(lead * 0.5))
        p.rot("Head", rz(lead * 0.5))
        p.rot("Spine", rz(lead * 0.3) @ rx(1.5))
        first = "Left" if direction > 0 else "Right"
        second = "Right" if direction > 0 else "Left"
        for side, a, b in ((first, 0.0, 0.5), (second, 0.45, 0.95)):
            k = 0.0
            if a <= t <= b:
                k = math.sin(math.pi * (t - a) / (b - a))
            legs(p, side, thigh=1.5 + 22 * k, knee=4 + 40 * k, foot=2.5 + 12 * k, abduct=3)
        sway = 4 * math.sin(math.pi * t)
        arms_down(p, swing_l=2 + sway * direction, swing_r=2 - sway * direction, elbow=14)
    return fn


CLIPS = [
    # nombre, fotogramas a 30 fps, función, bucle
    ("Reposo", 60, pose_reposo, True),
    ("Paso", 32, pose_paso, True),        # 1,067 s por zancada doble (~1,3 m/s con paso de 0,7 m)
    ("Carrera", 20, pose_carrera, True),  # 0,667 s por zancada doble
    ("Giro_Izquierda", 30, pose_giro(1.0), False),
    ("Giro_Derecha", 30, pose_giro(-1.0), False),
]


# ---------------------------------------------------------------------------
# Render
# ---------------------------------------------------------------------------
def setup_render(scene):
    scene.render.engine = "BLENDER_WORKBENCH"
    shading = scene.display.shading
    shading.light = "STUDIO"
    shading.color_type = "MATERIAL"
    shading.show_shadows = True
    shading.show_cavity = False
    scene.display.shadow_focus = 0.2
    scene.render.resolution_x = 900
    scene.render.resolution_y = 1200
    scene.render.resolution_percentage = 100
    scene.render.film_transparent = False
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.compression = 100
    if scene.world is None:
        scene.world = bpy.data.worlds.new("Fondo")
    scene.world.color = (0.62, 0.64, 0.66)
    coll = bpy.data.collections.new("Render")
    scene.collection.children.link(coll)
    ground_me = bpy.data.meshes.new("Suelo")
    ground_me.from_pydata([(-3, -3, 0), (3, -3, 0), (3, 3, 0), (-3, 3, 0)], [], [(0, 1, 2, 3)])
    gmat = bpy.data.materials.new("Render_Suelo")
    gmat.diffuse_color = (0.55, 0.5, 0.42, 1)
    ground_me.materials.append(gmat)
    ground = bpy.data.objects.new("Suelo", ground_me)
    coll.objects.link(ground)
    cam_data = bpy.data.cameras.new("Camara")
    cam_data.lens = 85
    cam = bpy.data.objects.new("Camara", cam_data)
    coll.objects.link(cam)
    scene.camera = cam
    return cam


def aim(cam, yaw_deg, dist=6.4, height=1.0, target_z=0.9):
    a = math.radians(yaw_deg)
    # yaw 0: delante del soldado (en -Y).
    pos = Vector((math.sin(a) * dist, -math.cos(a) * dist, height))
    cam.location = pos
    direction = Vector((0, 0, target_z)) - pos
    cam.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()


def render_helmet_choice(scene, cam, arm_obj, mesh_obj, mats, casco_alto, ev, root):
    """Dos primeros planos en tres cuartos unidos en una imagen; la variante no se guarda."""
    import tempfile
    import numpy as np
    other = build_mesh_object(arm_obj, mats, not casco_alto, name="SoldadoCascoComparacion")
    w, h = 700, 800
    old = (scene.render.resolution_x, scene.render.resolution_y)
    scene.render.resolution_x, scene.render.resolution_y = w, h
    aim(cam, 35, dist=3.0, height=1.75, target_z=1.42)
    tmp = tempfile.mkdtemp(prefix="casco_")
    panels = []
    # Orden fijo: por defecto (ala ancha) a la izquierda, variante alta a la derecha.
    for alto in (False, True):
        show = other if alto != casco_alto else mesh_obj
        hide = mesh_obj if show is other else other
        show.hide_render, hide.hide_render = False, True
        path = os.path.join(tmp, "casco_%d.png" % alto)
        scene.render.filepath = path
        bpy.ops.render.render(write_still=True)
        img = bpy.data.images.load(path)
        px = np.empty(w * h * 4, dtype=np.float32)
        img.pixels.foreach_get(px)
        panels.append(px.reshape((h, w, 4)))
        bpy.data.images.remove(img)
    sheet = np.concatenate(panels, axis=1)
    out_img = bpy.data.images.new("casco_variante", w * 2, h, alpha=True)
    out_img.pixels.foreach_set(sheet.ravel())
    out = os.path.join(ev, "render_casco_variante.png")
    out_img.save_render(out, scene=scene)
    bpy.data.images.remove(out_img)
    me = other.data
    bpy.data.objects.remove(other)
    bpy.data.meshes.remove(me)
    mesh_obj.hide_render = False
    scene.render.resolution_x, scene.render.resolution_y = old
    return os.path.relpath(out, root).replace("\\", "/")


# ---------------------------------------------------------------------------
def triangle_count(obj):
    me = obj.data
    me.calc_loop_triangles()
    return len(me.loop_triangles)


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    casco_alto = CASCO_ALTO or "--casco-alto" in argv
    argv = [a for a in argv if a != "--casco-alto"]
    root = os.path.abspath(argv[0] if argv else os.getcwd())
    blend_path = os.path.join(root, "art", "soldados", "SoldadoReferencia.blend")
    fbx_path = os.path.join(root, "game", "Assets", "Art", "Soldados", "SoldadoReferencia.fbx")
    ev = os.path.join(root, "docs", "evidence", "p2-soldados")
    for d in (os.path.dirname(blend_path), os.path.dirname(fbx_path), ev):
        os.makedirs(d, exist_ok=True)

    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.render.fps = FPS
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0

    mats = make_materials()
    arm_obj = build_armature()
    mesh_obj = build_mesh_object(arm_obj, mats, casco_alto)

    actions = []
    for name, frames, fn, cyclic in CLIPS:
        actions.append(make_action(arm_obj, name, frames, fn, cyclic))
    # La acción activa queda vacía: el FBX lleva todas como tomas separadas.
    arm_obj.animation_data.action = None
    for pb in arm_obj.pose.bones:
        pb.rotation_quaternion = Quaternion()
        pb.location = Vector()
    bpy.context.view_layer.update()

    tris = triangle_count(mesh_obj)

    # FBX para Unity: ejes por defecto (-Z adelante, Y arriba), escala aplicada.
    bpy.ops.object.select_all(action="DESELECT")
    arm_obj.select_set(True)
    mesh_obj.select_set(True)
    bpy.context.view_layer.objects.active = arm_obj
    bpy.ops.export_scene.fbx(
        filepath=fbx_path,
        use_selection=True,
        object_types={"ARMATURE", "MESH"},
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_ALL",
        axis_forward="-Z",
        axis_up="Y",
        use_mesh_modifiers=False,
        mesh_smooth_type="FACE",
        use_armature_deform_only=True,
        add_leaf_bones=False,
        primary_bone_axis="Y",
        secondary_bone_axis="X",
        bake_anim=True,
        bake_anim_use_all_bones=True,
        bake_anim_use_nla_strips=False,
        bake_anim_use_all_actions=True,
        bake_anim_force_startend_keying=True,
        bake_anim_step=1.0,
        bake_anim_simplify_factor=0.0,
        path_mode="STRIP",
    )

    cam = setup_render(scene)
    renders = {}
    arm_obj.animation_data.action = bpy.data.actions["Reposo"]
    if hasattr(arm_obj.animation_data, "action_suitable_slots"):
        slots = list(arm_obj.animation_data.action_suitable_slots)
        if slots:
            arm_obj.animation_data.action_slot = slots[0]
    scene.frame_set(0)
    for label, yaw in (("frente", 0), ("perfil", 90), ("tres_cuartos", 35)):
        aim(cam, yaw)
        out = os.path.join(ev, "render_%s.png" % label)
        scene.render.filepath = out
        bpy.ops.render.render(write_still=True)
        renders[label] = os.path.relpath(out, root).replace("\\", "/")
    # Comparación de cascos: izquierda, el que se exporta por defecto; derecha, la variante.
    renders["casco_variante"] = render_helmet_choice(scene, cam, arm_obj, mesh_obj, mats, casco_alto, ev, root)
    # Pose de reposo del rig (T) para revisar el esqueleto.
    arm_obj.animation_data.action = None
    for pb in arm_obj.pose.bones:
        pb.rotation_quaternion = Quaternion()
        pb.location = Vector()
    scene.frame_set(0)
    arm_obj.show_in_front = True
    scene.render.resolution_x = 1400
    scene.render.resolution_y = 1000
    aim(cam, 0, dist=8.2, height=1.0, target_z=0.95)
    out = os.path.join(ev, "render_pose_t.png")
    scene.render.filepath = out
    bpy.ops.render.render(write_still=True)
    renders["pose_t"] = os.path.relpath(out, root).replace("\\", "/")

    bpy.context.preferences.filepaths.save_version = 0  # sin copia .blend1
    bpy.ops.wm.save_as_mainfile(filepath=blend_path, compress=True)

    coords = [mesh_obj.matrix_world @ v.co for v in mesh_obj.data.vertices]
    info = {
        "blender": bpy.app.version_string,
        "triangulos": tris,
        "vertices": len(mesh_obj.data.vertices),
        "casco": "alto (variante)" if casco_alto else "ala ancha (por defecto)",
        "materiales": MATERIAL_ORDER,
        "altura_m": round(max(c.z for c in coords) - min(c.z for c in coords), 4),
        "anchura_brazos_m": round(max(c.x for c in coords) - min(c.x for c in coords), 4),
        "huesos": BONE_ORDER,
        "clips": {n: {"fotogramas": f, "segundos": round(f / FPS, 4), "bucle": c} for n, f, _, c in CLIPS},
        "fps": FPS,
        "salidas": {
            "blend": os.path.relpath(blend_path, root).replace("\\", "/"),
            "fbx": os.path.relpath(fbx_path, root).replace("\\", "/"),
            "renders": renders,
        },
    }
    with open(os.path.join(ev, "generacion.json"), "w", encoding="utf-8") as fh:
        json.dump(info, fh, ensure_ascii=False, indent=2)
    print("SOLDADO_OK", json.dumps(info, ensure_ascii=False))


if __name__ == "__main__":
    main()
