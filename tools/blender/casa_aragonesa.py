# -*- coding: utf-8 -*-
"""
P3-01, P3-02, P3-03 y P3-05 · Casa aragonesa de referencia, pajar y fuente, en Blender sin interfaz.
P3-07 · Variantes con los mismos módulos: casa baja con corral y casa de esquina.

Diseño original de Frente 1936. Low-poly, sin recursos externos salvo las texturas CC0 que ya están en el
repositorio (ver docs/evidence/p3-casas/RECURSOS.md). Todo se genera con este script: no hay modelado a mano.

Uso, desde la raíz del repositorio:
    blender.exe -b --factory-startup -P tools/blender/casa_aragonesa.py -- [--sin-render]

Salida:
    art/casas/casa_aragonesa.blend                      biblioteca de módulos y las tres piezas montadas
    art/casas/medidas.json                              medidas que leen las pruebas del núcleo
    game/Assets/Resources/CasaAragonesa/*.fbx           CasaAragonesa, PajarAragones y FuenteAragonesa; y, desde P3-07,
                                                        las variantes CasaBajaAragonesa y CasaEsquinaAragonesa
    docs/evidence/p3-casas/render_*.png                 renders de Blender (no son capturas de Unity)

Convenciones:
  * Metros. Z arriba. En Blender, la planta coincide con la del escenario: X_blender = x, Y_blender = -y,
    con el origen en el centro de la huella y el suelo en z = 0. La fachada principal (borde y1 del núcleo)
    mira a -Y, la vista frontal de Blender.
  * El FBX se exporta con forward = Z y up = Y. Unity invierte X al importar, así que debería quedar
    Unity = (x, z, -y): la misma orientación que GameSession.ToWorld. **Sin comprobar en Unity**: si la
    portada sale por detrás, el escenario admite girar la pieza 180° (ver README).
  * Cada pieza se exporta como un objeto por material (sufijos _cal, _piedra, _teja, _madera, _hierro,
    _suelo, _agua, _oscuro). Unity asigna sus materiales por ese sufijo.
"""
import bpy
import bmesh
import json
import math
import os
import sys
from mathutils import Matrix, Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from reparar_modelos import despegar  # noqa: E402

ARGS = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
RENDER = "--sin-render" not in ARGS

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
OUT_BLEND = os.path.join(ROOT, "art", "casas", "casa_aragonesa.blend")
OUT_JSON = os.path.join(ROOT, "art", "casas", "medidas.json")
OUT_FBX = os.path.join(ROOT, "game", "Assets", "Resources", "CasaAragonesa")
OUT_RENDER = os.path.join(ROOT, "docs", "evidence", "p3-casas")
RES = os.path.join(ROOT, "game", "Assets", "Resources")

# ---- Medidas compartidas con el núcleo (src/Frente.Core/World.cs) -------------------------------------------
T = 0.4            # House.WallThickness
DOOR_W = 3.0       # House.DoorWidth
BODY = 0.45        # World.BodyRadius + 0.05: holgura del cuerpo a cada jamba en OpenDoorways
STAND = 1.8        # Simulation.BodyHeight de pie
DOOR_CLEAR = 2.2   # BattlefieldView.DoorClear: el paso libre que ya dan las casas procedurales

# Texturas CC0 del repositorio y el ancho real que cubre una repetición (metros), para las UV.
MATS = {
    "cal":    ("Belchite/PolyHavenPlaster.jpg",         2.0, (0.93, 0.90, 0.84)),
    "piedra": ("Vega/plastered_stone_wall_diff_1k.jpg", 2.5, (0.70, 0.64, 0.55)),
    "sillar": ("Belchite/PolyHavenPlaster.jpg",         1.2, (0.85, 0.80, 0.70)),
    "teja":   ("Vega/roof_09_diff_1k.jpg",              4.0, (0.66, 0.38, 0.26)),
    "madera": ("PolyHavenTimber.jpg",                   2.0, (0.42, 0.30, 0.20)),
    "suelo":  ("Belchite/PolyHavenCobbles.jpg",         2.0, (0.62, 0.58, 0.52)),
    "hierro": (None, 1.0, (0.10, 0.10, 0.10)),
    "agua":   (None, 1.0, (0.16, 0.30, 0.33)),
    "oscuro": (None, 1.0, (0.08, 0.07, 0.06)),
}


# ==== Geometría mínima ==========================================================================================
class Geo:
    """Polígonos por material. Las piezas se acumulan transformadas y se convierten en mallas al final."""

    def __init__(self):
        self.polys = []  # (material, [Vector, ...])

    def poly(self, mat, pts):
        self.polys.append((mat, [Vector(p) for p in pts]))

    def box(self, mat, x0, y0, z0, x1, y1, z1):
        if x1 < x0: x0, x1 = x1, x0
        if y1 < y0: y0, y1 = y1, y0
        if z1 < z0: z0, z1 = z1, z0
        if min(x1 - x0, y1 - y0, z1 - z0) <= 1e-5:
            return
        v = [(x0, y0, z0), (x1, y0, z0), (x1, y1, z0), (x0, y1, z0), (x0, y0, z1), (x1, y0, z1), (x1, y1, z1), (x0, y1, z1)]
        for f in ((0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)):
            self.poly(mat, [v[i] for i in f])

    def prism_xz(self, mat, pts, y0, y1):
        """Polígono en el plano XZ (x, z) extruido a lo largo de Y entre y0 e y1."""
        front = [(x, y0, z) for x, z in pts]
        back = [(x, y1, z) for x, z in pts]
        self.poly(mat, front[::-1])
        self.poly(mat, back)
        n = len(pts)
        for i in range(n):
            j = (i + 1) % n
            self.poly(mat, [front[i], front[j], back[j], back[i]])

    def prism_yz(self, mat, pts, x0, x1):
        """Polígono en el plano YZ (y, z) extruido a lo largo de X entre x0 y x1."""
        a = [(x0, y, z) for y, z in pts]
        b = [(x1, y, z) for y, z in pts]
        self.poly(mat, a[::-1])
        self.poly(mat, b)
        n = len(pts)
        for i in range(n):
            j = (i + 1) % n
            self.poly(mat, [a[i], a[j], b[j], b[i]])

    def add(self, other, matrix):
        for mat, pts in other.polys:
            self.polys.append((mat, [matrix @ p for p in pts]))


def place(x, y, z=0.0, turn=0.0):
    return Matrix.Translation((x, y, z)) @ Matrix.Rotation(math.radians(turn), 4, "Z")


# ==== Módulos reutilizables =====================================================================================
# Marco local de un paño de muro: se extiende de x = 0 a x = ancho, su cara exterior está en y = 0 mirando a -Y,
# el grueso va hacia +y y la base en z = 0. Cada función devuelve un Geo.

ZOCALO = 0.8

# P3-07: registro de los módulos que usa cada pieza (medidas.json -> "modules"). No cambia la geometría.
_TRACK = []
MODULES = []   # todos los módulos de la biblioteca, en orden de definición


def modulo(fn):
    MODULES.append(fn.__name__)
    def wrapper(*args, **kwargs):
        for used in _TRACK:
            used.add(fn.__name__)
        return fn(*args, **kwargs)
    wrapper.__name__ = fn.__name__
    wrapper.__doc__ = fn.__doc__
    return wrapper


def tracked(build):
    """Ejecuta un constructor de pieza y devuelve (geo, info) con la lista de módulos que ha usado."""
    used = set()
    _TRACK.append(used)
    try:
        geo, info = build()
    finally:
        _TRACK.remove(used)
    info["modules"] = sorted(used)
    return geo, info


@modulo
def mod_muro(w, h, base=0.0, zocalo=True, mat="cal"):
    g = Geo()
    g.box(mat, 0, 0, base, w, T, base + h)
    if zocalo and base < 0.01:
        g.box("piedra", 0, -0.04, 0, w, 0, ZOCALO)
    return g


@modulo
def mod_vano_portada(w, h, spring=1.9, mat="cal", hojas="dentro"):
    """
    Portada de carro de medio punto con dovelas, centrada en el paño. Hueco de DOOR_W, como el núcleo.
    hojas: "dentro" (abiertas a 90°, pegadas a las jambas: la casa de labor de P3), "pared" (abatidas contra la cara
    interior del muro: no sobresalen más de 8 cm, dentro del radio del cuerpo) o None.
    """
    g = Geo()
    r = DOOR_W / 2.0
    a = (w - DOOR_W) / 2.0
    b = a + DOOR_W
    cx = w / 2.0
    g.box(mat, 0, 0, 0, a, T, h)
    g.box(mat, b, 0, 0, w, T, h)
    g.box("piedra", 0, -0.04, 0, a, 0, ZOCALO)
    g.box("piedra", b, -0.04, 0, w, 0, ZOCALO)
    n = 12
    arc = [(cx + r * math.cos(math.pi - math.pi * k / n), spring + r * math.sin(math.pi - math.pi * k / n)) for k in range(n + 1)]
    g.prism_xz(mat, arc + [(b, h), (a, h)], 0, T)
    # Dovelas: once piezas y la clave algo mayor, salientes 5 cm.
    rows = 11
    for i in range(rows):
        t0 = math.pi - math.pi * i / rows
        t1 = math.pi - math.pi * (i + 1) / rows
        ro = r + (0.42 if i == rows // 2 else 0.34)
        pts = [(cx + r * math.cos(t0), spring + r * math.sin(t0)), (cx + ro * math.cos(t0), spring + ro * math.sin(t0)),
               (cx + ro * math.cos(t1), spring + ro * math.sin(t1)), (cx + r * math.cos(t1), spring + r * math.sin(t1))]
        g.prism_xz("piedra", pts, -0.05, T)
    # Jambas de sillería e impostas.
    for x0, x1 in ((a - 0.3, a), (b, b + 0.3)):
        g.box("piedra", x0, -0.05, 0, x1, T, spring)
        g.box("piedra", x0 - 0.05, -0.08, spring - 0.12, x1 + 0.05, T, spring)
    # Umbral de piedra y hojas abiertas hacia dentro: no estrechan el paso.
    g.box("piedra", a, 0, -0.02, b, T, 0.03)
    door_leaves(g, a, b, spring - 0.05, hojas)
    return g


def door_leaves(g, a, b, top, hojas):
    """Hojas de una puerta de hueco [a, b]: ver mod_vano_portada."""
    if hojas == "dentro":
        for x in (a, b - 0.08):
            g.box("madera", x, T, 0.05, x + 0.08, T + 1.45, top)
    elif hojas == "pared":
        leaf = (b - a) / 2.0
        g.box("madera", a - leaf, T, 0.05, a, T + 0.08, top)
        g.box("madera", b, T, 0.05, b + leaf, T + 0.08, top)


def portada_altura_libre(spring=1.9):
    """Altura libre mínima en la banda que puede pisar un cuerpo (a BODY de cada jamba)."""
    r = DOOR_W / 2.0
    d = r - BODY
    return spring + math.sqrt(r * r - d * d)


@modulo
def mod_vano_corral(w, h, lintel=2.5, mat="cal", hojas="dentro"):
    """Puerta trasera de corral con dintel de madera, del mismo ancho que el hueco del núcleo. hojas: ver portada."""
    g = Geo()
    a = (w - DOOR_W) / 2.0
    b = a + DOOR_W
    g.box(mat, 0, 0, 0, a, T, h)
    g.box(mat, b, 0, 0, w, T, h)
    g.box(mat, a, 0, lintel + 0.25, b, T, h)
    g.box("madera", a - 0.25, -0.04, lintel, b + 0.25, T, lintel + 0.25)
    g.box("piedra", 0, -0.04, 0, a, 0, ZOCALO)
    g.box("piedra", b, -0.04, 0, w, 0, ZOCALO)
    g.box("piedra", a, 0, -0.02, b, T, 0.03)
    door_leaves(g, a, b, lintel - 0.05, hojas)
    return g


@modulo
def mod_vano_ventana(w, h, base=0.0, ww=1.0, wh=1.2, sill=1.1, reja=True, mat="cal"):
    """Ventana con alféizar, postigos interiores cerrados (el núcleo no deja disparar por ella) y reja."""
    g = Geo()
    a = (w - ww) / 2.0
    b = a + ww
    z0 = base + sill
    z1 = z0 + wh
    g.box(mat, 0, 0, base, a, T, base + h)
    g.box(mat, b, 0, base, w, T, base + h)
    g.box(mat, a, 0, base, b, T, z0)
    g.box(mat, a, 0, z1, b, T, base + h)
    if base < 0.01:
        g.box("piedra", 0, -0.04, 0, w, 0, ZOCALO)
    g.box("piedra", a - 0.08, -0.08, z0 - 0.08, b + 0.08, 0.12, z0)          # alféizar
    g.box("madera", a, T - 0.12, z0, b, T - 0.06, z1)                        # postigos cerrados
    g.box("oscuro", a + 0.04, T - 0.125, z0 + 0.04, b - 0.04, T - 0.12, z1 - 0.04)
    if reja:
        bars = 5
        for i in range(bars):
            x = a + ww * (i + 0.5) / bars
            g.box("hierro", x - 0.015, 0.04, z0, x + 0.015, 0.07, z1)
        for z in (z0 + 0.25, z1 - 0.25):
            g.box("hierro", a, 0.04, z - 0.015, b, 0.07, z + 0.015)
    else:
        # Contraventanas exteriores abiertas contra el muro.
        g.box("madera", a - ww / 2.0 - 0.02, -0.06, z0, a - 0.02, -0.02, z1)
        g.box("madera", b + 0.02, -0.06, z0, b + ww / 2.0 + 0.02, -0.02, z1)
    return g


@modulo
def mod_ventanuco(w, h, base, size=0.45):
    """Hueco pequeño de la falsa (granero bajo cubierta), con el fondo oscuro."""
    g = Geo()
    a = (w - size) / 2.0
    b = a + size
    z0 = base + (h - size) / 2.0
    z1 = z0 + size
    g.box("cal", 0, 0, base, a, T, base + h)
    g.box("cal", b, 0, base, w, T, base + h)
    g.box("cal", a, 0, base, b, T, z0)
    g.box("cal", a, 0, z1, b, T, base + h)
    g.box("oscuro", a, T - 0.06, z0, b, T - 0.02, z1)
    return g


@modulo
def mod_vano_balcon(w, h, base, dw=1.1, dh=2.2):
    """Puerta balconera cerrada con losa volada de piedra y barandilla de hierro."""
    g = Geo()
    a = (w - dw) / 2.0
    b = a + dw
    g.box("cal", 0, 0, base, a, T, base + h)
    g.box("cal", b, 0, base, w, T, base + h)
    g.box("cal", a, 0, base + dh, b, T, base + h)
    g.box("madera", a, T - 0.14, base, b, T - 0.06, base + dh)
    g.box("oscuro", a + 0.5 * dw - 0.01, T - 0.145, base + 0.1, a + 0.5 * dw + 0.01, T - 0.14, base + dh - 0.1)
    la, lb = a - 0.35, b + 0.35
    g.box("piedra", la, -0.6, base - 0.12, lb, 0.0, base)                    # losa volada
    for x in (la + 0.6 * k for k in range(0, int((lb - la) / 0.6) + 1)):
        g.box("hierro", x, -0.58, base - 0.32, x + 0.12, -0.46, base - 0.12)  # ménsulas
    g.box("hierro", la, -0.58, base + 0.98, lb, -0.54, base + 1.02)          # pasamanos
    g.box("hierro", la, -0.58, base + 0.05, lb, -0.54, base + 0.09)
    n = int((lb - la) / 0.12)
    for i in range(n + 1):
        x = la + (lb - la) * i / n
        g.box("hierro", x - 0.01, -0.57, base, x + 0.01, -0.55, base + 1.0)
    for x in (la, lb - 0.04):
        g.box("hierro", x, -0.58, base, x + 0.04, 0.0, base + 1.02)
    return g


@modulo
def mod_imposta(w, z):
    g = Geo()
    g.box("piedra", 0, -0.07, z - 0.1, w, 0.0, z + 0.04)
    return g


@modulo
def mod_esquinal(height, z0=0.0):
    """Sillares de esquina alternos, en el marco de la esquina: caras exteriores en x = 0 (-X) e y = 0 (-Y)."""
    g = Geo()
    z = z0
    k = 0
    while z < height - 0.05:
        top = min(height, z + 0.42)
        long_ = 0.65 if k % 2 == 0 else 0.4
        short = 0.4 if k % 2 == 0 else 0.65
        g.box("piedra", -0.03, -0.03, z, long_, 0.0, top - 0.02)
        g.box("piedra", -0.03, -0.03, z, 0.0, short, top - 0.02)
        z = top
        k += 1
    return g


@modulo
def mod_alero(w, z, depth=0.62):
    """Alero de canecillos de madera bajo el vuelo de la teja, cada 0,55 m, sobre una tabla corrida."""
    g = Geo()
    g.box("madera", -0.3, -0.12, z - 0.06, w + 0.3, 0.0, z + 0.06)
    n = max(2, int(w / 0.55))
    for i in range(n + 1):
        x = w * i / n
        g.box("madera", x - 0.06, -depth, z - 0.14, x + 0.06, 0.0, z)
        g.box("madera", x - 0.06, -depth, z - 0.22, x + 0.06, -depth + 0.12, z - 0.14)
    return g


@modulo
def mod_tejado_dos_aguas(W, D, z_eave, pitch, ov=0.7, gable_ov=0.3, thick=0.14):
    """Tejado a dos aguas con la cumbrera paralela a la fachada. Marco de casa: centro en el origen."""
    g = Geo()
    tp = math.tan(math.radians(pitch))
    half = D / 2.0
    z_ridge = z_eave + half * tp
    x0, x1 = -W / 2.0 - gable_ov, W / 2.0 + gable_ov
    for s in (-1, 1):
        ye = s * (half + ov)
        ze = z_eave - ov * tp
        g.prism_yz("teja", [(ye, ze), (0.0, z_ridge), (0.0, z_ridge + thick), (ye, ze + thick)], x0, x1)
        # Teja de borde (cobijas vistas en el alero): un listón algo más grueso.
        g.box("teja", x0, ye, ze - 0.04, x1, ye - 0.12 * s, ze + thick + 0.04)
    # Cumbrera: piezas hexagonales a lo largo de X.
    r = 0.13
    hexa = [(r * math.cos(math.pi / 6 + k * math.pi / 3), z_ridge + thick + r * 0.6 + r * math.sin(math.pi / 6 + k * math.pi / 3)) for k in range(6)]
    g.prism_yz("teja", hexa, x0 - 0.05, x1 + 0.05)
    return g, z_ridge


@modulo
def mod_pinon(D, z_eave, z_ridge, mat="cal"):
    """Hastial triangular del muro lateral, en el marco del muro (x a lo largo del muro, grueso hacia +y)."""
    g = Geo()
    g.prism_xz(mat, [(0, z_eave), (D, z_eave), (D / 2.0, z_ridge)], 0, T)
    return g


@modulo
def mod_tejado_un_agua(W, D, z_front, z_back, ov=0.6, gable_ov=0.25, thick=0.14):
    """Tejado a un agua: alto en la fachada (-Y) y vertiendo hacia atrás (+Y)."""
    g = Geo()
    half = D / 2.0
    slope = (z_front - z_back) / D
    yf, yb = -half - ov, half + ov
    zf, zb = z_front + ov * slope, z_back - ov * slope
    x0, x1 = -W / 2.0 - gable_ov, W / 2.0 + gable_ov
    g.prism_yz("teja", [(yf, zf), (yb, zb), (yb, zb + thick), (yf, zf + thick)][::-1], x0, x1)
    return g


@modulo
def mod_chimenea(z_base, h=1.6):
    g = Geo()
    g.box("cal", -0.4, -0.35, z_base - 1.0, 0.4, 0.35, z_base + h)
    g.box("piedra", -0.46, -0.41, z_base + h - 0.1, 0.46, 0.41, z_base + h)
    # Caperuza de teja a dos aguas sobre dos pies.
    for x in (-0.38, 0.3):
        g.box("piedra", x, -0.3, z_base + h, x + 0.08, 0.3, z_base + h + 0.47)
    g.prism_yz("teja", [(-0.5, z_base + h + 0.35), (0.0, z_base + h + 0.6), (0.5, z_base + h + 0.35), (0.5, z_base + h + 0.43), (0.0, z_base + h + 0.68), (-0.5, z_base + h + 0.43)][::-1], -0.5, 0.5)
    return g


# ==== Piezas montadas ===========================================================================================
def facade(g, bays, y_wall, turn, W):
    """Coloca una fila de paños (lista de (ancho, Geo)) a lo largo de una fachada de ancho W."""
    x = 0.0
    for w, piece in bays:
        if turn == 0:
            m = place(-W / 2.0 + x, y_wall)
        else:
            m = place(W / 2.0 - x, y_wall, 0, 180)
        g.add(piece, m)
        x += w
    assert abs(x - W) < 1e-6, (x, W)


def casa_aragonesa():
    """
    Casa de labor de dos plantas y falsa, 10 × 8 m. Portada de carro a la calle, zaguán pasante hasta la
    puerta del corral, escalera de obra a la izquierda y hogar con cadiera a la derecha.
    """
    W, D = 10.0, 8.0
    Z1, Z2, Z3 = 3.3, 6.0, 7.0  # forjado de la planta baja, de la alta y alero
    g = Geo()
    yf, yb = -D / 2.0, D / 2.0
    # Fachada principal (y1 en el núcleo, -Y en Blender): simétrica.
    facade(g, [(1, mod_muro(1, Z1)), (2, mod_vano_ventana(2, Z1)), (4, mod_vano_portada(4, Z1)),
               (2, mod_vano_ventana(2, Z1)), (1, mod_muro(1, Z1))], yf, 0, W)
    up = Z2 - Z1
    facade(g, [(1, mod_muro(1, up, Z1)), (2, mod_vano_ventana(2, up, Z1, ww=0.9, wh=1.3, sill=0.8, reja=False)),
               (1, mod_muro(1, up, Z1)), (2, mod_vano_balcon(2, up, Z1)), (1, mod_muro(1, up, Z1)),
               (2, mod_vano_ventana(2, up, Z1, ww=0.9, wh=1.3, sill=0.8, reja=False)), (1, mod_muro(1, up, Z1))], yf, 0, W)
    facade(g, [(2, mod_ventanuco(2, Z3 - Z2, Z2)) for _ in range(5)], yf, 0, W)
    g.add(mod_imposta(W, Z1), place(-W / 2.0, yf))
    g.add(mod_imposta(W, Z2), place(-W / 2.0, yf))
    # Fachada del corral (y0 en el núcleo, +Y en Blender).
    facade(g, [(3, mod_muro(3, Z1)), (4, mod_vano_corral(4, Z1)), (3, mod_muro(3, Z1))], yb, 180, W)
    facade(g, [(4, mod_muro(4, up, Z1)), (2, mod_vano_ventana(2, up, Z1, ww=0.8, wh=1.0, sill=0.9, reja=False)),
               (4, mod_muro(4, up, Z1))], yb, 180, W)
    facade(g, [(10, mod_muro(10, Z3 - Z2, Z2))], yb, 180, W)
    # Muros laterales ciegos (medianeras posibles), entre las dos fachadas.
    side = D - 2 * T
    g.add(mod_muro(side, Z3), place(-W / 2.0, yb - T, 0, -90))
    g.add(mod_muro(side, Z3), place(W / 2.0, yf + T, 0, 90))
    # Esquinales.
    g.add(mod_esquinal(Z3), place(-W / 2.0, yf, 0, 0))
    g.add(mod_esquinal(Z3), place(W / 2.0, yf, 0, 90))
    g.add(mod_esquinal(Z3), place(W / 2.0, yb, 0, 180))
    g.add(mod_esquinal(Z3), place(-W / 2.0, yb, 0, 270))
    # Cubierta, aleros y hastiales.
    roof, z_ridge = mod_tejado_dos_aguas(W, D, Z3 + 0.12, 22.0)
    g.add(roof, Matrix.Identity(4))
    g.add(mod_alero(W, Z3), place(-W / 2.0, yf))
    g.add(mod_alero(W, Z3), place(W / 2.0, yb, 0, 180))
    g.add(mod_pinon(D, Z3, z_ridge + 0.05), place(-W / 2.0, yb, 0, -90))
    g.add(mod_pinon(D, Z3, z_ridge + 0.05), place(W / 2.0, yf, 0, 90))
    g.add(mod_chimenea(z_ridge), place(3.2, 0.0))
    # ---- Interior (P3-03) ----
    xi0, xi1, yi0, yi1 = -W / 2.0 + T, W / 2.0 - T, yf + T, yb - T
    g.box("suelo", xi0, yi0, -0.02, xi1, yi1, 0.03)
    # Forjado: vigas que salvan la luz corta (de fachada a fachada) y entablado; hueco sobre la escalera.
    stair_x0, stair_x1 = xi0, xi0 + 1.1
    stair_y_low, stair_y_high = yf + T + 1.2, yb - T - 1.0   # empieza junto a la portada y sube hacia el corral
    n = 11
    for i in range(n):
        x = xi0 + 0.45 + (xi1 - xi0 - 0.9) * i / (n - 1)
        if stair_x0 - 0.1 < x < stair_x1 + 0.1:
            continue
        g.box("madera", x - 0.09, yi0, Z1 - 0.34, x + 0.09, yi1, Z1 - 0.12)
    g.box("madera", stair_x1, yi0, Z1 - 0.12, xi1, yi1, Z1 - 0.02)
    g.box("madera", stair_x0, yi0, Z1 - 0.12, stair_x1, stair_y_low + 0.4, Z1 - 0.02)
    # Escalera de obra adosada al muro oeste: peldaños de 0,2 m; por debajo, macizo encalado.
    steps = 16
    run = (stair_y_high - stair_y_low) / steps
    for k in range(steps):
        y0 = stair_y_low + k * run
        g.box("cal", stair_x0, y0, 0.0, stair_x1, y0 + run, (k + 1) * (Z1 / steps))
        g.box("piedra", stair_x0, y0 - 0.02, (k + 1) * (Z1 / steps) - 0.04, stair_x1 + 0.02, y0 + 0.06, (k + 1) * (Z1 / steps) + 0.01)
    g.box("cal", stair_x0, stair_y_high, 0.0, stair_x1, yi1, Z1 - 0.12)
    g.box("madera", stair_x1, stair_y_low, 0.95, stair_x1 + 0.05, stair_y_high, 1.0)
    # Hogar bajo y cadiera (banco de respaldo alto, típico de la cocina aragonesa), contra el muro este.
    hx0, hx1, hy0, hy1 = xi1 - 1.0, xi1, -1.0, 1.0
    g.box("piedra", hx0, hy0, 0.0, hx1, hy1, 0.35)
    g.box("oscuro", hx0 + 0.2, hy0 + 0.2, 0.35, hx1 - 0.05, hy1 - 0.2, 0.37)
    g.box("cal", hx0 - 0.2, hy0 - 0.2, 2.0, hx1, hy1 + 0.2, Z1 - 0.12)       # campana
    g.box("madera", hx0 - 1.0, hy0, 0.0, hx0 - 0.85, hy1, 1.15)              # respaldo de la cadiera
    g.box("madera", hx0 - 0.85, hy0, 0.42, hx0 - 0.45, hy1, 0.48)            # asiento
    for y in (hy0, hy1 - 0.08):
        g.box("madera", hx0 - 0.85, y, 0.0, hx0 - 0.45, y + 0.08, 0.42)
    # Medidas en coordenadas del núcleo, desde la esquina (X0, Y0): x = X_b + W/2, y = D/2 - Y_b.
    def core_rect(x0, y0, x1, y1):
        cx0, cx1 = x0 + W / 2.0, x1 + W / 2.0
        cy0, cy1 = D / 2.0 - max(y0, y1), D / 2.0 - min(y0, y1)
        return [round(cx0, 3), round(cy0, 3), round(cx1 - cx0, 3), round(cy1 - cy0, 3)]
    info = {
        "footprint": [W, D],
        "eave_height": Z3,
        "ridge_height": round(z_ridge + 0.14, 3),
        "floors": [0.0, Z1, Z2],
        "doors": [
            {"edge": "y1", "offset": 5.0, "width": DOOR_W, "kind": "portada de medio punto",
             "spring": 1.9, "crown": 1.9 + DOOR_W / 2.0, "clear_height_walkable": round(portada_altura_libre(1.9), 3)},
            {"edge": "y0", "offset": 5.0, "width": DOOR_W, "kind": "puerta de corral adintelada",
             "lintel": 2.5, "clear_height_walkable": 2.5},
        ],
        "windows": [
            {"wall": "y1", "floor": 0, "sill": 1.1, "height": 1.2, "closed": True},
            {"wall": "y1", "floor": 0, "sill": 1.1, "height": 1.2, "closed": True},
            {"wall": "y1", "floor": 1, "sill": Z1 + 0.8, "height": 1.3, "closed": True},
            {"wall": "y1", "floor": 1, "sill": Z1 + 0.8, "height": 1.3, "closed": True},
            {"wall": "y1", "floor": 1, "balcony": True, "sill": Z1, "height": 2.2, "closed": True},
            {"wall": "y0", "floor": 1, "sill": Z1 + 0.9, "height": 1.0, "closed": True},
        ],
        "interior": {
            "ceiling": Z1 - 0.34,
            "stair_wall": core_rect(stair_x0, stair_y_low, stair_x1, yi1),
            "hearth_cover": core_rect(hx0 - 1.0, hy0, hx1, hy1),
            "passage": [[5.0, D], [5.0, 0.0]],
        },
    }
    return g, info


def pajar_aragones():
    """Pajar de una planta y altillo, 8 × 8 m, cerrado (fachada sin interior en el núcleo), tejado a un agua."""
    W, D = 8.0, 8.0
    Zf, Zb = 5.2, 3.6
    g = Geo()
    yf, yb = -D / 2.0, D / 2.0
    porton = mod_vano_corral(4, 3.6, lintel=2.8, mat="cal")
    # Portón cerrado: dos hojas de tablas en el hueco.
    porton.box("madera", 0.5, T * 0.5, 0.03, 3.5, T * 0.5 + 0.08, 2.8)
    porton.box("oscuro", 1.99, T * 0.5 - 0.005, 0.1, 2.01, T * 0.5, 2.7)
    facade(g, [(2, mod_muro(2, 3.6, mat="cal")), (4, porton), (2, mod_muro(2, 3.6, mat="cal"))], yf, 0, W)
    boca = mod_vano_ventana(2, Zf - 3.6, 3.6, ww=1.2, wh=1.0, sill=0.2, reja=False, mat="cal")
    facade(g, [(3, mod_muro(3, Zf - 3.6, 3.6, mat="cal")), (2, boca), (3, mod_muro(3, Zf - 3.6, 3.6, mat="cal"))], yf, 0, W)
    facade(g, [(8, mod_muro(8, Zb, mat="cal"))], yb, 180, W)
    side = D - 2 * T
    g.add(mod_muro(side, Zb, mat="cal"), place(-W / 2.0, yb - T, 0, -90))
    g.add(mod_muro(side, Zb, mat="cal"), place(W / 2.0, yf + T, 0, 90))
    # Remate inclinado de los laterales hasta el tejado.
    for x, turn, y in ((-W / 2.0, -90, yb - T), (W / 2.0, 90, yf + T)):
        part = Geo()
        if turn == -90:
            part.prism_xz("cal", [(0, Zb), (side, Zb), (side, Zf)], 0, T)
        else:
            part.prism_xz("cal", [(0, Zb), (side, Zb), (0, Zf)], 0, T)
        g.add(part, place(x, y, 0, turn))
    g.add(mod_esquinal(Zf), place(-W / 2.0, yf, 0, 0))
    g.add(mod_esquinal(Zf), place(W / 2.0, yf, 0, 90))
    g.add(mod_esquinal(Zb), place(W / 2.0, yb, 0, 180))
    g.add(mod_esquinal(Zb), place(-W / 2.0, yb, 0, 270))
    g.add(mod_tejado_un_agua(W, D, Zf + 0.1, Zb + 0.1), Matrix.Identity(4))
    g.add(mod_alero(W, Zf), place(-W / 2.0, yf))
    info = {"footprint": [W, D], "eave_height": Zf, "doors": [], "sealed": True,
            "roof": "un agua", "note": "Portón y boca del pajar cerrados: es una fachada sin interior."}
    return g, info


def fuente_aragonesa():
    """Fuente de pilar con abrevadero. El origen es el centro del pilón (3,2 × 1,4 m); el pilar queda detrás."""
    g = Geo()
    L, Wd, H = 3.2, 1.4, 0.7
    x0, x1, y0, y1 = -L / 2.0, L / 2.0, -Wd / 2.0, Wd / 2.0
    w = 0.2
    g.box("sillar", x0 - 0.4, y0 - 0.4, -0.02, x1 + 0.4, y1 + 1.4, 0.12)        # losa de base
    g.box("sillar", x0, y0, 0.0, x1, y0 + w, H)
    g.box("sillar", x0, y1 - w, 0.0, x1, y1, H)
    g.box("sillar", x0, y0 + w, 0.0, x0 + w, y1 - w, H)
    g.box("sillar", x1 - w, y0 + w, 0.0, x1, y1 - w, H)
    g.box("sillar", x0 + w, y0 + w, 0.0, x1 - w, y1 - w, 0.2)
    g.box("agua", x0 + w, y0 + w, 0.2, x1 - w, y1 - w, H - 0.12)
    # Pilar detrás del pilón (hacia +Y de Blender, -y en el núcleo).
    px0, px1, py0, py1 = -0.4, 0.4, y1, y1 + 0.8
    g.box("sillar", px0 - 0.1, py0 - 0.1, 0.12, px1 + 0.1, py1 + 0.1, 0.6)
    g.box("sillar", px0, py0, 0.6, px1, py1, 2.9)
    g.box("sillar", px0 - 0.12, py0 - 0.12, 2.9, px1 + 0.12, py1 + 0.12, 3.1)
    g.prism_yz("sillar", [(py0 - 0.12, 3.1), (py1 + 0.12, 3.1), ((py0 + py1) / 2.0, 3.55)], px0 - 0.12, px1 + 0.12)
    r = 0.22
    g.box("sillar", -r, (py0 + py1) / 2.0 - r, 3.45, r, (py0 + py1) / 2.0 + r, 3.45 + 2 * r)
    for x in (-0.22, 0.22):
        g.box("hierro", x - 0.03, py0 - 0.35, 1.05, x + 0.03, py0, 1.11)
    g.box("sillar", px0 + 0.1, py0 - 0.02, 1.5, px1 - 0.1, py0, 2.3)   # cartela lisa, sin inscripción
    info = {"basin": [L, Wd], "pillar": [0.8, 0.8], "pillar_height": 3.89,
            "pillar_core": [round(L / 2.0 + px0, 3), round(-0.8, 3), 0.8, 0.8], "note": "pillar_core: x e y desde la esquina del pilón en el núcleo"}
    return g, info


# ==== P3-07 · Variantes con los mismos módulos ==================================================================
# Cada variante se monta solo con los módulos de arriba (más mod_forjado, nuevo y compartido). Ninguna copia
# geometría de la casa de labor: si un módulo cambia, cambian todas. medidas.json guarda qué módulos usa cada una.
CORRAL_D = 6.0     # fondo del corral de la casa baja, por detrás de su borde y0
TAPIA_H = 2.0      # tapia del corral: más alta que un hombre de pie, muro alto para el núcleo
PORTON_W = 3.0     # hueco del portón del corral, el mismo que una puerta del núcleo


@modulo
def mod_forjado(x0, y0, x1, y1, z, n=None):
    """Forjado de vigas que salvan la luz en Y y entablado encima. La cara inferior de las vigas queda en z."""
    g = Geo()
    n = n or max(2, int((x1 - x0) / 0.85) + 1)
    for i in range(n):
        x = x0 + 0.45 + (x1 - x0 - 0.9) * i / max(1, n - 1)
        g.box("madera", x - 0.09, y0, z, x + 0.09, y1, z + 0.22)
    g.box("madera", x0, y0, z + 0.22, x1, y1, z + 0.32)
    return g


def side_facade(g, bays, x_wall, turn, y_from, length):
    """Fila de paños en un muro lateral (x0 con turn = -90, x1 con turn = 90), de y_from a y_from + length."""
    y = 0.0
    for w, piece in bays:
        if turn == 90:
            m = place(x_wall, y_from + y, 0, 90)
        else:
            m = place(x_wall, y_from + length - y, 0, -90)
        g.add(piece, m)
        y += w
    assert abs(y - length) < 1e-6, (y, length)


def casa_baja_corral():
    """
    Casa de una planta y falsa, 8 × 7 m, con la puerta a la calle, otra al corral y un corral tapiado detrás
    (8 × 6 m, tapia de 2 m) con un portón de 3 m al fondo. Interior diáfano bajo un forjado de vigas.
    """
    W, D = 8.0, 7.0
    Z1, Z3 = 3.0, 4.0
    g = Geo()
    yf, yb = -D / 2.0, D / 2.0
    facade(g, [(2, mod_vano_ventana(2, Z1)), (4, mod_vano_corral(4, Z1, lintel=2.4, hojas="pared")), (2, mod_vano_ventana(2, Z1))], yf, 0, W)
    facade(g, [(2, mod_ventanuco(2, Z3 - Z1, Z1)) for _ in range(4)], yf, 0, W)
    g.add(mod_imposta(W, Z1), place(-W / 2.0, yf))
    facade(g, [(2, mod_muro(2, Z1)), (4, mod_vano_corral(4, Z1, lintel=2.4, hojas="pared")), (2, mod_muro(2, Z1))], yb, 180, W)
    facade(g, [(8, mod_muro(8, Z3 - Z1, Z1))], yb, 180, W)
    side = D - 2 * T
    g.add(mod_muro(side, Z3), place(-W / 2.0, yb - T, 0, -90))
    g.add(mod_muro(side, Z3), place(W / 2.0, yf + T, 0, 90))
    g.add(mod_esquinal(Z3), place(-W / 2.0, yf, 0, 0))
    g.add(mod_esquinal(Z3), place(W / 2.0, yf, 0, 90))
    g.add(mod_esquinal(Z3), place(W / 2.0, yb, 0, 180))
    g.add(mod_esquinal(Z3), place(-W / 2.0, yb, 0, 270))
    roof, z_ridge = mod_tejado_dos_aguas(W, D, Z3 + 0.12, 22.0, ov=0.55, gable_ov=0.25)
    g.add(roof, Matrix.Identity(4))
    g.add(mod_alero(W, Z3, depth=0.5), place(-W / 2.0, yf))
    g.add(mod_alero(W, Z3, depth=0.5), place(W / 2.0, yb, 0, 180))
    g.add(mod_pinon(D, Z3, z_ridge + 0.05), place(-W / 2.0, yb, 0, -90))
    g.add(mod_pinon(D, Z3, z_ridge + 0.05), place(W / 2.0, yf, 0, 90))
    g.add(mod_chimenea(z_ridge, h=1.2), place(-2.0, 0.0))
    xi0, xi1, yi0, yi1 = -W / 2.0 + T, W / 2.0 - T, yf + T, yb - T
    g.add(mod_forjado(xi0, yi0, xi1, yi1, Z1 - 0.34), Matrix.Identity(4))
    # ---- Corral: tapias laterales y del fondo, con el portón centrado frente a la puerta trasera ----
    yc = yb + CORRAL_D                      # cara exterior de la tapia del fondo (Blender)
    side_len = CORRAL_D - T
    g.add(mod_muro(side_len, TAPIA_H), place(-W / 2.0, yb + side_len, 0, -90))
    g.add(mod_muro(side_len, TAPIA_H), place(W / 2.0, yb, 0, 90))
    tramo = (W - PORTON_W) / 2.0
    facade(g, [(tramo, mod_muro(tramo, TAPIA_H)), (PORTON_W, Geo()), (tramo, mod_muro(tramo, TAPIA_H))], yc, 180, W)
    for x in (-W / 2.0, W / 2.0):
        g.add(mod_esquinal(TAPIA_H), place(x, yc, 0, 180 if x > 0 else 270))
    # Albardilla de teja sobre las tapias: el mismo tejado a dos aguas, estrecho.
    for x0, x1, y0, y1 in ((-W / 2.0, -W / 2.0 + T, yb, yc), (W / 2.0 - T, W / 2.0, yb, yc),
                           (-W / 2.0, -W / 2.0 + tramo, yc - T, yc), (W / 2.0 - tramo, W / 2.0, yc - T, yc)):
        along_x = (x1 - x0) > (y1 - y0)
        length, width = (x1 - x0, y1 - y0) if along_x else (y1 - y0, x1 - x0)
        cap, _ = mod_tejado_dos_aguas(length, width, TAPIA_H + 0.02, 25.0, ov=0.08, gable_ov=0.0, thick=0.06)
        g.add(cap, place((x0 + x1) / 2.0, (y0 + y1) / 2.0, 0, 0 if along_x else 90))
    g.box("suelo", xi0, yi0, -0.02, xi1, yi1, 0.03)

    def rect(x0, y0, x1, y1):
        return [x0, y0, round(x1 - x0, 3), round(y1 - y0, 3)]
    info = {
        "footprint": [W, D], "eave_height": Z3, "ridge_height": round(z_ridge + 0.14, 3), "floors": [0.0],
        "doors": [
            {"edge": "y1", "offset": 4.0, "width": DOOR_W, "kind": "puerta adintelada a la calle", "lintel": 2.4},
            {"edge": "y0", "offset": 4.0, "width": DOOR_W, "kind": "puerta adintelada al corral", "lintel": 2.4},
        ],
        "interior": {"ceiling": Z1 - 0.34},
        # Tapias del corral en coordenadas del núcleo desde la esquina (X0, Y0) de la casa: muros altos.
        "corral": {
            "depth": CORRAL_D, "wall_height": TAPIA_H,
            "walls": [rect(0.0, -CORRAL_D + T, T, 0.0), rect(W - T, -CORRAL_D + T, W, 0.0),
                      rect(0.0, -CORRAL_D, tramo, -CORRAL_D + T), rect(W - tramo, -CORRAL_D, W, -CORRAL_D + T)],
            "gate": {"edge": "y0", "offset": W / 2.0, "width": PORTON_W, "kind": "portón sin dintel"},
        },
    }
    return g, info


def casa_esquina():
    """
    Casa de esquina de dos plantas y falsa, 9 × 9 m: portada de medio punto a la calle (borde y1, a 3 m de la
    medianera) y puerta adintelada al callejón (borde x1). El lateral del callejón tiene huecos; el otro es medianera.
    """
    W, D = 9.0, 9.0
    Z1, Z2, Z3 = 3.3, 6.0, 7.0
    up = Z2 - Z1
    g = Geo()
    yf, yb = -D / 2.0, D / 2.0
    # Fachada asimétrica, para no repetir la de la casa de labor: portada a un lado (y1@3), dos ventanas con reja
    # hacia la esquina, dos balcones sobre ellas y la falsa ciega, con un solo ventanuco sobre la portada.
    facade(g, [(1, mod_muro(1, Z1)), (4, mod_vano_portada(4, Z1, hojas="pared")), (2, mod_vano_ventana(2, Z1)),
               (2, mod_vano_ventana(2, Z1))], yf, 0, W)
    facade(g, [(1, mod_muro(1, up, Z1)), (2, mod_vano_ventana(2, up, Z1, ww=0.9, wh=1.3, sill=0.8, reja=False)),
               (1, mod_muro(1, up, Z1)), (2, mod_vano_balcon(2, up, Z1)), (1, mod_muro(1, up, Z1)),
               (2, mod_vano_balcon(2, up, Z1))], yf, 0, W)
    facade(g, [(2, mod_muro(2, Z3 - Z2, Z2)), (2, mod_ventanuco(2, Z3 - Z2, Z2)), (5, mod_muro(5, Z3 - Z2, Z2))], yf, 0, W)
    g.add(mod_imposta(W, Z1), place(-W / 2.0, yf))
    g.add(mod_imposta(W, Z2), place(-W / 2.0, yf))
    # Fachada trasera ciega, con una ventana alta.
    facade(g, [(9, mod_muro(9, Z1))], yb, 180, W)
    facade(g, [(3.5, mod_muro(3.5, up, Z1)), (2, mod_vano_ventana(2, up, Z1, ww=0.8, wh=1.0, sill=0.9, reja=False)),
               (3.5, mod_muro(3.5, up, Z1))], yb, 180, W)
    facade(g, [(9, mod_muro(9, Z3 - Z2, Z2))], yb, 180, W)
    # Lateral del callejón (x1, +X en Blender): puerta centrada, ventanas arriba y ventanucos en la falsa.
    side = D - 2 * T
    s2 = (side - 4.0) / 2.0
    side_facade(g, [(s2, mod_muro(s2, Z1)), (4, mod_vano_corral(4, Z1, hojas="pared")), (s2, mod_muro(s2, Z1))], W / 2.0, 90, yf + T, side)
    s3 = (side - 6.0) / 2.0
    side_facade(g, [(s3, mod_muro(s3, up, Z1)), (2, mod_vano_ventana(2, up, Z1, ww=0.9, wh=1.3, sill=0.8, reja=False)),
                    (2, mod_muro(2, up, Z1)), (2, mod_vano_ventana(2, up, Z1, ww=0.9, wh=1.3, sill=0.8, reja=False)),
                    (s3, mod_muro(s3, up, Z1))], W / 2.0, 90, yf + T, side)
    side_facade(g, [(s3, mod_muro(s3, Z3 - Z2, Z2)), (2, mod_ventanuco(2, Z3 - Z2, Z2)), (2, mod_muro(2, Z3 - Z2, Z2)),
                    (2, mod_ventanuco(2, Z3 - Z2, Z2)), (s3, mod_muro(s3, Z3 - Z2, Z2))], W / 2.0, 90, yf + T, side)
    g.add(mod_imposta(side, Z1), place(W / 2.0, yf + T, 0, 90))
    # Medianera (x0).
    g.add(mod_muro(side, Z3), place(-W / 2.0, yb - T, 0, -90))
    g.add(mod_esquinal(Z3), place(-W / 2.0, yf, 0, 0))
    g.add(mod_esquinal(Z3), place(W / 2.0, yf, 0, 90))
    g.add(mod_esquinal(Z3), place(W / 2.0, yb, 0, 180))
    g.add(mod_esquinal(Z3), place(-W / 2.0, yb, 0, 270))
    roof, z_ridge = mod_tejado_dos_aguas(W, D, Z3 + 0.12, 22.0)
    g.add(roof, Matrix.Identity(4))
    g.add(mod_alero(W, Z3), place(-W / 2.0, yf))
    g.add(mod_alero(W, Z3), place(W / 2.0, yb, 0, 180))
    g.add(mod_pinon(D, Z3, z_ridge + 0.05), place(-W / 2.0, yb, 0, -90))
    g.add(mod_pinon(D, Z3, z_ridge + 0.05), place(W / 2.0, yf, 0, 90))
    g.add(mod_chimenea(z_ridge), place(-3.0, 0.0))
    xi0, xi1, yi0, yi1 = -W / 2.0 + T, W / 2.0 - T, yf + T, yb - T
    g.add(mod_forjado(xi0, yi0, xi1, yi1, Z1 - 0.34), Matrix.Identity(4))
    g.box("suelo", xi0, yi0, -0.02, xi1, yi1, 0.03)
    info = {
        "footprint": [W, D], "eave_height": Z3, "ridge_height": round(z_ridge + 0.14, 3), "floors": [0.0, Z1, Z2],
        "doors": [
            {"edge": "y1", "offset": 3.0, "width": DOOR_W, "kind": "portada de medio punto a la calle", "spring": 1.9},
            {"edge": "x1", "offset": 4.5, "width": DOOR_W, "kind": "puerta adintelada al callejón", "lintel": 2.5},
        ],
        "interior": {"ceiling": Z1 - 0.34},
    }
    return g, info


def measure_variant(geo, info):
    """
    Como measure_against_core, pero para cualquier casa con puertas en cualquier borde y con tapias: lanza rayos
    contra la malla a través de cada muro del núcleo (House.Walls() y las tapias del corral) a 0,3, 1,0 y 1,7 m,
    cada 0,25 m. Donde el núcleo pone muro, la malla tapa; en la banda de paso de cada hueco, está libre. Mide la
    altura libre real de cada hueco y el recorrido de cada puerta hasta el centro de la casa.
    """
    from mathutils.bvhtree import BVHTree
    verts, polys, index = [], [], {}
    for _, pts in geo.polys:
        f = []
        for p in pts:
            key = (round(p.x, 5), round(p.y, 5), round(p.z, 5))
            if key not in index:
                index[key] = len(verts)
                verts.append(Vector(key))
            f.append(index[key])
        polys.append(f)
    tree = BVHTree.FromPolygons(verts, polys)
    W, D = info["footprint"]

    def blender(x, y, z=0.0):
        return Vector((x - W / 2.0, D / 2.0 - y, z))

    out_dir = {"x0": (-1, 0), "x1": (1, 0), "y0": (0, -1), "y1": (0, 1)}   # hacia fuera, en el núcleo
    # Muros del núcleo: (eje, coordenada fija de la cara exterior, desde, hasta, borde, huecos[(centro, ancho)])
    lines = []
    for edge in ("x0", "x1", "y0", "y1"):
        along_y = edge in ("x0", "x1")
        fixed = {"x0": 0.0, "x1": W, "y0": 0.0, "y1": D}[edge]
        a, b = (0.0, D) if along_y else (T, W - T)
        gaps = [(d["offset"], d["width"], "%s@%g" % (edge, d["offset"])) for d in info["doors"] if d["edge"] == edge]
        lines.append((edge, fixed, a, b, gaps))
    corral = info.get("corral")
    if corral:
        cd = corral["depth"]
        gate = corral["gate"]
        lines.append(("x0", 0.0, -cd + T, 0.0, []))
        lines.append(("x1", W, -cd + T, 0.0, []))
        lines.append(("y0", -cd, 0.0, W, [(gate["offset"], gate["width"], "porton@%g" % gate["offset"])]))
    samples = mismatches = 0
    problems = []
    clear = {}
    for edge, fixed, a, b, gaps in lines:
        ox, oy = out_dir[edge]
        s = a + 0.3
        while s <= b - 0.3 + 1e-6:
            gap = None
            for off, width, key in gaps:
                if abs(s - off) <= width / 2.0 + 0.15:
                    gap = (off, width, key)
            band = gap is not None and abs(s - gap[0]) <= gap[1] / 2.0 - BODY
            if gap is None or band:
                x, y = (fixed, s) if edge in ("x0", "x1") else (s, fixed)
                for h in (0.3, 1.0, 1.7):
                    # Desde 0,3 m fuera: una tapia o un muro desplazados más de 0,3 m dan discrepancia.
                    origin = blender(x + ox * 0.3, y + oy * 0.3, h)
                    direction = Vector((-ox, oy, 0.0))      # hacia dentro, en Blender (Y = -y)
                    hit = tree.ray_cast(origin, direction, 0.3 + T + 0.05)[0] is not None
                    samples += 1
                    if hit != (gap is None):
                        mismatches += 1
                        problems.append("%s s=%.2f h=%.1f %s" % (edge, s, h, "tapa el paso" if hit else "hueco sin muro"))
                if band:
                    mid = blender(x - ox * T / 2.0, y - oy * T / 2.0, 0.05)
                    up = tree.ray_cast(mid, Vector((0, 0, 1)), 20.0)
                    z = up[0].z if up[0] is not None else 99.0
                    clear[gap[2]] = round(min(clear.get(gap[2], 99.0), z), 3)
            s += 0.25
    # De cada puerta al centro de la casa (y del portón a la puerta del corral), libre a tres alturas y tres carriles.
    free = True
    routes = [(d["edge"], d["offset"], 0.0) for d in info["doors"]]
    if corral:
        routes.append(("y0", corral["gate"]["offset"], -corral["depth"]))
    for edge, off, base in routes:
        ox, oy = out_dir[edge]
        if edge in ("x0", "x1"):
            start = ({"x0": 0.0, "x1": W}[edge] + ox * 1.0, off)
        else:
            start = (off, {"y0": base, "y1": D}[edge] + oy * 1.0)
        end = (W / 2.0, D / 2.0) if base == 0.0 else (off, 0.5)
        for lateral in (-(DOOR_W / 2.0 - BODY), 0.0, DOOR_W / 2.0 - BODY):
            lx, ly = (0.0, lateral) if edge in ("x0", "x1") else (lateral, 0.0)
            for h in (0.3, 1.0, 1.7):
                o = blender(start[0] + lx, start[1] + ly, h)
                e = blender(end[0] + lx, end[1] + ly, h)
                d = e - o
                if tree.ray_cast(o, d.normalized(), d.length)[0] is not None:
                    free = False
                    problems.append("recorrido %s@%g tapado (carril %.2f, h=%.1f)" % (edge, off, lateral, h))
    info["measured"] = {"method": "BVHTree.ray_cast sobre la malla montada", "wall_samples": samples,
                        "wall_mismatches": mismatches, "door_clear_height": clear, "passage_free": free,
                        "problems": problems[:20]}


# ==== Medida de la geometría real frente a la planta del núcleo (P3-03) ===========================================
def measure_against_core(geo, info):
    """
    Lanza rayos contra la malla montada, no contra las fórmulas: por cada muro, a 0,3, 1,0 y 1,7 m, cada 0,25 m.
    Donde el núcleo pone muro, la malla debe tapar; en la banda de paso de una puerta (a BODY de cada jamba),
    debe estar libre. Hacia arriba desde el umbral se mide la altura libre real.
    """
    from mathutils.bvhtree import BVHTree
    verts, polys, index = [], [], {}
    for _, pts in geo.polys:
        f = []
        for p in pts:
            key = (round(p.x, 5), round(p.y, 5), round(p.z, 5))
            if key not in index:
                index[key] = len(verts)
                verts.append(Vector(key))
            f.append(index[key])
        polys.append(f)
    tree = BVHTree.FromPolygons(verts, polys)
    W, D = info["footprint"]
    doors = [(d["edge"], d["offset"]) for d in info["doors"]]
    edges = {"x0": (D, Vector((-1, 0, 0))), "x1": (D, Vector((1, 0, 0))), "y0": (W, Vector((0, 1, 0))), "y1": (W, Vector((0, -1, 0)))}

    def wall_point(edge, s):
        if edge == "x0": return Vector((-W / 2.0, D / 2.0 - s, 0.0))
        if edge == "x1": return Vector((W / 2.0, D / 2.0 - s, 0.0))
        if edge == "y0": return Vector((s - W / 2.0, D / 2.0, 0.0))
        return Vector((s - W / 2.0, -D / 2.0, 0.0))

    samples = mismatches = 0
    problems = []
    clear = {}
    for edge, (length, out) in edges.items():
        s = 0.6
        while s <= length - 0.6 + 1e-6:
            gap = None
            for e, off in doors:
                if e == edge and abs(s - off) <= DOOR_W / 2.0 + 0.15:
                    gap = off
            band = gap is not None and abs(s - gap) <= DOOR_W / 2.0 - BODY
            if gap is None or band:
                base = wall_point(edge, s)
                for h in (0.3, 1.0, 1.7):
                    origin = base + out * 1.0 + Vector((0, 0, h))
                    hit = tree.ray_cast(origin, -out, 1.0 + T + 0.05)[0] is not None
                    samples += 1
                    if hit != (gap is None):
                        mismatches += 1
                        problems.append("%s s=%.2f h=%.1f %s" % (edge, s, h, "tapa el paso" if hit else "hueco sin muro"))
                if band:
                    mid = base - out * (T / 2.0) + Vector((0, 0, 0.05))
                    up = tree.ray_cast(mid, Vector((0, 0, 1)), 20.0)
                    z = up[0].z if up[0] is not None else 99.0
                    key = "%s@%g" % (edge, gap)
                    clear[key] = round(min(clear.get(key, 99.0), z), 3)
            s += 0.25
    # Recorrido interior: de puerta a puerta por el eje del zaguán, a 0,3, 1,0 y 1,7 m, libre de toda pieza.
    free = True
    for h in (0.3, 1.0, 1.7):
        for dx in (-(DOOR_W / 2.0 - BODY), 0.0, DOOR_W / 2.0 - BODY):
            o = Vector((dx, -D / 2.0 - 1.0, h))
            if tree.ray_cast(o, Vector((0, 1, 0)), D + 2.0)[0] is not None:
                free = False
                problems.append("zaguán tapado en dx=%.2f h=%.1f" % (dx, h))
    info["measured"] = {"method": "BVHTree.ray_cast sobre la malla montada", "wall_samples": samples,
                        "wall_mismatches": mismatches, "door_clear_height": clear, "passage_free": free,
                        "problems": problems[:20]}


# ==== Conversión a Blender ======================================================================================
def material(name):
    if name in bpy.data.materials:
        return bpy.data.materials[name]
    tex, size, color = MATS[name]
    m = bpy.data.materials.new("Aragon_" + name)
    m.use_nodes = True
    nodes = m.node_tree.nodes
    bsdf = nodes.get("Principled BSDF")
    bsdf.inputs["Roughness"].default_value = 0.9 if name != "agua" else 0.15
    bsdf.inputs["Base Color"].default_value = (*color, 1.0)
    if tex:
        path = os.path.join(RES, tex)
        img = bpy.data.images.load(path, check_existing=True)
        node = nodes.new("ShaderNodeTexImage")
        node.image = img
        m.node_tree.links.new(node.outputs["Color"], bsdf.inputs["Base Color"])
    m.name = name
    return m


def to_object(name, geo, collection, mats=None):
    """Una malla con varias ranuras de material; UV proyectadas por caja a escala real de cada textura."""
    used = mats or sorted({m for m, _ in geo.polys})
    verts, faces, mat_idx = [], [], []
    index = {}
    for mat, pts in geo.polys:
        if mat not in used:
            continue
        f = []
        for p in pts:
            key = (round(p.x, 5), round(p.y, 5), round(p.z, 5), mat)
            if key not in index:
                index[key] = len(verts)
                verts.append(p.copy())
            f.append(index[key])
        faces.append(f)
        mat_idx.append(used.index(mat))
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata([tuple(v) for v in verts], [], faces)
    for i, poly in enumerate(mesh.polygons):
        poly.material_index = mat_idx[i]
    bm = bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bmesh.ops.triangulate(bm, faces=bm.faces, quad_method="BEAUTY", ngon_method="EAR_CLIP")
    uv = bm.loops.layers.uv.new("UVMap")
    for f in bm.faces:
        size = MATS[used[f.material_index]][1]
        n = f.normal
        ax = max(range(3), key=lambda i: abs(n[i]))
        for loop in f.loops:
            co = loop.vert.co
            if ax == 0:
                u, v = co.y, co.z
            elif ax == 1:
                u, v = co.x, co.z
            else:
                u, v = co.x, co.y
            loop[uv].uv = (u / size, v / size)
    bm.to_mesh(mesh)
    bm.free()
    for m in used:
        mesh.materials.append(material(m))
    obj = bpy.data.objects.new(name, mesh)
    collection.objects.link(obj)
    return obj


def split_by_material(name, geo, collection):
    objs = []
    for m in sorted({m for m, _ in geo.polys}):
        objs.append(to_object(name + "_" + m, geo, collection, [m]))
    return objs


def triangles(objs):
    return sum(len(o.data.polygons) for o in objs)


def texture_links(enabled):
    """El FBX va sin texturas: guardaría su ruta absoluta (con el nombre de usuario) y Unity pone las suyas."""
    for m in bpy.data.materials:
        if not m.node_tree:
            continue
        nodes = m.node_tree.nodes
        bsdf = nodes.get("Principled BSDF")
        for node in nodes:
            if node.type != "TEX_IMAGE":
                continue
            for link in list(node.outputs["Color"].links):
                m.node_tree.links.remove(link)
            if enabled and bsdf is not None:
                m.node_tree.links.new(node.outputs["Color"], bsdf.inputs["Base Color"])


def export_fbx(objs, path):
    texture_links(False)
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={"MESH"}, apply_unit_scale=True,
                             apply_scale_options="FBX_SCALE_ALL", bake_space_transform=True, axis_forward="Z", axis_up="Y",
                             mesh_smooth_type="FACE", use_mesh_modifiers=True, path_mode="STRIP", embed_textures=False,
                             add_leaf_bones=False, bake_anim=False, use_metadata=False, use_custom_props=False)
    texture_links(True)


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    lib = bpy.data.collections.new("Modulos")
    scene.collection.children.link(lib)
    pieces = bpy.data.collections.new("Piezas")
    scene.collection.children.link(pieces)

    # Biblioteca de módulos, colocados en fila para verlos en el .blend (no se exportan).
    roof2, _ = mod_tejado_dos_aguas(4, 4, 3, 22)
    library = [
        ("MOD_muro_2m", mod_muro(2, 3.3)), ("MOD_vano_portada", mod_vano_portada(4, 3.3)),
        ("MOD_vano_corral", mod_vano_corral(4, 3.3)), ("MOD_vano_ventana", mod_vano_ventana(2, 3.3)),
        ("MOD_vano_balcon", mod_vano_balcon(2, 2.7, 0.0)), ("MOD_ventanuco", mod_ventanuco(2, 1.0, 0.0)),
        ("MOD_alero_2m", mod_alero(2, 0.3)), ("MOD_esquinal", mod_esquinal(3.3)),
        ("MOD_tejado_dos_aguas", roof2), ("MOD_tejado_un_agua", mod_tejado_un_agua(4, 4, 3.8, 3.0)),
        ("MOD_chimenea", mod_chimenea(0.0)), ("MOD_forjado", mod_forjado(-2, -2, 2, 2, 2.6)),
    ]
    x = -40.0
    for name, geo in library:
        o = to_object(name, geo, lib)
        o.location = (x, 30.0, 0.0)
        x += 6.0

    casa, casa_info = tracked(casa_aragonesa)
    measure_against_core(casa, casa_info)
    print("MEDIDA", json.dumps(casa_info["measured"], ensure_ascii=False))
    pajar, pajar_info = pajar_aragones()
    fuente, fuente_info = fuente_aragonesa()
    casa_objs = split_by_material("CasaAragonesa", casa, pieces)
    pajar_objs = split_by_material("PajarAragones", pajar, pieces)
    fuente_objs = split_by_material("FuenteAragonesa", fuente, pieces)
    # P3-07: variantes montadas con los mismos módulos.
    baja, baja_info = tracked(casa_baja_corral)
    measure_variant(baja, baja_info)
    print("MEDIDA_BAJA", json.dumps(baja_info["measured"], ensure_ascii=False))
    esquina, esquina_info = tracked(casa_esquina)
    measure_variant(esquina, esquina_info)
    print("MEDIDA_ESQUINA", json.dumps(esquina_info["measured"], ensure_ascii=False))
    baja_objs = split_by_material("CasaBajaAragonesa", baja, pieces)
    esquina_objs = split_by_material("CasaEsquinaAragonesa", esquina, pieces)

    # Caras coplanares de distinto material (parpadeaban en el juego): se separan unos milímetros, casa a casa.
    # Después, los acabados (vetas, sillería, tablazón y tejas con relieve) y otra vez un objeto por material.
    from acabados import acabar, separar
    for piezas in (casa_objs, pajar_objs, fuente_objs, baja_objs, esquina_objs):
        despegar(piezas)
        acabar(piezas)
        piezas[:] = separar(piezas)

    os.makedirs(OUT_FBX, exist_ok=True)
    os.makedirs(os.path.dirname(OUT_BLEND), exist_ok=True)
    os.makedirs(OUT_RENDER, exist_ok=True)
    export_fbx(casa_objs, os.path.join(OUT_FBX, "CasaAragonesa.fbx"))
    export_fbx(pajar_objs, os.path.join(OUT_FBX, "PajarAragones.fbx"))
    export_fbx(fuente_objs, os.path.join(OUT_FBX, "FuenteAragonesa.fbx"))
    export_fbx(baja_objs, os.path.join(OUT_FBX, "CasaBajaAragonesa.fbx"))
    export_fbx(esquina_objs, os.path.join(OUT_FBX, "CasaEsquinaAragonesa.fbx"))

    casa_info["triangles"] = triangles(casa_objs)
    pajar_info["triangles"] = triangles(pajar_objs)
    fuente_info["triangles"] = triangles(fuente_objs)
    baja_info["triangles"] = triangles(baja_objs)
    esquina_info["triangles"] = triangles(esquina_objs)
    casa_info["materials"] = sorted({m for m, _ in casa.polys})
    measures = {
        "generator": "tools/blender/casa_aragonesa.py",
        "blender": bpy.app.version_string,
        "units": "metros; x e y del núcleo desde la esquina (X0, Y0) de la huella",
        "core": {"wall_thickness": T, "door_width": DOOR_W, "body_clearance": BODY, "stand_height": STAND, "unity_door_clear": DOOR_CLEAR},
        "module_library": sorted(MODULES),
        "casa_aragonesa": casa_info,
        "pajar_aragones": pajar_info,
        "fuente_aragonesa": fuente_info,
        "casa_baja_corral": baja_info,
        "casa_esquina": esquina_info,
    }
    with open(OUT_JSON, "w", encoding="utf-8", newline="\n") as f:
        json.dump(measures, f, ensure_ascii=False, indent=2)
        f.write("\n")

    # Composición del tramo en el .blend, como en el escenario (solo para verla; no se exporta).
    # Se guarda antes de renderizar: así el .blend no recoge rutas de salida absolutas.
    tramo = layout_street(casa_objs, pajar_objs, fuente_objs)
    scene.render.filepath = "//"
    # libraries.write guarda los datos sin el gestor de ventanas, que recordaría la carpeta del usuario.
    blocks = set(bpy.data.scenes) | set(bpy.data.collections) | set(bpy.data.objects) | set(bpy.data.meshes) \
        | set(bpy.data.materials) | set(i for i in bpy.data.images if i.source == "FILE")
    if os.path.exists(OUT_BLEND):
        os.remove(OUT_BLEND)
    bpy.data.libraries.write(OUT_BLEND, blocks, path_remap="RELATIVE_ALL", compress=False)
    with open(OUT_BLEND, "rb") as f:
        raw = f.read()
    assert os.path.expanduser("~").encode("utf-8") not in raw, "el .blend guarda la carpeta del usuario"
    for o in tramo:
        bpy.data.objects.remove(o, do_unlink=True)

    if RENDER:
        render_all(casa_objs, pajar_objs, fuente_objs)
    print("CASA_ARAGONESA_OK", json.dumps({k: measures[k].get("triangles") for k in ("casa_aragonesa", "pajar_aragones", "fuente_aragonesa", "casa_baja_corral", "casa_esquina")}))


# ==== Tramo de calle y renders ==================================================================================
# Coordenadas del escenario vega_tramo_casa.scenario (núcleo). Blender: X = x, Y = -y.
TRAMO = {
    "pajar_w": (18.0, 12.0), "casa": (26.0, 12.0), "pajar_e": (36.0, 12.0),
    "fuente": (59.4, 22.9),
}


def layout_street(casa_objs, pajar_objs, fuente_objs, copies=True):
    """Coloca la casa, dos pajares y la fuente como en el escenario del tramo. Devuelve los objetos añadidos."""
    added = []
    coll = bpy.data.collections.get("Tramo") or bpy.data.collections.new("Tramo")
    if coll.name not in bpy.context.scene.collection.children:
        bpy.context.scene.collection.children.link(coll)

    def put(objs, x0, y0, w, d, tag):
        for o in objs:
            c = o.copy()
            c.name = tag + "_" + o.name
            c.location = (x0 + w / 2.0, -(y0 + d / 2.0), 0.0)
            coll.objects.link(c)
            added.append(c)

    put(pajar_objs, *TRAMO["pajar_w"], 8, 8, "TramoPajarO")
    put(casa_objs, *TRAMO["casa"], 10, 8, "TramoCasa")
    put(pajar_objs, *TRAMO["pajar_e"], 8, 8, "TramoPajarE")
    put(fuente_objs, *TRAMO["fuente"], 3.2, 1.4, "TramoFuente")
    # Calzada y suelo, solo en el .blend.
    ground = Geo()
    ground.box("suelo", -6, -48, -0.05, 96, 0, 0.0)
    road = Geo()
    road.box("piedra", -6, -26.6, 0.0, 56, -20.6, 0.02)
    road.box("piedra", 54, -31.0, 0.0, 68, -16.0, 0.02)
    for name, geo, mat in (("TramoSuelo", ground, "suelo"), ("TramoCalzada", road, "piedra")):
        added.append(to_object(name, geo, coll, [mat]))
    return added


def camera(name, loc, target, lens=35):
    cam = bpy.data.cameras.new(name)
    cam.lens = lens
    cam.clip_end = 500
    obj = bpy.data.objects.new(name, cam)
    bpy.context.scene.collection.objects.link(obj)
    obj.location = loc
    direction = Vector(target) - Vector(loc)
    obj.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()
    return obj


def render_all(casa_objs, pajar_objs, fuente_objs):
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE"
    scene.render.resolution_x = 1600
    scene.render.resolution_y = 900
    scene.render.image_settings.file_format = "PNG"
    world = bpy.data.worlds.new("Cielo")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.62, 0.72, 0.85, 1.0)
    world.node_tree.nodes["Background"].inputs["Strength"].default_value = 0.9
    scene.world = world
    sun = bpy.data.lights.new("Sol", "SUN")
    sun.energy = 4.0
    sun.angle = math.radians(2.0)
    sun_obj = bpy.data.objects.new("Sol", sun)
    sun_obj.rotation_euler = (math.radians(50), math.radians(10), math.radians(-35))
    scene.collection.objects.link(sun_obj)
    try:
        scene.view_settings.view_transform = "Standard"
    except TypeError:
        pass

    ground = Geo()
    ground.box("suelo", -30, -30, -0.05, 30, 30, 0.0)
    g_obj = to_object("SueloRender", ground, scene.collection, ["suelo"])

    shots = []
    # 1. Casa sola, tres cuartos desde la calle.
    cam = camera("CamCasa", (-11.0, -16.0, 4.2), (0.0, 0.0, 3.6), 30)
    shots.append(("render_casa.png", cam, casa_objs, []))
    # 2. Interior: junto a la puerta del corral, mirando a la portada, a la altura de los ojos (1,62 m).
    cam_i = camera("CamInterior", (0.6, 3.2, 1.62), (0.0, -6.0, 1.2), 16)
    shots.append(("render_interior.png", cam_i, casa_objs, ["luz"]))
    lamp = bpy.data.lights.new("LuzInterior", "POINT")
    lamp.energy = 250.0
    lamp_obj = bpy.data.objects.new("LuzInterior", lamp)
    lamp_obj.location = (0.0, 0.0, 2.6)
    for filename, cam, objs, flags in shots:
        for o in bpy.data.objects:
            if o.type == "MESH":
                o.hide_render = o not in objs and o is not g_obj
        # Luz de apoyo solo para el render del interior: el juego no tiene esta lámpara.
        if "luz" in flags:
            scene.collection.objects.link(lamp_obj)
        scene.camera = cam
        scene.render.filepath = os.path.join(OUT_RENDER, filename)
        bpy.ops.render.render(write_still=True)
        if "luz" in flags:
            scene.collection.objects.unlink(lamp_obj)
    # 3. Tramo de calle con la fuente al fondo.
    for o in bpy.data.objects:
        if o.type == "MESH":
            o.hide_render = True
    added = layout_street(casa_objs, pajar_objs, fuente_objs)
    for o in added:
        o.hide_render = False
    cam_t = camera("CamTramo", (6.0, -24.6, 1.7), (61.0, -23.6, 2.0), 28)
    scene.camera = cam_t
    scene.render.filepath = os.path.join(OUT_RENDER, "render_tramo.png")
    bpy.ops.render.render(write_still=True)
    cam_a = camera("CamTramoAereo", (34.0, -66.0, 30.0), (40.0, -20.0, 0.0), 30)
    scene.camera = cam_a
    scene.render.filepath = os.path.join(OUT_RENDER, "render_tramo_aereo.png")
    bpy.ops.render.render(write_still=True)
    # Se quitan del .blend las copias del render: layout_street las vuelve a añadir al final.
    for o in added:
        bpy.data.objects.remove(o, do_unlink=True)
    bpy.data.objects.remove(g_obj, do_unlink=True)
    for o in bpy.data.objects:
        if o.type == "MESH":
            o.hide_render = False


if __name__ == "__main__":
    main()
