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


if __name__ == "__main__":
    unittest.main()
