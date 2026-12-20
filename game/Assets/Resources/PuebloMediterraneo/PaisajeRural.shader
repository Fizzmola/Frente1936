Shader "Frente1936/Paisaje Rural"
{
    Properties { _MainTex ("Textura", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 150
        CGPROGRAM
        #pragma surface surf Lambert addshadow
        sampler2D _MainTex;
        struct Input
        {
            float2 uv_MainTex;
            fixed4 color : COLOR;
        };
        void surf(Input data, inout SurfaceOutput output)
        {
            output.Albedo = tex2D(_MainTex, data.uv_MainTex).rgb * data.color.rgb;
            output.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
