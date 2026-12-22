"""Pruebas de tools/plano_vega.py (P4-01) contra el escenario real de la Vega.

Las cotas esperadas salen del núcleo y están publicadas en docs/evidence/p3-casas/p3-09-casa-era-sur.md.
"""
import struct
import sys
import tempfile
import unittest
import zlib
from pathlib import Path

RAIZ = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(RAIZ / "tools"))
import plano_vega as pv  # noqa: E402

ESCENARIOS = RAIZ / "game" / "Assets" / "StreamingAssets" / "Scenarios"
CONQUISTA = ESCENARIOS / "pueblo_de_la_vega.scenario"
OFENSIVA = ESCENARIOS / "pueblo_de_la_vega_ofensiva.scenario"


class Lectura(unittest.TestCase):
    def test_expande_el_include_compartido(self):
        escena = pv.Escena(pv.leer(str(CONQUISTA)))
        casas_inc = sum(1 for linea in (ESCENARIOS / "vega_layout.inc").read_text(encoding="utf-8-sig").splitlines()
                        if linea.split("#")[0].split()[:1] == ["house"])
        self.assertEqual(len(escena.casas), casas_inc)
        self.assertEqual((escena.ancho, escena.alto), (216.0, 150.0))
        self.assertEqual([s[0] for s in escena.sectores], ["Era", "Plaza", "Huerta"])
        self.assertEqual(escena.modo, "conquest")
        self.assertEqual(escena.base, (12.0, 204.0))

    def test_la_ofensiva_toma_su_base_y_sus_fases(self):
        escena = pv.Escena(pv.leer(str(OFENSIVA)))
        self.assertEqual(escena.base, (8.0, 165.0))
        self.assertEqual([f[2] for f in escena.fases], ["Era", "Plaza", "Huerta"])
        self.assertEqual(escena.apariciones, [(1, 0, 8.0, 118.0)])

    def test_puerta_movida_en_p3_09(self):
        escena = pv.Escena(pv.leer(str(CONQUISTA)))
        casa = next(c for c in escena.casas if c[:2] == (58.0, 84.0))
        self.assertEqual(casa[4], [("y0", 6.0), ("y1", 6.0)])
        self.assertEqual(pv.puerta_en(casa, "y1", 6.0), pv.PUERTA_P3_09)


class Relieve(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.escena = pv.Escena(pv.leer(str(CONQUISTA)))
        cls.relieve = pv.Relieve(cls.escena)

    def test_reproduce_las_cotas_del_nucleo(self):
        # P3-09: perfil en y = 89 entre la casa (58,84) y la (73,84); escuela, x = 78, y = 32 y 34.
        esperadas = {(68, 89): 3.65, (70, 89): 3.65, (70.5, 89): 4.11, (71, 89): 4.57, (72, 89): 5.50,
                     (73, 89): 5.50, (78, 32): 2.77, (78, 34): 4.92}
        for (x, y), h in esperadas.items():
            self.assertAlmostEqual(self.relieve.suelo(x, y), h, delta=0.006, msg="(%s, %s)" % (x, y))

    def test_meseta_llana_en_el_centro(self):
        self.assertAlmostEqual(self.relieve.suelo(111, 70), 5.5, places=3)
        self.assertEqual(self.relieve.suelo(2, 2), 0.0)

    def test_el_talud_de_p3_09_pasa_de_40_grados(self):
        # 1,85 m en 2 m: unos 43°, en la casilla x 70-72, y 88-90.
        self.assertGreater(self.relieve.pendiente(35, 44), 40.0)

    def test_cada_punto_de_talud_tiene_una_casilla_de_mas_de_30_grados_cerca(self):
        tal = self.relieve.taludes()
        for n, x, y, tipo, _, _ in pv.PUNTOS:
            if tipo != "talud":
                continue
            cerca = [v for v in tal if abs(v[0] * pv.CELDA + 1 - x) <= 3 and abs(v[1] * pv.CELDA + 1 - y) <= 3]
            self.assertTrue(cerca, "punto %d (%s, %s) sin talud a menos de 2 m" % (n, x, y))

    def test_grupos_agrupan_vecinas(self):
        zonas = pv.grupos({(0, 0): 31, (1, 1): 32, (5, 5): 40})
        self.assertEqual(sorted(len(z) for z in zonas), [1, 2])


class Dibujo(unittest.TestCase):
    def test_genera_un_png_valido(self):
        with tempfile.TemporaryDirectory() as tmp:
            salida = Path(tmp) / "plano.png"
            pv.dibujar(str(OFENSIVA), str(salida))
            datos = salida.read_bytes()
        self.assertEqual(datos[:8], b"\x89PNG\r\n\x1a\n")
        ancho, alto = struct.unpack(">II", datos[16:24])
        self.assertEqual((ancho, alto), (pv.MX + 216 * pv.K + 30 + pv.PANEL, pv.MY + 150 * pv.K + 70))
        largo = struct.unpack(">I", datos[33:37])[0]
        crudo = zlib.decompress(datos[41:41 + largo])
        self.assertEqual(len(crudo), alto * (1 + ancho * 3))

    def test_zonas_de_la_propuesta(self):
        lista = pv.leer_zonas(str(RAIZ / "docs" / "evidence" / "p4-01" / "zonas_propuesta.txt"))
        self.assertEqual(sorted({z[0] for z in lista}), ["Z1", "Z2", "Z3", "Z4", "Z5", "Z6", "Z7"])
        escena = pv.Escena(pv.leer(str(CONQUISTA)))
        # Las casas nuevas de Z1 y la fuente de Z2 caen en terreno libre: ni casas ni calles debajo.
        for ident, x, y, sx, sy, _ in lista:
            if ident not in ("Z1", "Z2"):
                continue
            for c in escena.casas:
                self.assertFalse(c[0] < x + sx and c[2] > x and c[1] < y + sy and c[3] > y, (ident, x, y, c[:4]))
            for ax, ay, bx, by, anchura, _, _ in escena.calles:
                for i in range(21):
                    px, py = ax + (bx - ax) * i / 20, ay + (by - ay) * i / 20
                    fuera = max(x - px, 0, px - x - sx) + max(y - py, 0, py - y - sy)
                    self.assertGreater(fuera, anchura / 2, (ident, x, y, ax, ay, bx, by))

    def test_texto_sin_acentos(self):
        self.assertEqual(pv.plano("Pasaje de la Labor · Huerta Ñ"), "PASAJE DE LA LABOR   HUERTA N")


if __name__ == "__main__":
    unittest.main()
