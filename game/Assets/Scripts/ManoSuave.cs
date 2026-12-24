using System.Collections.Generic;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// Manos de primera persona de una sola piel: huesos con grosor que se funden entre sí (superficie calculada una vez, al
    /// arrancar). Usan los mismos orígenes que las tablas de ManoAgarre, así que caen en el mismo sitio del arma.
    /// </summary>
    public static class ManoSuave
    {
        private struct Hueso { public Vector3 A, B; public float Ra, Rb; }

        /// <summary>De la pinza a la muñeca: la mano que lleva munición se orienta con el antebrazo.</summary>
        public static readonly Vector3 MunecaPinza = new Vector3(-0.004f, 0f, -0.112f);

        private static Mesh puno, palma, pinza, dedo;
        public static Mesh Puno { get { return puno != null ? puno : puno = Funde("Puño", Cerrada()); } }
        public static Mesh Palma { get { return palma != null ? palma : palma = Funde("Palma", Abierta()); } }
        public static Mesh Pinza { get { return pinza != null ? pinza : pinza = Funde("Pinza", Pinzada()); } }
        /// <summary>Índice de largo 1 en z, algo doblado, con la yema redonda.</summary>
        public static Mesh Dedo { get { return dedo != null ? dedo : dedo = Shapes.Torno("Índice", 14, -0.5f, 0.52f, -0.28f, 0.5f, -0.08f, 0.53f, 0.12f, 0.47f, 0.3f, 0.45f, 0.42f, 0.36f, 0.48f, 0.2f, 0.5f, 0f); } }

        private static void Dedos(List<Hueso> l, float r, params float[] p)
        {
            int n = p.Length / 3;
            for (int i = 0; i + 1 < n; i++)
            {
                float a = r * (1f - 0.07f * i), b = r * (1f - 0.07f * (i + 1));
                l.Add(new Hueso { A = new Vector3(p[i * 3], p[i * 3 + 1], p[i * 3 + 2]), B = new Vector3(p[i * 3 + 3], p[i * 3 + 4], p[i * 3 + 5]), Ra = a, Rb = b });
            }
        }

        private static List<Hueso> Cerrada()
        {
            List<Hueso> l = new List<Hueso>();
            foreach (float y in new[] { 0.0115f, -0.0095f, -0.0295f })
            {
                float k = y < -0.02f ? 0.88f : y < 0f ? 0.97f : 1f;
                Dedos(l, 0.0108f * k, 0.031f, y, 0.012f, 0.025f, y, 0.033f, -0.006f, y - 0.001f, 0.0385f, -0.028f, y - 0.002f, 0.024f, -0.027f, y - 0.003f, 0.004f);
            }
            // Metacarpos, base del pulgar y muñeca.
            Dedos(l, 0.0135f, 0.031f, 0.030f, 0.008f, 0.026f, 0.010f, -0.034f);
            Dedos(l, 0.0135f, 0.032f, 0.010f, 0.010f, 0.024f, -0.010f, -0.036f);
            Dedos(l, 0.013f, 0.031f, -0.010f, 0.008f, 0.022f, -0.024f, -0.036f);
            Dedos(l, 0.012f, 0.030f, -0.030f, 0.004f, 0.020f, -0.036f, -0.036f);
            Dedos(l, 0.0155f, 0.020f, -0.022f, -0.038f, 0.010f, 0.022f, -0.034f);
            Dedos(l, 0.0118f, 0.010f, 0.026f, -0.032f, -0.013f, 0.040f, -0.016f, -0.025f, 0.037f, 0.008f, -0.024f, 0.034f, 0.030f);
            Dedos(l, 0.0255f, 0.019f, -0.024f, -0.036f, 0.018f, -0.042f, -0.052f);
            return l;
        }

        private static List<Hueso> Abierta()
        {
            List<Hueso> l = new List<Hueso>();
            foreach (float z in new[] { -0.029f, -0.0095f, 0.0105f, 0.030f })
            {
                float k = z < -0.02f ? 0.86f : z < 0f ? 0.95f : 1f;
                Dedos(l, 0.0105f * k, 0.014f, -0.013f, z * 0.93f, 0.034f, -0.010f, z, 0.0385f, 0.013f, z, 0.030f, 0.032f * k, z + 0.001f);
                Dedos(l, 0.0125f, 0.016f, -0.013f, z * 0.93f, -0.010f, -0.017f, -0.040f + z * 0.3f);
            }
            Dedos(l, 0.013f, -0.012f, -0.017f, -0.040f, -0.026f, -0.012f, -0.012f, -0.0375f, 0.006f, 0.008f, -0.034f, 0.026f, 0.020f);
            Dedos(l, 0.0245f, -0.008f, -0.018f, -0.046f, -0.012f, -0.022f, -0.070f);
            return l;
        }

        private static List<Hueso> Pinzada()
        {
            List<Hueso> l = new List<Hueso>();
            Dedos(l, 0.0118f, 0.018f, -0.004f, -0.078f, 0.030f, 0.000f, -0.048f, 0.024f, 0.005f, -0.022f, 0.0125f, 0.004f, 0.002f);
            Dedos(l, 0.0105f, 0.013f, 0.010f, -0.046f, 0.000f, 0.022f, -0.024f, -0.0115f, 0.008f, 0.000f);
            Dedos(l, 0.0108f, -0.006f, 0.012f, -0.044f, -0.019f, 0.018f, -0.020f, -0.017f, -0.006f, -0.002f);
            Dedos(l, 0.0102f, -0.024f, 0.009f, -0.047f, -0.036f, 0.006f, -0.024f, -0.028f, -0.015f, -0.016f);
            Dedos(l, 0.0092f, -0.039f, 0.003f, -0.054f, -0.047f, -0.005f, -0.036f, -0.037f, -0.019f, -0.029f);
            foreach (float x in new[] { 0.012f, -0.006f, -0.023f, -0.037f }) Dedos(l, 0.0128f, x, 0.008f, -0.047f, -0.004f + x * 0.45f, 0.002f, -0.092f);
            Dedos(l, 0.0240f, -0.004f, 0.001f, -0.092f, -0.004f, 0f, -0.118f);
            return l;
        }

        private static float Distancia(List<Hueso> l, Vector3 p)
        {
            const float k = 0.0062f;
            float d = 1f;
            foreach (Hueso h in l)
            {
                Vector3 ab = h.B - h.A;
                float t = Mathf.Clamp01(Vector3.Dot(p - h.A, ab) / ab.sqrMagnitude), e = (p - h.A - ab * t).magnitude - Mathf.Lerp(h.Ra, h.Rb, t);
                float m = Mathf.Max(k - Mathf.Abs(d - e), 0f) / k;
                d = Mathf.Min(d, e) - m * m * k * 0.25f;
            }
            return d;
        }

        /// <summary>Superficie por celdas: un vértice en cada celda que cruza la piel, colocado en la media de sus cortes.</summary>
        private static Mesh Funde(string name, List<Hueso> l)
        {
            const float s = 0.0027f;
            Bounds b = new Bounds(l[0].A, Vector3.zero);
            foreach (Hueso h in l) { b.Encapsulate(h.A); b.Encapsulate(h.B); }
            b.Expand(0.07f);
            int nx = Mathf.CeilToInt(b.size.x / s), ny = Mathf.CeilToInt(b.size.y / s), nz = Mathf.CeilToInt(b.size.z / s);
            float[] d = new float[(nx + 1) * (ny + 1) * (nz + 1)];
            int sx = 1, sy = nx + 1, sz = (nx + 1) * (ny + 1);
            System.Threading.Tasks.Parallel.For(0, nz + 1, z =>
            {
                for (int y = 0; y <= ny; y++)
                    for (int x = 0; x <= nx; x++) d[z * sz + y * sy + x] = Distancia(l, b.min + new Vector3(x, y, z) * s);
            });
            int[] at = new int[d.Length];
            List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
            List<Vector2> uv = new List<Vector2>();
            List<int> t = new List<int>();
            for (int z = 0; z < nz; z++)
                for (int y = 0; y < ny; y++)
                    for (int x = 0; x < nx; x++)
                    {
                        int o = z * sz + y * sy + x, cuts = 0;
                        Vector3 sum = Vector3.zero;
                        for (int e = 0; e < 12; e++)
                        {
                            int axis = e / 4, u = e % 2, w = e / 2 % 2;
                            Vector3 p = axis == 0 ? new Vector3(0, u, w) : axis == 1 ? new Vector3(u, 0, w) : new Vector3(u, w, 0);
                            int a = o + (int)p.x * sx + (int)p.y * sy + (int)p.z * sz, c = a + (axis == 0 ? sx : axis == 1 ? sy : sz);
                            if (d[a] < 0f == d[c] < 0f) continue;
                            p[axis] += d[a] / (d[a] - d[c]);
                            sum += p;
                            cuts++;
                        }
                        if (cuts == 0) continue;
                        Vector3 q = b.min + (new Vector3(x, y, z) + sum / cuts) * s;
                        const float h = 0.0009f;
                        Vector3 g = new Vector3(Distancia(l, q + Vector3.right * h) - Distancia(l, q - Vector3.right * h), Distancia(l, q + Vector3.up * h) - Distancia(l, q - Vector3.up * h), Distancia(l, q + Vector3.forward * h) - Distancia(l, q - Vector3.forward * h));
                        at[o] = v.Count + 1;
                        v.Add(q);
                        n.Add(g.normalized);
                        uv.Add(new Vector2(q.x + q.y * 0.7f, q.z + q.y * 0.7f) * 2.4f);
                    }
            for (int z = 1; z < nz; z++)
                for (int y = 1; y < ny; y++)
                    for (int x = 1; x < nx; x++)
                    {
                        int o = z * sz + y * sy + x;
                        for (int axis = 0; axis < 3; axis++)
                        {
                            int step = axis == 0 ? sx : axis == 1 ? sy : sz, a = axis == 0 ? sy : sx, c = axis == 2 ? sy : sz;
                            if (d[o] < 0f == d[o + step] < 0f) continue;
                            int i = at[o] - 1, j = at[o - a] - 1, k = at[o - a - c] - 1, m = at[o - c] - 1;
                            if (i < 0 || j < 0 || k < 0 || m < 0) continue;
                            t.AddRange(new[] { i, j, k, i, k, m });
                        }
                    }
            return Shapes.Suave(name, v, n, uv, t);
        }

        public static Transform Montar(string nombre, Mesh mesh, bool espejo, float escala, Transform padre, Material piel)
        {
            Transform raiz = new GameObject(nombre).transform;
            raiz.SetParent(padre, false);
            raiz.localScale = Vector3.one * escala;
            GameObject g = new GameObject("Piel");
            g.transform.SetParent(raiz, false);
            g.transform.localScale = new Vector3(espejo ? -1f : 1f, 1f, 1f);
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer r = g.AddComponent<MeshRenderer>();
            r.sharedMaterial = piel;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return raiz;
        }
    }
}
