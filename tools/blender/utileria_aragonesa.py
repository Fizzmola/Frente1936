# -*- coding: utf-8 -*-
"""
P3-06 · Utilería aragonesa low-poly, en Blender sin interfaz. Renders de P3-07 (variantes) y P3-08 (tramo).

Diseño original de Frente 1936. Reutiliza la geometría mínima, los materiales, la exportación FBX y los módulos
de tools/blender/casa_aragonesa.py (se importa, no se copia). Sin recursos externos: la madera usa la textura CC0
que ya está en el repositorio; el resto son colores planos (ver docs/evidence/p3-utileria/RECURSOS.md).

Uso, desde la raíz del repositorio:
    blender.exe -b --factory-startup -P tools/blender/utileria_aragonesa.py -- [--sin-render]

Salida:
    art/utileria/utileria_aragonesa.blend                 las piezas, cada una sobre su huella
    art/utileria/medidas.json                             huella, altura real y cobertura que leen las pruebas
    game/Assets/Resources/UtileriaAragonesa/*.fbx         una por pieza, un objeto por material
    docs/evidence/p3-utileria/render_*.png                renders de Blender (no son capturas de Unity): la utilería
                                                          y, desde P3-07, las variantes de casa de casa_aragonesa.py;
                                                          desde P3-08, el tramo tramo_utileria_aragonesa.scenario

Convenciones: las de casa_aragonesa.py. Metros, Z arriba, origen en el centro de la huella del núcleo y suelo en
z = 0; X_blender = x del núcleo, Y_blender = -y. El ancho de la huella va en X y el fondo en Y.

Cobertura (regla comprobada por las pruebas del núcleo con Simulation.EyeHeight y BodyHeight):
  * 'alta' (orden 'wall'): la pieza mide al menos el cuerpo de un hombre de pie (1,8 m). Tapa la vista.
  * 'baja' (orden 'cover'): entre 0,7 m (el pilón de la fuente) y 0,1 m por debajo de los ojos de pie (1,52 m).
    Protege a quien se agacha detrás y deja ver por encima a quien está de pie.
  * Nada entre 1,52 y 1,8 m: el núcleo no tiene término medio y la pieza mentiría en uno de los dos sentidos.
"""
import bpy
import json
import math
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import casa_aragonesa as ca  # noqa: E402  (módulos, Geo, materiales y exportación compartidos)
from casa_aragonesa import Geo  # noqa: E402
from reparar_modelos import despegar, doble_cara, estirar_sacos  # noqa: E402
from acabados import acabar, separar  # noqa: E402

ARGS = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
RENDER = "--sin-render" not in ARGS

ROOT = ca.ROOT
OUT_DIR = os.path.join(ROOT, "art", "utileria")
OUT_BLEND = os.path.join(OUT_DIR, "utileria_aragonesa.blend")
OUT_JSON = os.path.join(OUT_DIR, "medidas.json")
OUT_FBX = os.path.join(ROOT, "game", "Assets", "Resources", "UtileriaAragonesa")
OUT_RENDER = os.path.join(ROOT, "docs", "evidence", "p3-utileria")

LOW_MIN = 0.7      # el pilón de la fuente de P3-05, la cobertura baja más baja que ya usa el juego
EYE_STAND = 1.62   # Simulation.EyeHeight de pie
STAND = ca.STAND   # Simulation.BodyHeight de pie

# Colores planos nuevos. Sin textura: no hay nada que licenciar.
ca.MATS.update({
    "barro": (None, 1.0, (0.52, 0.26, 0.14)),   # tinajas de barro cocido
    "saco":  (None, 1.0, (0.40, 0.33, 0.22)),   # arpillera
    "lena":  (None, 1.0, (0.55, 0.40, 0.24)),   # testas de leña cortada
})


# ==== Primitivas nuevas (low-poly) ===============================================================================
def cylinder_z(g, mat, cx, cy, z0, z1, r0, r1=None, n=10):
    """Tronco de cono vertical, con tapas."""
    r1 = r0 if r1 is None else r1
    a = [(cx + r0 * math.cos(2 * math.pi * k / n), cy + r0 * math.sin(2 * math.pi * k / n), z0) for k in range(n)]
    b = [(cx + r1 * math.cos(2 * math.pi * k / n), cy + r1 * math.sin(2 * math.pi * k / n), z1) for k in range(n)]
    g.poly(mat, a[::-1])
    g.poly(mat, b)
    for k in range(n):
        j = (k + 1) % n
        g.poly(mat, [a[k], a[j], b[j], b[k]])


def lathe(g, mat, cx, cy, profile, n=10, cap_top=True):
    """Pieza de torno: perfil [(radio, z), ...] de abajo arriba, girado alrededor del eje vertical."""
    rings = [[(cx + r * math.cos(2 * math.pi * k / n), cy + r * math.sin(2 * math.pi * k / n), z) for k in range(n)] for r, z in profile]
    g.poly(mat, rings[0][::-1])
    if cap_top:
        g.poly(mat, rings[-1])
    for lo, hi in zip(rings, rings[1:]):
        for k in range(n):
            j = (k + 1) % n
            g.poly(mat, [lo[k], lo[j], hi[j], hi[k]])


def ring_y(g, mat, cx, cz, r_out, r_in, y0, y1, n=12):
    """Aro en el plano XZ (una rueda), extruido a lo largo de Y."""
    for k in range(n):
        t0, t1 = 2 * math.pi * k / n, 2 * math.pi * (k + 1) / n
        g.prism_xz(mat, [(cx + r_in * math.cos(t0), cz + r_in * math.sin(t0)), (cx + r_out * math.cos(t0), cz + r_out * math.sin(t0)),
                         (cx + r_out * math.cos(t1), cz + r_out * math.sin(t1)), (cx + r_in * math.cos(t1), cz + r_in * math.sin(t1))], y0, y1)


# ==== Piezas ====================================================================================================
def carro():
    """
    Carro de labor de dos ruedas, parado con las varas apoyadas en un caballete. Huella 4,4 × 1,9 m con las varas:
    el núcleo no distingue la vara del cajón, así que toda la huella cuenta como cobertura baja.
    """
    g = Geo()
    axle_x, r = -0.6, 0.7
    # Cajón: suelo de tablas y laterales de 0,55 m.
    bx0, bx1, by = -2.0, 0.9, 0.62
    g.box("madera", bx0, -by, 0.78, bx1, by, 0.86)
    for s in (-1, 1):
        g.box("madera", bx0, s * by - 0.03, 0.86, bx1, s * by + 0.03, 1.38)
        for x in (bx0 + 0.05, -1.25, axle_x, 0.1, bx1 - 0.05):   # telerines
            g.box("madera", x - 0.04, s * by - 0.06, 0.78, x + 0.04, s * by + 0.06, 1.4)
    g.box("madera", bx0, -by, 0.86, bx0 + 0.05, by, 1.2)        # compuerta trasera
    g.box("madera", bx1 - 0.05, -by, 0.86, bx1, by, 1.3)        # frontal
    # Eje y ruedas de radios con llanta de hierro, por fuera del cajón.
    g.box("hierro", axle_x - 0.05, -0.92, r - 0.05, axle_x + 0.05, 0.92, r + 0.05)
    for s in (-1, 1):
        y0, y1 = (0.72, 0.84) if s > 0 else (-0.84, -0.72)
        ring_y(g, "madera", axle_x, r, r - 0.04, r - 0.14, y0, y1)
        ring_y(g, "hierro", axle_x, r, r, r - 0.04, y0 - 0.01, y1 + 0.01)
        g.box("madera", axle_x - 0.12, y0 - 0.03, r - 0.12, axle_x + 0.12, y1 + 0.03, r + 0.12)   # buje
        for k in range(6):
            # Radio: barra de lado a lado del buje a la llanta interior; seis barras dan doce radios.
            t = math.pi * k / 6
            ca_x, ca_z = math.cos(t), math.sin(t)
            nx, nz = -ca_z * 0.03, ca_x * 0.03
            ri = r - 0.13
            quad = [(axle_x - ca_x * ri + nx, r - ca_z * ri + nz), (axle_x + ca_x * ri + nx, r + ca_z * ri + nz),
                    (axle_x + ca_x * ri - nx, r + ca_z * ri - nz), (axle_x - ca_x * ri - nx, r - ca_z * ri - nz)]
            g.prism_xz("madera", quad, y0 + 0.03, y1 - 0.03)
    # Varas hasta la delantera de la huella, sobre un caballete.
    for s in (-1, 1):
        g.box("madera", bx1 - 0.6, s * 0.5 - 0.05, 0.86, 2.2, s * 0.5 + 0.05, 0.96)
    g.box("madera", 1.85, -0.62, 0.0, 1.95, 0.62, 0.86)          # caballete
    g.box("madera", 1.8, -0.62, 0.0, 2.0, -0.5, 0.06)
    g.box("madera", 1.8, 0.5, 0.0, 2.0, 0.62, 0.06)
    return g, {"footprint": [4.4, 1.9], "cover": "baja", "label": "carro de labor de dos ruedas"}


def barriles():
    """Tres barriles de roble con aros de hierro."""
    g = Geo()
    for cx, cy in ((-0.52, -0.22), (0.2, -0.25), (0.5, 0.25)):
        lathe(g, "madera", cx, cy, [(0.27, 0.0), (0.32, 0.24), (0.33, 0.475), (0.32, 0.71), (0.27, 0.95)], n=10)
        for z in (0.1, 0.8):
            cylinder_z(g, "hierro", cx, cy, z, z + 0.05, 0.305 if z < 0.4 else 0.305, n=10)
        cylinder_z(g, "oscuro", cx, cy, 0.95, 0.955, 0.24, n=10)
    return g, {"footprint": [1.8, 1.2], "cover": "baja", "label": "tres barriles"}


def sacos():
    """Pila de sacos de arpillera en tres hiladas, la de arriba retranqueada."""
    g = Geo()
    oct_ = [(0.24 * math.cos(math.pi / 8 + k * math.pi / 4), 0.15 * math.sin(math.pi / 8 + k * math.pi / 4)) for k in range(8)]

    def sack(x0, x1, y, z):
        g.prism_yz("saco", [(y + py, z + 0.15 + pz) for py, pz in oct_], x0, x1)

    for layer, (n, z) in enumerate(((3, 0.0), (3, 0.3), (2, 0.6))):
        width = 0.62
        start = -n * width / 2.0
        rows = (-0.25, 0.25) if layer < 2 else (0.0,)
        for row in rows:
            for i in range(n):
                x0 = start + i * width + 0.02 + (0.1 if layer == 1 else 0.0) - 0.05
                sack(x0, x0 + width - 0.04, row, z)
    return g, {"footprint": [2.0, 1.0], "cover": "baja", "label": "pila de sacos"}


def abrevadero():
    """Abrevadero de piedra, más largo y estrecho que el pilón de la fuente."""
    g = Geo()
    L, W, H, w = 3.0, 0.8, 0.7, 0.16
    x0, x1, y0, y1 = -L / 2.0, L / 2.0, -W / 2.0, W / 2.0
    g.box("sillar", x0, y0, 0.0, x1, y0 + w, H)
    g.box("sillar", x0, y1 - w, 0.0, x1, y1, H)
    g.box("sillar", x0, y0 + w, 0.0, x0 + w, y1 - w, H)
    g.box("sillar", x1 - w, y0 + w, 0.0, x1, y1 - w, H)
    g.box("sillar", x0 + w, y0 + w, 0.0, x1 - w, y1 - w, 0.18)
    g.box("agua", x0 + w, y0 + w, 0.18, x1 - w, y1 - w, H - 0.1)
    g.box("piedra", x0 - 0.0, y0, 0.0, x1, y1, 0.08)
    return g, {"footprint": [3.0, 0.8], "cover": "baja", "label": "abrevadero de piedra"}


def lenera():
    """
    Leñera: pila de leña cortada de 1,85 m entre dos pies derechos, con un tejadillo a un agua (el módulo
    mod_tejado_un_agua de la casa). Mide más que un hombre de pie: cobertura alta.
    """
    g = Geo()
    W, D, top = 2.4, 1.2, 1.85
    # Pila: un bloque de madera con las testas de los leños por delante y por detrás.
    g.box("madera", -1.1, -0.45, 0.0, 1.1, 0.45, top)
    r = 0.13
    rows = int(top / (2 * r * 0.87))
    for row in range(rows):
        z = r + row * 2 * r * 0.87
        shift = 0.0 if row % 2 == 0 else r
        x = -1.1 + r + shift
        while x <= 1.1 - r + 1e-6:
            # Testas planas a 1 cm del bloque, por delante y por detrás: cuatro triángulos cada una.
            hexa = [(x + 0.95 * r * math.cos(math.pi / 6 + k * math.pi / 3), z + 0.95 * r * math.sin(math.pi / 6 + k * math.pi / 3)) for k in range(6)]
            g.poly("lena", [(hx, -0.46, hz) for hx, hz in hexa])
            g.poly("lena", [(hx, 0.46, hz) for hx, hz in hexa[::-1]])
            x += 2 * r
    # Pies derechos y tejadillo.
    for x in (-1.18, 1.1):
        g.box("madera", x, -0.08, 0.0, x + 0.08, 0.08, top + 0.18)
    roof = ca.mod_tejado_un_agua(W - 0.5, D - 0.4, top + 0.25, top + 0.1, ov=0.15, gable_ov=0.2, thick=0.08)
    g.add(roof, ca.place(0.0, 0.0))
    return g, {"footprint": [W, D], "cover": "alta", "label": "leñera con tejadillo"}


def tinajas():
    """Dos tinajas de barro, una con tapa de madera."""
    g = Geo()
    prof = [(0.2, 0.0), (0.32, 0.15), (0.38, 0.45), (0.36, 0.75), (0.26, 0.98), (0.2, 1.04), (0.22, 1.1)]
    for i, (cx, cy) in enumerate(((-0.38, 0.0), (0.4, 0.02))):
        lathe(g, "barro", cx, cy, prof, n=12)
        if i == 0:
            cylinder_z(g, "madera", cx, cy, 1.1, 1.13, 0.25, n=12)
        else:
            cylinder_z(g, "oscuro", cx, cy, 1.1, 1.102, 0.19, n=12)
    return g, {"footprint": [1.6, 0.8], "cover": "baja", "label": "dos tinajas de barro"}


PIECES = [
    # tipo del escenario (dress), nombre del FBX, constructor
    ("carro", "Carro", carro),
    ("barriles", "Barriles", barriles),
    ("sacos", "Sacos", sacos),
    ("abrevadero", "Abrevadero", abrevadero),
    ("lenera", "Lenera", lenera),
    ("tinajas", "Tinajas", tinajas),
]

# Descartados, con el motivo (README): el banco de madera y el poyo de 0,5 m no llegan a la cobertura baja
# mínima y el núcleo no tiene un obstáculo que corte el paso sin proteger.
DISCARDED = {
    "banco": "banco de madera de 0,45 m de asiento: el núcleo no tiene obstáculo que corte el paso sin dar cobertura",
    "poyo": "poyo de piedra de 0,5 m: por debajo de la cobertura baja mínima (0,7 m)",
}


def bbox(geo):
    xs = [p.x for _, pts in geo.polys for p in pts]
    ys = [p.y for _, pts in geo.polys for p in pts]
    zs = [p.z for _, pts in geo.polys for p in pts]
    return min(xs), max(xs), min(ys), max(ys), min(zs), max(zs)


def classify(height):
    if height >= STAND:
        return "alta"
    if LOW_MIN <= height <= EYE_STAND - 0.1:
        return "baja"
    return "ninguna"


def build():
    out = []
    for kind, name, make in PIECES:
        geo, info = make()
        x0, x1, y0, y1, z0, z1 = bbox(geo)
        w, d = info["footprint"]
        assert x0 >= -w / 2.0 - 1e-6 and x1 <= w / 2.0 + 1e-6 and y0 >= -d / 2.0 - 1e-6 and y1 <= d / 2.0 + 1e-6, (kind, x0, x1, y0, y1)
        assert z0 >= -0.03, (kind, z0)
        info["height"] = round(z1, 3)
        info["bbox"] = [round(v, 3) for v in (x0, x1, y0, y1, z0, z1)]
        assert classify(info["height"]) == info["cover"], (kind, z1, info["cover"])
        info["order"] = "wall" if info["cover"] == "alta" else "cover"
        info["fbx"] = "UtileriaAragonesa/" + name
        out.append((kind, name, geo, info))
    return out


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    coll = bpy.data.collections.new("Utileria")
    scene.collection.children.link(coll)
    os.makedirs(OUT_DIR, exist_ok=True)
    os.makedirs(OUT_FBX, exist_ok=True)
    os.makedirs(OUT_RENDER, exist_ok=True)

    pieces = build()
    measures = {
        "generator": "tools/blender/utileria_aragonesa.py",
        "blender": bpy.app.version_string,
        "units": "metros; huella del núcleo centrada en el origen de la pieza (ancho en x, fondo en y)",
        "rule": {"low_min": LOW_MIN, "low_max": round(EYE_STAND - 0.1, 3), "eye_stand": EYE_STAND, "tall_min": STAND},
        "props": {},
        "discarded": DISCARDED,
    }
    objs_by_kind = {}
    # En el .blend, en dos filas y con su huella a la vista: atrás las largas, delante las pequeñas.
    slots = {"carro": (0.0, 3.0), "abrevadero": (6.0, 3.0), "lenera": (11.0, 3.0),
             "barriles": (1.0, -1.0), "sacos": (5.5, -1.0), "tinajas": (10.0, -1.0)}
    for kind, name, geo, info in pieces:
        objs = ca.split_by_material(name, geo, coll)
        estirar_sacos(objs)  # los sacos apoyan unos en otros
        despegar(objs)       # sin caras coplanares que parpadeen
        doble_cara(objs)     # testas de leña visibles por los dos lados
        acabar(objs)         # vetas y texturas nuevas
        objs = separar(objs)
        ca.export_fbx(objs, os.path.join(OUT_FBX, name + ".fbx"))
        info["triangles"] = ca.triangles(objs)
        info["materials"] = sorted({m for m, _ in geo.polys})
        measures["props"][kind] = info
        w, d = info["footprint"]
        sx, sy = slots[kind]
        for o in objs:
            o.location = (sx + w / 2.0, sy, 0.0)
        objs_by_kind[kind] = objs
    with open(OUT_JSON, "w", encoding="utf-8", newline="\n") as f:
        json.dump(measures, f, ensure_ascii=False, indent=2)
        f.write("\n")

    scene.render.filepath = "//"
    blocks = set(bpy.data.scenes) | set(bpy.data.collections) | set(bpy.data.objects) | set(bpy.data.meshes) \
        | set(bpy.data.materials) | set(i for i in bpy.data.images if i.source == "FILE")
    if os.path.exists(OUT_BLEND):
        os.remove(OUT_BLEND)
    bpy.data.libraries.write(OUT_BLEND, blocks, path_remap="RELATIVE_ALL", compress=False)
    with open(OUT_BLEND, "rb") as f:
        assert os.path.expanduser("~").encode("utf-8") not in f.read(), "el .blend guarda la carpeta del usuario"

    if RENDER:
        render(objs_by_kind, 14.0)
    print("UTILERIA_OK", json.dumps({k: v["triangles"] for k, v in measures["props"].items()}))


def render(objs_by_kind, length):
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
    ground.box("suelo", -6, -12, -0.05, length + 6, 12, 0.0)
    ca.to_object("SueloRender", ground, scene.collection, ["suelo"])
    # Un hombre de referencia (1,8 m) junto a las tinajas: caja oscura, no es un modelo del juego.
    ref = Geo()
    ref.box("oscuro", 13.4, -1.2, 0.0, 13.8, -0.8, STAND)
    ca.to_object("Referencia_1_8m", ref, scene.collection, ["oscuro"])
    cam = ca.camera("CamUtileria", (length / 2.0 - 4.0, -13.0, 5.0), (length / 2.0, 1.0, 0.6), 30)
    scene.camera = cam
    scene.render.filepath = os.path.join(OUT_RENDER, "render_utileria.png")
    bpy.ops.render.render(write_still=True)
    render_variantes()
    render_tramo()


SCENARIO = os.path.join(ROOT, "game", "Assets", "StreamingAssets", "Scenarios", "tramo_utileria_aragonesa.scenario")


def render_tramo():
    """
    P3-08: el tramo leído del escenario. Cada 'dress' se coloca en el centro de su huella, girado como en Unity
    (el núcleo gira en sentido antihorario; con Y_blender = -y, en Blender es el giro opuesto). Solo para el render.
    """
    scene = bpy.context.scene
    for o in bpy.data.objects:
        if o.type == "MESH":
            o.hide_render = True
    coll = bpy.data.collections.new("RenderTramo")
    scene.collection.children.link(coll)
    builders = {"aragonesa": ca.casa_aragonesa, "pajar": ca.pajar_aragones, "fuente": ca.fuente_aragonesa,
                "casabaja": ca.casa_baja_corral, "esquina": ca.casa_esquina}
    builders.update({kind: make for kind, _, make in PIECES})
    cache = {}
    ground, road = Geo(), Geo()
    ground.box("suelo", -6, -48, -0.06, 96, 0, -0.01)
    with open(SCENARIO, encoding="utf-8") as f:
        for line in f:
            w = line.split()
            if not w or w[0].startswith("#"):
                continue
            if w[0] == "street":
                ax, ay, bx, by, width = (float(v) for v in w[1:6])
                if ay == by:   # el tramo solo tiene calles rectas este-oeste o norte-sur
                    x0, x1, y0, y1 = min(ax, bx), max(ax, bx), ay - width / 2.0, ay + width / 2.0
                else:
                    x0, x1, y0, y1 = ax - width / 2.0, ax + width / 2.0, min(ay, by), max(ay, by)
                road.box("piedra" if w[6] == "road" else "suelo", x0, -y1, -0.01, x1, -y0, 0.0 if w[6] == "road" else -0.005)
            if w[0] != "dress" or w[1] not in builders:
                continue
            kind = w[1]
            x, y, dw, dd = (float(v) for v in w[2:6])
            turn = float(w[6]) if len(w) > 6 else 0.0
            if kind not in cache:
                cache[kind] = builders[kind]()[0]
            for o in ca.split_by_material("Tramo_" + kind, cache[kind], coll):
                o.location = (x + dw / 2.0, -(y + dd / 2.0), 0.0)
                o.rotation_euler = (0.0, 0.0, math.radians(-turn))
    ca.to_object("TramoSuelo", ground, coll, ["suelo"])
    for m in sorted({m for m, _ in road.polys}):
        ca.to_object("TramoCalle_" + m, road, coll, [m])
    shots = (("render_tramo_utileria.png", (2.0, -26.0, 1.7), (40.0, -21.0, 2.2), 24),        # cámara Calle, algo a la izquierda
             ("render_tramo_utileria_aereo.png", (32.0, -64.0, 32.0), (34.0, -16.0, 0.0), 28),
             ("render_tramo_utileria_corral.png", (14.0, -2.5, 1.7), (14.0, -13.0, 1.5), 40))  # cámara Corral
    for filename, loc, target, lens in shots:
        scene.camera = ca.camera("Cam_" + filename, loc, target, lens)
        scene.render.filepath = os.path.join(OUT_RENDER, filename)
        bpy.ops.render.render(write_still=True)


def render_variantes():
    """P3-07: las dos variantes de casa, montadas por casa_aragonesa.py con sus módulos, lejos de la utilería."""
    scene = bpy.context.scene
    coll = bpy.data.collections.new("RenderVariantes")
    scene.collection.children.link(coll)
    ground = Geo()
    ground.box("suelo", 28, -24, -0.05, 72, 24, 0.0)
    ca.to_object("SueloVariantes", ground, coll, ["suelo"])
    for builder, name, x in ((ca.casa_baja_corral, "CasaBajaAragonesa", 40.0), (ca.casa_esquina, "CasaEsquinaAragonesa", 52.0)):
        geo, _ = builder()
        for o in ca.split_by_material(name, geo, coll):
            o.location = (x, 0.0, 0.0)
    shots = (("render_variantes.png", (66.0, -24.0, 5.0), (46.0, 0.0, 3.0)),          # calle: fachadas y lateral del callejón
             ("render_variantes_corral.png", (30.0, 24.0, 10.0), (41.0, 5.0, 1.0)))   # por detrás: corral y portón
    for filename, loc, target in shots:
        scene.camera = ca.camera("Cam_" + filename, loc, target, 30)
        scene.render.filepath = os.path.join(OUT_RENDER, filename)
        bpy.ops.render.render(write_still=True)


if __name__ == "__main__":
    main()
