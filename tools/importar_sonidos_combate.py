"""Prepara voces, explosiones, motor y golpes de metal de OpenGameArt para Frente 1936.

Uso: py -3 -I tools/importar_sonidos_combate.py CARPETA_DE_DESCARGAS game/Assets/Resources/Audio

La carpeta contiene dolor/, explosiones/, motor/ y metal/ con los archivos originales extraídos.
Pasa cada WAV a mono de 16 bits, iguala el pico y no toca la duración (el motor sigue cerrando el
bucle). El proyectil de mortero es la explosión grande a 0,72 de velocidad. Sin azar: el mismo
origen da los mismos archivos. Autores y licencias en docs/ASSET_LICENSES.md.
"""
import hashlib
import os
import struct
import sys
import wave

D = "dolor/x/player/"
CLIPS = [(D + "pain%d.wav" % n, "Voces/Dolor%d" % n, 0.7, 1.0) for n in range(1, 7)] + [
    (D + "die1.wav", "Voces/Caida1", 0.75, 1.0),
    (D + "die2.wav", "Voces/Caida2", 0.75, 1.0),
    (D + "deathh.wav", "Voces/Caida3", 0.75, 1.0),
    ("explosiones/x/explosions/explode.wav", "Impactos/ExplosionGrande", 0.95, 0.72),
    ("motor/x/engine-loop-heavy-pack/WAV/engine_heavy_loop.wav", "Motor", 0.6, 1.0),
    ("metal/clink1_0.wav", "Impactos/Metal1", 0.7, 1.0),
    ("metal/clink2.wav", "Impactos/Metal2", 0.7, 1.0),
    ("metal/clink3.wav", "Impactos/Metal3", 0.7, 1.0),
]


def convert(source, target, peak, speed):
    with wave.open(source, "rb") as w:
        channels, width, rate = w.getnchannels(), w.getsampwidth(), w.getframerate()
        raw = w.readframes(w.getnframes())
    if width != 2:
        raise SystemExit("formato no previsto en " + source)
    values = struct.unpack("<%dh" % (len(raw) // 2), raw)
    mono = [sum(values[i:i + channels]) / channels for i in range(0, len(values) - channels + 1, channels)]
    if speed != 1.0:
        slow = []
        for i in range(int((len(mono) - 1) / speed)):
            at = i * speed
            k = int(at)
            slow.append(mono[k] + (mono[k + 1] - mono[k]) * (at - k))
        mono = slow
    gain = peak * 32767 / max(1.0, max(abs(v) for v in mono))
    os.makedirs(os.path.dirname(target), exist_ok=True)
    with wave.open(target, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(rate)
        w.writeframes(struct.pack("<%dh" % len(mono), *(int(v * gain) for v in mono)))


for source, name, peak, speed in CLIPS:
    a, b = os.path.join(sys.argv[1], source), os.path.join(sys.argv[2], name + ".wav")
    convert(a, b, peak, speed)
    with open(a, "rb") as x, open(b, "rb") as y:
        print(name, os.path.getsize(b), hashlib.sha256(x.read()).hexdigest(), hashlib.sha256(y.read()).hexdigest()[:12])
