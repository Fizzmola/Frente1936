// Cristal de ventana: interior oscuro y reflejo del cielo según el ángulo.
Shader "Frente1936/Cristal"
{
    Properties { _Ruido ("Ruido", 2D) = "gray" {} }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Lambert addshadow exclude_path:deferred exclude_path:prepass nolightmap
        #pragma target 3.0
        sampler2D _Ruido, _VidrioCielo;
        half _Guerra;
        struct Input { fixed4 color : COLOR; float3 worldPos; float3 worldNormal; float3 viewDir; };
        void surf(Input i, inout SurfaceOutput o)
        {
            float3 v = normalize(i.worldPos - _WorldSpaceCameraPos), n = normalize(i.worldNormal);
            // Cada hoja está un pelo torcida y el vidrio antiguo hace aguas.
            half2 q = tex2D(_Ruido, floor(i.worldPos.xz * 0.9 + i.worldPos.y * 0.31) * 0.137).rg - 0.5;
            half2 wave = tex2D(_Ruido, float2(i.worldPos.x + i.worldPos.z, i.worldPos.y) * 0.21).bg - 0.5;
            n = normalize(n + float3(q.x + wave.x * 0.35, q.y * 0.6 + wave.y * 0.35, q.x) * 0.22);
            float3 r = reflect(v, n);
            half3 sky = lerp(half3(0.36, 0.33, 0.29), lerp(unity_FogColor.rgb, half3(0.36, 0.52, 0.76), saturate(r.y * 1.6)), smoothstep(0.1, 0.62, r.y));
            if (_Guerra > 0.0 && r.y > 0.0)
            {
                // v2: en el vidrio se ven las nubes de verdad.
                half3 nubes = tex2Dlod(_VidrioCielo, float4(atan2(r.x, r.z) * 0.1591549, 0.1 + 0.9 * saturate(asin(saturate(r.y)) * 0.6366198), 0, 2)).rgb;
                sky *= lerp(1.0, saturate(dot(nubes, half3(0.3, 0.59, 0.11)) * 2.2 - 0.75) * 1.5 + 0.35, smoothstep(0.05, 0.3, r.y));
            }
            half f = 0.2 + 0.7 * pow(1 - saturate(dot(-v, n)), 3);
            o.Albedo = i.color.rgb * 0.7 + half3(0.03, 0.03, 0.03) * wave.x;
            o.Emission = sky * f + pow(saturate(dot(r, _WorldSpaceLightPos0.xyz)), 260) * 1.5;
            // Vidrio visto desde dentro (color claro): la claridad de la calle.
            o.Emission = lerp(o.Emission, unity_FogColor.rgb * (0.85 + wave.x * 0.3), step(0.5, i.color.b));
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
