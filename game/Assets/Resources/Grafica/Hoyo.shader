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
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            float _Hondo, _Guerra;
            sampler2D _Quemado, _QuemadoN;
            struct v2f { float4 pos : SV_POSITION; float2 p : TEXCOORD0; float3 ojo : TEXCOORD1; float3 sol : TEXCOORD2; float3 n : TEXCOORD3; float4 sitio : TEXCOORD4; UNITY_FOG_COORDS(5) };
            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.p = v.texcoord.xy;
                o.ojo = v.vertex.xyz - mul(unity_WorldToObject, float4(_WorldSpaceCameraPos, 1)).xyz;
                o.sol = mul((float3x3)unity_WorldToObject, _WorldSpaceLightPos0.xyz);
                o.n = v.normal;
                o.sitio = float4(mul(unity_ObjectToWorld, float4(0, 0, 0, 1)).xz, v.vertex.xz);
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
                float r = length(p), luz = 1, dentro = r < 1 ? 1 : 0;
                float3 q = float3(p.x, _Hondo * min(0, r * r - 1), p.y);
                if (r < 1)
                {
                    // El propio borde da sombra dentro.
                    float2 salida = p - sol.xz / max(0.08, sol.y) * q.y;
                    luz = 1 - smoothstep(0.82, 1.08, length(salida));
                }
                // En metros: el grano es igual en un hoyo de mortero que en uno de bomba.
                float g = grano(m * 2.6 + base) * 0.6 + grano(m * 9 + base) * 0.4;
                n = normalize(n + float3(grano(m * 5 + base) - 0.5, 0, grano(m * 5 - base + 40) - 0.5) * 1.1);
                float3 tierra = lerp(float3(0.23, 0.165, 0.105), float3(0.42, 0.33, 0.22), g);
                if (_Guerra > 0)
                {
                    // En los v2, tierra quemada de foto: oscura dentro y mezclada con la removida hacia fuera.
                    float2 f = (m + base * 3) / 1.9;
                    float3 foto = tex2D(_Quemado, f).rgb, relieve = tex2D(_QuemadoN, f).rgb * 2 - 1;
                    tierra = lerp(foto * 1.5, tierra * (0.55 + foto * 1.7), saturate(r * 0.75 - 0.35 + (g - 0.5) * 0.9));
                    n = normalize(n + float3(relieve.x, 0, relieve.y) * 0.9);
                }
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
