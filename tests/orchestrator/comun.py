import json
import sys
from pathlib import Path

RAIZ = Path(__file__).resolve().parents[2]
sys.dont_write_bytecode = True
sys.path.insert(0, str(RAIZ / "tools/orchestrator"))

import cola as C  # noqa: E402
import modelos as M  # noqa: E402

CONFIG = json.loads((RAIZ / "tools/orchestrator/config.json").read_text(encoding="utf-8"))
MODELOS = json.loads((RAIZ / "docs/models.json").read_text(encoding="utf-8"))


def tarea(tid, **campos):
    t = {"id": tid, "titulo": f"Tarea {tid}", "prioridad": 2, "dependencias": [], "perfil": "NORMAL",
         "objetivo": "objetivo", "fuera_de_alcance": "lo demás", "archivos_previstos": [f"src/{tid}.txt"],
         "pruebas": [], "aceptacion": [{"tipo": "archivo", "ruta": f"src/{tid}.txt", "texto": "existe"}],
         "estado": "PENDIENTE"}
    t.update(campos)
    return C.completar(t)


def cola(*tareas):
    return {"esquema": 1, "tareas": list(tareas)}


def verificados(*proveedores):
    return {p: {e.clave: {"ok": True} for e in M.combinaciones(MODELOS, p)} for p in proveedores}
