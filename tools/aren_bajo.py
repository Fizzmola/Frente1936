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
# Uno en una hoja sin sembrar de la vega, junto al camino que la cruza; otro al lado de la carretera nacional.
campamentos = [(x, y, giro, math.hypot(*pendiente(x, y, 16))) for x, y, giro in ((838, 728, 23), (1035, 825, -25))]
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
# Una vega continua: cada pago va de un camino a otro y se reparte en hojas y parcelas que comparten linde.
# U es la linde de arriba y L la de abajo, las dos de oeste a este; t avanza a lo largo y s de U a L.
MARGEN, HUECO = 0.8, 0.018
cuenta = {}


def en_linea(p, f):
    largos = [math.dist(a, b) for a, b in zip(p, p[1:])]
    queda = f * sum(largos)
    for k, l in enumerate(largos):
        if queda <= l or k == len(largos) - 1:
            q = queda / l
            return p[k][0] + (p[k + 1][0] - p[k][0]) * q, p[k][1] + (p[k + 1][1] - p[k][1]) * q
        queda -= l


def punto(pago, t, s):
    a, b = en_linea(pago["U"], t), en_linea(pago["L"], t)
    return a[0] + (b[0] - a[0]) * s, a[1] + (b[1] - a[1]) * s


def mezcla(q, fx, fy):
    a = [q[0][i] + (q[1][i] - q[0][i]) * fx for i in (0, 1)]
    b = [q[3][i] + (q[2][i] - q[3][i]) * fx for i in (0, 1)]
    return a[0] + (b[0] - a[0]) * fy, a[1] + (b[1] - a[1]) * fy


def medidas(q):
    return (math.dist(q[0], q[1]) + math.dist(q[3], q[2])) / 2, (math.dist(q[0], q[3]) + math.dist(q[1], q[2])) / 2


def encoge(q, m):
    w, d = medidas(q)
    x, y = m / w, m / d
    return [mezcla(q, x, y), mezcla(q, 1 - x, y), mezcla(q, 1 - x, 1 - y), mezcla(q, x, 1 - y)]


def convexa(q):
    return all((q[(k + 1) % 4][0] - q[k][0]) * (q[(k + 2) % 4][1] - q[(k + 1) % 4][1]) - (q[(k + 1) % 4][1] - q[k][1]) * (q[(k + 2) % 4][0] - q[(k + 1) % 4][0]) > 0.1 for k in range(4))


def libre(q):
    w, d = medidas(q)
    na, nb = max(2, int(w / 1.5)), max(2, int(d / 1.5))
    for a in range(na + 1):
        for b in range(nb + 1):
            x, y = mezcla(q, a / na, b / nb)
            if not (4 < x < ANCHO - 4 and 4 < y < ALTO - 4) or ocupado[int(y)][int(x)]:
                return False
    return True


def en_parcela(q, x, y):
    return dentro(q, x, y)


def parcela(clase, q):
    salida.append(f"parcela {clase} " + " ".join(f"{n(x)} {n(y)}" for x, y in q))


def camino(pago, desde, hasta, fijo, a_lo_largo):
    """Camino de carro de 3,2 m siguiendo t (a lo largo) o s."""
    largo = 0
    paso = lambda f: punto(pago, f, fijo) if a_lo_largo else punto(pago, fijo, f)
    trozos = 10
    p = [paso(desde + (hasta - desde) * k / trozos) for k in range(trozos + 1)]
    lados = []
    for k in range(trozos + 1):
        a, b = p[max(0, k - 1)], p[min(trozos, k + 1)]
        l = math.dist(a, b)
        nx, ny = -(b[1] - a[1]) / l * 1.6, (b[0] - a[0]) / l * 1.6
        lados.append(((p[k][0] - nx, p[k][1] - ny), (p[k][0] + nx, p[k][1] + ny)))
    for k in range(trozos):
        q = [lados[k][0], lados[k + 1][0], lados[k + 1][1], lados[k][1]]
        medio = p[k][0] / 2 + p[k + 1][0] / 2, p[k][1] / 2 + p[k + 1][1] / 2
        if convexa(q) and math.hypot(*pendiente(*medio, 5)) < 0.36 and all(6 < x < ANCHO - 6 and 6 < y < ALTO - 6 for x, y in q) and not any(dentro(c, *medio) for _, c in casas):
            parcela("camino", q)


# hojas: tramos de s; tras cada una de "sendas" corre un camino. bloques: caminos que cruzan de U a L.
PAGOS = [
    dict(nombre="Vega", U=[(574, 503), (600, 511), (690, 531), (745, 547), (800, 569), (850, 590), (885, 607), (938, 652)], L=[(505, 783), (600, 823), (650, 847), (712, 879), (838, 879)],
         hojas=[0, .17, .34, .52, .69, .85, 1], sendas=(.34, .69), bloques=[0, .33, .67, 1], huertas=lambda t, s: s < .2 and (t < .36 or t > .8)),
    dict(nombre="Ejido", U=[(447, 584), (505, 572), (560, 557)], L=[(448, 758), (492, 777)],
         hojas=[0, .18, .4], sendas=(.18,), bloques=[0, 1], huertas=lambda t, s: s < .2),
    dict(nombre="Granja", U=[(1003, 547), (1045, 566), (1090, 590), (1122, 600)], L=[(985, 663), (1003, 682), (1045, 710), (1074, 748), (1091, 792)],
         hojas=[0, .3, .62, 1], sendas=(.3,), bloques=[0, .5, 1], huertas=lambda t, s: s < .2 and t < .5),
]
fallos = []
puestas = []
lotes = []
for pago in PAGOS:
    for s in pago["sendas"]:
        camino(pago, 0, 1, s, True)
    for t in pago["bloques"][1:-1]:
        camino(pago, -0.02, 1.02, t, False)
    for fila, (s0, s1) in enumerate(zip(pago["hojas"], pago["hojas"][1:])):
        a0, a1 = s0 + (HUECO / 2 if s0 in pago["sendas"] else 0), s1 - (HUECO / 2 if s1 in pago["sendas"] else 0)
        anterior = ""
        for t0, t1 in zip(pago["bloques"], pago["bloques"][1:]):
            b0, b1 = t0 + (.008 if t0 > 0 else 0), t1 - (.008 if t1 < 1 else 0)
            largo = math.dist(punto(pago, b0, (a0 + a1) / 2), punto(pago, b1, (a0 + a1) / 2))
            huerta = pago["huertas"]((b0 + b1) / 2, (a0 + a1) / 2)
            # Cortes desiguales, como los de una vega repartida por herencias.
            cuantas = max(1, round(largo / (20 if huerta else 41)))
            pesos = [azar.uniform(.72, 1.35) for _ in range(cuantas)]
            cortes = [b0]
            for q in pesos:
                cortes.append(cortes[-1] + (b1 - b0) * q / sum(pesos))
            for c0, c1 in zip(cortes, cortes[1:]):
                q = hecho = None
                # Si toca una casa, una tapia o la calle, se recorta por el lado que estorba.
                for r0, r1, k0, k1 in [(a, b, c, d) for z in range(5) for a in range(z + 1) for b in range(z + 1 - a) for c in range(z + 1 - a - b) for d in [z - a - b - c]]:
                    h, g = (a1 - a0) * .16, (c1 - c0) * .16
                    q = [punto(pago, c0 + g * k0, a0 + h * r0), punto(pago, c1 - g * k1, a0 + h * r0), punto(pago, c1 - g * k1, a1 - h * r1), punto(pago, c0 + g * k0, a1 - h * r1)]
                    q = encoge(q, MARGEN)
                    if convexa(q) and libre(q):
                        hecho = q
                        break
                centro = mezcla(q, .5, .5)
                cuesta = max(math.hypot(*pendiente(*mezcla(q, x, y), 6)) for x in (.2, .8) for y in (.2, .8))
                copas = sum(en_parcela(q, tx, ty) for tx, ty, _ in troncos)
                w, d = medidas(q)
                if not hecho or cuesta > .34 or copas > 9 or min(w, d) < 9:
                    fallos.append((pago["nombre"], round(centro[0]), round(centro[1]), "tapado" if not hecho else f"cuesta {cuesta:.2f} arboles {copas}"))
                    anterior = ""
                    continue
                opciones = ["huerta"] if huerta else ["frutales", "vinedo", "frutales"] if cuesta > .17 or copas > 3 else ["trigo", "trigo", "vinedo", "barbecho", "trigo", "frutales"]
                clase = azar.choice([o for o in opciones if o != anterior] or opciones)
                anterior = clase
                cuenta[clase] = cuenta.get(clase, 0) + 1
                inicio = len(salida)
                # Las hileras van a lo largo de la parcela.
                r = q if w >= d else [q[1], q[2], q[3], q[0]]
                w, d = max(w, d), min(w, d)
                parcela("barbecho" if clase == "frutales" else clase, r)
                puestas.append(r)
                if clase == "frutales":
                    na, nb = max(1, round((w - 4) / 6.5)), max(1, round((d - 3) / 6.5))
                    for a in range(na):
                        for b in range(nb):
                            if azar.random() < .94:
                                px, py = mezcla(r, (a + .5) / na, (b + .5) / nb)
                                salida.append(f"arbol {n(px + azar.uniform(-.3, .3))} {n(py + azar.uniform(-.3, .3))} {n(azar.uniform(1.2, 1.65))}")
                if clase == "trigo":
                    for k in range(4):
                        mueble("gavilla", *mezcla(r, (4 + k * 2.6) / w, 1.6 / d), .7, .7, azar.uniform(0, 90))
                    if azar.random() < .3:
                        mueble("almiar", *mezcla(r, 1 - 4 / w, 1 - 4 / d), 2.8, 2.8, azar.uniform(0, 90))
                if clase == "huerta":
                    if azar.random() < .5:
                        mueble("espantajo", *mezcla(r, .5, .5), .4, .4, azar.uniform(0, 360))
                    if azar.random() < .35:
                        mueble("pozo", *mezcla(r, 1 - 3 / w, 3 / d), 1.7, 1.7, 0)
                # Lindes: solo en dos lados, para que cada una la ponga una parcela y no haya dobles.
                fuera = encoge(q, -MARGEN)
                for a, b, suerte in ((fuera[3], fuera[2], azar.random()), (fuera[1], fuera[2], azar.random())):
                    l = math.dist(a, b)
                    if suerte < .3:
                        # Pared de piedra seca con portillos: cobertura sin cerrar el paso.
                        k = 2.5
                        while k + 8 < l:
                            p0, p1 = (a[0] + (b[0] - a[0]) * k / l, a[1] + (b[1] - a[1]) * k / l), (a[0] + (b[0] - a[0]) * (k + 8) / l, a[1] + (b[1] - a[1]) * (k + 8) / l)
                            salida.append(f"tapia 0.6 {n(p0[0])} {n(p0[1])} {n(p1[0])} {n(p1[1])}")
                            k += 12
                    elif suerte < .62:
                        for k in range(1, int(l / 2.4)):
                            if azar.random() < .7:
                                f = k * 2.4 / l
                                salida.append(f"arbol {n(a[0] + (b[0] - a[0]) * f + azar.uniform(-.3, .3))} {n(a[1] + (b[1] - a[1]) * f + azar.uniform(-.3, .3))} {n(azar.uniform(1.6, 2.3) if azar.random() < .07 else azar.uniform(.45, .72))}")
                lotes.append((q, clase, salida[inicio:]))
                del salida[inicio:]


def junto(p, q):
    """Dos parcelas se tocan si sus lindes distan menos que un camino."""
    return min(math.dist(mezcla(p, *a), mezcla(q, *b)) for a in BORDE for b in BORDE) < 9


# Ninguna parcela suelta: solo quedan las que forman un pago de cinco o más.
BORDE = [(k / 4, e) for k in range(5) for e in (0, 1)] + [(e, k / 4) for k in range(1, 4) for e in (0, 1)]
faltan, cuenta, grupos = list(range(len(lotes))), {}, []
while faltan:
    grupo = [faltan.pop(0)]
    for g in grupo:
        for k in [k for k in faltan if junto(lotes[g][0], lotes[k][0])]:
            faltan.remove(k)
            grupo.append(k)
    if len(grupo) < 5:
        continue
    grupos.append(len(grupo))
    for g in grupo:
        salida += lotes[g][2]
        cuenta[lotes[g][1]] = cuenta.get(lotes[g][1], 0) + 1
print("pagos", grupos)
print("sin cultivar:", *fallos, sep="\n  ")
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

orden = {"tapia": 0, "parcela": 1, "mueble": 2, "arbol": 3}
salida.sort(key=lambda s: orden[s.split()[0]])
with open(D / "aren_bajo.inc", "w", encoding="utf8", newline="\n") as o:
    o.write("# Generado por tools/aren_bajo.py: no editar a mano.\n# Cultivos, campamentos, puestos de sacos y escombros: inventados, sin fuente histórica.\n" + "\n".join(salida) + "\n")
print("campamentos", [(x, y, round(g), f"pendiente {c:.2f}") for x, y, g, c in campamentos])
print("puestos", puestos, "cultivos", cuenta, "escombros", len(montones), "líneas", len(salida))
