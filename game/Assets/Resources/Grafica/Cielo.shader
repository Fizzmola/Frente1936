// Cielo con nubes. El horizonte toma el color de la bruma para que los montes se fundan.
Shader "Frente1936/Cielo"
{
    Properties
    {
        _Ruido ("Ruido", 2D) = "gray" {}
        _GroundColor ("Horizonte", Color) = (0.74, 0.77, 0.79, 1)
        _Alto ("Cenit", Color) = (0.31, 0.49, 0.74, 1)
        _Nubes ("Nubes", Float) = 0.56
        _Aren ("Tono sobrio de Arén", Float) = 0
        _Tinte ("Hora y tiempo", Color) = (1, 1, 1, 1)
        _Noche ("Estrellas", Float) = 0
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
            half4 _GroundColor, _Alto, _Tinte;
            half _Nubes, _Aren, _Noche;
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
                    float2 p = d.xz / (d.y + 0.13) + _Time.y * float2(0.0022, 0.0012);
                    half a = capa(p), b = capa(p + sun.xz * 0.16);
                    half cover = smoothstep(1 - _Nubes, 1.22 - _Nubes, a) * smoothstep(0.02, 0.2, d.y);
                    half light = saturate(0.72 + (a - b) * 3.2);
                    half3 cloud = lerp(half3(0.62, 0.67, 0.75), half3(1.02, 1, 0.96), light) + pow(s, 5) * 0.12;
                    c = lerp(c, cloud, cover * 0.88);
                }
                c += half3(1, 0.93, 0.8) * smoothstep(0.99955, 0.9998, s) * 2.5;
                half gris = dot(c, half3(0.3, 0.59, 0.11));
                c = lerp(c, half3(gris, gris, gris) * half3(1.02, 1.0, 0.97), 0.3 * _Aren);
                c = lerp(_GroundColor.rgb, c * _Tinte.rgb, saturate(up * 6 + step(0.999, _Tinte.r)));
                if (_Noche > 0.5 && d.y > 0.02)
                {
                    float2 q = floor(d.xz / (d.y + 0.35) * 420);
                    half star = frac(sin(dot(q, float2(12.9898, 78.233))) * 43758.5453);
                    c += step(0.9982, star) * saturate(d.y * 3) * 0.55 * (1 - saturate(capa(d.xz / (d.y + 0.13)) * 1.6 - 0.4));
                }
                return half4(c, 1);
            }
            ENDCG
        }
    }
}
