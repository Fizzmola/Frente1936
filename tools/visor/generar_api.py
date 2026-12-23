"""Escribe obj/Api.cs: las firmas de UnityApi.cs, con las clases que visor/Falso.cs implementa de verdad retiradas."""
import re
import sys
from pathlib import Path

raiz = Path(__file__).resolve().parents[2]
t = (raiz / "tests/Unity.CompileCheck/UnityApi.cs").read_text(encoding="utf-8-sig")
falso = (Path(__file__).parent / "Falso.cs").read_text(encoding="utf-8-sig")
for nombre in re.findall(r"^    public (?:static |sealed |abstract |partial )*(?:class|struct) (\w+)", falso, re.M):
    m = re.search(rf"^    public (?:static |sealed |abstract )*(?:class|struct) {nombre}\b[^\n]*", t, re.M)
    if not m:
        continue
    i = t.index("{", m.start())
    hondo = 0
    for j in range(i, len(t)):
        hondo += (t[j] == "{") - (t[j] == "}")
        if hondo == 0:
            break
    t = t[:m.start()] + t[j + 1:]
Path(sys.argv[1]).parent.mkdir(parents=True, exist_ok=True)
Path(sys.argv[1]).write_text(t, encoding="utf-8")
