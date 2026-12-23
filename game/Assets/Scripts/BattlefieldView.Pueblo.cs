using System.Collections.Generic;
using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// Pueblos con plantas reales (órdenes 'solar', 'casa', 'pasadizo', 'tapia', 'mueble', 'cotas' y 'firme').
    /// Todo sale del escenario: la fachada, el tejado y el interior se levantan sobre la misma planta que usa el núcleo.
    /// Las fachadas son inventadas; se reparten con una semilla por edificio, siempre igual.
    /// </summary>
    public sealed partial class BattlefieldView
    {
        private const float PuebloWall = (float)Planta.WallThickness;
        private const float PuebloDoorHeight = 2.25f;
        private const float PuebloCeiling = 2.9f;
        /// <summary>Lado de cada trozo de pueblo: la cámara descarta los que no ve.</summary>
        private const float PuebloChunk = 70f;
        private static readonly string[] PuebloSurfaces = { "liso", "mamposteria", "silleria", "caliza", "cal_blanca", "cal_ocre", "cal_tierra", "teja", "madera", "empedrado", "tierra", "tierra", "asfalto", "cristal", "hojas", "hierba", "paja" };
        private static readonly float[] PuebloTiles = { 1f, 2.6f, 2.8f, 2.5f, 3f, 3f, 3f, 2.4f, 1.6f, 2.6f, 13f, 61f, 6f, 1f, 1f, 1f, 1.7f };
        private static readonly float[] PuebloRelieve = { 0f, 2f, 2f, 1.8f, 1.3f, 1.3f, 1.3f, 2.2f, 1.6f, 2.2f, 1.6f, 0.5f, 1.6f, 0f, 0f, 0f, 2.4f };
        private static readonly float[] PuebloBrillo = { 0.12f, 0.1f, 0.12f, 0.12f, 0.03f, 0.03f, 0.03f, 0.14f, 0.12f, 0.3f, 0.02f, 0f, 0.22f, 0f, 0f, 0f, 0.05f };
        private Material[] puebloMaterials;

        private sealed class Trozo
        {
            public readonly List<Vector3> V = new List<Vector3>();
            public readonly List<Vector3> N = new List<Vector3>();
            public readonly List<Vector4> G = new List<Vector4>();
            public readonly List<Vector2> Uv = new List<Vector2>();
            public readonly List<Color> C = new List<Color>();
            public readonly List<int> T = new List<int>();
        }

        /// <summary>Malla en construcción: triángulos sueltos por material y trozo del mapa.</summary>
        private sealed class Obra
        {
            public readonly Dictionary<long, Trozo> Trozos = new Dictionary<long, Trozo>();
            private readonly float height, chunk;

            public Obra(float height, float chunk)
            {
                this.height = height;
                this.chunk = chunk;
            }

            /// <summary>Punto del núcleo (x, y hacia el sur) a una cota.</summary>
            public Vector3 P(double x, double y, float h) { return new Vector3((float)x, h, height - (float)y); }

            private long Key(int m, Vector3 a) { return m * 1000000L + (int)((a.x + 2000f) / chunk) * 1000L + (int)((a.z + 2000f) / chunk); }

            public void Tri(int m, Vector3 a, Vector3 b, Vector3 c, Vector3 facing, Color color)
            {
                Vector3 normal = Vector3.Cross(b - a, c - a);
                lastTurned = Vector3.Dot(normal, facing) < 0f;
                if (lastTurned)
                {
                    Vector3 s = b;
                    b = c;
                    c = s;
                    normal = -normal;
                }
                long key = Key(m, a);
                Trozo t;
                if (!Trozos.TryGetValue(key, out t)) Trozos[key] = t = new Trozo();
                ultimo = t;
                normal = normal.normalized;
                int n = t.V.Count;
                t.V.Add(a);
                t.V.Add(b);
                t.V.Add(c);
                // Textura en metros: en los muros corre a lo largo de la fachada, aunque esté girada.
                float tile = PuebloTiles[m];
                Vector3 flat = new Vector3(normal.x, 0f, normal.z);
                bool wall = flat.magnitude > Mathf.Abs(normal.y);
                Vector3 along = wall ? new Vector3(-flat.z, 0f, flat.x) / flat.magnitude : Vector3.right, up = wall ? Vector3.up : Vector3.forward;
                bool slope = m == 7 && !wall && flat.magnitude > 0.05f;
                if (slope)
                {
                    // Las hiladas de tejas, a lo largo del alero y cayendo con la pendiente.
                    up = -flat / flat.magnitude;
                    along = new Vector3(-up.z, 0f, up.x);
                    tile *= Mathf.Max(0.5f, normal.y);
                }
                Vector4 tangent = new Vector4(along.x, along.y, along.z, Vector3.Dot(Vector3.Cross(normal, along), up) < 0f ? -1f : 1f);
                foreach (Vector3 v in new[] { a, b, c })
                {
                    t.Uv.Add(slope ? new Vector2(Vector3.Dot(v, along) / PuebloTiles[m], Vector3.Dot(v, up) / tile) : wall ? new Vector2(Vector3.Dot(v, along) / tile, v.y / tile) : new Vector2(v.x / tile, v.z / tile));
                    t.N.Add(normal);
                    t.G.Add(tangent);
                    t.C.Add(color);
                }
                t.T.Add(n);
                t.T.Add(n + 1);
                t.T.Add(n + 2);
            }

            private Trozo ultimo;

            /// <summary>Luz redondeada en los últimos 'count' vértices: normales que salen de un eje vertical.</summary>
            public void Redondea(int count, Vector3 axis, float lift)
            {
                for (int i = Mathf.Max(0, ultimo.V.Count - count); i < ultimo.V.Count; i++)
                {
                    Vector3 o = ultimo.V[i] - axis;
                    o.y = 0f;
                    if (o.magnitude > 0.001f) ultimo.N[i] = (o.normalized + Vector3.up * lift).normalized;
                }
            }

            /// <summary>Tarjeta de hojas o hierba: su luz es la del bulto (sale de 'heart') y 'sway' es cuánto la mece el viento abajo y arriba.</summary>
            public void Tarjeta(int m, Vector3 center, Vector3 u, Vector3 v, Vector3 heart, float lift, Color low, Color high, float swayLow, float swayHigh)
            {
                long key = Key(m, heart);
                Trozo t;
                if (!Trozos.TryGetValue(key, out t)) Trozos[key] = t = new Trozo();
                int n = t.V.Count;
                low.a = swayLow;
                high.a = swayHigh;
                for (int k = 0; k < 4; k++)
                {
                    float x = k == 0 || k == 3 ? -1f : 1f, y = k < 2 ? -1f : 1f;
                    Vector3 p = center + u * x + v * y;
                    t.V.Add(p);
                    t.N.Add(((p - heart).normalized + Vector3.up * lift).normalized);
                    t.G.Add(new Vector4(1f, 0f, 0f, 1f));
                    t.Uv.Add(new Vector2(x * 0.5f + 0.5f, y * 0.5f + 0.5f));
                    t.C.Add(k < 2 ? low : high);
                }
                foreach (int k in new[] { 0, 1, 2, 0, 2, 3 }) t.T.Add(n + k);
            }

            /// <summary>Cuadro de terreno con un tono por esquina, para que las manchas se fundan.</summary>
            public void Ground(int m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color ca, Color cb, Color cc, Color cd)
            {
                Tri(m, a, b, c, Vector3.up, ca);
                Tono(m, a, ca, cb, cc);
                Tri(m, a, c, d, Vector3.up, ca);
                Tono(m, a, ca, cc, cd);
            }

            private bool lastTurned;

            private void Tono(int m, Vector3 a, Color ca, Color cb, Color cc)
            {
                Trozo t = Trozos[Key(m, a)];
                int n = t.C.Count;
                t.C[n - 3] = ca;
                t.C[n - 2] = lastTurned ? cc : cb;
                t.C[n - 1] = lastTurned ? cb : cc;
            }

            public void Quad(int m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 facing, Color color)
            {
                Tri(m, a, b, c, facing, color);
                Tri(m, a, c, d, facing, color);
            }

            /// <summary>Caja girada: 'u' a lo largo, 'v' hacia el lado, con la base y la tapa a su cota.</summary>
            public void Box(int m, Vector3 center, Vector3 u, Vector3 v, float w, float d, float from, float to, Color color)
            {
                Vector3 a = u * (w / 2f), b = v * (d / 2f), lo = Vector3.up * from, hi = Vector3.up * to;
                Vector3 o = new Vector3(center.x, 0f, center.z);
                Vector3[] p = { o - a - b, o + a - b, o + a + b, o - a + b };
                for (int i = 0; i < 4; i++)
                {
                    Vector3 q = p[i], r = p[(i + 1) % 4];
                    Quad(m, q + lo, r + lo, r + hi, q + hi, (q + r) / 2f - o, color);
                }
                Quad(m, p[0] + hi, p[1] + hi, p[2] + hi, p[3] + hi, Vector3.up, color);
                Quad(m, p[0] + lo, p[1] + lo, p[2] + lo, p[3] + lo, Vector3.down, color);
            }

            /// <summary>Tronco de cono de 'n' lados entre dos cotas.</summary>
            public void Drum(int m, Vector3 center, int n, float r0, float r1, float from, float to, Color color, bool cap)
            {
                Vector3 o = new Vector3(center.x, 0f, center.z);
                for (int i = 0; i < n; i++)
                {
                    float a = (i + 0.5f) * Mathf.PI * 2f / n, b = (i + 1.5f) * Mathf.PI * 2f / n;
                    Vector3 p = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)), q = new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b));
                    Vector3 up = Vector3.up * (r0 >= r1 ? 0.2f : -0.2f);
                    Quad(m, o + p * r0 + Vector3.up * from, o + q * r0 + Vector3.up * from, o + q * r1 + Vector3.up * to, o + p * r1 + Vector3.up * to, p + q + up, color);
                    if (n >= 6) Redondea(6, o, Mathf.Clamp((r0 - r1) / Mathf.Max(0.05f, to - from), -1f, 2f));
                    if (cap) Tri(m, o + Vector3.up * to, o + p * r1 + Vector3.up * to, o + q * r1 + Vector3.up * to, Vector3.up, color);
                }
            }
        }

        private Obra obra;

        /// <summary>El escenario trae plantas reales: se dibuja entero aquí.</summary>
        private static bool IsPuebloReal(World world) { return world.Plantas.Length > 0; }

        private Material PuebloMaterial(int index)
        {
            if (puebloMaterials == null) puebloMaterials = new Material[PuebloSurfaces.Length];
            if (puebloMaterials[index] != null) return puebloMaterials[index];
            string name = PuebloSurfaces[index];
            bool solid = index < 13 || index == 16;
            Shader shader = Resources.Load<Shader>("Grafica/" + (solid ? "Superficie" : index == 13 ? "Cristal" : "Follaje"));
            if (shader == null) shader = Resources.Load<Shader>("PuebloMediterraneo/PaisajeRural");
            Material m = shader != null ? new Material(shader) : new Material(Base());
            m.name = "Pueblo " + name;
            Texture2D picture = index == 0 || index == 13 ? Texture2D.whiteTexture : Resources.Load<Texture2D>("Acabados/" + name);
            m.mainTexture = picture;
            m.SetTexture("_Ruido", Resources.Load<Texture2D>("Acabados/ruido"));
            if (index > 0 && solid) m.SetTexture("_Normales", Resources.Load<Texture2D>("Acabados/n_" + name));
            if (solid)
            {
                m.SetFloat("_Relieve", PuebloRelieve[index]);
                m.SetFloat("_Brillo", PuebloBrillo[index]);
                m.SetFloat("_Manchas", index == 0 ? 0.3f : index == 10 || index == 11 ? 0.6f : 1f);
                m.SetFloat("_Detalle", index == 10 ? 5.3f : index == 11 ? 7.1f : 0f);
            }
            if (index == 14 || index == 15)
            {
                picture.wrapMode = TextureWrapMode.Clamp;
                m.SetFloat("_Viento", index == 14 ? 0.06f : 0.09f);
            }
            puebloMaterials[index] = m;
            return m;
        }

        private static Color Shade(Color c, float k) { return new Color(c.r * k, c.g * k, c.b * k); }

        private void PuebloReal(World world)
        {
            bool aren = CargaAren();
            obra = new Obra((float)world.Height, PuebloChunk);
            PuebloSuelo(world);
            int seed = 0;
            foreach (Planta p in world.Plantas) PuebloEdificio(world, p, new System.Random(1936 + 7919 * seed++));
            foreach (Tapia t in world.Tapias) PuebloTapia(world, t);
            foreach (Mueble m in world.Muebles) PuebloMueble(world, m);
            PuebloArboles(world);
            PuebloHierba(world);
            Levanta(true);
            // Los alrededores, en trozos mayores: se ven de lejos y así son pocas piezas que dibujar.
            obra = new Obra((float)world.Height, 280f);
            PuebloValle(world);
            if (aren) PuebloAfueras(world);
            // Fuera del mapa nadie distingue sus sombras: no se calculan.
            Levanta(false);
            obra = null;
        }

        private static Vector3Int Punto(Vector3 v) { return new Vector3Int(Mathf.RoundToInt(v.x * 20f), Mathf.RoundToInt(v.y * 20f), Mathf.RoundToInt(v.z * 20f)); }

        /// <summary>Suelos sin facetas: cada punto toma la normal media de los triángulos que lo tocan, también entre trozos.</summary>
        private void Alisa()
        {
            Dictionary<Vector3Int, Vector3>[] sums = new Dictionary<Vector3Int, Vector3>[4];
            for (int pass = 0; pass < 2; pass++)
                foreach (KeyValuePair<long, Trozo> pair in obra.Trozos)
                {
                    int m = (int)(pair.Key / 1000000L);
                    if (m < 9 || m > 12) continue;
                    // La tierra de cerca y la de lejos son el mismo suelo.
                    int slot = m == 11 ? 1 : m - 9;
                    Dictionary<Vector3Int, Vector3> sum = sums[slot] ?? (sums[slot] = new Dictionary<Vector3Int, Vector3>());
                    Trozo t = pair.Value;
                    for (int i = 0; i < t.V.Count; i++)
                    {
                        Vector3Int key = Punto(t.V[i]);
                        Vector3 old;
                        sum.TryGetValue(key, out old);
                        if (pass == 0) sum[key] = old + t.N[i];
                        else if (old.sqrMagnitude > 0.01f) t.N[i] = old.normalized;
                    }
                }
        }

        private void Levanta(bool shadows)
        {
            Alisa();
            foreach (KeyValuePair<long, Trozo> pair in obra.Trozos)
            {
                Trozo t = pair.Value;
                Mesh mesh = new Mesh { name = "Pueblo" };
                mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.vertices = t.V.ToArray();
                mesh.uv = t.Uv.ToArray();
                mesh.colors = t.C.ToArray();
                mesh.triangles = t.T.ToArray();
                mesh.normals = t.N.ToArray();
                mesh.tangents = t.G.ToArray();
                mesh.RecalculateBounds();
                int index = (int)(pair.Key / 1000000L);
                GameObject holder = new GameObject("Pueblo: " + PuebloSurfaces[index]);
                holder.transform.SetParent(root.transform, false);
                holder.AddComponent<MeshFilter>().sharedMesh = mesh;
                MeshRenderer drawn = holder.AddComponent<MeshRenderer>();
                drawn.sharedMaterial = PuebloMaterial(index);
                if (!shadows || index == 15 || index == 13 || index >= 9 && index <= 12) drawn.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        // ---- terreno -----------------------------------------------------------

        private void PuebloSuelo(World world)
        {
            int w = (int)world.Width, h = (int)world.Height;
            // Cada metro: con la rejilla de 2 m del núcleo, sus terrazas quedarían partidas por la diagonal del cuadro.
            Color[] tones = new Color[(w + 1) * (h + 1)];
            float[] levels = new float[tones.Length];
            for (int y = 0; y <= h; y++)
                for (int x = 0; x <= w; x++) levels[y * (w + 1) + x] = (float)world.Ground(x, y);
            for (int y = 0; y <= h; y++)
                for (int x = 0; x <= w; x++)
                {
                    int i = y * (w + 1) + x;
                    float sx = levels[y * (w + 1) + Mathf.Min(w, x + 1)] - levels[y * (w + 1) + Mathf.Max(0, x - 1)];
                    float sy = levels[Mathf.Min(h, y + 1) * (w + 1) + x] - levels[Mathf.Max(0, y - 1) * (w + 1) + x];
                    float slope = Mathf.Sqrt(sx * sx + sy * sy) / 2f;
                    tones[i] = cubiertaCerca != null ? SueloCubierto(x, y, slope) : SueloTono(x, y, slope);
                }
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = y * (w + 1) + x, j = i + w + 1;
                    Vector3 a = obra.P(x, y, levels[i]), b = obra.P(x + 1, y, levels[i + 1]), c = obra.P(x + 1, y + 1, levels[j + 1]), d = obra.P(x, y + 1, levels[j]);
                    obra.Ground(10, a, b, c, d, tones[i], tones[i + 1], tones[j + 1], tones[j]);
                }
            if (world.Paving != null) PuebloFirme(world, levels);
        }

        /// <summary>Pasto seco, tierra o roca según la cuesta, con manchas.</summary>
        private static Color SueloTono(float x, float y, float slope)
        {
            float patch = Mathf.PerlinNoise(x * 0.045f + 11f, y * 0.045f + 5f), grain = Mathf.PerlinNoise(x * 0.31f, y * 0.31f);
            Color earth = new Color(0.98f, 0.93f, 0.84f), grass = new Color(0.62f, 0.78f, 0.56f), rock = new Color(1.12f, 1.12f, 1.14f);
            Color tone = Color.Lerp(earth, grass, Mathf.Clamp01((patch - 0.34f) * 3f));
            tone = Color.Lerp(tone, rock, Mathf.Clamp01((slope - 0.55f) * 1.8f));
            return Shade(tone, 0.86f + grain * 0.24f);
        }

        /// <summary>Calles: contorno suavizado de la vía pública, 5 cm sobre la malla del suelo.</summary>
        private void PuebloFirme(World world, float[] levels)
        {
            int w = (int)world.Width, h = (int)world.Height;
            for (int kind = 1; kind <= 3; kind++)
            {
                float[] field = new float[(w + 1) * (h + 1)];
                for (int y = 0; y <= h; y++)
                    for (int x = 0; x <= w; x++)
                    {
                        int sum = 0;
                        // Las cuatro casillas de un metro que se tocan en esta esquina. El camino va encima del empedrado.
                        for (int k = 0; k < 4; k++)
                        {
                            int cx = Mathf.Clamp(x - k % 2, 0, w - 1), cy = Mathf.Clamp(y - k / 2, 0, h - 1);
                            byte c = world.Paving[cy * w + cx];
                            if (c >= kind) sum++;
                        }
                        field[y * (w + 1) + x] = sum / 4f;
                    }
                if (kind > 1)
                {
                    // Bordes de carretera en curva suave, sin los dientes de la rejilla de un metro.
                    for (int pass = 0; pass < 2; pass++)
                    {
                        float[] soft = new float[field.Length];
                        for (int y = 0; y <= h; y++)
                            for (int x = 0; x <= w; x++)
                                for (int k = 0; k < 9; k++)
                                    soft[y * (w + 1) + x] += field[Mathf.Clamp(y + k / 3 - 1, 0, h) * (w + 1) + Mathf.Clamp(x + k % 3 - 1, 0, w)] / 9f;
                        field = soft;
                    }
                }
                float lift = 0.03f + 0.015f * kind;
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        int i = y * (w + 1) + x;
                        int[] at = { i, i + 1, i + w + 2, i + w + 1 };
                        int[] ox = { x, x + 1, x + 1, x }, oy = { y, y, y + 1, y + 1 };
                        if (field[at[0]] < 0.45f && field[at[1]] < 0.45f && field[at[2]] < 0.45f && field[at[3]] < 0.45f) continue;
                        if (kind == 1 && Covered(world, x, y, w, h)) continue;
                        List<Vector3> polygon = new List<Vector3>(8);
                        for (int k = 0; k < 4; k++)
                        {
                            int n = (k + 1) % 4;
                            float a = field[at[k]], b = field[at[n]];
                            Vector3 p = obra.P(ox[k], oy[k], levels[at[k]] + lift), q = obra.P(ox[n], oy[n], levels[at[n]] + lift);
                            if (a >= 0.45f) polygon.Add(p);
                            if ((a >= 0.45f) != (b >= 0.45f)) polygon.Add(Vector3.Lerp(p, q, (0.45f - a) / (b - a)));
                        }
                        float worn = 0.84f + 0.3f * Mathf.PerlinNoise(x * 0.21f + 40f, y * 0.21f);
                        Color tone = kind == 1 ? Shade(new Color(1.18f, 1.18f, 1.2f), worn) : kind == 2 ? Shade(new Color(0.94f, 0.9f, 0.84f), worn) : Shade(new Color(1.2f, 1.2f, 1.22f), 0.94f + (worn - 0.84f) * 0.3f);
                        for (int k = 1; k + 1 < polygon.Count; k++) obra.Tri(kind == 1 ? 9 : kind == 2 ? 10 : 12, polygon[0], polygon[k], polygon[k + 1], Vector3.up, tone);
                    }
            }
        }

        private static bool Covered(World world, int x, int y, int w, int h)
        {
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                    if (world.Paving[Mathf.Clamp(y + dy, 0, h - 1) * w + Mathf.Clamp(x + dx, 0, w - 1)] < 2) return false;
            return true;
        }

        /// <summary>El valle de alrededor, medido cada 40 m (Resources/Aren/valle). Se empalma con el borde del mapa. Sin colisión: no se juega.</summary>
        private void PuebloValle(World world)
        {
            float w = (float)world.Width, h = (float)world.Height;
            float[] outward = { 0f, 4f, 10f, 20f, 35f, 55f, 85f, 125f, 180f, 250f, 340f, 460f, 620f, 820f, 1080f, 1360f };
            if (valle != null)
            {
                // Con el relieve medido, una casilla cada 20 m: se ven los barrancos y los bancales grandes.
                outward = new float[71];
                float[] near = { 0f, 4f, 9f, 16f, 26f, 38f };
                for (int i = 0; i < outward.Length; i++) outward[i] = i < near.Length ? near[i] : 38f + (i - near.Length + 1) * 20f;
            }
            List<float> xs = Lines(w, outward), ys = Lines(h, outward);
            for (int j = 0; j + 1 < ys.Count; j++)
                for (int i = 0; i + 1 < xs.Count; i++)
                {
                    float mx = (xs[i] + xs[i + 1]) / 2f, my = (ys[j] + ys[j + 1]) / 2f;
                    if (mx > 0f && mx < w && my > 0f && my < h) continue;
                    Vector3 a = obra.P(xs[i], ys[j], Cota(world, xs[i], ys[j])), b = obra.P(xs[i + 1], ys[j], Cota(world, xs[i + 1], ys[j]));
                    Vector3 c = obra.P(xs[i + 1], ys[j + 1], Cota(world, xs[i + 1], ys[j + 1])), e = obra.P(xs[i], ys[j + 1], Cota(world, xs[i], ys[j + 1]));
                    float run = Mathf.Max(1f, Mathf.Max(xs[i + 1] - xs[i], ys[j + 1] - ys[j]));
                    float slope = Mathf.Max(Mathf.Abs(a.y - b.y) / Mathf.Max(1f, xs[i + 1] - xs[i]), Mathf.Abs(a.y - e.y) / Mathf.Max(1f, ys[j + 1] - ys[j]));
                    if (cubiertaLejos != null)
                    {
                        obra.Ground(run > 8f ? 11 : 10, a, b, c, e, SueloCubierto(xs[i], ys[j], slope), SueloCubierto(xs[i + 1], ys[j], slope), SueloCubierto(xs[i + 1], ys[j + 1], slope), SueloCubierto(xs[i], ys[j + 1], slope));
                        continue;
                    }
                    Color tone = Shade(SueloTono(mx * 0.35f, my * 0.35f, slope), run > 30f ? 0.9f : 1f);
                    // Lejos, la textura muy ampliada: repetida cada pocos metros se vería a cuadros.
                    obra.Quad(run > 8f ? 11 : 10, a, b, c, e, Vector3.up, tone);
                }
        }

        // ---- alrededores de Arén: Resources/Aren (tools/escenario_aren_real.py) ----------------

        private sealed class Rejilla
        {
            public int X, Y, Step, W, H;
            public float[] V;

            /// <summary>Cabecera "x y paso columnas filas"; después, números sueltos o una cifra por casilla.</summary>
            public static Rejilla Read(string name, bool digits)
            {
                TextAsset text = Resources.Load<TextAsset>("Aren/" + name);
                if (text == null) return null;
                string[] n = text.text.Split(new[] { ' ', '\n', '\r' }, System.StringSplitOptions.RemoveEmptyEntries);
                Rejilla g = new Rejilla { X = int.Parse(n[0]), Y = int.Parse(n[1]), Step = int.Parse(n[2]), W = int.Parse(n[3]), H = int.Parse(n[4]) };
                g.V = new float[g.W * g.H];
                for (int i = 0; i < g.V.Length; i++) g.V[i] = digits ? n[5 + i / g.W][i % g.W] - '0' : int.Parse(n[5 + i]) / 10f;
                return g;
            }

            public int Cell(float x, float y)
            {
                return (int)V[Mathf.Clamp(Mathf.FloorToInt((y - Y) / Step), 0, H - 1) * W + Mathf.Clamp(Mathf.FloorToInt((x - X) / Step), 0, W - 1)];
            }

            public float At(float x, float y)
            {
                float u = Mathf.Clamp((x - X) / Step, 0f, W - 1.001f), v = Mathf.Clamp((y - Y) / Step, 0f, H - 1.001f);
                int i = (int)u, j = (int)v;
                float a = Mathf.Lerp(V[j * W + i], V[j * W + i + 1], u - i), b = Mathf.Lerp(V[(j + 1) * W + i], V[(j + 1) * W + i + 1], u - i);
                return Mathf.Lerp(a, b, v - j);
            }
        }

        private Rejilla valle, cubiertaCerca, cubiertaLejos;

        private bool CargaAren()
        {
            bool aren = GameSession.MapName(session.Scenario).StartsWith("Arén (pueblo real)", System.StringComparison.Ordinal);
            valle = aren ? Rejilla.Read("valle", false) : null;
            cubiertaCerca = aren ? Rejilla.Read("cubierta_cerca", true) : null;
            cubiertaLejos = aren ? Rejilla.Read("cubierta_lejos", true) : null;
            return aren;
        }

        /// <summary>Cota del suelo: la del núcleo dentro del mapa y, fuera, la del valle empalmada en 60 m.</summary>
        private float Cota(World world, double px, double py)
        {
            float x = (float)px, y = (float)py, ex = Mathf.Clamp(x, 0f, (float)world.Width), ey = Mathf.Clamp(y, 0f, (float)world.Height);
            float level = (float)world.Ground(ex, ey);
            if (valle == null || (ex == x && ey == y)) return level;
            float t = Mathf.Clamp01(Mathf.Sqrt((x - ex) * (x - ex) + (y - ey) * (y - ey)) / 60f);
            return Mathf.Lerp(level, valle.At(x, y), t * t * (3f - 2f * t));
        }

        // 0 pasto, 1 roca, 2 cultivo, 3 matorral o bosque, 4 tierra rojiza.
        private static readonly Color[] CubiertaTonos = { new Color(0.86f, 0.87f, 0.62f), new Color(1.24f, 1.25f, 1.27f), new Color(1.03f, 0.96f, 0.77f), new Color(0.56f, 0.66f, 0.42f), new Color(1.14f, 0.76f, 0.58f) };

        /// <summary>Tono de la cubierta leída en la ortofoto, mezclada con las casillas de al lado para que no se vea la rejilla.</summary>
        private Color SueloCubierto(float x, float y, float slope)
        {
            Rejilla g = cubiertaCerca != null && x >= 0f && y >= 0f && x <= cubiertaCerca.W * 2 && y <= cubiertaCerca.H * 2 ? cubiertaCerca : cubiertaLejos;
            float wx = (Mathf.PerlinNoise(x * 0.4f, y * 0.4f) - 0.5f) * 2f, wy = (Mathf.PerlinNoise(x * 0.4f + 50f, y * 0.4f) - 0.5f) * 2f;
            float half = g.Step / 2f, u = (x + wx - g.X) / g.Step - 0.5f, v = (y + wy - g.Y) / g.Step - 0.5f;
            u -= Mathf.Floor(u);
            v -= Mathf.Floor(v);
            Color tone = Color.black;
            for (int k = 0; k < 4; k++)
            {
                float weight = (k % 2 == 0 ? 1f - u : u) * (k / 2 == 0 ? 1f - v : v);
                tone += CubiertaTonos[g.Cell(x + wx + (k % 2 * 2 - 1) * half, y + wy + (k / 2 * 2 - 1) * half)] * weight;
            }
            tone = Color.Lerp(tone, CubiertaTonos[1], Mathf.Clamp01((slope - 0.8f) * 1.6f));
            // Surcos en lo labrado.
            if (g.Cell(x, y) == 2 && g == cubiertaCerca && Mathf.FloorToInt(y + x * 0.35f) % 3 == 0) tone = Shade(tone, 0.86f);
            float patch = Mathf.PerlinNoise(x * 0.05f + 11f, y * 0.05f + 5f), grain = Mathf.PerlinNoise(x * 0.31f, y * 0.31f);
            return Shade(tone, 0.76f + patch * 0.2f + grain * 0.24f);
        }

        /// <summary>Lo que se ve y no se pisa: bosque, casas de las afueras y caminos.</summary>
        private void PuebloAfueras(World world)
        {
            TextAsset text = Resources.Load<TextAsset>("Aren/afueras");
            if (text == null) return;
            float w = (float)world.Width, h = (float)world.Height;
            int n = 0;
            foreach (string line in text.text.Split('\n'))
            {
                string[] p = line.Trim().Split(' ');
                if (p.Length < 4) continue;
                int first = p[0] == "casa" ? 3 : p[0] == "camino" ? 2 : 1;
                double[] v = new double[p.Length - first];
                for (int i = 0; i < v.Length; i++) v[i] = double.Parse(p[first + i], System.Globalization.CultureInfo.InvariantCulture);
                n++;
                if (p[0] == "arbol")
                {
                    float dx = Mathf.Max(0f, Mathf.Max(-(float)v[0], (float)v[0] - w)), dy = Mathf.Max(0f, Mathf.Max(-(float)v[1], (float)v[1] - h));
                    if (dx + dy < 40f) Arbol(world, v, 5000 + n);
                    else Copa(world, v, 5000 + n, 1.15f);
                }
                else if (p[0] == "casa")
                {
                    Planta house = new Planta("solar", p[1], double.Parse(p[2], System.Globalization.CultureInfo.InvariantCulture), v, -1, 0.0);
                    PuebloEdificio(world, house, new System.Random(31 * n));
                }
                else Camino(world, v, float.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture), w, h);
            }
        }

        /// <summary>Camino de fuera del mapa: cinta de tierra sobre la malla del valle, algo más alta cuanto más lejos.</summary>
        private void Camino(World world, double[] v, float width, float w, float h)
        {
            for (int k = 0; k + 3 < v.Length; k += 2)
            {
                Vector2 a = new Vector2((float)v[k], (float)v[k + 1]), b = new Vector2((float)v[k + 2], (float)v[k + 3]);
                float length = (b - a).magnitude;
                if (length < 0.5f) continue;
                Vector2 side = new Vector2(-(b - a).y, (b - a).x) / length * width / 2f;
                int pieces = Mathf.CeilToInt(length / 6f);
                for (int i = 0; i < pieces; i++)
                {
                    Vector2 q = Vector2.Lerp(a, b, i / (float)pieces), r = Vector2.Lerp(a, b, (i + 1f) / pieces), m = (q + r) / 2f;
                    if (m.x > 0f && m.y > 0f && m.x < w && m.y < h) continue;
                    float far = Mathf.Max(Mathf.Max(-m.x, m.x - w), Mathf.Max(-m.y, m.y - h));
                    float lift = Mathf.Clamp(0.08f + far * 0.005f, 0.08f, 0.8f), gq = Cota(world, q.x, q.y) + lift, gr = Cota(world, r.x, r.y) + lift;
                    obra.Quad(10, obra.P(q.x - side.x, q.y - side.y, gq), obra.P(r.x - side.x, r.y - side.y, gr), obra.P(r.x + side.x, r.y + side.y, gr), obra.P(q.x + side.x, q.y + side.y, gq), Vector3.up, new Color(1.12f, 1.04f, 0.92f));
                }
            }
        }

        /// <summary>Copa de ramas: tarjetas de hojas repartidas por un elipsoide, más oscuras abajo.</summary>
        private void Ramaje(Vector3 heart, float wide, float tall, int cards, float size, Color green, System.Random dice)
        {
            Color leaf = Shade(green, 1.75f);
            float turn = Next(dice, 0f, 6.28f);
            for (int k = 0; k < cards; k++)
            {
                float y = 1f - 1.7f * (k + 0.5f) / cards, ring = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y)), a = turn + k * 2.39996f;
                Vector3 dir = new Vector3(Mathf.Cos(a) * ring, y, Mathf.Sin(a) * ring);
                Vector3 at = heart + new Vector3(dir.x * wide, dir.y * tall, dir.z * wide) * 0.6f;
                // De cara hacia fuera, pero cada una a su aire.
                Vector3 face = (dir + new Vector3(Next(dice, -0.6f, 0.6f), Next(dice, -0.3f, 0.6f), Next(dice, -0.6f, 0.6f))).normalized;
                Vector3 u = Vector3.Cross(face, Mathf.Abs(face.y) > 0.9f ? Vector3.right : Vector3.up).normalized, v = Vector3.Cross(u, face);
                float s = size * Next(dice, 0.8f, 1.15f), light = Mathf.Lerp(0.6f, 1.12f, y * 0.5f + 0.5f) * Next(dice, 0.92f, 1.08f);
                obra.Tarjeta(14, at, u * s, v * s, heart, 0.35f, Shade(leaf, light * 0.88f), Shade(leaf, light), 0.7f, 1f);
            }
        }

        /// <summary>Copa sencilla sin tronco (30 vértices): árboles lejanos y matas.</summary>
        private void Copa(World world, double[] t, int seed, float height)
        {
            System.Random dice = new System.Random(seed);
            float r = (float)t[2], g = Cota(world, t[0], t[1]), turn = Next(dice, 0f, 6f);
            Vector3 c = obra.P(t[0], t[1], 0f), top = c + Vector3.up * (g + r * height * (height < 1f ? Next(dice, 1.1f, 1.7f) : Next(dice, 1.5f, 2.1f))), low = c + Vector3.up * (g - (height < 1f ? 0.5f : 0.15f));
            Color green = Color.Lerp(new Color(0.24f, 0.34f, 0.17f), new Color(0.41f, 0.45f, 0.24f), (float)dice.NextDouble());
            Vector3[] ring = new Vector3[5];
            for (int i = 0; i < 5; i++)
            {
                float a = turn + i * Mathf.PI * 0.4f, k = r * Next(dice, 0.85f, 1.2f);
                ring[i] = c + new Vector3(Mathf.Cos(a) * k, g + r * height * (height < 1f ? Next(dice, -0.15f, 0.3f) : Next(dice, 0.55f, 0.85f)), Mathf.Sin(a) * k);
            }
            // El bulto de siempre, encogido y oscuro, hace de sombra de dentro; lo que se ve son las hojas.
            Vector3 heart = c + Vector3.up * (g + r * height * (height < 1f ? 0.45f : 1.05f));
            float wide = height < 1f ? 1.05f : 1.15f;
            Ramaje(heart, r * wide, r * height * (height < 1f ? 0.75f : 1f), height < 1f ? 6 : 5, r * (height < 1f ? 0.72f : 0.95f), green, dice);
            for (int i = 0; i < 5; i++) ring[i] = Vector3.Lerp(heart, ring[i], 0.72f);
            top = Vector3.Lerp(heart, top, 0.72f);
            green = Shade(green, 0.9f);
            for (int i = 0; i < 5; i++)
            {
                Vector3 p = ring[i], q = ring[(i + 1) % 5], outward = (p + q) / 2f - c;
                outward.y = 0f;
                obra.Tri(0, p, q, top, outward + Vector3.up * r, Shade(green, Next(dice, 0.95f, 1.12f)));
                obra.Tri(0, p, q, low, outward - Vector3.up * r * 0.3f, Shade(green, 0.7f));
            }
        }

        /// <summary>Hierba seca suelta, solo dibujo, donde la cubierta es pasto o matorral.</summary>
        private static bool EnSurcos(World world, float x, float y)
        {
            foreach (Mueble m in world.Muebles)
                if (m.Kind == "surcos" && Mathf.Abs(x - (float)m.X) < 1.6f && Mathf.Abs(y - (float)m.Y) < 1.6f) return true;
            return false;
        }

        private void PuebloHierba(World world)
        {
            if (cubiertaCerca == null) return;
            System.Random dice = new System.Random(1957);
            for (int n = 0; n < 34000; n++)
            {
                float x = Next(dice, 1f, (float)world.Width - 1f), y = Next(dice, 1f, (float)world.Height - 1f);
                int kind = cubiertaCerca.Cell(x, y);
                if (kind == 1 ? dice.NextDouble() < 0.8 : kind == 2 && dice.NextDouble() < 0.6) continue;
                if (world.Paving != null && world.Paving[(int)y * (int)world.Width + (int)x] > 0 || world.Collides(x, y) || world.InsideHouse(x, y) || EnSurcos(world, x, y)) continue;
                float g = Cota(world, x, y) - 0.03f;
                Color tone = Color.Lerp(new Color(0.62f, 0.56f, 0.32f), new Color(0.42f, 0.48f, 0.25f), (float)dice.NextDouble());
                float turn = Next(dice, 0f, 3.14f), size = Next(dice, 0.16f, 0.32f);
                Vector3 foot = obra.P(x, y, g);
                for (int k = 0; k < 2; k++)
                {
                    float a = turn + k * 1.45f;
                    Vector3 u = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    obra.Tarjeta(15, foot + Vector3.up * size * 0.94f, u * size * 1.25f, Vector3.up * size, foot - Vector3.up * 2f, 1.2f, Shade(tone, 1.05f), Shade(tone, 1.7f), 0f, 1f);
                }
            }
        }

        /// <summary>Muro de sillería roto: remate a dientes y piedras caídas al pie.</summary>
        private void PuebloRuina(World world, Tapia t)
        {
            System.Random dice = new System.Random((int)(t.Points[0] * 100.0) * 31 + (int)(t.Points[1] * 100.0));
            Vector2 a = new Vector2((float)t.Points[0], (float)t.Points[1]), b = new Vector2((float)t.Points[2], (float)t.Points[3]);
            float length = (b - a).magnitude, width = (float)t.Width, wall = (float)t.Height;
            Vector2 dir = (b - a) / length;
            Vector3 u = new Vector3(dir.x, 0f, -dir.y), v = new Vector3(-dir.y, 0f, -dir.x);
            int pieces = Mathf.Max(2, Mathf.RoundToInt(length / 0.6f));
            for (int k = 0; k < pieces; k++)
            {
                Vector2 m = Vector2.Lerp(a, b, (k + 0.5f) / pieces);
                float g = Cota(world, m.x, m.y), run = length / pieces + 0.03f, high = wall * Next(dice, 0.84f, 1.06f);
                Color tone = Shade(new Color(1.02f, 0.97f, 0.88f), Next(dice, 0.86f, 1.04f));
                // Las dos caras de sillares y, dentro, el relleno, que queda más bajo o más alto.
                obra.Box(2, obra.P(m.x, m.y, 0f), u, v, run, width, g - 1.2f, g + high * 0.86f, tone);
                obra.Box(1, obra.P(m.x, m.y, 0f), u, v, run, width * Next(dice, 0.45f, 0.8f), g + high * 0.86f, g + high, Shade(tone, 0.95f));
            }
            for (int k = 0; k < 5; k++)
            {
                Vector2 m = Vector2.Lerp(a, b, (float)dice.NextDouble()) + new Vector2(-dir.y, dir.x) * (width / 2f + Next(dice, 0.1f, 1.5f)) * (dice.Next(2) * 2 - 1);
                float g = Cota(world, m.x, m.y), s = Next(dice, 0.15f, 0.42f), turn = Next(dice, 0f, 3f);
                Vector3 p = new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn));
                obra.Box(3, obra.P(m.x, m.y, 0f), p, new Vector3(-p.z, 0f, p.x), s * 1.4f, s, g - 0.2f, g + s * 0.6f, Shade(new Color(1f, 0.96f, 0.88f), Next(dice, 0.8f, 1f)));
            }
        }

        private static List<float> Lines(float size, float[] outward)
        {
            List<float> lines = new List<float>();
            for (int i = outward.Length - 1; i > 0; i--) lines.Add(-outward[i]);
            int n = Mathf.CeilToInt(size / 6f);
            for (int i = 0; i <= n; i++) lines.Add(size * i / n);
            for (int i = 1; i < outward.Length; i++) lines.Add(size + outward[i]);
            return lines;
        }

        // ---- edificios ---------------------------------------------------------

        private static float Next(System.Random r, float min, float max) { return min + (float)r.NextDouble() * (max - min); }

        private void PuebloEdificio(World world, Planta p, System.Random dice)
        {
            int n = p.Sides;
            Vector2[] ring = new Vector2[n];
            float low = float.MaxValue, high = float.MinValue;
            for (int i = 0; i < n; i++)
            {
                ring[i] = new Vector2((float)p.Points[i * 2], (float)p.Points[i * 2 + 1]);
                float g = Cota(world, ring[i].x, ring[i].y);
                low = Mathf.Min(low, g);
                high = Mathf.Max(high, g);
            }
            float sill = low;
            if (p.Hollow)
            {
                double[] d = p.AtDoor(0.5);
                sill = low = high = Cota(world, d[0], d[1]);
            }
            float eaves = low + (float)p.Eaves;
            // La iglesia es de mampostería con esquinas de sillares, como el resto del pueblo.
            int surface = p.Style == "mamposteria" || p.Style == "corral" || p.Style == "silleria" || p.Style == "campanario" ? 1
                : p.Style == "ocre" || p.Style == "almagre" || p.Style == "cochera" ? 5 : p.Style == "revoco" ? 6 : 4;
            Color tone = Shade(Color.white, Next(dice, 0.88f, 1.06f));
            if (p.Style == "almagre") tone = new Color(0.9f, 0.66f, 0.52f) * Next(dice, 0.92f, 1.02f);
            if (p.Style == "cochera") tone = new Color(1.2f, 1.04f, 0.86f);
            if (p.Style == "campanario")
            {
                PuebloCampanario(p, ring, low, eaves, tone);
                return;
            }

            // Cumbrera a lo largo del lado mayor, a dos aguas.
            Vector2 ridge = Vector2.right;
            float longest = 0f;
            for (int i = 0; i < n; i++)
            {
                Vector2 e = ring[(i + 1) % n] - ring[i];
                if (e.magnitude <= longest) continue;
                longest = e.magnitude;
                ridge = e / longest;
            }
            Vector2 across = new Vector2(-ridge.y, ridge.x);
            float from = float.MaxValue, to = float.MinValue;
            foreach (Vector2 v in ring)
            {
                from = Mathf.Min(from, Vector2.Dot(v, across));
                to = Mathf.Max(to, Vector2.Dot(v, across));
            }
            float middle = (from + to) / 2f, half = Mathf.Max(0.5f, (to - from) / 2f), rise = Mathf.Min(half * 0.34f, 3f);
            System.Func<Vector2, float> top = v => eaves + rise * (1f - Mathf.Abs(Vector2.Dot(v, across) - middle) / half);

            bool passage = p.Kind == "pasadizo";
            float under = passage ? high + 3f : low - 1.5f;
            // Casa enlucida sobre un bajo de piedra vista: muy común en el pueblo.
            bool plaster = surface > 2 && p.Style != "cochera", plinth = plaster && p.Eaves > 5.5 && dice.NextDouble() < 0.5;
            float stone = high + 3.05f;
            int front = p.DoorEdge;
            float best = 0f;
            for (int i = 0; i < n && p.DoorEdge < 0; i++)
            {
                double[] s = p.Side(i);
                if (s[4] > best && Outdoors(world, p, i, s[4] / 2.0)) { best = (float)s[4]; front = i; }
            }
            Color trim = surface == 1 || surface == 2 ? new Color(0.62f, 0.55f, 0.45f) : new Color(0.72f, 0.67f, 0.58f);
            Color[] woods = { new Color(0.36f, 0.25f, 0.16f), new Color(0.27f, 0.2f, 0.14f), new Color(0.24f, 0.33f, 0.27f), new Color(0.42f, 0.33f, 0.24f) };
            Color wood = woods[dice.Next(woods.Length)];
            if (p.Style == "cochera") wood = new Color(0.33f, 0.3f, 0.27f);
            for (int i = 0; i < n; i++)
            {
                Vector2 a = ring[i], b = ring[(i + 1) % n];
                double[] s = p.Side(i);
                float length = (float)s[4];
                Vector3 outside = new Vector3((float)s[3], 0f, (float)s[2]);
                List<float> cuts = new List<float> { 0f, length };
                float da = Vector2.Dot(a, across) - middle, db = Vector2.Dot(b, across) - middle;
                if (da * db < 0f) cuts.Add(length * da / (da - db));
                float d0 = -1f, d1 = -1f;
                if (p.Hollow && i == p.DoorEdge)
                {
                    d0 = (float)(p.DoorOffset - Planta.DoorWidth / 2.0);
                    d1 = d0 + (float)Planta.DoorWidth;
                    cuts.Add(d0);
                    cuts.Add(d1);
                }
                cuts.Sort();
                for (int k = 0; k + 1 < cuts.Count; k++)
                {
                    if (cuts[k + 1] - cuts[k] < 0.005f) continue;
                    Vector2 q = Vector2.Lerp(a, b, cuts[k] / length), r = Vector2.Lerp(a, b, cuts[k + 1] / length);
                    float mid = (cuts[k] + cuts[k + 1]) / 2f;
                    float bottom = mid > d0 && mid < d1 ? sill + PuebloDoorHeight : p.Arcade && i == p.DoorEdge ? high + PuebloArcade : under;
                    if (plinth && bottom < stone)
                    {
                        obra.Quad(1, obra.P(q.x, q.y, bottom), obra.P(r.x, r.y, bottom), obra.P(r.x, r.y, stone), obra.P(q.x, q.y, stone), outside, Color.white);
                        bottom = stone;
                    }
                    obra.Quad(surface, obra.P(q.x, q.y, bottom), obra.P(r.x, r.y, bottom), obra.P(r.x, r.y, top(r)), obra.P(q.x, q.y, top(q)), outside, tone);
                }
                if (p.Style != "corral") Fachada(world, p, i, i == front, high, eaves, trim, wood, dice);
            }
            if (p.Style != "silleria" && p.Style != "corral")
                for (int i = 0; i < n; i++) Remates(world, p, i, ridge, top, plaster && !plinth && !passage && !p.Arcade, surface, tone);
            if (p.Style == "mamposteria" && !passage && Propio(p.X0, p.Y1) < 0.6f) Esquinas(ring, low - 0.5f, eaves - 0.1f, new Color(0.74f, 0.71f, 0.66f));
            if (passage) Pasadizo(world, p, under, surface, tone);
            if (p.Arcade) Soportal(p, ring, low, high, surface, tone, wood);
            if (p.Style == "silleria") Esquinas(ring, low - 0.5f, eaves - 0.1f, PuebloRojiza);
            if (passage)
            {
                foreach (int[] t in Triangulate(ring))
                    obra.Tri(8, obra.P(ring[t[0]].x, ring[t[0]].y, under), obra.P(ring[t[1]].x, ring[t[1]].y, under), obra.P(ring[t[2]].x, ring[t[2]].y, under), Vector3.down, new Color(0.7f, 0.65f, 0.6f));
            }
            if (p.Hollow) Interior(world, p, ring, sill, Mathf.Min(eaves - 0.15f, p.Style == "silleria" ? 99f : sill + PuebloCeiling), wood, dice);
            Tejado(ring, top, across, middle, dice);
            if (p.Style != "corral" && p.Style != "silleria" && !passage && dice.NextDouble() < 0.6)
            {
                Vector2 c = Vector2.zero;
                foreach (Vector2 v in ring) c += v / n;
                c += ridge * Next(dice, -1.5f, 1.5f);
                if (Polygon.Contains(p.Points, c.x, c.y))
                {
                    float y = top(c);
                    Vector3 u = new Vector3(ridge.x, 0f, -ridge.y), v = new Vector3(across.x, 0f, -across.y);
                    obra.Box(surface, obra.P(c.x, c.y, 0f), u, v, 0.75f, 0.55f, y - 0.6f, y + 0.85f, tone);
                    obra.Box(7, obra.P(c.x, c.y, 0f), u, v, 0.95f, 0.75f, y + 0.85f, y + 0.97f, Color.white);
                }
            }
        }

        /// <summary>Delante de ese punto de la fachada hay aire: no es medianera.</summary>
        private static bool Outdoors(World world, Planta p, int side, double along)
        {
            double[] s = p.Side(side);
            double x = s[0] + s[2] * along + s[3] * 0.8, y = s[1] + s[3] * along - s[2] * 0.8;
            if (x < 0.5 || y < 0.5 || x > world.Width - 0.5 || y > world.Height - 0.5) return true;
            foreach (Planta o in world.Plantas)
                if (o != p && o.Kind != "pasadizo" && o.Contains(x, y)) return false;
            return true;
        }

        /// <summary>Altura del techo de un soportal sobre el punto más alto de la calle.</summary>
        private const float PuebloArcade = 3.05f;

        /// <summary>Hueco con remate de medio punto, pegado al muro: 'at' es el centro de la base.</summary>
        private void Vano(int m, Vector3 at, Vector3 u, Vector3 outward, float half, float from, float spring, Color color)
        {
            obra.Quad(m, at - u * half + Vector3.up * from, at + u * half + Vector3.up * from, at + u * half + Vector3.up * spring, at - u * half + Vector3.up * spring, outward, color);
            Disco(m, at + Vector3.up * spring, u, outward, half, 0f, Mathf.PI, 8, color);
        }

        /// <summary>Sector de círculo vertical.</summary>
        private void Disco(int m, Vector3 center, Vector3 u, Vector3 outward, float radius, float from, float to, int steps, Color color)
        {
            for (int k = 0; k < steps; k++)
            {
                float a = Mathf.Lerp(from, to, k / (float)steps), b = Mathf.Lerp(from, to, (k + 1f) / steps);
                obra.Tri(m, center, center + (u * Mathf.Cos(a) + Vector3.up * Mathf.Sin(a)) * radius, center + (u * Mathf.Cos(b) + Vector3.up * Mathf.Sin(b)) * radius, outward, color);
            }
        }

        /// <summary>Punto k de 'steps' del intradós: x a lo largo de la calle e y sobre el arranque.</summary>
        private static Vector2 Perfil(int k, int steps, float half, float rise, bool pointed)
        {
            float q = k / (float)steps;
            if (!pointed || rise <= half) return new Vector2(-Mathf.Cos(Mathf.PI * q) * half, Mathf.Sin(Mathf.PI * q) * rise);
            // Dos arcos de círculo que se cortan en la clave.
            float c = (rise * rise - half * half) / (2f * half), r = half + c, key = Mathf.Atan2(rise, c), a = key * (1f - Mathf.Abs(2f * q - 1f));
            float x = r * Mathf.Cos(a) - c;
            return new Vector2(q < 0.5f ? -x : x, r * Mathf.Sin(a));
        }

        /// <summary>Paño de muro calado por un arco, con dovelas en las dos caras. 'middle' es el centro del vano en la cara de fuera.</summary>
        private void Arco(Vector3 middle, Vector3 u, Vector3 outward, float half, float spring, float rise, float top, float thick, int surface, Color tone, bool pointed)
        {
            const int steps = 14;
            Color ashlar = new Color(0.96f, 0.86f, 0.74f);
            Vector3 back = -outward * thick;
            for (int k = 0; k < steps; k++)
            {
                Vector2 a = Perfil(k, steps, half, rise, pointed), b = Perfil(k + 1, steps, half, rise, pointed);
                Vector3 q = middle + u * a.x + Vector3.up * (spring + a.y), r = middle + u * b.x + Vector3.up * (spring + b.y);
                Vector3 qt = new Vector3(q.x, top, q.z), rt = new Vector3(r.x, top, r.z);
                obra.Quad(surface, q, r, rt, qt, outward, tone);
                obra.Quad(surface, q + back, r + back, rt + back, qt + back, -outward, tone);
                obra.Quad(3, q, r, r + back, q + back, middle + Vector3.up * spring - (q + r) / 2f, ashlar);
                // Dovelas, un poco salidas.
                float wx = (half + 0.3f) / half, wy = (rise + 0.27f) / rise;
                Vector3 qo = middle + u * (a.x * wx) + Vector3.up * Mathf.Min(top, spring + a.y * wy), ro = middle + u * (b.x * wx) + Vector3.up * Mathf.Min(top, spring + b.y * wy);
                Color c = Shade(ashlar, 0.88f + 0.05f * (k * 5 % 4));
                obra.Quad(3, q + outward * 0.04f, r + outward * 0.04f, ro + outward * 0.04f, qo + outward * 0.04f, outward, c);
                obra.Quad(3, q + back - outward * 0.04f, r + back - outward * 0.04f, ro + back - outward * 0.04f, qo + back - outward * 0.04f, -outward, c);
            }
        }

        /// <summary>Bocas en arco y vigas de una casa que cruza la calle por encima. La boca más baja de un paso largo va apuntada, como en el Arco de Simó.</summary>
        private void Pasadizo(World world, Planta p, float under, int surface, Color tone)
        {
            List<int> mouths = new List<int>();
            List<Vector3> centers = new List<Vector3>();
            List<float> grounds = new List<float>();
            for (int i = 0; i < p.Sides; i++)
            {
                double[] s = p.Side(i);
                if (s[4] < 1.6 || s[4] > 6.0) continue;
                int open = 0;
                foreach (double q in new[] { 0.3, 0.5, 0.7 })
                {
                    double x = s[0] + s[2] * s[4] * q + s[3] * 0.6, y = s[1] + s[3] * s[4] * q - s[2] * 0.6;
                    bool free = true;
                    foreach (Planta o in world.Plantas) if (o != p && o.Contains(x, y)) free = false;
                    if (free) open++;
                }
                if (open < 2) continue;
                mouths.Add(i);
                double mx = s[0] + s[2] * s[4] / 2.0, my = s[1] + s[3] * s[4] / 2.0;
                centers.Add(obra.P(mx, my, 0f));
                grounds.Add(Cota(world, mx, my));
            }
            // Las dos bocas de verdad son las más alejadas: puede haber además un hueco de lado.
            int first = 0, second = 0;
            for (int i = 0; i < mouths.Count; i++)
                for (int k = i + 1; k < mouths.Count; k++)
                    if ((centers[i] - centers[k]).magnitude > (centers[first] - centers[second]).magnitude) { first = i; second = k; }
            float away = mouths.Count > 1 ? (centers[first] - centers[second]).magnitude : 0f;
            for (int k = 0; k < mouths.Count; k++)
            {
                double[] s = p.Side(mouths[k]);
                Vector3 u = new Vector3((float)s[2], 0f, -(float)s[3]), outward = new Vector3((float)s[3], 0f, (float)s[2]);
                float length = (float)s[4], half = length / 2f - 0.2f, ground = grounds[k];
                bool pointed = away > 10f && (k == first || k == second) && ground <= Mathf.Min(grounds[first], grounds[second]);
                float crown = Mathf.Min(under - 0.12f, ground + 3.05f), rise = pointed ? Mathf.Min(half * 1.25f, 2f) : Mathf.Min(half, 1.35f), spring = crown - rise;
                Arco(centers[k], u, outward, half, spring, rise, under + 0.01f, 0.55f, surface, tone, pointed);
                foreach (float e in new[] { -1f, 1f })
                    obra.Box(3, centers[k] + u * (e * (length / 2f - 0.1f)) - outward * 0.255f, u, outward, 0.22f, 0.59f, ground - 1.2f, spring, new Color(0.9f, 0.8f, 0.69f));
            }
            if (away < 1f) return;
            // Vigas del forjado, de pared a pared.
            Vector3 axis = (centers[second] - centers[first]) / away, across = new Vector3(-axis.z, 0f, axis.x);
            float wide = (float)System.Math.Min(p.Side(mouths[first])[4], p.Side(mouths[second])[4]);
            for (float d = 0.9f; d < away - 0.6f; d += 0.75f)
                obra.Box(8, centers[first] + axis * d, across, axis, wide, 0.17f, under - 0.2f, under + 0.01f, new Color(0.45f, 0.38f, 0.33f));
        }

        /// <summary>Número entre 0 y 1 propio de cada sitio: no gasta el azar que decide el resto de la fachada.</summary>
        private static float Propio(double x, double y)
        {
            double v = System.Math.Sin(x * 12.9898 + y * 78.233) * 43758.5453;
            return (float)(v - System.Math.Floor(v));
        }

        /// <summary>Canes de madera bajo el alero y zócalo oscurecido por la humedad en las casas enlucidas.</summary>
        private void Remates(World world, Planta p, int side, Vector2 ridge, System.Func<Vector2, float> top, bool damp, int surface, Color tone)
        {
            double[] s = p.Side(side);
            float length = (float)s[4];
            if (length < 1f) return;
            Vector3 u = new Vector3((float)s[2], 0f, -(float)s[3]), outward = new Vector3((float)s[3], 0f, (float)s[2]);
            Color timber = new Color(0.55f, 0.46f, 0.39f);
            if (Mathf.Abs((float)s[2] * ridge.x + (float)s[3] * ridge.y) > 0.7f)
                for (float d = 0.3f; d < length; d += 0.8f)
                {
                    if (!Outdoors(world, p, side, d)) continue;
                    Vector2 at = new Vector2((float)(s[0] + s[2] * d), (float)(s[1] + s[3] * d));
                    obra.Box(8, obra.P(at.x, at.y, 0f) + outward * 0.14f, u, outward, 0.11f, 0.3f, top(at) - 0.2f, top(at) - 0.04f, timber);
                }
            if (!damp) return;
            int pieces = Mathf.Max(1, Mathf.CeilToInt(length / 1.5f));
            for (int k = 0; k < pieces; k++)
            {
                float a = length * k / pieces, b = length * (k + 1f) / pieces, m = (a + b) / 2f;
                if (!Outdoors(world, p, side, m)) continue;
                float ga = Cota(world, s[0] + s[2] * a, s[1] + s[3] * a), gb = Cota(world, s[0] + s[2] * b, s[1] + s[3] * b);
                Vector3 q = obra.P(s[0] + s[2] * a, s[1] + s[3] * a, 0f) + outward * 0.02f, r = obra.P(s[0] + s[2] * b, s[1] + s[3] * b, 0f) + outward * 0.02f;
                float ha = 0.35f + 0.45f * Propio(s[0] + a, s[1]), hb = 0.35f + 0.45f * Propio(s[0] + b, s[1]);
                obra.Quad(surface, q + Vector3.up * (ga - 0.6f), r + Vector3.up * (gb - 0.6f), r + Vector3.up * (gb + hb), q + Vector3.up * (ga + ha), outward, Shade(tone, 0.74f));
            }
        }

        /// <summary>Arco suelto que apuntala dos casas por encima de la calle, con su albardilla de losas.</summary>
        private void ArcoVolado(World world, Mueble m, Vector3 u, Vector3 v, Vector3 c)
        {
            float half = (float)m.Width / 2f, thick = (float)m.Depth, ground = float.MinValue;
            foreach (float e in new[] { -0.9f, 0f, 0.9f }) ground = Mathf.Max(ground, Cota(world, m.X + u.x * half * e, m.Y - u.z * half * e));
            float rise = Mathf.Min(half, 1.2f), spring = ground + 3.35f - rise, top = ground + 3.95f;
            Arco(c - v * (thick / 2f), u, -v, half, spring, rise, top, thick, 1, Color.white, false);
            // Los arranques se meten en las paredes, que pueden ir algo sesgadas.
            foreach (float e in new[] { -1f, 1f }) obra.Box(1, c + u * (e * (half + 0.2f)), u, v, 0.4f, thick, spring - 0.5f, top, Color.white);
            for (int k = 0; k < 4; k++)
                obra.Box(3, c + u * (((k + 0.5f) / 4f - 0.5f) * (half * 2f + 0.3f)), u, v, (half * 2f + 0.3f) / 4f - 0.03f, thick + 0.16f, top, top + 0.09f, Shade(Color.white, 0.86f + 0.06f * (k % 3)));
        }

        /// <summary>Portal de medio punto con dovelas grandes y un escudo encima.</summary>
        private void PortalBlasonado(Vector3 at, Vector3 u, Vector3 outward, float half, float ground)
        {
            Color stone = new Color(0.98f, 0.88f, 0.76f);
            float spring = ground + 1.85f;
            obra.Quad(3, at - u * (half + 0.55f) + outward * 0.08f + Vector3.up * (ground - 0.4f), at + u * (half + 0.55f) + outward * 0.08f + Vector3.up * (ground - 0.4f),
                at + u * (half + 0.55f) + outward * 0.08f + Vector3.up * spring, at - u * (half + 0.55f) + outward * 0.08f + Vector3.up * spring, outward, stone);
            for (int k = 0; k < 11; k++) Disco(3, at + outward * 0.08f + Vector3.up * spring, u, outward, half + 0.55f, (k + 0.03f) * Mathf.PI / 11f, (k + 0.97f) * Mathf.PI / 11f, 2, Shade(stone, 0.88f + 0.05f * (k * 5 % 4)));
            Vano(8, at + outward * 0.11f, u, outward, half, ground - 0.4f, spring, new Color(0.62f, 0.48f, 0.36f));
            obra.Box(0, at + outward * 0.12f, u, outward, 0.03f, 0.02f, ground, spring + half - 0.02f, new Color(0.1f, 0.08f, 0.07f));
            float crest = spring + half + 0.75f;
            obra.Box(3, at + outward * 0.08f, u, outward, 0.95f, 0.16f, crest, crest + 1.15f, stone);
            obra.Box(3, at + outward * 0.15f, u, outward, 0.6f, 0.14f, crest + 0.32f, crest + 0.95f, Shade(stone, 0.82f));
            Disco(3, at + outward * 0.22f + Vector3.up * (crest + 0.33f), u, outward, 0.3f, Mathf.PI, Mathf.PI * 2f, 8, Shade(stone, 0.82f));
            obra.Box(3, at + outward * 0.12f, u, outward, 1.15f, 0.24f, crest + 1.15f, crest + 1.28f, stone);
        }

        /// <summary>Arcos, pilares, techo y muro del fondo de un soportal.</summary>
        private void Soportal(Planta p, Vector2[] ring, float low, float high, int surface, Color tone, Color wood)
        {
            double[] s = p.Side(p.DoorEdge);
            float length = (float)s[4], depth = (float)p.Depth, pillar = (float)Planta.Pillar, top = high + PuebloArcade;
            Vector3 u = new Vector3((float)s[2], 0f, -(float)s[3]), outward = new Vector3((float)s[3], 0f, (float)s[2]), origin = obra.P(s[0], s[1], 0f);
            float bay = (length - pillar) / p.Arches, half = (bay - pillar) / 2f, crown = PuebloArcade - 0.28f, rise = p.Shape == "apuntado" ? Mathf.Min(half * 1.2f, 1.9f) : Mathf.Min(half, 1.25f), spring = high + crown - rise;
            for (int i = 0; i <= p.Arches; i++)
                obra.Box(1, origin + u * (pillar / 2f + bay * i) - outward * (pillar / 2f), u, outward, pillar, pillar, low - 1.5f, top, tone);
            for (int i = 0; i < p.Arches; i++)
            {
                Vector3 middle = origin + u * (pillar / 2f + bay * (i + 0.5f));
                if (p.Shape == "dintel")
                {
                    // Viga de madera de pilar a pilar.
                    obra.Box(surface, middle - outward * (pillar / 2f), u, outward, half * 2f, pillar, high + 2.62f, top, tone);
                    obra.Box(8, middle - outward * (pillar / 2f - 0.03f), u, outward, half * 2f + 0.5f, pillar, high + 2.36f, high + 2.63f, new Color(0.7f, 0.62f, 0.55f));
                }
                else Arco(middle, u, outward, half, spring, rise, top, pillar, surface, tone, p.Shape == "apuntado");
            }
            Vector3 deep = origin - outward * depth;
            obra.Quad(surface, deep - u * 1.5f + Vector3.up * (low - 1.5f), deep + u * (length + 1.5f) + Vector3.up * (low - 1.5f), deep + u * (length + 1.5f) + Vector3.up * top, deep - u * 1.5f + Vector3.up * top, outward, tone);
            for (int i = 0; i < p.Arches; i++)
            {
                Vector3 at = deep + u * (pillar / 2f + bay * (i + 0.5f));
                obra.Box(3, at, u, outward, 1.5f, 0.1f, low - 0.5f, high + 2.35f, Color.white);
                obra.Box(8, at + outward * 0.04f, u, outward, 1.1f, 0.1f, low - 0.5f, high + 2.15f, Shade(wood, 2.2f));
            }
            double[] next = p.Side((p.DoorEdge + 1) % p.Sides), last = p.Side((p.DoorEdge + p.Sides - 1) % p.Sides);
            foreach (double[] e in new[] { next, last })
            {
                // Cara interior de los testeros, 0,4 m hacia dentro como en el núcleo.
                Vector3 side = new Vector3((float)e[3], 0f, (float)e[2]), along = new Vector3((float)e[2], 0f, -(float)e[3]);
                Vector3 a = obra.P(e[0], e[1], 0f) - side * PuebloWall, b = a + along * (float)e[4];
                if (e == next) b = a + along * Mathf.Min(depth, (float)e[4]); else a = b - along * Mathf.Min(depth, (float)e[4]);
                obra.Quad(surface, a + Vector3.up * (low - 1.5f), b + Vector3.up * (low - 1.5f), b + Vector3.up * top, a + Vector3.up * top, -side, tone);
            }
            foreach (int[] t in Triangulate(ring))
                obra.Tri(8, obra.P(ring[t[0]].x, ring[t[0]].y, top), obra.P(ring[t[1]].x, ring[t[1]].y, top), obra.P(ring[t[2]].x, ring[t[2]].y, top), Vector3.down, new Color(0.7f, 0.65f, 0.6f));
        }

        /// <summary>Sillares rojizos en las esquinas salientes de la iglesia.</summary>
        private void Esquinas(Vector2[] ring, float from, float to, Color stone)
        {
            for (int i = 0; i < ring.Length; i++)
            {
                Vector2 before = ring[(i + ring.Length - 1) % ring.Length], at = ring[i], after = ring[(i + 1) % ring.Length];
                Vector2 e = (at - before).normalized, f = (after - at).normalized;
                if (e.x * f.y - e.y * f.x < 0.5f || (at - before).magnitude < 2f || (after - at).magnitude < 2f) continue;
                Vector3 a = new Vector3(-e.x, 0f, e.y), b = new Vector3(f.x, 0f, -f.y), na = new Vector3(e.y, 0f, e.x) * 0.03f, nb = new Vector3(f.y, 0f, f.x) * 0.03f, o = obra.P(at.x, at.y, 0f) + na + nb;
                int k = 0;
                for (float y = from; y < to - 0.1f; y += 0.46f, k++)
                {
                    Vector3 lo = Vector3.up * y, hi = Vector3.up * Mathf.Min(to, y + 0.44f);
                    float wa = k % 2 == 0 ? 0.85f : 0.5f, wb = k % 2 == 0 ? 0.5f : 0.85f;
                    Color c = Shade(stone, 0.9f + 0.14f * ((k * 7 + i * 3) % 5) / 4f);
                    obra.Quad(3, o + lo, o + a * wa + lo, o + a * wa + hi, o + hi, na, c);
                    obra.Quad(3, o + lo, o + b * wb + lo, o + b * wb + hi, o + hi, nb, c);
                }
            }
        }

        private static readonly Color PuebloRojiza = new Color(0.86f, 0.75f, 0.66f);

        /// <summary>Portada de la iglesia: rosetón, imposta, hornacina y puerta con pilastras.</summary>
        private void Portada(Vector3 at, Vector3 u, Vector3 outward, float left, float right, float ground, float eaves)
        {
            Color stone = new Color(1f, 0.93f, 0.82f), dark = new Color(0.1f, 0.1f, 0.12f);
            float rose = eaves - 0.9f, band = Mathf.Max(ground + 6.4f, eaves - 4.6f), lintel = ground + PuebloDoorHeight;
            Disco(3, at + outward * 0.05f + Vector3.up * rose, u, outward, 1.75f, 0f, Mathf.PI * 2f, 24, PuebloRojiza);
            Disco(3, at + outward * 0.08f + Vector3.up * rose, u, outward, 1.5f, 0f, Mathf.PI * 2f, 24, stone);
            Disco(0, at + outward * 0.11f + Vector3.up * rose, u, outward, 1.15f, 0f, Mathf.PI * 2f, 24, dark);
            // Cristales de color en gajos.
            Color[] glass = { new Color(0.16f, 0.22f, 0.4f), new Color(0.2f, 0.34f, 0.24f), new Color(0.36f, 0.16f, 0.2f) };
            for (int k = 0; k < 12; k++) Disco(0, at + outward * 0.14f + Vector3.up * rose, u, outward, 1.05f, (k + 0.08f) * Mathf.PI / 6f, (k + 0.92f) * Mathf.PI / 6f, 2, glass[k % 3]);
            obra.Box(3, at + u * ((left + right) / 2f) + outward * 0.12f, u, outward, right - left, 0.3f, band, band + 0.3f, stone);
            // Hornacina con su imagen.
            Vano(3, at + outward * 0.05f, u, outward, 0.62f, lintel + 1.35f, lintel + 2.6f, stone);
            Vano(0, at + outward * 0.08f, u, outward, 0.42f, lintel + 1.5f, lintel + 2.6f, new Color(0.24f, 0.2f, 0.17f));
            obra.Drum(3, at + outward * 0.18f, 6, 0.2f, 0.13f, lintel + 1.5f, lintel + 2.4f, stone, true);
            obra.Drum(3, at + outward * 0.18f, 6, 0.11f, 0.1f, lintel + 2.4f, lintel + 2.66f, stone, true);
            float w = (float)Planta.DoorWidth / 2f;
            foreach (float e in new[] { -1f, 1f })
            {
                obra.Box(3, at + u * (e * (w + 0.45f)) + outward * 0.14f, u, outward, 0.5f, 0.3f, ground - 0.5f, lintel + 0.5f, stone);
                obra.Box(3, at + u * (e * (w + 0.45f)) + outward * 0.18f, u, outward, 0.66f, 0.4f, ground - 0.5f, ground + 0.45f, stone);
                obra.Box(3, at + u * (e * (w + 0.45f)) + outward * 0.14f, u, outward, 0.3f, 0.3f, lintel + 0.9f, lintel + 1.6f, stone);
            }
            obra.Box(3, at + outward * 0.12f, u, outward, w * 2f + 0.5f, 0.26f, lintel, lintel + 0.5f, stone);
            obra.Box(3, at + outward * 0.22f, u, outward, w * 2f + 1.9f, 0.5f, lintel + 0.5f, lintel + 0.75f, stone);
        }

        /// <summary>Tiesto de barro con geranios.</summary>
        private void Tiesto(Vector3 at, Vector3 u, Vector3 outward, float level, float size)
        {
            float q = Propio(at.x * 3.1, at.z);
            obra.Drum(0, at, 6, size * 0.38f, size * 0.52f, level, level + size, new Color(0.56f, 0.3f, 0.2f), true);
            Color leaf = Shade(new Color(0.24f, 0.36f, 0.18f), 0.85f + 0.3f * q);
            obra.Drum(0, at, 7, size * 0.5f, size * 0.82f, level + size * 0.95f, level + size * 1.4f, leaf, false);
            obra.Drum(0, at, 7, size * 0.82f, size * 0.4f, level + size * 1.4f, level + size * 1.85f, Shade(leaf, 1.12f), true);
            Color flower = q < 0.6f ? new Color(0.68f, 0.13f, 0.14f) : new Color(0.82f, 0.5f, 0.56f);
            for (int k = 0; k < 6; k++)
            {
                float a = (k + q) * Mathf.PI / 3f, r = size * (k % 2 == 0 ? 0.68f : 0.35f), y = level + size * (k % 2 == 0 ? 1.5f : 1.8f);
                obra.Drum(0, at + u * (Mathf.Cos(a) * r) + outward * (Mathf.Sin(a) * r), 5, size * 0.15f, size * 0.1f, y, y + size * 0.2f, flower, true);
            }
        }

        /// <summary>Losa de piedra y barandilla de hierro.</summary>
        private void Balcon(Vector3 at, Vector3 u, Vector3 outward, float width, float level)
        {
            Color iron = new Color(0.09f, 0.09f, 0.1f);
            float half = width / 2f - 0.02f;
            if (Propio(at.x, at.z + level) < 0.45f)
                foreach (float e in new[] { -0.72f, 0.72f }) Tiesto(at + u * (half * e) + outward * 0.5f, u, outward, level + 0.03f, 0.24f);
            obra.Box(3, at + outward * 0.35f, u, outward, width, 0.7f, level - 0.1f, level + 0.03f, Color.white);
            obra.Box(0, at + outward * 0.67f, u, outward, width, 0.04f, level + 0.93f, level + 0.98f, iron);
            foreach (float e in new[] { -half, half }) obra.Box(0, at + u * e + outward * 0.35f, u, outward, 0.04f, 0.68f, level + 0.93f, level + 0.98f, iron);
            int bars = Mathf.Max(2, Mathf.RoundToInt(width / 0.19f));
            for (int bar = 0; bar <= bars; bar++) obra.Box(0, at + u * (half * (2f * bar / bars - 1f)) + outward * 0.67f, u, outward, 0.025f, 0.025f, level, level + 0.95f, iron);
        }

        /// <summary>Casa baja con cochera: ventanas con reja y jambas blancas a los lados del portón, puerta y zócalo.</summary>
        private void FachadaCochera(World world, Planta p, float ground, System.Action<int, float, float, float, float, float, Color> plate, Vector3 origin, Vector3 u, Vector3 outward, float length)
        {
            float door = (float)p.DoorOffset, east = u.x >= 0f ? 1f : -1f, w = (float)Planta.DoorWidth / 2f;
            Color white = new Color(1.1f, 1.08f, 1.02f), wood = new Color(0.3f, 0.17f, 0.13f), iron = new Color(0.12f, 0.1f, 0.1f), base_ = new Color(0.9f, 0.66f, 0.52f);
            plate(5, 0f, door - w - 0.3f, ground - 1.4f, ground + 0.45f, 0.02f, base_);
            plate(5, door + w + 0.3f, length, ground - 1.4f, ground + 0.45f, 0.02f, base_);
            // El blanco del portón, comido por abajo.
            foreach (float e in new[] { -1f, 1f }) plate(4, door + e * (w + 0.15f) - 0.15f, door + e * (w + 0.15f) + 0.15f, ground + 0.1f, ground + PuebloDoorHeight + 0.12f, 0.035f, white);
            plate(4, door - w, door + w, ground + PuebloDoorHeight, ground + PuebloDoorHeight + 0.12f, 0.035f, white);
            foreach (float[] v in new[] { new[] { 3.1f, 0.5f, 0.95f, 2.45f }, new[] { -2.3f, 0.27f, 0.95f, 2.15f } })
            {
                float c = door + east * v[0];
                if (c - v[1] < 0.4f || c + v[1] > length - 0.4f) continue;
                plate(4, c - v[1] - 0.2f, c + v[1] + 0.2f, ground + v[2] - 0.12f, ground + v[3] + 0.16f, 0.03f, white);
                plate(8, c - v[1], c + v[1], ground + v[2], ground + v[3], 0.05f, wood * 2f);
                int bars = Mathf.RoundToInt(v[1] * 2f / 0.16f);
                for (int k = 0; k <= bars; k++) obra.Box(0, origin + u * (c - v[1] + 2f * v[1] * k / bars) + outward * 0.1f, u, outward, 0.022f, 0.022f, ground + v[2], ground + v[3], iron);
                foreach (float y in new[] { 0.2f, 0.5f, 0.8f }) obra.Box(0, origin + u * c + outward * 0.1f, u, outward, v[1] * 2f, 0.025f, ground + Mathf.Lerp(v[2], v[3], y), ground + Mathf.Lerp(v[2], v[3], y) + 0.025f, iron);
            }
            float small = door - east * 3.9f;
            if (small > 0.8f && small < length - 0.8f)
            {
                plate(4, small - 0.6f, small + 0.6f, ground - 0.3f, ground + 2.3f, 0.03f, white);
                plate(8, small - 0.43f, small + 0.43f, ground - 0.3f, ground + 2.15f, 0.05f, wood * 2f);
            }
        }

        /// <summary>Ventanas, puerta y balcones de un lado.</summary>
        private void Fachada(World world, Planta p, int side, bool front, float high, float eaves, Color trim, Color wood, System.Random dice)
        {
            double[] s = p.Side(side);
            float length = (float)s[4];
            if (length < 2f) return;
            Vector3 u = new Vector3((float)s[2], 0f, -(float)s[3]), outward = new Vector3((float)s[3], 0f, (float)s[2]);
            Vector3 origin = obra.P(s[0], s[1], 0f);
            System.Action<int, float, float, float, float, float, Color> plate = (m, a, b, y0, y1, d, c) =>
                obra.Quad(m, origin + u * a + outward * d + Vector3.up * y0, origin + u * b + outward * d + Vector3.up * y0,
                    origin + u * b + outward * d + Vector3.up * y1, origin + u * a + outward * d + Vector3.up * y1, outward, c);
            Color dark = new Color(0.1f, 0.1f, 0.11f);
            // Hueco con fondo: jambas, dintel y alféizar de piedra que sobresalen, y carpintería sobre el cristal.
            System.Action<float, float, float, float, float, int, Color> window = (c, half, y0, y1, edge, m, stone) =>
            {
                plate(13, c - half, c + half, y0, y1, 0.015f, dark);
                Vector3 at = origin + u * c;
                foreach (float e in new[] { -1f, 1f }) obra.Box(m, at + u * (e * (half + edge / 2f)) + outward * 0.04f, u, outward, edge, 0.1f, y0, y1, stone);
                obra.Box(m, at + outward * 0.045f, u, outward, (half + edge) * 2f, 0.11f, y1, y1 + edge, stone);
                obra.Box(m, at + outward * 0.07f, u, outward, (half + edge) * 2f + 0.08f, 0.16f, y0 - 0.1f, y0, Shade(stone, 0.94f));
                Color sash = Shade(wood, 1.7f);
                const float bar = 0.028f;
                plate(8, c - bar, c + bar, y0, y1, 0.04f, sash);
                foreach (float e in new[] { -1f, 1f }) plate(8, c + e * (half - bar) - bar, c + e * (half - bar) + bar, y0, y1, 0.04f, sash);
                foreach (float q in new[] { 0f, 0.36f, 0.7f, 1f })
                {
                    float y = Mathf.Lerp(y0 + bar, y1 - bar, q);
                    plate(8, c - half, c + half, y - bar * (q > 0f && q < 1f ? 0.55f : 1f), y + bar * (q > 0f && q < 1f ? 0.55f : 1f), 0.036f, sash);
                }
            };
            if (p.Style == "silleria")
            {
                // Iglesia: ventanas altas y estrechas, sin balcones.
                for (float c = 2.6f; c < length - 1.6f && side != p.DoorEdge; c += 4.6f)
                {
                    if (!Outdoors(world, p, side, c) || eaves - high < 5f) continue;
                    plate(3, c - 0.6f, c + 0.6f, eaves - 3.3f, eaves - 1f, 0.03f, Color.white);
                    plate(13, c - 0.35f, c + 0.35f, eaves - 3.05f, eaves - 1.25f, 0.05f, dark);
                }
                if (side == p.DoorEdge)
                {
                    // Los extremos que tapan la torre o la casa de al lado no llevan imposta.
                    float left = 0f, right = length;
                    while (left < length && !Outdoors(world, p, side, left + 0.05)) left += 0.25f;
                    while (right > left && !Outdoors(world, p, side, right - 0.05)) right -= 0.25f;
                    float door = (float)p.DoorOffset;
                    Portada(origin + u * door, u, outward, left - door, right - door, high, eaves);
                }
                return;
            }
            if (p.Style == "cochera" && side == p.DoorEdge)
            {
                FachadaCochera(world, p, high, plate, origin, u, outward, length);
                return;
            }
            if (p.Style == "almagre") trim = new Color(0.27f, 0.32f, 0.62f);
            if (p.Style == "cochera") wood = new Color(0.2f, 0.42f, 0.24f);
            int columns = Mathf.Max(1, Mathf.FloorToInt((length - 0.6f) / 2.7f));
            int frame = p.Style == "almagre" ? 0 : 3;
            // Balcón corrido en el primer piso de algunas casas.
            bool wide = front && columns > 1 && length < 14f && dice.NextDouble() < 0.28;
            int opened = 0;
            int floors = Mathf.Max(1, Mathf.RoundToInt((eaves - high - 3.3f) / 2.9f) + 1);
            for (int column = 0; column < columns; column++)
            {
                float c = length * (column + 0.5f) / columns;
                if (!Outdoors(world, p, side, c)) continue;
                for (int floor = 0; floor < floors; floor++)
                {
                    float level = floor == 0 ? high : high + 3.3f + 2.9f * (floor - 1);
                    if (floor == 0)
                    {
                        if (p.Kind == "pasadizo" || (p.Arcade && side == p.DoorEdge) || (p.Hollow && side == p.DoorEdge && Mathf.Abs(c - (float)p.DoorOffset) < 1.9f)) continue;
                        double gx = s[0] + s[2] * c + s[3] * 0.5, gy = s[1] + s[3] * c - s[2] * 0.5;
                        float ground = Cota(world, gx, gy);
                        if (front && !p.Hollow && column == columns / 2)
                        {
                            // Puerta cerrada, a la cota de la calle.
                            bool barn = length > 4f && dice.NextDouble() < 0.3;
                            float w = barn ? 1.15f : 0.55f, t = ground + (barn ? 2.6f : 2.15f);
                            if (t > eaves - 0.2f) continue;
                            if (dice.NextDouble() < 0.45 && t + 0.6f < eaves)
                            {
                                // Portal de medio punto con dovelas.
                                float spring = t - (barn ? 0.75f : 0.35f), arch = barn ? 1.15f : 0.62f;
                                Vector3 foot = origin + u * c;
                                Vano(3, foot + outward * 0.03f, u, outward, arch + 0.26f, ground - 0.3f, spring, Color.white);
                                Vano(8, foot + outward * 0.06f, u, outward, arch, ground - 0.3f, spring, Shade(wood, 2.2f));
                                continue;
                            }
                            plate(3, c - w - 0.18f, c + w + 0.18f, ground - 0.3f, t + 0.2f, 0.03f, Color.white);
                            plate(8, c - w, c + w, ground - 0.3f, t, 0.06f, Shade(wood, 2.2f));
                            continue;
                        }
                        if (dice.NextDouble() < 0.5 || level + 2.1f > eaves - 0.2f) continue;
                        float y = Mathf.Max(level, ground) + 1.3f;
                        if (y + 0.7f > eaves - 0.2f) continue;
                        window(c, 0.28f, y, y + 0.6f, 0.13f, frame, frame == 0 ? trim : trim * 1.5f);
                        continue;
                    }
                    if (dice.NextDouble() < 0.12 || level + 2.3f > eaves) continue;
                    bool balcony = front && (floor == 1 && wide || dice.NextDouble() < (floor == 1 ? 0.62 : 0.4));
                    float from = level + (balcony ? 0.05f : 0.95f), to = level + 2.15f;
                    window(c, 0.45f, from, to, 0.16f, frame, frame == 0 ? trim : trim * 1.5f);
                    if (dice.NextDouble() < 0.55)
                    {
                        // Contraventanas de madera, cerradas o a medio abrir.
                        float open = dice.NextDouble() < 0.5 ? 0.02f : 0.24f;
                        plate(8, c - 0.45f, c - open, from, to, 0.065f, Shade(wood, 2f));
                        plate(8, c + open, c + 0.45f, from, to, 0.065f, Shade(wood, 2f));
                    }
                    if (!balcony) continue;
                    if (floor == 1 && wide) opened++;
                    else Balcon(origin + u * c, u, outward, 1.7f, level);
                }
            }
            if (opened > 0) Balcon(origin + u * (length / 2f), u, outward, length - length / columns + 1.5f, high + 3.3f);
        }

        private void Tejado(Vector2[] ring, System.Func<Vector2, float> top, Vector2 across, float middle, System.Random dice)
        {
            Vector2[] wide = Offset(ring, -0.32f);
            Color tile = Shade(new Color(1f, Next(dice, 0.9f, 1f), Next(dice, 0.84f, 1f)), Next(dice, 0.78f, 1.02f));
            List<int[]> triangles = Triangulate(wide);
            foreach (int[] t in triangles)
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    // Cada faldón por su lado de la cumbrera.
                    List<Vector2> part = new List<Vector2>();
                    for (int k = 0; k < 3; k++)
                    {
                        Vector2 a = wide[t[k]], b = wide[t[(k + 1) % 3]];
                        float da = (Vector2.Dot(a, across) - middle) * sign, db = (Vector2.Dot(b, across) - middle) * sign;
                        if (da >= 0f) part.Add(a);
                        if ((da >= 0f) != (db >= 0f)) part.Add(Vector2.Lerp(a, b, da / (da - db)));
                    }
                    for (int k = 1; k + 1 < part.Count; k++)
                    {
                        Vector3 a = obra.P(part[0].x, part[0].y, top(part[0])), b = obra.P(part[k].x, part[k].y, top(part[k])), c = obra.P(part[k + 1].x, part[k + 1].y, top(part[k + 1]));
                        Vector3 thick = Vector3.up * 0.14f;
                        obra.Tri(7, a + thick, b + thick, c + thick, Vector3.up, tile);
                        obra.Tri(8, a, b, c, Vector3.down, new Color(0.6f, 0.56f, 0.52f));
                    }
                }
            for (int i = 0; i < wide.Length; i++)
            {
                Vector2 a = wide[i], b = wide[(i + 1) % wide.Length], e = b - a;
                float da = Vector2.Dot(a, across) - middle, db = Vector2.Dot(b, across) - middle;
                Vector2 m = da * db < 0f ? Vector2.Lerp(a, b, da / (da - db)) : (a + b) / 2f;
                Vector3 outward = new Vector3(e.y, 0f, e.x);
                foreach (Vector2[] piece in new[] { new[] { a, m }, new[] { m, b } })
                {
                    Vector3 q = obra.P(piece[0].x, piece[0].y, top(piece[0])), r = obra.P(piece[1].x, piece[1].y, top(piece[1]));
                    obra.Quad(7, q, r, r + Vector3.up * 0.14f, q + Vector3.up * 0.14f, outward, Shade(tile, 0.75f));
                }
            }
        }

        /// <summary>Interior de una casa con puerta: caras de dentro de los muros del núcleo, jambas, suelo y techo.</summary>
        private void Interior(World world, Planta p, Vector2[] ring, float floor, float ceiling, Color wood, System.Random dice)
        {
            Vector2[] inner = Offset(ring, PuebloWall);
            bool church = p.Style == "silleria";
            int lining = church ? 2 : dice.NextDouble() < 0.7 ? 4 : 5;
            Color tone = Shade(Color.white, church ? 1f : Next(dice, 0.86f, 1f));
            for (int i = 0; i < p.Sides; i++)
            {
                double[] s = p.Side(i);
                Vector2 a = inner[i], b = inner[(i + 1) % inner.Length], u = new Vector2((float)s[2], (float)s[3]);
                Vector3 inward = -new Vector3((float)s[3], 0f, (float)s[2]);
                System.Action<Vector2, Vector2, float, float> face = (q, r, lo, hi) =>
                    obra.Quad(lining, obra.P(q.x, q.y, lo), obra.P(r.x, r.y, lo), obra.P(r.x, r.y, hi), obra.P(q.x, q.y, hi), inward, tone);
                if (i != p.DoorEdge)
                {
                    face(a, b, floor - 0.3f, ceiling);
                    continue;
                }
                Vector2 door = new Vector2((float)s[0], (float)s[1]) + u * (float)(p.DoorOffset - Planta.DoorWidth / 2.0), n = new Vector2(-u.y, u.x) * PuebloWall;
                Vector2 end = door + u * (float)Planta.DoorWidth;
                face(a, door + n, floor - 0.3f, ceiling);
                face(end + n, b, floor - 0.3f, ceiling);
                face(door + n, end + n, floor + PuebloDoorHeight, ceiling);
                Vector3 along = new Vector3(u.x, 0f, -u.y);
                foreach (Vector2[] jamb in new[] { new[] { door, door + n }, new[] { end, end + n } })
                    obra.Quad(3, obra.P(jamb[0].x, jamb[0].y, floor - 0.3f), obra.P(jamb[1].x, jamb[1].y, floor - 0.3f), obra.P(jamb[1].x, jamb[1].y, floor + PuebloDoorHeight),
                        obra.P(jamb[0].x, jamb[0].y, floor + PuebloDoorHeight), jamb[0] == door ? along : -along, Color.white);
                float lintel = floor + PuebloDoorHeight;
                obra.Quad(8, obra.P(door.x, door.y, lintel), obra.P(end.x, end.y, lintel), obra.P(end.x + n.x, end.y + n.y, lintel), obra.P(door.x + n.x, door.y + n.y, lintel), Vector3.down, Color.white);
                obra.Quad(3, obra.P(door.x, door.y, floor + 0.05f), obra.P(end.x, end.y, floor + 0.05f), obra.P(end.x + n.x, end.y + n.y, floor + 0.05f), obra.P(door.x + n.x, door.y + n.y, floor + 0.05f), Vector3.up, Color.white);
                // Hoja abierta hacia dentro, arrimada a la jamba.
                Vector2 hinge = door + n * (1f + 0.47f / PuebloWall) + u * 0.03f;
                obra.Box(8, obra.P(hinge.x, hinge.y, 0f), new Vector3(n.x, 0f, -n.y).normalized, along, 0.92f, 0.05f, floor + 0.06f, lintel - 0.03f, Shade(wood, 2.2f));
            }
            int paving = church ? 3 : dice.NextDouble() < 0.5 ? 9 : 8;
            foreach (int[] t in Triangulate(inner))
            {
                Vector2 a = inner[t[0]], b = inner[t[1]], c = inner[t[2]];
                obra.Tri(paving, obra.P(a.x, a.y, floor + 0.05f), obra.P(b.x, b.y, floor + 0.05f), obra.P(c.x, c.y, floor + 0.05f), Vector3.up, Color.white);
                obra.Tri(church ? 4 : 8, obra.P(a.x, a.y, ceiling), obra.P(b.x, b.y, ceiling), obra.P(c.x, c.y, ceiling), Vector3.down, new Color(0.85f, 0.82f, 0.78f));
            }
        }

        /// <summary>Base cuadrada con reloj y cuerpo octogonal de 3,05 m de radio, con dos pisos de campanas, remate plano y corona de hierro.</summary>
        private void PuebloCampanario(Planta p, Vector2[] ring, float low, float eaves, Color tone)
        {
            float shoulder = eaves - 6.4f, top = eaves + 4.2f;
            Vector2 c = Vector2.zero;
            foreach (Vector2 v in ring) c += v / ring.Length;
            Color stone = new Color(1f, 0.93f, 0.82f), dark = new Color(0.08f, 0.08f, 0.08f), iron = new Color(0.1f, 0.1f, 0.1f), bronze = new Color(0.45f, 0.34f, 0.16f);
            int plaza = 0;
            for (int i = 0; i < ring.Length; i++)
            {
                Vector2 a = ring[i], b = ring[(i + 1) % ring.Length], e = (b - a).normalized;
                obra.Quad(1, obra.P(a.x, a.y, low - 1.5f), obra.P(b.x, b.y, low - 1.5f), obra.P(b.x, b.y, shoulder), obra.P(a.x, a.y, shoulder), new Vector3(b.y - a.y, 0f, b.x - a.x), tone);
                // La cara de la plaza mira al sureste.
                Vector2 f = (ring[(plaza + 1) % ring.Length] - ring[plaza]).normalized;
                if (e.y - e.x > f.y - f.x) plaza = i;
            }
            Esquinas(ring, low - 0.5f, shoulder, PuebloRojiza);
            foreach (int[] t in Triangulate(ring))
                obra.Tri(3, obra.P(ring[t[0]].x, ring[t[0]].y, shoulder), obra.P(ring[t[1]].x, ring[t[1]].y, shoulder), obra.P(ring[t[2]].x, ring[t[2]].y, shoulder), Vector3.up, Color.white);
            {
                Vector2 a = ring[plaza], b = ring[(plaza + 1) % ring.Length], m = (a + b) / 2f, e = (b - a).normalized;
                Vector3 u = new Vector3(e.x, 0f, -e.y), outward = new Vector3(e.y, 0f, e.x), at = obra.P(m.x, m.y, shoulder - 1.5f);
                Disco(3, at + outward * 0.04f, u, outward, 1f, 0f, Mathf.PI * 2f, 20, stone);
                Disco(0, at + outward * 0.07f, u, outward, 0.82f, 0f, Mathf.PI * 2f, 20, new Color(0.92f, 0.91f, 0.86f));
                for (int k = 0; k < 12; k++)
                {
                    float g = k * Mathf.PI / 6f;
                    Vector3 d = u * Mathf.Cos(g) + Vector3.up * Mathf.Sin(g), n = Vector3.Cross(d, outward) * 0.03f;
                    obra.Quad(0, at + outward * 0.09f + d * 0.62f - n, at + outward * 0.09f + d * 0.76f - n, at + outward * 0.09f + d * 0.76f + n, at + outward * 0.09f + d * 0.62f + n, outward, dark);
                }
                foreach (float[] hand in new[] { new[] { 2.2f, 0.42f }, new[] { 0.6f, 0.62f } })
                {
                    Vector3 d = u * Mathf.Cos(hand[0]) + Vector3.up * Mathf.Sin(hand[0]), n = Vector3.Cross(d, outward) * 0.035f, o = at + outward * 0.1f;
                    obra.Quad(0, o - n, o + d * hand[1] - n * 0.4f, o + d * hand[1] + n * 0.4f, o + n, outward, dark);
                }
            }
            Vector3 center = obra.P(c.x, c.y, 0f);
            const float r = 3.05f;
            float tier = (top - shoulder) / 2f, flat = r * Mathf.Cos(Mathf.PI / 8f);
            obra.Drum(1, center, 8, r, r, shoulder - 0.2f, top, Color.Lerp(tone, PuebloRojiza, 0.45f), true);
            obra.Drum(3, center, 8, r + 0.22f, r + 0.22f, shoulder, shoulder + 0.3f, stone, true);
            obra.Drum(3, center, 8, r + 0.12f, r + 0.12f, shoulder + tier, shoulder + tier + 0.2f, stone, true);
            obra.Drum(3, center, 8, r + 0.3f, r + 0.3f, top - 0.1f, top + 0.25f, stone, true);
            for (int k = 0; k < 8; k++)
            {
                float a = (k + 1f) * Mathf.PI / 4f, v = (k + 0.5f) * Mathf.PI / 4f;
                Vector3 outward = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)), u = new Vector3(-outward.z, 0f, outward.x), at = center + outward * flat;
                Vector3 corner = new Vector3(Mathf.Cos(v), 0f, Mathf.Sin(v)), across = new Vector3(-corner.z, 0f, corner.x);
                // Aristas de ladrillo, merlones y varillas de la corona.
                obra.Box(3, center + corner * (r - 0.1f), across, corner, 0.42f, 0.3f, shoulder, top, PuebloRojiza);
                obra.Box(3, center + corner * (r - 0.05f), across, corner, 0.5f, 0.4f, top + 0.25f, top + 0.85f, stone);
                Vector3 q = center + corner * (r - 0.1f) + Vector3.up * (top + 0.85f), z = center + corner * 1.1f + Vector3.up * (top + 1.9f), w = center + Vector3.up * (top + 2.7f);
                foreach (Vector3[] rod in new[] { new[] { q, z }, new[] { z, w } })
                    foreach (Vector3 side in new[] { across, Vector3.up })
                        foreach (float turn in new[] { -1f, 1f })
                            obra.Quad(0, rod[0] - side * 0.03f, rod[1] - side * 0.03f, rod[1] + side * 0.03f, rod[0] + side * 0.03f, Vector3.Cross(rod[1] - rod[0], side) * turn, iron);
                if (k % 2 != 0) continue;
                for (int floor = 0; floor < 2; floor++)
                {
                    float y = shoulder + tier * floor + 1.1f, spring = y + 1.9f;
                    Vano(3, at + outward * 0.03f, u, outward, 0.78f, y - 0.15f, spring, PuebloRojiza);
                    Vano(0, at + outward * 0.06f, u, outward, 0.56f, y, spring, dark);
                    obra.Drum(0, at + outward * 0.05f, 8, 0.38f, 0.2f, y + 0.75f, y + 1.5f, bronze, true);
                    obra.Box(8, at + outward * 0.05f, u, outward, 1.1f, 0.12f, y + 1.5f, y + 1.66f, Color.white);
                }
            }
            obra.Box(0, center, Vector3.right, Vector3.forward, 0.07f, 0.07f, top + 0.2f, top + 4.4f, iron);
            obra.Box(0, center, Vector3.right, Vector3.forward, 0.9f, 0.06f, top + 3.7f, top + 3.78f, iron);
        }

        // ---- tapias, muebles y árboles -----------------------------------------

        private void PuebloTapia(World world, Tapia t)
        {
            if (t.Kind == "cortado") return;
            if (t.Kind == "ruina")
            {
                PuebloRuina(world, t);
                return;
            }
            if (t.Kind == "cerca") PuebloCerca(world, t);
            Color tone = Shade(Color.white, 0.86f + 0.2f * Mathf.PerlinNoise((float)t.Points[0] * 0.7f, (float)t.Points[1] * 0.7f));
            for (int i = 0; i + 3 < t.Points.Length; i += 2)
            {
                Vector2 a = new Vector2((float)t.Points[i], (float)t.Points[i + 1]), b = new Vector2((float)t.Points[i + 2], (float)t.Points[i + 3]);
                float length = (b - a).magnitude;
                Vector2 u = (b - a) / length, n = new Vector2(-u.y, u.x) * (float)(Tapia.Thickness / 2.0);
                int pieces = Mathf.Max(1, Mathf.CeilToInt(length / 2f));
                for (int k = 0; k < pieces; k++)
                {
                    Vector2 q = Vector2.Lerp(a, b, k / (float)pieces), r = Vector2.Lerp(a, b, (k + 1f) / pieces);
                    float gq = Cota(world, q.x, q.y), gr = Cota(world, r.x, r.y), h = (float)t.Height;
                    foreach (float side in new[] { -1f, 1f })
                    {
                        Vector2 o = n * side;
                        obra.Quad(1, obra.P(q.x + o.x, q.y + o.y, gq - 0.7f), obra.P(r.x + o.x, r.y + o.y, gr - 0.7f), obra.P(r.x + o.x, r.y + o.y, gr + h), obra.P(q.x + o.x, q.y + o.y, gq + h), new Vector3(o.x, 0f, -o.y), tone);
                    }
                    obra.Quad(3, obra.P(q.x - n.x, q.y - n.y, gq + h), obra.P(r.x - n.x, r.y - n.y, gr + h), obra.P(r.x + n.x, r.y + n.y, gr + h), obra.P(q.x + n.x, q.y + n.y, gq + h), Vector3.up, tone);
                    foreach (float e in new[] { -1f, 1f })
                    {
                        if (e < 0f ? k > 0 : k + 1 < pieces) continue;
                        Vector2 c = e < 0f ? q : r;
                        float g = e < 0f ? gq : gr;
                        obra.Quad(1, obra.P(c.x - n.x, c.y - n.y, g - 0.7f), obra.P(c.x + n.x, c.y + n.y, g - 0.7f), obra.P(c.x + n.x, c.y + n.y, g + h), obra.P(c.x - n.x, c.y - n.y, g + h), new Vector3(u.x, 0f, -u.y) * e, tone);
                    }
                }
            }
        }

        /// <summary>Pilares de piedra sobre la tapia de un huerto, los de las puntas más altos, con tres alambres.</summary>
        private void PuebloCerca(World world, Tapia t)
        {
            Color wire = new Color(0.3f, 0.29f, 0.27f);
            for (int i = 0; i + 3 < t.Points.Length; i += 2)
            {
                Vector2 a = new Vector2((float)t.Points[i], (float)t.Points[i + 1]), b = new Vector2((float)t.Points[i + 2], (float)t.Points[i + 3]);
                float length = (b - a).magnitude;
                Vector2 e = (b - a) / length;
                Vector3 u = new Vector3(e.x, 0f, -e.y), v = new Vector3(-e.y, 0f, -e.x);
                int spans = Mathf.Max(1, Mathf.RoundToInt(length / 3.6f));
                Vector3 before = Vector3.zero;
                for (int k = 0; k <= spans; k++)
                {
                    Vector2 q = Vector2.Lerp(a, b, k / (float)spans);
                    bool end = i == 0 && k == 0 || i + 4 >= t.Points.Length && k == spans;
                    float g = Cota(world, q.x, q.y), w = end ? 0.7f : 0.5f, h = (float)t.Height + (end ? 1.05f : 0.85f);
                    obra.Box(1, obra.P(q.x, q.y, 0f), u, v, w, w, g - 0.7f, g + h, Color.white);
                    obra.Box(3, obra.P(q.x, q.y, 0f), u, v, w + 0.12f, w + 0.12f, g + h, g + h + 0.12f, Color.white);
                    if (end) obra.Drum(3, obra.P(q.x, q.y, 0f), 4, w * 0.6f, 0.05f, g + h + 0.12f, g + h + 0.45f, Color.white, false);
                    Vector3 here = obra.P(q.x, q.y, g + (float)t.Height);
                    for (int line = 1; k > 0 && line <= 3; line++)
                        foreach (float side in new[] { -1f, 1f })
                            obra.Quad(0, before + Vector3.up * (0.24f * line), here + Vector3.up * (0.24f * line), here + Vector3.up * (0.24f * line + 0.02f), before + Vector3.up * (0.24f * line + 0.02f), v * side, wire);
                    before = here;
                }
            }
        }

        /// <summary>Dos caballones con hortalizas distintas según el sitio.</summary>
        private void PuebloSurcos(World world, Mueble m, Vector3 u, Vector3 v)
        {
            System.Random dice = new System.Random((int)(m.X * 100.0) * 31 + (int)(m.Y * 100.0));
            int crop = dice.Next(3), rows = Mathf.Max(1, Mathf.RoundToInt((float)m.Depth / 0.75f));
            Color earth = new Color(0.34f, 0.25f, 0.17f), green = crop == 0 ? new Color(0.3f, 0.45f, 0.22f) : crop == 1 ? new Color(0.42f, 0.55f, 0.34f) : new Color(0.24f, 0.38f, 0.16f);
            for (int row = 0; row < rows; row++)
            {
                float off = ((row + 0.5f) / rows - 0.5f) * (float)m.Depth;
                int plants = Mathf.Max(1, Mathf.RoundToInt((float)m.Width / 0.5f));
                for (int k = 0; k < plants; k++)
                {
                    float along = ((k + 0.5f) / plants - 0.5f) * (float)m.Width;
                    Vector3 at = obra.P(m.X, m.Y, 0f) + u * along + v * off;
                    float g = Cota(world, at.x, world.Height - at.z);
                    obra.Box(0, at, u, v, (float)m.Width / plants + 0.01f, 0.42f, g - 0.3f, g + 0.12f, Shade(earth, Next(dice, 0.85f, 1.1f)));
                    float r = Next(dice, 0.13f, 0.21f), h = crop == 2 ? Next(dice, 0.7f, 1.1f) : Next(dice, 0.18f, 0.32f);
                    if (crop == 2) obra.Box(8, at, u, v, 0.03f, 0.03f, g, g + 1.35f, Color.white);
                    obra.Drum(0, at, 6, r, r * 0.35f, g + 0.12f, g + 0.12f + h, Shade(green, Next(dice, 0.8f, 1.15f)), true);
                }
            }
        }

        private void PuebloMueble(World world, Mueble m)
        {
            float g = Cota(world, m.X, m.Y) + 0.04f, w = (float)m.Width, d = (float)m.Depth, a = (float)m.Turn * Mathf.Deg2Rad;
            Vector3 u = new Vector3(Mathf.Cos(a), 0f, -Mathf.Sin(a)), v = new Vector3(-Mathf.Sin(a), 0f, -Mathf.Cos(a)), c = obra.P(m.X, m.Y, 0f);
            Color plain = Color.white, dark = new Color(0.7f, 0.62f, 0.55f);
            System.Action<int, float, float, float, float, float, float, Color> box = (s, x, y, bw, bd, from, to, color) => obra.Box(s, c + u * x + v * y, u, v, bw, bd, g + from, g + to, color);
            switch (m.Kind)
            {
                case "mesa":
                case "banco":
                    float top = m.Kind == "mesa" ? 0.78f : 0.46f;
                    box(8, 0f, 0f, w, d, top - 0.06f, top, plain);
                    foreach (float x in new[] { -1f, 1f })
                        foreach (float y in new[] { -1f, 1f }) box(8, x * (w / 2f - 0.08f), y * (d / 2f - 0.07f), 0.07f, 0.07f, 0f, top - 0.06f, dark);
                    break;
                case "surcos":
                    PuebloSurcos(world, m, u, v);
                    break;
                case "arco":
                    ArcoVolado(world, m, u, v, c);
                    break;
                case "portal":
                    PortalBlasonado(c, u, -v, w / 2f, Cota(world, m.X - v.x * 0.4f, m.Y + v.z * 0.4f));
                    break;
                case "maceta":
                    // Tiestos en fila al pie de la pared.
                    int pots = Mathf.Max(2, Mathf.RoundToInt(w / 0.45f));
                    for (int k = 0; k < pots; k++) Tiesto(c + u * (((k + 0.5f) / pots - 0.5f) * w) - v * 0.24f, u, -v, g - 0.06f, 0.26f + 0.08f * (k % 2));
                    break;
                case "farol":
                    // Brazo de hierro y farol colgado, a 3 m.
                    Color forged = new Color(0.08f, 0.08f, 0.09f);
                    box(0, 0f, -0.3f, 0.035f, 0.6f, 3.35f, 3.385f, forged);
                    box(0, 0f, -0.02f, 0.05f, 0.04f, 3f, 3.5f, forged);
                    obra.Drum(0, c - v * 0.55f, 6, 0.09f, 0.14f, g + 2.92f, g + 3.2f, new Color(0.88f, 0.8f, 0.58f), true);
                    obra.Drum(0, c - v * 0.55f, 6, 0.18f, 0.04f, g + 3.2f, g + 3.34f, forged, true);
                    obra.Drum(0, c - v * 0.55f, 6, 0.06f, 0.1f, g + 2.88f, g + 2.92f, forged, true);
                    break;
                case "verja":
                    // Hoja de hierro: chapa abajo y barrotes arriba.
                    Color grey = new Color(0.34f, 0.36f, 0.38f);
                    box(0, 0f, 0f, w, 0.04f, 0.08f, 1.05f, grey);
                    foreach (float y in new[] { 0.08f, 1.05f, 1.75f }) box(0, 0f, 0f, w, 0.07f, y, y + 0.06f, Shade(grey, 0.8f));
                    foreach (float x in new[] { -1f, 1f }) box(0, x * (w / 2f - 0.04f), 0f, 0.07f, 0.07f, 0f, 1.95f, Shade(grey, 0.8f));
                    for (int k = 1; k < 10; k++) box(0, (k / 10f - 0.5f) * w, 0f, 0.025f, 0.025f, 1.05f, 2f, Shade(grey, 0.8f));
                    break;
                case "cama":
                    box(8, 0f, 0f, w, d, 0.15f, 0.38f, dark);
                    box(0, 0f, 0f, w - 0.1f, d - 0.1f, 0.38f, 0.55f, new Color(0.62f, 0.52f, 0.42f));
                    box(0, -w / 2f + 0.28f, 0f, 0.38f, d - 0.3f, 0.55f, 0.66f, new Color(0.86f, 0.83f, 0.76f));
                    box(8, -w / 2f + 0.03f, 0f, 0.06f, d, 0f, 0.95f, dark);
                    break;
                case "arcon":
                    box(8, 0f, 0f, w, d, 0f, 0.6f, dark);
                    box(8, 0f, 0f, w + 0.06f, d + 0.06f, 0.6f, 0.68f, plain);
                    break;
                case "tonel":
                    obra.Drum(8, c, 10, w * 0.38f, w * 0.48f, g, g + 0.45f, plain, false);
                    obra.Drum(8, c, 10, w * 0.48f, w * 0.38f, g + 0.45f, g + 0.9f, plain, true);
                    foreach (float y in new[] { 0.18f, 0.68f }) obra.Drum(0, c, 10, w * 0.48f, w * 0.48f, g + y, g + y + 0.05f, new Color(0.16f, 0.15f, 0.15f), false);
                    break;
                case "hogar":
                    box(1, 0f, 0f, w, d, 0f, 0.35f, plain);
                    foreach (float x in new[] { -1f, 1f }) box(1, x * (w / 2f - 0.12f), 0f, 0.24f, d, 0.35f, 1.35f, plain);
                    box(4, 0f, 0f, w + 0.1f, d + 0.05f, 1.35f, 2.75f, dark * 1.3f);
                    box(0, 0f, 0f, w * 0.4f, d * 0.35f, 0.35f, 0.47f, new Color(0.16f, 0.12f, 0.1f));
                    break;
                case "altar":
                    box(3, 0f, 0f, w, d, 0f, 0.92f, plain);
                    box(0, 0f, 0f, w + 0.12f, d + 0.12f, 0.92f, 0.97f, new Color(0.92f, 0.9f, 0.84f));
                    box(8, 0f, 0f, 0.07f, 0.07f, 0.97f, 1.75f, dark);
                    box(8, 0f, 0f, 0.42f, 0.07f, 1.4f, 1.47f, dark);
                    break;
                case "fuente":
                    float r = w / 2f;
                    obra.Drum(3, c, 8, r, r, g - 0.6f, g + 0.6f, plain, false);
                    obra.Drum(3, c, 8, r - 0.18f, r - 0.18f, g - 0.6f, g + 0.6f, Shade(plain, 0.8f), false);
                    for (int k = 0; k < 8; k++)
                    {
                        float b0 = (k + 0.5f) * Mathf.PI / 4f, b1 = (k + 1.5f) * Mathf.PI / 4f;
                        Vector3 p0 = new Vector3(Mathf.Cos(b0), 0f, Mathf.Sin(b0)), p1 = new Vector3(Mathf.Cos(b1), 0f, Mathf.Sin(b1)), rim = Vector3.up * (g + 0.6f), wet = Vector3.up * (g + 0.5f);
                        obra.Quad(3, c + p0 * r + rim, c + p1 * r + rim, c + p1 * (r - 0.18f) + rim, c + p0 * (r - 0.18f) + rim, Vector3.up, plain);
                        obra.Tri(0, c + wet, c + p0 * (r - 0.1f) + wet, c + p1 * (r - 0.1f) + wet, Vector3.up, new Color(0.24f, 0.36f, 0.38f));
                    }
                    obra.Drum(3, c, 8, 0.28f, 0.22f, g, g + 1.6f, plain, false);
                    obra.Drum(3, c, 8, 0.36f, 0.12f, g + 1.6f, g + 1.95f, plain, true);
                    break;
                case "roca":
                    // Peña: tres anillos deformados.
                    System.Random chip = new System.Random((int)(m.X * 100.0) + (int)(m.Y * 7.0));
                    float peak = Mathf.Min(1.25f, (w + d) * 0.36f);
                    Vector3[,] knob = new Vector3[3, 7];
                    for (int j = 0; j < 3; j++)
                        for (int k = 0; k < 7; k++)
                        {
                            float turn = k * Mathf.PI * 2f / 7f, size = (j == 0 ? 0.56f : j == 1 ? 0.5f : 0.28f) * Next(chip, 0.84f, 1.12f);
                            knob[j, k] = c + u * (Mathf.Cos(turn) * w * size) + v * (Mathf.Sin(turn) * d * size) + Vector3.up * (g + (j == 0 ? -0.5f : j == 1 ? peak * Next(chip, 0.45f, 0.7f) : peak * Next(chip, 0.88f, 1f)));
                        }
                    Color stone = Shade(new Color(1.02f, 1.02f, 1.02f), Next(chip, 0.82f, 1.05f));
                    for (int k = 0; k < 7; k++)
                    {
                        int next = (k + 1) % 7;
                        for (int j = 0; j < 2; j++)
                            obra.Quad(3, knob[j, k], knob[j, next], knob[j + 1, next], knob[j + 1, k], (knob[j, k] + knob[j, next]) / 2f - c - Vector3.up * g + Vector3.up * 0.2f, stone);
                        obra.Tri(3, knob[2, k], knob[2, next], c + Vector3.up * (g + peak), Vector3.up, stone);
                    }
                    break;
                case "almiar":
                    Color straw = new Color(1f, 0.96f, 0.86f);
                    obra.Drum(16, c, 14, w * 0.44f, w * 0.52f, g - 0.4f, g + 1.3f, straw, false);
                    obra.Drum(16, c, 14, w * 0.52f, w * 0.34f, g + 1.3f, g + 2.2f, Shade(straw, 1.08f), false);
                    obra.Drum(16, c, 14, w * 0.34f, 0.08f, g + 2.2f, g + 3f, Shade(straw, 1.16f), false);
                    obra.Drum(8, c, 6, 0.06f, 0.05f, g + 2.9f, g + 3.6f, dark, true);
                    break;
                case "carro":
                    box(8, 0f, 0f, w * 0.72f, d * 0.75f, 0.62f, 0.7f, plain);
                    foreach (float y in new[] { -1f, 1f })
                    {
                        box(8, 0f, y * d * 0.36f, w * 0.72f, 0.05f, 0.7f, 1.05f, dark);
                        box(8, w * 0.36f, y * d * 0.24f, w * 0.3f, 0.07f, 0.55f, 0.62f, dark);
                        // Rueda de radios: aro de doce tramos y seis radios.
                        Vector3 hub = c + v * (y * d * 0.45f) + Vector3.up * (g + 0.58f);
                        for (int k = 0; k < 12; k++)
                        {
                            float b0 = k * Mathf.PI / 6f, b1 = (k + 1) * Mathf.PI / 6f;
                            Vector3 p0 = u * Mathf.Cos(b0) + Vector3.up * Mathf.Sin(b0), p1 = u * Mathf.Cos(b1) + Vector3.up * Mathf.Sin(b1), side = v * 0.035f;
                            foreach (float z in new[] { -1f, 1f })
                            {
                                obra.Quad(8, hub + p0 * 0.58f + side * z, hub + p1 * 0.58f + side * z, hub + p1 * 0.49f + side * z, hub + p0 * 0.49f + side * z, v * z, dark);
                                if (k % 2 == 0) obra.Quad(8, hub + side * z * 0.6f - p1 * 0.03f, hub + side * z * 0.6f + p1 * 0.03f, hub + p0 * 0.5f + p1 * 0.03f + side * z * 0.6f, hub + p0 * 0.5f - p1 * 0.03f + side * z * 0.6f, v * z, dark);
                            }
                            obra.Quad(8, hub + p0 * 0.58f - side, hub + p1 * 0.58f - side, hub + p1 * 0.58f + side, hub + p0 * 0.58f + side, p0 + p1, dark);
                        }
                    }
                    break;
                default:
                    // Leña apilada: hiladas de troncos.
                    int rows = 5, across = Mathf.Max(4, Mathf.FloorToInt(w / 0.2f));
                    for (int row = 0; row < rows; row++)
                        for (int k = 0; k < across - row % 2; k++)
                        {
                            float x = -w / 2f + (k + 0.5f + row % 2 * 0.5f) * w / across, tint = 0.75f + 0.4f * Mathf.PerlinNoise(k * 0.9f + (float)m.X, row * 0.9f + (float)m.Y);
                            box(8, x, 0f, 0.175f, d * (0.9f + 0.1f * tint), row * 0.18f, row * 0.18f + 0.17f, Shade(plain, tint));
                        }
                    break;
            }
        }

        private void PuebloArboles(World world)
        {
            int n = 0;
            foreach (double[] t in session.Scenario.Trees)
            {
                if (t[2] < 0.8) Copa(world, t, 77 + n++, 0.8f);
                else Arbol(world, t, 77 + n++);
            }
        }

        private void Arbol(World world, double[] t, int seed)
        {
            System.Random dice = new System.Random(seed);
            float r = Mathf.Clamp((float)t[2], 0.8f, 3.2f) * 1.15f, g = Cota(world, t[0], t[1]);
            float trunk = r * Next(dice, 0.55f, 0.95f), tall = r * Next(dice, 0.85f, 1.35f);
            Vector3 c = obra.P(t[0], t[1], 0f);
            obra.Drum(0, c, 5, 0.09f * r + 0.04f, 0.05f * r + 0.03f, g - 0.3f, g + trunk + tall * 0.5f, new Color(0.33f, 0.27f, 0.21f), false);
            Color green = Color.Lerp(new Color(0.26f, 0.36f, 0.17f), new Color(0.42f, 0.47f, 0.24f), (float)dice.NextDouble());
            const int around = 7, layers = 4;
            Vector3[,] v = new Vector3[layers + 1, around];
            for (int j = 0; j <= layers; j++)
                for (int i = 0; i < around; i++)
                {
                    float b = -Mathf.PI / 2f + Mathf.PI * j / layers, a = (i + j * 0.5f) * Mathf.PI * 2f / around;
                    float bump = j == 0 || j == layers ? 1f : Next(dice, 0.82f, 1.14f);
                    v[j, i] = c + new Vector3(Mathf.Cos(a) * Mathf.Cos(b) * r * bump, g + trunk + tall * (1f + Mathf.Sin(b) * bump), Mathf.Sin(a) * Mathf.Cos(b) * r * bump);
                }
            Vector3 heart = c + Vector3.up * (g + trunk + tall);
            Ramaje(heart, r * 1.12f, tall * 1.12f, 20, r * 0.62f, green, dice);
            for (int j = 0; j <= layers; j++)
                for (int i = 0; i < around; i++) v[j, i] = Vector3.Lerp(heart, v[j, i], 0.52f);
            green = Shade(green, 1.5f);
            for (int j = 0; j < layers; j++)
                for (int i = 0; i < around; i++)
                {
                    Vector3 p = v[j, i], q = v[j, (i + 1) % around], s = v[j + 1, (i + 1) % around], o = v[j + 1, i];
                    obra.Quad(0, p, q, s, o, (p + s) / 2f - heart, Shade(green, 0.72f + 0.12f * j + Next(dice, -0.05f, 0.05f)));
                }
        }

        // ---- polígonos ---------------------------------------------------------

        /// <summary>Contorno paralelo: hacia dentro si es positivo, hacia fuera si es negativo.</summary>
        private static Vector2[] Offset(Vector2[] ring, float distance)
        {
            int n = ring.Length;
            Vector2[] result = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                Vector2 a = (ring[i] - ring[(i + n - 1) % n]).normalized, b = (ring[(i + 1) % n] - ring[i]).normalized;
                Vector2 na = new Vector2(-a.y, a.x), nb = new Vector2(-b.y, b.x), sum = na + nb;
                // En esquinas muy agudas la bisectriz se dispararía: se recorta.
                float k = Mathf.Max(0.35f, sum.sqrMagnitude / 2f);
                result[i] = ring[i] + sum * (distance / k);
            }
            return result;
        }

        /// <summary>Triángulos de un polígono simple, por orejas.</summary>
        private static List<int[]> Triangulate(Vector2[] p)
        {
            List<int> left = new List<int>();
            for (int i = 0; i < p.Length; i++) left.Add(i);
            List<int[]> triangles = new List<int[]>();
            int guard = p.Length * p.Length;
            while (left.Count > 3 && guard-- > 0)
            {
                bool cut = false;
                for (int i = 0; i < left.Count && !cut; i++)
                {
                    int a = left[(i + left.Count - 1) % left.Count], b = left[i], c = left[(i + 1) % left.Count];
                    if (Turn(p[a], p[b], p[c]) <= 0f) continue;
                    bool clear = true;
                    foreach (int k in left)
                    {
                        if (k == a || k == b || k == c) continue;
                        if (Turn(p[a], p[b], p[k]) >= 0f && Turn(p[b], p[c], p[k]) >= 0f && Turn(p[c], p[a], p[k]) >= 0f) { clear = false; break; }
                    }
                    if (!clear) continue;
                    triangles.Add(new[] { a, b, c });
                    left.RemoveAt(i);
                    cut = true;
                }
                if (!cut) left.RemoveAt(0);
            }
            if (left.Count == 3) triangles.Add(left.ToArray());
            return triangles;
        }

        private static float Turn(Vector2 a, Vector2 b, Vector2 c) { return (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x); }

        // ---- plano -------------------------------------------------------------

        private static World planWorld;
        private static Texture2D planImage;

        /// <summary>Plano del pueblo como imagen (2 puntos por metro): dibujar mil muros girados en cada fotograma sería absurdo.</summary>
        public static Texture2D PuebloPlan(World world)
        {
            if (planWorld == world && planImage != null) return planImage;
            if (planImage != null) Destroy(planImage);
            planWorld = world;
            int w = (int)world.Width * 2, h = (int)world.Height * 2;
            Color[] pixels = new Color[w * h];
            Color street = new Color(0.8f, 0.74f, 0.6f), earth = new Color(0.55f, 0.51f, 0.36f);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    Color c = world.Paving != null && world.Paving[y / 2 * (w / 2) + x / 2] > 0 ? street : earth;
                    // Sombreado suave de la ladera, con luz del noroeste.
                    float light = 1f + 0.35f * Mathf.Clamp((float)(world.Ground(x / 2.0 + 1, y / 2.0 + 1) - world.Ground(x / 2.0 - 1, y / 2.0 - 1)), -0.8f, 0.8f);
                    pixels[(h - 1 - y) * w + x] = new Color(c.r * light, c.g * light, c.b * light, 1f);
                }
            foreach (Obstacle o in world.Obstacles)
                if (o.Points != null && !o.Open) PlanFill(pixels, w, h, o, o.Tall ? new Color(0.25f, 0.2f, 0.15f) : new Color(0.45f, 0.37f, 0.26f));
            planImage = new Texture2D(w, h);
            planImage.SetPixels(pixels);
            planImage.filterMode = FilterMode.Bilinear;
            planImage.wrapMode = TextureWrapMode.Clamp;
            planImage.Apply();
            return planImage;
        }

        private static void PlanFill(Color[] pixels, int w, int h, Obstacle o, Color tone)
        {
            for (int y = Mathf.Max(0, (int)(o.Y0 * 2)); y <= Mathf.Min(h - 1, (int)(o.Y1 * 2)); y++)
                for (int x = Mathf.Max(0, (int)(o.X0 * 2)); x <= Mathf.Min(w - 1, (int)(o.X1 * 2)); x++)
                    if (o.Near(x / 2.0 + 0.25, y / 2.0 + 0.25, 0.12)) pixels[(h - 1 - y) * w + x] = tone;
        }
    }
}
