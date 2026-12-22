# -*- coding: utf-8 -*-
"""Frente 1936 · Exporta a FBX todo lo necesario para la Galería jugable (sin abrir Unity).

blender -b --factory-startup -P tools/blender/exportar_galeria.py -- <raíz del repositorio> [partes]
partes (coma): soldados,clips,piezas,armas,edificios  (por defecto, todas)

Escribe en game/Assets/Resources/Galeria/:
  Soldados/<clase>.fbx    personajes con el rig de 22 huesos (el objeto del rig se renombra en Unity a Fusilero_Rig)
  Clips/<clip>.fbx        una toma por clip: rig + piezas animadas (las que no salen en el clip, a escala 0)
  Piezas/<lote>_<pieza>.fbx  mallas de las piezas animadas, con el pivote del nodo que mueven los clips
  Armas/<arma>.fbx        cada arma unida en una malla, origen en el disparador, reflejada en X como en los clips
  Edificios/<grupo>__<archivo>.fbx  cada .blend de edificios, utilería o equipo, tal cual
  catalogo.txt            índice que lee el juego (armas, familias, clips, eventos, edificios, soldados)
No modifica ningún .blend: abre cada uno, exporta y lo descarta.
"""
import bpy
import math
import os
import sys
from mathutils import Matrix, Vector

A = sys.argv[sys.argv.index("--") + 1:]
ROOT = A[0]
PARTS = set((A[1] if len(A) > 1 else "soldados,clips,piezas,armas,edificios").split(","))
ART = os.path.join(ROOT, "art")
OUT = os.path.join(ROOT, "game", "Assets", "Resources", "Galeria")
ANIM = os.path.join(ART, "animaciones_soldado")
LOTES = ["01_locomocion_posturas", "02_fusil_cerrojo", "03_familias_armas", "04_granadas_reacciones_clases"]
CAT = []

FBX = dict(apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y",
           use_mesh_modifiers=False, mesh_smooth_type="FACE", use_armature_deform_only=True, add_leaf_bones=False,
           primary_bone_axis="Y", secondary_bone_axis="X")


def ensure_dir(p):
    os.makedirs(os.path.dirname(p), exist_ok=True)


def open_blend(path):
    bpy.ops.wm.open_mainfile(filepath=path)
    for lc in walk_layers(bpy.context.view_layer.layer_collection):
        lc.exclude = False
        lc.hide_viewport = False
    for c in bpy.data.collections:
        c.hide_viewport = False
        c.hide_select = False
    for o in bpy.data.objects:
        o.hide_viewport = False
        o.hide_select = False
        try:
            o.hide_set(False)
        except RuntimeError:
            pass


def walk_layers(lc):
    yield lc
    for c in lc.children:
        yield from walk_layers(c)


def fix_materials():
    """El color de la vista (Workbench) pasa a Base Color si el nodo no tiene textura: así llega al FBX."""
    for m in bpy.data.materials:
        if not m.use_nodes or m.node_tree is None:
            m.use_nodes = True
        bsdf = next((n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED"), None)
        if bsdf is None:
            continue
        inp = bsdf.inputs["Base Color"]
        if inp.is_linked:
            continue
        c = tuple(inp.default_value)
        if abs(c[0] - 0.8) < 1e-3 and abs(c[1] - 0.8) < 1e-3 and abs(c[2] - 0.8) < 1e-3:
            inp.default_value = tuple(m.diffuse_color)


def select(objs):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]


def export(path, objs, anim=False, textures=True):
    ensure_dir(path)
    select(objs)
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={"ARMATURE", "MESH", "EMPTY"},
                             bake_anim=anim, bake_anim_use_all_actions=False, bake_anim_use_nla_strips=False,
                             bake_anim_force_startend_keying=True, bake_anim_step=1.0, bake_anim_simplify_factor=0.0,
                             path_mode="COPY" if textures else "AUTO", embed_textures=False, **FBX)


def set_action(o, act):
    o.animation_data_create()
    o.animation_data.action = act
    if act is not None and hasattr(o.animation_data, "action_slot") and act.slots:
        o.animation_data.action_slot = act.slots[0]


def mesh_dims(objs):
    bpy.context.view_layer.update()
    pts = [o.matrix_world @ v.co for o in objs if o.type == "MESH" for v in o.data.vertices]
    if not pts:
        return Vector(), Vector()
    mn = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    mx = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    return mn, mx


# ==== Soldados ===================================================================================================
SOLDIER_FILES = [("clases_armas_equipo/muestra_siete_clases.blend", "Clase"), ("puestos_via_bandos/soldados_bandos.blend", "Bando")]


def soldados():
    for rel, grp in SOLDIER_FILES:
        open_blend(os.path.join(ART, rel))
        fix_materials()
        rigs = [o for o in bpy.data.objects if o.type == "ARMATURE"]
        orig = {r: r.name for r in rigs}
        for i, r in enumerate(rigs):
            r.name = "TMP_RIG_%d" % i
        for r in rigs:
            name0 = orig[r]
            key = name0[:-4] if name0.endswith("_Rig") else name0
            r.name = "Fusilero_Rig"
            kids = [o for o in bpy.data.objects if o.parent == r and o.type == "MESH" and "_Arma_" not in o.name]
            loc = r.location.copy()
            r.location = (0, 0, 0)
            if r.animation_data:
                r.animation_data.action = None
            for pb in r.pose.bones:
                pb.matrix_basis = Matrix.Identity(4)
            bpy.context.view_layer.update()
            export(os.path.join(OUT, "Soldados", key + ".fbx"), [r] + kids)
            r.location = loc
            r.name = "TMP_" + key
            CAT.append("SOLD|%s|%s|%s" % (key, grp, name0))
            print("SOLDADO", key, len(kids), "piezas")


# ==== Clips y piezas ==============================================================================================
def lote_objs():
    rig = [o for o in bpy.data.objects if o.type == "ARMATURE"][0]
    props = [o for o in bpy.data.objects if o.get("atrezo_anim")]
    return rig, props


def clips():
    for lote in LOTES:
        open_blend(os.path.join(ANIM, lote + ".blend"))
        rig, props = lote_objs()
        tiny = bpy.data.meshes.new("nodo")
        tiny.from_pydata([(0, 0, 0), (0.001, 0, 0), (0, 0.001, 0)], [], [(0, 1, 2)])
        for o in props:
            o.data = tiny
        sc = bpy.context.scene
        sc.render.fps = 30
        for act in sorted([a for a in bpy.data.actions if "__" not in a.name], key=lambda a: a.name):
            f0, f1 = (int(round(x)) for x in act.frame_range)
            sc.frame_start, sc.frame_end = f0, f1
            set_action(rig, act)
            temps = []
            for o in props:
                a2 = bpy.data.actions.get("%s__%s" % (act.name, o.name))
                if a2 is not None:
                    set_action(o, a2)
                else:
                    set_action(o, None)
                    o.rotation_mode = "QUATERNION"
                    o.location = (0, 0, 0)
                    o.scale = (0, 0, 0)
                    o.keyframe_insert("scale", frame=f0)
                    o.keyframe_insert("scale", frame=f1)
                    temps.append(o.animation_data.action)
            sc.name = act.name
            export(os.path.join(OUT, "Clips", act.name + ".fbx"), [rig] + props, anim=True, textures=False)
            for t in temps:
                bpy.data.actions.remove(t)
            ev = ",".join("%d:%s" % (m.frame, m.name) for m in sorted(act.pose_markers, key=lambda m: m.frame))
            CAT.append("CLIP|%s|%s|%d|%d|%s|%s|%s" % (act.name, lote, f1 - f0, 1 if act.get("bucle") else 0,
                                                     act.get("capa", "completo"), ev, ";".join(p.name for p in props)))
        print("CLIPS", lote, "listo")


def piezas():
    seen = {}
    for lote in LOTES:
        open_blend(os.path.join(ANIM, lote + ".blend"))
        fix_materials()
        rig, props = lote_objs()
        for o in props:
            set_action(o, None)
            o.location, o.rotation_mode, o.scale = (0, 0, 0), "QUATERNION", (1, 1, 1)
            o.rotation_quaternion = (1, 0, 0, 0)
        bpy.context.view_layer.update()
        for o in props:
            fn = "%s_%s" % (lote[:2], o.name)
            export(os.path.join(OUT, "Piezas", fn + ".fbx"), [o])
            seen[o.name] = seen.get(o.name, []) + [fn]
            CAT.append("PIEZA|%s|%s|%s" % (o.name, lote[:2], fn))
    print("PIEZAS", len(seen), "nodos")


# ==== Armas (una malla por arma) =================================================================================
FAMILIA = {
    "fusil": ["arsenal_herramientas/cerrojo/" + n for n in ("fusil_cerrojo_reglamentario", "fusil_cerrojo_antiguo", "fusil_cerrojo_pistolete",
                                                            "mosqueton_corto", "fusil_cerrojo_tirador", "fusil_cerrojo_milicia",
                                                            "carabina_cerrojo_bayoneta", "fusil_cerrojo_tubular", "fusil_cerrojo_peine")]
             + ["equipo/carabina_tigre", "clases_armas_equipo/armas/fusil_cerrojo_corto", "clases_armas_equipo/armas/fusil_semiauto_ancho",
                "catalogo_armas_estacion/armas/fusil_largo_visor", "arsenal_herramientas/armas/fusil_largo_bayoneta",
                "arsenal_herramientas/armas_2/fusil_cargador_saliente", "arsenal_herramientas/armas_2/carabina_caballeria",
                "arsenal_herramientas/armas_2/carabina_plegable", "arsenal_herramientas/armas/fusil_antitanque"],
    "subfusil": ["catalogo_armas_estacion/armas/subfusil_compacto", "arsenal_herramientas/armas/subfusil_tambor",
                 "arsenal_herramientas/armas_2/subfusil_madera_largo", "arsenal_herramientas/armas_2/subfusil_plegable",
                 "clases_armas_equipo/armas/subfusil_tubular", "arsenal_herramientas/armas_2/carabina_pistolete"],
    "pistola": ["catalogo_armas_estacion/armas/pistola_compacta", "arsenal_herramientas/armas/pistola_bolsillo",
                "arsenal_herramientas/armas/pistola_culata_funda", "arsenal_herramientas/armas/pistola_senales"],
    "revolver": ["catalogo_armas_estacion/armas/revolver_servicio"],
    "escopeta": ["arsenal_herramientas/armas_2/escopeta_corredera", "arsenal_herramientas/armas_2/escopeta_joroba",
                 "arsenal_herramientas/armas_2/escopeta_palanca"],
    "escopeta2": ["catalogo_armas_estacion/armas/escopeta_dos_canones", "arsenal_herramientas/armas_2/escopeta_superpuesta",
                  "arsenal_herramientas/armas/escopeta_recortada", "arsenal_herramientas/armas/escopeta_un_canon"],
    "apoyo": ["catalogo_armas_estacion/armas/arma_apoyo_bipode", "arsenal_herramientas/armas_2/ametralladora_plato",
              "arsenal_herramientas/armas_2/ametralladora_cinta_ligera", "arsenal_herramientas/armas_2/fusil_ametrallador",
              "clases_armas_equipo/armas/arma_apoyo_lateral", "arsenal_herramientas/armas/lanzallamas"],
    "fija": ["arsenal_herramientas/armas/ametralladora_pesada", "arsenal_herramientas/armas/mortero_ligero"],
}


def armas():
    for fam, files in FAMILIA.items():
        for rel in files:
            key = os.path.basename(rel)
            open_blend(os.path.join(ART, rel + ".blend"))
            fix_materials()
            ms = [o for o in bpy.data.objects if o.type == "MESH" and not any(c.name == "Render" for c in o.users_collection)
                  and o.name not in ("Suelo", "SueloRev")]
            bpy.context.view_layer.update()
            for o in ms:
                o.data = o.data.copy()
                o.data.transform(o.matrix_world)
            for o in ms:
                o.parent = None
                o.matrix_world = Matrix.Identity(4)
            select(ms)
            if len(ms) > 1:
                bpy.ops.object.join()
            o = bpy.context.view_layer.objects.active
            o.data.transform(Matrix.Scale(-1, 4, (1, 0, 0)))
            o.data.flip_normals()
            o.name = key
            mn, mx = mesh_dims([o])
            export(os.path.join(OUT, "Armas", key + ".fbx"), [o])
            nice = key.replace("_", " ").capitalize()
            CAT.append("ARMA|%s|%s|%s|%.3f|%.3f" % (key, fam, nice, mx.y - mn.y, mx.z - mn.z))
            print("ARMA", fam, key)


# ==== Edificios, utilería y equipo ===============================================================================
GRUPOS = [
    ("Casas", ["casas/casa_aragonesa", "casas/nuevas/casa_plaza_balcon", "casas/nuevas/casa_escalonada", "casas/nuevas/casa_estrecha_medianeras",
               "casas/pasadizo_labranza_galeria/casa_pasadizo", "casas/pasadizo_labranza_galeria/casa_labranza_L",
               "casas/pasadizo_labranza_galeria/casa_galeria_madera"]),
    ("Plaza_Era_Huerta", ["plaza_era_huerta/" + n for n in ("iglesia_campanario", "taberna", "granero", "kit_desniveles", "kit_huerta")]),
    ("Calles_Molino_Ruinas", ["calles_molino_ruinas/" + n for n in ("ayuntamiento_soportales", "molino_agua", "puente_paso_acequia", "kit_calles", "kit_ruinas_tapiales")]),
    ("Interiores_Paisaje", ["interiores_paisaje_rural/" + n for n in ("taller_carpinteria", "kit_interiores_casa", "kit_patios_corrales", "era_campos_secano", "vegetacion_bordes_camino")]),
    ("Estacion_Socorro", ["catalogo_armas_estacion/edificios/" + n for n in ("estacion_rural", "casa_socorro", "kit_estacion")]
     + ["puestos_via_bandos/kit_ferroviario", "puestos_via_bandos/puestos_clase"]),
    ("Utileria_Equipo", ["utileria/utileria_aragonesa", "equipo/equipo_campo", "equipo/equipo_sanitario", "clases_armas_equipo/equipo_clases",
                         "soldados_clases/equipo_ingeniero", "arsenal_herramientas/herramientas/herramientas_zapador",
                         "arsenal_herramientas/herramientas/fortificacion_comunicaciones", "arsenal_herramientas/armas/armas_blancas",
                         "arsenal_herramientas/armas/granadas_explosivos"]),
    ("Soldados_Muestra", ["soldados_clases/muestra_clases", "soldados_clases/uniformes_base", "soldados_clases/cabezas_tocados"]),
]


def edificios():
    for grp, files in GRUPOS:
        for rel in files:
            path = os.path.join(ART, rel + ".blend")
            if not os.path.exists(path):
                print("FALTA", rel)
                continue
            open_blend(path)
            fix_materials()
            vl = bpy.context.view_layer.objects
            objs = [o for o in bpy.data.objects if o.name in vl and o.type in ("MESH", "ARMATURE") and not any(c.name in ("Render",) for c in o.users_collection)
                    and o.name not in ("Suelo", "SueloRev", "Suelo_Render")]
            for o in objs:
                if o.type == "ARMATURE" and o.animation_data:
                    o.animation_data.action = None
            if not objs:
                continue
            key = "%s__%s" % (grp, os.path.basename(rel))
            mn, mx = mesh_dims(objs)
            export(os.path.join(OUT, "Edificios", key + ".fbx"), objs)
            CAT.append("EDIF|%s|%s|%.2f|%.2f|%.2f|%.2f|%.2f|%.2f" % (key, grp, mn.x, mn.y, mn.z, mx.x, mx.y, mx.z))
            print("EDIF", key, len(objs))


if "soldados" in PARTS:
    soldados()
if "clips" in PARTS:
    clips()
if "piezas" in PARTS:
    piezas()
if "armas" in PARTS:
    armas()
if "edificios" in PARTS:
    edificios()
os.makedirs(OUT, exist_ok=True)
cat_path = os.path.join(OUT, "catalogo_%s.txt" % "_".join(sorted(PARTS)))
with open(cat_path, "w", encoding="utf-8", newline="\n") as fh:
    fh.write("\n".join(CAT) + "\n")
print("CATALOGO", cat_path, len(CAT))
