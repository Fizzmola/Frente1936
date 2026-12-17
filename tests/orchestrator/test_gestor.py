import json
import os
import subprocess
import sys
import threading
import time
import unittest
from unittest import mock

from base import C, ConRepo, G, P, RAIZ, cola, escribe, tarea, verificados

A, B, D = "F00-001", "F00-002", "F00-003"
CUOTA = "You've hit your session limit · resets 3:45pm"


class Bucle(ConRepo):
    def test_encadena_tareas_y_modelos_sin_intervencion(self):
        self.preparar(tarea(A, perfil="LIGERO"), tarea(B, dependencias=[A]), tarea(D, perfil="CRITICO", dependencias=[B]),
                      guion=[escribe(A), escribe(B), escribe(D)])
        g = self.gestor(max_tareas=3)
        self.assertEqual(g.ejecutar(), G.OK)
        self.assertEqual([x["modelo"] for x in self.llamadas()], ["haiku", "sonnet", "opus"])
        self.assertEqual([self.estado(x)["estado"] for x in (A, B, D)], ["HECHA"] * 3)
        self.limpio()
        self.assertEqual(self.g("branch", "--show-current"), "develop")
        self.assertTrue(self.estado(D)["rama"].startswith("task/F00-003"))
        self.assertEqual(self.g("rev-parse", "develop"), self.g("rev-parse", self.estado(D)["rama"]))
        self.assertEqual(self.g("rev-list", "--count", "main"), "1")  # main no se integra sola
        self.assertIn("HECHA", (self.raiz / "docs/HANDOFF.md").read_text(encoding="utf-8"))
        self.assertIn("F00-003", (self.raiz / "docs/STATUS.md").read_text(encoding="utf-8"))

    def test_hijo_sin_claves_y_prompt_por_stdin(self):
        self.preparar(tarea(A), guion=[escribe(A)])
        self.gestor(max_tareas=1).ejecutar()
        ll = self.llamadas()[0]
        self.assertEqual(ll["clave_api"], [])
        self.assertIn(A, ll["prompt"])
        self.assertNotIn(A, " ".join(ll["args"]))

    def test_limite_de_tareas_y_tiempo(self):
        self.preparar(tarea(A), tarea(B), guion=[escribe(A), escribe(B)])
        self.gestor(max_tareas=1).ejecutar()
        self.assertEqual(len(self.llamadas()), 1)
        self.gestor(max_minutos=5).ejecutar()
        self.assertEqual(len(self.llamadas()), 1)

    def test_done_sin_cumplir_aceptacion_se_corrige_y_escala_una_vez(self):
        self.preparar(tarea(A), guion=[{}, {}, {}, {}])
        self.assertEqual(self.gestor().ejecutar(), G.NECESITA_USUARIO)
        ll = self.llamadas()
        self.assertEqual(len(ll), 3)
        self.assertEqual([x["args"][x["args"].index("--effort") + 1] for x in ll], ["medium", "medium", "high"])
        self.assertIn("falta src/F00-001.txt", ll[1]["prompt"])
        self.assertEqual(self.estado(A)["estado"], "BLOQUEADA")
        self.limpio()

    def test_prueba_real_fallida_y_corregida(self):
        malo, bueno = "import unittest\nclass T(unittest.TestCase):\n def test(self): self.assertEqual(1,{})\n", None
        bueno = malo.format(1)
        malo = malo.format(2)
        t = tarea(A, pruebas=[["{python}", "-m", "unittest", "discover", "-s", "t"]], aceptacion=[{"tipo": "pruebas", "texto": "pasa"}])
        self.preparar(t, guion=[{"archivos": {"t/test_a.py": malo}}, {"archivos": {"t/test_a.py": bueno}}])
        self.gestor(max_tareas=1).ejecutar()
        e = self.estado(A)
        self.assertEqual([x["clase"] for x in e["evidencia"]], ["TEST_FAILED", "DONE"])
        self.assertIn("AssertionError", self.llamadas()[1]["prompt"])

    def test_reanudar_reabre_una_tarea_bloqueada(self):
        self.preparar(tarea(A), guion=[{}, {}, {}, escribe(A)])
        self.gestor().ejecutar()
        self.assertEqual(self.gestor(max_tareas=1).ejecutar(), G.NECESITA_USUARIO)
        self.assertEqual(self.gestor(max_tareas=1).ejecutar(reabrir=A), G.OK)
        self.assertEqual(self.estado(A)["estado"], "HECHA")

    def test_revision_humana_bloquea_dependientes_hasta_aprobar(self):
        humana = tarea(A, aceptacion=[{"tipo": "humano", "texto": "mirar"}])
        self.preparar(humana, tarea(B, dependencias=[A]), guion=[{}, escribe(B)])
        self.assertEqual(self.gestor().ejecutar(), G.NECESITA_USUARIO)
        self.assertEqual(len(self.llamadas()), 1)
        self.assertEqual(self.gestor().aprobar(A), G.OK)
        self.assertEqual(self.gestor().aprobar(B), G.NECESITA_USUARIO)
        self.gestor(max_tareas=1).ejecutar()
        self.assertEqual(self.estado(B)["estado"], "HECHA")

    def test_planifica_una_sola_vez_al_agotar_la_cola(self):
        nueva = {k: v for k, v in tarea("F00-010").items() if k in C.OBLIGATORIOS}
        plan = {"archivos": {"docs/planning/F00-P01.md": "x"}, "tareas_nuevas": [nueva]}
        self.preparar(tarea(A), guion=[escribe(A), plan, escribe("F00-010")])
        self.assertEqual(self.gestor().ejecutar(), G.NECESITA_USUARIO)
        self.assertEqual(self.estado("F00-010")["estado"], "HECHA")
        self.assertEqual(len(self.llamadas()), 3)


class Relevo(ConRepo):
    def test_cuota_pasa_a_codex_misma_rama_y_tarea(self):
        self.preparar(tarea(A), tarea(B), guion=[escribe(A, "a medias", error=CUOTA), escribe(A, "final"), escribe(B)])
        self.gestor(max_tareas=2).ejecutar()
        self.assertEqual([x["cli"] for x in self.llamadas()], ["claude", "codex", "codex"])
        self.assertIn("a medias", self.g("show", f"{self.estado(A)['rama']}~2:src/F00-001.txt"))  # WIP conservado
        self.assertEqual(self.estado(A)["estado"], "HECHA")
        self.assertEqual(self.estado(A)["intentos"]["correctivos"], 0)

    def test_vuelve_a_claude_tras_el_reinicio_comunicado(self):
        self.preparar(tarea(A), tarea(B), guion=[
            {"error": CUOTA, "limite": {"status": "rejected", "resetsAt": time.time() - 1}}, escribe(A), escribe(B)])
        self.gestor(max_tareas=2).ejecutar()
        self.assertEqual([x["cli"] for x in self.llamadas()], ["claude"] * 3)

    def test_limite_de_una_familia_no_bloquea_las_demas(self):
        self.preparar(tarea(A, perfil="CRITICO"), tarea(B), guion=[
            {"error": "You've hit your Opus limit · resets 3:45pm"}, escribe(A), escribe(B)])
        self.gestor(max_tareas=2).ejecutar()
        self.assertEqual([(x["cli"], x["modelo"]) for x in self.llamadas()],
                         [("claude", "opus"), ("codex", "gpt-6.2-astra"), ("claude", "sonnet")])

    def test_ambos_sin_cuota_se_detiene_sin_sondear(self):
        self.preparar(tarea(A), guion=[{"error": CUOTA}, {"error": "You've hit your usage limit."}])
        self.assertEqual(self.gestor().ejecutar(), G.NECESITA_USUARIO)
        self.assertEqual((len(self.llamadas()), self.pausas), (2, []))
        self.assertEqual(self.estado(A)["estado"], "EN CURSO")
        self.limpio()

    def test_seguridad_no_se_reintenta_en_otro_proveedor(self):
        self.preparar(tarea(A), tarea(B), guion=[{"estado": "SAFETY_REFUSAL", "bloqueo": "no"}])
        self.assertEqual(self.gestor().ejecutar(), G.NECESITA_USUARIO)
        self.assertEqual(len(self.llamadas()), 1)
        self.assertEqual(self.estado(A)["estado"], "BLOQUEADA")

    def test_transitorio_acotado_con_espera_creciente(self):
        self.preparar(tarea(A), guion=[{"error": "529 Overloaded"}] * 5)
        self.assertEqual(self.gestor().ejecutar(), G.NECESITA_USUARIO)
        self.assertEqual((len(self.llamadas()), self.pausas), (3, [30, 120]))

    def test_autenticacion_desconocido_y_aprobacion_paran(self):
        for paso in ({"error": "Not logged in · Please run /login"}, {"error": "algo raro"},
                     {"estado": "APPROVAL_REQUIRED", "bloqueo": "instalar Unity"}):
            with self.subTest(paso=paso):
                self.doCleanups()
                self.setUp()
                self.preparar(tarea(A), tarea(B), guion=[paso])
                self.assertEqual(self.gestor().ejecutar(), G.NECESITA_USUARIO)
                self.assertEqual(len(self.llamadas()), 1)

    def test_creditos_adicionales_detienen(self):
        self.preparar(tarea(A), tarea(B), guion=[escribe(A, limite={"isUsingOverage": True})])
        self.assertEqual(self.gestor().ejecutar(), G.NECESITA_USUARIO)
        self.assertEqual(len(self.llamadas()), 1)


class SoloClaude(ConRepo):
    proveedores = ("claude",)

    def test_sin_codex_funciona_y_no_finge_relevo(self):
        self.preparar(tarea(A), tarea(B), guion=[escribe(A), {"error": CUOTA}])
        self.assertEqual(self.gestor().ejecutar(), G.NECESITA_USUARIO)
        self.assertEqual([x["cli"] for x in self.llamadas()], ["claude", "claude"])
        self.assertEqual(self.estado(A)["estado"], "HECHA")


class Seguridad(ConRepo):
    def test_no_toca_cambios_del_usuario(self):
        self.preparar(tarea(A))
        (self.raiz / "mio.txt").write_text("importante", encoding="utf-8")
        self.assertEqual(self.gestor().ejecutar(), G.NECESITA_USUARIO)
        self.assertEqual(self.llamadas(), [])
        self.assertEqual((self.raiz / "mio.txt").read_text(encoding="utf-8"), "importante")

    def test_recupera_intento_interrumpido(self):
        self.preparar(tarea(A), tarea(B), guion=[escribe(A)])
        g = self.gestor(max_tareas=1)
        with mock.patch.object(P, "invocar", side_effect=self._corte):
            self.assertEqual(g.ejecutar(), G.NECESITA_USUARIO)
        self.assertNotEqual(self.g("status", "--porcelain"), "")
        self.assertEqual(self.gestor(max_tareas=1).ejecutar(), G.OK)
        self.assertIn("recuperado tras interrupción", self.g("log", "--format=%s"))
        self.assertTrue((self.raiz / "parcial.txt").exists())
        self.assertEqual(self.estado(A)["estado"], "HECHA")
        self.limpio()

    def _corte(self, *a, **k):
        (self.raiz / "parcial.txt").write_text("a medias", encoding="utf-8")
        raise KeyboardInterrupt

    def test_rutas_protegidas_se_apartan_y_restauran(self):
        self.preparar(tarea(A), guion=[escribe(A)])
        paso = escribe(A)
        paso["archivos"].update({"CLAUDE.md": "pirata", "START.bat": "pirata", "docs/BACKLOG.json": "{}"})
        self.guion(paso)
        self.assertEqual(self.gestor().ejecutar(), G.NECESITA_USUARIO)
        self.assertEqual((self.raiz / "CLAUDE.md").read_text(encoding="utf-8"), "guía\n")
        self.assertFalse((self.raiz / "START.bat").exists())
        self.assertTrue(list((self.raiz / ".orchestrator/apartado").rglob("START.bat")))
        self.assertEqual(self.estado(A)["estado"], "BLOQUEADA")
        self.limpio()

    def test_no_confirma_credenciales(self):
        self.preparar(tarea(A), guion=[escribe(A, "ghp_" + "a" * 36)])
        self.assertEqual(self.gestor().ejecutar(), G.NECESITA_USUARIO)
        self.assertNotIn("src/", self.g("ls-tree", "-r", "--name-only", "HEAD"))
        self.assertTrue((self.raiz / "src/F00-001.txt").exists())

    def test_bloqueo_exclusivo_entre_procesos(self):
        self.preparar(tarea(A))
        codigo = ("import sys,time; sys.path.insert(0, sys.argv[1]); import gestor; "
                  "b=gestor.Bloqueo(sys.argv[2]); print(b.tomar(), flush=True); time.sleep(60)")
        p = subprocess.Popen([sys.executable, "-B", "-c", codigo, str(RAIZ / "tools/orchestrator"),
                              str(self.raiz / ".orchestrator/lock")], stdout=subprocess.PIPE, text=True)
        try:
            self.assertEqual(p.stdout.readline().strip(), "True")
            self.assertEqual(self.gestor().ejecutar(), G.OCUPADO)
            self.assertEqual(self.gestor().solicitar("pause"), G.OK)
            self.assertTrue((self.raiz / ".orchestrator/pause.request").exists())
        finally:
            p.kill()
            p.wait()
            p.stdout.close()
        b = self.gestor().bloqueo          # un proceso muerto no deja bloqueo obsoleto
        self.assertTrue(b.tomar())
        b.soltar()

    def test_un_hijo_no_puede_arrancar_el_gestor(self):
        self.preparar(tarea(A))
        with mock.patch.dict(os.environ, {P.MARCA_HIJO: "1"}):
            self.assertEqual(self.gestor().ejecutar(), G.NECESITA_USUARIO)
        self.assertEqual(self.llamadas(), [])

    def test_dry_run_no_escribe_ni_invoca(self):
        self.preparar(tarea(A), tarea(B, dependencias=[A]))
        antes = {p: p.stat().st_mtime_ns for p in self.raiz.rglob("*") if p.is_file()}
        self.assertEqual(self.gestor().simular(), G.OK)
        self.assertEqual(antes, {p: p.stat().st_mtime_ns for p in self.raiz.rglob("*") if p.is_file()})
        self.assertEqual(self.llamadas(), [])
        self.assertIn(B, "\n".join(self.salida))

    def test_redaccion(self):
        g = self.gestor()
        t = g.redactar(f"{self.raiz}/x ghp_{'b' * 36}")
        self.assertEqual(t, "<repo>/x [credencial]")


class Control(ConRepo):
    def _pedir_durante(self, tipo, *guion):
        self.preparar(tarea(A), tarea(B), guion=guion)
        hilo = []

        def pedir():
            limite = time.time() + 30
            while not self.llamadas() and time.time() < limite:
                time.sleep(0.05)
            G.Gestor(self.raiz, decir=lambda *_: None).solicitar(tipo)
        hilo.append(threading.Thread(target=pedir))
        hilo[0].start()
        codigo = self.gestor().ejecutar()
        hilo[0].join()
        return codigo

    def test_pausa_cierra_la_tarea_con_sus_correcciones(self):
        self.assertEqual(self._pedir_durante("pause", {"dormir": 2}, escribe(A), escribe(B)), G.OK)
        self.assertEqual((self.estado(A)["estado"], self.estado(B)["estado"]), ("HECHA", "PENDIENTE"))

    def test_parada_termina_tras_el_intento(self):
        self.assertEqual(self._pedir_durante("stop", {"dormir": 2}, escribe(A)), G.OK)
        self.assertEqual((len(self.llamadas()), self.estado(A)["estado"]), (1, "EN CURSO"))
        self.limpio()
        self.assertEqual(self.gestor(max_tareas=1).ejecutar(), G.OK)  # RESUME
        self.assertEqual(self.estado(A)["estado"], "HECHA")

    def test_estado_se_puede_consultar(self):
        self.preparar(tarea(A), guion=[escribe(A)])
        self.gestor(max_tareas=1).ejecutar()
        self.salida.clear()
        self.gestor().mostrar()
        texto = "\n".join(self.salida)
        self.assertIn("DONE", texto)
        self.assertIn("claude:sonnet", texto)


class Remoto(ConRepo):
    """Remoto 'bare' local; la comprobación de GitHub se sustituye."""

    def setUp(self):
        super().setUp()
        self.bare = self.tmp / "remoto.git"
        subprocess.run(["git", "init", "-q", "--bare", "-b", "main", str(self.bare)], check=True)

    def conectado(self, **lim):
        g = self.gestor(**lim)
        g.repo._remoto_ok = (True, "prueba")
        g.repo._con_credencial = lambda *a: a
        return g

    def test_sube_cada_checkpoint_y_otro_clon_continua(self):
        self.preparar(tarea(A), tarea(B), guion=[escribe(A), escribe(B)])
        self.g("remote", "add", "origin", str(self.bare))
        self.g("push", "-q", "origin", "main")
        self.conectado(max_tareas=1).ejecutar()
        for rama in ("develop", self.estado(A)["rama"]):
            self.assertEqual(self.g("rev-parse", "HEAD"), self.g("rev-parse", f"origin/{rama}"))
        original, self.raiz = self.raiz, self.tmp / "clon"
        subprocess.run(["git", "clone", "-q", str(self.bare), str(self.raiz)], check=True, capture_output=True)
        for k, v in (("user.name", "Otro"), ("user.email", "otro@example.invalid"), ("commit.gpgsign", "false")):
            self.g("config", k, v)
        C.escribir_atomico(self.raiz / ".orchestrator/local.json", json.dumps(
            {"configurado": True, "modelos_verificados": verificados("codex")}))
        self.conectado(max_tareas=1).ejecutar()
        self.assertEqual([x["cli"] for x in self.llamadas()], ["claude", "codex"])
        self.assertEqual((self.estado(A)["estado"], self.estado(B)["estado"]), ("HECHA", "HECHA"))

    def test_divergencia_no_se_sobrescribe(self):
        self.preparar(tarea(A), guion=[escribe(A)])
        self.g("remote", "add", "origin", str(self.bare))
        self.g("checkout", "-q", "-b", "develop")
        self.g("commit", "-q", "--allow-empty", "-m", "remoto")
        self.g("push", "-q", "origin", "main", "develop")
        self.g("reset", "-q", "--hard", "HEAD~1")
        self.g("commit", "-q", "--allow-empty", "-m", "local")
        self.assertEqual(self.conectado().ejecutar(), G.NECESITA_USUARIO)
        self.assertEqual(self.llamadas(), [])

    def test_solo_acepta_destino_exacto_y_visibilidad_autorizada(self):
        self.preparar(tarea(A))
        r = self.gestor().repo
        for url in ("https://github.com/Fizzmola/Frente1936.git", "git@github.com:fizzmola/Frente1936.git"):
            self.assertTrue(r.url_autorizada(url))
        for url in ("https://github.com/otro/Frente1936.git", "https://github.com.mal.com/Fizzmola/Frente1936",
                    "https://mal.com/github.com/Fizzmola/Frente1936"):
            self.assertFalse(r.url_autorizada(url))
        self.g("remote", "add", "origin", "https://github.com/Fizzmola/Frente1936.git")
        for privado, permitir, esperado in ((True, False, True), (False, False, False), (False, True, True)):
            r._remoto_ok, r.permitir_publico = None, permitir
            r.gh = lambda *a, **k: mock.Mock(returncode=0, stdout=json.dumps(
                {"private": privado, "full_name": "Fizzmola/Frente1936"}))
            self.assertEqual(r.remoto_verificado()[0], esperado)
        r._remoto_ok, r.permitir_publico = None, True
        r.gh = lambda *a, **k: mock.Mock(returncode=0, stdout=json.dumps(
            {"private": False, "full_name": "otro/Frente1936"}))
        self.assertFalse(r.remoto_verificado()[0])
        llamadas = []
        r._remoto_ok = None
        r.gh = lambda *a, **k: llamadas.append(a) or mock.Mock(returncode=0, stdout="no es json")
        self.assertFalse(r.remoto_verificado()[0])
        self.assertEqual(llamadas, [("api", "repos/Fizzmola/Frente1936")])  # REST: GraphQL no existe en la nube

    def test_integrar_solo_avanza_main(self):
        self.preparar(tarea(A), guion=[escribe(A)])
        self.gestor(max_tareas=1).ejecutar()
        self.assertEqual(self.gestor().integrar(), G.OK)
        self.assertEqual(self.g("rev-parse", "main"), self.g("rev-parse", "HEAD"))


class Configuracion(ConRepo):
    def preparar_setup(self):
        (self.raiz / ".orchestrator/local.json").unlink()
        self.preparar(tarea("F00-A05", estado="BLOQUEADA"), tarea(A, dependencias=["F00-A05"]))
        (self.raiz / "tests/orchestrator").mkdir(parents=True)
        (self.raiz / "tests/orchestrator/test_x.py").write_text(
            "import unittest\nclass T(unittest.TestCase):\n def test(self): pass\n", encoding="utf-8")
        self.g("add", "-A")
        self.g("commit", "-q", "-m", "pruebas")
        g = self.gestor()
        g.repo.gh = lambda *a, **k: None
        return g

    def test_start_exige_configuracion(self):
        self.preparar_setup()
        self.assertEqual(self.gestor().ejecutar(), G.NECESITA_USUARIO)
        self.assertEqual(self.llamadas(), [])

    def test_sin_confirmacion_no_llama_a_modelos(self):
        g = self.preparar_setup()
        self.assertEqual(g.configurar(lambda _: "n"), G.NECESITA_USUARIO)
        self.assertEqual(self.llamadas(), [])

    def test_verifica_cada_modelo_y_cierra_validacion_solo_en_windows(self):
        g = self.preparar_setup()
        g.ensayar_relevo = lambda: (True, "sustituido")
        self.assertEqual(g.configurar(lambda _: "s"), G.NECESITA_USUARIO)  # sin GitHub no está completa
        self.assertEqual({x["modelo"] for x in self.llamadas() if x["cli"] == "claude"}, {"haiku", "sonnet", "opus"})
        self.assertTrue(all("Read" == x["args"][x["args"].index("--tools") + 1] for x in self.llamadas() if x["cli"] == "claude"))
        self.assertEqual(self.estado("F00-A05")["estado"], "HECHA" if os.name == "nt" else "BLOQUEADA")

    def _setup_windows(self, sincronizado=True, dotnet="10.0.100", estado="BLOQUEADA", orden=None):
        g = self.preparar_setup()
        (self.raiz / "docs/VALIDATION.md").write_text("# V\n<!-- AUTO -->\n<!-- /AUTO -->\n", encoding="utf-8")
        C.guardar(self.raiz / "docs/BACKLOG.json", cola(
            tarea("F00-A05", estado=estado), tarea("F00-A06", estado=estado),
            tarea(A, estado="BLOQUEADA", bloqueos=["ESPERA_DOTNET: instalar"], pruebas=orden or [])))
        self.g("add", "-A")
        self.g("commit", "-q", "-m", "validacion")
        g.es_windows = lambda: True
        g.ensayar_relevo = lambda: (True, "sustituido")
        g.repo.sincronizadas = lambda *r: (sincronizado, "3 ramas" if sincronizado else "sin remoto")
        real = G.entorno.auditar

        def auditar(raiz):
            d = real(raiz)
            d["herramientas"][".NET SDK"] = dotnet
            return d
        with mock.patch.object(G.entorno, "auditar", auditar):
            self.assertEqual(g.configurar(lambda _: "s"), G.OK if sincronizado else G.NECESITA_USUARIO)

    def exigente(self):
        g = self.gestor()
        g.cfg["exigir_configuracion_compartida"] = True
        return g

    def test_start_no_arranca_si_falta_github(self):
        self._setup_windows(sincronizado=False)
        antes = len(self.llamadas())
        self.assertEqual(self.exigente().ejecutar(), G.NECESITA_USUARIO)
        self.assertIn("INCOMPLETA", self.salida[-1])
        self.assertEqual(len(self.llamadas()), antes)

    def test_start_no_arranca_si_falta_un_proveedor(self):
        for queda in (("claude",), ("codex",)):
            with self.subTest(queda=queda):
                self.doCleanups()
                self.proveedores = queda
                self.setUp()
                g = self.preparar_setup()
                g.repo.sincronizadas = lambda *r: (True, "ok")
                self.assertEqual(g.configurar(lambda _: "s"), G.NECESITA_USUARIO)
                faltan = " ".join(g.equipo()["faltan_compartida"])
                self.assertIn("Codex" if queda == ("claude",) else "Claude", faltan)
                self.assertEqual(self.exigente().ejecutar(), G.NECESITA_USUARIO)

    def test_si_github_falla_despues_se_detiene_sin_llamar_a_modelos(self):
        self._setup_windows()
        antes = len(self.llamadas())
        g = self.exigente()
        g.repo.traer = lambda: (False, "sin red")
        self.assertEqual(g.ejecutar(), G.NECESITA_USUARIO)
        g = self.exigente()
        g.repo.traer = lambda: (True, "ok")
        g.repo.subir = lambda *r: (False, "rechazado")
        self.guion(escribe(A))
        self.assertEqual(g.ejecutar(), G.NECESITA_USUARIO)
        self.assertEqual(len(self.llamadas()), antes + 1)  # cierra la tarea y para antes de otra
        self.assertIn("a salvo en local", self.salida[-1])

    def test_en_windows_registra_lo_real_y_desbloquea(self):
        self._setup_windows()
        self.assertEqual([self.estado(x)["estado"] for x in ("F00-A05", "F00-A06", A)], ["HECHA", "HECHA", "HECHA"])
        self.assertIn("opus-observado", (self.raiz / "docs/VALIDATION.md").read_text(encoding="utf-8"))
        self.limpio()

    def test_repetir_setup_tras_instalar_dotnet_desbloquea(self):
        self._setup_windows(estado="HECHA")
        self.assertEqual(self.estado(A)["estado"], "HECHA")

    def test_si_el_nucleo_falla_con_dotnet_queda_para_un_agente(self):
        self._setup_windows(orden=[["{python}", "-m", "unittest", "no_existe"]])
        self.assertEqual(self.estado(A)["estado"], "PENDIENTE")
        self.assertEqual(self.estado(A)["evidencia"][-1]["clase"], "TEST_FAILED")

    def test_sin_sincronizar_no_da_por_validado_el_relevo(self):
        self._setup_windows(sincronizado=False, dotnet="no detectado")
        self.assertEqual([self.estado(x)["estado"] for x in ("F00-A05", "F00-A06", A)], ["HECHA", "BLOQUEADA", "BLOQUEADA"])
        self.assertIn("sin remoto", self.estado("F00-A06")["bloqueos"][0])


def prueba_de(archivo, valor):
    return (f"import unittest, pathlib\nclass T(unittest.TestCase):\n def test(self): "
            f"self.assertEqual(pathlib.Path({archivo!r}).read_text(), {valor!r})\n")


class Integracion(ConRepo):
    def test_lo_bloqueado_no_entra_en_develop_y_se_puede_retomar(self):
        roto = {"archivos": {"src/roto.txt": "x"}}
        self.preparar(tarea(A, prioridad=1), tarea(B), tarea(D, dependencias=[A]), guion=[roto, {}, {}, escribe(B)])
        self.assertEqual(self.gestor().ejecutar(), G.NECESITA_USUARIO)
        self.assertEqual([self.estado(x)["estado"] for x in (A, B, D)], ["BLOQUEADA", "HECHA", "PENDIENTE"])
        self.assertEqual(self.g("branch", "--show-current"), "develop")
        self.assertFalse((self.raiz / "src/roto.txt").exists())
        self.assertIn("src/roto.txt", self.g("ls-tree", "-r", "--name-only", self.estado(A)["rama"]))
        self.guion(escribe(A), escribe(D))
        self.gestor(max_tareas=2).ejecutar(reabrir=A)
        self.assertEqual([self.estado(x)["estado"] for x in (A, B, D)], ["HECHA"] * 3)
        for f in ("roto", A, B, D):
            self.assertTrue((self.raiz / f"src/{f}.txt").exists(), f)
        self.limpio()

    def test_conflicto_al_retomar_se_detiene_sin_perder_nada(self):
        choque = {"archivos": {"src/comun.txt": "version A"}}
        self.preparar(tarea(A, prioridad=1), tarea(B), guion=[choque, {}, {}, {"archivos": {
            "src/comun.txt": "version B", f"src/{B}.txt": "b"}}])
        self.gestor().ejecutar()
        self.assertEqual(self.gestor().ejecutar(reabrir=A), G.NECESITA_USUARIO)
        self.assertEqual(self.g("branch", "--show-current"), "develop")
        self.limpio()
        self.assertEqual(self.g("show", f"{self.estado(A)['rama']}:src/comun.txt"), "version A")

    def test_un_agente_no_ejecuta_las_validaciones_de_setup(self):
        self.preparar(tarea(A, estado="BLOQUEADA", solo_setup=True), tarea(B))
        self.assertEqual(self.gestor().ejecutar(reabrir=A), G.NECESITA_USUARIO)
        self.assertEqual(self.llamadas(), [])

    def test_dos_bloqueos_detienen_la_ejecucion(self):
        self.preparar(tarea(A), tarea(B), tarea(D), guion=[{}] * 9)
        self.assertEqual(self.gestor().ejecutar(), G.NECESITA_USUARIO)
        self.assertEqual(len(self.llamadas()), 6)

    def test_regresion_impide_integrar(self):
        orden = [["{python}", "-m", "unittest", "discover", "-s", "t"]]
        self.preparar(tarea(A, pruebas=orden), tarea(B, dependencias=[A]), guion=[
            {"archivos": {f"src/{A}.txt": "bien", "t/test_a.py": prueba_de(f"src/{A}.txt", "bien")}},
            {"archivos": {f"src/{A}.txt": "mal", f"src/{B}.txt": "b"}},
            {"archivos": {f"src/{A}.txt": "bien"}}])
        self.gestor(max_tareas=2).ejecutar()
        self.assertEqual([x["clase"] for x in self.estado(B)["evidencia"]], ["TEST_FAILED", "DONE"])
        self.assertIn("regresión", self.llamadas()[2]["prompt"])
        self.assertEqual((self.raiz / f"src/{A}.txt").read_text(encoding="utf-8"), "bien")

    def test_revision_posterior_no_detiene_pero_protege_main(self):
        con_revision = tarea(A, aceptacion=[{"tipo": "archivo", "ruta": f"src/{A}.txt", "texto": "x"},
                                            {"tipo": "revision", "texto": "mirar en pantalla"}])
        self.preparar(con_revision, tarea(B, dependencias=[A]), guion=[escribe(A), escribe(B)])
        self.gestor(max_tareas=2).ejecutar()
        self.assertEqual(self.estado(B)["estado"], "HECHA")
        self.assertEqual(self.gestor().integrar(), G.NECESITA_USUARIO)
        self.assertEqual(self.g("rev-list", "--count", "main"), "1")
        self.assertEqual(self.gestor().aprobar(A), G.OK)
        self.assertEqual(self.gestor().integrar(), G.OK)
        self.assertEqual(self.g("rev-parse", "main"), self.g("rev-parse", "develop"))

    def test_completa_una_integracion_interrumpida(self):
        self.preparar(tarea(A), tarea(B), guion=[escribe(A), escribe(B)])
        with mock.patch.object(G.Gestor, "consolidar", side_effect=[None, KeyboardInterrupt]):
            self.gestor().ejecutar()
        self.assertNotEqual(self.g("rev-parse", "develop"), self.g("rev-parse", "HEAD"))
        self.gestor(max_tareas=1).ejecutar()
        self.assertEqual([x["prompt"].count(A) > 0 for x in self.llamadas()][0], True)
        self.assertEqual((self.estado(A)["estado"], self.estado(B)["estado"], len(self.llamadas())), ("HECHA", "HECHA", 2))
        self.assertEqual(self.g("branch", "--show-current"), "develop")

    def test_ensayo_de_relevo_distingue_exito_y_fallo(self):
        self.preparar(tarea(A))
        uno = {"estado": "PARTIAL", "archivos": {"parte1.txt": "primera"}}
        for guion, esperado in (([uno, {"archivos": {"parte2.txt": "segunda"}}], True),
                                ([uno, {"archivos": {"parte1.txt": "otra", "parte2.txt": "segunda"}}], False),
                                ([{"archivos": {"parte1.txt": "primera", "parte2.txt": "x"}}], False)):
            self.guion(*guion)
            bien, motivo = self.gestor().ensayar_relevo()
            self.assertEqual(bien, esperado, motivo)
        self.limpio()


class Delegar(ConRepo):
    """Delegación desde una sesión interactiva: misma tabla de modelos y mismo relevo, sin tocar la cola."""

    def test_elige_por_perfil_y_pasa_a_codex_sin_cuota(self):
        self.preparar(guion=[{"error": CUOTA}, escribe(A, "hecho por el relevo")])
        g = self.gestor()
        g.dormir = lambda s: None
        self.assertEqual(g.delegar("LIGERO", "Encargo de prueba"), 0)
        self.assertEqual([(x["cli"], x["modelo"]) for x in self.llamadas()], [("claude", "haiku"), ("codex", "gpt-6.1-terra")])
        # No confirma nada: lo revisa y lo sube la sesión que delega.
        self.assertTrue((self.raiz / "src/F00-001.txt").is_file())
        self.assertIn("src/", self.g("status", "--porcelain"))
        self.assertEqual(self.g("log", "--oneline").count("\n"), 0)

    def test_respeta_el_perfil_critico(self):
        self.preparar(guion=[escribe(A)])
        self.assertEqual(self.gestor().delegar("CRITICO", "Encargo"), 0)
        self.assertEqual([(x["cli"], x["modelo"]) for x in self.llamadas()], [("claude", "opus")])

    def test_un_hijo_no_delega(self):
        self.preparar()
        with mock.patch.dict(os.environ, {P.MARCA_HIJO: "1"}):
            self.assertEqual(self.gestor().delegar("NORMAL", "x"), G.NECESITA_USUARIO)
        self.assertEqual(self.llamadas(), [])

if __name__ == "__main__":
    unittest.main()
