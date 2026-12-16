"""CLI simulada de Claude y Codex. Lee un guion: un paso por invocación.

Reproduce el formato de salida, no la detección real de cuotas.
"""
import json
import os
import sys
import time
from pathlib import Path

base = Path(os.environ["FRENTE_SIMULADOR"])
nombre, args = sys.argv[1], sys.argv[2:]

if args[:2] == ["auth", "status"]:
    print(json.dumps({"loggedIn": True, "authMethod": "claude.ai", "apiProvider": "firstParty"}))
    sys.exit(0)
if args[:2] == ["login", "status"]:
    print("Logged in using ChatGPT", file=sys.stderr)
    sys.exit(0)

prompt = sys.stdin.buffer.read().decode("utf-8")
modelo = args[args.index("--model") + 1]
with open(base / "llamadas.jsonl", "a", encoding="utf-8") as f:
    f.write(json.dumps({"cli": nombre, "modelo": modelo, "args": args, "prompt": prompt,
                        "clave_api": sorted(k for k in os.environ if "API_KEY" in k or k == "GH_TOKEN")}) + "\n")
guion = json.loads((base / "guion.json").read_text(encoding="utf-8"))
paso = guion.pop(0) if guion else {"estado": "DONE"}
(base / "guion.json").write_text(json.dumps(guion), encoding="utf-8")

for ruta, texto in paso.get("archivos", {}).items():
    destino = Path(ruta)
    destino.parent.mkdir(parents=True, exist_ok=True)
    destino.write_text(texto, encoding="utf-8")
for ruta in paso.get("crear_fuera", []):
    Path(ruta).write_text("x", encoding="utf-8")
if paso.get("dormir"):
    time.sleep(paso["dormir"])

error = paso.get("error")
datos = {"estado": paso.get("estado", "DONE"), "resumen": paso.get("resumen", "hecho"), "pendiente": "",
         "limitaciones": "", "bloqueo": paso.get("bloqueo", ""), "tareas_nuevas": paso.get("tareas_nuevas", [])}
if nombre == "claude":
    print(json.dumps({"type": "system", "subtype": "init", "model": modelo + "-observado"}))
    if paso.get("limite"):
        print(json.dumps({"type": "rate_limit_event", "rate_limit_info": paso["limite"]}))
    fin = {"type": "result", "subtype": "success", "is_error": bool(error), "result": error or "texto"}
    if not error:
        fin["structured_output"] = datos
    print(json.dumps(fin))
else:
    print(json.dumps({"type": "turn.started"}))
    if error:
        print(json.dumps({"type": "turn.failed", "error": {"message": error}}))
    else:
        Path(args[args.index("--output-last-message") + 1]).write_text(json.dumps(datos), encoding="utf-8")
        print(json.dumps({"type": "turn.completed"}))
sys.exit(1 if error else 0)
