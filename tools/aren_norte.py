"""Alarga Arén hacia el norte hasta Sobrecastell y lo hace jugable: escribe aren_norte.inc y aren_sobrecastell.scenario.

    python tools/aren_norte.py osm.json [mdt25.asc]

El pueblo no se toca: sus mismos archivos se cargan corridos NORTE metros al sur con la orden 'desplaza'.
Relieve: MDT25, CC BY 4.0 ign.es (el de Resources/Aren/valle.txt, a 20 m), suavizado a 2 m. Plantas de las casas y trazado de
caminos: © colaboradores de OpenStreetMap, ODbL. Inventado: alturas, fachadas, qué casas se abren, muebles, tapias, rocas,
corrales, dónde está cada árbol, el firme de cada camino y la batalla. Los nombres de los sectores del monte son del juego.
Con el mdt25 de argumento alarga además valle.txt por el norte, que solo es horizonte.
"""
import json
import math
import random
import sys
from pathlib import Path

RAIZ = Path(__file__).resolve().parent.parent / "game/Assets"
AREN, DESTINO = RAIZ / "Resources/Aren", RAIZ / "StreamingAssets/Scenarios"
ANCHO, NORTE, ALTO, PASO = 1130, 1000, 890, 2
MLAT, LAT, LON = 111085.0, 42.2611, 0.717312
AJUSTE = (0.08, -0.41)     # encaje fino con las casas que ya puso aren_horizonte.py
LLANO = 2.9                # alrededor de una casa, a qué distancia sigue llano
AZAR = random.Random(1936)
# Sectores del mapa grande, en coordenadas del mapa del pueblo. De Sobrecastell al colegio hay un paso por sector.
SECTORES = [("Sobrecastell", 204, -752, 14), ("Eras", 206, -548, 14), ("Barranco", 287, -418, 15), ("Camino", 352, -196, 14), ("Castillo", 291, 53, 13), ("Iglesia", 309, 281, 13), ("Colegio", 346, 409, 14)]


def aqui(la, lo): return ((lo - LON) * MLAT * math.cos(math.radians(LAT)) * 1.0034 + AJUSTE[0], (LAT - la) * MLAT + AJUSTE[1])
def liso(t): t = max(0.0, min(1.0, t)); return t * t * (3 - 2 * t)


def dentro(p, x, y):
    s = False
    for (ax, ay), (bx, by) in zip(p, p[1:] + p[:1]):
        if (ay > y) != (by > y) and x < (bx - ax) * (y - ay) / (by - ay) + ax: s = not s
    return s


def a_segmento(x, y, a, b):
    ex, ey = b[0] - a[0], b[1] - a[1]
    t = max(0.0, min(1.0, ((x - a[0]) * ex + (y - a[1]) * ey) / max(1e-9, ex * ex + ey * ey)))
    return math.hypot(x - a[0] - ex * t, y - a[1] - ey * t), t


def al_borde(p, x, y): return min(a_segmento(x, y, a, b)[0] for a, b in zip(p, p[1:] + p[:1]))
def distancia(p, x, y): return 0.0 if dentro(p, x, y) else al_borde(p, x, y)
def num(v): return f"{v:.2f}".rstrip("0").rstrip(".")
def area(p): return sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(p, p[1:] + p[:1])) / 2


def recorta(p, n, d):
    """Lo que queda del polígono donde n·v >= d."""
    r = []
    for a, b in zip(p, p[1:] + p[:1]):
        s, t = n[0] * a[0] + n[1] * a[1] - d, n[0] * b[0] + n[1] * b[1] - d
        if s >= 0: r.append(a)
        if (s > 0 > t) or (s < 0 < t):
            k = s / (s - t)
            r.append((a[0] + (b[0] - a[0]) * k, a[1] + (b[1] - a[1]) * k))
    limpio = []
    for v in r:
        if not limpio or math.dist(v, limpio[-1]) > 0.05: limpio.append(v)
    while len(limpio) > 2 and math.dist(limpio[0], limpio[-1]) <= 0.05: limpio.pop()
    # Sin los vértices que quedan en mitad de una recta.
    return [v for k, v in enumerate(limpio) if a_segmento(*v, limpio[k - 1], limpio[(k + 1) % len(limpio)])[0] > 0.04]


def sobre_eje(p, u): c = [v[0] * u[0] + v[1] * u[1] for v in p]; return min(c), max(c)


def reparte(c, azar):
    """El mapa abierto dibuja una hilera entera como una sola casa: se parte en casas de 6 a 11 m, cada una con lo suyo."""
    p = c["p"] if area(c["p"]) > 0 else c["p"][::-1]
    mejor = None
    for a, b in zip(p, p[1:] + p[:1]):
        l = math.dist(a, b)
        if l < 2: continue
        u = ((b[0] - a[0]) / l, (b[1] - a[1]) / l)
        (s0, s1), (t0, t1) = sobre_eje(p, u), sobre_eje(p, (-u[1], u[0]))
        if mejor is None or (s1 - s0) * (t1 - t0) < mejor[0] - 0.01: mejor = ((s1 - s0) * (t1 - t0), u if s1 - s0 >= t1 - t0 else (-u[1], u[0]))
    u = mejor[1]
    n = (-u[1], u[0])
    s0, s1 = sobre_eje(p, u)
    t0, t1 = sobre_eje(p, n)
    if s1 - s0 < 13: return [c]
    veces = max(2, round((s1 - s0) / azar.uniform(7.6, 9.0)))
    cortes = [s0 + (s1 - s0) * k / veces + (azar.uniform(-0.9, 0.9) if 0 < k < veces else 0) for k in range(veces + 1)]
    r, antes = [], None
    for k, (a, b) in enumerate(zip(cortes, cortes[1:])):
        q = recorta(recorta(p, u, a), (-u[0], -u[1]), -b)
        if len(q) < 3 or area(q) < 14: continue
        # Fachadas que no van todas a la misma línea, por el lado que no toca a otra casa.
        f0, f1 = sobre_eje(q, n)
        if f1 - f0 > 8.5 and azar.random() < 0.6:
            m, quita = azar.choice(((n, f0), ((-n[0], -n[1]), -f1))), azar.uniform(0.35, 1.3)
            nuevo = recorta(q, m[0], m[1] + quita)
            if len(nuevo) >= 4 and area(nuevo) > area(q) * 0.75: q = nuevo
        estilo = azar.choice([e for e in ("mamposteria", "mamposteria", "revoco", "ocre", "blanco", "revoco") if e != antes])
        antes = estilo
        r.append({"estilo": estilo, "alto": round(azar.choice((4.6, 5.6, 6.3, 6.9, 7.6, 8.3)) + azar.uniform(-0.25, 0.25), 1), "p": q})
    return r if sum(area(v["p"]) for v in r) > area(p) * 0.8 else [c]


def puntos(p): return " ".join(num(q) for v in p for q in (v[0], v[1] + NORTE))


def lee_rejilla():
    t = (AREN / "valle.txt").read_text().split()
    x0, y0, p, w, h = map(int, t[:5])
    v = [int(q) / 10 for q in t[5:]]

    def g(i, j): return v[min(h - 1, max(0, j)) * w + min(w - 1, max(0, i))]

    def cubica(a, b, c, d, t): return b + 0.5 * t * (c - a + t * (2 * a - 5 * b + 4 * c - d + t * (3 * (b - c) + d - a)))

    def cota(x, y):
        u, k = (x - x0) / p, (y - y0) / p
        i, j = math.floor(u), math.floor(k)
        return cubica(*[cubica(*[g(i + a, j + b) for a in (-1, 0, 1, 2)], u - i) for b in (-1, 0, 1, 2)], k - j)
    return cota


def lee_cubierta():
    l = (AREN / "cubierta_lejos.txt").read_text().split("\n")
    x0, y0, p, w, h = map(int, l[0].split())
    return lambda x, y: int(l[1 + min(h - 1, max(0, int((y - y0) // p)))][min(w - 1, max(0, int((x - x0) // p)))])


def alarga_valle(asc):
    """Cincuenta filas más al norte, del mismo MDT25, para que el horizonte no se corte detrás de Sobrecastell."""
    lineas = Path(asc).read_text(encoding="latin-1").splitlines()
    i = next(k for k, l in enumerate(lineas) if l.startswith("ncols"))
    cab = {l.split()[0]: float(l.split()[1]) for l in lineas[i:i + 6]}
    nc, nr = int(cab["ncols"]), int(cab["nrows"])
    v = [[float(q) for q in l.split()] for l in lineas[i + 6:] if len(l.split()) == nc and not l.startswith("NODATA")]
    texto = (AREN / "valle.txt").read_text().split("\n")
    x0, y0, p, w, h = map(int, texto[0].split())
    mlon = MLAT * math.cos(math.radians(LAT)) * 1.0034

    def alto(x, y):
        c = (LON + x / mlon - cab["xllcorner"]) / cab["dx"] - 0.5
        r = nr - 0.5 - (LAT - y / MLAT - cab["yllcorner"]) / cab["dy"]
        if r < 0: return None
        c, r = min(max(c, 0), nc - 1.001), min(r, nr - 1.001)
        a, b = int(c), int(r)
        return (v[b][a] * (1 - c + a) + v[b][a + 1] * (c - a)) * (1 - r + b) + (v[b + 1][a] * (1 - c + a) + v[b + 1][a + 1] * (c - a)) * (r - b)
    primera = [int(q) / 10 for q in texto[1].split()]
    dif = [a - alto(x0 + k * p, y0) for k, a in enumerate(primera)]
    cero, filas = sum(dif) / len(dif), []
    for n in range(1, 60):
        y = y0 - n * p
        if y < -2400 or alto(x0, y) is None: break
        k = max(0.0, 1 - n / 10)
        filas.insert(0, " ".join(str(round(10 * (alto(x0 + i * p, y) + cero + (dif[i] - cero) * k))) for i in range(w)))
    if filas: (AREN / "valle.txt").write_text(f"{x0} {y0 - len(filas) * p} {p} {w} {h + len(filas)}\n" + "\n".join(texto[1:1 + 0] + filas + [l for l in texto[1:] if l.strip()]) + "\n", newline="\n")
    print(len(filas), "filas nuevas de horizonte")


def main():
    cota, cubierta = lee_rejilla(), lee_cubierta()
    osm = json.loads(Path(sys.argv[1]).read_text(encoding="utf-8"))["elements"]
    if len(sys.argv) > 2 and int((AREN / "valle.txt").read_text().split()[1]) > -1500: alarga_valle(sys.argv[2])
    vias = []
    for e in osm:
        t = e.get("tags", {})
        if "highway" not in t: continue
        q = [aqui(g["lat"], g["lon"]) for g in e["geometry"]]
        if not any(-40 < x < ANCHO + 40 and -NORTE - 40 < y < 0 for x, y in q): continue
        clase = t["highway"]
        # La senda del barranco sube por donde el castillo ya no deja pasar: solo se usa su parte del norte.
        if clase == "path": q = [v for v in q if v[1] < -240]
        if len(q) >= 2: vias.append((5.0 if clase == "tertiary" else 3.6 if clase == "service" else 1.8 if clase == "path" else 3.0, 3 if clase in ("tertiary", "service") else 2, q))
    casas = []
    for l in (AREN / "afueras.txt").read_text(encoding="utf-8").splitlines():
        p = l.split()
        if p and p[0] == "casa":
            q = [(float(p[i]), float(p[i + 1])) for i in range(3, len(p), 2)]
            if all(2 < x < ANCHO - 2 and -NORTE + 2 < y < -2 for x, y in q): casas.append({"estilo": p[1], "alto": float(p[2]), "p": q})
    azar = random.Random(752)
    casas = [v for c in casas for v in reparte(c, azar)]
    # Calles de Sobrecastell: el mapa abierto solo trae la carretera. Van por los huecos que dejan las casas de verdad.
    PLAZA = [(196, -768), (206, -772), (217, -766), (221, -757), (212, -742), (200, -734), (190, -737), (188, -750)]
    CALLES = [[(170, -736), (184, -735), (196, -744)], [(204, -752), (222, -754), (238, -748), (251, -736), (250, -712), (240, -690), (226, -682), (212, -686), (196, -684)],
              [(214, -762), (221, -778), (217, -801)], [(200, -764), (199, -782), (204, -794), (217, -801)], [(196, -744), (189, -733), (196, -712), (205, -690)], [(158, -742), (170, -736)]]
    for q in CALLES: vias.append((3.4, 1, q))

    # ---- relieve a 2 m: el del MDT, con el camino asentado, cada casa en su rellano y la junta con el pueblo ----
    nx, ny = ANCHO // PASO + 1, NORTE // PASO
    borde = None
    for l in (DESTINO / "aren_real_relieve.inc").read_text(encoding="utf-8").splitlines():
        if l.startswith("cotas"): borde = [int(q) / 10 for q in l.split()[1:]]; break
    def mata(x, y): return 0.35 * math.sin(x * 0.11 + 2 * math.sin(y * 0.05)) * math.sin(y * 0.09 + 1.3 * math.sin(x * 0.07)) + 0.12 * math.sin(x * 0.43 + y * 0.31)
    suelo = []
    for j in range(ny):
        y = -NORTE + j * PASO
        k = liso(1 + y / 70)
        suelo.append([cota(i * PASO, y) + mata(i * PASO, y) * (1 - k) + ((borde[i] - cota(i * PASO, 0)) * k if k > 0 else 0) for i in range(nx)])
    def pisa(x, y):
        u, v = min(max(x / PASO, 0), nx - 1.001), min(max((y + NORTE) / PASO, 0), ny - 1.001)
        a, b = int(u), int(v)
        return (suelo[b][a] * (1 - u + a) + suelo[b][a + 1] * (u - a)) * (1 - v + b) + (suelo[b + 1][a] * (1 - u + a) + suelo[b + 1][a + 1] * (u - a)) * (v - b)
    def asienta(ancho, q, vueltas, respeta):
        # Perfil a lo largo, suavizado, y plataforma llana de lado a lado.
        s = []
        for a, b in zip(q, q[1:]):
            n = max(1, int(math.dist(a, b) / 2))
            s += [(a[0] + (b[0] - a[0]) * k / n, a[1] + (b[1] - a[1]) * k / n) for k in range(n)]
        s = [v for v in s + [q[-1]] if 0 <= v[0] <= ANCHO and -NORTE <= v[1] < -1]
        if len(s) < 2: return
        z = [pisa(*v) for v in s]
        for _ in range(vueltas): z = [z[0]] + [(z[k - 1] + 2 * z[k] + z[k + 1]) / 4 for k in range(1, len(z) - 1)] + [z[-1]]
        cerca = {}
        for (x, y), h in zip(s, z):
            for j in range(max(0, int((y + NORTE - 9) / PASO)), min(ny, int((y + NORTE + 9) / PASO) + 2)):
                for i in range(max(0, int((x - 9) / PASO)), min(nx, int((x + 9) / PASO) + 2)):
                    d = math.hypot(i * PASO - x, j * PASO - NORTE - y)
                    if d < cerca.get((i, j), (9, 0))[0]: cerca[i, j] = (d, h)
        for (i, j), (d, h) in cerca.items():
            k = (1 - liso((d - ancho / 2 - 1) / 5)) * (1 - liso(1 + (j * PASO - NORTE) / 20))
            if respeta:
                x, y = i * PASO, j * PASO - NORTE
                k *= liso((min((distancia(c["p"], x, y) for c in casas if abs(c["p"][0][0] - x) < 30 and abs(c["p"][0][1] - y) < 30), default=9) - 0.2) / 3.6) * liso(distancia(PLAZA, x, y) / 5)
            suelo[j][i] += (h - suelo[j][i]) * k
    for ancho, _, q in vias: asienta(ancho, q, 12, False)
    en_via = lambda x, y, m=0.0: any(a_segmento(x, y, a, b)[0] < ancho / 2 + m for ancho, _, q in vias for a, b in zip(q, q[1:]) if min(a[0], b[0]) - 9 < x < max(a[0], b[0]) + 9 and min(a[1], b[1]) - 9 < y < max(a[1], b[1]) + 9)

    # ---- qué casas se abren: la puerta, en el lado más largo que da a un camino o a un claro ----
    for n, c in enumerate(casas):
        p = c["p"]
        c["z"] = sum(pisa(*v) for v in p) / len(p)
        mejor = None
        for k in range(len(p)):
            a, b = p[k], p[(k + 1) % len(p)]
            l = math.dist(a, b)
            if l < 4: continue
            ux, uy = (b[0] - a[0]) / l, (b[1] - a[1]) / l
            m = (a[0] + ux * l / 2, a[1] + uy * l / 2)
            en = lambda f, e=0.0, m=m, ux=ux, uy=uy: (m[0] + ux * e - uy * f, m[1] + uy * e + ux * f)
            if not all(dentro(p, *en(f, e)) for f in (0.6, 1.6, 2.6) for e in (-0.8, 0, 0.8)): continue
            if any(distancia(o["p"], *en(-f)) < 1.6 for o in casas if o is not c for f in (1, 2.5, 4)): continue
            via = min(a_segmento(*en(-1), s, t)[0] for _, _, q in vias for s, t in zip(q, q[1:]))
            nota = via - l * 0.3
            if mejor is None or nota < mejor[0]: mejor = (nota, k, l / 2, en)
        c["puerta"] = mejor
    hueca = sorted((c for c in casas if c["puerta"]), key=lambda c: c["puerta"][0])[:9]
    # Las casas pegadas comparten rellano; entre las demás, cada punto es de la más cercana.
    aparte = lambda a, b: min(min(distancia(b["p"], *v) for v in a["p"]), min(distancia(a["p"], *v) for v in b["p"]))
    grupo = list(range(len(casas)))
    for a in range(len(casas)):
        for b in range(a):
            if aparte(casas[a], casas[b]) < 2 * LLANO + 1:
                x, y = grupo[a], grupo[b]
                grupo = [y if g == x else g for g in grupo]
    # Cada casa se asienta casi donde caía la ladera; entre vecinas, un escalón pequeño si se tocan y más cuanto más aparte estén.
    vecinas = []
    for a in range(len(casas)):
        for b in range(a):
            if grupo[a] == grupo[b]:
                h = aparte(casas[a], casas[b])
                if h < 12: vecinas.append((casas[a], casas[b], 0.4 + 0.22 * h))
    for _ in range(400):
        for a, b, salto in vecinas:
            d = a["z"] - b["z"]
            if abs(d) > salto:
                m = (abs(d) - salto) / 2 * (1 if d > 0 else -1)
                a["z"] -= m
                b["z"] += m
    for j in range(ny):
        y = -NORTE + j * PASO
        cerca_ = [c for c in casas if min(v[1] for v in c["p"]) - 9 < y < max(v[1] for v in c["p"]) + 9]
        for i in range(nx) if cerca_ else ():
            x = i * PASO
            de = [(distancia(c["p"], x, y), c["z"]) for c in cerca_ if min(v[0] for v in c["p"]) - 9 < x < max(v[0] for v in c["p"]) + 9]
            if not de: continue
            d = min(de)[0]
            z = sum(h / (0.05 + e) ** 2 for e, h in de) / sum(1 / (0.05 + e) ** 2 for e, h in de)
            if d < 8: suelo[j][i] += (z - suelo[j][i]) * (1 - liso((d - LLANO) / 5))

    # La plaza, casi llana: un desnivel del 5 % como mucho, y la ladera se salva en el borde con un muro.
    dentro_ = [(x, y, pisa(x, y)) for x in range(186, 224, 2) for y in range(-774, -732, 2) if dentro(PLAZA, x, y)]
    mx, my, mz = (sum(v[k] for v in dentro_) / len(dentro_) for k in range(3))
    sxx, sxy, syy, sxz, syz = (sum(f(x - mx, y - my, h - mz) for x, y, h in dentro_) for f in (lambda a, b, c: a * a, lambda a, b, c: a * b, lambda a, b, c: b * b, lambda a, b, c: a * c, lambda a, b, c: b * c))
    det = sxx * syy - sxy * sxy
    gx, gy = (sxz * syy - syz * sxy) / det, (syz * sxx - sxz * sxy) / det
    frena = min(1.0, 0.05 / max(1e-6, math.hypot(gx, gy)))
    llana = lambda x, y: mz + (gx * (x - mx) + gy * (y - my)) * frena
    natural = pisa
    for j in range(100, 150):
        y = -NORTE + j * PASO
        for i in range(85, 120):
            x = i * PASO
            d = distancia(PLAZA, x, y)
            casa = min(distancia(c["p"], x, y) for c in casas)
            if d < 8: suelo[j][i] += (llana(x, y) - suelo[j][i]) * (1 - liso((d - 0.5) / 7)) * liso((casa - 0.8) / 2.6)
    # Los rellanos de las casas dejaban las calles a tumbos: se rehace su perfil, mucho más suave, sin tocar el pie de las paredes.
    for ancho, _, q in vias:
        if any(130 < x < 300 and -870 < y < -600 for x, y in q): asienta(ancho, q, 90, True)
    # ---- firme cada metro ----
    firme = [[0] * ANCHO for _ in range(NORTE)]
    for j in range(150, 345):
        for i in range(150, 285):
            x, y = i + 0.5, j - NORTE + 0.5
            if dentro(PLAZA, x, y): firme[j][i] = 1; continue
            # Al pie de las casas y en los callejones, empedrado viejo; se deshace a manchas hacia el campo.
            c = sorted(distancia(c["p"], x, y) for c in casas if min(v[0] for v in c["p"]) - 6 < x < max(v[0] for v in c["p"]) + 6 and min(v[1] for v in c["p"]) - 6 < y < max(v[1] for v in c["p"]) + 6)
            if c and (c[0] < 1.6 + 0.9 * math.sin(x * 0.7) * math.sin(y * 0.6) or len(c) > 1 and c[1] < 4.2): firme[j][i] = 1
            elif c and c[0] < 2.2 + 1.2 * math.sin(x * 0.31 + y * 0.23): firme[j][i] = 2
    for ancho, clase, q in sorted(vias, key=lambda v: v[1]):
        for a, b in zip(q, q[1:]):
            for j in range(max(0, int(min(a[1], b[1]) + NORTE - 4)), min(NORTE, int(max(a[1], b[1]) + NORTE + 5))):
                for i in range(max(0, int(min(a[0], b[0]) - 4)), min(ANCHO, int(max(a[0], b[0]) + 5))):
                    if a_segmento(i + 0.5, j - NORTE + 0.5, a, b)[0] < ancho / 2: firme[j][i] = 1 if clase == 2 and 150 < j < 345 and 150 < i < 285 else clase
    for c in hueca:
        # De la puerta a la calle, tierra pisada.
        for f in range(0, 6):
            x, y = c["puerta"][3](-f)
            for i in (-1, 0, 1):
                a, b = int(x + i), int(y + NORTE)
                if 0 <= a < ANCHO and 0 <= b < NORTE and firme[b][a] == 0 and not any(dentro(o["p"], a + 0.5, b - NORTE + 0.5) for o in casas): firme[b][a] = 2

    o, ocupado = [], []
    def libre(x, y, r): return all(math.dist((x, y), q[:2]) > r + q[2] for q in ocupado)
    def pende(x, y): return math.hypot(pisa(x + 2, y) - pisa(x - 2, y), pisa(x, y + 2) - pisa(x, y - 2)) / 4
    def sitio(x, y, r, casa=2.5): return 4 < x < ANCHO - 4 and -NORTE + 4 < y < -4 and not en_via(x, y, r + 0.8) and all(distancia(c["p"], x, y) > r + casa for c in casas) and libre(x, y, r)
    for x, y, r in [(s[1], s[2], 5) for s in SECTORES if s[2] < 0] + [(*c["puerta"][3](-f), 2.2) for c in hueca for f in (1, 4)]: ocupado.append((x, y, r))
    for c in casas:
        if c in hueca:
            _, lado, s, en = c["puerta"]
            o.append(f"casa {c['estilo']} {num(c['alto'])} {lado}@{num(s)} {puntos(c['p'])}")
            p, puestos = c["p"], [(*en(f), 0.9) for f in (0.5, 1.5, 2.5)]
            for clase, w, f in (("hogar", 1.4, 0.6), ("mesa", 1.5, 0.8), ("cama", 1.9, 1.1), ("arcon", 1.2, 0.55), ("tonel", 0.7, 0.7), ("sacos", 1.2, 0.8)):
                for a, b in sorted(((p[k], p[(k + 1) % len(p)]) for k in range(len(p)) if k != lado), key=lambda t: AZAR.random()):
                    l = math.dist(a, b)
                    if l < w + 1.4: continue
                    ux, uy, e, h = (b[0] - a[0]) / l, (b[1] - a[1]) / l, l * AZAR.choice((0.3, 0.5, 0.7)), 0.45 + f / 2
                    x, y = a[0] + ux * e - uy * h, a[1] + uy * e + ux * h
                    r = math.hypot(w, f) / 2
                    if dentro(p, x, y) and all(dentro(p, x + ux * i * w / 2 - uy * k * f / 2, y + uy * i * w / 2 + ux * k * f / 2) for i in (-1, 1) for k in (-1, 1)) and all(math.dist((x, y), q[:2]) > r + q[2] + 0.4 for q in puestos):
                        puestos.append((x, y, r))
                        o.append(f"mueble {clase} {num(x)} {num(y + NORTE)} {w} {f} {num(math.degrees(math.atan2(uy, ux)))}")
                        break
        else: o.append(f"solar {c['estilo']} {num(c['alto'])} {puntos(c['p'])}")

    # ---- Sobrecastell por fuera: huertos con su tapia, farolas, macetas, bancos y leña ----
    def cabe(x, y, r): return all(distancia(c["p"], x, y) > r for c in casas) and libre(x, y, r) and not en_via(x, y, r)
    def pega(clase, x, y, w, f, giro, r=None):
        o.append(f"mueble {clase} {num(x)} {num(y + NORTE)} {w} {f} {num(giro)}")
        ocupado.append((x, y, r or max(w, f) / 2))
    pega("fuente", 197.5, -741.5, 2.2, 2.2, 20)
    for x, y, g in ((191.5, -751, 90), (209, -768.5, 10)):
        if cabe(x, y, 0.5): pega("banco", x, y, 1.7, 0.45, g)
    ocupado.append((204, -752, 19))
    for a, b in zip(PLAZA, PLAZA[1:] + PLAZA[:1]):
        l = math.dist(a, b)
        ux, uy = (b[0] - a[0]) / l, (b[1] - a[1]) / l
        m = ((a[0] + b[0]) / 2, (a[1] + b[1]) / 2)
        s = -1 if dentro(PLAZA, m[0] + uy, m[1] - ux) else 1
        p = [(a[0] + ux * l * t + uy * s * 0.6, a[1] + uy * l * t - ux * s * 0.6) for t in (0.08, 0.5, 0.92)]
        sube = pisa(m[0] + uy * s * 6, m[1] - ux * s * 6) - llana(*m)
        if abs(sube) > 0.7 and not any(en_via(*v, 0.8) or min(distancia(c["p"], *v) for c in casas) < 1.6 for v in p): o.append(f"tapia 0.9 {puntos(p)}")
    puestas, farolas = 0, []
    for c in casas:
        p = c["p"]
        if not -850 < p[0][1] < -640: continue
        for a, b in zip(p, p[1:] + p[:1]):
            l = math.dist(a, b)
            if l < 4.5: continue
            ux, uy = (b[0] - a[0]) / l, (b[1] - a[1]) / l
            giro = math.degrees(math.atan2(uy, ux))
            fuera = lambda e, f: (a[0] + ux * e + uy * f, a[1] + uy * e - ux * f)
            # Las casas van en el sentido en que dentro queda a la izquierda de cada lado.
            if not dentro(p, *fuera(l / 2, -0.4)) or any(dentro(k["p"], *fuera(l / 2, 0.8)) for k in casas): continue
            for clase, w, f, prob in (("maceta", 0.45, 0.45, 0.8), ("maceta", 0.4, 0.4, 0.5), ("lena", 1.8, 0.6, 0.12), ("banco", 1.5, 0.45, 0.16), ("tonel", 0.7, 0.7, 0.08)):
                if AZAR.random() > prob: continue
                x, y = fuera(l * AZAR.choice((0.12, 0.2, 0.8, 0.88)), f / 2 + 0.12)
                if cabe(x, y, 0.02) and libre(x, y, w / 2): pega(clase, x, y, w, f, giro, w / 2 + 0.2)
            x, y = fuera(l * 0.5, 0.05)
            if AZAR.random() < 0.5 and all(math.dist((x, y), q) > 13 for q in farolas):
                farolas.append((x, y))
                o.append(f"mueble farol {num(x)} {num(y + NORTE)} 0.5 0.3 {num(giro)}")
    huertos = 0
    for _ in range(4000):
        if huertos >= 9: break
        x, y, w, f = AZAR.uniform(140, 300), AZAR.uniform(-860, -610), AZAR.uniform(11, 18), AZAR.uniform(8, 12)
        gx, gy = pisa(x + 4, y) - pisa(x - 4, y), pisa(x, y + 4) - pisa(x, y - 4)
        l = math.hypot(gx, gy) or 1.0
        ux, uy = -gy / l, gx / l
        esq = [(x + ux * s * w / 2 - uy * t * f / 2, y + uy * s * w / 2 + ux * t * f / 2) for s, t in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
        prueba = [(x + ux * s * w / 2 - uy * t * f / 2, y + uy * s * w / 2 + ux * t * f / 2) for s in (-1, -0.5, 0, 0.5, 1) for t in (-1, 0, 1)]
        if l / 8 > 0.28 or min(distancia(c["p"], x, y) for c in casas) > 45 or not all(sitio(*v, 1.4, 1.5) for v in prueba): continue
        huertos += 1
        o.append(f"mueble {AZAR.choice(('huerta', 'huerta', 'barbecho', 'vinedo'))} {num(x)} {num(y + NORTE)} {num(w - 1.6)} {num(f - 1.6)} {num(math.degrees(math.atan2(uy, ux)))}")
        # Tapia por tres lados y medio: queda el paso.
        k = AZAR.randrange(4)
        v = [esq[(k + q) % 4] for q in range(4)]
        medio = (v[3][0] + (v[0][0] - v[3][0]) * 0.55, v[3][1] + (v[0][1] - v[3][1]) * 0.55)
        o.append(f"tapia {num(AZAR.uniform(0.85, 1.1))} {puntos(v + [medio])}")
        ocupado.extend((*q, 3.4) for q in prueba)
    # ---- donde cubrirse: tapias de bancal que siguen la curva de nivel, corrales y rocas ----
    def bancal(x, y, largo, alto):
        gx, gy = pisa(x + 3, y) - pisa(x - 3, y), pisa(x, y + 3) - pisa(x, y - 3)
        l = math.hypot(gx, gy) or 1.0
        ux, uy = -gy / l, gx / l
        t = [(x + ux * k, y + uy * k) for k in (-largo / 2, 0, largo / 2)]
        q = [(x + ux * k, y + uy * k) for k in range(int(-largo / 2), int(largo / 2) + 1, 2)]
        if not all(sitio(*v, 0.9) for v in q): return False
        o.append(f"tapia {num(alto)} {puntos(t)}")
        ocupado.extend((*v, 1.6) for v in q)
        return True
    def roca(x, y):
        w = AZAR.uniform(1.2, 2.8)
        if not sitio(x, y, w * 0.75, 1.5) or pende(x, y) > 0.75: return False
        o.append(f"mueble roca {num(x)} {num(y + NORTE)} {num(w)} {num(w * AZAR.uniform(0.6, 0.9))} {AZAR.randrange(180)}")
        ocupado.append((x, y, w * 0.75 + 0.9))
        return True
    tapias = rocas = 0
    for _, sx, sy, _ in SECTORES:
        if sy > 0: continue
        t = r = 0
        for _ in range(900):
            g, d = AZAR.uniform(0, 2 * math.pi), AZAR.uniform(8, 60)
            x, y = sx + math.cos(g) * d, sy + math.sin(g) * d
            # Junto a las casas manda la tapia; los peñascos, en el monte.
            tope = 3 if sy < -700 else 12
            if t < 11 and bancal(x, y, AZAR.choice((6, 8, 10, 12)), AZAR.uniform(0.85, 1.25)): t += 1
            elif r < tope and (sy > -700 or d > 45) and roca(x, y): r += 1
        tapias, rocas = tapias + t, rocas + r
    for ancho, _, q in vias:
        for a, b in zip(q, q[1:]):
            for _ in range(int(math.dist(a, b) / 9 + AZAR.random())):
                k, lado = AZAR.random(), AZAR.choice((-1, 1))
                l, d = math.dist(a, b), AZAR.uniform(4, 22)
                x, y = a[0] + (b[0] - a[0]) * k - (b[1] - a[1]) / l * d * lado, a[1] + (b[1] - a[1]) * k + (b[0] - a[0]) / l * d * lado
                if AZAR.random() < 0.25: tapias += bancal(x, y, AZAR.choice((6, 8, 10)), AZAR.uniform(0.85, 1.2))
                elif math.dist((x, y), (205, -735)) > 110: rocas += roca(x, y)
    for clase, w, f, veces in (("almiar", 3.2, 3.2, 4), ("lena", 2.2, 0.9, 5), ("carro", 3.0, 1.5, 2), ("pozo", 1.6, 1.6, 1), ("gavilla", 1.2, 1.2, 8)):
        for _ in range(400):
            if veces == 0: break
            x, y = AZAR.uniform(100, 300), AZAR.uniform(-920, -540)
            if pende(x, y) < 0.3 and sitio(x, y, w * 0.75, 1.0):
                veces -= 1
                ocupado.append((x, y, w * 0.75 + 0.9))
                o.append(f"mueble {clase} {num(x)} {num(y + NORTE)} {w} {f} {AZAR.randrange(180)}")

    # ---- árboles: los que ya se veían y monte donde la ortofoto daba bosque o matorral ----
    copas = {}
    def planta(x, y, r, hueco):
        a, b = int(x // 8), int(y // 8)
        if any(math.dist((x, y), q) < hueco for i in (-1, 0, 1) for j in (-1, 0, 1) for q in copas.get((a + i, b + j), ())) or not sitio(x, y, 0.8, 2.0): return
        copas.setdefault((a, b), []).append((x, y))
        o.append(f"arbol {num(x)} {num(y + NORTE)} {num(r)}")
    for l in (AREN / "afueras.txt").read_text(encoding="utf-8").splitlines():
        p = l.split()
        if p and p[0] == "arbol" and 4 < float(p[1]) < ANCHO - 4 and -NORTE + 4 < float(p[2]) < -4: planta(float(p[1]), float(p[2]), float(p[3]), 3.4)
    for _ in range(42000):
        x, y = AZAR.uniform(4, ANCHO - 4), AZAR.uniform(-NORTE + 4, -4)
        c = cubierta(x, y)
        if AZAR.random() < (0.6 if c == 3 else 0.07 if c == 0 else 0.03 if c == 1 else 0.01): planta(x, y, AZAR.uniform(0.9, 1.5) if AZAR.random() < 0.4 else AZAR.uniform(1.4, 2.7), 3.3 if c == 3 else 4.0)

    cab = ["# Generado por tools/aren_norte.py: no editar a mano. Un kilómetro al norte del mapa del pueblo, hasta Sobrecastell.",
           "# Relieve: MDT25, CC BY 4.0 ign.es. Casas y caminos: © colaboradores de OpenStreetMap, ODbL. Alturas, tapias, rocas y muebles, inventados."]
    for f in suelo: cab.append("cotas " + " ".join(str(max(0, round(v * 10))) for v in f))
    for f in firme:
        corte = [0] + [i for i in range(1, ANCHO) if f[i] != f[i - 1]] + [ANCHO]
        cab.append("firme " + " ".join(f"{b - a} {f[a]}" for a, b in zip(corte, corte[1:])))
    (DESTINO / "aren_norte.inc").write_text("\n".join(cab + o) + "\n", encoding="utf-8", newline="\n")

    esc = ["# Generado por tools/aren_norte.py: no editar a mano.", "version 1", "name Arén y Sobrecastell 32 contra 32", "clase jugable", "map Arén y Sobrecastell",
           f"about El Arén de hoy y el kilómetro de monte que lo separa de Sobrecastell: {ANCHO} x {NORTE + ALTO} m, más del doble que el mapa del pueblo.",
           "about Relieve del IGN, calles y plantas verdaderas. Alturas y fachadas de Sobrecastell, puertas, interiores, tapias, rocas y la batalla, inventados;",
           "about no representa un combate documentado. Los nombres Eras, Barranco y Camino son del juego.",
           "feature Sobrecastell con sus casas en su sitio, y se entra en %d" % len(hueca), "feature Pista verdadera del castillo de Arén a Sobrecastell por el barranco",
           "feature El pueblo entero de Arén, igual que en su mapa", "feature F6 Sobrecastell · F7 Barranco · F8 Plaza de la Iglesia",
           f"size {ANCHO} {NORTE + ALTO}", "side 0 Republicanos", "side 1 Nacionales", f"base 40 590 {NORTE - 900} {NORTE - 800} {NORTE + 380} {NORTE + 480}",
           "include aren_norte.inc", f"desplaza {NORTE}", "include aren_real_relieve.inc", "include aren_real_casco.inc", "include aren_real_nuevo.inc", "include aren_bajo.inc", "desplaza 0"]
    esc += [f"sector {n} {x} {y + NORTE} {r}" for n, x, y, r in SECTORES]
    esc += [f"landmark {x} {y + NORTE} {n}" for x, y, n in ((205, -770, "Sobrecastell"), (309, 277, "Plaza de la Iglesia"), (205, 203, "Plaza Mayor"), (281, 262, "Iglesia de San Martín"), (285, 60, "Castillo"), (417, 112, "San Martín (ruinas)"), (370, 396, "Colegio"), (1073, 872, "Carretera nacional N-230"))]
    esc += [f"camera Sobrecastell 262 {NORTE - 640} 14 320 12", f"camera Barranco 330 {NORTE - 330} 12 340 8", f"camera Plaza 323 {NORTE + 282} 1.7 250 -8", f"camera General 420 {NORTE - 250} 120 340 22"]
    esc += ["squadsize 8", "squad officer support rifle rifle rifle rifle medic assault", "squadvariant officer support rifle rifle rifle rifle engineer rifle",
            "squadvariant officer support rifle rifle rifle rifle medic assault", "squadvariant officer support rifle rifle rifle rifle sniper rifle",
            "fieldkits", "relevos", "mode conquest", "minutes 30", "force 0 32 200", "force 1 32 200"]
    (DESTINO / "aren_sobrecastell.scenario").write_text("\n".join(esc) + "\n", encoding="utf-8", newline="\n")
    print(len(casas), "casas,", len(hueca), "abiertas,", tapias, "tapias,", rocas, "rocas,", sum(map(len, copas.values())), "árboles")


main()
