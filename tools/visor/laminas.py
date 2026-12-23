"""Lámina con cada edificio de un escenario visto desde la calle, sin abrir Unity.

Uso: python tools/visor/laminas.py escenario carpeta [--plantas 0-11] [--antes carpeta_anterior] [--visor ruta/Visor.exe]

Deja en la carpeta un PNG por edificio, laminas.json con la huella de su geometría y laminas.html para verlos juntos.
Con --antes marca los edificios cuya geometría o colores han cambiado desde otra lámina, y termina con código 1 si hay
alguno. Solo biblioteca estándar, más el visor compilado (dotnet build tools/visor -c Release) y Edge o Chrome.
"""
import argparse
import hashlib
import html
import json
import subprocess
import sys
from pathlib import Path

AQUI = Path(__file__).resolve().parent
LOTE = 4


def main():
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument("escenario")
    p.add_argument("carpeta", type=Path)
    p.add_argument("--plantas", default="0-11")
    p.add_argument("--antes", type=Path)
    p.add_argument("--visor", type=Path)
    a = p.parse_args()
    visor = a.visor or next(iter(sorted((AQUI / "bin").rglob("Visor.exe"))), None)
    if visor is None:
        sys.exit("falta compilar el visor: dotnet build tools/visor -c Release")
    desde, _, hasta = a.plantas.partition("-")
    numeros = list(range(int(desde), int(hasta or desde) + 1))
    a.carpeta.mkdir(parents=True, exist_ok=True)
    antes = json.loads((a.antes / "laminas.json").read_text(encoding="utf-8")) if a.antes else {}
    huellas, fallos = {}, []
    # Por lotes: las mallas de un pueblo entero ocupan cientos de megas por vista.
    for i in range(0, len(numeros), LOTE):
        nombres = [f"planta{n}" for n in numeros[i:i + LOTE]]
        r = subprocess.run([str(visor), a.escenario, str(a.carpeta), *(f"{n}:{n}" for n in nombres)], capture_output=True)
        if r.returncode:
            sys.exit("el visor ha fallado:\n" + r.stderr.decode("utf-8", "replace")[-1500:])
        subprocess.run([sys.executable, str(AQUI / "fotos.py"), str(a.carpeta), *nombres], capture_output=True)
        for n in nombres:
            malla = a.carpeta / f"{n}.bin"
            huellas[n] = hashlib.sha256(malla.read_bytes() + (a.carpeta / f"{n}.json").read_bytes()).hexdigest()[:16]
            malla.unlink()
            if not (a.carpeta / f"{n}.png").exists():
                fallos.append(n)
    cambios = [n for n in huellas if a.antes and antes.get(n) != huellas[n]]
    (a.carpeta / "laminas.json").write_text(json.dumps(huellas, indent=1), encoding="utf-8")
    fichas = []
    for n in huellas:
        vieja = f'<img src="{html.escape((a.antes / (n + ".png")).resolve().as_uri())}">' if n in cambios and n in antes else ""
        fichas.append(f'<figure class="{"cambia" if n in cambios else ""}">{vieja}<img src="{n}.png"><figcaption>{n}'
                      f'{" · ha cambiado" if n in cambios else ""}</figcaption></figure>')
    (a.carpeta / "laminas.html").write_text(
        '<!doctype html><meta charset="utf-8"><title>Láminas de ' + html.escape(a.escenario) + "</title><style>"
        "body{font:14px sans-serif;background:#222;color:#eee;display:flex;flex-wrap:wrap;gap:12px}"
        "figure{margin:0;padding:6px;background:#333}.cambia{background:#a50}img{width:460px;display:block}</style>"
        + "".join(fichas), encoding="utf-8")
    print(f"{len(huellas)} edificios, {len(cambios)} cambiados: {', '.join(cambios) or '-'}; sin foto: {', '.join(fallos) or '-'}")
    return 1 if cambios or fallos else 0


if __name__ == "__main__":
    sys.exit(main())
