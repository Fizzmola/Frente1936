"""Alarga el horizonte de Arén hasta Berganuy (a 3 km al oeste) y pone las casas reales de Berganuy y Sobrecastell.

Relieve: MDT25, CC BY 4.0 ign.es (WCS de servicios.idee.es). Casas y caminos: © colaboradores de OpenStreetMap, ODbL.
Solo es decorado: no se pisa. No toca lo que ya había dentro de la rejilla anterior (de -1400 a 2520).
Alturas de las casas, fachadas y suelo del oeste: aproximados, no documentados.
    python tools/aren_horizonte.py mdt25.asc osm.json
"""
import json, math, sys
from pathlib import Path

AREN = Path(__file__).resolve().parent.parent / "game/Assets/Resources/Aren"
OESTE, PASO = -3600, 20
MLAT = 111085.0


def lee_asc(f):
    lineas = Path(f).read_text(encoding="latin-1").splitlines()
    i = next(k for k, l in enumerate(lineas) if l.startswith("ncols"))
    cab = {l.split()[0]: float(l.split()[1]) for l in lineas[i:i + 6]}
    nc, nr = int(cab["ncols"]), int(cab["nrows"])
    v = []
    for l in lineas[i + 6:]:
        p = l.split()
        if len(p) == nc and not l.startswith("NODATA"): v.append([float(x) for x in p])
    assert len(v) == nr, (len(v), nr)

    def cota(lat, lon):
        c = (lon - cab["xllcorner"]) / cab["dx"] - 0.5
        r = nr - 0.5 - (lat - cab["yllcorner"]) / cab["dy"]
        c, r = min(max(c, 0), nc - 1.001), min(max(r, 0), nr - 1.001)
        a, b = int(c), int(r)
        u, w = c - a, r - b
        return (v[b][a] * (1 - u) + v[b][a + 1] * u) * (1 - w) + (v[b + 1][a] * (1 - u) + v[b + 1][a + 1] * u) * w
    return cota


def main():
    cota = lee_asc(sys.argv[1])
    texto = (AREN / "valle.txt").read_text().split()
    x0, y0, paso, w, h = map(int, texto[:5])
    if x0 <= OESTE: sys.exit("valle.txt ya llega al oeste: nada que hacer.")
    viejo = [int(t) / 10 for t in texto[5:]]

    # Encaje: qué latitud y longitud tiene la esquina (0, 0) del mapa, y a qué altura está su cero.
    muestra = [(i, j) for j in range(6, h - 6, 9) for i in range(6, w - 6, 9)]

    def error(lat, lon):
        mlon = MLAT * math.cos(math.radians(lat)) * 1.0034
        d = [cota(lat - (y0 + j * paso) / MLAT, lon + (x0 + i * paso) / mlon) - viejo[j * w + i] for i, j in muestra]
        m = sum(d) / len(d)
        return math.sqrt(sum((q - m) ** 2 for q in d) / len(d)), m
    mejor, lat, lon, salto = None, 42.2612, 0.7174, 0.0012
    while salto > 0.00001:
        for a in range(-3, 4):
            for b in range(-3, 4):
                e = error(lat + a * salto, lon + b * salto) + (lat + a * salto, lon + b * salto)
                if mejor is None or e < mejor: mejor = e
        lat, lon, salto = mejor[2], mejor[3], salto / 3
    rms, cero = mejor[0], mejor[1]
    print(f"origen {lat:.6f} {lon:.6f}, cero a {cero:.1f} m, diferencia típica {rms:.2f} m")
    assert rms < 6
    mlon = MLAT * math.cos(math.radians(lat)) * 1.0034
    aqui = lambda la, lo: ((lo - lon) * mlon, (lat - la) * MLAT)

    extra = (x0 - OESTE) // paso
    filas = []
    for j in range(h):
        y = y0 + j * paso
        borde = viejo[j * w] - (cota(lat - y / MLAT, lon + x0 / mlon) - cero)
        fila = []
        for i in range(extra):
            x = OESTE + i * paso
            # El pequeño escalón de la junta se reparte en 200 m.
            fila.append(round(10 * (cota(lat - y / MLAT, lon + x / mlon) - cero + borde * max(0.0, 1 - (x0 - x) / 200))))
        filas.append(" ".join(map(str, fila + [int(t) for t in texto[5 + j * w:5 + (j + 1) * w]])))
    altura = lambda x, y: int(filas[min(h - 1, max(0, round((y - y0) / paso)))].split()[min(w + extra - 1, max(0, round((x - OESTE) / paso)))]) / 10

    # Suelo del oeste: monte en lo pendiente y campo en lo tendido. Sin ortofoto: aproximado.
    lejos = (AREN / "cubierta_lejos.txt").read_text().split("\n")
    lx, ly, lp, lw, lh = map(int, lejos[0].split())
    mas = (lx - (OESTE - 5)) // lp
    tabla = [list(map(int, f.split())) for f in filas]
    nuevo = []
    for j in range(lh):
        y, s = ly + (j + 0.5) * lp, ""
        for i in range(mas):
            x = lx - (mas - i - 0.5) * lp
            a, b = min(w + extra - 2, max(0, int((x - OESTE) / paso))), min(h - 2, max(0, int((y - y0) / paso)))
            pend = math.hypot(tabla[b][a + 1] - tabla[b][a], tabla[b + 1][a] - tabla[b][a]) / 10 / paso
            n = math.sin(x * 0.013 + 1.7 * math.sin(y * 0.009)) + math.sin(y * 0.017 + 1.3 * math.sin(x * 0.011))
            s += "1" if pend > 0.85 else "3" if pend + 0.12 * n > 0.24 else "2" if pend < 0.13 else "0"
        nuevo.append(s + lejos[1 + j].strip())

    osm = json.loads(Path(sys.argv[2]).read_text(encoding="utf-8"))["elements"]
    casas, caminos, huellas = [], [], []
    for e in osm:
        t, p = e.get("tags", {}), [aqui(q["lat"], q["lon"]) for q in e["geometry"]]
        if "building" in t:
            if p[0] == p[-1]: p = p[:-1]
            area = sum(p[i - 1][0] * p[i][1] - p[i][0] * p[i - 1][1] for i in range(len(p))) / 2
            if abs(area) < 18 or len(p) > 14: continue
            if area < 0: p.reverse()
            n = abs(math.sin(p[0][0] * 12.9 + p[0][1] * 78.2) * 43758.5) % 1
            alto = 3.2 if abs(area) < 45 else 5.8 + 3.2 * n
            estilo = "mamposteria" if n < 0.62 else "revoco" if n < 0.85 else "ocre"
            casas.append(f"casa {estilo} {alto:.1f} " + " ".join(f"{q:.1f}" for v in p for q in v))
            huellas.append((min(v[0] for v in p) - 3, max(v[0] for v in p) + 3, min(v[1] for v in p) - 3, max(v[1] for v in p) + 3))
        elif "highway" in t and all(OESTE + 40 < x < 2400 and y0 + 40 < y < 2200 for x, y in p):
            # Dentro del mapa y en su orla ya están los caminos de antes.
            fuera = [q for q in p if not (-60 < q[0] < 1190 and -60 < q[1] < 950)]
            if len(fuera) >= 2: caminos.append(f"camino {4.5 if t['highway'] == 'tertiary' else 3} " + " ".join(f"{q:.1f}" for v in fuera for q in v))
    afueras, quitados = [], 0
    for l in (AREN / "afueras.txt").read_text(encoding="utf-8").splitlines():
        p = l.split()
        if p and p[0] == "arbol" and any(a < float(p[1]) < b and c < float(p[2]) < d for a, b, c, d in huellas):
            quitados += 1
            continue
        if l.strip(): afueras.append(l)

    (AREN / "valle.txt").write_text(f"{OESTE} {y0} {paso} {w + extra} {h}\n" + "\n".join(filas) + "\n", newline="\n")
    (AREN / "cubierta_lejos.txt").write_text(f"{lx - mas * lp} {ly} {lp} {lw + mas} {lh}\n" + "\n".join(nuevo) + "\n", newline="\n")
    (AREN / "afueras.txt").write_text("\n".join(afueras + casas + caminos) + "\n", encoding="utf-8", newline="\n")
    for nombre, la, lo in (("Sobrecastell", 42.26796, 0.71953), ("Berganuy", 42.25640, 0.68212)):
        x, y = aqui(la, lo)
        print(f"{nombre}: ({x:.0f}, {y:.0f}), a {altura(x, y):.0f} m sobre el cero del mapa")
    print(len(casas), "casas,", len(caminos), "tramos de camino,", quitados, "árboles quitados de encima de las casas")


main()
