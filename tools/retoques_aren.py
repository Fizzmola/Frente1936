"""Retoques del relieve de Arén que no salen del MDT: la escalinata de la iglesia, el suelo de los soportales del fondo de su plaza y
la terraza de la fuente vieja y el lavadero, a la salida de poniente (aren_fuente.inc).

Trabaja sobre las filas de cotas en decímetros cada 2 m. Lo usa escenario_aren_real.py al escribir el relieve; suelto,
retoca una sola vez el .inc ya generado, sin necesitar numpy:  python tools/retoques_aren.py
"""
import math
import pathlib

PASO = 2
# Fachada de la iglesia: eje de la puerta y las dos esquinas. Ancho y peldaños, estimados a ojo sobre fotografías.
PUERTA, ESQUINA_A, ESQUINA_B = (295.86, 271.93), (303.3, 265.4), (292.6, 274.8)
RELLANO, PIE, DESNIVEL = 2.3, 4.9, 7
# Soportales de la Plaza de la Iglesia: los dos extremos de su fachada, con el interior a la izquierda.
FRENTES = [((320.6, 264.6), (312.2, 261.4)), ((331.3, 268.8), (325.2, 266.4))]
HONDO = 4.6
# Terraza de la fuente vieja: x0, y0, x1, y1 y cota en decímetros, la del final de la calle.
TERRAZA = (14, 192, 28, 200, 729)


def terraza(filas):
    """La ladera, allanada donde va el lavadero. Filas nuevas."""
    x0, y0, x1, y1, cota = TERRAZA
    return [[cota if x0 <= i * PASO <= x1 and y0 <= j * PASO <= y1 else v for i, v in enumerate(f)] for j, f in enumerate(filas)]


def _lado(a, b, x, y):
    """Metros a lo largo del lado y hacia dentro del edificio."""
    l = math.dist(a, b)
    ux, uy = (b[0] - a[0]) / l, (b[1] - a[1]) / l
    return (x - a[0]) * ux + (y - a[1]) * uy, -(x - a[0]) * uy + (y - a[1]) * ux, l


def _cota(filas, x, y):
    i, j = int(x // PASO), int(y // PASO)
    u, v = x / PASO - i, y / PASO - j
    return (filas[j][i] * (1 - u) + filas[j][i + 1] * u) * (1 - v) + (filas[j + 1][i] * (1 - u) + filas[j + 1][i + 1] * u) * v


def retoca(filas):
    """Filas nuevas; no cambia las que recibe."""
    nuevas = [list(f) for f in filas]
    alto = _cota(filas, *PUERTA)
    eje = _lado(ESQUINA_A, ESQUINA_B, *PUERTA)[0]
    for j in range(124, 150):
        for i in range(136, 164):
            x, y = i * PASO, j * PASO
            largo, dentro, _ = _lado(ESQUINA_A, ESQUINA_B, x, y)
            fuera, aparte = -dentro, abs(largo - eje)
            if fuera <= RELLANO or aparte >= 10.5:
                continue
            # Delante de la iglesia la plaza se rebaja; el suelo de la nave y las calles de al lado no se mueven.
            quiere = alto - DESNIVEL * min(1, (fuera - RELLANO) / (PIE - RELLANO))
            peso = min(1, (10.5 - aparte) / 5)
            if quiere < filas[j][i]:
                nuevas[j][i] = round(filas[j][i] + (quiere - filas[j][i]) * peso)
    for a, b in FRENTES:
        for j in range(124, 140):
            for i in range(152, 172):
                largo, dentro, l = _lado(a, b, i * PASO, j * PASO)
                if 0 < dentro < HONDO and -0.5 < largo < l + 0.5:
                    t = min(1, max(0, largo / l))
                    nuevas[j][i] = round(_cota(filas, a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t)) + (1 if dentro > 2.4 else 0)
    return terraza(nuevas)


def _contiene(p, x, y):
    dentro = False
    for (ax, ay), (bx, by) in zip(p, p[1:] + p[:1]):
        if (ay > y) != (by > y) and x < (bx - ax) * (y - ay) / (by - ay) + ax:
            dentro = not dentro
    return dentro


def _empiedra(tramos, y, plantas):
    fila = [c for n, c in zip(tramos[::2], tramos[1::2]) for _ in range(n)]
    for p in plantas:
        for x in range(int(min(q[0] for q in p)), int(max(q[0] for q in p)) + 1):
            if _contiene(p, x + 0.5, y + 0.5):
                fila[x] = 1
    salida = []
    for c in fila:
        if salida and salida[-1] == c:
            salida[-2] += 1
        else:
            salida += [1, c]
    return salida


if __name__ == "__main__":
    carpeta = pathlib.Path(__file__).resolve().parent.parent / "game/Assets/StreamingAssets/Scenarios"
    relieve, marca = carpeta / "aren_real_relieve.inc", "# Escalinata y soportales de la Plaza de la Iglesia: tools/retoques_aren.py."
    lineas = relieve.read_text(encoding="utf-8").split("\n")
    if marca in lineas:
        raise SystemExit("ya estaba retocado")
    plantas = []
    for l in (carpeta / "aren_real_casco.inc").read_text(encoding="utf-8").split("\n"):
        w = l.split()
        if w and w[0] == "soportal":
            q = [float(v) for v in w[4:]]
            p = list(zip(q[::2], q[1::2]))
            if any(a in p and b in p for a, b in FRENTES):
                plantas.append(p)
    assert len(plantas) == len(FRENTES), "faltan los soportales en el casco"
    cotas = [k for k, l in enumerate(lineas) if l.startswith("cotas ")]
    antes = [[int(v) for v in lineas[k].split()[1:]] for k in cotas]
    despues = retoca(antes)
    for k, f in zip(cotas, despues):
        lineas[k] = "cotas " + " ".join(map(str, f))
    for y, k in enumerate(k for k, l in enumerate(lineas) if l.startswith("firme ")):
        if 250 <= y <= 270:
            lineas[k] = "firme " + " ".join(map(str, _empiedra([int(v) for v in lineas[k].split()[1:]], y, plantas)))
    lineas.insert(next(k for k, l in enumerate(lineas) if not l.startswith("#")), marca)
    relieve.write_text("\n".join(lineas), encoding="utf-8", newline="\n")
    print("cotas cambiadas:", sum(a != b for f, h in zip(antes, despues) for a, b in zip(f, h)))
    for y in range(256, 288, 2):
        print(y, *despues[y // 2][143:168])
# Además, a mano en aren_real_casco.inc: fuera los nueve árboles y matas inventados que caían encima de la fuente vieja y del
# lavadero (27 197, 23 193, 23 197, 19 201, 19 191, 23 189 y las matas 15.93 195.98, 22.22 197.91 y 18.08 195.97).
