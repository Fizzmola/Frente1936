"""Recorta los sonidos de cerrojo y recarga (CC0) de Frente 1936.

Uso: py -3 -I tools/importar_recargas.py <carpeta con springy/ y bmac/> game/Assets/Resources/Audio/Weapons

Orígenes, ambos CC0 en OpenGameArt (ver docs/ASSET_LICENSES.md):
  springy/  SpringySpringo, «Gun Reload Sounds»: shotguncock_0.wav, assaultriflereload1_0.wav
  bmac/     BMacZero, «Gun Reload Sound Effects»: clipload1.wav, clipload2.wav
Cada corte se pasa a mono de 16 bits a 44,1 kHz, con pico de 0,6 (por debajo de los disparos),
un fundido de entrada de 3 ms y otro de salida de 20 ms. Solo usa la biblioteca estándar.
"""
import hashlib
import os
import struct
import sys
import wave

# destino: (origen, desde s, hasta s)
CUTS = {
    # Montaje de escopeta: el tirón atrás y el empuje adelante hacen de cerrojo del fusil.
    "RifleBoltOpen": ("springy/shotguncock_0.wav", 0.03, 0.205),
    "RifleBoltClose": ("springy/shotguncock_0.wav", 0.205, 0.46),
    # Peine: los cartuchos entran en el depósito.
    "RifleClip1": ("bmac/clipload1.wav", 0.0, 0.26),
    "RifleClip2": ("bmac/clipload2.wav", 0.0, 0.21),
    # Cargador del subfusil: fuera, dentro y montar.
    "SmgMagOut": ("springy/assaultriflereload1_0.wav", 0.13, 0.40),
    "SmgMagIn": ("springy/assaultriflereload1_0.wav", 1.02, 1.19),
    "SmgCharge": ("springy/assaultriflereload1_0.wav", 1.19, 1.52),
    # F03-040: cada cartucho que entra en el depósito tubular de la escopeta o la carabina de palanca.
    "ShellIn": ("bmac/singlebullet1.wav", 0.0, 0.30),
}
PEAK = 0.6
FADE_IN = 0.003
FADE_OUT = 0.02


def read_mono(path):
    w = wave.open(path, "rb")
    ch, width, rate, n = w.getnchannels(), w.getsampwidth(), w.getframerate(), w.getnframes()
    raw = w.readframes(n)
    w.close()
    if width != 2:
        raise SystemExit("formato no previsto en " + path)
    out = []
    for i in range(n):
        total = sum(int.from_bytes(raw[(i * ch + c) * 2:(i * ch + c) * 2 + 2], "little", signed=True) for c in range(ch))
        out.append(total / ch / 32768)
    return out, rate


def write(path, samples, rate):
    peak = max(abs(v) for v in samples) or 1.0
    gain = PEAK / peak
    fade_in, fade_out = max(1, int(rate * FADE_IN)), max(1, int(rate * FADE_OUT))
    frames = bytearray()
    for i, v in enumerate(samples):
        k = min(1.0, i / fade_in, (len(samples) - i) / fade_out)
        frames += struct.pack("<h", int(max(-1.0, min(1.0, v * gain * k)) * 32767))
    w = wave.open(path, "wb")
    w.setnchannels(1)
    w.setsampwidth(2)
    w.setframerate(rate)
    w.writeframes(bytes(frames))
    w.close()


def sha(path):
    with open(path, "rb") as f:
        return hashlib.sha256(f.read()).hexdigest()


def main():
    source, target = sys.argv[1], sys.argv[2]
    os.makedirs(target, exist_ok=True)
    seen = set()
    for name, (relative, start, end) in CUTS.items():
        path = os.path.join(source, relative)
        if relative not in seen:
            print("origen", relative, sha(path))
            seen.add(relative)
        samples, rate = read_mono(path)
        piece = samples[int(start * rate):int(end * rate)]
        out = os.path.join(target, name + ".wav")
        write(out, piece, rate)
        print("  ->", out, sha(out), "%.3f s" % (len(piece) / rate))


if __name__ == "__main__":
    main()
