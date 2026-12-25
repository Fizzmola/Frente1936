// Vehículos, avión y tanque: pintura con brillo del cielo, desconchones que dejan ver el acero, churretes, polvo arriba y barro
// abajo. No necesita dibujo en la malla: el ruido se proyecta por los tres costados desde el propio objeto.
Shader "Frente1936/Chapa"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _Ruido ("Ruido", 2D) = "gray" {}
        _Chapa ("Relieve de la chapa", 2D) = "gray" {}
        _Marcas ("Rayas, churretes y motas", 2D) = "black" {}
        _Bollos ("Fuerza del relieve", Float) = 0
        _Glossiness ("Brillo", Float) = 0.4
        _Metallic ("Metal", Float) = 0
        _Desgaste ("Desconchones", Float) = 0
        _Polvo ("Polvo", Float) = 1
        _Barro ("Barro por debajo de esa altura", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200
        CGPROGRAM
        #pragma surface surf Chapa vertex:vert finalcolor:sale noambient nolightmap exclude_path:deferred exclude_path:prepass nofog
        #pragma target 3.0
        #include "Luz.cginc"
        sampler2D _Ruido, _Chapa, _Marcas;
        fixed4 _Color;
        half _Bollos, _Glossiness, _Metallic, _Desgaste, _Polvo, _Barro;
        struct Input
        {
            float3 suyo;
            float3 mira;
            half sombraNube;
            half2 roce;
            float3 worldPos;
            float3 worldNormal;
        };
        struct Salida
        {
            half3 Albedo, Normal, Emission, Real, Reflejo;
            half Aspereza, Nube, Alpha;
        };
        void vert(inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            o.suyo = v.vertex.xyz;
            o.mira = v.normal;
            // Rojo, canto que roza; verde, rincón. Sin color en la malla los dos valen uno: se quedan en nada.
            o.roce = v.color.r > 0.99 && v.color.g > 0.99 && v.color.b > 0.99 ? 0 : v.color.rg;
            o.sombraNube = nube(mul(unity_ObjectToWorld, v.vertex).xyz);
        }
        half4 LightingChapa(Salida s, half3 l, half3 v, half atten)
        {
            half3 n = s.Real, h = normalize(l + v);
            half nl = saturate(dot(n, l)), nh = saturate(dot(n, h)), lh = saturate(dot(l, h));
            half a = max(0.02, s.Aspereza * s.Aspereza), d = nh * nh * (a * a - 1) + 1;
            half brillo = a * a / (4 * max(0.0001, d * d) * max(0.1, lh * lh) * (s.Aspereza + 0.5));
            half3 f = s.Reflejo + (1 - s.Reflejo) * pow(1 - lh, 5);
            return half4((s.Albedo + min(brillo, 8) * f) * nl * aLineal(_LightColor0.rgb) * 2.0 * atten * s.Nube, 1);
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
        half2 costados(float3 p, half3 b) { return tex2D(_Ruido, p.zy).rg * b.x + tex2D(_Ruido, p.xz).rg * b.y + tex2D(_Ruido, p.xy).rg * b.z; }
        void surf(Input i, inout Salida o)
        {
            half3 b = pow(abs(normalize(i.mira)), 4);
            b /= b.x + b.y + b.z;
            half2 g = costados(i.suyo * 0.61, b), m = costados(i.suyo * 2.3 + 0.37, b), f = costados(i.suyo * 9.1, b);
            // Abolladuras, piel de la pintura y rayas, desde los tres costados.
            half2 rx = tex2D(_Chapa, i.suyo.zy * 0.62).rg * 2 - 1, ry = tex2D(_Chapa, i.suyo.xz * 0.62 + 0.3).rg * 2 - 1, rz = tex2D(_Chapa, i.suyo.xy * 0.62 + 0.6).rg * 2 - 1;
            half3 marcas = tex2D(_Marcas, i.suyo.zy * 0.62).rgb * b.x + tex2D(_Marcas, i.suyo.xz * 0.62 + 0.3).rbb * b.y + tex2D(_Marcas, i.suyo.xy * 0.62 + 0.6).rgb * b.z;
            half3 bollo = half3(0, rx.y, rx.x) * b.x + half3(ry.x, 0, ry.y) * b.y + half3(rz.x, rz.y, 0) * b.z;
            half canto = saturate(i.roce.x), rincon = saturate(i.roce.y);
            float3 n = normalize(UnityObjectToWorldNormal(normalize(normalize(i.mira) + bollo * _Bollos))), ojo = _WorldSpaceCameraPos - i.worldPos;
            float lejos = length(ojo);
            ojo /= max(lejos, 0.001);
            half3 color = aLineal(_Color.rgb) * (0.84 + 0.32 * g.r) * (0.92 + 0.16 * m.g);
            half aspereza = saturate(1 - _Glossiness + (m.r - 0.5) * 0.35 + (f.g - 0.5) * 0.2), metal = _Metallic;
            // Agua que ha ido bajando por los costados.
            half hilo = tex2D(_Ruido, float2((i.suyo.x + i.suyo.z) * 2.7, i.suyo.y * 0.21)).g;
            color *= 1 - saturate(hilo * 1.7 - 0.85) * (1 - b.y) * 0.5 * _Polvo;
            color = lerp(color, half3(0.085, 0.052, 0.03), saturate(marcas.g * (0.35 + m.r) - 0.15) * (1 - b.y) * 0.42 * _Desgaste);
            // Desconchón: imprimación rojiza alrededor y acero dentro.
            half salta = m.r * 0.6 + f.r * 0.42 + g.g * 0.35 - 0.06 + canto * canto * 0.24 + marcas.r * 0.2;
            // La raya que no llega al metal deja la pintura más clara.
            color *= 1 + marcas.r * 0.55 * _Desgaste + canto * 0.14;
            half borde = smoothstep(0.93, 0.95, salta) * _Desgaste, acero = smoothstep(0.96, 0.98, salta) * _Desgaste;
            color = lerp(color, half3(0.10, 0.042, 0.022), borde);
            color = lerp(color, half3(0.30, 0.29, 0.27), acero);
            aspereza = lerp(aspereza, 0.42, acero);
            metal = lerp(metal, 0.85, acero);
            half polvo = saturate((n.y - 0.25) * 0.9 + (g.r - 0.55) * 1.2 + (f.r - 0.5) * 0.5) * 0.5;
            polvo += saturate((_Barro - i.suyo.y) * 2.2 + (m.r - 0.6) * 1.6) * 0.6 * step(0.001, _Barro);
            // En los rincones se queda la mugre: oscura y mate.
            color *= 1 - 0.45 * rincon;
            polvo += (marcas.b * 0.35 + rincon * 0.5) * 0.35 * saturate(n.y + 0.6);
            polvo = saturate(polvo * _Polvo * (1 - canto * 0.5));
            color = lerp(color, half3(0.21, 0.152, 0.092) * (0.7 + 0.6 * f.r), polvo);
            aspereza = lerp(aspereza, 0.95, polvo);
            metal *= 1 - polvo;
            half3 f0 = lerp(half3(0.04, 0.04, 0.04), color, metal);
            half3 r = reflect(-ojo, n), cielo = aLineal(unity_AmbientSky.rgb), lado = aLineal(unity_AmbientEquator.rgb), suelo = aLineal(unity_AmbientGround.rgb);
            // El reflejo trae el horizonte: claro arriba, más claro a ras y tierra oscura debajo.
            half ancho = 0.05 + aspereza * 0.65;
            half3 espejo = lerp(suelo * 0.9, lerp(lado * 2.6, cielo * 1.9, saturate(r.y * 1.4)), smoothstep(-ancho, ancho, r.y));
            half roce = pow(1 - saturate(dot(n, ojo)), 5) * (1 - aspereza);
            o.Real = n;
            o.Albedo = color * (1 - metal * 0.85);
            o.Aspereza = aspereza;
            o.Reflejo = f0;
            o.Nube = i.sombraNube;
            o.Emission = o.Albedo * ambiente(n, unity_AmbientSky.rgb, unity_AmbientEquator.rgb, unity_AmbientGround.rgb) * 0.9 + espejo * (f0 + (1 - f0) * roce) * (1 - aspereza * 0.6);
            o.Emission *= 1 - 0.72 * rincon;
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
