// Desgaste con motivo: churretes bajo balcones y alféizares, humedad al pie y tierra junto al muro. Oscurece lo que tiene debajo.
Shader "Frente1936/Mancha"
{
    Properties { _Ruido ("Ruido", 2D) = "gray" {} }
    SubShader
    {
        Tags { "Queue"="AlphaTest+10" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Blend DstColor Zero
            ZWrite Off
            Offset -1, -1
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _Ruido;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 w : TEXCOORD1; fixed4 color : COLOR; };
            v2f vert(appdata_full v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                o.w = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.color = v.color;
                return o;
            }
            fixed4 frag(v2f i) : SV_Target
            {
                float largo = i.w.x + i.w.z;
                half lado = smoothstep(0.0, 0.16, i.uv.x) * smoothstep(1.0, 0.84, i.uv.x), k;
                if (i.color.a > 0.5)
                {
                    // Agua que baja: hilos que nacen arriba y se agotan a distinta altura.
                    half hilo = tex2D(_Ruido, float2(largo * 1.7, i.w.y * 0.045)).g, ancho = tex2D(_Ruido, float2(largo * 0.45, i.w.y * 0.02 + 0.3)).r;
                    k = saturate((i.uv.y - 1.0) + hilo * 0.9 + ancho * 0.75) * smoothstep(0.0, 0.35, i.uv.y) * lado * 1.1;
                }
                else
                {
                    // Humedad y tierra: borde alto irregular, más fuerte abajo.
                    half borde = tex2D(_Ruido, float2(largo, i.w.y + i.w.z) * 0.33).r * 0.7 + tex2D(_Ruido, i.w.zx * 1.1).g * 0.45;
                    k = saturate((1.0 - i.uv.y) * 1.5 - borde) * lado * 1.35;
                }
                k *= saturate(1.0 - distance(i.w, _WorldSpaceCameraPos) / 90.0);
                return fixed4(lerp(half3(1, 1, 1), i.color.rgb, saturate(k)), 1);
            }
            ENDCG
        }
    }
}
