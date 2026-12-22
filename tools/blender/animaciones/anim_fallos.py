"""Lista solo lo que se sale de tolerancia: py anim_fallos.py a.json ... (código 1 si hay fallos)"""
import json, sys
n = 0
for f in sys.argv[1:]:
    for c, r in json.load(open(f, encoding="utf-8")).items():
        m = []
        if r["giro_hueso"][0] > 60: m.append("tirón %s" % r["giro_hueso"])
        if r["suelo"][2] < -0.03: m.append("cuerpo bajo el suelo %s" % r["suelo"])
        if r["suelo"][0] > 0.06 and c not in ("Carrera_Fusil", "Franqueo_Muro", "Salto_Vuelo"): m.append("flota %s" % r["suelo"])
        if r["arma_suelo"][0] < -0.02: m.append("arma bajo el suelo %s" % r["arma_suelo"])
        if max(r["munecaD"][0], r["munecaI"][0]) > 60: m.append("muñeca %s %s" % (r["munecaD"], r["munecaI"]))
        if r["salto_hueso"][0] > 0.35: m.append("salto %s" % r["salto_hueso"])
        if "cierre" in r and (r["cierre"][0] > 3 or r["cierre"][1] > 0.02): m.append("bucle abierto %s" % r["cierre"])
        if ("Mira" in c or c.startswith("Asomar") or c.startswith("Tumbado_Disparo")) and "Arriba" not in c and "Abajo" not in c:
            for a, v in r["canon"].items():
                if (a != "Fusil" or len(r["canon"]) == 1) and max(abs(x) for x in v[-1]) > 2: m.append("cañón desviado %s %s" % (a, v[-1]))
        if m: n += 1; print("FALLO", c, "·", " · ".join(m))
print("clips con fallos:", n)
sys.exit(1 if n else 0)
