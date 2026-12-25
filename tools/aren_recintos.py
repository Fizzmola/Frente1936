"""Cementerio, polideportivo y fuente vieja de Arén: escribe aren_cementerio.inc, aren_polideportivo.inc y aren_fuente.inc.

El Catastro da el cementerio y el recinto de la piscina como un solo edificio cada uno, y salían dos bloques macizos con tejado.
Aquí se quitan del casco, con los trastos y árboles que les caían encima, y se levanta lo que hay dentro. Contornos:
© colaboradores de OpenStreetMap, ODbL. Lo de dentro (nichos, sepulturas, cipreses, gradas) está puesto a ojo.

    python tools/aren_recintos.py
"""
import math
import pathlib
import random

D = pathlib.Path(__file__).resolve().parent.parent / "game/Assets/StreamingAssets/Scenarios"
CEMENTERIO = [(852.2, 480.6), (897, 498.8), (885, 530), (840.3, 510.8)]
PISTA = [(795.5, 499.2), (822.1, 467.2), (837.7, 480.1), (811.1, 512.1)]
RECINTO = [(787.2, 464), (807.4, 479.7), (819.5, 464.1), (843.8, 481.1), (817.7, 519), (799.8, 506.7), (796.1, 512), (792.7, 509.7), (790, 513.5), (767.2, 497.7), (764.5, 489.1)]
GRANDE = [(777.3, 488.6), (789.6, 474.3), (796.7, 480.3), (784.3, 494.7)]
CHICA = [(772.8, 494.3), (775.8, 496.9), (772.9, 500.1), (770, 497.4)]
FUENTE = [(13, 187), (30, 187), (30, 204), (13, 204)]
FUERA = ("solar ocre 5.24 787.2 464 ", "solar mamposteria 5.89 855.6 478.9 ", "solar blanco 4.89 896.3 498.1 ")


def dentro(p, x, y, margen=0.0):
    d = min(_lejos(a, b, x, y) for a, b in zip(p, p[1:] + p[:1]))
    en = False
    for (ax, ay), (bx, by) in zip(p, p[1:] + p[:1]):
        if (ay > y) != (by > y) and x < (bx - ax) * (y - ay) / (by - ay) + ax:
            en = not en
    return en or d < margen


def _lejos(a, b, x, y):
    dx, dy = b[0] - a[0], b[1] - a[1]
    t = max(0, min(1, ((x - a[0]) * dx + (y - a[1]) * dy) / (dx * dx + dy * dy)))
    return math.hypot(a[0] + dx * t - x, a[1] + dy * t - y)


def limpia():
    for nombre in ("aren_real_casco.inc", "aren_bajo.inc"):
        f = D / nombre
        quedan, fuera = [], 0
        for l in f.read_text(encoding="utf-8").split("\n"):
            w = l.split()
            quita = l.startswith(FUERA)
            if w and w[0] in ("mueble", "arbol"):
                x, y = map(float, w[2:4] if w[0] == "mueble" else w[1:3])
                copa = float(w[3]) if w[0] == "arbol" else 1.0
                quita = dentro(CEMENTERIO, x, y, 1.5) or any(dentro(p, x, y, 1.5 + copa * 0.6) for p in (PISTA, GRANDE, CHICA)) or dentro(FUENTE, x, y, 0) or w[0] == "mueble" and dentro(RECINTO, x, y, 1.6)
            if quita:
                fuera += 1
            else:
                quedan.append(l)
        f.write_text("\n".join(quedan), encoding="utf-8", newline="\n")
        print(nombre, "fuera", fuera)


def n(v):
    return f"{round(v, 2):g}"


def mueble(k, p, w, d, giro):
    return f"mueble {k} {n(p[0])} {n(p[1])} {n(w)} {n(d)} {n(giro % 360)}"


def marco(a, b):
    l = math.dist(a, b)
    u = ((b[0] - a[0]) / l, (b[1] - a[1]) / l)
    return (lambda s, t: (a[0] + u[0] * s - u[1] * t, a[1] + u[1] * s + u[0] * t)), math.degrees(math.atan2(u[1], u[0])), l


def ruta(orden, alto, puntos):
    return f"{orden} {alto} " + " ".join(f"{n(x)} {n(y)}" for x, y in puntos)


def corta(a, b, desde, hasta):
    l = math.dist(a, b)
    f = lambda s: (a[0] + (b[0] - a[0]) * s / l, a[1] + (b[1] - a[1]) * s / l)
    return f(desde), f(hasta)


def cementerio():
    azar = random.Random(1936)
    en, giro, _ = marco(CEMENTERIO[0], CEMENTERIO[1])
    a, b, c, d = CEMENTERIO
    p, q = corta(d, a, 14, 17.4)
    o = ["# Cementerio de Arén, generado por tools/aren_recintos.py. Contorno: © colaboradores de OpenStreetMap, ODbL. Lo de dentro, a ojo.",
         ruta("tapia", 2.3, [q, a, b, c, d, p])]
    # La puerta da a poniente, al camino del pueblo.
    o.append(mueble("cancela", ((p[0] + q[0]) / 2, (p[1] + q[1]) / 2), 3.2, 0.4, giro + 90))
    for k in range(5):
        o.append(mueble("nichos", en(8 + k * 7.6, 1.15), 7.4, 1.4, giro))
    for k in range(3):
        o.append(mueble("nichos", en(46.4 - 0.12 * k, 7.5 + k * 7.6), 7.4, 1.4, giro + 90))
    o.append(mueble("panteon", en(40, 16), 4, 5, giro + 90))
    for k in range(6):
        for t in (13.4, 18.6):
            o.append(mueble("cipres", en(4 + k * 5.6, t), 0.9, 0.9, 0))
    for t in (5.8, 10, 22, 26.4):
        for k in range(15):
            if azar.random() < 0.16:
                continue
            o.append(mueble("tumba", en(5 + k * 2.4 + azar.uniform(-0.15, 0.15), t + azar.uniform(-0.12, 0.12)), 0.95, 2.05, giro + (0 if t < 16 else 180) + azar.uniform(-2.5, 2.5)))
    for k in range(9):
        o.append(mueble("tumba", en(4.5 + k * 3.9, 30.4), 0.95, 2.05, giro + 180))
    (D / "aren_cementerio.inc").write_text("\n".join(o) + "\n", encoding="utf-8", newline="\n")


def polideportivo():
    en, giro, largo = marco(PISTA[0], PISTA[1])
    ancho = math.dist(PISTA[1], PISTA[2])
    centro = lambda p: (sum(x for x, _ in p) / 4, sum(y for _, y in p) / 4)
    borde = lambda p, m: " ".join(f"{n(x + (x - centro(p)[0]) * m)} {n(y + (y - centro(p)[1]) * m)}" for x, y in p)
    o = ["# Polideportivo y piscinas de Arén, generado por tools/aren_recintos.py. Contornos de pista y vasos: © colaboradores de",
         "# OpenStreetMap, ODbL. Gradas, porterías, focos y cierre, a ojo.",
         "explanada 0 4 3 " + borde([PISTA[2], PISTA[3], PISTA[0], PISTA[1]], 0.06),
         "explanada 0 2.5 0 " + borde([GRANDE[0], GRANDE[1], GRANDE[2], GRANDE[3]], 0.28)]
    o.append(mueble("pista", centro(PISTA), largo, ancho, giro))
    for s, g in ((1.0, -90), (largo - 1.0, 90)):
        o.append(mueble("porteria", en(s, ancho / 2), 3, 1, giro + g))
    for k in (-1, 0, 1):
        o.append(mueble("grada", en(largo / 2 + k * 6.6, -2), 6.4, 2.1, giro))
    for s in (0.5, largo - 0.5):
        o.append(mueble("foco", en(s, -1.2), 0.4, 0.4, giro))
        o.append(mueble("foco", en(s, ancho + 1.2), 0.4, 0.4, giro + 180))
    for p in (GRANDE, CHICA):
        o.append(mueble("piscina", centro(p), math.dist(p[0], p[1]), math.dist(p[1], p[2]), marco(p[0], p[1])[1]))
    # Cierre bajo con pilares y alambre; la entrada, a poniente, junto al vestuario.
    i = RECINTO.index((764.5, 489.1))
    p, q = corta(RECINTO[i], RECINTO[0], 12, 17)
    o.append(ruta("cerca", 0.7, [q] + RECINTO + [p]))
    (D / "aren_polideportivo.inc").write_text("\n".join(o) + "\n", encoding="utf-8", newline="\n")


def fuente():
    o = """# La fuente vieja y la balsa del lavadero, a la salida de poniente de Arén. Generado por tools/aren_recintos.py.
# Existen, en lo alto del pueblo. Hechas a ojo tras ver fotografías, sin copiarlas: muro de contención con barandilla, arco rebajado
# de dovelas con la pila y dos caños al fondo, y la balsa a cielo abierto delante. Medidas y sitio exacto, aproximados.
explanada 0 1 1 28 196 28 201 14 201 14 190 28 190
explanada 3 2.6 1 18 188 27 188 27 185 18 185
mueble fuente_vieja 22 190 10 4 0
mueble balsa 23.6 197.4 7 4 0
mueble banco 15.1 196 1.6 0.45 90
mueble banco 15.1 199 1.6 0.45 90
tapia 0.95 13.6 194.6 13.6 197.2 13.6 200.8
tapia 0.95 13.6 200.8 18.5 200.8 23.5 200.8 28.6 200.8
tapia 1.8 28.6 200.8 28.6 196 28.6 190.4
"""
    (D / "aren_fuente.inc").write_text(o, encoding="utf-8", newline="\n")


def incluye():
    for nombre in ("aren_real", "aren_real_ofensiva", "aren_1936", "aren_1936_ofensiva", "aren_grande"):
        f = D / (nombre + ".scenario")
        t = f.read_text(encoding="utf-8")
        t = t.replace("include aren_cementerio.inc\n", "").replace("include aren_polideportivo.inc\n", "")
        # En 1936 no había polideportivo: queda el campo.
        nuevo = "include aren_fuente.inc\ninclude aren_cementerio.inc\n" + ("" if "1936" in nombre else "include aren_polideportivo.inc\n")
        assert "include aren_fuente.inc\n" in t, nombre
        f.write_text(t.replace("include aren_fuente.inc\n", nuevo), encoding="utf-8", newline="\n")


if __name__ == "__main__":
    limpia()
    cementerio()
    polideportivo()
    fuente()
    incluye()
