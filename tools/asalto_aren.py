"""Hace el Asalto por sectores de Arén grande a partir de aren_grande.scenario: mismo mapa, otra batalla.

La República defiende y los Nacionales atacan. El frente entra por la carretera nacional y va de sector en sector:
Báscula, Entrada, Colegio, Iglesia, Plaza Mayor, Castillo y Sobrecastell. Uso: python tools/asalto_aren.py
"""
from pathlib import Path

ESCENARIOS = Path(__file__).resolve().parent.parent / "game/Assets/StreamingAssets/Scenarios"
# Sectores de la fase y por dónde entra cada bando mientras dura: defensa y ataque.
FASES = [
    (["Báscula"], (3830, 1870), (4210, 2130)),
    (["Entrada"], (3540, 1790), (3950, 1920)),
    (["Colegio"], (3300, 1590), (3570, 1790)),
    (["Iglesia"], (3300, 1550), (3500, 1720)),
    (["Mayor"], (3190, 1540), (3410, 1640)),
    (["Castillo"], (3285, 1425), (3330, 1565)),
    (["Sobrecastell"], (3280, 420), (3400, 830)),
]
MAYOR = "sector Mayor 3305 1555 11"
MINUTOS, SOSTENER, DEFENSA, ATAQUE = 10, 20, 215, 310


def main():
    lineas = (ESCENARIOS / "aren_grande.scenario").read_text(encoding="utf-8").splitlines()
    fuera = ("#", "feature Siete", "feature A Berganuy", "relevos", "mode", "minutes", "force", "sector Berganuy")
    sal = ["# Generado por tools/asalto_aren.py a partir de aren_grande.scenario: no editar a mano."]
    # En el orden en que se atacan, que es el de las fichas en pantalla.
    sectores = {"Mayor": MAYOR}
    for l in lineas:
        if l.startswith(fuera): continue
        if l.startswith("sector "):
            sectores[l.split()[1]] = l
            continue
        if l.startswith("canon "): sal += [sectores[n] for f in FASES for n in f[0]]
        if l.startswith("name "): l = "name Arén, Berganuy y Sobrecastell · Asalto por sectores"
        if l.startswith("feature La República sale"):
            sal += ["feature La República defiende; los Nacionales atacan sector a sector desde la carretera nacional",
                    "feature Siete sectores: Báscula, Entrada, Colegio, Iglesia, Plaza Mayor, Castillo y Sobrecastell",
                    f"feature Cada fase son {MINUTOS} minutos; al avanzar, el ataque recibe refuerzos y los dos bandos salen más adelante"]
            continue
        if l.startswith("feature Quien tiene"): l = "feature La República empieza con el cañón del castillo; quien tome el castillo se lo queda"
        sal.append(l)
    sal += ["mode offensive attacker 1", "garrison 2", f"minutes {MINUTOS}", f"hold {SOSTENER}"]
    sal += [f"phase {d[0]} {a[0]} {' '.join(s)}" for s, d, a in FASES]
    for n, (_, d, a) in enumerate(FASES, 1):
        sal += [f"phasespawn {n} 0 {d[0]} {d[1]}", f"phasespawn {n} 1 {a[0]} {a[1]}"]
    sal += [f"force 0 32 {DEFENSA}", f"force 1 32 {ATAQUE}"]
    (ESCENARIOS / "aren_grande_ofensiva.scenario").write_text("\n".join(sal) + "\n", encoding="utf-8", newline="\n")


if __name__ == "__main__": main()
