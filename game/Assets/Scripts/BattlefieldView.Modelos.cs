using System;
using System.Collections.Generic;
using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// Modelos CC0 de Poly Haven en los mapas v2: cajas, toneles, peñas y troncos. Vienen ya reducidos (PolyHavenImportador) y se
    /// cosen a la misma malla que lo demás, así que no cuestan un dibujado cada uno. Ocupan lo mismo que el mueble del núcleo.
    /// </summary>
    public sealed partial class BattlefieldView
    {
        /// <summary>Malla suelta con el pie en el origen, leída de Resources/Poli.</summary>
        private sealed class Molde
        {
            public Vector3 Mide;
            public Vector3[] P, N, G;
            public float[] Lado;
            public Vector2[] Uv;
            public int[] T;
            private static readonly Dictionary<string, Molde> leidos = new Dictionary<string, Molde>();

            public static Molde De(string name)
            {
                Molde m;
                if (leidos.TryGetValue(name, out m)) return m;
                TextAsset a = Resources.Load<TextAsset>("Poli/" + name);
                return leidos[name] = a != null ? new Molde(a.bytes) : null;
            }

            private Molde(byte[] b)
            {
                int n = BitConverter.ToInt32(b, 0), at = 8;
                T = new int[BitConverter.ToInt32(b, 4)];
                Func<float> lee = () => { at += 4; return BitConverter.ToSingle(b, at - 4); };
                Func<Vector3> tres = () => { float x = lee(), y = lee(); return new Vector3(x, y, lee()); };
                Mide = tres();
                P = new Vector3[n];
                N = new Vector3[n];
                G = new Vector3[n];
                Lado = new float[n];
                Uv = new Vector2[n];
                for (int i = 0; i < n; i++)
                {
                    P[i] = tres();
                    N[i] = tres();
                    float u = lee();
                    Uv[i] = new Vector2(u, lee());
                    G[i] = tres();
                    Lado[i] = lee();
                }
                for (int i = 0; i < T.Length; i++, at += 2) T[i] = BitConverter.ToUInt16(b, at);
            }
        }

        /// <summary>Caja militar o de madera a lo largo de 'u', con las medidas pedidas.</summary>
        private bool CajaReal(bool militar, bool abierta, Vector3 pie, Vector3 u, Vector3 v, float w, float h, float d, Color tono)
        {
            Molde q = Molde.De(!militar ? "caja_madera" : abierta ? "caja_abierta" : "caja_guerra");
            if (q == null) return false;
            // La abierta trae la tapa apoyada al lado: conserva su proporción.
            Vector3 e = abierta ? Vector3.one * (w / q.Mide.x) : new Vector3(w / q.Mide.x, h / q.Mide.y, d / q.Mide.z);
            return obra.Poli(militar ? CajaGuerra : CajaMadera, q, pie, u, v, e, tono);
        }

        /// <summary>Munición y víveres: pilas de cajas, a veces con un tonel o con la de arriba abierta.</summary>
        private bool CajasReales(Mueble m, Vector3 c, Vector3 u, Vector3 v, float w, float d, float g)
        {
            System.Random dice = new System.Random((int)(m.X * 100.0) + (int)(m.Y * 13.0));
            int across = Mathf.Max(1, Mathf.RoundToInt(w / 0.95f));
            float wide = w / across;
            for (int k = 0; k < across; k++)
            {
                Vector3 en = c + u * (((k + 0.5f) / across - 0.5f) * w) + Vector3.up * (g - 0.05f);
                int caso = dice.Next(4);
                if (caso == 0)
                {
                    // Tonel de pie y una caja pequeña arrimada.
                    if (!obra.Poli(Tonel, Molde.De("tonel"), en - u * (wide * 0.5f - 0.36f), u, v, new Vector3(0.96f, 1.02f, 0.96f), Color.white)) return false;
                    CajaReal(false, false, en + u * (wide * 0.5f - 0.2f), v, u, d * 0.95f, 0.34f, 0.36f, Color.white);
                    continue;
                }
                float level = 0f;
                int high = 2 + dice.Next(2);
                for (int j = 0; j < high; j++)
                {
                    bool militar = caso == 1 || caso == 2 && j > 0;
                    float turn = Next(dice, -0.08f, 0.08f), tall = militar ? 0.3f : 0.36f, claro = Next(dice, 0.86f, 1.08f);
                    Vector3 a = u * Mathf.Cos(turn) + v * Mathf.Sin(turn), b = v * Mathf.Cos(turn) - u * Mathf.Sin(turn), pie = en + Vector3.up * level;
                    if (militar && j == high - 1 && j > 0 && dice.Next(2) == 0) CajaReal(true, true, pie, a, b, wide * 0.8f, 0f, 0f, Shade(Color.white, claro));
                    else
                        foreach (float s in new[] { -1f, 1f })
                        {
                            if (j == high - 1 && j > 0 && s > 0f && dice.Next(3) == 0) continue;
                            if (!CajaReal(militar, false, pie + b * (s * d * 0.25f) + a * Next(dice, -0.04f, 0.04f), a, b, wide * 0.93f, tall, d * 0.47f, Shade(Color.white, claro))) return false;
                        }
                    level += tall;
                }
            }
            return true;
        }

        /// <summary>La peña escaneada solo tiene cara por delante: van dos, espalda con espalda.</summary>
        private bool PenascoReal(Mueble m, Vector3 c, Vector3 u, Vector3 v, float w, float d, float g)
        {
            Molde q = Molde.De("penasco");
            if (q == null) return false;
            System.Random chip = new System.Random((int)(m.X * 100.0) + (int)(m.Y * 7.0));
            float alto = Mathf.Min(1.5f, (w + d) * 0.42f) + 0.35f;
            Color tono = Shade(new Color(1.12f, 1.06f, 0.98f), Next(chip, 0.95f, 1.2f));
            foreach (float s in new[] { -1f, 1f })
                obra.Poli(Penasco, q, c + v * (s * d * 0.23f) + Vector3.up * (g - 0.35f), u * s, v * s, new Vector3(w * Next(chip, 1.05f, 1.2f) / q.Mide.x, alto * Next(chip, 0.9f, 1.1f) / q.Mide.y, d * 0.62f / q.Mide.z), tono);
            return true;
        }

        /// <summary>Alfombra de cascotes bajo las piedras sueltas de un montón de escombros.</summary>
        private void MontonReal(World world, Vector3 c, Vector3 u, Vector3 v, float w, float d, int semilla)
        {
            const int gajos = 12, aros = 4;
            Func<int, int, Vector3> punto = (i, j) =>
            {
                float a = j % gajos * Mathf.PI * 2f / gajos, r = i / (float)aros, orilla = 0.75f + 0.45f * Mathf.PerlinNoise(semilla + Mathf.Cos(a) * 1.4f, semilla + Mathf.Sin(a) * 1.4f);
                Vector3 p = c + u * (Mathf.Cos(a) * r * orilla * w * 0.58f) + v * (Mathf.Sin(a) * r * orilla * d * 0.66f);
                p.y = Cota(world, p.x, world.Height - p.z) + (i == aros ? -0.05f : 0.03f + (1f - r * r) * 0.3f * (0.6f + 0.8f * Mathf.PerlinNoise(p.x * 1.9f, p.z * 1.9f)));
                return p;
            };
            for (int i = 0; i < aros; i++)
                for (int j = 0; j < gajos; j++)
                    obra.Quad(Cascote, punto(i, j), punto(i, j + 1), punto(i + 1, j + 1), punto(i + 1, j), Vector3.up, Color.white);
        }

        /// <summary>Un tronco seco cerca de un árbol; tan bajo que se pisa.</summary>
        private void TroncoCaido(World world, double[] t, int seed)
        {
            Molde q = Molde.De("tronco");
            if (q == null) return;
            System.Random dice = new System.Random(seed * 31 + 5);
            float giro = Next(dice, 0f, 6.28f), otro = Next(dice, 0f, 6.28f), x = (float)t[0] + Mathf.Cos(giro) * 2.2f, y = (float)t[1] + Mathf.Sin(giro) * 2.2f;
            if (world.Covered(x, y) || x < 3f || y < 3f || x > world.Width - 3.0 || y > world.Height - 3.0) return;
            Vector3 a = obra.P(x, y, 0f), dir = new Vector3(Mathf.Cos(otro), 0f, Mathf.Sin(otro)), p = a - dir * 1.4f, r = a + dir * 1.4f;
            p.y = CotaDibujada(world, p.x, (float)world.Height - p.z);
            r.y = CotaDibujada(world, r.x, (float)world.Height - r.z);
            // En una calle o en una ladera muy pina quedaría en el aire.
            if (Mathf.Abs(p.y - r.y) > 1.6f || world.Paving != null && world.Paving[(int)y * (int)world.Width + (int)x] > 0) return;
            Vector3 u = (r - p).normalized, v = Vector3.Cross(Vector3.up, u).normalized;
            obra.Poli(Tronco, q, (p + r) / 2f - Vector3.up * 0.05f, u, v, Vector3.one * Next(dice, 0.8f, 1.25f), Shade(new Color(1.2f, 1.14f, 1.05f), Next(dice, 0.95f, 1.2f)));
        }
    }
}
