// Retrata un árbol de frente para el atlas de los lejanos: color en un lienzo y dirección de la hoja en otro.
Shader "Frente1936/Horno"
{
    Properties { _MainTex ("Foto", 2D) = "white" {} }
    SubShader
    {
        Pass
        {
            Cull Off ZWrite On ZTest LEqual
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _Celda, _Caja;
            float _Giro, _Corte;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 n : TEXCOORD1; float2 dentro : TEXCOORD2; half4 color : COLOR; };
            v2f vert(appdata_full v)
            {
                v2f o;
                float s = sin(_Giro), c = cos(_Giro);
                float2 q = float2(dot(v.vertex.xz, float2(-c, s)) / _Caja.x * 0.5 + 0.5, (v.vertex.y - _Caja.y) / (_Caja.z - _Caja.y));
                o.dentro = q;
                q = (_Celda.xy + q) * _Celda.zw * 2.0 - 1.0;
                float cerca = dot(v.vertex.xz, float2(s, c)) / _Caja.x * 0.45 + 0.5;
                #if UNITY_REVERSED_Z
                o.pos = float4(q, cerca, 1.0);
                #else
                o.pos = float4(q, 1.0 - cerca, 1.0);
                #endif
                #if UNITY_UV_STARTS_AT_TOP
                o.pos.y = -o.pos.y;
                #endif
                o.uv = v.texcoord;
                o.n = v.normal;
                o.color = v.color;
                return o;
            }
            struct dos { half4 color : SV_Target0; half4 n : SV_Target1; };
            dos frag(v2f i)
            {
                half4 t = tex2D(_MainTex, i.uv);
                clip(t.a - _Corte);
                // Lo que se hunde en tierra o se sale de su casilla no mancha la de al lado.
                clip(min(min(i.dentro.x, 1.0 - i.dentro.x), min(i.dentro.y, 1.0 - i.dentro.y)) - 0.004);
                dos r;
                r.color = half4(t.rgb * i.color.rgb, 1.0);
                r.n = half4(normalize(i.n) * 0.5 + 0.5, 1.0);
                return r;
            }
            ENDCG
        }
    }
}
