# -*- coding: utf-8 -*-
"""Lote 4 · Granadas, reacciones a impactos, muertes, acciones de clase y gestos de mando."""
import bpy, sys, os, json, math
sys.path.insert(0, os.path.dirname(__file__))
from anim_lib import *
from anim_poses import *
import anim_scene as S
from mathutils import Vector

A = sys.argv[sys.argv.index("--") + 1:]
ROOT, OUT = A[0], A[1]
S.setup(ROOT)
rig_obj, col = S.load_soldier()
wcol = S.collection("Armas")
pcol = S.collection("Piezas")
W = {}
fz = S.load_weapon("arsenal_herramientas/cerrojo/fusil_cerrojo_reglamentario.blend", "Fusil", wcol)
for k_ in list(fz):
    if k_ != "Fusil":
        bpy.data.objects.remove(fz.pop(k_))
W.update(fz)
W.update(S.load_objects("arsenal_herramientas/armas/granadas_explosivos.blend", ["Granada_Mango", "Carga_Demolicion"], pcol))
W.update(S.load_objects("clases_armas_equipo/equipo_clases.blend", ["Asalto_Granada_Redonda", "Asalto_Granada_Humo", "Apoyo_Caja_Municion"], pcol))
W.update(S.load_objects("equipo/equipo_sanitario.blend", ["Sanitario_Vendaje"], pcol))
W.update(S.load_objects("soldados_clases/equipo_ingeniero.blend", ["Ingeniero_Martillo"], pcol))
W.update(S.load_objects("arsenal_herramientas/herramientas/herramientas_zapador.blend", ["Herramienta_Cizalla_Alambre"], pcol))
rig = Rig(rig_obj)
REP = {}
F = "Fusil"
FR, FL = hands(F, "fusil")
FREE = ("fk",)


def clip(name, frames, keys, capa="completo", loop=False, nota="", ev=None):
    bake_clip(rig, name, frames, keys, capa=capa, loop=loop, objs=W, report=REP)
    REP[name]["nota"] = nota
    if ev:
        S.add_markers(name, ev)
        REP[name]["eventos"] = {str(k2): v for k2, v in sorted(ev.items())}


def kk(f, pose, wd, r=FREE, l=FREE, ground=GF, ease=True):
    d = {F: back_sling()}
    d.update(wd)
    return K(f, pose, r, l, W=d, ground=ground, ease=ease)


IDLE = idle_body()

# ==== Granadas ===================================================================================================
BELT_R = ("uc", (-0.14, -0.15, 1.02), (0.1, -0.2, -0.97), (0.3, 1, 0))
IN_R = ("manoR", M((0.0, 0.035, -0.04)))
PIN_L = ("uc", (-0.06, -0.32, 1.25), (0.3, -0.6, 0.7), (-0.5, 0.2, -0.8))
HOLD_R = ("uc", (-0.1, -0.3, 1.25), (0.2, -0.3, 0.93), (0.8, 0, -0.5))
BACK_R = ("uc", (-0.4, 0.2, 1.66), (0.1, 0.4, 0.9), (0.6, -0.6, 0.4))
REL_R = ("uc", (-0.22, -0.45, 1.75), (0.0, -0.8, 0.6), (0.3, 0.3, -0.9))
FOLL_R = ("uc", (-0.05, -0.45, 1.0), (0.2, -0.5, -0.84), (0.5, 0.5, -0.7))
L_AIM = ("uc", (0.25, -0.45, 1.6), (0, -0.9, 0.4), (-0.3, 0, -0.95))


def throw_body(ph):
    """ph: 0 preparado, 1 armado (girado atrás), 2 suelta, 3 acompañamiento."""
    vals = {0: dict(lean=4, twist=0), 1: dict(lean=-10, twist=-38, side=6, head_yaw=30), 2: dict(lean=14, twist=22, side=-4, head_yaw=-10),
            3: dict(lean=26, twist=30, head=8, head_yaw=-16)}[ph]
    p = body(**vals)
    if ph == 1:
        legs(p, "Left", 22, 18, 10, abduct=4)
        legs(p, "Right", -8, 14, -4, abduct=6)
    elif ph >= 2:
        legs(p, "Left", 26, 22, 12, abduct=4)
        legs(p, "Right", -22, 18, -10, toes=30, abduct=6)
    else:
        stand_legs(p, 1.0)
    return p


def throw_keys(g, crouched=False):
    def B(ph):
        p = throw_body(ph)
        if crouched:
            p.move((0, 0, -0.35))
            crouch_legs(p)
        return p

    gr = GC if crouched else GF
    fly = [("mundo", M((-0.2, -1.4, 2.3))), ("mundo", M((-0.2, -3.0, 2.6)))]
    return [kk(0, B(0), {g: ("oculto",)}, FREE, FREE, gr),
            kk(6, B(0), {g: ("oculto",)}, BELT_R, FREE, gr),
            kk(7, B(0), {g: IN_R}, BELT_R, FREE, gr),
            kk(12, B(0), {g: IN_R}, HOLD_R, PIN_L, gr),
            kk(20, B(1), {g: IN_R}, BACK_R, L_AIM, gr),
            kk(25, B(2), {g: IN_R}, REL_R, FREE, gr, ease=False),
            kk(28, B(2), {g: fly[0]}, FOLL_R, FREE, gr, ease=False),
            kk(31, B(3), {g: fly[1]}, FOLL_R, FREE, gr, ease=False),
            kk(32, B(3), {g: ("oculto",)}, FOLL_R, FREE, gr),
            kk(40, B(0), {g: ("oculto",)}, FREE, FREE, gr)]


EVG = {7: "granada_en_mano", 12: "anilla", 25: "suelta"}
clip("Granada_Lanzar", 40, throw_keys("Asalto_Granada_Redonda"), nota="Granada redondeada: cinturón, anilla, armar el brazo y lanzar por encima del hombro.", ev=EVG)
clip("Granada_Mango_Lanzar", 40, throw_keys("Granada_Mango"), nota="Granada de mango, mismo gesto con más brazo.", ev=EVG)
clip("Granada_Lanzar_Agachado", 40, throw_keys("Asalto_Granada_Redonda", True), nota="Lanzamiento desde agachado.", ev=EVG)
low = body(lean=30, twist=10, head=-4, hz=-0.2)
legs(low, "Left", 50, 60, 14, abduct=4)
legs(low, "Right", -10, 40, -10, toes=30, abduct=6)
UNDER_R = ("uc", (-0.25, -0.45, 0.88), (0.0, -0.6, -0.8), (0.0, 0.8, -0.6))
G2 = "Asalto_Granada_Humo"
clip("Granada_Humo_Rodar", 32, [kk(0, IDLE, {G2: ("oculto",)}), kk(6, IDLE, {G2: ("oculto",)}, BELT_R), kk(7, IDLE, {G2: IN_R}, BELT_R),
                                kk(13, IDLE, {G2: IN_R}, HOLD_R, PIN_L), kk(20, idle_body(lean=12, twist=-20), {G2: IN_R}, ("uc", (-0.28, 0.2, 1.0), (0, 0.35, -0.94), (0.75, -0.6, 0.2))),
                                kk(24, low, {G2: IN_R}, UNDER_R, FREE, GC, ease=False), kk(28, low, {G2: ("mundo", M((-0.2, -1.6, 0.05), wrot(0, 0, 90)))}, UNDER_R, FREE, GC, ease=False),
                                kk(29, low, {G2: ("oculto",)}, UNDER_R, FREE, GC), kk(32, IDLE, {G2: ("oculto",)})],
     nota="Granada cilíndrica de humo rodada por el suelo.", ev={7: "granada_en_mano", 13: "anilla", 24: "suelta"})

# ==== Reacciones a impactos (capa de torso, con el fusil en las manos) ==========================================
def hit(lean=0, twist=0, side=0, head=0):
    p = idle_body(lean=lean, twist=-8 + twist, side=side, head=head)
    return p


def wk(f, pose, w):
    return K(f, pose, FR, FL, W={F: w}, ground=GF)


for nm, d in (("Frente", dict(lean=-14, head=-10)), ("Espalda", dict(lean=16, head=12)), ("Izq", dict(side=-14, twist=-12)), ("Der", dict(side=14, twist=12))):
    clip("Impacto_" + nm, 14, [wk(0, IDLE, ready()), wk(3, hit(**d), ready(pitch=-26), ), wk(14, IDLE, ready())], capa="torso",
         nota="Reacción a un impacto; se suma sobre la locomoción.")

# ==== Muertes ===================================================================================================
def lying_back(k=1.0):
    p = Pose()
    p.rot("Hips", rx(-88 * k))
    p.rot("Neck", rx(10 * k))
    p.rot("Head", rz(30 * k))
    arms_down(p, swing_l=-20 * k, swing_r=10 * k, elbow=30 * k, down=74 - 50 * k)
    legs(p, "Left", 10 * k, 30 * k, -40 * k, abduct=12 * k)
    legs(p, "Right", 4 * k, 8 * k, -50 * k, abduct=16 * k)
    return p


def lying_front(k=1.0):
    p = Pose()
    p.rot("Hips", rx(86 * k) @ rz(6 * k))
    p.rot("Neck", rx(-20 * k))
    p.rot("Head", rz(-70 * k))
    arms_down(p, swing_l=40 * k, swing_r=-10 * k, elbow=40 * k, down=74 - 30 * k)
    legs(p, "Left", 6 * k, 30 * k, -50 * k, abduct=10 * k)
    legs(p, "Right", -2 * k, 10 * k, -55 * k, abduct=14 * k, twist=-10 * k)
    return p


def knees(lean=20):
    p = body(lean=lean, head=10, side=-6)
    kneel_legs(p)
    return p


def side_fall():
    p = knees(10)
    p.rot("Hips", ry(-82))
    p.rot("Head", ry(30))
    return p


DROP = lambda pos, yaw: ("mundo", M(pos, wrot(0, yaw, 90)))


def cede(pitch, muslo, rodilla, atras, lean, head):
    """Las rodillas ceden y el cuerpo se sienta hacia atrás con los pies planos."""
    p = body(lean=lean, head=head)
    p.rot("Hips", rx(pitch))
    p.move((0, atras, 0))
    for s_, d_ in (("Left", 0), ("Right", 9)):
        legs(p, s_, thigh=muslo + d_, knee=rodilla + d_, foot=rodilla - (muslo - pitch), abduct=6 + d_ / 2)
    return p


def tendido():
    """Boca arriba, una rodilla algo doblada y caída hacia fuera."""
    p = lying_back(1.0)
    p.move((0, 0.35, 0))
    legs(p, "Right", thigh=24, knee=46, foot=-14, abduct=22, twist=-24)
    return p


clip("Muerte_Atras", 50, [wk(0, IDLE, ready()), K(5, idle_body(lean=-16, twist=8, head=-14), FR, FREE, W={F: ready(pitch=10)}, ground=GF),
                          K(12, cede(-8, 34, 62, 0.12, -10, 6), FREE, FREE, W={F: ("mundo", M((-0.42, -0.5, 0.45), wrot(-20, 20, 90)))}, ground=GF),
                          K(20, cede(-26, 72, 92, 0.32, -6, 18), FREE, FREE, W={F: DROP((-0.6, -0.2, 0.02), 30)}, ground=GALL),
                          K(29, tendido(), FREE, FREE, W={F: DROP((-0.6, -0.2, 0.02), 30)}, ground=GALL),
                          K(50, tendido(), FREE, FREE, W={F: DROP((-0.6, -0.2, 0.02), 30)}, ground=GALL)],
     nota="Las rodillas ceden, cae sentado y de espaldas; el fusil cae a su derecha.", ev={6: "suelta_arma", 29: "golpe_suelo"})
clip("Muerte_Frente", 50, [wk(0, IDLE, ready()), K(8, knees(30), FREE, FREE, W={F: ("mundo", M((-0.3, -0.45, 0.3), wrot(-50, 10, 90)))}, ground=GC),
                           K(22, lying_front(0.9), FREE, FREE, W={F: DROP((-0.45, -0.5, 0.02), 10)}, ground=GALL, ease=False),
                           K(26, lying_front(1.0), FREE, FREE, W={F: DROP((-0.45, -0.5, 0.02), 10)}, ground=GALL),
                           K(50, lying_front(1.0), FREE, FREE, W={F: DROP((-0.45, -0.5, 0.02), 10)}, ground=GALL)],
     nota="Se dobla, cae de rodillas y de bruces.", ev={4: "suelta_arma", 8: "rodillas", 22: "golpe_suelo"})
clip("Muerte_Rodillas", 56, [wk(0, IDLE, ready()), K(10, knees(10), FR, FREE, W={F: ("uc", M((-0.18, -0.33, 1.08), wrot(-12, 14, -20)))}, ground=GC),
                             K(24, knees(25), FREE, FREE, W={F: DROP((-0.35, -0.4, 0.02), 60)}, ground=GC),
                             K(38, side_fall(), FREE, FREE, W={F: DROP((-0.35, -0.4, 0.02), 60)}, ground=GALL, ease=False),
                             K(56, side_fall(), FREE, FREE, W={F: DROP((-0.35, -0.4, 0.02), 60)}, ground=GALL)],
     nota="Se arrodilla, suelta el fusil y cae de lado.", ev={10: "rodillas", 20: "suelta_arma", 38: "golpe_suelo"})

# ==== Acciones de clase =========================================================================================
def kneel_work(lean=28, twist=0, head=20):
    p = body(lean=lean, twist=twist, head=head, neck=10)
    kneel_legs(p)
    return p


PAT = Vector((0.0, -0.5, 0.4))               # pecho de un compañero tumbado delante
VEN = "Sanitario_Vendaje"


def bajar(k_):
    p = body(lean=20 * k_, head=6)
    crouch_legs(p, k_)
    return p


def rodilla_arriba(lean=30):
    """Entre las dos rodillas y una: la derecha sigue en el suelo y el pie izquierdo pasa delante."""
    p = body(lean=lean, head=8)
    legs(p, "Right", thigh=-10, knee=120, foot=-34, toes=-36, abduct=8)
    legs(p, "Left", thigh=75, knee=125, foot=24, abduct=8)
    return p


def heal_hand(t, side):
    a = 2 * math.pi * t + (0 if side == "R" else math.pi)
    p = PAT + Vector((0.12 * math.cos(a) * (-1 if side == "R" else 1), 0.06 * math.sin(a), 0.08 + 0.05 * math.sin(a)))
    s = -1 if side == "R" else 1
    return ("mundo", tuple(p), (0.4 * -s, -0.6, -0.7), (0.6 * -s, 0, -0.8))


hk = []
for f in range(0, 49, 4):
    t = f / 48
    hk.append(kk(f, kneel_work(32 + 3 * math.sin(2 * math.pi * t)), {VEN: ("manoR", M((0, 0.03, -0.045), wrot(0, 0, 90)))}, heal_hand(t, "R"), heal_hand(t, "L"), GC, ease=False))
clip("Sanitario_Curar", 48, hk, loop=True, nota="De rodillas, venda a un compañero tumbado delante (pecho a 0,6 m).")
clip("Sanitario_Arrodillarse", 16, [kk(0, IDLE, {VEN: ("oculto",)}), kk(6, bajar(0.6), {VEN: ("oculto",)}, BELT_R, FREE, GC),
                                    kk(10, bajar(1.0), {VEN: ("manoR", M((0, 0.03, -0.045), wrot(0, 0, 90)))}, BELT_R, FREE, GC),
                                    kk(16, kneel_work(32), {VEN: ("manoR", M((0, 0.03, -0.045), wrot(0, 0, 90)))}, heal_hand(0, "R"), heal_hand(0, "L"), GC)],
     nota="Entrada a Sanitario_Curar: saca la venda.", ev={10: "venda_en_mano"})

MART = "Ingeniero_Martillo"
NAIL = Vector((-0.05, -0.45, 0.32))
HAM_IN = ("manoR", M((0.08, 0.02, -0.035)))
up_r = ("mundo", tuple(NAIL + Vector((-0.12, 0.25, 0.42))), (0, 0.3, 0.95), (0.9, 0, -0.3))
hit_r = ("mundo", tuple(NAIL + Vector((-0.08, 0.08, 0.1))), (0, -0.5, -0.86), (0.9, 0, 0.1))
hold_l = ("mundo", tuple(NAIL + Vector((0.07, 0.0, 0.03))), (-0.4, -0.5, -0.76), (0, 0, -1))
clip("Ingeniero_Martillar", 20, [kk(0, kneel_work(34), {MART: HAM_IN}, up_r, hold_l, GC), kk(8, kneel_work(36), {MART: HAM_IN}, hit_r, hold_l, GC, ease=False),
                                 kk(10, kneel_work(35), {MART: HAM_IN}, hit_r, hold_l, GC), kk(20, kneel_work(34), {MART: HAM_IN}, up_r, hold_l, GC)], loop=True,
     nota="De rodillas, martillea delante (para reparar o clavar).", ev={8: "golpe"})
CIZ = "Herramienta_Cizalla_Alambre"
WIRE = Vector((0.0, -0.78, 0.5))
ciz_r = lambda c: ("mundo", tuple(WIRE + Vector((-0.075 - 0.02 * c, 0.6, 0.0))), (0.25, -0.95, 0.0), (0.9, 0.2, 0))
ciz_l = lambda c: ("mundo", tuple(WIRE + Vector((0.075 + 0.02 * c, 0.6, 0.0))), (-0.25, -0.95, 0.0), (-0.9, 0.2, 0))
CIZ_IN = ("mundo", M(tuple(WIRE + Vector((0.0, 0.3, 0.0)))))      # la boca de la cizalla es -Y: mira al alambre
clip("Ingeniero_Cortar_Alambre", 24, [kk(0, kneel_work(20, head=8), {CIZ: CIZ_IN}, ciz_r(1), ciz_l(1), GC), kk(10, kneel_work(22, head=8), {CIZ: CIZ_IN}, ciz_r(0), ciz_l(0), GC, ease=False),
                                      kk(14, kneel_work(22, head=8), {CIZ: CIZ_IN}, ciz_r(0), ciz_l(0), GC), kk(24, kneel_work(20, head=8), {CIZ: CIZ_IN}, ciz_r(1), ciz_l(1), GC)],
     loop=True, nota="Corta alambrada a la altura del pecho estando de rodillas.", ev={10: "corte"})
CA = "Carga_Demolicion"
spot = Vector((0.0, -0.42, 0.0))
APOYO_L = ("mundo", (0.24, -0.33, 0.12), (0.1, -0.98, -0.1), (0, 0, -1))      # la mano libre se apoya en el suelo
LLEVA = ("uc", (0.14, 0.05, 1.05), (0, 0.3, -0.95), (-0.3, -1, 0))
EN_L = ("manoL", M((0, 0.06, -0.05)))
sobre = lambda x, y, z: ("mundo", tuple(spot + Vector((x, y, z))), (0, -0.5, -0.86), (0, 0, -1))
clip("Ingeniero_Colocar_Carga", 72, [kk(0, IDLE, {CA: ("oculto",)}), kk(8, IDLE, {CA: ("oculto",)}, FREE, LLEVA), kk(10, IDLE, {CA: EN_L}, FREE, LLEVA),
                                     kk(20, bajar(1.0), {CA: EN_L}, FREE, ("uc", (0.14, -0.25, 1.05), (0, -0.7, -0.7), (-0.3, 0, -1)), GC),
                                     kk(24, rodilla_arriba(26), {CA: EN_L}, FREE, ("uc", (0.14, -0.3, 1.0), (0, -0.7, -0.7), (-0.3, 0, -1)), GC),
                                     kk(29, kneel_work(34), {CA: EN_L}, sobre(-0.12, 0.1, 0.2), sobre(0.08, 0.06, 0.2), GC),
                                     kk(34, kneel_work(36), {CA: ("mundo", M(tuple(spot)))}, sobre(-0.1, 0.06, 0.15), sobre(0.08, 0.06, 0.16), GC),
                                     kk(41, kneel_work(35), {CA: ("mundo", M(tuple(spot)))}, sobre(0.0, 0.05, 0.16), APOYO_L, GC),
                                     kk(48, kneel_work(35), {CA: ("mundo", M(tuple(spot)))}, sobre(0.02, 0.06, 0.17), APOYO_L, GC),
                                     kk(54, rodilla_arriba(), {CA: ("mundo", M(tuple(spot)))}, FREE, FREE, GC),
                                     kk(60, bajar(1.0), {CA: ("mundo", M(tuple(spot)))}, FREE, FREE, GC),
                                     kk(72, IDLE, {CA: ("mundo", M(tuple(spot)))})],
     nota="Saca la carga del macuto, se arrodilla, la coloca a 0,6 m, arma el detonador y se levanta.", ev={10: "carga_en_mano", 34: "colocada", 48: "armada"})
CJ = "Apoyo_Caja_Municion"
give = ("oculto",)
CJ_SUELO = ("mundo", M((0.0, -0.44, 0.09)))
CJ_R = ("arma", CJ, (-0.2, 0.02, 0.03), (0.15, -0.65, -0.75), (1, 0, 0))
CJ_L = ("arma", CJ, (0.2, 0.02, 0.03), (-0.15, -0.65, -0.75), (-1, 0, 0))
caja = lambda x, y, z: ("uc", M((x, y, z)))
clip("Apoyo_Dar_Municion", 64, [kk(0, IDLE, {CJ: CJ_SUELO}), kk(10, bajar(1.0), {CJ: CJ_SUELO}, FREE, FREE, GC), kk(14, rodilla_arriba(32), {CJ: CJ_SUELO}, FREE, FREE, GC),
                                kk(18, kneel_work(54), {CJ: CJ_SUELO}, CJ_R, CJ_L, GC), kk(21, kneel_work(54), {CJ: CJ_SUELO}, CJ_R, CJ_L, GC),
                                kk(26, rodilla_arriba(30), {CJ: caja(0.0, -0.4, 1.0)}, CJ_R, CJ_L, GC), kk(31, bajar(1.0), {CJ: caja(0.0, -0.36, 1.12)}, CJ_R, CJ_L, GC), kk(41, idle_body(lean=-3), {CJ: caja(0.0, -0.33, 1.08)}, CJ_R, CJ_L),
                                kk(48, idle_body(lean=6, twist=-38), {CJ: caja(0.0, -0.46, 1.14)}, CJ_R, CJ_L), kk(52, idle_body(lean=6, twist=-38), {CJ: caja(0.0, -0.46, 1.14)}, CJ_R, CJ_L),
                                kk(53, idle_body(lean=6, twist=-38), {CJ: give}, ("uc", (-0.2, -0.36, 1.17), (0.15, -0.65, -0.75), (1, 0, 0)), ("uc", (0.2, -0.36, 1.17), (-0.15, -0.65, -0.75), (-1, 0, 0))),
                                kk(64, IDLE, {CJ: give})], nota="Se arrodilla, coge la caja con las dos manos, se levanta y la entrega a su derecha (desaparece al recogerla él).",
     ev={21: "coge_caja", 52: "entrega"})

# ==== Gestos de mando (capa de torso) ===========================================================================
PT = ("uc", (-0.26, -0.58, 1.48), (0, -0.98, 0.15), (0.1, 0, -1))
FIST = ("uc", (-0.27, -0.06, 1.9), (0, -0.1, 0.99), (1, 0, 0))
PALM_DN = ("uc", (-0.24, -0.5, 1.15), (0, -0.98, 0), (0, 0, -1))
PALM_DN2 = ("uc", (-0.24, -0.45, 0.95), (0, -0.98, -0.1), (0, 0, -1))
circle = lambda t: ("uc", (-0.18 + 0.12 * math.cos(2 * math.pi * t), -0.1 + 0.12 * math.sin(2 * math.pi * t), 1.92), (0, 0, 1), (0, 1, 0))
G_B = idle_body(twist=-10, head_yaw=10)
clip("Gesto_Avanzar", 24, [kk(0, IDLE, {}), kk(6, G_B, {}, ("uc", (-0.26, -0.1, 1.75), (0, -0.3, 0.95), (0.1, 1, 0))),
                           kk(14, idle_body(twist=-14, lean=6), {}, PT), kk(24, IDLE, {})], capa="torso", nota="Brazo arriba y adelante: ¡avanzad!")
clip("Gesto_Alto", 20, [kk(0, IDLE, {}), kk(7, G_B, {}, FIST), kk(14, G_B, {}, FIST), kk(20, IDLE, {})], capa="torso", nota="Puño en alto: ¡alto!")
clip("Gesto_Agruparse", 24, [kk(f, G_B, {}, circle(f / 24), ease=False) for f in range(0, 25, 3)], capa="torso", loop=True,
     nota="Mano en círculo sobre la cabeza: ¡a mí!")
clip("Gesto_Agacharse", 20, [kk(0, IDLE, {}), kk(6, G_B, {}, PALM_DN), kk(12, idle_body(lean=8), {}, PALM_DN2), kk(20, IDLE, {})], capa="torso",
     nota="Palma hacia abajo: ¡cuerpo a tierra!")
clip("Gesto_Senalar", 20, [kk(0, IDLE, {}), kk(8, idle_body(twist=-20, head_yaw=20), {}, ("uc", (-0.3, -0.56, 1.5), (-0.3, -0.95, 0.1), (0.1, 0, -1))),
                           kk(14, idle_body(twist=-20, head_yaw=20), {}, ("uc", (-0.3, -0.56, 1.5), (-0.3, -0.95, 0.1), (0.1, 0, -1))), kk(20, IDLE, {})],
     capa="torso", nota="Señala un objetivo con el brazo extendido.")

json.dump(REP, open(OUT.replace(".blend", ".json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
S.save(OUT)
print("LOTE4", len(REP), "clips;", "IK max", max(v["error_ik_max_m"] for v in REP.values()))
for n, v in REP.items():
    if v["error_ik_max_m"] > 0.03:
        print("  IK", n, v["por_mano"])
