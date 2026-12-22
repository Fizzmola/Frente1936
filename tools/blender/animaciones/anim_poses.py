# -*- coding: utf-8 -*-
"""Poses base y especificaciones de agarre compartidas por todos los lotes de animación."""
import math
from mathutils import Vector
from anim_lib import Pose, rx, ry, rz, legs, arms_down, wrot, M, K

# ---- Cuerpo -----------------------------------------------------------------------------------------------------
def body(hz=-0.01, lean=0.0, twist=0.0, side=0.0, neck=0.0, head=0.0, head_yaw=0.0, head_roll=0.0, hips_yaw=0.0,
         hips_pitch=0.0, spine_roll=0.0):
    """Tronco: lean > 0 inclina hacia delante; twist > 0 gira el pecho a la izquierda; side > 0 lo ladea a la izquierda."""
    p = Pose()
    p.move((0, 0, hz))
    p.rot("Hips", rz(hips_yaw) @ rx(hips_pitch))
    p.rot("Spine", ry(side * 0.35 + spine_roll) @ rz(twist * 0.35) @ rx(lean * 0.4))
    p.rot("Chest", ry(side * 0.35) @ rz(twist * 0.35) @ rx(lean * 0.35))
    p.rot("UpperChest", ry(side * 0.3) @ rz(twist * 0.3) @ rx(lean * 0.25))
    p.rot("Neck", rz(head_yaw * 0.4) @ rx(neck))
    p.rot("Head", ry(-head_roll) @ rz(head_yaw * 0.6) @ rx(head))
    arms_down(p, elbow=14)
    return p


def stand_legs(p, stagger=1.0, knee=6.0, abd=3.0):
    """Piernas de pie; stagger adelanta la izquierda (tirador diestro)."""
    legs(p, "Left", thigh=1.5 + 6 * stagger, knee=knee + 3 * stagger, foot=2.5 + 4 * stagger, abduct=abd)
    legs(p, "Right", thigh=1.5 - 5 * stagger, knee=knee, foot=2.5 - 4 * stagger, abduct=abd + 2)


def crouch_legs(p, k=1.0):
    """Agachado: rodilla derecha en el suelo con la espinilla tumbada, pie izquierdo plantado delante."""
    legs(p, "Left", thigh=2 + 72 * k, knee=6 + 84 * k, foot=2 + 10 * k, abduct=4 + 4 * k)
    legs(p, "Right", thigh=1 - 6 * k, knee=6 + 88 * k, foot=2 - 2 * k, toes=55 * k, abduct=6 + 4 * k)


def kneel_legs(p, k=1.0):
    """De rodillas sobre las dos piernas (curar, colocar cargas)."""
    for s in ("Left", "Right"):
        legs(p, s, thigh=-10 * k, knee=4 + 116 * k, foot=-34 * k, toes=-36 * k, abduct=8)


def prone(p, k=1.0):
    """Cuerpo a tierra: el cuerpo gira 80° hacia delante sobre la cadera."""
    p.rot("Hips", rx(80 * k))
    legs(p, "Left", thigh=-2 * k, knee=6 * k, foot=-55 * k, abduct=10 * k)
    legs(p, "Right", thigh=-2 * k, knee=12 * k, foot=-55 * k, abduct=14 * k, twist=-8 * k)


# ---- Armas: agarres en coordenadas del arma (ya reflejada: derecha del soldado = -X) ----------------------------
GRIPS = {
    # clave: (mano derecha (pos, dedos, palma), mano izquierda (pos, dedos, palma))
    "fusil": (((-0.026, 0.075, -0.045), (0, -0.4, -0.9), (1, 0, 0.15)),
              ((0.012, -0.18, -0.065), (-0.55, -0.75, 0.35), (0, 0, 1))),
    "fusil_ap": (((-0.026, 0.07, -0.045), (0, -0.4, -0.9), (1, 0, 0.15)),
                 ((0.012, -0.36, -0.075), (-0.55, -0.75, 0.35), (0, 0, 1))),
    "subfusil": (((-0.024, 0.04, -0.05), (0, -0.35, -0.93), (1, 0, 0.15)),
                 ((0.03, -0.055, -0.095), (-0.2, -0.5, -0.84), (-1, 0.0, 0.0))),
    "pistola": (((-0.022, 0.035, -0.06), (0, -0.25, -0.97), (1, 0, 0.1)),
                ((0.022, 0.03, -0.07), (-0.2, -0.3, -0.93), (-1, 0, 0.1))),
    "escopeta": (((-0.026, 0.085, -0.045), (0, -0.4, -0.9), (1, 0, 0.15)),
                 ((0.012, -0.2, -0.06), (-0.55, -0.75, 0.35), (0, 0, 1))),
    "apoyo": (((-0.026, 0.06, -0.05), (0, -0.4, -0.9), (1, 0, 0.15)),
              ((0.014, -0.2, -0.06), (-0.55, -0.75, 0.35), (0, 0, 1))),
}

# Altura de la línea de mira sobre el origen y distancia del ojo detrás del origen, por familia.
SIGHT = {"fusil": (0.05, 0.29), "subfusil": (0.052, 0.3), "pistola": (0.045, 0.40), "escopeta": (0.04, 0.3),
         "apoyo": (0.07, 0.33), "revolver": (0.045, 0.40)}


def hands(w, fam, r=True, l=True, rpole=None, lpole=None):
    g = GRIPS[fam]
    R = ("arma", w, g[0][0], g[0][1], g[0][2]) + ((rpole,) if rpole else ())
    L = ("arma", w, g[1][0], g[1][1], g[1][2]) + ((lpole,) if lpole else ())
    return (R if r else ("fk",)), (L if l else ("fk",))


def ready(pos=(-0.11, -0.36, 1.12), pitch=-18, yaw=30, roll=-10):
    """Arma baja (preparada) en marco del pecho en reposo."""
    return ("uc", M(pos, wrot(pitch, yaw, roll)))


def port(pos=(-0.05, -0.24, 1.2), pitch=32, yaw=70, roll=-55):
    """Arma cruzada delante del pecho (carrera)."""
    return ("uc", M(pos, wrot(pitch, yaw, roll)))


def ads(w, fam, pitch=0.0, yaw=0.0, roll=0.0, back=0.0, down=0.0):
    sh, ey = SIGHT[fam]
    return ("mira", w, sh, ey - back, pitch, yaw, roll, 0.0, 0.0, -down)


def hip(pos=(-0.12, -0.34, 1.18), pitch=2, yaw=14, roll=-4):
    """Desde la cadera / sin encarar: culata bajo la axila."""
    return ("uc", M(pos, wrot(pitch, yaw, roll)))


def aim_body(p_fn=None, **kw):
    """Cuerpo para encarar un arma larga: pecho girado, cabeza sobre la culata."""
    d = dict(lean=6, twist=-24, neck=8, head=10, head_yaw=16, head_roll=8, hz=-0.02)
    d.update(kw)
    p = body(**d)
    stand_legs(p, 1.2, knee=8)
    return p


def idle_body(**kw):
    d = dict(lean=2, twist=-8, head_yaw=6, hz=-0.012)
    d.update(kw)
    p = body(**d)
    stand_legs(p, 0.8)
    return p


def back_sling():
    """Fusil a la espalda en bandolera: boca arriba, por detrás del hombro derecho, y culata a la izquierda."""
    return ("uc", M((0.0, 0.25, 1.2), wrot(68, -90, 0)))


def holster_r():
    return ("uc", M((-0.235, -0.02, 0.93), wrot(-88, 0, 0)))


# Pasos: recorrido del pie de apoyo (m), fracción del ciclo apoyado, altura de cadera, levantamiento, fotogramas del ciclo.
# La velocidad natural es recorrido / (apoyo * ciclo): FiguraAnimada y GaleriaJugador la usan para que los pies no patinen.
PASOS = {
    "paso": dict(rec=0.64, apoyo=0.56, h=0.878, alza=0.07, punta=34, talon=14, n=22, bote=0.026, vaiven=0.02),    # 1,56 m/s
    "atras": dict(rec=0.52, apoyo=0.58, h=0.886, alza=0.06, punta=18, talon=4, n=24, bote=0.018, vaiven=0.018),    # 1,12 m/s
    "lateral": dict(rec=0.36, apoyo=0.56, h=0.885, alza=0.06, punta=8, talon=0, n=20, abre=0.125),     # 0,96 m/s
    "trote_atras": dict(rec=0.60, apoyo=0.42, h=0.852, alza=0.12, punta=20, talon=2, n=16, bote=-0.022, vaiven=0.012),    # 2,68 m/s
    "trote_lateral": dict(rec=0.44, apoyo=0.40, h=0.855, alza=0.08, punta=12, talon=0, n=14, bote=-0.02, abre=0.15),     # 2,36 m/s
    "carrera": dict(rec=0.86, apoyo=0.31, h=0.835, alza=0.34, punta=42, talon=4, n=20, atras=0.1),    # 4,16 m/s
    "agachado": dict(rec=0.62, apoyo=0.58, h=0.66, alza=0.09, punta=30, talon=6, n=28, vaiven=0.015),    # 1,15 m/s
}
L_MUSLO, L_PIERNA, Z_TOBILLO, BOLA, Z_BOLA = 0.42, 0.415, 0.095, 0.125, 0.03


def _pie(d, u):
    """Tobillo (avance, altura) e inclinación del pie en la fase u del ciclo (0 = pisa). El apoyo recorre a velocidad constante."""
    def apoyo(x):
        bola = d["rec"] * (0.5 - x) + BOLA - d.get("atras", 0.0)
        inc = d["talon"] * max(0.0, 1 - x / 0.18) - d["punta"] * max(0.0, (x - 0.62) / 0.38) ** 1.6
        a = math.radians(inc)
        if inc >= 0:                       # rueda sobre el talón
            return bola - BOLA, Z_TOBILLO + 0.03 * math.sin(a), inc
        return bola - (BOLA * math.cos(a) + (Z_TOBILLO - Z_BOLA) * math.sin(a)), Z_BOLA + (Z_TOBILLO - Z_BOLA) * math.cos(a) - BOLA * math.sin(a), inc

    u %= 1.0
    if u <= d["apoyo"]:
        return apoyo(u / d["apoyo"])
    w = (u - d["apoyo"]) / (1 - d["apoyo"])
    a, b = apoyo(1.0), apoyo(0.0)
    k = w * w * (3 - 2 * w)
    sube = math.sin(math.pi * w ** 0.8) * d["alza"]
    return a[0] + (b[0] - a[0]) * k, a[1] + (b[1] - a[1]) * k + sube, a[2] + (b[2] - a[2]) * k


def gait(p, t, run=False, back=False, side=0, crouch=False, trote=False):
    """Piernas de un ciclo con IK: el pie de apoyo va clavado al suelo. side: 1 hacia la izquierda, -1 hacia la derecha."""
    d = PASOS["trote_lateral" if trote and side else "trote_atras" if trote else "carrera" if run else "agachado" if crouch else "lateral" if side else "atras" if back else "paso"]
    bote = 0.028 * math.cos(4 * math.pi * (t - d["apoyo"] / 2)) if run else d.get("bote", 0.012) * math.cos(4 * math.pi * (t - d["apoyo"] / 2))
    h = d["h"] - bote if run else d["h"] + bote
    vai = d.get("vaiven", 0.0) * math.cos(2 * math.pi * (t - d["apoyo"] / 2))      # el peso pasa al pie de apoyo
    p.move((vai, 0, h - 0.93))
    av = {}
    for s_, o, ph in (("Left", 1, 0.0), ("Right", -1, 0.5)):
        u = t + ph
        if back:
            u = d["apoyo"] - u             # el mismo ciclo al revés
        fwd, z, inc = _pie(d, u)
        lat, y = -o * vai, fwd
        if side:
            lat = side * fwd * o + d["abre"]   # hacia fuera de su cadera; piernas abiertas para no cruzarse
            y, inc = 0.03 * o, min(0.0, inc)
        v = h - z
        plano = math.hypot(v, lat)
        dist = min(L_MUSLO + L_PIERNA - 0.002, math.hypot(plano, y))
        c = (L_MUSLO ** 2 + L_PIERNA ** 2 - dist * dist) / (2 * L_MUSLO * L_PIERNA)
        knee = 180 - math.degrees(math.acos(max(-1.0, min(1.0, c))))
        c2 = (L_MUSLO ** 2 + dist * dist - L_PIERNA ** 2) / (2 * L_MUSLO * dist)
        thigh = math.degrees(math.atan2(y, plano)) + math.degrees(math.acos(max(-1.0, min(1.0, c2))))
        legs(p, s_, thigh, knee, inc - thigh + knee, max(0.0, -inc), abduct=math.degrees(math.atan2(lat, v)))
        av[s_] = fwd / (d["rec"] / 2)
    return 0.0 if side else -(av["Left"] - av["Right"]) / 2


GF = ["Left_talon", "Left_punta", "Right_talon", "Right_punta"]
GC = GF + ["Left_rodilla", "Right_rodilla"]
GP = GC + ["pecho", "vientre"]
GS = GC + ["nalgas"]
GALL = GP + ["espalda", "nalgas", "cabeza"]


def cyc(frames, fn, step=2):
    fs = list(range(0, frames + 1, step))
    if fs[-1] != frames:
        fs.append(frames)
    return [fn(f, f / frames) for f in fs]


def prone_pose(lift=0.0, crawl=0.0):
    """lift levanta el pecho apoyado en los codos; crawl (−1..1) recoge una rodilla al arrastrarse."""
    p = Pose()
    p.rot("Hips", rx(84) @ rz(4 * crawl))
    p.rot("Spine", rx(-6 - 6 * lift) @ rz(-3 * crawl))
    p.rot("Chest", rx(-6 - 6 * lift))
    p.rot("UpperChest", rx(-4 - 4 * lift))
    p.rot("Neck", rx(-34))
    p.rot("Head", rx(-22))
    p.rot("LeftUpperArm", rx(-80) @ ry(30))
    p.rot("RightUpperArm", rx(-80) @ ry(-30))
    p.rot("LeftLowerArm", rz(-60))
    p.rot("RightLowerArm", rz(60))
    cL, cR = max(0.0, crawl), max(0.0, -crawl)
    legs(p, "Left", thigh=3 + 50 * cL, knee=8 + 70 * cL, foot=-60 + 20 * cL, abduct=12 + 30 * cL)
    legs(p, "Right", thigh=3 + 50 * cR, knee=10 + 70 * cR, foot=-60 + 20 * cR, abduct=14 + 30 * cR, twist=-10)
    return p


