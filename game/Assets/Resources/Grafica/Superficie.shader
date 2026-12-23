// Muros, tejados y suelos del pueblo real: relieve, manchas grandes que rompen la repetición y brillo leve.
Shader "Frente1936/Superficie"
{
    Properties
    {
        _MainTex ("Textura", 2D) = "white" {}
        _Normales ("Relieve", 2D) = "bump" {}
        _Ruido ("Ruido", 2D) = "gray" {}
        _Relieve ("Fuerza del relieve", Float) = 1.6
        _Manchas ("Manchas", Float) = 1
        _Brillo ("Brillo", Float) = 0.1
        _Pulido ("Pulido", Float) = 0.25
        _Detalle ("Repetición de cerca", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200
        CGPROGRAM
        #pragma surface surf Piedra addshadow exclude_path:deferred exclude_path:prepass nolightmap
        #pragma target 3.0
        sampler2D _MainTex, _Normales, _Ruido;
        half _Relieve, _Manchas, _Brillo, _Pulido, _Detalle;
        struct Input
        {
            float2 uv_MainTex;
            fixed4 color : COLOR;
            float3 worldPos;
            float3 worldNormal;
            INTERNAL_DATA
        };
        half4 LightingPiedra(SurfaceOutput s, half3 lightDir, half3 viewDir, half atten)
        {
            half d = saturate(dot(s.Normal, lightDir));
            half h = saturate(dot(s.Normal, normalize(lightDir + viewDir)));
            half g = pow(h, s.Specular * 96 + 4) * s.Gloss * d;
            return half4((s.Albedo * d + g) * _LightColor0.rgb * atten, 1);
        }
        void surf(Input i, inout SurfaceOutput o)
        {
            half3 t = tex2D(_MainTex, i.uv_MainTex).rgb;
            half3 n = tex2D(_Normales, i.uv_MainTex).rgb * 2 - 1;
            if (_Detalle > 0)
            {
                // Suelos: la misma textura más pequeña da grano a los pies y se funde a lo lejos.
                half3 fine = tex2D(_MainTex, i.uv_MainTex * _Detalle + 0.37).rgb, mean = tex2Dlod(_MainTex, float4(0.5, 0.5, 0, 9)).rgb;
                half close = saturate(1.2 - distance(i.worldPos, _WorldSpaceCameraPos) / 60);
                t *= lerp(half3(1, 1, 1), fine / max(mean, 0.05), 0.75 * close);
                n.xy += (tex2D(_Normales, i.uv_MainTex * _Detalle + 0.37).rg * 2 - 1) * 1.4 * close;
            }
            n.xy *= _Relieve;
            float3 w = i.worldPos;
            half wall = 1 - abs(WorldNormalVector(i, half3(0, 0, 1)).y);
            float2 p = lerp(w.xz, float2(w.x + w.z, w.y), step(0.5, wall));
            half far = tex2D(_Ruido, p / 23).r, near = tex2D(_Ruido, p / 5.7).g;
            // Churretes: en los muros, el mismo ruido muy estirado hacia abajo.
            half drip = tex2D(_Ruido, float2(p.x / 6, p.y / 55)).g;
            half stain = lerp(1, 0.72 + far * 0.36 + near * 0.2, _Manchas) * lerp(1, 0.82 + drip * 0.36, wall * _Manchas);
            o.Albedo = t * i.color.rgb * stain;
            o.Normal = normalize(n);
            o.Gloss = _Brillo * (0.5 + near) * dot(t, half3(0.6, 0.6, 0.6));
            o.Specular = _Pulido;
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
