using System.Collections.Generic;
using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// Plaza Mayor de Arén con volumen de verdad: enlosado con juntas, pilares y arcos de sillares sueltos, esquinas
    /// irregulares, portones de tablas, hierro que brilla y manchas donde cae el agua. Solo dibujo: ni plantas, ni
    /// alturas, ni paredes, ni lo que se pisa cambian. Aspecto tomado de Street View, solo mirado.
    /// </summary>
    public sealed partial class BattlefieldView
    {
        /// <summary>Se está levantando una casa que da a la Plaza Mayor.</summary>
        private bool enPlaza;
        private readonly List<Planta> soportalesPlaza = new List<Planta>();

        /// <summary>Contorno del enlosado. Por las casas se mete bajo el muro; en las bocacalles acaba deshecho.</summary>
        private static readonly Vector2[] PlazaBorde =
        {
            new Vector2(191.5f, 188f), new Vector2(203f, 187f), new Vector2(224f, 189f), new Vector2(224f, 206f), new Vector2(212.5f, 207f),
            new Vector2(216.5f, 216f), new Vector2(208f, 215.5f), new Vector2(206f, 219.2f), new Vector2(197f, 220f), new Vector2(189.5f, 214.6f), new Vector2(189f, 198.6f)
        };

        private int TablaPlaza { get { return enPlaza ? Tabla : 8; } }
        private int HierroPlaza { get { return enPlaza ? Forja : 0; } }
        private int SillarPlaza { get { return enPlaza ? Sillar : 3; } }

        private bool DaALaPlaza(Planta p)
        {
            if (arenTono <= 0f) return false;
            for (int i = 0; i < p.Sides; i++)
            {
                double dx = p.Points[i * 2] - 206.0 - arenOeste, dy = p.Points[i * 2 + 1] - 204.0 - arenNorte;
                if (dx * dx + dy * dy < 19.0 * 19.0) return true;
            }
            return false;
        }

        /// <summary>Metros hacia dentro del enlosado; negativo, fuera.</summary>
        private float EnPlazaMayor(float x, float y)
        {
            x -= arenOeste;
            y -= arenNorte;
            bool inside = false;
            float near = 99f;
            Vector2 p = new Vector2(x, y);
            for (int i = 0, j = PlazaBorde.Length - 1; i < PlazaBorde.Length; j = i++)
            {
                Vector2 a = PlazaBorde[i], b = PlazaBorde[j], e = b - a;
                if (a.y > y != b.y > y && x < (b.x - a.x) * (y - a.y) / (b.y - a.y) + a.x) inside = !inside;
                near = Mathf.Min(near, (p - a - e * Mathf.Clamp01(Vector2.Dot(p - a, e) / e.sqrMagnitude)).magnitude);
            }
            return inside ? near : -near;
        }

        /// <summary>Cielo que ve el suelo: bajo un soportal, menos cuanto más adentro.</summary>
        private float LuzSuelo(float x, float y)
        {
            foreach (Planta p in soportalesPlaza)
            {
                double[] s = p.Side(p.DoorEdge);
                // Distancia hacia dentro desde la línea de arcos.
                double deep = -((x - s[0]) * s[3] - (y - s[1]) * s[2]), along = (x - s[0]) * s[2] + (y - s[1]) * s[3];
                if (deep > -0.6 && deep < p.Depth + 0.5 && along > -0.3 && along < s[4] + 0.3) return Mathf.Lerp(0.95f, 0.34f, Mathf.Clamp01((float)(deep + 0.6) / 2.4f));
            }
            return 1f;
        }

        // ---- enlosado ----------------------------------------------------------

        /// <summary>
        /// Losa irregular con junta de tierra en toda la plaza y, solo hoy, los paños de adoquín largo de pizarra. En 1936 se
        /// queda en losa y canto. Cada paño va algo más alto o más bajo que su vecino y tiene el canto gastado.
        /// </summary>
        private void Enlosado(World world, float[] levels, System.Func<Vector2, float> suelo)
        {
            int w = (int)world.Width, h = (int)world.Height;
            panos.Clear();
            Vector2 u2 = new Vector2(12.1f, 1.4f).normalized;
            obra.Eje = new Vector3(u2.x, 0f, -u2.y);
            if (arenHoy) Panos(world, suelo, u2);
            obra.Corre = Vector2.zero;
            Vector2 n2 = new Vector2(-u2.y, u2.x);
            System.Func<Vector3, float> dentro = v => Mathf.Clamp01(0.42f + EnPlazaMayor(v.x, h - v.z) * 0.5f);
            int norte = (int)arenNorte, oeste = (int)arenOeste;
            for (int y = norte + 185; y < norte + 222; y++)
                for (int x = oeste + 186; x < oeste + 226; x++)
                {
                    if (world.Paving[y * w + x] != 1 || EnPlazaMayor(x + 0.5f, y + 0.5f) < -1.2f) continue;
                    // Medio metro por cuadro: el suelo hace panza y la luz de los soportales se gradúa.
                    for (int k = 0; k < 4; k++)
                    {
                        float x0 = x + k % 2 * 0.5f, y0 = y + k / 2 * 0.5f;
                        Vector2[] q = { new Vector2(x0, y0), new Vector2(x0 + 0.5f, y0), new Vector2(x0 + 0.5f, y0 + 0.5f), new Vector2(x0, y0 + 0.5f) };
                        // Lo que tapa entero un paño de adoquín no hace falta.
                        bool tapado = false;
                        foreach (Vector2 o in panos)
                        {
                            bool all = true;
                            foreach (Vector2 c in q)
                            {
                                float a = Vector2.Dot(c - o, u2), b = Vector2.Dot(c - o, n2);
                                all &= a > 0.04f && a < PanoAncho - 0.04f && b > 0.04f && b < PanoHondo - 0.04f;
                            }
                            tapado |= all;
                        }
                        if (tapado) continue;
                        bool orilla = EnPlazaMayor(x0 + 0.25f, y0 + 0.25f) < 2f;
                        Vector3[] v = new Vector3[4];
                        for (int i = 0; i < 4; i++) v[i] = obra.P(q[i].x, q[i].y, suelo(q[i]) + 0.056f);
                        foreach (int[] t in new[] { new[] { 0, 1, 2 }, new[] { 0, 2, 3 } })
                        {
                            obra.Tri(orilla ? LosaBorde : Losa, v[t[0]], v[t[1]], v[t[2]], Vector3.up, Color.white);
                            obra.Retinta((at, c) =>
                            {
                                float n = 0.9f + 0.3f * Mathf.PerlinNoise(at.x * 0.31f + 7f, at.z * 0.31f), moss = Mathf.Clamp01((Mathf.PerlinNoise(at.x * 0.23f, at.z * 0.23f + 31f) - 0.62f) * 3f);
                                return new Color(1.42f * n * (1f - 0.22f * moss), 1.32f * n * (1f - 0.08f * moss), 1.14f * n * (1f - 0.3f * moss), LuzSuelo(at.x, h - at.z));
                            });
                            obra.Orilla(dentro);
                        }
                    }
                }
            obra.Eje = Vector3.zero;
            obra.Corre = Vector2.zero;
        }

        private const float PanoAncho = 2.05f, PanoHondo = 1.55f;
        private readonly List<Vector2> panos = new List<Vector2>();

        private void Panos(World world, System.Func<Vector2, float> suelo, Vector2 u)
        {
            int w = (int)world.Width, h = (int)world.Height;
            Vector2 n = new Vector2(-u.y, u.x), corner = new Vector2(209.5f + arenOeste, 193.9f + arenNorte);
            const float wide = PanoAncho, deep = PanoHondo, gap = 0.6f, edge = 0.028f;
            const int cells = 6;
            for (int r = 0; r < 9; r++)
                for (int k = -7; k < 5; k++)
                {
                    Vector2 o = corner + u * (k * (wide + gap)) + n * (0.3f + r * (deep + gap));
                    bool free = true;
                    for (int j = 0; j < 9 && free; j++)
                    {
                        Vector2 v = o + u * (wide * (j % 3) / 2f) + n * (deep * (j / 3) / 2f);
                        free = v.x > 195f + arenOeste && v.x < 219f + arenOeste && v.y > 192f + arenNorte && v.y < 214f + arenNorte && world.Paving[(int)v.y * w + (int)v.x] == 1 && !Covered(world, (int)v.x, (int)v.y, w, h);
                        foreach (Planta p in world.Plantas)
                            if (free && v.x > p.X0 && v.x < p.X1 && v.y > p.Y0 && v.y < p.Y1 && p.Contains(v.x, v.y)) free = false;
                    }
                    if (!free) continue;
                    panos.Add(o);
                    float q = Propio(o.x, o.y), lift = 0.06f + 0.007f * Propio(o.y, o.x), tip = (q - 0.5f) * 0.012f;
                    Color tone = new Color(1.0f + 0.2f * q, 0.99f + 0.19f * q, 0.97f + 0.18f * q);
                    obra.Corre = new Vector2(Mathf.Floor(q * 17f) * 0.5f * 0.0909f, Mathf.Floor(Propio(o.x * 3.1, o.y) * 22f) / 22f);
                    System.Func<float, float, float, Vector3> at = (a, b, down) =>
                    {
                        Vector2 v = o + u * (wide * a) + n * (deep * b);
                        return obra.P(v.x, v.y, suelo(v) + lift + tip * (a - 0.5f) - down);
                    };
                    float ea = edge / wide, eb = edge / deep;
                    for (int c = 0; c < cells * cells; c++)
                    {
                        float a0 = Mathf.Lerp(ea, 1f - ea, c % cells / (float)cells), a1 = Mathf.Lerp(ea, 1f - ea, (c % cells + 1f) / cells), b0 = Mathf.Lerp(eb, 1f - eb, c / cells / (float)cells), b1 = Mathf.Lerp(eb, 1f - eb, (c / cells + 1f) / cells);
                        obra.Quad(Adoquin, at(a0, b0, 0f), at(a1, b0, 0f), at(a1, b1, 0f), at(a0, b1, 0f), Vector3.up, tone);
                    }
                    // Canto rebajado hasta la junta.
                    Color dark = Shade(tone, 0.62f);
                    for (int c = 0; c < cells; c++)
                    {
                        float s0 = c / (float)cells, s1 = (c + 1f) / cells;
                        obra.Quad(Adoquin, at(s0, 0f, 0.03f), at(s1, 0f, 0.03f), at(Mathf.Lerp(ea, 1f - ea, s1), eb, 0f), at(Mathf.Lerp(ea, 1f - ea, s0), eb, 0f), Vector3.up, dark);
                        obra.Quad(Adoquin, at(s0, 1f, 0.03f), at(s1, 1f, 0.03f), at(Mathf.Lerp(ea, 1f - ea, s1), 1f - eb, 0f), at(Mathf.Lerp(ea, 1f - ea, s0), 1f - eb, 0f), Vector3.up, dark);
                        obra.Quad(Adoquin, at(0f, s0, 0.03f), at(0f, s1, 0.03f), at(ea, Mathf.Lerp(eb, 1f - eb, s1), 0f), at(ea, Mathf.Lerp(eb, 1f - eb, s0), 0f), Vector3.up, dark);
                        obra.Quad(Adoquin, at(1f, s0, 0.03f), at(1f, s1, 0.03f), at(1f - ea, Mathf.Lerp(eb, 1f - eb, s1), 0f), at(1f - ea, Mathf.Lerp(eb, 1f - eb, s0), 0f), Vector3.up, dark);
                    }
                }
        }

        // ---- piedra ------------------------------------------------------------

        /// <summary>Arenisca del pueblo: del ocre rosado al gris, distinta en cada bloque.</summary>
        private static Color Arenisca(float q, float z)
        {
            Color c = q < 0.4f ? new Color(1f, 0.95f, 0.86f) : q < 0.68f ? new Color(0.94f, 0.83f, 0.76f) : new Color(0.86f, 0.89f, 0.9f);
            return Shade(c, 0.76f + 0.3f * z);
        }

        /// <summary>Bloque con las aristas de arriba y de los lados matadas: de cerca no es una caja perfecta.</summary>
        private void Canteado(int m, Vector3 center, Vector3 u, Vector3 v, float w, float d, float from, float to, Color color, float bevel = 0.014f)
        {
            if (sencillo)
            {
                obra.Box(m, center, u, v, w, d, from, to, color);
                return;
            }
            Vector3 o = new Vector3(center.x, 0f, center.z);
            System.Func<float, float, float, float, Vector3> p = (a, b, y, inset) => o + u * (a * (w / 2f - inset)) + v * (b * (d / 2f - inset)) + Vector3.up * y;
            Vector2[] c = { new Vector2(-1f, -1f), new Vector2(1f, -1f), new Vector2(1f, 1f), new Vector2(-1f, 1f) };
            for (int i = 0; i < 4; i++)
            {
                Vector2 a = c[i], b = c[(i + 1) % 4], mid = (a + b) / 2f;
                Vector3 face = u * mid.x + v * mid.y;
                obra.Quad(m, p(a.x, a.y, from + bevel, 0f), p(b.x, b.y, from + bevel, 0f), p(b.x, b.y, to - bevel, 0f), p(a.x, a.y, to - bevel, 0f), face, color);
                obra.Quad(m, p(a.x, a.y, to - bevel, 0f), p(b.x, b.y, to - bevel, 0f), p(b.x, b.y, to, bevel), p(a.x, a.y, to, bevel), face + Vector3.up, Shade(color, 1.08f));
                obra.Quad(m, p(a.x, a.y, from + bevel, 0f), p(b.x, b.y, from + bevel, 0f), p(b.x, b.y, from, bevel), p(a.x, a.y, from, bevel), face + Vector3.down, Shade(color, 0.85f));
            }
            obra.Quad(m, p(-1f, -1f, to, bevel), p(1f, -1f, to, bevel), p(1f, 1f, to, bevel), p(-1f, 1f, to, bevel), Vector3.up, color);
            // Sin la cara de abajo, un balcón o un dintel visto desde la calle era transparente.
            obra.Quad(m, p(-1f, -1f, from, bevel), p(1f, -1f, from, bevel), p(1f, 1f, from, bevel), p(-1f, 1f, from, bevel), Vector3.down, Shade(color, 0.72f));
        }

        /// <summary>Pilar de sillares apilados sobre una basa, sin dos iguales y con la argamasa hundida entre ellos.</summary>
        private void PilarSillares(Vector3 at, Vector3 u, Vector3 v, float side, float from, float ground, float to)
        {
            if (sencillo)
            {
                obra.Box(Sillar, at, u, v, side, side, from, to, Arenisca(0.3f, 0.6f));
                siluetas.Box(0, at, u, v, side, side, from, to, Color.white);
                return;
            }
            obra.Box(1, at, u, v, side - 0.012f, side - 0.012f, from, to, new Color(1.05f, 0.98f, 0.88f));
            float y = ground - 0.5f;
            int k = 0;
            while (y < to - 0.04f)
            {
                float q = Propio(at.x * 3.1 + k * 1.7, at.z), z = Propio(at.z + k * 2.3, at.x), high = Mathf.Min(to - y, k == 0 ? 0.72f : 0.26f + 0.17f * q), wide = side + (k == 0 ? 0.09f : -0.005f + 0.035f * z);
                if (to - y - high < 0.14f) high = to - y;
                float turn = (q - 0.5f) * 0.05f;
                Vector3 a = (u + v * turn).normalized, b = (v - u * turn).normalized;
                Color c = Arenisca(z, q);
                // Alguna hilada va partida en dos piezas.
                if (k > 0 && z > 0.55f)
                {
                    float cut = 0.38f + 0.24f * q;
                    Canteado(Sillar, at - a * (wide * (1f - cut) / 2f), a, b, wide * cut - 0.008f, wide, y + 0.002f, y + high - 0.002f, c, 0.009f);
                    Canteado(Sillar, at + a * (wide * cut / 2f), a, b, wide * (1f - cut) - 0.008f, wide * 0.985f, y + 0.002f, y + high - 0.002f, Arenisca(q, z), 0.009f);
                }
                else Canteado(Sillar, at, a, b, wide, wide, y + 0.002f, y + high - 0.002f, c, 0.009f);
                y += high;
                k++;
            }
        }

        private static Vector2 PerfilEn(float q, float half, float rise, bool pointed)
        {
            // Perfil trabaja por pasos: mil dan de sobra para cualquier punto.
            return Perfil(Mathf.RoundToInt(q * 1000f), 1000, half, rise, pointed);
        }

        /// <summary>Dovelas sueltas de un arco, cada una con su grosor, su saliente y su junta.</summary>
        private void Dovelas(Vector3 middle, Vector3 u, Vector3 outward, float half, float spring, float rise, float top, float thick, bool pointed)
        {
            if (sencillo) return;
            int wedges = Mathf.Max(9, Mathf.RoundToInt((half * 2f + rise * 1.4f) / 0.24f) | 1);
            for (int k = 0; k < wedges; k++)
            {
                float q = Propio(middle.x + k * 2.1, middle.z + 5f), z = Propio(middle.z + k * 1.3, middle.x), ring = 0.3f + 0.09f * q, proud = 0.035f + 0.022f * z;
                Vector2 a = PerfilEn((k + 0.012f) / wedges, half, rise, pointed), b = PerfilEn((k + 0.988f) / wedges, half, rise, pointed), m = PerfilEn((k + 0.5f) / wedges, half, rise, pointed);
                Vector2 e = (b - a).normalized, away = new Vector2(-e.y, e.x);
                if (Vector2.Dot(away, m - new Vector2(0f, -rise * 0.3f)) < 0f) away = -away;
                // Las caras de cada dovela miran al centro del arco: por arriba es más ancha.
                Vector2 da = (a - new Vector2(0f, -rise * 0.15f)).normalized, db = (b - new Vector2(0f, -rise * 0.15f)).normalized;
                Vector2 a2 = a + (da + away).normalized * ring, b2 = b + (db + away).normalized * ring;
                float lid = top - spring - 0.02f;
                a2.y = Mathf.Min(a2.y, lid);
                b2.y = Mathf.Min(b2.y, lid);
                System.Func<Vector2, float, Vector3> p = (v, d) => middle + u * v.x + Vector3.up * (spring + v.y) + outward * d;
                Color c = Arenisca(z, q);
                foreach (float side in new[] { 1f, -1f })
                {
                    float front = side > 0f ? proud : -thick - proud, back = side > 0f ? -0.06f : -thick + 0.06f;
                    Vector3 face = outward * side;
                    obra.Luz = side > 0f ? 1f : 0.5f;
                    obra.Quad(Sillar, p(a, front), p(b, front), p(b2, front), p(a2, front), face, c);
                    obra.Quad(Sillar, p(a, front), p(a2, front), p(a2, back), p(a, back), u * (a.x - b.x) + Vector3.up * (a.y - b.y), Shade(c, 0.8f));
                    obra.Quad(Sillar, p(b, front), p(b2, front), p(b2, back), p(b, back), u * (b.x - a.x) + Vector3.up * (b.y - a.y), Shade(c, 0.8f));
                    obra.Quad(Sillar, p(a2, front), p(b2, front), p(b2, back), p(a2, back), u * away.x + Vector3.up * away.y, c);
                }
                obra.Luz = 0.62f;
                obra.Quad(Sillar, p(a, proud), p(b, proud), p(b, -thick - proud), p(a, -thick - proud), -(u * away.x + Vector3.up * away.y), Shade(c, 0.95f));
            }
            obra.Luz = 1f;
        }

        /// <summary>Esquinas de piedra a soga y tizón, con grosor, aristas gastadas y ningún bloque igual a otro.</summary>
        private void EsquinasGruesas(Vector2[] ring, float from, float to, bool plaster)
        {
            if (sencillo) return;
            for (int i = 0; i < ring.Length; i++)
            {
                Vector2 before = ring[(i + ring.Length - 1) % ring.Length], at = ring[i], after = ring[(i + 1) % ring.Length];
                Vector2 e = (at - before).normalized, f = (after - at).normalized;
                if (e.x * f.y - e.y * f.x < 0.5f || (at - before).magnitude < 2f || (after - at).magnitude < 2f) continue;
                Vector3 a = new Vector3(-e.x, 0f, e.y), b = new Vector3(f.x, 0f, -f.y), na = new Vector3(e.y, 0f, e.x), nb = new Vector3(f.y, 0f, f.x), corner = obra.P(at.x, at.y, 0f);
                int k = 0;
                for (float y = from; y < to - 0.12f; k++)
                {
                    float q = Propio(at.x * 1.7 + k * 1.31, at.y), z = Propio(at.y + k * 0.77, at.x), high = Mathf.Min(to - y, 0.27f + 0.2f * q);
                    // En las casas enlucidas solo asoman algunas, donde ha saltado la cal.
                    if (plaster && (y > from + 3.4f || z < 0.35f)) { y += high; continue; }
                    bool longA = k % 2 == 0;
                    float wa = longA ? 0.62f + 0.24f * z : 0.3f + 0.12f * z, wb = longA ? 0.3f + 0.12f * q : 0.6f + 0.26f * q, proud = 0.022f + 0.02f * z, soft = 0.018f;
                    Vector3 lo = Vector3.up * (y + 0.0035f), hi = Vector3.up * (y + high - 0.0035f), oa = corner + na * proud, ob = corner + nb * proud, tip = corner + (na + nb) * (proud - soft * 0.6f);
                    Color c = Arenisca(q, z);
                    // Mortero en la junta: sin él, entre sillar y sillar se veía una ranura negra hasta el otro lado de la esquina.
                    Color lime = new Color(0.78f, 0.72f, 0.62f);
                    float back = proud * 0.45f, ja = Mathf.Min(wa, 0.3f), jb = Mathf.Min(wb, 0.3f);
                    Vector3 jo = Vector3.up * (y - 0.006f), ju = Vector3.up * (y + 0.01f), jt = corner + (na + nb) * back;
                    obra.Quad(3, jt + jo, corner + na * back + a * ja + jo, corner + na * back + a * ja + ju, jt + ju, na, lime);
                    obra.Quad(3, jt + jo, corner + nb * back + b * jb + jo, corner + nb * back + b * jb + ju, jt + ju, nb, lime);
                    // Dos caras, el chaflán gastado de la arista y los cantos.
                    Vector3 ia = oa + a * soft, ib = ob + b * soft;
                    obra.Quad(Sillar, ia + lo, oa + a * wa + lo, oa + a * wa + hi, ia + hi, na, c);
                    obra.Quad(Sillar, ib + lo, ob + b * wb + lo, ob + b * wb + hi, ib + hi, nb, c);
                    obra.Quad(Sillar, ia + lo, tip + lo, tip + hi, ia + hi, na * 2f + nb, Shade(c, 1.06f));
                    obra.Quad(Sillar, tip + lo, ib + lo, ib + hi, tip + hi, na + nb * 2f, Shade(c, 1.06f));
                    obra.Quad(Sillar, oa + a * wa + lo, oa + a * wa + hi, corner + a * (wa + 0.012f) + hi, corner + a * (wa + 0.012f) + lo, a + na * 0.3f, Shade(c, 0.75f));
                    obra.Quad(Sillar, ob + b * wb + lo, ob + b * wb + hi, corner + b * (wb + 0.012f) + hi, corner + b * (wb + 0.012f) + lo, b + nb * 0.3f, Shade(c, 0.75f));
                    foreach (float s in new[] { 0f, 1f })
                    {
                        Vector3 h = s > 0f ? hi : lo, d = s > 0f ? Vector3.up : Vector3.down;
                        obra.Quad(Sillar, ia + h, oa + a * wa + h, corner + a * wa + h, corner + a * soft + h, d, Shade(c, s > 0f ? 1f : 0.55f));
                        obra.Quad(Sillar, ib + h, ob + b * wb + h, corner + b * wb + h, corner + b * soft + h, d, Shade(c, s > 0f ? 1f : 0.55f));
                    }
                    y += high;
                }
            }
        }

        /// <summary>Tejas curvas una a una, solapadas, con liquen y alguna corrida de su sitio. De lejos basta la foto.</summary>
        private void TejasSueltas(Vector2[] wide, System.Func<Vector2, float> top, Vector2 across, float middle, Color tile)
        {
            Vector2 ridge = new Vector2(across.y, -across.x);
            float from = float.MaxValue, to = float.MinValue;
            foreach (Vector2 v in wide)
            {
                from = Mathf.Min(from, Vector2.Dot(v, ridge));
                to = Mathf.Max(to, Vector2.Dot(v, ridge));
            }
            List<float> hits = new List<float>();
            obra.Tejas = true;
            const float course = 0.38f;
            for (float s = from + 0.12f; s < to; s += 0.232f)
            {
                hits.Clear();
                for (int i = 0; i < wide.Length; i++)
                {
                    Vector2 a = wide[i], b = wide[(i + 1) % wide.Length];
                    float da = Vector2.Dot(a, ridge) - s, db = Vector2.Dot(b, ridge) - s;
                    if (da * db < 0f) hits.Add(Vector2.Dot(Vector2.Lerp(a, b, da / (da - db)), across) - middle);
                }
                hits.Sort();
                for (int h = 0; h + 1 < hits.Count; h += 2)
                    foreach (float side in new[] { -1f, 1f })
                    {
                        // Del alero hacia la cumbrera, cada faldón por su lado.
                        float eave = side < 0f ? hits[h] : hits[h + 1], end = side < 0f ? Mathf.Min(0f, hits[h + 1]) : Mathf.Max(0f, hits[h]);
                        if ((end - eave) * -side <= 0.3f) continue;
                        int rows = Mathf.FloorToInt(Mathf.Abs(end - eave) / course);
                        for (int k = 0; k < rows; k++)
                        {
                            float q = Propio(s * 7.1 + k, eave + k * 3.3), z = Propio(k * 1.9 + s, eave);
                            Vector2 low = across * (middle + eave - side * course * k) + ridge * (s + (q - 0.5f) * 0.02f), high = across * (middle + eave - side * (course * (k + 1f) + 0.05f)) + ridge * (s + (z - 0.5f) * 0.02f);
                            Color c = z < 0.16f ? new Color(tile.r * 0.72f, tile.g * 0.78f, tile.b * 0.74f) : z > 0.9f ? Shade(tile, 1.22f) : Shade(tile, 0.8f + 0.36f * q);
                            obra.Tubo(7, obra.P(low.x, low.y, top(low) + 0.155f + 0.012f * q), obra.P(high.x, high.y, top(high) + 0.125f), 0.094f, 0.078f, 2, c, false, Vector3.up);
                        }
                    }
            }
            obra.Tejas = false;
        }

        // ---- madera y hierro ---------------------------------------------------

        /// <summary>
        /// Portón bajo un soportal: jambas de sillares, dintel de madera, tablas a plomo hundidas en el muro, bisagras de
        /// hierro largas, clavos y argolla.
        /// </summary>
        private void Porton(Vector3 at, Vector3 u, Vector3 outward, float half, float ground, float top, Color wood)
        {
            if (sencillo)
            {
                obra.Box(Tabla, at, u, outward, half * 2f, 0.06f, ground, top, wood);
                return;
            }
            foreach (float e in new[] { -1f, 1f })
                for (int k = 0; k < 6; k++)
                {
                    float q = Propio(at.x + k * 1.9 + e, at.z), h0 = ground - 0.2f + (top - ground + 0.2f) * k / 6f, h1 = ground - 0.2f + (top - ground + 0.2f) * (k + 1f) / 6f, wide = 0.22f + 0.13f * q;
                    Canteado(Sillar, at + u * (e * (half + wide / 2f)) + outward * 0.03f, u, outward, wide, 0.17f + 0.02f * q, h0 + 0.006f, h1 - 0.006f, Arenisca(q, 1f - q));
                }
            obra.Tumbada = true;
            Canteado(Tabla, at + outward * 0.04f, u, outward, half * 2f + 0.62f, 0.2f, top, top + 0.2f, new Color(0.8f, 0.7f, 0.6f), 0.02f);
            obra.Tumbada = false;
            float leaf = half;
            foreach (float e in new[] { -1f, 1f })
            {
                // Tablas sueltas: cada una con su tono, su canto y su altura abajo.
                const int boards = 5;
                for (int k = 0; k < boards; k++)
                {
                    float q = Propio(at.x + k * 3.7 + e * 11f, at.z), w = leaf / boards;
                    obra.Corre = new Vector2(q, q * 0.7f);
                    Canteado(Tabla, at + u * (e * (w * (k + 0.5f) + 0.004f)) + outward * (-0.03f + 0.006f * q), u, outward, w - 0.006f, 0.05f, ground + 0.015f + 0.03f * q, top - 0.01f, Shade(wood, 0.86f + 0.28f * q), 0.006f);
                }
                obra.Corre = Vector2.zero;
                foreach (float y in new[] { 0.32f, 0.86f })
                {
                    float h = Mathf.Lerp(ground, top, y);
                    obra.Box(Forja, at + u * (e * leaf * 0.56f) + outward * 0.006f, u, outward, leaf * 0.8f, 0.012f, h - 0.022f, h + 0.022f, new Color(0.13f, 0.12f, 0.115f));
                    obra.Fino = true;
                    for (int k = 0; k < 4; k++) obra.Drum(Forja, at + u * (e * leaf * (0.25f + 0.2f * k)) + outward * 0.014f, 6, 0.012f, 0.008f, h - 0.009f, h + 0.009f, new Color(0.17f, 0.15f, 0.14f), true);
                    obra.Fino = false;
                }
            }
            // Argolla y cerradura.
            obra.Fino = true;
            Vector3 lockAt = at + u * 0.09f + outward * 0.012f;
            obra.Box(Forja, lockAt, u, outward, 0.08f, 0.014f, ground + 0.98f, ground + 1.12f, new Color(0.14f, 0.13f, 0.12f));
            Vector3 last = Vector3.zero;
            for (int k = 0; k <= 10; k++)
            {
                float a = k * Mathf.PI * 0.2f;
                Vector3 p = at - u * 0.1f + u * (Mathf.Cos(a) * 0.05f) + outward * 0.025f + Vector3.up * (ground + 1.12f + Mathf.Sin(a) * 0.05f);
                if (k > 0) obra.Tubo(Forja, last, p, 0.007f, 0.007f, 5, new Color(0.15f, 0.14f, 0.13f), false, Vector3.zero);
                last = p;
            }
            obra.Fino = false;
            // Umbral gastado.
            Canteado(Sillar, at + outward * 0.12f, u, outward, half * 2f + 0.2f, 0.34f, ground - 0.35f, ground + 0.07f, new Color(0.88f, 0.82f, 0.74f), 0.03f);
        }

        // ---- desgaste ----------------------------------------------------------

        /// <summary>Churretes de agua desde 'y' hacia abajo, o humedad y tierra que suben del pie.</summary>
        private void Churrete(Vector3 at, Vector3 u, Vector3 outward, float half, float y, float down, Color tint)
        {
            tint.a = 1f;
            Vector3 o = at + outward * 0.012f, a = u * half;
            obra.Parche(Mancha, o - a + Vector3.up * (y - down), o + a + Vector3.up * (y - down), o + a + Vector3.up * y, o - a + Vector3.up * y, outward, tint);
        }

        /// <summary>Humedad en el muro y tierra en el suelo, siguiendo el pie de un lado de la casa.</summary>
        /// <summary>Pie del mástil: dos gradas de sillares gastados, del mismo tamaño que el bloque liso que había.</summary>
        private void Pedestal(World world, Sector s)
        {
            float g = Cota(world, s.X, s.Y);
            Vector3 c = obra.P(s.X, s.Y, 0f);
            foreach (float e in new[] { -1f, 1f })
                foreach (float f in new[] { -1f, 1f })
                    Canteado(Sillar, c + new Vector3(e * 0.35f, 0f, f * 0.35f), Vector3.right, Vector3.forward, 0.69f, 0.69f, g - 0.5f, g + 0.26f, Arenisca(Propio(s.X + e, s.Y + f), 0.5f), 0.02f);
            Canteado(Sillar, c, Vector3.right, Vector3.forward, 0.86f, 0.86f, g + 0.2f, g + 0.5f, Arenisca(0.45f, 0.6f), 0.025f);
        }

        private void Pie(World world, Planta p, int side, float length, Vector3 origin, Vector3 u, Vector3 outward)
        {
            if (sencillo) return;
            Color damp = new Color(0.86f, 0.85f, 0.78f, 0f), soil = new Color(0.72f, 0.67f, 0.58f, 0f);
            float skip0 = p.Hollow && side == p.DoorEdge ? (float)p.DoorOffset - 0.9f : -9f, skip1 = skip0 + 1.8f;
            double[] s = p.Side(side);
            for (float d = 0f; d < length - 0.2f; d += 1.5f)
            {
                float e = Mathf.Min(length, d + 1.7f), mid = (d + e) / 2f;
                if (!Outdoors(world, p, side, mid) || mid > skip0 && mid < skip1) continue;
                float g0 = Cota(world, s[0] + s[2] * d + s[3] * 0.1, s[1] + s[3] * d - s[2] * 0.1), g1 = Cota(world, s[0] + s[2] * e + s[3] * 0.1, s[1] + s[3] * e - s[2] * 0.1), high = 0.45f + 0.75f * Propio(origin.x + d, origin.z);
                Vector3 a = origin + u * d, b = origin + u * e, o = outward * 0.013f;
                obra.Parche(Mancha, a + o + Vector3.up * g0, b + o + Vector3.up * g1, b + o + Vector3.up * (g1 + high), a + o + Vector3.up * (g0 + high), outward, damp);
                float f0 = Cota(world, s[0] + s[2] * d + s[3] * 0.6, s[1] + s[3] * d - s[2] * 0.6), f1 = Cota(world, s[0] + s[2] * e + s[3] * 0.6, s[1] + s[3] * e - s[2] * 0.6);
                // El enlosado va 8 cm por encima de la tierra. Sin él, a esa altura la lámina flotaba y dejaba una franja negra en el muro.
                int px = (int)(s[0] + s[2] * mid + s[3] * 0.6), py = (int)(s[1] + s[3] * mid - s[2] * 0.6), wide = (int)world.Width;
                bool paved = world.Paving != null && px >= 0 && py >= 0 && px < wide && py * wide + px < world.Paving.Length && world.Paving[py * wide + px] == 1;
                Vector3 up = Vector3.up * (paved ? 0.085f : 0.02f);
                obra.Parche(Mancha, a + Vector3.up * g0 + up, b + Vector3.up * g1 + up, b + outward * 0.6f + Vector3.up * f1 + up, a + outward * 0.6f + Vector3.up * f0 + up, Vector3.up, paved ? soil : new Color(0.88f, 0.86f, 0.81f, 0f));
            }
        }
    }
}
