# -*- coding: utf-8 -*-
"""Frente 1936 · Exporta a FBX todo lo necesario para la Galería jugable (sin abrir Unity).

blender -b --factory-startup -P tools/blender/exportar_galeria.py -- <raíz del repositorio> [partes] [grupos de edificios]
partes (coma): soldados,clips,piezas,armas,edificios  (por defecto, todas)

Escribe en game/Assets/Resources/Galeria/:
  Soldados/<clase>.fbx    personajes con el rig de 22 huesos (el objeto del rig se renombra en Unity a Fusilero_Rig)
  Clips/<clip>.fbx        una toma por clip: rig + piezas animadas (las que no salen en el clip, a escala 0)
  Piezas/<lote>_<pieza>.fbx  mallas de las piezas animadas, con el pivote del nodo que mueven los clips
  Armas/<arma>.fbx        cada arma unida en una malla, origen en el disparador, reflejada en X como en los clips
  Edificios/<grupo>__<pieza>.fbx  un FBX por edificio, juego de piezas o muestra montada (los juegos, en filas compactas)
  catalogo_*.txt          índice que lee el juego (armas, familias, clips, eventos, edificios, soldados)
No modifica ningún .blend: abre cada uno, exporta y lo descarta.
"""
import bpy
import math
import os
import sys
import time
from mathutils import Matrix, Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from acabados import acabar  # noqa: E402  (texturas, vetas y tejas)
import soldados_equipo  # noqa: E402  (correas, equipo y ropa por bando)

A = sys.argv[sys.argv.index("--") + 1:]
ROOT = A[0]
PARTS = set((A[1] if len(A) > 1 else "soldados,clips,piezas,armas,edificios").split(","))
SOLO = A[2].split(",") if len(A) > 2 else None  # solo estos grupos de edificios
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
    sin_ruta_personal(path)


def sin_ruta_personal(path):
    """El FBX guarda la ruta absoluta de cada textura, con el nombre de usuario: se tapa con el mismo número de letras
    (el formato lleva las longitudes). Unity encuentra las texturas en la carpeta .fbm de al lado."""
    usuario = os.path.basename(os.path.expanduser("~")).encode()
    with open(path, "rb") as f:
        b = f.read()
    n = b
    for barra in (b"\\", b"/"):
        n = n.replace(b"Users" + barra + usuario, b"Users" + barra + b"_" * len(usuario))
    if n != b:
        with open(path, "wb") as f:
            f.write(n)


def limpiar_fbm(path):
    """Quita de <modelo>.fbm las copias de texturas de exportaciones anteriores (los originales siguen en Resources)."""
    d = path[:-4] + ".fbm"
    if os.path.isdir(d):
        for f in os.listdir(d):
            if f.endswith(".jpg"):
                os.remove(os.path.join(d, f))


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
        soldados_de(rel, grp, None)
    # Las clases que compartían uniforme salen otra vez, vestidas de cada bando.
    for lado in ("Rep_", "Sub_"):
        soldados_de(SOLDIER_FILES[0][0], "Bando", lado)


def soldados_de(rel, grp, lado):
    visten = {v[0]: (k, v[1]) for k, v in soldados_equipo.VARIANTES.items() if lado and k.startswith(lado)}
    if True:
        open_blend(os.path.join(ART, rel))
        fix_materials()
        rigs = [o for o in bpy.data.objects if o.type == "ARMATURE"]
        orig = {r: r.name for r in rigs}
        for i, r in enumerate(rigs):
            r.name = "TMP_RIG_%d" % i
        for r in rigs:
            name0 = orig[r]
            key = name0[:-4] if name0.endswith("_Rig") else name0
            if lado and key not in visten:
                continue
            r.name = "Fusilero_Rig"
            kids = [o for o in bpy.data.objects if o.parent == r and o.type == "MESH" and "_Arma_" not in o.name]
            loc = r.location.copy()
            r.location = (0, 0, 0)
            if r.animation_data:
                r.animation_data.action = None
            for pb in r.pose.bones:
                pb.matrix_basis = Matrix.Identity(4)
            bpy.context.view_layer.update()
            if lado:
                key, ropa = visten[key]
                kids = soldados_equipo.vestir(r, kids, key, ropa, os.path.join(ART, SOLDIER_FILES[1][0]))
                fix_materials()
                name0 = key + "_Rig"
            kids = soldados_equipo.arreglar(r, kids, key)
            acabar(kids, key)
            limpiar_fbm(os.path.join(OUT, "Soldados", key + ".fbx"))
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


# La lanza no estaba modelada con el gatillo en el origen, y la mochila salía flotando junto a la mano.
GATILLO = {"lanzallamas": (0.45, -0.235, 0.10)}
A_LA_ESPALDA = {"Lanzallamas_Depositos"}


def armas():
    for fam, files in FAMILIA.items():
        for rel in files:
            key = os.path.basename(rel)
            open_blend(os.path.join(ART, rel + ".blend"))
            fix_materials()
            ms = [o for o in bpy.data.objects if o.type == "MESH" and not any(c.name == "Render" for c in o.users_collection)
                  and o.name not in ("Suelo", "SueloRev") and o.name not in A_LA_ESPALDA]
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
            if key in GATILLO:
                o.data.transform(Matrix.Translation(-Vector(GATILLO[key])))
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
    ("Edificios_Rurales", ["edificios_rurales/" + n for n in ("escuela_rural", "ermita", "horno_pan", "herreria", "lavadero", "palomar", "bodega_excavada",
                                                              "cuartel_rural", "masada_torre", "transformador", "paridera", "fortin_hormigon")]),
    ("Plaza_Era_Huerta", ["plaza_era_huerta/" + n for n in ("iglesia_campanario", "taberna", "granero", "kit_desniveles", "kit_huerta")]),
    ("Calles_Molino_Ruinas", ["calles_molino_ruinas/" + n for n in ("ayuntamiento_soportales", "molino_agua", "puente_paso_acequia", "kit_calles", "kit_ruinas_tapiales")]),
    ("Interiores_Paisaje", ["interiores_paisaje_rural/" + n for n in ("taller_carpinteria", "kit_interiores_casa", "kit_patios_corrales", "era_campos_secano", "vegetacion_bordes_camino")]),
    ("Estacion_Socorro", ["catalogo_armas_estacion/edificios/" + n for n in ("estacion_rural", "casa_socorro", "kit_estacion")]
     + ["puestos_via_bandos/kit_ferroviario", "puestos_via_bandos/puestos_clase"]),
    ("Utileria_Equipo", ["utileria/utileria_aragonesa", "equipo/equipo_campo", "equipo/equipo_sanitario", "clases_armas_equipo/equipo_clases",
                         "soldados_clases/equipo_ingeniero", "arsenal_herramientas/herramientas/herramientas_zapador",
                         "arsenal_herramientas/herramientas/fortificacion_comunicaciones", "arsenal_herramientas/armas/armas_blancas",
                         "arsenal_herramientas/armas/granadas_explosivos", "arsenal_herramientas/armas/lanzallamas"]),
    ("Soldados_Muestra", ["soldados_clases/muestra_clases", "soldados_clases/uniformes_base", "soldados_clases/cabezas_tocados"]),
]


# Archivos que mezclan varias cosas: cada una sale en su FBX. clave -> prefijos de objeto o colecciones.
PARTIR = {
    "casa_aragonesa": [("casa_aragonesa", "obj", ("CasaAragonesa_",)), ("casa_baja_corral", "obj", ("CasaBajaAragonesa_",)),
                       ("casa_esquina", "obj", ("CasaEsquinaAragonesa_",)), ("pajar_aragones", "obj", ("PajarAragones_",)),
                       ("fuente_aragonesa", "obj", ("FuenteAragonesa_",))],
    "estacion_rural": [("estacion_rural", "col", ("Edificio_Viajeros", "Muestra_Montada", "Muestra_Kit_Estacion")),
                       ("estacion_piezas", "kit", ("Anden_Plataforma", "Anden_Rampa", "Marquesina_Cubierta", "Marquesina_Postes"))],
    "lanzallamas": [("deposito_lanzallamas", "obj", ("Lanzallamas_Depositos",))],
    "cabezas_tocados": [("cabezas_tocados", "col", ("Muestra_Vista",))],
}
# Montajes repetidos de otro archivo: no se vuelven a exportar.
REPETIDAS = {"Muestra_Estacion_Via", "Muestra_Puesto_En_Casa_Socorro"}
EMPAQUETAR = ("kit_", "era_campos", "vegetacion_", "puestos_clase")
SUELTOS = {"Equipo_Oficial_Gorras"}  # colecciones cuyos objetos ocupan el mismo sitio


def empaquetar(cols, ancho=26.0, hueco=1.2):
    """Coloca cada pieza del juego en filas compactas, apoyada en el suelo (antes: una hilera de hasta 100 m)."""
    grupos = []
    for c in cols:
        ms = [o for o in c.objects if o.type == "MESH"]
        grupos += [[o] for o in ms] if c.name in SUELTOS else [ms]
    med = []
    for ms in grupos:
        mn, mx = mesh_dims(ms)
        med.append((ms, mn, mx))
    med.sort(key=lambda t: -(t[2].y - t[1].y))
    x = y = fondo = 0.0
    for ms, mn, mx in med:
        w, d = mx.x - mn.x, mx.y - mn.y
        if x > 0 and x + w > ancho:
            x, y, fondo = 0.0, y + fondo + hueco, 0.0
        mov = Vector((x - mn.x, y - mn.y, -mn.z if mn.z > 0.05 else 0.0))
        dentro = set(ms)
        for o in ms:
            if o.parent not in dentro:
                m = o.matrix_world.copy()
                m.translation += mov
                o.matrix_world = m
        x += w + hueco
        fondo = max(fondo, d)
    bpy.context.view_layer.update()


def hornear(objs):
    """Malla estática en la pose guardada: sin huesos, para que el equipo no se separe del cuerpo."""
    dg = bpy.context.evaluated_depsgraph_get()
    out = []
    for o in [o for o in objs if o.type == "MESH"]:
        ev = o.evaluated_get(dg)
        me = bpy.data.meshes.new_from_object(ev, depsgraph=dg)
        me.transform(ev.matrix_world)
        n = bpy.data.objects.new(o.name + "_fija", me)
        bpy.context.scene.collection.objects.link(n)
        out.append(n)
    bpy.context.view_layer.update()
    return out


def edificios():
    for grp, files in GRUPOS:
        if SOLO and grp not in SOLO:
            continue
        for rel in files:
            path = os.path.join(ART, rel + ".blend")
            if not os.path.exists(path):
                print("FALTA", rel)
                continue
            open_blend(path)
            fix_materials()
            nom = os.path.basename(rel)
            vl = bpy.context.view_layer.objects
            objs = [o for o in bpy.data.objects if o.name in vl and o.type == "MESH" and not any(c.name in ("Render",) for c in o.users_collection)
                    and o.name not in ("Suelo", "SueloRev", "Suelo_Render")]
            cols = [c for c in bpy.data.collections if c.name not in REPETIDAS and c.name != "Render" and any(o in objs for o in c.objects)]
            unidades = []
            if nom in PARTIR:
                for clave, modo, sel in PARTIR[nom]:
                    if modo == "obj":
                        unidades.append((clave, [o for o in objs if o.name.startswith(sel)]))
                        continue
                    cs = [c for c in cols if c.name in sel]
                    if modo == "kit":
                        empaquetar(cs)
                    unidades.append((clave, [o for c in cs for o in c.objects if o in objs]))
            else:
                mues = [c for c in cols if c.name.startswith("Muestra_")]
                piez = [c for c in cols if c not in mues]
                if nom.startswith(EMPAQUETAR) or nom == "equipo_clases":
                    empaquetar(piez, 26.0 if nom != "equipo_clases" else 3.0, 1.2 if nom != "equipo_clases" else 0.3)
                unidades.append((nom, [o for c in piez for o in c.objects if o in objs]))
                unidades += [(c.name.lower(), [o for o in c.objects if o in objs]) for c in mues]
            if grp == "Soldados_Muestra":
                unidades = [(k, hornear(v)) for k, v in unidades]
            for clave, sel in unidades:
                if not sel:
                    print("VACIO", nom, clave)
                    continue
                key = "%s__%s" % (grp, clave)
                acabar(sel, key)
                mn, mx = mesh_dims(sel)
                limpiar_fbm(os.path.join(OUT, "Edificios", key + ".fbx"))
                export(os.path.join(OUT, "Edificios", key + ".fbx"), sel)
                CAT.append("EDIF|%s|%s|%.2f|%.2f|%.2f|%.2f|%.2f|%.2f" % (key, grp, mn.x, mn.y, mn.z, mx.x, mx.y, mx.z))
                print("EDIF", key, len(sel))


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
TIPO = {"soldados": "SOLD", "clips": "CLIP", "piezas": "PIEZA", "armas": "ARMA", "edificios": "EDIF"}


def catalogo():
    """Actualiza solo las líneas exportadas: el juego lee todos los .txt, así que no se crean catálogos parciales sueltos."""
    os.makedirs(OUT, exist_ok=True)
    for p in sorted(PARTS):
        ruta = os.path.join(OUT, "catalogo_clips.txt" if p == "clips" else "catalogo_armas_edificios_piezas_soldados.txt")
        viejas = open(ruta, encoding="utf-8").read().splitlines() if os.path.exists(ruta) else []
        suyas = [x for x in CAT if x.startswith(TIPO[p] + "|")]
        quedan = [x for x in viejas if x and not (x.startswith(TIPO[p] + "|") and (p != "edificios" or not SOLO or x.split("|")[2] in SOLO))]
        lineas = quedan + suyas
        if p == "edificios":  # orden fijo, dé igual qué grupo acabe antes
            orden = [g for g, _ in GRUPOS]
            otras = [x for x in lineas if not x.startswith("EDIF|")]
            lineas = otras + sorted((x for x in lineas if x.startswith("EDIF|")), key=lambda x: orden.index(x.split("|")[2]) if x.split("|")[2] in orden else 99)
        with open(ruta, "w", encoding="utf-8", newline="\n") as fh:
            fh.write("\n".join(lineas) + "\n")
        print("CATALOGO", ruta, len(suyas))


cerrojo = os.path.join(OUT, ".catalogo.lock")  # varios Blender a la vez, uno por grupo
os.makedirs(OUT, exist_ok=True)
for _ in range(600):
    try:
        os.mkdir(cerrojo)
        break
    except FileExistsError:
        time.sleep(0.1)
try:
    catalogo()
finally:
    os.rmdir(cerrojo)
