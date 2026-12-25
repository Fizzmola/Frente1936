// Pasa la imagen interna al tamaño de la pantalla siguiendo la dirección de los bordes: a lo largo suaviza, a través afila.
Shader "Frente1936/Reescala"
{
    Properties { _MainTex ("Imagen", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            half _SinRealce;
            float4 _MainTex_TexelSize;
            half3 lee(float2 c) { return tex2Dlod(_MainTex, float4(c * _MainTex_TexelSize.xy, 0, 0)).rgb; }
            half claro(half3 c) { return dot(c, half3(0.3, 0.59, 0.11)); }
            // Cúbica de Catmull-Rom según la distancia.
            half pesa(half r2)
            {
                half r = sqrt(r2);
                return r < 1 ? (1.5 * r - 2.5) * r2 + 1 : r < 2 ? ((-0.5 * r + 2.5) * r - 4) * r + 2 : 0;
            }
            half4 frag(v2f_img i) : SV_Target
            {
                float2 p = i.uv * _MainTex_TexelSize.zw - 0.5, base = floor(p), f = p - base;
                base += 0.5;
                half3 c[16];
                half l[16];
                int k;
                [unroll] for (k = 0; k < 16; k++)
                {
                    c[k] = lee(base + float2(k % 4 - 1, k / 4 - 1));
                    l[k] = claro(c[k]);
                }
                // Hacia dónde cambia la luz en los cuatro puntos que rodean a este.
                half xx = 0, yy = 0, xy = 0;
                [unroll] for (k = 0; k < 4; k++)
                {
                    int m = 5 + k % 2 + (k / 2) * 4;
                    half w = (k % 2 ? f.x : 1 - f.x) * (k / 2 ? f.y : 1 - f.y);
                    half gx = l[m + 1] - l[m - 1], gy = l[m + 4] - l[m - 4];
                    xx += w * gx * gx;
                    yy += w * gy * gy;
                    xy += w * gx * gy;
                }
                half resto = sqrt((xx - yy) * (xx - yy) + 4 * xy * xy), suma = xx + yy;
                half claridad = saturate(resto / max(suma, 1e-5)) * saturate(suma * 60);
                half2 a = xx > yy ? half2(xx - yy + resto, 2 * xy) : half2(2 * xy, yy - xx + resto);
                half largo = length(a);
                a = largo > 1e-6 ? a / largo : half2(1, 0);
                half alo = 1 - 0.42 * claridad, tra = 1 + 0.12 * claridad;
                half3 total = 0;
                half peso = 0;
                [unroll] for (k = 0; k < 16; k++)
                {
                    half2 d = half2(k % 4 - 1, k / 4 - 1) - f;
                    half e = dot(d, a) * tra, s = (d.x * -a.y + d.y * a.x) * alo;
                    half w = pesa(e * e + s * s);
                    total += c[k] * w;
                    peso += w;
                }
                // Realza el detalle que se pierde al ampliar: más donde hay poco contraste, menos en los bordes fuertes.
                half3 medio = (c[1] + c[2] + c[4] + c[7] + c[8] + c[11] + c[13] + c[14]) * 0.125;
                half3 limpio = total / max(peso, 0.1);
                half salto = abs(claro(limpio) - claro(medio));
                total = (limpio + (limpio - medio) * 0.55 * (1 - _SinRealce) / (1 + salto * 9)) * max(peso, 0.1);
                // Sin halos: apenas se sale de lo que hay en los cuatro de alrededor.
                half3 poco = min(min(c[5], c[6]), min(c[9], c[10])), mucho = max(max(c[5], c[6]), max(c[9], c[10]));
                half3 aire = (mucho - poco) * 0.22 + 0.006;
                return half4(clamp(total / max(peso, 0.1), max(poco - aire, 0), mucho + aire), 1);
            }
            ENDCG
        }
    }
}