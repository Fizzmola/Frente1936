import json
import os
import shutil
import subprocess
import sys
import tempfile
import unittest
from pathlib import Path
from unittest import mock

from comun import C, RAIZ, cola, tarea, verificados  # noqa: F401  (primero: ajusta sys.path)

import gestor as G
import proveedores as P

SIMULADOR = Path(__file__).with_name("cli_simulada.py")


class ConRepo(unittest.TestCase):
    """Repositorio desechable con las CLI sustituidas por el simulador."""

    proveedores = ("claude", "codex")

    def setUp(self):
        self.tmp = Path(tempfile.mkdtemp(prefix="frente-test-")).resolve()
        self.addCleanup(self._limpiar)
        self.raiz, self.sim = self.tmp / "repo con espacios", self.tmp / "sim"
        self.sim.mkdir()
        (self.raiz / "tools/orchestrator").mkdir(parents=True)
        (self.raiz / "docs").mkdir()
        shutil.copy(RAIZ / "tools/orchestrator/config.json", self.raiz / "tools/orchestrator")
        shutil.copy(RAIZ / "docs/models.json", self.raiz / "docs")
        (self.raiz / "docs/STATUS.md").write_text("# Estado\n<!-- AUTO -->\n<!-- /AUTO -->\n", encoding="utf-8")
        (self.raiz / "docs/VALIDATION.md").write_text("# V\n<!-- AUTO -->\n<!-- /AUTO -->\n", encoding="utf-8")
        (self.raiz / "CLAUDE.md").write_text("guía\n", encoding="utf-8")
        (self.raiz / ".gitignore").write_text("/.orchestrator/\n*.tmp\n__pycache__/\n", encoding="utf-8")
        entorno = {"FRENTE_SIMULADOR": str(self.sim), "ANTHROPIC_API_KEY": "falsa", "OPENAI_API_KEY": "falsa",
                   "GH_TOKEN": "falso"}
        for parche in (mock.patch.dict(os.environ, entorno),
                       mock.patch.object(P, "resolver", lambda n: (
                           ([sys.executable, str(SIMULADOR), n], "") if n in self.proveedores
                           else (None, "no instalado")))):
            parche.start()
            self.addCleanup(parche.stop)
        os.environ.pop(P.MARCA_HIJO, None)
        self.g("init", "-q", "-b", "main")
        for k, v in (("user.name", "Prueba"), ("user.email", "prueba@example.invalid"), ("commit.gpgsign", "false"),
                     ("core.autocrlf", "false")):
            self.g("config", k, v)
        C.escribir_atomico(self.raiz / ".orchestrator/local.json", json.dumps(
            {"configurado": True, "modelos_verificados": verificados(*self.proveedores)}))
        self.salida, self.pausas = [], []

    def _limpiar(self):
        def forzar(f, ruta, _):
            os.chmod(ruta, 0o700)
            f(ruta)
        shutil.rmtree(self.tmp, onerror=forzar)

    def g(self, *a):
        return subprocess.run(["git", *a], cwd=self.raiz, check=True, capture_output=True, text=True,
                              encoding="utf-8").stdout.strip()

    def preparar(self, *tareas, guion=()):
        C.guardar(self.raiz / "docs/BACKLOG.json", cola(*tareas))
        self.g("add", "-A")
        self.g("commit", "-q", "-m", "base")
        self.guion(*guion)

    def guion(self, *pasos):
        (self.sim / "guion.json").write_text(json.dumps(list(pasos)), encoding="utf-8")

    def gestor(self, **limites):
        g = G.Gestor(self.raiz, decir=self.salida.append, dormir=self.pausas.append)
        g.lim.update(limites)
        g.cfg["exigir_configuracion_compartida"] = False
        return g

    def llamadas(self):
        f = self.sim / "llamadas.jsonl"
        return [json.loads(x) for x in f.read_text(encoding="utf-8").splitlines()] if f.exists() else []

    def estado(self, tid):
        return C.por_id(C.cargar(self.raiz / "docs/BACKLOG.json"), tid)

    def limpio(self):
        self.assertEqual(self.g("status", "--porcelain"), "")


def escribe(tid, texto="contenido", **extra):
    return {"archivos": {f"src/{tid}.txt": texto}, **extra}
