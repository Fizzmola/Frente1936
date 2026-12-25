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
# Las fichas del menú: como mucho diez rasgos por escenario.
RASGOS = [
    "Puntos de reunión: tu escuadra los levanta y los refuerzos entran por ellos",
    "Deslizarse, apoyar el arma, arrastrar heridos y levantar a los de tu escuadra",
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
        (ESCENARIOS / f"{destino}.scenario").write_text("\n".join(sal) + "\n", encoding="utf-8", newline="\n")


if __name__ == "__main__": main()
