// Arroyo: agua somera y clara que corre por la grava. La coordenada x cruza el cauce (-1 a 1) y la y baja por él, en metros.
Shader "Frente1936/Agua"
{
    Properties
    {
        _Ruido ("Ruido", 2D) = "gray" {}
        _Ondas ("Ondas", 2D) = "bump" {}
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="AlphaTest+20" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "Luz.cginc"
            sampler2D _Ruido, _Ondas;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 mundo : TEXCOORD1; float ancho : TEXCOORD2; float2 baja : TEXCOORD3; };
            v2f vert(appdata_full v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.mundo = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.uv = v.texcoord.xy;
                o.ancho = v.color.a * 25.5;
                o.baja = v.color.rg * 2.0 - 1.0;
                return o;
            }
            half4 frag(v2f i) : SV_Target
            {
                float2 p = float2(i.uv.x * i.ancho, i.uv.y);
                float t = _Time.y;
                half2 a = tex2D(_Ondas, float2(p.x * 0.42, p.y * 0.2 - t * 0.21)).rg * 2.0 - 1.0;
                half2 b = tex2D(_Ondas, float2(p.x * 0.9 + 0.3, p.y * 0.47 - t * 0.33)).rg * 2.0 - 1.0;
                half2 onda = (a + b) * 0.32;
                // Las ondas van con la corriente: de ejes del cauce a ejes del mundo.
                half3 n = normalize(half3(onda.x * i.baja.y + onda.y * i.baja.x, 1.0, -onda.x * i.baja.x + onda.y * i.baja.y));
                float3 ojo = _WorldSpaceCameraPos - i.mundo;
                float lejos = length(ojo);
                half3 v = ojo / max(lejos, 0.001);
                half orilla = 1.0 - abs(i.uv.x);
                half fondo = saturate(orilla * i.ancho * 0.75);
                half roce = 0.03 + 0.97 * pow(1.0 - saturate(dot(n, v)), 5.0);
                half3 r = reflect(-v, n);
                half3 cielo = lerp(aLineal(unity_AmbientEquator.rgb), aLineal(unity_AmbientSky.rgb), saturate(r.y * 1.6)) * 1.7;
                half3 agua = lerp(half3(0.075, 0.08, 0.045), half3(0.018, 0.045, 0.036), fondo) * (0.6 + 1.6 * aLineal(unity_AmbientSky.rgb));
                half3 sol = aLineal(_LightColor0.rgb);
                half chispa = pow(saturate(dot(r, _WorldSpaceLightPos0.xyz)), 180.0) * 5.0;
                // Espuma donde corre sobre las piedras y en el borde.
                half grano = tex2D(_Ruido, float2(p.x * 0.5, p.y * 0.13 - t * 0.16)).r * tex2D(_Ruido, float2(p.x * 0.23, p.y * 0.31 - t * 0.27)).g;
                half espuma = saturate((grano - 0.36 + (1.0 - saturate(orilla * i.ancho * 2.2)) * 0.1) * 6.0) * saturate(1.2 - lejos / 90.0) * 0.55;
                half3 c = lerp(agua, cielo, roce) + sol * chispa;
                c = lerp(c, half3(0.62, 0.65, 0.63), espuma);
                float ancho = -1.0 / min(unity_FogParams.z, -0.00001), fin = unity_FogParams.w * ancho;
                half3 sale = brumaHacia(aGamma(c), i.mundo, _WorldSpaceCameraPos, unity_FogColor.rgb, _WorldSpaceLightPos0.xyz, fin - ancho, fin);
                half alfa = saturate(orilla * i.ancho * 3.0) * saturate(lerp(0.42, 0.9, fondo) + roce + espuma);
                return half4(sale, alfa);
            }
            ENDCG
        }
    }
}
