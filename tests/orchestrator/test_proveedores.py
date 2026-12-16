import json
import sys
import tempfile
import time
import unittest
from datetime import datetime
from pathlib import Path

from comun import CONFIG

import proveedores as P


def claude(texto=None, cod=1, **campos):
    final = {"type": "result", "subtype": "success", "is_error": cod != 0, "result": texto, **campos}
    return P.clasificar_claude(cod, json.dumps(final), "")


def codex(texto):
    return P.clasificar_codex(1, json.dumps({"type": "turn.failed", "error": {"message": texto}}), "")


class ClasificarClaude(unittest.TestCase):
    def test_salida_real_sin_sesion(self):
        # Capturada de Claude Code 2.1.348 sin autenticar: subtype=success con is_error=true.
        r = P.clasificar_claude(1, json.dumps({
            "type": "result", "subtype": "success", "is_error": True, "terminal_reason": "api_error",
            "stop_reason": "stop_sequence", "permission_denials": [],
            "result": "Authentication error · Claude Code isn't signed in inside this container, so a retry won't help"}), "")
        self.assertEqual(r.clase, "AUTH_REQUIRED")

    def test_cuotas_documentadas(self):
        for texto, ambito in (("You've hit your session limit · resets 3:45pm", "*"),
                              ("You've hit your weekly limit · resets Mon 12:00am", "*"),
                              ("You've hit your Opus limit · resets 3:45pm", "opus"),
                              ("You’ve hit your Sonnet limit · resets 3:45pm", "sonnet")):
            r = claude(texto)
            self.assertEqual((r.clase, r.ambito), ("QUOTA_EXHAUSTED", ambito), texto)
            self.assertIsNotNone(r.reinicio)

    def test_limitacion_del_servidor_no_es_cuota(self):
        self.assertEqual(claude("API Error: Server is temporarily limiting requests (not your usage limit)").clase, "TRANSIENT_ERROR")
        self.assertEqual(claude("API Error: Repeated 529 Overloaded errors").clase, "TRANSIENT_ERROR")

    def test_coste_exige_aprobacion(self):
        for t in ("Credit balance is too low", "You've hit your monthly spend limit · raise it at ...",
                  "API Error: Usage credits required for 1M context"):
            self.assertEqual(claude(t).clase, "APPROVAL_REQUIRED", t)

    def test_modelo_y_desconocido(self):
        self.assertEqual(claude("Model foo not found").clase, "MODEL_UNAVAILABLE")
        self.assertEqual(claude("algo raro").clase, "UNKNOWN")
        self.assertEqual(P.clasificar_claude(0, "no es json", "").clase, "UNKNOWN")

    def test_rechazo_de_seguridad(self):
        self.assertEqual(claude("x", cod=0, stop_reason="refusal").clase, "SAFETY_REFUSAL")

    def test_codigo_cero_sin_estructura_no_basta(self):
        self.assertEqual(claude("todo hecho", cod=0).clase, "UNKNOWN")

    def test_el_texto_del_agente_no_decide_la_clase(self):
        r = claude("You've hit your session limit", cod=0, structured_output={"estado": "DONE", "resumen": "ok"})
        self.assertEqual(r.clase, "DONE")

    def test_turnos_tiempo_y_gasto(self):
        self.assertEqual(claude("", subtype="error_max_turns").clase, "PARTIAL")
        self.assertEqual(P.clasificar_claude(-15, "", "", True).clase, "PARTIAL")
        out = json.dumps({"type": "rate_limit_event", "rate_limit_info": {"isUsingOverage": True}})
        self.assertTrue(P.clasificar_claude(1, out, "").gasto_extra)


class ClasificarCodex(unittest.TestCase):
    def test_errores(self):
        for texto, clase in (("You've hit your usage limit. Try again later.", "QUOTA_EXHAUSTED"),
                             ("Quota exceeded. Check your plan and billing details.", "APPROVAL_REQUIRED"),
                             ("The 'x' model is not supported when using Codex with a ChatGPT account.", "MODEL_UNAVAILABLE"),
                             ("unexpected status 401 Unauthorized", "AUTH_REQUIRED"),
                             ("stream disconnected before completion", "TRANSIENT_ERROR"),
                             ("flagged for violating our usage policy", "SAFETY_REFUSAL"),
                             ("error CS1002: ; expected", "UNKNOWN")):
            self.assertEqual(codex(texto).clase, clase, texto)

    def test_exito_exige_turno_completo_y_json(self):
        fin = json.dumps({"type": "turn.completed"})
        self.assertEqual(P.clasificar_codex(0, fin, "", ultimo='{"estado":"DONE"}').clase, "DONE")
        self.assertEqual(P.clasificar_codex(0, fin, "", ultimo="hecho").clase, "UNKNOWN")
        self.assertEqual(P.clasificar_codex(0, "", "", ultimo='{"estado":"DONE"}').clase, "UNKNOWN")


class Reinicio(unittest.TestCase):
    lunes = datetime(2026, 12, 14, 16, 0)

    def hora(self, t):
        r = P.hora_reinicio(t, self.lunes)
        return r and datetime.fromtimestamp(r)

    def test_horas(self):
        self.assertEqual(self.hora("resets 4:30pm"), datetime(2026, 12, 14, 16, 30))
        self.assertEqual(self.hora("resets 3:45pm"), datetime(2026, 12, 15, 15, 45))
        self.assertEqual(self.hora("resets Mon 12:00am"), datetime(2026, 12, 21, 0, 0))
        self.assertEqual(self.hora("resets Wed 9am"), datetime(2026, 12, 16, 9, 0))

    def test_no_adivina(self):
        self.assertIsNone(self.hora("resets soon"))
        self.assertIsNone(self.hora("resets 3pm (America/New_York)"))


class Invocacion(unittest.TestCase):
    def test_entorno_sin_claves(self):
        e = P.entorno_limpio({"PATH": "x", "ANTHROPIC_API_KEY": "1", "OPENAI_API_KEY": "1", "CLAUDE_CODE_USE_BEDROCK": "1",
                              "GH_TOKEN": "1", "CODEX_API_KEY": "1", "ANTHROPIC_BASE_URL": "1", "CLAUDE_CODE_OAUTH_TOKEN": "t"})
        self.assertEqual(sorted(e), sorted(["PATH", "CLAUDE_CODE_OAUTH_TOKEN", P.MARCA_HIJO, "PYTHONDONTWRITEBYTECODE", "PYTHONIOENCODING"]))

    def test_argumentos_sin_modos_peligrosos(self):
        a = P.argumentos_claude(["claude"], "sonnet", "medium", CONFIG)
        b = P.argumentos_codex(["codex"], "m", "high", "/r", "/e", "/s")
        self.assertEqual(a[a.index("--model") + 1], "sonnet")
        self.assertEqual(a[a.index("--effort") + 1], "medium")
        self.assertEqual(b[b.index("--sandbox") + 1], "workspace-write")
        self.assertIn('model_reasoning_effort="high"', b)
        self.assertEqual(b[-1], "-")
        todo = " ".join(a + b)
        for malo in ("dangerously", "bypassPermissions", "yolo", "danger-full-access", "WebFetch"):
            self.assertNotIn(malo, todo)
        self.assertIn("WebFetch", " ".join(P.argumentos_claude(["claude"], "opus", None, CONFIG, web=True)))

    def test_esquema_estricto_para_codex(self):
        def revisar(n):
            if n.get("type") == "object":
                self.assertFalse(n["additionalProperties"])
                self.assertEqual(sorted(n["required"]), sorted(n["properties"]))
                for h in n["properties"].values():
                    revisar(h)
            elif n.get("type") == "array":
                revisar(n["items"])
        revisar(P.ESQUEMA_RESULTADO)

    def test_lanzador_npm_de_windows(self):
        with tempfile.TemporaryDirectory() as d:
            d = Path(d)
            (d / "codex.cmd").write_text("x")
            buscar = {"codex": str(d / "codex.cmd"), "node": "/n/node"}.get
            self.assertIsNone(P.resolver("codex", buscar)[0])
            pkg = d / "node_modules/@openai/codex"
            (pkg / "bin").mkdir(parents=True)
            (pkg / "package.json").write_text(json.dumps({"bin": {"codex": "bin/codex.js"}}))
            (pkg / "bin/codex.js").write_text("x")
            self.assertEqual(P.resolver("codex", buscar)[0], ["/n/node", str(pkg / "bin/codex.js")])

    def test_tiempo_agotado_termina_el_arbol(self):
        with tempfile.TemporaryDirectory() as d:
            marca = Path(d) / "vivo"
            nieto = f"import time,pathlib; time.sleep(3); pathlib.Path({str(marca)!r}).write_text('x')"
            hijo = f"import subprocess,sys,time; subprocess.Popen([sys.executable,'-c',{nieto!r}]); time.sleep(30)"
            _, _, _, agotado = P.ejecutar([sys.executable, "-c", hijo], d, limite_s=1)
            self.assertTrue(agotado)
            time.sleep(3)
            self.assertFalse(marca.exists())

    def test_ejecutable_inexistente(self):
        self.assertIsNone(P.ejecutar(["no-existe-frente"], ".")[0])


if __name__ == "__main__":
    unittest.main()
