// Cielo con nubes. El horizonte toma el color de la bruma para que los montes se fundan.
Shader "Frente1936/Cielo"
{
    Properties
    {
        _Ruido ("Ruido", 2D) = "gray" {}
        _GroundColor ("Horizonte", Color) = (0.74, 0.77, 0.79, 1)
        _Alto ("Cenit", Color) = (0.31, 0.49, 0.74, 1)
        _Nubes ("Nubes", Float) = 0.48
        _Aren ("Tono sobrio de Arén", Float) = 0
        _Tono ("Tono del clima", Color) = (1, 1, 1, 1)
        _Estrellas ("Estrellas", Float) = 0
        _Cubierto ("Cielo cerrado", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _Ruido;
            half4 _Nublado;
            half4 _GroundColor, _Alto;
            half4 _Tono;
            half _Nubes, _Aren, _Estrellas, _Cubierto;
            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };
            v2f vert(appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.dir = v.vertex.xyz; return o; }
            half capa(float2 p) { return tex2Dlod(_Ruido, float4(p * 0.11, 0, 1)).r * 0.62 + tex2Dlod(_Ruido, float4(p * 0.43 + 0.3, 0, 1)).r * 0.26 + tex2Dlod(_Ruido, float4(p * 1.7, 0, 0)).g * 0.12; }
            half4 frag(v2f i) : SV_Target
            {
                float3 d = normalize(i.dir), sun = _WorldSpaceLightPos0.xyz;
                half up = saturate(d.y), s = saturate(dot(d, sun));
                half3 c = lerp(_GroundColor.rgb, lerp(half3(0.6, 0.73, 0.87), _Alto.rgb, saturate(up * 1.7)), 1 - pow(1 - up, 5));
                c += half3(1, 0.86, 0.62) * (pow(s, 7) * 0.13 + pow(s, 90) * 0.3);
                if (d.y > 0.01)
                {
                    float2 p = d.xz / (d.y + 0.13) + _WorldSpaceCameraPos.xz / 380.0 + _Time.y * float2(0.0022, 0.0012) * max(_Nublado.z, 1);
                    half a = capa(p);
                    half cover = smoothstep(1 - _Nubes, 1.22 - _Nubes, a) * smoothstep(0.02, 0.2, d.y);
                    if (cover > 0.001)
                    {
                    half b = capa(p + sun.xz * 0.16);
                    // Rizos finos en el borde; panza gris donde hay más grueso y filo encendido cerca del sol.
                    half fino = tex2Dlod(_Ruido, float4(p * 3.9 + 0.17, 0, 0)).r;
                    cover = saturate(cover - (1 - cover) * (fino - 0.3) * 0.6);
                    half light = saturate(0.74 + (a - b) * 4.2 - smoothstep(0.5, 1, cover) * 0.16 * (0.5 + fino));
                    half3 cloud = lerp(half3(0.55, 0.61, 0.70), half3(1.12, 1.08, 1.02), light) + pow(s, 5) * (1 - cover * 0.6) * half3(0.55, 0.46, 0.32);
                    c = lerp(c, cloud, cover * 0.94);
                    }
                }
                c += half3(1, 0.93, 0.8) * smoothstep(0.99955, 0.9998, s) * 2.5;
                // El horizonte ya trae el color de la bruma: solo se tiñe lo que está por encima.
                c = lerp(c, c * _Tono.rgb, saturate(up * 6));
                if (_Cubierto > 0)
                {
                    // Techo de nubes sin huecos: panzas anchas que apenas se distinguen y se funden con la bruma abajo.
                    float2 q = d.xz / (max(d.y, 0) + 0.32) * 0.75 + _Time.y * float2(0.004, 0.002);
                    half panza = capa(q) * 0.65 + tex2Dlod(_Ruido, float4(q * 0.9 + 0.37, 0, 1)).r * 0.35;
                    half3 techo = _Tono.rgb * lerp(0.74, 1.12, smoothstep(0.25, 0.75, panza));
                    c = lerp(c, lerp(c, techo, saturate(up * 3.5)), _Cubierto);
                    c = lerp(c, unity_FogColor.rgb, saturate(1 - up * 5) * _Cubierto);
                }
                if (_Estrellas > 0 && d.y > 0.02)
                {
                    float2 q = d.xz / (d.y + 0.35) * 90;
                    float2 id = floor(q), en = frac(q) - 0.5;
                    float azar = frac(sin(dot(id, float2(12.9898, 78.233))) * 43758.5453);
                    c += step(0.985, azar) * saturate(1 - length(en) * 5) * saturate(d.y * 5) * 0.75 * _Estrellas * saturate(1 - dot(c, half3(1, 1, 1)) * 0.9);
                }
                half gris = dot(c, half3(0.3, 0.59, 0.11));
                c = lerp(c, half3(gris, gris, gris) * half3(1.02, 1.0, 0.97), 0.1 * _Aren);
                return half4(c, 1);
            }
            ENDCG
        }
    }
}
