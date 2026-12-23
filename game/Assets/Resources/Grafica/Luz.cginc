// Luz común de los pueblos: el proyecto trabaja en gamma, así que estas funciones pasan a luz lineal, suman y vuelven.
// Las funciones de superficie se escriben con el subconjunto que también entiende GLSL: tools/visor las ejecuta tal cual.
#ifndef FRENTE_LUZ
#define FRENTE_LUZ

half3 aLineal(half3 c) { return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878); }
half3 aGamma(half3 c) { return max(1.055 * pow(max(c, half3(0.0, 0.0, 0.0)), half3(0.416666667, 0.416666667, 0.416666667)) - 0.055, half3(0.0, 0.0, 0.0)); }

// Cielo por arriba, horizonte a los lados y rebote cálido del suelo por abajo.
half3 ambiente(half3 n, half3 cielo, half3 lado, half3 suelo)
{
    half3 c = lerp(aLineal(lado), aLineal(cielo), saturate(n.y));
    c = lerp(c, aLineal(suelo) * half3(1.25, 1.08, 0.86), saturate(-n.y));
    return c * 1.9;
}

// GGX con visibilidad de Smith aproximada; el reflejo de lo no metálico, 0.04.
half3 brdfTope(half3 color, half3 n, half3 l, half3 v, half aspereza, half3 sol, half tope)
{
    half3 h = normalize(l + v);
    half nl = saturate(dot(n, l));
    half nh = saturate(dot(n, h));
    half nv = saturate(dot(n, v)) + 0.02;
    half lh = saturate(dot(l, h));
    half a = max(0.045, aspereza * aspereza);
    half d = nh * nh * (a * a - 1.0) + 1.0;
    half brillo = a * a / (4.0 * max(0.0001, d * d) * max(0.1, lh * lh) * (aspereza + 0.5));
    half f = 0.04 + 0.96 * pow(1.0 - lh, 5.0);
    return (color + half3(1.0, 1.0, 1.0) * min(brillo * f, tope)) * nl * sol;
}
half3 brdf(half3 color, half3 n, half3 l, half3 v, half aspereza, half3 sol) { return brdfTope(color, n, l, v, aspereza, sol, 4.0); }

// Bruma lineal a mano: con un final propio, no se confía en la automática. Hacia el sol tira a dorada.
half3 brumaHacia(half3 c, float3 punto, float3 ojo, half3 bruma, float3 sol, float desde, float hasta)
{
    float3 d = punto - ojo;
    float lejos = length(d);
    half k = saturate((lejos - desde) / max(1.0, hasta - desde));
    half3 tono = bruma + half3(0.2, 0.13, 0.02) * pow(saturate(dot(d / max(lejos, 0.001), sol)), 6.0);
    return lerp(c, tono, k * (1.6 - 0.6 * k) * 0.97);
}
#endif
