using System.Collections.Generic;
using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// Lo que hay junto a la carretera nacional (gasolinera, rótulos, parada), en la fuente vieja y en las granjas de Sobrecastell.
    /// Formas propias hechas a ojo, sin nombres ni emblemas de negocios de verdad.
    /// </summary>
    public sealed partial class BattlefieldView
    {
        private static readonly Color Blanco = new Color(1.1f, 1.1f, 1.08f), Azul = new Color(0.1f, 0.24f, 0.52f), Chapa = new Color(0.66f, 0.68f, 0.7f), Oscuro = new Color(0.1f, 0.1f, 0.11f), Remanso = new Color(0.2f, 0.24f, 0.19f);

        /// <summary>Dibuja el objeto si es de los de este archivo. Lo que tiene cara mira hacia v.</summary>
        private bool PuebloNacional(Mueble m, Vector3 c, Vector3 u, Vector3 v, float w, float d, float g)
        {
            System.Action<int, float, float, float, float, float, float, Color> box = (s, x, y, bw, bd, from, to, color) => obra.Box(s, c + u * x + v * y, u, v, bw, bd, g + from, g + to, color);
            switch (m.Kind)
            {
                case "canos": Canos(box, c, u, v, w, d, g); return true;
                case "lavadero": Lavadero(box, c, u, v, w, d, g); return true;
                case "silo": Silo(c, u, v, w, g); return true;
                case "marquesina":
                    // Cubierta blanca con canto azul y placas de luz por debajo.
                    box(0, 0f, 0f, w, d, 4.9f, 5.55f, Blanco);
                    box(0, 0f, 0f, w + 0.06f, d + 0.06f, 5.02f, 5.2f, Azul);
                    box(0, 0f, 0f, w - 0.5f, d - 0.5f, 5.55f, 5.6f, Shade(Chapa, 0.8f));
                    int luces = Mathf.Max(2, Mathf.RoundToInt(w / 4.5f));
                    for (int k = 0; k < luces; k++)
                        foreach (float y in new[] { -0.25f, 0.25f }) box(0, ((k + 0.5f) / luces - 0.5f) * w, y * d, 0.7f, 0.7f, 4.86f, 4.9f, new Color(1.2f, 1.2f, 1.12f));
                    Letrero("GASOLINERA", c + v * (d / 2f + 0.05f) + Vector3.up * (g + 5.24f), v, w * 0.4f, 0.27f, Azul);
                    return true;
                case "pilar":
                    // Pilar azul abierto en Y bajo la cubierta.
                    box(0, 0f, 0f, 0.55f, 0.55f, -0.4f, 0.25f, Shade(Chapa, 0.9f));
                    box(0, 0f, 0f, 0.3f, 0.3f, 0.25f, 3.5f, Azul);
                    foreach (float e in new[] { -1f, 1f }) obra.Tubo(0, c + Vector3.up * (g + 3.4f), c + u * (e * 1.5f) + Vector3.up * (g + 4.92f), 0.14f, 0.12f, 8, Azul, true, Vector3.zero);
                    return true;
                case "surtidor":
                    box(3, 0f, 0f, w + 1f, d + 0.6f, -0.2f, 0.12f, new Color(0.95f, 0.95f, 0.93f));
                    box(0, 0f, 0f, w, d, 0.12f, 1.35f, Blanco);
                    box(0, 0f, 0f, w + 0.02f, d + 0.02f, 0.75f, 0.9f, Azul);
                    box(0, 0f, 0f, w - 0.08f, d - 0.06f, 1.35f, 1.85f, Shade(Chapa, 0.5f));
                    foreach (float e in new[] { -1f, 1f })
                    {
                        box(0, 0f, e * (d / 2f - 0.02f), w - 0.2f, 0.03f, 1.45f, 1.72f, Oscuro);
                        // Mangueras colgadas a los lados.
                        Vector3 a = c + u * (e * (w / 2f + 0.03f)) + Vector3.up * (g + 1.4f), b = a + u * (e * 0.12f) - Vector3.up * 1f;
                        obra.Tubo(0, a, b, 0.02f, 0.02f, 5, Oscuro, false, Vector3.zero);
                        obra.Tubo(0, b, a + v * 0.16f - Vector3.up * 0.3f, 0.02f, 0.02f, 5, Oscuro, false, Vector3.zero);
                        box(0, e * (w / 2f + 0.04f), 0.16f, 0.07f, 0.16f, 0.98f, 1.16f, Oscuro);
                    }
                    return true;
                case "precios":
                    // Poste de precios, visto desde los dos sentidos de la carretera.
                    foreach (float e in new[] { -1f, 1f }) box(0, e * (w / 2f - 0.1f), 0f, 0.14f, 0.14f, -0.4f, 5.6f, Shade(Chapa, 0.75f));
                    box(0, 0f, 0f, w, 0.22f, 1.9f, 5.6f, Blanco);
                    box(0, 0f, 0f, w + 0.02f, 0.24f, 4.75f, 5.6f, Azul);
                    foreach (float e in new[] { -1f, 1f })
                    {
                        Vector3 cara = c + v * (e * 0.14f) + Vector3.up * g, fuera = v * e;
                        Letrero("GAS", cara + Vector3.up * 4.9f, fuera, w * 0.7f, 0.5f, Blanco);
                        string[] filas = { "95 1.62", "98 1.78", "GO 1.54" };
                        for (int k = 0; k < 3; k++) Letrero(filas[k], cara + Vector3.up * (4.05f - k * 0.75f), fuera, w * 0.8f, 0.38f, Oscuro);
                    }
                    return true;
                case "porton":
                    // Persiana de chapa de una cochera, arrimada a la fachada.
                    box(0, 0f, 0f, w + 0.24f, d, 0f, 2.95f, Shade(Chapa, 0.6f));
                    for (int k = 0; k < 14; k++) box(0, 0f, 0.05f, w, d, k * 0.2f, k * 0.2f + 0.17f, Shade(new Color(0.42f, 0.5f, 0.44f), k % 2 == 0 ? 1f : 0.92f));
                    return true;
                case "parada":
                    foreach (float e in new[] { -1f, 1f })
                    {
                        box(0, e * (w / 2f - 0.05f), -d / 2f + 0.05f, 0.09f, 0.09f, -0.3f, 2.4f, Shade(Chapa, 0.55f));
                        box(0, e * (w / 2f - 0.05f), d / 2f - 0.05f, 0.09f, 0.09f, -0.3f, 2.4f, Shade(Chapa, 0.55f));
                        box(0, e * (w / 2f - 0.05f), 0f, 0.04f, d - 0.2f, 0.35f, 1.9f, new Color(0.55f, 0.64f, 0.68f));
                    }
                    box(0, 0f, -d / 2f + 0.05f, w - 0.2f, 0.04f, 0.35f, 1.9f, new Color(0.55f, 0.64f, 0.68f));
                    box(0, 0f, 0f, w + 0.3f, d + 0.3f, 2.4f, 2.52f, Azul);
                    box(8, 0f, -d / 2f + 0.35f, w - 0.5f, 0.38f, 0.42f, 0.48f, Color.white);
                    foreach (float e in new[] { -1f, 1f }) box(0, e * w * 0.3f, -d / 2f + 0.35f, 0.06f, 0.3f, -0.1f, 0.42f, Shade(Chapa, 0.55f));
                    Letrero("BUS", c + v * (d / 2f + 0.17f) + Vector3.up * (g + 2.42f), v, 0.5f, 0.09f, Blanco);
                    return true;
                case "rotulo_bar": Rotulo("BAR RESTAURANTE", box, c, u, v, w, g, 2.36f, new Color(0.5f, 0.1f, 0.08f), Blanco); return true;
                case "rotulo_hostal": Rotulo("HOSTAL", box, c, u, v, w, g, 5.5f, new Color(0.12f, 0.3f, 0.2f), Blanco); return true;
                case "rotulo_pizzeria": Rotulo("PIZZERIA", box, c, u, v, w, g, 2.36f, Blanco, new Color(0.55f, 0.1f, 0.08f)); return true;
                case "rotulo_tienda": Rotulo("TIENDA", box, c, u, v, w, g, 2.45f, Azul, Blanco); return true;
                case "rotulo_apartamentos": Rotulo("APARTAMENTOS", box, c, u, v, w, g, 2.36f, new Color(0.25f, 0.25f, 0.27f), Blanco); return true;
            }
            return false;
        }

        private void Rotulo(string text, System.Action<int, float, float, float, float, float, float, Color> box, Vector3 c, Vector3 u, Vector3 v, float w, float g, float at, Color board, Color ink)
        {
            box(0, 0f, 0f, w, 0.12f, at, at + 0.62f, board);
            box(0, 0f, 0f, w + 0.08f, 0.08f, at - 0.04f, at + 0.66f, Shade(Chapa, 0.6f));
            Letrero(text, c + v * 0.075f + Vector3.up * (g + at + 0.12f), v, w * 0.9f, 0.38f, ink);
        }

        // ---- la fuente vieja -----------------------------------------------------

        /// <summary>Frontal de sillería con dos caños que no paran, y su pila.</summary>
        private void Canos(System.Action<int, float, float, float, float, float, float, Color> box, Vector3 c, Vector3 u, Vector3 v, float w, float d, float g)
        {
            Color stone = new Color(1f, 0.95f, 0.86f), wet = new Color(0.62f, 0.6f, 0.56f);
            float back = -d / 2f + 0.25f;
            box(1, 0f, back, w, 0.5f, -0.6f, 2f, stone);
            box(3, 0f, back, w + 0.16f, 0.64f, 2f, 2.16f, stone);
            box(3, 0f, back, w * 0.36f, 0.56f, 2.16f, 2.6f, stone);
            box(3, 0f, back, w * 0.36f + 0.14f, 0.66f, 2.6f, 2.72f, stone);
            // La pila: cuatro paredes de losa y el agua dentro.
            float front = d / 2f - 0.11f, inner = back + 0.25f, pool = w - 0.8f;
            box(3, 0f, front, pool, 0.22f, -0.4f, 0.58f, stone);
            foreach (float e in new[] { -1f, 1f }) box(3, e * (pool / 2f - 0.11f), (front + inner) / 2f, 0.22f, front - inner, -0.4f, 0.58f, stone);
            box(0, 0f, (front + inner) / 2f, pool - 0.4f, front - inner, 0.1f, 0.47f, Remanso);
            foreach (float e in new[] { -1f, 1f })
            {
                Vector3 mouth = c + u * (e * w * 0.17f) + v * inner + Vector3.up * (g + 1.12f), tip = mouth + v * 0.26f;
                box(3, e * w * 0.17f, inner + 0.03f, 0.42f, 0.06f, 0.92f, 1.34f, wet);
                obra.Tubo(0, mouth, tip, 0.035f, 0.03f, 7, new Color(0.35f, 0.27f, 0.16f), true, Vector3.zero);
                obra.Tubo(0, tip, tip + v * 0.1f - Vector3.up * 0.25f, 0.022f, 0.026f, 6, new Color(0.72f, 0.8f, 0.82f), false, Vector3.zero);
                obra.Tubo(0, tip + v * 0.1f - Vector3.up * 0.25f, tip + v * 0.14f - Vector3.up * 0.66f, 0.026f, 0.034f, 6, new Color(0.72f, 0.8f, 0.82f), false, Vector3.zero);
            }
        }

        /// <summary>Lavadero: pilón largo partido en dos aguas, con losas inclinadas de frotar en los bordes.</summary>
        private void Lavadero(System.Action<int, float, float, float, float, float, float, Color> box, Vector3 c, Vector3 u, Vector3 v, float w, float d, float g)
        {
            Color stone = new Color(0.98f, 0.94f, 0.86f), worn = new Color(1.08f, 1.05f, 0.98f);
            const float thick = 0.3f, rim = 0.74f, slab = 0.42f;
            foreach (float e in new[] { -1f, 1f })
            {
                box(1, 0f, e * (d / 2f - thick / 2f), w, thick, -0.5f, rim - 0.1f, stone);
                box(1, e * (w / 2f - thick / 2f), 0f, thick, d, -0.5f, rim, stone);
                box(3, e * (w / 2f - thick / 2f), 0f, thick + 0.08f, d + 0.08f, rim, rim + 0.09f, worn);
                // Cada puesto, una losa inclinada hacia el agua.
                int places = Mathf.Max(3, Mathf.RoundToInt(w / 1.1f));
                float wide = (w - thick * 2f) / places;
                for (int k = 0; k < places; k++)
                {
                    Vector3 at = c + u * ((k + 0.5f) * wide - w / 2f + thick) + Vector3.up * g;
                    Vector3 o = at + v * (e * (d / 2f + 0.04f)), i = at + v * (e * (d / 2f - thick - slab * 0.6f)), s = u * (wide / 2f - 0.02f), high = Vector3.up * (rim + 0.02f), low = Vector3.up * (rim - 0.24f), t = Vector3.up * 0.1f;
                    Color tone = Shade(worn, 0.93f + 0.1f * Propio(at.x, at.z));
                    obra.Quad(3, o - s + high, o + s + high, i + s + low, i - s + low, Vector3.up, tone);
                    obra.Quad(3, o - s + high, o + s + high, o + s + high - t, o - s + high - t, v * e, tone);
                    obra.Quad(3, i - s + low, i + s + low, i + s + low - t, i - s + low - t, v * -e, tone);
                }
            }
            box(3, 0f, 0f, 0.24f, d - thick, -0.3f, rim - 0.12f, stone);
            box(0, 0f, 0f, w - thick * 2f + 0.02f, d - thick * 2f + 0.02f, 0f, 0.46f, Remanso);
        }

        // ---- granjas -------------------------------------------------------------

        /// <summary>Silo de pienso: cilindro de chapa sobre patas, con su tolva y la escalera.</summary>
        private void Silo(Vector3 c, Vector3 u, Vector3 v, float w, float g)
        {
            float r = w / 2f;
            Color tin = new Color(0.88f, 0.9f, 0.92f);
            for (int k = 0; k < 4; k++)
            {
                Vector3 leg = c + u * ((k % 2 * 2 - 1) * r * 0.72f) + v * ((k / 2 * 2 - 1) * r * 0.72f);
                obra.Box(0, leg, u, v, 0.1f, 0.1f, g - 0.5f, g + 2.4f, Shade(Chapa, 0.7f));
            }
            obra.Drum(0, c, 16, 0.18f, r, g + 0.9f, g + 2.2f, Shade(tin, 0.85f), false);
            for (int k = 0; k < 6; k++)
            {
                float y = g + 2.2f + k * 0.8f;
                obra.Drum(0, c, 16, r, r, y, y + 0.76f, Shade(tin, k % 2 == 0 ? 1f : 0.95f), false);
                obra.Drum(0, c, 16, r + 0.03f, r + 0.03f, y + 0.74f, y + 0.8f, Shade(tin, 0.72f), false);
            }
            obra.Drum(0, c, 16, r + 0.05f, 0.22f, g + 7f, g + 7.9f, Shade(tin, 0.92f), true);
            foreach (float e in new[] { -0.2f, 0.2f }) obra.Box(0, c + v * (r + 0.14f) + u * e, u, v, 0.04f, 0.04f, g, g + 7.2f, Shade(Chapa, 0.6f));
            for (int k = 0; k < 22; k++) obra.Box(0, c + v * (r + 0.14f), u, v, 0.4f, 0.03f, g + 0.3f + k * 0.32f, g + 0.33f + k * 0.32f, Shade(Chapa, 0.6f));
        }

        // ---- letras --------------------------------------------------------------

        /// <summary>Letras de 5 x 7, por filas de arriba abajo, una cifra hexadecimal doble por fila.</summary>
        private static readonly Dictionary<char, int[]> Letras = new Dictionary<char, int[]>
        {
            { 'A', new[] { 14, 17, 17, 31, 17, 17, 17 } }, { 'B', new[] { 30, 17, 17, 30, 17, 17, 30 } }, { 'D', new[] { 30, 17, 17, 17, 17, 17, 30 } }, { 'E', new[] { 31, 16, 16, 30, 16, 16, 31 } },
            { 'G', new[] { 14, 17, 16, 23, 17, 17, 14 } }, { 'H', new[] { 17, 17, 17, 31, 17, 17, 17 } }, { 'I', new[] { 14, 4, 4, 4, 4, 4, 14 } }, { 'L', new[] { 16, 16, 16, 16, 16, 16, 31 } },
            { 'M', new[] { 17, 27, 21, 21, 17, 17, 17 } }, { 'N', new[] { 17, 25, 21, 19, 17, 17, 17 } }, { 'O', new[] { 14, 17, 17, 17, 17, 17, 14 } }, { 'P', new[] { 30, 17, 17, 30, 16, 16, 16 } },
            { 'R', new[] { 30, 17, 17, 30, 20, 18, 17 } }, { 'S', new[] { 15, 16, 16, 14, 1, 1, 30 } }, { 'T', new[] { 31, 4, 4, 4, 4, 4, 4 } }, { 'U', new[] { 17, 17, 17, 17, 17, 17, 14 } },
            { 'Z', new[] { 31, 1, 2, 4, 8, 16, 31 } }, { '1', new[] { 4, 12, 4, 4, 4, 4, 14 } }, { '2', new[] { 14, 17, 1, 2, 4, 8, 31 } }, { '4', new[] { 2, 6, 10, 18, 31, 2, 2 } },
            { '5', new[] { 31, 16, 30, 1, 1, 17, 14 } }, { '6', new[] { 6, 8, 16, 30, 17, 17, 14 } }, { '7', new[] { 31, 1, 2, 4, 8, 8, 8 } }, { '8', new[] { 14, 17, 17, 14, 17, 17, 14 } },
            { '9', new[] { 14, 17, 17, 15, 1, 2, 12 } }, { '.', new[] { 0, 0, 0, 0, 0, 12, 12 } }
        };

        /// <summary>Texto centrado en 'at' (su borde de abajo), que se lee mirando contra 'facing'. Cabe en ancho x alto.</summary>
        private void Letrero(string text, Vector3 at, Vector3 facing, float width, float height, Color ink)
        {
            int columns = text.Length * 6 - 1;
            float cell = Mathf.Min(width / columns, height / 7f * 1.1f), tall = height / 7f;
            // De izquierda a derecha para quien mira el cartel de frente.
            Vector3 along = Vector3.Cross(facing, Vector3.up).normalized;
            for (int k = 0; k < text.Length; k++)
            {
                int[] rows;
                if (!Letras.TryGetValue(text[k], out rows)) continue;
                for (int row = 0; row < 7; row++)
                    for (int col = 0; col < 5; col++)
                    {
                        if ((rows[row] >> (4 - col) & 1) == 0) continue;
                        int run = 1;
                        while (col + run < 5 && (rows[row] >> (4 - col - run) & 1) == 1) run++;
                        float x0 = (k * 6 + col - columns / 2f) * cell, x1 = x0 + run * cell, y1 = (7 - row) * tall, y0 = y1 - tall;
                        obra.Quad(0, at + along * x0 + Vector3.up * y0, at + along * x1 + Vector3.up * y0, at + along * x1 + Vector3.up * y1, at + along * x0 + Vector3.up * y1, facing, ink);
                        col += run;
                    }
            }
        }

        // ---- pintura de la carretera ----------------------------------------------

        /// <summary>Líneas de la N-230 y de la A-2614 (Resources/Aren/rayas, de tools/aren_norte.py): bordes seguidos y eje a trazos.</summary>
        private void RayasCarretera(World world)
        {
            TextAsset text = arenHoy ? Resources.Load<TextAsset>("Aren/rayas") : null;
            if (text == null || arenOeste <= 0f) return;
            Color paint = new Color(1.12f, 1.12f, 1.08f);
            foreach (string line in text.text.Split('\n'))
            {
                string[] p = line.Trim().Split(' ');
                if (p.Length < 5 || p[0] == "#") continue;
                float half = float.Parse(p[0], System.Globalization.CultureInfo.InvariantCulture) / 2f - 0.45f, run = 0f;
                Vector2[] s = new Vector2[(p.Length - 1) / 2];
                for (int i = 0; i < s.Length; i++) s[i] = new Vector2(float.Parse(p[1 + i * 2], System.Globalization.CultureInfo.InvariantCulture) + arenOeste, float.Parse(p[2 + i * 2], System.Globalization.CultureInfo.InvariantCulture) + arenNorte);
                Vector2[] n = new Vector2[s.Length];
                for (int i = 0; i < s.Length; i++)
                {
                    Vector2 dir = (s[Mathf.Min(s.Length - 1, i + 1)] - s[Mathf.Max(0, i - 1)]).normalized;
                    n[i] = new Vector2(-dir.y, dir.x);
                }
                for (int i = 0; i + 1 < s.Length; i++)
                {
                    run += (s[i + 1] - s[i]).magnitude;
                    foreach (int lane in new[] { -1, 0, 1 })
                    {
                        if (lane == 0 && run % 12f > 5f) continue;
                        Vector2 a = s[i] + n[i] * (lane * half), b = s[i + 1] + n[i + 1] * (lane * half), m = (a + b) / 2f;
                        if (m.x < 1f || m.y < 1f || m.x > world.Width - 1 || m.y > world.Height - 1) continue;
                        // En los cruces la línea del borde se corta: al otro lado sigue habiendo asfalto.
                        Vector2 outside = m + n[i] * (lane * 2.4f);
                        if (FirmeEn(m.x, m.y) != 3 || lane != 0 && outside.x > 0f && outside.y > 0f && outside.x < world.Width && outside.y < world.Height && FirmeEn(outside.x, outside.y) == 3) continue;
                        Raya(world, a, b, n[i] * 0.07f, n[i + 1] * 0.07f, paint);
                    }
                }
            }
        }

        private void Raya(World world, Vector2 a, Vector2 b, Vector2 na, Vector2 nb, Color paint)
        {
            System.Func<Vector2, Vector3> at = q => obra.P(q.x, q.y, Cota(world, q.x, q.y) + 0.105f);
            obra.Quad(0, at(a - na), at(b - nb), at(b + nb), at(a + na), Vector3.up, paint);
        }
    }
}
