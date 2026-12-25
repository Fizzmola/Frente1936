"""Plano ilustrado de Arén: relieve, calles, casas, agua, arbolado y objetivos leídos del escenario.

    python tools/plano_aren.py <escenario> <salida.svg> [x0 y0 x1 y1] [--titulo TEXTO] [--px PÍXELES_POR_METRO] [--rejilla METROS]

Norte arriba. Todo sale del .scenario y sus 'include'; aquí no se inventa ni se corrige nada. Curvas de nivel
cada 10 m. Para pasarlo a PNG: msedge --headless --screenshot=... --window-size=ancho,alto salida.svg
"""
import argparse
import base64
import math
import struct
import zlib
from pathlib import Path


def leer(ruta):
    """Órdenes ya corridas al sur y al este: como Scenario.cs, 'desplaza sur [este]' solo mueve lo que tiene coordenadas."""
    primera = {"tapia": 3, "cerca": 3, "parcela": 3, "ruina": 4, "solar": 4, "pasadizo": 4, "casa": 5, "soportal": 5, "cortado": 2, "camino": 4, "explanada": 5}
    unica = {"arbol": 2, "landmark": 2, "mueble": 3, "sector": 3}
    sur = este = 0.0

    def lineas(p):
        for t in open(p, encoding="utf-8-sig"):
            w = t.split("#")[0].split()
            if len(w) == 2 and w[0] == "include":
                yield from lineas(p.parent / w[1])
            elif w:
                yield w

    for w in lineas(Path(ruta)):
        if w[0] == "desplaza":
            sur, este = float(w[1]), float(w[2]) if len(w) > 2 else 0.0
            continue
        if (sur or este) and w[0] in primera:
            for i in range(primera[w[0]], len(w), 2):
                w[i - 1], w[i] = str(float(w[i - 1]) + este), str(float(w[i]) + sur)
        elif (sur or este) and w[0] in unica:
            i = unica[w[0]]
            w[i - 1], w[i] = str(float(w[i - 1]) + este), str(float(w[i]) + sur)
        yield w


def png(ancho, alto, datos, canales):
    paso = ancho * canales
    crudo = b"".join(b"\0" + bytes(datos[y * paso:(y + 1) * paso]) for y in range(alto))
    def trozo(t, d): return struct.pack(">I", len(d)) + t + d + struct.pack(">I", zlib.crc32(t + d))
    tipo = 6 if canales == 4 else 2
    return "data:image/png;base64," + base64.b64encode(
        b"\x89PNG\r\n\x1a\n" + trozo(b"IHDR", struct.pack(">IIBBBBB", ancho, alto, 8, tipo, 0, 0, 0))
        + trozo(b"IDAT", zlib.compress(crudo, 6)) + trozo(b"IEND", b"")).decode()


TINTAS = [(0, (203, 214, 170)), (.25, (222, 220, 176)), (.5, (226, 207, 160)), (.75, (209, 184, 143)), (1, (235, 228, 215))]


def relieve(cotas):
    filas, cols = len(cotas), len(cotas[0])
    bajo, alto = min(map(min, cotas)), max(map(max, cotas))
    px = bytearray()
    for j in range(filas):
        a, b = cotas[max(0, j - 1)], cotas[min(filas - 1, j + 1)]
        f = cotas[j]
        for i in range(cols):
            t = (f[i] - bajo) / max(1, alto - bajo)
            for (t0, c0), (t1, c1) in zip(TINTAS, TINTAS[1:]):
                if t <= t1:
                    break
            u = (t - t0) / (t1 - t0)
            dx, dy = (f[min(cols - 1, i + 1)] - f[max(0, i - 1)]) / 40, (b[i] - a[i]) / 40
            # Luz del noroeste, como en los mapas topográficos.
            luz = (dx * .5 + dy * .5 + .707) / math.sqrt(1 + dx * dx + dy * dy)
            s = min(1.14, max(.62, .42 + .8 * luz))
            px += bytes(min(255, int((p + (q - p) * u) * s)) for p, q in zip(c0, c1))
    return png(cols, filas, px, 3), bajo, alto


def curvas(cotas, nivel):
    d = []
    for j in range(len(cotas) - 1):
        a, b = cotas[j], cotas[j + 1]
        for i in range(len(a) - 1):
            v = (a[i], a[i + 1], b[i + 1], b[i])
            if min(v) >= nivel or max(v) < nivel:
                continue
            e = []
            for k, (x, y, ex, ey) in enumerate(((0, 0, 1, 0), (1, 0, 0, 1), (1, 1, -1, 0), (0, 1, 0, -1))):
                p, q = v[k], v[(k + 1) % 4]
                if (p < nivel) != (q < nivel):
                    t = (nivel - p) / (q - p)
                    e.append(f"{(i + x + ex * t) * 2:.1f} {(j + y + ey * t) * 2:.1f}")
            for k in range(0, len(e) - 1, 2):
                d.append(f"M{e[k]}L{e[k + 1]}")
    return "".join(d)


# Silueta mirando al norte, en píxeles, color y rótulo.
SIMBOLO = {
    "avion": ("M0-13l2.5 6h12v4.5h-12l-1.2 9h4.5v3h-11.6v-3h4.5l-1.2-9h-12v-4.5h12z", "#14532d", "Avión aparcado"),
    "tanque": ("M-1-13h2v5h5.5v17h-13v-17h5.5z", "#4a5320", "Tanque aparcado"),
    "camion": ("M-4.5-9h9v18h-9z", "#0f766e", "Camión"),
    "coche": ("M-3.5-6h7v12h-7z", "#0ea5a0", "Coche"),
    "moto": ("M0-5l4 5-4 5-4-5z", "#d9480f", "Moto"),
    "bici": ("M0-4l3 4-3 4-3-4z", "#f59f00", "Bicicleta"),
}


def main():
    p = argparse.ArgumentParser()
    p.add_argument("escenario"); p.add_argument("salida"); p.add_argument("ventana", nargs="*", type=float)
    p.add_argument("--titulo", default="Arén"); p.add_argument("--sub", default=""); p.add_argument("--px", type=float, default=1.6)
    p.add_argument("--letra", type=float, default=1, help="aumento de rótulos y leyenda, para mapas grandes")
    p.add_argument("--rejilla", type=int, default=0, help="cuadrícula con las coordenadas del escenario")
    o = p.parse_args()
    ordenes = {}
    for w in leer(o.escenario):
        ordenes.setdefault(w[0], []).append(w)
    de = lambda k: ordenes.get(k, [])
    W, H = map(float, de("size")[0][1:3])
    x0, y0, x1, y1 = o.ventana or (0, 0, W, H)
    k, vw, vh = o.px / o.letra, x1 - x0, y1 - y0
    detalle = k > 2.5
    cotas = [list(map(int, w[1:])) for w in de("cotas")]
    fondo, bajo, alto = relieve(cotas)
    puntos = lambda w, i: " ".join(f"{float(w[n]):.1f},{float(w[n + 1]):.1f}" for n in range(i, len(w) - 1, 2))
    s = []
    g = lambda atributos, dentro: s.append(f"<g {atributos}>{''.join(dentro)}</g>")

    s.append(f'<image href="{fondo}" x="-1" y="-1" width="{len(cotas[0]) * 2}" height="{len(cotas) * 2}" preserveAspectRatio="none"/>')
    campo = {"trigo": "#e0c566", "barbecho": "#c9a676", "vinedo": "#b3b56a", "huerta": "#9dbb68"}
    g('fill-opacity=".75" stroke="#8d7a4d" stroke-width=".4"', [f'<polygon points="{puntos(w, 2)}" fill="{campo[w[1]]}"/>' for w in de("parcela") if w[1] in campo])
    fina, gruesa, n = [], [], (bajo // 100 + 1) * 100
    while n < alto:
        (gruesa if (n - bajo // 100 * 100) % 500 == 0 else fina).append(curvas(cotas, n))
        n += 100
    s.append(f'<path d="{"".join(fina)}" fill="none" stroke="#8a6238" stroke-opacity=".42" stroke-width="{.9 / k:.2f}"/>')
    s.append(f'<path d="{"".join(gruesa)}" fill="none" stroke="#7a5028" stroke-opacity=".75" stroke-width="{1.8 / k:.2f}"/>')

    # Firme por tramos horizontales de 1 m, agrupados por clase.
    capa = {1: [], 2: [], 3: []}
    for fila, w in enumerate(de("firme")):
        x = 0
        for n in range(1, len(w) - 1, 2):
            if w[n + 1] != "0":
                capa[int(w[n + 1])].append(f"M{x} {fila}h{w[n]}v1.05h-{w[n]}z")
            x += int(w[n])
    for clase, color in ((2, "#f3e3b4"), (1, "#f4efe4"), (3, "#6d6f74")):
        s.append(f'<path d="{"".join(capa[clase])}" fill="{color}" stroke="{color}" stroke-width=".35"/>')

    for w in de("arroyo"):
        v = list(map(float, w[1:]))
        t = [v[n:n + 7] for n in range(0, len(v), 7)]
        for a, b in zip(t, t[1:]):
            s.append(f'<path d="M{a[0]} {a[1]}L{b[0]} {b[1]}" stroke="#3f83ad" stroke-width="{max(2 * a[2], 2.2 / k):.1f}" stroke-linecap="round"/>')
    dentro = lambda x, y, m=12: x0 - m <= x <= x1 + m and y0 - m <= y <= y1 + m
    copas = [tuple(map(float, w[1:4])) for w in de("arbol")]
    g('fill="#4f7a3c" fill-opacity=".62"', [f'<circle cx="{x:.1f}" cy="{y:.1f}" r="{r:.1f}"/>' for x, y, r in copas if dentro(x, y) and r >= 1])

    g(f'fill="none" stroke="#6b5a45" stroke-width="{max(.5, 1 / k):.2f}"', [f'<polyline points="{puntos(w, 2)}"/>' for w in de("tapia") + de("cerca")])
    g('fill="none" stroke="#5a4a5f" stroke-width="1.5"', [f'<polyline points="{puntos(w, 3)}"/>' for w in de("ruina")])
    g('fill="none" stroke="#a3321f" stroke-width="1.1" stroke-dasharray="4 2.4"', [f'<polyline points="{puntos(w, 1)}"/>' for w in de("cortado")])
    # Caminos de vehículos: tierra con su orilla. Los puentes y taludes los calcula el juego al leer el escenario.
    for w in de("camino"):
        a = 2 * float(w[1])
        for color, ancho in (("#8a6a42", a + 1.4 / k), ("#e8cf9c", a)):
            s.append(f'<polyline points="{puntos(w, 3)}" fill="none" stroke="{color}" stroke-width="{max(ancho, (2.6 if color[1] == "8" else 1.6) / k):.2f}" stroke-linejoin="round" stroke-linecap="round"/>')
    macizas, entrables, iglesia = [], [], []
    for w in de("solar"):
        (iglesia if w[1] in ("silleria", "campanario") else macizas).append(f'<polygon points="{puntos(w, 3)}"/>')
    for w in de("casa"):
        (iglesia if w[1] in ("silleria", "campanario") else entrables).append(f'<polygon points="{puntos(w, 4)}"/>')
    trazo = f'stroke="#3b2a20" stroke-width="{.8 / k:.2f}" stroke-linejoin="round"'
    g(f'fill="#c08a68" {trazo}', macizas)
    g(f'fill="#e9c9ad" {trazo} stroke-dasharray="1.2 .8"', [f'<polygon points="{puntos(w, i)}"/>' for c, i in (("pasadizo", 3), ("soportal", 4)) for w in de(c)])
    g(f'fill="#b3261e" {trazo}', entrables)
    g(f'fill="#5b3f8c" {trazo}', iglesia)

    # Rótulos en píxeles de pantalla.
    r, marco = [], []
    # Lo aparcado va a tamaño de símbolo, no a escala: un coche mide menos que el trazo de una calle.
    aparcado = [(w[1], float(w[2]), float(w[3]), float(w[4])) for w in de("vehicle")]
    aparcado += [(w[1], float(w[2]), float(w[3]), float(w[6])) for w in de("mueble") if w[1] in SIMBOLO]
    aparcado = [v for v in aparcado if v[0] in SIMBOLO and x0 <= v[1] <= x1 and y0 <= v[2] <= y1]
    for w in de("mueble"):
        if w[1] == "hangar":
            x, y, a, l, giro = map(float, w[2:7])
            s.append(f'<rect x="{-a / 2}" y="{-l / 2}" width="{a}" height="{l}" transform="translate({x} {y}) rotate({giro})" fill="#7d8790" stroke="#222"/>')
    for clase, x, y, giro in aparcado:
        r.append(f'<path d="{SIMBOLO[clase][0]}" transform="translate({(x - x0) * k:.1f} {(y - y0) * k:.1f}) rotate({giro:.0f})" fill="{SIMBOLO[clase][1]}" stroke="#fff" stroke-width="1.2"/>')
    def rotulo(x, y, texto, clase, ancla="start"):
        r.append(f'<text x="{x:.1f}" y="{y:.1f}" class="{clase}" text-anchor="{ancla}">{texto}</text>')
    X, Y = (lambda x: (x - x0) * k), (lambda y: (y - y0) * k)
    if o.rejilla:
        for n in range(math.ceil(x0 / o.rejilla) * o.rejilla, int(x1) + 1, o.rejilla):
            r.append(f'<path d="M{X(n):.1f} 0V{vh * k:.1f}" stroke="#111" stroke-opacity=".3"/>')
            marco.append(f'<text x="{36 + X(n):.1f}" y="107" class="f" text-anchor="middle">{n}</text>')
        for n in range(math.ceil(y0 / o.rejilla) * o.rejilla, int(y1) + 1, o.rejilla):
            r.append(f'<path d="M0 {Y(n):.1f}H{vw * k:.1f}" stroke="#111" stroke-opacity=".3"/>')
            marco.append(f'<text transform="translate(31 {112 + Y(n):.1f}) rotate(-90)" class="f" text-anchor="middle">{n}</text>')
    for w in de("zona"):
        x, y, radio, color = float(w[1]), float(w[2]), float(w[3]), ("#7a2a8c", "#c26a00")[int(w[4])]
        r.append(f'<circle cx="{X(x):.1f}" cy="{Y(y):.1f}" r="{radio * k:.1f}" fill="{color}" fill-opacity=".12" stroke="{color}" stroke-width="2.5" stroke-dasharray="9 5"/>')
    sectores = [(chr(65 + n), w[1], float(w[2]), float(w[3]), float(w[4])) for n, w in enumerate(de("sector"))]
    lugares = [(n + 1, " ".join(w[3:]), float(w[1]), float(w[2])) for n, w in enumerate(de("landmark"))]
    for letra, nombre, x, y, radio in sectores:
        # La letra va al lado de la bandera que quede más lejos de los números de los lugares; si da igual, arriba.
        alza = max(radio * k, 30)
        lado = lambda d: min([math.hypot(X(a) - X(x) - d[0] * alza, Y(b) - Y(y) - d[1] * alza) for _, _, a, b in lugares] + [30])
        lx, ly = max(((0, -1), (1, 0), (-1, 0), (0, 1)), key=lado)
        lx, ly = X(x) + lx * alza, Y(y) + ly * alza
        if dentro(x, y, 0):
            r.append(f'<circle cx="{X(x):.1f}" cy="{Y(y):.1f}" r="{radio * k:.1f}" fill="#1c4fa0" fill-opacity=".16" stroke="#1c4fa0" stroke-width="3"/>')
            r.append(f'<circle cx="{lx:.1f}" cy="{ly:.1f}" r="15" fill="#1c4fa0" stroke="#fff" stroke-width="2"/>')
            rotulo(lx, ly + 7, letra, "letra", "middle")
    for n, nombre, x, y in lugares:
        if dentro(x, y, 0):
            r.append(f'<circle cx="{X(x):.1f}" cy="{Y(y):.1f}" r="11" fill="#fff" stroke="#222" stroke-width="2"/>')
            rotulo(X(x), Y(y) + 5.5, str(n), "num", "middle")
    b = list(map(float, de("base")[0][1:]))
    b = b + b[2:4] if len(b) == 4 else b
    bandos = [(" ".join(w[2:]), c, x, ya, yb) for w, c, x, ya, yb in zip(de("side"), ("#7a2a8c", "#c26a00"), b[:2], (b[2], b[4]), (b[3], b[5]))]
    for nombre, color, x, ya, yb in bandos:
        if dentro(x, (ya + yb) / 2, 0):
            r.append(f'<path d="M{X(x):.1f} {Y(ya):.1f}V{Y(yb):.1f}" stroke="{color}" stroke-width="7" stroke-linecap="round"/>')
            cabe = X(x) + 210 < vw * k
            rotulo(X(x) + (12 if cabe else -12), Y((ya + yb) / 2) + 6, "Salida " + nombre, "bando", "start" if cabe else "end")

    mx, my, panel = 36, 112, 400
    ancho, altura = int(mx * 2 + vw * k + panel), int(my + max(vh * k, 900) + 36)
    q, py = mx + vw * k + 34, my + 14
    L = []
    def linea(texto, clase="t", dx=0): L.append(f'<text x="{q + dx:.0f}" y="{py:.0f}" class="{clase}">{texto}</text>')
    L.append(f'<path d="M{q + 20} {py + 62}V{py + 8}M{q + 20} {py}l-11 24h22z" stroke="#222" stroke-width="3" fill="#222"/>'); py += 40
    linea("Norte arriba", dx=48); py += 62
    barra = next(m for m in (500, 200, 100, 50, 20) if m * k <= 330)
    L.append(f'<path d="M{q} {py - 8}v8h{barra * k}v-8M{q + barra * k / 2} {py - 6}v6" fill="none" stroke="#222" stroke-width="3"/>'); py += 24
    linea(f"0 a {barra} m"); py += 46
    vistos = [z for z in sectores if dentro(z[2], z[3], 0)]
    if vistos:
        linea("Objetivos", "h"); py += 30
        for z in vistos:
            L.append(f'<circle cx="{q + 12}" cy="{py - 6}" r="12" fill="#1c4fa0"/><text x="{q + 12}" y="{py - .5}" class="letra2" text-anchor="middle">{z[0]}</text>')
            linea(z[1], dx=36); py += 29
        py += 18
    vistos = [z for z in lugares if dentro(z[2], z[3], 0)]
    if vistos:
        linea("Lugares", "h"); py += 30
        for z in vistos:
            L.append(f'<circle cx="{q + 12}" cy="{py - 6}" r="11" fill="#fff" stroke="#222" stroke-width="2"/><text x="{q + 12}" y="{py - .5}" class="num" text-anchor="middle">{z[0]}</text>')
            linea(z[1], dx=36); py += 29
        py += 18
    linea("Leyenda", "h"); py += 30
    for forma, color, texto in (("c", "#b3261e", "Casa en la que se entra"), ("c", "#c08a68", "Casa cerrada"), ("c", "#5b3f8c", "Iglesia"),
                                ("c", "#e9c9ad", "Pasadizo o soportal"), ("c", "#f4efe4", "Calle empedrada"), ("c", "#f3e3b4", "Camino de tierra"), ("c", "#6d6f74", "Asfalto"),
                                ("c", "#3f83ad", "Agua"), ("o", "#4f7a3c", "Árbol"), ("l", "#6b5a45", "Tapia o cerca"), ("l", "#5a4a5f", "Ruinas"),
                                ("d", "#a3321f", "Cortado: no se cruza"), ("l", "#7a5028", "Curva de nivel (10 m; gruesa 50 m)")):
        if forma == "c": L.append(f'<rect x="{q}" y="{py - 15}" width="25" height="17" fill="{color}" stroke="#3b2a20"/>')
        elif forma == "o": L.append(f'<circle cx="{q + 12}" cy="{py - 6}" r="8" fill="{color}" fill-opacity=".7"/>')
        else: L.append(f'<path d="M{q} {py - 6}h26" stroke="{color}" stroke-width="3.5" {"stroke-dasharray=" + chr(34) + "7 4" + chr(34) if forma == "d" else ""}/>')
        linea(texto, dx=36); py += 28
    for clase in SIMBOLO:
        if any(v[0] == clase for v in aparcado):
            L.append(f'<path d="{SIMBOLO[clase][0]}" transform="translate({q + 12} {py - 6})" fill="{SIMBOLO[clase][1]}"/>')
            linea(SIMBOLO[clase][2], dx=36); py += 28
    py += 18
    linea(f"Desnivel del mapa: {(alto - bajo) / 10:.0f} m"); py += 40
    for t in ("Relieve: IGN, CC BY 4.0 ign.es", "Casas de Arén: D. G. del Catastro", "Calles y el resto de casas:", "© colaboradores de OpenStreetMap, ODbL", "Batalla, cultivos y parte de los", "edificios y tapias: inventados"):
        linea(t, "f"); py += 21
    altura = max(altura, int(py + 20))

    estilo = ("text{font-family:'Segoe UI',Arial,sans-serif;fill:#222}.titulo{font-size:44px;font-weight:700}.sub{font-size:20px;fill:#555}.h{font-size:22px;font-weight:700}"
              ".t{font-size:18px}.f{font-size:15px;fill:#555}.letra{font-size:20px;font-weight:700;fill:#fff}.letra2{font-size:16px;font-weight:700;fill:#fff}.num{font-size:15px;font-weight:700}"
              ".bando{font-size:20px;font-weight:700;paint-order:stroke;stroke:#fff;stroke-width:5px;stroke-linejoin:round}")
    Path(o.salida).write_text(
        f'<svg xmlns="http://www.w3.org/2000/svg" width="{int(ancho * o.letra)}" height="{int(altura * o.letra)}" viewBox="0 0 {ancho} {altura}"><style>{estilo}</style><rect width="100%" height="100%" fill="#faf7f0"/>'
        f'<text x="{mx}" y="58" class="titulo">{o.titulo}</text><text x="{mx}" y="90" class="sub">{o.sub}</text>'
        f'<svg x="{mx}" y="{my}" width="{vw * k}" height="{vh * k}" viewBox="{x0} {y0} {vw} {vh}">{"".join(s)}</svg>'
        f'<svg x="{mx}" y="{my}" width="{vw * k}" height="{vh * k}">{"".join(r)}</svg>'
        f'<rect x="{mx}" y="{my}" width="{vw * k}" height="{vh * k}" fill="none" stroke="#222" stroke-width="2"/>{"".join(marco)}{"".join(L)}</svg>', encoding="utf-8")
    print(int(ancho * o.letra), int(altura * o.letra))


if __name__ == "__main__":
    main()
