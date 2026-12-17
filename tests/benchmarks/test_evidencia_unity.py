import json
import subprocess
import sys
import tempfile
import unittest
from pathlib import Path

RAIZ = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(RAIZ / "tools"))
import evidencia_unity as ev  # noqa: E402

EDITOR = """Unity Editor version
Version is '6000.3.23f1 (abc123)'
Successfully changed project path to: {proyecto}/game
Reloading assemblies for play mode
Reloading assemblies for play mode
NullReferenceException: Object reference not set
  at Foo.Bar ()
"""


def git(carpeta, *args):
    subprocess.run(["git", "-C", str(carpeta), "-c", "user.name=t", "-c", "user.email=t@t", *args],
                   check=True, capture_output=True)


class Pruebas(unittest.TestCase):
    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory()
        self.t = Path(self.tmp.name)
        self.addCleanup(self.tmp.cleanup)
        self.proyecto = self.t / "copia"
        (self.proyecto / "game/ProjectSettings").mkdir(parents=True)
        (self.proyecto / "game/ProjectSettings/ProjectSettings.asset").write_text(
            "  companyName: Empresa\n  productName: Juego\n", encoding="utf-8")
        git(self.proyecto, "init", "-q")
        git(self.proyecto, "add", "-A")
        git(self.proyecto, "commit", "-q", "-m", "x")
        (self.proyecto / "sucio.txt").write_text("x", encoding="utf-8")
        self.local = self.t / "local"
        (self.local / "Unity/Editor").mkdir(parents=True)
        (self.local / "Unity/Editor/Editor.log").write_text(
            EDITOR.format(proyecto=self.proyecto.as_posix()), encoding="utf-8")
        self.perfil = self.t / "perfil"
        self.raiz = self.t / "otro"
        self.raiz.mkdir()

    def test_editor_sin_build_ni_benchmark(self):
        d = ev.reunir(self.raiz, self.local, self.perfil)
        log = d["editor"]["registros"]["Editor.log"]
        self.assertEqual(log["version"], "6000.3.23f1 (abc123)")
        self.assertEqual(log["entradas_en_play"], 2)
        self.assertEqual(log["excepciones"], 1)
        self.assertEqual(log["errores_cs"], 0)
        self.assertEqual(log["lineas_build"], 0)
        self.assertFalse(d["editor"]["registros"]["Editor-prev.log"]["encontrado"])
        c = d["editor"]["copia_probada"]
        self.assertEqual(c["archivos_modificados"], 1)
        self.assertTrue(c["sha"])
        self.assertFalse(c["misma_que_el_repositorio_actual"])
        self.assertFalse(d["build"]["en_copia_probada"]["existe"])
        self.assertFalse(d["build"]["player_log"]["encontrado"])
        self.assertFalse(d["rendimiento"]["copia_probada"]["encontrado"])
        texto = ev.markdown(d)
        for s in ("## Editor", "## Build de Windows", "## Rendimiento", "se probó otra copia",
                  "Resultado de la prueba manual: lo anota el usuario"):
            self.assertIn(s, texto)
        json.dumps(d)

    def test_vale_el_commit_del_momento_del_registro(self):
        # La copia avanza después de la prueba: no debe atribuirse el commit nuevo.
        import os
        import time
        antes = subprocess.run(["git", "-C", str(self.proyecto), "rev-parse", "--short", "HEAD"],
                               check=True, capture_output=True, text=True).stdout.strip()
        time.sleep(2.2)
        prueba = time.time() - 1.1
        os.utime(self.local / "Unity/Editor/Editor.log", (prueba, prueba))
        git(self.proyecto, "add", "-A")
        git(self.proyecto, "commit", "-q", "-m", "despues")
        c = ev.reunir(self.raiz, self.local, self.perfil)["editor"]["copia_probada"]
        self.assertEqual(c["sha_en_el_registro"], antes)
        self.assertNotEqual(c["sha"], antes)
        self.assertIn("ha cambiado de commit", ev.markdown(ev.reunir(self.raiz, self.local, self.perfil)))

    def test_build_player_log_y_benchmark(self):
        exe = self.proyecto / "build/windows/Frente1936.exe"
        exe.parent.mkdir(parents=True)
        exe.write_bytes(b"x")
        pl = self.perfil / "AppData/LocalLow/Empresa/Juego/Player.log"
        pl.parent.mkdir(parents=True)
        pl.write_text("Initialize engine version: 6000.3.23f1 (abc)\nInvalidOperationException: x\n", encoding="utf-8")
        res = self.proyecto / "benchmarks/results/20260101-000000-000000"
        res.mkdir(parents=True)
        (res / "a.1.csv").write_text("x", encoding="utf-8")
        (res / "b.1.csv.invalid").write_text("x", encoding="utf-8")
        (res / "resumen.md").write_text("x", encoding="utf-8")
        d = ev.reunir(self.raiz, self.local, self.perfil)
        self.assertTrue(d["build"]["en_copia_probada"]["existe"])
        p = d["build"]["player_log"]
        self.assertEqual(p["excepciones"], 1)
        self.assertIn("6000.3.23f1", p["version_unity"])
        b = d["rendimiento"]["copia_probada"]
        self.assertEqual(b["csv"], ["a.1.csv"])
        self.assertEqual(b["invalidos"], ["b.1.csv.invalid"])
        self.assertTrue(b["resumen"])

    def test_misma_copia_y_sin_registros(self):
        d = ev.reunir(self.proyecto, self.local, self.perfil)
        self.assertTrue(d["editor"]["copia_probada"]["misma_que_el_repositorio_actual"])
        d = ev.reunir(self.raiz, self.t / "vacio", self.perfil)
        self.assertIsNone(d["editor"]["copia_probada"]["ruta"])
        self.assertIn("no encontrado", ev.markdown(d))

    def test_salida_cero_y_json(self):
        r = subprocess.run([sys.executable, str(RAIZ / "tools/evidencia_unity.py"), "--json",
                            "--localappdata", str(self.t / "vacio"), "--userprofile", str(self.perfil)],
                           capture_output=True, text=True, encoding="utf-8")
        self.assertEqual(r.returncode, 0)
        self.assertEqual(json.loads(r.stdout)["resultado_manual"], "pendiente de anotar por el usuario")


if __name__ == "__main__":
    unittest.main()
