"""Compila los sombreadores propios con el compilador de Direct3D de Windows y las cabeceras de Unity.

Detecta errores de HLSL sin abrir Unity. No ejecuta el generador de sombreadores de superficie, así que no lo sustituye.
Uso: python tools/visor/sombreadores.py "C:/Program Files/Unity/Hub/Editor/<versión>/Editor/Data/Resources/CGIncludes"
"""
import ctypes
import re
import sys
from pathlib import Path

graf = Path(__file__).resolve().parents[2] / "game/Assets/Resources/Grafica"
cg = Path(sys.argv[1])
dll = ctypes.WinDLL("d3dcompiler_47")


def mete(t, visto, base):
    def uno(m):
        f = next((d / m[1] for d in (base, graf, cg) if (d / m[1]).exists()), None)
        if f is None or f in visto:
            return ""
        visto.add(f)
        return mete(f.read_text(encoding="utf-8-sig", errors="replace"), visto, f.parent)
    return re.sub(r'^[ \t]*#[ \t]*include[ \t]+"([^"]+)"[^\n]*', uno, t, flags=re.M)


def texto(blob):
    v = ctypes.cast(blob, ctypes.POINTER(ctypes.POINTER(ctypes.c_void_p))).contents
    p = ctypes.WINFUNCTYPE(ctypes.c_void_p, ctypes.c_void_p)(v[3])(blob)
    return ctypes.string_at(p).decode("utf-8", "replace")


def compila(nombre, codigo, entrada, modelo):
    cabeza = "#define SHADER_API_D3D11 1\n#define UNITY_VERSION 60003\n#define SHADER_TARGET 30\n#define UNITY_COMPILER_HLSL 1\n#define UNITY_UV_STARTS_AT_TOP 1\n#define UNITY_REVERSED_Z 1\n#define DIRECTIONAL 1\n"
    b = (cabeza + mete(codigo, set(), graf)).encode("utf-8")
    ok, mal = ctypes.c_void_p(), ctypes.c_void_p()
    r = dll.D3DCompile(b, len(b), nombre.encode(), None, None, entrada.encode(), modelo.encode(), 0x1000, 0, ctypes.byref(ok), ctypes.byref(mal))
    errores = [l for l in (texto(mal).splitlines() if mal else []) if "error" in l]
    print(("bien " if r == 0 else "MAL  ") + nombre, entrada, *errores[:6], sep="  ")
    return r == 0


todo = True
for f in sorted(graf.glob("*.shader")):
    t = f.read_text(encoding="utf-8-sig")
    comun = "".join(re.findall(r"CGINCLUDE(.*?)ENDCG", t, re.S))
    for k, c in enumerate(re.findall(r"CGPROGRAM(.*?)ENDCG", t, re.S)):
        m = re.search(r"#pragma surface (\w+) (\w+)(?: .*?vertex:(\w+))?(?:.*?finalcolor:(\w+))?", c)
        if not m:
            for tipo, modelo in (("vertex", "vs_4_0"), ("fragment", "ps_4_0")):
                todo &= compila(f"{f.stem} {k}", comun + c, re.search(rf"#pragma {tipo} (\w+)", c)[1], modelo)
            continue
        surf, luz, _, _ = m.groups()
        vert = re.search(r"vertex:(\w+)", m.string[m.start():m.string.index("\n", m.start())])
        final = re.search(r"finalcolor:(\w+)", m.string[m.start():m.string.index("\n", m.start())])
        entrada = re.search(r"struct Input\s*\{(.*?)\}", c, re.S)[1]
        campos = [x for x in re.findall(r"\w+\s+(\w+)\s*(?::\s*\w+)?;", entrada)]
        ancho = {"color": "float4"}
        entra = "\n".join(f"i.{n} = ({re.search(rf'(\w+)\s+{n}\b', entrada)[1]})(p.a{j % 8}.xyzw);" for j, n in enumerate(campos))
        ilumina = "half4 col = 0;" if luz == "Lambert" else f"half4 col = Lighting{luz}(o, _WorldSpaceLightPos0.xyz, p.a6.xyz, p.a5.x);"
        datos = "i.internalSurfaceTtoW0 = p.a5.xyz; i.internalSurfaceTtoW1 = p.a6.xyz; i.internalSurfaceTtoW2 = p.a7.xyz;" if "INTERNAL_DATA" in entrada else ""
        fin = f"fixed4 q = col + half4(o.Emission, 0); {final[1]}(i, o, q); return q;" if final else "return col + half4(o.Emission + o.Albedo, 0);"
        pie = "struct Ent { " + " ".join(f"float4 a{j} : TEXCOORD{j};" for j in range(8)) + " };\n" + f"float4 prueba(Ent p) : SV_Target {{ Input i; UNITY_INITIALIZE_OUTPUT(Input, i); {entra} {datos} SurfaceOutput o; UNITY_INITIALIZE_OUTPUT(SurfaceOutput, o); o.Normal = p.a5.xyz; {surf}(i, o); {ilumina} {fin} }}\n"
        cab = '#include "UnityCG.cginc"\n#include "Lighting.cginc"\n#define INTERNAL_DATA half3 internalSurfaceTtoW0; half3 internalSurfaceTtoW1; half3 internalSurfaceTtoW2;\n#define WorldNormalVector(data,normal) fixed3(dot(data.internalSurfaceTtoW0,normal), dot(data.internalSurfaceTtoW1,normal), dot(data.internalSurfaceTtoW2,normal))\n'
        todo &= compila(f.stem, cab + c + pie, "prueba", "ps_4_0")
        if vert:
            dos = re.search(rf"void {vert[1]}\([^)]*,", c)
            llama = f"Input o; {vert[1]}(v, o); z = o.{campos[0]}.xyxy + v.vertex;" if dos else f"{vert[1]}(v); z = v.vertex;"
            todo &= compila(f.stem, cab + c + f"float4 vprueba(appdata_full v, out float4 z : TEXCOORD0) : SV_POSITION {{ {llama} return UnityObjectToClipPos(v.vertex); }}\n", "vprueba", "vs_4_0")
sys.exit(0 if todo else 1)
