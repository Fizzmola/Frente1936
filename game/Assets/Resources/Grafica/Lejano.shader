// Árbol lejano: un solo rectángulo que mira a la cámara con el retrato del mismo árbol desde el lado que toca.
// Una capa donde la copa de hojas sueltas apilaba decenas.
Shader "Frente1936/Lejano"
{
    Properties
    {
        _MainTex ("Retratos", 2D) = "white" {}
        _Direccion ("Direcciones", 2D) = "bump" {}
        _Ruido ("Ruido", 2D) = "gray" {}
        _Vario ("Cuánto cambia de una planta a otra", Float) = 1
        _Aren ("Tono sobrio de Arén", Float) = 0
        _Granate ("Ciruelos", Vector) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        Cull Off
        AlphaToMask On
        CGPROGRAM
        #pragma surface surf Hoja vertex:pone finalcolor:sale addshadow keepalpha noambient nolightmap exclude_path:deferred exclude_path:prepass nofog
        #pragma target 3.0
        #include "Luz.cginc"
        sampler2D _MainTex, _Direccion, _Ruido;
        float4 _MainTex_TexelSize, _Celda, _Caja, _Granate;
        half _Viento, _Corte, _Alcance, _Vario, _Aren;
        #define FRENTE_TINTA
        #include "Hoja.cginc"
        struct Input
        {
            float4 lados;
            half4 tinta;
            half3 giro;
            half2 alto;
            float3 worldPos;
        };
        struct Salida
        {
            half3 Albedo, Normal, Emission, Real;
            half Gloss, Nube, Alpha;
        };
        half4 LightingHoja(Salida s, half3 lightDir, half3 viewDir, half atten)
        {
            // Una copa de hojas se da sombra a sí misma; el retrato es plano y hay que descontarla.
            half3 sol = aLineal(_LightColor0.rgb) * 2.1 * 0.6 * atten * s.Nube;
            half d = saturate(dot(s.Real, lightDir) * 0.75 + 0.25);
            half tras = pow(saturate(dot(-viewDir, lightDir)), 4.0) * 0.8 + 0.12;
            return half4(s.Albedo * sol * d + s.Albedo * half3(1.1, 1.25, 0.5) * sol * tras * s.Gloss, s.Alpha);
        }
        void sale(Input i, Salida o, inout fixed4 c)
        {
            float ancho = -1.0 / min(unity_FogParams.z, -0.00001), fin = unity_FogParams.w * ancho;
            #ifdef UNITY_PASS_FORWARDADD
            c.rgb = brumaHacia(aGamma(c.rgb), i.worldPos, _WorldSpaceCameraPos, half3(0, 0, 0), float3(0, -1, 0), fin - ancho, fin);
            #else
            c.rgb = brumaHacia(aGamma(c.rgb), i.worldPos, _WorldSpaceCameraPos, unity_FogColor.rgb, _WorldSpaceLightPos0.xyz, fin - ancho, fin);
            #endif
        }
        void pone(inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            float3 pie = mul(unity_ObjectToWorld, float4(0, 0, 0, 1)).xyz, hacia = _WorldSpaceCameraPos - pie;
            float3 d = mul((float3x3)unity_WorldToObject, hacia);
            float vuelta = atan2(d.x, d.z), s = sin(vuelta), c = cos(vuelta);
            float2 q = v.vertex.xy;
            // Desde lo alto se recuesta un poco, para no verlo de canto.
            float alza = saturate(hacia.y / max(1.0, length(hacia)) - 0.35) * 0.9;
            v.vertex.xyz = float3(-c, 0, s) * (q.x * _Caja.x) + float3(0, lerp(_Caja.y, _Caja.z, q.y), 0) - float3(s, 0, c) * (alza * q.y * (_Caja.z - _Caja.y));
            v.normal = float3(0, 1, 0);
            float k = vuelta / 6.2831853 * 8.0 + 8.0, k0 = floor(k), f = smoothstep(0.2, 0.8, k - k0);
            float2 celda = float2(q.x * 0.5 + 0.5, q.y);
            o.lados = float4((_Celda.x + fmod(k0, 8.0) + celda.x) * _Celda.z, (_Celda.y + celda.y) * _Celda.w, (_Celda.x + fmod(k0 + 1.0, 8.0) + celda.x) * _Celda.z, f);
            o.tinta = tintaDe(pie, 0.0);
            o.alto = half2(q.y, nube(pie));
            o.giro = half3(normalize(float2(unity_ObjectToWorld[0][0], unity_ObjectToWorld[2][0])), 0);
        }
        void surf(Input i, inout Salida o)
        {
            half4 t = lerp(tex2D(_MainTex, i.lados.xy), tex2D(_MainTex, i.lados.zy), i.lados.w);
            float2 px = i.lados.xy * _MainTex_TexelSize.zw;
            half nivel = max(0.0, 0.5 * log2(max(dot(ddx(px), ddx(px)), dot(ddy(px), ddy(px)))));
            half a = t.a * (1.0 + nivel * 0.12);
            // Ramas que asoman y huecos entre ellas: rompe el contorno liso y el verde único.
            float2 rama = float2(i.lados.x / _Celda.z, i.alto.x * 1.6);
            half grueso = tex2D(_Ruido, rama * 0.9 + i.tinta.r).r, menudo = tex2D(_Ruido, rama * 2.7 + i.tinta.g).g;
            a -= saturate(menudo * 1.5 - 0.6) * 0.42 * saturate(i.alto.x * 4.0 - 1.0);
            a = saturate((a - 0.45) / max(fwidth(a), 0.001) + 0.5);
            clip(a - 0.3);
            half4 m = tex2D(_Direccion, i.lados.w < 0.5 ? i.lados.xy : i.lados.zy);
            half3 n = m.rgb / max(m.a, 0.02) * 2.0 - 1.0;
            o.Real = normalize(half3(n.x * i.giro.x - n.z * i.giro.y, n.y, n.x * i.giro.y + n.z * i.giro.x));
            // El borde llega mezclado con el vacío: se deshace la mezcla.
            half3 color = aLineal(t.rgb / max(t.a, 0.02)) * i.tinta.rgb;
            half gris = dot(color, half3(0.3, 0.59, 0.11));
            color = lerp(color, half3(gris, gris, gris) * half3(1.08, 1.0, 0.8), 0.16 * _Aren);
            color = lerp(color, dot(color, half3(0.3, 0.59, 0.11)) * half3(0.8, 0.27, 0.29), i.tinta.a);
            // Copa clara arriba y en sombra por abajo: de lejos, el volumen lo da eso.
            color *= lerp(0.62, 1.12, smoothstep(0.1, 0.9, i.alto.x)) * lerp(0.55, 1.45, smoothstep(0.25, 0.75, grueso * 0.55 + menudo * 0.45));
            o.Albedo = color;
            o.Gloss = 0.55 - 0.17 * _Aren;
            o.Emission = color * 0.7 * ambiente(half3(0.0, 0.55, 0.0), unity_AmbientSky.rgb, unity_AmbientEquator.rgb, unity_AmbientGround.rgb) * (1.35 + 0.35 * _Aren);
            o.Nube = i.alto.y;
            o.Alpha = a;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
