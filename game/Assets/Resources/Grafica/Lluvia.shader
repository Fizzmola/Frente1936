// Gotas: rayas finas y translúcidas que se apagan muy cerca y muy lejos de la cámara.
Shader "Frente1936/Lluvia"
{
    SubShader
    {
        Tags { "Queue"="Transparent+20" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct v2f { float4 pos : SV_POSITION; half a : TEXCOORD0; };
            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                float d = -UnityObjectToViewPos(v.vertex).z;
                o.a = saturate((d - 0.6) * 0.8) * saturate((19 - d) * 0.12) * 0.3;
                return o;
            }
            half4 frag(v2f i) : SV_Target { return half4(lerp(unity_FogColor.rgb, half3(1, 1, 1), 0.45), i.a); }
            ENDCG
        }
    }
}
