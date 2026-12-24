"""El norte y el este del mapa grande de Arén: Sobrecastell, la ladera, el valle y las carreteras. Escribe aren_norte.inc.

    python tools/aren_norte.py osm.json && python tools/aren_berganuy.py osm.json

El pueblo no se toca: sus mismos archivos se cargan corridos con la orden 'desplaza'. El relieve y el firme van a un archivo de paso
(artifacts/geo/norte.txt) que aren_berganuy.py completa por poniente.
Relieve: MDT25, CC BY 4.0 ign.es (el de Resources/Aren/valle.txt, a 20 m), suavizado a 2 m. Plantas de las casas y trazado de la
A-2614 y de los caminos: © colaboradores de OpenStreetMap, ODbL. Inventado: alturas, fachadas, qué casas se abren, muebles, tapias,
rocas, corrales, dónde está cada árbol, el firme de cada camino y la batalla.
Mirando Google Maps y Street View, sin copiar ni calcar imágenes, se aproximan a ojo: el cauce del barranc de Sobrecastell (que baja
seco casi todo el año y aquí lleva agua siempre), la N-230, el Noguera, qué son casas y qué son naves, el silo, la cochera amarilla y
para qué sirve cada edificio de la nacional (gasolinera, bar, hostal, pizzería y pisos).
"""
import json
import math
import random
import sys
from pathlib import Path

RAIZ = Path(__file__).resolve().parent.parent / "game/Assets"
AREN, DESTINO = RAIZ / "Resources/Aren", RAIZ / "StreamingAssets/Scenarios"
# El pueblo mide ANCHO; el mapa grande llega al este hasta GRANDE para que quepa la nacional.
ANCHO, GRANDE, NORTE, ALTO, SUR, PASO = 1130, 1560, 1350, 890, 990, 2
MLAT, LAT, LON = 111085.0, 42.2611, 0.717312
AJUSTE = (0.08, -0.41)     # encaje fino con las casas que ya puso aren_horizonte.py
LLANO = 2.9                # alrededor de una casa, a qué distancia sigue llano
AZAR = random.Random(1936)
PASAJE = RAIZ.parent.parent / "artifacts/geo/norte.txt"
# Sitios del monte con algo de resguardo, en coordenadas del mapa del pueblo.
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


# De arriba abajo. Luego cada punto se ajusta al fondo del valle en el relieve medido.
BARRANCO = [(-6, -925), (14, -868), (32, -814), (60, -778), (92, -748), (142, -703), (183, -659), (204, -622), (216, -586), (238, -512), (282, -476), (341, -506), (385, -505), (407, -454), (392, -399), (400, -340), (412, -270), (442, -205), (520, -160), (590, -110), (612, -50),
            (612, 0), (668, 45), (740, 82), (803, 100), (870, 140), (950, 189), (1030, 204), (1097, 210), (1200, 262), (1300, 292), (1400, 345), (1470, 358), (1507, 364), (1552, 372), (1580, 376)]
NOGUERA = [(1836, -1421), (1850, -1093), (1716, -764), (1660, -525), (1640, -227), (1655, -18), (1605, 221), (1578, 370), (1553, 520), (1545, 600), (1498, 750), (1455, 830), (1440, 1030)]
NACIONAL = [(700, 1100), (940, 938), (1030, 897), (1086, 866), (1142, 835), (1334, 727), (1392, 691), (1447, 654), (1482, 618), (1498, 580), (1504, 490), (1507, 400), (1510, 191), (1498, 42), (1474, -167), (1447, -346), (1425, -540), (1403, -734), (1388, -930), (1377, -1010), (1366, -1130), (1362, -1240), (1370, -1310), (1400, -1372)]
# A la ermita de San Pedro, ladera arriba desde el puente. Trazado inventado; el sitio, aproximado.
SENDA_ERMITA = [(207, -554), (188, -566), (164, -590), (143, -622), (118, -650), (84, -668), (46, -672), (8, -668), (-34, -672), (-70, -676), (-92, -676)]
NACIONALES = {(1195.3, 777.5): {"estilo": "blanco", "alto": 3.6, "rotulo": "tienda", "abre": True}, (1213.3, 827.5): {"estilo": "ocre", "alto": 6.2, "rotulo": "bar", "abre": True},
              (1214.3, 855.1): {"estilo": "revoco", "alto": 9.1, "rotulo": "hostal"}, (1178.4, 852.8): {"estilo": "blanco", "alto": 6.6, "rotulo": "pizzeria", "abre": True},
              (1137.3, 900.6): {"estilo": "ocre", "alto": 9.1, "rotulo": "apartamentos"}}
# El patio de labor entre las casas, casi llano.
# La nacional a su paso por Arén. Las plantas son las del mapa abierto; qué es cada una y el sitio de los aparcamientos, a ojo.
CUBIERTA = (1205.2, 782.9, 19.6, 12.2, -31.5)      # la planta suelta de la gasolinera: centro, medidas y giro
APARCA = [[(1184, 789), (1210, 768), (1233, 780), (1243, 779), (1217, 794), (1203, 802)], [(1238, 822), (1254, 811), (1264, 826), (1248, 837)], [(1146, 834), (1168, 821), (1176, 836), (1156, 848)]]
PLAZA = [(193, -762), (208, -765), (219, -756), (214, -744), (199, -738), (190, -746)]


def curva(p, cada):
    """La línea que pasa por los puntos, sin esquinas, con una muestra cada tantos metros."""
    r = []
    for k in range(len(p) - 1):
        a, b, c, d = p[max(0, k - 1)], p[k], p[k + 1], p[min(len(p) - 1, k + 2)]
        n = max(1, round(math.dist(b, c) / cada))
        for e in range(n):
            t = e / n
            r.append(tuple(b[i] + 0.5 * t * (c[i] - a[i] + t * (2 * a[i] - 5 * b[i] + 4 * c[i] - d[i] + t * (3 * (b[i] - c[i]) + d[i] - a[i]))) for i in (0, 1)))
    return r + [p[-1]]


def suelto(x, y): return math.hypot(max(0.0, x - ANCHO), max(0.0, -y, y - ALTO))     # metros hasta el mapa del pueblo, que no se toca
def en_mapa(x, y, m=0): return m <= x <= GRANDE - m and -NORTE + m <= y <= SUR - m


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
    if s1 - s0 < 16: return [c]
    veces = max(2, round((s1 - s0) / azar.uniform(10.5, 13.5)))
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
        # Casas de labor de piedra, algún revoco viejo y, pegados, corrales y cocheras de una planta.
        bajo = azar.random() < (0.2 if antes == "bajo" else 0.42)
        antes = "bajo" if bajo else "casa"
        r.append({"estilo": azar.choice(("mamposteria", "revoco", "ocre") if bajo else ("mamposteria", "mamposteria", "mamposteria", "revoco")),
                  "alto": round(azar.uniform(2.9, 3.7) if bajo else azar.uniform(5.3, 6.9), 1), "p": q})
    return r if sum(area(v["p"]) for v in r) > area(p) * 0.8 else [c]


def rio(puntos_, semi, agua, hondo, ajusta, pisa, en_mapa, suelto):
    """Muestras (x, y, semiancho de agua, cota del agua o 0 si va pegada al suelo, x del eje, y del eje, semicauce)."""
    s = curva(puntos_, 4)
    for vuelta in range(3 if ajusta else 0):
        n = []
        for k, v in enumerate(s):
            a, b = s[max(0, k - 1)], s[min(len(s) - 1, k + 1)]
            l = math.dist(a, b) or 1.0
            ux, uy = -(b[1] - a[1]) / l, (b[0] - a[0]) / l
            n.append(min(((v[0] + ux * d, v[1] + uy * d) for d in range(-ajusta, ajusta + 1, 2)), key=lambda q: pisa(*q) + math.dist(q, v) * 0.05) if en_mapa(*v, 4) else v)
        for _ in range(14): n = [n[0]] + [tuple((n[k - 1][i] + 2 * n[k][i] + n[k + 1][i]) / 4 for i in (0, 1)) for k in range(1, len(n) - 1)] + [n[-1]]
        s = curva(n[::6] + [n[-1]], 4)
    r, z = [], 1e9
    for k, v in enumerate(s):
        a, b = s[max(0, k - 1)], s[min(len(s) - 1, k + 1)]
        l = math.dist(a, b) or 1.0
        c = semi * (1 + 0.28 * math.sin(k * 0.11 + 1) + 0.12 * math.sin(k * 0.37))
        lado = (c - agua - 0.6) * math.sin(k * 0.17) if semi > agua + 1 else 0
        x, y = v[0] - (b[1] - a[1]) / l * lado, v[1] + (b[0] - a[0]) / l * lado
        libre_ = suelto(*v)
        if en_mapa(*v):
            z = min(z, min(pisa(*v), pisa(x, y)) - hondo * liso(libre_ / 40))
        r.append((x, y, agua * (1 + 0.22 * math.sin(k * 0.23)), z if en_mapa(*v) and libre_ > 6 else 0, *v, c if libre_ > 0 else c * 0.6))
    return r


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
        if not any(en_mapa(x, y, -40) and suelto(x, y) > 0 for x, y in q): continue
        clase = t["highway"]
        if clase == "path":
            if min(y for x, y in q) > 0 or max(x for x, y in q) < 0: continue
            # La senda del castillo sigue en el mapa del pueblo, que la empieza al pie del cortado.
            q = [v for v in q if v[1] < 6]
            if q and 200 < q[-1][0] < 260 and -60 < q[-1][1] < 0: q += [(231, -14), (235, 1)]
            elif q and 200 < q[0][0] < 260 and -60 < q[0][1] < 0: q = [(235, 1), (231, -14)] + q
        if len(q) >= 2: vias.append((6.0 if clase == "tertiary" else 3.6 if clase == "service" else 2.2 if clase == "path" else 3.4, 3 if clase == "tertiary" else 2, q))
    nacional = len(vias)
    vias += [(8.4, 3, curva(NACIONAL, 24)), (2.0, 2, curva(SENDA_ERMITA, 6)), (4.6, 3, [(1127, 594.5), (1160, 601), (1196, 608)])]
    casas = []
    for l in (AREN / "afueras.txt").read_text(encoding="utf-8").splitlines():
        p = l.split()
        if p and p[0] == "casa":
            q = [(float(p[i]), float(p[i + 1])) for i in range(3, len(p), 2)]
            if all(en_mapa(x, y, 2) and suelto(x, y) > 2 for x, y in q): casas.append({"estilo": p[1], "alto": float(p[2]), "p": q})
    azar = random.Random(752)
    casas = [c for c in casas if c["p"][0] != (1200, 793.2)]
    # Las naves de ganado y almacén que se ven desde la carretera quedan enteras, bajas y de bloque revocado.
    for c in casas:
        if c["p"][0] in ((231.2, -770.0), (145.8, -893.3), (111.6, -945.3)): c.update(estilo="nave", alto=4.4, nave=True)
        if c["p"][0] == (161.9, -898.6): c.update(estilo="cochera", alto=4.0, nave=True)
        # Junto a la nacional, obra corriente de los años setenta: revocos, y cocheras en lo bajo.
        if c["p"][0][1] > 690: c.update(NACIONALES.get(c["p"][0], {"estilo": "cochera" if c["alto"] < 4 and area(c["p"]) > 60 else "revoco" if c["estilo"] == "mamposteria" else c["estilo"]}))
    casas = [v for c in casas for v in (reparte(c, azar) if c["p"][0][1] < 0 and "nave" not in c else [c])]
    # ---- relieve a 2 m: el del MDT, con el camino asentado, cada casa en su rellano y la junta con el pueblo ----
    nx, ny = GRANDE // PASO + 1, (NORTE + SUR) // PASO + 1
    pueblo, calle = [], []
    for l in (DESTINO / "aren_real_relieve.inc").read_text(encoding="utf-8").splitlines():
        if l.startswith("cotas"): pueblo.append([int(q) / 10 for q in l.split()[1:]])
        if l.startswith("firme"):
            t = l.split()[1:]
            calle.append([int(c) for n, c in zip(t[::2], t[1::2]) for _ in range(int(n))])
    # Cada camino que entra en el mapa del pueblo tiene que caer justo encima del que ya hay allí: se curvan sus últimos metros.
    tramos_n = []
    for i in range(1, ANCHO):
        if calle[0][i] and not calle[0][i - 1]: tramos_n.append([i, i])
        if calle[0][i] and tramos_n: tramos_n[-1][1] = i + 1
    for k, (ancho, clase, q) in enumerate(vias):
        fino = curva(q, 4)
        cruce = next((a[0] + (b[0] - a[0]) * a[1] / (a[1] - b[1]) for a, b in zip(fino, fino[1:]) if (a[1] < 0) != (b[1] < 0) and a[0] < ANCHO), None)
        if cruce is None or not tramos_n: continue
        salto = min(((a + b) / 2 - cruce for a, b in tramos_n), key=abs)
        if 0.4 < abs(salto) < 9: vias[k] = (ancho, clase, [(x + salto * liso(1 + y / 60), y) if y < 0 else (x + salto * (1 - liso(y / 60)), y) for x, y in fino])
    tramos_s = []
    for i in range(1, ANCHO):
        if calle[-1][i] and not calle[-1][i - 1]: tramos_s.append([i, i])
        if calle[-1][i] and tramos_s: tramos_s[-1][1] = i + 1
    for k, (ancho, clase, q) in enumerate(vias):
        fino = curva(q, 4)
        cruce = next((a[0] + (b[0] - a[0]) * (ALTO - a[1]) / (b[1] - a[1]) for a, b in zip(fino, fino[1:]) if (a[1] < ALTO) != (b[1] < ALTO) and a[0] < ANCHO), None)
        if cruce is None or not tramos_s: continue
        salto = min(((a + b) / 2 - cruce for a, b in tramos_s), key=abs)
        if 0.4 < abs(salto) < 12: vias[k] = (ancho, clase, [(x + salto * (1 - liso((y - ALTO) / 50)), y) if y > ALTO else (x + salto * (1 - liso((x - ANCHO) / 60)), y) for x, y in fino])
    def en_calle(x, y, r):
        """A menos de r metros de una calle del pueblo."""
        return any(calle[j][i] for j in range(max(0, int(y - r)), min(len(calle), int(y + r) + 1)) for i in range(max(0, int(x - r)), min(ANCHO, int(x + r) + 1))) if -r < y < ALTO + r and x < ANCHO + r else False
    def mata(x, y): return 0.35 * math.sin(x * 0.11 + 2 * math.sin(y * 0.05)) * math.sin(y * 0.09 + 1.3 * math.sin(x * 0.07)) + 0.12 * math.sin(x * 0.43 + y * 0.31)
    tope, fondo, suelo = ANCHO // PASO, ALTO // PASO, []
    # Lo que el pueblo se aparta del MDT en su borde se reparte en setenta metros.
    salto = {}
    for i in range(tope + 1): salto[i, 0], salto[i, fondo] = pueblo[0][i] - cota(i * PASO, 0), pueblo[fondo][i] - cota(i * PASO, ALTO)
    for s in range(fondo + 1): salto[tope, s] = pueblo[s][tope] - cota(ANCHO, s * PASO)
    for j in range(ny):
        y = -NORTE + j * PASO
        s = min(fondo, max(0, y // PASO))
        fila = pueblo[s][:] if 0 <= y <= ALTO else []
        for i in range(len(fila), nx):
            x = i * PASO
            k = 1 - liso(suelto(x, y) / 70)
            fila.append(cota(x, y) + mata(x, y) * (1 - k) + (salto[min(i, tope), s] * k if k else 0))
        suelo.append(fila)
    def pisa(x, y):
        u, v = min(max(x / PASO, 0), nx - 1.001), min(max((y + NORTE) / PASO, 0), ny - 1.001)
        a, b = int(u), int(v)
        return (suelo[b][a] * (1 - u + a) + suelo[b][a + 1] * (u - a)) * (1 - v + b) + (suelo[b + 1][a] * (1 - u + a) + suelo[b + 1][a + 1] * (u - a)) * (v - b)

    # ---- el barranco: cauce de grava excavado en el fondo del valle y un hilo de agua que serpentea por él ----
    barranco, noguera = rio(BARRANCO, 6.5, 1.7, 1.0, 14, pisa, en_mapa, suelto), rio(NOGUERA, 15, 11, 0.8, 0, pisa, en_mapa, suelto)
    cerca = {}
    for x, y, a, z, ex, ey, c in barranco + noguera:
        if z == 0: continue
        m = int(c + 12)
        for j in range(max(0, int((ey + NORTE - m) / PASO)), min(ny, int((ey + NORTE + m) / PASO) + 2)):
            for i in range(max(0, int((ex - m) / PASO)), min(nx, int((ex + m) / PASO) + 2)):
                px, py = i * PASO, j * PASO - NORTE
                if suelto(px, py) == 0: continue
                e, w = math.hypot(px - ex, py - ey), math.hypot(px - x, py - y)
                v = cerca.get((i, j), (99, 99, 0, 0, 0))
                cerca[i, j] = (min(e - c, v[0]), *((w - a, z) if w - a < v[1] else v[1:3]))
    for (i, j), (borde_, agua_, z) in cerca.items():
        # Lecho hondo bajo el agua, playa de grava que sube despacio y talud hasta el campo.
        lecho = z - 0.4 + 0.5 * liso((agua_ + 0.4) / 2.2) + min(0.45, max(0.0, agua_ - 2) * 0.05)
        k = (1 - liso((borde_ - 0.5) / 8)) * liso(suelto(i * PASO, j * PASO - NORTE) / 16)
        suelo[j][i] += (min(lecho, suelo[j][i] + 0.3) - suelo[j][i]) * k
    cajas_rio = {}
    for q in barranco + noguera:
        for a in range(int((q[4] - 26) // 16), int((q[4] + 26) // 16) + 1):
            for b in range(int((q[5] - 26) // 16), int((q[5] + 26) // 16) + 1): cajas_rio.setdefault((a, b), []).append(q)
    def al_rio(x, y): return min((math.hypot(x - q[4], y - q[5]) - q[6] for q in cajas_rio.get((int(x // 16), int(y // 16)), ())), default=99.0)

    puentes = []
    def asienta(ancho, q, vueltas, respeta):
        # Perfil a lo largo, suavizado, y plataforma llana de lado a lado.
        s = []
        for a, b in zip(q, q[1:]):
            n = max(1, int(math.dist(a, b) / 2))
            s += [(a[0] + (b[0] - a[0]) * k / n, a[1] + (b[1] - a[1]) * k / n) for k in range(n)]
        s = [v for v in s + [q[-1]] if en_mapa(*v) and suelto(*v) > 1]
        if len(s) < 2: return
        z, alza = [pisa(*v) for v in s], [False] * len(s)
        # Donde cruza el barranco, un terraplén con su bóveda: el tablero va de orilla a orilla sin bajar al cauce.
        k = 0
        while k < len(s):
            if al_rio(*s[k]) > 1.5: k += 1; continue
            fin = k
            while fin + 1 < len(s) and al_rio(*s[fin + 1]) <= 1.5: fin += 1
            a, b = max(0, k - 3), min(len(s) - 1, fin + 3)
            m = (a + b) // 2
            agua_ = min(barranco, key=lambda r: math.dist(r[:2], s[m]))
            cruza = min(range(a, b + 1), key=lambda e: math.dist(s[e], agua_[:2]))
            if math.dist(s[cruza], agua_[:2]) < 3 and ancho > 3:
                for e in range(a, b + 1):
                    z[e] = max(z[a] + (z[b] - z[a]) * (e - a) / max(1, b - a), agua_[3] + 2.3 - 0.05 * abs(e - cruza))
                    alza[e] = True
                if not respeta: puentes.append((s[cruza], ancho, agua_))
            k = fin + 1
        for _ in range(vueltas): z = [z[0]] + [z[k] if alza[k] and vueltas > 20 else (z[k - 1] + 2 * z[k] + z[k + 1]) / 4 for k in range(1, len(z) - 1)] + [z[-1]]
        cerca = {}
        for (x, y), h, sobre in zip(s, z, alza):
            for j in range(max(0, int((y + NORTE - 10) / PASO)), min(ny, int((y + NORTE + 10) / PASO) + 2)):
                for i in range(max(0, int((x - 10) / PASO)), min(nx, int((x + 10) / PASO) + 2)):
                    d = math.hypot(i * PASO - x, j * PASO - NORTE - y)
                    if d < cerca.get((i, j), (10, 0))[0]: cerca[i, j] = (d, h, sobre)
        for (i, j), (d, h, sobre) in cerca.items():
            x, y = i * PASO, j * PASO - NORTE
            if suelto(x, y) == 0: continue
            k = (1 - liso((d - ancho / 2 - (0.4 if sobre else 1)) / (1.8 if sobre else 5))) * liso(suelto(x, y) / 20)
            if respeta: k *= liso((min((distancia(c["p"], x, y) for c in casas if abs(c["p"][0][0] - x) < 60 and abs(c["p"][0][1] - y) < 60), default=9) - 0.2) / 3.6) * liso(distancia(PLAZA, x, y) / 5)
            suelo[j][i] += (h - suelo[j][i]) * k
    for ancho, clase, q in vias: asienta(ancho, q, 60 if clase == 3 else 24, False)
    trozos = {}
    for ancho, _, q in vias:
        for a, b in zip(q, q[1:]):
            for i in range(int((min(a[0], b[0]) - 14) // 20), int((max(a[0], b[0]) + 14) // 20) + 1):
                for j in range(int((min(a[1], b[1]) - 14) // 20), int((max(a[1], b[1]) + 14) // 20) + 1): trozos.setdefault((i, j), []).append((ancho, a, b))
    en_via = lambda x, y, m=0.0: any(a_segmento(x, y, a, b)[0] < ancho / 2 + m for ancho, a, b in trozos.get((int(x // 20), int(y // 20)), ()))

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
    hueca = sorted((c for c in casas if c["puerta"] and c["alto"] > 5 and c["p"][0][1] < 0), key=lambda c: c["puerta"][0])[:11] + [c for c in casas if c.get("abre") and c["puerta"]]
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

    # La plaza y los aparcamientos, casi llanos: un desnivel del 5 % como mucho, y la ladera se salva en el borde.
    def explana(poli):
        x0, x1, y0, y1 = (int(f(v[k] for v in poli)) for k in (0, 1) for f in (min, max))
        dentro_ = [(x, y, pisa(x, y)) for x in range(x0, x1 + 1, 2) for y in range(y0, y1 + 1, 2) if dentro(poli, x, y)]
        mx, my, mz = (sum(v[k] for v in dentro_) / len(dentro_) for k in range(3))
        sxx, sxy, syy, sxz, syz = (sum(f(x - mx, y - my, h - mz) for x, y, h in dentro_) for f in (lambda a, b, c: a * a, lambda a, b, c: a * b, lambda a, b, c: b * b, lambda a, b, c: a * c, lambda a, b, c: b * c))
        det = sxx * syy - sxy * sxy
        gx, gy = (sxz * syy - syz * sxy) / det, (syz * sxx - sxz * sxy) / det
        frena = min(1.0, 0.05 / max(1e-6, math.hypot(gx, gy)))
        for j in range((y0 + NORTE - 10) // PASO, (y1 + NORTE + 12) // PASO):
            for i in range((x0 - 10) // PASO, (x1 + 12) // PASO):
                x, y = i * PASO, j * PASO - NORTE
                d = distancia(poli, x, y)
                if d >= 8 or suelto(x, y) == 0: continue
                casa = min(distancia(c["p"], x, y) for c in casas)
                suelo[j][i] += (mz + (gx * (x - mx) + gy * (y - my)) * frena - suelo[j][i]) * (1 - liso((d - 0.5) / 7)) * liso((casa - 0.8) / 2.6)
    for poli in [PLAZA] + APARCA: explana(poli)
    # Los rellanos de las casas dejaban las calles a tumbos: se rehace su perfil, mucho más suave, sin tocar el pie de las paredes.
    for ancho, _, q in vias:
        if any(130 < x < 300 and -870 < y < -600 for x, y in q): asienta(ancho, q, 90, True)
    # ---- firme cada metro ----
    firme = [[0] * GRANDE for _ in range(NORTE)] + [f + [0] * (GRANDE - ANCHO) for f in calle[:ALTO]] + [[0] * GRANDE for _ in range(SUR - ALTO)]
    for j in range(NORTE - 850, NORTE - 655):
        for i in range(150, 285):
            x, y = i + 0.5, j - NORTE + 0.5
            if dentro(PLAZA, x, y): firme[j][i] = 2; continue
            # Al pie de las casas y en los callejones, tierra pisada que se deshace a manchas hacia el campo.
            c = sorted(distancia(c["p"], x, y) for c in casas if min(v[0] for v in c["p"]) - 6 < x < max(v[0] for v in c["p"]) + 6 and min(v[1] for v in c["p"]) - 6 < y < max(v[1] for v in c["p"]) + 6)
            if c and (c[0] < 1.6 + 0.9 * math.sin(x * 0.7) * math.sin(y * 0.6) or len(c) > 1 and c[1] < 4.2): firme[j][i] = 2
            elif c and c[0] < 2.2 + 1.2 * math.sin(x * 0.31 + y * 0.23): firme[j][i] = 2
    for ancho, clase, q in sorted(vias, key=lambda v: v[1]):
        for a, b in zip(q, q[1:]):
            for j in range(max(0, int(min(a[1], b[1]) + NORTE - 5)), min(NORTE + SUR, int(max(a[1], b[1]) + NORTE + 6))):
                for i in range(max(0, int(min(a[0], b[0]) - 5)), min(GRANDE, int(max(a[0], b[0]) + 6))):
                    if (j < NORTE or j >= NORTE + ALTO or i >= ANCHO) and a_segmento(i + 0.5, j - NORTE + 0.5, a, b)[0] < ancho / 2: firme[j][i] = clase
    for poli in APARCA:
        for j in range(int(min(v[1] for v in poli)), int(max(v[1] for v in poli)) + 1):
            for i in range(int(min(v[0] for v in poli)), int(max(v[0] for v in poli)) + 1):
                if dentro(poli, i + 0.5, j + 0.5) and suelto(i, j) > 0 and not any(dentro(c["p"], i + 0.5, j + 0.5) for c in casas): firme[j + NORTE][i] = 3
    for c in hueca:
        # De la puerta a la calle, tierra pisada.
        for f in range(0, 6):
            x, y = c["puerta"][3](-f)
            for i in (-1, 0, 1):
                a, b = int(x + i), int(y + NORTE)
                if 0 <= a < GRANDE and 0 <= b < NORTE + SUR and suelto(a, b - NORTE) > 0 and firme[b][a] == 0 and not any(dentro(o["p"], a + 0.5, b - NORTE + 0.5) for o in casas): firme[b][a] = 2

    o, ocupado = [], []
    def libre(x, y, r): return all(abs(x - q[0]) > 26 or math.dist((x, y), q[:2]) > r + q[2] for q in ocupado)
    def pende(x, y): return math.hypot(pisa(x + 2, y) - pisa(x - 2, y), pisa(x, y + 2) - pisa(x, y - 2)) / 4
    def sitio(x, y, r, casa=2.5): return en_mapa(x, y, 4) and suelto(x, y) > 4 and al_rio(x, y) > r + 0.5 and not en_via(x, y, r + 0.8) and all(distancia(c["p"], x, y) > r + casa for c in casas) and libre(x, y, r) and all(distancia(q, x, y) > r for q in APARCA)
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

    # ---- la nacional: gasolinera, rótulos, mesas del bar y parada ----
    def pon(clase, x, y, w, f, giro, r=0):
        o.append(f"mueble {clase} {num(x)} {num(y + NORTE)} {w} {f} {num(giro)}")
        ocupado.append((x, y, r or max(w, f) / 2))
    cx, cy, cw, cd, giro = CUBIERTA
    ux, uy = math.cos(math.radians(giro)), math.sin(math.radians(giro))
    bajo = lambda e, f: (cx + ux * e - uy * f, cy + uy * e + ux * f)
    pon("marquesina", cx, cy, cw, cd, giro)
    for e in (-5.6, 5.6):
        pon("pilar", *bajo(e, 0), 0.55, 0.55, giro)
        for s in (-1.9, 1.9): pon("surtidor", *bajo(e + s, 0), 0.9, 0.55, giro)
    pon("precios", *bajo(13.5, 6.4), 1.8, 0.4, giro + 90)
    for c in casas:
        if "rotulo" not in c: continue
        if c["puerta"] and c.get("abre"):
            en = c["puerta"][3]
            (ax, ay), (bx, by) = en(0), en(-1)
        else:
            def eje_(l):
                m = ((l[0][0] + l[1][0]) / 2, (l[0][1] + l[1][1]) / 2)
                return min(a_segmento(*m, s, t)[0] for s, t in zip(NACIONAL, NACIONAL[1:])) - math.dist(*l)
            a, b = min(zip(c["p"], c["p"][1:] + c["p"][:1]), key=eje_)
            l = math.dist(a, b)
            ax, ay = (a[0] + b[0]) / 2, (a[1] + b[1]) / 2
            nx_, ny_ = (b[1] - a[1]) / l, -(b[0] - a[0]) / l
            if dentro(c["p"], ax + nx_ * 0.5, ay + ny_ * 0.5): nx_, ny_ = -nx_, -ny_
            bx, by = ax + nx_, ay + ny_
        nx_, ny_ = bx - ax, by - ay
        gira = math.degrees(math.atan2(-nx_, ny_))
        o.append(f"mueble rotulo_{c['rotulo']} {num(ax + nx_ * 0.16)} {num(ay + ny_ * 0.16 + NORTE)} {({'tienda': 3.4, 'bar': 7, 'hostal': 6, 'pizzeria': 5.4, 'apartamentos': 6.5})[c['rotulo']]} 0.3 {num(gira)}")
        if c["rotulo"] in ("bar", "pizzeria"):
            for e in (-4.2, 2.4, 4.6):
                x, y = ax + nx_ * 2.6 - ny_ * e, ay + ny_ * 2.6 + nx_ * e
                if en_via(x, y, 0.8) or any(distancia(k["p"], x, y) < 1 for k in casas): continue
                pon("mesa", x, y, 0.9, 0.9, gira)
                for s in (-0.85, 0.85): pon("banco", x - ny_ * s, y + nx_ * s, 0.42, 0.42, gira)
    # La parada del autobús, donde arranca el cruce del pueblo.
    s = curva(vias[nacional][2], 2)
    k = min(range(1, len(s) - 1), key=lambda k: math.dist(s[k], (1290, 752)))
    l = math.dist(s[k - 1], s[k + 1])
    nx_, ny_ = (s[k + 1][1] - s[k - 1][1]) / l, -(s[k + 1][0] - s[k - 1][0]) / l
    if ny_ > 0: nx_, ny_ = -nx_, -ny_
    pon("parada", s[k][0] + nx_ * 7, s[k][1] + ny_ * 7, 3.4, 1.5, math.degrees(math.atan2(nx_, -ny_)))
    # Dos silos de pienso junto a las naves de Sobrecastell.
    for nave in ((145.8, -893.3), (111.6, -945.3)):
        p = next(c["p"] for c in casas if c["p"][0] == nave)
        for x, y in sorted(((x, y) for x in range(100, 200) for y in range(-960, -840)), key=lambda v: abs(distancia(p, *v) - 2.6)):
            if distancia(p, x, y) > 2 and sitio(x, y, 1.5, 0.5) and pende(x, y) < 0.3: pon("silo", x, y, 2.8, 2.8, 0, 2.2); break
    # ---- Sobrecastell por fuera: huertos con su tapia, farolas, macetas, bancos y leña ----
    def cabe(x, y, r): return all(distancia(c["p"], x, y) > r for c in casas) and libre(x, y, r) and not en_via(x, y, r)
    def pega(clase, x, y, w, f, giro, r=None):
        o.append(f"mueble {clase} {num(x)} {num(y + NORTE)} {w} {f} {num(giro)}")
        ocupado.append((x, y, r or max(w, f) / 2))
    ocupado.append((204, -752, 14))
    for clase, x, y, w, f, g in (("carro", 214, -760, 3.0, 1.5, 35), ("lena", 193, -757, 2.2, 0.9, 80), ("tonel", 195, -743, 0.7, 0.7, 0)): o.append(f"mueble {clase} {x} {y + NORTE} {w} {f} {g}")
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
            for clase, w, f, prob in (("maceta", 0.45, 0.45, 0.22), ("maceta", 0.4, 0.4, 0.12), ("lena", 1.8, 0.6, 0.2), ("banco", 1.5, 0.45, 0.1), ("tonel", 0.7, 0.7, 0.12)):
                if AZAR.random() > prob: continue
                x, y = fuera(l * AZAR.choice((0.12, 0.2, 0.8, 0.88)), f / 2 + 0.12)
                if cabe(x, y, 0.02) and libre(x, y, w / 2): pega(clase, x, y, w, f, giro, w / 2 + 0.2)
            x, y = fuera(l * 0.5, 0.05)
            if AZAR.random() < 0.4 and c["alto"] > 5 and all(math.dist((x, y), q) > 26 for q in farolas):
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
        # Cerrado por los cuatro lados: solo queda el portillo, de 2,2 m.
        k = AZAR.randrange(4)
        v = [esq[(k + q) % 4] for q in range(4)]
        t = 1 - 2.2 / math.dist(v[3], v[0])
        medio = (v[3][0] + (v[0][0] - v[3][0]) * t, v[3][1] + (v[0][1] - v[3][1]) * t)
        o.append(f"tapia {num(AZAR.uniform(0.85, 1.1))} {puntos(v + [medio])}")
        ocupado.extend((*q, 3.4) for q in prueba)
    # ---- corrales: arrancan de la fachada de una casa y vuelven a ella; un portillo da al campo ----
    corrales = 0
    for c in casas:
        p = c["p"]
        if p[0][1] > -560 or corrales >= 14: continue
        lados = sorted(zip(p, p[1:] + p[:1]), key=lambda v: -math.dist(*v))
        for a, b in lados[:3]:
            l = math.dist(a, b)
            if l < 6: continue
            ux, uy = (b[0] - a[0]) / l, (b[1] - a[1]) / l
            m = ((a[0] + b[0]) / 2, (a[1] + b[1]) / 2)
            sx, sy = (uy, -ux) if not dentro(p, m[0] + uy * 0.4, m[1] - ux * 0.4) else (-uy, ux)
            hondo = AZAR.uniform(6, 9)
            q = [(a[0] + ux * e + sx * d, a[1] + uy * e + sy * d) for e in (0.4, l / 3, l * 2 / 3, l - 0.4) for d in (1.5, hondo / 2, hondo)]
            if any(en_via(*v, 1.3) or al_rio(*v) < 2 or not libre(*v, 0.8) or not en_mapa(*v, 4) or suelto(*v) < 4 or any(distancia(k["p"], *v) < 1.4 for k in casas if k is not c) for v in q): continue
            if max(pisa(*v) for v in q) - min(pisa(*v) for v in q) > 2.4: continue
            esq = [(a[0] + ux * 0.25, a[1] + uy * 0.25), (a[0] + ux * 0.25 + sx * hondo, a[1] + uy * 0.25 + sy * hondo), (b[0] - ux * 0.25 + sx * hondo, b[1] - uy * 0.25 + sy * hondo), (b[0] - ux * 0.25, b[1] - uy * 0.25)]
            ancho_, e = math.dist(esq[1], esq[2]), AZAR.uniform(0.3, 0.7)
            g = [(esq[1][0] + ux * (ancho_ * e + d), esq[1][1] + uy * (ancho_ * e + d)) for d in (-1.2, 1.2)]
            alto_ = AZAR.uniform(1.2, 1.6)
            o.append(f"tapia {num(alto_)} {puntos([esq[0], esq[1], g[0]])}")
            o.append(f"tapia {num(alto_)} {puntos([g[1], esq[2], esq[3]])}")
            ocupado.extend((*v, 1.6) for v in q)
            corrales += 1
            break
    # ---- bancales: hileras largas y paralelas que siguen la curva de nivel, con su fila de almendros u olivos ----
    frutales = []
    def bancales(x, y):
        """Tres o cuatro muros seguidos ladera arriba. O salen dos por lo menos, o no se pone ninguno."""
        filas, largo = [], AZAR.uniform(28, 46)
        for _ in range(4):
            linea = [(x, y)]
            for sentido in (1, -1):
                q = (x, y)
                while len(linea) * 4 < largo * (0.5 if sentido > 0 else 1.0):
                    gx, gy = pisa(q[0] + 4, q[1]) - pisa(q[0] - 4, q[1]), pisa(q[0], q[1] + 4) - pisa(q[0], q[1] - 4)
                    l = math.hypot(gx, gy) or 1.0
                    q = (q[0] - gy / l * 4 * sentido, q[1] + gx / l * 4 * sentido)
                    if not sitio(*q, 1.0): break
                    linea = linea + [q] if sentido > 0 else [q] + linea
            if len(linea) < 5 or not sitio(x, y, 1.0): break
            filas.append(linea)
            gx, gy = pisa(x + 4, y) - pisa(x - 4, y), pisa(x, y + 4) - pisa(x, y - 4)
            l = math.hypot(gx, gy) or 1.0
            x, y = x + gx / l * 9.5, y + gy / l * 9.5
        if len(filas) < 2: return 0
        for linea in filas:
            # Una rampa de 2,4 m cada veinte metros largos, por donde sube el carro.
            corte = len(linea) // 2 if len(linea) >= 9 else 0
            for t in ((linea[:corte], linea[corte:]) if corte else (linea,)):
                if len(t) > 1: o.append(f"tapia {num(AZAR.uniform(0.9, 1.05))} {puntos(t)}")
            for a, b in zip(linea, linea[1:]):
                gx, gy = pisa(a[0] + 3, a[1]) - pisa(a[0] - 3, a[1]), pisa(a[0], a[1] + 3) - pisa(a[0], a[1] - 3)
                l = math.hypot(gx, gy) or 1.0
                frutales.append(((a[0] + b[0]) / 2 + gx / l * 4.2, (a[1] + b[1]) / 2 + gy / l * 4.2))
        ocupado.extend((*v, 2.2) for linea in filas for v in linea)
        return len(filas)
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
            tope = 3 if sy < -700 else 16
            if r < tope and (sy > -700 or d > 45): r += roca(x, y)
        tapias, rocas = tapias + t, rocas + r
    # Los campos de labor, alrededor del pueblo y a la salida de Arén: laderas suaves, no el monte.
    grupos = 0
    for x0, y0, r0, quiere in ((215, -760, 170, 6), (250, -560, 130, 3), (330, -90, 170, 3)):
        hechos = 0
        for _ in range(1500):
            if hechos >= quiere: break
            g, d = AZAR.uniform(0, 2 * math.pi), r0 * math.sqrt(AZAR.random())
            x, y = x0 + math.cos(g) * d, y0 + math.sin(g) * d
            if not sitio(x, y, 1.5) or not 0.12 < pende(x, y) < 0.42: continue
            n = bancales(x, y)
            tapias, hechos = tapias + n, hechos + (n > 0)
        grupos += hechos
    print(grupos, "grupos de bancales,", corrales, "corrales,", len(frutales), "frutales")
    for ancho, _, q in vias:
        for a, b in zip(q, q[1:]):
            for _ in range(int(math.dist(a, b) / 9 + AZAR.random())):
                k, lado = AZAR.random(), AZAR.choice((-1, 1))
                l, d = math.dist(a, b), AZAR.uniform(4, 22)
                x, y = a[0] + (b[0] - a[0]) * k - (b[1] - a[1]) / l * d * lado, a[1] + (b[1] - a[1]) * k + (b[0] - a[0]) / l * d * lado
                if math.dist((x, y), (205, -735)) > 110: rocas += roca(x, y)
    for clase, w, f, veces in (("almiar", 3.2, 3.2, 4), ("lena", 2.2, 0.9, 5), ("carro", 3.0, 1.5, 2), ("pozo", 1.6, 1.6, 1), ("gavilla", 1.2, 1.2, 8)):
        for _ in range(400):
            if veces == 0: break
            x, y = AZAR.uniform(100, 300), AZAR.uniform(-920, -540)
            if pende(x, y) < 0.3 and sitio(x, y, w * 0.75, 1.0):
                veces -= 1
                ocupado.append((x, y, w * 0.75 + 0.9))
                o.append(f"mueble {clase} {num(x)} {num(y + NORTE)} {w} {f} {AZAR.randrange(180)}")

    # ---- árboles: los que ya se veían y monte donde la ortofoto daba bosque o matorral ----
    # ---- los tres caminos: pretil donde cae la ladera, muro de piedra donde la corta, cercas de campo y guardarruedas ----
    del_pueblo = []
    for n in ("casco", "nuevo", None):
        for l in (DESTINO / (f"aren_real_{n}.inc" if n else "aren_bajo.inc")).read_text(encoding="utf-8").splitlines():
            p = l.split()
            if not p or p[0] not in ("mueble", "arbol", "tapia", "cerca", "ruina", "solar", "casa"): continue
            v = [float(q) for q in p[{"mueble": 2, "arbol": 1, "tapia": 2, "cerca": 2, "ruina": 3, "solar": 3, "casa": 4}[p[0]]:]]
            del_pueblo += [(v[0], v[1])] if p[0] in ("mueble", "arbol") else list(zip(v[::2], v[1::2]))
    def despejado(x, y, r): return en_mapa(x, y, 4) and all(distancia(c["p"], x, y) > r + 1 for c in casas) and al_rio(x, y) > 1 and (suelto(x, y) > 0 or all(math.dist((x, y), q) > r + 2 for q in del_pueblo))
    def bordea(q, ancho, cada, pretil, muro):
        """Muro seguido mientras el terreno caiga (pretil) o suba de golpe (contención); solo se corta para dejar un paso."""
        s, puestos_ = curva(q, 2), 0
        def pide(k, lado):
            a, b = s[k - 1], s[k + 1]
            l, sep = math.dist(a, b) or 1.0, ancho / 2 + (1.25 if ancho > 3 else 0.75)
            m = (s[k][0] - (b[1] - a[1]) / l * lado * sep, s[k][1] + (b[0] - a[0]) / l * lado * sep)
            sube = pisa(s[k][0] + (m[0] - s[k][0]) * 2.4, s[k][1] + (m[1] - s[k][1]) * 2.4) - pisa(*s[k])
            clase = 1 if sube < -1.0 else 2 if sube > 1.5 else 0
            return m, 0 if not clase or en_via(*m, 0.35) or en_calle(*m, 1.2) or not despejado(*m, 0.3) or not libre(*m, 0.3) else clase
        for lado in (-1, 1):
            tramo, clase, nuevos = [], 0, []
            for k in range(3, len(s) - 3):
                m, c = pide(k, lado)
                # Un bache de un par de metros no parte el muro; un cambio de verdad, sí.
                if clase and c != clase and k + 2 < len(s) - 3 and pide(k + 1, lado)[1] == clase and pide(k, lado)[1] == 0 and not en_via(*m, 0.35) and not en_calle(*m, 1.2) and despejado(*m, 0.3): c = clase
                if c == clase and c and len(tramo) * 2 < cada:
                    tramo.append(m)
                    continue
                if clase and len(tramo) >= 6: nuevos.append((clase, tramo))
                # Tras un tramo entero, un paso de cuatro metros.
                tramo, clase = ([m], c) if c and c != clase else ([], 0)
            if clase and len(tramo) >= 6: nuevos.append((clase, tramo))
            for clase, t in nuevos:
                o.append(f"tapia {num((pretil if clase == 1 else muro))} {puntos(t[:-1:2] + t[-1:])}")
                ocupado.extend((*v, 0.9) for v in t)
                puestos_ += 1
        return puestos_
    ladera = next(q for a, c, q in vias if a == 3.4 and any(math.dist(v, (556, 123)) < 3 for v in q))
    sendas = [q for a, c, q in vias if a == 2.2]
    pretiles = [bordea(ladera, 3.4, 44, 0.7, 1.05), sum(bordea(q, 2.2, 30, 0.6, 0.9) for q in sendas if len(q) > 3)]
    # En la carretera, guardarruedas en las curvas y a la entrada de cada puente.
    for ancho, clase, q in vias:
        if clase != 3: continue
        s = curva(q, 7)
        for k in range(2, len(s) - 2):
            a, b = s[k - 2], s[k + 2]
            dobla = abs((s[k][0] - a[0]) * (b[1] - s[k][1]) - (s[k][1] - a[1]) * (b[0] - s[k][0])) / 196
            for lado in (-1, 1):
                x, y = s[k][0] - (b[1] - a[1]) / math.dist(a, b) * lado * (ancho / 2 + 0.7), s[k][1] + (b[0] - a[0]) / math.dist(a, b) * lado * (ancho / 2 + 0.7)
                if (dobla > 0.12 or any(8 < math.dist(p[0], s[k]) < 26 for p in puentes)) and suelto(x, y) > 1 and not en_via(x, y, 0.4) and despejado(x, y, 0.3) and libre(x, y, 0.3): pega("malecon", x, y, 0.4, 0.4, 0, 0.5)
    # Junto al camino de la ladera, una fuente con su pila y dos casetas de pastor hundidas.
    for clase, x0, y0 in (("fuente", 372, -148), ("caseta", 436, -30), ("caseta", 318, -330)):
        for _ in range(600):
            x, y = x0 + AZAR.uniform(-45, 45), y0 + AZAR.uniform(-45, 45)
            d = min(a_segmento(x, y, a, b)[0] for a, b in zip(ladera, ladera[1:]))
            if not (3.6 < d < 6 if clase == "fuente" else 7 < d < 16) or pende(x, y) > 0.42 or not sitio(x, y, 1.6 if clase == "fuente" else 4.2): continue
            if clase == "fuente": pega("fuente", x, y, 2.0, 2.0, 0, 1.6)
            else:
                g = AZAR.uniform(0, math.pi)
                e = [(x + math.cos(g) * a * 2.6 - math.sin(g) * b * 2.0, y + math.sin(g) * a * 2.6 + math.cos(g) * b * 2.0) for a, b in ((-0.3, 1), (-1, 1), (-1, -1), (1, -1), (1, 0.4))]
                o.extend(f"ruina {num(AZAR.uniform(0.9, 2.3))} 0.5 {puntos(v)}" for v in zip(e, e[1:]))
                ocupado.append((x, y, 4.4))
            break
    # Las dos bocas de cada puente, con su pretil.
    for (x, y), ancho, r_ in puentes:
        k = barranco.index(r_)
        a, b = barranco[max(0, k - 2)], barranco[min(len(barranco) - 1, k + 2)]
        l = math.dist(a[:2], b[:2])
        ux, uy = (b[0] - a[0]) / l, (b[1] - a[1]) / l
        for s in (-1, 1):
            m = (r_[0] + ux * s * (ancho / 2 + 1.3), r_[1] + uy * s * (ancho / 2 + 1.3))
            o.append(f"mueble boveda {num(m[0])} {num(m[1] + NORTE)} 7.6 0.6 {num(math.degrees(math.atan2(uy, ux)) + 90)}")
            o.append(f"tapia 0.7 {puntos([(m[0] - uy * e, m[1] + ux * e) for e in (-3.8, 3.8)])}")
    # Bloques y cantos en la grava, fuera del agua.
    for k, q in enumerate(barranco):
        if suelto(q[4], q[5]) < 8 or not en_mapa(q[4], q[5], 6) or AZAR.random() > 0.3: continue
        g, d = AZAR.uniform(0, 6.28), AZAR.uniform(0.3, 1.1) * q[6]
        x, y, w = q[4] + math.cos(g) * d, q[5] + math.sin(g) * d, AZAR.uniform(0.7, 1.9)
        if math.dist((x, y), q[:2]) > q[2] + w * 0.6 and not en_via(x, y, 2) and libre(x, y, w * 0.6): pega("roca", x, y, num(w), num(w * AZAR.uniform(0.6, 0.9)), AZAR.randrange(180), w * 0.75)
    copas = {}
    def planta(x, y, r, hueco):
        a, b = int(x // 8), int(y // 8)
        if any(math.dist((x, y), q) < hueco for i in (-1, 0, 1) for j in (-1, 0, 1) for q in copas.get((a + i, b + j), ())) or not sitio(x, y, 0.8, 2.0): return
        copas.setdefault((a, b), []).append((x, y))
        o.append(f"arbol {num(x)} {num(y + NORTE)} {num(r)}")
    for l in (AREN / "afueras.txt").read_text(encoding="utf-8").splitlines():
        p = l.split()
        if p and p[0] == "arbol" and en_mapa(float(p[1]), float(p[2]), 4) and suelto(float(p[1]), float(p[2])) > 4: planta(float(p[1]), float(p[2]), float(p[3]), 3.4)
    for x, y in frutales: planta(x, y, AZAR.uniform(0.95, 1.35), 3.4)
    # Soto a los dos lados del agua y setos en las lindes de la carretera y entre las casas.
    for q in barranco:
        for lado in (-1, 1):
            d, g = q[6] + AZAR.uniform(1.4, 8), AZAR.uniform(0, 6.28)
            planta(q[4] + math.cos(g) * d, q[5] + math.sin(g) * d, AZAR.uniform(1.7, 2.6) if AZAR.random() < 0.55 else AZAR.uniform(0.45, 0.75), 3.0)
    for ancho, clase, q in vias:
        for x0, y0 in curva(q, 5):
            if clase == 3 and AZAR.random() < 0.34 or y0 < -560 and x0 < 330 and AZAR.random() < 0.5:
                g, d = AZAR.uniform(0, 6.28), ancho / 2 + AZAR.uniform(1.6, 6)
                planta(x0 + math.cos(g) * d, y0 + math.sin(g) * d, AZAR.uniform(1.5, 2.5) if AZAR.random() < 0.5 else AZAR.uniform(0.45, 0.78), 2.6)
    for c in casas:
        if c["p"][0][1] > 0: continue
        for _ in range(26):
            g, d = AZAR.uniform(0, 6.28), AZAR.uniform(6, 34)
            planta(c["p"][0][0] + math.cos(g) * d, c["p"][0][1] + math.sin(g) * d, AZAR.uniform(1.4, 2.4) if AZAR.random() < 0.6 else AZAR.uniform(0.45, 0.78), 3.0)
    for _ in range(101000):
        x, y = AZAR.uniform(4, GRANDE - 4), AZAR.uniform(-NORTE + 4, SUR - 4)
        if suelto(x, y) < 4: continue
        c = cubierta(x, y)
        # Las cárcavas de marga del este del pueblo están peladas.
        if x > 270 and y < -230 and pende(x, y) > 0.42: continue
        if AZAR.random() < (0.6 if c == 3 else 0.07 if c == 0 else 0.03 if c == 1 else 0.01): planta(x, y, AZAR.uniform(0.9, 1.5) if AZAR.random() < 0.4 else AZAR.uniform(1.4, 2.7), 3.3 if c == 3 else 4.0)

    PASAJE.parent.mkdir(parents=True, exist_ok=True)
    paso = ["cotas " + " ".join(f"{v:.2f}" for v in f) for f in suelo] + ["firme " + "".join(map(str, f)) for f in firme]
    paso += ["arroyo " + " ".join(f"{num(q[0])} {num(q[1])} {num(q[2])} {num(q[3])} {num(q[4])} {num(q[5])} {num(q[6])}" for q in r_) for r_ in (barranco, noguera)]
    PASAJE.write_text("\n".join(paso) + "\n", encoding="utf-8", newline="\n")
    pinta = ["# Eje de las carreteras pintadas, en coordenadas del mapa del pueblo: ancho x y x y... Lo escribe tools/aren_norte.py. A-2614: © colaboradores de OpenStreetMap, ODbL. N-230: a ojo."]
    pinta += [" ".join(["8.4"] + [num(v) for p in curva(vias[nacional][2], 3) for v in p])]
    for e in osm:
        if e.get("tags", {}).get("ref") == "A-2614":
            q = [v for v in curva([aqui(g["lat"], g["lon"]) for g in e["geometry"]], 3) if v[1] > -NORTE - 20]
            pinta.append(" ".join(["6"] + [num(v) for p in q for v in p]))
    (AREN / "rayas.txt").write_text("\n".join(pinta) + "\n", encoding="utf-8", newline="\n")
    cab = ["# Generado por tools/aren_norte.py: no editar a mano. Al norte y al este del pueblo de Arén: Sobrecastell, la ladera y la nacional.",
           "# Casas y caminos: © colaboradores de OpenStreetMap, ODbL. Alturas, usos, tapias, rocas y muebles, inventados o a ojo."]
    (DESTINO / "aren_norte.inc").write_text("\n".join(cab + o) + "\n", encoding="utf-8", newline="\n")
    print(len(puentes), "puentes,", pretiles, "pretiles,", len(casas), "casas,", len(hueca), "abiertas,", tapias, "tapias,", rocas, "rocas,", sum(map(len, copas.values())), "árboles")


if __name__ == "__main__": main()
