# -*- coding: utf-8 -*-
"""Frente 1936 · Simula cómo se ven las armas en la mano, con las mismas cuentas que HeldWeapon.cs y FiguraAnimada.cs.

  blender -b --factory-startup -P tools/blender/ver_agarre.py -- <raíz> <salida> primera|tercera [clave,clave…]

«primera» dibuja cada arma apuntando y a la cadera con los dedos de ManoAgarre.cs; «tercera», el soldado con ella
(necesita art/animaciones_soldado; FRENTE_ANIM permite usar otra carpeta). No escribe nada del juego: solo imágenes para revisar.
"""
import math
import os
import re
import sys

import bpy
from mathutils import Matrix, Quaternion, Vector

A = sys.argv[sys.argv.index("--") + 1:]
R, OUT, VISTA = A[:3]
G = R + "/game/Assets"
ANIM = os.environ.get("FRENTE_ANIM", R + "/art/animaciones_soldado")
os.makedirs(OUT, exist_ok=True)


def b(p):
    """Del juego (x derecha, y arriba, z a la boca) a Blender."""
    return Vector((-p[0], -p[2], p[1]))


def vec(s):
    return Vector([float(x) for x in s.split(",")]) if s else None


FAMILIA = {}
for l in open(G + "/Resources/Galeria/catalogo_armas_edificios_piezas_soldados.txt", encoding="utf-8"):
    p = l.split("|")
    if p[0] == "ARMA":
        FAMILIA[p[1]] = p[2]
PUNTOS = {}
for l in open(G + "/Resources/Galeria/catalogo_puntos_armas.txt", encoding="utf-8"):
    p = l.rstrip("\n").split("|")
    if p[0] == "PUNTOS":
        PUNTOS[p[1]] = dict(agarre=p[3], alza=vec(p[4]), der=vec(p[7]), izq=vec(p[8]), apoyo=p[15])
CLAVES = A[3].split(",") if len(A) > 3 else [k for k in PUNTOS if FAMILIA[k] != "fija"]

CS = open(G + "/Scripts/ManoAgarre.cs", encoding="utf-8").read()
FIG = open(G + "/Scripts/FiguraAnimada.cs", encoding="utf-8").read()


def tabla(n):
    t = re.search(n + r" =\s*\{(.*?)\};", CS, re.S).group(1)
    v = [float(x) for x in re.findall(r"(-?[\d.]+)f", t)]
    return [v[i:i + 6] for i in range(0, len(v), 6)]


def punto(n, src=CS):
    return Vector([float(x) for x in re.findall(r"-?[\d.]+(?=f)", re.search(r"\b" + n + r" = new Vector3\((.*?)\)", src).group(1))])


# Las rotaciones de Unity son de mano izquierda: se arman como matrices para no equivocar el signo.
def rx(g):
    c, s = math.cos(math.radians(g)), math.sin(math.radians(g))
    return Matrix(((1, 0, 0), (0, c, -s), (0, s, c)))


def mira(d, up=Vector((0, 1, 0))):
    z = d.normalized()
    x = up.cross(z).normalized()
    return Matrix((x, z.cross(x), z)).transposed()


def material(n, c):
    m = bpy.data.materials.new(n)
    m.diffuse_color = (*c, 1)
    return m


def cubo(centro, giro, medida, mat):
    vs = [b(centro + giro @ Vector([medida[k] * (0.5 if i >> k & 1 else -0.5) for k in range(3)])) for i in range(8)]
    me = bpy.data.meshes.new("c")
    me.from_pydata(vs, [], [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)])
    me.materials.append(mat)
    o = bpy.data.objects.new("c", me)
    bpy.context.scene.collection.objects.link(o)


def codo(s, h, u, l, polo):
    d = h - s
    n = min(max(d.length, 0.01), u + l - 0.001)
    d = d.normalized()
    a = (u * u - l * l + n * n) / (2 * n)
    f = (polo - d * polo.dot(d)).normalized()
    return s + d * a + f * math.sqrt(max(0, u * u - a * a))


def taller(res):
    s = bpy.context.scene
    s.render.engine = "BLENDER_WORKBENCH"
    sh = s.display.shading
    sh.light, sh.color_type, sh.show_cavity = "STUDIO", "MATERIAL", True
    w = bpy.data.worlds.new("w")
    s.world, w.color = w, (0.55, 0.66, 0.8)
    s.view_settings.view_transform = "Standard"
    s.render.resolution_x, s.render.resolution_y = res
    s.render.resolution_percentage = 100
    c = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
    s.collection.objects.link(c)
    s.camera = c
    c.data.sensor_fit, c.data.clip_start = "VERTICAL", 0.03
    return s, c


def foto(s, nombre):
    s.render.filepath = os.path.join(OUT, nombre + ".png")
    bpy.ops.render.render(write_still=True)


def puno(origen, giro, lado, escala, tab, mat):
    for i, f in enumerate(tab):
        if escala > 1 and i == 1:  # la mano de apoyo de la pistola no lleva talón
            continue
        cubo(origen + giro @ (Vector((f[0] * lado, f[1], f[2])) * escala), giro, Vector(f[3:]) * escala, mat)


def primera(k):
    p = PUNTOS[k]
    bpy.ops.wm.open_mainfile(filepath="%s/art/armas/%s.blend" % (R, k))
    s, cam = taller((800, 450))
    piel, tela = material("piel", (0.8, 0.6, 0.47)), material("tela", (0.36, 0.33, 0.2))
    pist = FAMILIA[k] in ("pistola", "revolver")
    giro = rx({"fusil": 38, "puños": 0}.get(p["agarre"], 16))
    puno(p["der"], giro, 1, 1, tabla("Puno"), piel)
    nud, gat = punto("Nudillo"), punto("Gatillo")
    d = giro.transposed() @ (gat - p["der"]) - nud
    n = min(max(d.length, 0.03), 0.085)
    cubo(p["der"] + giro @ (nud + d.normalized() * n / 2), giro @ mira(d), Vector((0.016, 0.017, n)), piel)
    md = p["der"] + giro @ punto("MunecaPuno")
    if p["apoyo"] == "palma":
        oi, gi, e = p["izq"], rx(0), 1
        puno(oi, gi, 1, 1, tabla("Palma"), piel)
        mi = oi + punto("MunecaPalma")
    else:
        e = 1.2 if p["apoyo"] == "pistola" else 1
        oi, gi = (p["der"] + punto("ApoyoPistola"), giro) if e > 1 else (p["izq"], rx(0))
        puno(oi, gi, -1, e, tabla("Puno"), piel)
        m = punto("MunecaPuno")
        mi = oi + gi @ (Vector((-m[0], m[1], m[2])) * e)
    bpy.context.view_layer.update()
    base = set(s.objects)
    al = p["alza"]
    hondo = 0.4 if pist else max(0.13, 0.18 - al.z)
    for vista, off, fov in (("mira", Vector((-al.x, -al.y, hondo)), 45), ("cadera", Vector((0.16, -0.2, 0.34) if pist else (0.15, -0.18, 0.3)), 75)):
        for o in [o for o in s.objects if o not in base]:
            bpy.data.objects.remove(o)
        ojo = -off
        for hombro, mu, polo in ((Vector((0.2, -0.3, -0.06)), md, Vector((0.7, -1, -0.2))), (Vector((-0.18, -0.29, 0.05)), mi, Vector((-0.5, -1, -0.1)))):
            h = hombro + ojo
            c = codo(h, mu, 0.32, 0.3, polo)
            g1, g2 = mira(c - h), mira(mu - c)
            cubo((h + c) / 2, g1, (0.1, 0.095, 0.34), tela)
            cubo(c + (mu - c).normalized() * 0.13, g2, (0.086, 0.08, 0.26), tela)
            cubo(c + (mu - c).normalized() * 0.265, g2, (0.056, 0.05, 0.08), piel)
        cam.location = b(ojo)
        cam.rotation_euler = Vector((0, -1, 0)).to_track_quat("-Z", "Y").to_euler()
        cam.data.angle = math.radians(fov)
        foto(s, k + "_" + vista)


# --- tercera persona ---
NODO = {"fusil": ("Fusil", "Fusil_Mira_Reposo", "02_fusil_cerrojo"), "escopeta": ("Escopeta", "Escopeta_Disparo_Bombeo", "03_familias_armas"),
        "escopeta2": ("Escopeta2", "Escopeta2_Disparo", "03_familias_armas"), "subfusil": ("Subfusil", "Subfusil_Mira", "03_familias_armas"),
        "pistola": ("Pistola", "Pistola_Mira", "03_familias_armas"), "revolver": ("Revolver", "Revolver_Mira", "03_familias_armas"),
        "apoyo": ("Apoyo", "Apoyo_Reposo", "03_familias_armas")}


def accion(o, a):
    o.animation_data_create()
    o.animation_data.action = a
    if a.slots:
        o.animation_data.action_slot = a.slots[0]


def tercera(k):
    p = PUNTOS[k]
    nodo, clip, lote = NODO[FAMILIA[k]]
    bpy.ops.wm.open_mainfile(filepath="%s/%s.blend" % (ANIM, lote))
    s = bpy.context.scene
    rig = [o for o in s.objects if o.type == "ARMATURE"][0]
    accion(rig, bpy.data.actions[clip])
    n = bpy.data.objects[nodo]
    accion(n, bpy.data.actions[clip + "__" + nodo])
    s.frame_set(int(bpy.data.actions[clip].frame_range[0]))
    bpy.context.view_layer.update()
    w = n.matrix_world.copy()
    rig.animation_data.action = None  # si no, al dibujar la animación vuelve a imponer su postura
    n.animation_data.action = None
    for o in list(s.objects):
        if o.type != "MESH" or o.find_armature() != rig and o.parent != rig:
            o.hide_render = o != rig
    with bpy.data.libraries.load("%s/art/armas/%s.blend" % (R, k)) as (de, a):
        a.objects = de.objects
    for o in a.objects:
        s.collection.objects.link(o)
    bpy.context.view_layer.update()
    # Todas a la vez: colocar una pieza antes que su madre la movía dos veces y el bípode salía suelto.
    sitio = {o: w @ o.matrix_world for o in a.objects}
    for o in sorted(a.objects, key=lambda o: o.parent is not None):
        o.matrix_world = sitio[o]
        bpy.context.view_layer.update()
    dep = {"RightHand": p["der"] + punto("PalmaDer", FIG), "LeftHand": (p["izq"]) + punto("PalmaIzq", FIG)}
    for mano, obj in dep.items():
        L = mano[:-4]
        pb = rig.pose.bones
        arriba, abajo, m = pb[L + "UpperArm"], pb[L + "LowerArm"], pb[mano]
        mw = rig.matrix_world
        A0, B0, C0 = (mw @ x.head for x in (arriba, abajo, m))
        eje = mw.to_3x3() @ (m.tail - m.head)
        giro_mano = m.matrix.to_3x3()
        gira = Matrix.Identity(3)
        if mano == "LeftHand" and nodo == "Subfusil" and p["apoyo"] == "palma":
            w3 = w.to_3x3()
            hacia = (w3 @ b(punto("ManoBajoElArma", FIG))).normalized()
            gira = Quaternion(hacia, math.radians(-float(re.search(r"VueltaDeMano = (-?[\d.]+)f", FIG).group(1)))).to_matrix() @ eje.rotation_difference(hacia).to_matrix()
        abierta = mano == "LeftHand" and p["apoyo"] == "palma"
        cerrada = float(re.search((r"ManoAbierta" if abierta else r"ManoCerrada") + r" = ([\d.]+)f", FIG).group(1))
        centro = C0 + gira @ eje * 0.6 * cerrada
        t = C0 + (w @ b(obj) - centro)
        inv = mw.inverted()
        atras = (w.to_3x3() @ b((0, 0, -1))).normalized()
        cl = pb[L + "Shoulder"]
        raiz_c, parado, d = mw @ cl.head, cl.matrix.to_3x3(), A0 - mw @ cl.head
        tope = ((B0 - A0).length + (C0 - B0).length) * 0.995
        entero = d.rotation_difference(t - raiz_c)
        g = 0
        while g <= 30 and (t - A0).length > tope:
            q = Quaternion().slerp(entero, min(1, math.radians(g) / max(entero.angle, 0.017)))
            A0 = raiz_c + q @ d
            i3 = inv.to_3x3()
            cl.matrix = Matrix.Translation(cl.head) @ (i3 @ q.to_matrix() @ i3.inverted() @ parado).to_4x4()
            g += 3
        bpy.context.view_layer.update()
        B0, C1 = mw @ abajo.head, mw @ m.head
        pasos = 0
        while pasos < 16 and (t - A0).length > tope:
            t = t + atras * 0.01
            pasos += 1
        C0, C2 = C1, C0
        e = codo(A0, t, (B0 - A0).length, (C0 - B0).length, B0 - (A0 + C0) / 2)
        antes = {x.name: x.matrix.to_3x3() for x in (arriba, abajo, m)}
        for hueso, d0, d1, pos in ((arriba, B0 - A0, e - A0, A0), (abajo, C0 - B0, t - e, e), (m, None, None, t)):
            q = (inv.to_3x3() @ d0).rotation_difference(inv.to_3x3() @ d1).to_matrix() if d0 else Matrix.Identity(3)
            hueso.matrix = Matrix.Translation(inv @ pos) @ (q @ antes[hueso.name]).to_4x4()
            if hueso == m:
                i3 = inv.to_3x3()
                m.matrix = Matrix.Translation(inv @ pos) @ (i3 @ gira @ i3.inverted() @ giro_mano).to_4x4() @ Matrix.Diagonal((1.12, cerrada, 1.12, 1))
            bpy.context.view_layer.update()
        bpy.context.view_layer.update()
        quedo = w.inverted() @ (mw @ m.head.lerp(m.tail, 0.6))
        print("MANO", k, mano, "hombro", g, "atras cm", pasos, "palma en (%.3f %.3f %.3f) pedido" % (-quedo.x, quedo.z, -quedo.y), [round(x, 3) for x in obj])
    s, cam = taller((520, 520))
    cen = w @ b(Vector((0, -0.02, 0.05)))
    f = (w.to_3x3() @ b((0, 0, 1))).normalized()
    der = (w.to_3x3() @ b((1, 0, 0))).normalized()
    cam.data.angle = math.radians(30)
    for vista, d in (("der", der + f * 0.45 + Vector((0, 0, 0.1))), ("izq", -der + f * 0.45 + Vector((0, 0, 0.1)))):
        cam.location = cen + d.normalized() * 2.0
        cam.rotation_euler = (cen - cam.location).to_track_quat("-Z", "Y").to_euler()
        foto(s, k + "_" + vista)



for clave in CLAVES:
    if VISTA == "primera":
        primera(clave)
    else:
        tercera(clave)
