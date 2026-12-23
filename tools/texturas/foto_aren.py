"""Prepara las texturas fotográficas de Arén a partir de los originales de Poly Haven (CC0).

Uso: python tools/texturas/foto_aren.py carpeta_con_los_originales

Los originales (2K, JPG y PNG) están en la lista de docs/ASSET_LICENSES.md. Escribe en game/Assets/Resources/Foto:
nombre.jpg (color), n_nombre.jpg (relieve, OpenGL) y m_nombre.jpg (rojo: oclusión, verde: rugosidad, azul: altura).
Se cambia el tono medio para que casen con la paleta del pueblo; hojas.png e hierba.png se componen con recortes sueltos.
Necesita numpy, Pillow y scipy.
"""
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage

O = Path(sys.argv[1])
D = Path(__file__).resolve().parents[2] / "game/Assets/Resources/Foto"
D.mkdir(exist_ok=True)
# nombre: original, lado, tono medio, cuánto color propio conserva
LISTA = {
    "mamposteria": ("castle_wall_slates", 2048, (158, 143, 120), 0.75),
    "sillarejo": ("medieval_blocks_05", 2048, (168, 146, 116), 0.8),
    "caliza": ("rock_face_03", 1024, (188, 172, 146), 0.35),
    "roca": ("rock_face_03", 1024, (158, 147, 128), 0.6),
    "teja": ("clay_roof_tiles_02", 2048, (164, 113, 82), 0.62),
    "madera": ("weathered_brown_planks", 1024, (124, 96, 73), 0.8),
    "empedrado": ("cobblestone_floor_08", 2048, (137, 129, 115), 0.8),
    "tierra": ("dry_ground_rocks", 2048, (160, 135, 104), 0.7),
    "pasto": ("forrest_ground_01", 2048, (121, 121, 76), 0.9),
    "lejos": ("aerial_grass_rock", 1024, (120, 119, 78), 0.45),
    "asfalto": ("asphalt_02", 1024, (92, 90, 87), 1.0),
    "corteza": ("pine_bark", 1024, (104, 88, 72), 0.55),
}


def lee(original, mapa, lado, modo="RGB"):
    f = next(O.glob(f"{original}_{mapa}_*k.*"))
    return np.asarray(Image.open(f).convert(modo).resize((lado, lado), Image.LANCZOS), np.float32) / 255


def guarda(nombre, a, calidad=88):
    Image.fromarray((np.clip(a, 0, 1) * 255 + 0.5).astype(np.uint8)).save(D / f"{nombre}.jpg", quality=calidad, subsampling=0 if nombre[1] == "_" else 2)


def tono(a, medio, propio):
    """Lleva la media al tono pedido, en luz lineal, y rebaja el color propio."""
    lin = a ** 2.2
    gris = lin @ np.array([0.3, 0.59, 0.11], np.float32)
    lin = gris[..., None] + (lin - gris[..., None]) * propio
    return np.clip(lin * ((np.array(medio, np.float32) / 255) ** 2.2 / lin.mean((0, 1))), 0, 1) ** (1 / 2.2)


def mapas(nombre, original, lado):
    guarda("n_" + nombre, lee(original, "nor_gl", lado), 90)
    m = lee(original, "arm", min(lado, 1024))
    h = lee(original, "disp", min(lado, 1024), "L")
    h = (h - np.percentile(h, 0.5)) / max(1e-3, np.percentile(h, 99.5) - np.percentile(h, 0.5))
    guarda("m_" + nombre, np.dstack([m[..., 0], m[..., 1], h]), 86)


def ruido(lado, celdas, semilla):
    """Manchas suaves que se repiten sin costura."""
    r = np.random.default_rng(semilla).random((celdas, celdas)).astype(np.float32)
    return ndimage.zoom(np.tile(r, (3, 3)), lado / celdas, order=3)[lado:2 * lado, lado:2 * lado]


def enlucidos():
    """Cal y revocos: el desconchado de la foto, solo a manchas y con la pasta de color propia de cada casa."""
    lado = 2048
    foto, liso = lee("white_rough_plaster", "diff", lado), lee("plastered_wall_04", "diff", lado).mean(2)
    n0, n1 = lee("white_rough_plaster", "nor_gl", lado), lee("plastered_wall_04", "nor_gl", lado)
    a0, a1 = lee("white_rough_plaster", "arm", 1024), lee("plastered_wall_04", "arm", 1024)
    h0 = lee("white_rough_plaster", "disp", 1024, "L")
    for k, (nombre, medio, roto) in enumerate((("cal_blanca", (222, 214, 196), 0.62), ("cal_ocre", (207, 176, 130), 0.42), ("cal_tierra", (182, 153, 118), 0.5))):
        giro = lambda q, k=k: np.roll(np.rot90(q, k), (k * 391 * q.shape[0] // 2048, k * 717 * q.shape[0] // 2048), (0, 1))
        f = giro(foto)
        lum = f.mean(2)
        hueco = np.clip((0.66 - lum) * 5, 0, 1) * np.clip((ruido(lado, 5, 40 + k) - (1 - roto)) * 5, 0, 1)
        hueco = ndimage.gaussian_filter(hueco, 0.8, mode="wrap")[..., None]
        pasta = np.array(medio, np.float32) / 255
        grano = (giro(liso) / liso.mean())[..., None] ** 0.7 * (lum / ndimage.gaussian_filter(lum, 24, mode="wrap"))[..., None] ** 0.22
        lavado = 0.9 + 0.2 * ruido(lado, 9, 60 + k)[..., None] * (0.8 + 0.4 * ruido(lado, 40, 70 + k)[..., None])
        a = pasta * grano * lavado
        barro = np.array([0.6, 0.5, 0.38], np.float32) * (0.55 + 0.75 * lum[..., None])
        a = a * (1 - hueco) + barro * hueco
        guarda(nombre, a)
        w = np.maximum(hueco, 0.18)
        guarda("n_" + nombre, giro(n1) * (1 - w) + giro(n0) * w, 90)
        c = np.asarray(Image.fromarray((hueco[..., 0] * 255).astype(np.uint8)).resize((1024, 1024)), np.float32)[..., None] / 255
        m = giro(a1) * (1 - c) + giro(a0) * c
        guarda("m_" + nombre, np.dstack([m[..., 0], np.maximum(m[..., 1], 0.72), 0.85 * (1 - c[..., 0]) + giro(h0) * 0.6 * c[..., 0]]), 86)


def recortes(original, mapa, alfa, minimo, caja=(0, 0, 1, 1)):
    """Hojas o matas sueltas de una lámina, con su transparencia."""
    c = np.asarray(Image.open(next(O.glob(f"{original}_{mapa}_2k.jpg"))).convert("RGB"), np.uint8)
    a = np.asarray(Image.open(next(O.glob(f"{original}_{alfa}_2k.png"))).convert("L").resize(c.shape[1::-1]), np.uint8)
    h, w = a.shape
    x0, y0, x1, y1 = [int(q * (w if i % 2 == 0 else h)) for i, q in enumerate(caja)]
    c, a = c[y0:y1, x0:x1], a[y0:y1, x0:x1]
    # Abrir quita los hilos que unen los recortes con el borde de la lámina.
    solido = ndimage.binary_opening(a > 110, iterations=3) if minimo > 2500 else a > 110
    grupo, cuantos = ndimage.label(ndimage.binary_dilation(solido, iterations=3))
    salida = []
    for k, s in enumerate(ndimage.find_objects(grupo)):
        m = (grupo[s] == k + 1) & (a[s] > 60)
        if m.sum() < minimo:
            continue
        salida.append(Image.fromarray(np.dstack([c[s], np.where(m, a[s], 0)]).astype(np.uint8), "RGBA"))
    return salida


def sangra(im):
    """Lleva el color de la hoja por debajo de lo transparente: sin halos oscuros al reducir."""
    a = np.asarray(im, np.float32)
    w = a[..., 3:] / 255
    color, peso = a[..., :3] * w, w.copy()
    for s in (2, 6, 20, 60):
        color += ndimage.gaussian_filter(a[..., :3] * w, (s, s, 0)) * 0.02
        peso += ndimage.gaussian_filter(w, (s, s, 0)) * 0.02
    media = (a[..., :3] * w).sum((0, 1)) / w.sum()
    r = np.where(peso > 1e-4, color / np.maximum(peso, 1e-4), media)
    return Image.fromarray(np.dstack([np.clip(r, 0, 255), a[..., 3]]).astype(np.uint8), "RGBA")


def tinta(im, medio, propio=0.6):
    a = np.asarray(im, np.float32) / 255
    m = a[..., 3] > 0.5
    c = tono(a[..., :3][m][None], medio, propio)[0]
    s = a.copy()
    s[..., :3][m] = c
    return Image.fromarray((s * 255).astype(np.uint8), "RGBA")


def ramas():
    """Cuatro ramas con hojas de verdad: encina, chopo, almendro y boj."""
    rng = np.random.default_rng(1936)
    ovaladas = recortes("island_tree_02", "leaves_diff", "leaves_alpha", 9000)
    corazon = [q for q in recortes("shrub_03", "diff", "alpha", 12000) if q.height > 150 and q.width / q.height > 0.55][:6]
    largas = [q for q in recortes("shrub_02", "diff", "alpha", 9000, (0.12, 0, 1, 1)) if q.height > q.width * 1.8]
    print("hojas:", len(ovaladas), len(corazon), len(largas))
    lamina = Image.new("RGBA", (2048, 2048), (0, 0, 0, 0))
    for k, (hojas, medida, cuantas, medio) in enumerate(((ovaladas, 48, 1500, (92, 102, 60)), (corazon, 56, 1000, (112, 124, 66)), (largas, 72, 1300, (118, 126, 88)), (ovaladas, 40, 1900, (106, 112, 66)))):
        hojas = [tinta(q, medio, 0.55) for q in hojas]
        im = Image.new("RGBA", (1024, 1024), (0, 0, 0, 0))
        d = ImageDraw.Draw(im)
        puntas = []

        def tallo(x, y, a, largo, grueso, nivel):
            n = 8
            for i in range(n):
                nx, ny = x + np.cos(a) * largo / n, y - np.sin(a) * largo / n
                d.line([x, y, nx, ny], fill=(84, 68, 50, 255), width=max(2, int(grueso * (1 - i / n * 0.6))))
                x, y = nx, ny
                a += rng.normal(0, 0.09)
                puntas.append((x, y, a))
                if nivel < 2:
                    tallo(x, y, a + rng.choice((-1, 1)) * rng.uniform(0.5, 1.0), largo * rng.uniform(0.5, 0.72) * (1 - i / n * 0.4), grueso * 0.55, nivel + 1)
        tallo(512, 960, np.pi / 2, 640, 13, 0)
        orden = rng.permutation(len(puntas))
        for j in range(cuantas):
            x, y, a = puntas[orden[j % len(orden)]]
            x, y = x + rng.normal(0, 30), y + rng.normal(0, 30)
            q = hojas[rng.integers(len(hojas))]
            alto = medida * rng.uniform(0.7, 1.15)
            q = q.resize((max(4, int(q.width * alto / q.height)), int(alto)), Image.LANCZOS)
            luz = 0.55 + 0.55 * j / cuantas + rng.normal(0, 0.07)
            v = np.asarray(q, np.float32).copy()
            v[..., :3] = np.clip(v[..., :3] * luz * np.array([1 + rng.normal(0, 0.05), 1, 1]), 0, 255)
            q = Image.fromarray(v.astype(np.uint8), "RGBA").rotate(np.degrees(a + rng.choice((-1, 1)) * rng.uniform(0.2, 1.1)) - 90, expand=True, resample=Image.BICUBIC)
            px, py = int(x - q.width / 2 + np.cos(a) * alto * 0.25), int(y - q.height / 2 - np.sin(a) * alto * 0.25)
            if 6 < px < 1018 - q.width and 6 < py < 1018 - q.height:
                im.alpha_composite(q, (px, py))
        lamina.paste(sangra(im), (k % 2 * 1024, k // 2 * 1024))
    lamina.save(D / "hojas.png", optimize=True)


def matas():
    """Ocho matas de hierba: cuatro verdes y, debajo, cuatro secas."""
    lamina = Image.new("RGBA", (2048, 1024), (0, 0, 0, 0))
    for fila, (mapa, medio) in enumerate((("diff", (116, 126, 66)), ("dry_diff", (172, 150, 98)))):
        q = sorted(recortes("grass_medium_01", mapa, "alpha", 2500, (0, 0.77, 1, 1)), key=lambda q: -q.width * q.height)
        q = [x for x in q if x.width > 120 and x.height > 90][:5]
        print("matas:", [x.size for x in q])
        for k in range(4):
            im = Image.new("RGBA", (512, 512), (0, 0, 0, 0))
            # Cada casilla reúne varias matas para que un solo cuadro ya sea tupido.
            for j in range(3):
                m = tinta(q[(k + j) % len(q)], medio, 0.8)
                z = (0.98 - 0.16 * j) * 500 / m.width if j == 0 else (0.62 + 0.1 * k / 4) * 500 / m.width
                z = min(z, 480 / m.height)
                m = m.crop((0, 0, m.width, int(m.height * 0.86)))
                m = m.resize((int(m.width * z), int(m.height * z)), Image.LANCZOS)
                if (j + k) % 2:
                    m = m.transpose(Image.FLIP_LEFT_RIGHT)
                x = (512 - m.width) // 2 if j == 0 else (6 if j == 1 else 506 - m.width)
                im.alpha_composite(m, (max(0, x), 508 - m.height))
            lamina.paste(sangra(im), (k * 512, fila * 512))
    lamina.save(D / "hierba.png", optimize=True)


if __name__ == "__main__":
    # Con "plantas" detrás de la carpeta, solo se rehacen las láminas de hojas y hierba.
    if len(sys.argv) < 3:
        for nombre, (original, lado, medio, propio) in LISTA.items():
            guarda(nombre, tono(lee(original, "diff", lado), medio, propio))
            mapas(nombre, original, lado)
        enlucidos()
    ramas()
    matas()
    print(f"{sum(f.stat().st_size for f in D.glob('*.*')) / 1e6:.1f} MB en {D}")
