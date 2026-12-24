"""Genera el escenario «Arén real» a partir de los datos abiertos del pueblo.

Uso: python tools/escenario_aren_real.py carpeta_de_datos

La carpeta lleva pueblo.json (edificios y vía pública del Catastro, calles de OpenStreetMap) y terreno.json (MDT del
IGN), con x hacia el este y z hacia el sur en metros desde 42.259375 N, 0.719849 E. Escribe en
game/Assets/StreamingAssets/Scenarios dos variantes, cada una en Conquista y Ofensiva, con la planta compartida:
  aren_real*.scenario  el pueblo de hoy: relieve + casco + nuevo
  aren_1936*.scenario  ambientación de 1936: relieve + casco + campos, sin lo construido de nuevo después ni el asfalto
aren_real_nuevo.inc lleva las construcciones nuevas. Una casa rehecha en una manzana antigua no lo es: va en el casco.

Qué es real: plantas de los edificios, número de pisos, año de construcción, vía pública, tapias y relieve.
Qué es inventado: materiales, qué casas se abren, sus puertas y muebles, los carros y la leña.
La cubierta (roca, bosque, campos) y la traza del castillo se leen en la ortofoto PNOA del IGN, que se descarga una vez.
Las medidas y el estado de las ruinas siguen la descripción de la Catalunya Romànica (J. Bolòs); la traza es aproximada.
Necesita numpy y Pillow.
"""
import argparse
import base64
import io
import json
import math
import random
import urllib.parse
import urllib.request
from pathlib import Path

import numpy as np
from PIL import Image

from retoques_aren import retoca

ANCHO, ALTO = 1130, 890      # del monte de poniente a la N-230
DX, DY = 205, 200            # del origen de los datos a la esquina noroeste del mapa
PASO = 2                     # rejilla del núcleo
PLANTA, BAJA = 2.9, 3.3      # altura estimada por piso
CASAS = 38
CASCO = (450, 370)           # el mapa anterior: lo que cae dentro se reparte primero, para que el pueblo ya conocido cambie poco
# Colegio, en la Calle Ribagorza bajando a la carretera. Catastro 2111806CG1821S: uso público, dos plantas, 1894. Sus fachadas son inventadas.
COLEGIO = "2111806CG1821S"
CERRADAS = [(70.35, 161.7), (358.6, 315.95), (184.406, 212.838)]  # puertas a las que no se llega andando, según el núcleo
# Posteriores a 1936 que se conservan: la manzana de la Calle Clemente quedaba con un hueco de 26 m. x0, y0, x1, y1.
REPUESTAS = [(206, 247, 233, 269)]
BAJO_ARCO = [(296.3, 311.1)]   # cuerpos del Catastro que en realidad se cruzan por debajo: la boca sur del pasadizo a la Calle del Sol
PUERTA = 1.9
# Edificios con carácter propio, por un punto de dentro (coordenadas del mapa): estilo de su fachada.
ESTILOS = [((201, 187), "almagre"), ((207, 191), "almagre"), ((216, 191), "mamposteria"), ((218, 201.5), "mamposteria"), ((223, 198), "blanco"), ((221, 208), "revoco"), ((195.5, 207), "mamposteria"),
           ((211, 214), "mamposteria"), ((238, 254), "ocre"),
           # Plaza de la Iglesia: hilera enlucida, blancas al fondo y la casa amarilla de la esquina, vistas en fotos.
           ((318, 293), "revoco"), ((312, 297), "ocre"), ((323.5, 287), "blanco"), ((300, 306), "blanco"), ((319, 260), "blanco"), ((311.5, 257), "blanco"), ((331, 262), "blanco"), ((342, 274), "ocre")]
# Soportales de la Plaza Mayor: punto de dentro, punto medio de la fachada, arcos, fondo y remate.
SOPORTALES = [((216, 191), (215.5, 193.5), 3, 2.8, "apuntado"), ((218, 201.5), (216.15, 201.4), 1, 2.4, ""),
              ((222, 197), (219.95, 196.6), 1, 2.8, ""), ((195.5, 207), (195.75, 207.15), 3, 2.2, "dintel"),
              # Bajos abiertos de las casas blancas del fondo de la Plaza de la Iglesia. Número de arcos, supuesto.
              ((319, 260), (316.4, 263), 3, 2.4, ""), ((331, 262), (328.25, 267.6), 2, 2.4, "")]
# Dos parcelas de 2,6 m de fachada con un arco común: van en una pieza para que el arco se pueda cruzar.
FUNDIDAS = [((222, 194.6), None), ((222, 197), [(220.2, 194), (221.6, 194.2), (223.3, 193.8), (231.6, 193.9), (231.3, 197.2), (226.9, 196.9), (226.8, 199.2), (219.7, 199.2)])]
# Casas que cruzan la calle por encima. El Catastro rotula «PJE+II» (pasaje y dos plantas) en las dos primeras;
# la entrada de poniente a la Plaza Mayor tiene parcela propia. Punto de dentro si ya es un edificio, o su planta.
PASADIZOS = [((248, 228), 9.1),   # Arco de Simó, de la Calle Mayor a San Martín
             ([(228.4, 171.6), (236.5, 170.73), (236.6, 173.53), (228.47, 174.07)], 9.1),   # Calle Castillo
             ([(185.67, 212.87), (193.87, 213.27), (191, 215.6), (185.33, 214.93)], 11.5)]  # Pérez Mañanet a Plaza Mayor
# Arcos volados de casa a casa: punto de la calle, dirección que cruza (grados) y grosor. Vistos los dos primeros;
# los demás son sitios probables: las fuentes dicen que abundan, pero no dónde.
ARCOS = [(257.2, 240.3, 75, 0.7), (247, 218, 70, 0.8), (262, 239, 80, 0.6), (75, 160, 90, 0.6), (115, 200, 90, 0.8), (156, 204, 100, 0.6), (209, 172, 100, 0.7), (309, 210, 130, 0.6)]
# Portal con dovelas y escudo de la antigua casa de la villa, en Calle Mayor 3.
CASA_VILLA = (241, 226)
# Casa baja con cochera en San Martín: el Catastro la da en una pieza con un patio cubierto; aquí van aparte.
COCHERA = [(244.2, 250.4), (255.9, 250.5), (261, 254.5), (256.2, 257.6), (260.7, 261.3), (249.3, 266.4), (246.5, 260.1), (247.2, 258.1), (244.2, 251.8)]
PATIO = [(241.1, 258.5), (245.6, 257.9), (245.9, 258.6), (247.2, 258.1), (246.5, 260.1), (241.4, 261.1)]
# Patio y jardín del colegio, según la ortofoto, y su verja a la carretera.
PATIO_COLEGIO = [(346.5, 392.5), (371, 366.5), (396, 385.5), (384, 401), (378, 414), (384, 420.5), (378.5, 423.5)]
VERJA_COLEGIO = ((363.4, 411.04), (366.26, 413.52))
# Su huerto, leído en la ortofoto PNOA: tapia con verja a la carretera, muro del camino, bancales y frutales.
VERJA = ((218.4, 281.1), (220.85, 283.25))
# Portillos en las tapias de fincas y corrales grandes que quedaban cerrados: los puntos los da 'auditar'.
# Que hubiera paso justo ahí es una suposición; el Catastro solo dibuja la linde.
PORTILLOS = [(456.9, 334.1), (550.9, 526.4), (304.4, 341.4), (346.1, 419.1), (456.1, 506.9), (401.6, 465.6), (570.9, 353.9), (367.4, 254.9)]
ANCHO_PORTILLO = 2.4
MURO_HUERTO = [(222.4, 278.6), (229, 276.2), (236, 273.6)]
SURCOS = [(229.2, 282.8, 2.6, 2.2), (232.1, 281.6, 2.2, 2.2), (234.9, 280.5, 2.4, 2.2), (230.3, 285.6, 2.6, 2.2), (233.2, 284.4, 2.4, 2.2), (225.3, 282.9, 2.4, 1.5)]
FRUTALES = [(224.6, 286, 1.3), (240.5, 277.6, 1.4), (237.2, 288.6, 1.5)]
ARBOLES_PLAZA = [(302, 293), (302.6, 287), (314.8, 277.5), (316.5, 271.5), (298.5, 298)]
# El Catastro fecha la última obra, no la casa: un número posterior a 1936 dentro de una manzana antigua es una casa rehecha.
# Se levanta sobre su planta de hoy, con tres pisos como mucho. Las sueltas, en manzanas sin nada antiguo, se quedan fuera.
MANZANA_VIEJA = 20           # m2 anteriores a 1936 que hacen antigua a una manzana
PISOS_REHECHA = 3
PISOS_SUELTA = 4             # las casas modernas sueltas también se levantan: el mapa enseña el pueblo de hoy, no el de 1936
NAVE = 110                   # m2 desde los que una sola planta de uso industrial o agrícola es una nave
# Tejados que se ven en la ortofoto PNOA y que el Catastro no trae. Contornos: BTN del IGN (vía Overture Maps, ODbL); el último, leído en la foto.
SIN_CATASTRO = [(2, [(244.1, 144.2), (245.6, 133), (239.7, 132.3), (238.2, 143.5)]), (2, [(213.6, 160), (214.1, 153.4), (207.5, 152.1), (206.2, 158.5)]),
                (2, [(78.4, 137.7), (79.6, 132.1), (70.4, 130.1), (69.1, 135.6)]), (2, [(79.8, 146.7), (79.2, 143.5), (67.5, 142.6), (67.7, 146.1), (67.2, 146.2), (66.5, 150.4), (78.4, 151.2)]),
                (1, [(184, 101), (184, 107.9), (189.6, 107.9), (189.6, 101)])]
LLANO = 2.85                 # diagonal de una casilla: así ningún punto de dentro interpola con la ladera
DESTINO = Path(__file__).resolve().parent.parent / "game/Assets/StreamingAssets/Scenarios"
VALLE = DESTINO.parent.parent / "Resources/Aren/valle.txt"
ABIERTAS_NUEVAS = 16         # edificios posteriores a 1936 o de fuera del casco en los que se entra, como mucho 4 por sector
CERRADAS_NUEVAS = []         # puntos de dentro de los que se descartan porque su puerta no se alcanza andando, según el núcleo
LADERA = 1.0                 # 45 grados: por encima no se sube
LADERA_M2 = 24               # una ladera menor es un talud que se salta
SECTORES = [("Mayor", 0, 5, 11), ("Iglesia", 104, 81, 13), ("Colegio", 141, 209, 14), ("Granjas", 401, 225, 15), ("Cementerio", 556, 292, 16),
            ("Ribagorza", 690, 401, 16), ("Nacional", 868, 672, 18), ("Castillo", 86, -147, 13)]
RECURSOS = VALLE.parent
# Todo lo que sigue, en metros desde el origen de los datos (x al este, z al sur).
# Borde del precipicio del norte, leído en la ortofoto: no se cruza.
CORTADO = [(31, -199.5), (46, -185), (55, -180), (63, -174), (72, -165), (84, -158.5), (94, -150.5), (110, -149), (118, -147), (128, -136), (142, -126),
           (155, -120), (170, -115), (183, -114), (200, -111), (213, -105), (225, -101), (232, -93), (240, -84.5), (244.5, -79.5)]
# Restos del castillo: (grosor, alto mínimo, alto máximo, parte que falta, traza, pasos abiertos).
CASTILLO = [
    # Recinto de poniente: torre mayor de 10,5 x 5,5 m, clausura y segunda muralla.
    (1.2, 0.7, 1.5, 0.0, [(67.3, -149.6), (62, -149.6), (62, -160)], []),
    (1.2, 0.4, 0.8, 0.25, [(67.3, -149.6), (67.3, -160)], []),
    (1.5, 0.8, 2.3, 0.12, [(62.5, -148.2), (65, -137), (72, -130), (82.7, -130.5), (82.7, -140), (94, -134.5), (97, -145)], [(82.7, -135)]),
    (1.0, 0.5, 1.4, 0.3, [(79, -125.5), (96, -124)], []),
    # Cisterna de 4 x 3 m con pared de 1 m.
    (1.0, 0.45, 0.6, 0.0, [(70.5, -149), (75.5, -149), (75.5, -145), (70.5, -145), (70.5, -148.2)], []),
    # Muralla de la cresta, muy deshecha.
    (0.9, 0.4, 0.9, 0.62, [(98, -128), (125, -113), (155, -108.5), (186, -98)], []),
    # Muralla de levante en tres tramos, con la bestorre de 4,8 x 3,2 m, y el añadido posterior del sur.
    (1.7, 1.2, 2.8, 0.05, [(220.8, -97), (221.5, -90), (218.7, -85.6)], []),
    (1.7, 2.2, 4.4, 0.0, [(218.7, -85.6), (225.6, -81.8), (227.3, -66.5)], []),
    (1.2, 2.2, 5.0, 0.0, [(227.6, -69.6), (230.8, -69.2), (230.9, -64.6), (227.4, -64.8)], []),
    (0.8, 0.6, 1.7, 0.2, [(227.2, -64), (225, -47), (206, -50), (201, -51.5), (187.5, -59), (189.5, -66)], [(209, -49.5)]),
    # San Martín: del templo queda el muro de poniente, con el hueco de la portada.
    (1.0, 2.0, 4.6, 0.0, [(202, -94.6), (195.6, -97.5), (200.5, -107), (204, -105)], [(198, -102.2)])]
# Bancales de la ladera, en la ortofoto actual (levante) y en el vuelo de 1956 (poniente).
BANCALES = [[(213, -71), (225, -72)], [(214, -62), (236, -63)], [(215, -57.5), (232, -56)], [(217, -52), (238, -48.5)], [(213, -44.5), (232, -43)], [(218, -31), (229, -31)],
            [(-45, -188), (22, -191)], [(-44, -177), (26, -179)], [(-42, -168), (27, -167)], [(-40, -156), (25, -154)], [(-36, -145), (24, -143)], [(-32, -135), (22, -134)], [(-30, -124), (22, -123)]]


def area(p):
    return sum(p[i - 1][0] * p[i][1] - p[i][0] * p[i - 1][1] for i in range(len(p))) / 2


def dentro(p, x, y):
    s = False
    for i in range(len(p)):
        (ax, ay), (bx, by) = p[i - 1], p[i]
        if (ay > y) != (by > y) and x < (bx - ax) * (y - ay) / (by - ay) + ax:
            s = not s
    return s


def a_segmento(x, y, a, b):
    dx, dy = b[0] - a[0], b[1] - a[1]
    l = dx * dx + dy * dy
    t = 0 if l == 0 else max(0, min(1, ((x - a[0]) * dx + (y - a[1]) * dy) / l))
    return math.hypot(x - a[0] - dx * t, y - a[1] - dy * t)


def al_borde(p, x, y, salvo=-1):
    return min(a_segmento(x, y, p[i], p[(i + 1) % len(p)]) for i in range(len(p)) if i != salvo)


def distancia(p, x, y):
    return 0 if dentro(p, x, y) else al_borde(p, x, y)


def limpia(p):
    """Redondea a centímetros, quita vértices repetidos o alineados y deja el interior a la izquierda."""
    p = [(round(x, 2), round(y, 2)) for x, y in p]
    cambio = True
    while cambio and len(p) > 3:
        cambio = False
        for i in range(len(p)):
            a, b, c = p[i - 1], p[i], p[(i + 1) % len(p)]
            if math.dist(a, b) < 0.15 or a_segmento(*b, a, c) < 0.04:
                del p[i]
                cambio = True
                break
    return p if area(p) > 0 else p[::-1]


def corta(p, eje, limite, menor):
    """La parte de un contorno a un lado de una recta vertical (eje 0) u horizontal (eje 1)."""
    dentro_ = lambda q: q[eje] <= limite if menor else q[eje] >= limite
    salida = []
    for a, b in zip(p, p[1:] + p[:1]):
        if dentro_(a):
            salida.append(a)
        if dentro_(a) != dentro_(b):
            t = (limite - a[eje]) / (b[eje] - a[eje])
            salida.append(tuple(limite if k == eje else a[k] + (b[k] - a[k]) * t for k in (0, 1)))
    return salida


def al_mapa(p):
    """Lo que cabe en el mapa de un edificio que cruza su borde: antes se perdía entero."""
    for eje, limite, menor in ((0, 0.6, False), (0, ANCHO - 0.6, True), (1, 0.6, False), (1, ALTO - 0.6, True)):
        if p:
            p = corta(p, eje, limite, menor)
    return p


def manzanas(plantas):
    """Número de manzana de cada planta: dos son de la misma si comparten más de metro y medio de pared."""
    cajas = [(min(x for x, _ in p), min(y for _, y in p), max(x for x, _ in p), max(y for _, y in p)) for p in plantas]
    jefe = list(range(len(plantas)))

    def raiz(i):
        while jefe[i] != i:
            i = jefe[i]
        return i
    for i, p in enumerate(plantas):
        puntos = [(a[0] + (b[0] - a[0]) * (k + 0.5) / m, a[1] + (b[1] - a[1]) * (k + 0.5) / m)
                  for a, b in zip(p, p[1:] + p[:1]) for m in [max(1, round(math.dist(a, b) / 0.25))] for k in range(m)]
        for j in range(len(plantas)):
            c = cajas[j]
            if cajas[i][0] > c[2] + 0.4 or c[0] > cajas[i][2] + 0.4 or cajas[i][1] > c[3] + 0.4 or c[1] > cajas[i][3] + 0.4 or raiz(i) == raiz(j):
                continue
            if sum(c[0] - 0.4 < x < c[2] + 0.4 and c[1] - 0.4 < y < c[3] + 0.4 and distancia(plantas[j], x, y) < 0.35 for x, y in puntos) > 6:
                jefe[raiz(i)] = raiz(j)
    return [raiz(i) for i in range(len(plantas))]


def contornos(m):
    """Bordes de una máscara de casillas, como contornos cerrados en casillas (x, y) y sin vértices de más."""
    sigue = {}
    alto, ancho = m.shape
    lleno = lambda j, i: 0 <= j < alto and 0 <= i < ancho and m[j, i]
    for j, i in zip(*np.nonzero(m)):
        for vecina, a, b in (((j - 1, i), (i, j), (i + 1, j)), ((j, i + 1), (i + 1, j), (i + 1, j + 1)), ((j + 1, i), (i + 1, j + 1), (i, j + 1)), ((j, i - 1), (i, j + 1), (i, j))):
            if not lleno(*vecina):
                sigue.setdefault(a, []).append(b)
    salida = []
    while sigue:
        a = min(sigue)
        lazo = [a]
        while lazo[-1] in sigue:
            b = sigue[lazo[-1]].pop()
            if not sigue[lazo[-1]]:
                del sigue[lazo[-1]]
            lazo.append(b)
        salida.append(lazo)
    return salida


def simplifica(p, tope):
    """Douglas-Peucker."""
    if len(p) < 3:
        return p
    d, k = max((a_segmento(*q, p[0], p[-1]), k) for k, q in enumerate(p[1:-1], 1))
    return [p[0], p[-1]] if d <= tope else simplifica(p[:k + 1], tope)[:-1] + simplifica(p[k:], tope)


def crece(m, veces):
    for _ in range(veces):
        q = np.pad(m, 1)
        m = m | q[2:, 1:-1] | q[:-2, 1:-1] | q[1:-1, 2:] | q[1:-1, :-2]
    return m


def laderas(suelo, estorba):
    """Casillas de 2 m de más de 45 grados, sin las manchas pequeñas ni los huecos de dentro. 'estorba': donde no se corta el paso."""
    gx = (suelo[:-1, 1:] - suelo[:-1, :-1] + suelo[1:, 1:] - suelo[1:, :-1]) / 2 / PASO
    gy = (suelo[1:, :-1] - suelo[:-1, :-1] + suelo[1:, 1:] - suelo[:-1, 1:]) / 2 / PASO
    m = (np.hypot(gx, gy) > LADERA) & ~estorba

    def limpia_(m, valor, minimo):
        visto = np.zeros(m.shape, bool)
        for j, i in zip(*np.nonzero(m == valor)):
            if visto[j, i]:
                continue
            visto[j, i] = True
            cola = [(j, i)]
            for a, b in cola:
                for q in ((a + 1, b), (a - 1, b), (a, b + 1), (a, b - 1)):
                    if 0 <= q[0] < m.shape[0] and 0 <= q[1] < m.shape[1] and m[q] == valor and not visto[q]:
                        visto[q] = True
                        cola.append(q)
            if len(cola) * PASO * PASO < minimo:
                m[tuple(np.array(cola).T)] = not valor
        return m
    # Primero los rellanos encerrados, que no llevan a ninguna parte, y después las manchas sueltas.
    return limpia_(limpia_(m, False, 400) & ~estorba, True, LADERA_M2)


def n(v):
    t = f"{v:.2f}".rstrip("0").rstrip(".")
    return "0" if t in ("-0", "") else t


def lee_relieve(carpeta, meta):
    crudo = base64.b64decode(json.loads((carpeta / "terreno.json").read_text("utf8"))["base64"])
    c = meta["terreno"]["casco"]
    v = np.frombuffer(crudo, "<i2", c["nx"] * c["nz"], c["offset"]).reshape(c["nz"], c["nx"]) / 10

    def cota(x, y):
        u, w = (x - DX - c["x0"]) / c["paso"], (y - DY - c["z0"]) / c["paso"]
        i, j = min(max(int(u), 0), c["nx"] - 2), min(max(int(w), 0), c["nz"] - 2)
        fu, fw = u - i, w - j
        return float((v[j, i] * (1 - fu) + v[j, i + 1] * fu) * (1 - fw) + (v[j + 1, i] * (1 - fu) + v[j + 1, i + 1] * fu) * fw)
    return cota


def lee_firme(d):
    p = d["pavimento"]

    def abre(t):
        b = base64.b64decode(t)
        return np.concatenate([np.full(b[k + 1] | b[k + 2] << 8, b[k], np.uint8) for k in range(0, len(b) - 2, 3)])[:p["nx"] * p["nz"]].reshape(p["nz"], p["nx"])
    cob, asf = abre(p["cob"]), abre(p["asf"])
    firme = np.zeros((ALTO, ANCHO), np.uint8)
    ys, xs = np.mgrid[0:ALTO, 0:ANCHO]

    def franja(pts, r, admite, clase):
        for a, b in zip(pts, pts[1:]):
            x0, x1 = int(max(0, min(a[0], b[0]) - r - 1)), int(min(ANCHO, max(a[0], b[0]) + r + 2))
            y0, y1 = int(max(0, min(a[1], b[1]) - r - 1)), int(min(ALTO, max(a[1], b[1]) + r + 2))
            if x1 <= x0 or y1 <= y0:
                continue
            sx, sy, zona = xs[y0:y1, x0:x1] + 0.5, ys[y0:y1, x0:x1] + 0.5, firme[y0:y1, x0:x1]
            dx, dy = b[0] - a[0], b[1] - a[1]
            t = np.clip(((sx - a[0]) * dx + (sy - a[1]) * dy) / max(1e-9, dx * dx + dy * dy), 0, 1)
            zona[(np.hypot(sx - a[0] - dx * t, sy - a[1] - dy * t) <= r) & admite(zona)] = clase
    # Caminos de fuera del casco, que no están en la vía pública urbana del Catastro.
    for calle in d["calles"]:
        if calle.get("fuente") == "catastro":
            continue
        pts = [(calle["p"][k] + DX, calle["p"][k + 2] + DY) for k in range(0, len(calle["p"]), 3)]
        franja(pts, max(2.3, calle["ancho"]) / 2, lambda q: True, 2)
    # La vía pública manda: empedrado en el casco y carretera donde hoy hay asfalto.
    i, j = xs - DX - p["x0"], ys - DY - p["z0"]
    c, a = cob[j, i], asf[j, i]
    firme[c >= 8] = 1
    # Las dos plazas van enteras empedradas, aunque hoy las cruce el asfalto.
    plaza = (np.hypot(xs - DX - 104, ys - DY - 81) < 24) | (np.hypot(xs - DX, ys - DY - 5) < 16)
    firme[(a >= 8) & ~plaza] = 2
    firme[(a >= 8) & plaza] = 1
    firme = une_calles(firme, plaza)
    # El asfalto de hoy (3) dentro de lo que ya es camino, sin los flecos de las aceras.
    hoy = a >= 8
    for _ in range(3):
        q = np.pad(hoy, 1, mode="edge")
        hoy = hoy | q[2:, 1:-1] | q[:-2, 1:-1] | q[1:-1, 2:] | q[1:-1, :-2]
    firme[(firme == 2) & hoy] = 3
    # La N-230, la carretera del pueblo y las calles asfaltadas de fuera del casco. Ancho de OpenStreetMap; la nacional, 9 m con arcenes.
    for calle in d["calles"]:
        if calle.get("fuente") == "catastro" or calle.get("tipo") not in ("trunk", "tertiary", "residential", "unclassified"):
            continue
        pts = [(calle["p"][k] + DX, calle["p"][k + 2] + DY) for k in range(0, len(calle["p"]), 3)]
        franja(pts, max(4.0, calle["ancho"]) / 2, lambda q: (q == 2) | (calle["tipo"] in ("trunk", "tertiary")), 3)
    return firme



def foto(datos, d, nombre, x0, z0, x1, z1, k):
    """Ortofoto PNOA (CC BY 4.0 ign.es) de ese rectángulo, a k puntos por metro. Se guarda junto a los datos."""
    f = datos / nombre
    if not f.exists():
        o, g = d["origen"], d["metrosPorGrado"]
        caja = (o["lat"] - z1 / g["lat"], o["lon"] + x0 / g["lon"], o["lat"] - z0 / g["lat"], o["lon"] + x1 / g["lon"])
        q = dict(SERVICE="WMS", VERSION="1.3.0", REQUEST="GetMap", LAYERS="OI.OrthoimageCoverage", STYLES="", CRS="EPSG:4326", BBOX=",".join(map(str, caja)),
                 WIDTH=round((x1 - x0) * k), HEIGHT=round((z1 - z0) * k), FORMAT="image/jpeg")
        r = urllib.request.Request("https://www.ign.es/wms-inspire/pnoa-ma?" + urllib.parse.urlencode(q), headers={"User-Agent": "mapa/0.1"})
        f.write_bytes(urllib.request.urlopen(r, timeout=90).read())
    return np.asarray(Image.open(f).convert("RGB"), float)


def cubierta(im, n):
    """Por casillas de n puntos: 0 pasto, 1 roca, 2 cultivo, 3 matorral o bosque, 4 tierra rojiza."""
    h, w = im.shape[0] // n, im.shape[1] // n
    b = im[:h * n, :w * n].reshape(h, n, w, n, 3)
    m, brillo = b.mean((1, 3)), b.mean(4)
    r, g, a, v = m[..., 0], m[..., 1], m[..., 2], brillo.mean((1, 3))
    sat = (m.max(2) - m.min(2)) / np.maximum(m.max(2), 1)
    c = np.zeros((h, w), np.uint8)
    c[(sat > 0.16) & (brillo.std((1, 3)) < 9)] = 2
    c[(sat < 0.15) & (v > 118)] = 1
    c[(r > a * 1.55) & (r > g * 1.22)] = 4
    c[(v < 96) & (g > r * 0.97)] = 3
    # Mayoría de 3 x 3, para que no queden casillas sueltas.
    p = np.pad(c, 1, mode="edge")
    votos = np.stack([sum((p[1 + j:h + 1 + j, 1 + i:w + 1 + i] == k).astype(int) for j in (-1, 0, 1) for i in (-1, 0, 1)) for k in range(5)])
    return np.where(votos.max(0) >= 5, votos.argmax(0), c).astype(np.uint8)


def une_calles(firme, plaza):
    """Quita los flecos: aceras y restos de otro firme junto al camino, manchas sueltas y dientes de un metro."""
    def grupos(m):
        visto, salida = np.zeros(m.shape, bool), []
        for y, x in zip(*np.nonzero(m)):
            if visto[y, x]:
                continue
            visto[y, x] = True
            cola = [(y, x)]
            for a, b in cola:
                for q in ((a + 1, b), (a - 1, b), (a, b + 1), (a, b - 1)):
                    if 0 <= q[0] < m.shape[0] and 0 <= q[1] < m.shape[1] and m[q] and not visto[q]:
                        visto[q] = True
                        cola.append(q)
            salida.append(tuple(np.array(cola).T))
        return salida

    def crece(m, n):
        for _ in range(n):
            p = np.pad(m, 1)
            m = m | p[2:, 1:-1] | p[:-2, 1:-1] | p[1:-1, 2:] | p[1:-1, :-2]
        return m
    calle = firme > 0
    # Lo que desaparece al encoger el empedrado dos metros y medio es acera: si toca el camino, es camino.
    empedrado = firme == 1
    ancho = crece(~crece(~empedrado, 2), 3) & empedrado
    camino = crece(firme == 2, 4)
    firme[empedrado & ~ancho & camino & ~plaza] = 2
    for tipo, otro, m2 in ((2, 1, 900), (1, 2, 450)):
        for g in grupos(firme == tipo):
            vecino = crece(firme == otro, 1)[g].any()
            fuera = min(g[0].min(), g[1].min(), ALTO - 1 - g[0].max(), ANCHO - 1 - g[1].max()) == 0
            if len(g[0]) < m2 and vecino and not plaza[g].any() and not (tipo == 2 and fuera):
                firme[g] = otro
    for g in grupos(firme > 0):
        if len(g[0]) < 40:
            firme[g] = 0
    for _ in range(2):
        p = np.pad(firme, 1, mode="edge")
        v = np.stack([sum((p[1 + j:firme.shape[0] + 1 + j, 1 + i:firme.shape[1] + 1 + i] == k).astype(int) for j in (-1, 0, 1) for i in (-1, 0, 1)) for k in range(3)])
        # Solo cambia de clase lo que ya era calle, o los huecos de un metro: un callejón estrecho no se pierde.
        firme = np.where(calle, np.where(v[2] >= 5, 2, np.where(v[1] >= 5, 1, firme)), np.where(v[1] + v[2] >= 6, np.where(v[2] > v[1], 2, 1), firme)).astype(np.uint8)
    return firme


def con_portillos(tapias, intactas):
    """Las tapias con su hueco en cada portillo, como lista de trozos por tapia para que cada una conserve su altura."""
    trozos = [[t] for t in tapias]
    for q in PORTILLOS:
        d, k = min((a_segmento(*q, a, b), k) for k, t in enumerate(tapias) if t not in intactas for a, b in zip(t, t[1:]))
        assert d < 1.5, f"no hay tapia junto al portillo {q}"
        nuevos = []
        for t in trozos[k]:
            # Posición del portillo a lo largo de este trozo.
            largos = [0]
            for a, b in zip(t, t[1:]):
                largos.append(largos[-1] + math.dist(a, b))
            i = min(range(len(t) - 1), key=lambda i: a_segmento(*q, t[i], t[i + 1]))
            if a_segmento(*q, t[i], t[i + 1]) > d + 0.01:
                nuevos.append(t)
                continue
            (ax, ay), (bx, by), l = t[i], t[i + 1], largos[i + 1] - largos[i]
            s = largos[i] + min(l, max(0, ((q[0] - ax) * (bx - ax) + (q[1] - ay) * (by - ay)) / l))
            def en(v):
                j = max(j for j in range(len(t) - 1) if largos[j] <= v)
                f = (v - largos[j]) / (largos[j + 1] - largos[j])
                return round(t[j][0] + (t[j + 1][0] - t[j][0]) * f, 2), round(t[j][1] + (t[j + 1][1] - t[j][1]) * f, 2)
            s0, s1 = s - ANCHO_PORTILLO / 2, s + ANCHO_PORTILLO / 2
            if s0 > 0.4:
                nuevos.append([v for v, w in zip(t, largos) if w < s0 - 0.05] + [en(s0)])
            if s1 < largos[-1] - 0.4:
                nuevos.append([en(s1)] + [v for v, w in zip(t, largos) if w > s1 + 0.05])
        trozos[k] = nuevos
    return trozos


def main():
    arg = argparse.ArgumentParser()
    arg.add_argument("datos", type=Path)
    op = arg.parse_args()
    d = json.loads((op.datos / "pueblo.json").read_text("utf8"))
    azar = random.Random(1936)
    cota = lee_relieve(op.datos, d)
    firme = lee_firme(d)
    for j in range(360, 430):
        for i in range(340, 400):
            if dentro(PATIO_COLEGIO, i + 0.5, j + 0.5) and firme[j, i] == 0:
                firme[j, i] = 2
    en_firme = lambda x, y: 0 <= x < ANCHO and 0 <= y < ALTO and firme[int(y), int(x)] > 0

    nx, ny = ANCHO // PASO + 1, ALTO // PASO + 1
    suelo = np.array([[cota(i * PASO, j * PASO) for i in range(nx)] for j in range(ny)])
    cero = suelo.min()
    suelo -= cero

    # Las calles, sin los baches del modelo de 5 m: cada nudo se promedia solo con sus vecinos de calle.
    calle = np.array([[firme[max(0, j * PASO - 1):j * PASO + 2, max(0, i * PASO - 1):i * PASO + 2].any() for i in range(nx)] for j in range(ny)])

    def alisa(s, libre, veces):
        for _ in range(veces):
            p, m = np.pad(s * calle, 1), np.pad(calle.astype(float), 1)
            suma = p[2:, 1:-1] + p[:-2, 1:-1] + p[1:-1, 2:] + p[1:-1, :-2] + s
            cuenta = m[2:, 1:-1] + m[:-2, 1:-1] + m[1:-1, 2:] + m[1:-1, :-2] + 1
            s = np.where(calle & libre, suma / cuenta, s)
        return s
    antes = suelo
    suelo = alisa(suelo, np.ones_like(calle), 16)
    cambio, puesto = suelo - antes, calle.copy()
    for k in range(3):
        p, m = np.pad(cambio * puesto, 1), np.pad(puesto.astype(float), 1)
        cuenta = m[2:, 1:-1] + m[:-2, 1:-1] + m[1:-1, 2:] + m[1:-1, :-2]
        nuevo = ~puesto & (cuenta > 0)
        cambio = np.where(nuevo, (p[2:, 1:-1] + p[:-2, 1:-1] + p[1:-1, 2:] + p[1:-1, :-2]) / np.maximum(cuenta, 1) * 0.7, cambio)
        puesto |= nuevo
    suelo = antes + cambio

    def cota(x, y):
        u, w = x / PASO, y / PASO
        i, j = min(max(int(u), 0), nx - 2), min(max(int(w), 0), ny - 2)
        fu, fw = u - i, w - j
        return float((suelo[j, i] * (1 - fu) + suelo[j, i + 1] * fu) * (1 - fw) + (suelo[j + 1, i] * (1 - fu) + suelo[j + 1, i + 1] * fu) * fw) + cero

    # Edificios en pie en 1936 según el año del Catastro.
    casas, modernas, sorteo = [], 0, None
    repuesta = lambda e: (e.get("ano") or 0) > 1936 and any(a < np.mean(e["p"][::2]) + DX < c and b < np.mean(e["p"][1::2]) + DY < f for a, b, c, f in REPUESTAS)
    # Las repuestas, al final y sin gastar el azar de las demás: el resto del pueblo no cambia.
    en_casco = lambda e: all(-DX + 0.5 < x < CASCO[0] - DX - 0.5 for x in e["p"][::2]) and all(-DY + 0.5 < z < CASCO[1] - DY - 0.5 for z in e["p"][1::2])
    for e in sorted(d["edificios"], key=lambda e: (repuesta(e), not en_casco(e))):
        if repuesta(e) and sorteo is None:
            sorteo = azar.getstate()
        p = limpia([(e["p"][k] + DX, e["p"][k + 1] + DY) for k in range(0, len(e["p"]), 2)])
        if any(not (0.5 < x < ANCHO - 0.5 and 0.5 < y < ALTO - 0.5) for x, y in p) or area(p) < 3:
            continue
        if (e.get("ano") or 0) > 1936 and not repuesta(e):
            modernas += 1
            continue
        fundida = next((f for f in FUNDIDAS if dentro(p, *f[0])), None)
        if fundida:
            if fundida[1] is None:
                continue
            p = limpia(fundida[1])
        pisos = e["plantas"] or 0
        alt = [cota(x, y) - cero for x, y in p]
        tipo = e.get("especial") or ("pasadizo" if e.get("pasadizo") or any(math.dist(q, (sum(x for x, _ in p) / len(p), sum(y for _, y in p) / len(p))) < 0.5 for q in BAJO_ARCO) else "")
        alza = 7.5 if tipo == "iglesia" and pisos < 2 else 9.0 if tipo == "iglesia" else 18.5 if tipo == "campanario" else 2.6 if pisos < 1 else BAJA + (pisos - 1) * PLANTA
        q = azar.random()
        if e["id"].startswith(COLEGIO):
            tipo = "colegio"
            alza = 7.6
        estilo = "escuela" if tipo == "colegio" else "silleria" if tipo == "iglesia" else "campanario" if tipo == "campanario" else "corral" if pisos < 1 or (area(p) < 40 and pisos < 2) \
            else "mamposteria" if q < 0.42 else "revoco" if q < 0.66 else "ocre" if q < 0.84 else "blanco"
        if dentro(p, 252, 253):
            # Una planta, con el portón y las ventanas a San Martín.
            patio = limpia(PATIO)
            casas.append(dict(p=patio, bajo=min(cota(x, y) for x, y in patio) - cero, alto=max(cota(x, y) for x, y in patio) - cero, alza=2.6, estilo="corral", tipo="", pisos=0, puerta=None, m2=area(patio)))
            p = limpia(COCHERA)
            alt = [cota(x, y) - cero for x, y in p]
            estilo, alza, tipo = "cochera", 3.9, "cochera"
        estilo = next((e for q, e in ESTILOS if dentro(p, *q)), estilo)
        for q, a in PASADIZOS:
            if isinstance(q, tuple) and dentro(p, *q):
                tipo, alza, estilo = "pasadizo", a, "mamposteria"
        casas.append(dict(p=p, bajo=min(alt), alto=max(alt), alza=alza, estilo=estilo, tipo=tipo, pisos=pisos, puerta=None, m2=area(p), id=e["id"]))
    azar.setstate(sorteo)

    for q, a in PASADIZOS:
        if isinstance(q, list):
            p = limpia(q)
            alt = [cota(x, y) - cero for x, y in p]
            casas.append(dict(p=p, bajo=min(alt), alto=max(alt), alza=a, estilo="mamposteria", tipo="pasadizo", pisos=2, puerta=None, m2=area(p)))

    # Casas rehechas dentro de manzanas antiguas, las que cruzan el borde y las que el Catastro no trae. Van al final y con
    # su propio azar: lo que ya estaba no cambia. Se descarta lo que pise un edificio ya puesto, un pasadizo o una plaza.
    otro, rehechas, cortadas, sueltas, puestas = random.Random(1937), 0, 0, 0, {}
    moderna = lambda e: (e.get("ano") or 0) > 1936
    vistos = []
    for e in d["edificios"]:
        entero = [(e["p"][k] + DX, e["p"][k + 1] + DY) for k in range(0, len(e["p"]), 2)]
        borde = any(not (0.5 < x < ANCHO - 0.5 and 0.5 < y < ALTO - 0.5) for x, y in entero)
        p = al_mapa(entero) if borde else entero
        p = limpia(p) if len(p) > 2 else []
        if len(p) > 2 and area(p) >= (12 if borde else 3):
            vistos.append((e, p, borde))
    de = manzanas([p for _, p, _ in vistos])
    vieja = {}
    for (e, p, _), m in zip(vistos, de):
        vieja[m] = vieja.get(m, 0) + (0 if moderna(e) else area(p))
    cola = [(e, p, m, borde) for (e, p, borde), m in zip(vistos, de) if borde or moderna(e) and not repuesta(e)]
    cola += [(dict(id=f"sin catastro {k + 1}", plantas=pisos), limpia(p), -1, False) for k, (pisos, p) in enumerate(SIN_CATASTRO)]
    # Construcción nueva: la posterior a 1936 en una manzana sin nada antiguo. Lo demás posterior es una casa rehecha y sigue en las dos variantes.
    es_nueva = lambda e, m: moderna(e) and vieja.get(m, 0) < MANZANA_VIEJA
    nuevas_ids = {e["id"] for (e, _, _), m in zip(vistos, de) if es_nueva(e, m)}
    for c in casas:
        c["posterior"] = c.get("id") in nuevas_ids
    firmes = [c["p"] for c in casas]
    for e, p, m, borde in cola:
        if moderna(e):
            # Un cuerpo pequeño y con más de media pared al aire es un balcón o una terraza de la obra moderna.
            vecinas = [q for (_, q, _), k in zip(vistos, de) if k == m and q is not p]
            medios = [((a[0] + b[0]) / 2, (a[1] + b[1]) / 2, math.dist(a, b)) for a, b in zip(p, p[1:] + p[:1])]
            libre = sum(l for x, y, l in medios if all(distancia(q, x, y) > 0.35 for q in vecinas)) / sum(l for *_, l in medios)
            if area(p) < 9 and libre > 0.5:
                continue
        x0, y0, x1, y1 = min(x for x, _ in p), min(y for _, y in p), max(x for x, _ in p), max(y for _, y in p)
        puntos = [(x, y) for x in np.arange(x0 + 0.25, x1, 0.5) for y in np.arange(y0 + 0.25, y1, 0.5) if dentro(p, x, y)]
        cerca_ = [q for q in firmes if min(x for x, _ in q) < x1 and max(x for x, _ in q) > x0 and min(y for _, y in q) < y1 and max(y for _, y in q) > y0]
        pisado = sum(any(dentro(q, x, y) for q in cerca_) for x, y in puntos) / max(1, len(puntos))
        if pisado > 0.1:
            print(f"no se repone {e['id']} en {x0:.0f},{y0:.0f}: {pisado:.0%} ocupado")
            continue
        rehechas += moderna(e)
        cortadas += borde
        sueltas += m < 0
        puestas[e["id"]] = p
        pisos = min(e["plantas"] or 1, PISOS_SUELTA if vieja.get(m, 0) < MANZANA_VIEJA else PISOS_REHECHA) if moderna(e) else e["plantas"] or 0
        nave = e.get("uso") in ("industrial", "agricola") and pisos < 2 and area(p) > NAVE
        alt = [cota(x, y) - cero for x, y in p]
        q = otro.random()
        estilo = "corral" if pisos < 1 or (area(p) < 40 and pisos < 2) else "mamposteria" if q < 0.42 else "revoco" if q < 0.66 else "ocre" if q < 0.84 else "blanco"
        if nave:
            estilo = "nave"
        casas.append(dict(p=p, bajo=min(alt), alto=max(alt), alza=4.6 if nave else 2.6 if pisos < 1 else BAJA + (pisos - 1) * PLANTA, estilo=estilo, tipo="", pisos=pisos, puerta=None, m2=area(p), nueva=True, nave=nave, posterior=es_nueva(e, m)))
    modernas -= rehechas

    tapias = []
    for t, tt in zip(d["tapias"], d["tapiaTipos"]):
        pts = [(round(t[k] + DX, 2), round(t[k + 1] + DY, 2)) for k in range(0, len(t), 2)]
        trozo = []
        for q in pts + [None]:
            if q and 1 < q[0] < ANCHO - 1 and 1 < q[1] < ALTO - 1:
                if not trozo or math.dist(trozo[-1], q) >= 0.4:
                    trozo.append(q)
                continue
            if len(trozo) > 1:
                tapias.append(trozo)
            trozo = []
    # Un vértice alineado no aporta cuerpo: menos piezas para el núcleo.
    for t in tapias:
        k = 1
        while k < len(t) - 1:
            if a_segmento(*t[k], t[k - 1], t[k + 1]) < 0.06:
                del t[k]
            else:
                k += 1
    # La tapia del huerto se abre en la verja y lleva pilares.
    cercas = []
    for verja in (VERJA, VERJA_COLEGIO):
        for t in list(tapias):
            k = next((k for k in range(len(t) - 1) if a_segmento(*verja[0], t[k], t[k + 1]) < 0.6 and a_segmento(*verja[1], t[k], t[k + 1]) < 0.6), None)
            if k is None:
                continue
            tapias.remove(t)
            q0, q1 = verja if math.dist(t[k], verja[0]) < math.dist(t[k], verja[1]) else verja[::-1]
            for trozo in (t[:k + 1] + [q0], [q1] + t[k + 1:]):
                if math.dist(trozo[0], trozo[-1]) > 1:
                    cercas.append(trozo)
        print("verjas:", len(cercas))
    assert len(cercas) >= 3, "no aparece la tapia del huerto o la del colegio"
    tapias.append(MURO_HUERTO)

    ruinas = []
    for grosor, bajo, alto, falta, traza, pasos in CASTILLO:
        for (ax, ay), (bx, by) in zip(traza, traza[1:]):
            l = math.dist((ax, ay), (bx, by))
            k = max(1, round(l / 1.7))
            for i in range(k):
                a, b = [(round(ax + (bx - ax) * q / k + DX, 2), round(ay + (by - ay) * q / k + DY, 2)) for q in (i, i + 1)]
                c = ((a[0] + b[0]) / 2, (a[1] + b[1]) / 2)
                if azar.random() < falta or any(math.dist(c, (x + DX, y + DY)) < 1.7 for x, y in pasos) or en_firme(*c):
                    continue
                # Alturas a rachas: el muro sube y baja, no salta a cada metro.
                onda = 0.5 + 0.5 * math.sin((c[0] * 0.9 + c[1] * 0.7) * 0.55)
                ruinas.append((round(bajo + (alto - bajo) * min(1, max(0, onda * 0.8 + azar.uniform(-0.1, 0.3))), 2), grosor, a, b))
    bancales = []
    for traza in BANCALES:
        (ax, ay), (bx, by) = traza
        k = round(math.dist(*traza) / 7)
        for i in range(k):
            if azar.random() < 0.3:
                continue
            q0, q1 = (i + 0.02) / k, (i + 1 - azar.uniform(0.15, 0.35)) / k
            t = [(round(ax + (bx - ax) * q + DX, 2), round(ay + (by - ay) * q + azar.uniform(-0.5, 0.5) + DY, 2)) for q in (q0, (q0 + q1) / 2, q1)]
            if not any(en_firme(*p) for p in t):
                bancales.append(t)
    tapias += bancales

    solidos = [c for c in casas if c["tipo"] != "pasadizo"]
    # Bajo los soportales y los pasadizos, el mismo empedrado que en la calle.
    for c in [next(c for c in casas if dentro(c["p"], *q[0])) for q in SOPORTALES] + [c for c in casas if c["tipo"] == "pasadizo"]:
        for j in range(int(min(y for _, y in c["p"])), int(max(y for _, y in c["p"])) + 1):
            for i in range(int(min(x for x, _ in c["p"])), int(max(x for x, _ in c["p"])) + 1):
                if dentro(c["p"], i + 0.5, j + 0.5):
                    firme[j, i] = 1
    cajas = [(min(x for x, _ in c["p"]), min(y for _, y in c["p"]), max(x for x, _ in c["p"]), max(y for _, y in c["p"])) for c in solidos]

    # Lo que estorba, por casillas de 16 m: el mapa tiene ya cientos de edificios y de tapias.
    casilla, estorbos = 16, {}

    def anota(caja, cosa):
        for i in range(int((caja[0] - 4) // casilla), int((caja[2] + 4) // casilla) + 1):
            for j in range(int((caja[1] - 4) // casilla), int((caja[3] + 4) // casilla) + 1):
                estorbos.setdefault((i, j), []).append(cosa)
    for c, b in zip(solidos, cajas):
        anota(b, (c, b))
    for a, b, grueso in [(a, b, 0.23) for t in tapias + cercas for a, b in zip(t, t[1:])] + [(a, b, g / 2) for _, g, a, b in ruinas]:
        anota((min(a[0], b[0]), min(a[1], b[1]), max(a[0], b[0]), max(a[1], b[1])), (a, b, grueso))

    def despejado(x, y, r, propio=None):
        assert r <= 4
        for cosa in estorbos.get((int(x // casilla), int(y // casilla)), ()):
            if len(cosa) == 3:
                if a_segmento(x, y, cosa[0], cosa[1]) < r + cosa[2]:
                    return False
            elif cosa[0] is not propio and cosa[1][0] - r < x < cosa[1][2] + r and cosa[1][1] - r < y < cosa[1][3] + r and distancia(cosa[0]["p"], x, y) < r:
                return False
        return True

    def salto_de(c, nivel):
        """Escalón que dejaría en la calle de al lado el suelo llano de la casa."""
        return max((abs(suelo[j, i] + cero - nivel) for j in range(max(0, int(min(y for _, y in c["p"]) / PASO) - 3), min(ny, int(max(y for _, y in c["p"]) / PASO) + 4))
                    for i in range(max(0, int(min(x for x, _ in c["p"]) / PASO) - 3), min(nx, int(max(x for x, _ in c["p"]) / PASO) + 4)) if calle[j, i] and distancia(c["p"], i * PASO, j * PASO) <= LLANO), default=0)

    def mejor_puerta(c, hacia=None, a_calle=True):
        """Lado con más fachada a la calle en el que cabe la puerta, con sitio delante y detrás."""
        mejor = None
        p = c["p"]
        for i in range(len(p)):
            a, b = p[i], p[(i + 1) % len(p)]
            l = math.dist(a, b)
            if l < PUERTA + 0.9:
                continue
            ux, uy = (b[0] - a[0]) / l, (b[1] - a[1]) / l
            s = PUERTA / 2 + 0.45
            while s <= l - PUERTA / 2 - 0.45:
                en = lambda f: (a[0] + ux * s - uy * f, a[1] + uy * s + ux * f)
                if (en_firme(*en(-1.4)) or not a_calle) and despejado(*en(-1.3), 1.1, c) and dentro(p, *en(1.5)) and al_borde(p, *en(1.5), i) > 1.35 and dentro(p, *en(2.4)):
                    nota = l - abs(s - l / 2) if hacia is None else -math.dist(en(0), hacia)
                    if mejor is None or nota > mejor[0]:
                        mejor = (nota, i, s, en(0), en(-1.2))
                s += 0.25
        return mejor

    abiertas, orden = [], []
    iglesia = max((c for c in casas if c["tipo"] == "iglesia"), key=lambda c: c["m2"])
    # A eje con el frontón, junto a la torre, como en las fotos.
    m = mejor_puerta(iglesia, (295.9, 271.9))
    if m:
        iglesia["puerta"] = m
        abiertas.append(iglesia)
    cochera = next(c for c in casas if c["tipo"] == "cochera")
    cochera["puerta"] = mejor_puerta(cochera, (250, 250.45))
    assert cochera["puerta"], "la cochera se queda sin portón"
    abiertas.append(cochera)
    colegio = next(c for c in casas if c["tipo"] == "colegio")
    colegio["puerta"] = mejor_puerta(colegio, (364, 402), False)
    assert colegio["puerta"], "el colegio se queda sin puerta"
    abiertas.append(colegio)
    centros = [(x + DX, y + DY) for _, x, y, _ in SECTORES]
    for c in casas:
        if c.get("nueva") or c["tipo"] or any(dentro(c["p"], *q[0]) for q in SOPORTALES) or c["pisos"] < 1 or not 42 <= c["m2"] <= 230 or c["alto"] - c["bajo"] > 2.4:
            continue
        cx, cy = np.mean(c["p"], axis=0)
        orden.append((min(math.dist((cx, cy), q) for q in centros) * (0.7 + 0.6 * azar.random()), id(c), c))
    for _, _, c in sorted(orden, key=lambda t: t[:2]):
        if len(abiertas) >= CASAS:
            break
        m = mejor_puerta(c)
        if m is None or any(math.dist(m[3], q) < 1 for q in CERRADAS):
            continue
        # Dos casas pegadas a distinta altura no pueden tener las dos el suelo llano con una rejilla de 2 m.
        nivel = cota(*m[4])
        # Ni una casa cuyo suelo llano dejaría un escalón en la calle de al lado.
        if salto_de(c, nivel) > 1.05:
            continue
        separadas = lambda o: min(min(distancia(c["p"], *q) for q in o["p"]), min(distancia(o["p"], *q) for q in c["p"]))
        if all(math.dist(m[3], o["puerta"][3]) > 13 and (abs(nivel - cota(*o["puerta"][4])) < 0.2 or separadas(o) > 2 * LLANO) for o in abiertas):
            c["puerta"] = m
            abiertas.append(c)
    # Fuera del casco casi todo es posterior: allí se abren casas y naves junto a cada sector para que también haya interiores.
    van = 0
    for sx, sy in centros:
        aqui = 0
        for c in sorted((c for c in casas if c.get("nueva") and not c["puerta"] and not c["tipo"] and c["pisos"] >= 1 and 42 <= c["m2"] <= (520 if c["nave"] else 230) and c["alto"] - c["bajo"] <= 2.4),
                        key=lambda c: math.dist(np.mean(c["p"], axis=0), (sx, sy))):
            if aqui >= 4 or van >= ABIERTAS_NUEVAS or math.dist(np.mean(c["p"], axis=0), (sx, sy)) > 130:
                break
            m = mejor_puerta(c) or mejor_puerta(c, (sx, sy), False)
            if m is None or any(dentro(c["p"], *q) for q in CERRADAS_NUEVAS):
                continue
            nivel = cota(*m[4])
            separadas = lambda o: min(min(distancia(c["p"], *q) for q in o["p"]), min(distancia(o["p"], *q) for q in c["p"]))
            if salto_de(c, nivel) > 1.05 or not all(math.dist(m[3], o["puerta"][3]) > 13 and (abs(nivel - cota(*o["puerta"][4])) < 0.2 or separadas(o) > 2 * LLANO) for o in abiertas):
                continue
            c["puerta"] = m
            abiertas.append(c)
            aqui += 1
            van += 1

    # Terraza de cada casa con puerta: el suelo de dentro, a la cota de la calle en el umbral.
    natural = suelo.copy()
    peso = np.zeros_like(suelo)
    for c in abiertas:
        fx, fy = c["puerta"][4]
        c["nivel"] = cota(fx, fy) - cero
        b = c["p"]
        for j in range(max(0, int((min(y for _, y in b) - 6) / PASO)), min(ny, int((max(y for _, y in b) + 6) / PASO) + 2)):
            for i in range(max(0, int((min(x for x, _ in b) - 6) / PASO)), min(nx, int((max(x for x, _ in b) + 6) / PASO) + 2)):
                r = distancia(b, i * PASO, j * PASO)
                w = 1 if r <= LLANO else max(0, 1 - (r - LLANO) / 3)
                if w > peso[j, i]:
                    peso[j, i] = w
                    suelo[j, i] = natural[j, i] + (c["nivel"] - natural[j, i]) * w
    suelo = np.maximum(alisa(suelo, peso < 1, 10), 0)
    print("mayor cuesta de calle:", round(max(abs(suelo[j, i] - suelo[j, i + 1]) / PASO for j in range(ny) for i in range(nx - 1) if calle[j, i] and calle[j, i + 1]), 2))

    muebles, muebles_nuevos = [], []

    def pon(clase, x, y, w, f, giro, casa=None):
        """Con 'casa', el objeto va con ella: si es de obra nueva, no sale en la variante de 1936."""
        (muebles_nuevos if casa and casa["posterior"] else muebles).append((clase, x, y, w, f, giro))

    def amuebla(c, numero):
        p, (_, lado, s, _, _) = c["p"], c["puerta"]
        a, b = p[lado], p[(lado + 1) % len(p)]
        l = math.dist(a, b)
        ux, uy = (b[0] - a[0]) / l, (b[1] - a[1]) / l
        paso = [(a[0] + ux * s - uy * f, a[1] + uy * s + ux * f) for f in (0, 0.7, 1.4, 2.1, 2.8)]
        puestos = []

        def cabe(x, y, w, f, giro, contra):
            t = math.radians(giro)
            vx, vy = math.cos(t), math.sin(t)
            for q in (-0.5, 0, 0.5):
                for r in (-0.5, 0, 0.5):
                    X, Y = x + vx * w * q - vy * f * r, y + vy * w * q + vx * f * r
                    if not dentro(p, X, Y) or al_borde(p, X, Y) < (0.4 if contra else 1.5):
                        return False
            radio = math.hypot(w, f) / 2
            return all(math.dist((x, y), q) > radio + 0.75 for q in paso) and all(math.dist((x, y), q[:2]) > radio + q[2] + 0.35 for q in puestos)

        def intenta(clase, w, f):
            for k in sorted((k for k in range(len(p)) if k != lado), key=lambda k: -math.dist(p[k], p[(k + 1) % len(p)])):
                a, b = p[k], p[(k + 1) % len(p)]
                l = math.dist(a, b)
                if l < w + 0.8:
                    continue
                ux, uy = (b[0] - a[0]) / l, (b[1] - a[1]) / l
                for q in (0.5, 0.3, 0.7, 0.18, 0.82):
                    e, h = l * q, 0.43 + f / 2
                    x, y, g = a[0] + ux * e - uy * h, a[1] + uy * e + ux * h, math.degrees(math.atan2(uy, ux))
                    if cabe(x, y, w, f, g, True):
                        puestos.append((x, y, math.hypot(w, f) / 2))
                        pon(clase, x, y, w, f, g, c)
                        return

        if c is iglesia:
            # Altar al fondo del eje de la puerta y bancos a los dos lados del paso central.
            fondo = 3.0
            while dentro(p, a[0] + ux * s - uy * (fondo + 0.5), a[1] + uy * s + ux * (fondo + 0.5)) and al_borde(p, a[0] + ux * s - uy * (fondo + 0.5), a[1] + uy * s + ux * (fondo + 0.5), lado) > 1.6:
                fondo += 0.25
            g = math.degrees(math.atan2(uy, ux))
            pon("altar", a[0] + ux * s - uy * fondo, a[1] + uy * s + ux * fondo, 2.2, 0.9, g)
            f = 4.0
            while f < fondo - 2.6:
                for e in (-2.35, 2.35):
                    x, y = a[0] + ux * (s + e) - uy * f, a[1] + uy * (s + e) + ux * f
                    if dentro(p, x, y) and al_borde(p, x, y) > 2.2:
                        pon("banco", x, y, 2.4, 0.45, g)
                f += 1.9
            return
        if c is colegio:
            # Dos aulas: filas de pupitres con su banco, estufa y armario.
            g = math.degrees(math.atan2(uy, ux))
            for e in np.arange(1.6, l - 1.2, 2.1):
                for f in (1.9, 3.7, 5.5):
                    x, y = a[0] + ux * e - uy * f, a[1] + uy * e + ux * f
                    # Entre el último pupitre y el testero queda un paso, para no cerrar el fondo del aula.
                    if abs(e - s) < 1.9 or al_borde(p, x + ux * 0.65, y + uy * 0.65) < 1.6 or al_borde(p, x - ux * 0.65, y - uy * 0.65) < 1.6 or not cabe(x, y, 1.3, 0.5, g, False) or not cabe(x - uy * 0.62, y + ux * 0.62, 1.2, 0.35, g, True) \
                            or not dentro(p, x - uy * 1.35, y + ux * 1.35) or al_borde(p, x - uy * 1.35, y + ux * 1.35) < 0.9:
                        continue
                    puestos.append((x, y, 0.75))
                    pon("mesa", x, y, 1.3, 0.5, g)
                    pon("banco", x - uy * 0.62, y + ux * 0.62, 1.2, 0.35, g)
            for clase in ("arcon", "hogar"):
                intenta(clase, *dict(arcon=(1.2, 0.55), hogar=(1.6, 0.8))[clase])
            return
        if c is cochera:
            for clase in ("hogar", "mesa", "banco", "arcon", "tonel", "tonel", "lena", "cama"):
                intenta(clase, *dict(hogar=(1.6, 0.8), mesa=(1.5, 0.8), arcon=(1.2, 0.55), cama=(1.9, 1.1), tonel=(0.8, 0.8), lena=(1.6, 0.7), banco=(1.5, 0.45))[clase])
            return
        juegos = [["hogar", "mesa", "arcon"], ["cama", "arcon", "mesa"], ["tonel", "tonel", "lena"], ["hogar", "banco", "mesa"]]
        medidas = dict(hogar=(1.6, 0.8), mesa=(1.5, 0.8), arcon=(1.2, 0.55), cama=(1.9, 1.1), tonel=(0.8, 0.8), lena=(1.6, 0.7), banco=(1.5, 0.45))
        if c.get("nave"):
            juegos = [["lena", "tonel", "tonel", "arcon", "carro", "lena", "mesa"]] * 4
            medidas["carro"] = (2.8, 1.3)
        for clase in juegos[numero % 4]:
            intenta(clase, *medidas[clase])

    lineas, lineas_nuevas = [], []
    numero = 0
    for c in casas:
        alero = n(c["alto"] - c["bajo"] + c["alza"])
        clase, extra = "solar", ""
        if c["tipo"] == "pasadizo":
            clase = "pasadizo"
            alero = n(c["alto"] - c["bajo"] + max(c["alza"], 6.2))
        elif c["puerta"]:
            numero += 1
            clase, extra = "casa", f" {c['puerta'][1]}@{n(c['puerta'][2])}"
            amuebla(c, numero)
            # Con el suelo ya en terraza, el alero se mide desde el umbral.
            alero = n(max(3.2, c["alto"] + c["alza"] - c["nivel"]))
        for q, medio, arcos, fondo, remate in SOPORTALES:
            if dentro(c["p"], *q):
                lado = min(range(len(c["p"])), key=lambda i: math.dist(medio, [(a + b) / 2 for a, b in zip(c["p"][i], c["p"][(i + 1) % len(c["p"])])]))
                clase, extra = "soportal", f" {lado}@{arcos}@{fondo}" + (f"@{remate}" if remate else "")
        (lineas_nuevas if c["posterior"] else lineas).append(f"{clase} {c['estilo']} {alero}{extra} " + " ".join(f"{n(x)} {n(y)}" for x, y in c["p"]))

    for q in d["mobiliario"]:
        if q["t"] == "fuente":
            pon("fuente", q["x"] + DX, q["z"] + DY, 2, 2, 0)
    giro = math.degrees(math.atan2(-5, 15))
    for x, y, w, f in SURCOS:
        pon("surcos", x, y, w, f, giro)
    # Las dos hojas de la verja, abiertas hacia dentro.
    for verja, adentro in ((VERJA, 1), (VERJA_COLEGIO, 1)):
        ux, uy = [(b - a) / math.dist(*verja) for a, b in zip(*verja)]
        for (x, y), e in zip(verja, (1, -1)):
            pon("verja", x + ux * 0.45 * e + uy * 0.85 * adentro, y + uy * 0.45 * e - ux * 0.85 * adentro, 1.5, 0.2, math.degrees(math.atan2(-ux, uy)))
    pon("tonel", 237.2, 275.2, 0.8, 0.8, 0)
    # Bancos entre los árboles de la Plaza de la Iglesia.
    for a, b in zip(ARBOLES_PLAZA[:4:2], ARBOLES_PLAZA[1:4:2]):
        pon("banco", (a[0] + b[0]) / 2, (a[1] + b[1]) / 2, 1.8, 0.5, math.degrees(math.atan2(b[1] - a[1], b[0] - a[0])))
    # Carros y pilas de leña arrimados a las fachadas, donde la calle deja más de 3 m libres.
    libres = [(x, y) for x, y, *_ in ((o["puerta"][3]) for o in abiertas)] + [(q["x"] + DX, q["z"] + DY) for q in d["mobiliario"] if q["t"] == "fuente"]
    libres += [q[1] for q in SOPORTALES] + ARBOLES_PLAZA
    objetos = []
    for _ in range(60000):
        if len(objetos) >= 64:
            break
        c = azar.choice(solidos)
        k = azar.randrange(len(c["p"]))
        a, b = c["p"][k], c["p"][(k + 1) % len(c["p"])]
        l = math.dist(a, b)
        carro = len(objetos) % 3 == 0
        w, f = (2.8, 1.3) if carro else (1.9, 0.7)
        if l < w + 0.6:
            continue
        ux, uy, s = (b[0] - a[0]) / l, (b[1] - a[1]) / l, azar.uniform(w / 2 + 0.2, l - w / 2 - 0.2)
        en = lambda e, h: (a[0] + ux * (s + e) + uy * h, a[1] + uy * (s + e) - ux * h)
        x, y = en(0, f / 2 + 0.1)
        if not all(en_firme(*en(e, h)) for e in (-w / 2, 0, w / 2) for h in (0.6, f + 1.2)) or not all(despejado(*en(e, f + 1.7), 1.35) for e in (-w / 2, 0, w / 2)):
            continue
        if not all(despejado(*en(e, f / 2 + 0.1), f / 2, c) for e in (-w / 2, 0, w / 2)):
            continue
        if any(math.dist((x, y), q) < 4 for q in libres) or any(math.dist((x, y), q) < 17 for q in objetos):
            continue
        objetos.append((x, y))
        pon("carro" if carro else "lena", x, y, w, f, math.degrees(math.atan2(uy, ux)), c)

    # Arcos volados: de muro a muro, por el rumbo dado.
    def muro(x, y, ux, uy):
        t = 0.0
        while t < 4 and not any(b[0] <= x + ux * t <= b[2] and b[1] <= y + uy * t <= b[3] and dentro(c["p"], x + ux * t, y + uy * t) for c, b in zip(solidos, cajas)):
            t += 0.05
        return t
    for x, y, g, grosor in ARCOS:
        ux, uy = math.cos(math.radians(g)), math.sin(math.radians(g))
        a, b = muro(x, y, ux, uy), muro(x, y, -ux, -uy)
        assert a < 4 and b < 4 and a + b > 1.8, f"arco sin muros en {x} {y}: {a} {b}"
        pon("arco", x + ux * (a - b) / 2, y + uy * (a - b) / 2, a + b, grosor, g)
    # En las fachadas: faroles, macetas junto a la pared y el portal de la casa de la villa.
    villa = next(c for c in casas if dentro(c["p"], *CASA_VILLA))
    k = min(range(len(villa["p"])), key=lambda i: villa["p"][i][1] + villa["p"][(i + 1) % len(villa["p"])][1])
    a, b = villa["p"][k], villa["p"][(k + 1) % len(villa["p"])]
    pon("portal", (a[0] + b[0]) / 2, (a[1] + b[1]) / 2, 1.8, 0.3, math.degrees(math.atan2(b[1] - a[1], b[0] - a[0])))
    portal = muebles[-1][1:3]
    macizas = [c for c in solidos if c["estilo"] not in ("corral", "campanario") and not c["puerta"]]
    for clase, cuantos, separa in (("farol", 70, 15), ("maceta", 150, 6)):
        puestos = [portal]
        for _ in range(20000):
            if len(puestos) > cuantos:
                break
            c = azar.choice(macizas)
            k = azar.randrange(len(c["p"]))
            a, b = c["p"][k], c["p"][(k + 1) % len(c["p"])]
            l = math.dist(a, b)
            if l < 2.4 or any(math.dist(q[1], ((a[0] + b[0]) / 2, (a[1] + b[1]) / 2)) < 1 for q in SOPORTALES):
                continue
            s = azar.choice((0.45, l - 0.45)) if clase == "farol" else azar.uniform(0.7, l - 0.7)
            ux, uy = (b[0] - a[0]) / l, (b[1] - a[1]) / l
            x, y = a[0] + ux * s, a[1] + uy * s
            if en_firme(x + uy * 1.2, y - ux * 1.2) and despejado(x + uy * 0.8, y - ux * 0.8, 0.7) and not any(dentro(o["p"], x + uy * 0.5, y - ux * 0.5) for o in casas) \
                    and all(math.dist((x, y), q) > separa for q in puestos) and all(math.dist((x, y), q) > 2 for q in objetos):
                puestos.append((x, y))
                pon(clase, x, y, azar.uniform(0.9, 1.6) if clase == "maceta" else 0.5, 0.35, math.degrees(math.atan2(uy, ux)), c)

    # Puntos ya puestos, por casillas de 4 m, para no compararlos todos con todos.
    def apunta(puestos, x, y, r=0.0):
        puestos.setdefault((int(x // 4), int(y // 4)), []).append((x, y, r))

    def lejos_de(puestos, x, y, d, copa=0.0):
        k = int((d + copa * 4) // 4) + 1
        return all(math.dist((x, y), q[:2]) > d + q[2] * copa for i in range(int(x // 4) - k, int(x // 4) + k + 1) for j in range(int(y // 4) - k, int(y // 4) + k + 1) for q in puestos.get((i, j), ()))
    en_pueblo = lambda x, y: x < CASCO[0] and y < CASCO[1]
    copas = {}
    arboles = [(x, y, 1.7) for x, y in ARBOLES_PLAZA if despejado(x, y, 1.5)] + FRUTALES
    for q in arboles:
        apunta(copas, *q)
    # Árboles de sombra en la acera de la carretera del pueblo, como los de la ortofoto, y a los dos lados de la nacional.
    for calle in d["calles"]:
        if calle.get("tipo") not in ("trunk", "tertiary"):
            continue
        nacional = calle["tipo"] == "trunk"
        pts = [(calle["p"][k] + DX, calle["p"][k + 2] + DY) for k in range(0, len(calle["p"]), 3)]
        for a, b in zip(pts, pts[1:]):
            l = math.dist(a, b)
            ux, uy = (b[0] - a[0]) / l, (b[1] - a[1]) / l
            for k in range(1, int(l / 9)):
                for lado in (-1, 1):
                    for fuera_ in (6.6, 7.4) if nacional else (4.6, 5.4, 6.2):
                        x, y = a[0] + ux * k * 9 - uy * fuera_ * lado, a[1] + uy * k * 9 + ux * fuera_ * lado
                        if 3 < x < ANCHO - 3 and 3 < y < ALTO - 3 and all(firme[int(y + q), int(x + p)] not in (2, 3) for p in (-1.2, 0, 1.2) for q in (-1.2, 0, 1.2)) and despejado(x, y, 1.6) and lejos_de(copas, x, y, 5):
                            arboles.append((x, y, 2.6 if nacional else 2.0))
                            apunta(copas, *arboles[-1])
                            break
    # Malecones de piedra encalada a los dos lados de la nacional, como en las carreteras de la época, donde no hay cruce.
    for calle in d["calles"]:
        if calle.get("tipo") != "trunk":
            continue
        pts = [(calle["p"][k] + DX, calle["p"][k + 2] + DY) for k in range(0, len(calle["p"]), 3)]
        for a, b in zip(pts, pts[1:]):
            l = math.dist(a, b)
            ux, uy = (b[0] - a[0]) / l, (b[1] - a[1]) / l
            for k in range(1, int(l / 7)):
                for lado in (-1, 1):
                    x, y = a[0] + ux * k * 7 - uy * 5.3 * lado, a[1] + uy * k * 7 + ux * 5.3 * lado
                    if 3 < x < ANCHO - 3 and 3 < y < ALTO - 3 and not en_firme(x, y) and not en_firme(x - uy * 1.6 * lado, y + ux * 1.6 * lado) and despejado(x, y, 1.0) and lejos_de(copas, x, y, 1.6):
                        pon("malecon", x, y, 0.45, 0.45, math.degrees(math.atan2(uy, ux)))
    for x, z, r, _ in d["arboles"]:
        x, y = x + DX, z + DY
        if 2 < x < ANCHO - 2 and 2 < y < ALTO - 2 and not en_firme(x, y) and despejado(x, y, 1.2) and all(math.dist((x, y), q[:2]) > 2.4 for q in SURCOS) and math.dist((x, y), VERJA[1]) > 3 and lejos_de(copas, x, y, 2.6 if en_pueblo(x, y) else 3.4):
            arboles.append((x, y, r))
            apunta(copas, x, y, r)

    m_cajas = np.array(cajas)
    cerca_casa = lambda x, y: float(np.hypot(np.maximum(0, np.maximum(m_cajas[:, 0] - x, x - m_cajas[:, 2])), np.maximum(0, np.maximum(m_cajas[:, 1] - y, y - m_cajas[:, 3]))).min())
    # La cubierta del suelo, según la ortofoto: dentro cada 2 m y fuera cada 10 m.
    cerca = cubierta(foto(op.datos, d, "pnoa_cerca_nacional.jpg", -DX, -DY, ANCHO - DX, ALTO - DY, 2), 4)
    im = foto(op.datos, d, "pnoa_lejos_nacional.jpg", -1610, -1610, 2390, 2110, 0.5)
    for j, i in zip(*np.nonzero((cerca == 1) | (cerca == 4))):
        # Patios y tejados claros no son roca.
        if cerca[j, i] == 4 or cerca_casa(i * 2, j * 2) < 9:
            cerca[j, i] = 0
    # Laderas de más de 45 grados: roca que no se sube. No se corta cerca de una calle, una casa, una ruina o una bandera.
    estorba = crece(np.array([[firme[j * PASO:j * PASO + 2, i * PASO:i * PASO + 2].any() for i in range(nx - 1)] for j in range(ny - 1)]), 2)
    for (x0, y0, x1, y1), r in [(b, 3) for b in cajas] + [((min(a[0], b[0]), min(a[1], b[1]), max(a[0], b[0]), max(a[1], b[1])), 3) for _, _, a, b in ruinas] + [((x + DX, y + DY, x + DX, y + DY), r + 2) for _, x, y, r in SECTORES]:
        estorba[max(0, int((y0 - r) / PASO)):int((y1 + r) / PASO) + 1, max(0, int((x0 - r) / PASO)):int((x1 + r) / PASO) + 1] = True
    pared = laderas(suelo, estorba)
    cerca[pared] = 1
    cortados = [[(min(ANCHO - 0.7, max(0.7, x * PASO)), min(ALTO - 0.7, max(0.7, y * PASO))) for x, y in simplifica(q[:len(q) // 2 + 1], 0.9)[:-1] + simplifica(q[len(q) // 2:], 0.9)] for q in contornos(pared)]
    print(f"laderas cortadas: {pared.sum() * PASO * PASO} m2 en {len(cortados)} contornos y {sum(len(q) - 1 for q in cortados)} tramos")
    # La foto es un mosaico: el vuelo del noroeste está más apagado y se iguala con el otro.
    apagado = im[:1262, :1140]
    im = im.copy()
    im[:1262, :1140] = np.clip((apagado - apagado.mean((0, 1))) * 1.12 + apagado.mean((0, 1)), 0, 255)
    im[:, 1140:] = np.clip(im[:, 1140:] * 0.86, 0, 255)
    im[1262:, :1140] = np.clip(im[1262:, :1140] * 0.9, 0, 255)
    gris = im.mean(2, keepdims=True)
    vivo = np.ones(im.shape[:2] + (1,), bool)
    vivo[:1262, :1140] = False
    im = np.where(vivo, gris + (im - gris) * 0.62, im)
    lejos = cubierta(im, 5)
    clase = lambda x, y: lejos[min(max(int((y - DY + 1610) / 10), 0), lejos.shape[0] - 1), min(max(int((x - DX + 1610) / 10), 0), lejos.shape[1] - 1)]
    # Los barrios posteriores a 1936 eran campos en el vuelo de 1956.
    for e in d["edificios"]:
        x, z = np.mean(e["p"][::2]), np.mean(e["p"][1::2])
        if (e.get("ano") or 0) > 1936 and not (0 < x + DX < ANCHO and 0 < z + DY < ALTO):
            i, j = int((x + 1610) / 10), int((z + 1610) / 10)
            lejos[j - 2:j + 3, i - 2:i + 3] = 2

    dentro_mapa = lambda x, y, r=0: -r < x < ANCHO + r and -r < y < ALTO + r
    aire = lambda x, y, r: lejos_de(copas, x, y, r, 0.35)

    # Peñas en la roca y almiares y leña en las eras: dan bulto y cobertura fuera de las calles.
    banderas = [(x + DX, y + DY) for _, x, y, _ in SECTORES]
    def coloca(clase, cuantos, admite, medida, separa):
        puestos = []
        for _ in range(120000):
            if len(puestos) >= cuantos:
                break
            x, y = azar.uniform(16, ANCHO - 4), azar.uniform(4, ALTO - 4)
            w, f = medida()
            if en_firme(x, y) or not admite(x, y, cerca[int(y / 2), int(x / 2)]) or any(math.dist((x, y), q) < separa for q in puestos) or any(math.dist((x, y), q) < 5 for q in banderas):
                continue
            r = math.hypot(w, f) / 2
            if any(en_firme(x + e, y + h) for e in (-r - 1.2, 0, r + 1.2) for h in (-r - 1.2, 0, r + 1.2)) or not despejado(x, y, r + 1.3) or not aire(x, y, r + 0.6):
                continue
            puestos.append((x, y))
            pon(clase, x, y, w, f, azar.uniform(0, 180))
    cuesta = lambda x, y: math.hypot(cota(x + 2, y) - cota(x - 2, y), cota(x, y + 2) - cota(x, y - 2)) / 4
    al_sur = lambda x, y: y - DY > np.interp(x - DX, [q[0] for q in CORTADO], [q[1] for q in CORTADO], left=-999) + 4
    coloca("roca", 260, lambda x, y, c: al_sur(x, y) and (c == 1 and (y < 175 or not en_pueblo(x, y)) or cuesta(x, y) > 0.45), lambda: (azar.uniform(0.9, 2.4), azar.uniform(0.7, 1.5)), 7)
    coloca("almiar", 30, lambda x, y, c: not (196 < x < 250 and 245 < y < 298) and cuesta(x, y) < 0.3 and cerca_casa(x, y) < 45 and al_sur(x, y), lambda: (2.8, 2.8), 28)

    # Matorral: boj, aliaga y romero donde la foto es verde o hay pasto y roca sin labrar.
    matas, puestas_ = [], {}
    for _ in range(90000):
        if len(matas) >= 9000:
            break
        x, y = azar.uniform(1, ANCHO - 1), azar.uniform(1, ALTO - 1)
        c = cerca[int(y / 2), int(x / 2)]
        if en_firme(x, y) or azar.random() > (0.9 if c == 3 else 0.4 if c in (0, 1) else 0.12) or (c != 3 and cerca_casa(x, y) < 3):
            continue
        r = azar.uniform(0.3, 0.72)
        if despejado(x, y, r) and lejos_de(puestas_, x, y, 1.5):
            matas.append((x, y, r))
            apunta(puestas_, x, y)

    # Fuera del mapa, solo para ver: árboles de la foto y bosque sembrado, más claro cuanto más lejos.
    fuera = []
    for x, z, r, _ in d["arboles"]:
        x, y = x + DX, z + DY
        if not dentro_mapa(x, y) and clase(x, y) == 3:
            fuera.append((x, y, r))
    limite = d["terreno"]["casco"]
    y = -1390
    while y < ALTO + 1390:
        paso = 9 if -250 < y < ALTO + 250 else 17
        x = -1390
        while x < ANCHO + 1390:
            lado = 9 if dentro_mapa(x, y, 250) else 17
            px, py = x + azar.uniform(-0.45, 0.45) * lado, y + azar.uniform(-0.45, 0.45) * paso
            c = clase(px, py)
            en_foto = limite["x0"] < px - DX < limite["x0"] + limite["nx"] * 5 - 10 and limite["z0"] < py - DY < limite["z0"] + limite["nz"] * 5 - 10
            if not dentro_mapa(px, py, 1) and (c == 3 and not en_foto or c == 0 and azar.random() < 0.07):
                fuera.append((px, py, azar.uniform(1.8, 3) * (1 if lado == 9 else 1.75)))
            x += lado
        y += paso
    with open(RECURSOS / "afueras.txt", "w", encoding="utf8", newline="\n") as o:
        for x, y, r in fuera:
            o.write(f"arbol {x:.0f} {y:.0f} {r:.1f}\n")
        lejanas = 0
        for e in d["edificios"]:
            p = limpia([(e["p"][k] + DX, e["p"][k + 1] + DY) for k in range(0, len(e["p"]), 2)])
            if all(0.5 < x < ANCHO - 0.5 and 0.5 < y < ALTO - 0.5 for x, y in p):
                continue
            if any(dentro_mapa(x, y, 0.3) for x, y in p):
                # Cruza el borde: aquí va la parte de fuera, si la de dentro está en el mapa.
                if e["id"] not in puestas:
                    continue
                fuera_ = [q for q in (corta(p, 0, 0.6, True), corta(p, 0, ANCHO - 0.6, False), corta(p, 1, 0.6, True), corta(p, 1, ALTO - 0.6, False)) if len(q) > 2]
                p = limpia(max(fuera_, key=lambda q: abs(area(q))))
            if len(p) < 3 or area(p) < 12:
                continue
            lejanas += 1
            pisos = e["plantas"] or 0
            o.write(f"casa {azar.choice(('mamposteria', 'mamposteria', 'revoco', 'ocre'))} {2.6 if pisos < 1 else BAJA + (pisos - 1) * PLANTA:.1f} " + " ".join(f"{n(x)} {n(y)}" for x, y in p) + "\n")
        for c in d["calles"]:
            if c.get("fuente") == "catastro":
                continue
            pts = [(c["p"][k] + DX, c["p"][k + 2] + DY) for k in range(0, len(c["p"]), 3)]
            pts = [p for p in pts if -1350 < p[0] < ANCHO + 1350 and -1350 < p[1] < ALTO + 1350]
            if len(pts) > 1 and not all(dentro_mapa(*p) for p in pts):
                o.write(f"camino {n(max(1.4, c['ancho'] * 0.8))} " + " ".join(f"{x:.0f} {y:.0f}" for x, y in pts) + "\n")
    for nombre, tabla, x0, y0, paso in (("cubierta_cerca", cerca, 0, 0, 2), ("cubierta_lejos", lejos, DX - 1610, DY - 1610, 10)):
        (RECURSOS / (nombre + ".txt")).write_text(f"{x0} {y0} {paso} {tabla.shape[1]} {tabla.shape[0]}\n" + "\n".join("".join(map(str, f)) for f in tabla) + "\n", "utf8", newline="\n")

    # El valle de alrededor cada 20 m, para dibujar el horizonte: MDT de 5 m cerca del pueblo y de 25 m más allá.
    e = d["terreno"]["entorno"]
    crudo = base64.b64decode(json.loads((op.datos / "terreno.json").read_text("utf8"))["base64"])
    v = np.frombuffer(crudo, "<i2", e["nx"] * e["nz"], e["offset"]).reshape(e["nz"], e["nx"]) / 10 - cero
    detalle = lee_relieve(op.datos, d)
    xs, ys = np.arange(-1400, ANCHO + 1410, 20), np.arange(-1400, ALTO + 1410, 20)
    with open(VALLE, "w", encoding="utf8", newline="\n") as o:
        o.write(f"{xs[0]} {ys[0]} 20 {len(xs)} {len(ys)}\n")
        for y in ys:
            j = (y - DY - e["z0"]) / e["paso"]
            i = (xs - DX - e["x0"]) / e["paso"]
            i0, j0 = i.astype(int), int(j)
            fi, fj = i - i0, j - j0
            h = (v[j0, i0] * (1 - fi) + v[j0, i0 + 1] * fi) * (1 - fj) + (v[j0 + 1, i0] * (1 - fi) + v[j0 + 1, i0 + 1] * fi) * fj
            for k, x in enumerate(xs):
                borde = min(x - DX - limite["x0"], limite["x0"] + limite["nx"] * 5 - 10 - x + DX, limite["z0"] + limite["nz"] * 5 - 10 - y + DY)
                w = min(1, max(0, borde / 80)) * min(1, max(0, 1 + (y - DY - limite["z0"]) / 80))
                if w > 0:
                    h[k] += (detalle(x, y) - cero - h[k]) * w
            o.write(" ".join(str(round(k * 10)) for k in h) + "\n")

    def de_obra_nueva(t):
        """La cerca de una parcela cuyo edificio más cercano, a menos de 15 m, es posterior a 1936."""
        x, y = np.mean(t, axis=0)
        d_, k = min((min(distancia(c["p"], *q) for q in (t[0], (x, y), t[-1])), k) for k, (c, b) in enumerate(zip(solidos, cajas)))
        return d_ < 15 and solidos[k]["posterior"]

    creditos = "# Plantas, pisos, año y vía pública: Dirección General del Catastro. Relieve: MDT, CC BY 4.0 ign.es.\n# Calles y caminos: © colaboradores de OpenStreetMap, ODbL.\n"
    aviso = "# Generado por tools/escenario_aren_real.py: no editar a mano.\n" + creditos
    with open(DESTINO / "aren_real_relieve.inc", "w", encoding="utf8", newline="\n") as o:
        o.write(aviso + f"# Cotas en decímetros cada {PASO} m sobre el punto más bajo ({cero + d['origen']['alt']:.1f} m), de norte a sur.\n")
        for fila in retoca([list(map(int, f)) for f in np.rint(suelo * 10).astype(int)]):
            o.write("cotas " + " ".join(map(str, fila)) + "\n")
        o.write("# Firme cada metro: 0 tierra, 1 empedrado, 2 camino.\n")
        for fila in firme:
            corte = [0, *(np.flatnonzero(np.diff(fila)) + 1), ANCHO]
            o.write("firme " + " ".join(f"{b - a} {fila[a]}" for a, b in zip(corte, corte[1:])) + "\n")
    with open(DESTINO / "aren_real_casco.inc", "w", encoding="utf8", newline="\n") as o:
        o.write(aviso + "\n".join(lineas) + "\n")
        nuevas_tapias = []
        for t, trozos in zip(tapias, con_portillos(tapias, bancales)):
            alta = 0.6 if t in bancales else n(1.7 + 0.5 * azar.random())
            if t not in bancales and de_obra_nueva(t):
                nuevas_tapias += [(alta, q) for q in trozos]
                continue
            for trozo in trozos:
                o.write(f"tapia {alta} " + " ".join(f"{n(x)} {n(y)}" for x, y in trozo) + "\n")
        for t in cercas:
            o.write("cerca 1.25 " + " ".join(f"{n(x)} {n(y)}" for x, y in t) + "\n")
        for alto, grosor, a, b in ruinas:
            o.write(f"ruina {n(alto)} {n(grosor)} {n(a[0])} {n(a[1])} {n(b[0])} {n(b[1])}\n")
        o.write("cortado " + " ".join(f"{n(x + DX)} {n(y + DY)}" for x, y in CORTADO) + "\n")
        for q in cortados:
            q = [a for k, a in enumerate(q) if k == 0 or math.dist(a, q[k - 1]) > 0.05]
            if len(q) > 1:
                o.write("cortado " + " ".join(f"{n(x)} {n(y)}" for x, y in q) + "\n")
        for m in muebles:
            o.write(f"mueble {m[0]} " + " ".join(n(v) for v in m[1:]) + "\n")
        for t in arboles + matas:
            o.write("arbol " + " ".join(n(v) for v in t) + "\n")
    with open(DESTINO / "aren_real_nuevo.inc", "w", encoding="utf8", newline="\n") as o:
        o.write(aviso + "# Construcciones nuevas posteriores a 1936, según el Catastro. Las casas antiguas rehechas van en el casco.\n" + "\n".join(lineas_nuevas) + "\n")
        for alta, t in nuevas_tapias:
            o.write(f"tapia {alta} " + " ".join(f"{n(x)} {n(y)}" for x, y in t) + "\n")
        for m in muebles_nuevos:
            o.write(f"mueble {m[0]} " + " ".join(n(v) for v in m[1:]) + "\n")
    # En 1936, donde hoy hay barrios nuevos eran campos: el vuelo de 1956 aún los enseña. Los árboles, uno a uno, son inventados.
    campo = random.Random(1956)
    frutales = {}
    with open(DESTINO / "aren_1936_campos.inc", "w", encoding="utf8", newline="\n") as o:
        o.write(aviso + "# Olivos y almendros donde hoy hay construcciones nuevas.\n")
        for c, b in zip(solidos, cajas):
            if not c["posterior"]:
                continue
            for y in np.arange(round(b[1] / 7) * 7 - 7, b[3] + 8, 7):
                for x in np.arange(round(b[0] / 7) * 7 - 7, b[2] + 8, 7):
                    px, py = x + campo.uniform(-0.7, 0.7), y + campo.uniform(-0.7, 0.7)
                    viejos = [q for q in estorbos.get((int(px // casilla), int(py // casilla)), ()) if len(q) == 3 or not q[0]["posterior"]]
                    if not (4 < px < ANCHO - 4 and 4 < py < ALTO - 4) or campo.random() < 0.25 or any(en_firme(px + i, py + j) for i in (-2, 0, 2) for j in (-2, 0, 2)) \
                            or any(a_segmento(px, py, q[0], q[1]) < 1.8 if len(q) == 3 else distancia(q[0]["p"], px, py) < 2.5 for q in viejos) or not lejos_de(copas, px, py, 3.4) or not lejos_de(frutales, px, py, 5):
                        continue
                    apunta(frutales, px, py)
                    o.write(f"arbol {n(px)} {n(py)} {n(campo.uniform(1.3, 1.9))}\n")

    escuadras = ["squadsize 8", "squad officer support rifle rifle rifle rifle medic assault", "squadvariant officer support rifle rifle rifle rifle engineer rifle",
                 "squadvariant officer support rifle rifle rifle rifle medic assault", "squadvariant officer support rifle rifle rifle rifle sniper rifle", "fieldkits"]
    # Los apoyos del oficial, solo en 1936.
    abiertos = sum(bool(c["puerta"]) for c in casas)
    viejos = sum(bool(c["puerta"]) and not c["posterior"] for c in casas)
    for archivo, mapa, epoca in (("aren_real", "Arén real actual", False), ("aren_1936", "Arén 1936", True)):
        carretera = "Carretera" if epoca else "Nacional"
        ficha = ["about Ambientación de 1936 sobre el Arén real: sus calles, plantas y cuestas, sin el asfalto ni las construcciones nuevas. No es una reconstrucción: el año del Catastro es aproximado",
                 "about y las casas rehechas conservan su planta de hoy. Fachadas, puertas, interiores, cultivos, campamentos y batalla, inventados."] if epoca else \
                [f"about Arén entero, del castillo a la carretera nacional N-230, con sus calles, plantas y cuestas verdaderas: {ANCHO} x {ALTO} m.",
                 "about Están todos los edificios del Catastro de hoy, también los posteriores a 1936. Fachadas, puertas e interiores, inventados;",
                 "about los cultivos, los campamentos y la batalla también: no representa un combate documentado."]
        base = [f"map {mapa}", *ficha,
                "feature Callejones de 2 y 3 m, travesías y plazas en su sitio",
                "feature Arco de Simó, pasadizos bajo las casas y soportales de la Plaza Mayor",
                f"feature {viejos if epoca else abiertos} edificios en los que se entra, con la iglesia",
                f"feature Ruinas del castillo y de San Martín en lo alto · {suelo.max():.0f} m de desnivel",
                "feature Olivos y almendros donde hoy hay barrios nuevos, y caminos de tierra" if epoca else "feature Colegio de la Calle Ribagorza, granjas y carretera nacional",
                "feature F6 Plaza de la Iglesia · F7 Vista aérea · F8 Castillo",
                f"size {ANCHO} {ALTO}", "side 0 Republicanos", "side 1 Nacionales", "base 34 1112 100 370 760 880",
                *(["sinasfalto"] if epoca else []),
                "include aren_real_relieve.inc", "include aren_real_casco.inc", "include aren_1936_campos.inc" if epoca else "include aren_real_nuevo.inc", "include aren_bajo.inc", # tools/aren_bajo.py
                *(f"sector {carretera if k == 'Nacional' else k} {x + DX} {y + DY} {r}" for k, x, y, r in SECTORES),
                f"landmark {104 + DX} {77 + DY} Plaza de la Iglesia", f"landmark {DX} {3 + DY} Plaza Mayor",
                f"landmark {76 + DX} {62 + DY} Iglesia de San Martín",
                f"camera Plaza {118 + DX} {82 + DY} 1.7 250 -8", f"camera General {60 + DX} {ALTO - 6} 95 180 32", f"camera Colegio {120 + DX} {222 + DY} 3 60 -4", f"camera {carretera} {830 + DX} {655 + DY} 8 120 6",
                f"landmark {165 + DX} {196 + DY} Colegio", f"landmark {868 + DX} {672 + DY} " + ("Carretera del valle" if epoca else "Carretera nacional N-230"),
                f"camera Castillo {104 + DX} {-112 + DY} 6 320 0", f"landmark {80 + DX} {-140 + DY} Castillo", f"landmark {212 + DX} {-88 + DY} San Martín (ruinas)", *escuadras]
        conquista = ["relevos", "mode conquest", "minutes 25", "force 0 32 200", "force 1 32 200"]
        # El ataque sube desde la carretera a la Plaza Mayor, un objetivo por fase. Fase: objetivo, aparición del ataque y de la defensa.
        fases = [(carretera, (1112, 780), (960, 700)), # Con los edificios de hoy la defensa se rehace antes: aparece más lejos y el ataque más cerca.
                 ("Ribagorza", (1010, 720), (800, 540)) if epoca else ("Ribagorza", (985, 695), (745, 500)), ("Granjas", (720, 490), (490, 425)),
                 ("Colegio", (470, 440), (250, 300)), ("Iglesia", (400, 370), (200, 200)), ("Mayor", (310, 290), (90, 190))]
        # En 1936 el asalto acaba arriba, en el castillo; y hay camión, autoametralladora y sitios donde bajar a la tropa.
        motor = {"": [], "_ofensiva": []}
        if epoca:
            fases.append(("Castillo", (230, 215), (185, 75)))
            motor[""] = ["apoyos", "barricade 199.2 172.6 4.3 0.8", "barricade 199.6 239.5 0.8 4", "barricade 151.7 223.6 5.3 0.8", "barricade 161.6 256.5 0.8 4", "barricade 278.7 276.6 5.6 0.8", "barricade 250.6 245 0.8 3", "truck 116 406 90 0", "armored 104 430 90 0", "truck 1102 804 270 1", "armored 1070 882 270 1",
                         "dropoff 300 420 0", "dropoff 720 500 1", "dropoff 930 620 1"]
            motor["_ofensiva"] = ["apoyos", "barricade 199.2 172.6 4.3 0.8", "barricade 199.6 239.5 0.8 4", "barricade 151.7 223.6 5.3 0.8", "barricade 161.6 256.5 0.8 4", "barricade 278.7 276.6 5.6 0.8", "barricade 250.6 245 0.8 3", "truck 1102 804 270 1", "armored 1070 882 270 1", "armored 900 712 90 0",
                                  "dropoff 930 620 1", "dropoff 720 500 1", "dropoff 460 440 1"]
            # Medido con partidas de bots: con 200 por bando ganaban siempre los nacionales.
            conquista[-2:] = ["force 0 32 265", "force 1 32 170"]
        ofensiva = ["mode offensive attacker 1", *(f"phase {60 if k == 'Castillo' else d_[0]} {a[0]} {k}" for k, a, d_ in fases),
                    *(f"phasespawn {k} {bando} {x} {y}" for k, (_, a, d_) in enumerate(fases, 1) for bando, (x, y) in ((1, a), (0, d_))),
                    "minutes 8" if epoca else "minutes 6", "hold 30", "force 0 32 180", "force 1 32 240"]
        en_fase = [k for k, _, _ in fases]
        for sufijo, modo, titulo in (("", conquista, ""), ("_ofensiva", ofensiva, " · Ofensiva")):
            # En la Ofensiva solo están los sectores que se disputan.
            suya = [q for q in base if not (sufijo and q.startswith("sector ") and q.split()[1] not in en_fase)]
            s = [aviso + "version 1", f"name {mapa}{titulo} 32 contra 32", "clase " + ("historico" if "1936" in mapa else "jugable"), *suya, *motor[sufijo], *modo]
            (DESTINO / f"{archivo}{sufijo}.scenario").write_text("\n".join(s) + "\n", "utf8", newline="\n")
    print(f"{len(casas)} edificios ({rehechas} rehechas en manzana antigua, {cortadas} cortados por el borde, {sueltas} sin Catastro; {modernas} cuerpos modernos fuera), {numero} con puerta, {len(tapias)} tapias, {len(muebles)} muebles, "
          f"{len(arboles)} árboles, {len(matas)} matas, {len(ruinas)} trozos de ruina, {len(bancales)} de bancal, fuera {len(fuera)} árboles y {lejanas} casas,"
          f" desnivel {suelo.max():.0f} m, iglesia con puerta: {bool(iglesia['puerta'])};"
          f" obra nueva: {len(lineas_nuevas)} edificios, {len(nuevas_tapias)} tapias, {len(muebles_nuevos)} objetos, {abiertos - viejos} con puerta")


if __name__ == "__main__":
    main()
