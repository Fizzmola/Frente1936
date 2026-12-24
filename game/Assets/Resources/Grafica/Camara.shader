// Acabado de cámara: sombra de contacto, resplandor, contraste y color.
Shader "Frente1936/Camara"
{
    Properties { _MainTex ("Imagen", 2D) = "white" {} }
    CGINCLUDE
    #include "UnityCG.cginc"
    sampler2D _MainTex, _Resplandor, _Contacto;
    sampler2D_float _CameraDepthTexture;
    float4 _MainTex_TexelSize, _Lente, _CameraDepthTexture_TexelSize;
    float _ConContacto, _Cine;
    float4 _Sol, _SolColor, _Niebla, _Arriba, _NieblaColor, _HaciaSol;
    struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float2 uv2 : TEXCOORD1; };
    v2f vert(appdata_img v)
    {
        v2f o;
        o.pos = UnityObjectToClipPos(v.vertex);
        o.uv = o.uv2 = v.texcoord;
        #if UNITY_UV_STARTS_AT_TOP
        if (_MainTex_TexelSize.y < 0) o.uv2.y = 1 - o.uv2.y;
        #endif
        return o;
    }
    // A media resolución la muestra cae justo entre dos texeles y el redondeo elegía uno u otro según la fila:
    // la normal salía mal y se veían bandas oscuras en el suelo. Se lee siempre en el centro del texel.
    float2 centro(float2 uv) { return (floor(uv * _CameraDepthTexture_TexelSize.zw) + 0.5) * _CameraDepthTexture_TexelSize.xy; }
    float3 punto(float2 uv)
    {
        uv = centro(uv);
        float z = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture, float4(uv, 0, 0)));
        return float3((uv * 2 - 1) * _Lente.xy * z, z);
    }
    ENDCG
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass // 0: sombra de contacto a partir de la profundidad
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            float4 frag(v2f i) : SV_Target
            {
                float2 c = centro(i.uv2);
                float3 p = punto(c);
                if (p.z > 160) return float4(1, p.z, 0, 1);
                float2 e = _CameraDepthTexture_TexelSize.xy;
                // Vecino más cercano en profundidad por cada eje: no inventa normales en los bordes.
                float3 r = punto(c + float2(e.x, 0)) - p, l = p - punto(c - float2(e.x, 0));
                float3 u = punto(c + float2(0, e.y)) - p, d = p - punto(c - float2(0, e.y));
                float3 n = normalize(cross(abs(u.z) < abs(d.z) ? u : d, abs(r.z) < abs(l.z) ? r : l));
                if (dot(n, p) > 0) n = -n;
                float radius = 0.75, spin = frac(52.9829189 * frac(dot(i.pos.xy, float2(0.06711056, 0.00583715)))) * 6.2832, sum = 0;
                float2 size = min(radius / (_Lente.xy * p.z) * 0.5, 0.12);
                for (int k = 0; k < 9; k++)
                {
                    float a = spin + k * 2.39996, t = (k + 0.5) / 9;
                    float3 q = punto(c + float2(cos(a), sin(a)) * size * t) - p;
                    float dist = length(q);
                    sum += saturate(dot(n, q / max(dist, 0.001)) - 0.12) * saturate(1 - dist / (radius * 1.6));
                }
                return float4(saturate(1 - sum / 9 * 2.4), p.z, 0, 1);
            }
            ENDCG
        }
        Pass // 1: suaviza la sombra sin cruzar bordes
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            float4 frag(v2f i) : SV_Target
            {
                float2 c = tex2D(_MainTex, i.uv).rg;
                float sum = 0, weight = 0;
                for (int y = -2; y <= 2; y++)
                    for (int x = -2; x <= 2; x++)
                    {
                        float2 s = tex2Dlod(_MainTex, float4(i.uv + float2(x, y) * abs(_MainTex_TexelSize.xy), 0, 0)).rg;
                        float w = saturate(1 - abs(s.g - c.g) / (0.06 * c.g + 0.05));
                        sum += s.r * w;
                        weight += w;
                    }
                return float4(sum / max(weight, 0.001), c.g, 0, 1);
            }
            ENDCG
        }
        Pass // 2: solo lo muy claro
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half4 frag(v2f i) : SV_Target
            {
                half2 e = abs(_MainTex_TexelSize.xy);
                half3 c = (tex2D(_MainTex, i.uv + e).rgb + tex2D(_MainTex, i.uv - e).rgb + tex2D(_MainTex, i.uv + half2(e.x, -e.y)).rgb + tex2D(_MainTex, i.uv + half2(-e.x, e.y)).rgb) / 4;
                half b = max(c.r, max(c.g, c.b));
                return half4(min(c * saturate((b - 0.82) * 2.2), 3), 1);
            }
            ENDCG
        }
        Pass // 3: desenfoque para bajar y subir de tamaño
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half4 frag(v2f i) : SV_Target
            {
                half2 e = abs(_MainTex_TexelSize.xy);
                half3 c = tex2D(_MainTex, i.uv).rgb * 4;
                c += (tex2D(_MainTex, i.uv + half2(e.x, 0) * 1.5).rgb + tex2D(_MainTex, i.uv - half2(e.x, 0) * 1.5).rgb + tex2D(_MainTex, i.uv + half2(0, e.y) * 1.5).rgb + tex2D(_MainTex, i.uv - half2(0, e.y) * 1.5).rgb) * 2;
                c += tex2D(_MainTex, i.uv + e * 1.5).rgb + tex2D(_MainTex, i.uv - e * 1.5).rgb + tex2D(_MainTex, i.uv + half2(e.x, -e.y) * 1.5).rgb + tex2D(_MainTex, i.uv + half2(-e.x, e.y) * 1.5).rgb;
                return half4(c / 16, 1);
            }
            ENDCG
        }
        Pass // 4: mezcla final
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            half4 frag(v2f i) : SV_Target
            {
                half3 c = tex2D(_MainTex, i.uv).rgb;
                if (_Cine > 0.0)
                {
                    // Nitidez: lo que cada punto se separa de sus cuatro vecinos, con tope para no dejar halos.
                    float2 e = float2(abs(ddx(i.uv.x)), abs(ddy(i.uv.y)));
                    half3 cerca = (tex2D(_MainTex, i.uv + float2(e.x, 0.0)).rgb + tex2D(_MainTex, i.uv - float2(e.x, 0.0)).rgb + tex2D(_MainTex, i.uv + float2(0.0, e.y)).rgb + tex2D(_MainTex, i.uv - float2(0.0, e.y)).rgb) * 0.25;
                    c = max(c + clamp((c - cerca) * 0.5, half3(-0.07, -0.07, -0.07), half3(0.07, 0.07, 0.07)) * _Cine, half3(0.0, 0.0, 0.0));
                }
                if (_ConContacto > 0.5)
                {
                    half2 ao = tex2D(_Contacto, i.uv2).rg;
                    // Lo sombreado por contacto tira a cálido, no a gris; con la bruma se pierde.
                    c *= lerp(half3(1, 1, 1), lerp(half3(0.2, 0.17, 0.16), half3(1, 1, 1), ao.r), 0.85);
                }
                if (_Niebla.x > 0)
                {
                    // Densidad que cae con la altura, sumada a lo largo de la mirada (integral exacta, sin pasos).
                    float3 p = punto(i.uv2);
                    float lejos = length(p);
                    float3 v = p / max(lejos, 0.001);
                    lejos = min(lejos, 420);
                    float k = dot(v, _Arriba.xyz) * _Niebla.y * lejos;
                    // Hacia abajo no se espesa sin fin: mirando el valle desde lo alto tiene que verse el pueblo.
                    k = clamp(abs(k) < 0.001 ? 0.001 : k, -0.9, 40);
                    float suma = _Niebla.x * exp(-max(_Niebla.z, 0) * _Niebla.y) * lejos * (1 - exp(-k)) / k;
                    float sol = pow(saturate(dot(v, _HaciaSol.xyz)), 6);
                    c = lerp(c, _NieblaColor.rgb + half3(0.32, 0.22, 0.1) * sol, min(1 - exp(-suma), 0.6));
                }
                c += tex2D(_Resplandor, i.uv2).rgb * 0.35;
                // Curva: levanta medios, comprime altas luces y mantiene negros limpios.
                c = max(c - 0.01, half3(0, 0, 0)) * 1.06;
                c = min(c, half3(0.6, 0.6, 0.6)) + 0.4 * (1 - exp(-max(c - 0.6, half3(0, 0, 0)) / 0.4));
                c = lerp(c, c * c * (3 - 2 * c), 0.14);
                half l = dot(c, half3(0.3, 0.59, 0.11));
                c = lerp(half3(l, l, l), c, 0.96);
                c *= lerp(half3(0.97, 1, 1.06), half3(1.015, 1.005, 0.985), saturate(l * 1.6));
                // Etalonaje de Arén.
                half3 cine = lerp(c, c * c * (3 - 2 * c), 0.22);
                half g = dot(cine, half3(0.3, 0.59, 0.11));
                cine = lerp(half3(g, g, g), cine, 1.02);
                cine *= lerp(half3(0.95, 1.0, 1.06), half3(1.02, 1.0, 0.965), smoothstep(0.08, 0.62, g));
                c = lerp(c, cine + half3(0.004, 0.005, 0.007), _Cine);
                half2 q = i.uv - 0.5;                c *= 1 - dot(q, q) * (0.32 + 0.06 * _Cine);
                // Grano mínimo: evita bandas en el cielo.
                c += (frac(sin(dot(i.pos.xy, half2(12.9898, 78.233))) * 43758.5) - 0.5) / 255;
                return half4(c, 1);
            }
            ENDCG
        }
        Pass // 5: rayos de sol: lo que hay de cielo despejado entre cada punto y el sol
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            half4 frag(v2f i) : SV_Target
            {
                float2 a = i.uv2, paso = (_Sol.xy - a) / 26 * 0.85;
                a += paso * frac(52.9829189 * frac(dot(i.pos.xy, float2(0.06711056, 0.00583715))));
                half suma = 0, peso = 1;
                for (int k = 0; k < 26; k++)
                {
                    float2 q = (a - _Sol.xy) * float2(_Sol.w, 1);
                    float cielo = Linear01Depth(SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture, float4(a, 0, 0))) > 0.98;
                    cielo *= step(0, a.y) * step(a.y, 1) * step(0, a.x) * step(a.x, 1);
                    suma += cielo * peso * saturate(1 - dot(q, q) * 2.2);
                    peso *= 0.96;
                    a += paso;
                }
                return half4(_SolColor.rgb * (suma / 26 * _Sol.z), 1);
            }
            ENDCG
        }
        Pass // 6: suma una imagen sobre otra
        {
            Blend One One
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half4 frag(v2f i) : SV_Target { return half4(tex2D(_MainTex, i.uv).rgb, 0); }
            ENDCG
        }
    }
}