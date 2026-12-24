"""Pista de aterrizaje del mapa grande de Arén: allana el llano que hay junto a la A-2614, camino de Sobrecastell, pinta la
franja de tierra, la explanada y el acceso, quita los árboles y rocas que caen dentro y escribe aren_grande_pista.inc.

La pista, el hangar, los aviones y el tanque son inventados: ahí no consta ningún aeródromo. Va después de aren_norte.py y
aren_berganuy.py, que rehacen el relieve y el arbolado. Repetirlo no cambia nada:  python tools/pista_aterrizaje.py
"""
import math
import pathlib

DESTINO = pathlib.Path(__file__).resolve().parent.parent / "game/Assets/StreamingAssets/Scenarios"
PASO = 2
# Cabecera, rumbo (grados, 0 al este y 90 al sur), largo y semiancho. Cotas de los dos extremos, en decímetros.
X0, Y0, RUMBO, LARGO, SEMI = 4420, 1100, 70, 340, 15
COTAS = 352, 294
# Explanada: de qué metro a qué metro de la pista y hasta dónde hacia la carretera (el lado negativo). El acceso sale de ella.
EXPLANADA, ACCESO = (128, 222, -56), (172, 3)
SUAVE = 14
U = math.cos(math.radians(RUMBO)), math.sin(math.radians(RUMBO))


def sitio(i, j):
    """De metros a lo largo y a lo ancho de la pista a coordenadas del mapa."""
    return X0 + U[0] * i - U[1] * j, Y0 + U[1] * i + U[0] * j


def pista(x, y):
    dx, dy = x - X0, y - Y0
    return dx * U[0] + dy * U[1], -dx * U[1] + dy * U[0]


def fuera(i, j, largo=0.0, ancho=0.0):
    """Metros hasta lo allanado: 0 dentro."""
    a, b, hondo = EXPLANADA
    de_pista = math.hypot(max(-largo - i, 0, i - LARGO - largo), max(abs(j) - SEMI - ancho, 0))
    de_plaza = math.hypot(max(a - ancho - i, 0, i - b - ancho), max(hondo - ancho - j, 0, j))
    return min(de_pista, de_plaza)


def main():
    ruta = DESTINO / "aren_grande_relieve.inc"
    lineas = ruta.read_text(encoding="utf-8").split("\n")
    cotas = [n for n, l in enumerate(lineas) if l.startswith("cotas ")]
    firmes = [n for n, l in enumerate(lineas) if l.startswith("firme ")]
    esquinas = [sitio(i, j) for i in (-40, LARGO + 40) for j in (-120, 60)]
    x0, x1 = int(min(p[0] for p in esquinas)), int(max(p[0] for p in esquinas))
    y0, y1 = int(min(p[1] for p in esquinas)), int(max(p[1] for p in esquinas))
    filas = {r: list(map(int, lineas[cotas[r]].split()[1:])) for r in range(y0 // PASO, y1 // PASO + 1)}
    alto = lambda x, y: filas[round(y / PASO)][round(x / PASO)]
    print("cotas de los extremos:", [round(sum(alto(*sitio(i, j)) for j in range(-14, 15, 2)) / 15) for i in (0, LARGO)])
    movido = 0
    for r, f in filas.items():
        for c in range(x0 // PASO, x1 // PASO + 1):
            i, j = pista(c * PASO, r * PASO)
            d = fuera(i, j, 6, 3)
            if d >= SUAVE: continue
            quiere = COTAS[0] + (COTAS[1] - COTAS[0]) * min(1.02, max(-0.02, i / LARGO))
            t = 1 - d / SUAVE
            t = t * t * (3 - 2 * t)
            nuevo = round(quiere) if d == 0 else round(f[c] + (quiere - f[c]) * t)
            # Lo ya allanado no se vuelve a suavizar: así repetirlo no cambia nada.
            if d > 0 and HECHO in lineas: nuevo = f[c]
            movido = max(movido, abs(nuevo - f[c]))
            f[c] = nuevo
    for r, f in filas.items(): lineas[cotas[r]] = "cotas " + " ".join(map(str, f))
    # Firme de tierra, sin pisar la carretera. El acceso llega hasta el asfalto.
    borde = -999
    for y in range(y0, y1 + 1):
        v = list(map(int, lineas[firmes[y]].split()[1:]))
        g = [k for n, k in zip(v[::2], v[1::2]) for _ in range(n)]
        for x in range(x0, min(x1, len(g))):
            i, j = pista(x + 0.5, y + 0.5)
            acceso = abs(i - ACCESO[0]) < ACCESO[1] and -115 < j < 0
            if acceso and g[x] == 3: borde = max(borde, j)
            if g[x] == 0 and (fuera(i, j) == 0 or acceso and j > -106): g[x] = 2
        tramos, antes = [], 0
        for x in range(1, len(g) + 1):
            if x == len(g) or g[x] != g[antes]:
                tramos.append(f"{x - antes} {g[antes]}")
                antes = x
        lineas[firmes[y]] = "firme " + " ".join(tramos)
    if HECHO not in lineas: lineas.insert(1, HECHO)
    ruta.write_text("\n".join(lineas), encoding="utf-8", newline="\n")
    print("el terreno se mueve como mucho", movido / 10, "m; asfalto a", round(borde, 1), "m del eje")

    # Árboles y rocas que estorban. Los dos ficheros van corridos en el escenario.
    for nombre, dx, dy in (("aren_norte.inc", 3100, 0), ("aren_oeste.inc", 0, 0)):
        p = DESTINO / nombre
        quedan, quita = [], 0
        for l in p.read_text(encoding="utf-8").split("\n"):
            w = l.split()
            k = 1 if w[:1] == ["arbol"] else 2 if w[:2] == ["mueble", "roca"] else 0
            if k:
                i, j = pista(float(w[k]) + dx, float(w[k + 1]) + dy)
                if fuera(i, j, 25, 6) == 0 or abs(i - ACCESO[0]) < 7 and -115 < j < 0:
                    quita += 1
                    continue
            quedan.append(l)
        p.write_text("\n".join(quedan), encoding="utf-8", newline="\n")
        print(nombre, "pierde", quita, "árboles y rocas")

    o = ["# Generado por tools/pista_aterrizaje.py: no editar a mano. Pista de aterrizaje inventada: ahí no consta ningún aeródromo.",
         "# Aviones y tanque aparcados, genéricos de los años treinta: dan cobertura, no se conducen."]

    def pon(que, i, j, ancho, fondo, giro=0):
        # Con giro 0 mira hacia la pista.
        x, y = sitio(i, j)
        o.append(f"mueble {que} {x:.1f} {y:.1f} {ancho:g} {fondo:g} {(RUMBO + giro) % 360:g}")

    pon("hangar", 150, -46, 13, 11)
    pon("avion", 150, -46.3, 9, 6)
    pon("avion", 176, -29, 9, 6, 24)
    pon("tanque", 203, -36, 2.5, 4.6, -32)
    pon("manga", 122, -23, 0.3, 0.3)
    for i in range(0, LARGO + 1, 34):
        for j in (-SEMI - 1.2, SEMI + 1.2):
            if not (j < 0 and EXPLANADA[0] < i < EXPLANADA[1]): pon("baliza", i, j, 0.6, 1.5, 90)
    # Campamento de mecánicos: tiendas, bidones, cajas y parapetos.
    pon("tienda", 213, -51, 4, 5, 90)
    pon("tienda", 213, -44, 4, 5, 90)
    for i, j in ((158.5, -52), (159.4, -51.2), (158.4, -50.6), (159.6, -49.8), (184, -43), (184.9, -43.4)): pon("tonel", i, j, 0.6, 0.6)
    for i, j, g in ((140.8, -50, 8), (140.9, -47.6, -5), (188, -49, 15), (190.2, -49.4, 80)): pon("cajas", i, j, 1.4, 1.0, g)
    pon("mesa", 206, -47.5, 1.8, 0.8, 90)
    for i, j, g in ((131, -20, 20), (218, -20, -20), (196, -53, 0)): pon("sacos", i, j, 3.2, 0.8, g)
    (DESTINO / "aren_grande_pista.inc").write_text("\n".join(o) + "\n", encoding="utf-8", newline="\n")


HECHO = "# Con la pista de aterrizaje de tools/pista_aterrizaje.py."
if __name__ == "__main__":
    main()
