"""Genera game/Assets/StreamingAssets/Scenarios/comarca_galeria.scenario.

Mapa grande (440 x 300 m) con forma de pueblo de verdad: una calle mayor que se tuerce y se abre en la Plaza,
caminos que salen hacia la estación, la era, la huerta, la masada y la ermita, callejas que los unen, un arroyo al
sur con su puente y la era sobre un altozano. Las casas siguen las calles (escalonadas donde la calle va en diagonal)
y el caserío se rellena por detrás dejando corrales y pasos. Usa todos los modelos de pueblo y paisaje de la galería.
Pueblo ficticio de 1936.

- 'edificio': macizo para el núcleo (tapa, protege y no se entra) con el modelo encima.
- 'decorado': solo se dibuja (empedrados, acequias, puente, arbolado, andén, era); se pisa y se atraviesa.

Giro de los edificios (fachada hacia): 0 sur, 90 este, 180 norte, 270 oeste.

Uso: python -I tools/escenario_comarca_galeria.py
"""
import heapq
import json
import math
import os
import random
import sys

RAIZ = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
CATALOGO = os.path.join(RAIZ, "game", "Assets", "Resources", "Galeria", "catalogo_armas_edificios_piezas_soldados.txt")
SALIDA = os.path.join(RAIZ, "game", "Assets", "StreamingAssets", "Scenarios", "comarca_galeria.scenario")

ANCHO, ALTO = 440.0, 300.0
BASE0, BASE1 = 6.0, 434.0
# Equilibrio: el oeste cruza más casas y llegaba tarde al centro; sale 18 m más adelante. El trazado sigue usando BASE0.
SALIDA0 = 24.0
AZAR = random.Random(1936)

FUERA = ("Utileria_Equipo__equipo_", "Utileria_Equipo__armas_", "Utileria_Equipo__granadas_", "Utileria_Equipo__deposito_",
         "Utileria_Equipo__herramientas_", "Utileria_Equipo__fortificacion_", "Utileria_Equipo__muestra_",
         "Soldados_Muestra__", "Interiores_Paisaje__muestra_cocina", "Interiores_Paisaje__muestra_dormitorio",
         "Interiores_Paisaje__kit_interiores_casa",
         # Muestrarios de piezas sueltas que no se pueden montar tal cual (calles, escaleras, reloj y tablón de pared):
         # puestos enteros parecían un almacén de piezas tiradas.
         "Plaza_Era_Huerta__kit_desniveles", "Calles_Molino_Ruinas__kit_calles", "Estacion_Socorro__kit_estacion")
VECINOS = ["Casas__casa_estrecha_medianeras"] * 4 + ["Casas__casa_aragonesa"] * 3 + [
    "Casas__casa_esquina", "Casas__casa_esquina", "Casas__casa_plaza_balcon", "Casas__casa_galeria_madera",
    "Casas__casa_escalonada", "Casas__casa_labranza_L", "Casas__casa_baja_corral", "Casas__casa_baja_corral",
    "Plaza_Era_Huerta__taberna", "Casas__pajar_aragones"]
OFICIOS = ["Edificios_Rurales__escuela_rural", "Edificios_Rurales__horno_pan", "Interiores_Paisaje__taller_carpinteria",
           "Estacion_Socorro__casa_socorro", "Edificios_Rurales__herreria", "Edificios_Rurales__cuartel_rural",
           "Casas__casa_pasadizo", "Edificios_Rurales__horno_pan", "Casas__casa_pasadizo", "Edificios_Rurales__herreria"]

# ---- Trazado: polilíneas (puntos, ancho, tipo). Cada una es una cadena: sus tramos se recortan en las uniones.
# Los ramales empiezan junto a otra calle; su primer extremo se recorta hasta no pisarla.
MAYOR = ([(-6, 140), (40, 143), (82, 148), (124, 144), (160, 149), (186, 153)], 9.0, "road")
PLAZA_CALLE = ([(186, 153), (234, 153)], 12.0, "plaza")
MAYOR_ESTE = ([(234, 153), (262, 158), (300, 154), (338, 147), (376, 140), (410, 137), (446, 136)], 9.0, "road")
RAMALES = [
    ([(126, 144), (120, 172), (106, 204), (88, 234), (74, 250)], 7.0, "road"),          # a la estación
    ([(272, 158), (290, 186), (316, 210), (340, 224)], 7.0, "road"),                    # subida a la era
    ([(214, 153), (218, 120), (210, 88), (216, 56), (220, 14)], 7.0, "road"),           # a la huerta y el puente
    ([(344, 147), (366, 124), (392, 104)], 6.0, "road"),                                # a la masada
    ([(40, 143), (36, 118), (44, 96)], 5.0, "path"),                                    # a la ermita
    ([(82, 148), (74, 118), (92, 92), (132, 80), (176, 86), (206, 96)], 5.0, "path"),   # calleja del sur-oeste
    ([(160, 149), (168, 178), (196, 196), (238, 196), (258, 186), (266, 176)], 5.0, "path"),  # ronda norte
    ([(250, 156), (258, 124), (290, 104), (322, 108), (354, 128)], 5.0, "path"),        # calleja del sur-este
    ([(300, 154), (306, 128), (300, 112)], 3.5, "path"),                                # callejón
    ([(100, 146), (98, 170), (90, 186)], 3.5, "path"),                                # callejón
    ([(190, 153), (182, 170), (176, 180)], 3.5, "path"),                                # callejón de la Plaza
    ([(348, 146), (356, 176), (344, 198), (328, 210)], 3.5, "path"),                    # callejón del este
    ([(60, 146), (56, 180), (66, 206), (80, 220)], 4.5, "path"),                        # calleja del noroeste
    ([(140, 146), (146, 116), (158, 104)], 3.5, "path"),                                # callejón del sur
    ([(290, 104), (296, 80), (330, 70), (360, 84)], 4.5, "path"),                       # calleja de los corrales
    ([(110, 86), (106, 68), (114, 60), (132, 56), (170, 60)], 4.5, "path"),                        # camino de la bodega
    ([(376, 141), (372, 170), (380, 190)], 3.5, "path"),                                # callejón del frente
    ([(150, 180), (156, 214), (190, 228), (238, 224), (268, 210)], 4.5, "path"),        # calleja alta
    ([(240, 155), (236, 176)], 3.5, "path"),                                            # callejón de la iglesia
]
# Arroyo al sur, de oeste a este, en tramos escalonados (el núcleo solo tiene cauces rectos).
ARROYO = [(0, 32, 140, 8), (140, 36, 130, 8), (270, 28, 170, 8)]
# Puentes del núcleo (cortan el cauce): el de carros en el camino de la huerta y dos pasarelas.
PUENTES = [("bridge", 211.5, 35, 11, 10), ("footbridge", 68, 31, 3, 10), ("footbridge", 330, 27, 3, 10)]
MESAS = [(370, 244, 20, 55, 7), (34, 92, 10, 40, 4)]  # la era en lo alto; las banderas quedan en llano  # la era sobre un altozano y la ermita en un cerrete
SECTORES = [("Estacion", 113, 206, 10), ("Bodega", 124, 100, 10), ("Plaza", 218, 153, 11), ("Huerta", 222, 71, 10),
            ("Era", 316, 200, 10), ("Masada", 320, 100, 10)]  # todas dentro del caserío, lejos de los inicios
# La bandera va en el centro de la plaza (x 186 a 234). El trazado de casas se hizo con 218 y se conserva así.
BANDERA = {"Plaza": (210, 153)}


def medidas():
    m = {}
    with open(CATALOGO, encoding="utf-8") as f:
        for linea in f:
            p = linea.strip().split("|")
            if p[0] == "EDIF" and len(p) >= 9:
                x0, y0, _, x1, y1, _ = (float(v) for v in p[3:9])
                m[p[1]] = (x1 - x0, y1 - y0)
    return m


M = medidas()
COLISIONES = os.path.join(RAIZ, "game", "Assets", "Resources", "Galeria", "colisiones_edificios.txt")


def paredes_modelos():
    """Paredes reales de cada modelo (Unity: Frente 1936 > Galería > Generar colisiones de edificios)."""
    p = {}
    if not os.path.exists(COLISIONES):
        return p
    with open(COLISIONES, encoding="utf-8") as f:
        for linea in f:
            c = linea.strip().split("|")
            if c[0] == "P" and len(c) == 7:
                p.setdefault(c[1], []).append((c[2] == "1",) + tuple(float(v) for v in c[3:7]))
    return p


PAREDES = paredes_modelos()
# Patas de la mesa de amasar que quedan justo delante de la puerta del horno: enganchaban al que entraba.
PAREDES["Edificios_Rurales__horno_pan"] = [p for p in PAREDES["Edificios_Rurales__horno_pan"] if not (not p[0] and 1.3 < p[1] < 1.4)]


def macizos(clave, celda=0.25, minimo=3.0):
    """Lo que el modelo deja hueco sin puerta (tierra de la bodega, base de la torre, cúpula del horno): obra llena."""
    w = PAREDES[clave]
    x0, y0 = min(p[1] for p in w) - 1, min(p[2] for p in w) - 1
    nx, ny = int((max(p[3] for p in w) + 1 - x0) / celda), int((max(p[4] for p in w) + 1 - y0) / celda)
    lleno = [[any(p[1] - 0.3 < x0 + (i + 0.5) * celda < p[3] + 0.3 and p[2] - 0.3 < y0 + (j + 0.5) * celda < p[4] + 0.3 for p in w)
              for i in range(nx)] for j in range(ny)]
    r = []
    for sj in range(ny):
        for si in range(nx):
            if lleno[sj][si]:
                continue
            zona, cola = {(si, sj)}, [(si, sj)]
            lleno[sj][si] = True
            while cola:
                i, j = cola.pop()
                for a, b in ((i + 1, j), (i - 1, j), (i, j + 1), (i, j - 1)):
                    if 0 <= a < nx and 0 <= b < ny and not lleno[b][a]:
                        lleno[b][a] = True
                        zona.add((a, b))
                        cola.append((a, b))
            if (0, 0) in zona or len(zona) * celda * celda < minimo:
                continue
            while zona:
                i, j = min(zona, key=lambda q: (q[1], q[0]))
                a, b = i, j
                while (a + 1, j) in zona:
                    a += 1
                while all((k, b + 1) in zona for k in range(i, a + 1)):
                    b += 1
                zona -= {(u, v) for u in range(i, a + 1) for v in range(j, b + 1)}
                r.append((True,) + tuple(round(v, 2) for v in (x0 + i * celda, y0 + j * celda, x0 + (a + 1) * celda, y0 + (b + 1) * celda)))
    return r


for _c in ("Edificios_Rurales__bodega_excavada", "Plaza_Era_Huerta__iglesia_campanario", "Edificios_Rurales__horno_pan"):
    PAREDES[_c] = PAREDES[_c] + macizos(_c)
with open(os.path.join(RAIZ, "tools", "galeria_techos.json"), encoding="utf-8") as f:  # tools/galeria_fbx.py techos
    TECHOS = json.load(f)


def girar(rect, x0, y0, a, f, giro):
    """Rectángulo del modelo (respecto a su centro) girado como la vista y puesto en su huella: x, y, ancho, fondo."""
    cx, cy = x0 + a / 2, y0 + f / 2
    pts = [(rect[0], rect[1]), (rect[2], rect[3])]
    for _ in range(int(giro) // 90 % 4):
        pts = [(-y, x) for x, y in pts]
    xs, ys = [q[0] for q in pts], [q[1] for q in pts]
    return round(cx + min(xs), 2), round(cy + min(ys), 2), round(max(xs) - min(xs), 2), round(max(ys) - min(ys), 2)


def paredes_de(clave, x0, y0, a, f, giro):
    """Paredes del modelo giradas (antihorario, como la vista) y puestas en el centro de su huella."""
    for alto, *rect in PAREDES.get(clave, []):
        yield (alto,) + girar(rect, x0, y0, a, f, giro)


piezas = []  # (orden, clave, x0, y0, ancho, fondo, giro)
calles = []  # (ax, ay, bx, by, ancho, tipo, union_inicio, union_fin)


# ---- Geometría ------------------------------------------------------------------------------------------------
def cinta(c):
    ax, ay, bx, by, w, _, ji, jf = c
    L = math.hypot(bx - ax, by - ay)
    dx, dy = (bx - ax) / L, (by - ay) / L
    if ji:
        ax, ay = ax + dx * w / 2, ay + dy * w / 2
    if jf:
        bx, by = bx - dx * w / 2, by - dy * w / 2
    sx, sy = -dy * w / 2, dx * w / 2
    return [(ax - sx, ay - sy), (ax + sx, ay + sy), (bx + sx, by + sy), (bx - sx, by - sy)]


def separados(a, b):
    for i in range(len(a)):
        p, q = a[i], a[(i + 1) % len(a)]
        nx, ny = q[1] - p[1], p[0] - q[0]
        if abs(nx) + abs(ny) < 1e-9:
            continue
        pa = [v[0] * nx + v[1] * ny for v in a]
        pb = [v[0] * nx + v[1] * ny for v in b]
        if min(max(pa), max(pb)) - max(min(pa), min(pb)) <= 1e-8:
            return True
    return False


def solapan(a, b):
    return not separados(a, b) and not separados(b, a)


def caja(x0, y0, x1, y1):
    return [(x0, y0), (x1, y0), (x1, y1), (x0, y1)]


def trazar(puntos, w, tipo, recorta_inicio=False):
    pts = list(puntos)
    if recorta_inicio:
        # Acorta el primer tramo hasta que no pise ninguna calle ya trazada.
        (ax, ay), (bx, by) = pts[0], pts[1]
        L = math.hypot(bx - ax, by - ay)
        t = 0.0
        while t < L - 2:
            px, py = ax + (bx - ax) * t / L, ay + (by - ay) * t / L
            prueba = (px, py, bx, by, w, tipo, False, len(pts) > 2)
            if not any(solapan(cinta(prueba), cinta(c)) for c in calles):
                break
            t += 0.25
        pts[0] = (round(px + (bx - ax) / L * 0.3, 2), round(py + (by - ay) / L * 0.3, 2))
    nuevos = []
    for i in range(len(pts) - 1):
        (ax, ay), (bx, by) = pts[i], pts[i + 1]
        nuevos.append((ax, ay, bx, by, w, tipo, i > 0, i + 1 < len(pts) - 1))
    for i in range(len(nuevos)):
        for j in range(i + 1, len(nuevos)):
            if solapan(cinta(nuevos[i]), cinta(nuevos[j])):
                sys.exit("curva demasiado cerrada en %s" % (nuevos[j][:2],))
    for n in nuevos:
        for c in calles:
            if solapan(cinta(n), cinta(c)):
                sys.exit("calles que se pisan: %s y %s" % (n[:4], c[:4]))
    calles.extend(nuevos)


def suelo(x, y):
    """Altura del terreno como la calcula el núcleo (Mesa.At); las mesetas no se solapan."""
    h = 0.0
    for mx, my, top, base, alto in MESAS:
        d = math.hypot(x - mx, y - my)
        if d <= top:
            h = max(h, alto)
        elif d < base:
            t = 1.0 - (d - top) / (base - top)
            h = max(h, alto * t * t * (3.0 - 2.0 * t))
    return h


def desnivel(x0, y0, x1, y1):
    alturas = [suelo(x0 + (x1 - x0) * i / 4, y0 + (y1 - y0) * j / 4) for i in range(5) for j in range(5)]
    return max(alturas) - min(alturas)


DESNIVEL_MAX = 1.0  # una casa no se planta en una cuesta de más de 1 m bajo su huella


# ---- Colocación ------------------------------------------------------------------------------------------------
def huella(clave, giro):
    a, f = M[clave]
    if giro % 180:
        a, f = f, a
    a = a - 0.6 if a > 3 else a
    f = f - 0.6 if f > 3 else f
    return round(a, 2), round(f, 2)


# Sitios de las antiguas filas de muestrario (rincón de la plaza y muelle de la estación): se guardan con su medida
# para que el resto del pueblo salga igual; dentro van piezas sueltas.
RESERVAS = [("decorado", "", 168.0, 157.5, 12.58, 4.88, 0), ("decorado", "", 84.0, 256.0, 8.42, 2.3, 0)]


def en_reserva(x0, y0, x1, y1):
    if x0 < BASE0 + 20 or x1 > BASE1 - 20:
        return True
    for _, sx, sy, r in SECTORES:
        m = r * 0.85 + 1
        if x0 < sx + m and sx - m < x1 and y0 < sy + m and sy - m < y1:
            return True
    for wx, wy, wa, wf in ARROYO:
        if x0 < wx + wa + 1 and wx - 1 < x1 and y0 < wy + wf + 1.5 and wy - 1.5 < y1:
            return True
    if x0 < 236 and 184 < x1 and y0 < 166 and 140 < y1:  # suelo abierto de la Plaza
        return True
    return False


def toca_union(x0, y0, x1, y1, margen):
    """El juego cierra cada unión de dos tramos con un disco de medio ancho (más la orilla en las carreteras)."""
    for ax, ay, bx, by, w, tipo, ji, jf in calles:
        if not jf:
            continue
        r = w / 2 + (0.3 if tipo == "road" else 0.0) + margen
        dx = max(x0 - bx, 0.0, bx - x1)
        dy = max(y0 - by, 0.0, by - y1)
        if math.hypot(dx, dy) < r:
            return True
    return False


def pisa_calle(x0, y0, x1, y1, margen):
    b = caja(x0 - margen, y0 - margen, x1 + margen, y1 + margen)
    return any(solapan(b, cinta(c)) for c in calles) or toca_union(x0, y0, x1, y1, margen)


# Los modelos vuelan 0,3 m sobre su huella y las carreteras llevan 0,28 m de orilla: 0,8 m deja aire entre ambos.
def libre(x0, y0, a, f, holgura=0.0, margen_calle=0.8, reserva=True):
    x1, y1 = x0 + a, y0 + f
    if x0 < 1 or y0 < 1 or x1 > ANCHO - 1 or y1 > ALTO - 1:
        return False
    if reserva and en_reserva(x0, y0, x1, y1):
        return False
    if desnivel(x0, y0, x1, y1) > DESNIVEL_MAX:
        return False
    for o, _, bx, by, ba, bf, _ in RESERVAS + piezas:
        h = holgura if o == "edificio" else 0.5  # los decorados se respetan con medio metro
        if x0 < bx + ba + h and bx < x1 + h and y0 < by + bf + h and by < y1 + h:
            return False
    return not pisa_calle(x0, y0, x1, y1, margen_calle)


def pon(clave, x0, y0, giro=0, orden="edificio"):
    if clave not in M:
        sys.exit("falta en el catálogo: " + clave)
    a, f = huella(clave, giro)
    if orden == "edificio" and not libre(x0, y0, a, f, reserva=False):
        # El sitio pensado roza una calle (al ensanchar el trazado): el hueco libre más cercano, hasta 12 m.
        for r in [i * 0.5 for i in range(1, 25)]:
            hueco = next(((x0 + dx, y0 + dy) for dx, dy in [(r, 0), (-r, 0), (0, r), (0, -r), (r, r), (-r, r), (r, -r), (-r, -r)]
                          if libre(x0 + dx, y0 + dy, a, f, reserva=False)), None)
            if hueco:
                x0, y0 = hueco
                break
        else:
            sys.exit("%s no cabe cerca de %g,%g" % (clave, x0, y0))
    piezas.append((orden, clave, round(x0, 2), round(y0, 2), a, f, giro))
    return a, f


def deco(clave, x0, y0, giro=0):
    a, f = huella(clave, giro)
    for o, c, bx, by, ba, bf, _ in piezas:
        if o == "edificio" and x0 < bx + ba and bx < x0 + a and y0 < by + bf and by < y0 + f:
            sys.exit("el decorado %s pisa %s" % (clave, c))
    if "puente" not in clave and pisa_calle(x0, y0, x0 + a, y0 + f, 0.3):
        sys.exit("el decorado %s pisa una calle en %g,%g" % (clave, x0, y0))
    piezas.append(("decorado", clave, x0, y0, a, f, giro))


# Piezas sueltas de los kits de Blender (cada kit trae sus piezas separadas como un muestrario): medidas en planta
# de la pieza sin girar (x, y) y prefijos de los objetos que la forman. La vista monta solo esos objetos.
KITS = {
    "via": ("Estacion_Socorro__kit_ferroviario", "Via_Recta_6m_", 6.0, 3.6),
    "paso_nivel": ("Estacion_Socorro__kit_ferroviario", "Paso_Nivel_Balasto+Paso_Nivel_Carriles+Paso_Nivel_Traviesas+Paso_Nivel_Tablero", 6.0, 3.6),
    "anden": ("Estacion_Socorro__estacion_piezas", "Anden_Plataforma_4m", 4.0, 3.52),
    "anden_rampa": ("Estacion_Socorro__estacion_piezas", "Anden_Rampa_Extremo", 3.0, 3.45),
    "acequia": ("Plaza_Era_Huerta__kit_huerta", "Huerta_Acequia_Recta", 0.9, 2.0),
    "acequia_curva": ("Plaza_Era_Huerta__kit_huerta", "Huerta_Acequia_Curva", 2.45, 2.45),
    "bancal": ("Plaza_Era_Huerta__kit_huerta", "Huerta_Bancal", 4.0, 2.0),
    "frutal_a": ("Plaza_Era_Huerta__kit_huerta", "Huerta_Arbol_Frutal_A", 2.38, 2.38),
    "frutal_b": ("Plaza_Era_Huerta__kit_huerta", "Huerta_Arbol_Frutal_B", 3.0, 2.88),
    "puente_carros": ("Calles_Molino_Ruinas__puente_paso_acequia", "Puente_Carros_", 8.1, 4.9),
    "pino": ("Interiores_Paisaje__vegetacion_bordes_camino", "Planta_Pino_Copa_Ancha", 6.21, 6.3),
    "olivo": ("Interiores_Paisaje__vegetacion_bordes_camino", "Planta_Olivo", 3.2, 2.47),
    "cipres": ("Interiores_Paisaje__vegetacion_bordes_camino", "Planta_Cipres", 1.5, 1.5),
    "matorral": ("Interiores_Paisaje__vegetacion_bordes_camino", "Planta_Matorral_Redondo", 1.53, 1.15),
    "espino": ("Interiores_Paisaje__vegetacion_bordes_camino", "Planta_Matorral_Espinoso", 0.84, 0.89),
    "hierbas": ("Interiores_Paisaje__vegetacion_bordes_camino", "Planta_Hierbas_Secas", 1.61, 1.17),
    "era": ("Interiores_Paisaje__era_campos_secano", "Era_Era_", 13.36, 13.31),
    "almiar": ("Interiores_Paisaje__era_campos_secano", "Era_Paja_Almiar_Alto", 3.5, 3.33),
    "monton": ("Interiores_Paisaje__era_campos_secano", "Era_Paja_Monton_Bajo", 3.2, 2.28),
    "gavilla": ("Interiores_Paisaje__era_campos_secano", "Era_Gavilla_Grande", 0.67, 0.67),
    "tapial": ("Calles_Molino_Ruinas__kit_ruinas_tapiales", "Ruina_Tapial_Entero", 2.0, 0.46),
    "esquina_caida": ("Calles_Molino_Ruinas__kit_ruinas_tapiales", "Ruina_Esquina_Caida", 3.42, 3.73),
    "escombros_alto": ("Calles_Molino_Ruinas__kit_ruinas_tapiales", "Ruina_Escombros_Alto", 3.4, 2.44),
    "escombros_bajo": ("Calles_Molino_Ruinas__kit_ruinas_tapiales", "Ruina_Escombros_Bajo", 2.29, 1.69),
    "hueco_paso": ("Calles_Molino_Ruinas__kit_ruinas_tapiales", "Ruina_Hueco_Paso", 4.0, 0.88),
    "cobertizo": ("Interiores_Paisaje__kit_patios_corrales", "Patio_Cobertizo_", 4.5, 3.92),
    "abrevadero": ("Utileria_Equipo__utileria_aragonesa", "Abrevadero_", 3.0, 0.8),
    "barriles": ("Utileria_Equipo__utileria_aragonesa", "Barriles_", 1.68, 1.12),
    "carro": ("Utileria_Equipo__utileria_aragonesa", "Carro_", 4.2, 1.84),
    "lenera": ("Utileria_Equipo__utileria_aragonesa", "Lenera_", 2.36, 1.12),
    "sacos": ("Utileria_Equipo__utileria_aragonesa", "Sacos_", 1.92, 0.94),
    "banco": ("Estacion_Socorro__kit_estacion", "Kit_Banco_Anden", 1.8, 0.6),
    "tinajas": ("Utileria_Equipo__utileria_aragonesa", "Tinajas_", 1.54, 0.78),
    "puesto_sanitario": ("Estacion_Socorro__puestos_clase", "Puesto_Sanitario_", 2.06, 2.3),
    "puesto_apoyo": ("Estacion_Socorro__puestos_clase", "Puesto_Apoyo_", 3.45, 1.47),
    "puesto_ingeniero": ("Estacion_Socorro__puestos_clase", "Puesto_Ingeniero_", 1.2, 0.97),
}
paredes_extra = []  # (alto, x, y, ancho, fondo): paredes de piezas sueltas con hueco de paso


def pieza(nombre, cx, cy, giro=0, orden="decorado", comprobar=True, margen_calle=0.3, cadena=False):
    """Pone una pieza suelta de un kit centrada en (cx, cy). Con 'comprobar', solo si el sitio está libre."""
    kit, prefijo, a, f = KITS[nombre]
    if giro % 180:
        a, f = f, a
    x0, y0 = round(cx - a / 2, 2), round(cy - f / 2, 2)
    # En cadena (acequias) se mira sin los extremos: el tramo anterior toca este y los decorados piden medio metro.
    cy0, cf = (y0 + 0.6, f - 1.2) if cadena else (y0, f)
    if comprobar and not libre(x0, cy0, a, cf, holgura=0.3, margen_calle=margen_calle, reserva=False):
        return False
    piezas.append((orden, kit + "#" + prefijo, x0, y0, round(a, 2), round(f, 2), giro))
    return True


def via_y_anden():
    """Vía única de lado a lado por detrás de la estación, con andén elevado y pasos a nivel en las calles."""
    y0 = 290.4
    for i in range(int((ANCHO - 2) / 6)):
        x0 = 1 + 6 * i
        cruce = pisa_calle(x0, y0, x0 + 6, y0 + 3.6, 0.0)
        pieza("paso_nivel" if cruce else "via", x0 + 3, y0 + 1.8, comprobar=False)
    for k in range(4):
        pieza("anden", 49 + 4 * k, 288.4, comprobar=False)
    pieza("anden_rampa", 45.5, 288.4, comprobar=False)
    pieza("anden_rampa", 64.5, 288.4, 180, comprobar=False)


def acequias():
    """Acequias rectas que salen de la orilla norte del arroyo y suben entre los huertos, de 2 en 2 m."""
    for x, largo in [(60, 36), (120, 44), (176, 34), (300, 38), (362, 32)]:
        orilla = next(wy + wf for wx, wy, wa, wf in ARROYO if wx <= x < wx + wa)
        for k in range(int(largo / 2)):
            if not pieza("acequia", x, orilla + 1 + 2 * k, margen_calle=0.5, cadena=True):
                break


# ---- Agua definitiva ----------------------------------------------------------------------------------------------
# El pueblo se reparte con el trazado antiguo (ARROYO y los ramales rectos de acequias()), que solo guarda el sitio:
# así las casas salen donde estaban. Al final se cambia por el cauce continuo y la acequia con toma y desagüe.
# El arroyo entra por el este y sale por el oeste. Baja en escalones de 2 m (el núcleo solo tiene rectángulos), pasa
# pegado al molino y se corta en el azud: aguas arriba el agua va casi a ras de la orilla y entra en la acequia.
AZUD_X = 414
ARROYO_FINAL = [(0, 32, 144, 6), (144, 34, 4, 8), (148, 36, 86, 6), (234, 34, 4, 8), (238, 32, 4, 8),
                (242, 30, 20, 10), (262, 30, 14, 6), (276, 28, AZUD_X - 276, 6), (AZUD_X, 28, 440 - AZUD_X, 6)]
AZUD = ("azud", AZUD_X - 0.6, 27, 1.2, 7)
RED_X, RED_Y = 1.7, 0.5  # la malla de 2 m de la acequia pasa por el eje del canal del molino (259,7, 38,5)
red = []       # [(nombre, [nodos])]: el trazado, para el plano y las pruebas
pasos_agua = []  # (x, y, ancho, fondo): pasos enterrados bajo las calles
partidores = []
codos = []


def tramo(p, q, medio):
    return (min(p[0], q[0]) - medio, min(p[1], q[1]) - medio, max(p[0], q[0]) + medio, max(p[1], q[1]) + medio)


def choca(a, b):
    return a[0] < b[2] and b[0] < a[2] and a[1] < b[3] and b[1] < a[3]


def buscar_acequia(salidas, llega, prohibido):
    """Camino más barato en la malla de 2 m. Cada curva gasta 2 m a cada lado: entre dos curvas hay al menos 4 m."""
    fijos = [(x, y, x + a, y + f) for o, c, x, y, a, f, _ in piezas if o == "edificio" or not (blando(c) or "#Huerta_Acequia" in c)]
    fijos += [tuple(c) for c in corrales] + [(x, y, x + a, y + f) for x, y, a, f in prohibido]
    cintas = [cinta(c) for c in calles]
    memo = {}

    def coste(p, q):
        k = (min(p, q), max(p, q))
        if k not in memo:
            r = tramo(p, q, 0.85)
            v, calle = 1.0, False
            if r[0] < 1 or r[1] < 26 or r[2] > ANCHO - 1 or r[3] > 128 or any(choca(r, f) for f in fijos):
                v = None
            elif any(math.hypot(max(r[0] - x, 0, x - r[2]), max(r[1] - y, 0, y - r[3])) < rr * 0.85 for _, x, y, rr in SECTORES):
                v = None
            elif max(suelo(r[0], r[1]), suelo(r[2], r[3]), suelo(r[0], r[3]), suelo(r[2], r[1])) > 0.01:
                v = None
            else:
                if any(choca(r, (x, y, x + a, y + f)) for _, x, y, a, f in campos):
                    v += 1.0
                # Pegada al arroyo no riega nada: si hay sitio, la acequia se mete en la huerta.
                if any(choca((r[0], r[1] - 6, r[2], r[3]), (x, y, x + a, y + f)) for x, y, a, f in ARROYO):
                    v += 0.8
                b = caja(r[0] + 0.2, r[1] + 0.2, r[2] - 0.2, r[3] - 0.2)
                if any(solapan(b, c) for c in cintas) or bajo_puente(r):
                    v, calle = v + 9.0, True
            memo[k] = (v, calle)
        return memo[k]

    cola, visto, n = [], {}, 0
    for p, d in salidas:
        heapq.heappush(cola, (0.0, n, p, d, 2, None))
        n += 1
    while cola:
        g, _, p, d, recto, padre = heapq.heappop(cola)
        k = (p, d, min(recto, 2))
        if k in visto:
            continue
        visto[k] = padre
        if llega(p, d) and recto >= 1:
            camino = [p]
            while padre:
                camino.append(padre[0])
                padre = visto[padre]
            return camino[::-1]
        for e in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            if e == (-d[0], -d[1]) or (e != d and recto < 2):
                continue
            q = (round(p[0] + 2 * e[0], 2), round(p[1] + 2 * e[1], 2))
            v, calle = coste(p, q)
            if v is None:
                continue
            if e != d:
                antes = (round(p[0] - 2 * d[0], 2), round(p[1] - 2 * d[1], 2))
                if calle or coste(antes, p)[1]:
                    continue  # las calles se cruzan en recto
                if any(choca(caja_codo(p, (-d[0], -d[1]), e), f) for f in fijos):
                    continue
                v += 3.0
            n += 1
            heapq.heappush(cola, (g + v, n, q, e, 1 if e != d else recto + 1, k))
    sys.exit("la acequia no encuentra paso")


def blando(clave):
    """Lo que la acequia puede quitar de en medio: matas, frutales, bancales y aperos sueltos de la orilla."""
    return any(t in clave for t in ("#Planta_", "#Huerta_Arbol", "#Huerta_Bancal", "Utileria_Equipo__utileria_aragonesa#"))


GIRO_CURVA = {frozenset([(0, -1), (-1, 0)]): 0, frozenset([(1, 0), (0, -1)]): 90,
              frozenset([(0, 1), (1, 0)]): 180, frozenset([(-1, 0), (0, 1)]): 270}


def caja_codo(p, a, b):
    """Caja de 2,45 m de un codo en p cuyos brazos salen hacia a y hacia b."""
    cx, cy = p[0] + (a[0] + b[0]) * (2.45 / 2 - 0.45), p[1] + (a[1] + b[1]) * (2.45 / 2 - 0.45)
    return (cx - 1.225, cy - 1.225, cx + 1.225, cy + 1.225)


def bajo_puente(r):
    return any(choca(r, (x - 0.3, y, x + a + 0.3, y + f)) for _, x, y, a, f in PUENTES)


def montar_acequia(nombre, camino):
    """Pone las piezas del camino: rectas de 2 m, codos y pasos enterrados donde cruza una calle."""
    red.append((nombre, camino))
    dirs = [((q[0] - p[0]) / 2, (q[1] - p[1]) / 2) for p, q in zip(camino, camino[1:])]
    dirs = [(round(x), round(y)) for x, y in dirs]
    usado = set()
    for i in range(1, len(dirs)):
        if dirs[i] == dirs[i - 1]:
            continue
        a, b = (-dirs[i - 1][0], -dirs[i - 1][1]), dirs[i]  # hacia dónde salen los dos brazos del codo
        x, y = camino[i]
        q = caja_codo((x, y), a, b)
        codos.append(q)
        pieza("acequia_curva", (q[0] + q[2]) / 2, (q[1] + q[3]) / 2, GIRO_CURVA[frozenset([a, b])], comprobar=False)
        usado |= {i - 1, i}
    paso = None
    for i, d in enumerate(dirs):
        p, q = camino[i], camino[i + 1]
        r = tramo(p, q, 0.55)
        # Bajo una calle o bajo el tablero de una pasarela (llegan más allá de la orilla) va enterrada.
        if i not in usado and (any(solapan(caja(*r), cinta(c)) for c in calles) or toca_union(*r, 0.0) or bajo_puente(r)):
            paso = r if paso is None else (min(paso[0], r[0]), min(paso[1], r[1]), max(paso[2], r[2]), max(paso[3], r[3]))
            continue
        if paso:
            pasos_agua.append(paso)
            paso = None
        if i not in usado:
            pieza("acequia", (p[0] + q[0]) / 2, (p[1] + q[1]) / 2, 90 if d[0] else 0, comprobar=False)
    if paso:
        pasos_agua.append(paso)


def recortar_campos(zonas):
    """Quita de cada cultivo o arboleda las franjas de agua: la parcela queda partida, con margen a cada lado."""
    for z in zonas:
        nuevos = []
        for t, x, y, a, f in campos:
            x1, y1 = x + a, y + f
            if not choca((x, y, x1, y1), z):
                nuevos.append((t, x, y, a, f))
                continue
            minimo = 1.9 if t in ("trees", "beds") else 5.0
            if z[2] - z[0] > z[3] - z[1]:
                trozos = [(x, y, x1, z[1]), (x, z[3], x1, y1), (x, y, z[0], y1), (z[2], y, x1, y1)]
            else:
                trozos = [(x, y, z[0], y1), (z[2], y, x1, y1), (x, y, x1, z[1]), (x, z[3], x1, y1)]
            hechos = []
            for q in trozos:
                q = tuple(round(v, 1) for v in q)
                if q[2] - q[0] >= minimo and q[3] - q[1] >= minimo and not any(choca(q, h) for h in hechos):
                    hechos.append(q)
            nuevos += [(t, q[0], q[1], round(q[2] - q[0], 1), round(q[3] - q[1], 1)) for q in hechos]
        campos[:] = nuevos


zonas_agua = []


def agua_definitiva():
    global ARROYO
    ARROYO = ARROYO_FINAL
    # El puente de carros se centra en el cauce nuevo, un metro más al norte: deja sitio a la acequia en la orilla sur.
    PUENTES[0] = ("bridge", 211.5, 35, 11, 8)
    piezas[:] = [p[:3] + (round(p[3] - 1, 2),) + p[4:] if "#Puente_Carros_" in p[1] else p for p in piezas if "#Huerta_Acequia" not in p[1]]
    cauces = [(x, y, a, f) for x, y, a, f in ARROYO]
    xs = [round(RED_X + 2 * i, 2) for i in range(220)]
    # Delante de la boca del molino se guarda sitio para su ramal.
    # Madre: de la toma, justo encima del azud, al desagüe en el tramo bajo del arroyo.
    # La orilla sur está en y=34 aguas arriba y en y=38 abajo; el primer y el último tramo cuelgan sobre el agua.
    salidas = [((x, 34.5), (0, 1)) for x in xs if AZUD_X + 1.5 < x < AZUD_X + 5]
    madre = buscar_acequia(salidas, lambda p, d: d == (0, -1) and p[1] == 38.5 and 6 < p[0] < 30, [(x, y, a, f - 0.5) for x, y, a, f in cauces] + [(260, 36, 12, 10)])
    madre = [(madre[0][0], 32.5)] + madre + [(madre[-1][0], 36.5)]
    montar_acequia("madre", madre)
    # Ramal del molino: sale de un tramo recto de la madre y entra por la boca este del canal, donde está la compuerta.
    rectos = {madre[i]: (round((madre[i][0] - madre[i - 1][0]) / 2), round((madre[i][1] - madre[i - 1][1]) / 2))
              for i in range(3, len(madre) - 3) if len({(round(madre[j + 1][0] - madre[j][0]), round(madre[j + 1][1] - madre[j][1])) for j in range(i - 2, i + 2)}) == 1}
    boca = (259.7, 38.5)
    # Se busca del molino hacia la madre y se da la vuelta: la llegada es cualquier recto, de través.
    sin_madre = [(min(p[0], q[0]), min(p[1], q[1]), abs(p[0] - q[0]) or 0.1, abs(p[1] - q[1]) or 0.1)
                 for p, q in zip(madre, madre[1:]) if p not in rectos and q not in rectos]
    ramal = buscar_acequia([((261.7, 38.5), (1, 0))], lambda p, d: p in rectos and d[0] * rectos[p][0] + d[1] * rectos[p][1] == 0, sin_madre +
                           [c for c in cauces if c[0] not in (242, 262)])[::-1] + [boca]
    montar_acequia("molino", ramal)
    partidores.append((round(ramal[0][0] - 0.8, 2), round(ramal[0][1] - 0.8, 2), 1.6, 1.6))
    zonas = [tramo(p, q, 1.2) for c in (madre, ramal) for p, q in juntar(c)]
    zonas += [(x - 0.5, y - 0.5, x + a + 0.5, y + f + 0.5) for x, y, a, f in ARROYO]
    recortar_campos(zonas + codos)
    zonas_agua.extend(zonas + codos)
    estrechas = [tramo(p, q, 0.6) for c in (madre, ramal) for p, q in juntar(c)] + zonas[-len(ARROYO):]
    piezas[:] = [p for p in piezas if not (blando(p[1]) and any(choca((p[2], p[3], p[2] + p[4], p[3] + p[5]), z) for z in estrechas))]
    print("acequia madre: %d m, ramal del molino: %d m, %d pasos bajo calles" % (2 * len(madre) - 2, 2 * len(ramal) - 2, len(pasos_agua)))


def juntar(camino):
    """Tramos rectos del camino, de esquina a esquina."""
    r, a = [], camino[0]
    for i in range(1, len(camino) - 1):
        p, q, s = camino[i - 1], camino[i], camino[i + 1]
        if (q[0] - p[0], q[1] - p[1]) != (s[0] - q[0], s[1] - q[1]) and abs((q[0] - p[0]) * (s[1] - q[1]) - (q[1] - p[1]) * (s[0] - q[0])) > 0.01:
            r.append((a, q))
            a = q
    return r + [(a, camino[-1])]


def matas(x0, y0, ancho, fondo, cuantas):
    """Arbolado variado repartido al azar en un rectángulo, sin filas de muestrario."""
    surtido = ["pino", "olivo", "olivo", "cipres", "matorral", "matorral", "espino", "hierbas"]
    puestas = 0
    for _ in range(cuantas * 8):
        if puestas >= cuantas:
            break
        if pieza(AZAR.choice(surtido), AZAR.uniform(x0, x0 + ancho), AZAR.uniform(y0, y0 + fondo), AZAR.choice((0, 90, 180, 270))):
            puestas += 1


def atrezo():
    """Utillaje suelto arrimado a las fachadas: carros, barriles, sacos, tinajas, leñeras y abrevaderos."""
    cuantos = {"carro": 14, "barriles": 30, "sacos": 26, "tinajas": 22, "lenera": 18, "abrevadero": 8}
    tramos = [c for c in calles if math.hypot(c[2] - c[0], c[3] - c[1]) > 6]
    for nombre, n in cuantos.items():
        puestas = 0
        for _ in range(n * 60):
            if puestas >= n:
                break
            ax, ay, bx, by, w = AZAR.choice(tramos)[:5]
            L = math.hypot(bx - ax, by - ay)
            dx, dy = (bx - ax) / L, (by - ay) / L
            lado = AZAR.choice((1, -1))
            nx, ny = -dy * lado, dx * lado
            giro = 0 if abs(dx) >= abs(dy) else 90
            a, f = KITS[nombre][2:4]
            if giro:
                a, f = f, a
            fondo = (a * abs(nx) + f * abs(ny)) / 2  # medio fondo medido hacia la fachada
            t = AZAR.uniform(3, L - 3)
            d = w / 2 + 0.45 + fondo
            if pieza(nombre, ax + dx * t + nx * d, ay + dy * t + ny * d, giro + (180 if AZAR.random() < 0.5 else 0)):
                puestas += 1


PARAPETOS = [(190, 164, 3, 1.2), (232, 142, 1.2, 3), (104, 210, 4, 1), (118, 198, 1, 4), (116, 104, 4, 1),
             (130, 92, 1, 4), (206, 76, 4, 1), (222, 66, 1, 4), (306, 208, 4, 1), (320, 196, 1, 4),
             (320, 104, 4, 1), (334, 92, 1, 4)]
SACOS = [(204, 160), (108, 200), (126, 94), (218, 78), (310, 200), (332, 106)]
# Lo que se ve en cada barrio además del utillaje común: dice de qué vive su gente. Con dado propio, para que añadir
# o quitar piezas no mueva ni una casa ni una cobertura.
OFICIO_BARRIO = {
    "Estacion": [("banco", 7), ("sacos", 8), ("barriles", 5), ("carro", 3), ("cipres", 3)],
    "Bodega": [("barriles", 10), ("tinajas", 9), ("carro", 3), ("espino", 5)],
    "Plaza": [("banco", 9), ("cipres", 4), ("tinajas", 5), ("olivo", 2)],
    "Huerta": [("frutal_a", 6), ("frutal_b", 5), ("tinajas", 4), ("sacos", 4), ("matorral", 6)],
    "Era": [("gavilla", 16), ("monton", 4), ("carro", 4), ("hierbas", 8)],
    "Masada": [("lenera", 7), ("abrevadero", 3), ("espino", 8), ("hierbas", 6), ("olivo", 3)],
}


def atrezo_barrios():
    dado = random.Random(1905)
    puestas = 0
    for nombre, lista in OFICIO_BARRIO.items():
        cerca = [c for c in calles if math.hypot(c[2] - c[0], c[3] - c[1]) > 6 and
                 min(SECTORES, key=lambda s: math.hypot((c[0] + c[2]) / 2 - s[1], (c[1] + c[3]) / 2 - s[2]))[0] == nombre]
        for clave, n in lista:
            for _ in range(n * 50):
                if not n:
                    break
                ax, ay, bx, by, w = dado.choice(cerca)[:5]
                L = math.hypot(bx - ax, by - ay)
                dx, dy = (bx - ax) / L, (by - ay) / L
                lado = dado.choice((1, -1))
                nx, ny = -dy * lado, dx * lado
                giro = 0 if abs(dx) >= abs(dy) else 90
                a, f = KITS[clave][2:4]
                if giro:
                    a, f = f, a
                # Lo que da sombra o abulta, más apartado de la calzada: ni tapa la calle ni la cámara.
                d = w / 2 + (1.4 if clave in ("olivo", "frutal_a", "frutal_b", "cipres") else 0.4) + (a * abs(nx) + f * abs(ny)) / 2 + dado.uniform(0, 0.8)
                t = dado.uniform(2, L - 2)
                x, y = ax + dx * t + nx * d, ay + dy * t + ny * d
                if clave == "banco":
                    giro += 180 if (ny if giro == 0 else -nx) > 0 else 0
                x0, y0 = x - a / 2, y - f / 2
                # Alrededor de las banderas mandan las coberturas.
                if any(math.hypot(x - s[1], y - s[2]) < s[3] + 5 for s in SECTORES) or math.hypot(x - 210, y - 153) < 14:
                    continue
                if any(q[0] - 3 < x < q[0] + q[2] + 3 and q[1] - 3 < y < q[1] + q[3] + 3 for q in PARAPETOS + [s + (1, 2) for s in SACOS]):
                    continue
                if any(solapan(caja(q[0], q[1], q[0] + q[2], q[1] + q[3]), caja(x0, y0, x0 + a, y0 + f)) for q in tapias):
                    continue
                if any(choca((x0, y0, x0 + a, y0 + f), z) for z in zonas_agua):
                    continue
                if pieza(clave, x, y, giro):
                    puestas += 1
                    n -= 1
    print("atrezo de barrio: %d piezas" % puestas)


def junto_a(clave, nombre):
    """Pone una pieza lo más cerca posible del primer edificio 'clave' ya colocado (anillos de 0,5 m)."""
    b = next(((x0, y0, a, f) for o, c, x0, y0, a, f, g in piezas if c == clave), None)
    if b is None:
        return False
    x0, y0, a, f = b
    pa, pf = KITS[nombre][2:4]
    for r in [i * 0.5 for i in range(0, 40)]:
        for cx, cy in [(x0 - pa / 2 - 0.5 - r, y0 + f / 2), (x0 + a + pa / 2 + 0.5 + r, y0 + f / 2),
                       (x0 + a / 2, y0 - pf / 2 - 0.5 - r), (x0 + a / 2, y0 + f + pf / 2 + 0.5 + r)]:
            if pieza(nombre, cx, cy):
                return True
    return False


def ruina(x, y, giro=0):
    """Casa arruinada de 8 x 6 m montada con las piezas del kit: tapiales, esquina caída, hueco de paso y escombros."""
    def at(px, py):
        k = int(giro) // 90 % 4
        for _ in range(k):
            px, py = -py, px
        return x + px, y + py
    def g(extra=0):
        return (giro + extra) % 360
    # Muros macizos: el núcleo los trata como edificios pequeños; el hueco de paso, como decorado con sus jambas.
    for px, py, nombre, extra in [(-2, 3, "tapial", 0), (2, 3, "tapial", 0), (4, -1, "tapial", 90), (4, 1.2, "tapial", 90)]:
        cx, cy = at(px, py)
        pieza(nombre, cx, cy, g(extra), orden="edificio", comprobar=False)
    cx, cy = at(-2.8, 0.6)
    pieza("esquina_caida", cx, cy, g(), orden="edificio", comprobar=False)
    cx, cy = at(0, -3)
    pieza("hueco_paso", cx, cy, g(), comprobar=False)
    for px in (-1.5, 1.5):
        jx, jy = at(px, -3)
        a, f = (1.0, 0.44) if giro % 180 == 0 else (0.44, 1.0)
        paredes_extra.append((True, round(jx - a / 2, 2), round(jy - f / 2, 2), a, f))
    cx, cy = at(0.8, 0.4)
    pieza("escombros_alto", cx, cy, g(), comprobar=False)
    cx, cy = at(6.2, -2.6)
    pieza("escombros_bajo", cx, cy, g(), comprobar=False)


def sitio_ruina(x, y):
    """Primer hueco libre para una ruina de 14 x 10 m cerca de (x, y)."""
    for r in [i * 1.0 for i in range(0, 20)]:
        for dx, dy in [(0, 0), (r, 0), (-r, 0), (0, r), (0, -r), (r, r), (-r, -r), (r, -r), (-r, r)]:
            if libre(x + dx - 5, y + dy - 5, 13, 10, holgura=0.5, reserva=False):
                return x + dx, y + dy
    sys.exit("sin sitio para la ruina junto a %g,%g" % (x, y))


def cerca(clave, x0, y0, giro=0, orden="edificio"):
    """Busca el hueco libre más próximo (en pasos de 0,5 m) cuando el sitio pensado roza una calle."""
    a, f = huella(clave, giro)
    for r in [i * 0.5 for i in range(0, 41)]:
        for dx, dy in [(0, 0)] if r == 0 else [(r, 0), (-r, 0), (0, r), (0, -r), (r, r), (-r, r), (r, -r), (-r, -r)]:
            x, y = x0 + dx, y0 + dy
            if libre(x, y, a, f, reserva=False) if orden == "edificio" else (
                    libre(x, y, a, f, margen_calle=0.3, reserva=False)):
                return (pon if orden == "edificio" else deco)(clave, x, y, giro)
    sys.exit("%s no cabe cerca de %g,%g" % (clave, x0, y0))


class Turno:
    """Reparte casas: un oficio de vez en cuando y, el resto, vecinos al azar."""

    def __init__(self):
        self.n = 0
        self.oficios = list(OFICIOS)

    def siguiente(self):
        self.n += 1
        if self.n % 6 == 0 and self.oficios:
            return self.oficios.pop(0)
        return AZAR.choice(VECINOS)

    def devuelve(self, clave):
        if clave in OFICIOS:
            self.oficios.insert(0, clave)


TURNO = Turno()


def giro_hacia(fx, fy):
    """Giro cardinal más cercano a una fachada que mira hacia (fx, fy)."""
    ang = math.degrees(math.atan2(fx, -fy)) % 360  # 0 = sur, 90 = este
    return int(round(ang / 90.0)) % 4 * 90


def fachadas(c):
    """Casas a los dos lados de un tramo, de cara a la calle; escalonadas si el tramo va en diagonal."""
    ax, ay, bx, by, w = c[:5]
    L = math.hypot(bx - ax, by - ay)
    dx, dy = (bx - ax) / L, (by - ay) / L
    for lado in (1, -1):
        nx, ny = -dy * lado, dx * lado
        giro = giro_hacia(-nx, -ny)
        t, seguidas, fallos = 1.5, 0, 0
        while t < L - 1.5 and fallos < 40:
            clave = TURNO.siguiente()
            a, f = huella(clave, giro)
            en, ed = (a * abs(nx) + f * abs(ny)) / 2, (a * abs(dx) + f * abs(dy)) / 2
            if t + 2 * ed > L:
                TURNO.devuelve(clave)
                fallos += 1
                t += 1.0
                continue
            retr = w / 2 + 0.9 + AZAR.choice((0.0, 0.0, 0.4, 0.9, 1.5))
            cx = ax + dx * (t + ed) + nx * (retr + en)
            cy = ay + dy * (t + ed) + ny * (retr + en)
            if libre(cx - a / 2, cy - f / 2, a, f):
                pon(clave, cx - a / 2, cy - f / 2, giro)
                seguidas += 1
                fallos = 0
                t += 2 * ed + 0.3
                if seguidas >= AZAR.choice((3, 4, 4, 5)):
                    t += AZAR.choice((3.0, 3.5, 4.5))  # callejón o paso a los corrales
                    seguidas = 0
            else:
                TURNO.devuelve(clave)
                fallos += 1
                t += 0.6


def relleno(intentos, holgura):
    """Casas y pajares en las traseras, con paso libre alrededor, cerca de alguna calle."""
    puestos = 0
    for _ in range(intentos):
        x, y = AZAR.uniform(30, 410), AZAR.uniform(10, 290)
        # Calle más cercana: la fachada la mira.
        mejor, fx, fy = 1e9, 0.0, -1.0
        for c in calles:
            ax, ay, bx, by = c[:4]
            L2 = (bx - ax) ** 2 + (by - ay) ** 2
            u = max(0.0, min(1.0, ((x - ax) * (bx - ax) + (y - ay) * (by - ay)) / L2))
            px, py = ax + (bx - ax) * u, ay + (by - ay) * u
            d = math.hypot(px - x, py - y)
            if d < mejor:
                mejor, fx, fy = d, px - x, py - y
        if mejor > 30:
            continue
        clave = AZAR.choice(VECINOS)
        giro = giro_hacia(fx, fy)
        a, f = huella(clave, giro)
        if libre(x - a / 2, y - f / 2, a, f, holgura=holgura, margen_calle=1.5):
            pon(clave, x - a / 2, y - f / 2, giro)
            puestos += 1
    return puestos


corrales = []  # (x0, y0, x1, y1): patio cerrado con tapias detrás de una casa
tapias = []    # (x, y, ancho, fondo): muro alto fino del núcleo; el juego lo dibuja como tapia de corral


def corral_libre(x0, y0, x1, y1, casa):
    if x0 < 2 or y0 < 2 or x1 > ANCHO - 2 or y1 > ALTO - 2 or en_reserva(x0, y0, x1, y1):
        return False
    if desnivel(x0, y0, x1, y1) > DESNIVEL_MAX:
        return False
    h = 1.3  # paso libre alrededor del corral, como entre casas
    for p in piezas:
        if p is casa:
            continue
        _, _, bx, by, ba, bf, _ = p
        if x0 < bx + ba + h and bx < x1 + h and y0 < by + bf + h and by < y1 + h:
            return False
    for cx0, cy0, cx1, cy1 in corrales:
        if x0 < cx1 + h and cx0 < x1 + h and y0 < cy1 + h and cy0 < y1 + h:
            return False
    return not pisa_calle(x0, y0, x1, y1, 0.8)


def corrales_traseros():
    """Detrás de muchas casas, un corral con tapias de 0,5 m y una puerta de 1,8 m; a veces con un frutal dentro."""
    for casa in list(piezas):
        orden, clave, x, y, a, f, giro = casa
        if orden != "edificio" or clave not in VECINOS or AZAR.random() < 0.08:
            continue
        fondo = AZAR.uniform(4.0, 7.0)
        if giro == 0:      # fachada al sur: corral al norte
            r = (x, y + f, x + a, y + f + fondo)
        elif giro == 180:
            r = (x, y - fondo, x + a, y)
        elif giro == 90:   # fachada al este: corral al oeste
            r = (x - fondo, y, x, y + f)
        else:
            r = (x + a, y, x + a + fondo, y + f)
        if not corral_libre(*r, casa):
            continue
        corrales.append(r)
        x0, y0, x1, y1 = r
        t = 0.5
        puerta = 1.8
        if giro in (0, 180):
            lejos = y1 - t if giro == 0 else y0
            tapias.append((x0, min(y0, y1 - t) if giro == 0 else y0, t, y1 - y0))
            tapias.append((x1 - t, y0, t, y1 - y0))
            m = (x0 + x1) / 2
            tapias.append((x0 + t, lejos, m - puerta / 2 - x0 - t, t))
            tapias.append((m + puerta / 2, lejos, x1 - t - m - puerta / 2, t))
        else:
            lejos = x0 if giro == 90 else x1 - t
            tapias.append((x0, y0, x1 - x0, t))
            tapias.append((x0, y1 - t, x1 - x0, t))
            m = (y0 + y1) / 2
            tapias.append((lejos, y0 + t, t, m - puerta / 2 - y0 - t))
            tapias.append((lejos, m + puerta / 2, t, y1 - t - m - puerta / 2))
        if AZAR.random() < 0.45:
            campos.append(("trees", round((x0 + x1) / 2 - 1.5, 1), round((y0 + y1) / 2 - 1.5, 1), 3.0, 3.0))


campos = []  # (tipo, x, y, ancho, fondo): ropaje de suelo (cultivos y arboledas), no ocupa sitio en el núcleo


def campo_libre(x0, y0, a, f, aire=1.0):
    x1, y1 = x0 + a, y0 + f
    if x0 < 2 or y0 < 2 or x1 > ANCHO - 2 or y1 > ALTO - 2 or x0 < BASE0 + 14 or x1 > BASE1 - 14:
        return False
    for _, sx, sy, r in SECTORES:
        m = r * 0.85 + 2
        if x0 < sx + m and sx - m < x1 and y0 < sy + m and sy - m < y1:
            return False
    for wx, wy, wa, wf in ARROYO:
        if x0 < wx + wa + 1 and wx - 1 < x1 and y0 < wy + wf + 1 and wy - 1 < y1:
            return False
    for _, _, bx, by, ba, bf, _ in piezas:
        if x0 < bx + ba + aire and bx < x1 + aire and y0 < by + bf + aire and by < y1 + aire:
            return False
    for cx0, cy0, cx1, cy1 in corrales:
        if x0 < cx1 + aire and cx0 < x1 + aire and y0 < cy1 + aire and cy0 < y1 + aire:
            return False
    for _, bx, by, ba, bf in campos:
        if x0 < bx + ba + aire and bx < x1 + aire and y0 < by + bf + aire and by < y1 + aire:
            return False
    return not pisa_calle(x0, y0, x1, y1, 0.6)


def campiña():
    """Huertos, viñas, olivares y campos de cereal en los huecos sin casas; después, arboledas en lo que sobra."""
    tipos = ["field", "field", "vines", "olives", "orchard", "field"]
    for _ in range(14000):
        a, f = AZAR.uniform(7, 34), AZAR.uniform(6, 24)
        x, y = AZAR.uniform(2, ANCHO - a - 2), AZAR.uniform(2, ALTO - f - 2)
        if campo_libre(x, y, a, f):
            campos.append((AZAR.choice(tipos), round(x, 1), round(y, 1), round(a, 1), round(f, 1)))
    for _ in range(9000):
        a, f = AZAR.uniform(5, 12), AZAR.uniform(5, 12)
        x, y = AZAR.uniform(2, ANCHO - a - 2), AZAR.uniform(2, ALTO - f - 2)
        if campo_libre(x, y, a, f):
            campos.append(("trees", round(x, 1), round(y, 1), round(a, 1), round(f, 1)))
    # Árboles sueltos en los huecos del casco: un par de copas entre casa y casa.
    for _ in range(8000):
        a, f = AZAR.uniform(2.5, 4.5), AZAR.uniform(2.5, 4.5)
        x, y = AZAR.uniform(2, ANCHO - a - 2), AZAR.uniform(2, ALTO - f - 2)
        if campo_libre(x, y, a, f):
            campos.append(("trees", round(x, 1), round(y, 1), round(a, 1), round(f, 1)))


def huecos():
    """Lo que queda entre casas: huertecillos, frutales y algún montón; nada en el paso ni en la calle."""
    for _ in range(30000):
        a, f = AZAR.uniform(2.5, 7.0), AZAR.uniform(2.5, 6.0)
        x, y = AZAR.uniform(2, ANCHO - a - 2), AZAR.uniform(2, ALTO - f - 2)
        if not campo_libre(x, y, a, f):
            continue
        # Solo en el casco: con alguna casa a menos de 6 m.
        cerca = any(x - 6 < bx + ba and bx < x + a + 6 and y - 6 < by + bf and by < y + f + 6
                    for o, _, bx, by, ba, bf, _ in piezas if o == "edificio")
        if not cerca:
            continue
        campos.append((AZAR.choice(["beds", "beds", "trees"]), round(x, 1), round(y, 1), round(a, 1), round(f, 1)))
    # Un árbol en cada rincón donde quepa una copa (2 m de suelo, a 0,6 m de casas y tapias).
    for _ in range(30000):
        x, y = AZAR.uniform(2, ANCHO - 4), AZAR.uniform(2, ALTO - 4)
        if campo_libre(x, y, 2.0, 2.0, aire=0.6):
            campos.append(("trees", round(x, 1), round(y, 1), 2.0, 2.0))


def hueco_bandera(sx, sy):
    """Distancia del mástil al edificio o tapia más cercanos."""
    d = 99.0
    for o, _, bx, by, ba, bf, _ in piezas:
        cx, cy = min(max(sx, bx), bx + ba), min(max(sy, by), by + bf)
        d = min(d, math.hypot(cx - sx, cy - sy))
    for x0, y0, x1, y1 in tapias:
        cx, cy = min(max(sx, x0), x1), min(max(sy, y0), y1)
        d = min(d, math.hypot(cx - sx, cy - sy))
    return d


def radio_bandera(sx, sy, r):
    """La zona llega hasta las fachadas que la rodean: ni corta en mitad del hueco ni se mete en las casas."""
    return round(min(14.0, max(7.0, hueco_bandera(sx, sy) + 1.5)), 1)


def coberturas_banderas():
    """Cinco o seis puestos por bandera, en corona alrededor del mástil, que no tapan las calles."""
    lineas, puestos = [], []
    for _, sx, sy, r in SECTORES:
        rr = radio_bandera(sx, sy, r)
        a0, n = AZAR.uniform(0, math.pi * 2), AZAR.choice((5, 6))
        for k in range(n):
            for _ in range(12):
                ang = a0 + k * math.pi * 2 / n + AZAR.uniform(-0.3, 0.3)
                d = rr * AZAR.uniform(0.38, 0.62)
                px, py = sx + math.cos(ang) * d, sy + math.sin(ang) * d
                # De través respecto al mástil: protege de quien viene de fuera.
                tang = abs(math.cos(ang)) > abs(math.sin(ang))
                saco = k % 2 == 0
                largo = AZAR.choice((2.4, 3.0)) if saco else AZAR.choice((2.6, 3.4))
                fondo = 1.0 if saco else 0.7
                a, f = (fondo, largo) if tang else (largo, fondo)
                x0, y0 = px - a / 2, py - f / 2
                if math.hypot(px - sx, py - sy) < 2.5 or pisa_calle(x0, y0, x0 + a, y0 + f, 0.0):
                    continue
                if any(x0 < q[0] + q[2] + 1.2 and q[0] < x0 + a + 1.2 and y0 < q[1] + q[3] + 1.2 and q[1] < y0 + f + 1.2 for q in puestos):
                    continue
                if not libre(x0, y0, a, f, holgura=1.0, margen_calle=0.0, reserva=False):
                    continue
                puestos.append((x0, y0, a, f))
                lineas.append("cover %g %g %g %g" % (round(x0, 2), round(y0, 2), a, f))
                break
    return lineas


def enlaces():
    """La calleja alta nacía y moría en un solar: se une a las calles vecinas por donde las casas ya dejan paso."""
    for fin in ((150, 180), (268, 210)):
        mejor = None
        for c in calles:
            ax, ay, bx, by = c[:4]
            if fin in ((ax, ay), (bx, by)) or c[4:6] == (4.5, "path") and (ax, ay) in ((156, 214), (190, 228), (238, 224)):
                continue
            for i in range(41):
                px, py = ax + (bx - ax) * i / 40, ay + (by - ay) * i / 40
                L = math.hypot(px - fin[0], py - fin[1])
                if L < 2 or mejor and L >= mejor[0]:
                    continue
                # Se queda corta de la otra calzada, como los demás ramales.
                k = (L - c[4] / 2 - 0.4) / L
                q = (round(fin[0] + (px - fin[0]) * k, 2), round(fin[1] + (py - fin[1]) * k, 2))
                g = 2.2
                dx, dy = (q[0] - fin[0]) / L / k, (q[1] - fin[1]) / L / k
                nueva = (round(fin[0] + dx * 2.6, 2), round(fin[1] + dy * 2.6, 2)) + q + (g, "path", False, False)
                if math.hypot(q[0] - nueva[0], q[1] - nueva[1]) < 1:
                    continue
                cin = cinta(nueva)
                if any(solapan(caja(p[2] - 0.32, p[3] - 0.32, p[2] + p[4] + 0.32, p[3] + p[5] + 0.32), cin) for p in piezas if p[0] == "edificio" or not blando(p[1])):
                    continue
                if any(solapan(caja(t[0], t[1], t[0] + t[2], t[1] + t[3]), cin) for t in tapias) or any(solapan(cinta(o), cin) for o in calles):
                    continue
                mejor = (L, nueva)
        print("enlace de", fin, mejor)
        if mejor:
            calles.append(mejor[1])
            cin = cinta(mejor[1])
            piezas[:] = [p for p in piezas if p[0] == "edificio" or not blando(p[1]) or not solapan(caja(p[2], p[3], p[2] + p[4], p[3] + p[5]), cin)]


def main():
    # ---- Calles ---------------------------------------------------------------------------------------------
    # La mayor, la Plaza y la mayor del este son una sola cadena: comparten extremos y se recortan en ellos.
    tramos = []
    for pts, ancho, tipo in (MAYOR, PLAZA_CALLE, MAYOR_ESTE):
        for i in range(len(pts) - 1):
            tramos.append(pts[i] + pts[i + 1] + (ancho, tipo))
    for i, (ax, ay, bx, by, ancho, tipo) in enumerate(tramos):
        calles.append((ax, ay, bx, by, ancho, tipo, i > 0, i + 1 < len(tramos)))
    for i in range(len(calles)):
        for j in range(i + 1, len(calles)):
            if solapan(cinta(calles[i]), cinta(calles[j])):
                sys.exit("curva demasiado cerrada en la calle mayor: %s" % (calles[j][:2],))
    for pts, w, tipo in RAMALES:
        trazar(pts, w, tipo, recorta_inicio=True)
    # ---- Plaza mayor: iglesia al norte, ayuntamiento al sur, fuente y casas de balcón -----------------------
    pon("Plaza_Era_Huerta__iglesia_campanario", 203.0, 166.0)
    pon("Casas__fuente_aragonesa", 222.0, 161.0)
    pon("Calles_Molino_Ruinas__ayuntamiento_soportales", 194.0, 131.0, 180)
    pon("Casas__casa_plaza_balcon", 190.0, 161.0)
    pon("Plaza_Era_Huerta__taberna", 226.0, 161.0)
    pon("Casas__casa_plaza_balcon", 220.0, 133.0, 180)
    # Rincón de la plaza (ocupa el sitio de 12,6 x 4,9 m que tenía la fila de muestra): abrevadero, carro y tinajas.
    pieza("abrevadero", 170.0, 158.4, comprobar=False)
    pieza("carro", 174.6, 160.9, comprobar=False)
    pieza("tinajas", 178.9, 158.3, comprobar=False)
    pieza("barriles", 179.6, 161.2, 90, comprobar=False)
    # ---- Estación al noroeste --------------------------------------------------------------------------------
    pon("Estacion_Socorro__estacion_rural", 40.0, 276.0)
    via_y_anden()
    # Muelle de carga delante de la estación: leñera y sacos (donde estaba la fila de los puestos).
    pieza("lenera", 85.5, 257.2, comprobar=False)
    pieza("sacos", 88.9, 256.9, comprobar=False)
    pieza("sacos", 90.9, 257.3, 180, comprobar=False)
    # ---- Era en el altozano del noreste ----------------------------------------------------------------------
    pieza("era", 365.7, 242.7, comprobar=False)
    pieza("almiar", 377.0, 238.5, comprobar=False)
    pieza("monton", 377.0, 246.5, 90, comprobar=False)
    for gx, gy in [(373.8, 249.5), (375.2, 250.6), (373.3, 251.4)]:
        pieza("gavilla", gx, gy, comprobar=False)
    pon("Plaza_Era_Huerta__granero", 356.0, 253.0)
    pon("Casas__pajar_aragones", 374.0, 226.0)
    pon("Edificios_Rurales__palomar", 352.0, 240.0)
    pon("Interiores_Paisaje__muestra_patio", 362.5, 227.0)
    # ---- Huerta y arroyo al sur: molino en la orilla, lavadero, puente, acequias -----------------------------
    pieza("puente_carros", 217.0, 40.0, 90, comprobar=False)
    acequias()
    pon("Calles_Molino_Ruinas__molino_agua", 244.0, 38.0, 90)
    pon("Edificios_Rurales__lavadero", 186.0, 48.0)
    pon("Edificios_Rurales__paridera", 296.0, 4.0)
    cerca("Edificios_Rurales__bodega_excavada", 112.0, 66.0)
    pieza("cobertizo", 152.25, 11.96, orden="edificio")
    for x, y in [(120, 16), (250, 10), (330, 50), (80, 52)]:
        pieza("bancal", x + 2, y + 1)
        pieza("frutal_a", x + 6.5, y + 1.2)
        pieza("frutal_b", x + 10, y + 1.4)
    # ---- Masada, fortín, transformador y ruinas en el frente este; ermita al oeste --------------------------
    pon("Edificios_Rurales__masada_torre", 388.0, 74.0)
    pon("Edificios_Rurales__fortin_hormigon", 396.0, 160.0, 90)
    pon("Edificios_Rurales__transformador", 384.0, 122.0)
    ruina(*sitio_ruina(410.0, 186.0), giro=90)
    ruina(*sitio_ruina(368.0, 62.0))
    pon("Edificios_Rurales__ermita", 30.2, 83.9)
    # ---- Arbolado: orillas del arroyo, caminos y bordes ------------------------------------------------------
    for x, y, g in [(10, 44, 0), (80, 46, 0), (160, 50, 0), (270, 40, 0), (330, 12, 0), (400, 8, 0),
                    (20, 180, 90), (24, 230, 90), (140, 230, 0), (204, 286, 0), (240, 280, 0), (300, 270, 0),
                    (400, 270, 90), (410, 200, 90), (60, 14, 0), (110, 280, 0)]:
        matas(x, y, 20 if g == 0 else 7, 7 if g == 0 else 20, 4)
    # ---- Casas: primero de cara a las calles, luego traseras -------------------------------------------------
    for _ in range(3):  # varias pasadas: cada una tapa los huecos que dejó la anterior
        for c in sorted(calles, key=lambda c: -c[4]):
            fachadas(c)
    traseras = relleno(14000, 1.9)
    corrales_traseros()
    campiña()
    huecos()
    # ---- Puestos de clase junto a su edificio y utillaje por las calles --------------------------------------
    for clave, nombre in [("Estacion_Socorro__casa_socorro", "puesto_sanitario"),
                          ("Edificios_Rurales__cuartel_rural", "puesto_apoyo"),
                          ("Interiores_Paisaje__taller_carpinteria", "puesto_ingeniero")]:
        if not junto_a(clave, nombre):
            sys.exit("sin sitio para %s junto a %s" % (nombre, clave))
    atrezo()
    agua_definitiva()
    enlaces()
    atrezo_barrios()

    usados = {c.split("#")[0] for _, c, *_ in piezas}
    faltan = [c for c in M if c not in usados and not c.startswith(FUERA)]
    if faltan:
        sys.exit("modelos de pueblo sin usar: " + ", ".join(faltan))
    escribir(usados, traseras)


def escribir(usados, traseras):
    out = []
    w = out.append
    nedif = sum(p[0] == "edificio" for p in piezas)
    w("# Mapa grande con todos los modelos de pueblo y paisaje de la galería, trazado como un pueblo de verdad.")
    w("# Generado por tools/escenario_comarca_galeria.py: no editar a mano. Pueblo ficticio de 1936.")
    w("version 1")
    w("name Comarca de la galería 32 contra 32")
    w("clase jugable")
    w("map Comarca de la galería")
    w("about Mapa grande de pruebas, 440 x 300 m: pueblo de %d edificios con calle mayor que se tuerce" % nedif)
    w("about hasta la Plaza, caminos a la estación, la era en su altozano, la huerta junto al arroyo y la masada.")
    w("about Se entra en las casas por sus puertas, en los patios, corrales y pasadizos; las paredes salen de los modelos.")
    w("feature Calle mayor sinuosa, callejas y callejones entre corrales")
    w("feature Plaza mayor con iglesia, ayuntamiento con soportales y fuente")
    w("feature Era en un altozano, estación con vía y huerta con molino; acequia desde el azud hasta el arroyo")
    w("feature F6 Plaza a pie · F7 Vista aérea")
    w("size %g %g" % (ANCHO, ALTO))
    w("side 0 Republicanos")
    w("side 1 Nacionales")
    w("base %g %g" % (SALIDA0, BASE1))
    w("")
    w("# Relieve y agua.")
    for m in MESAS:
        w("mesa %g %g %g %g %g" % m)
    for a in ARROYO:
        w("water %g %g %g %g" % a)
    for b in PUENTES:
        w("dress %s %g %g %g %g" % b)
    w("dress %s %g %g %g %g" % AZUD)
    for b in pasos_agua:
        w("dress paso_agua %g %g %g %g" % (round(b[0], 2), round(b[1], 2), round(b[2] - b[0], 2), round(b[3] - b[1], 2)))
    for b in partidores:
        w("dress partidor %g %g %g %g" % b)
    for nombre, camino in red:
        w("# Acequia %s: " % nombre + " ".join("%g,%g" % q for q in [juntar(camino)[0][0]] + [t[1] for t in juntar(camino)]))
    w("")
    w("# Campiña: campos de cereal, viñas, olivares, frutales y arboledas en los huecos sin casas.")
    for c in campos:
        w("dress %s %g %g %g %g" % c)
    w("")
    w("# Calles: cada polilínea es una cadena; los ramales arrancan junto a otra calle.")
    for ax, ay, bx, by, ancho, tipo, _, _ in calles:
        w("street %g %g %g %g %g %s" % (ax, ay, bx, by, ancho, tipo))
    w("")
    w("# Modelos de la galería: orden clave x y ancho fondo giro (fachada: 0 sur, 90 este, 180 norte, 270 oeste).")
    paredes, techos = [], []
    for orden, clave, x0, y0, a, f, giro in piezas:
        hueco = orden == "edificio" and clave in PAREDES
        w("%s %s %g %g %g %g %d%s" % (orden, clave, x0, y0, a, f, giro, "".join([" hueco"] + [" %g" % p for p in TECHOS[clave]["pisos"]]) if hueco else ""))
        if hueco:
            paredes.extend(paredes_de(clave, x0, y0, a, f, giro))
            techos.extend(girar(r, x0, y0, a, f, giro) for r in TECHOS[clave]["techos"])
    w("")
    w("# Paredes reales de los edificios huecos, sacadas de sus modelos: se entra por puertas, patios y pasadizos.")
    for alto, x, y, a, f in paredes + paredes_extra:
        w("%s %g %g %g %g" % ("pared" if alto else "pared_baja", x, y, a, f))
    w("")
    w("# Lo que queda bajo techo en cada edificio hueco: el resto de su huella es patio o corral.")
    for t in techos:
        w("techo %g %g %g %g" % t)
    w("")
    w("# Tapias de los corrales traseros (muro alto de 0,5 m con puerta).")
    for t in tapias:
        if t[2] > 0.2 and t[3] > 0.2:
            w("wall %g %g %g %g" % tuple(round(v, 2) for v in t))
    w("")
    w("# Cobertura baja y sacos terreros junto a los sectores.")
    for x, y, a, f in PARAPETOS:
        if libre(x, y, a, f, margen_calle=0.3, reserva=False):
            w("cover %g %g %g %g" % (x, y, a, f))
    for x, y in SACOS:
        if libre(x, y, 1, 2, margen_calle=0.3, reserva=False):
            w("sandbags %g %g 1 2" % (x, y))
    w("")
    for nombre, x, y, r in SECTORES:
        x, y = BANDERA.get(nombre, (x, y))
        w("landmark %g %g %s" % (x, y, nombre))
        w("sector %s %g %g %g" % (nombre, x, y, radio_bandera(x, y, r)))
    w("")
    w("# Coberturas en cada zona de bandera: sacos y murete bajo, a media distancia del mástil.")
    for linea in coberturas_banderas():
        w(linea)
    w("camera Plaza 210 149 1.7 90 0")
    w("camera General 220 4 120 0 40")
    w("")
    w("squadsize 8")
    w("fieldkits")  # reanimar con la jeringuilla, caja de curas del Sanitario
    w("squad officer support rifle rifle assault medic engineer sniper")
    w("squadvariant officer rifle support rifle assault medic engineer rifle")
    w("squadvariant officer sniper rifle support assault medic rifle engineer")
    w("pesadas")
    w("mode conquest")
    w("minutes 20")
    w("force 0 32 200")
    w("force 1 32 200")
    with open(SALIDA, "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(out) + "\n")
    print("escrito %s: %d edificios (%d traseros), %d decorados, %d calles, %d modelos distintos" % (
        os.path.relpath(SALIDA, RAIZ), nedif, traseras, sum(p[0] == "decorado" for p in piezas), len(calles), len(usados)))


if __name__ == "__main__":
    main()
