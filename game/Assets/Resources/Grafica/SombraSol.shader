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

    // Las dos rosas, en espiral: posición y distancia de cada muestra para radio 1. El giro de cada píxel se aplica aparte.
    static const float2 BUSCA[8] = { float2(0.2500000, 0.0000000), float2(-0.3192901, 0.2924959), float2(0.0488725, -0.5568765), float2(0.4024445, 0.5249176), float2(-0.7385351, -0.1306365), float2(0.6996049, -0.4450314), float2(-0.2340042, 0.8704838), float2(-0.4462713, -0.8592682) };
    static const float BUSCA_R[8] = { 0.2500000, 0.4330127, 0.5590170, 0.6614378, 0.7500000, 0.8291562, 0.9013878, 0.9682458 };
    static const float2 FILTRA[14] = { float2(0.1889822, 0.0000000), float2(-0.2413606, 0.2211061), float2(0.0369441, -0.4209591), float2(0.3042194, 0.3968004), float2(-0.5582801, -0.0987519), float2(0.5288516, -0.3364121), float2(-0.1768905, 0.6580239), float2(-0.3373494, -0.6495457), float2(0.7319133, 0.2672935), float2(-0.7614338, 0.3143088), float2(0.3670614, -0.7843889), float2(0.2712490, 0.8647847), float2(-0.8175477, -0.4737856), float2(0.9590766, -0.2108503) };
    static const float FILTRA_R[14] = { 0.1889822, 0.3273268, 0.4225771, 0.5000000, 0.5669467, 0.6267832, 0.6813851, 0.7319251, 0.7791937, 0.8237545, 0.8660254, 0.9063270, 0.9449112, 0.9819805 };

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
        float2 vuelta;
        sincos(giro, vuelta.y, vuelta.x);
        float porHondo = fondo * 0.35 / porMetro;
        float busca = clamp(0.26 * porMetro, 1.5 * texel, 14.0 * texel), tapan = 0.0, suma = 0.0;
        for (int i = 0; i < 8; i++)
        {
            float2 p = float2(BUSCA[i].x * vuelta.x - BUSCA[i].y * vuelta.y, BUSCA[i].x * vuelta.y + BUSCA[i].y * vuelta.x) * busca;
            float z = _ShadowMapTexture.SampleLevel(sombra_point_clamp_sampler, s.xy + p, 0).r;
            float encima = (z - s.z) * signo - BUSCA_R[i] * busca * porHondo;
            if (encima > 0.0) { tapan += 1.0; suma += encima; }
        }
        // Nada cerca lo tapa: a pleno sol, sin gastar más.
        if (tapan < 0.5) return 1.0;
        float lejos = suma / tapan / fondo;
        float radio = clamp(lejos * 0.026 * porMetro, 1.1 * texel, busca), luz = 0.0;
        for (int k = 0; k < 14; k++)
        {
            float2 p = float2(FILTRA[k].x * vuelta.x - FILTRA[k].y * vuelta.y, FILTRA[k].x * vuelta.y + FILTRA[k].y * vuelta.x) * radio;
            luz += _ShadowMapTexture.SampleCmpLevelZero(sampler_ShadowMapTexture, s.xy + p, s.z + signo * FILTRA_R[k] * radio * porHondo);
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
