using System.Collections.Generic;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// Cascos y gorros de los mapas v2, hechos aquí: casco con cresta, casco de ala caída, gorrillo de cuartel y boina.
    /// Antes todos los fusileros llevaban el mismo casco. Son formas propias a partir de siluetas de época, sin medidas de museo.
    /// </summary>
    public static class Tocados
    {
        /// <summary>Lo pone la vista al cargar: solo los mapas v2 cambian los tocados.</summary>
        public static bool Activos;

        private enum Forma { Cresta, Ala, Gorrillo, Boina }
        private static readonly Dictionary<Forma, Mesh> mallas = new Dictionary<Forma, Mesh>();

        public static void Poner(GaleriaMuneco m, int side, int id)
        {
            if (!Activos || m == null || m.Cabeza == null) return;
            SkinnedMeshRenderer viejo = null;
            foreach (SkinnedMeshRenderer r in m.Modelo.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                // Los de una sola pieza son los cascos: gorras de oficial, sanitario y tirador se quedan.
                if (r.name.EndsWith("_Tocado") && r.sharedMesh != null && r.sharedMesh.subMeshCount == 1) viejo = r;
            if (viejo == null) return;
            int hueso = System.Array.IndexOf(viejo.bones, m.Cabeza);
            float suerte = Mathf.Repeat(id * 0.618034f + 0.21f, 1f);
            if (hueso < 0 || suerte > 0.88f) return;
            Forma f = suerte < 0.52f ? side == 0 ? Forma.Cresta : Forma.Ala : suerte < 0.79f ? Forma.Gorrillo : Forma.Boina;
            Color casco = side == 0 ? new Color(0.30f, 0.31f, 0.25f) : new Color(0.31f, 0.33f, 0.24f);
            Color tela = side == 0 ? new Color(0.40f, 0.35f, 0.23f) : new Color(0.37f, 0.39f, 0.26f);
            Color boina = side == 0 ? new Color(0.09f, 0.10f, 0.14f) : new Color(0.46f, 0.07f, 0.06f);
            Material base0 = f == Forma.Cresta || f == Forma.Ala ? Telas.Casco(casco) : Telas.Manga(f == Forma.Boina ? boina : tela);
            Material segundo = f == Forma.Cresta || f == Forma.Ala ? Telas.Correa(new Color(0.24f, 0.15f, 0.09f)) : Telas.Manga(f == Forma.Boina ? boina * 0.7f : new Color(0.55f, 0.09f, 0.07f));
            if (base0 == null || segundo == null) return;
            GameObject g = new GameObject("Tocado v2");
            g.transform.SetParent(m.Cabeza, false);
            // La malla se hace en los ejes del modelo de Blender: z arriba, la cara hacia -y.
            Matrix4x4 atado = viejo.sharedMesh.bindposes[hueso];
            g.transform.localPosition = atado.GetColumn(3);
            g.transform.localRotation = Quaternion.LookRotation(atado.GetColumn(2), atado.GetColumn(1));
            g.transform.localScale = new Vector3(atado.GetColumn(0).magnitude, atado.GetColumn(1).magnitude, atado.GetColumn(2).magnitude);
            g.layer = viejo.gameObject.layer;
            Mesh malla;
            if (!mallas.TryGetValue(f, out malla) || malla == null) mallas[f] = malla = Hacer(f);
            g.AddComponent<MeshFilter>().sharedMesh = malla;
            MeshRenderer nuevo = g.AddComponent<MeshRenderer>();
            nuevo.sharedMaterials = new[] { base0, segundo };
            MaterialPropertyBlock bloque = new MaterialPropertyBlock();
            viejo.GetPropertyBlock(bloque);
            nuevo.SetPropertyBlock(bloque);
            m.RenderCabeza.Remove(viejo);
            m.RenderCabeza.Add(nuevo);
            viejo.gameObject.SetActive(false);
        }

        // ---- formas ------------------------------------------------------------------

        private sealed class Taller
        {
            public readonly List<Vector3> V = new List<Vector3>();
            public readonly List<Color> C = new List<Color>();
            public readonly List<Vector2> U = new List<Vector2>();
            public readonly List<int>[] T = { new List<int>(), new List<int>() };

            /// <summary>Cinta de anillos cerrados: punto(vuelta 0..1, anillo) y color de cada anillo (r canto, g rincón).</summary>
            public void Anillos(int lados, int anillos, System.Func<float, int, Vector3> punto, System.Func<int, Color> color, int sub)
            {
                int n = V.Count;
                for (int k = 0; k < anillos; k++)
                    for (int i = 0; i <= lados; i++)
                    {
                        float a = (float)i / lados;
                        Vector3 p = punto(a, k);
                        V.Add(p);
                        C.Add(color(k));
                        // Desde la coronilla, en metros: sin costuras a la vista.
                        U.Add(new Vector2(p.x, p.y) * (1f + Mathf.Max(0f, 0.1f - p.z) * 6f));
                    }
                // Hacia fuera, venga la cinta de arriba abajo o al revés.
                float fuera = 0f;
                for (int k = 0; k + 1 < anillos; k++)
                {
                    Vector3 eje = Vector3.zero;
                    for (int i = 0; i < lados; i++) eje += V[n + k * (lados + 1) + i] + V[n + (k + 1) * (lados + 1) + i];
                    eje /= lados * 2f;
                    for (int i = 0; i < lados; i++)
                    {
                        int a = n + k * (lados + 1) + i, b = a + lados + 1;
                        fuera += Vector3.Dot(Vector3.Cross(V[b] - V[a], V[a + 1] - V[a]), (V[a] + V[b + 1]) * 0.5f - eje);
                    }
                }
                for (int k = 0; k + 1 < anillos; k++)
                    for (int i = 0; i < lados; i++)
                    {
                        int a = n + k * (lados + 1) + i, b = a + lados + 1;
                        T[sub].AddRange(fuera > 0f ? new[] { a, b, a + 1, a + 1, b, b + 1 } : new[] { a, a + 1, b, a + 1, b + 1, b });
                    }
            }

            public Mesh Malla(string nombre)
            {
                Mesh m = new Mesh { name = nombre, subMeshCount = 2 };
                // La cúpula iba dos dedos por encima del cráneo.
                for (int i = 0; i < V.Count; i++) if (V[i].z > 0.05f) V[i] = new Vector3(V[i].x, V[i].y, 0.05f + (V[i].z - 0.05f) * 0.88f);
                m.SetVertices(V);
                m.SetColors(C);
                m.SetUVs(0, U);
                m.SetTriangles(T[0], 0);
                m.SetTriangles(T[1], 1);
                m.RecalculateNormals();
                // El primer vértice y el último de cada anillo son el mismo punto: con normales distintas se veía la raya.
                Vector3[] normales = m.normals;
                Dictionary<Vector3Int, Vector3> suma = new Dictionary<Vector3Int, Vector3>();
                for (int i = 0; i < normales.Length; i++)
                {
                    Vector3Int c = Vector3Int.RoundToInt(V[i] * 20000f);
                    Vector3 s;
                    suma.TryGetValue(c, out s);
                    suma[c] = s + normales[i];
                }
                for (int i = 0; i < normales.Length; i++) normales[i] = suma[Vector3Int.RoundToInt(V[i] * 20000f)].normalized;
                m.normals = normales;
                m.RecalculateTangents();
                m.RecalculateBounds();
                m.UploadMeshData(true);
                return m;
            }
        }

        private const float Ancho = 0.0915f, Fondo = 0.1125f, Centro = 0.0f;

        /// <summary>Punto de una elipse alrededor de la cabeza; vuelta 0 es la nuca y 0,5 la frente.</summary>
        private static Vector3 Elipse(float vuelta, float k, float mas, float z)
        {
            float a = vuelta * Mathf.PI * 2f;
            return new Vector3(Mathf.Sin(a) * (Ancho * k + mas), Centro + Mathf.Cos(a) * (Fondo * k + mas), z);
        }

        private static Mesh Hacer(Forma f)
        {
            Taller t = new Taller();
            Color liso = new Color(0.10f, 0f, 0f, 1f), canto = new Color(0.09f, 0f, 0f, 1f), rincon = new Color(0f, 0.7f, 0f, 1f);
            if (f == Forma.Cresta)
            {
                // Cúpula, reborde remachado, visera y cubrenuca en faldón, y vuelta por dentro.
                float[] r = { 0f, 0.28f, 0.53f, 0.74f, 0.89f, 0.97f, 1f, 1f, 1f, 1f, 1f, 1f, 0.95f };
                float[] mas = { 0f, 0f, 0f, 0f, 0f, 0f, 0.0005f, 0.0045f, 0.005f, 0.012f, 0.026f, 0.0245f, 0f };
                float[] z = { 0.139f, 0.135f, 0.125f, 0.108f, 0.086f, 0.063f, 0.046f, 0.0445f, 0.040f, 0.036f, 0.027f, 0.0245f, 0.038f };
                t.Anillos(40, r.Length, (a, k) =>
                {
                    // El ala es larga delante y detrás y casi nada en las sienes.
                    float largo = Mathf.Abs(Mathf.Cos(a * Mathf.PI * 2f)), ala = k >= 9 && k <= 11 ? Mathf.Lerp(0.42f, 1f, largo * largo) : 1f;
                    float cae = k >= 9 && k <= 11 ? -0.010f * largo * largo : 0f;
                    return Elipse(a, r[k], mas[k] * ala, z[k] + cae);
                }, k => k == 7 || k == 10 || k == 11 ? canto : k == 9 ? rincon : liso, 0);
                Cresta(t, canto);
                // Chapa redonda de la frente.
                t.Anillos(14, 3, (a, k) =>
                {
                    float q = a * Mathf.PI * 2f, l = k == 0 ? 0.019f : k == 1 ? 0.018f : 0f;
                    return new Vector3(-Mathf.Sin(q) * l, Centro - Fondo + (k == 0 ? 0.006f : -0.0025f) + 0.012f, 0.082f + Mathf.Cos(q) * l) + new Vector3(0f, 0.25f * Mathf.Cos(q) * l, 0f);
                }, k => k == 1 ? canto : liso, 0);
                Barboquejo(t, 0.034f);
            }
            else if (f == Forma.Ala)
            {
                // Cúpula honda que baja por las orejas y la nuca y se abre en un ala corta.
                float[] r = { 0f, 0.27f, 0.52f, 0.74f, 0.90f, 0.99f, 1.02f, 1.03f, 1.03f, 1.03f, 1.03f, 0.97f };
                float[] mas = { 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0.002f, 0.009f, 0.019f, 0.018f, 0f };
                float[] z = { 0.137f, 0.133f, 0.124f, 0.107f, 0.084f, 0.058f, 0.034f, 0.018f, 0.005f, -0.003f, -0.0055f, 0.012f };
                t.Anillos(40, r.Length, (a, k) =>
                {
                    float frente = 0.5f - 0.5f * Mathf.Cos(a * Mathf.PI * 2f);
                    frente = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 0.95f, frente));
                    float sube = Mathf.InverseLerp(4f, 8f, k) * 0.036f * frente;
                    return Elipse(a, r[k], mas[k], z[k] + sube);
                }, k => k == 9 || k == 10 ? canto : k == 11 ? rincon : liso, 0);
                // Remaches del forro.
                for (int i = 0; i < 6; i++)
                {
                    float donde = (i + 0.5f) / 6f;
                    Vector3 p = Elipse(donde, 1.0f, 0f, 0.055f), fuera = new Vector3(p.x, p.y - Centro, 0f).normalized, lado = new Vector3(-fuera.y, fuera.x, 0f);
                    t.Anillos(8, 3, (a, k) =>
                    {
                        float q = a * Mathf.PI * 2f, l = k == 0 ? 0.0052f : k == 1 ? 0.0040f : 0f;
                        return p + fuera * (k == 0 ? -0.001f : k == 1 ? 0.0018f : 0.0027f) + (lado * Mathf.Cos(q) - Vector3.forward * Mathf.Sin(q)) * l;
                    }, k => canto, 0);
                }
                Barboquejo(t, 0.012f);
            }
            else if (f == Forma.Gorrillo)
            {
                // Vuelta de tela ceñida, bolsa que se cierra en un pliegue de delante atrás y borla.
                float[] r = { 0.95f, 0.975f, 0.98f, 0.955f, 0.925f, 0.915f, 0.74f, 0.36f, 0.07f, 0f };
                float[] z = { 0.044f, 0.042f, 0.058f, 0.080f, 0.083f, 0.080f, 0.114f, 0.139f, 0.148f, 0.139f };
                t.Anillos(36, r.Length, (a, k) =>
                {
                    float largo = Mathf.Abs(Mathf.Cos(a * Mathf.PI * 2f));
                    Vector3 p = Elipse(a, r[k], -0.006f, z[k] - 0.014f);
                    // Las puntas de delante y detrás suben; por encima solo se estrecha el ancho.
                    if (k >= 6) p.y = Centro + Mathf.Cos(a * Mathf.PI * 2f) * Fondo * Mathf.Lerp(0.93f, 0.62f, (k - 6) / 3f);
                    p.z += (k >= 2 ? 0.012f : 0.002f) * Mathf.Pow(largo, 6f) + 0.0035f * Mathf.Sin(a * 31f + k) * (k > 5 ? 1f : 0.3f);
                    return p;
                }, k => k == 3 || k == 4 ? new Color(0.22f, 0f, 0f, 1f) : k == 5 ? rincon : new Color(0.04f, 0f, 0f, 1f), 0);
                Vector3 punta = new Vector3(0.004f, Centro - Fondo + 0.004f, 0.086f);
                float[] gordo = { 0f, 0.0030f, 0.0035f, 0.0075f, 0.0085f, 0.0065f, 0f }, baja = { 0.004f, 0f, -0.012f, -0.016f, -0.030f, -0.040f, -0.039f };
                t.Anillos(8, gordo.Length, (a, k) => punta + new Vector3(Mathf.Sin(a * Mathf.PI * 2f) * gordo[k], Mathf.Cos(a * Mathf.PI * 2f) * gordo[k], baja[k]), k => new Color(0f, k == 2 ? 0.8f : 0f, 0f, 1f), 1);
            }
            else
            {
                // Boina: ceñidor estrecho y vuelo caído hacia la derecha.
                float[] r = { 0.95f, 0.97f, 0.98f, 1.16f, 1.24f, 1.17f, 0.90f, 0.5f, 0f };
                float[] z = { 0.050f, 0.048f, 0.068f, 0.076f, 0.092f, 0.110f, 0.126f, 0.134f, 0.136f };
                t.Anillos(36, r.Length, (a, k) =>
                {
                    float q = a * Mathf.PI * 2f, vuelo = Mathf.Clamp01((k - 2f) / 2f);
                    Vector3 p = Elipse(a, r[k], -0.003f, z[k]);
                    p.x -= 0.020f * vuelo;
                    p.z += -0.22f * vuelo * -p.x * (p.x < 0f ? 1f : 0.35f) - 0.10f * vuelo * p.y + 0.003f * Mathf.Sin(q * 5f + k * 1.3f) * vuelo;
                    return p;
                }, k => k == 3 ? rincon : new Color(0.03f, 0f, 0f, 1f), 0);
                t.Anillos(6, 3, (a, k) => new Vector3(-0.020f + Mathf.Sin(a * Mathf.PI * 2f) * 0.0025f, Centro + Mathf.Cos(a * Mathf.PI * 2f) * 0.0025f, k == 0 ? 0.128f : 0.145f) - (k == 2 ? new Vector3(Mathf.Sin(a * Mathf.PI * 2f), Mathf.Cos(a * Mathf.PI * 2f), 0f) * 0.0025f : Vector3.zero), k => liso, 1);
            }
            return t.Malla("Tocado " + f);
        }

        /// <summary>Lomo de chapa de delante atrás, sobre la cúpula.</summary>
        private static void Cresta(Taller t, Color canto)
        {
            const int pasos = 18;
            t.Anillos(4, pasos + 1, (a, k) =>
            {
                float s = (float)k / pasos, q = Mathf.Lerp(-1.18f, 1.22f, s);
                float alto = 0.011f * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Clamp(s, 0.02f, 0.98f)), 0.45f);
                int e = Mathf.RoundToInt(a * 4f) % 4;
                Vector3 suelo = new Vector3(0f, Centro + Mathf.Sin(q) * Fondo * 0.985f, 0.041f + Mathf.Cos(q) * 0.097f), sube = new Vector3(0f, Mathf.Sin(q) * 0.8f, Mathf.Cos(q)).normalized;
                float w = e == 0 || e == 3 ? 0.0085f : 0.0045f;
                return suelo + sube * (e == 0 || e == 3 ? -0.002f : alto) + Vector3.right * (e < 2 ? w : -w);
            }, k => canto, 0);
        }

        /// <summary>Correa de cuero por debajo de la barbilla.</summary>
        private static void Barboquejo(Taller t, float desde)
        {
            const int pasos = 22;
            t.Anillos(4, pasos + 1, (a, k) =>
            {
                float s = (float)k / pasos, q = s * Mathf.PI, x = Mathf.Cos(q), baja = Mathf.Max(0f, Mathf.Sin(q));
                Vector3 p = new Vector3(Mathf.Sign(x) * Mathf.Pow(Mathf.Abs(x), 0.62f) * 0.0822f, -0.012f - 0.050f * baja, desde - (0.119f + desde) * Mathf.Pow(baja, 0.9f));
                Vector3 fuera = new Vector3(x, 0f, -baja).normalized;
                int e = Mathf.RoundToInt(a * 4f) % 4;
                return p + fuera * (e < 2 ? 0.0012f : -0.0012f) + Vector3.up * (e == 0 || e == 3 ? 0.0065f : -0.0065f);
            }, k => new Color(0.2f, 0f, 0f, 1f), 1);
        }
    }
}
