"""Hace los mapas v2 a partir de los de siempre, que no se tocan: Arén grande v2 y Arén pequeño v2, en Conquista y Asalto.

El terreno, las casas y las banderas son los mismos archivos .inc: un arreglo en el pueblo llega a los dos. Lo que cambia es
la orden 'v2', que enciende las mecánicas de Simulation.Moderno y el aspecto nuevo, y 'clima'. Uso: python tools/aren_v2.py
"""
from pathlib import Path

ESCENARIOS = Path(__file__).resolve().parent.parent / "game/Assets/StreamingAssets/Scenarios"
MAPAS = {
    "aren_grande": ("Arén grande v2", "aren_grande_v2", "atardecer"),
    "aren_grande_ofensiva": ("Arén grande v2", "aren_grande_v2_ofensiva", "atardecer"),
    "aren_real": ("Arén pequeño v2", "aren_pequeno_v2", "despejado"),
    "aren_real_ofensiva": ("Arén pequeño v2", "aren_pequeno_v2_ofensiva", "despejado"),
}
# Contenido propio de los v2: un coche blindado por bando (sitio de tools/medir/cochera) y cañones antitanque junto a banderas,
# en llano y con la calle o el campo por delante. Los cañones son de quien tenga la bandera.
GRANDE = ["canon 3434.6 1738 270 Colegio antitanque", "canon 3744 1843 45 Entrada antitanque", "canon 4047 1941 75 Báscula antitanque"]
PEQUENO = ["canon 334.6 388 270 Colegio antitanque", "canon 760 485 15 Cementerio antitanque", "canon 894 594 30 Ribagorza antitanque"]
PIEZAS = {
    "aren_grande": ["vehicle blindado 3112 1468 320 0", "vehicle blindado 4260 2200 231 1"] + GRANDE,
    "aren_grande_ofensiva": ["vehicle blindado 4003 1952 25 0", "vehicle blindado 4209 2126 284 1"] + GRANDE,
    "aren_real": ["vehicle blindado 139 242 32 0", "vehicle blindado 1111 845 243 1"] + PEQUENO,
    "aren_real_ofensiva": ["vehicle blindado 974 689 210 0", "vehicle blindado 1092 793 241 1"] + [PEQUENO[0], "canon 617 426 15 Granjas antitanque", PEQUENO[2]],
}
# Las fichas del menú: como mucho diez rasgos por escenario.
RASGOS = [
    "Puntos de reunión: tu escuadra los levanta y los refuerzos entran por ellos",
    "Deslizarse, apoyar el arma, arrastrar heridos y levantar a los de tu escuadra",
    "Un coche blindado por bando y tres cañones antitanque junto a las banderas",
    "Casas que arden y se vienen abajo",
    "Despejado, lluvia, niebla, atardecer o noche: se elige en Personalizada",
]


def main():
    for origen, (mapa, destino, clima) in MAPAS.items():
        lineas = (ESCENARIOS / f"{origen}.scenario").read_text(encoding="utf-8").splitlines()
        rasgos = [l for l in lineas if l.startswith("feature ")][:10 - len(RASGOS)]
        sal, puestos = [f"# Generado por tools/aren_v2.py a partir de {origen}.scenario: no editar a mano."], False
        for l in lineas:
            if l.startswith("# Generado"): continue
            if l.startswith("name "):
                l = f"name {mapa}" + (" · Asalto por sectores" if "ofensiva" in origen else " 32 contra 32")
            if l.startswith("map "): l = f"map {mapa}"
            if l.startswith("feature "):
                if not puestos: sal += [f"feature {r}" for r in RASGOS] + rasgos
                puestos = True
                continue
            sal.append(l)
            if l == "fieldkits": sal += ["v2", f"clima {clima}"]
        assert "v2" in sal, origen
        # El pueblo ya castigado: lo propone tools/medir/guerra en coordenadas de Arén pequeño.
        grande = origen.startswith("aren_grande")
        sal += ["# Piezas de los v2."] + PIEZAS[origen] + (["desplaza 1350 3100"] if grande else []) + ["include aren_guerra.inc"] + (["desplaza 0"] if grande else [])
        (ESCENARIOS / f"{destino}.scenario").write_text("\n".join(sal) + "\n", encoding="utf-8", newline="\n")


if __name__ == "__main__": main()
