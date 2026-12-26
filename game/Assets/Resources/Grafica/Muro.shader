// Muros, tejados, maderas y calles del pueblo: textura fotográfica con profundidad, aspereza y suciedad según la altura.
Shader "Frente1936/Muro"
{
    Properties
    {
        _MainTex ("Color", 2D) = "white" {}
        _Normales ("Relieve", 2D) = "bump" {}
        _Mapas ("Oclusión, aspereza y altura", 2D) = "gray" {}
        _Ruido ("Ruido", 2D) = "gray" {}
        _Relieve ("Fuerza del relieve", Float) = 1
        _Fondo ("Profundidad, en repeticiones", Float) = 0
        _Manchas ("Manchas", Float) = 1
        _Aspereza ("Aspereza", Float) = 1
        _Liso ("Sin mapas", Float) = 0
        _Mojado ("Musgo y salpicaduras", Float) = 1
        _Aren ("Tono sobrio de Arén", Float) = 0
        _Detalle ("Grano de cerca", Float) = 0
        _Pelado ("Revoco caído al pie", Float) = 0
        _Bajo ("Piedra bajo el revoco", 2D) = "white" {}
        _BajoN ("Relieve de esa piedra", 2D) = "bump" {}
        _BajoMetros ("Metros por repetición de esa piedra", Float) = 5
        _Metros ("Metros por repetición del revoco", Float) = 4
        _Minimo ("Aspereza mínima", Float) = 0.78
        _Tope ("Tope del reflejo del sol", Float) = 0.3
        _Reflejo ("Reflejo del cielo", Float) = 0
        _Rompe ("Romper la repetición de la piedra", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200
        CGPROGRAM
        #pragma surface surf Muro vertex:vert finalcolor:sale noambient nolightmap exclude_path:deferred exclude_path:prepass nofog
        #pragma target 3.0
        #pragma multi_compile_local _ BORDE
        #pragma multi_compile _ HOYOS
        #include "Luz.cginc"
        #include "Hoyos.cginc"
        sampler2D _MainTex, _Normales, _Mapas, _Ruido, _Bajo, _BajoN;
        half _Relieve, _Fondo, _Manchas, _Aspereza, _Liso, _Mojado, _Aren, _Detalle, _Pelado, _Metros, _BajoMetros, _Minimo, _Tope, _Reflejo, _Rompe;
        struct Input
        {
            float2 uv_MainTex;
            float2 muro;
            half sombraNube;
            float4 color : COLOR;
            float3 worldPos;
            float3 viewDir;
            float3 worldNormal;
            INTERNAL_DATA
        };
        void vert(inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            o.muro = v.texcoord1.xy;
            o.sombraNube = nube(mul(unity_ObjectToWorld, v.vertex).xyz);
        }
        half4 LightingMuro(SurfaceOutput s, half3 lightDir, half3 viewDir, half atten)
        {
            return half4(brdfTope(s.Albedo, s.Normal, lightDir, viewDir, s.Specular, aLineal(_LightColor0.rgb) * 2.1 * atten * s.Alpha, s.Gloss), 1.0);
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
        // <superficie>
        void surf(Input i, inout SurfaceOutput o)
        {
            #ifdef HOYOS
            abreHoyo(i.worldPos, WorldNormalVector(i, half3(0.0, 0.0, 1.0)).y);
            #endif
            float3 w = i.worldPos;
            float lejos = distance(w, _WorldSpaceCameraPos);
            float2 uv = i.uv_MainTex;
            float2 dx = ddx(uv);
            float2 dy = ddy(uv);
            half cerca = saturate(1.6 - lejos / 14.0);
            if (_Fondo * cerca > 0.0005)
            {
                // Se avanza por dentro de la textura hasta tocar su altura: la junta queda de verdad más honda que la piedra.
                // Con poca hondura, o ya a unos metros, bastan menos pasos: el resultado no se distingue.
                float pasos = _Fondo * cerca > 0.0095 ? 14.0 : 7.0;
                float3 v = normalize(i.viewDir);
                float2 paso = v.xy / max(v.z, 0.3) * (_Fondo * cerca / pasos);
                float capa = 1.0;
                float antes = 1.0;
                float alto = tex2Dgrad(_Mapas, uv, dx, dy).b;
                for (int k = 0; k < int(pasos); k++)
                {
                    if (alto >= capa) break;
                    antes = capa - alto;
                    capa -= 1.0 / pasos;
                    uv -= paso;
                    alto = tex2Dgrad(_Mapas, uv, dx, dy).b;
                }
                float tras = alto - capa;
                uv += paso * saturate(tras / max(0.001, tras + antes));
            }
            half3 t = aLineal(tex2Dgrad(_MainTex, uv, dx, dy).rgb);
            half3 n = tex2Dgrad(_Normales, uv, dx, dy).rgb * 2.0 - 1.0;
            half3 m = lerp(tex2Dgrad(_Mapas, uv, dx, dy).rgb, half3(1.0, 0.7, 0.5), _Liso);
            if (_Rompe > 0.5)
            {
                // La misma foto corrida, a corros y por las juntas: en una fachada grande ya no se cuentan las repeticiones.
                float2 pr = float2(w.x + w.z, w.y);
                half otra = smoothstep(0.47, 0.53, tex2D(_Ruido, pr / 13.0 + 0.61).r * 0.7 + tex2D(_Ruido, pr / 3.7).g * 0.3 + (0.5 - m.b) * 0.12);
                if (otra > 0.004)
                {
                    float2 u2 = uv * 1.13 + float2(0.437, 0.281), x2 = dx * 1.13, y2 = dy * 1.13;
                    t = lerp(t, aLineal(tex2Dgrad(_MainTex, u2, x2, y2).rgb), otra);
                    n = lerp(n, tex2Dgrad(_Normales, u2, x2, y2).rgb * 2.0 - 1.0, otra);
                    m = lerp(m, tex2Dgrad(_Mapas, u2, x2, y2).rgb, otra);
                }
            }
            #ifdef BORDE
            // La orilla de una calle se deshace piedra a piedra: aguantan las más altas y el ruido decide dónde.
            clip(i.muro.x + (tex2D(_Ruido, w.xz / 2.3).r - 0.5) * 0.34 + (tex2D(_Ruido, w.zx / 0.41).g - 0.5) * 0.16 + (m.b - 0.5) * 0.24 - 0.42);
            #endif
            // A un palmo, la misma piedra más pequeña sigue dando grano donde la foto ya no llega.
            half palmo = saturate(1.0 - lejos / 11.0) * _Detalle * (1.0 - _Liso);
            if (palmo > 0.01)
            {
                float2 menudo = uv * 4.7 + 0.31;
                n.xy += (tex2Dgrad(_Normales, menudo, dx * 4.7, dy * 4.7).rg * 2.0 - 1.0) * 0.6 * palmo;
                t *= 1.0 + (tex2Dgrad(_Mapas, menudo, dx * 4.7, dy * 4.7).b - 0.5) * 0.55 * palmo;
            }
            n.xy *= _Relieve * (1.0 + 0.35 * _Guerra);
            n = normalize(lerp(n, half3(0.0, 0.0, 1.0), _Liso));
            half3 cara = WorldNormalVector(i, half3(0.0, 0.0, 1.0));
            half pared = saturate(1.6 - abs(cara.y) * 2.2);
            float2 p = lerp(w.xz, float2(w.x + w.z, w.y), step(0.5, pared));
            half grande = tex2D(_Ruido, p / 21.0).r;
            half medio = tex2D(_Ruido, p / 5.3).g;
            half chorro = tex2D(_Ruido, float2(p.x / 3.1, p.y / 38.0)).g;
            // Manchas grandes que rompen la repetición y churretes en los muros.
            half mancha = lerp(1.0, 0.66 + grande * 0.42 + medio * 0.26, _Manchas) * lerp(1.0, 0.78 + chorro * 0.44, pared * _Manchas);
            half3 tinte = aLineal(saturate(i.color.rgb * 0.8)) * 1.6;
            // Por encima de 4,6 m el revoco nunca falta: no se leen esas seis texturas.
            if (_Pelado > 0.5 && i.muro.x < 4.6 && pared > 0.0)
            {
                // El revoco salta al pie, donde sube la humedad, y deja ver la mampostería.
                float2 q = uv * _Metros;
                float2 qx = dx * _Metros;
                float2 qy = dy * _Metros;
                half roto = tex2Dgrad(_Ruido, q / 0.83, qx / 0.83, qy / 0.83).g * 0.6 + tex2Dgrad(_Ruido, q / 0.21, qx / 0.21, qy / 0.21).r * 0.4;
                // Cada fachada arranca en otro sitio del ruido y pela más o menos: antes el mismo desconchado salía en todas las casas.
                float4 sitio = tex2Dlod(_Ruido, float4(w.xz / 143.0, 0.0, 3.0));
                float suerte = saturate(sitio.r * 1.6 - 0.3);
                float2 salto = float2(sitio.r * 2.3, sitio.g * 1.7);
                half falta = tex2Dgrad(_Ruido, q / 21.0 + salto, qx / 21.0, qy / 21.0).r * (1.9 + suerte) - 0.62 - i.muro.x * (0.65 + 0.7 * saturate(sitio.g * 1.6 - 0.3)) + (tex2Dgrad(_Ruido, q / 5.3 + salto.yx, qx / 5.3, qy / 5.3).g - 0.5) * 2.6 + (roto - 0.5) * 1.5;
                half cae = saturate(falta / 0.05) * pared;
                float kb = _Metros / _BajoMetros;
                float2 ub = uv * kb;
                half3 nb = tex2Dgrad(_BajoN, ub, dx * kb, dy * kb).rgb * 2.0 - 1.0;
                // Canto roto del revoco: claro por fuera y con sombra hacia dentro.
                t *= 1.0 + 0.1 * saturate(1.0 + falta / 0.05) * (1.0 - cae);
                t = lerp(t, aLineal(tex2Dgrad(_Bajo, ub, dx * kb, dy * kb).rgb) * (0.55 + 0.45 * saturate(falta / 0.16)), cae);
                tinte = lerp(tinte, half3(1.0, 0.96, 0.9), cae);
                n = normalize(lerp(n, nb, cae));
            }
            half3 color = t * tinte * mancha;
            if (_Guerra > 0.0)
            {
                if (pared > 0.5 && _Mojado > 0.5)
                {
                    if (_Pelado > 0.5)
                    {
                        // Cal dada en muchas manos: donde se gastó la última asoma la anterior, y el paño se abre en grietas finas.
                        half capa = tex2D(_Ruido, p / 3.4 + 0.41).r * 0.65 + tex2D(_Ruido, p / 0.9).g * 0.35;
                        half gastada = smoothstep(0.50, 0.56, capa);
                        color *= lerp(half3(1.0, 1.0, 1.0), half3(0.84, 0.79, 0.70), gastada * 0.75);
                        color *= 1.0 + 0.10 * smoothstep(0.46, 0.50, capa) * (1.0 - gastada);
                        if (lejos < 60.0)
                        {
                            float2 g = p + (tex2D(_Ruido, p / 1.7).rg - 0.5) * 0.5;
                            half raja = abs(tex2D(_Ruido, g / 6.3 + 0.17).r - 0.5);
                            color *= 1.0 - 0.62 * (1.0 - smoothstep(0.0, 0.010 + 0.0006 * lejos, raja)) * smoothstep(0.47, 0.62, tex2D(_Ruido, p / 9.0).g) * saturate(2.0 - lejos / 30.0);
                        }
                        // Lluvia sucia que escurre: rayas verticales, más cerca del alero.
                        half raya = tex2D(_Ruido, float2(p.x / 0.62, p.y / 17.0)).r;
                        color *= 1.0 - 0.34 * smoothstep(0.54, 0.74, raya) * saturate(1.15 - i.muro.y * 0.28);
                    }
                    else
                    {
                        // Cada piedra, de su tono: unas grises, otras tostadas.
                        half una = tex2D(_Ruido, p / 1.9 + 0.7).r * 0.6 + tex2D(_Ruido, p / 0.47).g * 0.4;
                        color *= lerp(half3(0.76, 0.79, 0.84), half3(1.20, 1.12, 1.00), smoothstep(0.32, 0.68, una));
                    }
                }
                else if (cara.y > 0.3 && cara.y < 0.95 && _Mojado < 0.5 && _Liso < 0.5 && _Metros > 0.0)
                {
                    // Tejas: unas más cocidas que otras, liquen a corros y hollín.
                    half una = tex2D(_Ruido, p / 0.83).r, liquen = smoothstep(0.55, 0.70, tex2D(_Ruido, p / 2.9 + 0.3).g * 0.6 + tex2D(_Ruido, p / 0.37).r * 0.4);
                    color *= 0.66 + 0.68 * una;
                    color = lerp(color, half3(0.33, 0.32, 0.22) * (0.6 + 0.7 * m.b), liquen * 0.55);
                }
                if (pared > 0.5 && lejos < 70.0)
                {
                    // Metralla y balas: picotazos a corros, con el fondo claro de la piedra rota, sombra arriba y canto con luz abajo.
                    half racimo = smoothstep(0.50, 0.64, tex2D(_Ruido, p / 11.0 + 0.23).r) * saturate(2.6 - i.muro.x * 0.45);
                    for (int k = 0; k < 2; k++)
                    {
                        float celda = k == 0 ? 0.46 : 0.21;
                        float2 q = p / celda + k * 7.3, id = floor(q), en = frac(q) - 0.5;
                        float3 azar = frac(sin(float3(dot(id, float2(12.9898, 78.233)), dot(id, float2(39.346, 11.135)), dot(id, float2(73.156, 52.235)))) * 43758.5453);
                        float radio = lerp(0.07, 0.21, azar.z * azar.z) + 0.10 * step(0.955, azar.y);
                        float2 d = (en - (azar.xy - 0.5) * 0.55) / radio;
                        float borde = length(d) + (tex2Dlod(_Ruido, float4(p / 0.31, 0.0, 0.0)).r - 0.5) * 1.1;
                        half hay = step(1.0 - 0.75 * racimo, frac(azar.x * 7.7 + azar.y * 3.1));
                        half dentro = hay * smoothstep(1.0, 0.72, borde), halo = hay * smoothstep(1.9, 1.0, borde) * (1.0 - dentro);
                        half3 roto = lerp(color, half3(0.40, 0.355, 0.29), 0.62) * lerp(1.22, 0.42, saturate(0.5 + d.y * 0.6)) * lerp(0.62, 1.0, saturate(borde));
                        color = lerp(color, roto, dentro * saturate(2.0 - lejos / 35.0));
                        color *= 1.0 + 0.16 * halo;
                    }
                    // Humo y mugre que baja por la fachada.
                    color *= 1.0 - 0.30 * smoothstep(0.52, 0.80, chorro * 0.6 + grande * 0.5);
                }
                else if (cara.y > 0.96)
                {
                    // Tierra arrastrada sobre el empedrado: se queda en las juntas y a rodales.
                    half barro = smoothstep(0.42, 0.72, medio * 0.55 + grande * 0.55 - (m.b - 0.5) * 0.45);
                    color = lerp(color, half3(0.175, 0.135, 0.092) * (0.7 + 0.6 * m.b), barro * 0.62);
                }
            }
            // Arén: la piedra oscura se aclara sin tocar la clara, los colores vivos se apagan y cada paño vira un poco.
            half gris = dot(color, half3(0.3, 0.59, 0.11));
            half3 sobrio = lerp(color, half3(gris, gris, gris) * half3(1.05, 1.0, 0.92), 0.24);
            sobrio = pow(max(sobrio, half3(0.0001, 0.0001, 0.0001)), half3(0.84, 0.84, 0.84)) * 0.86;
            sobrio *= lerp(half3(1.05, 1.0, 0.93), half3(0.95, 0.99, 1.03), saturate(grande * 1.6 - 0.3));
            color = lerp(color, sobrio, _Aren);
            // Al pie, salpicaduras de barro y algo de verdín; bajo el alero, sombra de años.
            half pie = saturate(1.0 - i.muro.x / (0.35 + medio * 1.3)) * pared * _Mojado;
            color = lerp(color, color * half3(0.52, 0.47, 0.38), pie * 0.8);
            color = lerp(color, dot(color, half3(0.34, 0.33, 0.33)) * half3(0.92, 1.12, 0.62), pie * saturate(grande * 2.4 - 1.0) * 0.6);
            half alero = saturate(1.0 - i.muro.y / (0.25 + chorro * 1.5)) * pared * _Mojado;
            color *= 1.0 - alero * 0.4;
            // Con lluvia, piedra y revoco se oscurecen; bajo el alero siguen secos.
            color *= 1.0 - 0.30 * _Lluvioso * (1.0 - alero);
            half hueco = m.r * (1.0 - alero * 0.35) * (1.0 - pie * 0.25);
            hueco *= lerp(1.0, saturate(0.55 + m.b * 0.75), step(0.0001, _Fondo));
            // El alfa del vértice es el cielo que ve ese punto: fondo de soportal, techo, rincón.
            hueco *= i.color.a;
            o.Albedo = color;
            o.Normal = n;
            // Piedra y cal secas: por debajo de esta aspereza, el sol rasante sacaba puntos blancos.
            o.Specular = max(saturate(m.g * _Aspereza + pie * 0.1), _Minimo * _Aren);
            // Tope del reflejo.
            o.Gloss = lerp(4.0, _Tope, _Aren);
            half3 vuelta = WorldNormalVector(i, n);
            // El sol que da en el suelo y en la fachada de enfrente aclara y templa lo que queda en sombra.
            half3 rebote = lerp(half3(1.0, 1.0, 1.0), half3(1.62, 1.5, 1.34), _Aren * (0.4 + 0.6 * pared));
            o.Emission = color * hueco * rebote * ambiente(vuelta, unity_AmbientSky.rgb, unity_AmbientEquator.rgb, unity_AmbientGround.rgb);
            if (_Reflejo > 0.0)
            {
                // Hierro, losa pisada y madera curada devuelven algo de cielo, más cuanto más de refilón se miran.
                half3 mira = normalize(_WorldSpaceCameraPos - w), rebota = reflect(-mira, vuelta);
                half brilla = (0.05 + 0.95 * pow(1.0 - saturate(dot(mira, vuelta)), 5.0)) * (1.0 - o.Specular) * _Reflejo;
                o.Emission += lerp(aLineal(unity_AmbientEquator.rgb), aLineal(unity_AmbientSky.rgb) * 1.5, saturate(rebota.y * 1.5 + 0.2)) * brilla * hueco * 1.9;
            }
            o.Alpha = i.sombraNube;
        }
        // </superficie>
        ENDCG
    }
    FallBack "Diffuse"
}
