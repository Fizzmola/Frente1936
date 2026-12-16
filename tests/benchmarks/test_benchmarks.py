import json
import sys
import tempfile
import unittest
from pathlib import Path

RAIZ = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(RAIZ / "benchmarks"))
import analyze  # noqa: E402
import run  # noqa: E402

SPEC = json.loads((RAIZ / "benchmarks/spec.json").read_text(encoding="utf-8"))


class Pruebas(unittest.TestCase):
    def escribir(self, carpeta, nombre, tiempos):
        (Path(carpeta) / nombre).write_text("# motor;x\nms\n" + "\n".join(map(str, tiempos)), encoding="utf-8")

    def test_especificacion(self):
        ids = [c["id"] for c in SPEC["casos"]]
        self.assertEqual(len(ids), len(set(ids)))
        for c in SPEC["casos"]:
            self.assertTrue((RAIZ / "game/Assets/StreamingAssets/Scenarios" / (c["escenario"] + ".scenario")).exists())
            self.assertIn(c["vista"], ("free", "player"))
            self.assertEqual(c["exploratorio"], c["por_bando"] > 100)

    def test_la_orden_lleva_los_argumentos_que_lee_el_juego(self):
        codigo = (RAIZ / "game/Assets/Scripts/FrameBenchmark.cs").read_text(encoding="utf-8")
        for a in ("-benchmark", "-side", "-view", "-seconds", "-output"):
            self.assertIn(a, run.orden("x", SPEC, SPEC["casos"][0], "y"))
            self.assertIn('"' + a + '"', codigo)

    def test_percentiles_y_fps_reales(self):
        r = analyze.resumir([10.0] * 98 + [50.0, 100.0])
        self.assertAlmostEqual(r["fps"], 1000 * 100 / 1130)
        self.assertEqual((r["p50"], r["p95"], r["p99"]), (10.0, 10.0, 100.0))
        self.assertAlmostEqual(r["low1"], 10.0)

    def test_lo_no_medido_se_declara_y_lo_roto_se_descarta(self):
        with tempfile.TemporaryDirectory() as d:
            a, b = SPEC["casos"][0]["id"], SPEC["casos"][1]["id"]
            for n in (1, 2, 3):
                self.escribir(d, f"{a}.{n}.csv", [10.0] * 200)
            self.escribir(d, f"{b}.1.csv", [10.0] * 5)
            texto = analyze.informe(d, SPEC)
            self.assertIn(f"| {a} | 3 | 100.0 |", texto)
            self.assertIn("cumple", texto)
            self.assertIn(f"| {b} | 0 | NO MEDIDO", texto)
            self.assertIn("solo 5 fotogramas", texto)

    def test_inventario_de_belchite(self):
        d = json.loads((RAIZ / "data/belchite/inventory.json").read_text(encoding="utf-8"))
        self.assertGreater(len(d["elementos"]), 0)
        ids = set()
        for e in d["elementos"]:
            self.assertEqual(set(d["campos"]), set(e), e.get("asset_id"))
            self.assertNotIn(e["asset_id"], ids)
            ids.add(e["asset_id"])
            self.assertIn(e["confianza"], ("A", "B", "C", "SIN EVALUAR"))
            self.assertIn(e["estado"], ("REFERENCIA", "APROBADO", "EXCLUIDO"))
            if e["estado"] == "APROBADO":
                for campo in ("licencia", "evidencia_derechos", "atribucion", "fecha_documento"):
                    self.assertTrue(e[campo], f"{e['asset_id']} aprobado sin {campo}")

    def tabla(self, nombre):
        filas = (RAIZ / "data/history" / nombre).read_text(encoding="utf-8").strip("\n").split("\n")
        cabecera = filas[0].split("\t")
        return cabecera, [dict(zip(cabecera, f.split("\t"))) for f in filas[1:] if f.count("\t") == len(cabecera) - 1], len(filas) - 1

    def test_catalogo_historico(self):
        _, fuentes, total_fuentes = self.tabla("fuentes.tsv")
        self.assertEqual(len(fuentes), total_fuentes, "fila de fuentes con columnas de más o de menos")
        ids_fuentes = {f["id"] for f in fuentes}
        self.assertEqual(len(ids_fuentes), len(fuentes))
        _, catalogo, total = self.tabla("catalogo.tsv")
        self.assertEqual(len(catalogo), total, "fila del catálogo con columnas de más o de menos")
        ids = set()
        categorias = set()
        for e in catalogo:
            self.assertNotIn(e["id"], ids)
            ids.add(e["id"])
            categorias.add(e["categoria"])
            self.assertIn(e["relevancia_belchite"], ("DOCUMENTADA", "PROBABLE", "POR VERIFICAR", "IMPROBABLE"), e["id"])
            self.assertIn(e["confianza"], ("A", "B", "C", "SIN EVALUAR"), e["id"])
            self.assertIn(e["estado"], ("POR VERIFICAR", "VERIFICADO", "DESCARTADO"), e["id"])
            citadas = [f.strip() for f in e["fuentes"].split(";") if f.strip()]
            for f in citadas:
                self.assertIn(f, ids_fuentes, f"{e['id']} cita una fuente que no está en fuentes.tsv")
            # Nada se da por verificado sin fuentes y sin una confianza A o B.
            if e["estado"] == "VERIFICADO":
                self.assertTrue(citadas, f"{e['id']} verificado sin fuentes")
                self.assertIn(e["confianza"], ("A", "B"), e["id"])
        for c in ("armas", "vehiculos", "blindados", "aviacion", "artilleria", "uniformes", "unidades", "arquitectura", "atmosfera"):
            self.assertIn(c, categorias)

    def test_el_codigo_no_lee_el_catalogo(self):
        # Los datos históricos están separados de la lógica: ni el núcleo ni Unity dependen de ellos.
        for carpeta in ("src", "game/Assets/Scripts"):
            for archivo in (RAIZ / carpeta).rglob("*.cs"):
                # Un comentario puede citarlo; una ruta entre comillas sería una lectura.
                texto = archivo.read_text(encoding="utf-8-sig")
                for ruta in ('"data/history', 'catalogo.tsv"', 'fuentes.tsv"'):
                    self.assertFalse(ruta in texto, f"{archivo.name} lee {ruta}")


if __name__ == "__main__":
    unittest.main()
