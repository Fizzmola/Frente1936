"""Llena la parte baja de Arén: cultivos, dos campamentos, puestos de sacos y escombros al pie de las casas.

Uso: python tools/aren_bajo.py   (solo biblioteca estándar; siempre da el mismo resultado)

Lee los .inc de Arén y escribe aren_bajo.inc. Todo lo que coloca es INVENTADO: no hay fuente de qué se cultivaba en cada
parcela ni de campamentos en Arén. No pisa calles, caminos, casas ni tapias y deja libres las banderas y las apariciones.
"""
import math
import random
from pathlib import Path

D = Path(__file__).resolve().parents[1] / "game/Assets/StreamingAssets/Scenarios"
ANCHO, ALTO = 1130, 890
SECTORES = [(205, 205), (309, 281), (346, 409), (606, 425), (761, 492), (895, 601), (1073, 872), (291, 53)]
APARICIONES = [(1112, 780), (960, 700), (1010, 720), (985, 695), (800, 540), (745, 500), (720, 490), (490, 425), (470, 440)]

azar = random.Random(19360)
cotas, firme, casas, tapias, muebles, arboles = [], [], [], [], [], []


def lee(nombre):
    for linea in (D / nombre).read_text(encoding="utf-8-sig").splitlines():
        w = linea.split()
        if not w or w[0] == "#":
            continue
        if w[0] == "cotas":
            cotas.append([int(v) / 10 for v in w[1:]])
        elif w[0] == "firme":
            fila = bytearray()
            for n, c in zip(w[1::2], w[2::2]):
                fila += bytes([int(c)]) * int(n)
            firme.append(fila)
        elif w[0] in ("solar", "casa", "soportal", "pasadizo"):
            v = [float(q) for q in w[3:] if "@" not in q]
            casas.append((w[0], list(zip(v[::2], v[1::2]))))
        elif w[0] in ("tapia", "cerca", "ruina", "cortado"):
            v = [float(q) for q in w[{"cortado": 1, "ruina": 3}.get(w[0], 2):]]
            tapias.append(list(zip(v[::2], v[1::2])))
        elif w[0] == "mueble":
            muebles.append((float(w[2]), float(w[3]), max(float(w[4]), float(w[5]))))
        elif w[0] == "arbol":
            arboles.append(tuple(float(q) for q in w[1:4]))


for archivo in ("aren_real_relieve.inc", "aren_real_casco.inc", "aren_real_nuevo.inc"):
    lee(archivo)


def suelo(x, y):
    i, j = min(max(x / 2, 0), ANCHO // 2 - 0.001), min(max(y / 2, 0), ALTO // 2 - 0.001)
    a, b = int(i), int(j)
    u, v = i - a, j - b
    return (cotas[b][a] * (1 - u) + cotas[b][a + 1] * u) * (1 - v) + (cotas[b + 1][a] * (1 - u) + cotas[b + 1][a + 1] * u) * v


ocupado = [bytearray(ANCHO) for _ in range(ALTO)]


def mancha(x, y, r):
    for j in range(max(0, int(y - r)), min(ALTO, int(y + r) + 1)):
        for i in range(max(0, int(x - r)), min(ANCHO, int(x + r) + 1)):
            if (i + 0.5 - x) ** 2 + (j + 0.5 - y) ** 2 <= r * r:
                ocupado[j][i] = 1


def raya(a, b, r):
    n = max(1, int(math.dist(a, b) / max(1.0, r * 0.6)))
    for k in range(n + 1):
        mancha(a[0] + (b[0] - a[0]) * k / n, a[1] + (b[1] - a[1]) * k / n, r)


def dentro(p, x, y):
    si = False
    for (ax, ay), (bx, by) in zip(p, p[1:] + p[:1]):
        if (ay > y) != (by > y) and x < (bx - ax) * (y - ay) / (by - ay) + ax:
            si = not si
    return si


for y in range(ALTO):
    for x in range(ANCHO):
        if firme[y][x] and (x + y) % 2 == 0:
            mancha(x, y, 2.6)
for _, p in casas:
    for a, b in zip(p, p[1:] + p[:1]):
        raya(a, b, 5)
    for y in range(int(min(q[1] for q in p)), int(max(q[1] for q in p)) + 1):
        for x in range(int(min(q[0] for q in p)), int(max(q[0] for q in p)) + 1):
            if 0 <= x < ANCHO and 0 <= y < ALTO and dentro(p, x, y):
                ocupado[y][x] = 1
for t in tapias:
    for a, b in zip(t, t[1:]):
        raya(a, b, 2.2)
for x, y, r in muebles:
    mancha(x, y, r / 2 + 2)
troncos = [t for t in arboles if t[2] >= 0.8]


def n(v):
    return f"{v:.2f}".rstrip("0").rstrip(".")


salida = []


def mueble(clase, x, y, ancho, fondo, giro):
    salida.append(f"mueble {clase} {n(x)} {n(y)} {n(ancho)} {n(fondo)} {n((giro + 180) % 360 - 180)}")


def al_mapa(x, y, giro, a, b):
    """a, a lo largo; b, a lo ancho. El giro es el de los muebles: sentido horario con el norte arriba."""
    g = math.radians(giro)
    return x + math.cos(g) * a - math.sin(g) * b, y + math.sin(g) * a + math.cos(g) * b


def cabe(x, y, ancho, fondo, giro, margen, copas):
    a = -ancho / 2 - margen
    while a <= ancho / 2 + margen:
        b = -fondo / 2 - margen
        while b <= fondo / 2 + margen:
            px, py = al_mapa(x, y, giro, a, b)
            if not (6 < px < ANCHO - 6 and 6 < py < ALTO - 6) or ocupado[int(py)][int(px)]:
                return False
            b += 1.5
        a += 1.5
    g, tope = math.radians(giro), 0
    for tx, ty, _ in troncos:
        dx, dy = tx - x, ty - y
        if abs(dx * math.cos(g) + dy * math.sin(g)) < ancho / 2 and abs(dy * math.cos(g) - dx * math.sin(g)) < fondo / 2:
            tope += 1
            if tope > copas:
                return False
    return True


def reserva(x, y, ancho, fondo, giro, margen):
    a = -ancho / 2 - margen
    while a <= ancho / 2 + margen:
        b = -fondo / 2 - margen
        while b <= fondo / 2 + margen:
            px, py = al_mapa(x, y, giro, a, b)
            if 0 <= px < ANCHO and 0 <= py < ALTO:
                ocupado[int(py)][int(px)] = 1
            b += 0.7
        a += 0.7


def pendiente(x, y, r):
    return (suelo(x + r, y) - suelo(x - r, y)) / (2 * r), (suelo(x, y + r) - suelo(x, y - r)) / (2 * r)


def lejos(x, y, r):
    return all(math.dist((x, y), q) > r for q in SECTORES + APARICIONES)


# ---- campamentos -------------------------------------------------------------
campos_ = []
candidatos = []
for y in range(545, 850, 5):
    for x in range(440, 1040, 5):
        if not lejos(x, y, 42):
            continue
        gx, gy = pendiente(x, y, 16)
        candidatos.append((math.hypot(gx, gy), x, y, math.degrees(math.atan2(gx, -gy))))
campamentos = []
for cuesta, x, y, giro in sorted(candidatos):
    if len(campamentos) == 2:
        break
    if all(math.dist((x, y), c[:2]) > 230 for c in campamentos) and cabe(x, y, 44, 32, giro, 1, 0):
        campamentos.append((x, y, giro, cuesta))
for x, y, giro, _ in campamentos:
    def pon(clase, a, b, ancho, fondo, g=0.0):
        mueble(clase, *al_mapa(x, y, giro, a, b), ancho, fondo, giro + g + (azar.uniform(-4, 4) if clase != "sacos" else 0))
    # Dos filas de tiendas con las bocas a una calle central de 9 m; la grande, de mando, al fondo.
    for k in range(4):
        for lado in (-1, 1):
            pon("tienda", -13 + k * 7.5, lado * 7.6, 4.4, 3.2, 90 if lado < 0 else -90)
    pon("tienda", 18, 0, 5.8, 4.4, 180)
    for a in (-9.2, 5.8):
        pon("hoguera", a, 0, 1.3, 1.3)
        pon("banco", a, 2.3, 1.7, 0.4)
        pon("banco", a, -2.3, 1.7, 0.4)
    pon("cajas", 16, 6.2, 2.4, 1.3)
    pon("cajas", 16.5, -6.4, 2.4, 1.3, 90)
    pon("cajas", -18.5, 2.8, 2.0, 1.2, 20)
    pon("lena", -2, 12.4, 1.8, 0.7)
    pon("carro", -19, -7, 2.8, 1.3, 35)
    pon("tonel", 12.8, 6.4, 0.8, 0.8)
    pon("tonel", 12.6, -6.2, 0.8, 0.8)
    # Puestos de sacos en las cuatro esquinas, con los pasos abiertos.
    for a, b in ((-21, -14.5), (21, -14.5), (-21, 14.5), (21, 14.5)):
        pon("sacos", a, b, 3.6, 0.8)
        pon("sacos", a + math.copysign(2.0, a), b - math.copysign(2.0, b), 3.0, 0.8, 90)
    reserva(x, y, 48, 36, giro, 1)

# ---- puestos de sacos junto a las banderas de abajo ----------------------------
puestos = 0
for sx, sy in SECTORES[3:7]:
    base = azar.uniform(0, 360)
    hechos = 0
    for k in range(48):
        g = math.radians(base + k * 27.5)
        r = 19 + k % 5 * 2.5
        x, y = sx + math.cos(g) * r, sy + math.sin(g) * r
        giro = math.degrees(g) + 90
        if hechos < 4 and cabe(x, y, 4, 3, giro, 0.6, 0) and all(math.dist((x, y), q) > 14 for q in APARICIONES):
            mueble("sacos", x, y, 3.6, 0.8, giro)
            if hechos % 2 == 0:
                mueble("cajas", *al_mapa(x, y, giro, 0.6, -1.5), 1.6, 1.0, giro + 8)
            reserva(x, y, 10, 10, giro, 2)
            hechos += 1
            puestos += 1

# ---- cultivos ------------------------------------------------------------------
cuenta = {}
bandas = [(430, 1100, 455, 875), (12, 330, 380, 500), (120, 330, 590, 860)]
for ancho, fondo, tope in ((58, 40, 18), (46, 32, 22), (34, 24, 30), (24, 17, 36)):
    puestas = 0
    for _ in range(5000):
        if puestas >= tope:
            break
        x0, x1, y0, y1 = bandas[0] if azar.random() < 0.8 else azar.choice(bandas[1:])
        x, y = azar.uniform(x0, x1), azar.uniform(y0, y1)
        if ocupado[int(y)][int(x)]:
            continue
        gx, gy = pendiente(x, y, 14)
        if math.hypot(gx, gy) > 0.34:
            continue
        # Las hileras siguen la curva de nivel.
        giro = math.degrees(math.atan2(gx, -gy)) if math.hypot(gx, gy) > 0.02 else 12.0
        if not cabe(x, y, ancho, fondo, giro, 1.5, 3):
            continue
        suerte = azar.random()
        clase = ("huerta" if suerte < 0.6 else "vinedo" if suerte < 0.8 else "frutales") if ancho <= 24 else \
                "trigo" if suerte < 0.36 else "vinedo" if suerte < 0.62 else "frutales" if suerte < 0.82 else "barbecho"
        cuenta[clase] = cuenta.get(clase, 0) + 1
        puestas += 1
        mueble("barbecho" if clase == "frutales" else clase, x, y, ancho, fondo, giro)
        if clase == "frutales":
            a = -ancho / 2 + 3
            while a < ancho / 2 - 2:
                b = -fondo / 2 + 3
                while b < fondo / 2 - 2:
                    if azar.random() < 0.92:
                        px, py = al_mapa(x, y, giro, a + azar.uniform(-0.4, 0.4), b + azar.uniform(-0.4, 0.4))
                        salida.append(f"arbol {n(px)} {n(py)} {n(azar.uniform(1.2, 1.65))}")
                    b += 6.5
                a += 6.5
        if clase == "trigo":
            for k in range(4):
                mueble("gavilla", *al_mapa(x, y, giro, -ancho / 2 + 5 + k * 3.2, fondo / 2 + 1.4), 0.7, 0.7, azar.uniform(0, 90))
            if azar.random() < 0.5:
                mueble("almiar", *al_mapa(x, y, giro, ancho / 2 - 4, fondo / 2 + 2.6), 2.8, 2.8, azar.uniform(0, 90))
        if clase == "huerta":
            mueble("espantajo", *al_mapa(x, y, giro, 1.0, 0.5), 0.4, 0.4, azar.uniform(0, 360))
            if azar.random() < 0.4:
                mueble("pozo", *al_mapa(x, y, giro, ancho / 2 + 2.2, 0), 1.7, 1.7, giro)
        # Ribazo de piedra seca en el borde de abajo, con portillos cada 13 m: da cobertura donde no la había.
        if azar.random() < 0.55:
            a = -ancho / 2
            while a + 9 < ancho / 2:
                p, q = al_mapa(x, y, giro, a, -fondo / 2 - 1.2), al_mapa(x, y, giro, a + 9.5, -fondo / 2 - 1.2)
                salida.append(f"tapia 0.6 {n(p[0])} {n(p[1])} {n(q[0])} {n(q[1])}")
                a += 13
        # Linde: seto de matas con algún árbol suelto en dos o tres de los lados.
        esquinas = [(-1, -1), (1, -1), (1, 1), (-1, 1)]
        for k in range(4):
            if azar.random() < 0.35:
                continue
            (a0, b0), (a1, b1) = esquinas[k], esquinas[(k + 1) % 4]
            largo = ancho if k % 2 == 0 else fondo
            for paso in range(int(largo / 2.6)):
                f = (paso + 0.5) / int(largo / 2.6)
                if azar.random() < 0.35:
                    continue
                px, py = al_mapa(x, y, giro, (a0 + (a1 - a0) * f) * (ancho / 2 + 2.3) + azar.uniform(-0.7, 0.7), (b0 + (b1 - b0) * f) * (fondo / 2 + 2.3) + azar.uniform(-0.7, 0.7))
                if not (6 < px < ANCHO - 6 and 6 < py < ALTO - 6) or ocupado[int(py)][int(px)]:
                    continue
                salida.append(f"arbol {n(px)} {n(py)} {n(azar.uniform(1.4, 2.4) if azar.random() < 0.09 else azar.uniform(0.45, 0.78))}")
        reserva(x, y, ancho, fondo, giro, 3)

# ---- escombros al pie de las casas -----------------------------------------------
montones = []
bordes = [(a, b, p) for clase, p in casas if clase == "solar" for a, b in zip(p, p[1:] + p[:1]) if math.dist(a, b) > 4.5]
azar.shuffle(bordes)
for a, b, p in bordes:
    if len(montones) >= 80:
        break
    k = azar.uniform(0.3, 0.7)
    mx, my, largo = a[0] + (b[0] - a[0]) * k, a[1] + (b[1] - a[1]) * k, math.dist(a, b)
    nx, ny = (b[1] - a[1]) / largo, (a[0] - b[0]) / largo
    if dentro(p, mx + nx * 0.5, my + ny * 0.5):
        nx, ny = -nx, -ny
    x, y = mx + nx * 0.75, my + ny * 0.75
    if not (8 < x < ANCHO - 8 and 8 < y < ALTO - 8) or not firme[int(y)][int(x)] or any(dentro(q, x, y) for _, q in casas) or any(math.dist((x, y), m) < 16 for m in montones):
        continue
    montones.append((x, y))
    mueble("escombros", x, y, azar.uniform(1.8, 3.2), azar.uniform(1.0, 1.4), math.degrees(math.atan2(b[1] - a[1], b[0] - a[0])))

orden = {"tapia": 0, "mueble": 1, "arbol": 2}
salida.sort(key=lambda s: orden[s.split()[0]])
with open(D / "aren_bajo.inc", "w", encoding="utf8", newline="\n") as o:
    o.write("# Generado por tools/aren_bajo.py: no editar a mano.\n# Cultivos, campamentos, puestos de sacos y escombros: inventados, sin fuente histórica.\n" + "\n".join(salida) + "\n")
print("campamentos", [(x, y, round(g), f"pendiente {c:.2f}") for x, y, g, c in campamentos])
print("puestos", puestos, "cultivos", cuenta, "escombros", len(montones), "líneas", len(salida))
