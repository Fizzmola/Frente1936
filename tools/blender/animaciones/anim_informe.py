"""Tabla de la auditoría: py anim_informe.py a.json b.json ..."""
import json, sys
for f in sys.argv[1:]:
    print("==", f.replace("\\", "/").split("/")[-1])
    for n, r in json.load(open(f, encoding="utf-8")).items():
        c = " ".join("%s%s" % (k[:9], v if v[0] != v[1] or v[1] != v[2] else v[0]) for k, v in r["canon"].items() if k != "Fusil" or len(r["canon"]) == 1)
        print("%-24s D%.2f@%d I%.2f@%d(min%.2f) mD%d mI%d suelo%+.2f/%+.2f(%s) arma%+.2f@%d giro%d@%d %s sal%.2f pz%.2f@%d %s %s | %s" % (n, r["manoD"][0], r["manoD"][1], r["manoI"][0], r["manoI"][1], r["manoI"][2],
              r["munecaD"][0], r["munecaI"][0], r["suelo"][0], r["suelo"][2], r["suelo"][4][:4], r["arma_suelo"][0], r["arma_suelo"][1], r["giro_hueso"][0], r["giro_hueso"][1], r["giro_hueso"][2],
              r["salto_hueso"][0], r["salto_pieza"][0], r["salto_pieza"][1], ("cie%s" % r["cierre"]) if "cierre" in r else "", ("v%s" % r["vel_apoyo"]) if "vel_apoyo" in r else "", c))
