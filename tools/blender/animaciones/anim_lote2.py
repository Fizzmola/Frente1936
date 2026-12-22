# -*- coding: utf-8 -*-
"""Lote 2 · Fusil de cerrojo: encarar, disparar, cerrojo, recargas (peine y bala a bala), sacar/guardar, cuerpo a cuerpo."""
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
for k_ in list(W):
    if k_ != "Fusil":
        bpy.data.objects.remove(W.pop(k_))
P2 = S.load_weapon("arsenal_herramientas/cerrojo/fusil_cerrojo_peine.blend", "PeineArma", wcol)
bpy.data.objects.remove(P2.pop("PeineArma"))
peine = list(P2.values())[0]
peine.name = "Peine"
PEINE_EN_ARMA = Vector(peine["offset_en_arma"])
W["Peine"] = peine
B2 = S.load_weapon("arsenal_herramientas/armas/fusil_largo_bayoneta.blend", "Fusil_Bayoneta", wcol)
for k_ in list(B2):
    if k_ != "Fusil_Bayoneta":
        bpy.data.objects.remove(B2.pop(k_))
W.update(B2)
pcol = S.collection("Piezas")
W["Bala"] = S.cylinder_prop("Bala", pcol, 0.078, 0.0055, S.brass())
W["Vaina"] = S.cylinder_prop("Vaina", pcol, 0.056, 0.006, S.brass())
rig = Rig(rig_obj)
REP = {}
F = "Fusil"
R, L = hands(F, "fusil")

knob = S.extreme(W[F], 0, -1)                 # bola del cerrojo (derecha del soldado)
AX_Z = knob.z
RAD = abs(knob.x)


def bolt(up, back):
    """Posición de la bola: up 0..1 (giro de 60°), back en metros hacia la culata."""
    a = math.radians(60 * up)
    return Vector((-RAD * math.cos(a), knob.y + back, AX_Z + RAD * math.sin(a)))


def r_bolt(up, back):
    p = bolt(up, back) + Vector((-0.03, 0.0, 0.01))
    return ("arma", F, tuple(p), (0.15, -0.45, -0.88), (1, 0, 0.1))


PORT = Vector((0.0, knob.y - 0.01, AX_Z + 0.01))         # ventana de expulsión / carga, sobre el cajón


def clip(name, frames, keys, capa="torso", loop=False, nota="", ev=None):
    bake_clip(rig, name, frames, keys, capa=capa, loop=loop, objs=W, report=REP)
    REP[name]["nota"] = nota
    if ev:
        S.add_markers(name, ev)
        REP[name]["eventos"] = {str(k2): v for k2, v in sorted(ev.items())}


def k(f, pose, w=None, r=R, l=L, props=None, ground=GF, ease=True):
    d = {F: w} if w is not None else {}
    d.update(props or {})
    return K(f, pose, r, l, W=d, ground=ground, ease=ease)


AIM = aim_body()
IDLE = idle_body()
ADS = ads(F, "fusil")


def ads_kick(kick):
    return ads(F, "fusil", pitch=7 * kick, back=0.045 * kick, down=-0.01 * kick)


def aim_recoil(kick):
    return aim_body(lean=6 - 4 * kick, head=10 - 3 * kick)


# ---- Encarar y disparar -----------------------------------------------------------------------------------------
clip("Fusil_Encarar", 8, [k(0, IDLE, ready()), k(8, AIM, ADS)], nota="De fusil bajo a la mira.")
clip("Fusil_Desencarar", 8, [k(0, AIM, ADS), k(8, IDLE, ready())])
clip("Fusil_Mira_Reposo", 40, cyc(40, lambda f, t: k(f, aim_body(lean=6 + 0.8 * math.sin(2 * math.pi * t)),
                                                     ads(F, "fusil", pitch=0.4 * math.sin(4 * math.pi * t)), ease=False), 4), loop=True,
     nota="Encarado con balanceo de respiración.")
clip("Fusil_Mira_Arriba", 1, [k(0, aim_body(lean=-22, neck=-6, head=4), ads(F, "fusil", pitch=45)), k(1, aim_body(lean=-22, neck=-6, head=4), ads(F, "fusil", pitch=45))],
     nota="Pose aditiva respecto a Fusil_Mira_Reposo: apuntar 45° arriba.")
clip("Fusil_Mira_Abajo", 1, [k(0, aim_body(lean=30, neck=12, head=14), ads(F, "fusil", pitch=-45)), k(1, aim_body(lean=30, neck=12, head=14), ads(F, "fusil", pitch=-45))],
     nota="Pose aditiva respecto a Fusil_Mira_Reposo: apuntar 45° abajo.")
clip("Fusil_Disparo_Mira", 10, [k(0, AIM, ADS), k(2, aim_recoil(1), ads_kick(1), ease=False), k(10, AIM, ADS)],
     nota="Retroceso desde la mira.", ev={0: "disparo"})
clip("Fusil_Disparo_Cadera", 10, [k(0, IDLE, hip()), k(2, idle_body(lean=-2), ("uc", M((-0.15, -0.3, 1.2), wrot(9, 4, -4))), ease=False),
                                  k(10, IDLE, hip())], nota="Disparo sin encarar.", ev={0: "disparo"})

# ---- Cerrojo entre disparos ------------------------------------------------------------------------------------
LOW = ads(F, "fusil", pitch=-6, back=0.01, down=0.03, roll=-8)
VA = lambda dx, dy, dz: ("arma", F, M(tuple(PORT + Vector((dx, dy, dz))), wrot(0, 90, 0)))
bk = [k(0, AIM, ADS, props={"Vaina": ("oculto",)}),
      k(3, AIM, LOW, r_bolt(0, 0), props={"Vaina": ("oculto",)}),
      k(6, AIM, LOW, r_bolt(1, 0), props={"Vaina": ("oculto",)}),
      k(9, AIM, LOW, r_bolt(1, 0.085), props={"Vaina": VA(0, 0.02, 0)}),
      k(12, AIM, LOW, r_bolt(1, 0.0), props={"Vaina": ("mundo", M((-0.6, -0.35, 1.9), wrot(40, 140, 0)))}, ease=False),
      k(13, AIM, LOW, r_bolt(1, 0.0), props={"Vaina": ("oculto",)}),
      k(15, AIM, LOW, r_bolt(0, 0), props={"Vaina": ("oculto",)}),
      k(19, AIM, ADS, props={"Vaina": ("oculto",)})]
clip("Fusil_Cerrojo", 19, bk, nota="Accionar el cerrojo sin bajar el arma del hombro.",
     ev={3: "mano_cerrojo", 6: "cerrojo_arriba", 9: "vaina_fuera", 12: "cerrojo_adelante", 15: "cerrojo_cerrado", 19: "listo"})

# ---- Recarga con peine -----------------------------------------------------------------------------------------
CHEST = ("uc", M((-0.06, -0.36, 1.22), wrot(10, 24, -28)))
POUCH = ("uc", (-0.12, -0.17, 1.02), (0.1, -0.2, -0.97), (0.2, 1, 0))
PE_HAND = ("manoR", M((0.0, 0.025, -0.035), wrot(90, 0, 0)))
PE_IN = lambda dz: ("arma", F, M(tuple(PEINE_EN_ARMA + Vector((0, 0, dz)))))
PE_TOP = ("arma", F, M(tuple(PEINE_EN_ARMA + Vector((-0.03, 0.0, 0.12)))))
r_peine = lambda dz: ("arma", F, tuple(PEINE_EN_ARMA + Vector((-0.012, 0.0, 0.07 + dz))), (0.2, -0.1, -0.97), (0.6, 0, -0.5))
RLB = AIM.copy()
rl_body = idle_body(lean=8, twist=-14, head=18, head_yaw=10, neck=10)
rk = [
    k(0, AIM, ADS, props={"Peine": ("oculto",)}),
    k(6, rl_body, CHEST, r_bolt(0, 0), props={"Peine": ("oculto",)}),
    k(10, rl_body, CHEST, r_bolt(1, 0), props={"Peine": ("oculto",)}),
    k(14, rl_body, CHEST, r_bolt(1, 0.085), props={"Peine": ("oculto",)}),
    k(21, rl_body, CHEST, POUCH, props={"Peine": ("oculto",)}),
    k(23, rl_body, CHEST, POUCH, props={"Peine": PE_HAND}),
    k(30, rl_body, CHEST, r_peine(0.03), props={"Peine": PE_IN(0.03)}),
    k(36, rl_body, CHEST, r_peine(-0.005), props={"Peine": PE_IN(0.0)}),
    k(40, rl_body, CHEST, r_peine(-0.03), props={"Peine": PE_IN(-0.022)}),
    k(43, rl_body, CHEST, r_bolt(1, 0.085), props={"Peine": PE_IN(-0.022)}),
    k(47, rl_body, CHEST, r_bolt(1, 0.0), props={"Peine": PE_TOP}, ease=False),
    k(48, rl_body, CHEST, r_bolt(1, 0.0), props={"Peine": ("oculto",)}),
    k(51, rl_body, CHEST, r_bolt(0, 0), props={"Peine": ("oculto",)}),
    k(58, AIM, ADS, props={"Peine": ("oculto",)}),
]
clip("Fusil_Recarga_Peine", 58, rk, nota="Peine entero de cinco cartuchos: abrir, peine, empujar con el pulgar, cerrar (el peine salta).",
     ev={10: "cerrojo_abierto", 23: "peine_en_mano", 30: "peine_puesto", 40: "cartuchos_dentro", 47: "peine_fuera", 51: "cerrojo_cerrado"})

# ---- Recarga bala a bala ---------------------------------------------------------------------------------------
BA_HAND = ("manoR", M((0.0, 0.03, -0.03), wrot(0, 90, 0)))
BA_IN = lambda dz: ("arma", F, M(tuple(PORT + Vector((0, 0.03, dz))), wrot(0, 0, 0)))
r_bala = lambda dz: ("arma", F, tuple(PORT + Vector((-0.02, 0.03, 0.06 + dz))), (0.2, -0.1, -0.97), (0.6, 0, -0.5))
clip("Fusil_Recarga_Bala_Inicio", 14, [k(0, AIM, ADS), k(6, rl_body, CHEST, r_bolt(0, 0)), k(10, rl_body, CHEST, r_bolt(1, 0)),
                                       k(14, rl_body, CHEST, r_bolt(1, 0.085))], nota="Abrir el cerrojo y quedarse listo para meter cartuchos.",
     ev={10: "cerrojo_abierto"})
clip("Fusil_Recarga_Bala", 16, [k(0, rl_body, CHEST, r_bolt(1, 0.085), props={"Bala": ("oculto",)}),
                                k(5, rl_body, CHEST, POUCH, props={"Bala": ("oculto",)}),
                                k(6, rl_body, CHEST, POUCH, props={"Bala": BA_HAND}),
                                k(11, rl_body, CHEST, r_bala(0.0), props={"Bala": BA_IN(0.005)}),
                                k(13, rl_body, CHEST, r_bala(-0.02), props={"Bala": BA_IN(-0.02)}),
                                k(14, rl_body, CHEST, r_bala(-0.02), props={"Bala": ("oculto",)}),
                                k(16, rl_body, CHEST, r_bolt(1, 0.085), props={"Bala": ("oculto",)})], loop=True,
     nota="Un cartucho; repetir tantas veces como falten.", ev={6: "bala_en_mano", 13: "bala_dentro"})
clip("Fusil_Recarga_Bala_Fin", 14, [k(0, rl_body, CHEST, r_bolt(1, 0.085)), k(4, rl_body, CHEST, r_bolt(1, 0.0)),
                                    k(7, rl_body, CHEST, r_bolt(0, 0)), k(14, AIM, ADS)], ev={4: "cerrojo_adelante", 7: "cerrojo_cerrado"})

# ---- Sacar y guardar (cambio de arma) ---------------------------------------------------------------------------
SH = ("uc", (-0.17, 0.17, 1.47), (0.3, 0.75, 0.6), (0.7, 0.2, -0.5))
FUERA = ("uc", M((-0.36, 0.1, 1.34), wrot(80, -40, 0)))
OVER = ("uc", M((-0.3, -0.12, 1.5), wrot(70, 10, -20)))
clip("Fusil_Sacar", 16, [k(0, IDLE, back_sling(), SH, ("fk",)), k(5, IDLE, back_sling(), r=SH, l=("fk",)),
                         k(8, idle_body(twist=-14), FUERA, l=("fk",)), k(11, idle_body(twist=-14), OVER, l=("fk",)), k(16, IDLE, ready())],
     nota="Del cuelgue a la espalda a las manos.", ev={5: "agarra", 16: "listo"})
clip("Fusil_Guardar", 20, [k(0, IDLE, ready()), k(6, idle_body(twist=-14), OVER, l=("fk",)), k(9, idle_body(twist=-14), FUERA, l=("fk",)), k(12, IDLE, back_sling(), r=SH, l=("fk",)),
                           k(20, IDLE, back_sling(), ("fk",), ("fk",))], nota="De las manos al cuelgue a la espalda.", ev={12: "suelta"})

# ---- Cuerpo a cuerpo --------------------------------------------------------------------------------------------
def lunge_body(k_):
    p = body(lean=6 + 18 * k_, twist=-24 + 30 * k_, head=6, hz=-0.03 - 0.06 * k_)
    legs(p, "Left", 8 + 40 * k_, 10 + 40 * k_, 8, abduct=4)
    legs(p, "Right", -4 - 22 * k_, 10 + 14 * k_, -6, toes=20 * k_, abduct=6)
    return p


clip("Culatazo", 20, [k(0, IDLE, ready()),
                      k(6, idle_body(twist=-30, lean=-4), ("uc", M((-0.25, 0.0, 1.25), wrot(-70, -20, 90)))),
                      k(11, lunge_body(1.0), ("uc", M((0.05, -0.5, 1.45), wrot(-110, 10, 90))), ease=False),
                      k(20, IDLE, ready())], capa="completo", nota="Golpe con la culata hacia delante.", ev={11: "golpe"})
RB, LB = hands("Fusil_Bayoneta", "fusil")
clip("Bayoneta", 20, [K(0, IDLE, RB, LB, W={"Fusil_Bayoneta": ready()}, ground=GF),
                      K(6, idle_body(twist=-30, lean=-2), RB, LB, W={"Fusil_Bayoneta": ("uc", M((-0.2, -0.1, 1.12), wrot(14, 18, -10)))}, ground=GF),
                      K(10, lunge_body(1.0), RB, LB, W={"Fusil_Bayoneta": ("uc", M((-0.09, -0.42, 1.17), wrot(6, 10, -10)))}, ground=GF, ease=False),
                      K(20, IDLE, RB, LB, W={"Fusil_Bayoneta": ready()}, ground=GF)], capa="completo",
     nota="Estocada con el fusil largo de bayoneta calada.", ev={10: "golpe"})

# ---- Tumbado ---------------------------------------------------------------------------------------------------
PADS = ads(F, "fusil", down=0.03)
clip("Tumbado_Disparo", 10, [k(0, prone_pose(0.3), PADS, ground=GP), k(2, prone_pose(0.25), ads(F, "fusil", pitch=3, back=0.04, down=0.02), ground=GP, ease=False),
                             k(10, prone_pose(0.3), PADS, ground=GP)], capa="completo", ev={0: "disparo"})
PLOW = ads(F, "fusil", pitch=-4, back=0.01, down=0.05, roll=-8)
clip("Tumbado_Cerrojo", 19, [k(0, prone_pose(0.3), PADS, ground=GP), k(3, prone_pose(0.3), PLOW, r_bolt(0, 0), ground=GP),
                             k(6, prone_pose(0.3), PLOW, r_bolt(1, 0), ground=GP), k(9, prone_pose(0.3), PLOW, r_bolt(1, 0.085), ground=GP),
                             k(12, prone_pose(0.3), PLOW, r_bolt(1, 0), ground=GP), k(15, prone_pose(0.3), PLOW, r_bolt(0, 0), ground=GP),
                             k(19, prone_pose(0.3), PADS, ground=GP)], capa="completo", ev={9: "vaina_fuera", 15: "cerrojo_cerrado"})

json.dump(REP, open(OUT.replace(".blend", ".json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
S.save(OUT)
print("LOTE2", len(REP), "clips;", "IK max", max(v["error_ik_max_m"] for v in REP.values()))
for n, v in REP.items():
    if v["error_ik_max_m"] > 0.02:
        print("  IK", n, v["por_mano"])
