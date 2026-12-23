# -*- coding: utf-8 -*-
"""Frente 1936 · Retratos de clase y siluetas de armas para la interfaz, renderizados de las mallas reales.

blender -b --factory-startup -P tools/blender/iconos_interfaz.py -- <raíz del repositorio>

Escribe en game/Assets/Resources/UI/:
  Clases/<Clase>.png   soldado de cuerpo entero a tres cuartos, fondo transparente (de muestra_siete_clases.blend)
  Armas/<arma>.png     perfil del arma en blanco liso, fondo transparente (para la ranura de equipo)
  Heroes/<Clase>.png   soldado grande en color (Eevee, luz de recorte), para el menú y el despliegue
  ArmasColor/<arma>.png perfil del arma con sus materiales, para la tarjeta de equipo
  Iconos/<Clase>.png   icono de clase: el objeto típico de la clase en blanco sombreado
Opciones tras la raíz: --solo-armas [clave,clave...] (siluetas y armas en color; todas o solo esas), --solo-retratos, --solo-nuevos (héroes, armas en color e iconos).
No guarda ningún .blend: abre, renderiza y descarta.
"""
import bpy
import math
import os
import sys
from mathutils import Vector

ROOT = sys.argv[sys.argv.index("--") + 1]
ART = os.path.join(ROOT, "art")
OUT = os.path.join(ROOT, "game", "Assets", "Resources", "UI")

# Clase del juego (Records.ClassNames) → soldado de la muestra de clases.
CLASES = {"Fusilero": "Fusilero", "Apoyo": "Apoyo", "Asalto": "Asalto", "Sanitario": "Sanitario",
          "Ingeniero": "Ingeniero", "Francotirador": "Explorador", "Oficial": "Oficial"}
# Arma del juego (Weapon.Name, sin tildes ni espacios) → modelo de art/armas, el mismo que se ve en la mano.
ARMAS = {
    "ametralladora_con_tripode": "armas/ametralladora_pesada",
    "ametralladora_de_cinta": "armas/ametralladora_cinta_ligera",
    "carabina": "armas/carabina_cerrojo_bayoneta",
    "carabina_de_caballeria": "armas/carabina_caballeria",
    "carabina_de_mando": "armas/fusil_cerrojo_corto",
    "carabina_de_palanca": "armas/escopeta_palanca",
    "carabina_de_palanca_corta": "armas/carabina_tigre",
    "carabina_de_pistolete": "armas/carabina_pistolete",
    "carabina_plegable": "armas/carabina_plegable",
    "escopeta_de_corredera": "armas/escopeta_corredera",
    "escopeta_de_dos_canones": "armas/escopeta_dos_canones",
    "escopeta_recortada": "armas/escopeta_recortada",
    "fusil": "armas/fusil_cerrojo_reglamentario",
    "fusil_ametrallador": "armas/fusil_ametrallador",
    "fusil_ametrallador_de_plato": "armas/ametralladora_plato",
    "fusil_ametrallador_lateral": "armas/arma_apoyo_lateral",
    "fusil_con_visor": "armas/fusil_largo_visor",
    "fusil_de_cerrojo_largo": "armas/fusil_cerrojo_antiguo",
    "fusil_de_peine": "armas/fusil_cerrojo_peine",
    "fusil_de_tirador": "armas/fusil_cerrojo_tirador",
    "fusil_pesado": "armas/fusil_antitanque",
    "fusil_semiautomatico": "armas/fusil_semiauto_ancho",
    "lanzallamas": "armas/lanzallamas",
    "mortero": "armas/mortero_ligero",
    "mosqueton": "armas/mosqueton_corto",
    "pistola": "armas/pistola_compacta",
    "subfusil": "armas/subfusil_compacto",
    "subfusil_de_tambor": "armas/subfusil_tambor",
    "subfusil_plegable": "armas/subfusil_plegable",
    "subfusil_tubular": "armas/subfusil_tubular",
}


def preparar(transparente=True):
    sc = bpy.context.scene
    sc.render.engine = "BLENDER_WORKBENCH"
    sc.render.film_transparent = transparente
    sc.render.image_settings.file_format = "PNG"
    sc.render.image_settings.color_mode = "RGBA"
    sc.view_settings.view_transform = "Standard"
    sh = sc.display.shading
    sh.light = "STUDIO"
    sh.color_type = "TEXTURE"
    sh.show_shadows = True
    sh.shadow_intensity = 0.35
    sh.show_cavity = True
    sh.cavity_type = "WORLD"
    sh.show_object_outline = False
    sc.display.light_direction = (0.5, -0.6, 0.65)
    return sc


def camara(sc, centro, direccion, alto, ancho_px, alto_px, margen=1.08):
    cam_data = bpy.data.cameras.new("CamIcono")
    cam_data.type = "ORTHO"
    cam = bpy.data.objects.new("CamIcono", cam_data)
    sc.collection.objects.link(cam)
    d = Vector(direccion).normalized()
    cam.location = centro + d * 20.0
    cam.rotation_euler = (-d).to_track_quat("-Z", "Y").to_euler()
    aspect = ancho_px / alto_px
    cam_data.ortho_scale = alto * margen * max(1.0, aspect)
    cam_data.clip_end = 100.0
    sc.camera = cam
    sc.render.resolution_x = ancho_px
    sc.render.resolution_y = alto_px
    sc.render.resolution_percentage = 100
    return cam


def limites(objs):
    bpy.context.view_layer.update()
    pts = [o.matrix_world @ Vector(c) for o in objs for c in o.bound_box]
    mn = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    mx = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    return mn, mx


def retratos():
    bpy.ops.wm.open_mainfile(filepath=os.path.join(ART, "clases_armas_equipo", "muestra_siete_clases.blend"))
    sc = preparar()
    rigs = {o.name[:-4]: o for o in bpy.data.objects if o.type == "ARMATURE" and o.name.endswith("_Rig")}
    for clase, modelo in CLASES.items():
        rig = rigs.get(modelo)
        if rig is None:
            print("FALTA", modelo)
            continue
        # Solo lo que lleva puesto: piezas deformadas por el rig o colgadas de un hueso; fuera el atrezo del suelo.
        suyos = [o for o in bpy.data.objects if o.type == "MESH" and o.parent == rig
                 and (o.parent_type in ("BONE", "ARMATURE") or any(m.type == "ARMATURE" for m in o.modifiers))]
        for o in bpy.data.objects:
            if o.type == "MESH":
                o.hide_render = o not in suyos
        mn, mx = limites(suyos)
        centro = (mn + mx) / 2
        cam = camara(sc, centro, (0.55, 1.0, 0.12), mx.z - mn.z, 320, 480, 1.04)
        sc.render.filepath = os.path.join(OUT, "Clases", clase + ".png")
        os.makedirs(os.path.dirname(sc.render.filepath), exist_ok=True)
        bpy.context.scene.render.use_stamp_filename = False  # si no, el PNG lleva la ruta del .blend, con el usuario
        bpy.ops.render.render(write_still=True)
        bpy.data.objects.remove(cam)
        print("RETRATO", clase, len(suyos))


def siluetas():
    for clave, rel in ARMAS.items():
        bpy.ops.wm.open_mainfile(filepath=os.path.join(ART, rel + ".blend"))
        sc = preparar()
        sh = sc.display.shading
        sh.light = "FLAT"
        sh.color_type = "SINGLE"
        sh.single_color = (0.92, 0.9, 0.84)
        sh.show_shadows = False
        sh.show_cavity = False
        ms = [o for o in bpy.data.objects if o.type == "MESH" and o.name not in ("Suelo", "SueloRev") and not o.hide_render]
        if not ms:
            continue
        mn, mx = limites(ms)
        centro = (mn + mx) / 2
        largo = mx.y - mn.y
        alto = mx.z - mn.z
        # Perfil derecho (cerrojo a la vista), boca hacia la izquierda de la imagen.
        cam = camara(sc, centro, (1.0, 0.0, 0.0), max(alto, largo * 160 / 512), 512, 160, 1.06)
        sc.render.filepath = os.path.join(OUT, "Armas", clave + ".png")
        os.makedirs(os.path.dirname(sc.render.filepath), exist_ok=True)
        bpy.context.scene.render.use_stamp_filename = False  # si no, el PNG lleva la ruta del .blend, con el usuario
        bpy.ops.render.render(write_still=True)
        print("SILUETA", clave)


# Clase → objeto que la representa en su icono, y giro para que se lea de perfil.
ICONOS = {
    "Fusilero": ("armas/fusil_cerrojo_reglamentario", None, 35),
    "Apoyo": ("clases_armas_equipo/equipo_clases", "Apoyo_Caja_Municion", 0),
    "Asalto": ("clases_armas_equipo/equipo_clases", "Asalto_Granada_Redonda", 0),
    "Sanitario": ("equipo/equipo_sanitario", "Sanitario_Botiquin", 0),
    "Ingeniero": ("soldados_clases/equipo_ingeniero", "Ingeniero_Martillo", 0),
    "Francotirador": ("equipo/equipo_campo", "Campo_Prismaticos", 0),
    "Oficial": ("clases_armas_equipo/equipo_clases", "Oficial_Gorra_Plato", 0),
}


def eevee(sc):
    for motor in ("BLENDER_EEVEE_NEXT", "BLENDER_EEVEE"):
        try:
            sc.render.engine = motor
            break
        except TypeError:
            continue
    sc.render.film_transparent = True
    sc.render.image_settings.file_format = "PNG"
    sc.render.image_settings.color_mode = "RGBA"
    sc.view_settings.view_transform = "Standard"
    sc.view_settings.look = "None"
    try:
        sc.eevee.taa_render_samples = 32
    except AttributeError:
        pass
    if sc.world is None:
        sc.world = bpy.data.worlds.new("MundoIcono")
    sc.world.use_nodes = True
    bg = sc.world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs[0].default_value = (0.32, 0.31, 0.28, 1.0)
        bg.inputs[1].default_value = 0.25
    for o in [o for o in bpy.data.objects if o.type == "LIGHT"]:
        o.hide_render = True


def luz(sc, nombre, tipo, energia, color, direccion, tam=0.0):
    d = bpy.data.lights.new(nombre, tipo)
    d.energy = energia
    d.color = color
    if tipo == "SUN":
        d.angle = math.radians(tam or 3.0)
    o = bpy.data.objects.new(nombre, d)
    sc.collection.objects.link(o)
    v = Vector(direccion).normalized()
    o.rotation_euler = (-v).to_track_quat("-Z", "Y").to_euler()
    return o


def heroes():
    bpy.ops.wm.open_mainfile(filepath=os.path.join(ART, "clases_armas_equipo", "muestra_siete_clases.blend"))
    sc = bpy.context.scene
    eevee(sc)
    # Luz de cartel: principal cálida desde delante-izquierda, recorte frío y fuerte por detrás, relleno bajo.
    luz(sc, "Clave", "SUN", 1.7, (1.0, 0.9, 0.78), (0.9, 1.0, 0.8), 4)
    luz(sc, "Recorte", "SUN", 3.0, (0.75, 0.85, 1.0), (-0.6, -1.0, 0.45), 2)
    luz(sc, "Relleno", "SUN", 0.4, (1.0, 0.75, 0.55), (-0.8, 0.6, -0.2), 10)
    rigs = {o.name[:-4]: o for o in bpy.data.objects if o.type == "ARMATURE" and o.name.endswith("_Rig")}
    for clase, modelo in CLASES.items():
        rig = rigs.get(modelo)
        if rig is None:
            print("FALTA", modelo)
            continue
        suyos = [o for o in bpy.data.objects if o.type == "MESH" and o.parent == rig
                 and (o.parent_type in ("BONE", "ARMATURE") or any(m.type == "ARMATURE" for m in o.modifiers))]
        for o in bpy.data.objects:
            if o.type == "MESH":
                o.hide_render = o not in suyos
        mn, mx = limites(suyos)
        alto = mx.z - mn.z
        centro = Vector(((mn.x + mx.x) / 2, (mn.y + mx.y) / 2, mn.z + alto * 0.5))
        cam_data = bpy.data.cameras.new("CamHeroe")
        cam_data.lens = 70
        cam = bpy.data.objects.new("CamHeroe", cam_data)
        sc.collection.objects.link(cam)
        # Algo por debajo de la cintura y a tres cuartos: el soldado gana presencia, como en un cartel.
        d = Vector((0.5, 1.0, 0.02)).normalized()
        cam.location = centro + d * alto * 2.2 + Vector((0, 0, -alto * 0.1))
        cam.rotation_euler = (centro - cam.location).to_track_quat("-Z", "Y").to_euler()
        sc.camera = cam
        sc.render.resolution_x = 640
        sc.render.resolution_y = 1000
        sc.render.resolution_percentage = 100
        sc.render.filepath = os.path.join(OUT, "Heroes", clase + ".png")
        os.makedirs(os.path.dirname(sc.render.filepath), exist_ok=True)
        bpy.context.scene.render.use_stamp_filename = False  # si no, el PNG lleva la ruta del .blend, con el usuario
        bpy.ops.render.render(write_still=True)
        bpy.data.objects.remove(cam)
        print("HEROE", clase)


def armas_color():
    for clave, rel in ARMAS.items():
        bpy.ops.wm.open_mainfile(filepath=os.path.join(ART, rel + ".blend"))
        sc = bpy.context.scene
        eevee(sc)
        luz(sc, "Clave", "SUN", 2.0, (1.0, 0.93, 0.85), (0.8, -0.3, 1.0), 6)
        luz(sc, "Recorte", "SUN", 1.5, (0.8, 0.88, 1.0), (-0.6, 0.3, 0.8), 3)
        ms = [o for o in bpy.data.objects if o.type == "MESH" and o.name not in ("Suelo", "SueloRev") and not o.hide_render]
        if not ms:
            continue
        mn, mx = limites(ms)
        centro = (mn + mx) / 2
        largo = mx.y - mn.y
        alto = mx.z - mn.z
        camara(sc, centro, (1.0, 0.0, 0.0), max(alto, largo * 200 / 640), 640, 200, 1.06)
        sc.render.filepath = os.path.join(OUT, "ArmasColor", clave + ".png")
        os.makedirs(os.path.dirname(sc.render.filepath), exist_ok=True)
        bpy.context.scene.render.use_stamp_filename = False  # si no, el PNG lleva la ruta del .blend, con el usuario
        bpy.ops.render.render(write_still=True)
        print("ARMA_COLOR", clave)


def iconos():
    for clase, (rel, nombre, giro) in ICONOS.items():
        bpy.ops.wm.open_mainfile(filepath=os.path.join(ART, rel + ".blend"))
        sc = preparar()
        sh = sc.display.shading
        sh.light = "FLAT"
        sh.color_type = "SINGLE"
        sh.single_color = (0.96, 0.95, 0.91)
        sh.show_object_outline = True
        sh.object_outline_color = (0.2, 0.2, 0.2)
        sh.show_shadows = False
        sh.show_cavity = True
        sh.cavity_ridge_factor = 1.0
        sh.cavity_valley_factor = 1.0
        if nombre:
            ms = [o for o in bpy.data.objects if o.name == nombre]
            ms += [o for o in bpy.data.objects if o.type == "MESH" and o.parent in ms]
        else:
            ms = [o for o in bpy.data.objects if o.type == "MESH" and o.name not in ("Suelo", "SueloRev") and not o.hide_render]
        if not ms:
            print("FALTA", clase, nombre)
            continue
        for o in bpy.data.objects:
            if o.type == "MESH":
                o.hide_render = o not in ms
        mn, mx = limites(ms)
        centro = (mn + mx) / 2
        if giro:
            # Arma en diagonal, boca arriba a la derecha.
            d = Vector((1.0, 0.0, 0.0))
            cam = camara(sc, centro, d, (mx - mn).length * 0.72, 160, 160, 1.0)
            cam.rotation_euler.rotate_axis("Z", math.radians(giro))
        else:
            cam = camara(sc, centro, (0.75, -1.0, 0.55), (mx - mn).length, 160, 160, 0.92)
        sc.render.filepath = os.path.join(OUT, "Iconos", clase + ".png")
        os.makedirs(os.path.dirname(sc.render.filepath), exist_ok=True)
        bpy.context.scene.render.use_stamp_filename = False  # si no, el PNG lleva la ruta del .blend, con el usuario
        bpy.ops.render.render(write_still=True)
        print("ICONO", clase)


if "--solo-armas" in sys.argv:
    pedidas = sys.argv[sys.argv.index("--solo-armas") + 1:]
    if pedidas:
        ARMAS = {k: ARMAS[k] for k in pedidas[0].split(",")}
    siluetas()
    armas_color()
elif "--solo-nuevos" in sys.argv:
    heroes()
    armas_color()
    iconos()
else:
    retratos()
    if "--solo-retratos" not in sys.argv:
        siluetas()
        heroes()
        armas_color()
        iconos()
