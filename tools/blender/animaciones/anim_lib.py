# -*- coding: utf-8 -*-
"""
Frente 1936 · Motor de animación por guion para el soldado de referencia (Blender, sin tocar el rig).

* Rig: el mismo de art/soldados/SoldadoReferencia.blend (22 huesos, cuaterniones, 30 fps). No se añaden huesos ni
  restricciones: las manos se colocan con un IK de dos huesos calculado aquí y se guarda como rotaciones FK normales.
* Cada clip se escribe en un Action del rig. Las armas y piezas de atrezo (peine, bala, cargador, granada...) se animan
  como objetos en el espacio del personaje, con un Action por objeto llamado "<clip>__<objeto>" (en Unity: hijos de la
  raíz del soldado reproduciendo su clip a la vez). Una pieza oculta se escala a 0.
* Capas: "completo" (todos los huesos), "torso" (columna, cuello, cabeza, hombros y brazos: para mezclar sobre las piernas
  con una máscara) y "piernas" (cadera y piernas).

Convenciones de pose (como tools/blender/soldado_referencia.py): rotaciones en ejes de la armadura en reposo; el soldado
mira a -Y; thigh > 0 adelanta el muslo; knee > 0 flexiona; foot > 0 levanta la punta.
"""
import bpy
import math
import numpy as np
from mathutils import Matrix, Quaternion, Vector

FPS = 30
ARM_BONES = ["LeftUpperArm", "LeftLowerArm", "LeftHand", "RightUpperArm", "RightLowerArm", "RightHand"]
TORSO = ["Spine", "Chest", "UpperChest", "Neck", "Head", "LeftShoulder", "RightShoulder"] + ARM_BONES
LEGS = ["Hips", "LeftUpperLeg", "LeftLowerLeg", "LeftFoot", "LeftToes", "RightUpperLeg", "RightLowerLeg", "RightFoot", "RightToes"]
PALM = 0.075            # de la muñeca al centro de la palma (m)


def rx(d):
    return Quaternion((1, 0, 0), math.radians(d))


def ry(d):
    return Quaternion((0, 1, 0), math.radians(d))


def rz(d):
    return Quaternion((0, 0, 1), math.radians(d))


def smooth(x):
    x = max(0.0, min(1.0, x))
    return x * x * (3 - 2 * x)


def wrot(pitch=0.0, yaw=0.0, roll=0.0):
    """Orientación de un arma: pitch > 0 levanta la boca, yaw > 0 la gira a la izquierda del tirador, roll > 0 la ladea a la derecha."""
    return (rz(yaw) @ rx(-pitch) @ ry(roll)).to_matrix()


def M(pos, rot3=None):
    m = (rot3 if rot3 is not None else Matrix.Identity(3)).to_4x4()
    m.translation = Vector(pos)
    return m


# ==== Pose del cuerpo (FK) =======================================================================================
class Pose:
    """Rotaciones en ejes de armadura (q) por hueso y desplazamiento de la cadera, como el Poser del generador."""

    def __init__(self):
        self.q = {}
        self.hips = Vector()

    def rot(self, bone, q):
        self.q[bone] = q @ self.q.get(bone, Quaternion())

    def move(self, delta):
        self.hips = self.hips + Vector(delta)

    def copy(self):
        p = Pose()
        p.q = dict(self.q)
        p.hips = self.hips.copy()
        return p


def lerp_pose(a, b, s):
    p = Pose()
    for k in set(a.q) | set(b.q):
        qa, qb = a.q.get(k, Quaternion()), b.q.get(k, Quaternion())
        if qa.dot(qb) < 0:
            qb = -qb
        p.q[k] = qa.slerp(qb, s)
    p.hips = a.hips.lerp(b.hips, s)
    return p


def arms_down(p, swing_l=2.0, swing_r=2.0, elbow=12.0, down=74.0):
    p.rot("LeftShoulder", ry(4))
    p.rot("RightShoulder", ry(-4))
    p.rot("LeftUpperArm", rx(-swing_l) @ ry(down))
    p.rot("RightUpperArm", rx(-swing_r) @ ry(-down))
    p.rot("LeftLowerArm", rz(-elbow))
    p.rot("RightLowerArm", rz(elbow))
    p.rot("LeftHand", rx(-4))
    p.rot("RightHand", rx(-4))


def legs(p, side, thigh, knee, foot, toes=0.0, abduct=0.0, twist=0.0):
    s = 1 if side == "Left" else -1
    p.rot(side + "UpperLeg", rz(twist * s) @ rx(-thigh) @ ry(-abduct * s))
    p.rot(side + "LowerLeg", rx(knee))
    p.rot(side + "Foot", rx(-foot))
    p.rot(side + "Toes", rx(-toes))        # toes > 0 levanta la puntera respecto al pie


# ==== Cinemática =================================================================================================
class Rig:
    def __init__(self, arm_obj):
        self.obj = arm_obj
        self.bones = {b.name: b for b in arm_obj.data.bones}
        self.rest = {b.name: b.matrix_local.copy() for b in arm_obj.data.bones}
        self.rest3 = {k: m.to_3x3() for k, m in self.rest.items()}
        self.parent = {b.name: (b.parent.name if b.parent else None) for b in arm_obj.data.bones}
        self.order = []
        todo = list(self.bones)
        while todo:
            for n in list(todo):
                if self.parent[n] is None or self.parent[n] in self.order:
                    self.order.append(n)
                    todo.remove(n)
        self.length = {k: b.length for k, b in self.bones.items()}

    def basis_from_pose(self, pose):
        """Pose (q en ejes de armadura) -> matrices basis locales."""
        B = {}
        for n in self.order:
            r = self.rest3[n]
            q = pose.q.get(n, Quaternion())
            local = (r.inverted() @ q.to_matrix() @ r).to_4x4()
            if n == "Hips":
                local.translation = r.inverted() @ pose.hips
            B[n] = local
        return B

    def fk(self, B):
        P = {}
        for n in self.order:
            p = self.parent[n]
            if p is None:
                P[n] = self.rest[n] @ B[n]
            else:
                P[n] = P[p] @ (self.rest[p].inverted() @ self.rest[n]) @ B[n]
        return P

    def set_pose_matrix(self, B, P, n, Mdes):
        """Fija el basis de n para que su matriz de pose sea Mdes (traslación ignorada salvo en la raíz)."""
        p = self.parent[n]
        base = self.rest[n] if p is None else P[p] @ (self.rest[p].inverted() @ self.rest[n])
        b = base.inverted() @ Mdes
        loc = b.translation.copy() if p is None else Vector()
        b = b.to_3x3().normalized().to_4x4()
        b.translation = loc
        B[n] = b

    def delta(self, P, n):
        """Transformación de reposo a pose del hueso n (en espacio de armadura)."""
        return P[n] @ self.rest[n].inverted()


def hand_frame(f, palm):
    f = Vector(f).normalized()
    z = -Vector(palm)
    z = (z - f * z.dot(f)).normalized()
    x = f.cross(z)
    return Matrix((x, f, z)).transposed()


MUNECA_MAX = 50.0        # doblez máximo de la muñeca (grados)
HOMBRO_MAX = 24.0        # cuánto acompaña el hombro (clavícula) cuando el brazo no llega
GIRO_MAX = 18.0          # giro máximo de un hueso del brazo sobre sí mismo en un fotograma
MANO_MAX = 34.0          # giro máximo de la mano en un fotograma
MANO_FINAL_MAX = 48.0    # lo mismo tras el límite de la muñeca
CODO_MAX = 14.0          # giro máximo del codo alrededor de la línea hombro-muñeca en un fotograma
MEMORIA = {}             # lado -> dirección del codo en el fotograma anterior (se vacía al empezar cada clip)


def solve_arm(rig, B, side, wrist, f, palm, pole):
    """Coloca la mano con la palma en su sitio. Si la muñeca se dobla más de MUNECA_MAX, gira la mano hacia el antebrazo
    sin mover la palma; si el brazo no llega, adelanta el hombro."""
    f, palm = Vector(f).normalized(), Vector(palm).normalized()
    centro = Vector(wrist) + f * PALM
    q = hand_frame(f, palm).to_quaternion()
    ant = MEMORIA.get("q" + side)
    if ant is not None:                    # la mano no se da la vuelta en un fotograma
        an = ant.rotation_difference(q).angle
        an = min(an, 2 * math.pi - an)
        if an > math.radians(MANO_MAX):
            if ant.dot(q) < 0:
                q.negate()
            q = ant.slerp(q, math.radians(MANO_MAX) / an)
            r3 = q.to_matrix()
            f, palm = r3 @ Vector((0, 1, 0)), r3 @ Vector((0, 0, -1))
            wrist = centro - f * PALM
    sh = side + "Shoulder"
    P = rig.fk(B)
    U = side + "UpperArm"
    lim = rig.length[U] + rig.length[side + "LowerArm"] - 0.006
    base_sh = P[sh].copy()
    v0 = P[U].translation - base_sh.translation
    q_tot, falta = Quaternion(), (Vector(wrist) - P[U].translation).length - lim
    if falta > 0:
        full = v0.rotation_difference(Vector(wrist) - base_sh.translation)
        ang = full.angle
        lo, hi = 0.0, min(1.0, math.radians(HOMBRO_MAX) / max(ang, 1e-6))
        for _ in range(12):
            m = (lo + hi) / 2
            if (Vector(wrist) - base_sh.translation - (Quaternion().slerp(full, m) @ v0)).length > lim:
                lo = m
            else:
                hi = m
        q_tot = Quaternion().slerp(full, hi)
        Ms = (q_tot.to_matrix() @ base_sh.to_3x3()).to_4x4()
        Ms.translation = base_sh.translation
        rig.set_pose_matrix(B, P, sh, Ms)
    prev = MEMORIA.get(side)
    ff, pp, err = f, palm, 0.0
    for _ in range(8):
        w = centro - ff * PALM
        err, v = _dos_huesos(rig, B, side, w, ff, pp, pole, prev)
        doblez = math.degrees(v.angle(ff))
        if doblez <= MUNECA_MAX + 0.5:
            break
        g = Quaternion().slerp(ff.rotation_difference(v), (doblez - MUNECA_MAX) / doblez)
        ff, pp = (g @ ff).normalized(), (g @ pp).normalized()
    # Tras corregir la muñeca, la orientación final tampoco cambia de golpe.
    fin, ult = hand_frame(ff, pp).to_quaternion(), MEMORIA.get("h" + side)
    if ult is not None:
        if ult.dot(fin) < 0:
            fin.negate()
        an = ult.rotation_difference(fin).angle
        if an > math.radians(MANO_FINAL_MAX):
            fin = ult.slerp(fin, math.radians(MANO_FINAL_MAX) / an)
            r3 = fin.to_matrix()
            ff, pp = r3 @ Vector((0, 1, 0)), r3 @ Vector((0, 0, -1))
            err, _ = _dos_huesos(rig, B, side, centro - ff * PALM, ff, pp, pole, prev)
    MEMORIA["_h" + side] = fin
    MEMORIA["_q" + side] = q
    return err


def _sin_giro_brusco(clave, base3, y):
    """Orienta un hueso del brazo hacia y con el giro propio más natural, sin que cambie de golpe respecto al fotograma anterior."""
    y = y.normalized()
    cur = (base3 @ Vector((0, 1, 0))).normalized()
    can = (cur.rotation_difference(y).to_matrix() @ base3).normalized()
    ant = MEMORIA.get(clave)
    if ant is not None:
        tr = (ant @ Vector((0, 1, 0))).normalized().rotation_difference(y).to_matrix() @ ant
        x0, x1 = tr @ Vector((1, 0, 0)), can @ Vector((1, 0, 0))
        an = math.atan2(y.dot(x0.cross(x1)), x0.dot(x1))
        g = math.radians(GIRO_MAX)
        can = (Quaternion(y, max(-g, min(g, an))).to_matrix() @ tr).normalized()
    MEMORIA["_" + clave] = can.copy()
    return can


def _dos_huesos(rig, B, side, wrist, f, palm, pole, prev):
    """IK analítico de dos huesos: muñeca en 'wrist', mano orientada (f = hacia los dedos, palm = normal de la palma)."""
    P = rig.fk(B)
    U, L, H = side + "UpperArm", side + "LowerArm", side + "Hand"
    S = P[U].translation.copy()
    L1, L2 = rig.length[U], rig.length[L]
    d = Vector(wrist) - S
    dist = d.length
    reach = max(abs(L1 - L2) + 0.02, min(L1 + L2 - 0.003, dist))
    dh = d.normalized()
    pole = Vector(pole)
    perp = pole - dh * pole.dot(dh)
    if perp.length < 1e-4:
        perp = Vector((0, 0, -1)) - dh * (-dh.z)
    perp.normalize()
    if prev is not None:
        # El codo no salta de un lado a otro: gira como mucho CODO_MAX por fotograma.
        pv = prev - dh * prev.dot(dh)
        if pv.length > 1e-3:
            pv.normalize()
            an = pv.angle(perp)
            if an > math.radians(CODO_MAX):
                eje = pv.cross(perp)
                eje = dh if eje.length < 1e-4 else (dh if eje.dot(dh) > 0 else -dh)
                perp = Quaternion(eje, math.radians(CODO_MAX)) @ pv
    MEMORIA["_" + side] = perp.copy()
    a = (L1 * L1 - L2 * L2 + reach * reach) / (2 * reach)
    h = math.sqrt(max(0.0, L1 * L1 - a * a))
    for _ in range(20):                    # el codo no entra en el suelo
        if (S + dh * a + perp * h).z >= 0.055:
            break
        q = perp + Vector((0, 0, 0.18))
        q -= dh * q.dot(dh)
        if q.length < 1e-4:
            break
        perp = q.normalized()
    E = S + dh * a + perp * h
    T = S + dh * reach
    u = (E - S).normalized()
    # Brazo: giro mínimo desde su dirección de reposo (en el marco del hombro actual).
    pa = rig.parent[U]
    base = P[pa] @ (rig.rest[pa].inverted() @ rig.rest[U])
    Mu = _sin_giro_brusco(U, base.to_3x3(), u).to_4x4()
    Mu.translation = S
    rig.set_pose_matrix(B, P, U, Mu)
    P = rig.fk(B)
    v = (T - E).normalized()
    base = P[U] @ (rig.rest[U].inverted() @ rig.rest[L])
    Ml = _sin_giro_brusco(L, base.to_3x3(), v).to_4x4()
    Ml.translation = E
    rig.set_pose_matrix(B, P, L, Ml)
    P = rig.fk(B)
    Mh = hand_frame(f, palm).to_4x4()
    Mh.translation = T
    rig.set_pose_matrix(B, P, H, Mh)
    return (T - Vector(wrist)).length, v


# ==== Especificaciones de manos, armas y piezas =================================================================
# Mano: ("arma", nombre_arma, pos_local, f_local, palm_local[, pole]) | ("uc", pos, f, palm[, pole]) |
#       ("hueso", hueso, pos, f, palm[, pole]) | ("fk",)  (deja el brazo como lo dejó la pose del cuerpo)
# Arma/pieza: ("uc", Matrix) en espacio del pecho en reposo | ("mundo", Matrix) | ("hueso", hueso, Matrix) |
#       ("manoR", Matrix) / ("manoL", Matrix) local a la palma | ("arma", nombre, Matrix) local a otra arma |
#       ("mira", nombre, sight_h, butt_y_local, pitch, yaw, roll, dx, dy, dz) a partir del ojo | ("oculto",)
EYE_LOCAL = Vector((-0.035, 0.105, -0.095))      # ojo derecho en el marco de reposo del hueso Head (y = arriba del hueso)


def eye_world(rig, P):
    m = P["Head"] @ rig.rest["Head"].inverted()
    rest_eye = Vector((-0.035, -0.105, 1.66))
    return m @ rest_eye


def resolve_obj(spec, rig, P, W, H):
    t = spec[0]
    if t == "uc":
        return rig.delta(P, "UpperChest") @ spec[1]
    if t == "mundo":
        return spec[1].copy()
    if t == "hueso":
        return rig.delta(P, spec[1]) @ spec[2]
    if t in ("manoR", "manoL"):
        return H[t] @ spec[1]
    if t == "arma":
        return W[spec[1]] @ spec[2]
    if t == "mira":
        _, name, sh, eye_y, pitch, yaw, roll, dx, dy, dz = spec
        e = eye_world(rig, P)
        # El cañón mira al frente del personaje, no al del pecho (que va girado para encarar): si no, dispara de lado.
        rot = wrot(pitch, yaw, roll)
        # El ojo queda sobre la línea de mira (altura sh) a eye_y por detrás del origen del arma.
        o = e - rot @ Vector((0, eye_y, sh)) + Vector((dx, dy, dz))
        return M(o, rot)
    raise ValueError(spec)


def hand_world(spec, rig, P, W):
    t = spec[0]
    pole = None
    if t == "arma":
        Mw = W[spec[1]]
        r = Mw.to_3x3()
        pos, f, palm = Mw @ Vector(spec[2]), r @ Vector(spec[3]), r @ Vector(spec[4])
        pole = spec[5] if len(spec) > 5 else None
    elif t == "mundo":
        pos, f, palm = Vector(spec[1]), Vector(spec[2]), Vector(spec[3])
        pole = spec[4] if len(spec) > 4 else None
    elif t == "uc":
        d = rig.delta(P, "UpperChest")
        r = d.to_3x3()
        pos, f, palm = d @ Vector(spec[1]), r @ Vector(spec[2]), r @ Vector(spec[3])
        pole = spec[4] if len(spec) > 4 else None
    elif t == "hueso":
        d = rig.delta(P, spec[1])
        r = d.to_3x3()
        pos, f, palm = d @ Vector(spec[2]), r @ Vector(spec[3]), r @ Vector(spec[4])
        pole = spec[5] if len(spec) > 5 else None
    else:
        return None
    return pos, f.normalized(), palm.normalized(), pole


class K:
    """Fotograma clave del guion."""

    def __init__(self, frame, pose, R=("fk",), L=("fk",), W=None, props=None, ease=True, ground=None):
        self.frame, self.pose, self.R, self.L = frame, pose, R, L
        self.W = W or {}
        self.props = props or {}
        self.ease = ease
        self.ground = ground


def _interp_hand(a, b, s, rig, P, W, side):
    """Interpola dos especificaciones de mano; devuelve (muñeca, f, palm, pole) en espacio de armadura o None (FK)."""
    ha = hand_world(a, rig, P, W) if a[0] != "fk" else _fk_hand(rig, P, side)
    hb = hand_world(b, rig, P, W) if b[0] != "fk" else _fk_hand(rig, P, side)
    dp = default_pole(rig, P, side)
    pa = Vector(ha[3]) if ha[3] is not None else dp
    pb = Vector(hb[3]) if hb[3] is not None else dp
    qa, qb = hand_frame(ha[1], ha[2]).to_quaternion(), hand_frame(hb[1], hb[2]).to_quaternion()
    if qa.dot(qb) < 0:
        qb.negate()                        # por el camino corto
    q = qa.slerp(qb, s).to_matrix()
    hw = (ha[0].lerp(hb[0], s), q @ Vector((0, 1, 0)), q @ Vector((0, 0, -1)), pa.lerp(pb, s))
    pos, f, palm, pole = hw
    if pos.z < 0.045:                      # la mano descansa sobre el suelo, no debajo
        pos = Vector((pos.x, pos.y, 0.045))
    if (pos - f * PALM).z < 0.045:
        f = Vector((f.x, f.y, (pos.z - 0.045) / PALM))
        f.normalize()
    if (pos + f * 0.115).z < 0.012:        # los dedos tampoco
        hz = max(-0.99, (0.012 - pos.z) / 0.115)
        h = Vector((f.x, f.y, 0))
        h = h.normalized() if h.length > 1e-3 else Vector((0, -1, 0))
        f = h * math.sqrt(1 - hz * hz) + Vector((0, 0, hz))
    return pos - f * PALM, f, palm, pole


def _fk_hand(rig, P, side):
    m = P[side + "Hand"]
    r = m.to_3x3()
    f = (r @ Vector((0, 1, 0))).normalized()
    palm = -(r @ Vector((0, 0, 1))).normalized()
    S, E, T = P[side + "UpperArm"].translation, P[side + "LowerArm"].translation, m.translation
    d = (T - S).normalized()
    pole = (E - S) - d * (E - S).dot(d)
    return m.translation + f * PALM, f, palm, (pole.normalized() if pole.length > 0.01 else None)


def default_pole(rig, P, side):
    d = rig.delta(P, "UpperChest").to_3x3()
    s = 1 if side == "Left" else -1
    return d @ Vector((0.55 * s, 0.35, -0.75))


ERRS = {}
SUELO = {}
APOYAN = ("Prenda", "Piel", "Pantalon", "Polainas", "Botas", "Cabeza", "Macuto")
SIN_APOYO = ("LowerArm", "Hand", "UpperArm")     # los brazos los coloca el IK: no levantan el cuerpo


def _malla_suelo(rig):
    if SUELO:
        return SUELO
    for o in bpy.data.objects:
        if o.parent != rig.obj or o.type != "MESH" or o.name.split("_", 1)[-1].split(".")[0] not in APOYAN:
            continue
        mw = rig.obj.matrix_world.inverted() @ o.matrix_world
        for v in o.data.vertices:
            gs = [(o.vertex_groups[g.group].name, g.weight) for g in v.groups if g.weight > 0]
            gs = [(b, w) for b, w in gs if b in rig.bones]
            if not gs or any(b.endswith(SIN_APOYO) for b, _ in gs):
                continue
            tot = sum(w for _, w in gs)
            c = mw @ v.co
            i = SUELO.setdefault("n", 0)
            SUELO["n"] = i + 1
            for b, w in gs:
                SUELO.setdefault("h", {}).setdefault(b, []).append((i, w / tot, c.x, c.y, c.z))
    SUELO["h"] = {b: np.array(l) for b, l in SUELO["h"].items()}
    return SUELO


def ground_offset(rig, P):
    """Cuánto hay que subir (o bajar) el cuerpo para que su punto más bajo toque el suelo."""
    m = _malla_suelo(rig)
    z = np.zeros(m["n"])
    for b, a in m["h"].items():
        r = np.array(rig.delta(P, b))[2]
        z[a[:, 0].astype(int)] += a[:, 1] * (a[:, 2:5] @ r[:3] + r[3])
    return -float(z.min())


BAJOS = {}


def _sobre_suelo(name, o, m, tope=0.004):
    """Sube una pieza para que ningún vértice quede bajo el suelo."""
    if o is None:
        return m
    if name not in BAJOS:
        BAJOS[name] = np.array([tuple(v.co) for v in o.data.vertices])
    r = np.array(m)[2]
    z = float((BAJOS[name] @ r[:3]).min() + r[3])
    if z < tope:
        m = m.copy()
        m.translation.z += tope - z
    return m


def _inclinar(rig, k):
    """Grados de más que hay que inclinar el tronco en un fotograma clave para que las manos lleguen al suelo o al puesto."""
    manos = [(sd, h) for sd, h in (("Right", k.R), ("Left", k.L)) if h[0] == "mundo" or (h[0] == "arma" and h[1] == "Ametralladora")]
    if not manos:
        return 0.0
    base = k.pose() if callable(k.pose) else k.pose
    if k.ground:
        base = base.copy()
        base.hips = base.hips + Vector((0, 0, ground_offset(rig, rig.fk(rig.basis_from_pose(base)))))

    def falta(extra):
        P = rig.fk(rig.basis_from_pose(_mas_lean(base, extra)))
        W = {"Ametralladora": k.W["Ametralladora"][1]} if "Ametralladora" in k.W else {}
        return max((_interp_hand(h, h, 0.0, rig, P, W, sd)[0] - P[sd + "UpperArm"].translation).length for sd, h in manos) - 0.56
    if falta(0.0) <= 0:
        return 0.0
    lo, hi = 0.0, 50.0
    for _ in range(9):
        m = (lo + hi) / 2
        lo, hi = (m, hi) if falta(m) > 0 else (lo, m)
    return hi


def _mas_lean(pose, extra):
    if extra <= 0:
        return pose
    p = pose.copy()
    for h, k in (("Spine", 0.4), ("Chest", 0.35), ("UpperChest", 0.25)):
        p.rot(h, rx(extra * k))
    return p


def bake_clip(rig, name, frames, keys, capa="completo", loop=False, objs=None, report=None):
    """Evalúa el guion fotograma a fotograma y escribe el Action del rig y los de las piezas."""
    objs = objs or {}
    keys = sorted(keys, key=lambda k: k.frame)
    rows = []
    max_err = 0.0
    MEMORIA.clear()
    lean = {id(k): _inclinar(rig, k) for k in keys}
    # Un bucle se recorre dos veces y se guarda la segunda: así el final enlaza con el principio.
    vueltas = 2 if loop else 1
    for f in list(range(frames + 1)) * vueltas:
        a = keys[0]
        b = keys[-1]
        for i in range(len(keys) - 1):
            if keys[i].frame <= f <= keys[i + 1].frame:
                a, b = keys[i], keys[i + 1]
                break
        span = max(1, b.frame - a.frame)
        s = (f - a.frame) / span if b is not a else 0.0
        s = smooth(s) if b.ease else s
        pa = a.pose() if callable(a.pose) else a.pose
        pb = b.pose() if callable(b.pose) else b.pose
        pose = _mas_lean(lerp_pose(pa, pb, s), lean[id(a)] * (1 - s) + lean[id(b)] * s if a is not b else lean[id(a)])
        B = rig.basis_from_pose(pose)
        P = rig.fk(B)
        # Apoyo en el suelo; en saltos y franqueos entra y sale poco a poco.
        g = (1.0 - s if a.ground else 0.0) + (s if b.ground else 0.0) if a is not b else (1.0 if a.ground else 0.0)
        if g > 0:
            dz = ground_offset(rig, P) * g
            if "no_hundir" in (a.ground, b.ground):
                dz = max(0.0, dz)          # carrera: hay vuelo, solo se evita atravesar el suelo
            pose.hips = pose.hips + Vector((0, 0, dz))
            B = rig.basis_from_pose(pose)
            P = rig.fk(B)
        # Armas (las que no van a una mano).
        W, H, hidden = {}, {}, set()

        def place(spec_a, spec_b, name_):
            if spec_a is None:
                spec_a = spec_b
            if spec_b is None:
                spec_b = spec_a
            if spec_a[0] == "oculto" and spec_b[0] == "oculto":
                hidden.add(name_)
                return None
            if spec_a[0] == "oculto":
                spec_a = spec_b
                if s < 0.5:
                    hidden.add(name_)
            if spec_b[0] == "oculto":
                spec_b = spec_a
                if s >= 0.5:
                    hidden.add(name_)
            ma = resolve_obj(spec_a, rig, P, W, H)
            mb = resolve_obj(spec_b, rig, P, W, H)
            qa, qb = ma.to_quaternion(), mb.to_quaternion()
            if qa.dot(qb) < 0:
                qb.negate()
            q = qa.slerp(qb, s)
            m = M(ma.translation.lerp(mb.translation, s), q.to_matrix())
            if {spec_a[0], spec_b[0]} & {"mundo", "manoR", "manoL"}:
                m = _sobre_suelo(name_, objs.get(name_), m)
            return m

        names = sorted(set(a.W) | set(b.W))
        late = []
        for n in names:
            sa, sb = a.W.get(n), b.W.get(n)
            if any(sp is not None and sp[0] in ("manoR", "manoL", "arma") for sp in (sa, sb)):
                late.append(n)
                continue
            m = place(sa, sb, n)
            if m is not None:
                W[n] = m
        # Manos.
        for side, ka, kb in (("Right", a.R, b.R), ("Left", a.L, b.L)):
            if any(k_[0] == "arma" and k_[1] in late for k_ in (ka, kb) if k_[0] == "arma"):
                continue
            hw = _interp_hand(ka, kb, s, rig, P, W, side)
            if hw is not None:
                wrist, ff, palm, pole = hw
                err = solve_arm(rig, B, side, wrist, ff, palm, pole if pole is not None else default_pole(rig, P, side))
                max_err = max(max_err, err); ERRS[side] = max(ERRS.get(side, 0), err)
                P = rig.fk(B)
        H["manoR"] = _palm_matrix(P, "Right")
        H["manoL"] = _palm_matrix(P, "Left")
        def place_late():
            todo = list(late)
            for _ in range(len(late) + 1):
                rest = []
                for n in todo:
                    try:
                        m = place(a.W.get(n), b.W.get(n), n)
                    except KeyError:
                        rest.append(n)
                        continue
                    if m is not None:
                        W[n] = m
                todo = rest
                if not todo:
                    break

        place_late()
        for side, ka, kb in (("Right", a.R, b.R), ("Left", a.L, b.L)):
            if any(k_[0] == "arma" and k_[1] in late for k_ in (ka, kb) if k_[0] == "arma"):
                hw = _interp_hand(ka, kb, s, rig, P, W, side)
                wrist, ff, palm, pole = hw
                err = solve_arm(rig, B, side, wrist, ff, palm, pole if pole is not None else default_pole(rig, P, side))
                max_err = max(max_err, err); ERRS[side] = max(ERRS.get(side, 0), err)
                P = rig.fk(B)
                H["manoR" if side == "Right" else "manoL"] = _palm_matrix(P, side)
        hidden.clear() if False else None
        place_late()
        PR = {}
        for n in sorted(set(a.props) | set(b.props)):
            m = place(a.props.get(n), b.props.get(n), n)
            if m is not None:
                PR[n] = m
        for k_ in [k_ for k_ in MEMORIA if k_.startswith("_")]:
            MEMORIA[k_[1:]] = MEMORIA.pop(k_)
        rows.append((B, dict(W), PR, hidden))
    rows = rows[-(frames + 1):]
    _write(rig, name, frames, rows, capa, loop, objs)
    if report is not None:
        report[name] = {"fotogramas": frames, "capa": capa, "bucle": loop, "error_ik_max_m": round(max_err, 4), "por_mano": {k: round(v, 3) for k, v in ERRS.items()}}
        ERRS.clear()
    return rows


def _palm_matrix(P, side):
    m = P[side + "Hand"].copy()
    r = m.to_3x3()
    m.translation = m.translation + (r @ Vector((0, 1, 0))).normalized() * PALM
    return m


def _write(rig, name, frames, rows, capa, loop, objs):
    keep = None   # Se guardan todos los huesos; "capa" indica qué máscara usar al mezclar (torso o piernas).
    old = bpy.data.actions.get(name)
    if old:
        bpy.data.actions.remove(old)
    act = bpy.data.actions.new(name)
    act.use_fake_user = True
    obj = rig.obj
    obj.animation_data_create()
    obj.animation_data.action = act
    for pb in obj.pose.bones:
        pb.rotation_mode = "QUATERNION"
    for f, (B, W, PR, hidden) in enumerate(rows):
        for n, b in B.items():
            if keep is not None and n not in keep:
                continue
            pb = obj.pose.bones[n]
            pb.rotation_quaternion = b.to_quaternion()
            pb.keyframe_insert("rotation_quaternion", frame=f, group=n)
            if n == "Hips":
                pb.location = b.translation
                pb.keyframe_insert("location", frame=f, group=n)
    act.use_frame_range = True
    act.frame_start, act.frame_end = 0, frames
    act.use_cyclic = loop
    act["capa"] = capa
    act["bucle"] = loop
    _linear(act)
    # Piezas.
    used = set()
    for B, W, PR, hidden in rows:
        used |= set(W) | set(PR) | set(hidden)
    for n in used:
        o = objs.get(n)
        if o is None:
            continue
        an = "%s__%s" % (name, n)
        old = bpy.data.actions.get(an)
        if old:
            bpy.data.actions.remove(old)
        a2 = bpy.data.actions.new(an)
        a2.use_fake_user = True
        o.animation_data_create()
        o.animation_data.action = a2
        o.rotation_mode = "QUATERNION"
        last, last_h = None, False
        for f, (B, W, PR, hidden) in enumerate(rows):
            present = n in W or n in PR or n in hidden
            m = W.get(n) or PR.get(n) or last
            if m is None:
                m = Matrix.Identity(4)
            h = (n in hidden) if present else last_h
            last, last_h = m, h
            o.location = m.translation
            o.rotation_quaternion = m.to_quaternion()
            o.scale = (0.0, 0.0, 0.0) if h else (1.0, 1.0, 1.0)
            o.keyframe_insert("location", frame=f)
            o.keyframe_insert("rotation_quaternion", frame=f)
            o.keyframe_insert("scale", frame=f)
        a2.use_frame_range = True
        a2.frame_start, a2.frame_end = 0, frames
        a2["clip"] = name
        _linear(a2, constant_scale=True)
        o.animation_data.action = None
    obj.animation_data.action = None


def _iter_fcurves(act):
    try:
        return list(act.fcurves)
    except AttributeError:
        out = []
        for layer in act.layers:
            for strip in layer.strips:
                for bag in strip.channelbags:
                    out.extend(bag.fcurves)
        return out


def _linear(act, constant_scale=False):
    for fc in _iter_fcurves(act):
        mode = "CONSTANT" if constant_scale and fc.data_path == "scale" else "LINEAR"
        for kp in fc.keyframe_points:
            kp.interpolation = mode
