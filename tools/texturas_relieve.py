"""Relieve (mapas de normales), asfalto, ruido, hojas y hierba del pueblo real. Todo se calcula aquí, sin recursos ajenos.

Uso: python tools/texturas_relieve.py   (numpy y Pillow). Lee y escribe en game/Assets/Resources/Acabados.
"""
import math
import random
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

DIR = Path(__file__).resolve().parents[1] / "game/Assets/Resources/Acabados"
N = 1024
RNG = np.random.default_rng(1936)
FY, FX = np.meshgrid(np.fft.fftfreq(N) * N, np.fft.rfftfreq(N) * N, indexing="ij")
F = np.hypot(FX, FY)


def ruido(beta, alto=N, bajo=1):
    """Ruido que se repite sin costura, de 0 a 1."""
    e = np.fft.rfft2(RNG.standard_normal((N, N))) * np.where((F >= bajo) & (F <= alto), np.maximum(F, 1) ** (-beta / 2), 0)
    a = np.fft.irfft2(e, (N, N))
    return np.clip((a - a.mean()) / (a.std() * 5) + 0.5, 0, 1)


def suave(a, r):
    return np.fft.irfft2(np.fft.rfft2(a) * np.exp(-2 * (math.pi * r * F / N) ** 2), a.shape)


def normal(h, fuerza):
    gx, gy = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * fuerza, (np.roll(h, 1, 0) - np.roll(h, -1, 0)) * fuerza
    n = np.dstack([-gx, -gy, np.ones_like(h)])
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    return Image.fromarray(((n * 0.5 + 0.5) * 255).round().astype(np.uint8))


def relieve(nombre, fuerza, mortero=None):
    c = np.asarray(Image.open(DIR / f"{nombre}.jpg").convert("RGB").resize((N, N)), float) / 255
    luz = c.mean(2)
    if mortero:
        # Piedra con junta clara: lo que se parece a la junta queda hundido.
        junta = np.clip(1 - np.abs(c - np.array(mortero) / 255).max(2) / 0.09, 0, 1)
        h = 1.6 * (1 - suave(junta, 2.5)) + 0.35 * suave(luz, 1) + 0.25 * ruido(1.2)
    else:
        h = suave(luz, 1.2) - 0.7 * suave(luz, 40)
    normal(h, fuerza).save(DIR / f"n_{nombre}.jpg", quality=92)


def asfalto():
    grano, medio, mancha = ruido(0.2), ruido(1.2, bajo=20), ruido(2.4)
    # Grietas: cresta fina de un ruido ancho, solo en algunas zonas.
    g = np.abs(ruido(2.2, alto=60) - 0.5)
    grieta = np.clip(1 - g / 0.006, 0, 1) * np.clip((ruido(2.6, alto=6) - 0.5) * 8, 0, 1)
    arido = np.clip((suave(grano, 0.9) - 0.56) * 9, 0, 1)
    v = 0.3 + 0.1 * (medio - 0.5) + 0.12 * (mancha - 0.5) + 0.1 * arido + 0.12 * (grano - 0.5) - 0.13 * suave(grieta, 0.8)
    c = np.dstack([v * 1.02, v, v * 0.97])
    Image.fromarray((np.clip(c, 0, 1) * 255).astype(np.uint8)).save(DIR / "asfalto.jpg", quality=90)
    normal(suave(grano, 0.9) * 0.6 + 0.4 * arido - 1.2 * suave(grieta, 1), 1.6).save(DIR / "n_asfalto.jpg", quality=92)


def hojas():
    """Rama con hojas pequeñas; el gris claro se tiñe en el juego."""
    dado, k = random.Random(7), 2
    I = Image.new("RGBA", (512 * k, 512 * k), (92, 98, 70, 0))
    D = ImageDraw.Draw(I)
    for n in range(760):
        r, a = 225 * math.sqrt(dado.random()) * (0.82 + 0.18 * math.sin(n * 2.4)), dado.uniform(0, 2 * math.pi)
        x, y, g, s = 256 + r * math.cos(a), 256 + r * math.sin(a), dado.uniform(0, math.pi), dado.uniform(12, 22)
        # De atrás (oscuro) adelante (claro), y más claras arriba.
        v = 105 + 105 * n / 760 + 26 * (256 - y) / 256 + dado.uniform(-14, 14)
        ux, uy = math.cos(g), math.sin(g)
        p = [(x + ux * s * t - uy * w * s, y + uy * s * t + ux * w * s) for t, w in ((-1, 0), (-0.4, 0.33), (0.3, 0.3), (1, 0), (0.3, -0.3), (-0.4, -0.33))]
        tono = tuple(int(min(255, v * q)) for q in (1.0 + dado.uniform(-0.06, 0.1), 1.0, 0.82))
        D.polygon([(a * k, b * k) for a, b in p], fill=tono + (255,))
        D.line([(x - ux * s) * k, (y - uy * s) * k, (x + ux * s) * k, (y + uy * s) * k], fill=tuple(int(q * 0.8) for q in tono) + (255,), width=k)
    guarda(I, "hojas.png")


def hierba():
    dado, k = random.Random(11), 2
    I = Image.new("RGBA", (512 * k, 512 * k), (150, 146, 100, 0))
    D = ImageDraw.Draw(I)
    for n in range(95):
        x, alto, cae = dado.gauss(256, 80), dado.uniform(170, 490), dado.gauss(0, 70)
        ancho, v = dado.uniform(3.5, 7), 120 + 100 * n / 95 + dado.uniform(-15, 15)
        izq, der = [], []
        for j in range(9):
            t = j / 8
            px, py, w = x + cae * t * t, 512 - alto * t, ancho * (1 - t) ** 0.7
            izq.append(((px - w) * k, py * k))
            der.append(((px + w) * k, py * k))
        D.polygon(izq + der[::-1], fill=(int(min(255, v * 1.05)), int(min(255, v)), int(v * 0.72), 255))
    guarda(I, "hierba.png")


def guarda(I, nombre):
    """Reduce y extiende el color bajo lo transparente, para que no salgan bordes negros."""
    I = I.resize((512, 512), Image.LANCZOS)
    a = np.asarray(I, float)
    peso, color = a[..., 3:] / 255, a[..., :3]
    fondo = np.asarray(Image.fromarray((color * peso).astype(np.uint8)).filter(ImageFilter.GaussianBlur(9)), float) / np.maximum(np.asarray(Image.fromarray((peso[..., 0] * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(9)), float)[..., None] / 255, 0.02)
    media = (color * peso).sum((0, 1)) / peso.sum()
    fondo = np.where(peso.sum() > 0, np.clip(fondo, media * 0.6, 255), media)
    Image.fromarray(np.dstack([np.where(peso > 0.5, color, fondo), a[..., 3]]).clip(0, 255).astype(np.uint8), "RGBA").save(DIR / nombre)


if __name__ == "__main__":
    for nombre, fuerza, mortero in (("mamposteria", 1.5, (172, 152, 124)), ("silleria", 3, None), ("caliza", 3, None), ("cal_blanca", 3.5, None), ("cal_ocre", 3.5, None),
                                    ("cal_tierra", 3.5, None), ("teja", 4, None), ("madera", 3, None), ("empedrado", 5, None), ("tierra", 4, None), ("paja", 3, None)):
        relieve(nombre, fuerza, mortero)
    asfalto()
    hojas()
    hierba()
    Image.fromarray((np.dstack([ruido(2.2), ruido(1.4), ruido(2.8, alto=24)]) * 255).astype(np.uint8)).resize((512, 512)).save(DIR / "ruido.jpg", quality=93)
