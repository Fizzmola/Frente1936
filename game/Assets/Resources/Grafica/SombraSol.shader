// Sombra del sol con penumbra: nítida donde el objeto toca el suelo y más blanda cuanto más lejos cae.
// Sustituye al filtro de Unity (Internal-ScreenSpaceShadows). Busca primero qué tapa el sol y a qué distancia,
// y abre el filtro según eso. Obra propia; sigue las variables que Unity documenta en UnityShaderVariables.cginc.
Shader "Hidden/Frente/SombraSol"
{
    Properties { _ShadowMapTexture ("", any) = "" {} }
    CGINCLUDE
    #include "UnityCG.cginc"
    #include "UnityShadowLibrary.cginc"
    #pragma target 5.0

    Texture2D _ShadowMapTexture;
    SamplerComparisonState sampler_ShadowMapTexture;
    SamplerState sombra_point_clamp_sampler;
    float4 _ShadowMapTexture_TexelSize;
    UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);

    struct Entra { float4 vertex : POSITION; float2 texcoord : TEXCOORD0; float3 ray : TEXCOORD1; };
    struct Pasa { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 ray : TEXCOORD1; };

    Pasa vert(Entra v)
    {
        Pasa o;
        o.pos = UnityObjectToClipPos(v.vertex);
        o.uv = v.texcoord;
        o.ray = v.ray;
        return o;
    }

    fixed4 Sombra(float3 vista, float2 pixel, bool blanda)
    {
        float4 mundo = mul(unity_CameraToWorld, float4(vista, 1.0));
        #if defined(SHADOWS_SPLIT_SPHERES)
        float3 d0 = mundo.xyz - unity_ShadowSplitSpheres[0].xyz, d1 = mundo.xyz - unity_ShadowSplitSpheres[1].xyz, d2 = mundo.xyz - unity_ShadowSplitSpheres[2].xyz, d3 = mundo.xyz - unity_ShadowSplitSpheres[3].xyz;
        float4 tramo = float4(float4(dot(d0, d0), dot(d1, d1), dot(d2, d2), dot(d3, d3)) < unity_ShadowSplitSqRadii);
        tramo.yzw = saturate(tramo.yzw - tramo.xyz);
        #else
        float4 tramo = float4(vista.z >= _LightSplitsNear) * float4(vista.z < _LightSplitsFar);
        #endif
        if (dot(tramo, 1.0) < 0.5) return 1.0;
        int c = (int)dot(tramo, float4(0, 1, 2, 3));
        float4x4 a = unity_WorldToShadow[c];
        float3 s = mul(a, mundo).xyz;
        #if defined(UNITY_REVERSED_Z)
        float signo = 1.0;
        #else
        float signo = -1.0;
        #endif
        if (!blanda) return lerp(_LightShadowData.r, 1.0, _ShadowMapTexture.SampleCmpLevelZero(sampler_ShadowMapTexture, s.xy, s.z));
        float porMetro = length(a[0].xyz), fondo = length(a[2].xyz), texel = _ShadowMapTexture_TexelSize.x;
        // Cada píxel gira su rosa de muestras; el dibujo del giro es fino y no parpadea al quedarse quieto.
        float giro = frac(52.9829189 * frac(dot(floor(pixel), float2(0.06711056, 0.00583715)))) * 6.2831853;
        float busca = clamp(0.26 * porMetro, 1.5 * texel, 14.0 * texel), tapan = 0.0, suma = 0.0;
        for (int i = 0; i < 8; i++)
        {
            float t = giro + i * 2.39996323, r = sqrt((i + 0.5) / 8.0) * busca;
            float z = _ShadowMapTexture.SampleLevel(sombra_point_clamp_sampler, s.xy + float2(cos(t), sin(t)) * r, 0).r;
            float encima = (z - s.z) * signo - r / porMetro * fondo * 0.35;
            if (encima > 0.0) { tapan += 1.0; suma += encima; }
        }
        // Nada cerca lo tapa: a pleno sol, sin gastar más.
        if (tapan < 0.5) return 1.0;
        float lejos = suma / tapan / fondo;
        float radio = clamp(lejos * 0.026 * porMetro, 1.1 * texel, busca), luz = 0.0;
        for (int k = 0; k < 14; k++)
        {
            float t = giro + k * 2.39996323, r = sqrt((k + 0.5) / 14.0) * radio;
            luz += _ShadowMapTexture.SampleCmpLevelZero(sampler_ShadowMapTexture, s.xy + float2(cos(t), sin(t)) * r, s.z + signo * r / porMetro * fondo * 0.35);
        }
        return lerp(_LightShadowData.r, 1.0, luz / 14.0);
    }

    float3 PorRayo(Pasa i)
    {
        float z = SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, i.uv);
        return i.ray * Linear01Depth(z);
    }

    float3 PorInversa(Pasa i)
    {
        float z = SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, i.uv);
        #if defined(UNITY_REVERSED_Z)
        z = 1.0 - z;
        #endif
        float4 v = mul(unity_CameraInvProjection, float4(i.uv * 2.0 - 1.0, z * 2.0 - 1.0, 1.0));
        v.xyz /= v.w;
        v.z *= -1.0;
        return v.xyz;
    }
    fixed4 durA(Pasa i) : SV_Target { return Sombra(PorRayo(i), i.pos.xy, false); }
    fixed4 durB(Pasa i) : SV_Target { return Sombra(PorInversa(i), i.pos.xy, false); }
    fixed4 blaA(Pasa i) : SV_Target { return Sombra(PorRayo(i), i.pos.xy, true); }
    fixed4 blaB(Pasa i) : SV_Target { return Sombra(PorInversa(i), i.pos.xy, true); }
    ENDCG

    SubShader
    {
        Tags { "ShadowmapFilter" = "HardShadow" }
        Pass { ZWrite Off ZTest Always Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment durA
            #pragma multi_compile_shadowcollector
            ENDCG }
    }
    SubShader
    {
        Tags { "ShadowmapFilter" = "HardShadow_FORCE_INV_PROJECTION_IN_PS" }
        Pass { ZWrite Off ZTest Always Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment durB
            #pragma multi_compile_shadowcollector
            ENDCG }
    }
    SubShader
    {
        Tags { "ShadowmapFilter" = "PCF_SOFT" }
        Pass { ZWrite Off ZTest Always Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment blaA
            #pragma multi_compile_shadowcollector
            ENDCG }
    }
    SubShader
    {
        Tags { "ShadowmapFilter" = "PCF_SOFT_FORCE_INV_PROJECTION_IN_PS" }
        Pass { ZWrite Off ZTest Always Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment blaB
            #pragma multi_compile_shadowcollector
            ENDCG }
    }
}
