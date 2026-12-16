import copy
import json
import tempfile
import unittest
from pathlib import Path

from comun import C, CONFIG, M, MODELOS, RAIZ, cola, tarea, verificados

FASES = ["F00", "F01"]
PERMITIDAS = CONFIG["pruebas_permitidas"]


class Validacion(unittest.TestCase):
    def falla(self, datos, texto):
        with self.assertRaisesRegex(C.ErrorCola, texto):
            C.validar(datos, PERMITIDAS)

    def test_cola_y_modelos_del_proyecto_son_validos(self):
        C.cargar(RAIZ / "docs/BACKLOG.json", PERMITIDAS)
        M.validar_modelos(MODELOS)

    def test_vista_markdown_corresponde_al_json(self):
        c = C.cargar(RAIZ / "docs/BACKLOG.json")
        self.assertEqual((RAIZ / "docs/BACKLOG.md").read_text(encoding="utf-8"), C.vista_markdown(c))

    def test_rechaza_id_duplicado(self):
        self.falla(cola(tarea("F00-001"), tarea("F00-001")), "duplicado")

    def test_rechaza_dependencia_inexistente(self):
        self.falla(cola(tarea("F00-001", dependencias=["F00-999"])), "inexistente")

    def test_rechaza_ciclos(self):
        self.falla(cola(tarea("F00-001", dependencias=["F00-003"]), tarea("F00-002", dependencias=["F00-001"]),
                        tarea("F00-003", dependencias=["F00-002"])), "ciclo")
        self.falla(cola(tarea("F00-001", dependencias=["F00-001"])), "ciclo")

    def test_rechaza_estado_perfil_y_prioridad(self):
        self.falla(cola(tarea("F00-001", estado="LISTA")), "estado")
        self.falla(cola(tarea("F00-001", perfil="ENORME")), "perfil")
        self.falla(cola(tarea("F00-001", prioridad=0)), "prioridad")

    def test_rechaza_dos_tareas_en_curso(self):
        self.falla(cola(tarea("F00-001", estado="EN CURSO"), tarea("F00-002", estado="EN CURSO")), "más de una")

    def test_rechaza_comando_no_permitido_y_texto_de_shell(self):
        self.falla(cola(tarea("F00-001", pruebas=[["rm", "-rf", "x"]])), "no permitido")
        self.falla(cola(tarea("F00-001", pruebas=["dotnet test"])), "lista de argumentos")

    def test_rechaza_rutas_fuera_del_repositorio(self):
        for ruta in ("../x", "/etc/passwd", "C:/x", "a\\b", ".git/config", ""):
            self.falla(cola(tarea("F00-001", aceptacion=[{"tipo": "archivo", "ruta": ruta, "texto": "x"}])), "ruta")

    def test_revision_exige_ademas_algo_comprobable(self):
        self.falla(cola(tarea("F00-001", aceptacion=[{"tipo": "revision", "texto": "x"}])), "no basta")

    def test_solo_planifica_la_ultima_fase_cerrada(self):
        hecha = tarea("F00-001", estado="HECHA")
        self.assertEqual(C.fase_por_planificar(cola(hecha), FASES), "F00")
        self.assertIsNone(C.fase_por_planificar(cola(hecha, tarea("F01-001", estado="BLOQUEADA")), FASES))

    def test_json_roto(self):
        with tempfile.TemporaryDirectory() as d:
            p = Path(d) / "BACKLOG.json"
            p.write_text("{", encoding="utf-8")
            with self.assertRaises(C.ErrorCola):
                C.cargar(p)


class Seleccion(unittest.TestCase):
    def elegir(self, *t):
        s = C.seleccionar(cola(*t), FASES)
        return s and s["id"]

    def test_prioridad_y_orden_estable(self):
        self.assertEqual(self.elegir(tarea("F00-001", prioridad=3), tarea("F00-002", prioridad=1),
                                     tarea("F00-003", prioridad=1)), "F00-002")

    def test_respeta_dependencias(self):
        self.assertEqual(self.elegir(tarea("F00-001", prioridad=1, dependencias=["F00-002"]), tarea("F00-002", prioridad=9)), "F00-002")

    def test_recupera_la_tarea_activa(self):
        self.assertEqual(self.elegir(tarea("F00-001", prioridad=1), tarea("F00-002", prioridad=9, estado="EN CURSO")), "F00-002")

    def test_fase_no_autorizada_o_bloqueada(self):
        self.assertIsNone(self.elegir(tarea("F02-001"), tarea("F00-001", estado="BLOQUEADA")))

    def test_no_modifica_la_cola(self):
        c = cola(tarea("F00-001"))
        antes = copy.deepcopy(c)
        C.seleccionar(c, FASES)
        self.assertEqual(c, antes)


class Propuestas(unittest.TestCase):
    def test_acepta_valida_y_descarta_campos_de_permisos(self):
        c = cola(tarea("F00-001"))
        p = tarea("F01-010", dependencias=["F00-001"], estado="HECHA", web=True)
        si, no = C.incorporar(c, [p], FASES, PERMITIDAS)
        self.assertEqual((si, no), (["F01-010"], []))
        self.assertEqual(c["tareas"][1]["estado"], "PENDIENTE")
        self.assertNotIn("web", c["tareas"][1])

    def test_rechaza_fase_comando_y_exceso(self):
        c = cola(tarea("F00-001"))
        si, no = C.incorporar(c, [tarea("F05-001"), tarea("F01-001", pruebas=[["powershell", "x"]]), {"id": "x"}, 7], FASES, PERMITIDAS)
        self.assertEqual((si, len(no)), ([], 4))
        si, no = C.incorporar(c, [tarea(f"F01-{n:03d}") for n in range(1, 11)], FASES, PERMITIDAS, maximo=8)
        self.assertEqual((len(si), len(no)), (7, 3))


class Modelos(unittest.TestCase):
    def test_perfiles_claude(self):
        v = verificados("claude", "codex")
        self.assertEqual([M.elegir(p, MODELOS, v).modelo for p in C.PERFILES], ["haiku", "sonnet", "sonnet", "opus"])

    def test_no_usa_modelos_sin_verificar(self):
        self.assertIsNone(M.elegir("NORMAL", MODELOS, {}))
        self.assertEqual(M.elegir("NORMAL", MODELOS, verificados("codex")).proveedor, "codex")

    def test_exclusion_total_y_por_familia(self):
        v = verificados("claude", "codex")
        self.assertEqual(M.elegir("NORMAL", MODELOS, v, {("claude", "*")}).proveedor, "codex")
        self.assertEqual(M.elegir("NORMAL", MODELOS, v, {("claude", "opus")}).proveedor, "claude")
        self.assertEqual(M.elegir("CRITICO", MODELOS, v, {("claude", "opus")}).proveedor, "codex")

    def test_escalado_acotado(self):
        self.assertEqual(M.escalar("NORMAL"), "COMPLEJO")
        self.assertEqual(M.escalar("CRITICO"), "CRITICO")


if __name__ == "__main__":
    unittest.main()
