using System.Collections.Generic;
using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// Arroyos que se vadean ('arroyo' en el escenario): cauce de grava clara, lámina de agua que corre y bocas de los puentes.
    /// El hueco ya viene excavado en las cotas; donde el terreno no se puede tocar, el agua va pegada al suelo.
    /// </summary>
    public sealed partial class BattlefieldView
    {
        private const int CauceCelda = 16;
        private static Dictionary<long, List<double[]>> cauces;
        private Material aguaClara;

        private static void PreparaCauces(World world)
        {
            cauces = null;
            if (world.Arroyos.Length == 0) return;
            cauces = new Dictionary<long, List<double[]>>();
            foreach (double[] a in world.Arroyos)
                for (int i = 0; i + Scenario.ArroyoCampos <= a.Length; i += Scenario.ArroyoCampos)
                {
                    double[] p = { a[i + 4], a[i + 5], a[i + 6], a[i], a[i + 1], a[i + 2] };
                    float r = (float)p[2] + 7f;
                    for (int x = Mathf.FloorToInt((float)(p[0] - r) / CauceCelda); x <= Mathf.FloorToInt((float)(p[0] + r) / CauceCelda); x++)
                        for (int y = Mathf.FloorToInt((float)(p[1] - r) / CauceCelda); y <= Mathf.FloorToInt((float)(p[1] + r) / CauceCelda); y++)
                        {
                            long k = x * 100000L + y;
                            List<double[]> l;
                            if (!cauces.TryGetValue(k, out l)) cauces[k] = l = new List<double[]>();
                            l.Add(p);
                        }
                }
        }

        /// <summary>Metros hasta la grava del cauce más cercano, negativos dentro; 'agua', lo mismo hasta el agua.</summary>
        private static float AlCauce(float x, float y, out float agua)
        {
            float best = 99f;
            agua = 99f;
            List<double[]> l;
            if (cauces == null || !cauces.TryGetValue(Mathf.FloorToInt(x / CauceCelda) * 100000L + Mathf.FloorToInt(y / CauceCelda), out l)) return best;
            foreach (double[] p in l)
            {
                float dx = x - (float)p[0], dy = y - (float)p[1], ax = x - (float)p[3], ay = y - (float)p[4];
                best = Mathf.Min(best, Mathf.Sqrt(dx * dx + dy * dy) - (float)p[2]);
                agua = Mathf.Min(agua, Mathf.Sqrt(ax * ax + ay * ay) - (float)p[5]);
            }
            return best;
        }

        // Grava caliza lavada, casi blanca, y arena húmeda junto al agua.
        private static readonly Color Grava = new Color(0.02f, 0.5f, 0.8f, 1f), GravaMojada = new Color(0.02f, 0.95f, 0.5f, 0.5f);

        private Color PesoCauce(Color tone, float x, float y)
        {
            float agua, d = AlCauce(x, y, out agua);
            if (d > 5f) return tone;
            float borde = d + (Mathf.PerlinNoise(x * 0.23f + 5f, y * 0.23f) - 0.5f) * 4f;
            tone = Color.Lerp(tone, Grava, Mathf.Clamp01(0.7f - borde / 2.4f));
            return Color.Lerp(tone, GravaMojada, Mathf.Clamp01(1f - agua / 1.3f) * 0.9f);
        }

        private void DibujaArroyos(World world)
        {
            if (cauces == null) return;
            if (aguaClara == null)
            {
                Shader shader = Resources.Load<Shader>("Grafica/Agua");
                if (shader == null) return;
                aguaClara = new Material(shader) { name = "Arroyo" };
                aguaClara.SetTexture("_Ruido", Resources.Load<Texture2D>("Acabados/ruido"));
                aguaClara.SetTexture("_Ondas", Resources.Load<Texture2D>("Foto/n_roca"));
            }
            float h = (float)world.Height;
            const int tramo = 16;
            // A lo ancho hacen falta varios puntos: donde va pegada al suelo, tiene que seguirlo.
            float[] cruza = { -1f, -0.5f, 0f, 0.5f, 1f };
            foreach (double[] a in world.Arroyos)
            {
                int n = a.Length / Scenario.ArroyoCampos;
                float run = 0f;
                float[] baja = new float[n];
                for (int k = 1; k < n; k++)
                {
                    int i = k * Scenario.ArroyoCampos, j = i - Scenario.ArroyoCampos;
                    baja[k] = run += Mathf.Sqrt((float)((a[i] - a[j]) * (a[i] - a[j]) + (a[i + 1] - a[j + 1]) * (a[i + 1] - a[j + 1])));
                }
                for (int de = 0; de + 1 < n; de += tramo)
                {
                    int hasta = Mathf.Min(n - 1, de + tramo);
                    List<Vector3> v = new List<Vector3>();
                    List<Vector2> uv = new List<Vector2>();
                    List<Color> c = new List<Color>();
                    List<int> t = new List<int>();
                    for (int k = de; k <= hasta; k++)
                    {
                        int i = k * Scenario.ArroyoCampos, p = Mathf.Max(0, k - 1) * Scenario.ArroyoCampos, q = Mathf.Min(n - 1, k + 1) * Scenario.ArroyoCampos;
                        Vector2 dir = new Vector2((float)(a[q] - a[p]), (float)(a[q + 1] - a[p + 1])).normalized, side = new Vector2(-dir.y, dir.x);
                        // Excavado, la lámina se mete algo en la orilla y es el terreno quien la recorta.
                        float wide = (float)a[i + 2] + (a[i + 3] != 0.0 ? 0.7f : 0f);
                        foreach (float e in cruza)
                        {
                            float x = (float)a[i] + side.x * wide * e, y = (float)a[i + 1] + side.y * wide * e;
                            float level = a[i + 3] != 0.0 ? (float)a[i + 3] : CotaDibujada(world, x, y) + 0.05f;
                            v.Add(new Vector3(x, level, h - y));
                            uv.Add(new Vector2(e, baja[k]));
                            c.Add(new Color(dir.x * 0.5f + 0.5f, -dir.y * 0.5f + 0.5f, 0f, Mathf.Clamp01(wide / 25.5f)));
                        }
                        if (k == de) continue;
                        int b = v.Count - cruza.Length * 2;
                        for (int e = 0; e + 1 < cruza.Length; e++)
                            foreach (int s in new[] { b + e, b + e + 1, b + e + 1 + cruza.Length, b + e, b + e + 1 + cruza.Length, b + e + cruza.Length }) t.Add(s);
                    }
                    Mesh mesh = new Mesh { name = "Arroyo" };
                    mesh.SetVertices(v);
                    mesh.SetUVs(0, uv);
                    mesh.SetColors(c);
                    mesh.SetTriangles(t, 0);
                    mesh.RecalculateBounds();
                    GameObject holder = new GameObject("Pueblo: arroyo");
                    holder.transform.SetParent(root.transform, false);
                    holder.AddComponent<MeshFilter>().sharedMesh = mesh;
                    MeshRenderer drawn = holder.AddComponent<MeshRenderer>();
                    drawn.sharedMaterial = aguaClara;
                    drawn.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    Apunta(drawn);
                }
            }
        }

        /// <summary>Boca de un puentecillo de piedra: muro de mampostería con su arco de dovelas y el ojo en sombra. 'g' es la cota del tablero.</summary>
        private void Boveda(World world, Vector3 c, Vector3 u, Vector3 v, float w)
        {
            float agua, piso = float.MaxValue, alto = float.MinValue;
            Vector2 m = new Vector2(c.x, (float)world.Height - c.z);
            for (int k = -3; k <= 3; k++)
                for (int s = -3; s <= 3; s++)
                {
                    float g = Cota(world, m.x + u.x * k + v.x * s, m.y - u.z * k - v.z * s);
                    piso = Mathf.Min(piso, g);
                    alto = Mathf.Max(alto, g);
                }
            AlCauce(m.x, m.y, out agua);
            Color stone = new Color(1.02f, 0.98f, 0.9f), dovela = new Color(1.12f, 1.07f, 0.98f), sombra = new Color(0.07f, 0.065f, 0.06f);
            float suelo = piso - 0.6f, corona = alto + 0.12f, radio = Mathf.Min(1.55f, (corona - piso) * 0.62f), arranque = Mathf.Max(piso + 0.1f, corona - 0.45f - radio);
            obra.Box(1, new Vector3(c.x, 0f, c.z), u, v, w, 0.62f, suelo, corona, stone);
            obra.Box(3, new Vector3(c.x, 0f, c.z), u, v, w + 0.12f, 0.78f, corona, corona + 0.14f, dovela);
            foreach (float cara in new[] { -1f, 1f })
            {
                Vector3 f = new Vector3(c.x, 0f, c.z) + v * (cara * 0.33f), facing = v * cara;
                // El ojo, en negro, y alrededor las dovelas.
                obra.Quad(0, f - u * radio + Vector3.up * suelo, f + u * radio + Vector3.up * suelo, f + u * radio + Vector3.up * arranque, f - u * radio + Vector3.up * arranque, facing, sombra);
                const int cortes = 12;
                for (int k = 0; k < cortes; k++)
                {
                    float a0 = Mathf.PI * k / cortes, a1 = Mathf.PI * (k + 1) / cortes;
                    Vector3 o = f + Vector3.up * arranque, d0 = u * Mathf.Cos(a0) + Vector3.up * Mathf.Sin(a0), d1 = u * Mathf.Cos(a1) + Vector3.up * Mathf.Sin(a1), fuera = facing * 0.05f;
                    obra.Tri(0, o, o + d0 * radio, o + d1 * radio, facing, sombra);
                    Color tono = Shade(dovela, k % 2 == 0 ? 0.94f : 1.04f);
                    obra.Quad(3, o + d0 * radio + fuera, o + d1 * radio + fuera, o + d1 * (radio + 0.36f) + fuera, o + d0 * (radio + 0.36f) + fuera, facing, tono);
                }
                foreach (float e in new[] { -1f, 1f })
                    obra.Box(3, f + u * (e * (radio + 0.18f)), u, v, 0.36f, 0.12f, suelo, arranque, dovela);
            }
        }
    }
}
