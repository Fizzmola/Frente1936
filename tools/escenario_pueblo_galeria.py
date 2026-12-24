"""Genera game/Assets/StreamingAssets/Scenarios/pueblo_galeria.scenario.

Mapa de pruebas con los edificios de la galería (Resources/Galeria/Edificios). Cada edificio se escribe como
'edificio clave x y ancho fondo giro' con la huella sacada del catálogo de la galería, un poco recortada para que
aleros y balcones no tapen la calle. Pueblo ficticio de 1936: no reproduce ningún lugar real.

Uso: python -I tools/escenario_pueblo_galeria.py
"""
import os
import sys

RAIZ = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
CATALOGO = os.path.join(RAIZ, "game", "Assets", "Resources", "Galeria", "catalogo_armas_edificios_piezas_soldados.txt")
SALIDA = os.path.join(RAIZ, "game", "Assets", "StreamingAssets", "Scenarios", "pueblo_galeria.scenario")
RECORTE = 0.6  # metros que se quitan a cada medida (0,3 por lado): aleros, balcones y escalones exteriores.

ANCHO, ALTO = 200.0, 140.0
CALLE_Y = 70.0  # eje de la calle mayor (este-oeste)
CALLE_ANCHO = 7.0


def huellas():
    medidas = {}
    with open(CATALOGO, encoding="utf-8") as f:
        for linea in f:
            p = linea.strip().split("|")
            if p[0] != "EDIF" or len(p) < 9:
                continue
            x0, y0, _, x1, y1, _ = (float(v) for v in p[3:9])
            medidas[p[1]] = (x1 - x0, y1 - y0)
    return medidas


def main():
    medidas = huellas()
    piezas = []  # (clave, x0, y0, ancho, fondo, giro)

    def pon(clave, x0, y0, giro=0):
        if clave not in medidas:
            sys.exit("falta en el catálogo: " + clave)
        a, f = medidas[clave]
        if giro % 180:
            a, f = f, a
        a, f = round(a - RECORTE, 2), round(f - RECORTE, 2)
        piezas.append((clave, round(x0, 2), round(y0, 2), a, f, giro))
        return a, f

    def fila(claves, x, borde, norte, hueco=1.6):
        """Fila de casas con la fachada a la calle: al norte crecen hacia arriba desde 'borde'; al sur, hacia abajo."""
        for clave in claves:
            a, f = medidas[clave]
            a, f = a - RECORTE, f - RECORTE
            pon(clave, x, borde if norte else borde - f, 0 if norte else 180)
            x += a + hueco
        return x

    norte = CALLE_Y + CALLE_ANCHO / 2 + 1.5
    sur = CALLE_Y - CALLE_ANCHO / 2 - 1.5
    # Calle mayor, oeste de la Plaza.
    fila(["Casas__casa_aragonesa", "Casas__casa_estrecha_medianeras", "Casas__casa_plaza_balcon",
          "Casas__casa_galeria_madera", "Plaza_Era_Huerta__taberna"], 32.0, norte, True)
    fila(["Edificios_Rurales__escuela_rural", "Edificios_Rurales__horno_pan", "Casas__casa_baja_corral",
          "Interiores_Paisaje__taller_carpinteria"], 32.0, sur, False)
    # Calle mayor, este de la Plaza.
    fila(["Casas__casa_esquina", "Casas__casa_escalonada", "Casas__casa_labranza_L",
          "Estacion_Socorro__casa_socorro"], 120.0, norte, True)
    fila(["Edificios_Rurales__cuartel_rural", "Edificios_Rurales__herreria", "Casas__casa_estrecha_medianeras"],
         120.0, sur, False)
    # Plaza (x 88-114): iglesia al norte, ayuntamiento con soportales al sur.
    pon("Plaza_Era_Huerta__iglesia_campanario", 93.0, norte + 8.0)
    pon("Calles_Molino_Ruinas__ayuntamiento_soportales", 92.0, sur - 6.0 - 12.7, 180)
    # Era (noroeste): granero, pajar y palomar alrededor de la era.
    pon("Plaza_Era_Huerta__granero", 22.0, 112.0)
    pon("Casas__pajar_aragones", 44.0, 116.0)
    pon("Edificios_Rurales__palomar", 60.0, 110.0)
    # Huerta (sureste): molino, lavadero, paridera y bodega.
    pon("Calles_Molino_Ruinas__molino_agua", 150.0, 14.0, 90)
    pon("Edificios_Rurales__lavadero", 132.0, 34.0)
    pon("Edificios_Rurales__paridera", 170.0, 34.0)
    pon("Edificios_Rurales__bodega_excavada", 118.0, 6.0)
    # Afueras: ermita junto a la base republicana, masada y fortín hacia la nacional.
    pon("Edificios_Rurales__ermita", 20.0, 12.0)
    pon("Edificios_Rurales__masada_torre", 166.0, 104.0)
    pon("Edificios_Rurales__fortin_hormigon", 182.0, 72.0 + 6.0, 90)
    pon("Edificios_Rurales__transformador", 116.0, 98.0)

    out = []
    w = out.append
    w("# Mapa de pruebas con los edificios de la galería. Generado por tools/escenario_pueblo_galeria.py: no editar a mano.")
    w("# Pueblo ficticio de 1936; los edificios son macizos para el núcleo (no se entra) y llevan encima su modelo.")
    w("version 1")
    w("name Pueblo de la galería 16 contra 16")
    w("clase experimental")
    w("map Pueblo de la galería")
    w("about Mapa de pruebas con los edificios nuevos de Blender: calle mayor, Plaza con iglesia y ayuntamiento,")
    w("about era al noroeste y huerta al sureste. Los edificios son macizos: se ven, tapan y protegen, pero no se entra.")
    w("feature Edificios nuevos de Blender sobre su huella real")
    w("feature Plaza con iglesia y ayuntamiento con soportales")
    w("feature Era con granero al noroeste; huerta con molino al sureste")
    w("feature F6 Plaza a pie · F7 Vista aérea")
    w("size %g %g" % (ANCHO, ALTO))
    w("side 0 Republicanos")
    w("side 1 Nacionales")
    w("base 6 194")
    w("")
    w("# Calles: mayor este-oeste, Plaza y caminos a la era y a la huerta.")
    w("street -6 %g 88 %g %g road" % (CALLE_Y, CALLE_Y, CALLE_ANCHO))
    w("street 88 %g 114 %g 12 plaza" % (CALLE_Y, CALLE_Y))
    w("street 114 %g 206 %g %g road" % (CALLE_Y, CALLE_Y, CALLE_ANCHO))
    w("street 28 %g 28 106 4 path" % (CALLE_Y + CALLE_ANCHO / 2))
    w("street 28 106 64 106 4 path")
    w("street 116 %g 116 30 4 path" % (CALLE_Y - CALLE_ANCHO / 2))
    w("street 116 30 160 30 4 path")
    w("")
    w("# Edificios: clave x y ancho fondo giro (huella del catálogo menos %.1f m)." % RECORTE)
    for clave, x0, y0, a, f, giro in piezas:
        w("edificio %s %g %g %g %g %d" % (clave, x0, y0, a, f, giro))
    w("")
    w("# Cobertura baja en calles y campos (carros, pretiles, sacos).")
    for x, y, a, f in [(54, 100, 4, 1),
                       (36, 96, 1, 4), (124, 42, 4, 1), (146, 46, 1, 4), (16, 60, 1, 5), (184, 60, 1, 5),
                       (20, 84, 4, 1), (176, 52, 4, 1)]:
        w("cover %g %g %g %g" % (x, y, a, f))
    for x, y in [(86, 74), (110, 57), (66, 100), (140, 28)]:
        w("sandbags %g %g 1 2" % (x, y))
    w("")
    w("landmark 100 %g Plaza" % CALLE_Y)
    w("landmark 40 108 Era")
    w("landmark 152 42 Huerta")
    w("sector Era 42 100 11")
    w("sector Plaza 101 %g 12" % CALLE_Y)
    w("sector Huerta 152 42 11")
    w("camera Plaza 100 %g 1.7 90 0" % (CALLE_Y - 2))
    w("camera General 100 4 60 0 35")
    w("")
    w("pesadas")
    w("mode conquest")
    w("minutes 15")
    w("force 0 16 100")
    w("force 1 16 100")
    with open(SALIDA, "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(out) + "\n")
    print("escrito %s con %d edificios" % (os.path.relpath(SALIDA, RAIZ), len(piezas)))


if __name__ == "__main__":
    main()
