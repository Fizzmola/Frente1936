"""Genera el escenario «Arén real» a partir de los datos abiertos del pueblo.

Uso: python tools/escenario_aren_real.py carpeta_de_datos

La carpeta lleva pueblo.json (edificios y vía pública del Catastro, calles de OpenStreetMap) y terreno.json (MDT del
IGN), con x hacia el este y z hacia el sur en metros desde 42.259375 N, 0.719849 E. Escribe en
game/Assets/StreamingAssets/Scenarios: aren_real.scenario, aren_real_relieve.inc y aren_real_casco.inc.

Qué es real: plantas de los edificios, número de pisos, año de construcción, vía pública, tapias y relieve.
Qué es inventado: materiales, qué casas se abren, sus puertas y muebles, los carros y la leña.
Necesita numpy.
"""
import argparse
import base64
import json
import math
import random
from pathlib import Path

import numpy as np

ANCHO, ALTO = 420, 270
DX, DY = 205, 100            # del origen de los datos a la esquina noroeste del mapa
PASO = 2                     # rejilla del núcleo
PLANTA, BAJA = 2.9, 3.3      # altura estimada por piso
CASAS = 26
CERRADAS = [(70.35, 61.7), (358.6, 215.95)]  # puertas a las que no se llega andando, según el núcleo
PUERTA = 1.9
LLANO = 2.85                 # diagonal de una casilla: así ningún punto de dentro interpola con la ladera
DESTINO = Path(__file__).resolve().parent.parent / "game/Assets/StreamingAssets/Scenarios"
VALLE = DESTINO.parent.parent / "Resources/Aren/valle.txt"
SECTORES = [("Poniente", -124, -14.5, 12), ("Cruce", -49.5, 24.5, 11), ("Mayor", 0, 5, 11), ("Iglesia", 104, 81, 13), ("Sol", 167, 129, 13)]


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
    # Caminos de fuera del casco, que no están en la vía pública urbana del Catastro.
    for calle in d["calles"]:
        if calle.get("fuente") == "catastro":
            continue
        pts = [(calle["p"][k] + DX, calle["p"][k + 2] + DY) for k in range(0, len(calle["p"]), 3)]
        for a, b in zip(pts, pts[1:]):
            r = calle["ancho"] / 2
            x0, x1 = int(max(0, min(a[0], b[0]) - r - 1)), int(min(ANCHO, max(a[0], b[0]) + r + 2))
            y0, y1 = int(max(0, min(a[1], b[1]) - r - 1)), int(min(ALTO, max(a[1], b[1]) + r + 2))
            if x1 <= x0 or y1 <= y0:
                continue
            sx, sy = xs[y0:y1, x0:x1] + 0.5, ys[y0:y1, x0:x1] + 0.5
            dx, dy = b[0] - a[0], b[1] - a[1]
            t = np.clip(((sx - a[0]) * dx + (sy - a[1]) * dy) / max(1e-9, dx * dx + dy * dy), 0, 1)
            firme[y0:y1, x0:x1][np.hypot(sx - a[0] - dx * t, sy - a[1] - dy * t) <= r] = 2
    # La vía pública manda: empedrado en el casco y camino de tierra donde hoy hay carretera asfaltada.
    i, j = xs - DX - p["x0"], ys - DY - p["z0"]
    c, a = cob[j, i], asf[j, i]
    firme[c >= 8] = 1
    # Las dos plazas van enteras empedradas, aunque hoy las cruce el asfalto.
    plaza = (np.hypot(xs - DX - 104, ys - DY - 81) < 24) | (np.hypot(xs - DX, ys - DY - 5) < 16)
    firme[(a >= 8) & ~plaza] = 2
    firme[(a >= 8) & plaza] = 1
    return firme


def main():
    arg = argparse.ArgumentParser()
    arg.add_argument("datos", type=Path)
    op = arg.parse_args()
    d = json.loads((op.datos / "pueblo.json").read_text("utf8"))
    azar = random.Random(1936)
    cota = lee_relieve(op.datos, d)
    firme = lee_firme(d)
    en_firme = lambda x, y: 0 <= x < ANCHO and 0 <= y < ALTO and firme[int(y), int(x)] > 0

    nx, ny = ANCHO // PASO + 1, ALTO // PASO + 1
    suelo = np.array([[cota(i * PASO, j * PASO) for i in range(nx)] for j in range(ny)])
    cero = suelo.min()
    suelo -= cero

    # Edificios en pie en 1936 según el año del Catastro.
    casas, modernas = [], 0
    for e in d["edificios"]:
        p = limpia([(e["p"][k] + DX, e["p"][k + 1] + DY) for k in range(0, len(e["p"]), 2)])
        if any(not (0.5 < x < ANCHO - 0.5 and 0.5 < y < ALTO - 0.5) for x, y in p) or area(p) < 3:
            continue
        if (e.get("ano") or 0) > 1936:
            modernas += 1
            continue
        pisos = e["plantas"] or 0
        alt = [cota(x, y) - cero for x, y in p]
        tipo = e.get("especial") or ("pasadizo" if e.get("pasadizo") else "")
        alza = 7.5 if tipo == "iglesia" and pisos < 2 else 9.0 if tipo == "iglesia" else 18.5 if tipo == "campanario" else 2.6 if pisos < 1 else BAJA + (pisos - 1) * PLANTA
        q = azar.random()
        estilo = "silleria" if tipo == "iglesia" else "campanario" if tipo == "campanario" else "corral" if pisos < 1 or (area(p) < 40 and pisos < 2) \
            else "mamposteria" if q < 0.42 else "revoco" if q < 0.66 else "ocre" if q < 0.84 else "blanco"
        casas.append(dict(p=p, bajo=min(alt), alto=max(alt), alza=alza, estilo=estilo, tipo=tipo, pisos=pisos, puerta=None, m2=area(p)))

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

    solidos = [c for c in casas if c["tipo"] != "pasadizo"]
    cajas = [(min(x for x, _ in c["p"]), min(y for _, y in c["p"]), max(x for x, _ in c["p"]), max(y for _, y in c["p"])) for c in solidos]

    def despejado(x, y, r, propio=None):
        for c, b in zip(solidos, cajas):
            if c is propio or not (b[0] - r < x < b[2] + r and b[1] - r < y < b[3] + r):
                continue
            if distancia(c["p"], x, y) < r:
                return False
        return all(a_segmento(x, y, a, b) >= r + 0.23 for t in tapias for a, b in zip(t, t[1:]))

    def mejor_puerta(c, hacia=None):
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
                if en_firme(*en(-1.4)) and despejado(*en(-1.3), 1.1, c) and dentro(p, *en(1.5)) and al_borde(p, *en(1.5), i) > 1.35 and dentro(p, *en(2.4)):
                    nota = l - abs(s - l / 2) if hacia is None else -math.dist(en(0), hacia)
                    if mejor is None or nota > mejor[0]:
                        mejor = (nota, i, s, en(0), en(-1.2))
                s += 0.25
        return mejor

    abiertas, orden = [], []
    iglesia = max((c for c in casas if c["tipo"] == "iglesia"), key=lambda c: c["m2"])
    m = mejor_puerta(iglesia, (104 + DX, 80 + DY))
    if m:
        iglesia["puerta"] = m
        abiertas.append(iglesia)
    centros = [(x + DX, y + DY) for _, x, y, _ in SECTORES]
    for c in casas:
        if c["tipo"] or c["pisos"] < 1 or not 42 <= c["m2"] <= 230 or c["alto"] - c["bajo"] > 2.4:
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
        separadas = lambda o: min(min(distancia(c["p"], *q) for q in o["p"]), min(distancia(o["p"], *q) for q in c["p"]))
        if all(math.dist(m[3], o["puerta"][3]) > 13 and (abs(nivel - cota(*o["puerta"][4])) < 0.2 or separadas(o) > 2 * LLANO) for o in abiertas):
            c["puerta"] = m
            abiertas.append(c)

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
    suelo = np.maximum(suelo, 0)

    muebles = []

    def pon(clase, x, y, w, f, giro):
        muebles.append((clase, x, y, w, f, giro))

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
                        pon(clase, x, y, w, f, g)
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
        juegos = [["hogar", "mesa", "arcon"], ["cama", "arcon", "mesa"], ["tonel", "tonel", "lena"], ["hogar", "banco", "mesa"]]
        medidas = dict(hogar=(1.6, 0.8), mesa=(1.5, 0.8), arcon=(1.2, 0.55), cama=(1.9, 1.1), tonel=(0.8, 0.8), lena=(1.6, 0.7), banco=(1.5, 0.45))
        for clase in juegos[numero % 4]:
            intenta(clase, *medidas[clase])

    lineas = []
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
        lineas.append(f"{clase} {c['estilo']} {alero}{extra} " + " ".join(f"{n(x)} {n(y)}" for x, y in c["p"]))

    for q in d["mobiliario"]:
        if q["t"] == "fuente":
            pon("fuente", q["x"] + DX, q["z"] + DY, 2, 2, 0)
    # Carros y pilas de leña arrimados a las fachadas, donde la calle deja más de 3 m libres.
    libres = [(x, y) for x, y, *_ in ((o["puerta"][3]) for o in abiertas)] + [(q["x"] + DX, q["z"] + DY) for q in d["mobiliario"] if q["t"] == "fuente"]
    objetos = []
    for _ in range(60000):
        if len(objetos) >= 34:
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
        pon("carro" if carro else "lena", x, y, w, f, math.degrees(math.atan2(uy, ux)))

    arboles = []
    for x, z, r, _ in d["arboles"]:
        x, y = x + DX, z + DY
        if 2 < x < ANCHO - 2 and 2 < y < ALTO - 2 and not en_firme(x, y) and despejado(x, y, 1.2) and all(math.dist((x, y), q[:2]) > 2.6 for q in arboles):
            arboles.append((x, y, r))

    # El valle de alrededor, cada 40 m del MDT de 25 m, para dibujar el horizonte.
    e = d["terreno"]["entorno"]
    crudo = base64.b64decode(json.loads((op.datos / "terreno.json").read_text("utf8"))["base64"])
    v = np.frombuffer(crudo, "<i2", e["nx"] * e["nz"], e["offset"]).reshape(e["nz"], e["nx"]) / 10 - cero
    xs, ys = np.arange(-1400, ANCHO + 1401, 40), np.arange(-1400, ALTO + 1401, 40)
    VALLE.parent.mkdir(parents=True, exist_ok=True)
    with open(VALLE, "w", encoding="utf8", newline="\n") as o:
        o.write(f"{xs[0]} {ys[0]} 40 {len(xs)} {len(ys)}\n")
        for y in ys:
            j = (y - DY - e["z0"]) / e["paso"]
            i = (xs - DX - e["x0"]) / e["paso"]
            i0, j0 = i.astype(int), int(j)
            fi, fj = i - i0, j - j0
            h = (v[j0, i0] * (1 - fi) + v[j0, i0 + 1] * fi) * (1 - fj) + (v[j0 + 1, i0] * (1 - fi) + v[j0 + 1, i0 + 1] * fi) * fj
            o.write(" ".join(str(round(k * 10)) for k in h) + "\n")

    creditos = "# Plantas, pisos, año y vía pública: Dirección General del Catastro. Relieve: MDT, CC BY 4.0 ign.es.\n# Calles y caminos: © colaboradores de OpenStreetMap, ODbL.\n"
    aviso = "# Generado por tools/escenario_aren_real.py: no editar a mano.\n" + creditos
    with open(DESTINO / "aren_real_relieve.inc", "w", encoding="utf8", newline="\n") as o:
        o.write(aviso + f"# Cotas en decímetros cada {PASO} m sobre el punto más bajo ({cero + d['origen']['alt']:.1f} m), de norte a sur.\n")
        for fila in np.rint(suelo * 10).astype(int):
            o.write("cotas " + " ".join(map(str, fila)) + "\n")
        o.write("# Firme cada metro: 0 tierra, 1 empedrado, 2 camino.\n")
        for fila in firme:
            corte = [0, *(np.flatnonzero(np.diff(fila)) + 1), ANCHO]
            o.write("firme " + " ".join(f"{b - a} {fila[a]}" for a, b in zip(corte, corte[1:])) + "\n")
    with open(DESTINO / "aren_real_casco.inc", "w", encoding="utf8", newline="\n") as o:
        o.write(aviso + "\n".join(lineas) + "\n")
        for t in tapias:
            o.write(f"tapia {n(1.7 + 0.5 * azar.random())} " + " ".join(f"{n(x)} {n(y)}" for x, y in t) + "\n")
        for m in muebles:
            o.write(f"mueble {m[0]} " + " ".join(n(v) for v in m[1:]) + "\n")
        for t in arboles:
            o.write("arbol " + " ".join(n(v) for v in t) + "\n")
    s = [aviso + "version 1", "name Arén real 32 contra 32", "map Arén (pueblo real)",
         "about El casco de Arén con sus calles, plantas y cuestas verdaderas, 420 x 270 m.",
         "about Sin los edificios que el Catastro fecha después de 1936. Fachadas, puertas e interiores son inventados;",
         "about la batalla también: no representa un combate documentado.",
         "feature Callejones de 2 y 3 m, travesías y plazas en su sitio",
         f"feature {numero} edificios en los que se entra, con la iglesia",
         "feature Ladera real: 113 m de desnivel", "feature F6 Plaza de la Iglesia · F7 Vista aérea",
         f"size {ANCHO} {ALTO}", "side 0 Republicanos", "side 1 Nacionales", "base 10 410",
         "include aren_real_relieve.inc", "include aren_real_casco.inc",
         *(f"sector {k} {x + DX} {y + DY} {r}" for k, x, y, r in SECTORES),
         f"landmark {104 + DX} {77 + DY} Plaza de la Iglesia", f"landmark {DX} {3 + DY} Plaza Mayor",
         f"landmark {76 + DX} {62 + DY} Iglesia de San Martín",
         f"camera Plaza {118 + DX} {82 + DY} 1.7 250 -8", f"camera General {60 + DX} {ALTO - 6} 95 180 32",
         "squadsize 8", "squad officer support rifle rifle rifle rifle medic assault",
         "squadvariant officer support rifle rifle rifle rifle engineer rifle",
         "squadvariant officer support rifle rifle rifle rifle medic assault",
         "squadvariant officer support rifle rifle rifle rifle sniper rifle", "fieldkits", "mode conquest", "minutes 20", "force 0 32 200", "force 1 32 200"]
    (DESTINO / "aren_real.scenario").write_text("\n".join(s) + "\n", "utf8", newline="\n")
    print(f"{len(casas)} edificios ({modernas} posteriores a 1936 fuera), {numero} con puerta, {len(tapias)} tapias, {len(muebles)} muebles, "
          f"{len(arboles)} árboles, desnivel {suelo.max():.0f} m, iglesia con puerta: {bool(iglesia['puerta'])}")


if __name__ == "__main__":
    main()
