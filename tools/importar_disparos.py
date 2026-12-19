"""Recorta los disparos de las armas de The Free Firearm Sound Library (CC0) para Frente 1936.

Uso: py -3 -I tools/importar_disparos.py "<carpeta Prepared SFX Library>" game/Assets/Resources/Audio/Weapons

Origen: https://opengameart.org/content/the-free-firearm-sound-library (Ben Jaszczak et al., CC0).
Cada archivo original trae varias tomas de un disparo separadas por silencio. Para cada arma y
distancia se toman las dos primeras, se pasan a mono de 16 bits a 48 kHz, se normalizan a un pico
de 0,8 y se funden al final. No hay azar: el mismo origen da los mismos archivos.
Solo usa la biblioteca estándar de Python.
"""
import hashlib
import os
import struct
import sys
import wave

# destino: (archivo de origen, duración en segundos)
CLIPS = {
    "Rifle": [("Mosin Nagant/M_21P.wav", "Near", 1.4), ("Mosin Nagant/M_26P.wav", "Far", 1.6)],
    "Smg": [("Carl Gustav M45/G_31P.wav", "Near", 0.55), ("Carl Gustav M45/G_20P.wav", "Far", 0.75)],
    # F03-038: aproximaciones para el resto del arsenal; ver ASSET_LICENSES.md.
    "Carbine": [("1917/B_24P.wav", "Near", 1.3), ("1917/B_16P.wav", "Far", 1.5)],
    "Lmg": [("AK-47/C_28P.wav", "Near", 0.7), ("AK-47/C_31P.wav", "Far", 0.9)],
    "Pistol": [("1911/A_42P.wav", "Near", 0.8), ("1911/A_34P.wav", "Far", 0.9)],
    # F03-040: armas alternativas.
    "Shotgun": [("Model 12/K_22P.wav", "Near", 1.2), ("Model 12/K_17P.wav", "Far", 1.4)],
    "Lever": [("Model 1894/L_23P.wav", "Near", 1.2), ("Model 1894/L_17P.wav", "Far", 1.4)],
}
TAKES = 2
PEAK = 0.8
FADE = 0.12
PRE_ROLL = 0.004


def read_mono(path):
    w = wave.open(path, "rb")
    ch, width, rate, n = w.getnchannels(), w.getsampwidth(), w.getframerate(), w.getnframes()
    raw = w.readframes(n)
    w.close()
    if width not in (2, 3):
        raise SystemExit("formato no previsto en " + path)
    scale = 1 << (8 * width - 1)
    out = []
    step = width * ch
    for i in range(n):
        total = 0
        for c in range(ch):
            at = i * step + c * width
            total += int.from_bytes(raw[at:at + width], "little", signed=True)
        out.append(total / ch / scale)
    return out, rate


def onsets(samples, rate):
    """Inicio de cada toma: primera muestra que supera el 30 % del pico tras al menos 0,5 s de calma."""
    peak = max(abs(v) for v in samples)
    quiet = int(rate * 0.5)
    found, last = [], -quiet
    for i, v in enumerate(samples):
        if abs(v) >= 0.3 * peak:
            if i - last >= quiet:
                found.append(i)
            last = i
    return found


def halve(samples):
    """De 96 a 48 kHz: media de cada par, que también recorta lo más agudo."""
    return [(samples[i] + samples[i + 1]) / 2 for i in range(0, len(samples) - 1, 2)]


def write(path, samples, rate):
    peak = max(abs(v) for v in samples) or 1.0
    gain = PEAK / peak
    fade = int(rate * FADE)
    frames = bytearray()
    for i, v in enumerate(samples):
        k = 1.0 if i < len(samples) - fade else (len(samples) - i) / fade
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
    for name, items in CLIPS.items():
        for relative, distance, seconds in items:
            path = os.path.join(source, relative)
            samples, rate = read_mono(path)
            starts = onsets(samples, rate)
            if len(starts) < TAKES:
                raise SystemExit("pocas tomas en " + relative)
            print("origen", relative, sha(path), "tomas", [round(s / rate, 3) for s in starts])
            for take in range(TAKES):
                begin = max(0, starts[take] - int(rate * PRE_ROLL))
                piece = samples[begin:begin + int(rate * seconds)]
                if rate == 96000:
                    piece, out_rate = halve(piece), 48000
                else:
                    out_rate = rate
                out = os.path.join(target, "%s%s%d.wav" % (name, distance, take + 1))
                write(out, piece, out_rate)
                print("  ->", out, sha(out), "%.3f s" % (len(piece) / out_rate))


if __name__ == "__main__":
    main()
