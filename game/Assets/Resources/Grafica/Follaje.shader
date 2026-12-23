// Hojas y hierba: tarjetas recortadas a dos caras, mecidas por el viento y algo translúcidas.
Shader "Frente1936/Follaje"
{
    Properties
    {
        _MainTex ("Hojas", 2D) = "white" {}
        _Viento ("Viento", Float) = 0.07
        _Corte ("Corte", Float) = 0.4
    }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        Cull Off
        AlphaToMask On
        CGPROGRAM
        #pragma surface surf Hoja vertex:mecer addshadow keepalpha exclude_path:deferred exclude_path:prepass nolightmap
        #pragma target 3.0
        sampler2D _MainTex;
        float4 _MainTex_TexelSize;
        half _Viento, _Corte;
        struct Input
        {
            float2 uv_MainTex;
            fixed4 color : COLOR;
        };
        half4 LightingHoja(SurfaceOutput s, half3 lightDir, half3 viewDir, half atten)
        {
            half d = saturate(dot(s.Normal, lightDir) * 0.65 + 0.35);
            half through = pow(saturate(dot(-viewDir, lightDir)), 3) * 0.45;
            return half4(s.Albedo * _LightColor0.rgb * (d + through) * atten, s.Alpha);
        }
        // El alfa del vértice dice cuánto se mueve: nada al pie, todo en la punta.
        void mecer(inout appdata_full v)
        {
            float3 w = mul(unity_ObjectToWorld, v.vertex).xyz;
            float slow = sin(_Time.y * 1.1 + w.x * 0.21 + w.z * 0.17), quick = sin(_Time.y * 3.7 + w.x * 1.9 + w.y * 1.3 + w.z * 2.3);
            v.vertex.xyz += float3(0.8, 0.12, 0.5) * ((slow * 0.7 + quick * 0.3) * _Viento * v.color.a);
        }
        void surf(Input i, inout SurfaceOutput o)
        {
            fixed4 t = tex2D(_MainTex, i.uv_MainTex);
            // De lejos, los niveles reducidos pierden cobertura: se compensa.
            float2 px = i.uv_MainTex * _MainTex_TexelSize.zw;
            float mip = max(0, 0.5 * log2(max(dot(ddx(px), ddx(px)), dot(ddy(px), ddy(px)))));
            half a = t.a * (1 + mip * 0.28);
            a = saturate((a - _Corte) / max(fwidth(a), 0.001) + 0.5);
            clip(a - 0.3);
            o.Albedo = t.rgb * i.color.rgb;
            // La luz del cielo se cuela entre las hojas: por dentro la copa no es negra.
            o.Emission = o.Albedo * unity_AmbientSky.rgb * 0.28;
            o.Alpha = a;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
