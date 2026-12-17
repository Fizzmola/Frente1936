"""Trabajo alterno entre el PC y la nube: entorno, tareas ocupadas e integración sin pisarse."""
import json
import os
import shutil
import subprocess
import time
import unittest
from unittest import mock

from base import ConRepo, escribe
from comun import C, RAIZ, cola, tarea, verificados

import entorno
import gestor as G

A, B, U = "F02-101", "F02-102", "F03-101"


class ColaPura(unittest.TestCase):
    def test_la_nube_no_elige_tareas_del_pc(self):
        q = cola(tarea(U, prioridad=1, entorno="pc"), tarea(A, prioridad=2))
        self.assertEqual(C.seleccionar(q, ["F02", "F03"], "pc")["id"], U)
        self.assertEqual(C.seleccionar(q, ["F02", "F03"], "remoto")["id"], A)

    def test_salta_las_ocupadas_por_otra_sesion(self):
        q = cola(tarea(A, prioridad=1), tarea(B, prioridad=2))
        self.assertEqual(C.seleccionar(q, ["F02"], "pc", {A})["id"], B)
        self.assertIsNone(C.seleccionar(q, ["F02"], "pc", {A, B}))

    def test_en_curso_de_otro_entorno_no_se_toca(self):
        q = cola(tarea(U, estado="EN CURSO", entorno="pc"), tarea(A))
        self.assertIsNone(C.seleccionar(q, ["F02", "F03"], "remoto"))

    def test_entorno_desconocido_no_es_valido(self):
        self.assertTrue(any("entorno" in e for e in C.errores(cola(tarea(A, entorno="luna")))))

    def test_fusionar_conserva_el_trabajo_de_las_dos_sesiones(self):
        suya = cola(tarea(A), tarea(B, estado="HECHA"), tarea("F02-103"))
        nuestra = cola(tarea(A, estado="HECHA"), tarea(B), tarea("F02-104"))
        f = C.fusionar(suya, nuestra, {A})
        estados = {t["id"]: t["estado"] for t in f["tareas"]}
        self.assertEqual(estados, {A: "HECHA", B: "HECHA", "F02-103": "PENDIENTE", "F02-104": "PENDIENTE"})


class ArchivoBloqueado(unittest.TestCase):
    def test_espera_a_que_otro_proceso_suelte_el_archivo(self):
        import repo
        from pathlib import Path
        with mock.patch.object(Path, "read_bytes", side_effect=[PermissionError(), PermissionError(), b"hola"]):
            self.assertEqual(repo.leer_con_paciencia(Path("x"), espera=0), b"hola")
        with mock.patch.object(Path, "read_bytes", side_effect=PermissionError()):
            self.assertIsNone(repo.leer_con_paciencia(Path("x"), intentos=3, espera=0))


class Entorno(unittest.TestCase):
    def test_detecta_la_nube_y_admite_forzarlo(self):
        with mock.patch.dict(os.environ, {"CLAUDE_CODE_REMOTE": "true", "FRENTE_ENTORNO": ""}):
            self.assertEqual(entorno.actual(), "remoto")
        with mock.patch.dict(os.environ, {"CLAUDE_CODE_REMOTE": "", "FRENTE_ENTORNO": "pc"}):
            self.assertEqual(entorno.actual(), "pc")
        with mock.patch.dict(os.environ, {"CLAUDE_CODE_REMOTE": "", "FRENTE_ENTORNO": ""}):
            self.assertEqual(entorno.actual(), "pc" if os.name == "nt" else "remoto")

    @unittest.skipIf(os.name == "nt" or shutil.which("bash") is None, "simula la nube con órdenes de Linux")
    def test_hook_exige_el_sdk_10_y_no_solo_dotnet(self):
        import tempfile
        from pathlib import Path

        def ejecutar(sdks_sistema, sdks_locales=None):
            with tempfile.TemporaryDirectory() as tmp:
                tmp = Path(tmp)
                binarios, casa = tmp / "bin", tmp / "casa"
                binarios.mkdir(), casa.mkdir()
                for orden in ("grep", "cat"):
                    (binarios / orden).symlink_to(shutil.which(orden))

                def falsa(ruta, cuerpo):
                    ruta.write_text("#!" + shutil.which("bash") + "\n" + cuerpo + "\n")
                    ruta.chmod(0o755)
                falsa(binarios / "curl", "exit 22")  # el proxy rechaza el instalador oficial
                falsa(binarios / "id", "echo 0")
                falsa(binarios / "apt-get", f'echo "$*" >> "{tmp}/apt.log"')
                if sdks_sistema is not None:
                    falsa(binarios / "dotnet", f'[ "$1" = --list-sdks ] && printf "{sdks_sistema}"')
                if sdks_locales is not None:
                    (casa / ".dotnet").mkdir()
                    falsa(casa / ".dotnet/dotnet", f'[ "$1" = --list-sdks ] && printf "{sdks_locales}"')
                env = {"PATH": str(binarios), "HOME": str(casa), "CLAUDE_CODE_REMOTE": "true",
                       "CLAUDE_PROJECT_DIR": str(RAIZ), "CLAUDE_ENV_FILE": str(tmp / "env")}
                r = subprocess.run([shutil.which("bash"), str(RAIZ / "tools/sesion_inicio.sh")], env=env,
                                   capture_output=True, text=True, timeout=60)
                apt = (tmp / "apt.log").read_text() if (tmp / "apt.log").exists() else ""
                envf = (tmp / "env").read_text() if (tmp / "env").exists() else ""
                return r.stdout, apt, envf

        salida, apt, _ = ejecutar("")  # solo runtime
        self.assertIn("install -y -qq dotnet-sdk-10.0", apt)
        self.assertIn("No se pudo instalar el SDK 10", salida)
        _, apt, _ = ejecutar("8.0.404 [/usr/lib/dotnet/sdk]\\n")  # otro SDK
        self.assertIn("dotnet-sdk-10.0", apt)
        salida, apt, _ = ejecutar("8.0.404 [x]\\n10.0.116 [/usr/lib/dotnet/sdk]\\n")
        self.assertEqual(apt, "")
        self.assertNotIn("Instalando", salida)
        salida, apt, envf = ejecutar("10.0.116 [x]\\n", sdks_locales="")  # ~/.dotnet sin SDK 10
        self.assertEqual(apt, "")
        self.assertNotIn(".dotnet", envf)
        _, apt, envf = ejecutar(None, sdks_locales="10.0.100 [x]\\n")
        self.assertEqual(apt, "")
        self.assertIn(".dotnet", envf)

    def test_hook_de_inicio_valido_y_con_alternativa_a_dotnet_install(self):
        hook = RAIZ / "tools/sesion_inicio.sh"
        texto = hook.read_text(encoding="utf-8")
        self.assertIn("apt-get install -y -qq dotnet-sdk-10.0", texto)  # el proxy de la nube veta builds.dotnet
        bash = shutil.which("bash")
        if bash is None:
            self.skipTest("sin bash")
        r = subprocess.run([bash, "-n", hook.name], cwd=hook.parent, capture_output=True, text=True)
        self.assertEqual(r.returncode, 0, r.stderr)


class DosSesiones(ConRepo):
    """Un clon hace de PC con el gestor automático y otro de sesión interactiva en la nube."""

    def setUp(self):
        super().setUp()
        self.bare = self.tmp / "remoto.git"
        subprocess.run(["git", "init", "-q", "--bare", "-b", "main", str(self.bare)], check=True)

    def conectado(self, raiz=None, **lim):
        if raiz:
            g = G.Gestor(raiz, decir=self.salida.append, dormir=self.pausas.append)
            g.lim.update(lim)
            g.cfg["exigir_configuracion_compartida"] = False
        else:
            g = self.gestor(**lim)
        g.repo._remoto_ok = (True, "prueba")
        g.repo._con_credencial = lambda *a: a
        return g

    def montar(self):
        self.preparar(tarea(A, prioridad=1), tarea(B, prioridad=2), tarea(U, prioridad=3, entorno="pc"),
                      guion=[escribe(B)])
        self.g("branch", "develop")
        self.g("remote", "add", "origin", str(self.bare))
        self.g("push", "-q", "origin", "main", "develop")
        self.nube = self.tmp / "nube"
        subprocess.run(["git", "clone", "-q", "-c", "core.autocrlf=false", str(self.bare), str(self.nube)],
                       check=True, capture_output=True)
        for k, v in (("user.name", "Nube"), ("user.email", "nube@example.invalid"), ("commit.gpgsign", "false"),
                     ("core.autocrlf", "false")):
            subprocess.run(["git", "config", k, v], cwd=self.nube, check=True)

    def en_nube(self, *argv):
        return subprocess.run(["git", *argv], cwd=self.nube, check=True, capture_output=True, text=True,
                              encoding="utf-8").stdout.strip()

    def test_trabajan_a_la_vez_sin_pisarse(self):
        self.montar()
        with mock.patch.dict(os.environ, {"FRENTE_ENTORNO": "remoto"}):
            nube = self.conectado(self.nube)
            self.assertEqual(nube.empezar(), G.OK, self.salida)
            self.assertTrue(self.en_nube("rev-parse", "--abbrev-ref", "HEAD").startswith(f"task/{A}-"))
            self.assertIn(f"task/{A}-", self.en_nube("ls-remote", "--heads", "origin"))

        # El PC no toca A, que tiene la nube, y hace B.
        with mock.patch.dict(os.environ, {"FRENTE_ENTORNO": "pc"}):
            self.assertEqual(self.conectado(max_tareas=1).ejecutar(), G.OK)
        self.assertEqual(len(self.llamadas()), 1, self.salida)
        self.assertEqual(self.estado(B)["estado"], "HECHA")
        self.assertEqual(self.estado(A)["estado"], "PENDIENTE")

        # La nube termina A aunque develop haya avanzado con B mientras tanto.
        (self.nube / "src").mkdir()
        (self.nube / f"src/{A}.txt").write_text("hecho en la nube", encoding="utf-8")
        self.en_nube("add", "-A")
        self.en_nube("commit", "-q", "-m", "A en la nube")
        with mock.patch.dict(os.environ, {"FRENTE_ENTORNO": "remoto"}):
            self.assertEqual(self.conectado(self.nube).cerrar(A, "hecho"), G.OK)

        self.g("fetch", "-q", "origin")
        arbol = self.g("ls-tree", "-r", "--name-only", "origin/develop")
        self.assertIn(f"src/{A}.txt", arbol)
        self.assertIn(f"src/{B}.txt", arbol)
        q = json.loads(self.g("show", "origin/develop:docs/BACKLOG.json"))
        estados = {t["id"]: t["estado"] for t in q["tareas"]}
        self.assertEqual((estados[A], estados[B], estados[U]), ("HECHA", "HECHA", "PENDIENTE"))
        self.assertIn("sesión interactiva (remoto)", self.g("show", "origin/develop:docs/HANDOFF.md"))

    def test_una_rama_parada_se_puede_retomar(self):
        self.montar()
        with mock.patch.dict(os.environ, {"FRENTE_ENTORNO": "remoto"}):
            self.assertEqual(self.conectado(self.nube).empezar(), G.OK)
        g = self.conectado()
        g.repo.traer()
        self.assertEqual(g.ocupadas(), {A})
        g.reloj = lambda: time.time() + 5 * 3600
        self.assertEqual(g.ocupadas(), set())
        self.salida.clear()
        with mock.patch.dict(os.environ, {"FRENTE_ENTORNO": "pc"}):
            g.siguiente()
        texto = "\n".join(self.salida)
        self.assertIn("interrumpida", texto)
        self.assertIn(f"Siguiente: {A}", texto)
        self.assertIn("retomar", texto)

    def test_siguiente_en_la_nube_avisa_de_lo_que_espera_al_pc(self):
        self.montar()
        self.salida.clear()
        with mock.patch.dict(os.environ, {"FRENTE_ENTORNO": "remoto"}):
            self.conectado(self.nube).siguiente()
        texto = "\n".join(self.salida)
        self.assertIn("Entorno: nube", texto)
        self.assertIn(f"Esperan al PC: {U}", texto)

    def test_url_del_proxy_solo_vale_en_la_nube(self):
        self.montar()
        r = self.gestor().repo
        url = "http://local_proxy@127.0.0.1:41234/git/Fizzmola/Frente1936"
        with mock.patch.dict(os.environ, {"CLAUDE_CODE_REMOTE": "true"}):
            self.assertTrue(r.url_autorizada(url))
            self.assertFalse(r.url_autorizada("http://127.0.0.1:41234/git/otro/Frente1936"))
        with mock.patch.dict(os.environ, {"CLAUDE_CODE_REMOTE": ""}):
            self.assertFalse(r.url_autorizada(url))


if __name__ == "__main__":
    unittest.main()
