// Campo: pasto, tierra y roca mezclados según el color de cada vértice (rojo, verde y azul; alfa, claridad).
Shader "Frente1936/Terreno"
{
    Properties
    {
        _MainTex ("Pasto", 2D) = "white" {}
        _PastoN ("Relieve del pasto", 2D) = "bump" {}
        _Tierra ("Tierra", 2D) = "white" {}
        _TierraN ("Relieve de la tierra", 2D) = "bump" {}
        _TierraM ("Oclusión, aspereza y altura de la tierra", 2D) = "gray" {}
        _Roca ("Roca", 2D) = "white" {}
        _RocaN ("Relieve de la roca", 2D) = "bump" {}
        _Lejos ("Pasto visto de lejos", 2D) = "white" {}
        _Ruido ("Ruido", 2D) = "gray" {}
        _Aren ("Tono sobrio de Arén", Float) = 0
        _Detalle ("Grano de cerca", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200
        CGPROGRAM
        #pragma surface surf Suelo vertex:vert finalcolor:sale noambient nolightmap exclude_path:deferred exclude_path:prepass nofog
        #pragma target 3.0
        #pragma multi_compile _ HOYOS
        #include "Luz.cginc"
        #include "Hoyos.cginc"
        sampler2D _MainTex, _PastoN, _Tierra, _TierraN, _Roca, _RocaN, _Lejos, _Ruido, _TierraM;
        half _Aren, _Detalle;
        struct Input
        {
            float4 color : COLOR;
            float3 worldPos;
            half sombraNube;
            float3 worldNormal;
            INTERNAL_DATA
        };
        void vert(inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            o.sombraNube = nube(mul(unity_ObjectToWorld, v.vertex).xyz);
        }
        half4 LightingSuelo(SurfaceOutput s, half3 lightDir, half3 viewDir, half atten)
        {
            return half4(brdf(s.Albedo, s.Normal, lightDir, viewDir, s.Specular, aLineal(_LightColor0.rgb) * 2.1 * atten * s.Alpha), 1.0);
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
            float2 p = i.worldPos.xz;
            float lejos = distance(i.worldPos, _WorldSpaceCameraPos);
            half cerca = saturate(1.3 - lejos / 90.0);
            // Terrones y guijarros con bulto: la foto se corre según su altura y desde dónde se mira.
            half bulto = saturate(1.25 - lejos / 14.0) * _Detalle;
            if (bulto > 0.01)
            {
                float3 desde = _WorldSpaceCameraPos - i.worldPos;
                float2 corre = desde.xz / max(desde.y, 0.35 * lejos) * bulto * 0.05;
                float2 q = p, qx = ddx(p) / 2.9, qy = ddy(p) / 2.9;
                q += corre * 1.6 * (tex2Dgrad(_TierraM, q / 2.9, qx, qy).b - 0.6);
                p = q;
            }
            half grande = tex2D(_Ruido, p / 67.0).r;
            half medio = tex2D(_Ruido, p / 13.0).g;
            half chico = tex2D(_Ruido, p / 3.7).r;
            // Cada textura a dos tamaños: la grande manda a lo lejos y así no se ve la cuadrícula.
            // A más de 180 m la foto pequeña ya es un color medio: se lee de un golpe, sin filtrarla en ocho direcciones.
            half3 pastoFino, tierraFina;
            float2 gx = ddx(p), gy = ddy(p);
            if (lejos > 180.0)
            {
                pastoFino = tex2Dlod(_MainTex, float4(p / 2.6, 0.0, 5.5)).rgb;
                tierraFina = tex2Dlod(_Tierra, float4(p / 2.9, 0.0, 5.5)).rgb;
            }
            else
            {
                pastoFino = tex2Dgrad(_MainTex, p / 2.6, gx / 2.6, gy / 2.6).rgb;
                tierraFina = tex2Dgrad(_Tierra, p / 2.9, gx / 2.9, gy / 2.9).rgb;
            }
            half3 pasto = lerp(aLineal(tex2D(_Lejos, p / 31.0).rgb) * 1.05, aLineal(pastoFino), 0.35 + 0.65 * cerca);
            half3 tierra = lerp(lerp(aLineal(tex2D(_Tierra, p / 23.0).rgb), aLineal(tex2D(_Tierra, (p.yx + p * float2(0.45, -0.45)) / 71.0).rgb), saturate(lejos / 260.0) * 0.85), aLineal(tierraFina), 0.35 + 0.65 * cerca);
            float2 ladera = p + i.worldPos.y * float2(0.7, 0.45);
            float2 lx = ddx(ladera);
            float2 ly = ddy(ladera);
            float2 px = ddx(i.worldPos.xz);
            float2 py = ddy(i.worldPos.xz);
            half3 roca = half3(0.0, 0.0, 0.0);
            // Donde no hay roca no se lee su foto.
            half hayRoca = i.color.b + (chico - 0.5) * 0.4;
            // De lejos manda la foto grande y girada: la pequeña, repetida cien veces, dibujaba una cuadrícula en las laderas.
            half lejana = saturate(lejos / 130.0 - 0.25);
            float2 vuelta2 = (ladera.yx + ladera * float2(0.45, -0.45)) / 83.0, vx = (lx.yx + lx * float2(0.45, -0.45)) / 83.0, vy = (ly.yx + ly * float2(0.45, -0.45)) / 83.0;
            if (hayRoca > 0.0)
            {
                roca = aLineal(tex2Dgrad(_Roca, ladera / 27.0, lx / 27.0, ly / 27.0).rgb);
                if (lejana < 1.0) roca = lerp(roca, aLineal(tex2Dgrad(_Roca, ladera / 5.5, lx / 5.5, ly / 5.5).rgb), 0.5 * (1.0 - lejana));
                if (lejana > 0.0) roca = lerp(roca, aLineal(tex2Dgrad(_Roca, vuelta2, vx, vy).rgb), 0.72 * lejana);
            }
            // En un talud la foto puesta desde arriba se estira hacia abajo: ahí se pone de frente, por el costado que da la cara.
            half3 cara = normalize(WorldNormalVector(i, half3(0.0, 0.0, 1.0)));
            half talud = smoothstep(0.94, 0.82, cara.y);
            float2 pared = abs(cara.x) > abs(cara.z) ? i.worldPos.zy : i.worldPos.xy;
            float2 wx = ddx(i.worldPos.zy), wy = ddy(i.worldPos.zy);
            if (abs(cara.x) <= abs(cara.z)) { wx = ddx(i.worldPos.xy); wy = ddy(i.worldPos.xy); }
            if (talud > 0.0)
            {
                half3 frente = aLineal(tex2Dgrad(_Roca, pared / 5.5, wx / 5.5, wy / 5.5).rgb) * 0.5 + aLineal(tex2Dgrad(_Roca, pared / 19.0, wx / 19.0, wy / 19.0).rgb) * 0.5;
                if (hayRoca > 0.0) roca = lerp(roca, frente, talud);
                tierra = lerp(tierra, aLineal(tex2Dgrad(_Tierra, pared / 2.9, wx / 2.9, wy / 2.9).rgb), talud);
            }
            // Manchas de decenas de metros: rodales de pasto en la tierra y calvas en el pasto, sin que dos laderas sean iguales.
            half isla = tex2D(_Ruido, (p + p.yx * float2(0.31, -0.31)) / 97.0).r - 0.5;
            // Pasto verde en las vaguadas y agostado en lo alto, a manchas y donde asoma la tierra.
            half seco = saturate(grande * 1.5 + medio * 0.6 - 0.62 + i.color.g * 0.35 + isla * 0.9);
            half3 verdor = lerp(half3(0.6, 0.78, 0.44), half3(1.06, 0.88, 0.55), seco);
            if (_Guerra > 0.0)
            {
                // v2: verde de monte y no de césped; la hojarasca y las ramas de la foto quedan más marcadas.
                verdor = lerp(half3(0.60, 0.62, 0.46), half3(0.98, 0.78, 0.54), seco);
                half brillo = dot(pasto, half3(0.3, 0.59, 0.11));
                pasto = lerp(half3(brillo, brillo, brillo), pasto, 0.74) * lerp(1.0, saturate(0.45 + brillo * 5.5), 0.55 * cerca);
                // El barro fotografiado tira a azul: la tierra de Arén es parda.
                tierra *= half3(1.55, 1.22, 0.90);
            }
            pasto *= verdor;
            // El límite entre suelos lo decide también el grano de cada textura, no solo el vértice.
            half3 peso = max(i.color.rgb + half3(isla * 2.6 + (chico - 0.5) * 0.9, (medio - 0.5) * 0.8 - (chico - 0.5) * 0.5, (chico - 0.5) * 0.4), half3(0.0, 0.0, 0.0));
            peso *= half3(0.6 + dot(pasto, half3(2.0, 2.0, 2.0)), 0.6 + dot(tierra, half3(1.0, 1.0, 1.0)), 0.6 + dot(roca, half3(1.2, 1.2, 1.2)));
            peso = pow(max(peso, half3(0.0001, 0.0001, 0.0001)), half3(2.6, 2.6, 2.6));
            peso /= peso.x + peso.y + peso.z;
            half3 color = pasto * peso.x + tierra * peso.y * half3(0.76, 0.71, 0.64) + roca * peso.z * 0.62;
            half3 n = half3(0.0, 0.0, 1.0);
            if (cerca > 0.0)
            {
                n.xy += (tex2Dgrad(_PastoN, p / 2.6, px / 2.6, py / 2.6).rg * 2.0 - 1.0) * peso.x * 1.1 * cerca;
                n.xy += (tex2Dgrad(_TierraN, p / 2.9, px / 2.9, py / 2.9).rg * 2.0 - 1.0) * peso.y * 1.2 * cerca;
            }
            // A media distancia, lomas y regueros que el sol rasante dibuja.
            n.xy += (tex2D(_TierraN, p.yx / 23.0).rg * 2.0 - 1.0) * (1.0 - cerca) * 0.75;
            if (hayRoca > 0.0)
            {
                if (lejana < 1.0) n.xy += (tex2Dgrad(_RocaN, ladera / 5.5, lx / 5.5, ly / 5.5).rg * 2.0 - 1.0) * peso.z * 1.5 * (1.0 - lejana) * (1.0 - talud);
                if (lejana < 1.0 && talud > 0.0) n.xy += (tex2Dgrad(_RocaN, pared / 5.5, wx / 5.5, wy / 5.5).rg * 2.0 - 1.0) * peso.z * 1.5 * (1.0 - lejana) * talud;
                if (lejana > 0.0) n.xy += (tex2Dgrad(_RocaN, vuelta2, vx, vy).rg * 2.0 - 1.0) * peso.z * 1.3 * lejana * (1.0 - talud);
            }
            // Al pie del soldado, chinas y terrones.
            half palmo = saturate(1.0 - lejos / 26.0) * _Detalle * (1.0 - talud);
            float2 menudo = p / 0.73, mx = ddx(menudo), my = ddy(menudo);
            if (palmo > 0.01)
            {
                half3 fina = tex2Dgrad(_Tierra, menudo, mx, my).rgb;
                half3 comun = tex2Dlod(_Tierra, float4(0.5, 0.5, 0.0, 9.0)).rgb;
                color *= lerp(half3(1.0, 1.0, 1.0), fina / max(comun, half3(0.05, 0.05, 0.05)), 0.85 * palmo);
                n.xy += (tex2Dgrad(_TierraN, menudo, mx, my).rg * 2.0 - 1.0) * 1.15 * palmo;
            }
            n.xy *= 1.0 + 0.3 * _Guerra;
            n = normalize(n);
            // Hueco entre terrones más oscuro, y rodales de tierra apisonada y húmeda que devuelven algo de cielo.
            half aspereza = 0.93;
            half mojada = 0.0;
            if (cerca * peso.y > 0.04)
            {
                half3 mapa = tex2Dgrad(_TierraM, p / 2.9, px / 2.9, py / 2.9).rgb;
                color *= lerp(1.0, saturate(0.42 + mapa.b * 0.9) * lerp(1.0, mapa.r, 0.7), peso.y * cerca);
                mojada = smoothstep(0.56, 0.74, medio * 0.6 + grande * 0.5) * smoothstep(0.6, 0.35, mapa.b) * peso.y * cerca * (1.0 - talud) * (1.0 - 0.65 * _Guerra * (1.0 - _Lluvioso));
                color *= 1.0 - 0.42 * mojada;
                aspereza = lerp(aspereza, 0.5, mojada);
            }
            color *= (0.5 + i.color.a * 0.85) * (0.8 + medio * 0.28 + chico * 0.14) * (0.8 + 0.4 * tex2D(_Ruido, p.yx / 310.0).g);
            if (_Lluvioso > 0.0)
            {
                // Tierra empapada, más oscura; en lo llano, charcos donde el ruido hace hondonada.
                half charco = smoothstep(0.50, 0.66, medio * 0.6 + grande * 0.5) * saturate(cara.y * 8.0 - 7.0) * saturate(1.4 - lejos / 120.0);
                color *= 0.66 - 0.22 * charco;
                n = normalize(lerp(n, half3(0.0, 0.0, 1.0), 0.85 * charco));
                mojada = max(mojada, 0.25 + 0.75 * charco);
                aspereza = lerp(aspereza * 0.8, 0.14, charco);
            }
            half gris = dot(color, half3(0.3, 0.59, 0.11));
            half3 sobrio = lerp(color, half3(gris, gris, gris) * half3(1.04, 1.0, 0.9), 0.03) * lerp(half3(1.04, 1.0, 0.94), half3(0.88, 0.9, 0.9), grande);
            color = lerp(color, sobrio, _Aren);
            o.Albedo = color;
            o.Normal = n;
            o.Specular = aspereza;
            o.Gloss = 1.0;
            half3 vuelta = WorldNormalVector(i, n);
            o.Emission = color * ambiente(vuelta, unity_AmbientSky.rgb, unity_AmbientEquator.rgb, unity_AmbientGround.rgb);
            if (mojada > 0.01)
            {
                half3 mira = normalize(_WorldSpaceCameraPos - i.worldPos);
                o.Emission += aLineal(unity_AmbientSky.rgb) * 1.6 * (0.03 + (0.6 - 0.32 * _Lluvioso) * pow(1.0 - saturate(dot(mira, vuelta)), 5.0)) * mojada;
            }
            o.Alpha = i.sombraNube;
        }
        // </superficie>
        ENDCG
    }
    FallBack "Diffuse"
}
