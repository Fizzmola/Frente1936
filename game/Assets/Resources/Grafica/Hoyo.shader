// Hoyo de una explosión: un disco pegado al suelo en el que cada punto calcula dónde toca la vista el fondo de un cuenco.
Shader "Frente1936/Hoyo"
{
    Properties { _Hondo ("Hondo", Float) = 0.45 }
    SubShader
    {
        Tags { "Queue"="AlphaTest+12" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Offset -2, -2
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            float _Hondo;
            struct v2f { float4 pos : SV_POSITION; float2 p : TEXCOORD0; float3 ojo : TEXCOORD1; float3 sol : TEXCOORD2; float3 n : TEXCOORD3; float2 sitio : TEXCOORD4; UNITY_FOG_COORDS(5) };
            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.p = v.texcoord.xy;
                o.ojo = v.vertex.xyz - mul(unity_WorldToObject, float4(_WorldSpaceCameraPos, 1)).xyz;
                o.sol = mul((float3x3)unity_WorldToObject, _WorldSpaceLightPos0.xyz);
                o.n = v.normal;
                o.sitio = mul(unity_ObjectToWorld, float4(0, 0, 0, 1)).xz;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }
            float azar(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float ruido(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(azar(i), azar(i + float2(1, 0)), f.x), lerp(azar(i + float2(0, 1)), azar(i + 1), f.x), f.y);
            }
            float grano(float2 p) { return ruido(p) * 0.5 + ruido(p * 2.3 + 7) * 0.3 + ruido(p * 5.1 + 3) * 0.2; }
            fixed4 frag(v2f i) : SV_Target
            {
                float3 d = normalize(i.ojo), sol = normalize(i.sol), n = normalize(i.n);
                float2 p = i.p, base = i.sitio * 0.37;
                float a = atan2(p.y, p.x);
                // El borde no es un círculo perfecto.
                float borde = 1 + (ruido(base + float2(cos(a), sin(a)) * 2.2) - 0.5) * 0.28;
                float r = length(p) / borde;
                float3 q = float3(p.x, 0, p.y);
                float luz = 1, dentro = 0;
                if (r < 1)
                {
                    dentro = 1;
                    float2 s = p / borde, k = d.xz / borde;
                    float A = _Hondo * dot(k, k), B = 2 * _Hondo * dot(s, k) - d.y, C = _Hondo * (dot(s, s) - 1);
                    float t = -2 * C / max(1e-4, B + sqrt(max(0, B * B - 4 * A * C)));
                    float2 h = s + k * t;
                    q = float3(h.x, _Hondo * (dot(h, h) - 1), h.y);
                    n = normalize(float3(-2 * _Hondo * h.x, 1, -2 * _Hondo * h.y));
                    // El propio borde da sombra dentro.
                    float2 salida = h - sol.xz / max(0.08, sol.y) * q.y;
                    luz = 1 - smoothstep(0.82, 1.08, length(salida));
                }
                float g = grano(q.xz * 5 + base);
                n = normalize(n + float3(grano(q.xz * 9 + base) - 0.5, 0, grano(q.xz * 9 - base) - 0.5) * 0.9);
                float3 tierra = lerp(float3(0.23, 0.165, 0.105), float3(0.42, 0.33, 0.22), g);
                // El fondo, tiznado; los terrones del borde, más claros.
                tierra *= dentro > 0.5 ? lerp(0.42, 1, saturate(dot(q.xz, q.xz) * 1.1)) : lerp(1, 0.8, saturate(r - 1));
                float3 c = tierra * (_LightColor0.rgb * saturate(dot(n, sol)) * luz + max(0, ShadeSH9(half4(UnityObjectToWorldNormal(n), 1))) * lerp(1, 0.5 + 0.5 * saturate(1 + q.y * 1.6), dentro));
                // Fuera, la tierra saltada se deshace en radios.
                float rayos = ruido(float2(a * 5 + base.x, r * 1.5)) * 0.6 + g * 0.6;
                float alfa = r < 1.12 ? 1 : saturate(1.25 - (r - 1.12) * 1.5 - (1 - rayos) * saturate((r - 1.1) * 3));
                alfa *= saturate((2.05 - length(p)) * 4);
                fixed4 col = fixed4(c, alfa);
                UNITY_APPLY_FOG(i.fogCoord, col);
                return col;
            }
            ENDCG
        }
    }
}
