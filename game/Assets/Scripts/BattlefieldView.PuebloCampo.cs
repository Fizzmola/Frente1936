using System.Collections.Generic;
using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>Campo de los pueblos reales: suelo mezclado por vértices y árboles, matas e hierba dibujados por instancias.</summary>
    public sealed partial class BattlefieldView
    {
        // ---- suelo -------------------------------------------------------------

        private Material campoMaterial;

        private Material CampoMaterial()
        {
            if (campoMaterial != null)
            {
                VisteCampo();
                return campoMaterial;
            }
            Shader shader = Resources.Load<Shader>("Grafica/Terreno");
            if (shader == null) return PuebloMaterial(10);
            // Después de casas y árboles: así no se calcula la luz del suelo que tapan. Antes de las manchas y del agua, que lo oscurecen.
            campoMaterial = new Material(shader) { name = "Pueblo campo", renderQueue = 2455 };
            campoMaterial.SetFloat("_Aren", arenTono);
            campoMaterial.SetFloat("_Detalle", Prefs.Quality >= 2 ? 1f : 0f);
            campoMaterial.mainTexture = Resources.Load<Texture2D>("Foto/pasto");
            foreach (string[] t in new[] { new[] { "_PastoN", "n_pasto" }, new[] { "_Tierra", "tierra" }, new[] { "_TierraN", "n_tierra" }, new[] { "_TierraM", "m_tierra" }, new[] { "_Roca", "roca" }, new[] { "_RocaN", "n_roca" }, new[] { "_Lejos", "lejos" } })
                campoMaterial.SetTexture(t[0], Resources.Load<Texture2D>("Foto/" + t[1]));
            campoMaterial.SetTexture("_Ruido", Resources.Load<Texture2D>("Acabados/ruido"));
            VisteCampo();
            // En Alta 2 y no 8: 41 frente a 30 FPS en el bosque de Sobrecastell. En Ultra, entero.
            FiltroCampo = Prefs.Quality >= 3 ? 8 : 2;
            return campoMaterial;
        }

        /// <summary>La tierra desnuda de los v2 es barro pisado; en los demás mapas, la de siempre.</summary>
        private void VisteCampo()
        {
            string tierra = moderno ? "barro_v2" : "tierra";
            campoMaterial.SetTexture("_Tierra", Resources.Load<Texture2D>("Foto/" + tierra));
            campoMaterial.SetTexture("_TierraN", Resources.Load<Texture2D>("Foto/n_" + tierra));
            campoMaterial.SetTexture("_TierraM", Resources.Load<Texture2D>("Foto/m_" + tierra));
        }

        /// <summary>Filtro oblicuo de las fotos del campo: con una docena de lecturas por punto, el doble de muestras se paga caro.</summary>
        internal static int FiltroCampo
        {
            set { foreach (string t in new[] { "pasto", "n_pasto", "tierra", "n_tierra", "m_tierra", "barro_v2", "n_barro_v2", "m_barro_v2", "roca", "n_roca", "lejos" }) { Texture2D foto = Resources.Load<Texture2D>("Foto/" + t); if (foto != null) foto.anisoLevel = value; } }
        }

        // Pasto, tierra, roca y claridad: 0 pasto, 1 roca, 2 cultivo, 3 matorral o bosque, 4 tierra rojiza.
        private static readonly Color[] CampoPesos = { new Color(1f, 0.12f, 0f, 0.6f), new Color(0.22f, 0.2f, 0.85f, 0.68f), new Color(0.34f, 0.8f, 0f, 0.62f), new Color(1f, 0.15f, 0.05f, 0.42f), new Color(0.12f, 1f, 0.05f, 0.64f) };

        /// <summary>Qué suelo hay en un punto, mezclado con las casillas de al lado para que no se vea la rejilla.</summary>
        private Color CampoPeso(float x, float y, float slope, float street)
        {
            Color tone;
            if (cubiertaCerca != null)
            {
                Rejilla g = Cubierta(x, y);
                float wx = (Mathf.PerlinNoise(x * 0.4f, y * 0.4f) - 0.5f) * 2f, wy = (Mathf.PerlinNoise(x * 0.4f + 50f, y * 0.4f) - 0.5f) * 2f;
                // Los límites entre suelos ondulan unos metros: en el monte no hay líneas rectas.
                float suelto = Mathf.Min(5f, g.Step * 1.2f) * 2f;
                wx += (Mathf.PerlinNoise(x * 0.07f + 9f, y * 0.07f) - 0.5f) * suelto;
                wy += (Mathf.PerlinNoise(x * 0.07f, y * 0.07f + 33f) - 0.5f) * suelto;
                float half = g.Step / 2f, u = (x + wx - g.X) / g.Step - 0.5f, v = (y + wy - g.Y) / g.Step - 0.5f;
                u -= Mathf.Floor(u);
                v -= Mathf.Floor(v);
                tone = new Color(0f, 0f, 0f, 0f);
                for (int k = 0; k < 4; k++)
                    tone += CampoPesos[g.Cell(x + wx + (k % 2 * 2 - 1) * half, y + wy + (k / 2 * 2 - 1) * half)] * ((k % 2 == 0 ? 1f - u : u) * (k / 2 == 0 ? 1f - v : v));
            }
            else tone = Color.Lerp(CampoPesos[2], CampoPesos[0], Mathf.Clamp01((Mathf.PerlinNoise(x * 0.045f + 11f, y * 0.045f + 5f) - 0.3f) * 3f));
            tone = Color.Lerp(tone, CampoPesos[0], Ejido(x, y));
            // Las laderas de marga del este de Sobrecastell están peladas y surcadas: ahí la roca asoma antes.
            float asoma = arenNorte > 0f && x > arenOeste + 270f && y < arenNorte - 230f ? 0.38f : 0.75f;
            tone = Color.Lerp(tone, CampoPesos[1], Mathf.Clamp01((slope - asoma) * 1.7f));
            tone = PesoCauce(tone, x, y);
            // Junto a calles y paredes la hierba está pisada.
            tone = Color.Lerp(tone, CampoPesos[4], street);
            tone.a = Mathf.Clamp01(tone.a);
            return tone;
        }

        /// <summary>Alrededor de Sobrecastell la foto aérea solo da «claro»: allí son prados y ejidos, no peña. A manchas.</summary>
        private float Ejido(float x, float y)
        {
            if (arenNorte <= 0f) return 0f;
            float d = Mathf.Sqrt((x - arenOeste - 206f) * (x - arenOeste - 206f) + (y - arenNorte + 730f) * (y - arenNorte + 730f));
            if (d > 230f) return 0f;
            return Mathf.Clamp01((230f - d) / 90f) * Mathf.Clamp01(0.35f + Mathf.PerlinNoise(x * 0.035f + 4f, y * 0.035f + 8f) * 1.25f);
        }

        /// <summary>La cubierta fina donde la hay y, si no, la de los alrededores.</summary>
        private Rejilla Cubierta(float x, float y)
        {
            float u = x - cubiertaCerca.X, v = y - cubiertaCerca.Y;
            return u >= 0f && v >= 0f && u <= cubiertaCerca.W * 2 && v <= cubiertaCerca.H * 2 ? cubiertaCerca : cubiertaLejos;
        }

        private sealed class Lienzo
        {
            public readonly List<Vector3> V = new List<Vector3>();
            public readonly List<Vector3> N = new List<Vector3>();
            public readonly List<Color> C = new List<Color>();
            public readonly List<Vector2> Uv = new List<Vector2>();
            public readonly List<int> T = new List<int>();

            public Mesh Malla(string name)
            {
                return Empaqueta(name, V, N, null, C, 1f, Uv, null, T);
            }
        }

        /// <summary>Faldón hacia abajo por el borde de una malla sencilla: tapa la rendija con la vecina.</summary>
        private static void Faldon(Lienzo p, int[] borde, float hondo)
        {
            for (int k = 0; k + 1 < borde.Length; k++)
            {
                int a = borde[k], b = borde[k + 1], n = p.V.Count;
                foreach (int i in new[] { a, b })
                {
                    p.V.Add(p.V[i] + Vector3.down * hondo);
                    p.N.Add(p.N[i]);
                    p.C.Add(p.C[i]);
                }
                // Por las dos caras: no hay que saber de qué lado queda el campo.
                foreach (int i in new[] { a, b, n + 1, a, n + 1, n, a, n + 1, b, a, n, n + 1 }) p.T.Add(i);
            }
        }

        private void PonCampo(Lienzo p, Lienzo lejos = null, float desde = 0f)
        {
            if (p.T.Count == 0) return;
            GameObject holder = new GameObject("Pueblo: campo");
            holder.transform.SetParent(root.transform, false);
            holder.AddComponent<MeshFilter>().sharedMesh = p.Malla("Campo");
            MeshRenderer drawn = holder.AddComponent<MeshRenderer>();
            drawn.sharedMaterial = CampoMaterial();
            drawn.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Apunta(drawn, lejos != null && lejos.T.Count > 0 ? lejos.Malla("Campo de lejos") : null, desde);
        }

        /// <summary>Suelo jugable: cada metro donde hay calles o casas y cada 2 m en el campo, que es la rejilla del núcleo.</summary>
        private void CampoCerca(World world)
        {
            int w = (int)world.Width, h = (int)world.Height;
            float[] levels = new float[(w + 1) * (h + 1)], street = new float[levels.Length];
            for (int y = 0; y <= h; y++)
                for (int x = 0; x <= w; x++)
                {
                    levels[y * (w + 1) + x] = (float)world.Ground(x, y);
                    if (world.Paving != null && world.Paving[Mathf.Min(h - 1, y) * w + Mathf.Min(w - 1, x)] > 0) street[y * (w + 1) + x] = 1f;
                }
            const int block = 32;
            bool[] busy = new bool[(w / block + 1) * (h / block + 1)];
            for (int y = 0; y <= h; y++)
                for (int x = 0; x <= w; x++) if (street[y * (w + 1) + x] > 0f) busy[y / block * (w / block + 1) + x / block] = true;
            foreach (Planta p in world.Plantas)
                for (int y = Mathf.Max(0, (int)p.Y0 - 2); y <= Mathf.Min(h, (int)p.Y1 + 3); y++)
                    for (int x = Mathf.Max(0, (int)p.X0 - 2); x <= Mathf.Min(w, (int)p.X1 + 3); x++)
                    {
                        busy[y / block * (w / block + 1) + x / block] = true;
                        if (p.Contains(x, y)) street[y * (w + 1) + x] = 0.8f;
                    }
            // Borde pisado de unos 3 m: dos medias móviles.
            for (int pass = 0; pass < 2; pass++)
            {
                float[] soft = new float[street.Length];
                for (int y = 0; y <= h; y++)
                    for (int x = 0; x <= w; x++)
                    {
                        float sum = 0f;
                        for (int k = -2; k <= 2; k++) sum += pass == 0 ? street[y * (w + 1) + Mathf.Clamp(x + k, 0, w)] : street[Mathf.Clamp(y + k, 0, h) * (w + 1) + x];
                        soft[y * (w + 1) + x] = sum / 5f;
                    }
                street = soft;
            }
            // Campo abierto sin calles ni casas: un trozo de 64 m en vez de cuatro de 32. En los mapas grandes es casi todo.
            System.Func<int, int, bool> abierto = (x, y) =>
            {
                x -= x % (block * 2);
                y -= y % (block * 2);
                for (int k = 0; k < 4; k++)
                {
                    int cx = x / block + k % 2, cy = y / block + k / 2;
                    if (cx * block >= w || cy * block >= h || busy[cy * (w / block + 1) + cx]) return false;
                }
                return true;
            };
            for (int by = 0; by < h; by += block)
                for (int bx = 0; bx < w; bx += block)
                {
                    bool ancho = abierto(bx, by);
                    if (ancho && (bx % (block * 2) != 0 || by % (block * 2) != 0)) continue;
                    int step = busy[by / block * (w / block + 1) + bx / block] ? 1 : 2, lado = ancho ? block * 2 : block;
                    int nx = Mathf.CeilToInt(Mathf.Min(lado, w - bx) / (float)step), ny = Mathf.CeilToInt(Mathf.Min(lado, h - by) / (float)step);
                    Lienzo p = new Lienzo();
                    for (int j = 0; j <= ny; j++)
                        for (int i = 0; i <= nx; i++)
                        {
                            int x = Mathf.Min(w, bx + i * step), y = Mathf.Min(h, by + j * step), at = y * (w + 1) + x;
                            // Pendiente a 2 m: la misma en los dos lados de un borde de trozo, sin costuras de luz.
                            float sx = (levels[y * (w + 1) + Mathf.Min(w, x + 2)] - levels[y * (w + 1) + Mathf.Max(0, x - 2)]) / 4f;
                            float sy = (levels[Mathf.Min(h, y + 2) * (w + 1) + x] - levels[Mathf.Max(0, y - 2) * (w + 1) + x]) / 4f;
                            p.V.Add(obra.P(x, y, levels[at]));
                            p.N.Add(new Vector3(-sx, 1f, sy).normalized);
                            p.C.Add(CampoPeso(x, y, Mathf.Sqrt(sx * sx + sy * sy), Mathf.Clamp01(street[at] * 1.5f)));
                        }
                    for (int j = 0; j < ny; j++)
                        for (int i = 0; i < nx; i++)
                        {
                            int a = j * (nx + 1) + i, c = a + nx + 1;
                            foreach (int k in new[] { a, a + 1, c + 1, a, c + 1, c }) p.T.Add(k);
                        }
                    float error;
                    Lienzo lejos = CampoSencillo(p, nx, ny, step == 1 || ancho ? 4 : 2, street, w, h, out error);
                    PonCampo(p, lejos, Mathf.Max(70f, error * 900f));
                }
            if (world.Paving != null)
            {
                PuebloFirme(world, levels);
                PuebloLosas(world, levels);
            }
        }

        /// <summary>El mismo trozo de campo cada 4 m, y lo que se aparta del bueno en altura.</summary>
        private static Lienzo CampoSencillo(Lienzo p, int nx, int ny, int salto, float[] street, int w, int h, out float error)
        {
            error = 0f;
            if (nx < salto * 2 || ny < salto * 2) return null;
            List<int> xs = new List<int>(), ys = new List<int>();
            for (int i = 0; i < nx; i += salto) xs.Add(i);
            xs.Add(nx);
            for (int j = 0; j < ny; j += salto) ys.Add(j);
            ys.Add(ny);
            Lienzo r = new Lienzo();
            foreach (int j in ys)
                foreach (int i in xs)
                {
                    int at = j * (nx + 1) + i;
                    Vector3 v = p.V[at];
                    // Bajo las calles, algo más hondo: el empedrado va solo unos centímetros por encima.
                    int cell = Mathf.Clamp(Mathf.RoundToInt(h - v.z), 0, h) * (w + 1) + Mathf.Clamp(Mathf.RoundToInt(v.x), 0, w);
                    if (street[cell] > 0.5f) v.y -= 0.12f;
                    r.V.Add(v);
                    r.N.Add(p.N[at]);
                    r.C.Add(p.C[at]);
                }
            for (int b = 0; b + 1 < ys.Count; b++)
                for (int a = 0; a + 1 < xs.Count; a++)
                {
                    int q = b * xs.Count + a, s = q + xs.Count;
                    foreach (int k in new[] { q, q + 1, s + 1, q, s + 1, s }) r.T.Add(k);
                    float y00 = p.V[ys[b] * (nx + 1) + xs[a]].y, y10 = p.V[ys[b] * (nx + 1) + xs[a + 1]].y, y01 = p.V[ys[b + 1] * (nx + 1) + xs[a]].y, y11 = p.V[ys[b + 1] * (nx + 1) + xs[a + 1]].y;
                    for (int j = ys[b]; j <= ys[b + 1]; j++)
                        for (int i = xs[a]; i <= xs[a + 1]; i++)
                        {
                            float u = (i - xs[a]) / (float)(xs[a + 1] - xs[a]), v = (j - ys[b]) / (float)(ys[b + 1] - ys[b]);
                            float y = u > v ? y00 + (y10 - y00) * u + (y11 - y10) * v : y00 + (y11 - y01) * u + (y01 - y00) * v;
                            error = Mathf.Max(error, Mathf.Abs(y - p.V[j * (nx + 1) + i].y));
                        }
                }
            int c = xs.Count, f = ys.Count;
            int[] norte = new int[c], sur = new int[c], oeste = new int[f], este = new int[f];
            for (int i = 0; i < c; i++) { norte[i] = i; sur[i] = (f - 1) * c + i; }
            for (int j = 0; j < f; j++) { oeste[j] = j * c; este[j] = j * c + c - 1; }
            foreach (int[] borde in new[] { norte, sur, oeste, este }) Faldon(r, borde, Mathf.Min(1.5f, error + 0.3f));
            return r;
        }

        /// <summary>El valle de alrededor, medido cada 40 m (Resources/Aren/valle) y empalmado con el borde del mapa. No se juega.</summary>
        private void CampoLejos(World world)
        {
            float w = (float)world.Width, h = (float)world.Height;
            float[] near = { 0f, 4f, 9f, 16f, 26f, 38f };
            float[] outward = new float[valle != null ? 71 : 40];
            for (int i = 0; i < outward.Length; i++) outward[i] = i < near.Length ? near[i] : 38f + (i - near.Length + 1) * 20f;
            List<float> xs = Lines(w, outward), ys = Lines(h, outward);
            // Hacia poniente el valle sigue hasta Berganuy, a tres kilómetros: con una línea cada 60 m basta.
            if (valle != null)
                for (float x = xs[0] - 60f; x > valle.X + 10f; x -= 60f) xs.Insert(0, x);
            lejosX = xs;
            lejosY = ys;
            const int block = 60;
            // De lejos, junto al mapa basta una línea de cada ocho: fuera ya van cada 20 m.
            int fuera = outward.Length - 1;
            int poniente = valle != null ? Mathf.Max(0, xs.FindIndex(x => x >= -outward[fuera] - 1f)) : 0;
            System.Func<int, int, int, bool> guarda = (i, total, antes) => i <= antes || i >= total - 1 - fuera || (i - fuera) % 8 == 0 || i % block == 0;
            for (int by = 0; by + 1 < ys.Count; by += block)
                for (int bx = 0; bx + 1 < xs.Count; bx += block)
                {
                    int nx = Mathf.Min(block, xs.Count - 1 - bx), ny = Mathf.Min(block, ys.Count - 1 - by);
                    int[] index = new int[(nx + 1) * (ny + 1)];
                    Lienzo p = new Lienzo();
                    for (int j = 0; j < ny; j++)
                        for (int i = 0; i < nx; i++)
                        {
                            float mx = (xs[bx + i] + xs[bx + i + 1]) / 2f, my = (ys[by + j] + ys[by + j + 1]) / 2f;
                            if (mx > 0f && mx < w && my > 0f && my < h) continue;
                            int[] q = new int[4];
                            for (int k = 0; k < 4; k++)
                            {
                                int ci = i + (k == 1 || k == 2 ? 1 : 0), cj = j + k / 2, at = cj * (nx + 1) + ci;
                                if (index[at] == 0)
                                {
                                    float x = xs[bx + ci], y = ys[by + cj];
                                    float sx = (Cota(world, x + 6f, y) - Cota(world, x - 6f, y)) / 12f, sy = (Cota(world, x, y + 6f) - Cota(world, x, y - 6f)) / 12f;
                                    p.V.Add(obra.P(x, y, Cota(world, x, y)));
                                    p.N.Add(new Vector3(-sx, 1f, sy).normalized);
                                    p.C.Add(CampoPeso(x, y, Mathf.Sqrt(sx * sx + sy * sy), 0f));
                                    index[at] = p.V.Count;
                                }
                                q[k] = index[at] - 1;
                            }
                            foreach (int k in new[] { 0, 1, 2, 0, 2, 3 }) p.T.Add(q[k]);
                        }
                    Lienzo lejos = new Lienzo();
                    List<int> ci2 = new List<int>(), cj2 = new List<int>();
                    for (int i = 0; i <= nx; i++) if (i == nx || guarda(bx + i, xs.Count, fuera + poniente)) ci2.Add(i);
                    for (int j = 0; j <= ny; j++) if (j == ny || guarda(by + j, ys.Count, fuera)) cj2.Add(j);
                    Dictionary<int, int> pasado = new Dictionary<int, int>();
                    System.Func<int, int> trae = at =>
                    {
                        int id;
                        if (pasado.TryGetValue(at, out id)) return id;
                        int de = index[at] - 1;
                        pasado[at] = id = lejos.V.Count;
                        lejos.V.Add(p.V[de]);
                        lejos.N.Add(p.N[de]);
                        lejos.C.Add(p.C[de]);
                        return id;
                    };
                    for (int j = 0; j + 1 < cj2.Count; j++)
                        for (int i = 0; i + 1 < ci2.Count; i++)
                        {
                            float mx = (xs[bx + ci2[i]] + xs[bx + ci2[i] + 1]) / 2f, my = (ys[by + cj2[j]] + ys[by + cj2[j] + 1]) / 2f;
                            if (mx > 0f && mx < w && my > 0f && my < h) continue;
                            int a = trae(cj2[j] * (nx + 1) + ci2[i]), b = trae(cj2[j] * (nx + 1) + ci2[i + 1]), c = trae(cj2[j + 1] * (nx + 1) + ci2[i + 1]), d = trae(cj2[j + 1] * (nx + 1) + ci2[i]);
                            foreach (int k in new[] { a, b, c, a, c, d }) lejos.T.Add(k);
                            // Solo hay rendijas donde se junta con el mapa o con otro trozo.
                            if (i == 0 || i + 2 == ci2.Count || Mathf.Abs(xs[bx + ci2[i]]) < 5f || Mathf.Abs(xs[bx + ci2[i + 1]] - w) < 5f) { Faldon(lejos, new[] { a, d }, 1.5f); Faldon(lejos, new[] { b, c }, 1.5f); }
                            if (j == 0 || j + 2 == cj2.Count || Mathf.Abs(ys[by + cj2[j]]) < 5f || Mathf.Abs(ys[by + cj2[j + 1]] - h) < 5f) { Faldon(lejos, new[] { a, b }, 1.5f); Faldon(lejos, new[] { d, c }, 1.5f); }
                        }
                    PonCampo(p, lejos, 160f);
                }
        }

        private List<float> lejosX, lejosY;

        /// <summary>
        /// Altura del suelo que de verdad se dibuja. Fuera del mapa la malla va cada 20 m: con la cota exacta del valle, los
        /// árboles quedaban hasta varios metros por encima o por debajo.
        /// </summary>
        private float CotaDibujada(World world, float x, float y)
        {
            if (lejosX == null || x >= 0f && y >= 0f && x <= world.Width && y <= world.Height) return Cota(world, x, y);
            int i = lejosX.BinarySearch(x), j = lejosY.BinarySearch(y);
            i = Mathf.Clamp(i < 0 ? ~i - 1 : i, 0, lejosX.Count - 2);
            j = Mathf.Clamp(j < 0 ? ~j - 1 : j, 0, lejosY.Count - 2);
            float x0 = lejosX[i], x1 = lejosX[i + 1], y0 = lejosY[j], y1 = lejosY[j + 1], u = Mathf.Clamp01((x - x0) / (x1 - x0)), v = Mathf.Clamp01((y - y0) / (y1 - y0));
            float a = Cota(world, x0, y0), c = Cota(world, x1, y1);
            if (u > v)
            {
                float b = Cota(world, x1, y0);
                return a + (b - a) * u + (c - b) * v;
            }
            float d = Cota(world, x0, y1);
            return a + (d - a) * v + (c - d) * u;
        }

        // ---- árboles y matas ---------------------------------------------------

        private const float BosqueCelda = 40f;
        private const int Especies = 4, Variantes = 5, Niveles = 3;

        private sealed class Parcela
        {
            public Bounds Caja;
            public readonly List<int> Tipo = new List<int>();
            public readonly List<Matrix4x4> Sitio = new List<Matrix4x4>();
            public readonly List<Vector3> Pie = new List<Vector3>();
        }

        /// <summary>16 celdas juntas. Las que están lejos enteras se copian de una vez, sin mirar árbol por árbol.</summary>
        private sealed class Bloque
        {
            public Bounds Caja;
            public readonly List<Parcela> Celdas = new List<Parcela>();
            public readonly Matrix4x4[][] Sitio = new Matrix4x4[Especies * Variantes][];
            public readonly Vector3[][] Pie = new Vector3[Especies * Variantes][];
        }

        /// <summary>Hierba ya sembrada de un cuadro de 8 m.</summary>
        private sealed class Cuadro
        {
            public Bounds Caja;
            public readonly Matrix4x4[][] Matas = new Matrix4x4[4][];
            public Matrix4x4[][] Piedras;
        }

        private sealed class Tanda
        {
            public readonly Matrix4x4[] M = new Matrix4x4[1000];
            public int N;
        }

        private Dictionary<long, Parcela> bosque;
        private static Mesh[,] hojasMallas, troncoMallas;
        private static Mesh[] hierbaMallas;
        private Tanda[] tandas, tandasHierba;
        private List<Bloque> bloques;
        private readonly List<Planta> casasCerca = new List<Planta>();
        private readonly List<Mueble> surcosCerca = new List<Mueble>();
        private Material hojasInstancia, troncoInstancia, hierbaInstancia;
        private readonly Plane[] mirada = new Plane[6];
        private World praderaMundo;
        private Dictionary<long, Cuadro> pradera;
        private readonly List<long> praderaOrden = new List<long>();

        private Material Planta3D(string picture, float wind, float reach)
        {
            Material m = new Material(Resources.Load<Shader>("Grafica/Planta") ?? Resources.Load<Shader>("Grafica/Follaje")) { name = "Pueblo " + picture };
            if (picture == "hojas") VisteHojas(m);
            else m.mainTexture = Resources.Load<Texture2D>("Foto/" + picture);
            // Leer cada hoja ocho veces de lado no se nota y era lo que más costaba de todo el monte: 26 frente a 41 FPS en el bosque.
            if (m.mainTexture != null) m.mainTexture.anisoLevel = 1;
            m.SetTexture("_Ruido", Resources.Load<Texture2D>("Acabados/ruido"));
            m.SetFloat("_Viento", wind);
            m.SetFloat("_Alcance", reach);
            m.SetFloat("_Aren", arenTono);
            m.enableInstancing = true;
            return m;
        }

        /// <summary>En los v2, las ramas fotografiadas, que con tarjetas pequeñas dan la hoja a su tamaño; en los demás mapas, las dibujadas de siempre.</summary>
        private void VisteHojas(Material m)
        {
            m.mainTexture = Resources.Load<Texture2D>(moderno ? "Foto/hojas" : "Foto/hojas_aren");
            if (m.mainTexture != null) m.mainTexture.anisoLevel = 1;
        }

        private void PreparaPlantas(World world)
        {
            bosque = new Dictionary<long, Parcela>();
            bloques = null;
            pradera = new Dictionary<long, Cuadro>();
            praderaOrden.Clear();
            praderaMundo = world;
            if (hojasInstancia == null)
            {
                hojasInstancia = Planta3D("hojas", 0.07f, 0f);
                hojasInstancia.SetVector("_Granate", Ciruelos());
                hierbaInstancia = Planta3D("hierba", 0.06f, PraderaRadio);
                troncoInstancia = new Material(PuebloMaterial(18)) { enableInstancing = true };
            }
            VisteHojas(hojasInstancia);
            if (puebloMaterials != null && puebloMaterials[14] != null) VisteHojas(puebloMaterials[14]);
            if (hojasMallas == null || ramaMenuda != moderno) CreaMallasDePlantas(moderno);
            CreaMatas(moderno);
            if (moderno && piedraMallas == null) CreaPiedras();
            if (moderno && piedraInstancia == null) piedraInstancia = new Material(PuebloMaterial(17)) { name = "Pueblo piedra suelta", enableInstancing = true };
            RetrataArboles();
        }

        /// <summary>Copas de los v2: tres veces más ramitas y de la mitad de tamaño. Con las grandes se veían los recortes.</summary>
        private static bool ramaMenuda;

        private static void CreaMallasDePlantas(bool menuda)
        {
            ramaMenuda = menuda;
            hojasMallas = new Mesh[Especies * Variantes, Niveles];
            troncoMallas = new Mesh[Especies * Variantes, Niveles];
            for (int k = 0; k < Especies * Variantes; k++)
                for (int level = 0; level < Niveles; level++) MallaArbol(k / Variantes, k % Variantes, new System.Random(71 + k * 13), level, out hojasMallas[k, level], out troncoMallas[k, level]);
        }

        private static bool matasAnchas;
        private static Mesh[] piedraMallas;
        private Material piedraInstancia;
        private readonly Tanda[] tandasPiedra = { new Tanda(), new Tanda(), new Tanda() };

        /// <summary>Matas de hierba. En los v2 cada una es un corro ancho: juntas tapan el suelo como un prado, no como macetas.</summary>
        private static void CreaMatas(bool anchas)
        {
            if (hierbaMallas != null && matasAnchas == anchas) return;
            matasAnchas = anchas;
            hierbaMallas = new Mesh[4];
            for (int k = 0; k < 4; k++) hierbaMallas[k] = anchas ? MallaCorro(k) : MallaMata(k);
        }

        /// <summary>Corro de hierba de unos dos metros de lado a escala 1: siete recortes sueltos, más bajos y vencidos hacia fuera: desde arriba no se ven de canto.</summary>
        private static Mesh MallaCorro(int kind)
        {
            System.Random dice = new System.Random(501 + kind);
            Lienzo p = new Lienzo();
            float[] punta = { 0.6f, 0.66f, 0.92f, 0.76f };
            const int cards = 7;
            for (int k = 0; k < cards; k++)
            {
                float away = Mathf.Sqrt((k + 0.3f) / cards), a = k * 2.39996f + kind, turn = Next(dice, 0f, Mathf.PI), tall = Mathf.Lerp(0.8f, 0.5f, away) * Next(dice, 0.85f, 1.2f), wide = Next(dice, 0.55f, 0.85f);
                Vector3 at = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (away * 0.72f), u = new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn)), lean = at * 0.22f + new Vector3(-u.z, 0f, u.x) * (Next(dice, 0.08f, 0.2f) * (k % 2 == 0 ? 1f : -1f));
                // La espiga alta, una o dos por corro; el resto, hierba corta.
                int column = k % 5 == 0 ? 2 : new[] { 1, 3, 1, 0 }[(k + kind) % 4], n = p.V.Count;
                float luz = Next(dice, 0.84f, 1.08f);
                for (int c = 0; c < 4; c++)
                {
                    float x = c == 0 || c == 3 ? -0.5f : 0.5f, up = c < 2 ? 0f : punta[column];
                    p.V.Add(at + u * (x * wide) + Vector3.up * (up * tall - 0.03f) + lean * up);
                    p.N.Add((Vector3.up + at * 0.5f).normalized);
                    float shade = (up > 0f ? 1f : 0.5f) * luz;
                    p.C.Add(new Color(shade, shade, shade, up));
                    p.Uv.Add(new Vector2((column + 0.01f + (x + 0.5f) * 0.98f) * 0.25f, (kind < 2 ? 0.5f : 0f) + 0.008f + up * 0.3f));
                }
                foreach (int c in new[] { 0, 1, 2, 0, 2, 3 }) p.T.Add(n + c);
            }
            return p.Malla("Corro");
        }

        /// <summary>Tres piedras sueltas de campo: bola de 6 gajos aplastada y mellada, con caras a medio redondear.</summary>
        private static void CreaPiedras()
        {
            piedraMallas = new Mesh[3];
            for (int s = 0; s < 3; s++)
            {
                System.Random dice = new System.Random(88 + s);
                const int gajos = 9, aros = 5;
                List<Vector3> v = new List<Vector3>();
                List<Vector2> uv = new List<Vector2>();
                List<Color> tinte = new List<Color>();
                List<int> t = new List<int>();
                Vector3[] cortes = new Vector3[7];
                for (int k = 0; k < cortes.Length; k++) cortes[k] = new Vector3(Next(dice, -1f, 1f), Next(dice, -0.2f, 1f), Next(dice, -1f, 1f)).normalized;
                for (int j = 0; j <= aros; j++)
                    for (int i = 0; i <= gajos; i++)
                    {
                        float a = i % gajos * Mathf.PI * 2f / gajos, b = Mathf.PI * j / aros;
                        Vector3 p = new Vector3(Mathf.Cos(a) * Mathf.Sin(b), Mathf.Cos(b), Mathf.Sin(a) * Mathf.Sin(b));
                        // Cada corte aplana un lado: canto partido, no huevo.
                        foreach (Vector3 c in cortes) { float d = Vector3.Dot(p, c); if (d > 0.72f) p -= c * (d - 0.72f); }
                        p = Vector3.Scale(p, new Vector3(0.62f, 0.36f, 0.46f));
                        v.Add(p + Vector3.up * 0.13f);
                        uv.Add(new Vector2(i / (float)gajos * 0.8f + s * 0.31f, j / (float)aros * 0.4f));
                        tinte.Add(new Color(1f, 1f, 1f, 1f));
                    }
                for (int j = 0; j < aros; j++)
                    for (int i = 0; i < gajos; i++)
                    {
                        int a = j * (gajos + 1) + i, b = a + gajos + 1;
                        foreach (int c in new[] { a, a + 1, b, a + 1, b + 1, b }) t.Add(c);
                    }
                Mesh m = new Mesh { name = "Piedra suelta" };
                m.SetVertices(v);
                m.SetUVs(0, uv);
                m.SetUVs(1, v.ConvertAll(p => new Vector2(9f, 9f)));
                m.SetColors(tinte);
                m.SetTriangles(t, 0);
                m.RecalculateNormals();
                m.RecalculateTangents();
                piedraMallas[s] = m;
            }
        }

        /// <summary>Árbol de copa de radio 1. La copa son varias masas de hoja y a cada una le llega su rama, que nace dentro del tronco.
        /// 0 encina, 1 chopo, 2 almendro. Los tres niveles salen de los mismos números: al alejarse no cambia de forma.</summary>
        private static void MallaArbol(int kind, int form, System.Random dice, int level, out Mesh leaves, out Mesh wood)
        {
            if (kind == 3)
            {
                MallaMatorral(kind, dice, level, out leaves, out wood);
                return;
            }
            // De cada especie, cinco portes: normal, ancho, alto, vencido a un lado y ralo.
            float wide = new[] { 1f, 1.16f, 0.8f, 0.96f, 0.92f }[form], tall = new[] { 1f, 0.84f, 1.22f, 0.96f, 1.08f }[form], lean = form == 3 ? 0.3f : 0.07f;
            float trunk = (kind == 0 ? 0.66f : kind == 1 ? 0.8f : 0.5f) * tall, summit = (kind == 0 ? 2.05f : kind == 1 ? 4.7f : 1.75f) * tall, thick = kind == 1 ? 0.085f : kind == 0 ? 0.1f : 0.09f;
            float turn = Next(dice, 0f, 6.28f), tilt = Next(dice, 0f, 6.28f), wave = Next(dice, 0f, 6.28f);
            Vector3 toLean = new Vector3(Mathf.Cos(tilt), 0f, Mathf.Sin(tilt));
            System.Func<float, Vector3> spine = y => toLean * (lean * Mathf.Max(0f, y) * (0.45f + 0.25f * Mathf.Max(0f, y) / summit * 2f)) + new Vector3(Mathf.Sin(y * 2.3f + wave), 0f, Mathf.Cos(y * 1.9f + wave)) * (0.045f * Mathf.Clamp01(y * 2f)) + Vector3.up * y;
            int count = kind == 0 ? 10 : kind == 1 ? 11 : 8;
            if (form == 4) count -= 2;
            Vector3[] clump = new Vector3[count], root = new Vector3[count];
            float[] radius = new float[count];
            for (int k = 0; k < count; k++)
            {
                float t = k / (count - 1f), a = turn + k * 2.39996f + Next(dice, -0.35f, 0.35f), reach, y;
                if (kind == 1)
                {
                    y = Mathf.Lerp(trunk + 0.35f, summit - 0.25f, t);
                    reach = Mathf.Lerp(0.34f, 0.06f, t * t) * wide;
                    radius[k] = Mathf.Lerp(0.46f, 0.27f, t * t) * Next(dice, 0.88f, 1.14f);
                    root[k] = spine(Mathf.Max(trunk * 0.8f, y - 0.55f));
                }
                else
                {
                    // Abajo abiertas y grandes, arriba recogidas: copa en cúpula, con entrantes.
                    float low = trunk + (kind == 0 ? 0.24f : 0.3f);
                    y = Mathf.Lerp(low, summit - 0.38f, Mathf.Pow(t, 0.85f)) + Next(dice, -0.1f, 0.1f);
                    reach = Mathf.Sqrt(Mathf.Max(0.02f, 1f - t * t * 0.97f)) * Next(dice, 0.5f, 0.74f) * wide;
                    radius[k] = (kind == 0 ? 0.47f : 0.38f) * Next(dice, 0.82f, 1.16f) * (form == 4 ? 0.88f : 1f);
                    root[k] = spine(Mathf.Lerp(trunk * (kind == 0 ? 0.82f : 0.72f), y * 0.8f, t));
                }
                clump[k] = spine(y) + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * reach;
            }
            Vector3 heart = Vector3.zero;
            foreach (Vector3 c in clump) heart += c / count;
            Lienzo leaf = new Lienzo(), bark = new Lienzo();
            // Ramas menudas y muchas: con tarjetas grandes la copa se veía hecha de recortes.
            float size = (kind == 1 ? 0.6f : 0.58f) * new[] { 0.76f, 1.22f, 2.15f }[level];
            for (int k = 0; k < count; k++)
            {
                bool menuda = ramaMenuda && level < 2;
                int cards = menuda ? level == 0 ? 58 : 18 : level == 0 ? 19 : level == 1 ? 7 : k % 3 == 0 ? 1 : 2;
                float spin = Next(dice, 0f, 6.28f);
                for (int e = 0; e < cards; e++)
                {
                    float up1 = 1f - 1.75f * (e + 0.5f) / cards, ring = Mathf.Sqrt(Mathf.Max(0f, 1f - up1 * up1)), a = spin + e * 2.39996f;
                    Vector3 dir = new Vector3(Mathf.Cos(a) * ring, up1, Mathf.Sin(a) * ring);
                    float deep = level == 2 ? 0.1f : menuda ? Mathf.Lerp(0.25f, 1.02f, Mathf.Sqrt((float)dice.NextDouble())) : e % 4 == 0 ? 0.15f : Next(dice, 0.35f, 0.72f);
                    Vector3 at = clump[k] + dir * (radius[k] * deep) - Vector3.up * (level == 2 ? size * 0.3f : 0.06f);
                    Vector3 grow = (dir + Vector3.up * (kind == 1 ? 1f : 0.4f) + new Vector3(Next(dice, -0.45f, 0.45f), Next(dice, -0.3f, 0.3f), Next(dice, -0.45f, 0.45f))).normalized;
                    Vector3 side = Vector3.Cross(grow, new Vector3(Next(dice, -1f, 1f), Next(dice, -0.3f, 0.3f), Next(dice, -1f, 1f))).normalized;
                    float s = size * (menuda ? level == 0 ? 0.64f : 0.74f : 1f) * Next(dice, 0.82f, 1.18f) * Mathf.Lerp(0.8f, 1.15f, Mathf.InverseLerp(0.25f, 0.55f, radius[k]));
                    // Cada masa tiene su lado de sombra, y la copa entera también por dentro y por debajo.
                    float light = Mathf.Lerp(0.6f, 1f, up1 * 0.5f + 0.5f) * Mathf.Lerp(0.74f, 1.04f, Mathf.InverseLerp(trunk, summit, at.y)) * Mathf.Lerp(0.82f, 1f, deep * 1.3f);
                    for (int cross = 0; cross < (menuda ? 1 : 2); cross++)
                    {
                        if (cross == 1) side = Vector3.Cross(grow, side);
                        int n = leaf.V.Count;
                        float[] corte = Recorte[kind];
                        for (int c = 0; c < corte.Length; c += 2)
                        {
                            float x = corte[c] - 0.5f, up = corte[c + 1];
                            Vector3 p = at + side * (x * s) + grow * (up * s);
                            leaf.V.Add(p);
                            leaf.N.Add(((p - clump[k]).normalized * 0.8f + (p - heart).normalized * 0.7f + Vector3.up * 0.3f).normalized);
                            float shade = light * (0.8f + 0.2f * up);
                            leaf.C.Add(new Color(shade, shade, shade, 0.35f + 0.65f * up));
                            leaf.Uv.Add(new Vector2(kind % 2 * 0.5f + 0.004f + (x + 0.5f) * 0.492f, 0.504f - kind / 2 * 0.5f + up * 0.492f));
                        }
                        for (int c = 2; c < corte.Length / 2; c++) { leaf.T.Add(n); leaf.T.Add(n + c - 1); leaf.T.Add(n + c); }
                    }
                }
            }
            leaves = leaf.Malla("Hojas");
            // Tronco de una pieza, del suelo a la guía, con el pie abierto en raíces.
            float[] ys = level == 2 ? new[] { -0.6f, trunk, summit * 0.85f }
                : level == 1 ? new[] { -0.6f, 0f, 0.16f, trunk * 0.6f, trunk, Mathf.Lerp(trunk, summit, 0.45f), summit * 0.88f }
                : new[] { -0.6f, -0.05f, 0.03f, 0.11f, 0.24f, trunk * 0.6f, trunk, Mathf.Lerp(trunk, summit, 0.25f), Mathf.Lerp(trunk, summit, 0.5f), summit * 0.9f };
            Vector3[] path = new Vector3[ys.Length];
            float[] fat = new float[ys.Length];
            for (int k = 0; k < ys.Length; k++)
            {
                path[k] = spine(ys[k]);
                fat[k] = thick * (ys[k] < 0.24f ? 1.08f + 0.85f * Mathf.Pow(Mathf.InverseLerp(0.24f, -0.1f, ys[k]), 1.7f) : ys[k] <= trunk ? Mathf.Lerp(1.08f, 0.86f, ys[k] / trunk) : Mathf.Lerp(0.8f, 0.1f, Mathf.InverseLerp(trunk, summit * 0.9f, ys[k])));
            }
            Manguera(bark, path, fat, level == 0 ? 11 : level == 1 ? 6 : 3, level == 0 ? 0.2f : 0f, wave);
            for (int k = 0; k < count && level < 2; k++)
            {
                // Sale del eje del tronco con un cuello grueso, se abre y se levanta hacia su masa de hoja.
                Vector3 a = root[k], c = clump[k] + (clump[k] - a).normalized * (radius[k] * 0.25f), mid = Vector3.Lerp(a, c, 0.5f) + new Vector3(c.x - a.x, 0f, c.z - a.z) * 0.18f - Vector3.up * ((c - a).magnitude * 0.1f);
                int parts = level == 0 ? 5 : 3;
                Vector3[] way = new Vector3[parts + 1];
                float[] r = new float[parts + 1];
                float r0 = thick * Mathf.Lerp(0.5f, 0.26f, Mathf.InverseLerp(trunk, summit, a.y));
                for (int e = 0; e <= parts; e++)
                {
                    float t = e / (float)parts;
                    way[e] = Vector3.Lerp(Vector3.Lerp(a, mid, t), Vector3.Lerp(mid, c, t), t);
                    r[e] = r0 * (e == 0 ? 0.6f : Mathf.Lerp(1.12f, 0.22f, t));
                }
                Manguera(bark, way, r, level == 0 ? 5 : 3, 0f, 0f);
                for (int e = 0; e < 2 && level == 0; e++)
                {
                    float t = 0.74f + 0.16f * e;
                    Vector3 from = Vector3.Lerp(Vector3.Lerp(a, mid, t), Vector3.Lerp(mid, c, t), t), o = new Vector3(Next(dice, -1f, 1f), Next(dice, -0.1f, 1f), Next(dice, -1f, 1f)).normalized;
                    Manguera(bark, new[] { from, from + o * (radius[k] * 0.5f) + Vector3.up * 0.07f }, new[] { r0 * 0.38f, r0 * 0.1f }, 3, 0f, 0f);
                }
            }
            wood = bark.Malla("Tronco");
        }

        /// <summary>Tubo de una sola piel por una línea de puntos. Con «ribs», el arranque se abre en raíces.</summary>
        private static void Manguera(Lienzo p, Vector3[] path, float[] radius, int sides, float ribs, float phase)
        {
            int n = p.V.Count;
            float run = 0f;
            Vector3 whole = (path[path.Length - 1] - path[0]).normalized, u = Vector3.Cross(whole, Mathf.Abs(whole.y) > 0.8f ? Vector3.right : Vector3.up).normalized;
            for (int k = 0; k < path.Length; k++)
            {
                Vector3 axis = (path[Mathf.Min(k + 1, path.Length - 1)] - path[Mathf.Max(k - 1, 0)]).normalized;
                u = (u - axis * Vector3.Dot(u, axis)).normalized;
                Vector3 v = Vector3.Cross(axis, u);
                if (k > 0) run += (path[k] - path[k - 1]).magnitude;
                float open = ribs * Mathf.InverseLerp(0.26f, -0.05f, path[k].y);
                for (int e = 0; e <= sides; e++)
                {
                    float t = e * Mathf.PI * 2f / sides;
                    Vector3 o = u * Mathf.Cos(t) + v * Mathf.Sin(t);
                    p.V.Add(path[k] + o * (radius[k] * (1f + open * Mathf.Sin(t * 4f + phase))));
                    p.N.Add(o);
                    p.C.Add(new Color(0.8f, 0.8f, 0.8f));
                    p.Uv.Add(new Vector2(e / (float)sides, run * 1.2f));
                }
            }
            for (int k = 0; k + 1 < path.Length; k++)
                for (int e = 0; e < sides; e++)
                {
                    int a = n + k * (sides + 1) + e, b = a + sides + 1;
                    foreach (int c in new[] { a, a + 1, b, a + 1, b + 1, b }) p.T.Add(c);
                }
        }

        /// <summary>Contorno convexo de cada rama dentro de su recuadro del atlas (x, alto). El vacío de las esquinas era casi la mitad y también se pagaba.</summary>
        private static readonly float[][] Recorte =
        {
            new[] { 0.11f, 0.55f, 0.24f, 0.95f, 0.30f, 1f, 0.72f, 1f, 0.80f, 0.76f, 1f, 0.44f, 1f, 0.28f, 0.84f, 0.05f, 0.45f, 0.12f },
            new[] { 0.06f, 0.70f, 0.23f, 1f, 0.61f, 1f, 0.95f, 0.68f, 0.93f, 0.49f, 0.77f, 0.17f, 0.50f, 0.11f, 0.20f, 0.46f },
            new[] { 0f, 0.76f, 0.06f, 0.84f, 0.50f, 0.95f, 0.67f, 0.96f, 0.85f, 0.78f, 0.81f, 0.50f, 0.56f, 0.23f, 0.47f, 0.09f, 0.14f, 0.10f, 0.03f, 0.30f },
            new[] { 0.02f, 0.78f, 0.31f, 1f, 0.65f, 0.99f, 0.84f, 0.89f, 0.97f, 0.45f, 0.79f, 0.19f, 0.48f, 0.10f, 0.19f, 0.14f, 0.05f, 0.45f }
        };

        /// <summary>Mata baja sin tronco: tarjetas de hoja desde el suelo.</summary>
        private static void MallaMatorral(int kind, System.Random dice, int level, out Mesh leaves, out Mesh wood)
        {
            Vector3 heart = Vector3.up * 0.28f, size = new Vector3(0.75f, 0.62f, 0.75f);
            int cards = kind == 3 ? (ramaMenuda ? new[] { 70, 22, 4 } : new[] { 26, 10, 4 })[level] : new[] { kind == 1 ? 130 : 110, 38, 14 }[level];
            float card = (kind == 1 ? 0.72f : kind == 3 ? 0.62f : 0.66f) * new[] { 1f, 1.45f, kind == 3 ? 2.3f : 1.95f }[level] * (ramaMenuda && level < 2 ? 0.66f : 1f);
            int quadrant = kind == 3 ? 3 : kind;
            Lienzo leaf = new Lienzo(), bark = new Lienzo();
            float turn = Next(dice, 0f, 6.28f);
            // Bultos: la copa no es un huevo, son varias masas con huecos entre ellas.
            Vector3[] lumps = new Vector3[7];
            for (int k = 0; k < lumps.Length; k++)
            {
                float a = turn + k * 2.4f;
                lumps[k] = new Vector3(Mathf.Cos(a), Next(dice, -0.6f, 0.9f), Mathf.Sin(a)).normalized;
            }
            for (int k = 0; k < cards; k++)
            {
                float y = 1f - (kind == 3 ? 1.15f : level == 2 ? 1.5f : kind == 1 ? 1.97f : 1.82f) * (k + 0.5f) / cards, ring = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y)), a = turn + k * 2.39996f;
                Vector3 dir = new Vector3(Mathf.Cos(a) * ring, y, Mathf.Sin(a) * ring);
                float lump = 0f;
                foreach (Vector3 l in lumps) lump = Mathf.Max(lump, Vector3.Dot(l, dir));
                // De lejos, pocas ramas y juntas: separadas se veían como hojas sueltas flotando alrededor del tronco.
                float deep = (level == 2 ? kind == 3 ? 0.25f : 0.16f + 0.12f * (k % 2) : k % 3 == 0 ? 0.22f : Next(dice, 0.42f, 0.7f)) * Mathf.Lerp(0.7f, 1.12f, lump);
                Vector3 at = heart + Vector3.Scale(dir, size) * deep;
                Vector3 grow = (dir + Vector3.up * (kind == 1 ? 1.1f : 0.35f) + new Vector3(Next(dice, -0.5f, 0.5f), Next(dice, -0.35f, 0.35f), Next(dice, -0.5f, 0.5f))).normalized;
                Vector3 side = Vector3.Cross(grow, new Vector3(Next(dice, -1f, 1f), Next(dice, -0.3f, 0.3f), Next(dice, -1f, 1f))).normalized;
                float s = card * Next(dice, 0.82f, 1.18f), light = Mathf.Lerp(0.66f, 1f, deep * 1.1f) * Mathf.Lerp(0.72f, 1f, y * 0.5f + 0.5f);
                for (int cross = 0; cross < (ramaMenuda && level < 2 ? 1 : 2); cross++)
                {
                    if (cross == 1) side = Vector3.Cross(grow, side);
                    int n = leaf.V.Count;
                    float[] corte = Recorte[quadrant];
                    for (int c = 0; c < corte.Length; c += 2)
                    {
                        float x = corte[c] - 0.5f, up = corte[c + 1];
                        Vector3 p = at + side * (x * s) + grow * (up * s);
                        if (kind == 3 && p.y < 0.02f) p.y = 0.02f;
                        leaf.V.Add(p);
                        leaf.N.Add((Vector3.Scale(p - heart, new Vector3(1f / size.x, 1f / size.y, 1f / size.z)).normalized + Vector3.up * 0.3f).normalized);
                        float shade = light * (0.8f + 0.2f * up);
                        leaf.C.Add(new Color(shade, shade, shade, 0.35f + 0.65f * up));
                        leaf.Uv.Add(new Vector2(quadrant % 2 * 0.5f + 0.004f + (x + 0.5f) * 0.492f, 0.504f - quadrant / 2 * 0.5f + up * 0.492f));
                    }
                    for (int c = 2; c < corte.Length / 2; c++) { leaf.T.Add(n); leaf.T.Add(n + c - 1); leaf.T.Add(n + c); }
                }
            }
            leaves = leaf.Malla("Hojas");
            wood = null;
        }

        /// <summary>Mata de hierba: tres recortes cruzados. 0 y 1, verdes; 2 y 3, secas.</summary>
        private static Mesh MallaMata(int kind)
        {
            Lienzo p = new Lienzo();
            // Hasta dónde llega de verdad la hierba de cada foto: encima solo había aire que pintar.
            float[] punta = { 0.6f, 0.66f, 0.92f, 0.76f };
            for (int k = 0; k < 3; k++)
            {
                float a = k * 1.047f + 0.3f, shift = (k - 1) * 0.16f;
                Vector3 u = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)), lean = new Vector3(-u.z, 0f, u.x) * 0.1f;
                int column = (kind * 2 + k) % 4, n = p.V.Count;
                for (int c = 0; c < 4; c++)
                {
                    float x = c == 0 || c == 3 ? -0.5f : 0.5f, up = c < 2 ? 0f : punta[column];
                    p.V.Add(u * x + new Vector3(shift, 0f, -shift * 0.7f) + Vector3.up * (up * 0.6f - 0.03f) + lean * up);
                    p.N.Add(Vector3.up);
                    p.C.Add(up > 0f ? Color.Lerp(new Color(0.62f, 0.62f, 0.62f, 0f), Color.white, up) : new Color(0.62f, 0.62f, 0.62f, 0f));
                    p.Uv.Add(new Vector2((column + 0.01f + (x + 0.5f) * 0.98f) * 0.25f, (kind < 2 ? 0.5f : 0f) + 0.008f + up * 0.3f));
                }
                foreach (int c in new[] { 0, 1, 2, 0, 2, 3 }) p.T.Add(n + c);
            }
            return p.Malla("Mata");
        }

        private void Planta1(World world, double[] t, int seed)
        {
            System.Random dice = new System.Random(seed * 7919 + 13);
            float r = (float)t[2], g = CotaDibujada(world, (float)t[0], (float)t[1]);
            bool bush = r < 0.8f;
            // Chopos donde hay agua cerca (lo hondo del valle) y en las calles; almendros los pequeños.
            float damp = Mathf.PerlinNoise((float)t[0] * 0.013f + 3f, (float)t[1] * 0.013f + 9f);
            int kind = bush ? 3 : r < 1.7f && dice.NextDouble() < 0.6 ? 2 : damp > 0.6f ? 1 : 0;
            if (!bush) r = Mathf.Clamp(r, 0.8f, 3.4f) * 1.12f;
            Vector3 foot = obra.P(t[0], t[1], g - 0.03f);
            long key = (long)Mathf.FloorToInt(foot.x / BosqueCelda + 500f) * 10000L + Mathf.FloorToInt(foot.z / BosqueCelda + 500f);
            Parcela cell;
            if (!bosque.TryGetValue(key, out cell))
            {
                bosque[key] = cell = new Parcela();
                cell.Caja = new Bounds(foot, Vector3.zero);
            }
            ultimaParcela = cell;
            cell.Caja.Encapsulate(foot - new Vector3(r, 0.5f, r));
            cell.Caja.Encapsulate(foot + new Vector3(r, r * 5f, r));
            cell.Tipo.Add(kind * Variantes + dice.Next(Variantes));
            cell.Pie.Add(foot);
            if (!bush) ApuntaCopa(foot + Vector3.up * r * 2.2f, new Vector3(r * 1.8f, r * 3f, r * 1.8f));
            cell.Sitio.Add(Matrix4x4.TRS(foot, Quaternion.Euler(Next(dice, -4f, 4f), Next(dice, 0f, 360f), Next(dice, -4f, 4f)), new Vector3(r, r * Next(dice, 0.82f, 1.24f), r) * (bush ? 1.35f : 1f)));
        }

        private void AgrupaBosque()
        {
            Dictionary<long, Bloque> found = new Dictionary<long, Bloque>();
            bloques = new List<Bloque>();
            foreach (KeyValuePair<long, Parcela> pair in bosque)
            {
                long key = pair.Key / 10000L / 4L * 10000L + pair.Key % 10000L / 4L;
                Bloque b;
                if (!found.TryGetValue(key, out b))
                {
                    found[key] = b = new Bloque { Caja = pair.Value.Caja };
                    bloques.Add(b);
                }
                b.Caja.Encapsulate(pair.Value.Caja.min);
                b.Caja.Encapsulate(pair.Value.Caja.max);
                b.Celdas.Add(pair.Value);
            }
            List<Matrix4x4> sites = new List<Matrix4x4>();
            List<Vector3> feet = new List<Vector3>();
            foreach (Bloque b in bloques)
                for (int type = 0; type < b.Sitio.Length; type++)
                {
                    sites.Clear();
                    feet.Clear();
                    foreach (Parcela cell in b.Celdas)
                        for (int i = 0; i < cell.Tipo.Count; i++)
                            if (cell.Tipo[i] == type)
                            {
                                sites.Add(cell.Sitio[i]);
                                feet.Add(cell.Pie[i]);
                            }
                    b.Sitio[type] = sites.ToArray();
                    b.Pie[type] = feet.ToArray();
                }
        }

        private static float PraderaRadio { get { return Prefs.Vegetation <= 0 ? 0f : Prefs.Vegetation == 1 ? 22f : Prefs.Vegetation == 2 ? 36f : 50f; } }

        /// <summary>Vegetación de este fotograma: solo lo que ve la cámara, con menos hojas cuanto más lejos.</summary>
        private void DibujaPlantas()
        {
            Camera cam = Camera.main;
            if (bosque == null && praderaComun && cam != null && !SinHierba) DibujaPraderaComun(cam);
            if (bosque == null || cam == null) return;
            if (detalleVisto != Prefs.Detail || calidadVista != Prefs.Quality) AplicaDetalle();
            if (tandas == null)
            {
                tandas = new Tanda[Especies * Variantes * Ranuras];
                for (int i = 0; i < tandas.Length; i++) tandas[i] = new Tanda();
            }
            foreach (Material m in new[] { hojasInstancia, hierbaInstancia })
            {
                m.SetShaderPassEnabled("Always", !SinPrevia);
                m.SetFloat("_Escribe", SinPrevia ? 1f : 0f);
            }
            Vector3 eye = cam.transform.position;
            horizonte.Mira(eye);
            GeometryUtility.CalculateFrustumPlanes(cam, mirada);
            float near = Prefs.Vegetation <= 0 ? 16f : Prefs.Vegetation == 1 ? 24f : Prefs.Vegetation == 2 ? 28f : 55f, middle = near * (Prefs.Vegetation == 2 ? 3.4f : 3.2f), reach = ViewDistance;
            if (bloques == null) AgrupaBosque();
            foreach (Bloque b in bloques)
            {
                float close = Mathf.Sqrt(b.Caja.SqrDistance(eye));
                if (close > reach || close > 45f && !GeometryUtility.TestPlanesAABB(mirada, b.Caja) || PlantaTapada(b.Caja, close < middle)) continue;
                // Entero en el último nivel y dentro de lo que se ve: mismas plantas, sin preguntar una por una.
                if (close >= middle && (b.Caja.center - eye).magnitude + b.Caja.extents.magnitude <= reach) BloqueLejano(b, eye, close, middle * 2.2f);
                else foreach (Parcela cell in b.Celdas) DibujaParcela(cell, eye, near, middle, reach);
            }
            for (int slot = 0; slot < tandas.Length; slot++) Suelta(slot);
            DibujaPradera(eye);
        }

        private void BloqueLejano(Bloque b, Vector3 eye, float close, float bushReach)
        {
            for (int type = 0; type < b.Sitio.Length; type++)
            {
                Matrix4x4[] sites = b.Sitio[type];
                int slot = type * Ranuras + 2;
                Tanda t = tandas[slot];
                if (type / Variantes != 3)
                {
                    for (int from = 0; from < sites.Length;)
                    {
                        int n = Mathf.Min(sites.Length - from, t.M.Length - t.N);
                        System.Array.Copy(sites, from, t.M, t.N, n);
                        from += n;
                        t.N += n;
                        if (t.N == t.M.Length) Suelta(slot);
                    }
                    continue;
                }
                if (close > bushReach) continue;
                Vector3[] feet = b.Pie[type];
                for (int i = 0; i < sites.Length; i++)
                {
                    if ((feet[i] - eye).magnitude > bushReach) continue;
                    t.M[t.N++] = sites[i];
                    if (t.N == t.M.Length) Suelta(slot);
                }
            }
        }

        private void DibujaParcela(Parcela cell, Vector3 eye, float near, float middle, float reach)
        {
            float away = Mathf.Sqrt(cell.Caja.SqrDistance(eye));
            if (away > reach) return;
            // Lo que queda fuera de la vista solo se dibuja si su sombra entra en ella.
            Bounds alcance = cell.Caja;
            if (away < middle)
            {
                Vector3 corre = haciaSombra * (cell.Caja.size.y + 1f);
                alcance.Encapsulate(cell.Caja.min + corre);
                alcance.Encapsulate(cell.Caja.max + corre);
            }
            if (!GeometryUtility.TestPlanesAABB(mirada, alcance) || PlantaTapada(cell.Caja, away < middle)) return;
            for (int i = 0; i < cell.Tipo.Count; i++)
            {
                float d = (cell.Pie[i] - eye).magnitude;
                bool bush = cell.Tipo[i] / Variantes == 3;
                if (bush && d > middle * 2.2f) continue;
                if (bush) d *= 1.6f;
                bool retrato = d >= near * RetratoDesde && HayRetratos;
                int slot = cell.Tipo[i] * Ranuras + (d < (moderno ? near * 0.78f : near) ? 0 : d < middle && !retrato ? 1 : 2);
                if (retrato && d < middle)
                {
                    // La foto no da sombra: la sigue dando el árbol de hojas, que ya no se dibuja.
                    Tanda sombra = tandas[slot + SoloSombra - 2];
                    sombra.M[sombra.N++] = cell.Sitio[i];
                    if (sombra.N == sombra.M.Length) Suelta(slot + SoloSombra - 2);
                }
                Tanda t = tandas[slot];
                t.M[t.N++] = cell.Sitio[i];
                if (t.N == t.M.Length) Suelta(slot);
            }
        }

        private void Suelta(int slot)
        {
            Tanda t = tandas[slot];
            if (t.N == 0) return;
            int level = slot % Ranuras, kind = slot / Ranuras;
            if (SinNiveles != null && SinNiveles[Mathf.Min(level, 2)]) { t.N = 0; return; }
            if (level == SoloSombra)
            {
                Graphics.DrawMeshInstanced(hojasMallas[kind, SombraFina ? 1 : 2], 0, hojasInstancia, t.M, t.N, null, UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly, false, 0, null);
                t.N = 0;
                return;
            }
            if (level == 2 && HayRetratos)
            {
                Graphics.DrawMeshInstanced(retratoMalla, 0, retratoInstancia, t.M, t.N, retratoDatos[kind], UnityEngine.Rendering.ShadowCastingMode.Off, false, 0, null);
                t.N = 0;
                return;
            }
            UnityEngine.Rendering.ShadowCastingMode shadow = level < 2 ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            // En los v2 la sombra de la copa la da la malla más sencilla, con menos hojas unas sobre otras: era lo más caro de la imagen.
            bool sencilla = moderno && level < 2 && !SombraFina;
            Graphics.DrawMeshInstanced(hojasMallas[kind, level], 0, hojasInstancia, t.M, t.N, null, sencilla ? UnityEngine.Rendering.ShadowCastingMode.Off : shadow, true, 0, null);
            if (sencilla) Graphics.DrawMeshInstanced(hojasMallas[kind, 2], 0, hojasInstancia, t.M, t.N, null, UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly, false, 0, null);
            int count = t.N;
            t.N = 0;
            if (troncoMallas[kind, level] == null) return;
            // De cerca, la sombra del tronco la da la malla intermedia: las ramitas quedan dentro de la sombra de la copa.
            bool aparte = level == 0 && troncoMallas[kind, 1] != null;
            Graphics.DrawMeshInstanced(troncoMallas[kind, level], 0, troncoInstancia, t.M, count, null, aparte ? UnityEngine.Rendering.ShadowCastingMode.Off : shadow, true, 0, null);
            if (aparte) Graphics.DrawMeshInstanced(troncoMallas[kind, 1], 0, troncoInstancia, t.M, count, null, UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly, true, 0, null);
        }

        private const int Ranuras = Niveles + 1;
        /// <summary>A partir de cuántas veces la distancia de cerca un árbol pasa a ser su retrato.</summary>
        private const float RetratoDesde = 1.8f;
        private const int PraderaCelda = 8;
        /// <summary>Para medir: qué cuesta la hierba y qué cada nivel de árbol.</summary>
        internal static bool SinHierba, SinPrevia;
        /// <summary>Para medir: los árboles de media distancia dan sombra con la malla intermedia.</summary>
        internal static bool SombraFina;

        internal string CarasDeArbol()
        {
            string s = "";
            for (int k = 0; k < Especies * Variantes; k += Variantes)
                for (int n = 0; n < Niveles; n++) s += (n == 0 ? " | " : " ") + hojasMallas[k, n].GetIndexCount(0) / 3 + "+" + (troncoMallas[k, n] == null ? 0 : troncoMallas[k, n].GetIndexCount(0) / 3);
            return s;
        }
        internal static bool[] SinNiveles;

        private void DibujaPradera(Vector3 eye)
        {
            float reach = PraderaRadio;
            if (SinHierba || reach <= 0f || cubiertaCerca == null && !praderaComun) return;
            hierbaInstancia.SetFloat("_Alcance", reach);
            if (tandasHierba == null)
            {
                tandasHierba = new Tanda[4];
                for (int i = 0; i < 4; i++) tandasHierba[i] = new Tanda();
            }
            long started = System.Diagnostics.Stopwatch.GetTimestamp(), budget = System.Diagnostics.Stopwatch.Frequency * 3L / 2000L;
            int cx = Mathf.FloorToInt(eye.x / PraderaCelda), cz = Mathf.FloorToInt(eye.z / PraderaCelda), span = Mathf.CeilToInt(reach / PraderaCelda), made = 0;
            // Al llegar a un sitio nuevo se siembra de cerca a lejos, sin parar el juego.
            for (int ring = 0; ring <= span; ring++)
                for (int z = -ring; z <= ring; z++)
                    for (int x = -ring; x <= ring; x += Mathf.Abs(z) == ring ? 1 : Mathf.Max(1, ring * 2))
                    {
                        long key = (cx + x + 4000L) * 10000L + cz + z + 4000L;
                        Vector3 middle = new Vector3((cx + x + 0.5f) * PraderaCelda, eye.y, (cz + z + 0.5f) * PraderaCelda);
                        if ((middle - eye).magnitude > reach + PraderaCelda) continue;
                        Cuadro tufts;
                        if (!pradera.TryGetValue(key, out tufts))
                        {
                            // Al menos uno por fotograma y, si hay más, hasta 1,5 ms: sembrar no debe notarse.
                            if (made >= 6 || made > 0 && System.Diagnostics.Stopwatch.GetTimestamp() - started > budget) continue;
                            made++;
                            pradera[key] = tufts = praderaComun ? SiembraComun(praderaMundo, cx + x, cz + z) : Siembra(praderaMundo, cx + x, cz + z);
                            praderaOrden.Add(key);
                            if (praderaOrden.Count > 900)
                            {
                                pradera.Remove(praderaOrden[0]);
                                praderaOrden.RemoveAt(0);
                            }
                        }
                        if (!GeometryUtility.TestPlanesAABB(mirada, tufts.Caja) || !praderaComun && PlantaTapada(tufts.Caja, false)) continue;
                        for (int k = 0; k < 4; k++)
                        {
                            Matrix4x4[] sites = tufts.Matas[k];
                            if (sites.Length == 0) continue;
                            Tanda t = tandasHierba[k];
                            if (t.N + sites.Length > t.M.Length) SueltaHierba(k);
                            System.Array.Copy(sites, 0, t.M, t.N, sites.Length);
                            t.N += sites.Length;
                        }
                        for (int k = 0; k < 3 && tufts.Piedras != null; k++)
                        {
                            Matrix4x4[] sites = tufts.Piedras[k];
                            Tanda t = tandasPiedra[k];
                            if (t.N + sites.Length > t.M.Length) SueltaPiedra(k);
                            System.Array.Copy(sites, 0, t.M, t.N, sites.Length);
                            t.N += sites.Length;
                        }
                    }
            for (int k = 0; k < 3; k++) SueltaPiedra(k);
            for (int k = 0; k < 4; k++) SueltaHierba(k);
        }

        private void SueltaPiedra(int k)
        {
            Tanda t = tandasPiedra[k];
            if (t.N > 0 && piedraMallas != null && piedraInstancia != null) Graphics.DrawMeshInstanced(piedraMallas[k], 0, piedraInstancia, t.M, t.N, null, UnityEngine.Rendering.ShadowCastingMode.Off, true, 0, null);
            t.N = 0;
        }

        /// <summary>La hierba de muchos cuadros en una sola llamada; no da sombra.</summary>
        private void SueltaHierba(int k)
        {
            Tanda t = tandasHierba[k];
            if (t.N > 0) Graphics.DrawMeshInstanced(hierbaMallas[k], 0, hierbaInstancia, t.M, t.N, null, UnityEngine.Rendering.ShadowCastingMode.Off, true, 0, null);
            t.N = 0;
        }

        /// <summary>Hierba de un cuadro de 8 m: siempre la misma en el mismo sitio.</summary>
        private Cuadro Siembra(World world, int cellX, int cellZ)
        {
            System.Random dice = new System.Random(cellX * 7349 + cellZ * 911);
            List<Matrix4x4>[] found = { new List<Matrix4x4>(), new List<Matrix4x4>(), new List<Matrix4x4>(), new List<Matrix4x4>() };
            int w = (int)world.Width, h = (int)world.Height;
            // Solo las casas y los surcos que tocan este cuadro, no todos los del pueblo por cada mata.
            float x0 = cellX * PraderaCelda, x1 = x0 + PraderaCelda, y1 = h - cellZ * PraderaCelda, y0 = y1 - PraderaCelda;
            casasCerca.Clear();
            surcosCerca.Clear();
            foreach (Planta p in world.Plantas) if (p.X1 >= x0 && p.X0 <= x1 && p.Y1 >= y0 && p.Y0 <= y1) casasCerca.Add(p);
            foreach (Mueble m in world.Muebles) 
            {
                if (m.Kind != "surcos" && !m.Crop) continue;
                double far = m.Crop ? (m.Width + m.Depth) / 2.0 : 2.0;
                if (m.X > x0 - far && m.X < x1 + far && m.Y > y0 - far && m.Y < y1 + far) surcosCerca.Add(m);
            }
            Cuadro result = new Cuadro();
            bool any = false;
            for (int n = 0; n < (moderno ? 330 : 480); n++)
            {
                float x = (cellX + (float)dice.NextDouble()) * PraderaCelda, z = (cellZ + (float)dice.NextDouble()) * PraderaCelda, y = h - z;
                float size = Next(dice, 0.34f, 0.78f), turn = Next(dice, 0f, 360f), luck = (float)dice.NextDouble();
                if (x < 1f || y < 1f || x > w - 1f || y > h - 1f) continue;
                float mojado, grava = AlCauce(x, y, out mojado);
                if (mojado < 0.2f || grava < 0.6f && luck > 0.05f) continue;
                int kind = Cubierta(x, y).Cell(x, y);
                if (kind == 1 && Ejido(x, y) > 0.55f) kind = 0;
                float patch = Mathf.PerlinNoise(x * 0.11f + 7f, y * 0.11f + 3f);
                // El borde entre la hierba y la tierra no se corta a cuchillo: ralea hacia fuera, con matas cada vez más bajas.
                int orilla = 0;
                for (int e = 0; e < 8; e++)
                {
                    float lejos = e < 4 ? 1.3f : 3f, ex = x + (e % 4 == 0 ? lejos : e % 4 == 1 ? -lejos : 0f), ey = y + (e % 4 == 2 ? lejos : e % 4 == 3 ? -lejos : 0f);
                    if (ex > 1f && ey > 1f && ex < w - 1f && ey < h - 1f && (Cubierta(ex, ey).Cell(ex, ey) == 1) != (kind == 1)) orilla++;
                }
                if (luck > (kind == 0 ? 0.35f + patch : kind == 3 ? 0.55f + patch * 0.6f : kind == 2 ? 0.3f : 0.12f + patch * 0.08f + orilla * 0.11f)) continue;
                size *= kind == 1 ? 0.5f + orilla * 0.06f : 1f - orilla * 0.05f;
                if (world.Paving != null && world.Paving[(int)y * w + (int)x] > 0)
                {
                    // Solo algún hierbajo entre las piedras; en el asfalto, nada.
                    if (luck > (EnMediana(x, y) ? 0.3f : 0.03f) || world.Paving[(int)y * w + (int)x] > 2) continue;
                    size *= 0.4f;
                }
                if (EnEscalinata(x, z) || JuntoAHoyo(world, x, y) || world.Collides(x, y) || EnCasa(casasCerca, x, y) || EnSurcos(surcosCerca, x, y)) continue;
                bool dry = luck * 1.4f + patch * 0.5f + (kind == 2 ? 0.4f : 0f) > 0.72f;
                Vector3 foot = new Vector3(x, (float)world.Ground(x, y), z);
                float sx = (float)(world.Ground(x + 0.5, y) - world.Ground(x - 0.5, y)), sy = (float)(world.Ground(x, y + 0.5) - world.Ground(x, y - 0.5));
                if (sx * sx + sy * sy > 1.4f) continue;
                Quaternion lie = Quaternion.FromToRotation(Vector3.up, new Vector3(-sx, 1.3f, sy).normalized) * Quaternion.Euler(0f, turn, 0f);
                if (!any) result.Caja = new Bounds(foot, Vector3.zero);
                any = true;
                // La mata mide menos de 1,2 m con la altura mayor, más lo que la mueve el viento.
                result.Caja.Encapsulate(foot - new Vector3(1f, 0.5f, 1f));
                result.Caja.Encapsulate(foot + new Vector3(1f, 1.5f, 1f));
                found[(dry ? 2 : 0) + n % 2].Add(Matrix4x4.TRS(foot, lie, new Vector3(size, size * Next(dice, 0.8f, 1.7f), size)));
            }
            for (int k = 0; k < 4; k++) result.Matas[k] = found[k].ToArray();
            if (moderno) result.Piedras = SiembraPiedras(world, cellX, cellZ, result, ref any);
            return result;
        }

        /// <summary>Piedras sueltas, a corros: muchas en la roca, algunas en el campo y ninguna en calles ni casas. Caben bajo la bota: no estorban.</summary>
        private Matrix4x4[][] SiembraPiedras(World world, int cellX, int cellZ, Cuadro cuadro, ref bool any)
        {
            System.Random dice = new System.Random(cellX * 5113 + cellZ * 1327 + 9);
            List<Matrix4x4>[] found = { new List<Matrix4x4>(), new List<Matrix4x4>(), new List<Matrix4x4>() };
            int w = (int)world.Width, h = (int)world.Height;
            for (int n = 0; n < 44; n++)
            {
                float x = (cellX + (float)dice.NextDouble()) * PraderaCelda, z = (cellZ + (float)dice.NextDouble()) * PraderaCelda, y = h - z, luck = (float)dice.NextDouble(), turn = Next(dice, 0f, 360f), claro = (float)dice.NextDouble();
                if (x < 1f || y < 1f || x > w - 1f || y > h - 1f) continue;
                int kind = Cubierta(x, y).Cell(x, y);
                float corro = Mathf.PerlinNoise(x * 0.23f + 31f, y * 0.23f + 17f);
                if (luck > (kind == 1 ? 0.9f : kind == 2 ? 0.2f : 0.5f) * Mathf.Clamp01(corro * 2.4f - 0.6f)) continue;
                if (world.Paving != null && world.Paving[(int)y * w + (int)x] > 0 || EnEscalinata(x, z) || JuntoAHoyo(world, x, y) || world.Collides(x, y) || EnCasa(casasCerca, x, y)) continue;
                float size = 0.07f + 0.3f * claro * claro * claro;
                Vector3 foot = new Vector3(x, (float)world.Ground(x, y), z);
                if (!any) cuadro.Caja = new Bounds(foot, Vector3.zero);
                any = true;
                cuadro.Caja.Encapsulate(foot - Vector3.one * 0.5f);
                cuadro.Caja.Encapsulate(foot + Vector3.one * 0.5f);
                found[n % 3].Add(Matrix4x4.TRS(foot, Quaternion.Euler(Next(dice, -14f, 14f), turn, Next(dice, -14f, 14f)), new Vector3(size, size * Next(dice, 0.7f, 1.3f), size)));
            }
            return new[] { found[0].ToArray(), found[1].ToArray(), found[2].ToArray() };
        }

        /// <summary>Dentro del hoyo o en la tierra levantada de su borde.</summary>
        private static bool JuntoAHoyo(World world, float x, float y)
        {
            foreach (Crater k in world.Craters)
            {
                float dx = x - (float)k.X, dy = y - (float)k.Y, r = (float)k.Radius * 1.38f;
                if (dx * dx + dy * dy < r * r) return true;
            }
            return false;
        }

        private static bool EnCasa(List<Planta> near, float x, float y)
        {
            foreach (Planta p in near) if (p.Contains(x, y)) return true;
            return false;
        }
    }
}
