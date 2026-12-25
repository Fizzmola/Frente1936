// Abre el suelo donde hay un hoyo: debajo está la malla del cuenco. Solo con la palabra HOYOS, que la vista enciende si hay alguno cerca.
#ifndef FRENTE_HOYOS
#define FRENTE_HOYOS
#ifdef HOYOS
// r: metros hacia dentro del borde; g: altura del suelo antes de la explosión.
sampler2D_float _HoyosMapa;
float4 _HoyosMarco; // x y z de la esquina, 1 / lado
void abreHoyo(float3 w, float haciaArriba)
{
    float2 uv = (w.xz - _HoyosMarco.xy) * _HoyosMarco.z;
    float2 m = tex2Dlod(_HoyosMapa, float4(uv, 0, 0)).rg;
    // Ni paredes ni tejados: solo lo que mira arriba y está a ras del suelo.
    if (haciaArriba > 0.55 && m.r > 0.0 && abs(w.y - m.g) < 1.3) clip(-1);
}
#endif
#endif
