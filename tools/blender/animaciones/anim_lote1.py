# -*- coding: utf-8 -*-
"""Lote 1 · Locomoción y posturas con el fusil en las manos (Fusilero, rig intacto)."""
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
W = S.load_weapon("arsenal_herramientas/cerrojo/fusil_cerrojo_reglamentario.blend", "Fusil", wcol)
for k in list(W):
    if k != "Fusil":
        bpy.data.objects.remove(W.pop(k))
rig = Rig(rig_obj)
REP = {}
R, L = hands("Fusil", "fusil")
F = "Fusil"


def clip(name, frames, keys, capa="completo", loop=False, nota=""):
    bake_clip(rig, name, frames, keys, capa=capa, loop=loop, objs=W, report=REP)
    REP[name]["nota"] = nota


def k(f, pose, wspec, ground=GF, ease=True, r=R, l=L):
    return K(f, pose, r, l, W={F: wspec}, ground=ground, ease=ease)


# ---- De pie -----------------------------------------------------------------------------------------------------
clip("Reposo_Fusil", 60, cyc(60, lambda f, t: k(f, idle_body(hz=-0.012 + 0.004 * math.sin(2 * math.pi * t), head_yaw=6 + 7 * math.sin(2 * math.pi * t),
                                                               lean=2 + 1.2 * math.sin(2 * math.pi * t)), ready(), ease=False), 4),
     loop=True, nota="Respiración; fusil bajo, preparado.")


def walk(t, back=False, side=0, run=False, crouch=False, lean=3, trote=False):
    p = body(lean=lean, twist=-8, head_yaw=6)
    sl = gait(p, t, run=run, back=back, side=side, crouch=crouch, trote=trote)
    p.rot("Hips", rz(4 * sl))
    p.rot("Spine", rz(-7 * sl))             # los hombros giran al revés que la cadera
    return p


clip("Paso_Fusil", 22, cyc(22, lambda f, t: k(f, walk(t), ready(), ease=False), 1), loop=True, nota="1,56 m/s; en el sitio.")
clip("Paso_Atras_Fusil", 24, cyc(24, lambda f, t: k(f, walk(t, back=True, lean=1), ready(), ease=False)), loop=True)
clip("Paso_Lateral_Izq", 20, cyc(20, lambda f, t: k(f, walk(t, side=1, lean=2), ready(), ease=False)), loop=True)
clip("Paso_Lateral_Der", 20, cyc(20, lambda f, t: k(f, walk(t, side=-1, lean=2), ready(), ease=False)), loop=True)

clip("Trote_Atras", 16, cyc(16, lambda f, t: k(f, walk(t, back=True, lean=6, trote=True), ready(), "no_hundir", ease=False), 1), loop=True, nota="Retroceder deprisa, 2,68 m/s.")
clip("Trote_Lateral_Izq", 14, cyc(14, lambda f, t: k(f, walk(t, side=1, lean=8, trote=True), ready(), "no_hundir", ease=False), 1), loop=True, nota="De lado deprisa, 2,36 m/s.")
clip("Trote_Lateral_Der", 14, cyc(14, lambda f, t: k(f, walk(t, side=-1, lean=8, trote=True), ready(), "no_hundir", ease=False), 1), loop=True)


def run(t, lean=14):
    p = body(lean=lean, twist=-16, head=-6)
    sl = gait(p, t, run=True)
    p.rot("Hips", rz(6 * sl))
    return p


clip("Carrera_Fusil", 20, cyc(20, lambda f, t: k(f, run(t), port(), "no_hundir", ease=False), 1), loop=True,
     nota="Fusil cruzado delante del pecho. Se puede mezclar con la capa de torso de cualquier arma.")


def lunge(lean, kL, kR, hz):
    p = body(lean=lean, twist=-12, head=-4, hz=hz)
    legs(p, "Left", thigh=kL[0], knee=kL[1], foot=kL[2])
    legs(p, "Right", thigh=kR[0], knee=kR[1], foot=kR[2], toes=kR[3] if len(kR) > 3 else 0)
    return p


clip("Arranque_Carrera", 12, [k(0, idle_body(), ready()),
                              k(5, lunge(20, (30, 40, 10), (-20, 25, -10, 25), -0.06), port()),
                              k(12, run(0.25), port())], nota="De reposo a Carrera_Fusil.")
clip("Frenada", 14, [k(0, run(0.0), port()), k(6, lunge(-6, (34, 30, 18), (-14, 30, -5, 10), -0.08), port()),
                     k(14, idle_body(), ready())], nota="De Carrera_Fusil a reposo.")

# ---- Agachado ---------------------------------------------------------------------------------------------------
def crouch(lean=6, twist=-10, k_=1.0, **kw):
    kw.setdefault("head", 4)
    p = body(lean=lean, twist=twist, **kw)
    crouch_legs(p, k_)
    return p


clip("Agachado_Reposo", 60, cyc(60, lambda f, t: k(f, crouch(lean=6 + 1.5 * math.sin(2 * math.pi * t)), ready(), GC, False), 4), loop=True)
clip("Agachado_Paso", 28, cyc(28, lambda f, t: k(f, walk(t, crouch=True, lean=18), ready(), GC, False)), loop=True,
     nota="Paso agachado, 1,15 m/s.")
clip("Pie_A_Agachado", 10, [k(0, idle_body(), ready(), GC), k(10, crouch(), ready(), GC)])
clip("Agachado_A_Pie", 12, [k(0, crouch(), ready(), GC), k(12, idle_body(), ready(), GC)])

# ---- Cuerpo a tierra --------------------------------------------------------------------------------------------
clip("Tumbado_Reposo", 60, cyc(60, lambda f, t: k(f, prone_pose(0.3 + 0.1 * math.sin(2 * math.pi * t)), ads(F, "fusil", down=0.03), GP, False), 6),
     loop=True, nota="Encarado tumbado, apoyado en los codos.")
def crawl(f, t):
    """El fusil va tumbado delante, cruzado, y avanza con las manos, que lo agarran por encima."""
    s = math.sin(2 * math.pi * t)
    w = M((-0.13, -0.84 - 0.05 * math.sin(4 * math.pi * t), 0.075), wrot(0, 72 + 8 * s, 90))
    def h(y):
        q = w @ Vector((0, y, 0))
        return ("mundo", (q.x, q.y + 0.02, q.z + 0.035), (0, -0.96, -0.2), (0, -0.2, -0.96), (0.9 if y < 0 else -0.9, 0.3, -0.1))
    return K(f, prone_pose(0.25, s), h(0.1), h(-0.3), W={F: ("mundo", w)}, ground=GP, ease=False)


clip("Tumbado_Arrastre", 48, cyc(48, crawl, 2), loop=True, nota="Arrastre con el fusil cruzado delante; 0,45 m/s.")
st = idle_body()
mid = crouch(lean=30, twist=-10)
kne = Pose()
kneel_legs(kne)
kne.rot("Spine", rx(30))
kne.rot("Chest", rx(15))
clip("Pie_A_Tumbado", 24, [k(0, st, ready(), GC), k(8, mid, ready(), GC), k(15, kne, ("uc", M((-0.12, -0.34, 1.12), wrot(30, 12, -10))), GC),
                           k(24, prone_pose(0.3), ads(F, "fusil", down=0.03), GP)], nota="Rodilla, manos al suelo y tumbarse.")
clip("Tumbado_A_Pie", 30, [k(0, prone_pose(0.3), ads(F, "fusil", down=0.03), GP), k(10, kne, ("uc", M((-0.12, -0.34, 1.12), wrot(30, 12, -10))), GC),
                           k(20, mid, ready(), GC), k(30, st, ready(), GC)])
clip("Agachado_A_Tumbado", 18, [k(0, crouch(), ready(), GC), k(8, kne, ("uc", M((-0.12, -0.34, 1.12), wrot(30, 12, -10))), GC),
                                k(18, prone_pose(0.3), ads(F, "fusil", down=0.03), GP)])
clip("Tumbado_A_Agachado", 20, [k(0, prone_pose(0.3), ads(F, "fusil", down=0.03), GP),
                                k(10, kne, ("uc", M((-0.12, -0.34, 1.12), wrot(30, 12, -10))), GC), k(20, crouch(), ready(), GC)])

# ---- Salto y franqueo -------------------------------------------------------------------------------------------
def jump_pose(crouch_k=0.0, tuck=0.0, hz=0.0, lean=6):
    p = body(lean=lean + 10 * crouch_k, twist=-10, hz=hz, head=-4)
    for s_, o in (("Left", 1), ("Right", -1)):
        legs(p, s_, thigh=4 + 50 * crouch_k + 55 * tuck + 6 * o * tuck, knee=6 + 85 * crouch_k + 80 * tuck, foot=2 + 30 * crouch_k + 15 * tuck,
             toes=0 if tuck else 10 * crouch_k, abduct=4)
    return p


clip("Salto_Impulso", 8, [k(0, idle_body(), ready()), k(4, jump_pose(0.6), ready()),
                          K(8, jump_pose(0.0, 0.0, 0.1, lean=4), R, L, W={F: port()}, ground=["Left_punta", "Right_punta"])],
     nota="Despegue en el sitio; la altura la pone el controlador.")
clip("Salto_Vuelo", 16, [K(0, jump_pose(0, 0.6), R, L, W={F: port()}), K(8, jump_pose(0, 0.75, 0.0, lean=8), R, L, W={F: port()}),
                         K(16, jump_pose(0, 0.6), R, L, W={F: port()})], loop=True, nota="En el aire, piernas recogidas.")
clip("Salto_Aterrizaje", 10, [K(0, jump_pose(0, 0.3), R, L, W={F: port()}, ground=["Left_punta", "Right_punta"]),
                              k(3, jump_pose(0.55), ready()), k(10, idle_body(), ready())])
clip("Aterrizaje_Fuerte", 22, [K(0, jump_pose(0, 0.3), R, L, W={F: port()}, ground=["Left_punta", "Right_punta"]),
                               k(4, jump_pose(1.0, lean=30), ("uc", M((-0.12, -0.31, 1.1), wrot(-8, 20, -20))), GC),
                               k(12, jump_pose(0.8, lean=22), ready(), GC), k(22, idle_body(), ready())],
     nota="Caída desde más de 2 m: amortigua con las rodillas y una mano.")


def vault(t):
    """Franqueo rápido de un muro de 0,9 m con el arma en las manos; root motion vertical (el controlador avanza 1,2 m)."""
    p = body(lean=20 + 25 * math.sin(math.pi * t), twist=-20 * math.sin(math.pi * t), side=-12 * math.sin(math.pi * t), head=-6)
    up = 0.45 * math.sin(math.pi * min(1.0, t * 1.15))
    p.move((0, 0, up))
    legs(p, "Left", thigh=20 + 70 * math.sin(math.pi * t), knee=20 + 90 * math.sin(math.pi * t), foot=10, abduct=6 + 30 * math.sin(math.pi * t))
    legs(p, "Right", thigh=10 + 40 * math.sin(math.pi * t), knee=10 + 100 * math.sin(math.pi * t), foot=10, abduct=10 + 40 * math.sin(math.pi * t))
    return p


vk = []
for f in range(0, 31, 3):
    t = f / 30
    on_wall = 0.2 < t < 0.55
    l = L   # franqueo rápido con las dos manos en el arma
    vk.append(K(f, vault(t), R, l, W={F: ("uc", M((-0.18, -0.15, 1.15), wrot(-40, 25, -25)))}, ease=False,
                ground=GF if t in (0.0, 1.0) else None))
clip("Franqueo_Muro", 30, vk, nota="Muro de 0,9 m. Movimiento vertical en la cadera; el avance de 1,2 m lo aplica el controlador.")

# ---- Asomarse ---------------------------------------------------------------------------------------------------
def peek(side, crouched=False, k_=1.0):
    d = dict(lean=6, twist=-24, neck=8, head=10, head_yaw=16, head_roll=8 + 14 * side * k_, hz=-0.02, side=24 * side * k_)
    p = crouch(**{k2: v for k2, v in d.items() if k2 not in ("hz",)}) if crouched else body(**d)
    if not crouched:
        stand_legs(p, 1.2, knee=8)
        p.move((-0.08 * side * k_, 0, 0))
    return p


for side, nm in ((1, "Izq"), (-1, "Der")):
    clip("Asomar_" + nm, 12, [k(0, aim_body(), ads(F, "fusil")), k(12, peek(side), ads(F, "fusil"))],
         nota="Pose final para mezclar con el encarado (0 = recto, 1 = asomado).")
    clip("Asomar_Agachado_" + nm, 12, [k(0, peek(side, True, 0.0), ads(F, "fusil"), GC), k(12, peek(side, True), ads(F, "fusil"), GC)])
pp_lo = crouch(lean=10)
pp_hi = body(lean=8, twist=-24, neck=8, head=10, head_yaw=16, head_roll=8, hz=-0.25)
legs(pp_hi, "Left", 40, 60, 14, abduct=6)
legs(pp_hi, "Right", 10, 70, -12, toes=40, abduct=8)
clip("Asomar_Parapeto", 16, [k(0, pp_lo, ready(), GC), k(16, pp_hi, ads(F, "fusil"), GC)],
     nota="De agachado tras un parapeto de 1 m a encarar por encima.")

json.dump(REP, open(os.path.join(os.path.dirname(OUT), "01_locomocion_posturas.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
S.save(OUT)
print("LOTE1", len(REP), "clips;", "IK max", max(v["error_ik_max_m"] for v in REP.values()))
for n, v in REP.items():
    if v["error_ik_max_m"] > 0.02:
        print("  IK", n, v["por_mano"])
