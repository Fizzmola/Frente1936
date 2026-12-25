// Soldados, armas y equipo: tela, cuero, metal, madera y piel con grano propio, cantos gastados, polvo en los rincones y
// barro en las botas. El color del vértice trae cantos (rojo), rincones (verde) y cercanía al suelo (azul).
Shader "Frente1936/Figura"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _Fino ("Grano: relieve (rg), claridad (b) y aspereza (a)", 2D) = "gray" {}
        _Grande ("Pliegues y manchas: relieve (rg), claridad (b)", 2D) = "gray" {}
        _Talla ("Metros por repetición: grano y manchas", Vector) = (0.07, 0.5, 0, 0)
        _Fuerza ("Relieve de grano y manchas, variación de grano y manchas", Vector) = (0.5, 0.5, 0.3, 0.3)
        _Aspereza ("Aspereza", Float) = 0.8
        _Metal ("Metal", Float) = 0
        _Pelusa ("Pelusa de la tela", Float) = 0
        _Piel ("Piel", Float) = 0
        _Desgaste ("Cantos gastados", Float) = 0
        _Gastado ("Color del canto gastado", Color) = (0.6,0.6,0.6,1)
        _Polvo ("Polvo y barro", Float) = 0
        _Variante ("Tono de cada soldado y desplazamiento", Vector) = (1, 1, 1, 0)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200
        CGPROGRAM
        #pragma surface surf Figura finalcolor:sale noambient nolightmap exclude_path:deferred exclude_path:prepass nofog
        #pragma target 3.0
        #include "Luz.cginc"
        sampler2D _Fino, _Grande;
        fixed4 _Color, _Gastado;
        half4 _Fuerza, _Variante;
        float4 _Talla;
        half _Aspereza, _Metal, _Pelusa, _Piel, _Desgaste, _Polvo;
        // 1 en los pueblos (luz lineal, sol fuerte); menos en los mapas antiguos.
        half _LuzFigura;
        struct Input
        {
            float2 uv_Fino;
            float4 color : COLOR;
            float3 worldPos;
            float3 worldNormal;
            INTERNAL_DATA
        };
        struct SalidaFigura
        {
            fixed3 Albedo;
            fixed3 Normal;
            half3 Emission;
            half Specular;
            fixed Gloss;
            fixed Alpha;
            half3 Reflejo;
        };
        half4 LightingFigura(SalidaFigura s, half3 l, half3 v, half atten)
        {
            half3 n = s.Normal, h = normalize(l + v);
            half nl = dot(n, l), nh = saturate(dot(n, h)), nv = saturate(dot(n, v)), lh = saturate(dot(l, h));
            // La piel deja pasar algo de luz, rojiza, al otro lado de la sombra.
            half3 difusa = lerp(saturate(nl).xxx, saturate((nl + half3(0.32, 0.14, 0.08)) / half3(1.32, 1.14, 1.08)), _Piel);
            half a = max(0.03, s.Specular * s.Specular);
            half d = nh * nh * (a * a - 1) + 1;
            half brillo = a * a / (4 * max(0.0001, d * d) * max(0.1, lh * lh) * (s.Specular + 0.5));
            half3 f = s.Reflejo + (1 - s.Reflejo) * pow(1 - lh, 5);
            half3 sol = aLineal(_LightColor0.rgb) * 1.85 * atten * _LuzFigura * s.Alpha;
            half3 c = s.Albedo * difusa + min(brillo, 6) * f * saturate(nl);
            c += s.Albedo * _Pelusa * pow(1 - nv, 4) * saturate(nl + 0.3);
            return half4(c * sol, 1);
        }
        void sale(Input i, SalidaFigura o, inout fixed4 c)
        {
            float ancho = -1.0 / min(unity_FogParams.z, -0.00001), fin = unity_FogParams.w * ancho;
            // Sin niebla en la escena (la galería) esos números vienen a cero.
            if (unity_FogParams.z > -0.00001) { ancho = 1; fin = 1000000; }
            #ifdef UNITY_PASS_FORWARDADD
            c.rgb = brumaHacia(aGamma(c.rgb), i.worldPos, _WorldSpaceCameraPos, half3(0, 0, 0), float3(0, -1, 0), fin - ancho, fin);
            #else
            c.rgb = brumaHacia(aGamma(c.rgb), i.worldPos, _WorldSpaceCameraPos, unity_FogColor.rgb, _WorldSpaceLightPos0.xyz, fin - ancho, fin);
            #endif
        }
        void surf(Input i, inout SalidaFigura o)
        {
            float2 uv = i.uv_Fino + _Variante.w;
            half4 f = tex2D(_Fino, uv / _Talla.x), g = tex2D(_Grande, uv / _Talla.y);
            half3 n = half3((f.rg * 2 - 1) * _Fuerza.x + (g.rg * 2 - 1) * _Fuerza.y, 1);
            half3 color = aLineal(_Color.rgb) * _Variante.rgb * 0.82;
            color *= (1 + (f.b - 0.5) * 2 * _Fuerza.z) * (1 + (g.b - 0.5) * 2 * _Fuerza.w);
            // Al fondo de la arruga llega menos luz.
            half fondo = lerp(1, 0.80 + 0.26 * saturate(g.b * 1.9), saturate(_Pelusa));
            // Lomo de la arruga: roza y se aclara. Y corros descoloridos por el sol y el sudor, distintos en cada soldado.
            half corro = tex2D(_Grande, uv / (_Talla.y * 4.3) + 0.37).b;
            color *= lerp(1, (0.84 + 0.34 * corro), saturate(_Pelusa));
            color *= fondo;
            half aspereza = saturate(_Aspereza + (f.a - 0.5) * 0.5 + (g.b - 0.5) * 0.25);
            half metal = _Metal;
            if (_Piel > 0.5)
            {
                // Alfa del vértice: barba de dos días, labios y ojos.
                half a = i.color.a;
                color *= lerp(half3(1.05, 0.93, 0.88), half3(0.98, 1.02, 1.02), g.b);
                color *= lerp(half3(1, 1, 1), half3(0.7, 0.72, 0.76) * (0.75 + 0.5 * f.b), saturate(1 - abs(a - 0.9) * 12));
                color = lerp(color, color * half3(0.84, 0.68, 0.66), saturate(1 - abs(a - 0.75) * 9));
                half ojo = smoothstep(0.62, 0.54, a);
                color = lerp(color, lerp(half3(0.3, 0.275, 0.25), half3(0.018, 0.011, 0.007), smoothstep(0.36, 0.2, a)), ojo);
                aspereza = lerp(aspereza, 0.16, ojo);
                n = lerp(n, half3(0, 0, 1), ojo);
            }
            // Cantos: donde sobresale y además roza (el ruido decide), asoma el metal, la madera clara o la tela gastada.
            half canto = saturate((i.color.r * 1.5 + (g.b - 0.5) * 0.9 + (f.b - 0.5) * 0.5 - 0.42) * 3) * _Desgaste;
            color = lerp(color, aLineal(_Gastado.rgb), canto);
            aspereza = lerp(aspereza, min(aspereza, 0.42), canto * _Metal);
            // Polvo en los rincones; barro de rodilla para abajo.
            half polvo = saturate(i.color.g * 1.2 + g.b * 0.3 - 0.15) * 0.5 + saturate(i.color.b * 1.25 + (g.b - 0.5) * 0.8 - 0.5) * 0.7;
            polvo *= _Polvo;
            color = lerp(color, half3(0.15, 0.112, 0.07) * (0.7 + 0.6 * f.b), saturate(polvo));
            aspereza = lerp(aspereza, 0.95, saturate(polvo));
            metal *= 1 - saturate(polvo);
            o.Normal = normalize(n);
            half3 w = WorldNormalVector(i, o.Normal), ojo = normalize(_WorldSpaceCameraPos - i.worldPos);
            half hueco = 1 - 0.5 * i.color.g;
            half3 f0 = lerp(half3(0.04, 0.04, 0.04), color, metal);
            half3 cielo = unity_AmbientSky.rgb, lado = unity_AmbientEquator.rgb, tierra = unity_AmbientGround.rgb;
            half luz = lerp(0.62, 1, saturate(_LuzFigura * 2 - 1));
            half3 amb = ambiente(w, cielo, lado, tierra) * luz;
            // Lo pulido refleja un cielo claro arriba y un suelo oscuro abajo: sin eso el metal parece plástico negro.
            half3 r = reflect(-ojo, w);
            half borde = 0.12 + aspereza * 0.6;
            half3 espejo = lerp(aLineal(tierra) * 0.8, aLineal(cielo) * 2.4, smoothstep(-borde, borde, r.y)) * luz;
            half fr = pow(1 - saturate(dot(w, ojo)), 5) * (1 - aspereza);
            o.Albedo = color * (1 - metal * 0.85);
            o.Specular = aspereza;
            o.Gloss = 0;
            o.Reflejo = f0;
            o.Emission = (o.Albedo * amb + espejo * (f0 + (1 - f0) * fr) * (1 - aspereza * 0.6)) * hueco;
            o.Alpha = nube(i.worldPos);
        }
        ENDCG
    }
    FallBack "Diffuse"
}