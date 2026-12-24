using System.Collections.Generic;
using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// Casas vividas por dentro: hogar con campana, alacena, vasar con platos, cantarera, arcón, aperos colgados, vigas
    /// y quinqué. Sirve para las plantas reales de Arén y para las casas de los demás mapas. Todo va pegado a la pared,
    /// con menos de 32 cm de fondo, o por encima de la cabeza: no hay cuerpo nuevo en el núcleo ni estorba el paso.
    /// </summary>
    public sealed partial class BattlefieldView
    {
        /// <summary>Con qué se construye en cada mapa: cajas y rodillos con cotas contadas desde el suelo de la casa.</summary>
        private abstract class Taller
        {
            /// <param name="m">Superficie: 0 color liso, 3 piedra, 4 cal, 8 madera.</param>
            public abstract void Caja(int m, Vector3 at, Vector3 u, Vector3 n, float w, float d, float lo, float hi, Color c);
            public abstract void Rollo(Vector3 at, float r0, float r1, float lo, float hi, Color c);
        }

        private sealed class TallerPueblo : Taller
        {
            public Obra Obra;
            public float Suelo;
            public override void Caja(int m, Vector3 at, Vector3 u, Vector3 n, float w, float d, float lo, float hi, Color c) { Obra.Box(m, at, u, n, w, d, Suelo + lo, Suelo + hi, c); }
            public override void Rollo(Vector3 at, float r0, float r1, float lo, float hi, Color c) { Obra.Drum(0, at, 8, r0, r1, Suelo + lo, Suelo + hi, c, true); }
        }

        private sealed class TallerCasa : Taller
        {
            public BattlefieldView V;
            public override void Caja(int m, Vector3 at, Vector3 u, Vector3 n, float w, float d, float lo, float hi, Color c)
            {
                Material s = m == 8 ? V.wood : m == 3 ? V.stone : V.Paint(c);
                V.Static(Shapes.Cube, at + Vector3.up * ((lo + hi) / 2f), Quaternion.LookRotation(n), new Vector3(w, hi - lo, d), s);
            }
            public override void Rollo(Vector3 at, float r0, float r1, float lo, float hi, Color c)
            {
                float r = r0 + r1;
                V.Static(Shapes.Hex, at + Vector3.up * ((lo + hi) / 2f), Quaternion.identity, new Vector3(r, hi - lo, r), V.Paint(c));
            }
        }

        private const int Enseres = 6;
        private static readonly float[] AnchoEnser = { 1.3f, 1.05f, 1.1f, 1.0f, 1.0f, 0.9f };
        private static readonly Color Barro = new Color(0.58f, 0.33f, 0.2f), Loza = new Color(0.86f, 0.84f, 0.76f), Hollin = new Color(0.07f, 0.06f, 0.05f), Hierro = new Color(0.16f, 0.16f, 0.17f);

        /// <summary>Un enser contra la pared. «at» es el punto del muro a ras de suelo, «u» corre por él y «n» mira al cuarto.</summary>
        private static void Enser(Taller t, int kind, Vector3 at, Vector3 u, Vector3 n, float ceiling, System.Random dice)
        {
            Color plank = Shade(Color.white, Next(dice, 0.75f, 1.05f));
            switch (kind)
            {
                case 0:
                    // Hogar: poyo, jambas, dintel y campana que se estrecha hasta el techo.
                    t.Caja(3, at + n * 0.16f, u, n, 1.3f, 0.32f, 0f, 0.14f, Color.white);
                    foreach (float s in new[] { -1f, 1f }) t.Caja(3, at + n * 0.14f + u * (0.56f * s), u, n, 0.18f, 0.28f, 0.14f, 1.2f, Color.white);
                    t.Caja(0, at + n * 0.015f, u, n, 0.94f, 0.03f, 0.14f, 1.2f, Hollin);
                    t.Caja(8, at + n * 0.15f, u, n, 1.36f, 0.32f, 1.2f, 1.34f, plank);
                    float top = Mathf.Max(1.6f, ceiling);
                    for (int i = 0; i < 4; i++) t.Caja(4, at + n * (0.14f - 0.015f * i), u, n, 1.2f - 0.17f * i, 0.28f - 0.03f * i, Mathf.Lerp(1.34f, top, i / 4f), Mathf.Lerp(1.34f, top, (i + 1) / 4f), new Color(0.88f, 0.84f, 0.76f));
                    for (int i = 0; i < 3; i++) t.Caja(8, at + n * (0.1f + 0.05f * i) + u * (0.05f * (i - 1)), (u + n * (0.25f * (i - 1))).normalized, Vector3.Cross(Vector3.up, (u + n * (0.25f * (i - 1))).normalized), 0.5f, 0.08f, 0.14f + 0.05f * (i % 2), 0.22f + 0.05f * (i % 2), Shade(plank, 0.5f));
                    t.Rollo(at + n * 0.16f + u * 0.02f, 0.13f, 0.15f, 0.42f, 0.62f, Hierro);
                    t.Caja(0, at + n * 0.16f + u * 0.02f, u, n, 0.02f, 0.02f, 0.62f, 1.2f, Hierro);
                    t.Rollo(at + n * 0.15f - u * 0.42f, 0.05f, 0.05f, 1.34f, 1.5f, Loza);
                    t.Rollo(at + n * 0.15f + u * 0.4f, 0.06f, 0.04f, 1.34f, 1.56f, Barro);
                    break;
                case 1:
                    // Alacena de dos cuerpos: puertas abajo, baldas con loza arriba.
                    t.Caja(8, at + n * 0.15f, u, n, 1.05f, 0.3f, 0f, 0.84f, plank);
                    foreach (float s in new[] { -1f, 1f })
                    {
                        t.Caja(8, at + n * 0.305f + u * (0.25f * s), u, n, 0.44f, 0.02f, 0.1f, 0.76f, Shade(plank, 0.8f));
                        t.Caja(0, at + n * 0.32f + u * (0.06f * s), u, n, 0.025f, 0.02f, 0.4f, 0.48f, Hierro);
                        t.Caja(8, at + n * 0.11f + u * (0.5f * s), u, n, 0.05f, 0.22f, 0.84f, 1.85f, plank);
                    }
                    t.Caja(8, at + n * 0.01f, u, n, 0.95f, 0.02f, 0.84f, 1.85f, Shade(plank, 0.6f));
                    t.Caja(8, at + n * 0.12f, u, n, 1.1f, 0.26f, 1.85f, 1.91f, plank);
                    for (int row = 0; row < 2; row++)
                    {
                        float shelf = 1.18f + 0.34f * row;
                        t.Caja(8, at + n * 0.11f, u, n, 0.95f, 0.2f, shelf, shelf + 0.03f, plank);
                    }
                    for (int i = 0; i < 9; i++)
                    {
                        float y = (i / 3 == 0 ? 0.84f : i / 3 == 1 ? 1.21f : 1.55f), x = -0.3f + 0.3f * (i % 3) + Next(dice, -0.04f, 0.04f);
                        if (dice.NextDouble() < 0.4) t.Rollo(at + n * 0.12f + u * x, 0.06f, 0.045f, y, y + Next(dice, 0.14f, 0.22f), dice.NextDouble() < 0.5 ? Barro : Loza);
                        else t.Caja(0, at + n * 0.05f + u * x, u, n, 0.2f, 0.02f, y, y + 0.2f, Loza);
                    }
                    break;
                case 2:
                    // Arcón con mantas dobladas y vasar con platos encima.
                    t.Caja(8, at + n * 0.15f, u, n, 1.05f, 0.3f, 0.05f, 0.46f, plank);
                    t.Caja(8, at + n * 0.155f, u, n, 1.1f, 0.31f, 0.46f, 0.52f, Shade(plank, 0.85f));
                    foreach (float s in new[] { -1f, 1f }) t.Caja(0, at + n * 0.302f + u * (0.32f * s), u, n, 0.05f, 0.012f, 0.05f, 0.52f, Hierro);
                    t.Caja(0, at + n * 0.15f - u * 0.2f, u, n, 0.5f, 0.24f, 0.52f, 0.6f, new Color(0.52f, 0.2f, 0.16f));
                    t.Caja(0, at + n * 0.15f - u * 0.19f, u, n, 0.46f, 0.22f, 0.6f, 0.67f, new Color(0.72f, 0.68f, 0.56f));
                    t.Caja(8, at + n * 0.1f, u, n, 1.1f, 0.2f, 1.5f, 1.54f, plank);
                    foreach (float s in new[] { -1f, 1f }) t.Caja(8, at + n * 0.07f + u * (0.42f * s), u, n, 0.05f, 0.14f, 1.34f, 1.5f, plank);
                    for (int i = 0; i < 4; i++) t.Caja(0, at + n * 0.04f + u * (-0.36f + 0.24f * i), u, n, 0.2f, 0.02f, 1.54f, 1.74f, i % 2 == 0 ? Loza : new Color(0.62f, 0.7f, 0.72f));
                    break;
                case 3:
                    // Cantarera: tres cántaros en su banco.
                    t.Caja(8, at + n * 0.15f, u, n, 1f, 0.28f, 0.4f, 0.46f, plank);
                    foreach (float s in new[] { -1f, 1f }) t.Caja(8, at + n * 0.15f + u * (0.46f * s), u, n, 0.06f, 0.26f, 0f, 0.4f, plank);
                    for (int i = -1; i <= 1; i++)
                    {
                        Vector3 p = at + n * 0.15f + u * (0.31f * i);
                        t.Rollo(p, 0.08f, 0.135f, 0.46f, 0.66f, Barro);
                        t.Rollo(p, 0.135f, 0.06f, 0.66f, 0.84f, Barro);
                        t.Rollo(p, 0.05f, 0.06f, 0.84f, 0.92f, Shade(Barro, 0.85f));
                    }
                    break;
                case 4:
                    // Percha con aperos: azada, criba, soga y una chaqueta.
                    t.Caja(8, at + n * 0.02f, u, n, 1f, 0.04f, 1.72f, 1.82f, plank);
                    t.Caja(8, at + n * 0.06f - u * 0.38f, u, n, 0.035f, 0.035f, 0.35f, 1.75f, Shade(plank, 0.8f));
                    t.Caja(0, at + n * 0.1f - u * 0.38f, u, n, 0.18f, 0.12f, 0.33f, 0.37f, Hierro);
                    t.Caja(0, at + n * 0.08f - u * 0.06f, u, n, 0.4f, 0.1f, 1.02f, 1.7f, new Color(0.24f, 0.22f, 0.19f));
                    foreach (float s in new[] { -1f, 1f }) t.Caja(0, at + n * 0.08f + u * (-0.06f + 0.24f * s), u, n, 0.1f, 0.09f, 1.1f, 1.62f, new Color(0.2f, 0.185f, 0.16f));
                    t.Caja(0, at + n * 0.05f + u * 0.36f, u, n, 0.16f, 0.06f, 1.3f, 1.7f, new Color(0.66f, 0.56f, 0.36f));
                    break;
                default:
                    // Sacos de grano apilados y una cesta.
                    for (int i = 0; i < 5; i++)
                    {
                        float x = i < 3 ? -0.3f + 0.3f * i : -0.15f + 0.3f * (i - 3), y = i < 3 ? 0f : 0.26f;
                        t.Rollo(at + n * 0.16f + u * x, 0.15f, 0.13f, y, y + 0.28f, Shade(new Color(0.62f, 0.54f, 0.38f), Next(dice, 0.85f, 1.1f)));
                    }
                    t.Rollo(at + n * 0.16f + u * 0.38f, 0.12f, 0.15f, 0.28f, 0.44f, new Color(0.56f, 0.42f, 0.24f));
                    break;
            }
        }

        /// <summary>Quinqué colgado, siempre por encima de la cabeza.</summary>
        private static void Quinque(Taller t, Vector3 at, float ceiling)
        {
            if (ceiling < 2.5f) return;
            float low = Mathf.Max(2.05f, ceiling - 0.75f);
            t.Caja(0, at, Vector3.right, Vector3.forward, 0.015f, 0.015f, low + 0.3f, ceiling, Hierro);
            t.Rollo(at, 0.07f, 0.09f, low, low + 0.08f, new Color(0.6f, 0.46f, 0.2f));
            t.Rollo(at, 0.045f, 0.035f, low + 0.08f, low + 0.24f, new Color(0.95f, 0.9f, 0.72f));
            t.Rollo(at, 0.17f, 0.05f, low + 0.24f, low + 0.32f, Hierro);
        }

        /// <summary>Muebles de una planta real: los tramos de pared sin puerta ni ventana.</summary>
        private void AmueblarPlanta(World world, Planta p, Vector2[] inner, float floor, float ceiling)
        {
            Vector2 middle = Vector2.zero;
            foreach (Vector2 v in inner) middle += v / inner.Length;
            System.Random dice = new System.Random((int)(middle.x * 131f) ^ (int)(middle.y * 977f));
            TallerPueblo t = new TallerPueblo { Obra = obra, Suelo = floor + 0.05f };
            float high = ceiling - floor - 0.05f;
            obra.Dentro = true;
            bool civic = p.Style == "silleria" || p.Style == "escuela";
            int kind = dice.Next(Enseres), hearths = 0, wall = -1;
            float widest = 0f;
            foreach (Mueble m in world.Muebles) if (m.Kind == "hogar" && p.Contains(m.X, m.Y)) hearths++;
            for (int i = 0; i < p.Sides; i++)
            {
                double[] s = p.Side(i);
                Vector2 u = new Vector2((float)s[2], (float)s[3]), start = new Vector2((float)s[0], (float)s[1]), a = inner[i], b = inner[(i + 1) % inner.Length];
                float from = Vector2.Dot(a - start, u) + 0.12f, to = Vector2.Dot(b - start, u) - 0.12f;
                if (i != p.DoorEdge && to - from > widest) { widest = to - from; wall = i; }
                if (civic) continue;
                Vector3 along = new Vector3(u.x, 0f, -u.y), inward = -new Vector3(u.y, 0f, u.x);
                float[][] open = i < huecosDentro.Count ? huecosDentro[i] : new float[0][];
                for (float at = from; at < to - 0.8f;)
                {
                    int k = kind % Enseres;
                    if (k == 0 && hearths > 0) { kind++; continue; }
                    float w = AnchoEnser[k], c = at + w / 2f;
                    bool free = at + w <= to;
                    if (i == p.DoorEdge && Mathf.Abs(c - (float)p.DoorOffset) < (float)Planta.DoorWidth / 2f + w / 2f + 0.3f) free = false;
                    foreach (float[] v in open) if (v[0] - 0.08f < at + w && v[1] + 0.08f > at) free = false;
                    // Lo que ya trae el escenario (camas, toneles, leña) manda: nada se mete dentro.
                    Vector2 q = start + u * c + new Vector2(-u.y, u.x) * PuebloWall;
                    foreach (Mueble m in world.Muebles)
                    {
                        float dx = (float)m.X - q.x, dy = (float)m.Y - q.y, reach = w / 2f + (float)System.Math.Max(m.Width, m.Depth) / 2f;
                        if (dx * dx + dy * dy < reach * reach) free = false;
                    }
                    if (!free)
                    {
                        at += 0.35f;
                        continue;
                    }
                    Enser(t, k, obra.P(q.x, q.y, 0f), along, inward, high, dice);
                    if (k == 0) hearths++;
                    kind++;
                    at += w + Next(dice, 0.7f, 1.9f);
                }
            }
            if (civic && wall >= 0 && widest > 2.6f)
            {
                double[] s = p.Side(wall);
                Vector2 u = new Vector2((float)s[2], (float)s[3]), m = (inner[wall] + inner[(wall + 1) % inner.Length]) / 2f;
                Vector3 along = new Vector3(u.x, 0f, -u.y), inward = -new Vector3(u.y, 0f, u.x), at = obra.P(m.x, m.y, 0f);
                if (p.Style == "escuela")
                {
                    t.Caja(8, at + inward * 0.03f, along, inward, 2.5f, 0.05f, 0.95f, 2.05f, Color.white);
                    t.Caja(0, at + inward * 0.06f, along, inward, 2.36f, 0.03f, 1.02f, 1.98f, new Color(0.1f, 0.15f, 0.13f));
                }
                else
                {
                    // Retablo de madera, plano contra el muro, con mesa de altar estrecha.
                    Color gilt = new Color(0.56f, 0.42f, 0.18f);
                    t.Caja(3, at + inward * 0.15f, along, inward, 2f, 0.3f, 0f, 1f, Color.white);
                    t.Caja(0, at + inward * 0.155f, along, inward, 2.06f, 0.31f, 1f, 1.05f, Loza);
                    t.Caja(8, at + inward * 0.05f, along, inward, 2.5f, 0.1f, 1.05f, Mathf.Min(high - 0.4f, 3.6f), Shade(Color.white, 0.6f));
                    for (int k = -2; k <= 2; k++) t.Caja(0, at + inward * 0.12f + along * (0.6f * k), along, inward, 0.1f, 0.06f, 1.05f, Mathf.Min(high - 0.4f, 3.6f), gilt);
                    t.Caja(0, at + inward * 0.12f, along, inward, 2.6f, 0.08f, Mathf.Min(high - 0.4f, 3.6f), Mathf.Min(high - 0.28f, 3.72f), gilt);
                }
            }
            // Vigas de lado a lado, paralelas a la puerta, recortadas a la planta.
            if (p.Style != "silleria" && p.DoorEdge >= 0)
            {
                double[] s = p.Side(p.DoorEdge);
                Vector2 u = new Vector2((float)s[2], (float)s[3]), w = new Vector2(-u.y, u.x);
                float low = float.MaxValue, top = float.MinValue;
                foreach (Vector2 v in inner) { low = Mathf.Min(low, Vector2.Dot(v, w)); top = Mathf.Max(top, Vector2.Dot(v, w)); }
                List<float> cut = new List<float>();
                for (float d = low + 0.45f; d < top - 0.2f; d += 0.85f)
                {
                    cut.Clear();
                    for (int i = 0; i < inner.Length; i++)
                    {
                        Vector2 a = inner[i], b = inner[(i + 1) % inner.Length];
                        float da = Vector2.Dot(a, w) - d, db = Vector2.Dot(b, w) - d;
                        if (da < 0f == db < 0f) continue;
                        cut.Add(Vector2.Dot(Vector2.Lerp(a, b, da / (da - db)), u));
                    }
                    cut.Sort();
                    for (int i = 0; i + 1 < cut.Count; i += 2)
                    {
                        if (cut[i + 1] - cut[i] < 0.6f) continue;
                        Vector2 m = u * ((cut[i] + cut[i + 1]) / 2f) + w * d;
                        t.Caja(8, obra.P(m.x, m.y, 0f), new Vector3(u.x, 0f, -u.y), new Vector3(w.x, 0f, -w.y), cut[i + 1] - cut[i], 0.13f, high - 0.17f, high, Shade(Color.white, 0.62f));
                    }
                }
            }
            if (!civic) Quinque(t, obra.P(middle.x, middle.y, 0f), high);
            obra.Dentro = false;
        }

        /// <summary>Lo mismo en las casas rectangulares: el centro de cada pared libre, vigas y quinqué.</summary>
        private void AmueblarCasa(House h)
        {
            TallerCasa t = new TallerCasa { V = this };
            System.Random dice = new System.Random((int)(h.X0 * 131.0) ^ (int)(h.Y0 * 977.0));
            double wall = House.WallThickness;
            int kind = dice.Next(Enseres);
            bool hearth = false;
            for (int edge = 0; edge < 4; edge++)
            {
                double length = h.EdgeLength(edge);
                // Los enseres de antes van a 0,28 y 0,72 de la pared; en las cortas no cabe nada en medio.
                if (length < 5.8) continue;
                bool onX = edge < 2, clear = true;
                double at = (onX ? h.Y0 : h.X0) + length / 2.0;
                foreach (Door d in h.Doors) if (d.Edge == edge && System.Math.Abs(length / 2.0 - d.Offset) < House.DoorWidth / 2.0 + 1.0) clear = false;
                if (!clear) continue;
                int k = kind++ % Enseres;
                if (k == 0 && hearth) k = kind++ % Enseres;
                hearth |= k == 0;
                Vector3 n = edge == 0 ? Vector3.right : edge == 1 ? -Vector3.right : edge == 2 ? -Vector3.forward : Vector3.forward;
                double x = onX ? (edge == 0 ? h.X0 + wall : h.X1 - wall) : at, y = onX ? at : edge == 2 ? h.Y0 + wall : h.Y1 - wall;
                Enser(t, k, session.ToWorld(x, y) + Vector3.up * 0.03f, Vector3.Cross(Vector3.up, n), n, HouseWallHeight - 0.14f, dice);
            }
            double cx = (h.X0 + h.X1) / 2.0, cy = (h.Y0 + h.Y1) / 2.0;
            bool wide = h.X1 - h.X0 > h.Y1 - h.Y0;
            double run = wide ? h.X1 - h.X0 : h.Y1 - h.Y0, span = (wide ? h.Y1 - h.Y0 : h.X1 - h.X0) - 2.0 * wall;
            for (double d = 0.9; d < run - 0.6; d += 1.1)
            {
                double x = wide ? h.X0 + d : cx, y = wide ? cy : h.Y0 + d;
                Static(Shapes.Cube, session.ToWorld(x, y) + Vector3.up * (HouseWallHeight - 0.2f), Quaternion.identity, new Vector3(wide ? 0.12f : (float)span, 0.15f, wide ? (float)span : 0.12f), oldTimber != null ? oldTimber : wood);
            }
            Quinque(t, session.ToWorld(cx, cy), HouseWallHeight - 0.14f);
        }
    }
}
