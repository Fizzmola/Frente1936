using System.Collections.Generic;
using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>Lo que llena los campos de Arén: cultivos, campamentos, puestos de sacos y escombros. Todo inventado.</summary>
    public sealed partial class BattlefieldView
    {
        private static readonly Color Lona = new Color(0.6f, 0.56f, 0.43f), Yute = new Color(0.62f, 0.54f, 0.39f);

        /// <summary>¿Cae el punto dentro de un cultivo? Ahí no nace hierba silvestre.</summary>
        private static bool EnCultivo(Mueble m, float x, float y)
        {
            if (m.Corners != null)
            {
                for (int i = 0; i < 8; i += 2)
                {
                    int j = (i + 2) % 8;
                    if ((m.Corners[j] - m.Corners[i]) * (y - m.Corners[i + 1]) - (m.Corners[j + 1] - m.Corners[i + 1]) * (x - m.Corners[i]) < 0.0) return false;
                }
                return true;
            }
            float a = (float)m.Turn * Mathf.Deg2Rad, dx = x - (float)m.X, dy = y - (float)m.Y;
            return Mathf.Abs(dx * Mathf.Cos(a) + dy * Mathf.Sin(a)) < (float)m.Width / 2f && Mathf.Abs(dy * Mathf.Cos(a) - dx * Mathf.Sin(a)) < (float)m.Depth / 2f;
        }

        /// <summary>Dibuja el objeto si es de los de este archivo.</summary>
        private bool PuebloBajo(World world, Mueble m, Vector3 c, Vector3 u, Vector3 v, float w, float d, float g)
        {
            switch (m.Kind)
            {
                case "trigo":
                case "huerta":
                case "vinedo":
                case "barbecho": Cultivo(world, m, c, u, v, w, d); return true;
                case "camino": Camino(world, m); return true;
                case "tienda": Tienda(c, u, v, w, d, g); return true;
                case "sacos": Sacos(world, c, u, v, w, d); return true;
                case "cajas":
                    if (!moderno || !CajasReales(m, c, u, v, w, d, g)) Cajas(m, c, u, v, w, d, g);
                    return true;
                case "hoguera": Hoguera(c, u, v, g); return true;
                case "pozo": Pozo(c, u, v, w, g); return true;
                case "escombros": Escombros(world, m, c, u, v, w, d); return true;
                case "gavilla":
                    Color straw = Shade(new Color(0.86f, 0.76f, 0.52f), 0.85f + 0.3f * Propio(m.X, m.Y));
                    Gavilla(c, w * 0.4f, g, straw);
                    return true;
                case "espantajo":
                    obra.Box(8, c, u, v, 0.07f, 0.07f, g - 0.2f, g + 1.75f, Color.white);
                    obra.Box(8, c, u, v, 1.4f, 0.05f, g + 1.28f, g + 1.33f, Color.white);
                    obra.Box(0, c, u, v, 0.46f, 0.18f, g + 0.75f, g + 1.38f, new Color(0.3f, 0.27f, 0.25f));
                    foreach (float s in new[] { -1f, 1f }) obra.Box(0, c + u * (s * 0.42f), u, v, 0.42f, 0.13f, g + 1.16f, g + 1.38f, new Color(0.33f, 0.3f, 0.27f));
                    obra.Drum(16, c, 7, 0.11f, 0.13f, g + 1.42f, g + 1.68f, Color.white, true);
                    obra.Drum(16, c, 9, 0.27f, 0.25f, g + 1.66f, g + 1.69f, new Color(0.8f, 0.72f, 0.5f), true);
                    obra.Drum(16, c, 7, 0.13f, 0.11f, g + 1.69f, g + 1.82f, new Color(0.8f, 0.72f, 0.5f), true);
                    return true;
            }
            return false;
        }

        // ---- cultivos ----------------------------------------------------------

        /// <summary>Tierra labrada que sigue la cuesta, con sus caballones, y encima las plantas en hileras.</summary>
        private void Cultivo(World world, Mueble m, Vector3 c, Vector3 u, Vector3 v, float w, float d)
        {
            System.Random dice = new System.Random((int)(m.X * 10.0) * 31 + (int)(m.Y * 10.0));
            bool wheat = m.Kind == "trigo", vines = m.Kind == "vinedo", kitchen = m.Kind == "huerta";
            float gap = wheat ? 2f : 1.1f, crest = wheat ? 0f : kitchen ? 0.17f : 0.12f;
            Color earth = wheat ? new Color(1.12f, 1f, 0.76f) : vines ? new Color(1.02f, 0.86f, 0.67f) : kitchen ? new Color(0.76f, 0.62f, 0.48f) : new Color(0.9f, 0.75f, 0.59f);
            int rows = Mathf.Max(1, Mathf.RoundToInt(d / gap)), steps = Mathf.Max(1, Mathf.RoundToInt(w / 2f));
            System.Func<float, float, float, Vector3> at = (along, off, up) =>
            {
                float ex = along / (w / 2f), ey = off / (d / 2f);
                Vector3 p = m.Corners == null ? c + u * along + v * off : Esquinado(m, ex * 0.5f + 0.5f, ey * 0.5f + 0.5f);
                // Lindes algo torcidas: cuanto más cerca del borde, más se aparta de la regla.
                float wave = Mathf.PerlinNoise(p.x * 0.07f + 5f, p.z * 0.07f + 9f) * 2f - 1f, other = Mathf.PerlinNoise(p.x * 0.09f + 60f, p.z * 0.09f) * 2f - 1f;
                p += u * (ex * ex * ex * wave * 0.6f) + v * (ey * ey * ey * other * 0.6f);
                p.y = Cota(world, p.x, world.Height - p.z) + up;
                return p;
            };
            Color wild = new Color(1.22f, 1.08f, 0.86f);
            System.Func<Vector3, Color, Color> shore = (p, color) =>
            {
                float inner = Orilla(m, c, u, v, w, d, p);
                return Color.Lerp(wild, color, Mathf.Clamp01(inner / 1.2f + (Mathf.PerlinNoise(p.x * 0.5f, p.z * 0.5f) - 0.5f) * 1.1f));
            };
            System.Action<Vector3, Vector3, Vector3, Vector3, int, Color> soil = (p, q, r, s, surface, tone) =>
            {
                obra.Tri(surface, p, q, r, Vector3.up, tone);
                obra.Retinta(shore);
                obra.Tri(surface, p, r, s, Vector3.up, tone);
                obra.Retinta(shore);
            };
            for (int row = 0; row < rows; row++)
            {
                float a = (row / (float)rows - 0.5f) * d, b = ((row + 1f) / rows - 0.5f) * d, mid = (a + b) / 2f;
                Color tone = Shade(earth, Next(dice, 0.88f, 1.1f));
                for (int k = 0; k < steps; k++)
                {
                    float x0 = (k / (float)steps - 0.5f) * w, x1 = ((k + 1f) / steps - 0.5f) * w;
                    if (wheat)
                    {
                        soil(at(x0, a, 0.07f), at(x1, a, 0.07f), at(x1, b, 0.07f), at(x0, b, 0.07f), 10, tone);
                        continue;
                    }
                    soil(at(x0, a, 0.05f), at(x1, a, 0.05f), at(x1, mid, 0.07f + crest), at(x0, mid, 0.07f + crest), 11, tone);
                    soil(at(x0, mid, 0.07f + crest), at(x1, mid, 0.07f + crest), at(x1, b, 0.05f), at(x0, b, 0.05f), 11, tone);
                }
            }
            if (wheat) Mies(dice, at, u, v, w, d);
            else if (vines) Cepas(dice, at, u, v, w, d);
            else if (kitchen) Hortalizas(dice, at, u, v, w, d, rows);
        }

        /// <summary>Punto de una parcela de cuatro esquinas: fx a lo largo de las hileras, fy de una hilera a otra.</summary>
        private Vector3 Esquinado(Mueble m, float fx, float fy)
        {
            double[] q = m.Corners;
            float x0 = Mathf.Lerp((float)q[0], (float)q[2], fx), y0 = Mathf.Lerp((float)q[1], (float)q[3], fx);
            float x1 = Mathf.Lerp((float)q[6], (float)q[4], fx), y1 = Mathf.Lerp((float)q[7], (float)q[5], fx);
            return obra.P(Mathf.Lerp(x0, x1, fy), Mathf.Lerp(y0, y1, fy), 0f);
        }

        /// <summary>Metros hasta la linde más cercana.</summary>
        private float Orilla(Mueble m, Vector3 c, Vector3 u, Vector3 v, float w, float d, Vector3 p)
        {
            if (m.Corners == null) return Mathf.Min(w / 2f - Mathf.Abs(Vector3.Dot(p - c, u)), d / 2f - Mathf.Abs(Vector3.Dot(p - c, v)));
            float near = 1000f;
            for (int i = 0; i < 8; i += 2)
            {
                int j = (i + 2) % 8;
                Vector3 a = obra.P(m.Corners[i], m.Corners[i + 1], 0f), side = obra.P(m.Corners[j], m.Corners[j + 1], 0f) - a, o = p - a;
                near = Mathf.Min(near, (side.z * o.x - side.x * o.z) / Mathf.Sqrt(side.x * side.x + side.z * side.z));
            }
            return near;
        }

        /// <summary>Camino de carro: dos rodadas hundidas y un lomo con hierba en medio.</summary>
        private void Camino(World world, Mueble m)
        {
            float[] cross = { 0f, 0.13f, 0.26f, 0.39f, 0.5f, 0.61f, 0.74f, 0.87f, 1f }, up = { 0.03f, 0.06f, 0.05f, 0.08f, 0.1f, 0.08f, 0.05f, 0.06f, 0.03f };
            Color edge = new Color(1.18f, 1.06f, 0.86f), rut = new Color(0.86f, 0.75f, 0.6f), back = new Color(1.02f, 0.95f, 0.72f);
            Color[] tone = { edge, Color.Lerp(edge, rut, 0.55f), rut, Color.Lerp(rut, back, 0.6f), back, Color.Lerp(rut, back, 0.6f), rut, Color.Lerp(edge, rut, 0.55f), edge };
            int steps = Mathf.Max(1, Mathf.RoundToInt((float)m.Width / 2f));
            System.Func<int, int, Vector3> at = (k, i) =>
            {
                Vector3 p = Esquinado(m, k / (float)steps, cross[i]);
                p.y = Cota(world, p.x, world.Height - p.z) + up[i];
                return p;
            };
            for (int k = 0; k < steps; k++)
                for (int i = 0; i < 8; i++)
                {
                    Vector3 a = at(k, i), b = at(k + 1, i), e = at(k + 1, i + 1), f = at(k, i + 1);
                    Color near = tone[i], far = tone[i + 1];
                    // El tono va por vértice: las rodadas se difuminan en vez de cortarse.
                    System.Func<Vector3, Color, Color> blend = (p, old) =>
                        Shade((p - a).sqrMagnitude < 1e-4f || (p - b).sqrMagnitude < 1e-4f ? near : far, 0.86f + 0.28f * Mathf.PerlinNoise(p.x * 0.45f, p.z * 0.45f));
                    obra.Tri(10, a, b, e, Vector3.up, near);
                    obra.Retinta(blend);
                    obra.Tri(10, a, e, f, Vector3.up, near);
                    obra.Retinta(blend);
                }
        }
        private void Mies(System.Random dice, System.Func<float, float, float, Vector3> at, Vector3 u, Vector3 v, float w, float d)
        {
            for (float off = -d / 2f + 0.4f; off < d / 2f - 0.2f; off += 0.6f)
                for (float along = -w / 2f + 0.5f; along < w / 2f - 0.3f; along += 0.85f)
                {
                    Vector3 foot = at(along + Next(dice, -0.2f, 0.2f), off + Next(dice, -0.2f, 0.2f), 0.04f);
                    // Corros tumbados por el viento y el paso de la gente.
                    float patch = Mathf.PerlinNoise(foot.x * 0.13f + 31f, foot.z * 0.13f + 17f);
                    if (patch < 0.24f) continue;
                    float turn = Next(dice, -0.6f, 0.6f), tall = Next(dice, 0.62f, 0.84f) * Mathf.Lerp(0.75f, 1.05f, patch), light = Next(dice, 0.86f, 1.12f);
                    obra.Espigas(foot, (u * Mathf.Cos(turn) + v * Mathf.Sin(turn)) * 0.7f, Vector3.up * tall + v * Next(dice, -0.12f, 0.12f), dice.Next(4),
                        new Color(0.7f * light, 0.62f * light, 0.44f * light), new Color(1.25f * light, 1.16f * light, 0.86f * light));
                }
        }

        private void Cepas(System.Random dice, System.Func<float, float, float, Vector3> at, Vector3 u, Vector3 v, float w, float d)
        {
            for (float off = -d / 2f + 1.6f; off < d / 2f - 0.8f; off += 2.2f)
                for (float along = -w / 2f + 0.9f; along < w / 2f - 0.5f; along += 1.5f)
                {
                    if (dice.NextDouble() < 0.06) continue;
                    Vector3 foot = at(along + Next(dice, -0.12f, 0.12f), off, 0f), top = foot + Vector3.up * Next(dice, 0.42f, 0.55f) + u * Next(dice, -0.12f, 0.12f);
                    obra.Tubo(18, foot - Vector3.up * 0.1f, top, 0.055f, 0.04f, 4, Color.white, false, Vector3.zero);
                    obra.Cuadro = 1;
                    float turn = Next(dice, 0f, 6.28f), size = Next(dice, 0.4f, 0.56f);
                    for (int k = 0; k < 5; k++)
                    {
                        float a = turn + k * 1.2566f, light = Next(dice, 0.78f, 1.12f);
                        Vector3 o = u * Mathf.Cos(a) + v * Mathf.Sin(a), up = (o * 0.7f + Vector3.up).normalized;
                        obra.Tarjeta(14, top + up * size * 0.5f, Vector3.Cross(up, o).normalized * size, up * size * 0.8f, top, 0.5f, new Color(light * 0.68f, light * 0.72f, light * 0.6f), new Color(light, light * 1.04f, light * 0.82f), 0.05f, 0.3f);
                    }
                }
        }

        private void Hortalizas(System.Random dice, System.Func<float, float, float, Vector3> at, Vector3 u, Vector3 v, float w, float d, int rows)
        {
            int crop = 0;
            for (int row = 0; row < rows; row++)
            {
                if (row % 4 == 0) crop = dice.Next(3);
                float off = ((row + 0.5f) / rows - 0.5f) * d;
                for (float along = -w / 2f + 0.5f; along < w / 2f - 0.3f; along += crop == 2 ? 1f : 0.8f)
                {
                    if (dice.NextDouble() < 0.08) continue;
                    Vector3 foot = at(along, off, 0.16f);
                    float size = crop == 2 ? Next(dice, 0.3f, 0.4f) : Next(dice, 0.2f, 0.3f), turn = Next(dice, 0f, 3.14f), light = Next(dice, 0.8f, 1.1f);
                    Color low = crop == 0 ? new Color(0.62f, 0.74f, 0.58f) : new Color(0.6f, 0.68f, 0.48f), high = crop == 0 ? new Color(0.98f, 1.1f, 0.9f) : new Color(0.92f, 1.04f, 0.7f);
                    if (crop == 2) obra.Box(8, foot, u, v, 0.035f, 0.035f, foot.y - 0.1f, foot.y + 1.4f, Color.white);
                    obra.Cuadro = crop == 1 ? 1 : 3;
                    for (int k = 0; k < 2; k++)
                    {
                        float a = turn + k * 1.57f, tall = crop == 2 ? 0.65f : size;
                        obra.Tarjeta(14, foot + Vector3.up * tall * 0.9f, (u * Mathf.Cos(a) + v * Mathf.Sin(a)) * size, Vector3.up * tall, foot, 0.7f, Shade(low, light), Shade(high, light), 0f, 0.15f);
                    }
                }
            }
        }

        // ---- campamento --------------------------------------------------------

        /// <summary>Tienda de lona a dos aguas: caballete combado, faldones, vientos y la boca abierta hacia +u.</summary>
        private void Tienda(Vector3 c, Vector3 u, Vector3 v, float w, float d, float g)
        {
            const int parts = 6;
            float top = d * 0.62f + 0.35f, low = 0.45f, tint = 0.86f + 0.24f * Propio(c.x, c.z);
            Color cloth = Shade(Lona, tint), inside = Shade(Lona, tint * 0.42f), rope = new Color(0.5f, 0.45f, 0.34f);
            System.Func<int, float, int, Vector3> at = (k, side, level) =>
            {
                float x = k / (float)parts, sag = Mathf.Sin(x * Mathf.PI) * 0.09f;
                Vector3 p = c + u * ((x - 0.5f) * w);
                // 0 suelo, 1 alero, 2 media agua, 3 caballete.
                float off = level <= 1 ? d / 2f : level == 2 ? d / 4f : 0f, h = level == 0 ? -0.35f : level == 1 ? low : level == 2 ? (low + top) / 2f - 0.09f - sag * 0.6f : top - sag;
                return p + v * (side * off) + Vector3.up * (g + h);
            };
            foreach (float s in new[] { -1f, 1f })
                for (int k = 0; k < parts; k++)
                    for (int level = 0; level < 3; level++)
                    {
                        Vector3 a = at(k, s, level), b = at(k + 1, s, level), e = at(k + 1, s, level + 1), f = at(k, s, level + 1), face = level == 0 ? v * s : v * s + Vector3.up;
                        obra.Quad(0, a, b, e, f, face, Shade(cloth, level == 0 ? 1.4f : k % 2 == 0 ? 1f : 0.96f));
                        Vector3 back = -face.normalized * 0.04f;
                        obra.Quad(0, a + back, b + back, e + back, f + back, -face, inside);
                    }
            // Trasera cerrada y, delante, dos cortinas recogidas.
            for (int end = 0; end < 2; end++)
            {
                int k = end == 0 ? 0 : parts;
                Vector3 o = end == 0 ? -u : u;
                foreach (float s in new[] { -1f, 1f })
                {
                    Vector3 foot = at(k, s, 0), eave = at(k, s, 1), half = at(k, s, 2), ridge = at(k, s, 3);
                    Vector3 mid = end == 0 ? new Vector3(ridge.x, foot.y, ridge.z) : foot - v * (s * d * 0.16f);
                    foreach (float z in new[] { 1f, -1f })
                    {
                        Color tone = z > 0f ? Shade(cloth, 0.88f) : inside;
                        Vector3 back = z > 0f ? Vector3.zero : -o * 0.04f;
                        obra.Tri(0, foot + back, mid + back, eave + back, o * z, tone);
                        obra.Tri(0, mid + back, half + back, eave + back, o * z, tone);
                        obra.Tri(0, mid + back, ridge + back, half + back, o * z, tone);
                    }
                }
            }
            foreach (float s in new[] { -1f, 1f })
            {
                Vector3 pole = c + u * (s * (w / 2f + 0.03f));
                obra.Box(8, pole, u, v, 0.07f, 0.07f, g - 0.3f, g + top + 0.12f, Color.white);
                Vector3 head = pole + Vector3.up * (g + top), peg = pole + u * (s * 1.3f) + Vector3.up * (g + 0.02f);
                obra.Tubo(0, head, peg, 0.012f, 0.012f, 3, rope, false, Vector3.zero);
                for (int k = 0; k <= parts; k += 2)
                {
                    Vector3 eave = at(k, s, 1);
                    obra.Tubo(0, eave, eave + v * (s * 0.75f) - Vector3.up * (low - 0.02f), 0.01f, 0.01f, 3, rope, false, Vector3.zero);
                }
            }
            // Dentro, dos petates.
            foreach (float s in new[] { -1f, 1f }) obra.Box(0, c + v * (s * d * 0.24f), u, v, w * 0.6f, 0.62f, g - 0.05f, g + 0.14f, new Color(0.34f, 0.31f, 0.24f));
        }

        /// <summary>Parapeto de sacos terreros a soga, seis hiladas que se meten hacia arriba.</summary>
        private void Sacos(World world, Vector3 c, Vector3 u, Vector3 v, float w, float d)
        {
            const float tall = 0.165f;
            for (int row = 0; row < 6; row++)
            {
                float run = w - row * 0.15f;
                int bags = Mathf.Max(2, Mathf.RoundToInt(run / 0.58f)), deep = row < 3 ? 2 : 1;
                for (int line = 0; line < deep; line++)
                    for (int k = 0; k < bags; k++)
                    {
                        float q = Propio(c.x + k * 1.7f + line * 9f, c.z + row * 2.3f), x = ((k + 0.5f + (row % 2 == 0 ? -0.2f : 0.2f)) / bags - 0.5f) * run, y = deep == 1 ? 0f : (line - 0.5f) * d * 0.5f;
                        Vector3 p = c + u * x + v * (y + (q - 0.5f) * 0.07f);
                        p.y = Cota(world, p.x, world.Height - p.z) + (row + 0.42f) * tall;
                        float turn = (q - 0.5f) * 0.2f;
                        Saco(p, u * Mathf.Cos(turn) + v * Mathf.Sin(turn), v * Mathf.Cos(turn) - u * Mathf.Sin(turn), run / bags * 0.56f, deep == 1 ? 0.25f : d * 0.29f, tall * 0.62f, Shade(Yute, 0.78f + 0.36f * q));
                    }
            }
        }

        private void Saco(Vector3 heart, Vector3 u, Vector3 v, float length, float depth, float height, Color color)
        {
            if (moderno)
            {
                // Arpillera cosida y con bultos; algo mayor que el hueco, para que los sacos se aprieten unos con otros.
                float suerte = Propio(heart.x * 3.1f, heart.z * 2.7f + heart.y);
                Color tela = Shade(new Color(1f, 0.97f, 0.9f), 0.72f + 0.42f * suerte);
                if (obra.Poli(SacoTela, Molde.Saco((int)(suerte * 2.99f)), heart, u, v, new Vector3(length * 1.04f, height * 1.16f, depth * 1.05f), tela)) return;
            }
            const int around = 8;
            float[] ring = { 0.86f, 1f, 0.84f }, level = { -0.85f, 0f, 0.8f };
            for (int j = 0; j < 2; j++)
                for (int k = 0; k < around; k++)
                {
                    Vector3 a = Borde(heart, u, v, length, depth, height, k, ring[j], level[j]), b = Borde(heart, u, v, length, depth, height, k + 1, ring[j], level[j]);
                    Vector3 e = Borde(heart, u, v, length, depth, height, k + 1, ring[j + 1], level[j + 1]), f = Borde(heart, u, v, length, depth, height, k, ring[j + 1], level[j + 1]);
                    obra.Canto(0, a, b, e, heart, color);
                    obra.Canto(0, a, e, f, heart, color);
                    if (j == 1) obra.Canto(0, f, e, heart + Vector3.up * height, heart, color);
                }
        }

        /// <summary>Contorno de un saco: rectángulo de esquinas redondas.</summary>
        private static Vector3 Borde(Vector3 heart, Vector3 u, Vector3 v, float length, float depth, float height, int k, float ring, float level)
        {
            float a = (k + 0.5f) * Mathf.PI / 4f, x = Mathf.Cos(a), y = Mathf.Sin(a);
            x = Mathf.Sign(x) * Mathf.Pow(Mathf.Abs(x), 0.45f);
            y = Mathf.Sign(y) * Mathf.Pow(Mathf.Abs(y), 0.45f);
            return heart + u * (x * length * ring) + v * (y * depth * ring) + Vector3.up * (level * height);
        }

        /// <summary>Cajas de munición y víveres apiladas.</summary>
        private void Cajas(Mueble m, Vector3 c, Vector3 u, Vector3 v, float w, float d, float g)
        {
            System.Random dice = new System.Random((int)(m.X * 100.0) + (int)(m.Y * 13.0));
            int across = Mathf.Max(1, Mathf.RoundToInt(w / 0.85f));
            for (int k = 0; k < across; k++)
            {
                int high = 1 + dice.Next(3);
                float wide = w / across * 0.92f, level = g - 0.1f;
                for (int j = 0; j < high; j++)
                {
                    float turn = Next(dice, -0.09f, 0.09f), tall = Next(dice, 0.34f, 0.44f) + (j == 0 ? 0.1f : 0f);
                    Vector3 a = u * Mathf.Cos(turn) + v * Mathf.Sin(turn), b = v * Mathf.Cos(turn) - u * Mathf.Sin(turn), p = c + u * (((k + 0.5f) / across - 0.5f) * w) + v * Next(dice, -0.06f, 0.06f);
                    Color tone = dice.NextDouble() < 0.5 ? new Color(0.62f, 0.66f, 0.46f) : Shade(Color.white, Next(dice, 0.72f, 0.95f));
                    obra.Box(8, p, a, b, wide, d * 0.86f, level, level + tall, tone);
                    // Listones de refuerzo y tapa.
                    obra.Box(8, p, a, b, wide + 0.04f, d * 0.86f + 0.04f, level + tall - 0.05f, level + tall, Shade(tone, 0.8f));
                    foreach (float s in new[] { -1f, 1f }) obra.Box(8, p + a * (s * wide * 0.32f), a, b, 0.07f, d * 0.86f + 0.05f, level, level + tall - 0.05f, Shade(tone, 0.8f));
                    level += tall;
                }
            }
        }

        /// <summary>Fuego apagado con su corro de piedras, tres palos y el caldero.</summary>
        private void Hoguera(Vector3 c, Vector3 u, Vector3 v, float g)
        {
            obra.Drum(0, c, 9, 0.62f, 0.5f, g - 0.08f, g + 0.05f, new Color(0.1f, 0.09f, 0.085f), true);
            for (int k = 0; k < 9; k++)
            {
                float a = k * Mathf.PI * 2f / 9f, q = Propio(c.x + k, c.z);
                obra.Drum(3, c + (u * Mathf.Cos(a) + v * Mathf.Sin(a)) * 0.62f, 5, 0.15f + 0.04f * q, 0.09f, g - 0.05f, g + 0.13f + 0.08f * q, Shade(Color.white, 0.6f + 0.3f * q), true);
            }
            for (int k = 0; k < 4; k++)
            {
                float a = k * 0.8f + 0.3f;
                Vector3 o = u * Mathf.Cos(a) + v * Mathf.Sin(a), lift = Vector3.up * (g + 0.1f + 0.045f * k);
                obra.Tubo(18, c - o * 0.42f + lift, c + o * 0.42f + lift, 0.05f, 0.04f, 6, new Color(0.4f, 0.36f, 0.33f), true, Vector3.zero);
            }
            Vector3 tip = c + Vector3.up * (g + 1.45f);
            for (int k = 0; k < 3; k++)
            {
                float a = k * 2.094f + 0.5f;
                obra.Tubo(18, c + (u * Mathf.Cos(a) + v * Mathf.Sin(a)) * 0.78f + Vector3.up * (g - 0.05f), tip + (u * Mathf.Cos(a) + v * Mathf.Sin(a)) * -0.07f, 0.03f, 0.022f, 5, Color.white, false, Vector3.zero);
            }
            obra.Box(0, c, u, v, 0.012f, 0.012f, g + 0.8f, g + 1.4f, new Color(0.1f, 0.1f, 0.1f));
            obra.Drum(0, c, 9, 0.15f, 0.21f, g + 0.42f, g + 0.56f, new Color(0.11f, 0.105f, 0.1f), false);
            obra.Drum(0, c, 9, 0.21f, 0.19f, g + 0.56f, g + 0.8f, new Color(0.13f, 0.125f, 0.12f), true);
        }

        private void Pozo(Vector3 c, Vector3 u, Vector3 v, float w, float g)
        {
            float r = w / 2f;
            obra.Drum(1, c, 12, r, r, g - 0.5f, g + 0.8f, Color.white, false);
            obra.Drum(3, c, 12, r + 0.06f, r + 0.06f, g + 0.8f, g + 0.92f, Color.white, true);
            obra.Drum(0, c, 12, r - 0.22f, r - 0.22f, g + 0.92f, g + 0.925f, new Color(0.03f, 0.035f, 0.04f), true);
            foreach (float s in new[] { -1f, 1f }) obra.Box(8, c + u * (s * (r - 0.1f)), u, v, 0.12f, 0.12f, g + 0.9f, g + 2.2f, Color.white);
            obra.Tubo(18, c - u * r + Vector3.up * (g + 2.1f), c + u * r + Vector3.up * (g + 2.1f), 0.07f, 0.07f, 7, Color.white, true, Vector3.zero);
            obra.Box(0, c, u, v, 0.015f, 0.015f, g + 1.35f, g + 2.1f, new Color(0.45f, 0.4f, 0.3f));
            obra.Drum(8, c, 8, 0.12f, 0.16f, g + 1.08f, g + 1.36f, new Color(0.8f, 0.75f, 0.7f), true);
        }

        /// <summary>Montón bajo de piedra, teja rota y alguna viga: se pasa por encima.</summary>
        private void Escombros(World world, Mueble m, Vector3 c, Vector3 u, Vector3 v, float w, float d)
        {
            System.Random dice = new System.Random((int)(m.X * 100.0) * 17 + (int)(m.Y * 100.0));
            if (moderno) MontonReal(world, c, u, v, w, d, dice.Next(1000));
            int count = Mathf.RoundToInt(w * 26f);
            for (int k = 0; k < count; k++)
            {
                // Más juntos y más altos en el centro.
                float x = Next(dice, -1f, 1f) * Next(dice, 0.2f, 1f), y = Next(dice, -1f, 1f) * Next(dice, 0.2f, 1f), heap = Mathf.Max(0f, 1f - x * x - y * y) * 0.24f, turn = Next(dice, 0f, 3.14f);
                Vector3 p = c + u * (x * w * 0.5f) + v * (y * d * 0.5f), a = u * Mathf.Cos(turn) + v * Mathf.Sin(turn), b = v * Mathf.Cos(turn) - u * Mathf.Sin(turn);
                p.y = Cota(world, p.x, world.Height - p.z) + 0.05f + heap;
                if (dice.NextDouble() < 0.3)
                {
                    obra.Tubo(0, p - a * 0.16f, p + a * 0.16f + Vector3.up * 0.05f, 0.085f, 0.075f, 4, Shade(new Color(0.6f, 0.36f, 0.25f), Next(dice, 0.75f, 1.1f)), false, Vector3.up);
                    continue;
                }
                float size = Next(dice, 0.045f, 0.1f) + (k % 7 == 0 ? 0.07f : 0f), light = Next(dice, 0.8f, 1.15f);
                Vector3 up = (Vector3.up + a * Next(dice, -0.5f, 0.5f)).normalized;
                Vector3[] low = { p - a * size - b * size * 0.7f, p + a * size - b * size * 0.6f, p + a * size * 0.8f + b * size * 0.7f, p - a * size * 0.9f + b * size * 0.6f };
                Vector3 lift = up * size * 0.85f;
                Color stone = Shade(new Color(1f, 0.97f, 0.9f), light);
                for (int i = 0; i < 4; i++) obra.Quad(17, low[i] - Vector3.up * 0.08f, low[(i + 1) % 4] - Vector3.up * 0.08f, low[(i + 1) % 4] + lift, low[i] * 0.94f + p * 0.06f + lift, (low[i] + low[(i + 1) % 4]) / 2f - p, stone);
                obra.Quad(17, low[0] * 0.94f + p * 0.06f + lift, low[1] + lift, low[2] + lift, low[3] + lift, Vector3.up, stone);
            }
            if (dice.NextDouble() < 0.55)
            {
                Vector3 foot = c - u * (w * 0.42f), end = c + u * (w * 0.4f) + v * (d * 0.2f);
                foot.y = Cota(world, foot.x, world.Height - foot.z) + 0.08f;
                end.y = Cota(world, end.x, world.Height - end.z) + 0.42f;
                obra.Tubo(18, foot, end, 0.085f, 0.07f, 6, new Color(0.72f, 0.66f, 0.6f), true, Vector3.zero);
            }
        }
    }
}
