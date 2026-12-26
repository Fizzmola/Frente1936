// Lo que comparten la pasada de profundidad y la de color de Planta.shader: si se mueven o recortan distinto, parpadean.
#ifndef FRENTE_HOJA
#define FRENTE_HOJA
// El alfa del vértice dice cuánto se mueve: nada al pie, todo en la punta.
float3 mecida(float4 vertice, half suelta, out float3 pie)
{
    float3 w = mul(unity_ObjectToWorld, vertice).xyz, p = vertice.xyz;
    pie = mul(unity_ObjectToWorld, float4(0, 0, 0, 1)).xyz;
    if (_Alcance > 0) p *= saturate((_Alcance - distance(pie, _WorldSpaceCameraPos)) / (_Alcance * 0.3));
    float lento = sin(_Time.y * 1.1 + w.x * 0.21 + w.z * 0.17), vivo = sin(_Time.y * 3.7 + w.x * 1.9 + w.y * 1.3 + w.z * 2.3);
    return p + mul((float3x3)unity_WorldToObject, float3(0.8, 0.12, 0.5) * ((lento * 0.7 + vivo * 0.3) * _Viento * suelta));
}
half recorte(half a, float2 uv, float3 mundo)
{
    // De lejos, los niveles reducidos pierden cobertura: se compensa.
    float2 px = uv * _MainTex_TexelSize.zw;
    float nivel = max(0.0, 0.5 * log2(max(dot(ddx(px), ddx(px)), dot(ddy(px), ddy(px)))));
    a *= 1.0 + nivel * 0.25;
    a = saturate((a - _Corte) / max(fwidth(a), 0.001) + 0.5);
    // La hoja pegada al ojo se aparta: dentro de una mata tapaba toda la pantalla.
    a *= smoothstep(0.5, 1.25, distance(mundo, _WorldSpaceCameraPos));
    // La tarjeta que se ve de canto delata el truco: se desvanece. La hierba no, que se mira desde arriba.
    if (_Alcance <= 0)
    {
        half3 plano = normalize(cross(ddx(mundo), ddy(mundo)));
        a *= saturate(abs(dot(plano, normalize(mundo - _WorldSpaceCameraPos))) * 3.2 - 0.85);
    }
    else if (_Guerra > 0.0)
    {
        // En los v2 también la hierba: de canto parecía un rodillo tumbado.
        half3 plano = normalize(cross(ddx(mundo), ddy(mundo)));
        a *= saturate(abs(dot(plano, normalize(mundo - _WorldSpaceCameraPos))) * 4.0 - 0.9);
    }
    return a;
}
#ifdef FRENTE_TINTA
// Lo que es igual en toda la planta se calcula una vez por vértice. Cada una con su verde: del oscuro al pajizo; en alfa, si es ciruelo.
half4 tintaDe(float3 pie, half hierba)
{
    half q = tex2Dlod(_Ruido, float4(pie.xz / 19.0, 0.0, 0.0)).r;
    // La hierba lleva el mismo agostado que el suelo donde nace.
    half agostado = saturate(tex2Dlod(_Ruido, float4(pie.xz / 67.0, 0.0, 0.0)).r * 1.5 + tex2Dlod(_Ruido, float4(pie.xz / 13.0, 0.0, 0.0)).g * 0.6 - 0.62);
    q = lerp(q, agostado * 0.75 + 0.1, hierba);
    half r = frac(sin(dot(pie.xz, float2(12.99, 78.23))) * 437.5);
    half3 tono = lerp(half3(0.74, 0.9, 0.72), half3(1.24, 1.16, 0.84), saturate(q * 1.1 + r * 0.6 - 0.35));
    return half4(lerp(half3(1.0, 1.0, 1.0), tono, _Vario) * 1.25, _Granate.w * step(distance(pie.xz, _Granate.xy), _Granate.z));
}
#endif
#endif
