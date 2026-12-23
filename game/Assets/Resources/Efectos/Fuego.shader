// Partículas de fuego y humo: sin luces, color por vértice. _Brillo 0 tapa lo de detrás (humo); 1 solo suma luz (fuego).
Shader "Frente1936/Fuego"
{
    Properties
    {
        _MainTex ("Textura", 2D) = "white" {}
        _Brillo ("Brillo", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float _Brillo;
            struct Entrada
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };
            struct Paso
            {
                float4 pos : SV_POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_FOG_COORDS(1)
            };
            Paso vert(Entrada v)
            {
                Paso o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.uv = v.uv;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }
            fixed4 frag(Paso i) : SV_Target
            {
                float4 t = tex2D(_MainTex, i.uv);
                float a = t.a * i.color.a;
                float4 c = float4(t.rgb * i.color.rgb * a, a * (1.0 - _Brillo));
                UNITY_APPLY_FOG_COLOR(i.fogCoord, c, unity_FogColor * c.a);
                return c;
            }
            ENDCG
        }
    }
    FallBack Off
}
