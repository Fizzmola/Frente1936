# -*- coding: utf-8 -*-
"""Frente 1936 · Las 44 armas del juego, cada una con su forma, sus miras y sus puntos de agarre.

blender -b --factory-startup -P tools/blender/armas.py -- <raíz del repositorio> [clave,clave…]

Escribe:
  art/armas/<arma>.blend                               fuente de cada arma, por piezas
  game/Assets/Resources/Galeria/Armas/<arma>.fbx       malla del juego: Cuerpo y, si las tiene, Cerrojo, Cargador…
  game/Assets/Resources/Galeria/Piezas/…               piezas sueltas de las armas de referencia de las animaciones
  game/Assets/Resources/Galeria/catalogo_puntos_armas.txt  mira, boca, manos y mecánica de cada arma
y pone al día el largo y el alto de las líneas ARMA del catálogo. Nombres genéricos: son aproximaciones de juego.
Sustituye a las mallas anteriores de art/*/armas* (culatas partidas, piezas flotando y miras macizas).
"""
import os
import sys

import bpy
from mathutils import Matrix, Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from armas_taller import Arma, sin_ruta_personal, ACERO, PAVON, GRIS, NIQUEL, LATON, CUERO, a_blender  # noqa: E402

FBX = dict(apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", use_mesh_modifiers=False,
           mesh_smooth_type="FACE", add_leaf_bones=False)
ARMAS = {}


def arma(familia, madera="arma_madera"):
    def poner(f):
        ARMAS[f.__name__] = (familia, madera, f)
        return f
    return poner


# ==== cajas y culatas ============================================================================================
def garganta(estilo, panza):
    return {"recta": [(-0.06, -panza), (-0.105, -0.05), (-0.17, -0.058)],
            "semi": [(-0.05, -panza), (-0.075, -0.066), (-0.1, -0.084), (-0.128, -0.078), (-0.15, -0.064)],
            "pistolete": [(-0.042, -panza), (-0.052, -0.09), (-0.068, -0.122), (-0.108, -0.124), (-0.122, -0.085), (-0.155, -0.068)]}[estilo]


def caja(a, zb, fin, estilo="semi", ancho=0.042, arriba=0.012, abajo=-0.026, panza=0.044, talon=-0.012, punta=-0.13, vientre=0.1, carrillera=0.0, mat=None):
    """Caja de una pieza, de la cantonera a la punta."""
    c = carrillera
    p = [(zb, talon), (zb + 0.06, talon + 0.004 + c), (-0.19, -0.004 + c), (-0.135, -0.012), (-0.085, -0.012), (-0.06, arriba), (fin, arriba),
         (fin + 0.012, arriba - 0.012), (fin + 0.01, abajo + 0.006), (fin - 0.004, abajo), (vientre + 0.08, abajo - 0.006), (vientre, -panza)]
    a.perfil(mat or a.madera, p + garganta(estilo, panza) + [(zb, punta)], ancho, 0.009)
    a.cantonera(zb, punta, talon)


def culata(a, zb, zf, alto=0.012, bajo=-0.042, talon=-0.015, punta=-0.13, ancho=0.04, estilo="recta", mat=None, pomo=True):
    """Culata que entra en el cajón de mecanismos hasta zf."""
    p = [(zb, talon), (-0.2, -0.004), (-0.14, -0.012), (zf - 0.03, alto - 0.008), (zf, alto), (zf, bajo)]
    g = {"recta": [(zf - 0.03, bajo - 0.002), (-0.15, -0.056)], "semi": [(-0.07, -0.056), (-0.095, -0.08), (-0.125, -0.076), (-0.15, -0.064)]}[estilo]
    a.perfil(mat or a.madera, p + g + [(zb, punta)], ancho, 0.009)
    if pomo:
        a.cantonera(zb, punta, talon)


def pistolete(a, z=-0.05, y=-0.035, mat=None, largo=0.095, ancho=0.032, cae=0.032):
    a.perfil(mat or a.madera, [(z + 0.02, y + 0.008), (z - 0.022, y + 0.008), (z - 0.026, y - 0.02), (z - 0.022 - cae, y - largo), (z + 0.012 - cae, y - largo - 0.006), (z + 0.01, y - 0.03)], ancho, 0.007)
    a.der, a.agarre = (0.006, y - 0.04, z - 0.012), "pistolete"


def cargador_curvo(a, z, y, frente, largo, grados, sube=False, ancho=0.024, tapa=True):
    """Cargador en arco, del mismo grueso de arriba abajo: nace en (z, y) y se va curvando hacia la boca."""
    import math as _m
    pasos, lado = 8, 1 if sube else -1
    centro, borde = [(z, y)], []
    for i in range(pasos + 1):
        t = _m.radians(grados) * i / pasos
        d = (_m.sin(t), lado * _m.cos(t))
        if i:
            centro.append((centro[-1][0] + d[0] * largo / pasos, centro[-1][1] + d[1] * largo / pasos))
        borde.append((abs(d[1]) * frente / 2, -lado * d[0] * frente / 2))
    zy = [(c[0] + b[0], c[1] + b[1]) for c, b in zip(centro, borde)] + [(c[0] - b[0], c[1] - b[1]) for c, b in reversed(list(zip(centro, borde)))]
    a.pieza = "Cargador"
    a.perfil(PAVON, zy, ancho, 0.003)
    if tapa:
        t = _m.radians(grados)
        d, (cz, cy), (bz, by) = (_m.sin(t), lado * _m.cos(t)), centro[-1], (borde[-1][0] * 1.1, borde[-1][1] * 1.1)
        a.perfil(GRIS, [(cz + bz - d[0] * 0.002, cy + by - d[1] * 0.002), (cz + bz + d[0] * 0.005, cy + by + d[1] * 0.005), (cz - bz + d[0] * 0.005, cy - by + d[1] * 0.005), (cz - bz - d[0] * 0.002, cy - by - d[1] * 0.002)], ancho + 0.005, 0.001)
    a.pieza = "Cuerpo"


def recamara(a, z0=-0.065, z1=0.12, r=0.0165, y=0.02, mat=ACERO):
    """Cajón cilíndrico con puente trasero, ventana arriba y anillo delantero."""
    a.tubo(mat, (0, y - 0.003, z0), (0, y - 0.003, z1), r - 0.001, n=12)
    a.tubo(mat, (0, y, z1 - 0.045), (0, y, z1), r, n=12)
    a.tubo(mat, (0, y, z0), (0, y, z0 + 0.03), r * 0.98, n=12)


def cubrecanon(a, z0, z1, y=0.02, alto=0.017, ancho=0.03, mat=None):
    a.perfil(mat or a.madera, [(z0, y - 0.012), (z0, y + alto - 0.004), (z0 + 0.012, y + alto), (z1 - 0.012, y + alto - 0.001), (z1, y + alto - 0.005), (z1, y - 0.012)], ancho, 0.007)


# ==== fusiles de cerrojo =========================================================================================
@arma("fusil")
def fusil_cerrojo_reglamentario(a):
    """Infantería: pistolete suave, cubrecañón, dos abrazaderas, alza tangente y manilla recta."""
    caja(a, -0.462, 0.56)
    recamara(a)
    a.canon(0.1, 0.70)
    cubrecanon(a, 0.255, 0.55)
    a.cerrojo(manilla="recta")
    a.guardamonte()
    a.caja(ACERO, (0, -0.045, 0.06), (0.026, 0.008, 0.1), 0.002)
    a.abrazadera(0.36, 0.002, 0.034, 0.0235)
    a.abrazadera(0.553, 0.004, 0.031, 0.0225, 0.026)
    a.tubo(ACERO, (0, -0.008, 0.55), (0, -0.008, 0.665), 0.003, n=6)
    a.alza_muesca(0.185, 0.03, 0.05, hoja=0.065)
    a.punto_mira(0.685, 0.028, 0.05, "hoja")
    a.correa(-0.3, -0.093, 0.36, -0.031, cae=0.014)


@arma("fusil", "madera_rojiza")
def fusil_cerrojo_antiguo(a):
    """Decimonónico: garganta inglesa, tres abrazaderas de latón, cañón larguísimo y martillo del percutor a la vista."""
    caja(a, -0.482, 0.68, "recta", ancho=0.04, panza=0.036, abajo=-0.02, punta=-0.118)
    a.caja(ACERO, (0, 0.012, 0.02), (0.034, 0.04, 0.15), 0.008)
    a.canon(0.08, 0.84, r0=0.0125, r1=0.009)
    a.cerrojo(manilla="larga", z=0.005, z0=-0.125, r=0.0098)
    a.pieza = "Cerrojo"
    a.caja(LATON, (0, 0.026, -0.118), (0.012, 0.016, 0.014), 0.003)
    a.pieza = "Cuerpo"
    a.guardamonte(mat=LATON, y=-0.034)
    for z in (0.28, 0.47):
        a.abrazadera(z, 0.004, 0.031, 0.0225, 0.012, LATON)
    a.abrazadera(0.668, 0.004, 0.029, 0.0215, 0.034, LATON)
    a.cantonera(-0.4815, -0.12, -0.01, 0.0445, LATON)
    a.tubo(GRIS, (0, -0.013, 0.66), (0, -0.013, 0.822), 0.0032, n=6)
    a.alza_muesca(0.16, 0.031, 0.049, ancho=0.026, hoja=0.04, mat=LATON)
    a.punto_mira(0.822, 0.028, 0.049, "hoja", LATON)
    a.izq = (0, -0.03, 0.24)


@arma("fusil", "madera_oscura")
def fusil_cerrojo_pistolete(a):
    """Pistolete marcado, cargador recto saliente, tapa chata a ras de boca y dioptrio en el puente."""
    caja(a, -0.452, 0.60, "pistolete", ancho=0.044)
    recamara(a, z0=-0.085, z1=0.13, r=0.0175)
    a.canon(0.1, 0.652, r0=0.0125, r1=0.010)
    cubrecanon(a, 0.14, 0.60, alto=0.018, ancho=0.034)
    a.cerrojo(manilla="corta", z=-0.045, z0=-0.125)
    a.guardamonte(-0.045, 0.028)
    a.perfil(PAVON, [(0.03, -0.03), (0.105, -0.03), (0.112, -0.082), (0.036, -0.094)], 0.026, 0.003)
    a.perfil(ACERO, [(0.585, -0.022), (0.585, 0.034), (0.636, 0.034), (0.644, 0.02), (0.64, -0.022)], 0.046, 0.008)
    a.abrazadera(0.34, 0.004, 0.035, 0.0245, 0.016)
    a.alza_dioptrio(-0.068, 0.034, 0.057)
    a.punto_mira(0.628, 0.032, 0.057, "orejas")
    a.agarre = "pistolete"
    a.der = (0.008, -0.075, -0.078)


@arma("fusil", "madera_clara")
def mosqueton_corto(a):
    """Mosquetón encamisado de madera hasta la boca, manilla doblada en su rebaje y correa al costado."""
    caja(a, -0.432, 0.545, abajo=-0.022, punta=-0.125)
    recamara(a)
    a.canon(0.1, 0.583, r1=0.0095)
    cubrecanon(a, 0.235, 0.545, alto=0.016)
    a.cerrojo(manilla="doblada")
    a.guardamonte()
    a.perfil(ACERO, [(0.53, -0.024), (0.53, 0.036), (0.556, 0.036), (0.567, 0.024), (0.562, -0.016)], 0.042, 0.008)
    a.abrazadera(0.33, 0.004, 0.032, 0.0235, 0.02)
    a.alza_muesca(0.165, 0.03, 0.05, hoja=0.05)
    a.punto_mira(0.569, 0.028, 0.05, "orejas")
    a.cinta(CUERO, [(-0.36, -0.04), (-0.28, -0.035), (-0.1, -0.034), (0.1, -0.026), (0.33, 0.0)], 0.0035, 0.024, x=-0.024)
    a.caja(PAVON, (-0.022, -0.04, -0.35), (0.008, 0.03, 0.012), 0.002)
    a.izq = (0, -0.032, 0.2)


@arma("fusil", "madera_rojiza")
def fusil_cerrojo_tirador(a):
    """Tirador: cañón pesado, media caja deportiva, carrillera y visor corto sobre dos anillas."""
    caja(a, -0.462, 0.36, "pistolete", ancho=0.046, carrillera=0.014, abajo=-0.024)
    recamara(a, r=0.018)
    a.canon(0.1, 0.70, r0=0.0145, r1=0.0115, n=12)
    a.tubo(PAVON, (0, 0.02, 0.655), (0, 0.02, 0.6995), 0.0145, n=12, hueco=0.009)
    a.cerrojo(manilla="doblada")
    a.guardamonte()
    a.perfil("cuero", [(-0.42, -0.0), (-0.40, 0.008), (-0.24, 0.0125), (-0.215, 0.006), (-0.235, -0.03), (-0.41, -0.05)], 0.0505, 0.004)
    a.caja("madera_oscura", (0, 0.0, 0.365), (0.038, 0.036, 0.024), 0.008)
    a.visor(-0.085, 0.13, 0.068, r=0.0125, campana=0.0165, monturas=(-0.03, 0.075), base=0.036)
    a.agarre = "pistolete"
    a.der = (0.008, -0.075, -0.078)


@arma("fusil", "madera_clara")
def fusil_cerrojo_milicia(a):
    """Milicia: caja serrada, garganta reparada con cuerda, trapo en el cañón y correa de lona."""
    caja(a, -0.472, 0.43, "recta", punta=-0.122)
    recamara(a)
    a.canon(0.1, 0.76, r0=0.012, r1=0.0085)
    a.cerrojo(manilla="recta", mat=ACERO)
    a.guardamonte()
    for i in range(5):
        a.caja("cuerda", (0, -0.0295, -0.143 + i * 0.0105), (0.0445, 0.046, 0.009), 0.004, (18, 0, 0))
    for i in range(4):
        a.caja("cuerda", (0, 0.0, 0.33 + i * 0.0105), (0.047, 0.066, 0.009), 0.006, (6, 0, 0))
    # Trapo atado al cañón: vueltas una sobre otra y dos puntas que cuelgan del nudo.
    for i in range(4):
        a.tubo("lona", (0, 0.0195, 0.458 + i * 0.011), (0, 0.0195, 0.4715 + i * 0.011), 0.0135 + 0.0012 * (i % 2), 0.0128, n=12)
    a.bola("lona", (0.004, 0.005, 0.478), 0.0075)
    a.perfil("lona", [(0.474, 0.004), (0.482, 0.004), (0.49, -0.02), (0.487, -0.036), (0.472, -0.032), (0.471, -0.016)], 0.003, 0.0008, 0.005)
    a.perfil("lona", [(0.473, 0.004), (0.481, 0.004), (0.476, -0.014), (0.468, -0.025), (0.459, -0.02), (0.466, -0.008)], 0.003, 0.0008, 0.0)
    a.alza_muesca(0.2, 0.03, 0.049, ancho=0.02, hoja=0.03)
    a.punto_mira(0.744, 0.028, 0.049, "hoja", LATON)
    a.correa(-0.33, -0.094, 0.29, -0.032, "lona", 0.028, cae=0.03)


@arma("fusil")
def carabina_cerrojo_bayoneta(a):
    """Carabina con bayoneta de pincho plegada bajo el cañón."""
    caja(a, -0.412, 0.36, abajo=-0.018, punta=-0.12)
    recamara(a)
    a.canon(0.1, 0.533)
    a.cerrojo(manilla="doblada")
    a.guardamonte()
    a.abrazadera(0.352, 0.004, 0.031, 0.0225, 0.022)
    a.caja(PAVON, (0, 0.008, 0.475), (0.024, 0.05, 0.022), 0.004)
    a.tubo(PAVON, (-0.015, -0.014, 0.475), (0.015, -0.014, 0.475), 0.009, n=10)
    a.tubo(NIQUEL, (0, -0.026, 0.462), (0, -0.036, 0.17), 0.0052, 0.0022, n=6)
    a.varilla(NIQUEL, [(0, -0.014, 0.475), (0, -0.026, 0.462)], 0.006)
    a.caja(PAVON, (0, -0.033, 0.2), (0.012, 0.012, 0.012), 0.002)
    a.alza_muesca(0.17, 0.03, 0.05, hoja=0.045)
    a.punto_mira(0.52, 0.028, 0.05, "tunel")
    a.izq = (0.0, -0.034, 0.2)


@arma("fusil", "madera_oscura")
def fusil_cerrojo_tubular(a):
    """Depósito tubular bajo el cañón: cajón de acero que parte la madera en culata y guardamanos."""
    culata(a, -0.472, -0.03, punta=-0.122)
    a.perfil(GRIS, [(-0.055, 0.0), (-0.045, 0.034), (0.11, 0.036), (0.125, 0.028), (0.125, -0.034), (-0.045, -0.042)], 0.036, 0.006)
    a.perfil(a.madera, [(0.11, -0.034), (0.11, 0.022), (0.62, 0.02), (0.635, 0.008), (0.63, -0.026), (0.3, -0.032)], 0.038, 0.009)
    a.canon(0.1, 0.82, r0=0.0125, r1=0.009)
    a.tubo(PAVON, (0, -0.007, 0.6), (0, -0.007, 0.745), 0.0095, n=10)
    a.abrazadera(0.725, 0.007, 0.026, 0.013, 0.016)
    a.abrazadera(0.40, -0.004, 0.034, 0.0215, 0.016)
    a.abrazadera(0.617, -0.003, 0.032, 0.0215, 0.022)
    a.cerrojo(manilla="larga", z=-0.005, y=0.022)
    a.caja(PAVON, (0.0185, 0.012, 0.05), (0.003, 0.016, 0.05), 0.001)
    a.guardamonte(-0.05, 0.03, y=-0.038)
    a.alza_muesca(0.2, 0.027, 0.05, hoja=0.05)
    a.punto_mira(0.804, 0.028, 0.05, "orejas")


@arma("fusil", "madera_rojiza")
def fusil_cerrojo_peine(a):
    """Depósito saliente de peine delante del guardamonte, con el peine de latón asomando por abajo, y manilla de tirón."""
    caja(a, -0.462, 0.55, "semi", panza=0.046)
    a.perfil(ACERO, [(-0.075, 0.008), (-0.07, 0.035), (0.115, 0.035), (0.125, 0.026), (0.125, 0.008)], 0.032, 0.007)
    a.canon(0.1, 0.69)
    cubrecanon(a, 0.13, 0.155, alto=0.016)
    cubrecanon(a, 0.25, 0.54)
    a.cerrojo(manilla="tiron", z=-0.055, z0=-0.13)
    a.guardamonte(-0.055, 0.02)
    a.perfil(PAVON, [(0.012, -0.036), (0.1, -0.036), (0.082, -0.092), (0.03, -0.096)], 0.024, 0.003)
    a.perfil(LATON, [(0.036, -0.088), (0.078, -0.086), (0.074, -0.108), (0.042, -0.111)], 0.015, 0.002)
    a.abrazadera(0.40, 0.003, 0.033, 0.0235)
    a.abrazadera(0.545, 0.004, 0.032, 0.0225, 0.034)
    a.tubo(PAVON, (0.013, -0.018, 0.55), (0.013, -0.018, 0.61), 0.004, n=6)
    a.alza_muesca(0.19, 0.03, 0.05, hoja=0.055, ancho=0.026)
    a.punto_mira(0.675, 0.028, 0.05, "hoja")
    a.izq = (0, -0.034, 0.24)


@arma("fusil", "madera_clara")
def fusil_cerrojo_corto(a):
    """Carabina de mando: media caja estilizada con punta oscura, cañón al aire y manilla fina."""
    caja(a, -0.432, 0.27, "semi", ancho=0.038, panza=0.04, punta=-0.115, abajo=-0.02)
    a.perfil("baquelita", [(0.262, 0.0125), (0.262, -0.021), (0.285, -0.014), (0.292, 0.004), (0.282, 0.0125)], 0.0385, 0.008)
    recamara(a, r=0.0155)
    a.canon(0.1, 0.52, r0=0.011, r1=0.0075)
    a.cerrojo(manilla="doblada", z=-0.035, mat=NIQUEL)
    a.guardamonte(mat=NIQUEL)
    a.caja(LATON, (0.0185, -0.058, -0.32), (0.003, 0.018, 0.026), 0.001)
    a.alza_muesca(0.15, 0.029, 0.046, ancho=0.018, hoja=0.02)
    a.punto_mira(0.507, 0.027, 0.046, "perla")
    a.izq = (0, -0.03, 0.19)


@arma("fusil")
def fusil_semiauto_ancho(a):
    """Semiautomático: cajón ancho, cargador fijo de diez, tubo de gases y guardamanos de chapa con respiraderos."""
    caja(a, -0.486, 0.33, "semi", ancho=0.05, panza=0.046, abajo=-0.03)
    a.perfil(ACERO, [(-0.085, 0.0), (-0.08, 0.036), (0.12, 0.038), (0.14, 0.03), (0.14, 0.0)], 0.042, 0.007)
    a.canon(0.12, 0.66, y=0.022, r0=0.012, r1=0.009)
    a.perfil(PAVON, [(0.135, 0.006), (0.135, 0.04), (0.42, 0.038), (0.43, 0.03), (0.43, -0.012), (0.33, -0.012), (0.33, 0.006)], 0.036, 0.009)
    for i in range(7):
        for s in (-1, 1):
            a.caja("hueco", (s * 0.0178, 0.02, 0.17 + i * 0.037), (0.0016, 0.007, 0.022), 0.0005)
    a.tubo(ACERO, (0, 0.0, 0.42), (0, 0.0, 0.585), 0.0085, n=10)
    a.caja(ACERO, (0, 0.012, 0.585), (0.022, 0.044, 0.03), 0.005)
    a.tubo(PAVON, (0, 0.022, 0.61), (0, 0.022, 0.6595), 0.0135, n=10, hueco=0.0095)
    a.cargador(PAVON, [(0.03, -0.03), (0.105, -0.03), (0.116, -0.118), (0.04, -0.126)], 0.03)
    a.pieza = "Cerrojo"
    a.varilla(GRIS, [(0.012, 0.024, 0.05), (0.04, 0.022, 0.05)], 0.0055)
    a.pieza = "Cuerpo"
    a.pivote, a.manilla = (0, 0.024, 0.05), (0.04, 0.022, 0.05)
    a.vaina = (0.022, 0.028, 0.06)
    a.guardamonte(-0.055, 0.028, y=-0.042)
    a.alza_dioptrio(-0.062, 0.035, 0.06, r=0.006)
    a.punto_mira(0.585, 0.033, 0.06, "orejas")
    a.izq = (0, -0.04, 0.22)


@arma("fusil", "madera_oscura")
def fusil_largo_visor(a):
    """Fusil largo con visor de campana ancha sobre montura alta y cañón fino de infantería."""
    caja(a, -0.512, 0.62, "recta", punta=-0.128, abajo=-0.02)
    recamara(a, z1=0.125)
    a.canon(0.1, 0.89, r0=0.012, r1=0.008)
    cubrecanon(a, 0.2, 0.61, alto=0.0155)
    a.caja(PAVON, (0, -0.055, 0.062), (0.024, 0.032, 0.07), 0.004)
    a.cerrojo(manilla="doblada", z=-0.04)
    a.guardamonte()
    a.abrazadera(0.36, 0.003, 0.032, 0.0225, 0.012)
    a.abrazadera(0.6, 0.003, 0.031, 0.0225, 0.012)
    a.tubo(ACERO, (0, -0.006, 0.62), (0, -0.006, 0.79), 0.003, n=6)
    a.visor(-0.09, 0.205, 0.078, r=0.0135, campana=0.0215, monturas=(-0.02, 0.1), base=0.036)
    a.correa(-0.36, -0.098, 0.36, -0.025, cae=0.012)


@arma("fusil", "madera_rojiza")
def fusil_largo_bayoneta(a):
    """Fusil largo de infantería con bayoneta de cubo calada: el pincho va a la derecha y no tapa la mira."""
    caja(a, -0.462, 0.66, "recta", punta=-0.123, abajo=-0.02)
    recamara(a, z1=0.13)
    a.canon(0.1, 0.80, r0=0.012, r1=0.0085)
    cubrecanon(a, 0.25, 0.64, alto=0.0155)
    a.caja(PAVON, (0, -0.056, 0.062), (0.024, 0.036, 0.074), 0.004)
    a.cerrojo(manilla="recta", z=0.0)
    a.guardamonte()
    for z in (0.33, 0.62):
        a.abrazadera(z, 0.003, 0.032, 0.0225, 0.01)
    a.tubo(ACERO, (0, -0.006, 0.66), (0, -0.006, 0.79), 0.003, n=6)
    a.tubo(NIQUEL, (0, 0.02, 0.715), (0, 0.02, 0.785), 0.0125, n=10)
    a.varilla(NIQUEL, [(0.01, 0.018, 0.735), (0.027, 0.012, 0.742), (0.03, 0.01, 0.785)], 0.0055)
    a.tubo(NIQUEL, (0.03, 0.01, 0.78), (0.024, 0.012, 1.155), 0.0075, 0.0015, n=4)
    a.alza_muesca(0.18, 0.03, 0.05, hoja=0.06, ancho=0.024)
    a.punto_mira(0.7, 0.028, 0.05, "tunel")
    a.correa(-0.33, -0.09, 0.42, -0.021, cae=0.012)
    a.boca = (0, 0.02, 0.8)


@arma("fusil", "madera_clara")
def fusil_cargador_saliente(a):
    """Cerrojo con cargador largo de trinchera, media caja y freno de boca."""
    caja(a, -0.462, 0.40, "semi", punta=-0.125)
    recamara(a, r=0.017)
    a.canon(0.1, 0.70, r0=0.013, r1=0.009)
    a.tubo(PAVON, (0, 0.02, 0.645), (0, 0.02, 0.6995), 0.0135, n=10, hueco=0.0092)
    for z in (0.658, 0.673, 0.688):
        a.caja("hueco", (0, 0.02, z), (0.0276, 0.007, 0.005), 0.0005)
    a.cerrojo(manilla="recta")
    a.cargador(PAVON, [(0.032, -0.036), (0.1, -0.036), (0.106, -0.158), (0.038, -0.162)], 0.026)
    a.modo = "cerrojo_cargador"
    a.caja(ACERO, (0, -0.043, 0.066), (0.036, 0.016, 0.084), 0.003)
    a.guardamonte(-0.055, 0.024)
    a.abrazadera(0.39, 0.003, 0.033, 0.0235, 0.024)
    a.alza_muesca(0.19, 0.03, 0.05, ancho=0.028, hoja=0.04)
    a.punto_mira(0.632, 0.028, 0.05, "orejas")


@arma("fusil", "madera_rojiza")
def carabina_caballeria(a):
    """La más corta: garganta inglesa, manilla pegada a la caja, aro de silla y miras bajas entre orejas."""
    caja(a, -0.392, 0.37, "recta", ancho=0.04, punta=-0.112, abajo=-0.02, panza=0.038)
    recamara(a, r=0.0158)
    a.canon(0.1, 0.43, r1=0.0095)
    a.cerrojo(manilla="doblada", z=-0.03, mat=ACERO)
    a.guardamonte(y=-0.036)
    a.perfil(LATON, [(0.355, -0.021), (0.355, 0.031), (0.382, 0.031), (0.39, 0.02), (0.386, -0.014)], 0.042, 0.007)
    a.abrazadera(0.24, 0.003, 0.03, 0.022, 0.014, LATON)
    a.varilla(PAVON, [(-0.017, -0.012, -0.045), (-0.029, -0.012, -0.045), (-0.029, -0.012, 0.045), (-0.017, -0.012, 0.045)], 0.0028)
    a.tubo(PAVON, (-0.0285, -0.034, 0.0), (-0.0315, -0.034, 0.0), 0.023, n=14, hueco=0.0185)
    a.alza_muesca(0.13, 0.03, 0.046, ancho=0.02, hoja=0.03)
    a.punto_mira(0.415, 0.029, 0.046, "orejas")
    a.izq = (0, -0.032, 0.19)


@arma("fusil", "madera_clara")
def carabina_plegable(a):
    """Carabina ligera de cerrojo con pistolete y culata de alambre abisagrada."""
    a.perfil(a.madera, [(-0.05, -0.036), (-0.055, 0.012), (0.3, 0.012), (0.312, 0.0), (0.306, -0.022), (0.17, -0.03), (0.1, -0.042)], 0.04, 0.009)
    recamara(a, z0=-0.075, r=0.016)
    a.caja(ACERO, (0, -0.012, -0.064), (0.036, 0.05, 0.034), 0.005)
    a.canon(0.1, 0.50, r1=0.0085)
    a.tubo(PAVON, (0, 0.02, 0.455), (0, 0.02, 0.4995), 0.012, 0.0165, n=12, hueco=0.0085)
    a.tubo(PAVON, (-0.023, -0.014, -0.066), (0.023, -0.014, -0.066), 0.011, n=12)
    for s in (-1, 1):
        a.varilla(GRIS, [(s * 0.019, -0.014, -0.066), (s * 0.019, -0.008, -0.12), (s * 0.018, -0.012, -0.34), (s * 0.018, -0.115, -0.366), (s * 0.018, -0.1, -0.31), (s * 0.019, -0.03, -0.1), (s * 0.018, -0.026, -0.06)], 0.0042)
    a.perfil(PAVON, [(-0.372, -0.122), (-0.372, -0.006), (-0.352, -0.006), (-0.36, -0.122)], 0.046, 0.004)
    pistolete(a, -0.045, -0.034)
    a.cerrojo(manilla="doblada", z=-0.02, z0=-0.11)
    a.guardamonte(-0.03, 0.036, y=-0.036)
    a.caja(PAVON, (0, -0.05, 0.075), (0.024, 0.034, 0.06), 0.003)
    a.alza_muesca(0.15, 0.03, 0.047, ancho=0.02, hoja=0.025)
    a.punto_mira(0.44, 0.028, 0.047, "tunel")
    a.izq = (0, -0.034, 0.2)


@arma("fusil", "madera_oscura")
def fusil_antitanque(a):
    """Contracarro de un tiro: cañón de más de un metro, freno de boca grande, bípode, hombrera acolchada y visor."""
    a.tubo(ACERO, (0, 0.02, -0.26), (0, 0.02, 0.18), 0.026, n=14)
    a.tubo(PAVON, (0, 0.02, 0.13), (0, 0.02, 0.2), 0.031, n=14)
    a.canon(0.18, 1.33, r0=0.021, r1=0.0135, n=14, corona=False)
    a.tubo(PAVON, (0, 0.02, 1.2), (0, 0.02, 1.33), 0.027, n=12, hueco=0.0135)
    for z in (1.225, 1.258, 1.291):
        a.caja("hueco", (0, 0.02, z), (0.0545, 0.013, 0.014), 0.001)
    a.tubo(ACERO, (0, 0.014, -0.62), (0, 0.014, -0.25), 0.0135, n=10)
    a.varilla(ACERO, [(0, 0.0, -0.24), (0, -0.05, -0.3), (0, -0.09, -0.6), (0, -0.06, -0.63)], 0.009)
    a.perfil(CUERO, [(-0.66, -0.12), (-0.66, 0.045), (-0.64, 0.06), (-0.6, 0.055), (-0.605, -0.12), (-0.63, -0.13)], 0.066, 0.012)
    a.perfil(a.madera, [(-0.48, 0.008), (-0.47, 0.034), (-0.3, 0.034), (-0.29, 0.008), (-0.31, -0.012), (-0.46, -0.012)], 0.05, 0.01)
    pistolete(a, -0.045, -0.008, largo=0.115, ancho=0.036)
    a.guardamonte(-0.03, 0.04, y=-0.008)
    a.perfil(a.madera, [(0.12, -0.02), (0.12, 0.004), (0.34, 0.006), (0.35, -0.016), (0.33, -0.034), (0.15, -0.034)], 0.05, 0.01)
    a.cerrojo(manilla="larga", z=-0.06, z0=-0.29, z1=0.0, r=0.015)
    a.pivote = (0, 0.021, -0.06)
    a.bipode(0.56, 0.018, 0.3, 0.16, -0.03)
    a.caja(ACERO, (0, 0.047, 0.0), (0.02, 0.014, 0.2), 0.003)
    a.visor(-0.12, 0.17, 0.092, r=0.015, campana=0.022, monturas=(-0.05, 0.08), base=0.05)
    a.izq = (0, -0.038, 0.22)
    a.carga, a.vaina = (0.0, 0.05, 0.03), (0.027, 0.03, 0.02)


# ==== subfusiles =================================================================================================
@arma("subfusil")
def subfusil_compacto(a):
    """Subfusil de culata de madera, camisa corta agujereada y cargador recto por debajo."""
    culata(a, -0.35, -0.05, alto=-0.004, bajo=-0.04, estilo="semi", punta=-0.125, ancho=0.034)
    a.caja(ACERO, (0, -0.004, -0.066), (0.03, 0.03, 0.03), 0.004)
    a.tubo(PAVON, (0, 0.02, -0.085), (0, 0.02, 0.15), 0.0185, n=14)
    a.tubo(ACERO, (0, 0.02, -0.092), (0, 0.02, -0.075), 0.0198, n=14)
    a.camisa(0.145, 0.285, 0.02, 0.0165, 5)
    a.canon(0.14, 0.31, r0=0.0095, r1=0.0085)
    a.caja(ACERO, (0, -0.006, 0.026), (0.032, 0.032, 0.16), 0.004)
    a.pieza = "Cargador"
    a.perfil(PAVON, [(0.034, -0.004), (0.074, -0.004), (0.082, -0.172), (0.043, -0.175)], 0.021, 0.0025)
    a.perfil(GRIS, [(0.04, -0.179), (0.086, -0.176), (0.086, -0.169), (0.04, -0.171)], 0.026, 0.001)
    a.pieza = "Cuerpo"
    a.pivote_carga = (0, -0.012, 0.054)
    a.modo, a.carga, a.salida = "cargador", (0, -0.12, 0.06), (0, -0.14, 0)
    manilla_lateral(a, 0.02, 0.03)
    a.guardamonte(-0.036, 0.03, y=-0.02, hondo=0.036)
    a.alza_muesca(-0.03, 0.0365, 0.053, ancho=0.02)
    a.punto_mira(0.272, 0.034, 0.053, "orejas")
    a.izq = (0, -0.012, 0.165)


def manilla_lateral(a, y, z, x=0.018, largo=0.024, mat=GRIS, lado=1):
    a.pieza = "Cerrojo"
    a.varilla(mat, [(lado * (x - 0.008), y, z), (lado * (x + largo), y, z)], 0.0048)
    a.bola(mat, (lado * (x + largo), y, z), 0.0075)
    a.pieza = "Cuerpo"
    a.pivote, a.manilla, a.vaina = (0, y, z), (lado * (x + largo), y, z), (0.018, y + 0.008, z + 0.03)


@arma("subfusil", "madera_rojiza")
def subfusil_tambor(a):
    """Tambor redondo, cañón con aletas, compensador y dos empuñaduras."""
    culata(a, -0.41, -0.085, alto=0.012, bajo=-0.036, punta=-0.14)
    a.perfil(ACERO, [(-0.115, -0.028), (-0.11, 0.032), (-0.09, 0.04), (0.13, 0.04), (0.14, 0.03), (0.14, -0.012), (0.02, -0.026)], 0.036, 0.005)
    a.tubo(ACERO, (0, 0.02, 0.135), (0, 0.02, 0.29), 0.0135, 0.0105, n=12)
    for i in range(13):
        a.tubo(PAVON, (0, 0.02, 0.15 + i * 0.0105), (0, 0.02, 0.1555 + i * 0.0105), 0.0195, n=14)
    a.canon(0.28, 0.36, r0=0.0095, r1=0.0095, corona=False)
    a.tubo(PAVON, (0, 0.02, 0.35), (0, 0.02, 0.4), 0.0135, n=10, hueco=0.0075)
    for z in (0.362, 0.374, 0.386):
        a.caja("hueco", (0, 0.0312, z), (0.014, 0.0055, 0.005), 0.0005)
    a.boca = (0, 0.02, 0.4)
    pistolete(a, -0.055, -0.026, largo=0.1)
    a.perfil(a.madera, [(0.15, 0.004), (0.24, 0.004), (0.24, -0.012), (0.212, -0.02), (0.222, -0.1), (0.186, -0.104), (0.176, -0.02), (0.15, -0.012)], 0.03, 0.007)
    a.pieza = "Cargador"
    a.tubo(PAVON, (-0.019, -0.062, 0.076), (0.019, -0.062, 0.076), 0.056, n=20)
    for s in (-1, 1):
        a.tubo(GRIS, (s * 0.018, -0.062, 0.076), (s * 0.0225, -0.062, 0.076), 0.021, n=14)
        a.tubo(ACERO, (s * 0.018, -0.062, 0.076), (s * 0.0205, -0.062, 0.076), 0.045, n=18, hueco=0.041)
    a.caja(PAVON, (0, -0.012, 0.076), (0.024, 0.03, 0.05), 0.003)
    a.pieza = "Cuerpo"
    a.pivote_carga = (0, -0.03, 0.076)
    a.modo, a.carga, a.salida = "cargador", (-0.035, -0.065, 0.076), (-0.17, -0.02, 0)
    manilla_lateral(a, 0.026, 0.03)
    a.guardamonte(-0.04, 0.022, y=-0.024)
    a.alza_dioptrio(-0.082, 0.038, 0.06, r=0.006)
    a.punto_mira(0.336, 0.028, 0.06, "hoja")
    a.izq = (0, -0.058, 0.202)


@arma("subfusil", "madera_clara")
def subfusil_madera_largo(a):
    """Subfusil largo encamisado en madera, camisa larga y cargador a la izquierda."""
    caja(a, -0.432, 0.17, "semi", ancho=0.044, abajo=-0.034, panza=0.044, arriba=0.012, vientre=0.05)
    a.tubo(ACERO, (0, 0.022, -0.085), (0, 0.022, 0.18), 0.018, n=14)
    a.camisa(0.175, 0.40, 0.022, 0.0175, 8, mat=PAVON)
    a.canon(0.17, 0.42, y=0.022, r0=0.0095, r1=0.0085)
    a.caja(ACERO, (-0.02, 0.022, 0.095), (0.034, 0.03, 0.054), 0.004)
    a.pieza = "Cargador"
    a.caja(PAVON, (-0.1, 0.022, 0.095), (0.15, 0.021, 0.036), 0.003)
    a.caja(GRIS, (-0.177, 0.022, 0.095), (0.007, 0.026, 0.042), 0.001)
    a.pieza = "Cuerpo"
    a.pivote_carga = (-0.03, 0.022, 0.095)
    a.modo, a.carga, a.salida = "cargador", (-0.13, 0.016, 0.095), (-0.14, 0, 0)
    manilla_lateral(a, 0.024, 0.02)
    a.guardamonte(-0.052, 0.022)
    a.alza_muesca(-0.02, 0.038, 0.054, ancho=0.024, hoja=0.035)
    a.punto_mira(0.385, 0.038, 0.054, "hoja")
    a.izq = (0, -0.036, 0.13)
    a.correa(-0.3, -0.087, 0.15, -0.028, cae=0.012)


@arma("subfusil", "baquelita")
def subfusil_plegable(a):
    """Chapa estampada con nervios, culata de hombrera abatible, pistolete de baquelita y cargador largo."""
    a.perfil(ACERO, [(-0.1, -0.012), (-0.1, 0.03), (-0.09, 0.038), (0.13, 0.038), (0.14, 0.03), (0.14, -0.012)], 0.034, 0.008)
    for i in range(3):
        for s in (-1, 1):
            a.caja(GRIS, (s * 0.0168, 0.016, -0.05 + i * 0.068), (0.003, 0.009, 0.05), 0.001)
    a.perfil("baquelita", [(-0.09, -0.03), (-0.09, -0.006), (0.12, -0.006), (0.135, -0.014), (0.12, -0.03)], 0.038, 0.007)
    a.canon(0.13, 0.26, y=0.018, r0=0.0125, r1=0.0095)
    a.caja(PAVON, (0, -0.003, 0.2), (0.012, 0.022, 0.1), 0.003)
    a.tubo(PAVON, (0, 0.018, 0.132), (0, 0.018, 0.152), 0.018, n=12)
    pistolete(a, -0.05, -0.024, "baquelita", ancho=0.03)
    a.caja(PAVON, (0, -0.034, 0.09), (0.032, 0.03, 0.05), 0.003)
    a.cargador(PAVON, [(0.072, -0.03), (0.106, -0.03), (0.106, -0.205), (0.072, -0.205)], 0.022)
    a.pivote_carga = (0, -0.04, 0.09)
    a.carga = (0, -0.14, 0.09)
    a.tubo(PAVON, (-0.022, -0.012, -0.092), (0.022, -0.012, -0.092), 0.012, n=12)
    for s in (-1, 1):
        a.varilla(ACERO, [(s * 0.02, -0.012, -0.092), (s * 0.02, -0.018, -0.2), (s * 0.018, -0.022, -0.375)], 0.0052)
    a.perfil(ACERO, [(-0.392, -0.12), (-0.384, -0.01), (-0.368, -0.01), (-0.376, -0.12)], 0.044, 0.005)
    manilla_lateral(a, 0.022, 0.05, lado=-1)
    a.guardamonte(-0.036, 0.03, y=-0.026)
    a.alza_muesca(-0.045, 0.036, 0.053, ancho=0.02)
    a.punto_mira(0.243, 0.026, 0.053, "tunel")
    a.izq = (0, -0.032, 0.125)


@arma("subfusil", "madera_oscura")
def subfusil_tubular(a):
    """Todo tubo: culata de esqueleto en T, pistolete de chapa y cargador horizontal a la izquierda."""
    a.tubo(GRIS, (0, 0.02, -0.11), (0, 0.02, 0.17), 0.0195, n=14)
    a.tubo(PAVON, (0, 0.02, -0.122), (0, 0.02, -0.1), 0.0215, n=14)
    a.camisa(0.165, 0.32, 0.02, 0.0165, 4, mat=GRIS, agujero=0.013)
    a.canon(0.16, 0.35, r0=0.0095, r1=0.0085)
    a.varilla(GRIS, [(0, 0.012, -0.112), (0, 0.0, -0.17), (0, -0.034, -0.36)], 0.0098, n=8)
    a.varilla(GRIS, [(0, 0.028, -0.388), (0, -0.035, -0.38), (0, -0.11, -0.388)], 0.0085, n=8)
    a.varilla(GRIS, [(0, -0.034, -0.35), (0, -0.036, -0.385)], 0.0098, n=8)
    a.caja(PAVON, (0, -0.004, -0.01), (0.026, 0.022, 0.12), 0.004)
    pistolete(a, -0.045, -0.014, largo=0.1, ancho=0.03)
    a.tubo(PAVON, (0, 0.02, 0.07), (0, 0.02, 0.13), 0.0235, n=14)
    a.caja(PAVON, (-0.028, 0.02, 0.1), (0.03, 0.03, 0.046), 0.003)
    a.pieza = "Cargador"
    a.caja(ACERO, (-0.115, 0.02, 0.1), (0.15, 0.019, 0.033), 0.003)
    a.caja(PAVON, (-0.191, 0.02, 0.1), (0.006, 0.024, 0.039), 0.001)
    a.pieza = "Cuerpo"
    a.pivote_carga = (-0.045, 0.02, 0.1)
    a.modo, a.carga, a.salida = "cargador", (-0.14, 0.014, 0.1), (-0.14, 0, 0)
    manilla_lateral(a, 0.026, 0.02, 0.019)
    a.guardamonte(-0.032, 0.034, y=-0.012)
    a.alza_dioptrio(-0.095, 0.037, 0.056, r=0.0055)
    a.punto_mira(0.306, 0.0345, 0.056, "hoja")
    a.izq = (0, -0.002, 0.2)


@arma("subfusil")
def carabina_pistolete(a):
    """Carabina automática ligera: pistolete, cargador curvo, guardamanos de madera y culata alta."""
    culata(a, -0.41, -0.07, alto=0.022, bajo=-0.03, talon=0.004, punta=-0.11)
    a.perfil(ACERO, [(-0.1, -0.026), (-0.1, 0.028), (-0.085, 0.04), (0.11, 0.04), (0.125, 0.03), (0.125, -0.026)], 0.036, 0.006)
    a.perfil(a.madera, [(0.115, -0.024), (0.115, 0.034), (0.33, 0.032), (0.34, 0.022), (0.334, -0.012), (0.22, -0.026)], 0.04, 0.01)
    a.canon(0.12, 0.47, r0=0.0115, r1=0.0085)
    a.caja(ACERO, (0, 0.02, 0.338), (0.034, 0.036, 0.012), 0.006)
    pistolete(a, -0.05, -0.022, largo=0.105)
    cargador_curvo(a, 0.06, -0.018, 0.04, 0.15, 34)
    a.modo = "cargador"
    a.carga, a.salida, a.pivote_carga = (0, -0.11, 0.08), (0, -0.13, 0.02), (0, -0.03, 0.06)
    manilla_lateral(a, 0.026, 0.05, 0.017)
    a.guardamonte(-0.036, 0.034, y=-0.022)
    a.alza_dioptrio(-0.078, 0.038, 0.06, r=0.006)
    a.punto_mira(0.452, 0.027, 0.06, "tunel")
    a.izq = (0, -0.03, 0.2)


# ==== pistolas y revólver ========================================================================================
def cachas(a, z0, z1, y0, y1, cae, mat, ancho=0.03, bisel=0.006):
    a.perfil(mat, [(z1, y0), (z0, y0), (z0 - 0.003, y0 - 0.018), (z0 - cae, y1), (z1 - cae, y1 - 0.004), (z1 - 0.004, y0 - 0.022)], ancho, bisel)


@arma("pistola")
def pistola_compacta(a):
    """Reglamentaria: corredera de tubo con estrías, martillo de anilla y cachas de madera."""
    a.pieza = "Cerrojo"
    a.perfil(PAVON, [(-0.092, 0.008), (-0.09, 0.028), (-0.08, 0.034), (0.1, 0.034), (0.105, 0.028), (0.105, 0.008)], 0.025, 0.006)
    for i in range(6):
        for s in (-1, 1):
            a.caja(GRIS, (s * 0.0125, 0.021, -0.082 + i * 0.006), (0.0012, 0.018, 0.0024), 0.0003)
    a.caja("hueco", (0.0115, 0.026, 0.02), (0.0035, 0.009, 0.026), 0.0005)
    a.alza_muesca(-0.077, 0.033, 0.0445, ancho=0.018, hueco=0.0056)
    a.punto_mira(0.094, 0.0325, 0.0445, "hoja")
    a.pieza = "Cuerpo"
    a.perfil(ACERO, [(-0.088, -0.014), (-0.094, 0.01), (0.1, 0.01), (0.1, -0.004), (0.034, -0.006), (0.028, -0.014), (-0.03, -0.016)], 0.024, 0.003)
    a.tubo(GRIS, (0, 0.021, 0.09), (0, 0.021, 0.107), 0.0065, n=10)
    a.boca = (0, 0.021, 0.107)
    cachas(a, -0.082, -0.03, -0.006, -0.108, 0.02, ACERO, 0.022, 0.004)
    cachas(a, -0.076, -0.036, -0.014, -0.1, 0.019, a.madera, 0.0305, 0.006)
    a.tubo(PAVON, (-0.004, 0.022, -0.0955), (0.004, 0.022, -0.0955), 0.0088, n=10, hueco=0.0036)
    a.guardamonte(-0.036, 0.03, y=-0.012, hondo=0.032, mat=ACERO)
    pistola_puntos(a, -0.058)
    a.cargador(GRIS, [(-0.09, -0.108), (-0.052, -0.111), (-0.052, -0.117), (-0.091, -0.114)], 0.024, 0.0015, base=False)
    a.pivote_carga = (0, -0.06, -0.06)
    a.carga, a.salida = (0, -0.115, -0.072), (0, -0.1, -0.02)


def pistola_puntos(a, z, y=-0.058, manilla=(0.014, 0.022, -0.075)):
    a.der, a.izq, a.agarre = (0.004, y, z), (-0.022, y - 0.022, z + 0.004), "pistola"
    a.pivote, a.manilla, a.vaina = (0, 0.02, 0), manilla, (0.014, 0.028, 0.02)
    a.carga = a.carga or (0, y - 0.05, z)


@arma("pistola", "baquelita")
def pistola_bolsillo(a):
    """De bolsillo: diminuta, niquelada y con cachas negras."""
    a.pieza = "Cerrojo"
    a.perfil(NIQUEL, [(-0.052, 0.002), (-0.05, 0.016), (-0.043, 0.0205), (0.062, 0.0205), (0.068, 0.014), (0.068, 0.002)], 0.019, 0.005)
    for i in range(4):
        for s in (-1, 1):
            a.caja(PAVON, (s * 0.0094, 0.012, -0.045 + i * 0.005), (0.0012, 0.013, 0.002), 0.0003)
    a.alza_muesca(-0.043, 0.0195, 0.0275, ancho=0.014, hueco=0.0048)
    a.punto_mira(0.058, 0.019, 0.0275, "hoja")
    a.pieza = "Cuerpo"
    a.perfil(NIQUEL, [(-0.052, -0.012), (-0.054, 0.004), (0.064, 0.004), (0.064, -0.005), (0.022, -0.006), (0.018, -0.0115)], 0.0185, 0.002)
    a.tubo(PAVON, (0, 0.011, 0.06), (0, 0.011, 0.0695), 0.0045, n=8)
    a.boca = (0, 0.011, 0.0695)
    cachas(a, -0.051, -0.018, -0.006, -0.066, 0.009, NIQUEL, 0.018, 0.003)
    cachas(a, -0.048, -0.021, -0.012, -0.06, 0.008, "baquelita", 0.0245, 0.005)
    a.tubo(LATON, (-0.0126, -0.036, -0.038), (0.0126, -0.036, -0.038), 0.005, n=10)
    a.guardamonte(-0.022, 0.02, y=-0.01, hondo=0.022, mat=NIQUEL)
    pistola_puntos(a, -0.038, -0.04, (0.01, 0.012, -0.04))
    a.modo = "cargador"


@arma("pistola", "madera_rojiza")
def pistola_culata_funda(a):
    """De cargador delantero: mango redondo de escoba, cañón fino y la funda de madera calada como culata."""
    a.perfil(ACERO, [(-0.062, -0.012), (-0.066, 0.02), (-0.05, 0.031), (0.055, 0.031), (0.072, 0.026), (0.072, -0.014), (0.0, -0.016)], 0.024, 0.004)
    for s in (-1, 1):
        a.caja(PAVON, (s * 0.012, 0.008, 0.0), (0.0015, 0.016, 0.06), 0.0005)
    a.canon(0.065, 0.20, y=0.019, r0=0.0115, r1=0.007)
    a.perfil(PAVON, [(0.026, -0.01), (0.07, -0.01), (0.07, -0.066), (0.026, -0.066)], 0.022, 0.003)
    a.perfil(a.madera, [(-0.024, -0.008), (-0.058, -0.008), (-0.064, -0.03), (-0.074, -0.075), (-0.086, -0.112), (-0.052, -0.118), (-0.044, -0.08), (-0.032, -0.03)], 0.031, 0.011)
    for i in range(5):
        a.caja("baquelita", (0, -0.034 - i * 0.014, -0.0505 - i * 0.0042), (0.0322, 0.0022, 0.012), 0.0005)
    a.pieza = "Cerrojo"
    a.caja(GRIS, (0, 0.024, -0.062), (0.026, 0.012, 0.016), 0.003)
    a.pieza = "Cuerpo"
    a.varilla(PAVON, [(0, 0.012, -0.064), (0, 0.022, -0.086), (0, 0.03, -0.088)], 0.0045)
    a.caja(ACERO, (0, -0.09, -0.088), (0.018, 0.034, 0.026), 0.003)
    a.perfil("madera_clara", [(-0.095, -0.066), (-0.095, -0.112), (-0.13, -0.122), (-0.4, -0.175), (-0.425, -0.17), (-0.435, -0.14), (-0.432, -0.06), (-0.41, -0.045), (-0.2, -0.052)], 0.044, 0.012)
    a.caja(PAVON, (0, -0.1, -0.434), (0.03, 0.06, 0.006), 0.002)
    a.guardamonte(-0.032, 0.03, y=-0.012, hondo=0.03)
    a.alza_muesca(0.045, 0.029, 0.0415, ancho=0.018, hueco=0.0068, hoja=0.02)
    a.punto_mira(0.188, 0.025, 0.0415, "hoja")
    pistola_puntos(a, -0.055, -0.056, (0.013, 0.024, -0.062))
    a.carga = (-0.01, 0.045, 0.045)
    a.modo = "fijo"
    a.agarre = "pistola"


@arma("pistola", "baquelita")
def pistola_senales(a):
    """De señales: un cañón enorme de latón abisagrado y miras de canal."""
    a.tubo(LATON, (0, 0.022, -0.012), (0, 0.022, 0.155), 0.0205, n=16, hueco=0.0155)
    a.tubo(LATON, (0, 0.022, 0.148), (0, 0.022, 0.168), 0.0235, n=16, hueco=0.0155)
    a.tubo(LATON, (0, 0.022, -0.012), (0, 0.022, 0.012), 0.0235, n=16)
    a.boca = (0, 0.022, 0.168)
    a.perfil(ACERO, [(-0.068, -0.012), (-0.06, 0.024), (-0.044, 0.036), (-0.006, 0.036), (-0.006, 0.0), (0.05, -0.004), (0.05, -0.014), (0.0, -0.018)], 0.028, 0.005)
    a.tubo(PAVON, (-0.017, -0.005, 0.046), (0.017, -0.005, 0.046), 0.007, n=10)
    a.varilla(PAVON, [(0, 0.012, -0.058), (0, 0.026, -0.08), (0, 0.036, -0.09)], 0.005)
    cachas(a, -0.07, -0.022, -0.004, -0.108, 0.026, "baquelita", 0.032, 0.008)
    a.caja(LATON, (0, -0.11, -0.072), (0.034, 0.007, 0.05), 0.002)
    a.guardamonte(-0.026, 0.034, y=-0.012, hondo=0.032, mat=LATON)
    a.alza_muesca(-0.03, 0.035, 0.0535, ancho=0.02, hueco=0.0075)
    a.punto_mira(0.155, 0.044, 0.0535, "perla")
    pistola_puntos(a, -0.058)
    a.carga = (0, 0.02, -0.01)


@arma("revolver", "madera_oscura")
def revolver_servicio(a):
    """Revólver de servicio: tambor acanalado, puente cerrado, varilla extractora y martillo de espuela."""
    a.perfil(ACERO, [(-0.062, -0.012), (-0.06, 0.018), (-0.05, 0.035), (0.034, 0.035), (0.04, 0.03), (0.04, 0.012), (0.034, 0.008), (0.034, 0.03),
                     (-0.026, 0.03), (-0.026, -0.0165), (0.034, -0.0165), (0.034, 0.006), (0.04, 0.004), (0.04, -0.018), (0.03, -0.023), (-0.03, -0.023)], 0.018, 0.0015)
    # Tambor más ancho que el armazón, con seis acanaladuras hundidas de verdad y sus topes detrás.
    import math as _m
    lados, r = 72, 0.0215
    def canal(i):
        t = (i * 360.0 / lados - 30) % 60 - 30
        return 0.0052 * max(0.0, 1 - (t / 13.0) ** 2)
    anillos = [(-0.0245, r - 0.0015, 0), (-0.023, r, 0), (-0.006, r, 0), (0.0, r, 0.75), (0.006, r, 1), (0.0305, r, 1), (0.0325, r - 0.0015, 0.9)]
    verts = [(_m.cos(i * 2 * _m.pi / lados) * (rr - k * canal(i)), 0.0068 + _m.sin(i * 2 * _m.pi / lados) * (rr - k * canal(i)), z) for z, rr, k in anillos for i in range(lados)]
    m = len(anillos)
    a.solido(GRIS, verts, [[k * lados + i, k * lados + (i + 1) % lados, (k + 1) * lados + (i + 1) % lados, (k + 1) * lados + i] for k in range(m - 1) for i in range(lados)] + [list(range(lados)), list(range((m - 1) * lados, m * lados))])
    for i in range(6):
        t = _m.radians(i * 60)
        a.tubo("hueco", (_m.cos(t) * (r - 0.0016), 0.0068 + _m.sin(t) * (r - 0.0016), -0.016), (_m.cos(t) * (r + 0.0002), 0.0068 + _m.sin(t) * (r + 0.0002), -0.016), 0.0022, n=8)
    a.canon(0.034, 0.166, y=0.0225, r0=0.0102, r1=0.0085)
    a.perfil(ACERO, [(0.036, 0.024), (0.036, 0.035), (0.16, 0.034), (0.166, 0.028), (0.166, 0.024)], 0.007, 0.001)
    a.tubo(GRIS, (0.0, 0.004, 0.036), (0.0, 0.004, 0.128), 0.0052, n=8)
    a.caja(ACERO, (0, 0.012, 0.118), (0.009, 0.018, 0.01), 0.002)
    a.perfil(PAVON, [(-0.056, 0.012), (-0.066, 0.026), (-0.082, 0.034), (-0.08, 0.026), (-0.068, 0.012)], 0.009, 0.0015)
    a.perfil(a.madera, [(-0.028, -0.014), (-0.062, -0.002), (-0.072, -0.02), (-0.075, -0.05), (-0.093, -0.1), (-0.09, -0.112), (-0.055, -0.113), (-0.05, -0.085), (-0.038, -0.045)], 0.031, 0.009)
    a.tubo(LATON, (-0.0162, -0.05, -0.056), (0.0162, -0.05, -0.056), 0.004, n=8)
    a.varilla(PAVON, [(-0.008, -0.112, -0.074), (-0.008, -0.12, -0.074), (0.008, -0.12, -0.074), (0.008, -0.112, -0.074)], 0.0019)
    a.guardamonte(-0.03, 0.036, y=-0.014, hondo=0.034, mat=ACERO)
    a.alza_muesca(-0.044, 0.034, 0.0435, ancho=0.016, hueco=0.0056)
    a.punto_mira(0.155, 0.0335, 0.0435, "hoja")
    pistola_puntos(a, -0.06, -0.058)
    a.carga = (-0.026, 0.004, 0.0)


# ==== escopetas ==================================================================================================
@arma("escopeta")
def escopeta_corredera(a):
    """De corredera: guardamanos acanalado que va y viene por el tubo depósito."""
    culata(a, -0.452, -0.045, alto=0.012, bajo=-0.038, estilo="semi", punta=-0.13)
    a.perfil(PAVON, [(-0.085, -0.02), (-0.075, 0.026), (-0.055, 0.036), (0.12, 0.036), (0.13, 0.03), (0.13, -0.032), (0.01, -0.044), (-0.055, -0.044)], 0.036, 0.007)
    a.caja(GRIS, (0.0175, 0.014, 0.045), (0.003, 0.018, 0.07), 0.001)
    a.canon(0.12, 0.66, y=0.02, r0=0.0125, r1=0.0115, n=12)
    a.tubo(ACERO, (0, -0.013, 0.12), (0, -0.013, 0.58), 0.0115, n=12)
    a.tubo(PAVON, (0, -0.013, 0.575), (0, -0.013, 0.6), 0.0135, n=12)
    a.caja(PAVON, (0, 0.004, 0.585), (0.012, 0.03, 0.014), 0.003)
    a.pieza = "Cerrojo"
    a.torno(a.madera, -0.013, [(0.2, 0.019), (0.206, 0.0225), (0.36, 0.0225), (0.366, 0.019)], 14)
    for i in range(9):
        a.tubo("madera_oscura", (0, -0.013, 0.217 + i * 0.0165), (0, -0.013, 0.2235 + i * 0.0165), 0.0238, n=14)
    a.pieza = "Cuerpo"
    a.guardamonte(-0.055, 0.024, y=-0.04)
    a.alza_muesca(0.1, 0.035, 0.0455, ancho=0.016, hueco=0.0075)
    a.punto_mira(0.648, 0.031, 0.0455, "perla")
    a.modo, a.pivote, a.manilla = "corredera", (0, -0.013, 0.28), (0.02, 0.014, 0.04)
    a.izq, a.carga, a.vaina = (0, -0.036, 0.28), (0, -0.05, 0.06), (0.022, 0.016, 0.05)


@arma("escopeta", "madera_rojiza")
def escopeta_joroba(a):
    """Semiautomática de joroba: el cajón cae a plomo por detrás y su lomo sirve de plano de mira."""
    culata(a, -0.462, -0.06, alto=0.004, bajo=-0.04, estilo="semi", punta=-0.13)
    a.perfil(NIQUEL, [(-0.09, -0.02), (-0.088, 0.04), (-0.074, 0.048), (0.055, 0.048), (0.14, 0.034), (0.15, 0.026), (0.15, -0.026), (0.0, -0.044), (-0.062, -0.044)], 0.038, 0.007)
    for s in (-1, 1):
        a.tubo(LATON, (s * 0.018, 0.0, -0.02), (s * 0.0202, 0.0, -0.02), 0.013, n=12)
    a.canon(0.14, 0.80, y=0.022, r0=0.0125, r1=0.011, n=12)
    a.perfil(a.madera, [(0.145, -0.03), (0.145, 0.024), (0.37, 0.022), (0.392, 0.004), (0.385, -0.026), (0.3, -0.034)], 0.044, 0.012)
    a.tubo(PAVON, (0, -0.006, 0.385), (0, -0.006, 0.405), 0.012, 0.008, n=12)
    a.pieza = "Cerrojo"
    a.varilla(PAVON, [(0.014, 0.018, 0.06), (0.038, 0.018, 0.062)], 0.0048)
    a.bola(PAVON, (0.038, 0.018, 0.062), 0.007)
    a.pieza = "Cuerpo"
    a.caja("hueco", (0.0186, 0.018, 0.06), (0.002, 0.018, 0.07), 0.0005)
    a.guardamonte(-0.06, 0.018, y=-0.04)
    a.alza_muesca(-0.07, 0.046, 0.0565, ancho=0.018, hueco=0.0075)
    a.punto_mira(0.786, 0.0325, 0.0565, "perla")
    a.pivote, a.manilla = (0, 0.018, 0.06), (0.038, 0.018, 0.062)
    a.izq, a.carga, a.vaina = (0, -0.036, 0.25), (0, -0.05, 0.05), (0.022, 0.02, 0.06)


@arma("escopeta", "madera_oscura")
def escopeta_palanca(a):
    """De palanca: cajón grande y redondeado, depósito tubular y palanca de aro amplio."""
    culata(a, -0.432, -0.05, punta=-0.12, ancho=0.04)
    a.perfil(GRIS, [(-0.09, -0.012), (-0.08, 0.02), (-0.05, 0.036), (0.1, 0.037), (0.12, 0.03), (0.12, -0.03), (0.07, -0.046), (-0.05, -0.044), (-0.08, -0.034)], 0.038, 0.008)
    a.canon(0.11, 0.62, y=0.021, r0=0.013, r1=0.0115, n=12)
    a.tubo(PAVON, (0, -0.009, 0.11), (0, -0.009, 0.56), 0.0105, n=12)
    a.perfil(a.madera, [(0.115, -0.03), (0.115, 0.022), (0.3, 0.02), (0.312, 0.008), (0.306, -0.024)], 0.042, 0.01)
    a.abrazadera(0.306, -0.002, 0.029, 0.0225, 0.014)
    a.abrazadera(0.545, 0.007, 0.028, 0.0145, 0.014)
    a.varilla(PAVON, [(0, 0.024, -0.07), (0, 0.034, -0.088), (0, 0.036, -0.1)], 0.005)
    aro_palanca(a, 0.055, 0.052, -0.15)
    a.varilla(GRIS, [(0, -0.036, 0.0), (0, -0.054, 0.002), (0, -0.066, 0.008)], 0.0028)
    a.alza_muesca(0.15, 0.032, 0.05, ancho=0.02, hoja=0.025)
    a.punto_mira(0.606, 0.0315, 0.05, "perla")
    a.izq, a.carga, a.vaina = (0, -0.033, 0.21), (0.024, -0.008, 0.04), (0.006, 0.04, 0.02)


def aro_palanca(a, z, hondo, atras, mat=ACERO):
    a.pieza = "Cerrojo"
    a.varilla(mat, [(0, -0.034, z), (0, -0.05, z + 0.002), (0, -0.076, z - 0.018), (0, -0.078, z - 0.07), (0, -0.056, z - 0.082), (0, -0.062, z - 0.1),
                    (0, -0.052 - hondo, atras + 0.035), (0, -0.05 - hondo, atras), (0, -0.058, atras - 0.004), (0, -0.05, atras + 0.03), (0, -0.05, z - 0.085)], 0.0042)
    a.pieza = "Cuerpo"
    a.modo, a.pivote, a.manilla = "palanca", (0, -0.034, z), (0, -0.074, z - 0.13)
    a.der = (0.006, -0.058, -0.095)


@arma("fusil", "madera_rojiza")
def carabina_tigre(a):
    """Carabina de palanca corta: cajón de latón, cañón ochavado y aro de palanca pequeño."""
    culata(a, -0.416, -0.04, punta=-0.118, ancho=0.037)
    a.perfil(LATON, [(-0.07, -0.02), (-0.062, 0.022), (-0.04, 0.032), (0.09, 0.032), (0.105, 0.026), (0.105, -0.026), (0.06, -0.036), (-0.06, -0.036)], 0.032, 0.005)
    a.caja(PAVON, (0.0157, 0.004, 0.045), (0.003, 0.014, 0.034), 0.001)
    a.canon(0.095, 0.56, y=0.018, r0=0.0125, r1=0.0115, n=8)
    a.tubo(PAVON, (0, -0.009, 0.1), (0, -0.009, 0.52), 0.0088, n=10)
    a.perfil(a.madera, [(0.1, -0.026), (0.1, 0.018), (0.29, 0.016), (0.29, -0.022)], 0.036, 0.009)
    a.abrazadera(0.292, -0.002, 0.0265, 0.0195, 0.012, LATON)
    a.abrazadera(0.5, 0.006, 0.026, 0.0135, 0.01)
    a.varilla(PAVON, [(0, 0.02, -0.055), (0, 0.03, -0.074), (0, 0.032, -0.085)], 0.0045)
    aro_palanca(a, 0.045, 0.032, -0.125)
    a.varilla(GRIS, [(0, -0.03, -0.01), (0, -0.046, -0.008), (0, -0.056, -0.003)], 0.0026)
    a.tubo(PAVON, (-0.0165, -0.028, -0.03), (-0.0195, -0.028, -0.03), 0.014, n=12, hueco=0.0108)
    a.alza_muesca(0.14, 0.028, 0.046, ancho=0.018, hoja=0.022)
    a.punto_mira(0.545, 0.0285, 0.046, "hoja", LATON)
    a.izq, a.carga, a.vaina = (0, -0.03, 0.2), (0.02, -0.004, 0.045), (0.006, 0.034, 0.02)


def basculante(a, mat, alto, doble):
    a.guardamonte(-0.06, 0.022, y=-0.034, gatillos=2 if doble else 1)
    a.caja(PAVON, (0, alto + 0.002, -0.052), (0.008, 0.007, 0.03), 0.002)


@arma("escopeta2", "madera_rojiza")
def escopeta_dos_canones(a):
    """Paralela de caza: dos cañones, dos martillos, dos gatillos y pletinas grabadas."""
    culata(a, -0.462, -0.03, alto=0.012, bajo=-0.036, punta=-0.13)
    a.perfil(NIQUEL, [(-0.075, -0.012), (-0.06, 0.018), (-0.045, 0.03), (0.055, 0.03), (0.055, 0.012), (0.072, 0.0), (0.072, -0.03), (0.02, -0.038), (-0.06, -0.038)], 0.042, 0.006)
    for s in (-1, 1):
        a.perfil(GRIS, [(-0.1, -0.018), (-0.085, 0.002), (0.02, 0.008), (0.045, -0.006), (0.02, -0.02), (-0.08, -0.028)], 0.004, 0.001, s * 0.0215)
        a.varilla(PAVON, [(s * 0.02, 0.004, -0.04), (s * 0.023, 0.026, -0.05), (s * 0.02, 0.034, -0.066)], 0.0045)
    a.pieza = "Canones"
    for s in (-1, 1):
        a.tubo(PAVON, (s * 0.0125, 0.02, 0.05), (s * 0.0115, 0.02, 0.70), 0.0142, 0.0115, 12)
        a.tubo("hueco", (s * 0.0115, 0.02, 0.699), (s * 0.0115, 0.02, 0.7006), 0.0088, n=10)
    a.caja(PAVON, (0, 0.0285, 0.375), (0.0085, 0.008, 0.65), 0.001)
    a.caja(PAVON, (0, 0.008, 0.375), (0.01, 0.01, 0.62), 0.001)
    a.perfil(a.madera, [(0.062, -0.028), (0.06, 0.01), (0.3, 0.012), (0.315, 0.002), (0.29, -0.016), (0.15, -0.03)], 0.046, 0.011)
    a.punto_mira(0.688, 0.031, 0.041, "perla")
    a.pieza = "Cuerpo"
    basculante(a, NIQUEL, 0.028, True)
    a.alza_muesca(0.045, 0.029, 0.041, ancho=0.018, hueco=0.008)
    a.boca, a.izq, a.carga, a.vaina = (0, 0.02, 0.70), (0, -0.03, 0.19), (0, 0.045, 0.03), (0, 0.04, 0.03)


@arma("escopeta2", "madera_clara")
def escopeta_superpuesta(a):
    """Superpuesta: cañones uno sobre otro con solista ventilada, sin martillos y pistolete."""
    culata(a, -0.452, -0.035, alto=0.012, bajo=-0.044, estilo="semi", punta=-0.125)
    a.perfil(ACERO, [(-0.08, -0.02), (-0.066, 0.026), (-0.045, 0.043), (0.07, 0.043), (0.076, 0.036), (0.076, -0.04), (0.06, -0.047), (-0.06, -0.047)], 0.038, 0.007)
    for s in (-1, 1):
        a.caja(LATON, (s * 0.019, 0.0, 0.01), (0.0016, 0.03, 0.07), 0.0005)
    for y in (0.026, -0.006):
        a.tubo(PAVON, (0, y, 0.07), (0, y, 0.72), 0.0148, 0.0125, 12)
        a.tubo("hueco", (0, y, 0.719), (0, y, 0.7206), 0.009, n=10)
    a.caja(PAVON, (0, 0.0465, 0.396), (0.008, 0.0028, 0.648), 0.0005)
    for i in range(10):
        a.caja(PAVON, (0, 0.041, 0.09 + i * 0.0688), (0.006, 0.01, 0.014), 0.0005)
    a.perfil(a.madera, [(0.076, -0.044), (0.076, 0.006), (0.29, 0.004), (0.315, -0.01), (0.29, -0.034), (0.2, -0.042)], 0.044, 0.012)
    basculante(a, ACERO, 0.041, False)
    a.alza_muesca(0.05, 0.042, 0.0555, ancho=0.014, hueco=0.007)
    a.punto_mira(0.708, 0.0465, 0.0555, "perla")
    a.boca, a.izq, a.carga, a.vaina = (0, 0.026, 0.72), (0, -0.044, 0.2), (0, 0.055, 0.04), (0, 0.05, 0.03)


@arma("escopeta2", "madera_oscura")
def escopeta_recortada(a):
    """Recortada: cañones serrados y culata cortada en pistolete vendado con cuero."""
    a.perfil(a.madera, [(-0.03, -0.034), (-0.03, 0.014), (-0.075, 0.01), (-0.1, -0.008), (-0.118, -0.05), (-0.14, -0.1), (-0.138, -0.116), (-0.098, -0.122), (-0.084, -0.08), (-0.066, -0.05)], 0.036, 0.01)
    for y, z0, z1 in ((-0.058, -0.123, -0.0695), (-0.0715, -0.129, -0.078), (-0.085, -0.135, -0.0845)):
        a.perfil(CUERO, [(z0 - 0.005, y - 0.007), (z0, y + 0.007), (z1, y + 0.007), (z1 - 0.005, y - 0.007)], 0.0395, 0.004)
    a.perfil(ACERO, [(-0.075, -0.012), (-0.06, 0.02), (-0.045, 0.032), (0.05, 0.032), (0.05, 0.012), (0.068, 0.01), (0.068, -0.03), (-0.055, -0.038)], 0.044, 0.004)
    for s in (-1, 1):
        a.varilla(PAVON, [(s * 0.019, 0.008, -0.045), (s * 0.021, 0.028, -0.056), (s * 0.019, 0.034, -0.072)], 0.0045)
        a.tubo(ACERO, (s * 0.0128, 0.02, 0.045), (s * 0.0126, 0.02, 0.33), 0.0146, 0.0135, 12, )
        a.tubo("hueco", (s * 0.0126, 0.02, 0.329), (s * 0.0126, 0.02, 0.3306), 0.0098, n=10)
    a.caja(ACERO, (0, 0.029, 0.188), (0.0085, 0.008, 0.28), 0.001)
    a.perfil(a.madera, [(0.06, -0.028), (0.06, 0.012), (0.235, 0.012), (0.25, 0.002), (0.235, -0.024)], 0.048, 0.011)
    a.caja("cuerda", (0, -0.006, 0.2), (0.0505, 0.044, 0.026), 0.012)
    basculante(a, ACERO, 0.03, True)
    a.alza_muesca(0.035, 0.031, 0.0425, ancho=0.018, hueco=0.0085)
    a.punto_mira(0.318, 0.032, 0.0425, "perla")
    a.boca, a.izq, a.carga, a.vaina = (0, 0.02, 0.33), (0, -0.03, 0.15), (0, 0.045, 0.03), (0, 0.04, 0.03)
    a.der, a.agarre = (0.006, -0.06, -0.1), "pistolete"


@arma("escopeta2", "madera_clara")
def escopeta_un_canon(a):
    """De un cañón, de pastor: larguísima y fina, martillo lateral y remiendo de latón."""
    culata(a, -0.432, -0.035, alto=0.01, bajo=-0.032, punta=-0.108, ancho=0.034)
    a.perfil(GRIS, [(-0.07, -0.012), (-0.056, 0.02), (-0.04, 0.03), (0.05, 0.031), (0.062, 0.02), (0.062, -0.028), (-0.055, -0.034)], 0.03, 0.005)
    a.canon(0.05, 0.86, y=0.018, r0=0.0142, r1=0.0098, n=12)
    a.perfil(a.madera, [(0.06, -0.024), (0.06, 0.012), (0.24, 0.012), (0.256, 0.002), (0.235, -0.014)], 0.034, 0.009)
    a.varilla(PAVON, [(0.014, 0.004, -0.035), (0.021, 0.022, -0.045), (0.018, 0.03, -0.06)], 0.0042)
    a.caja(LATON, (0, -0.025, -0.105), (0.0365, 0.034, 0.03), 0.008, (-10, 0, 0))
    a.caja(LATON, (0, 0.0, 0.17), (0.0365, 0.034, 0.014), 0.008)
    a.guardamonte(-0.058, 0.02, y=-0.03)
    a.alza_muesca(0.04, 0.03, 0.042, ancho=0.014, hueco=0.0075)
    a.punto_mira(0.848, 0.0275, 0.042, "perla")
    a.izq, a.carga, a.vaina = (0, -0.028, 0.18), (0, 0.045, 0.03), (0, 0.04, 0.03)


# ==== apoyo ======================================================================================================
@arma("apoyo")
def arma_apoyo_bipode(a):
    """Ametrallador de cargador superior: las miras van desplazadas a la izquierda para ver junto al cargador."""
    culata(a, -0.532, -0.07, alto=0.022, bajo=-0.03, talon=0.012, punta=-0.13, ancho=0.042)
    a.perfil(ACERO, [(-0.12, -0.028), (-0.115, 0.034), (-0.095, 0.042), (0.14, 0.042), (0.15, 0.03), (0.15, -0.012), (0.03, -0.03)], 0.042, 0.006)
    a.canon(0.14, 0.72, y=0.024, r0=0.0165, r1=0.011, n=12)
    for i in range(11):
        a.tubo(PAVON, (0, 0.024, 0.165 + i * 0.0165), (0, 0.024, 0.172 + i * 0.0165), 0.0215, n=14)
    a.tubo(PAVON, (0, 0.024, 0.715), (0, 0.024, 0.775), 0.0125, 0.0205, n=12, hueco=0.009)
    a.boca = (0, 0.024, 0.775)
    a.tubo(ACERO, (0, -0.004, 0.14), (0, -0.004, 0.57), 0.0095, n=10)
    a.caja(ACERO, (0, 0.01, 0.55), (0.02, 0.045, 0.02), 0.004)
    cargador_curvo(a, 0.026, 0.036, 0.046, 0.155, 26, True, 0.026)
    a.pivote_carga = (0, 0.05, 0.0)
    a.modo, a.carga, a.salida = "cargador", (-0.004, 0.15, 0.05), (0, 0.15, 0)
    a.caja(PAVON, (0, 0.044, 0.026), (0.034, 0.012, 0.07), 0.002)
    pistolete(a, -0.05, -0.022, largo=0.1)
    a.asa(0.152, 0.262, 0.03, 0.02, 0.0, 0.06)
    manilla_lateral(a, 0.012, 0.09, 0.02)
    a.guardamonte(-0.034, 0.036, y=-0.024)
    for z, b in ((-0.085, 0.036), (0.64, 0.026)):
        a.varilla(ACERO, [(-0.004, b, z), (-0.036, b + 0.01, z), (-0.036, b + 0.018, z)], 0.0045, mira=True)
    a.punto_mira(0.64, 0.043, 0.064, "orejas", x=-0.036)
    a.alza_dioptrio(-0.085, 0.045, 0.064, r=0.006, x=-0.036)
    a.pieza = "Bipode"
    a.bipode(0.6, 0.024, 0.32, 0.135, 0.03)
    a.pieza = "Cuerpo"
    a.izq = (0, -0.022, 0.19)


@arma("apoyo", "madera_oscura")
def ametralladora_plato(a):
    """De plato: cargador redondo tumbado encima, camisa larga y miras altas que pasan por encima del plato."""
    culata(a, -0.492, -0.07, alto=0.014, bajo=-0.034, estilo="semi", punta=-0.14, ancho=0.044)
    a.perfil(ACERO, [(-0.13, -0.03), (-0.125, 0.018), (-0.11, 0.026), (0.16, 0.026), (0.165, 0.018), (0.165, -0.026), (0.02, -0.034)], 0.044, 0.006)
    a.camisa(0.155, 0.6, 0.002, 0.0225, 11, 14, lados=(0, 60, 120, 180), agujero=0.013)
    a.canon(0.59, 0.66, y=0.002, r0=0.012, r1=0.011)
    a.tubo(PAVON, (0, 0.002, 0.645), (0, 0.002, 0.70), 0.013, 0.023, n=14, hueco=0.0085)
    a.boca = (0, 0.002, 0.7)
    a.tubo(ACERO, (0, -0.026, 0.16), (0, -0.026, 0.5), 0.0095, n=10)
    a.caja(ACERO, (0, -0.014, 0.49), (0.022, 0.034, 0.02), 0.004)
    a.pieza = "Cargador"
    a.tubo(PAVON, (0, 0.028, 0.045), (0, 0.044, 0.045), 0.128, n=24)
    a.tubo(ACERO, (0, 0.043, 0.045), (0, 0.051, 0.045), 0.116, 0.1, n=24)
    a.tubo(GRIS, (0, 0.05, 0.045), (0, 0.055, 0.045), 0.03, n=14)
    a.pieza = "Cuerpo"
    a.pivote_carga = (0, 0.03, 0.045)
    a.modo, a.carga, a.salida = "cargador", (-0.1, 0.05, 0.045), (-0.03, 0.15, 0)
    a.tubo(PAVON, (0, 0.022, 0.045), (0, 0.03, 0.045), 0.05, n=16)
    manilla_lateral(a, 0.0, 0.08, 0.02)
    a.guardamonte(-0.05, 0.026, y=-0.028)
    a.caja(ACERO, (0, 0.042, -0.106), (0.016, 0.04, 0.02), 0.003, mira=True)
    a.alza_muesca(-0.106, 0.06, 0.078, ancho=0.024, hueco=0.009)
    a.varilla(ACERO, [(0, 0.02, 0.57), (0, 0.056, 0.578)], 0.005, mira=True)
    a.punto_mira(0.578, 0.054, 0.078, "tunel")
    a.bipode(0.53, 0.002, 0.27, 0.15, -0.045)
    a.der, a.izq = (0.008, -0.056, -0.1), (0, -0.04, 0.24)


@arma("apoyo", "baquelita")
def ametralladora_cinta_ligera(a):
    """De cinta: camisa con ranuras largas, tapa de alimentación, cinta de latón y caja colgada a la izquierda."""
    a.perfil("baquelita", [(-0.472, 0.004), (-0.4, 0.008), (-0.2, 0.012), (-0.15, 0.022), (-0.15, -0.024), (-0.2, -0.034), (-0.472, -0.12)], 0.042, 0.009)
    a.cantonera(-0.472, -0.12, 0.004)
    a.perfil(ACERO, [(-0.16, -0.028), (-0.155, 0.036), (0.13, 0.036), (0.14, 0.028), (0.14, -0.028)], 0.05, 0.005)
    a.perfil(PAVON, [(-0.03, 0.034), (-0.02, 0.05), (0.1, 0.05), (0.115, 0.034)], 0.056, 0.005)
    a.camisa(0.13, 0.62, 0.012, 0.024, 12, 14, lados=(0, 45, 135, 180), agujero=0.014)
    a.canon(0.6, 0.72, y=0.012, r0=0.0125, r1=0.0115)
    a.tubo(PAVON, (0, 0.012, 0.69), (0, 0.012, 0.76), 0.0165, 0.021, n=12, hueco=0.01)
    a.boca = (0, 0.012, 0.76)
    pistolete(a, -0.05, -0.022, "baquelita", largo=0.1)
    a.guardamonte(-0.034, 0.034, y=-0.022)
    a.pieza = "Cargador"
    a.caja("pintura_caja", (-0.078, -0.082, 0.04), (0.082, 0.1, 0.1), 0.004)
    a.caja(PAVON, (-0.078, -0.03, 0.04), (0.086, 0.008, 0.104), 0.002)
    for i in range(6):
        a.tubo(LATON, (-0.032 - i * 0.0095, 0.026 - max(0, i - 1) * 0.0125, 0.005), (-0.032 - i * 0.0095, 0.026 - max(0, i - 1) * 0.0125, 0.062), 0.0052, n=8)
        a.tubo(GRIS, (-0.032 - i * 0.0095, 0.026 - max(0, i - 1) * 0.0125, 0.062), (-0.032 - i * 0.0095, 0.026 - max(0, i - 1) * 0.0125, 0.078), 0.0035, 0.001, n=8)
    a.caja(PAVON, (-0.036, -0.02, 0.04), (0.03, 0.02, 0.05), 0.002)
    a.pieza = "Cuerpo"
    a.pivote_carga = (-0.03, 0.0, 0.04)
    a.modo, a.carga, a.salida = "cargador", (-0.12, -0.05, 0.04), (-0.15, -0.05, 0)
    manilla_lateral(a, 0.004, 0.04, 0.024, 0.03)
    a.asa(0.16, 0.29, 0.02, 0.01, 0.018, 0.045)
    a.alza_muesca(-0.1, 0.035, 0.066, ancho=0.026, hueco=0.009, hoja=0.04)
    a.punto_mira(0.6, 0.034, 0.066, "orejas")
    a.bipode(0.5, 0.012, 0.28, 0.15, -0.05)
    a.izq = (0, -0.018, 0.21)


@arma("apoyo", "madera_rojiza")
def fusil_ametrallador(a):
    """Ametrallador ligero con cuerpo de fusil: cargador inferior, tubo de gases y guardamanos grueso."""
    culata(a, -0.492, -0.05, alto=0.016, bajo=-0.04, estilo="semi", punta=-0.13, ancho=0.044)
    a.perfil(PAVON, [(-0.1, -0.02), (-0.09, 0.034), (-0.075, 0.041), (0.15, 0.041), (0.16, 0.03), (0.16, -0.034), (-0.06, -0.044)], 0.042, 0.006)
    a.canon(0.15, 0.74, y=0.022, r0=0.0135, r1=0.0105, n=12)
    a.tubo(PAVON, (0, 0.022, 0.72), (0, 0.022, 0.79), 0.0155, n=12, hueco=0.0095)
    a.boca = (0, 0.022, 0.79)
    a.tubo(ACERO, (0, -0.008, 0.15), (0, -0.008, 0.6), 0.0105, n=12)
    a.caja(ACERO, (0, 0.008, 0.59), (0.024, 0.05, 0.024), 0.005)
    a.perfil(a.madera, [(0.155, -0.036), (0.155, 0.02), (0.36, 0.018), (0.375, 0.004), (0.365, -0.03)], 0.05, 0.012)
    for i in range(4):
        a.caja("madera_oscura", (0, -0.008, 0.2 + i * 0.04), (0.0512, 0.006, 0.026), 0.001)
    a.cargador(ACERO, [(0.04, -0.036), (0.112, -0.034), (0.112, -0.165), (0.04, -0.165)], 0.028)
    for s in (-1, 1):
        a.pieza = "Cargador"
        a.caja(PAVON, (s * 0.014, -0.105, 0.076), (0.002, 0.09, 0.012), 0.0005)
    a.pieza = "Cuerpo"
    a.pivote_carga = (0, -0.04, 0.076)
    manilla_lateral(a, 0.02, 0.07, 0.02, lado=-1)
    a.guardamonte(-0.055, 0.03, y=-0.038)
    a.alza_dioptrio(-0.07, 0.039, 0.062, r=0.006)
    a.punto_mira(0.7, 0.032, 0.062, "orejas")
    a.bipode(0.66, 0.022, 0.29, 0.16, 0.0)
    a.izq = (0, -0.04, 0.23)


@arma("apoyo", "madera_clara")
def arma_apoyo_lateral(a):
    """De cargador lateral: cajón estrecho, culata de esqueleto con almohadilla y cañón de aletas anchas."""
    a.perfil(GRIS, [(-0.13, -0.022), (-0.125, 0.034), (0.15, 0.036), (0.16, 0.026), (0.16, -0.018)], 0.038, 0.006)
    a.varilla(ACERO, [(0, 0.018, -0.12), (0, 0.014, -0.3), (0, 0.01, -0.5)], 0.0092, n=8)
    a.varilla(ACERO, [(0, -0.014, -0.12), (0, -0.05, -0.3), (0, -0.09, -0.5)], 0.0082, n=8)
    a.perfil(PAVON, [(-0.515, -0.108), (-0.515, 0.024), (-0.496, 0.024), (-0.496, -0.108)], 0.044, 0.005)
    a.perfil(a.madera, [(-0.42, -0.084), (-0.42, 0.024), (-0.34, 0.026), (-0.32, 0.01), (-0.32, -0.05), (-0.34, -0.068)], 0.036, 0.01)
    a.tubo(GRIS, (0, 0.012, 0.15), (0, 0.012, 0.75), 0.0165, 0.013, n=12)
    for i in range(7):
        a.tubo(PAVON, (0, 0.012, 0.18 + i * 0.03), (0, 0.012, 0.195 + i * 0.03), 0.027, n=14)
    a.canon(0.74, 0.80, y=0.012, r0=0.0125, r1=0.0115)
    a.tubo(PAVON, (0, 0.012, 0.785), (0, 0.012, 0.85), 0.013, 0.0215, n=14, hueco=0.009)
    a.boca = (0, 0.012, 0.85)
    pistolete(a, -0.045, -0.016, largo=0.1)
    a.caja(ACERO, (-0.024, 0.012, 0.075), (0.03, 0.038, 0.084), 0.003)
    a.pieza = "Cargador"
    a.solido(PAVON, [(-0.03, -0.002, 0.045), (-0.03, 0.026, 0.045), (-0.03, 0.026, 0.105), (-0.03, -0.002, 0.105),
                     (-0.12, -0.002, 0.03), (-0.12, 0.026, 0.03), (-0.12, 0.026, 0.092), (-0.12, -0.002, 0.092),
                     (-0.2, -0.002, 0.0), (-0.2, 0.026, 0.0), (-0.2, 0.026, 0.066), (-0.2, -0.002, 0.066)],
             [[0, 1, 2, 3], [8, 9, 10, 11]] + [[k + i, k + (i + 1) % 4, k + 4 + (i + 1) % 4, k + 4 + i] for k in (0, 4) for i in range(4)])
    a.pieza = "Cuerpo"
    a.pivote_carga = (-0.035, 0.012, 0.075)
    a.modo, a.carga, a.salida = "cargador", (-0.16, 0.0, 0.05), (-0.15, 0, 0)
    manilla_lateral(a, 0.014, 0.05, 0.018, 0.028)
    a.guardamonte(-0.03, 0.038, y=-0.018)
    a.perfil(a.madera, [(0.155, -0.03), (0.155, -0.008), (0.3, -0.01), (0.31, -0.03), (0.29, -0.046), (0.17, -0.046)], 0.036, 0.009)
    a.alza_muesca(-0.075, 0.034, 0.058, ancho=0.024, hoja=0.04)
    a.punto_mira(0.72, 0.024, 0.058, "tunel")
    a.bipode(0.66, 0.012, 0.3, 0.14, -0.05)
    a.izq = (0, -0.044, 0.22)


@arma("apoyo", "baquelita")
def lanzallamas(a):
    """Lanzallamas portátil de una pieza: lanza con dos botellas bajo el tubo y el mechero en la boca."""
    a.tubo(GRIS, (0, 0.02, -0.12), (0, 0.02, 0.62), 0.0135, n=12)
    a.tubo(PAVON, (0, 0.02, 0.6), (0, 0.02, 0.74), 0.0195, n=12)
    a.tubo(PAVON, (0, 0.02, 0.735), (0, 0.02, 0.8), 0.0165, 0.026, n=14, hueco=0.015)
    a.boca = (0, 0.02, 0.8)
    a.varilla(LATON, [(0, 0.012, 0.29), (0, -0.018, 0.33), (0, -0.018, 0.74), (0, -0.004, 0.785)], 0.0042)
    for s in (-1, 1):
        a.torno("granada_oliva", -0.062, [(-0.44, 0.018), (-0.425, 0.034), (-0.4, 0.041), (-0.16, 0.041), (-0.135, 0.034), (-0.12, 0.016)], 14, s * 0.041)
        a.varilla(LATON, [(s * 0.041, -0.062, -0.125), (s * 0.038, -0.05, -0.095), (s * 0.016, -0.012, -0.07), (0, 0.012, -0.06)], 0.006)
    for z in (-0.37, -0.2):
        a.perfil(CUERO, [(z - 0.011, -0.106), (z - 0.011, -0.018), (z + 0.011, -0.018), (z + 0.011, -0.106)], 0.17, 0.02)
    a.varilla(ACERO, [(0, 0.02, -0.11), (0, 0.014, -0.16), (0, -0.016, -0.2), (0, -0.016, -0.4)], 0.009, n=8)
    a.caja(LATON, (0, 0.02, -0.055), (0.036, 0.04, 0.05), 0.006)
    a.tubo(LATON, (0, 0.036, -0.055), (0, 0.05, -0.055), 0.009, n=10)
    pistolete(a, -0.045, 0.004, "baquelita", largo=0.11)
    a.guardamonte(-0.03, 0.036, y=0.008)
    a.perfil("baquelita", [(0.19, 0.01), (0.25, 0.01), (0.236, -0.03), (0.236, -0.1), (0.204, -0.1), (0.204, -0.03)], 0.032, 0.008)
    a.tubo(PAVON, (0, 0.02, 0.18), (0, 0.02, 0.26), 0.0185, n=12)
    a.alza_muesca(0.05, 0.032, 0.056, ancho=0.022)
    a.punto_mira(0.7, 0.0385, 0.056, "hoja")
    a.izq = (0, -0.05, 0.22)
    a.carga = (0.03, -0.04, -0.12)


# ==== armas fijas ================================================================================================
@arma("fija")
def ametralladora_pesada(a):
    """Pesada refrigerada por agua, sobre trípode, con cinta continua desde su caja."""
    y = 0.49
    a.pieza = "Ametralladora"
    a.perfil(ACERO, [(-0.345, y - 0.058), (-0.345, y + 0.05), (0.02, y + 0.05), (0.02, y - 0.05), (-0.3, y - 0.058)], 0.084, 0.006)
    a.caja(PAVON, (0, y + 0.05, -0.12), (0.09, 0.014, 0.2), 0.004)
    a.torno(GRIS, y, [(0.01, 0.045), (0.02, 0.051), (0.05, 0.051), (0.055, 0.046), (0.55, 0.046), (0.555, 0.051), (0.6, 0.051), (0.61, 0.043)], 18)
    for i in range(6):
        a.tubo(ACERO, (0, y, 0.11 + i * 0.075), (0, y, 0.122 + i * 0.075), 0.0485, n=18)
    a.tubo(ACERO, (0, y, 0.6), (0, y, 0.69), 0.017, n=12)
    a.tubo(PAVON, (0, y, 0.655), (0, y, 0.74), 0.0215, 0.03, n=14, hueco=0.013)
    a.boca = (0, y, 0.74)
    a.tubo(LATON, (0, y + 0.04, 0.12), (0, y + 0.062, 0.12), 0.011, n=10)
    a.varilla(GRIS, [(0, y - 0.04, 0.53), (0.02, y - 0.075, 0.5), (0.05, y - 0.085, 0.38), (0.052, y - 0.1, 0.3)], 0.0085, n=8)
    for s in (-1, 1):
        a.varilla(PAVON, [(s * 0.032, y + 0.036, -0.34), (s * 0.036, y + 0.036, -0.372)], 0.007)
        a.varilla(PAVON, [(s * 0.032, y - 0.05, -0.34), (s * 0.036, y - 0.05, -0.372)], 0.007)
        a.tubo(a.madera, (s * 0.036, y - 0.056, -0.372), (s * 0.036, y + 0.042, -0.372), 0.0125, n=10)
    a.caja(PAVON, (0, y - 0.008, -0.352), (0.03, 0.03, 0.02), 0.004)
    a.caja(ACERO, (-0.05, y + 0.012, -0.08), (0.03, 0.036, 0.09), 0.003)
    a.alza_muesca(-0.2, y + 0.054, y + 0.094, ancho=0.034, hueco=0.01, hoja=0.05)
    a.punto_mira(0.575, y + 0.048, y + 0.094, "orejas")
    a.pieza = "Ametralladora_cinta"
    camino = [(-0.064, y + 0.018), (-0.1, y + 0.018), (-0.16, y + 0.004), (-0.24, y - 0.05), (-0.32, y - 0.13), (-0.4, y - 0.215), (-0.46, y - 0.265), (-0.5, y - 0.295)]
    pasos = 30
    for i in range(pasos):
        t = i / (pasos - 1) * (len(camino) - 1)
        k = min(int(t), len(camino) - 2)
        x = camino[k][0] + (camino[k + 1][0] - camino[k][0]) * (t - k)
        yy = camino[k][1] + (camino[k + 1][1] - camino[k][1]) * (t - k)
        a.tubo(LATON, (x, yy, -0.115), (x, yy, -0.058), 0.0062, n=8)
        a.tubo(GRIS, (x, yy, -0.058), (x, yy, -0.038), 0.0042, 0.001, n=8)
    a.varilla("lona", [(x, yy, -0.09) for x, yy in camino], 0.0068, n=4)
    a.pieza = "Ametralladora_municion"
    a.perfil("pintura_caja", [(-0.18, 0.002), (-0.18, 0.186), (0.08, 0.186), (0.08, 0.002)], 0.108, 0.004, x=-0.5)
    a.caja(PAVON, (-0.5, 0.012, -0.05), (0.114, 0.014, 0.268), 0.002)
    a.varilla(PAVON, [(-0.556, 0.13, -0.09), (-0.566, 0.15, -0.085), (-0.566, 0.15, -0.015), (-0.556, 0.13, -0.01)], 0.004)
    a.caja(LATON, (-0.5, 0.1, 0.081), (0.05, 0.05, 0.003), 0.0005)
    a.pieza = "Ametralladora_tripode"
    a.tubo(PAVON, (0, 0.34, 0.0), (0, 0.436, 0.0), 0.032, n=12)
    a.caja(ACERO, (0, 0.4, 0.0), (0.1, 0.05, 0.07), 0.006)
    for pie, codo in (((0.42, 0.012, -0.235), (0.05, 0.36, -0.02)), ((-0.42, 0.012, -0.235), (-0.05, 0.36, -0.02)), ((0, 0.012, 0.515), (0, 0.36, 0.03))):
        a.varilla(ACERO, [(0, 0.38, 0), codo, pie], 0.0155, n=8)
        a.caja(PAVON, (pie[0], 0.008, pie[2]), (0.05, 0.016, 0.05), 0.003)
    a.varilla(PAVON, [(0, 0.39, -0.02), (0, 0.375, -0.14), (0, 0.42, -0.2), (0, 0.44, -0.2)], 0.0095, n=8)
    a.tubo(LATON, (-0.028, 0.38, -0.12), (0.028, 0.38, -0.12), 0.022, n=12)
    a.der, a.izq, a.agarre, a.vaina = (0.036, y - 0.01, -0.372), (-0.036, y - 0.01, -0.372), "puños", (0.045, y - 0.03, -0.1)


@arma("fija")
def mortero_ligero(a):
    """Mortero: tubo con abrazadera y visor, bípode con husillo, placa nervada y proyectil con aletas al lado."""
    v0, v1 = Vector((0, 0.062, -0.03)), Vector((0, 0.565, 0.325))
    u = (v1 - v0).normalized()
    a.pieza = "Mortero"
    a.tubo(ACERO, v0, v1, 0.031, 0.029, 16, hueco=0.0235)
    a.tubo(PAVON, v1 - u * 0.03, v1, 0.034, n=16, hueco=0.0255)
    a.tubo(PAVON, v0 - u * 0.004, v0 + u * 0.06, 0.035, n=16)
    a.bola(GRIS, tuple(v0 - u * 0.012), 0.022)
    for t in (0.34, 0.62):
        a.tubo(PAVON, v0 + u * t * 0.616, v0 + u * (t * 0.616 + 0.035), 0.0365, n=16)
    m = v0 + u * 0.40
    a.varilla(PAVON, [tuple(m), (-0.055, m.y + 0.01, m.z), (-0.06, m.y + 0.05, m.z)], 0.006)
    a.tubo(PAVON, (-0.06, m.y + 0.05, m.z - 0.03), (-0.06, m.y + 0.05, m.z + 0.035), 0.011, n=10, hueco=0.007)
    a.boca = tuple(v1)
    a.pieza = "Mortero_base"
    a.caja(PAVON, (0, 0.016, 0), (0.32, 0.018, 0.24), 0.004)
    for z in (-0.095, 0.095):
        a.caja(ACERO, (0, 0.028, z), (0.3, 0.02, 0.014), 0.002)
    for x in (-0.13, 0.13):
        a.caja(ACERO, (x, 0.028, 0), (0.014, 0.02, 0.2), 0.002)
        a.caja(ACERO, (x, 0.005, 0), (0.02, 0.01, 0.16), 0.001)
    a.tubo(ACERO, (0, 0.022, -0.036), (0, 0.054, -0.036), 0.046, 0.034, n=12)
    a.pieza = "Mortero_bipode"
    c = v0 + u * 0.375
    a.tubo(ACERO, c - u * 0.014, c + u * 0.014, 0.042, n=16, hueco=0.03)
    a.caja(PAVON, (0, c.y - 0.03, c.z + 0.03), (0.07, 0.026, 0.026), 0.004)
    for s in (-1, 1):
        a.varilla(ACERO, [(s * 0.02, c.y - 0.03, c.z + 0.03), (s * 0.235, 0.014, 0.425)], 0.0105, n=8)
        a.caja(PAVON, (s * 0.235, 0.008, 0.425), (0.04, 0.015, 0.034), 0.003)
    k = 0.45
    a.varilla(GRIS, [(-0.02 - 0.215 * k, (c.y - 0.03) * (1 - k) + 0.014 * k, (c.z + 0.03) * (1 - k) + 0.425 * k), (0.02 + 0.215 * k, (c.y - 0.03) * (1 - k) + 0.014 * k, (c.z + 0.03) * (1 - k) + 0.425 * k)], 0.006)
    a.tubo(LATON, (0.034, c.y - 0.03, c.z + 0.03), (0.075, c.y - 0.03, c.z + 0.03), 0.009, n=10)
    a.pieza = "Mortero_proyectil"
    a.torno("granada_oliva", 0.031, [(0.17, 0.012), (0.2, 0.0215), (0.25, 0.0275), (0.3, 0.0245), (0.35, 0.013)], 14, 0.3)
    a.torno(LATON, 0.031, [(0.348, 0.0135), (0.375, 0.009), (0.388, 0.003)], 12, 0.3)
    a.torno(GRIS, 0.031, [(0.045, 0.0095), (0.175, 0.0125)], 10, 0.3)
    for g in (0, 60, 120):
        a.caja(ACERO, (0.3, 0.031, 0.075), (0.05, 0.002, 0.055), 0.0004, (0, 0, g))
    a.der, a.izq = (0.05, 0.4, 0.2), (-0.05, 0.4, 0.2)


# ==== salida =====================================================================================================
# Pieza suelta de las animaciones → (arma de referencia, piezas que la forman, pivote del nodo en ejes de Blender).
PIEZAS = {
    "01_Fusil": ("fusil_cerrojo_reglamentario", None, (0, 0, 0)), "02_Fusil": ("fusil_cerrojo_reglamentario", None, (0, 0, 0)),
    "03_Fusil": ("fusil_cerrojo_reglamentario", None, (0, 0, 0)), "04_Fusil": ("fusil_cerrojo_reglamentario", None, (0, 0, 0)),
    "03_Subfusil": ("subfusil_compacto", ("Cuerpo", "Cerrojo"), (0, 0, 0)), "03_Subfusil_Cargador": ("subfusil_compacto", ("Cargador",), (0, -0.054, -0.012)),
    "03_Apoyo": ("arma_apoyo_bipode", ("Cuerpo", "Cerrojo"), (0, 0, 0)), "03_Apoyo_Cargador": ("arma_apoyo_bipode", ("Cargador",), (0, 0, 0.05)),
    "03_Apoyo_bipode": ("arma_apoyo_bipode", ("Bipode",), (0, -0.597, 0.024)),
    "03_Escopeta": ("escopeta_corredera", None, (0, 0, 0)), "03_Pistola": ("pistola_compacta", None, (0, 0, 0)), "03_Revolver": ("revolver_servicio", None, (0, 0, 0)),
    "03_Escopeta2": ("escopeta_dos_canones", ("Cuerpo",), (0, 0, 0)), "03_Escopeta2_Canones": ("escopeta_dos_canones", ("Canones",), (0, -0.066, -0.028)),
    "03_Ametralladora": ("ametralladora_pesada", ("Ametralladora",), (0, 0, 0)), "03_Ametralladora_cinta": ("ametralladora_pesada", ("Ametralladora_cinta",), (0, 0, 0)),
    "03_Ametralladora_municion": ("ametralladora_pesada", ("Ametralladora_municion",), (0, 0, 0)), "03_Ametralladora_tripode": ("ametralladora_pesada", ("Ametralladora_tripode",), (0, 0, 0)),
    "03_Mortero": ("mortero_ligero", ("Mortero",), (0, 0, 0)), "03_Mortero_base": ("mortero_ligero", ("Mortero_base",), (0, 0, 0)),
    "03_Mortero_bipode": ("mortero_ligero", ("Mortero_bipode",), (0, 0, 0)), "03_Mortero_proyectil": ("mortero_ligero", ("Mortero_proyectil",), (0, 0, 0)),
}


def exportar(ruta, objs):
    os.makedirs(os.path.dirname(ruta), exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.export_scene.fbx(filepath=ruta, use_selection=True, object_types={"MESH"}, bake_anim=False, path_mode="AUTO", embed_textures=False, **FBX)
    sin_ruta_personal(ruta)


def unir(objs, nombre):
    """Copia unida de varias piezas en una sola malla."""
    bpy.ops.object.select_all(action="DESELECT")
    cop = []
    for o in objs:
        c = o.copy()
        c.data = o.data.copy()
        bpy.context.scene.collection.objects.link(c)
        c.select_set(True)
        cop.append(c)
    bpy.context.view_layer.objects.active = cop[0]
    if len(cop) > 1:
        bpy.ops.object.join()
    r = bpy.context.view_layer.objects.active
    r.name = r.data.name = nombre
    return r


def fabricar(clave):
    familia, madera, f = ARMAS[clave]
    a = Arma(clave, familia, madera)
    f(a)
    return a


def vec(p):
    return "" if p is None else ",".join("%.4f" % c for c in p)


# Armas con empuñadura vertical delante: la mano izquierda la coge en puño.
PUNO_DELANTERO = ("subfusil_tambor", "lanzallamas")


def main():
    args = sys.argv[sys.argv.index("--") + 1:]
    raiz = args[0]
    pedidas = args[1].split(",") if len(args) > 1 else list(ARMAS)
    gal = os.path.join(raiz, "game", "Assets", "Resources", "Galeria")
    lineas, medidas = [], {}
    for clave in pedidas:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        a = fabricar(clave)
        objs = a.objetos(bpy.context.scene.collection)
        nombres = {o.name[:-len(clave) - 1]: o for o in objs}
        os.makedirs(os.path.join(raiz, "art", "armas"), exist_ok=True)
        bpy.ops.wm.save_as_mainfile(filepath=os.path.join(raiz, "art", "armas", clave + ".blend"), compress=True, check_existing=False)
        sin_ruta_personal(os.path.join(raiz, "art", "armas", clave + ".blend"))
        for o in objs:
            o.data.attributes.remove(o.data.attributes["mira"])
        pts = [v.co for o in objs for v in o.data.vertices]
        medidas[clave] = (max(p.y for p in pts) - min(p.y for p in pts), max(p.z for p in pts) - min(p.z for p in pts))
        # En el FBX solo quedan sueltas las piezas que mueve el juego; el resto va unido al cuerpo.
        moviles = [n for n in ("Cerrojo", "Cargador") if n in nombres and a.familia != "fija"]
        fijas = [o for n, o in nombres.items() if n not in moviles]
        salen = [unir(fijas, "Cuerpo")] + [unir([nombres[n]], n) for n in moviles]
        exportar(os.path.join(gal, "Armas", clave + ".fbx"), salen)
        for pieza, (de, partes, piv) in PIEZAS.items():
            if de != clave:
                continue
            m = unir([o for n, o in nombres.items() if partes is None or n in partes], pieza[3:])
            m.data.transform(Matrix.Translation(-Vector(piv)))
            exportar(os.path.join(gal, "Piezas", pieza + ".fbx"), [m])
            bpy.data.objects.remove(m)
        # Lo que no expulsa la vaina al disparar no lleva ventana de expulsión.
        if a.familia in ("escopeta2", "revolver") or clave == "pistola_senales":
            a.vaina = None
        apoyo = "pistola" if a.familia in ("pistola", "revolver") else "puño" if clave in PUNO_DELANTERO else "palma"
        lineas.append("PUNTOS|%s|%s|%s|%s|%s" % (clave, a.modo, a.agarre, "|".join(vec(p) for p in (
            a.alza, a.punto, a.boca, a.der, a.izq, a.pivote, a.manilla, a.pivote_carga, a.carga, a.salida, a.vaina)), apoyo))
        print("ARMA", clave, "tris", sum(len(p.vertices) - 2 for o in objs for p in o.data.polygons), "largo %.3f alto %.3f" % medidas[clave], sorted(nombres))
    if len(args) > 1:
        return
    cab = "PUNTOS_COLUMNAS|clave|modo|agarre|alza|punto|boca|mano_derecha|mano_izquierda|pivote_cerrojo|manilla|pivote_cargador|mano_carga|salida_cargador|vaina|mano_de_apoyo"
    with open(os.path.join(gal, "catalogo_puntos_armas.txt"), "w", encoding="utf-8", newline="\n") as fh:
        fh.write("\n".join([cab] + lineas) + "\n")
    cat = os.path.join(gal, "catalogo_armas_edificios_piezas_soldados.txt")
    with open(cat, encoding="utf-8") as fh:
        filas = fh.read().split("\n")
    for i, l in enumerate(filas):
        p = l.split("|")
        if p[0] == "ARMA" and p[1] in medidas:
            filas[i] = "|".join(p[:4] + ["%.3f" % medidas[p[1]][0], "%.3f" % medidas[p[1]][1]])
    with open(cat, "w", encoding="utf-8", newline="\n") as fh:
        fh.write("\n".join(filas))


if __name__ == "__main__":
    main()
