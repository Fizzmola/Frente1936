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
            half _Nubes, _Aren;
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
                half gris = dot(c, half3(0.3, 0.59, 0.11));
                c = lerp(c, half3(gris, gris, gris) * half3(1.02, 1.0, 0.97), 0.1 * _Aren);
                return half4(c, 1);
            }
            ENDCG
        }
    }
}
