# -*- coding: utf-8 -*-
"""Frente 1936 · Retratos de clase y siluetas de armas para la interfaz, renderizados de las mallas reales.

blender -b --factory-startup -P tools/blender/iconos_interfaz.py -- <raíz del repositorio>

Escribe en game/Assets/Resources/UI/:
  Clases/<Clase>.png   soldado de cuerpo entero a tres cuartos, fondo transparente (de muestra_siete_clases.blend)
  Armas/<arma>.png     perfil del arma en blanco liso, fondo transparente (para la ranura de equipo)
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
# Arma del juego (Weapon.Name, sin tildes ni espacios) → modelo de art/.
ARMAS = {
    "pistola": "catalogo_armas_estacion/armas/pistola_compacta",
    "fusil": "arsenal_herramientas/cerrojo/fusil_cerrojo_reglamentario",
    "fusil_ametrallador": "arsenal_herramientas/armas_2/fusil_ametrallador",
    "subfusil": "catalogo_armas_estacion/armas/subfusil_compacto",
    "mosqueton": "arsenal_herramientas/cerrojo/mosqueton_corto",
    "carabina": "equipo/carabina_tigre",
    "fusil_con_visor": "catalogo_armas_estacion/armas/fusil_largo_visor",
    "carabina_de_mando": "clases_armas_equipo/armas/fusil_cerrojo_corto",
    "carabina_de_palanca": "arsenal_herramientas/armas_2/escopeta_palanca",
    "escopeta_de_corredera": "arsenal_herramientas/armas_2/escopeta_corredera",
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
        bpy.ops.render.render(write_still=True)
        print("SILUETA", clave)


retratos()
if "--solo-retratos" not in sys.argv:
    siluetas()
