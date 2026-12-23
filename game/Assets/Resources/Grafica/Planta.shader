// Hojas y hierba con recortes fotográficos: dos caras, viento y luz que atraviesa la hoja. Se dibujan por instancias.
Shader "Frente1936/Planta"
{
    Properties
    {
        _MainTex ("Hojas", 2D) = "white" {}
        _Ruido ("Ruido", 2D) = "gray" {}
        _Viento ("Viento", Float) = 0.07
        _Corte ("Corte", Float) = 0.42
        _Alcance ("Desde dónde encoge; 0, nunca", Float) = 0
        _Vario ("Cuánto cambia de una planta a otra", Float) = 1
        _Aren ("Tono sobrio de Arén", Float) = 0
        _Granate ("Ciruelos de la plaza: x, z, radio y cuánto", Vector) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        Cull Off
        AlphaToMask On
        CGPROGRAM
        #pragma surface surf Hoja vertex:mecer finalcolor:sale addshadow keepalpha noambient nolightmap exclude_path:deferred exclude_path:prepass nofog
        #pragma target 3.0
        #include "Luz.cginc"
        sampler2D _MainTex, _Ruido;
        float4 _MainTex_TexelSize;
        half _Viento, _Corte, _Alcance, _Vario, _Aren;
        float4 _Granate;
        struct Input
        {
            float2 uv_MainTex;
            float4 color : COLOR;
            float3 worldPos;
            float3 brote;
        };
        half4 LightingHoja(SurfaceOutput s, half3 lightDir, half3 viewDir, half atten)
        {
            half3 sol = aLineal(_LightColor0.rgb) * 2.1 * atten;
            half d = saturate(dot(s.Normal, lightDir) * 0.75 + 0.25);
            half tras = pow(saturate(dot(-viewDir, lightDir)), 4.0) * 0.8 + 0.12;
            return half4(s.Albedo * sol * d + s.Albedo * half3(1.1, 1.25, 0.5) * sol * tras * s.Gloss, s.Alpha);
        }
        void sale(Input i, SurfaceOutput o, inout fixed4 c)
        {
            // unity_FogParams.z y .w son -1/(fin-inicio) y fin/(fin-inicio) de la bruma lineal.
            float ancho = -1.0 / min(unity_FogParams.z, -0.00001), fin = unity_FogParams.w * ancho;
            #ifdef UNITY_PASS_FORWARDADD
            c.rgb = brumaHacia(aGamma(c.rgb), i.worldPos, _WorldSpaceCameraPos, half3(0, 0, 0), float3(0, -1, 0), fin - ancho, fin);
            #else
            c.rgb = brumaHacia(aGamma(c.rgb), i.worldPos, _WorldSpaceCameraPos, unity_FogColor.rgb, _WorldSpaceLightPos0.xyz, fin - ancho, fin);
            #endif
        }
        // El alfa del vértice dice cuánto se mueve: nada al pie, todo en la punta.
        void mecer(inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            float3 w = mul(unity_ObjectToWorld, v.vertex).xyz;
            float3 pie = mul(unity_ObjectToWorld, float4(0, 0, 0, 1)).xyz;
            o.brote = pie;
            if (_Alcance > 0) v.vertex.xyz *= saturate((_Alcance - distance(pie, _WorldSpaceCameraPos)) / (_Alcance * 0.3));
            float lento = sin(_Time.y * 1.1 + w.x * 0.21 + w.z * 0.17), vivo = sin(_Time.y * 3.7 + w.x * 1.9 + w.y * 1.3 + w.z * 2.3);
            float3 empuje = float3(0.8, 0.12, 0.5) * ((lento * 0.7 + vivo * 0.3) * _Viento * v.color.a);
            v.vertex.xyz += mul((float3x3)unity_WorldToObject, empuje);
        }
        // <superficie>
        void surf(Input i, inout SurfaceOutput o)
        {
            float4 t = tex2D(_MainTex, i.uv_MainTex);
            // De lejos, los niveles reducidos pierden cobertura: se compensa.
            float2 px = i.uv_MainTex * _MainTex_TexelSize.zw;
            float nivel = max(0.0, 0.5 * log2(max(dot(ddx(px), ddx(px)), dot(ddy(px), ddy(px)))));
            half a = t.a * (1.0 + nivel * 0.25);
            a = saturate((a - _Corte) / max(fwidth(a), 0.001) + 0.5);
            // La tarjeta que se ve de canto delata el truco: se desvanece. La hierba no, que se mira desde arriba.
            half3 plano = normalize(cross(ddx(i.worldPos), ddy(i.worldPos)));
            half canto = abs(dot(plano, normalize(i.worldPos - _WorldSpaceCameraPos)));
            a *= lerp(saturate(canto * 5.0 - 0.6), 1.0, step(0.001, _Alcance));
            clip(a - 0.3);
            // Cada planta con su verde: del oscuro al pajizo.
            half q = tex2Dlod(_Ruido, float4(i.brote.xz / 19.0, 0.0, 0.0)).r;
            // La hierba lleva el mismo agostado que el suelo donde nace.
            half agostado = saturate(tex2Dlod(_Ruido, float4(i.brote.xz / 67.0, 0.0, 0.0)).r * 1.5 + tex2Dlod(_Ruido, float4(i.brote.xz / 13.0, 0.0, 0.0)).g * 0.6 - 0.62);
            q = lerp(q, agostado * 0.75 + 0.1, step(0.001, _Alcance));
            half r = frac(sin(dot(i.brote.xz, float2(12.99, 78.23))) * 437.5);
            half3 tinte = lerp(half3(0.78, 0.9, 0.74), half3(1.42, 1.22, 0.82), saturate(q * 1.1 + r * 0.6 - 0.35));
            half3 color = aLineal(t.rgb) * aLineal(saturate(i.color.rgb)) * lerp(half3(1.0, 1.0, 1.0), tinte, _Vario) * 1.25;
            half gris = dot(color, half3(0.3, 0.59, 0.11));
            color = lerp(color, half3(gris, gris, gris) * half3(1.08, 1.0, 0.8), 0.16 * _Aren);
            // Los ciruelos de la plaza, de hoja granate.
            half granate = _Granate.w * step(distance(i.brote.xz, _Granate.xy), _Granate.z);
            color = lerp(color, dot(color, half3(0.3, 0.59, 0.11)) * half3(0.8, 0.27, 0.29), granate);
            o.Albedo = color;
            o.Gloss = 0.55 - 0.17 * _Aren;
            o.Emission = color * i.color.g * ambiente(half3(0.0, 0.55, 0.0), unity_AmbientSky.rgb, unity_AmbientEquator.rgb, unity_AmbientGround.rgb) * (1.35 + 0.35 * _Aren);
            o.Alpha = a;
        }
        // </superficie>
        ENDCG
    }
    FallBack "Diffuse"
}
