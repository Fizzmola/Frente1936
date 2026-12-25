// Acabado de cámara: sombra de contacto, resplandor, contraste y color.
Shader "Frente1936/Camara"
{
    Properties { _MainTex ("Imagen", 2D) = "white" {} }
    CGINCLUDE
    #include "UnityCG.cginc"
    sampler2D _MainTex, _Resplandor, _Contacto, _Exposicion;
    sampler2D_float _CameraDepthTexture;
    float4 _MainTex_TexelSize, _Lente, _CameraDepthTexture_TexelSize;
    float _ConContacto, _Cine, _V2, _ExposicionTope, _LluviaVista;
    // Una capa de rayas de lluvia: columnas estrechas, cada una con su paso y su altura.
    half rayas(float2 uv, float ancho, float corre, float semilla)
    {
        uv.x = uv.x * ancho + uv.y * ancho * 0.045;
        float col = floor(uv.x), azar = frac(sin(col * 12.9898 + semilla) * 43758.5453);
        float y = frac(uv.y * (0.7 + azar * 0.5) + _Time.y * corre * (0.85 + 0.3 * azar) + azar * 17.0);
        half en = 1 - abs(frac(uv.x) - 0.5) * 2;
        return smoothstep(0.55, 1, en) * smoothstep(0.90, 0.96, y) * smoothstep(1, 0.97, y) * step(0.45, azar);
    }
    float4 _Sol, _SolColor;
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
    half3 lineal(half3 c) { return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878); }
    half3 gamma(half3 c) { return max(1.055 * pow(max(c, 0), 0.416666667) - 0.055, 0); }
    // Revelado de película (curva RRT+ODT de ACES ajustada por Stephen Hill, dominio público): las luces se funden, no se cortan.
    half3 pelicula(half3 c)
    {
        c = mul(float3x3(0.59719, 0.35458, 0.04823, 0.07600, 0.90834, 0.01566, 0.02840, 0.13383, 0.83777), c);
        c = (c * (c + 0.0245786) - 0.000090537) / (c * (0.983729 * c + 0.4329510) + 0.238081);
        return saturate(mul(float3x3(1.60475, -0.53108, -0.07367, -0.10208, 1.10813, -0.00605, -0.00327, -0.07276, 1.07602), c));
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
                float spin = frac(52.9829189 * frac(dot(i.pos.xy, float2(0.06711056, 0.00583715)))) * 6.2832, sum = 0;
                // Dos alcances a la vez: el rincón de un palmo y el hueco de una calle o un soportal.
                for (int k = 0; k < 9; k++)
                {
                    float radius = k % 2 == 0 ? 0.6 : 2.4;
                    float2 size = min(radius / (_Lente.xy * p.z) * 0.5, 0.07);
                    float a = spin + k * 2.39996, t = (k + 0.5) / 9;
                    float3 q = punto(c + float2(cos(a), sin(a)) * size * t) - p;
                    float dist = length(q);
                    sum += saturate(dot(n, q / max(dist, 0.001)) - 0.12) * saturate(1 - dist / (radius * 1.6));
                }
                return float4(saturate(1 - sum / 9 * 2.6), p.z, 0, 1);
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
                c = lineal(c) + lineal(tex2D(_Resplandor, i.uv2).rgb) * 0.22;
                c = gamma(pelicula(c * 1.75 * tex2Dlod(_Exposicion, float4(0.5, 0.5, 0, 0)).r));
                // Etalonaje: sombras hacia el azul, luces apenas cálidas.
                half g = dot(c, half3(0.3, 0.59, 0.11));
                c = lerp(half3(g, g, g), c, 1.08 + 0.09 * _Cine);
                // Contraste suave en los medios: da volumen sin cerrar las sombras.
                c = lerp(c, c * c * (3.0 - 2.0 * c), 0.16 * _Cine);
                c *= lerp(half3(0.95, 1.0, 1.07), half3(1.015, 1.0, 0.975), smoothstep(0.05, 0.6, g));
                half2 q = i.uv - 0.5;                c *= 1 - dot(q, q) * (0.32 + 0.06 * _Cine);
                if (_LluviaVista > 0.0)
                {
                    float2 r = i.uv * float2(_ScreenParams.x / _ScreenParams.y, 1);
                    half agua = rayas(r, 95, 1.9, 1.7) * 0.8 + rayas(r * 1.0 + 0.31, 170, 1.5, 8.3) * 0.5 + rayas(r + 0.73, 260, 1.2, 4.1) * 0.35;
                    c = lerp(c, half3(0.74, 0.79, 0.85), agua * 0.26 * _LluviaVista);
                }
                if (_V2 > 0.0)
                {
                    // Reparto de película: sombras densas y frías, medios con cuerpo y luces que no se queman; el verde, menos vivo.
                    half l = dot(c, half3(0.3, 0.59, 0.11));
                    half verde = saturate((c.g - max(c.r, c.b)) * 4.0);
                    half3 d = lerp(c, half3(l, l, l), 0.17 + 0.20 * verde);
                    d = lerp(d, d * d * (3.0 - 2.0 * d), 0.14);
                    d += (half3(0.94, 1.0, 1.10) - 1.0) * (1.0 - smoothstep(0.0, 0.35, l)) * 0.22;
                    d *= lerp(half3(1, 1, 1), half3(1.025, 1.0, 0.955), smoothstep(0.35, 0.9, l));
                    c = lerp(c, d, _V2);
                    half grano = frac(sin(dot(i.pos.xy + frac(_Time.y * 7.0) * 61.0, half2(12.9898, 78.233))) * 43758.5) - 0.5;
                    c += grano * 0.022 * (1.0 - l) * _V2;
                }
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
        Pass // 6: cuánta luz hay, para que el ojo se acostumbre
        {
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            float _Rapidez;
            float4 frag(v2f i) : SV_Target
            {
                float suma = 0, peso = 0;
                for (int y = 0; y < 12; y++)
                    for (int x = 0; x < 16; x++)
                    {
                        float2 uv = (float2(x, y) + 0.5) / float2(16, 12), q = uv - 0.5;
                        half3 c = min(tex2Dlod(_MainTex, float4(uv, 0, 0)).rgb, 1.5);
                        float k = 1 - dot(q, q);
                        suma += log2(dot(lineal(c), half3(0.21, 0.72, 0.07)) + 0.004) * k;
                        peso += k;
                    }
                float media = exp2(suma / peso);
                return float4(clamp(pow(0.2 / media, 0.55), min(0.78, _ExposicionTope), max(_ExposicionTope, 0.8)), 0, 0, _Rapidez);
            }
            ENDCG
        }
        Pass // 7: suma una imagen sobre otra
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