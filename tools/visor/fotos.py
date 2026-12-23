"""Saca las fotos del visor: python tools/visor/fotos.py carpeta nombre [nombre...]

La carpeta (dentro o fuera del repositorio) es la que ha escrito Visor.exe. Usa Edge o Chrome sin ventana y un servidor
solo en 127.0.0.1. Deja nombre.png junto a cada nombre.json.
"""
import http.server
import subprocess
import sys
import tempfile
import threading
from pathlib import Path

raiz = Path(__file__).resolve().parents[2]
salida = Path(sys.argv[1]).resolve()
nombres = sys.argv[2:] or [f.stem for f in sorted(salida.glob("*.json"))]
listo = threading.Event()


class Servidor(http.server.SimpleHTTPRequestHandler):
    def translate_path(self, ruta):
        ruta = ruta.split("?")[0].lstrip("/")
        base = salida if ruta.startswith("escena/") else raiz
        destino = (base / ruta.removeprefix("escena/")).resolve()
        return str(destino if destino.is_relative_to(base) else raiz / "no")

    def do_POST(self):
        datos = self.rfile.read(int(self.headers["Content-Length"]))
        tipo, _, resto = self.path.partition("?")
        nombre = resto.split("&")[0]
        if tipo == "/foto" and nombre in nombres:
            (salida / f"{nombre}.png").write_bytes(datos)
        elif tipo == "/fin":
            print(resto, datos.decode("utf-8", "replace")[:900])
            listo.set()
        self.send_response(200)
        self.end_headers()

    def log_message(self, *_):
        pass


navegador = next(p for p in ("C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe", "C:/Program Files/Google/Chrome/Application/chrome.exe") if Path(p).exists())
servidor = http.server.ThreadingHTTPServer(("127.0.0.1", 0), Servidor)
threading.Thread(target=servidor.serve_forever, daemon=True).start()
for nombre in nombres:
    listo.clear()
    with tempfile.TemporaryDirectory(ignore_cleanup_errors=True) as perfil:
        p = subprocess.Popen([navegador, "--headless=new", f"--user-data-dir={perfil}", "--no-first-run", "--use-angle=d3d11", "--ignore-gpu-blocklist", f"http://127.0.0.1:{servidor.server_port}/tools/visor/visor.html?d=escena&e={nombre}"], stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
        if not listo.wait(60):
            print(nombre, "sin respuesta en 60 s")
        p.terminate()
        p.wait()
