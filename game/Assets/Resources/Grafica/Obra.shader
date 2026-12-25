// Casas, suelos y enseres de los mapas que no son Arén. La malla no trae dibujo propio: cada cara toma la foto en metros, por el lado
// hacia el que mira, y conserva el color que ya tenía. Con SUELO, el color de cada punto decide si ahí hay pasto o tierra.
Shader "Frente1936/Obra"
{
    Properties
    {
        _MainTex ("Color", 2D) = "white" {}
        _Color ("Tinte", Color) = (1,1,1,1)
        _Foto ("Foto", 2D) = "gray" {}
        _FotoN ("Relieve", 2D) = "bump" {}
        _FotoM ("Oclusión, aspereza y altura", 2D) = "gray" {}
        _Pasto ("Pasto", 2D) = "gray" {}
        _PastoN ("Relieve del pasto", 2D) = "bump" {}
        _Ruido ("Ruido", 2D) = "gray" {}
        _Metros ("Metros por repetición", Float) = 3
        _Fuerza ("Cuánto manda la foto", Float) = 1
        _Relieve ("Fuerza del relieve", Float) = 1
        _Propia ("Conserva su propio dibujo", Float) = 0
        _Faldon ("Teja: corre por la caída", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200
        CGPROGRAM
        #pragma surface surf Obra vertex:vert finalcolor:sale noambient nolightmap exclude_path:deferred exclude_path:prepass nofog
        #pragma target 3.0
        #pragma multi_compile_local _ SUELO
        #pragma multi_compile _ HOYOS
        #include "Luz.cginc"
        #include "Hoyos.cginc"
        sampler2D _MainTex, _Foto, _FotoN, _FotoM, _Pasto, _PastoN, _Ruido;
        fixed4 _Color;
        half _Metros, _Fuerza, _Relieve, _Propia, _Faldon;
        struct Input
        {
            float2 uv_MainTex;
            float3 worldPos;
            float3 worldNormal;
            half4 tonoFoto; // tono medio de la foto y sombra de nube
            half3 tonoSuyo;
            #ifdef SUELO
            half3 tonoPasto;
            #endif
        };
        struct Salida
        {
            half3 Albedo, Normal, Emission, Real;
            half Aspereza, Nube, Alpha;
        };
        void vert(inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            // Los tonos medios son iguales en todo el material: basta leerlos en los vértices.
            o.tonoFoto = half4(1.0 / max(aLineal(tex2Dlod(_Foto, float4(0.5, 0.5, 0, 10)).rgb), 0.02), nube(mul(unity_ObjectToWorld, v.vertex).xyz));
            o.tonoSuyo = tex2Dlod(_MainTex, float4(0.5, 0.5, 0, 10)).rgb;
            #ifdef SUELO
            o.tonoPasto = 1.0 / max(aLineal(tex2Dlod(_Pasto, float4(0.5, 0.5, 0, 10)).rgb), 0.02);
            #endif
        }
        half4 LightingObra(Salida s, half3 l, half3 v, half atten)
        {
            return half4(brdfTope(s.Albedo, s.Real, l, v, s.Aspereza, aLineal(_LightColor0.rgb) * 2.1 * atten * s.Nube, 0.5), 1);
        }
        void sale(Input i, Salida o, inout fixed4 c)
        {
            float ancho = -1.0 / min(unity_FogParams.z, -0.00001), fin = unity_FogParams.w * ancho;
            if (unity_FogParams.z > -0.00001) { ancho = 1; fin = 1000000; }
            #ifdef UNITY_PASS_FORWARDADD
            c.rgb = brumaHacia(aGamma(c.rgb), i.worldPos, _WorldSpaceCameraPos, half3(0, 0, 0), float3(0, -1, 0), fin - ancho, fin);
            #else
            c.rgb = brumaHacia(aGamma(c.rgb), i.worldPos, _WorldSpaceCameraPos, unity_FogColor.rgb, _WorldSpaceLightPos0.xyz, fin - ancho, fin);
            #endif
        }
        // La foto dividida por su propio tono medio: solo aporta el dibujo, el color lo pone el mapa.
        half3 dibujo(sampler2D foto, half3 inverso, float2 uv, float2 dx, float2 dy)
        {
            return min(aLineal(tex2Dgrad(foto, uv, dx, dy).rgb) * inverso, 2.6);
        }
        void surf(Input i, inout Salida o)
        {
            #ifdef HOYOS
            abreHoyo(i.worldPos, i.worldNormal.y);
            #endif
            float3 w = i.worldPos, n = normalize(i.worldNormal), wx = ddx(w), wy = ddy(w), a = abs(n);
            float lejos = distance(w, _WorldSpaceCameraPos);
            half grande = tex2D(_Ruido, (w.xz + w.y * 0.7) / 21.0).r, medio = tex2D(_Ruido, (w.xz + w.yy) / 5.3).g;
            half aspereza = 0.93;
            #ifdef SUELO
            float2 mx = ddx(i.uv_MainTex), my = ddy(i.uv_MainTex);
            half3 tono = i.tonoSuyo;
            [branch] if (_Propia > 0.5) tono = tex2Dgrad(_MainTex, i.uv_MainTex, mx, my).rgb;
            tono *= _Color.rgb;
            half verde = smoothstep(0.84, 1.0, tono.g / max(tono.r, 0.02) + (medio - 0.5) * 0.22 + (grande - 0.5) * 0.2);
            half cerca = saturate(1.3 - lejos / 90.0);
            float2 p = w.xz;
            float2 giro = (p.yx + p * float2(0.45, -0.45)) / 27.0, gx = (wx.zx + wx.xz * float2(0.45, -0.45)) / 27.0, gy = (wy.zx + wy.xz * float2(0.45, -0.45)) / 27.0;
            // Solo se leen las fotos que se van a ver: casi todo el suelo es o tierra o pasto, y el relieve fino acaba a los 90 m.
            float2 tx = wx.xz / 2.9, ty = wy.xz / 2.9, qx = wx.xz / 2.6, qy = wy.xz / 2.6;
            half3 tierra = 1, pasto = 1;
            half2 r = 0;
            [branch] if (verde < 0.99)
            {
                tierra = dibujo(_Foto, i.tonoFoto.rgb, giro, gx, gy);
                [branch] if (cerca > 0.01)
                {
                    half3 mapa = tex2Dgrad(_FotoM, p / 2.9, tx, ty).rgb;
                    tierra = lerp(tierra, dibujo(_Foto, i.tonoFoto.rgb, p / 2.9, tx, ty), 0.3 + 0.6 * cerca) * lerp(1.0, saturate(0.42 + mapa.b * 0.9) * mapa.r * 1.15, 0.8 * cerca);
                    r += (tex2Dgrad(_FotoN, p / 2.9, tx, ty).rg * 2 - 1) * cerca * (1 - verde);
                }
            }
            [branch] if (verde > 0.01)
            {
                pasto = dibujo(_Pasto, i.tonoPasto, giro, gx, gy);
                [branch] if (cerca > 0.01)
                {
                    pasto = lerp(pasto, dibujo(_Pasto, i.tonoPasto, p / 2.6, qx, qy), 0.3 + 0.6 * cerca);
                    r += (tex2Dgrad(_PastoN, p / 2.6, qx, qy).rg * 2 - 1) * cerca * verde;
                }
                pasto *= half3(0.86, 0.95, 0.72);
            }
            [branch] if (cerca < 0.99) r += (tex2Dgrad(_FotoN, p.yx / 23.0, wx.zx / 23.0, wy.zx / 23.0).rg * 2 - 1) * (1 - cerca) * 0.7;
            half3 color = aLineal(tono) * lerp(tierra, pasto, verde) * (0.68 + grande * 0.38 + medio * 0.3);
            n = normalize(n + float3(r.x, 0, r.y) * _Relieve);
            #else
            // Sin transición entre caras: se elige un lado y se arrastran sus derivadas, así no asoma ninguna costura.
            float3 T = float3(1, 0, 0), B = float3(0, 0, 1);
            if (a.y < max(a.x, a.z)) { B = float3(0, 1, 0); if (a.x > a.z) T = float3(0, 0, 1); }
            else if (_Faldon > 0.5 && a.y < 0.995)
            {
                float2 d = normalize(n.xz);
                T = float3(-d.y, 0, d.x);
                B = -normalize(cross(n, T) * (dot(cross(n, T), float3(d.x, 0, d.y)) > 0 ? 1 : -1));
            }
            float m = 1.0 / _Metros;
            float2 uv = float2(dot(w, T), dot(w, B)) * m, dx = float2(dot(wx, T), dot(wx, B)) * m, dy = float2(dot(wy, T), dot(wy, B)) * m;
            half3 mapa = tex2Dgrad(_FotoM, uv, dx, dy).rgb;
            float2 mx = ddx(i.uv_MainTex), my = ddy(i.uv_MainTex);
            half3 tono = i.tonoSuyo;
            [branch] if (_Propia > 0.5) tono = tex2Dgrad(_MainTex, i.uv_MainTex, mx, my).rgb;
            tono *= _Color.rgb;
            half pared = saturate(1.6 - a.y * 2.2);
            half chorro = 0.5;
            float2 baja = float2((w.x + w.z) / 3.1, w.y / 38.0), bx = ddx(baja), by = ddy(baja);
            [branch] if (pared > 0.01) chorro = tex2Dgrad(_Ruido, baja, bx, by).g;
            half3 color = aLineal(tono) * lerp(1.0, dibujo(_Foto, i.tonoFoto.rgb, uv, dx, dy) * lerp(1.0, mapa.r, 0.7), _Fuerza);
            color *= lerp(1.0, 0.66 + grande * 0.42 + medio * 0.26, 0.4 + 0.5 * _Fuerza) * lerp(1.0, 0.78 + chorro * 0.44, pared * (0.4 + 0.5 * _Fuerza));
            half2 r = 0;
            [branch] if (lejos < 70.0) r = (tex2Dgrad(_FotoN, uv, dx, dy).rg * 2 - 1) * _Relieve * saturate(3.5 - lejos / 20.0);
            half palmo = saturate(1.0 - lejos / 11.0);
            [branch] if (palmo > 0.01) r += (tex2Dgrad(_FotoN, uv * 4.7 + 0.31, dx * 4.7, dy * 4.7).rg * 2 - 1) * 0.5 * palmo * _Relieve;
            n = normalize(n + T * r.x + B * r.y);
            aspereza = clamp(mapa.g, 0.62, 0.95);
            #endif
            o.Real = n;
            o.Albedo = min(color, 0.9);
            o.Aspereza = aspereza;
            o.Nube = i.tonoFoto.a;
            o.Emission = o.Albedo * ambiente(n, unity_AmbientSky.rgb, unity_AmbientEquator.rgb, unity_AmbientGround.rgb);
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
