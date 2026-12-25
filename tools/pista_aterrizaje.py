"""Las dos pistas de aterrizaje del mapa grande de Arén, una por bando y lo más cerca de su salida que deja el terreno:
allana la franja y la explanada, las pinta de tierra, quita los árboles y rocas que caen dentro y escribe aren_grande_pista.inc.

Las pistas, los hangares, los aviones y los tanques son inventados: ahí no consta ningún aeródromo. Va después de aren_norte.py y
aren_berganuy.py, que rehacen el relieve y el arbolado. Repetirlo no cambia nada:  python tools/pista_aterrizaje.py
"""
import math
import pathlib

DESTINO = pathlib.Path(__file__).resolve().parent.parent / "game/Assets/StreamingAssets/Scenarios"
PASO = 2
SUAVE = 20


class Pista:
    """Cabecera, rumbo (grados, 0 al este y 90 al sur), largo y semiancho. La explanada cae del lado negativo, el de la salida."""

    def __init__(self, bando, x0, y0, rumbo, largo, explanada, salida, cotas):
        self.bando, self.x0, self.y0, self.rumbo, self.largo, self.semi = bando, x0, y0, rumbo, largo, 13
        self.explanada, self.salida, self.cotas = explanada, salida, cotas
        self.u = math.cos(math.radians(rumbo)), math.sin(math.radians(rumbo))

    def sitio(self, i, j):
        """De metros a lo largo y a lo ancho de la pista a coordenadas del mapa."""
        return self.x0 + self.u[0] * i - self.u[1] * j, self.y0 + self.u[1] * i + self.u[0] * j

    def dentro(self, x, y):
        dx, dy = x - self.x0, y - self.y0
        return dx * self.u[0] + dy * self.u[1], -dx * self.u[1] + dy * self.u[0]

    def fuera(self, i, j, largo=0.0, ancho=0.0):
        """Metros hasta lo allanado: 0 dentro."""
        a, b, hondo = self.explanada
        de_pista = math.hypot(max(-largo - i, 0, i - self.largo - largo), max(abs(j) - self.semi - ancho, 0))
        de_plaza = math.hypot(max(a - ancho - i, 0, i - b - ancho), max(hondo - ancho - j, 0, j))
        return min(de_pista, de_plaza)

    def caja(self, mas):
        a, b, hondo = self.explanada
        p = [self.sitio(i, j) for i in (-mas, self.largo + mas) for j in (hondo - mas, self.semi + mas)]
        return (max(0, int(min(q[0] for q in p))), min(4660, int(max(q[0] for q in p))),
                max(0, int(min(q[1] for q in p))), min(2339, int(max(q[1] for q in p))))

    def cota(self, i):
        return self.cotas[0] + (self.cotas[1] - self.cotas[0]) * min(1.02, max(-0.02, i / self.largo))


# Cotas de los dos extremos, en decímetros: la recta que menos tierra mueve.
# Centro de la salida de cada bando (orden base de aren_grande.scenario).
SALIDAS = ((3118, 1467), (4262, 2183))

PISTAS = [
    Pista(0, 2741, 1502, 30, 270, (160, 252, -46), (3092, 1480), (1420, 1293)),
    Pista(1, 4451, 2310, 300, 300, (50, 142, -46), (4286, 2200), (82, 96)),
]


def al_camino(p, x, y):
    """Metros del punto al camino que va de la explanada a la salida."""
    a, b, hondo = p.explanada
    ax, ay = p.sitio((a + b) / 2, hondo + 4)
    dx, dy = p.salida[0] - ax, p.salida[1] - ay
    t = min(1, max(0, ((x - ax) * dx + (y - ay) * dy) / (dx * dx + dy * dy)))
    return math.hypot(ax + dx * t - x, ay + dy * t - y)


def main():
    ruta = DESTINO / "aren_grande_relieve.inc"
    lineas = ruta.read_text(encoding="utf-8").split("\n")
    cotas = [n for n, l in enumerate(lineas) if l.startswith("cotas ")]
    firmes = [n for n, l in enumerate(lineas) if l.startswith("firme ")]
    hecho = HECHO in lineas
    for p in PISTAS:
        x0, x1, y0, y1 = p.caja(40)
        filas = {r: list(map(int, lineas[cotas[r]].split()[1:])) for r in range(y0 // PASO, y1 // PASO + 1)}
        if not hecho:
            # Ajuste por mínimos cuadrados, para fijar las cotas de arriba.
            m = [(i, filas[r][c]) for r in filas for c in range(x0 // PASO, x1 // PASO + 1)
                 for i, j in [p.dentro(c * PASO, r * PASO)] if p.fuera(i, j) == 0]
            mi, mh = sum(q[0] for q in m) / len(m), sum(q[1] for q in m) / len(m)
            k = sum((q[0] - mi) * (q[1] - mh) for q in m) / sum((q[0] - mi) ** 2 for q in m)
            print("bando", p.bando, "recta mejor:", round(mh - mi * k), round(mh + (p.largo - mi) * k))
        movido = 0
        for r, f in filas.items():
            for c in range(x0 // PASO, min(len(f) - 1, x1 // PASO) + 1):
                i, j = p.dentro(c * PASO, r * PASO)
                d = p.fuera(i, j, 6, 3)
                # Lo ya allanado no se vuelve a suavizar: así repetirlo no cambia nada.
                if d >= SUAVE or hecho: continue
                t = 1 - d / SUAVE
                t = t * t * (3 - 2 * t)
                nuevo = round(f[c] + (p.cota(i) - f[c]) * t)
                movido = max(movido, abs(nuevo - f[c]))
                f[c] = nuevo
        for r, f in filas.items(): lineas[cotas[r]] = "cotas " + " ".join(map(str, f))
        # Firme de tierra, sin pisar carreteras, y el camino hasta la salida.
        xs, ys = p.salida
        for y in range(min(y0, ys - 5), max(y1, ys + 5) + 1):
            if y >= len(firmes): continue
            v = list(map(int, lineas[firmes[y]].split()[1:]))
            g = [k for n, k in zip(v[::2], v[1::2]) for _ in range(n)]
            for x in range(min(x0, xs - 5), min(max(x1, xs + 5) + 1, len(g))):
                if g[x] == 0 and (p.fuera(*p.dentro(x + 0.5, y + 0.5)) == 0 or al_camino(p, x + 0.5, y + 0.5) < 2.2): g[x] = 2
            tramos, antes = [], 0
            for x in range(1, len(g) + 1):
                if x == len(g) or g[x] != g[antes]:
                    tramos.append(f"{x - antes} {g[antes]}")
                    antes = x
            lineas[firmes[y]] = "firme " + " ".join(tramos)
        print("bando", p.bando, ": el terreno se mueve como mucho", movido / 10, "m")
    if not hecho: lineas.insert(1, HECHO)
    ruta.write_text("\n".join(lineas), encoding="utf-8", newline="\n")

    # Árboles, rocas y tapias que estorban. Los ficheros van corridos en el escenario.
    for nombre, dx, dy in (("aren_norte.inc", 3100, 0), ("aren_oeste.inc", 0, 0), ("aren_real_casco.inc", 3100, 1350), ("aren_real_nuevo.inc", 3100, 1350), ("aren_bajo.inc", 3100, 1350), ("aren_fuente.inc", 3100, 1350)):
        f = DESTINO / nombre
        quedan, quita = [], 0
        for l in f.read_text(encoding="utf-8").split("\n"):
            w = l.split()
            k = {"arbol": 1, "mueble": 2, "tapia": 2, "ruina": 3, "solar": 3, "casa": 4}.get(w[0] if w else "", 0)
            cae = False
            if k:
                v = list(map(float, w[k:] if w[0] not in ("arbol", "mueble") else w[k:k + 2]))
                puntos = [(v[n] + dx, v[n + 1] + dy) for n in range(0, len(v) - 1, 2)]
                largo, ancho = (45, 9) if w[0] == "arbol" else (8, 3)
                cae = any(p.fuera(*p.dentro(x, y), largo, ancho) == 0 or k == 1 and al_camino(p, x, y) < 3.5 for p in PISTAS for x, y in puntos)
                if cae and w[0] in ("solar", "casa"): raise SystemExit("hay una casa en medio: " + l)
            if cae and nombre.startswith("aren_real"):
                # El casco lo comparte el mapa pequeño: de ahí no se quita nada.
                print("OJO, estorba en", nombre, ":", l[:90])
                cae = False
            if cae: quita += 1
            else: quedan.append(l)
        if quita: f.write_text("\n".join(quedan), encoding="utf-8", newline="\n")
        print(nombre, "pierde", quita, "árboles, rocas y tapias")

    o = ["# Generado por tools/pista_aterrizaje.py: no editar a mano. Pistas de aterrizaje inventadas: ahí no consta ningún aeródromo.",
         "# Aviones y tanques genéricos de los años treinta. Se conducen."]
    for p in PISTAS:
        a, b, hondo = p.explanada

        def pon(que, i, j, ancho, fondo, giro=0):
            # Con giro 0 mira hacia la pista.
            x, y = p.sitio(i, j)
            o.append(f"mueble {que} {x:.1f} {y:.1f} {ancho:g} {fondo:g} {(p.rumbo + giro) % 360:g}")

        def aparca(que, i, j, giro):
            # Los vehículos cuentan el rumbo al revés que el mobiliario: 0 al sur y 90 al este.
            x, y = p.sitio(i, j)
            o.append(f"vehicle {que} {x:.1f} {y:.1f} {round(90 - p.rumbo - giro) % 360:g} {p.bando}")

        # Los aviones, en la pista uno al lado del otro y con el tramo largo por delante; el tanque, a la salida del campo.
        # Zonas de salida: la del bando y la de su explanada, donde aguardan sus vehículos. El otro bando no entra.
        x, y = p.sitio(a + 50, -20)
        o.append(f"zona {SALIDAS[p.bando][0]} {SALIDAS[p.bando][1]} 50 {p.bando}")
        o.append(f"zona {x:.1f} {y:.1f} 42 {p.bando}")
        o.append(f"landmark {x:.1f} {y:.1f} Pista {'republicana' if p.bando == 0 else 'nacional'}")
        i, giro = (a + 40, 180) if a > p.largo / 2 else (a + 30, 0)
        for j in (-6.5, 6.5): aparca("avion", i, j, giro)
        x, y = p.sitio(a + 76, -30)
        aparca("tanque", a + 76, -30, math.degrees(math.atan2(p.salida[1] - y, p.salida[0] - x)) - p.rumbo)
        pon("hangar", a + 20, -36, 13, 11)
        pon("manga", a - 6, -20, 0.3, 0.3)
        for i in range(0, p.largo + 1, 30):
            for j in (-p.semi - 1.2, p.semi + 1.2):
                if not (j < 0 and a < i < b): pon("baliza", i, j, 0.6, 1.5, 90)
        # Campamento de mecánicos: tiendas, bidones, cajas y parapetos.
        pon("tienda", a + 38, -41, 4, 5)
        pon("tienda", a + 46, -41, 4, 5)
        for i, j in ((29.5, -42), (30.4, -41.2), (29.4, -40.6), (60, -38), (60.9, -38.4)): pon("tonel", a + i, j, 0.6, 0.6)
        for i, j, g in ((11, -40, 8), (11.1, -37.6, -5), (64, -41, 15)): pon("cajas", a + i, j, 1.4, 1.0, g)
        pon("mesa", a + 52, -40, 1.8, 0.8, 90)
        for i, j, g in ((3, -20, 20), (88, -20, -20)): pon("sacos", a + i, j, 3.2, 0.8, g)
    (DESTINO / "aren_grande_pista.inc").write_text("\n".join(o) + "\n", encoding="utf-8", newline="\n")


HECHO = "# Con las dos pistas de aterrizaje de tools/pista_aterrizaje.py."
if __name__ == "__main__":
    main()
