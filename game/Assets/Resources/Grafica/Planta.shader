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
        [HideInInspector] _Escribe ("Escribe profundidad al dar color", Float) = 0
        _Vario ("Cuánto cambia de una planta a otra", Float) = 1
        _Aren ("Tono sobrio de Arén", Float) = 0
        _Granate ("Ciruelos de la plaza: x, z, radio y cuánto", Vector) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        Cull Off
        AlphaToMask On
        // Primero solo la profundidad, barata. Después cada píxel se ilumina una vez, no una por cada hoja que lo tapa.
        Pass
        {
            Tags { "LightMode"="Always" }
            ZWrite On
            ColorMask 0
            Offset 1, 1
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _MainTex_ST, _MainTex_TexelSize;
            half _Viento, _Corte, _Alcance, _Guerra;
            #include "Hoja.cginc"
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 mundo : TEXCOORD1; };
            v2f vert(appdata_full v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                float3 pie;
                v.vertex.xyz = mecida(v.vertex, v.color.a, pie);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.texcoord, _MainTex);
                o.mundo = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }
            half4 frag(v2f i) : SV_Target
            {
                half a = recorte(tex2D(_MainTex, i.uv).a, i.uv, i.mundo);
                clip(a - 0.3);
                return half4(0, 0, 0, a);
            }
            ENDCG
        }
        ZWrite [_Escribe]
        CGPROGRAM
        #pragma surface surf Hoja vertex:mecer finalcolor:sale addshadow keepalpha noambient nolightmap exclude_path:deferred exclude_path:prepass nofog
        #pragma target 3.0
        #include "Luz.cginc"
        sampler2D _MainTex, _Ruido;
        float4 _MainTex_TexelSize;
        half _Viento, _Corte, _Alcance, _Vario, _Aren;
        float4 _Granate;
        #define FRENTE_TINTA
        #include "Hoja.cginc"
        struct Input
        {
            float2 uv_MainTex;
            float4 color : COLOR;
            float3 worldPos;
            half4 tinta;
            half sombraNube;
        };
        half4 LightingHoja(SurfaceOutput s, half3 lightDir, half3 viewDir, half atten)
        {
            half3 sol = aLineal(_LightColor0.rgb) * 2.1 * atten * s.Specular;
            half d = saturate(dot(s.Normal, lightDir) * 0.75 + 0.25);
            half tras = pow(saturate(dot(-viewDir, lightDir)), 4.0) * 0.8 + 0.12;
            return half4(s.Albedo * sol * d + s.Albedo * half3(1.0, 1.08, 0.5) * sol * tras * s.Gloss, s.Alpha);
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
        void mecer(inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            float3 pie;
            v.vertex.xyz = mecida(v.vertex, v.color.a, pie);
            o.tinta = tintaDe(pie, step(0.001, _Alcance));
            // Cada rama con su luz: sin esto la copa es una bola de un solo verde.
            float3 w = mul(unity_ObjectToWorld, v.vertex).xyz;
            o.tinta.rgb *= lerp(1.0, lerp(0.55, 1.45, smoothstep(0.25, 0.75, tex2Dlod(_Ruido, float4(w.xz / 5.3 + w.y / 4.1, 0.0, 1.0)).r)), step(_Alcance, 0.0));
            o.sombraNube = nube(w);
        }
        // <superficie>
        void surf(Input i, inout SurfaceOutput o)
        {
            float4 t = tex2D(_MainTex, i.uv_MainTex);
            half a = recorte(t.a, i.uv_MainTex, i.worldPos);
            clip(a - 0.3);
            half3 color = aLineal(t.rgb) * aLineal(saturate(i.color.rgb)) * i.tinta.rgb;
            half3 dentro = lerp(half3(1.0, 1.0, 1.0), aLineal(saturate(i.color.rgb)), 0.62);
            half hierba = step(0.001, _Alcance);
            // v2: el fondo de la copa se ve verde oscuro, no negro; y la hierba, menos amarilla, para que case con el suelo.
            color = lerp(color, aLineal(t.rgb) * dentro * i.tinta.rgb * half3(0.90, 0.84, 0.86), _Guerra * (1.0 - hierba));
            half gris = dot(color, half3(0.3, 0.59, 0.11));
            // Encina, chopo y almendro de secano: verde apagado y algo gris, no amarillo limón.
            color = lerp(color, lerp(half3(gris, gris, gris), color, 0.66) * half3(0.76, 0.84, 0.80), _Guerra * (1.0 - hierba));
            color = lerp(color, lerp(half3(gris, gris, gris), color, 0.80) * half3(0.90, 0.82, 0.60), _Guerra * hierba);
            color = lerp(color, half3(gris, gris, gris) * half3(1.08, 1.0, 0.8), 0.17 * _Aren);
            color = lerp(color, dot(color, half3(0.3, 0.59, 0.11)) * half3(1.35, 0.5, 0.5), i.tinta.a);
            // Lo de dentro de la copa recibe menos sol que la punta.
            color *= lerp(0.84, 1.05, i.color.g);
            o.Albedo = color;
            o.Gloss = 0.5 + 0.1 * _Guerra;
            o.Emission = color * i.color.g * ambiente(half3(0.0, 0.55, 0.0), unity_AmbientSky.rgb, unity_AmbientEquator.rgb, unity_AmbientGround.rgb) * (1.35 + 0.35 * _Aren + 1.1 * _Guerra);
            o.Specular = i.sombraNube;
            o.Alpha = a;
        }
        // </superficie>
        ENDCG
    }
    FallBack "Diffuse"
}
