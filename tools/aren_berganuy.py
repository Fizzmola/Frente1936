"""Alarga Arén hacia poniente hasta Berganuy y lo hace jugable: escribe aren_oeste.inc y aren_berganuy.scenario.

    python tools/aren_berganuy.py osm.json

El pueblo de Arén no se toca: sus mismos archivos se cargan corridos OESTE metros al este con la orden 'desplaza'.
Relieve: MDT25, CC BY 4.0 ign.es (el de Resources/Aren/valle.txt, a 20 m), suavizado a 2 m. Plantas de las casas y trazado de las
pistas: © colaboradores de OpenStreetMap, ODbL. Mirando la vista aérea de Google Maps, sin copiar ni calcar, se aproximan a ojo los
campos de labor en terrazas y sus setos. Se sabe que la parroquia es del siglo XII, reformada en el XVIII (Wikipedia, que cita
ribagorza.com), pero no cuál de los edificios es: aquí es el que está suelto a la entrada, y es una suposición. Inventado además:
alturas, fachadas, qué casas se abren, muebles, muros, rocas, dónde está cada árbol, los nombres de los sectores y la batalla.
"""
import json
import math
import random
import sys
from pathlib import Path

from aren_norte import AREN, DESTINO, ALTO, ANCHO, LLANO, PASO, a_segmento, aqui, area, curva, dentro, distancia, lee_cubierta, lee_rejilla, liso, num

OESTE = 3100
GRANDE = OESTE + ANCHO
AZAR = random.Random(1173)
# En coordenadas del mapa del pueblo: Berganuy queda en las x negativas.
SECTORES = [("Berganuy", -2884, 512, 14), ("Eras", -2654, 556, 14), ("Collado", -2239, 673, 14), ("Loma", -1536, 693, 14), ("Carrasca", -880, 793, 14), ("Iglesia", 309, 281, 13), ("Colegio", 346, 409, 14)]
# La iglesia: nave alargada y torre a los pies, sobre la huella del edificio suelto de la entrada.
EJE, LADO, CABO = (0.463, 0.886), (0.886, -0.463), (-2895.9, 468.3)
def en_eje(s, t): return (CABO[0] + EJE[0] * s + LADO[0] * t, CABO[1] + EJE[1] * s + LADO[1] * t)
TORRE = [en_eje(0, -2.3), en_eje(0, 2.3), en_eje(4.6, 2.3), en_eje(4.6, -2.3)][::-1]
NAVE = [en_eje(4.6, -4.3), en_eje(4.6, 4.3), en_eje(23, 4.3), en_eje(25.5, 2), en_eje(25.5, -2), en_eje(23, -4.3)][::-1]


def suelto(x, y): return max(0.0, -x)     # metros hasta el mapa del pueblo, que no se toca
def en_mapa(x, y, m=0): return -OESTE + m <= x <= ANCHO - m and m <= y <= ALTO - m
def puntos(p): return " ".join(num(q) for v in p for q in (v[0] + OESTE, v[1]))


def main():
    cota, cubierta = lee_rejilla(), lee_cubierta()
    osm = json.loads(Path(sys.argv[1]).read_text(encoding="utf-8"))["elements"]
    pueblo, calle = [], []
    for l in (DESTINO / "aren_real_relieve.inc").read_text(encoding="utf-8").splitlines():
        if l.startswith("cotas"): pueblo.append([int(q) / 10 for q in l.split()[1:]])
        if l.startswith("firme"):
            t = l.split()[1:]
            calle.append([int(c) for n, c in zip(t[::2], t[1::2]) for _ in range(int(n))])
    # ---- pistas: las que tocan el mapa por poniente, llevadas justo encima de las que ya entran en el del pueblo ----
    bocas = []
    for j in range(ALTO):
        if calle[j][0] and not (j and calle[j - 1][0]): bocas.append([j, j])
        if calle[j][0]: bocas[-1][1] = j + 1
    vias = []
    for e in osm:
        t = e.get("tags", {})
        if t.get("highway") not in ("track", "residential", "service", "path"): continue
        q = [aqui(g["lat"], g["lon"]) for g in e["geometry"]]
        if not any(-OESTE - 40 < x < 0 and -40 < y < ALTO + 40 for x, y in q): continue
        fino = curva(q, 4)
        cruce = next((a[1] + (b[1] - a[1]) * a[0] / (a[0] - b[0]) for a, b in zip(fino, fino[1:]) if (a[0] < 0) != (b[0] < 0)), None)
        if cruce is not None:
            salto = min(((a + b) / 2 - cruce for a, b in bocas), key=abs)
            if abs(salto) < 14: fino = [(x, y + salto * liso(1 + x / 60)) if x < 0 else (x, y + salto * (1 - liso(x / 60))) for x, y in fino]
        vias.append((2.2 if t["highway"] == "path" else 3.4, fino))
    # El ramal que entra en el casco, y el que baja al barrio de abajo: se ven desde el aire y no están en el mapa abierto.
    vias += [(3.0, curva([(-2899, 506), (-2905, 499), (-2910, 493)], 3)), (3.0, curva([(-2878, 511), (-2881, 545), (-2879, 580), (-2880, 598)], 4)), (2.6, curva([(-2902, 606), (-2915, 612), (-2918, 630), (-2917, 660)], 4))]
    trozos = {}
    for ancho, q in vias:
        for a, b in zip(q, q[1:]):
            for i in range(int((min(a[0], b[0]) - 14) // 20), int((max(a[0], b[0]) + 14) // 20) + 1):
                for j in range(int((min(a[1], b[1]) - 14) // 20), int((max(a[1], b[1]) + 14) // 20) + 1): trozos.setdefault((i, j), []).append((ancho, a, b))
    def al_camino(x, y): return min((a_segmento(x, y, a, b)[0] - ancho / 2 for ancho, a, b in trozos.get((int(x // 20), int(y // 20)), ())), default=14.0)
    def en_via(x, y, m=0.0): return al_camino(x, y) < m

    # ---- casas ----
    casas = []
    for l in (AREN / "afueras.txt").read_text(encoding="utf-8").splitlines():
        p = l.split()
        if not p or p[0] != "casa": continue
        q = [(float(p[i]), float(p[i + 1])) for i in range(3, len(p), 2)]
        if not all(en_mapa(x, y, 2) and suelto(x, y) > 2 for x, y in q): continue
        # Las tres piezas del edificio suelto son aquí la iglesia y, pegado, el corral del cura.
        if any(math.dist(q[0], v) < 0.3 for v in ((-2901.7, 471.1), (-2886.7, 478.1))): continue
        if area(q) < 0: q = q[::-1]
        casas.append({"estilo": p[1], "alto": float(p[2]), "p": q})
    # Tierra adentro casi todo es piedra vista; los revocos son pocos.
    for k, c in enumerate(casas):
        if c["estilo"] in ("ocre", "revoco") and k % 3: c["estilo"] = "mamposteria"
        c["alto"] = min(c["alto"], 7.4)
    casas += [{"estilo": "silleria", "alto": 7.6, "p": NAVE if area(NAVE) > 0 else NAVE[::-1], "iglesia": True}, {"estilo": "campanario", "alto": 13.2, "p": TORRE if area(TORRE) > 0 else TORRE[::-1]}]
    cuadro = {}
    for c in casas:
        xs, ys = [v[0] for v in c["p"]], [v[1] for v in c["p"]]
        c["caja"] = (min(xs), min(ys), max(xs), max(ys))
        for i in range(int((c["caja"][0] - 40) // 20), int((c["caja"][2] + 40) // 20) + 1):
            for j in range(int((c["caja"][1] - 40) // 20), int((c["caja"][3] + 40) // 20) + 1): cuadro.setdefault((i, j), []).append(c)
    def a_casa(x, y, menos=None): return min((distancia(c["p"], x, y) for c in cuadro.get((int(x // 20), int(y // 20)), ()) if c is not menos), default=40.0)

    # ---- relieve a 2 m ----
    nx, ny, n_o = GRANDE // PASO + 1, ALTO // PASO + 1, OESTE // PASO
    def mata(x, y): return 0.35 * math.sin(x * 0.11 + 2 * math.sin(y * 0.05)) * math.sin(y * 0.09 + 1.3 * math.sin(x * 0.07)) + 0.12 * math.sin(x * 0.43 + y * 0.31)
    suelo = []
    for j in range(ny):
        y = j * PASO
        salto, fila = pueblo[j][0] - cota(0, y), []
        for i in range(n_o):
            x = i * PASO - OESTE
            k = 1 - liso(-x / 70)
            fila.append(cota(x, y) + mata(x, y) * (1 - k) + salto * k)
        suelo.append(fila + pueblo[j][:])
    def pisa(x, y):
        u, v = min(max((x + OESTE) / PASO, 0), nx - 1.001), min(max(y / PASO, 0), ny - 1.001)
        a, b = int(u), int(v)
        return (suelo[b][a] * (1 - u + a) + suelo[b][a + 1] * (u - a)) * (1 - v + b) + (suelo[b + 1][a] * (1 - u + a) + suelo[b + 1][a + 1] * (u - a)) * (v - b)
    def pende(x, y): return math.hypot(pisa(x + 2, y) - pisa(x - 2, y), pisa(x, y + 2) - pisa(x, y - 2)) / 4
    def monte(x, y):
        """Hacia dónde sube la ladera."""
        gx, gy = pisa(x + 4, y) - pisa(x - 4, y), pisa(x, y + 4) - pisa(x, y - 4)
        l = math.hypot(gx, gy) or 1.0
        return gx / l, gy / l

    def asienta(ancho, q, vueltas, respeta):
        s = [v for v in curva(q, 2) if en_mapa(*v) and suelto(*v) > 1]
        if len(s) < 3: return
        z = [pisa(*v) for v in s]
        for _ in range(vueltas): z = [z[0]] + [(z[k - 1] + 2 * z[k] + z[k + 1]) / 4 for k in range(1, len(z) - 1)] + [z[-1]]
        cerca = {}
        for (x, y), h in zip(s, z):
            for j in range(max(0, int((y - 10) / PASO)), min(ny, int((y + 10) / PASO) + 2)):
                for i in range(max(0, int((x + OESTE - 10) / PASO)), min(n_o, int((x + OESTE + 10) / PASO) + 2)):
                    d = math.hypot(i * PASO - OESTE - x, j * PASO - y)
                    if d < cerca.get((i, j), (10, 0))[0]: cerca[i, j] = (d, h)
        for (i, j), (d, h) in cerca.items():
            x, y = i * PASO - OESTE, j * PASO
            k = (1 - liso((d - ancho / 2 - 1) / 5)) * liso(suelto(x, y) / 20)
            if respeta: k *= liso((a_casa(x, y) - 0.2) / 3.6)
            suelo[j][i] += (h - suelo[j][i]) * k
    for ancho, q in vias: asienta(ancho, q, 40, False)

    # ---- qué casas se abren y a qué altura se asienta cada una ----
    for c in casas:
        p = c["p"]
        c["z"], mejor = sum(pisa(*v) for v in p) / len(p), None
        for k in range(len(p)):
            a, b = p[k], p[(k + 1) % len(p)]
            l = math.dist(a, b)
            if l < 4: continue
            ux, uy = (b[0] - a[0]) / l, (b[1] - a[1]) / l
            m = (a[0] + ux * l / 2, a[1] + uy * l / 2)
            en = lambda f, e=0.0, m=m, ux=ux, uy=uy: (m[0] + ux * e - uy * f, m[1] + uy * e + ux * f)
            if not all(dentro(p, *en(f, e)) for f in (0.6, 1.6, 2.6) for e in (-0.8, 0, 0.8)): continue
            if any(a_casa(*en(-f), c) < 1.6 for f in (1, 2.5, 4)): continue
            nota = al_camino(*en(-1)) - l * 0.3
            if mejor is None or nota < mejor[0]: mejor = (nota, k, l / 2, en)
        c["puerta"] = mejor
    abre = sorted((c for c in casas if c["puerta"] and c["alto"] > 5 and c["estilo"] != "campanario"), key=lambda c: (not c.get("iglesia"), c["puerta"][0]))[:11]
    aparte = lambda a, b: min(min(distancia(b["p"], *v) for v in a["p"]), min(distancia(a["p"], *v) for v in b["p"]))
    vecinas = [(a, b, 0.4 + 0.22 * h) for k, a in enumerate(casas) for b in casas[:k] if math.dist(a["p"][0], b["p"][0]) < 60 for h in (aparte(a, b),) if h < 12]
    for _ in range(400):
        for a, b, salto in vecinas:
            d = a["z"] - b["z"]
            if abs(d) > salto:
                m = (abs(d) - salto) / 2 * (1 if d > 0 else -1)
                a["z"] -= m
                b["z"] += m
    casas[-1]["z"] = casas[-2]["z"]
    for j in range(ny):
        y = j * PASO
        for i in range(n_o):
            x = i * PASO - OESTE
            de = [(distancia(c["p"], x, y), c["z"]) for c in cuadro.get((int(x // 20), int(y // 20)), ()) if c["caja"][0] - 9 < x < c["caja"][2] + 9 and c["caja"][1] - 9 < y < c["caja"][3] + 9]
            if not de: continue
            d = min(de)[0]
            z = sum(h / (0.05 + e) ** 2 for e, h in de) / sum(1 / (0.05 + e) ** 2 for e, h in de)
            if d < 8: suelo[j][i] += (z - suelo[j][i]) * (1 - liso((d - LLANO) / 5))
    for ancho, q in vias:
        if any(a_casa(*v) < 25 for v in q): asienta(ancho, q, 60, True)

    # ---- firme cada metro ----
    firme = [[0] * OESTE + f[:] for f in calle]
    def tierra(x, y):
        i, j = int(x + OESTE), int(y)
        if 0 <= i < OESTE and 0 <= j < ALTO: firme[j][i] = 2
    for (a, b), cs in cuadro.items():
        for y in range(max(0, b * 20), min(ALTO, b * 20 + 20)):
            for x in range(a * 20, a * 20 + 20):
                d = sorted(distancia(c["p"], x + 0.5, y + 0.5) for c in cs)
                if d[0] < 1.7 + 1.1 * math.sin(x * 0.31 + y * 0.23) or len(d) > 1 and d[1] < 4.2: tierra(x, y)
    for ancho, q in vias:
        for a, b in zip(q, q[1:]):
            for y in range(int(min(a[1], b[1]) - 4), int(max(a[1], b[1]) + 5)):
                for x in range(math.floor(min(a[0], b[0]) - 4), min(0, int(max(a[0], b[0]) + 5))):
                    if a_segmento(x + 0.5, y + 0.5, a, b)[0] < ancho / 2: tierra(x, y)
    for c in abre:
        for f in range(6):
            for e in (-1, 0, 1):
                x, y = c["puerta"][3](-f, e)
                if a_casa(x, y) > 0: tierra(math.floor(x), y)

    # ---- lo que se pone encima ----
    o, ocupado = [], {}
    def ocupa(x, y, r): ocupado.setdefault((int(x // 30), int(y // 30)), []).append((x, y, r))
    def libre(x, y, r):
        a, b = int(x // 30), int(y // 30)
        return all(math.dist((x, y), q[:2]) > r + q[2] for i in (-1, 0, 1) for j in (-1, 0, 1) for q in ocupado.get((a + i, b + j), ()))
    def sitio(x, y, r, casa=2.5): return en_mapa(x, y, 4) and suelto(x, y) > 4 and not en_via(x, y, r + 0.8) and a_casa(x, y) > r + casa and libre(x, y, r)
    def pega(clase, x, y, w, f, giro, r=None):
        o.append(f"mueble {clase} {num(x + OESTE)} {num(y)} {num(w)} {num(f)} {num(giro)}")
        ocupa(x, y, r or max(w, f) / 2)
    for _, x, y, _ in SECTORES: ocupa(x, y, 5)
    # Donde salen los de Berganuy, llano y sin estorbos.
    for y in range(385, 476, 10): ocupa(-3060, y, 8)
    for c in abre:
        for f in (1, 4): ocupa(*c["puerta"][3](-f), 2.2)
    for c in casas:
        if c not in abre:
            o.append(f"solar {c['estilo']} {num(c['alto'])} {puntos(c['p'])}")
            continue
        _, lado, s, en = c["puerta"]
        o.append(f"casa {c['estilo']} {num(c['alto'])} {lado}@{num(s)} {puntos(c['p'])}")
        p, puestos = c["p"], [(*en(f), 0.9) for f in (0.5, 1.5, 2.5)]
        if c.get("iglesia"):
            # Dos filas de bancos, con el pasillo en medio.
            for fila in range(4):
                for t in (-2.1, 2.1):
                    x, y = en_eje(9 + fila * 2.6, t)
                    if all(math.dist((x, y), q[:2]) > q[2] + 1.6 for q in puestos): o.append(f"mueble banco {num(x + OESTE)} {num(y)} 2.4 0.5 {num(math.degrees(math.atan2(LADO[1], LADO[0])))}")
            continue
        for clase, w, f in (("hogar", 1.4, 0.6), ("mesa", 1.5, 0.8), ("cama", 1.9, 1.1), ("arcon", 1.2, 0.55), ("tonel", 0.7, 0.7), ("sacos", 1.2, 0.8)):
            for a, b in sorted(((p[k], p[(k + 1) % len(p)]) for k in range(len(p)) if k != lado), key=lambda t: AZAR.random()):
                l = math.dist(a, b)
                if l < w + 1.4: continue
                ux, uy, e, h = (b[0] - a[0]) / l, (b[1] - a[1]) / l, l * AZAR.choice((0.3, 0.5, 0.7)), 0.45 + f / 2
                x, y = a[0] + ux * e - uy * h, a[1] + uy * e + ux * h
                r = math.hypot(w, f) / 2
                if dentro(p, x, y) and all(dentro(p, x + ux * i * w / 2 - uy * k * f / 2, y + uy * i * w / 2 + ux * k * f / 2) for i in (-1, 1) for k in (-1, 1)) and all(math.dist((x, y), q[:2]) > r + q[2] + 0.4 for q in puestos):
                    puestos.append((x, y, r))
                    o.append(f"mueble {clase} {num(x + OESTE)} {num(y)} {w} {f} {num(math.degrees(math.atan2(uy, ux)))}")
                    break
    # Al pie de las fachadas: leña, macetas, bancos, toneles y algún farol.
    faroles = []
    for c in casas:
        p = c["p"]
        for a, b in zip(p, p[1:] + p[:1]):
            l = math.dist(a, b)
            if l < 4.5 or c["estilo"] in ("silleria", "campanario"): continue
            ux, uy = (b[0] - a[0]) / l, (b[1] - a[1]) / l
            fuera = lambda e, f: (a[0] + ux * e + uy * f, a[1] + uy * e - ux * f)
            if a_casa(*fuera(l / 2, 0.8)) < 0.5: continue
            giro = math.degrees(math.atan2(uy, ux))
            for clase, w, f, prob in (("maceta", 0.45, 0.45, 0.15), ("lena", 1.8, 0.6, 0.25), ("banco", 1.5, 0.45, 0.1), ("tonel", 0.7, 0.7, 0.12)):
                x, y = fuera(l * AZAR.choice((0.12, 0.2, 0.8, 0.88)), f / 2 + 0.12)
                if AZAR.random() < prob and a_casa(x, y) > 0.02 and libre(x, y, w / 2) and not en_via(x, y, 0.3): pega(clase, x, y, w, f, giro, w / 2 + 0.2)
            x, y = fuera(l * 0.5, 0.05)
            if AZAR.random() < 0.3 and c["alto"] > 5 and all(math.dist((x, y), q) > 30 for q in faroles):
                faroles.append((x, y))
                o.append(f"mueble farol {num(x + OESTE)} {num(y)} 0.5 0.3 {num(giro)}")

    # ---- campos: bancales de cereal siguiendo la curva de nivel, con su margen de piedra y su seto ----
    setos, frutales, campos = [], [], 0
    def campo(x, y, largo, hondo, cultivo):
        gx, gy = monte(x, y)
        esq = lambda s, t: (x - gy * s * largo / 2 + gx * t * hondo / 2, y + gx * s * largo / 2 + gy * t * hondo / 2)
        malla = [esq(s / 3, t / 2) for s in range(-3, 4) for t in range(-2, 3)]
        if not all(sitio(*v, 1.6, 3) for v in malla) or max(pende(*v) for v in malla) > 0.24: return False
        q = [esq(-1, -1), esq(1, -1), esq(1, 1), esq(-1, 1)]
        if area(q) < 0: q = q[::-1]
        o.append(f"parcela {cultivo} {puntos(q)}")
        for k in range(int(largo / 8) + 1):
            for t in range(int(hondo / 8) + 1): ocupa(*esq(-1 + 2 * k * 8 / largo, -1 + 2 * t * 8 / hondo), 5.0)
        # El margen de arriba, por fuera del campo, con un paso.
        borde = [esq(s, 1 + 3.2 / hondo) for s in (-0.95, -0.5, -0.06, 0.1, 0.5, 0.95)]
        for t in (borde[:3], borde[3:]):
            if pende(*t[1]) > 0.09 and all(sitio(*v, 0.3, 2) or not libre(*v, 0.3) and not en_via(*v, 1.4) and a_casa(*v) > 2 for v in t): o.append(f"tapia {num(AZAR.uniform(0.6, 0.9))} {puntos(t)}")
        for k in range(int(largo / 3.2)):
            if AZAR.random() < 0.75: setos.append(esq(-1 + 2 * k * 3.2 / largo, 1 + AZAR.uniform(9.5, 12) / hondo))
        return True
    for x0, y0, r0, quiere in ((-2900, 540, 190, 26), (-2700, 520, 170, 14), (-2450, 560, 200, 12), (-2230, 640, 170, 10), (-1950, 640, 200, 8), (-1560, 640, 200, 8), (-1100, 640, 220, 6), (-600, 600, 230, 6), (-200, 480, 160, 5)):
        hechos = 0
        for _ in range(1400):
            if hechos >= quiere: break
            g, d = AZAR.uniform(0, 2 * math.pi), r0 * math.sqrt(AZAR.random())
            x, y = x0 + math.cos(g) * d, y0 + math.sin(g) * d
            if not en_mapa(x, y, 12) or cubierta(x, y) == 3 and d > 120: continue
            hechos += campo(x, y, AZAR.uniform(24, 62), AZAR.uniform(14, 28), AZAR.choice(("trigo", "trigo", "trigo", "barbecho", "barbecho", "vinedo") if x < -2300 else ("trigo", "barbecho", "vinedo")))
        campos += hechos

    # ---- muros de los caminos: pretil donde cae la ladera, contención donde la corta ----
    def bordea(q, ancho):
        s, puestos_ = curva(q[::4] + [q[-1]], 2), 0
        def pide(k, lado):
            a, b = s[k - 1], s[k + 1]
            l, sep = math.dist(a, b) or 1.0, ancho / 2 + 1.25
            m = (s[k][0] - (b[1] - a[1]) / l * lado * sep, s[k][1] + (b[0] - a[0]) / l * lado * sep)
            sube = pisa(s[k][0] + (m[0] - s[k][0]) * 2.4, s[k][1] + (m[1] - s[k][1]) * 2.4) - pisa(*s[k])
            clase = 1 if sube < -1.5 else 2 if sube > 1.7 else 0
            vale = clase and en_mapa(*m, 4) and suelto(*m) > 6 and not en_via(*m, 0.35) and a_casa(*m) > 1.4 and libre(*m, 0.3)
            # Nunca a los dos lados a la vez: dos camiones tienen que poder cruzarse.
            vale = vale and all(math.dist(m, v) > 9 for v in otro)
            return m, clase if vale else 0
        otro = []
        for lado in (-1, 1):
            tramo, clase, nuevos = [], 0, []
            for k in range(3, len(s) - 3):
                m, c = pide(k, lado)
                if c == clase and c and len(tramo) * 2 < 44:
                    tramo.append(m)
                    continue
                if clase and len(tramo) >= 9: nuevos.append((clase, tramo))
                tramo, clase = ([m], c) if c and c != clase else ([], 0)
            if clase and len(tramo) >= 6: nuevos.append((clase, tramo))
            for clase, t in nuevos:
                o.append(f"tapia {num(0.7 if clase == 1 else 1.05)} {puntos(t[:-1:2] + t[-1:])}")
                for v in t: ocupa(*v, 0.9)
                puestos_ += 1
            otro = [v for _, t in nuevos for v in t]
        return puestos_
    muros = sum(bordea(q, ancho) for ancho, q in vias if len(q) > 8)
    # Corrales pegados a las casas de fuera, con su portillo.
    corrales = 0
    for c in casas:
        p = c["p"]
        if corrales >= 9 or c["estilo"] in ("silleria", "campanario"): continue
        for a, b in sorted(zip(p, p[1:] + p[:1]), key=lambda v: -math.dist(*v))[:3]:
            l = math.dist(a, b)
            if l < 6: continue
            ux, uy = (b[0] - a[0]) / l, (b[1] - a[1]) / l
            hondo = AZAR.uniform(6, 9)
            f = lambda e, d: (a[0] + ux * e + uy * d, a[1] + uy * e - ux * d)
            q = [f(e, d) for e in (0.4, l / 3, l * 2 / 3, l - 0.4) for d in (1.5, hondo / 2, hondo)]
            if any(not en_mapa(*v, 4) or en_via(*v, 1.3) or not libre(*v, 0.8) or a_casa(*v, c) < 1.4 for v in q) or max(pisa(*v) for v in q) - min(pisa(*v) for v in q) > 2.4: continue
            g, alto_ = l * AZAR.uniform(0.3, 0.7), AZAR.uniform(1.2, 1.6)
            o.append(f"tapia {num(alto_)} {puntos([f(0.25, 0), f(0.25, hondo), f(g - 1.2, hondo)])}")
            o.append(f"tapia {num(alto_)} {puntos([f(g + 1.2, hondo), f(l - 0.25, hondo), f(l - 0.25, 0)])}")
            for v in q: ocupa(*v, 1.6)
            corrales += 1
            break
    # Dos casetas de pastor hundidas y una fuente junto a la pista, para no cruzar el monte sin un resguardo.
    principal = max(vias, key=lambda v: len(v[1]))[1]
    for clase, x0 in (("caseta", -1800), ("caseta", -1330), ("fuente", -1100), ("caseta", -560), ("caseta", -300)):
        for _ in range(2500):
            x, y = x0 + AZAR.uniform(-90, 90), AZAR.uniform(420, 800)
            d = al_camino(x, y)
            if not (1.9 < d < 5 if clase == "fuente" else 5 < d < 13.5) or pende(x, y) > 0.4 or not sitio(x, y, 1.2 if clase == "fuente" else 4.0): continue
            if clase == "fuente": pega("fuente", x, y, 2.0, 2.0, 0, 1.6)
            else:
                g = AZAR.uniform(0, math.pi)
                e = [(x + math.cos(g) * a * 2.6 - math.sin(g) * b * 2.0, y + math.sin(g) * a * 2.6 + math.cos(g) * b * 2.0) for a, b in ((-0.3, 1), (-1, 1), (-1, -1), (1, -1), (1, 0.4))]
                o.extend(f"ruina {num(AZAR.uniform(0.9, 2.3))} 0.5 {puntos(v)}" for v in zip(e, e[1:]))
                ocupa(x, y, 4.4)
            break
    # ---- rocas: junto a los sectores del monte y a los lados de las pistas ----
    rocas = 0
    def roca(x, y):
        w = AZAR.uniform(1.2, 2.8)
        if not sitio(x, y, w * 0.75, 1.5) or pende(x, y) > 0.75: return 0
        pega("roca", x, y, w, w * AZAR.uniform(0.6, 0.9), AZAR.randrange(180), w * 0.75 + 0.9)
        return 1
    for _, sx, sy, _ in SECTORES[1:5]:
        r = 0
        for _ in range(600):
            g, d = AZAR.uniform(0, 2 * math.pi), AZAR.uniform(8, 60)
            if r < 14: r += roca(sx + math.cos(g) * d, sy + math.sin(g) * d)
        rocas += r
    for ancho, q in vias:
        s = curva(q[::3] + [q[-1]], 11)
        for a, b in zip(s, s[1:]):
            if AZAR.random() > 0.7: continue
            l, d, lado = math.dist(a, b) or 1.0, AZAR.uniform(4, 22), AZAR.choice((-1, 1))
            x, y = a[0] - (b[1] - a[1]) / l * d * lado, a[1] + (b[0] - a[0]) / l * d * lado
            if math.dist((x, y), (-2910, 520)) > 90: rocas += roca(x, y)
    for clase, w, f, veces in (("almiar", 3.2, 3.2, 5), ("lena", 2.2, 0.9, 4), ("carro", 3.0, 1.5, 3), ("pozo", 1.6, 1.6, 1), ("gavilla", 1.2, 1.2, 10)):
        for _ in range(600):
            if veces == 0: break
            x, y = AZAR.uniform(-3000, -2780), AZAR.uniform(440, 690)
            if pende(x, y) < 0.3 and sitio(x, y, w * 0.75, 1.0):
                veces -= 1
                pega(clase, x, y, w, f, AZAR.randrange(180), w * 0.75 + 0.9)

    # ---- árboles: los que ya se veían, setos de linde, ribazos de las pistas y monte donde la foto aérea da bosque ----
    copas = {}
    def planta(x, y, r, hueco):
        a, b = int(x // 8), int(y // 8)
        if any(math.dist((x, y), q) < hueco for i in (-1, 0, 1) for j in (-1, 0, 1) for q in copas.get((a + i, b + j), ())) or not sitio(x, y, 0.8, 2.0): return
        copas.setdefault((a, b), []).append((x, y))
        o.append(f"arbol {num(x + OESTE)} {num(y)} {num(r)}")
    for l in (AREN / "afueras.txt").read_text(encoding="utf-8").splitlines():
        p = l.split()
        if p and p[0] == "arbol": planta(float(p[1]), float(p[2]), float(p[3]), 3.4)
    for x, y in setos: planta(x, y, AZAR.uniform(1.3, 2.2) if AZAR.random() < 0.22 else AZAR.uniform(0.45, 0.8), 2.4)
    for ancho, q in vias:
        for x0, y0 in curva(q[::3] + [q[-1]], 5):
            if AZAR.random() < 0.4:
                g, d = AZAR.uniform(0, 6.28), ancho / 2 + AZAR.uniform(1.6, 6)
                planta(x0 + math.cos(g) * d, y0 + math.sin(g) * d, AZAR.uniform(1.5, 2.4) if AZAR.random() < 0.4 else AZAR.uniform(0.45, 0.78), 2.6)
    for c in casas:
        for _ in range(16):
            g, d = AZAR.uniform(0, 6.28), AZAR.uniform(6, 34)
            planta(c["p"][0][0] + math.cos(g) * d, c["p"][0][1] + math.sin(g) * d, AZAR.uniform(1.4, 2.4) if AZAR.random() < 0.5 else AZAR.uniform(0.45, 0.78), 3.4)
    for _ in range(100000):
        x, y = AZAR.uniform(4 - OESTE, -4), AZAR.uniform(4, ALTO - 4)
        c = cubierta(x, y)
        if AZAR.random() < (0.6 if c == 3 else 0.07 if c == 0 else 0.03 if c == 1 else 0.006): planta(x, y, AZAR.uniform(0.9, 1.5) if AZAR.random() < 0.4 else AZAR.uniform(1.4, 2.7), 3.5 if c == 3 else 4.0)

    sal = ["# Generado por tools/aren_berganuy.py: no editar a mano. Tres kilómetros a poniente del mapa del pueblo, hasta Berganuy; y el relieve y las calles del pueblo, tal cual.",
           "# Relieve: MDT25, CC BY 4.0 ign.es. Casas y pistas: © colaboradores de OpenStreetMap, ODbL. Pueblo: Dirección General del Catastro. Alturas, campos, muros, rocas y muebles, inventados."]
    for f in suelo: sal.append("cotas " + " ".join(str(max(0, round(v * 10))) for v in f))
    for f in firme:
        corte = [0] + [i for i in range(1, GRANDE) if f[i] != f[i - 1]] + [GRANDE]
        sal.append("firme " + " ".join(f"{b - a} {f[a]}" for a, b in zip(corte, corte[1:])))
    (DESTINO / "aren_oeste.inc").write_text("\n".join(sal + o) + "\n", encoding="utf-8", newline="\n")
    lugar = lambda x, y, n: f"landmark {x + OESTE} {y} {n}"
    esc = ["# Generado por tools/aren_berganuy.py: no editar a mano.", "version 1", "name Arén y Berganuy 32 contra 32", "clase jugable", "map Arén y Berganuy",
           f"about El Arén de hoy y los tres kilómetros de monte y campos que lo separan de Berganuy, un pueblo sin vecinos: {GRANDE} x {ALTO} m.",
           "about Relieve del IGN, pistas y plantas verdaderas. Alturas, fachadas, cuál es la iglesia, puertas, interiores, campos, muros y la batalla, inventados;",
           "about no representa un combate documentado. Los nombres Eras, Collado, Loma y Carrasca son del juego.",
           "feature Berganuy con sus casas en su sitio, y se entra en %d, con la iglesia" % len(abre), "feature La pista de verdad, con sus curvas, de un pueblo al otro: hay camión, coches, motos y bicicletas",
           "feature El pueblo entero de Arén, igual que en su mapa", "feature F6 Berganuy · F7 Loma · F8 Plaza de la Iglesia",
           f"size {GRANDE} {ALTO}", "side 0 Republicanos", "side 1 Nacionales", f"base 40 {OESTE + 590} 380 480 380 480",
           "include aren_oeste.inc", f"desplaza 0 {OESTE}", "include aren_real_casco.inc", "include aren_real_nuevo.inc", "include aren_bajo.inc", "desplaza 0", "include aren_berganuy_vehiculos.inc"]
    esc += [f"sector {n} {x + OESTE} {y} {r}" for n, x, y, r in SECTORES]
    esc += [lugar(*v) for v in ((-2912, 530, "Berganuy"), (-2892, 480, "Iglesia de Berganuy"), (-2897, 640, "Barrio de abajo"), (309, 277, "Plaza de la Iglesia"), (205, 203, "Plaza Mayor"), (281, 262, "Iglesia de San Martín"), (285, 60, "Castillo"), (417, 112, "San Martín (ruinas)"), (370, 396, "Colegio"), (1073, 872, "Carretera nacional N-230"))]
    esc += [f"camera Berganuy {OESTE - 2836} 560 14 310 12", f"camera Loma {OESTE - 1490} 715 12 285 8", f"camera Plaza {OESTE + 323} 282 1.7 250 -8", f"camera General {OESTE - 2650} 800 110 310 22"]
    esc += ["squadsize 8", "squad officer support rifle rifle rifle rifle medic assault", "squadvariant officer support rifle rifle rifle rifle engineer rifle",
            "squadvariant officer support rifle rifle rifle rifle medic assault", "squadvariant officer support rifle rifle rifle rifle sniper rifle",
            "fieldkits", "relevos", "pesadas", "mode conquest", "minutes 35", "force 0 32 200", "force 1 32 200"]
    (DESTINO / "aren_berganuy.scenario").write_text("\n".join(esc) + "\n", encoding="utf-8", newline="\n")
    print(len(casas), "casas,", len(abre), "abiertas,", campos, "campos,", muros, "muros de camino,", corrales, "corrales,", rocas, "rocas,", sum(map(len, copas.values())), "árboles")


if __name__ == "__main__": main()
