Shader "Frente1936/Paisaje Rural"
{
    Properties { _MainTex ("Textura", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 150
        CGPROGRAM
        #pragma surface surf Lambert addshadow
        #pragma target 3.0
        #pragma multi_compile _ HOYOS
        #include "../Grafica/Hoyos.cginc"
        sampler2D _MainTex;
        struct Input
        {
            float2 uv_MainTex;
            fixed4 color : COLOR;
            float3 worldPos;
            float3 worldNormal;
        };
        void surf(Input data, inout SurfaceOutput output)
        {
            #ifdef HOYOS
            abreHoyo(data.worldPos, data.worldNormal.y);
            #endif
            output.Albedo = tex2D(_MainTex, data.uv_MainTex).rgb * data.color.rgb;
            output.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
