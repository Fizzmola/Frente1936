# -*- coding: utf-8 -*-
"""Lote 3 · Familias de armas: pistola, revólver, subfusil, escopetas, arma de apoyo con bípode, ametralladora y mortero."""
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


def only_main(d, key):
    for k_ in list(d):
        if k_ != key:
            bpy.data.objects.remove(d.pop(k_))
    return d


CAT = "catalogo_armas_estacion/armas/"
W.update(only_main(S.load_weapon("arsenal_herramientas/cerrojo/fusil_cerrojo_reglamentario.blend", "Fusil", wcol), "Fusil"))
W.update(S.load_weapon(CAT + "pistola_compacta.blend", "Pistola", wcol))
W.update(S.load_weapon(CAT + "revolver_servicio.blend", "Revolver", wcol))
W.update(S.load_weapon(CAT + "subfusil_compacto.blend", "Subfusil", wcol))
W.update(S.load_weapon("arsenal_herramientas/armas_2/escopeta_corredera.blend", "Escopeta", wcol))
W.update(S.load_weapon(CAT + "escopeta_dos_canones.blend", "Escopeta2", wcol))
W.update(S.load_weapon(CAT + "arma_apoyo_bipode.blend", "Apoyo", wcol))
mg = S.load_weapon("arsenal_herramientas/armas/ametralladora_pesada.blend", "Ametralladora", wcol)
mo = S.load_weapon("arsenal_herramientas/armas/mortero_ligero.blend", "Mortero", wcol)
W.update(mg)
W.update(mo)
NOTAS_SEP = []
W["Subfusil_Cargador"], n1 = S.split_part(W["Subfusil"], "Subfusil_Cargador", lambda c: -0.082 < c.y < -0.026 and c.z < -0.011, (0, -0.054, -0.012))
W["Escopeta2_Canones"], n2 = S.split_part(W["Escopeta2"], "Escopeta2_Canones", lambda c: c.y < -0.066, (0, -0.066, -0.028))
W["Apoyo_Cargador"], n3 = S.split_part(W["Apoyo"], "Apoyo_Cargador", lambda c: c.z > 0.03 and -0.11 < c.y < 0.11, (0, 0, 0.05))
NOTAS_SEP = {"Subfusil_Cargador": n1, "Escopeta2_Canones": n2, "Apoyo_Cargador": n3}
mat_d = W["Pistola"].data.materials[0]
W["Pistola_Cargador"] = S.box_prop("Pistola_Cargador", pcol, (-0.0085, -0.012, -0.085), (0.0085, 0.012, 0.0), mat_d)
for n_ in ("Bala", "Bala2"):
    W[n_] = S.cylinder_prop(n_, pcol, 0.065, 0.0095, S.brass())       # cartucho de escopeta
for n_ in ("Vaina", "Vaina2"):
    W[n_] = S.cylinder_prop(n_, pcol, 0.06, 0.0095, S.brass())
W["Cartucho_Revolver"] = S.cylinder_prop("Cartucho_Revolver", pcol, 0.035, 0.0048, S.brass())
W["Cargador_Nuevo"] = S.box_prop("Cargador_Nuevo", pcol, (-0.011, -0.022, -0.16), (0.011, 0.022, 0.0), W["Subfusil"].data.materials[0])
rig = Rig(rig_obj)
REP = {}


def _mira_abajo(k_):
    k_.pose = k_.pose.copy()
    k_.pose.rot("Neck", rx(9))
    k_.pose.rot("Head", rx(17))


def clip(name, frames, keys, capa="torso", loop=False, nota="", ev=None):
    if "_Recarga" in name:                 # al recargar se mira el arma; encarado o al acabar, al frente
        for k_ in keys:
            extremo = name.endswith("_Recarga") and k_.frame in (0, frames)
            if not extremo and k_.pose is not AIM and k_.pose is not P_AIM_BODY:
                _mira_abajo(k_)
    bake_clip(rig, name, frames, keys, capa=capa, loop=loop, objs=W, report=REP)
    REP[name]["nota"] = nota
    if ev:
        S.add_markers(name, ev)
        REP[name]["eventos"] = {str(k2): v for k2, v in sorted(ev.items())}


def kk(f, pose, wd, r, l, ground=GF, ease=True):
    return K(f, pose, r, l, W=wd, ground=ground, ease=ease)


IDLE = idle_body()
AIM = aim_body()
SLING = {"Fusil": back_sling()}


def with_sling(d):
    x = dict(SLING)
    x.update(d)
    return x


def held(fam, w):
    return hands(w, fam)


def chest_ready(pos=(-0.08, -0.33, 1.2), pitch=-6, yaw=10, roll=-6):
    return ("uc", M(pos, wrot(pitch, yaw, roll)))


# ==== Pistola ==================================================================================================
P = "Pistola"
PR, PL = held("pistola", P)
P_BODY = idle_body(twist=-4, lean=3)
P_AIM_BODY = aim_body(twist=-8, head_yaw=4, head_roll=2, head=6)
P_LOW = ("uc", M((-0.06, -0.3, 1.15), wrot(-30, 6, 0)))
P_ADS = ads(P, "pistola")
POUCH_L = ("uc", (0.12, -0.15, 1.0), (-0.1, -0.2, -0.97), (-0.2, 1, 0))
clip("Pistola_Reposo", 40, cyc(40, lambda f, t: kk(f, idle_body(twist=-4, lean=3 + math.sin(2 * math.pi * t)), with_sling({P: P_LOW}), PR, PL, ease=False), 4), loop=True)
clip("Pistola_Mira", 30, cyc(30, lambda f, t: kk(f, P_AIM_BODY, with_sling({P: ads(P, "pistola", pitch=0.4 * math.sin(2 * math.pi * t))}), PR, PL, ease=False), 5), loop=True,
     nota="Encarado a dos manos, brazos extendidos.")
clip("Pistola_Disparo", 8, [kk(0, P_AIM_BODY, with_sling({P: P_ADS}), PR, PL), kk(2, P_AIM_BODY, with_sling({P: ads(P, "pistola", pitch=14, back=0.03)}), PR, PL, ease=False),
                            kk(8, P_AIM_BODY, with_sling({P: P_ADS}), PR, PL)], ev={0: "disparo"})
MAG_IN = ("arma", P, M((0, 0.045, -0.03)))
pk = [kk(0, P_AIM_BODY, with_sling({P: P_ADS, "Pistola_Cargador": MAG_IN, "Cargador_Nuevo": ("oculto",)}), PR, PL),
      kk(6, P_BODY, with_sling({P: chest_ready(roll=-20), "Pistola_Cargador": MAG_IN}), PR, ("fk",)),
      kk(8, P_BODY, with_sling({P: chest_ready(roll=-20), "Pistola_Cargador": ("arma", P, M((0, 0.05, -0.12)))}), PR, ("fk",), ease=False),
      kk(12, P_BODY, with_sling({P: chest_ready(roll=-20), "Pistola_Cargador": ("mundo", M((-0.1, -0.3, 0.05)))}), PR, POUCH_L, ease=False),
      kk(13, P_BODY, with_sling({P: chest_ready(roll=-20), "Pistola_Cargador": ("oculto",)}), PR, POUCH_L),
      kk(14, P_BODY, with_sling({P: chest_ready(roll=-20), "Pistola_Cargador": ("manoL", M((0, 0.02, -0.03), wrot(90, 0, 0)))}), PR, POUCH_L),
      kk(22, P_BODY, with_sling({P: chest_ready(roll=-20), "Pistola_Cargador": ("arma", P, M((0, 0.05, -0.1)))}), PR,
         ("arma", P, (0.0, 0.05, -0.15), (0, -0.2, 0.98), (0, 1, 0))),
      kk(25, P_BODY, with_sling({P: chest_ready(roll=-20), "Pistola_Cargador": MAG_IN}), PR, ("arma", P, (0.0, 0.05, -0.13), (0, -0.2, 0.98), (0, 1, 0))),
      kk(29, P_BODY, with_sling({P: chest_ready(roll=-10), "Pistola_Cargador": MAG_IN}), PR, ("arma", P, (0.02, 0.06, 0.03), (0, -0.98, 0.1), (-1, 0, 0))),
      kk(36, P_AIM_BODY, with_sling({P: P_ADS, "Pistola_Cargador": MAG_IN}), PR, PL)]
clip("Pistola_Recarga", 36, pk, nota="Suelta el cargador vacío, mete uno nuevo de la cartuchera izquierda, monta la corredera.",
     ev={8: "cargador_fuera", 25: "cargador_dentro", 29: "corredera"})
HOL = holster_r()
R_HOL = ("uc", (-0.21, -0.03, 0.98), (0.1, -0.2, -0.97), (1, 0, 0))
clip("Pistola_Sacar", 14, [kk(0, P_BODY, with_sling({P: HOL}), R_HOL, ("fk",)), kk(4, P_BODY, with_sling({P: HOL}), PR, ("fk",)),
                           kk(9, P_BODY, with_sling({P: ("uc", M((-0.18, -0.2, 1.1), wrot(10, 0, 0)))}), PR, ("fk",)),
                           kk(14, P_BODY, with_sling({P: P_LOW}), PR, PL)], ev={4: "agarra"})
clip("Pistola_Guardar", 14, [kk(0, P_BODY, with_sling({P: P_LOW}), PR, PL), kk(6, P_BODY, with_sling({P: ("uc", M((-0.18, -0.2, 1.1), wrot(10, 0, 0)))}), PR, ("fk",)),
                             kk(10, P_BODY, with_sling({P: HOL}), PR, ("fk",)), kk(14, P_BODY, with_sling({P: HOL}), ("fk",), ("fk",))], ev={10: "enfundada"})

# ---- Cambio de fusil a pistola y vuelta ------------------------------------------------------------------------
FR, FL = hands("Fusil", "fusil")
SH = ("uc", (-0.17, 0.17, 1.47), (0.3, 0.75, 0.6), (0.7, 0.2, -0.5))
FUERA = ("uc", M((-0.36, 0.1, 1.34), wrot(80, -40, 0)))
OVER = ("uc", M((-0.3, -0.12, 1.5), wrot(70, 10, -20)))
clip("Cambio_Fusil_A_Pistola", 26, [kk(0, IDLE, {"Fusil": ready(), P: HOL}, FR, FL), kk(5, idle_body(twist=-14), {"Fusil": OVER, P: HOL}, FR, ("fk",)), kk(8, idle_body(twist=-14), {"Fusil": FUERA, P: HOL}, FR, ("fk",)),
                                    kk(11, IDLE, {"Fusil": back_sling(), P: HOL}, SH, ("fk",)), kk(15, P_BODY, {"Fusil": back_sling(), P: HOL}, PR, ("fk",)),
                                    kk(20, P_BODY, {"Fusil": back_sling(), P: ("uc", M((-0.18, -0.2, 1.1), wrot(10, 0, 0)))}, PR, ("fk",)),
                                    kk(26, P_BODY, {"Fusil": back_sling(), P: P_LOW}, PR, PL)], ev={11: "fusil_colgado", 15: "agarra_pistola"},
     nota="Cambio rápido: fusil a la espalda y pistola de la funda.")
clip("Cambio_Pistola_A_Fusil", 26, [kk(0, P_BODY, {"Fusil": back_sling(), P: P_LOW}, PR, PL), kk(6, P_BODY, {"Fusil": back_sling(), P: HOL}, PR, ("fk",)),
                                    kk(10, IDLE, {"Fusil": back_sling(), P: HOL}, SH, ("fk",)), kk(14, idle_body(twist=-14), {"Fusil": FUERA, P: HOL}, FR, ("fk",)), kk(18, idle_body(twist=-14), {"Fusil": OVER, P: HOL}, FR, ("fk",)),
                                    kk(26, IDLE, {"Fusil": ready(), P: HOL}, FR, FL)], ev={6: "enfundada", 10: "agarra_fusil"})

# ==== Revólver ==================================================================================================
V = "Revolver"
VR, VL = held("pistola", V)
V_ADS = ads(V, "revolver")
CYL = Vector((0.0, -0.02, 0.0))         # tambor, delante del disparador
V_OPEN = ("uc", M((-0.04, -0.3, 1.2), wrot(60, 10, -30)))
V_LOAD = ("uc", M((-0.04, -0.3, 1.15), wrot(-55, 10, -25)))
V_LHOLD = ("arma", V, (0.03, -0.02, -0.02), (0, -0.3, -0.95), (-1, 0, 0))
clip("Revolver_Mira", 30, cyc(30, lambda f, t: kk(f, P_AIM_BODY, with_sling({V: ads(V, "revolver", pitch=0.4 * math.sin(2 * math.pi * t))}), VR, VL, ease=False), 5), loop=True)
clip("Revolver_Disparo", 10, [kk(0, P_AIM_BODY, with_sling({V: V_ADS}), VR, VL), kk(2, P_AIM_BODY, with_sling({V: ads(V, "revolver", pitch=20, back=0.04)}), VR, VL, ease=False),
                              kk(10, P_AIM_BODY, with_sling({V: V_ADS}), VR, VL)], ev={0: "disparo"})
VA = lambda dz: ("arma", V, M(tuple(CYL + Vector((0.0, 0.0, dz)))))
clip("Revolver_Recarga_Inicio", 18, [kk(0, P_AIM_BODY, with_sling({V: V_ADS, "Vaina": ("oculto",)}), VR, VL),
                                     kk(6, P_BODY, with_sling({V: V_OPEN, "Vaina": ("oculto",)}), VR, V_LHOLD),
                                     kk(9, P_BODY, with_sling({V: V_OPEN, "Vaina": VA(0.02)}), VR, V_LHOLD),
                                     kk(14, P_BODY, with_sling({V: V_OPEN, "Vaina": ("mundo", M((-0.05, -0.3, 0.05)))}), VR, V_LHOLD, ease=False),
                                     kk(15, P_BODY, with_sling({V: V_LOAD, "Vaina": ("oculto",)}), VR, V_LHOLD),
                                     kk(18, P_BODY, with_sling({V: V_LOAD, "Vaina": ("oculto",)}), VR, V_LHOLD)],
     nota="Abrir el tambor, boca arriba para que caigan las vainas, boca abajo para cargar.", ev={6: "tambor_abierto", 9: "vainas_fuera"})
R_POUCH = ("uc", (-0.12, -0.17, 1.02), (0.1, -0.2, -0.97), (0.2, 1, 0))
CR_IN = lambda dz: ("arma", V, M(tuple(CYL + Vector((0.0, 0.0, -0.0 + dz))), wrot(-90, 0, 0)))
clip("Revolver_Recarga_Bala", 12, [kk(0, P_BODY, with_sling({V: V_LOAD, "Cartucho_Revolver": ("oculto",)}), ("arma", V, (-0.03, -0.02, -0.06), (0.2, -0.1, 0.97), (0.6, 0, 0.5)), V_LHOLD),
                                   kk(4, P_BODY, with_sling({V: V_LOAD, "Cartucho_Revolver": ("oculto",)}), R_POUCH, V_LHOLD),
                                   kk(5, P_BODY, with_sling({V: V_LOAD, "Cartucho_Revolver": ("manoR", M((0, 0.03, -0.03), wrot(0, 90, 0)))}), R_POUCH, V_LHOLD),
                                   kk(10, P_BODY, with_sling({V: V_LOAD, "Cartucho_Revolver": CR_IN(-0.03)}), ("arma", V, (-0.03, -0.02, -0.06), (0.2, -0.1, 0.97), (0.6, 0, 0.5)), V_LHOLD),
                                   kk(11, P_BODY, with_sling({V: V_LOAD, "Cartucho_Revolver": ("oculto",)}), ("arma", V, (-0.03, -0.02, -0.06), (0.2, -0.1, 0.97), (0.6, 0, 0.5)), V_LHOLD),
                                   kk(12, P_BODY, with_sling({V: V_LOAD, "Cartucho_Revolver": ("oculto",)}), ("arma", V, (-0.03, -0.02, -0.06), (0.2, -0.1, 0.97), (0.6, 0, 0.5)), V_LHOLD)],
     loop=True, nota="Un cartucho en el tambor; repetir hasta seis.", ev={5: "bala_en_mano", 10: "bala_dentro"})
clip("Revolver_Recarga_Fin", 12, [kk(0, P_BODY, with_sling({V: V_LOAD}), ("fk",), V_LHOLD), kk(5, P_BODY, with_sling({V: chest_ready()}), VR, V_LHOLD),
                                  kk(12, P_AIM_BODY, with_sling({V: V_ADS}), VR, VL)], ev={5: "tambor_cerrado"})

# ==== Subfusil ==================================================================================================
SM = "Subfusil"
SR, SL = held("subfusil", SM)
S_ADS = ads(SM, "subfusil")
S_HIP = ("uc", M((-0.12, -0.32, 1.12), wrot(0, 12, -4)))
SMAG = ("arma", SM, M((0, -0.054, -0.012)))
clip("Subfusil_Reposo", 40, cyc(40, lambda f, t: kk(f, idle_body(lean=2 + math.sin(2 * math.pi * t)), with_sling({SM: ready(pitch=-14), "Subfusil_Cargador": SMAG}), SR, SL, ease=False), 4), loop=True)
clip("Subfusil_Mira", 30, cyc(30, lambda f, t: kk(f, AIM, with_sling({SM: ads(SM, "subfusil", pitch=0.4 * math.sin(2 * math.pi * t)), "Subfusil_Cargador": SMAG}), SR, SL, ease=False), 5), loop=True)
clip("Subfusil_Rafaga_Mira", 4, [kk(0, AIM, with_sling({SM: S_ADS, "Subfusil_Cargador": SMAG}), SR, SL),
                                 kk(1, aim_body(lean=4), with_sling({SM: ads(SM, "subfusil", pitch=3, back=0.02), "Subfusil_Cargador": SMAG}), SR, SL, ease=False),
                                 kk(4, AIM, with_sling({SM: S_ADS, "Subfusil_Cargador": SMAG}), SR, SL)], loop=True, nota="Ciclo de ráfaga (8 disparos/s).",
     ev={0: "disparo"})
clip("Subfusil_Rafaga_Cadera", 4, [kk(0, IDLE, with_sling({SM: S_HIP, "Subfusil_Cargador": SMAG}), SR, SL),
                                   kk(1, idle_body(lean=0), with_sling({SM: ("uc", M((-0.12, -0.3, 1.13), wrot(4, 13, -4))), "Subfusil_Cargador": SMAG}), SR, SL, ease=False),
                                   kk(4, IDLE, with_sling({SM: S_HIP, "Subfusil_Cargador": SMAG}), SR, SL)], loop=True, ev={0: "disparo"})
SCH = chest_ready(roll=-18, yaw=14)
L_MAG = ("arma", "Subfusil_Cargador", (0.025, 0.0, -0.05), (-0.2, -0.3, -0.93), (-1, 0, 0))
L_NEW = ("manoL", M((0.0, 0.02, -0.03), wrot(0, 0, 0)))
skeys = [kk(0, AIM, with_sling({SM: S_ADS, "Subfusil_Cargador": SMAG, "Cargador_Nuevo": ("oculto",)}), SR, SL),
         kk(6, IDLE, with_sling({SM: SCH, "Subfusil_Cargador": SMAG, "Cargador_Nuevo": ("oculto",)}), SR, L_MAG),
         kk(10, IDLE, with_sling({SM: SCH, "Subfusil_Cargador": ("arma", SM, M((0.0, -0.054, -0.09))), "Cargador_Nuevo": ("oculto",)}), SR, ("fk",)),
         kk(13, IDLE, with_sling({SM: SCH, "Subfusil_Cargador": ("mundo", M((0.05, -0.35, 0.06))), "Cargador_Nuevo": ("oculto",)}), SR, POUCH_L, ease=False),
         kk(16, IDLE, with_sling({SM: SCH, "Subfusil_Cargador": ("oculto",), "Cargador_Nuevo": L_NEW}), SR, POUCH_L),
         kk(23, IDLE, with_sling({SM: SCH, "Cargador_Nuevo": ("arma", SM, M((0.0, -0.054, -0.06)))}), SR, ("arma", SM, (0.03, -0.054, -0.13), (-0.2, -0.3, 0.93), (-1, 0, 0))),
         kk(26, IDLE, with_sling({SM: SCH, "Cargador_Nuevo": SMAG}), SR, ("arma", SM, (0.03, -0.054, -0.1), (-0.2, -0.3, 0.93), (-1, 0, 0))),
         kk(31, IDLE, with_sling({SM: SCH, "Cargador_Nuevo": SMAG}), ("arma", SM, (-0.04, 0.03, 0.035), (0, -0.3, -0.95), (1, 0, 0)), SL),
         kk(34, IDLE, with_sling({SM: SCH, "Cargador_Nuevo": SMAG}), ("arma", SM, (-0.04, 0.08, 0.035), (0, -0.3, -0.95), (1, 0, 0)), SL),
         kk(40, AIM, with_sling({SM: S_ADS, "Cargador_Nuevo": SMAG}), SR, SL)]
clip("Subfusil_Recarga", 40, skeys, nota="Cargador recto: fuera, nuevo de la cartuchera izquierda, montar el cerrojo.",
     ev={10: "cargador_fuera", 26: "cargador_dentro", 34: "montado"})
clip("Subfusil_Sacar", 14, [kk(0, IDLE, {SM: back_sling(), "Subfusil_Cargador": SMAG}, SH, ("fk",)), kk(4, idle_body(twist=-14), {SM: FUERA, "Subfusil_Cargador": SMAG}, SR, ("fk",)), kk(7, idle_body(twist=-14), {SM: OVER, "Subfusil_Cargador": SMAG}, SR, ("fk",)),
                            kk(14, IDLE, {SM: ready(pitch=-14), "Subfusil_Cargador": SMAG}, SR, SL)], ev={3: "agarra"})
clip("Subfusil_Guardar", 18, [kk(0, IDLE, {SM: ready(pitch=-14), "Subfusil_Cargador": SMAG}, SR, SL), kk(6, idle_body(twist=-14), {SM: OVER, "Subfusil_Cargador": SMAG}, SR, ("fk",)), kk(9, idle_body(twist=-14), {SM: FUERA, "Subfusil_Cargador": SMAG}, SR, ("fk",)),
                              kk(12, IDLE, {SM: back_sling(), "Subfusil_Cargador": SMAG}, SH, ("fk",)), kk(18, IDLE, {SM: back_sling(), "Subfusil_Cargador": SMAG}, ("fk",), ("fk",))], ev={12: "suelta"})

# ==== Escopeta de corredera =====================================================================================
E = "Escopeta"
ER, EL = held("escopeta", E)
E_ADS = ads(E, "escopeta")
EL_BACK = ("arma", E, (0.012, -0.17, -0.06), (-0.55, -0.75, 0.35), (0, 0, 1))
clip("Escopeta_Disparo_Bombeo", 22, [kk(0, AIM, with_sling({E: E_ADS, "Vaina": ("oculto",)}), ER, EL),
                                     kk(2, aim_recoil(1) if False else aim_body(lean=1, head=6), with_sling({E: ads(E, "escopeta", pitch=12, back=0.06), "Vaina": ("oculto",)}), ER, EL, ease=False),
                                     kk(9, AIM, with_sling({E: ads(E, "escopeta", pitch=-3, down=0.02), "Vaina": ("oculto",)}), ER, EL),
                                     kk(13, AIM, with_sling({E: ads(E, "escopeta", pitch=-3, down=0.02), "Vaina": ("arma", E, M((-0.02, -0.02, 0.02), wrot(0, 90, 0)))}), ER, EL_BACK),
                                     kk(17, AIM, with_sling({E: ads(E, "escopeta", pitch=-3, down=0.02), "Vaina": ("mundo", M((-0.6, -0.4, 1.7)))}), ER, EL, ease=False),
                                     kk(18, AIM, with_sling({E: E_ADS, "Vaina": ("oculto",)}), ER, EL), kk(22, AIM, with_sling({E: E_ADS, "Vaina": ("oculto",)}), ER, EL)],
     nota="Disparo y bombeo de la corredera (la mano izquierda hace el recorrido).", ev={0: "disparo", 13: "corredera_atras", 17: "corredera_adelante"})
E_LOAD = chest_ready(pos=(-0.06, -0.33, 1.15), roll=-70, yaw=20, pitch=-4)
E_PORT = Vector((0.0, -0.03, -0.035))
EL_HOLD = ("arma", E, (0.012, -0.24, -0.06), (-0.55, -0.75, 0.35), (0, 0, 1))
R_SHELL = lambda dy: ("arma", E, tuple(E_PORT + Vector((-0.02, dy, -0.04))), (0, -0.98, 0.1), (0, 0, 1))
clip("Escopeta_Recarga_Inicio", 10, [kk(0, AIM, with_sling({E: E_ADS}), ER, EL), kk(10, IDLE, with_sling({E: E_LOAD}), ER, EL_HOLD)],
     nota="Gira el arma para dejar la ventana de carga a mano.")
clip("Escopeta_Recarga_Bala", 14, [kk(0, IDLE, with_sling({E: E_LOAD, "Bala": ("oculto",)}), R_SHELL(0.06), EL_HOLD),
                                   kk(5, IDLE, with_sling({E: E_LOAD, "Bala": ("oculto",)}), R_POUCH, EL_HOLD),
                                   kk(6, IDLE, with_sling({E: E_LOAD, "Bala": ("manoR", M((0, 0.03, -0.03), wrot(0, 0, 0)))}), R_POUCH, EL_HOLD),
                                   kk(10, IDLE, with_sling({E: E_LOAD, "Bala": ("arma", E, M(tuple(E_PORT + Vector((0, 0.04, 0))), wrot(0, 180, 0)))}), R_SHELL(0.04), EL_HOLD),
                                   kk(12, IDLE, with_sling({E: E_LOAD, "Bala": ("arma", E, M(tuple(E_PORT + Vector((0, -0.03, 0))), wrot(0, 180, 0)))}), R_SHELL(-0.03), EL_HOLD),
                                   kk(13, IDLE, with_sling({E: E_LOAD, "Bala": ("oculto",)}), R_SHELL(-0.03), EL_HOLD),
                                   kk(14, IDLE, with_sling({E: E_LOAD, "Bala": ("oculto",)}), R_SHELL(0.06), EL_HOLD)], loop=True,
     nota="Un cartucho al depósito tubular; repetir.", ev={6: "cartucho_en_mano", 12: "cartucho_dentro"})
clip("Escopeta_Recarga_Fin", 16, [kk(0, IDLE, with_sling({E: E_LOAD}), R_SHELL(0.06), EL_HOLD), kk(6, IDLE, with_sling({E: chest_ready()}), ER, EL_BACK),
                                  kk(10, IDLE, with_sling({E: chest_ready()}), ER, EL), kk(16, AIM, with_sling({E: E_ADS}), ER, EL)], ev={6: "corredera_atras", 10: "corredera_adelante"})

# ==== Escopeta de dos cañones (basculante) ======================================================================
E2 = "Escopeta2"
E2R, E2L = held("escopeta", E2)
E2_ADS = ads(E2, "escopeta")
HINGE = Vector((0, -0.066, -0.028))
CAN = lambda a: ("arma", E2, M(tuple(HINGE), wrot(-a, 0, 0)))
E2_OPEN = chest_ready(pos=(-0.08, -0.3, 1.12), pitch=-4, yaw=18, roll=-10)
E2L_C = lambda a: ("arma", "Escopeta2_Canones", (0.012, -0.12, -0.035), (-0.55, -0.75, 0.35), (0, 0, 1))
SH_A = lambda n, dz, fly=False: ("mundo", M((-0.1 + 0.03 * n, -0.35, 0.05))) if fly else ("arma", "Escopeta2_Canones", M((0.009 * (1 if n else -1), 0.0 - dz, 0.008), wrot(0, 180, 0)))
clip("Escopeta2_Disparo", 10, [kk(0, AIM, with_sling({E2: E2_ADS, "Escopeta2_Canones": CAN(0)}), E2R, E2L),
                               kk(2, aim_body(lean=1, head=6), with_sling({E2: ads(E2, "escopeta", pitch=13, back=0.06), "Escopeta2_Canones": CAN(0)}), E2R, E2L, ease=False),
                               kk(10, AIM, with_sling({E2: E2_ADS, "Escopeta2_Canones": CAN(0)}), E2R, E2L)], ev={0: "disparo"})
ek = [kk(0, AIM, with_sling({E2: E2_ADS, "Escopeta2_Canones": CAN(0), "Vaina": ("oculto",), "Vaina2": ("oculto",), "Bala": ("oculto",), "Bala2": ("oculto",)}), E2R, E2L),
      kk(6, IDLE, with_sling({E2: E2_OPEN, "Escopeta2_Canones": CAN(0), "Vaina": ("oculto",), "Vaina2": ("oculto",)}), E2R, E2L_C(0)),
      kk(10, IDLE, with_sling({E2: E2_OPEN, "Escopeta2_Canones": CAN(38), "Vaina": SH_A(0, 0.0), "Vaina2": SH_A(1, 0.0)}), E2R, E2L_C(38)),
      kk(14, IDLE, with_sling({E2: E2_OPEN, "Escopeta2_Canones": CAN(38), "Vaina": SH_A(0, 0, True), "Vaina2": SH_A(1, 0, True)}), E2R, E2L_C(38), ease=False),
      kk(15, IDLE, with_sling({E2: E2_OPEN, "Escopeta2_Canones": CAN(38), "Vaina": ("oculto",), "Vaina2": ("oculto",), "Bala": ("oculto",), "Bala2": ("oculto",)}), R_POUCH, E2L_C(38)),
      kk(18, IDLE, with_sling({E2: E2_OPEN, "Escopeta2_Canones": CAN(38), "Bala": ("manoR", M((-0.01, 0.03, -0.03))), "Bala2": ("manoR", M((0.01, 0.03, -0.03)))}), R_POUCH, E2L_C(38)),
      kk(25, IDLE, with_sling({E2: E2_OPEN, "Escopeta2_Canones": CAN(38), "Bala": SH_A(0, -0.04), "Bala2": SH_A(1, -0.04)}),
         ("arma", "Escopeta2_Canones", (-0.02, 0.06, 0.03), (0, -0.98, 0.1), (0.5, 0, -0.8)), E2L_C(38)),
      kk(28, IDLE, with_sling({E2: E2_OPEN, "Escopeta2_Canones": CAN(38), "Bala": SH_A(0, 0.0), "Bala2": SH_A(1, 0.0)}),
         ("arma", "Escopeta2_Canones", (-0.02, 0.04, 0.03), (0, -0.98, 0.1), (0.5, 0, -0.8)), E2L_C(38)),
      kk(29, IDLE, with_sling({E2: E2_OPEN, "Escopeta2_Canones": CAN(38), "Bala": ("oculto",), "Bala2": ("oculto",)}), E2R, E2L_C(38)),
      kk(33, IDLE, with_sling({E2: E2_OPEN, "Escopeta2_Canones": CAN(0)}), E2R, E2L_C(0)),
      kk(40, AIM, with_sling({E2: E2_ADS, "Escopeta2_Canones": CAN(0)}), E2R, E2L)]
clip("Escopeta2_Recarga", 40, ek, nota="Abre la báscula, saltan las dos vainas, dos cartuchos, cierra.",
     ev={10: "bascula_abierta", 14: "vainas_fuera", 28: "cartuchos_dentro", 33: "bascula_cerrada"})

# ==== Arma de apoyo con bípode ==================================================================================
AP = "Apoyo"
AR, AL = held("apoyo", AP)
BIP_OFF = Vector(W["Apoyo_bipode"]["offset_en_arma"])
BIP = lambda a: ("arma", AP, M(tuple(BIP_OFF), wrot(a, 0, 0)))
AMAG = ("arma", AP, M((0, 0, 0.05)))
A_HIP = ("uc", M((-0.12, -0.3, 1.1), wrot(-2, 14, -4)))
heavy = lambda **kw: idle_body(lean=6, twist=-16, hz=-0.03, **kw)
clip("Apoyo_Reposo", 40, cyc(40, lambda f, t: kk(f, heavy(), with_sling({AP: ready(pitch=-12), "Apoyo_bipode": BIP(92), "Apoyo_Cargador": AMAG}), AR, AL, ease=False), 8), loop=True,
     nota="Arma pesada en las manos, bípode plegado.")
clip("Apoyo_Rafaga_Cadera", 6, [kk(0, heavy(), with_sling({AP: A_HIP, "Apoyo_bipode": BIP(92), "Apoyo_Cargador": AMAG}), AR, AL),
                                kk(2, heavy(), with_sling({AP: ("uc", M((-0.12, -0.27, 1.11), wrot(3, 15, -4))), "Apoyo_bipode": BIP(92), "Apoyo_Cargador": AMAG}), AR, AL, ease=False),
                                kk(6, heavy(), with_sling({AP: A_HIP, "Apoyo_bipode": BIP(92), "Apoyo_Cargador": AMAG}), AR, AL)], loop=True, ev={0: "disparo"},
     nota="Ráfaga desde la cadera (5 disparos/s).")
A_CH = chest_ready(pos=(-0.06, -0.34, 1.15), roll=-6, yaw=14)
ML = ("arma", "Apoyo_Cargador", (0.02, 0.0, 0.08), (0, -0.3, -0.95), (-0.9, 0, -0.3))
ak = [kk(0, heavy(), with_sling({AP: A_HIP, "Apoyo_bipode": BIP(92), "Apoyo_Cargador": AMAG, "Cargador_Nuevo": ("oculto",)}), AR, AL),
      kk(7, heavy(), with_sling({AP: A_CH, "Apoyo_bipode": BIP(92), "Apoyo_Cargador": AMAG, "Cargador_Nuevo": ("oculto",)}), AR, ML),
      kk(11, heavy(), with_sling({AP: A_CH, "Apoyo_bipode": BIP(92), "Apoyo_Cargador": ("arma", AP, M((0.03, 0.0, 0.16))), "Cargador_Nuevo": ("oculto",)}), AR, ("arma", AP, (0.05, 0.0, 0.24), (0, -0.3, -0.95), (-0.9, 0, -0.3))),
      kk(14, heavy(), with_sling({AP: A_CH, "Apoyo_bipode": BIP(92), "Apoyo_Cargador": ("mundo", M((0.2, -0.3, 0.06))), "Cargador_Nuevo": ("oculto",)}), AR, POUCH_L, ease=False),
      kk(15, heavy(), with_sling({AP: A_CH, "Apoyo_bipode": BIP(92), "Apoyo_Cargador": ("oculto",), "Cargador_Nuevo": ("oculto",)}), AR, POUCH_L),
      kk(18, heavy(), with_sling({AP: A_CH, "Apoyo_bipode": BIP(92), "Apoyo_Cargador": ("manoL", M((0, 0.02, -0.02))), }), AR, POUCH_L),
      kk(25, heavy(), with_sling({AP: A_CH, "Apoyo_bipode": BIP(92), "Apoyo_Cargador": ("arma", AP, M((0.0, 0.0, 0.1)))}), AR, ("arma", AP, (0.02, 0.0, 0.2), (0, -0.3, -0.95), (-0.9, 0, -0.3))),
      kk(28, heavy(), with_sling({AP: A_CH, "Apoyo_bipode": BIP(92), "Apoyo_Cargador": AMAG}), AR, ("arma", AP, (0.02, 0.0, 0.15), (0, -0.3, -0.95), (-0.9, 0, -0.3))),
      kk(34, heavy(), with_sling({AP: A_CH, "Apoyo_bipode": BIP(92), "Apoyo_Cargador": AMAG}), ("arma", AP, (-0.04, 0.02, 0.03), (0, -0.3, -0.95), (1, 0, 0)), AL),
      kk(40, heavy(), with_sling({AP: A_HIP, "Apoyo_bipode": BIP(92), "Apoyo_Cargador": AMAG}), AR, AL)]
clip("Apoyo_Recarga", 40, ak, nota="Cargador superior: fuera hacia arriba, nuevo, montar la palanca.",
     ev={11: "cargador_fuera", 28: "cargador_dentro", 34: "montado"})
PADS = ads(AP, "apoyo", down=0.03)
AL_STOCK = ("arma", AP, (0.03, 0.3, -0.07), (-0.6, -0.5, 0.6), (0, 0, 1))
clip("Tumbado_Bipode_Desplegar", 26, [kk(0, prone_pose(0.3), {AP: PADS, "Apoyo_bipode": BIP(92), "Apoyo_Cargador": AMAG}, AR, AL, GP),
                                      kk(6, prone_pose(0.35), {AP: PADS, "Apoyo_bipode": BIP(92), "Apoyo_Cargador": AMAG}, AR,
                                         ("arma", AP, tuple(BIP_OFF + Vector((0.03, 0.42, -0.05))), (0, -0.5, -0.85), (-1, 0, 0)), GP),
                                      kk(14, prone_pose(0.35), {AP: PADS, "Apoyo_bipode": BIP(0), "Apoyo_Cargador": AMAG}, AR,
                                         ("arma", AP, tuple(BIP_OFF + Vector((0.03, 0.42, -0.08))), (0, -0.2, -0.97), (-1, 0, 0)), GP),
                                      kk(26, prone_pose(0.3), {AP: PADS, "Apoyo_bipode": BIP(0), "Apoyo_Cargador": AMAG}, AR, AL_STOCK, GP)], capa="completo",
     nota="Tumbado: despliega el bípode y pasa la mano izquierda a la culata.", ev={14: "bipode_abierto"})
clip("Tumbado_Bipode_Rafaga", 6, [kk(0, prone_pose(0.3), {AP: PADS, "Apoyo_bipode": BIP(0), "Apoyo_Cargador": AMAG}, AR, AL_STOCK, GP),
                                  kk(2, prone_pose(0.28), {AP: ads(AP, "apoyo", pitch=1, back=0.02, down=0.03), "Apoyo_bipode": BIP(0), "Apoyo_Cargador": AMAG}, AR, AL_STOCK, GP, ease=False),
                                  kk(6, prone_pose(0.3), {AP: PADS, "Apoyo_bipode": BIP(0), "Apoyo_Cargador": AMAG}, AR, AL_STOCK, GP)], capa="completo", loop=True,
     ev={0: "disparo"})

# ==== Ametralladora en trípode ==================================================================================
MGP = Vector((0, -0.8, 0))
mgw = {n: ("mundo", M(tuple(MGP))) for n in mg}
MR = ("arma", "Ametralladora", (-0.05, 0.36, 0.47), (0.1, -0.3, -0.95), (1, 0, 0))
ML_ = ("arma", "Ametralladora", (0.05, 0.36, 0.47), (-0.1, -0.3, -0.95), (-1, 0, 0))
ML_BELT = ("arma", "Ametralladora", (0.07, 0.05, 0.5), (0.2, -0.6, -0.75), (-0.2, 0.3, -0.9))


def seated(lean=18, shake=0.0):
    p = body(lean=lean + shake, twist=0, head=8, hz=0.0)
    for s_, o in (("Left", 1), ("Right", -1)):
        legs(p, s_, thigh=78, knee=55, foot=8, abduct=30)
    return p


mgk = lambda f, pose, r=MR, l=ML_, ease=True: K(f, pose, r, l, W=dict(mgw), ground=GS, ease=ease)
clip("Ametralladora_Servir", 40, [mgk(0, seated()), mgk(20, seated(19)), mgk(40, seated())], capa="completo", loop=True,
     nota="Sentado tras el trípode con las dos manos en las empuñaduras.")
clip("Ametralladora_Rafaga", 4, [mgk(0, seated()), mgk(1, seated(shake=-2), ease=False), mgk(4, seated())], capa="completo", loop=True, ev={0: "disparo"})
clip("Ametralladora_Cinta", 30, [mgk(0, seated()), mgk(8, seated(22), l=ML_BELT), mgk(14, seated(24), l=("arma", "Ametralladora", (0.12, 0.05, 0.48), (0.2, -0.6, -0.75), (-0.2, 0.3, -0.9))),
                                 mgk(20, seated(22), l=ML_BELT), mgk(30, seated())], capa="completo", nota="Tira de la cinta para montar el primer cartucho.",
     ev={14: "cinta_montada"})

# ==== Mortero ====================================================================================================
MOP = Vector((0.25, -0.22, 0))
mow = {n: ("mundo", M(tuple(MOP))) for n in mo if n != "Mortero_proyectil"}
tip = MOP + Vector((0, -0.33, 0.57))       # boca del tubo
PJ = "Mortero_proyectil"


def kneel(lean=10, side=0.0):
    p = body(lean=lean, twist=12, head=6, side=side, hz=0)
    kneel_legs(p)
    return p


R_GROUND = ("mundo", (-0.3, -0.25, 0.1), (0, -0.6, -0.8), (0.3, 0, -0.95))
moK = lambda f, pose, pj, r, l, ease=True: K(f, pose, r, l, W=dict(mow, **{PJ: pj}), ground=GC, ease=ease)
over = ("mundo", tuple(tip + Vector((-0.04, 0.05, 0.12))), (0.2, 0, -0.98), (0.98, 0, 0.2))
over_l = ("mundo", tuple(tip + Vector((0.05, 0.05, 0.12))), (-0.2, 0, -0.98), (-0.98, 0, 0.2))
ears_r = ("uc", (-0.1, -0.02, 1.62), (0, -0.2, 0.98), (1, 0, 0))
ears_l = ("uc", (0.1, -0.02, 1.62), (0, -0.2, 0.98), (-1, 0, 0))
PJ_HAND = ("manoR", M((0.03, 0.06, -0.03), wrot(90, 0, 0)))
PJ_TIP = lambda dz: ("mundo", M(tuple(tip + Vector((0, 0, dz))), wrot(-20, 0, 0)))
MUSLO_L = ("mundo", (0.17, -0.14, 0.5), (0, -0.9, -0.4), (0, 0, -1))      # la mano libre se apoya en el muslo
clip("Mortero_Cargar", 50, [moK(0, kneel(), ("mundo", M((-0.3, -0.25, 0.03), wrot(0, 90, 0))), ("fk",), ("fk",)),
                            moK(8, kneel(45, -10), ("mundo", M((-0.3, -0.25, 0.03), wrot(0, 90, 0))), R_GROUND, MUSLO_L),
                            moK(10, kneel(45, -10), PJ_HAND, R_GROUND, MUSLO_L),
                            moK(20, kneel(14), PJ_HAND, over, over_l),
                            moK(24, kneel(14), PJ_TIP(0.1), over, over_l),
                            moK(25, kneel(14), ("oculto",), over, over_l),
                            moK(30, kneel(26), ("oculto",), ears_r, ears_l),
                            moK(42, kneel(26), ("oculto",), ears_r, ears_l),
                            moK(50, kneel(), ("oculto",), ("fk",), ("fk",))], capa="completo",
     nota="De rodillas junto al tubo: coge el proyectil, lo suelta en la boca y se tapa los oídos.", ev={10: "coge", 25: "suelta", 30: "disparo"})

json.dump({"clips": REP, "caras_separadas": NOTAS_SEP}, open(OUT.replace(".blend", ".json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
S.save(OUT)
print("LOTE3", len(REP), "clips;", "IK max", max(v["error_ik_max_m"] for v in REP.values()), "separadas", NOTAS_SEP)
for n, v in REP.items():
    if v["error_ik_max_m"] > 0.03:
        print("  IK", n, v["por_mano"])
