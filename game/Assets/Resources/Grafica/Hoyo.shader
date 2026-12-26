// Hoyo de una explosión: tierra removida sobre el cuenco de verdad, con la salpicadura de alrededor.
Shader "Frente1936/Hoyo"
{
    Properties
    {
        _Hondo ("Hondo", Float) = 0.3
        _Quemado ("Tierra quemada", 2D) = "gray" {}
        _QuemadoN ("Su relieve", 2D) = "bump" {}
    }
    SubShader
    {
        Tags { "Queue"="AlphaTest+12" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite On
            Offset -1, -1
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_fog
            #pragma multi_compile_fwdbase nolightmap nodynlightmap nodirlightmap novertexlight
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "AutoLight.cginc"
            float _Hondo, _Guerra;
            sampler2D _Quemado, _QuemadoN;
            struct v2f { float4 pos : SV_POSITION; float2 p : TEXCOORD0; float3 ojo : TEXCOORD1; float3 sol : TEXCOORD2; float3 n : TEXCOORD3; float4 sitio : TEXCOORD4; UNITY_FOG_COORDS(5) SHADOW_COORDS(6) };
            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.p = v.texcoord.xy;
                o.ojo = v.vertex.xyz - mul(unity_WorldToObject, float4(_WorldSpaceCameraPos, 1)).xyz;
                o.sol = mul((float3x3)unity_WorldToObject, _WorldSpaceLightPos0.xyz);
                o.n = v.normal;
                o.sitio = float4(mul(unity_ObjectToWorld, float4(0, 0, 0, 1)).xz, v.vertex.xz);
                TRANSFER_SHADOW(o);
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
                float3 sol = normalize(i.sol), n = normalize(i.n);
                float2 p = i.p, base = i.sitio.xy * 0.37, m = i.sitio.zw;
                float a = atan2(p.y, p.x);
                float r = length(p), luz = 1, dentro = 1 - smoothstep(0.86, 1.1, r);
                float3 q = float3(p.x, _Hondo * min(0, r * r - 1), p.y);
                {
                    // El propio borde da sombra dentro.
                    float2 salida = p - sol.xz / max(0.08, sol.y) * q.y;
                    luz = lerp(1, 1 - smoothstep(0.75, 1.15, length(salida)), dentro);
                }
                // En metros: el grano es igual en un hoyo de mortero que en uno de bomba.
                float g = grano(m * 2.6 + base) * 0.6 + grano(m * 9 + base) * 0.4;
                n = normalize(n + float3(grano(m * 5 + base) - 0.5, 0, grano(m * 5 - base + 40) - 0.5) * 1.1);
                float3 tierra = lerp(float3(0.23, 0.165, 0.105), float3(0.42, 0.33, 0.22), g);
                if (_Guerra > 0)
                {
                    // En los v2, tierra de foto recién removida: oscura y húmeda dentro, seca y clara en lo saltado.
                    float2 f = (m + base * 3) / 1.7;
                    float3 foto = tex2D(_Quemado, f).rgb, relieve = tex2D(_QuemadoN, f).rgb * 2 - 1;
                    float seca = saturate(r * 1.1 - 0.55 + (g - 0.5) * 1.1);
                    tierra = foto * lerp(float3(0.50, 0.44, 0.40), float3(0.92, 0.86, 0.80), seca) * (0.7 + 0.6 * g);
                    // Subsuelo: más pardo que la tierra tostada del campo.
                    tierra = lerp(tierra, dot(tierra, float3(0.3, 0.59, 0.11)) * float3(1.12, 1.0, 0.84), 0.55);
                    // Hollín: a rodales en el fondo y a lenguas hacia fuera.
                    float hollin = saturate((1.15 - r) * 0.9 + (ruido(float2(a * 3 + base.y, r * 2)) - 0.5) * 1.1) * 0.42;
                    tierra *= 1 - hollin;
                    n = normalize(n + float3(relieve.x, 0, relieve.y) * 0.9);
                }
                // El fondo, tiznado; los terrones del borde, más claros.
                tierra *= lerp(lerp(1, 0.8, saturate(r - 1)), lerp(_Guerra > 0 ? 0.75 : 0.42, 1, saturate(r * r * 1.1)), dentro);
                float3 c = tierra * (_LightColor0.rgb * saturate(dot(n, sol)) * luz * SHADOW_ATTENUATION(i) + max(0, ShadeSH9(half4(UnityObjectToWorldNormal(n), 1))) * lerp(1, 0.62 + 0.38 * saturate(1 + q.y * 1.6), dentro) * 1.25);
                // Fuera, la tierra saltada se deshace en radios.
                float fuera = saturate((r - 1.16) / 0.95), mancha = grano(m * 3.3 + base + 11) * 0.55 + ruido(float2(a * 6 + base.x, r * 0.8)) * 0.45;
                // Se deshace en terrones y lenguas; nunca acaba en una línea.
                float alfa = 1 - smoothstep(mancha - 0.16, mancha + 0.10, fuera * 1.15 + 0.02);
                alfa = r < 1.16 ? 1 : alfa * saturate((2.1 - r) * 3);
                fixed4 col = fixed4(c, alfa);
                UNITY_APPLY_FOG(i.fogCoord, col);
                return col;
            }
            ENDCG
        }
    }
}
