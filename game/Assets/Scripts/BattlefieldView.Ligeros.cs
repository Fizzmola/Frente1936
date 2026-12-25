using System.Collections.Generic;
using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// Coche abierto, motocicleta y bicicleta de los años treinta, hechos aquí por código: tubos, chapas y piezas torneadas.
    /// Genéricos, sin marca ni emblemas. Cada clase tiene una malla compartida por todos los suyos, con un material por trozo.
    /// Ejes: z hacia delante, x a la derecha, y arriba; caben en las medidas del núcleo.
    /// </summary>
    public sealed partial class BattlefieldView
    {
        /// <summary>Banco de trabajo: junta piezas en una sola malla con un trozo por material.</summary>
        private sealed class Chapista
        {
            private readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
            private readonly List<Vector2> uv = new List<Vector2>();
            /// <summary>Rojo, canto que roza; verde, rincón al que no llega luz.</summary>
            private readonly List<Color32> c = new List<Color32>();
            private readonly SortedDictionary<int, List<int>> t = new SortedDictionary<int, List<int>>();
            /// <summary>Material de lo que se añada a partir de ahora.</summary>
            public int De;

            /// <summary>Superficie por filas de puntos, con la luz suave. Las chapas se ven por los dos lados.</summary>
            public void Tela(Vector3[][] f, bool chapa)
            {
                int filas = f.Length, col = f[0].Length;
                Vector3[] normal = new Vector3[filas * col];
                float fuera = 0f;
                for (int i = 0; i < filas; i++)
                {
                    Vector3 centro = Vector3.zero;
                    foreach (Vector3 p in f[i]) centro += p / col;
                    bool cerrada = (f[i][0] - f[i][col - 1]).sqrMagnitude < 1e-8f;
                    for (int j = 0; j < col; j++)
                    {
                        int a = j > 0 ? j - 1 : cerrada ? col - 2 : 0, b = j < col - 1 ? j + 1 : cerrada ? 1 : col - 1;
                        Vector3 du = f[i][b] - f[i][a], dv = f[Mathf.Min(filas - 1, i + 1)][j] - f[Mathf.Max(0, i - 1)][j];
                        Vector3 m = Vector3.Cross(du, dv).normalized;
                        normal[i * col + j] = m;
                        fuera += Vector3.Dot(m, f[i][j] - centro);
                    }
                }
                bool vuelta = !chapa && fuera < 0f;
                for (int cara = 0; cara < (chapa ? 2 : 1); cara++)
                {
                    bool del = cara == 1 || vuelta;
                    int k = v.Count;
                    for (int i = 0; i < filas; i++)
                        for (int j = 0; j < col; j++)
                        {
                            v.Add(f[i][j]);
                            n.Add(del ? -normal[i * col + j] : normal[i * col + j]);
                            uv.Add(new Vector2(j, i) * 0.1f);
                            c.Add(new Color32(0, 0, 0, 255));
                        }
                    for (int i = 0; i + 1 < filas; i++)
                        for (int j = 0; j + 1 < col; j++)
                        {
                            int p = k + i * col + j;
                            Tri(p, p + 1, p + col);
                            Tri(p + 1, p + col + 1, p + col);
                        }
                }
            }

            /// <summary>El triángulo se orienta solo, según la luz que ya lleva puesta.</summary>
            private void Tri(int a, int b, int c)
            {
                List<int> l;
                if (!t.TryGetValue(De, out l)) t[De] = l = new List<int>();
                bool bien = Vector3.Dot(Vector3.Cross(v[b] - v[a], v[c] - v[a]), n[a] + n[b] + n[c]) >= 0f;
                l.Add(a);
                l.Add(bien ? b : c);
                l.Add(bien ? c : b);
            }

            private static void Ejes(Vector3 d, out Vector3 x, out Vector3 y)
            {
                x = Vector3.Cross(Mathf.Abs(d.y) > 0.9f ? Vector3.right : Vector3.up, d).normalized;
                y = Vector3.Cross(d, x);
            }

            public void Tubo(Vector3 a, Vector3 b, float ra, float rb, int lados = 8, bool tapas = false)
            {
                Vector3 x, y;
                Ejes((b - a).normalized, out x, out y);
                Vector3[][] f = { new Vector3[lados + 1], new Vector3[lados + 1] };
                for (int i = 0; i <= lados; i++)
                {
                    float g = i % lados * Mathf.PI * 2f / lados;
                    Vector3 o = x * Mathf.Cos(g) + y * Mathf.Sin(g);
                    f[0][i] = a + o * ra;
                    f[1][i] = b + o * rb;
                }
                Tela(f, false);
                if (!tapas) return;
                Tapa(f[0], a, a - b);
                Tapa(f[1], b, b - a);
            }

            public void Tapa(Vector3[] borde, Vector3 centro, Vector3 hacia)
            {
                Vector3 cara = hacia.normalized;
                int m = borde.Length - 1;
                // El canto de una chapa nunca es vivo: una orla estrecha lo redondea con la luz y dice al material dónde roza.
                float orla = 0.013f;
                if (m < 3 || (borde[0] - borde[m]).sqrMagnitude > 1e-8f) orla = 0f;
                for (int i = 0; i < m && orla > 0f; i++)
                {
                    Vector3 lado = borde[i + 1] - borde[i];
                    if (lado.sqrMagnitude < 1e-10f) { orla = 0f; break; }
                    orla = Mathf.Min(orla, Vector3.Cross(lado.normalized, centro - borde[i]).magnitude * 0.3f);
                }
                Vector3[] dentro = borde;
                int fuera = -1;
                if (orla > 0.0035f)
                {
                    dentro = new Vector3[borde.Length];
                    fuera = v.Count;
                    for (int i = 0; i <= m; i++)
                    {
                        Vector3 a = (borde[i % m] - borde[(i + m - 1) % m]).normalized, b = (borde[(i + 1) % m] - borde[i % m]).normalized;
                        Vector3 na = Vector3.Cross(cara, a), nb = Vector3.Cross(cara, b);
                        if (Vector3.Dot(na, centro - borde[i % m]) < 0f) { na = -na; nb = -nb; }
                        Vector3 mitad = (na + nb).normalized;
                        dentro[i] = borde[i] + mitad * (orla / Mathf.Max(0.35f, Vector3.Dot(mitad, na)));
                        v.Add(borde[i]);
                        n.Add((cara - mitad * 0.85f).normalized);
                        uv.Add(Vector2.zero);
                        c.Add(new Color32(255, 0, 0, 255));
                    }
                }
                int k = v.Count;
                v.Add(centro);
                n.Add(cara);
                uv.Add(Vector2.zero);
                c.Add(new Color32(0, 0, 0, 255));
                foreach (Vector3 p in dentro)
                {
                    v.Add(p);
                    n.Add(cara);
                    uv.Add(Vector2.zero);
                    c.Add(new Color32(0, 0, 0, 255));
                }
                for (int i = 0; i < m; i++)
                {
                    Tri(k, k + 1 + i, k + 2 + i);
                    if (fuera < 0) continue;
                    Tri(fuera + i, fuera + i + 1, k + 1 + i);
                    Tri(fuera + i + 1, k + 2 + i, k + 1 + i);
                }
            }

            /// <summary>Tubo que sigue una curva suave por los puntos dados.</summary>
            public void Curva(float r, int lados, params Vector3[] p)
            {
                List<Vector3> c = new List<Vector3>();
                for (int i = 0; i + 1 < p.Length; i++)
                    for (int k = 0; k < 5; k++) c.Add(Pasa(p, i, k / 5f));
                c.Add(p[p.Length - 1]);
                Vector3[][] f = new Vector3[c.Count][];
                Vector3 x = Vector3.zero, y;
                for (int i = 0; i < c.Count; i++)
                {
                    Vector3 d = (c[Mathf.Min(c.Count - 1, i + 1)] - c[Mathf.Max(0, i - 1)]).normalized;
                    if (i == 0) Ejes(d, out x, out y);
                    x = (x - d * Vector3.Dot(x, d)).normalized;
                    y = Vector3.Cross(d, x);
                    f[i] = new Vector3[lados + 1];
                    for (int k = 0; k <= lados; k++)
                    {
                        float g = k % lados * Mathf.PI * 2f / lados;
                        f[i][k] = c[i] + (x * Mathf.Cos(g) + y * Mathf.Sin(g)) * r;
                    }
                }
                Tela(f, false);
                Tapa(f[0], c[0], c[0] - c[1]);
                Tapa(f[f.Length - 1], c[c.Count - 1], c[c.Count - 1] - c[c.Count - 2]);
            }

            public static Vector3 Pasa(Vector3[] p, int i, float t)
            {
                Vector3 a = p[Mathf.Max(0, i - 1)], b = p[i], c = p[i + 1], d = p[Mathf.Min(p.Length - 1, i + 2)];
                return b + 0.5f * t * (c - a + t * (2f * a - 5f * b + 4f * c - d + t * (3f * (b - c) + d - a)));
            }

            public void Caja(Vector3 c, Vector3 s, float cabeceo = 0f, float guinada = 0f)
            {
                Quaternion q = Quaternion.Euler(cabeceo, guinada, 0f);
                foreach (Vector3 d in new[] { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back })
                {
                    Vector3 a = d.y != 0f ? Vector3.right : Vector3.up, b = Vector3.Cross(d, a);
                    Vector3[] e = new Vector3[5];
                    for (int i = 0; i < 5; i++) e[i] = c + q * Vector3.Scale(s * 0.5f, d + a * (i % 4 == 0 || i == 3 ? -1f : 1f) + b * (i % 4 < 2 ? -1f : 1f));
                    Tapa(e, c + q * Vector3.Scale(s * 0.5f, d), q * d);
                }
            }

            /// <summary>Aro con el eje a lo ancho (x), o un arco suyo: neumáticos, llantas y guardabarros.</summary>
            public void Aro(Vector3 c, float radio, float ancho, float grueso, int vueltas = 28, int lados = 8, float desde = 0f, float arco = 360f)
            {
                Vector3[][] f = new Vector3[vueltas + 1][];
                for (int i = 0; i <= vueltas; i++)
                {
                    float g = (desde + arco * i / vueltas) * Mathf.Deg2Rad;
                    Vector3 o = new Vector3(0f, Mathf.Sin(g), Mathf.Cos(g));
                    f[i] = new Vector3[lados + 1];
                    for (int k = 0; k <= lados; k++)
                    {
                        float h = k % lados * Mathf.PI * 2f / lados;
                        f[i][k] = c + o * (radio + Mathf.Sin(h) * grueso) + Vector3.right * (Mathf.Cos(h) * ancho);
                    }
                }
                Tela(f, false);
            }

            /// <summary>Casco por secciones: z, medio ancho, bajo, alto y lo cuadrado que es (2 redondo, 6 casi caja).</summary>
            public void Casco(float cuadrado, bool tapas, params float[] s)
            {
                const int lados = 24;
                Vector3[][] f = new Vector3[s.Length / 4][];
                for (int i = 0; i < f.Length; i++)
                {
                    float z = s[i * 4], w = s[i * 4 + 1], y0 = s[i * 4 + 2], y1 = s[i * 4 + 3];
                    f[i] = new Vector3[lados + 1];
                    for (int k = 0; k <= lados; k++)
                    {
                        float g = k % lados * Mathf.PI * 2f / lados, c = Mathf.Cos(g), e = Mathf.Sin(g), p = 2f / cuadrado;
                        f[i][k] = new Vector3(Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), p) * w, (y0 + y1) / 2f + Mathf.Sign(e) * Mathf.Pow(Mathf.Abs(e), p) * (y1 - y0) / 2f, z);
                    }
                }
                Tela(f, false);
                if (!tapas) return;
                Tapa(f[0], new Vector3(0f, (s[2] + s[3]) / 2f, s[0]), Vector3.back);
                int u = s.Length - 4;
                Tapa(f[f.Length - 1], new Vector3(0f, (s[u + 2] + s[u + 3]) / 2f, s[u]), Vector3.forward);
            }

            /// <summary>Chapa curvada a lo largo de z: pares (z, y) y de qué x a qué x, con la caída del borde de fuera.</summary>
            public void Chapa(float x0, float x1, float caida, params float[] zy)
            {
                Vector3[] p = new Vector3[zy.Length / 2];
                for (int i = 0; i < p.Length; i++) p[i] = new Vector3(0f, zy[i * 2 + 1], zy[i * 2]);
                List<Vector3[]> f = new List<Vector3[]>();
                for (int i = 0; i + 1 < p.Length; i++)
                    for (int k = 0; k < 4; k++) f.Add(Tira(Pasa(p, i, k / 4f), x0, x1, caida));
                f.Add(Tira(p[p.Length - 1], x0, x1, caida));
                Tela(f.ToArray(), true);
            }

            private static Vector3[] Tira(Vector3 c, float x0, float x1, float caida)
            {
                Vector3[] r = new Vector3[7];
                for (int k = 0; k < 7; k++)
                {
                    float u = k / 6f;
                    r[k] = c + new Vector3(Mathf.Lerp(x0, x1, u), -caida * Mathf.Pow(Mathf.Abs(u * 2f - 1f), 3f), 0f);
                }
                return r;
            }

            /// <summary>Costado de la carrocería: sigue una planta (x, z) de un lado a otro, algo abombado, con canto arriba.</summary>
            public void Costado(float y0, float y1, float abombado, float canto, params float[] xz)
            {
                List<Vector3> planta = new List<Vector3>();
                Vector3[] p = new Vector3[xz.Length / 2];
                for (int i = 0; i < p.Length; i++) p[i] = new Vector3(xz[i * 2], 0f, xz[i * 2 + 1]);
                for (int i = 0; i + 1 < p.Length; i++)
                    for (int k = 0; k < 5; k++) planta.Add(Pasa(p, i, k / 5f));
                planta.Add(p[p.Length - 1]);
                Vector3 medio = Vector3.zero;
                foreach (Vector3 q in planta) medio += q / planta.Count;
                Vector3[][] f = new Vector3[7][];
                for (int j = 0; j < 7; j++)
                {
                    float u = j / 6f;
                    f[j] = new Vector3[planta.Count];
                    for (int i = 0; i < planta.Count; i++)
                        f[j][i] = planta[i] + (planta[i] - medio).normalized * (abombado * Mathf.Sin(u * Mathf.PI * 0.85f)) + Vector3.up * Mathf.Lerp(y0, y1, u);
                }
                Tela(f, true);
                Curva(canto, 6, System.Array.ConvertAll(p, q => q + (q - medio).normalized * (abombado * Mathf.Sin(Mathf.PI * 0.85f)) + Vector3.up * y1));
            }

            private static readonly Vector3[] Rayos = Reparte(22);

            private static Vector3[] Reparte(int cuantos)
            {
                Vector3[] r = new Vector3[cuantos];
                for (int i = 0; i < cuantos; i++)
                {
                    float y = 1f - 2f * (i + 0.5f) / cuantos, a = i * 2.39996f, s = Mathf.Sqrt(1f - y * y);
                    r[i] = new Vector3(Mathf.Cos(a) * s, y, Mathf.Sin(a) * s);
                }
                return r;
            }

            /// <summary>Cuánto tapa la propia pieza el cielo de cada punto, con una rejilla de cubos: bajos, ejes y rincones salen oscuros.</summary>
            private void Rincones()
            {
                Vector3 min = v[0], max = v[0];
                foreach (Vector3 p in v) { min = Vector3.Min(min, p); max = Vector3.Max(max, p); }
                Vector3 mide = max - min;
                float lado = Mathf.Max(0.02f, Mathf.Max(mide.x, Mathf.Max(mide.y, mide.z)) / 52f);
                int nx = (int)(mide.x / lado) + 2, ny = (int)(mide.y / lado) + 2, nz = (int)(mide.z / lado) + 2;
                bool[] lleno = new bool[nx * ny * nz];
                foreach (List<int> l in t.Values)
                    for (int i = 0; i < l.Count; i += 3)
                    {
                        Vector3 a = v[l[i]] - min, b = v[l[i + 1]] - v[l[i]], e = v[l[i + 2]] - v[l[i]];
                        int pasos = Mathf.Clamp((int)(Mathf.Max(b.magnitude, e.magnitude) / lado * 1.6f) + 1, 1, 110);
                        for (int q = 0; q <= pasos; q++)
                            for (int w = 0; w + q <= pasos; w++)
                            {
                                Vector3 p = (a + b * (q / (float)pasos) + e * (w / (float)pasos)) / lado;
                                lleno[((int)p.x * ny + (int)p.y) * nz + (int)p.z] = true;
                            }
                    }
                for (int i = 0; i < v.Count; i++)
                {
                    Vector3 o = (v[i] - min) / lado + n[i] * 1.8f;
                    float total = 0f, tapa = 0f;
                    foreach (Vector3 r in Rayos)
                    {
                        float peso = Vector3.Dot(r, n[i]);
                        if (peso < 0.2f) continue;
                        total += peso;
                        for (int k = 1; k <= 9; k++)
                        {
                            Vector3 p = o + r * k;
                            if (p.x < 0f || p.y < 0f || p.z < 0f || p.x >= nx || p.y >= ny || p.z >= nz) break;
                            if (!lleno[((int)p.x * ny + (int)p.y) * nz + (int)p.z]) continue;
                            tapa += peso * (1f - k * 0.07f);
                            break;
                        }
                    }
                    Color32 s = c[i];
                    s.g = (byte)(255f * Mathf.Clamp01(tapa / Mathf.Max(0.01f, total)));
                    c[i] = s;
                }
            }

            public Mesh Malla(string nombre, out int[] materiales)
            {
                if (v.Count > 0) Rincones();
                Mesh m = new Mesh { name = nombre };
                m.SetVertices(v);
                m.SetNormals(n);
                m.SetUVs(0, uv);
                m.SetColors(c);
                if (v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                m.subMeshCount = t.Count;
                materiales = new int[t.Count];
                int k = 0;
                foreach (KeyValuePair<int, List<int>> p in t)
                {
                    materiales[k] = p.Key;
                    m.SetTriangles(p.Value, k++);
                }
                m.RecalculateBounds();
                m.UploadMeshData(true);
                return m;
            }
        }

        private const int Pintura = 0, Negro = 1, Goma = 2, Cromo = 3, Cuero = 4, Capota = 5, AceroLigero = 6, Faro = 7, Tablero = 8, Madera = 9,
            AvionVerde = 10, AvionVientre = 11, TanqueVerde = 12, Vidrio = 13, Encalado = 14, Bermellon = 15, Cadena = 16, Oxido = 17, TorreVerde = 18;
        private Material[,] ligeroMateriales;

        private Material MaterialLigero(int cual, int bando)
        {
            if (ligeroMateriales == null) ligeroMateriales = new Material[19, 2];
            if (ligeroMateriales[cual, bando] != null) return ligeroMateriales[cual, bando];
            Color[] c =
            {
                bando == 0 ? new Color(0.21f, 0.25f, 0.18f) : new Color(0.33f, 0.31f, 0.25f), new Color(0.05f, 0.05f, 0.055f), new Color(0.075f, 0.072f, 0.07f), new Color(0.62f, 0.61f, 0.58f),
                new Color(0.26f, 0.15f, 0.085f), new Color(0.36f, 0.33f, 0.25f), new Color(0.2f, 0.19f, 0.18f), new Color(0.5f, 0.5f, 0.46f), new Color(0.3f, 0.19f, 0.1f),
                new Color(0.36f, 0.27f, 0.17f), new Color(0.15f, 0.185f, 0.11f), new Color(0.47f, 0.57f, 0.62f), new Color(0.2f, 0.225f, 0.135f), new Color(0.12f, 0.15f, 0.17f),
                new Color(0.82f, 0.8f, 0.74f), new Color(0.33f, 0.085f, 0.065f), new Color(0.15f, 0.13f, 0.115f), new Color(0.24f, 0.13f, 0.08f), new Color(0.2f, 0.225f, 0.135f)
            };
            float[] brillo = { 0.5f, 0.55f, 0.12f, 0.72f, 0.38f, 0.05f, 0.35f, 0.85f, 0.4f, 0.08f, 0.38f, 0.38f, 0.28f, 0.92f, 0.08f, 0.25f, 0.4f, 0.1f, 0.3f }, metal = { 0.05f, 0.1f, 0f, 0.75f, 0f, 0f, 0.5f, 0.8f, 0f, 0f, 0f, 0f, 0.05f, 0.2f, 0f, 0f, 0.55f, 0.1f, 0.05f };
            Shader chapa = Resources.Load<Shader>("Grafica/Chapa");
            Material m = new Material(chapa != null && chapa.isSupported ? chapa : Base().shader) { color = c[cual], enableInstancing = true };
            m.SetTexture("_Ruido", Resources.Load<Texture2D>("Acabados/ruido"));
            // Solo se desconcha lo pintado, y lo que vuela no lleva barro.
            m.SetFloat("_Desgaste", cual == Pintura || cual == AvionVerde || cual == AvionVientre || cual == TanqueVerde || cual == TorreVerde || cual == Bermellon || cual == Encalado ? 1f : 0f);
            m.SetTexture("_Chapa", Resources.Load<Texture2D>("Foto/n_chapa"));
            m.SetTexture("_Marcas", Resources.Load<Texture2D>("Foto/m_chapa"));
            m.SetFloat("_Bollos", cual == Vidrio || cual == Faro || cual == Cromo ? 0f : cual == TanqueVerde || cual == TorreVerde ? 0.45f : cual == Cuero || cual == Capota ? 0.9f : 0.6f);
            m.SetFloat("_Polvo", cual == Vidrio || cual == Faro || cual == Cromo ? 0.25f : 1f);
            m.SetFloat("_Barro", cual == TanqueVerde || cual == Cadena || cual == Pintura || cual == Goma ? 0.5f : 0f);
            m.SetFloat("_Glossiness", brillo[cual]);
            m.SetFloat("_Metallic", metal[cual]);
            return ligeroMateriales[cual, bando] = m;
        }

        private readonly Dictionary<string, Mesh> ligeroMallas = new Dictionary<string, Mesh>();
        private readonly Dictionary<string, int[]> ligeroTrozos = new Dictionary<string, int[]>();

        private Transform PiezaLigera(string nombre, Transform padre, Vector3 en, int bando, System.Action<Chapista> hacer)
        {
            Mesh malla;
            if (!ligeroMallas.TryGetValue(nombre, out malla) || malla == null)
            {
                Chapista t = new Chapista();
                hacer(t);
                int[] trozos;
                ligeroMallas[nombre] = malla = t.Malla(nombre, out trozos);
                ligeroTrozos[nombre] = trozos;
            }
            GameObject g = new GameObject(nombre);
            g.transform.SetParent(padre, false);
            g.transform.localPosition = en;
            g.AddComponent<MeshFilter>().sharedMesh = malla;
            int[] de = ligeroTrozos[nombre];
            Material[] m = new Material[de.Length];
            for (int i = 0; i < m.Length; i++) m[i] = MaterialLigero(de[i], bando);
            g.AddComponent<MeshRenderer>().sharedMaterials = m;
            return g.transform;
        }

        private static Vector3 P(float x, float y, float z) { return new Vector3(x, y, z); }

        private TruckFigure BuildLigero(Vehicle v)
        {
            TruckFigure t = new TruckFigure { Clase = v.Model, WheelR = v.Model == VehicleModel.Truck ? CamionRueda : v.Model == VehicleModel.Car ? 0.36f : v.Model == VehicleModel.Motorcycle ? 0.33f : 0.34f };
            GameObject go = new GameObject(v.Model.Key + " " + v.Id);
            go.transform.SetParent(root.transform, false);
            t.Root = go.transform;
            int b = v.Side & 1;
            if (v.Model == VehicleModel.Truck) Camion(t, b, v.Id % 2 == 0);
            else if (v.Model == VehicleModel.Car) Coche(t, b);
            else if (v.Model == VehicleModel.Motorcycle) Moto(t, b);
            else if (v.Model == VehicleModel.Tank) Tanque(t, b);
            else if (v.Model == VehicleModel.Plane) Avion(t, b);
            else if (v.Model == VehicleModel.ArmouredCar) Blindado(t, b);
            else if (v.Model == VehicleModel.AntiTank) CanonAntitanque(t);
            else if (v.Model.Fixed) CanonDePosicion(t);
            else Bici(t, b);
            // Muy lejos no se ve: que no se dibuje.
            LODGroup lod = go.AddComponent<LODGroup>();
            lod.SetLODs(new[] { new LOD(v.Model.Flies ? 0.003f : v.Model.Small ? 0.012f : 0.008f, go.GetComponentsInChildren<Renderer>()) });
            lod.RecalculateBounds();
            return t;
        }

        // ---- coche -------------------------------------------------------

        private void Coche(TruckFigure t, int bando)
        {
            PiezaLigera("Coche carrocería", t.Root, Vector3.zero, bando, CocheCuerpo);
            t.Volante = PiezaLigera("Coche volante", t.Root, P(-0.36f, 1.06f, 0.36f), bando, k =>
            {
                k.De = Negro;
                Vector3[] aro = new Vector3[17];
                for (int i = 0; i < 17; i++) aro[i] = P(Mathf.Cos(i * Mathf.PI / 8f) * 0.19f, Mathf.Sin(i * Mathf.PI / 8f) * 0.19f, 0f);
                k.Curva(0.013f, 6, aro);
                k.De = Cromo;
                for (int i = 0; i < 3; i++) k.Tubo(Vector3.zero, P(Mathf.Sin(i * 2.094f) * 0.19f, Mathf.Cos(i * 2.094f) * 0.19f, 0f), 0.009f, 0.007f, 6);
                k.De = Negro;
                k.Tubo(P(0f, 0f, 0.02f), P(0f, 0f, -0.025f), 0.035f, 0.03f, 12, true);
            });
            t.Volante.localRotation = Quaternion.Euler(28f, 0f, 0f);
            t.VolanteReposo = t.Volante.localRotation;
            List<Transform> giran = new List<Transform>(), doblan = new List<Transform>();
            foreach (int lado in new[] { -1, 1 })
                foreach (float z in new[] { 1.40f, -1.25f })
                {
                    Transform eje = Pivot("Eje", t.Root, P(lado * 0.71f, 0.36f, z));
                    giran.Add(PiezaLigera("Coche rueda", eje, Vector3.zero, bando, k => CocheRueda(k)));
                    if (z > 0f) doblan.Add(eje);
                }
            t.Spinning = giran.ToArray();
            t.Steered = doblan.ToArray();
        }

        private static void CocheRueda(Chapista k)
        {
            k.De = Goma;
            k.Aro(Vector3.zero, 0.30f, 0.068f, 0.06f, 36, 10);
            k.De = Pintura;
            k.Aro(Vector3.zero, 0.235f, 0.05f, 0.018f, 36, 6);
            for (int i = 0; i < 12; i++)
            {
                float g = i * Mathf.PI / 6f;
                Vector3 o = P(0f, Mathf.Sin(g), Mathf.Cos(g));
                k.Tubo(o * 0.05f, o * 0.23f, 0.02f, 0.013f, 6);
            }
            k.De = AceroLigero;
            k.Tubo(P(-0.05f, 0f, 0f), P(0.05f, 0f, 0f), 0.075f, 0.075f, 16, true);
            k.De = Cromo;
            k.Tubo(P(-0.075f, 0f, 0f), P(0.075f, 0f, 0f), 0.042f, 0.042f, 14, true);
        }

        private static void CocheCuerpo(Chapista k)
        {
            // Bastidor y ejes.
            k.De = Negro;
            foreach (int s in new[] { -1, 1 })
            {
                k.Caja(P(s * 0.42f, 0.42f, 0.0f), P(0.07f, 0.12f, 3.75f));
                foreach (float z in new[] { 1.40f, -1.25f })
                    k.Curva(0.02f, 6, P(s * 0.42f, 0.44f, z - 0.42f), P(s * 0.42f, 0.36f, z), P(s * 0.42f, 0.44f, z + 0.42f));
            }
            k.Tubo(P(-0.7f, 0.36f, 1.40f), P(0.7f, 0.36f, 1.40f), 0.03f, 0.03f);
            k.Tubo(P(-0.7f, 0.36f, -1.25f), P(0.7f, 0.36f, -1.25f), 0.045f, 0.045f);
            k.Tubo(P(-0.13f, 0.36f, -1.25f), P(0.13f, 0.36f, -1.25f), 0.12f, 0.12f, 14, true);
            // Aletas y estribos de una pieza, como entonces.
            foreach (int s in new[] { -1, 1 })
            {
                float x0 = s * 0.56f, x1 = s * 0.85f;
                k.De = Negro;
                k.Chapa(x0, x1, 0.05f, 1.92f, 0.44f, 1.88f, 0.60f, 1.72f, 0.77f, 1.46f, 0.84f, 1.18f, 0.80f, 0.95f, 0.64f, 0.76f, 0.46f, 0.60f, 0.385f);
                k.Chapa(x0, x1, 0.05f, -0.52f, 0.385f, -0.68f, 0.46f, -0.82f, 0.64f, -1.02f, 0.79f, -1.26f, 0.83f, -1.50f, 0.77f, -1.68f, 0.60f, -1.76f, 0.42f);
                k.Caja(P(s * 0.71f, 0.38f, 0.04f), P(0.27f, 0.03f, 1.14f));
                k.De = Goma;
                for (int i = 0; i < 4; i++) k.Caja(P(s * (0.62f + i * 0.06f), 0.4f, 0.04f), P(0.025f, 0.012f, 1.06f));
                // Faldón entre bastidor y estribo.
                k.De = Negro;
                k.Caja(P(s * 0.575f, 0.47f, 0.04f), P(0.02f, 0.18f, 1.2f));
            }
            // Capó, salpicadero y radiador.
            k.De = Pintura;
            k.Casco(4.5f, false, 0.50f, 0.64f, 0.46f, 1.10f, 0.72f, 0.58f, 0.48f, 1.09f, 1.10f, 0.47f, 0.50f, 1.05f, 1.72f, 0.345f, 0.52f, 1.02f);
            k.De = Negro;
            foreach (int s in new[] { -1, 1 })
                for (int i = 0; i < 9; i++)
                {
                    float z = 0.98f + i * 0.07f, w = Mathf.Lerp(0.505f, 0.362f, (z - 0.92f) / 0.8f);
                    k.Caja(P(s * (w + 0.002f), 0.76f, z), P(0.012f, 0.24f, 0.022f), 0f, s * 12f);
                }
            k.De = Cromo;
            k.Casco(5f, true, 1.71f, 0.36f, 0.47f, 1.045f, 1.80f, 0.36f, 0.47f, 1.045f);
            k.Tubo(P(0f, 1.04f, 1.755f), P(0f, 1.10f, 1.755f), 0.03f, 0.022f, 12, true);
            k.De = Negro;
            k.Caja(P(0f, 0.755f, 1.803f), P(0.6f, 0.47f, 0.01f));
            k.De = AceroLigero;
            for (int i = 0; i < 21; i++) k.Caja(P(-0.28f + i * 0.028f, 0.755f, 1.812f), P(0.007f, 0.46f, 0.012f));
            k.De = Tablero;
            k.Casco(4.5f, true, 0.47f, 0.60f, 0.72f, 1.07f, 0.52f, 0.62f, 0.72f, 1.085f);
            k.De = Cromo;
            for (int i = 0; i < 3; i++) k.Tubo(P(-0.12f + i * 0.14f, 0.95f, 0.475f), P(-0.12f + i * 0.14f, 0.95f, 0.455f), 0.05f, 0.05f, 16, true);
            // Caja abierta: costados abombados, puertas y suelo.
            k.De = Pintura;
            k.Costado(0.46f, 1.06f, 0.045f, 0.022f, -0.62f, 0.52f, -0.70f, 0.10f, -0.72f, -0.45f, -0.71f, -1.05f, -0.62f, -1.48f, -0.36f, -1.68f, 0f, -1.71f, 0.36f, -1.68f, 0.62f, -1.48f, 0.71f, -1.05f, 0.72f, -0.45f, 0.70f, 0.10f, 0.62f, 0.52f);
            k.De = Negro;
            k.Caja(P(0f, 0.45f, -0.55f), P(1.36f, 0.03f, 2.2f));
            foreach (int s in new[] { -1, 1 })
            {
                foreach (float z in new[] { 0.33f, -0.33f, -0.42f, -1.0f })
                    k.Curva(0.005f, 4, P(s * 0.715f, 0.50f, z), P(s * (z < -0.9f ? 0.752f : 0.757f), 0.72f, z), P(s * (z > 0.2f ? 0.705f : 0.742f), 1.04f, z));
                k.De = Cromo;
                foreach (float z in new[] { -0.24f, -0.92f }) k.Tubo(P(s * 0.775f, 0.90f, z - 0.05f), P(s * 0.775f, 0.90f, z + 0.05f), 0.01f, 0.01f, 6, true);
                k.De = Negro;
            }
            // Asientos: banqueta y respaldo con costuras.
            foreach (float z in new[] { 0.0f, -0.92f })
            {
                k.De = Cuero;
                k.Casco(5f, true, z - 0.27f, 0.61f, 0.52f, 0.76f, z - 0.2f, 0.63f, 0.5f, 0.80f, z + 0.2f, 0.63f, 0.5f, 0.80f, z + 0.25f, 0.61f, 0.53f, 0.76f);
                for (int i = 0; i < 8; i++) k.Curva(0.045f, 8, P(-0.55f + i * 0.157f, 0.76f, z - 0.24f), P(-0.55f + i * 0.157f, 0.98f, z - 0.30f), P(-0.55f + i * 0.157f, 1.13f, z - 0.36f));
                k.De = Pintura;
                k.Caja(P(0f, 0.9f, z - 0.37f), P(1.24f, 0.5f, 0.03f), -14f);
            }
            // Capota plegada y sus correas.
            k.De = Capota;
            k.Curva(0.085f, 10, P(-0.70f, 1.10f, -1.18f), P(-0.62f, 1.13f, -1.56f), P(-0.3f, 1.14f, -1.75f), P(0.3f, 1.14f, -1.75f), P(0.62f, 1.13f, -1.56f), P(0.70f, 1.10f, -1.18f));
            k.Curva(0.06f, 10, P(-0.66f, 1.21f, -1.22f), P(-0.58f, 1.24f, -1.55f), P(-0.28f, 1.25f, -1.71f), P(0.28f, 1.25f, -1.71f), P(0.58f, 1.24f, -1.55f), P(0.66f, 1.21f, -1.22f));
            // Parabrisas: solo el marco y su barra; la luna, abatida.
            k.De = Cromo;
            k.Curva(0.013f, 6, P(-0.60f, 1.08f, 0.55f), P(-0.60f, 1.30f, 0.50f), P(-0.575f, 1.46f, 0.465f), P(-0.4f, 1.475f, 0.46f), P(0.4f, 1.475f, 0.46f), P(0.575f, 1.46f, 0.465f), P(0.60f, 1.30f, 0.50f), P(0.60f, 1.08f, 0.55f));
            k.Tubo(P(-0.6f, 1.27f, 0.506f), P(0.6f, 1.27f, 0.506f), 0.008f, 0.008f, 6);
            // Faros sobre su barra, parachoques, matrícula y piloto.
            k.Curva(0.014f, 6, P(-0.62f, 0.80f, 1.70f), P(-0.3f, 0.86f, 1.86f), P(0.3f, 0.86f, 1.86f), P(0.62f, 0.80f, 1.70f));
            foreach (int s in new[] { -1, 1 })
            {
                k.De = Cromo;
                Vector3 f = P(s * 0.47f, 0.93f, 1.80f);
                k.Tubo(f + P(0f, 0f, -0.13f), f + P(0f, 0f, -0.07f), 0.035f, 0.085f, 18, true);
                k.Tubo(f + P(0f, 0f, -0.07f), f + P(0f, 0f, 0.04f), 0.085f, 0.11f, 18);
                k.Tubo(f + P(0f, 0f, 0.035f), f + P(0f, 0f, 0.055f), 0.115f, 0.112f, 18);
                k.De = Faro;
                k.Tubo(f + P(0f, 0f, 0.03f), f + P(0f, 0f, 0.05f), 0.104f, 0.104f, 18, true);
                k.De = Cromo;
                foreach (float y in new[] { 0.46f, 0.54f })
                {
                    k.Curva(0.018f, 6, P(0f, y, 2.09f), P(s * 0.45f, y, 2.08f), P(s * 0.80f, y, 1.99f));
                    if (y < 0.5f) k.Tubo(P(s * 0.42f, 0.5f, 1.85f), P(s * 0.42f, 0.5f, 2.08f), 0.02f, 0.02f, 6);
                }
            }
            k.De = AceroLigero;
            k.Tubo(P(-0.55f, 0.62f, -1.79f), P(-0.55f, 0.62f, -1.85f), 0.04f, 0.04f, 10, true);
            // Rueda de repuesto detrás.
            k.De = Goma;
            Vector3[] rueda = new Vector3[25];
            for (int i = 0; i < 25; i++) rueda[i] = P(Mathf.Cos(i * Mathf.PI / 12f) * 0.29f, 0.80f + Mathf.Sin(i * Mathf.PI / 12f) * 0.29f, -1.90f);
            k.Curva(0.065f, 10, rueda);
            k.De = Pintura;
            k.Tubo(P(0f, 0.80f, -1.83f), P(0f, 0.80f, -1.93f), 0.24f, 0.23f, 24, true);
            k.De = Cromo;
            k.Tubo(P(0f, 0.80f, -1.92f), P(0f, 0.80f, -1.96f), 0.07f, 0.06f, 16, true);
            // Escape.
            k.De = AceroLigero;
            k.Tubo(P(0.3f, 0.33f, 0.9f), P(0.3f, 0.30f, -1.9f), 0.022f, 0.022f, 8, true);
            k.Tubo(P(0.3f, 0.31f, -0.3f), P(0.3f, 0.31f, -0.9f), 0.06f, 0.06f, 12, true);
        }

        // ---- ruedas de radios ----------------------------------------------

        private static void RuedaRadios(Chapista k, float radio, float goma, int radios, float buje)
        {
            k.De = Goma;
            k.Aro(Vector3.zero, radio - goma, goma, goma, 40, 8);
            k.De = Cromo;
            k.Aro(Vector3.zero, radio - goma * 2f - 0.004f, goma * 0.75f, 0.008f, 40, 6);
            float llanta = radio - goma * 2f - 0.006f;
            for (int i = 0; i < radios; i++)
            {
                float g = i * Mathf.PI * 2f / radios, h = g + (i % 4 < 2 ? 0.35f : -0.35f), x = i % 2 == 0 ? buje : -buje;
                k.Tubo(P(x, Mathf.Sin(h) * 0.03f, Mathf.Cos(h) * 0.03f), P(0f, Mathf.Sin(g) * llanta, Mathf.Cos(g) * llanta), 0.0022f, 0.0022f, 4);
            }
            k.De = AceroLigero;
            k.Tubo(P(-buje * 1.25f, 0f, 0f), P(buje * 1.25f, 0f, 0f), 0.03f, 0.03f, 12, true);
        }

        // ---- motocicleta ----------------------------------------------------

        private void Moto(TruckFigure t, int bando)
        {
            const float r = 0.33f, delante = 0.70f, detras = -0.68f;
            t.Cuerpo = Pivot("Inclinación", t.Root, Vector3.zero);
            PiezaLigera("Moto cuadro", t.Cuerpo, Vector3.zero, bando, MotoCuadro);
            // La dirección gira sobre la pipa, que va echada hacia atrás.
            Transform pipa = Pivot("Pipa", t.Cuerpo, P(0f, 0.86f, 0.44f));
            pipa.localRotation = Quaternion.Euler(-26f, 0f, 0f);
            Transform gira = Pivot("Dirección", pipa, Vector3.zero);
            Quaternion endereza = Quaternion.Euler(26f, 0f, 0f);
            Transform recto = Pivot("Horquilla", gira, Vector3.zero);
            recto.localRotation = endereza;
            PiezaLigera("Moto horquilla", recto, P(0f, -0.86f, -0.44f), bando, k =>
            {
                foreach (int s in new[] { -1, 1 })
                {
                    k.De = Negro;
                    k.Curva(0.013f, 6, P(s * 0.05f, 0.90f, 0.42f), P(s * 0.065f, 0.62f, 0.565f), P(s * 0.065f, r, delante));
                    k.Tubo(P(s * 0.05f, 0.88f, 0.48f), P(s * 0.062f, 0.50f, 0.66f), 0.009f, 0.009f, 6);
                    k.Tubo(P(s * 0.062f, 0.50f, 0.66f), P(s * 0.065f, r, delante), 0.009f, 0.009f, 6);
                    k.De = Cromo;
                    // Manillar ancho y recogido hacia atrás.
                    k.Curva(0.011f, 8, P(0f, 0.985f, 0.41f), P(s * 0.12f, 1.00f, 0.42f), P(s * 0.27f, 1.01f, 0.33f), P(s * 0.36f, 0.99f, 0.20f));
                    k.De = Goma;
                    k.Tubo(P(s * 0.325f, 0.998f, 0.255f), P(s * 0.375f, 0.986f, 0.175f), 0.017f, 0.017f, 8, true);
                    k.De = Cromo;
                    k.Tubo(P(s * 0.30f, 1.0f, 0.32f), P(s * 0.37f, 0.975f, 0.24f), 0.005f, 0.005f, 5);
                }
                k.De = AceroLigero;
                Vector3[] muelle = new Vector3[33];
                for (int i = 0; i < 33; i++) muelle[i] = P(Mathf.Cos(i * 0.9f) * 0.028f, 0.70f + i * 0.0055f, 0.555f - i * 0.0026f + Mathf.Sin(i * 0.9f) * 0.028f);
                k.Curva(0.005f, 5, muelle);
                k.De = Pintura;
                k.Aro(P(0f, r, delante), r + 0.03f, 0.065f, 0.012f, 26, 8, 8f, 165f);
                k.De = Negro;
                k.Tubo(P(0f, 0.86f, 0.52f), P(0f, 0.86f, 0.62f), 0.05f, 0.085f, 18, true);
                k.De = Cromo;
                k.Tubo(P(0f, 0.86f, 0.62f), P(0f, 0.86f, 0.64f), 0.09f, 0.088f, 18);
                k.De = Faro;
                k.Tubo(P(0f, 0.86f, 0.615f), P(0f, 0.86f, 0.632f), 0.08f, 0.08f, 18, true);
            });
            Transform d = PiezaLigera("Moto rueda", recto, P(0f, r - 0.86f, delante - 0.44f), bando, k => RuedaRadios(k, r, 0.04f, 32, 0.045f));
            Transform a = PiezaLigera("Moto rueda", t.Cuerpo, P(0f, r, detras), bando, k => RuedaRadios(k, r, 0.04f, 32, 0.045f));
            t.Spinning = new[] { d, a };
            t.Steered = new[] { gira };
        }

        private static void MotoCuadro(Chapista k)
        {
            Vector3 pipa = P(0f, 0.86f, 0.44f), bajo = P(0f, 0.27f, 0.20f), pedal = P(0f, 0.25f, -0.18f), sillin = P(0f, 0.70f, -0.22f), eje = P(0f, 0.33f, -0.68f);
            k.De = Negro;
            k.Tubo(pipa + P(0f, 0.09f, -0.045f), pipa - P(0f, 0.10f, -0.05f), 0.028f, 0.028f, 10, true);
            k.Curva(0.017f, 8, pipa - P(0f, 0.06f, 0f), P(0f, 0.55f, 0.36f), bajo, pedal);
            k.Tubo(pipa, sillin, 0.017f, 0.017f);
            k.Tubo(sillin, pedal, 0.017f, 0.017f);
            foreach (int s in new[] { -1, 1 })
            {
                k.Curva(0.011f, 6, sillin, P(s * 0.075f, 0.56f, -0.42f), P(s * 0.08f, 0.33f, -0.68f));
                k.Curva(0.011f, 6, pedal, P(s * 0.075f, 0.27f, -0.38f), P(s * 0.08f, 0.33f, -0.68f));
                // Estriberas con su goma.
                k.De = Goma;
                k.Tubo(P(s * 0.12f, 0.29f, 0.02f), P(s * 0.25f, 0.29f, 0.02f), 0.015f, 0.015f, 8, true);
                k.Tubo(P(s * 0.10f, 0.34f, -0.52f), P(s * 0.20f, 0.34f, -0.52f), 0.013f, 0.013f, 8, true);
                k.De = Negro;
                k.Tubo(P(s * 0.02f, 0.27f, 0.02f), P(s * 0.14f, 0.29f, 0.02f), 0.01f, 0.01f, 6);
                k.Tubo(P(s * 0.075f, 0.42f, -0.52f), P(s * 0.12f, 0.34f, -0.52f), 0.008f, 0.008f, 6);
            }
            // Depósito en gota, con las rodilleras.
            k.De = Pintura;
            k.Casco(2.6f, false, -0.16f, 0.015f, 0.73f, 0.76f, -0.12f, 0.07f, 0.68f, 0.82f, 0.02f, 0.115f, 0.66f, 0.89f, 0.18f, 0.13f, 0.67f, 0.92f, 0.31f, 0.11f, 0.70f, 0.92f, 0.39f, 0.055f, 0.76f, 0.89f, 0.41f, 0.01f, 0.81f, 0.84f);
            k.De = Goma;
            foreach (int s in new[] { -1, 1 }) k.Tubo(P(s * 0.105f, 0.78f, 0.03f), P(s * 0.125f, 0.78f, 0.035f), 0.065f, 0.055f, 14, true);
            k.De = Cromo;
            k.Tubo(P(0f, 0.905f, 0.20f), P(0f, 0.94f, 0.20f), 0.033f, 0.033f, 14, true);
            // Motor: cárter, cilindro con aletas, carburador y escape.
            k.De = AceroLigero;
            k.Tubo(P(-0.075f, 0.35f, 0.08f), P(0.075f, 0.35f, 0.08f), 0.125f, 0.125f, 22, true);
            k.Tubo(P(-0.07f, 0.35f, -0.13f), P(0.07f, 0.35f, -0.13f), 0.085f, 0.085f, 18, true);
            k.Tubo(P(0f, 0.45f, 0.10f), P(0f, 0.66f, 0.14f), 0.045f, 0.045f, 12);
            for (int i = 0; i < 9; i++) k.Tubo(P(0f, 0.475f + i * 0.021f, 0.105f + i * 0.004f), P(0f, 0.483f + i * 0.021f, 0.1065f + i * 0.004f), i > 5 ? 0.088f : 0.078f, i > 5 ? 0.088f : 0.078f, 18, true);
            k.Tubo(P(0f, 0.57f, 0.04f), P(0f, 0.57f, -0.08f), 0.024f, 0.03f, 10, true);
            k.De = Cromo;
            k.Curva(0.019f, 8, P(0.03f, 0.60f, 0.19f), P(0.09f, 0.56f, 0.27f), P(0.13f, 0.34f, 0.26f), P(0.135f, 0.25f, 0.02f), P(0.135f, 0.27f, -0.35f));
            k.Tubo(P(0.135f, 0.27f, -0.35f), P(0.14f, 0.30f, -0.86f), 0.04f, 0.036f, 14, true);
            // Cadena tapada, caja de herramientas y batería.
            k.De = Negro;
            k.Chapa(-0.115f, -0.085f, 0.004f, -0.12f, 0.45f, -0.4f, 0.44f, -0.74f, 0.41f, -0.79f, 0.33f, -0.74f, 0.25f, -0.4f, 0.24f, -0.12f, 0.25f);
            k.Casco(5f, true, -0.42f, 0.05f, 0.46f, 0.62f, -0.26f, 0.06f, 0.46f, 0.64f);
            // Guardabarros trasero, portabultos y sillines.
            k.De = Pintura;
            k.Aro(P(0f, 0.33f, -0.68f), 0.36f, 0.07f, 0.012f, 28, 8, 20f, 175f);
            k.De = Negro;
            foreach (int s in new[] { -1, 1 })
            {
                k.Curva(0.007f, 6, P(s * 0.08f, 0.33f, -0.68f), P(s * 0.10f, 0.55f, -0.80f), P(s * 0.10f, 0.735f, -0.88f), P(s * 0.10f, 0.735f, -0.5f), P(s * 0.03f, 0.70f, -0.36f));
                k.De = AceroLigero;
                Vector3[] muelle = new Vector3[25];
                for (int i = 0; i < 25; i++) muelle[i] = P(s * 0.075f + Mathf.Cos(i * 1.05f) * 0.018f, 0.67f + i * 0.0042f, -0.30f + Mathf.Sin(i * 1.05f) * 0.018f);
                k.Curva(0.004f, 5, muelle);
                k.De = Negro;
            }
            k.De = Cuero;
            k.Casco(2.8f, true, -0.36f, 0.09f, 0.755f, 0.80f, -0.32f, 0.145f, 0.745f, 0.825f, -0.20f, 0.14f, 0.745f, 0.815f, -0.08f, 0.07f, 0.75f, 0.81f, 0.0f, 0.035f, 0.76f, 0.80f);
            k.Casco(3.5f, true, -0.88f, 0.10f, 0.75f, 0.79f, -0.85f, 0.125f, 0.74f, 0.815f, -0.62f, 0.12f, 0.74f, 0.815f, -0.58f, 0.09f, 0.75f, 0.79f);
            // Piloto y pata de cabra.
            k.De = AceroLigero;
            k.Tubo(P(0f, 0.60f, -1.0f), P(0f, 0.60f, -1.04f), 0.028f, 0.026f, 10, true);
            k.Tubo(P(-0.05f, 0.28f, -0.10f), P(-0.17f, 0.05f, -0.06f), 0.009f, 0.009f, 6, true);
        }

        // ---- bicicleta ------------------------------------------------------

        private static readonly Vector3 Pedalier = new Vector3(0f, 0.28f, -0.10f);
        private const float Biela = 0.165f, AnchoPedal = 0.13f;

        private void Bici(TruckFigure t, int bando)
        {
            const float r = 0.34f, delante = 0.56f, detras = -0.54f;
            t.Cuerpo = Pivot("Inclinación", t.Root, Vector3.zero);
            PiezaLigera("Bici cuadro", t.Cuerpo, Vector3.zero, bando, BiciCuadro);
            Transform pipa = Pivot("Pipa", t.Cuerpo, P(0f, 0.82f, 0.36f));
            pipa.localRotation = Quaternion.Euler(-21f, 0f, 0f);
            Transform gira = Pivot("Dirección", pipa, Vector3.zero);
            Transform recto = Pivot("Horquilla", gira, Vector3.zero);
            recto.localRotation = Quaternion.Euler(21f, 0f, 0f);
            PiezaLigera("Bici horquilla", recto, P(0f, -0.82f, -0.36f), bando, k =>
            {
                foreach (int s in new[] { -1, 1 })
                {
                    k.De = Negro;
                    k.Curva(0.009f, 6, P(s * 0.02f, 0.73f, 0.395f), P(s * 0.045f, 0.68f, 0.42f), P(s * 0.047f, 0.48f, 0.49f), P(s * 0.047f, r, delante));
                    k.De = Cromo;
                    k.Curva(0.0095f, 8, P(0f, 1.0f, 0.36f), P(s * 0.08f, 1.005f, 0.38f), P(s * 0.20f, 1.03f, 0.34f), P(s * 0.265f, 1.02f, 0.20f), P(s * 0.27f, 1.01f, 0.10f));
                    k.Tubo(P(s * 0.23f, 1.0f, 0.31f), P(s * 0.262f, 0.985f, 0.17f), 0.004f, 0.004f, 5);
                    k.De = Goma;
                    k.Tubo(P(s * 0.268f, 1.014f, 0.16f), P(s * 0.27f, 1.008f, 0.07f), 0.016f, 0.016f, 8, true);
                }
                k.De = Cromo;
                k.Tubo(P(0f, 0.88f, 0.335f), P(0f, 1.0f, 0.36f), 0.012f, 0.012f, 8, true);
                k.De = Negro;
                k.Aro(P(0f, r, delante), r + 0.022f, 0.028f, 0.005f, 24, 6, 20f, 150f);
                k.Tubo(P(0f, 0.86f, 0.42f), P(0f, 0.86f, 0.47f), 0.03f, 0.045f, 14, true);
                k.De = Faro;
                k.Tubo(P(0f, 0.86f, 0.468f), P(0f, 0.86f, 0.476f), 0.04f, 0.04f, 14, true);
            });
            Transform d = PiezaLigera("Bici rueda", recto, P(0f, r - 0.82f, delante - 0.36f), bando, k => RuedaRadios(k, r, 0.019f, 28, 0.03f));
            Transform a = PiezaLigera("Bici rueda", t.Cuerpo, P(0f, r, detras), bando, k => RuedaRadios(k, r, 0.019f, 28, 0.03f));
            t.Bielas = PiezaLigera("Bici bielas", t.Cuerpo, Pedalier, bando, k =>
            {
                k.De = Cromo;
                k.Aro(P(0.045f, 0f, 0f), 0.088f, 0.003f, 0.007f, 32, 5);
                for (int i = 0; i < 5; i++) k.Tubo(P(0.045f, 0f, 0f), P(0.045f, Mathf.Sin(i * 1.2566f) * 0.086f, Mathf.Cos(i * 1.2566f) * 0.086f), 0.006f, 0.005f, 5);
                foreach (int s in new[] { -1, 1 }) k.Tubo(P(s * 0.06f, 0f, 0f), P(s * 0.075f, 0f, s * Biela), 0.012f, 0.008f, 6, true);
                k.Tubo(P(-0.065f, 0f, 0f), P(0.065f, 0f, 0f), 0.014f, 0.014f, 8, true);
            });
            t.Pedales = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                int s = i == 0 ? 1 : -1;
                t.Pedales[i] = PiezaLigera("Bici pedal", t.Bielas, P(s * AnchoPedal, 0f, s * Biela), bando, k =>
                {
                    k.De = Goma;
                    k.Caja(P(0f, 0f, 0.035f), P(0.09f, 0.022f, 0.022f));
                    k.Caja(P(0f, 0f, -0.035f), P(0.09f, 0.022f, 0.022f));
                    k.De = AceroLigero;
                    k.Tubo(P(-0.055f, 0f, 0f), P(0.05f, 0f, 0f), 0.007f, 0.007f, 6);
                });
            }
            t.Spinning = new[] { d, a };
            t.Steered = new[] { gira };
        }

        private static void BiciCuadro(Chapista k)
        {
            Vector3 alto = P(0f, 0.86f, 0.345f), bajo = P(0f, 0.75f, 0.39f), silla = P(0f, 0.80f, -0.26f), eje = P(0f, 0.34f, -0.54f);
            k.De = Negro;
            k.Tubo(alto + P(0f, 0.03f, -0.012f), bajo - P(0f, 0.025f, -0.01f), 0.02f, 0.02f, 10, true);
            k.Tubo(alto, silla, 0.0135f, 0.0135f);
            k.Tubo(bajo, Pedalier, 0.0155f, 0.0155f);
            k.Tubo(silla + P(0f, 0.03f, -0.012f), Pedalier, 0.0145f, 0.0145f);
            k.Tubo(Pedalier - P(0.035f, 0f, 0f), Pedalier + P(0.035f, 0f, 0f), 0.022f, 0.022f, 12, true);
            foreach (int s in new[] { -1, 1 })
            {
                k.Curva(0.0075f, 6, silla, P(s * 0.04f, 0.62f, -0.37f), P(s * 0.055f, 0.34f, -0.54f));
                k.Curva(0.0085f, 6, Pedalier, P(s * 0.045f, 0.30f, -0.28f), P(s * 0.055f, 0.34f, -0.54f));
                // Portabultos de varilla.
                k.Curva(0.0045f, 5, P(s * 0.057f, 0.34f, -0.54f), P(s * 0.06f, 0.70f, -0.66f), P(s * 0.06f, 0.735f, -0.80f), P(s * 0.05f, 0.735f, -0.5f), P(s * 0.02f, 0.735f, -0.32f));
            }
            for (int i = 0; i < 3; i++) k.Tubo(P(-0.06f, 0.735f, -0.48f - i * 0.12f), P(0.06f, 0.735f, -0.48f - i * 0.12f), 0.004f, 0.004f, 5);
            k.Aro(P(0f, 0.34f, -0.54f), 0.362f, 0.028f, 0.005f, 26, 6, 25f, 165f);
            // Cadena con su cubre y sillín de cuero con muelles.
            k.Chapa(0.04f, 0.052f, 0.002f, 0.0f, 0.36f, -0.12f, 0.385f, -0.5f, 0.385f, -0.56f, 0.36f);
            k.De = AceroLigero;
            k.Tubo(P(0.045f, 0.195f, -0.12f), P(0.045f, 0.31f, -0.54f), 0.004f, 0.004f, 4);
            k.De = Cromo;
            k.Tubo(silla, P(0f, 0.90f, -0.30f), 0.0115f, 0.0115f, 8, true);
            k.De = AceroLigero;
            foreach (int s in new[] { -1, 1 })
            {
                Vector3[] muelle = new Vector3[17];
                for (int i = 0; i < 17; i++) muelle[i] = P(s * 0.06f + Mathf.Cos(i * 1.2f) * 0.014f, 0.885f + i * 0.0033f, -0.38f + Mathf.Sin(i * 1.2f) * 0.014f);
                k.Curva(0.0035f, 5, muelle);
                k.Curva(0.004f, 5, P(s * 0.06f, 0.885f, -0.38f), P(s * 0.03f, 0.89f, -0.28f), P(s * 0.015f, 0.93f, -0.13f));
            }
            k.De = Cuero;
            k.Casco(2.6f, true, -0.43f, 0.06f, 0.93f, 0.965f, -0.40f, 0.10f, 0.925f, 0.975f, -0.32f, 0.095f, 0.92f, 0.97f, -0.22f, 0.04f, 0.92f, 0.962f, -0.12f, 0.022f, 0.92f, 0.955f, -0.10f, 0.012f, 0.925f, 0.945f);
        }

        // ---- quién va dónde ----------------------------------------------------

        /// <summary>Suelo de los pies de cada plaza y, aparte, lo que sube la cadera desde ahí.</summary>
        private static Vector3 PlazaLigera(VehicleModel m, int seat, out float cadera)
        {
            float x = -(float)m.SeatAcross[seat], z = (float)m.SeatAlong[seat];
            if (m == VehicleModel.Car)
            {
                cadera = 0.40f;
                return P(x, 0.45f, z);
            }
            cadera = m == VehicleModel.Bicycle ? 0.99f : 0.85f;
            return P(x, 0f, m == VehicleModel.Bicycle ? -0.31f : seat == 0 ? -0.22f : -0.73f);
        }

        /// <summary>Dónde pone manos y pies: derecha e izquierda. El de atrás en la moto solo apoya los pies.</summary>
        private static bool Apoyos(TruckFigure t, int seat, Vector3[] p)
        {
            if (t.Clase == VehicleModel.Car || t.Clase == VehicleModel.Truck)
            {
                if (seat != 0) return false;
                p[0] = t.Volante.TransformPoint(P(0.17f, 0.05f, -0.02f));
                p[1] = t.Volante.TransformPoint(P(-0.17f, 0.05f, -0.02f));
                p[2] = p[3] = Vector3.zero;
                return true;
            }
            bool bici = t.Clase == VehicleModel.Bicycle;
            Transform manillar = t.Steered[0].GetChild(0);
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? 1f : -1f;
                p[i] = seat != 0 ? Vector3.zero : manillar.TransformPoint(bici ? P(s * 0.27f, 0.212f, -0.205f) : P(s * 0.35f, 0.145f, -0.185f));
                p[2 + i] = bici ? t.Pedales[i].position + t.Cuerpo.up * 0.09f : t.Cuerpo.TransformPoint(seat == 0 ? P(s * 0.19f, 0.385f, 0.0f) : P(s * 0.17f, 0.43f, -0.54f));
            }
            return true;
        }
    }
}
