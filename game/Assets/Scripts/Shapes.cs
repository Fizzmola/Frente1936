using System.Collections.Generic;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// Mallas low-poly generadas por código, con caras planas. Sin modelos externos.
    /// Todas caben en un cubo de lado 1 centrado en el origen, salvo el prisma, que se apoya en y = 0.
    /// </summary>
    public static class Shapes
    {
        private static Mesh cube;
        private static Mesh ico;
        private static Mesh prism;
        private static Mesh hex;
        private static Mesh wedge;
        private static Mesh disc;

        public static Mesh Cube { get { if (cube == null) cube = MakeCube(); return cube; } }
        public static Mesh Ico { get { if (ico == null) ico = MakeIco(); return ico; } }
        /// <summary>Prisma triangular: tejado a dos aguas. Base de ancho 1 en x, alto 1, largo 1 en z.</summary>
        public static Mesh Prism { get { if (prism == null) prism = MakePrism(); return prism; } }
        /// <summary>Prisma hexagonal: troncos, cañones, postes.</summary>
        public static Mesh Hex { get { if (hex == null) hex = MakeHex(); return hex; } }
        /// <summary>Disco de 28 lados, diámetro 1 y alto 1: zonas de captura y charcos a ras de suelo.</summary>
        public static Mesh Disc { get { if (disc == null) disc = MakeRound("Disco", 28); return disc; } }
        /// <summary>Cuña: un lado alto y otro a ras, para terraplenes y escombros.</summary>
        public static Mesh Wedge { get { if (wedge == null) wedge = MakeWedge(); return wedge; } }

        /// <summary>Malla con un vértice por esquina de cada triángulo: caras planas, aspecto facetado.</summary>
        public static Mesh Faceted(string name, List<Vector3> corners)
        {
            Vector3[] v = corners.ToArray();
            int[] t = new int[v.Length];
            Vector2[] uv = new Vector2[v.Length];
            for (int i = 0; i < t.Length; i++)
            {
                t[i] = i;
                uv[i] = new Vector2(v[i].x + v[i].z, v[i].y + v[i].z);
            }
            Mesh m = new Mesh();
            m.name = name;
            if (v.Length > 60000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.vertices = v;
            m.triangles = t;
            m.uv = uv;
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Gira los triángulos que miran hacia dentro: Unity dibuja la cara en sentido horario.</summary>
        private static List<Vector3> Outward(List<Vector3> l, Vector3 center)
        {
            for (int i = 0; i < l.Count; i += 3)
            {
                Vector3 n = Vector3.Cross(l[i + 1] - l[i], l[i + 2] - l[i]);
                Vector3 mid = (l[i] + l[i + 1] + l[i + 2]) / 3f;
                if (Vector3.Dot(n, mid - center) >= 0f) continue;
                Vector3 swap = l[i + 1];
                l[i + 1] = l[i + 2];
                l[i + 2] = swap;
            }
            return l;
        }

        private static void Tri(List<Vector3> list, Vector3 a, Vector3 b, Vector3 c)
        {
            list.Add(a);
            list.Add(b);
            list.Add(c);
        }

        private static void Quad(List<Vector3> list, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            Tri(list, a, b, c);
            Tri(list, a, c, d);
        }

        private static Mesh MakeCube()
        {
            List<Vector3> l = new List<Vector3>();
            Vector3[] p =
            {
                new Vector3(-0.5f, -0.5f, -0.5f), new Vector3(0.5f, -0.5f, -0.5f), new Vector3(0.5f, 0.5f, -0.5f), new Vector3(-0.5f, 0.5f, -0.5f),
                new Vector3(-0.5f, -0.5f, 0.5f), new Vector3(0.5f, -0.5f, 0.5f), new Vector3(0.5f, 0.5f, 0.5f), new Vector3(-0.5f, 0.5f, 0.5f)
            };
            Quad(l, p[0], p[3], p[2], p[1]);
            Quad(l, p[5], p[6], p[7], p[4]);
            Quad(l, p[4], p[7], p[3], p[0]);
            Quad(l, p[1], p[2], p[6], p[5]);
            Quad(l, p[3], p[7], p[6], p[2]);
            Quad(l, p[4], p[0], p[1], p[5]);
            return Faceted("Cubo", Outward(l, Vector3.zero));
        }

        private static Mesh MakeIco()
        {
            float t = (1f + Mathf.Sqrt(5f)) / 2f;
            Vector3[] p =
            {
                new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1)
            };
            for (int i = 0; i < p.Length; i++) p[i] = p[i].normalized * 0.5f;
            int[] f =
            {
                0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
                3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1
            };
            List<Vector3> l = new List<Vector3>();
            for (int i = 0; i < f.Length; i += 3) Tri(l, p[f[i]], p[f[i + 1]], p[f[i + 2]]);
            return Faceted("Icosaedro", Outward(l, Vector3.zero));
        }

        private static Mesh MakePrism()
        {
            List<Vector3> l = new List<Vector3>();
            Vector3 a0 = new Vector3(-0.5f, 0f, -0.5f), b0 = new Vector3(0.5f, 0f, -0.5f), c0 = new Vector3(0f, 1f, -0.5f);
            Vector3 a1 = new Vector3(-0.5f, 0f, 0.5f), b1 = new Vector3(0.5f, 0f, 0.5f), c1 = new Vector3(0f, 1f, 0.5f);
            Tri(l, a0, c0, b0);
            Tri(l, b1, c1, a1);
            Quad(l, a0, a1, c1, c0);
            Quad(l, b0, c0, c1, b1);
            Quad(l, a0, b0, b1, a1);
            return Faceted("Prisma", Outward(l, new Vector3(0f, 0.33f, 0f)));
        }

        private static Mesh MakeHex()
        {
            return MakeRound("Hexágono", 6);
        }

        private static Mesh MakeRound(string name, int sides)
        {
            List<Vector3> l = new List<Vector3>();
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2f / sides;
                float a1 = (i + 1) * Mathf.PI * 2f / sides;
                Vector3 p0 = new Vector3(Mathf.Cos(a0) * 0.5f, 0f, Mathf.Sin(a0) * 0.5f);
                Vector3 p1 = new Vector3(Mathf.Cos(a1) * 0.5f, 0f, Mathf.Sin(a1) * 0.5f);
                Vector3 up = new Vector3(0f, 0.5f, 0f);
                Quad(l, p0 - up, p0 + up, p1 + up, p1 - up);
                Tri(l, up, p1 + up, p0 + up);
                Tri(l, -up, p0 - up, p1 - up);
            }
            return Faceted(name, Outward(l, Vector3.zero));
        }

        private static Mesh redondo, manga, muneca, ala;

        /// <summary>Ala de pájaro vista por las dos caras: del cuerpo (x = 0) a la punta (x = 1), afilada y algo echada atrás.</summary>
        public static Mesh Ala
        {
            get
            {
                if (ala != null) return ala;
                Vector3 a = new Vector3(0f, 0f, 0.5f), b = new Vector3(0.45f, 0f, 0.42f), c = new Vector3(1f, 0f, -0.45f), d = new Vector3(0.5f, 0f, -0.25f), e = new Vector3(0f, 0f, -0.5f);
                List<Vector3> l = new List<Vector3> { a, b, d, b, c, d, a, d, e, a, d, b, b, d, c, a, e, d };
                return ala = Faceted("Ala", l);
            }
        }

        /// <summary>Cubo de lado 1 con cantos muy redondeados y sombreado suave: dedos y palmas de primera persona.</summary>
        public static Mesh Redondo { get { if (redondo == null) redondo = MakeRedondo(8); return redondo; } }
        /// <summary>Manga de z = 0 a z = 1 con arrugas y puño vuelto.</summary>
        public static Mesh Manga { get { if (manga == null) manga = MakeManga("Manga", 0.05f, true); return manga; } }
        /// <summary>Muñeca lisa, con las medidas de la manga.</summary>
        public static Mesh Muneca { get { if (muneca == null) muneca = MakeManga("Muñeca", 0f, false); return muneca; } }

        private static Mesh MakeRedondo(int n)
        {
            List<Vector3> v = new List<Vector3>(), normal = new List<Vector3>();
            List<Vector2> uv = new List<Vector2>();
            List<int> t = new List<int>();
            for (int cara = 0; cara < 6; cara++)
            {
                int eje = cara / 2;
                float lado = cara % 2 == 0 ? 1f : -1f;
                int primero = v.Count;
                for (int j = 0; j <= n; j++)
                    for (int i = 0; i <= n; i++)
                    {
                        // Con la tangente, los puntos quedan repartidos por igual al pasar a la forma redonda.
                        float a = Mathf.Tan((i * 2f / n - 1f) * Mathf.PI / 4f), b = Mathf.Tan((j * 2f / n - 1f) * Mathf.PI / 4f);
                        Vector3 p = Vector3.zero;
                        p[eje] = lado;
                        p[(eje + 1) % 3] = a;
                        p[(eje + 2) % 3] = b * lado;
                        float norma = Mathf.Pow(Mathf.Pow(Mathf.Abs(p.x), 3.2f) + Mathf.Pow(Mathf.Abs(p.y), 3.2f) + Mathf.Pow(Mathf.Abs(p.z), 3.2f), 1f / 3.2f);
                        p /= norma;
                        v.Add(p * 0.5f);
                        normal.Add(new Vector3(Potencia(p.x), Potencia(p.y), Potencia(p.z)).normalized);
                        uv.Add(new Vector2(a, b) * 0.02f);
                    }
                for (int j = 0; j < n; j++)
                    for (int i = 0; i < n; i++)
                    {
                        int k = primero + j * (n + 1) + i;
                        t.AddRange(new[] { k, k + 1, k + n + 2, k, k + n + 2, k + n + 1 });
                    }
            }
            return Suave("Redondo", v, normal, uv, t);
        }

        /// <summary>Pieza torneada a lo largo de z: pares (z, radio), con la luz suave entre tramos y arista donde se repite z.</summary>
        public static Mesh Torno(string name, int lados, params float[] perfil)
        {
            List<Vector3> v = new List<Vector3>(), normal = new List<Vector3>();
            List<Vector2> uv = new List<Vector2>();
            List<int> t = new List<int>();
            for (int j = 0; j + 3 < perfil.Length; j += 2)
            {
                float z0 = perfil[j], r0 = perfil[j + 1], z1 = perfil[j + 2], r1 = perfil[j + 3], dz = z1 - z0, dr = r1 - r0;
                float largo = Mathf.Max(0.000001f, Mathf.Sqrt(dz * dz + dr * dr));
                int first = v.Count;
                for (int i = 0; i <= lados; i++)
                {
                    float a = i * Mathf.PI * 2f / lados;
                    Vector3 o = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f), n = (o * (dz / largo) + Vector3.back * (dr / largo)).normalized;
                    v.Add(o * r0 + Vector3.forward * z0);
                    v.Add(o * r1 + Vector3.forward * z1);
                    normal.Add(n);
                    normal.Add(n);
                    uv.Add(new Vector2(i / (float)lados * 0.05f, z0));
                    uv.Add(new Vector2(i / (float)lados * 0.05f, z1));
                }
                for (int i = 0; i < lados; i++)
                {
                    int k = first + i * 2;
                    t.AddRange(new[] { k, k + 2, k + 3, k, k + 3, k + 1 });
                }
            }
            return Suave(name, v, normal, uv, t);
        }

        private static float Potencia(float x) { return Mathf.Sign(x) * Mathf.Pow(Mathf.Abs(x), 2.2f); }

        private static Mesh MakeManga(string name, float arruga, bool vuelta)
        {
            const int lados = 24, tramos = 28;
            List<Vector3> v = new List<Vector3>(), normal = new List<Vector3>();
            List<Vector2> uv = new List<Vector2>();
            List<int> t = new List<int>();
            for (int j = 0; j <= tramos; j++)
                for (int i = 0; i <= lados; i++)
                {
                    float z = (float)j / tramos, a = i * Mathf.PI * 2f / lados;
                    // Pliegues en espiral que se cruzan, más apretados hacia el puño.
                    float r = Mathf.Lerp(0.5f, 0.42f, z) + arruga * (Mathf.Sin(z * 34f + Mathf.Sin(a) * 2.4f) * 0.5f + Mathf.Sin(z * 19f - Mathf.Cos(a) * 3f) * 0.5f) * (0.4f + 0.6f * z);
                    if (vuelta && z > 0.88f) r = 0.47f;
                    v.Add(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z));
                    uv.Add(new Vector2(z * 0.28f, a / (Mathf.PI * 2f) * 0.3f));
                }
            for (int j = 0; j <= tramos; j++)
                for (int i = 0; i <= lados; i++)
                {
                    int w = lados + 1, i0 = (i + lados - 1) % lados, i1 = (i + 1) % lados;
                    Vector3 du = v[j * w + i1] - v[j * w + i0], dz = v[Mathf.Min(tramos, j + 1) * w + i] - v[Mathf.Max(0, j - 1) * w + i];
                    normal.Add(Vector3.Cross(du, dz).normalized);
                }
            for (int j = 0; j < tramos; j++)
                for (int i = 0; i < lados; i++)
                {
                    int k = j * (lados + 1) + i;
                    t.AddRange(new[] { k, k + 1, k + lados + 2, k, k + lados + 2, k + lados + 1 });
                }
            // Tapa del extremo: se ve al mirar la manga por el puño.
            int centro = v.Count;
            v.Add(new Vector3(0f, 0f, 1f));
            normal.Add(Vector3.forward);
            uv.Add(Vector2.zero);
            for (int i = 0; i <= lados; i++) { v.Add(v[tramos * (lados + 1) + i]); normal.Add(Vector3.forward); uv.Add(new Vector2(v[v.Count - 1].x, v[v.Count - 1].y) * 0.1f); }
            for (int i = 0; i < lados; i++) t.AddRange(new[] { centro, centro + 1 + i, centro + 2 + i });
            return Suave(name, v, normal, uv, t);
        }

        /// <summary>Malla con normales propias; pone cada triángulo mirando hacia donde dicen sus normales.</summary>
        internal static Mesh Suave(string name, List<Vector3> v, List<Vector3> normal, List<Vector2> uv, List<int> t)
        {
            for (int i = 0; i < t.Count; i += 3)
            {
                Vector3 n = Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]);
                if (Vector3.Dot(n, normal[t[i]] + normal[t[i + 1]] + normal[t[i + 2]]) >= 0f) continue;
                int x = t[i + 1];
                t[i + 1] = t[i + 2];
                t[i + 2] = x;
            }
            Color32[] c = new Color32[v.Count];
            for (int i = 0; i < c.Length; i++) c[i] = new Color32(0, 0, 0, 255);
            Mesh m = new Mesh { name = name };
            m.SetVertices(v);
            m.SetNormals(normal);
            m.SetUVs(0, uv);
            m.colors32 = c;
            m.SetTriangles(t, 0);
            m.RecalculateTangents();
            m.RecalculateBounds();
            return m;
        }

        private static Mesh limb;
        private static Mesh torso;

        /// <summary>Tubo octogonal de z = 0 a z = 1 que se estrecha un poco: brazos, piernas y cuello.</summary>
        public static Mesh Limb { get { if (limb == null) limb = MakeTube("Miembro", 8, 0.5f, 0.4f, 0.5f, 0.4f); return limb; } }
        /// <summary>Tronco: tubo de z = 0 (cintura) a z = 1 (hombros), más ancho que hondo y más ancho arriba.</summary>
        public static Mesh Torso { get { if (torso == null) torso = MakeTube("Tronco", 8, 0.42f, 0.5f, 0.36f, 0.42f); return torso; } }

        private static Mesh MakeTube(string name, int sides, float wide0, float wide1, float deep0, float deep1)
        {
            List<Vector3> l = new List<Vector3>();
            Vector3 a = Vector3.zero;
            Vector3 b = new Vector3(0f, 0f, 1f);
            for (int i = 0; i < sides; i++)
            {
                float a0 = (i + 0.5f) * Mathf.PI * 2f / sides;
                float a1 = (i + 1.5f) * Mathf.PI * 2f / sides;
                Vector3 p0 = new Vector3(Mathf.Cos(a0) * wide0, Mathf.Sin(a0) * deep0, 0f);
                Vector3 p1 = new Vector3(Mathf.Cos(a1) * wide0, Mathf.Sin(a1) * deep0, 0f);
                Vector3 q0 = new Vector3(Mathf.Cos(a0) * wide1, Mathf.Sin(a0) * deep1, 1f);
                Vector3 q1 = new Vector3(Mathf.Cos(a1) * wide1, Mathf.Sin(a1) * deep1, 1f);
                Quad(l, p0, p1, q1, q0);
                Tri(l, a, p0, p1);
                Tri(l, b, q1, q0);
            }
            return Faceted(name, Outward(l, new Vector3(0f, 0f, 0.5f)));
        }

        private static Mesh MakeWedge()
        {
            List<Vector3> l = new List<Vector3>();
            Vector3 a0 = new Vector3(-0.5f, 0f, -0.5f), b0 = new Vector3(0.5f, 0f, -0.5f), c0 = new Vector3(0.5f, 1f, -0.5f);
            Vector3 a1 = new Vector3(-0.5f, 0f, 0.5f), b1 = new Vector3(0.5f, 0f, 0.5f), c1 = new Vector3(0.5f, 1f, 0.5f);
            Tri(l, a0, c0, b0);
            Tri(l, b1, c1, a1);
            Quad(l, a0, a1, c1, c0);
            Quad(l, b0, c0, c1, b1);
            Quad(l, a0, b0, b1, a1);
            return Faceted("Cuña", Outward(l, new Vector3(0.17f, 0.33f, 0f)));
        }

        /// <summary>
        /// Terreno facetado: llano en el campo de batalla y lomas alrededor.
        /// La simulación es plana; las lomas quedan siempre fuera de la zona de juego.
        /// </summary>
        /// <summary>Terreno con las mesetas del núcleo ya convertidas a z = height - y.</summary>
        public static Mesh Relief(Frente.Core.World world, float margin, float step, int seed)
        {
            Mesh mesh = Terrain((float)world.Width, (float)world.Height, margin, step, seed);
            Vector3[] vertices = mesh.vertices;
            for (int i = 0; i < vertices.Length; i++)
            {
                Vector3 p = vertices[i];
                if (p.x < 0f || p.x > world.Width || p.z < 0f || p.z > world.Height) continue;
                p.y = (float)world.Ground(p.x, world.Height - p.z) - 0.025f;
                vertices[i] = p;
            }
            mesh.vertices = vertices;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Compatibilidad para agua y bancales: la misma interpolación X/Y y el relieve compartido.</summary>
        public static Mesh Ribbon(Frente.Core.World world, double ax, double ay, double bx, double by, float width, float lift)
        {
            return Ribbon(world, new Frente.Core.StreetSegment(ax, ay, bx, by, width, "road"), lift);
        }

        /// <summary>Cinta que sigue el relieve y respeta el ancho y las uniones del escenario.</summary>
        public static Mesh Ribbon(Frente.Core.World world, Frente.Core.StreetSegment street, float lift,
            System.Func<double, double, double> ground = null)
        {
            if (ground == null) ground = world.Ground;
            double[][] polygon = street.Polygon();
            double ax = (polygon[0][0] + polygon[1][0]) / 2.0;
            double ay = (polygon[0][1] + polygon[1][1]) / 2.0;
            double bx = (polygon[2][0] + polygon[3][0]) / 2.0;
            double by = (polygon[2][1] + polygon[3][1]) / 2.0;
            float dx = (float)(bx - ax), dz = (float)(by - ay);
            float length = Mathf.Sqrt(dx * dx + dz * dz);
            if (length < 0.01f) return new Mesh { name = "Tramo vacío" };
            dx /= length;
            dz /= length;
            Vector2 side = new Vector2(-dz * ((float)street.Width / 2f), dx * ((float)street.Width / 2f));
            float step = (float)Frente.Core.World.CellSize / 4f;
            int segments = Mathf.Max(1, Mathf.CeilToInt(length / step));
            int strips = Mathf.Max(1, Mathf.CeilToInt((float)street.Width / step));
            List<Vector3> corners = new List<Vector3>(segments * strips * 6);
            for (int i = 0; i < segments; i++)
            {
                float t0 = i / (float)segments, t1 = (i + 1) / (float)segments;
                float x0 = (float)ax + dx * length * t0, y0 = (float)ay + dz * length * t0;
                float x1 = (float)ax + dx * length * t1, y1 = (float)ay + dz * length * t1;
                for (int j = 0; j < strips; j++)
                {
                    float near = 2f * j / strips - 1f, far = 2f * (j + 1) / strips - 1f;
                    Vector3 a = ReliefPoint(world.Height, ground, x0 + near * side.x, y0 + near * side.y, lift);
                    Vector3 b = ReliefPoint(world.Height, ground, x0 + far * side.x, y0 + far * side.y, lift);
                    Vector3 c = ReliefPoint(world.Height, ground, x1 + far * side.x, y1 + far * side.y, lift);
                    Vector3 d = ReliefPoint(world.Height, ground, x1 + near * side.x, y1 + near * side.y, lift);
                    // El eje Y del escenario se convierte en -Z: las caras deben mirar hacia arriba.
                    Quad(corners, a, d, c, b);
                }
            }
            return Faceted("Cinta sobre el relieve", corners);
        }

        private static Vector3 ReliefPoint(double height, System.Func<double, double, double> ground, float x, float y, float lift)
        {
            return new Vector3(x, (float)ground(x, y) + lift, (float)height - y);
        }

        // Altura de un punto sobre los dos triángulos que usa Terrain, incluida la alternancia de diagonales.
        public static double ReliefSurface(Frente.Core.World world, double x, double y, double margin, double step)
        {
            double z = world.Height - y;
            int column = (int)System.Math.Floor((x + margin) / step);
            int row = (int)System.Math.Floor((z + margin) / step);
            double x0 = column * step - margin, y0 = world.Height - (row * step - margin);
            double u = (x - x0) / step, v = (y0 - y) / step;
            double a = world.Ground(x0, y0), b = world.Ground(x0 + step, y0);
            double c = world.Ground(x0 + step, y0 - step), d = world.Ground(x0, y0 - step);
            if ((column + row) % 2 == 0)
                return u >= v ? a + u * (b - a) + v * (c - b) : a + v * (d - a) + u * (c - d);
            return u + v <= 1 ? a + u * (b - a) + v * (d - a) : c + (1 - u) * (d - c) + (1 - v) * (b - c);
        }

        public static Mesh Terrain(float width, float height, float margin, float step, int seed)
        {
            float x0 = -margin;
            float z0 = -margin;
            int nx = (int)((width + margin * 2f) / step) + 1;
            int nz = (int)((height + margin * 2f) / step) + 1;
            float[,] y = new float[nx + 1, nz + 1];
            for (int i = 0; i <= nx; i++)
            {
                for (int j = 0; j <= nz; j++)
                {
                    float x = x0 + i * step;
                    float z = z0 + j * step;
                    float dx = Mathf.Max(0f, Mathf.Max(-x, x - width));
                    float dz = Mathf.Max(0f, Mathf.Max(-z, z - height));
                    float outside = Mathf.Sqrt(dx * dx + dz * dz);
                    // Diez metros de llano alrededor del campo y después la loma sube poco a poco.
                    float rise = Mathf.Clamp01((outside - 12f) / 140f);
                    float noise = Mathf.PerlinNoise(seed + x * 0.012f, seed * 0.5f + z * 0.012f);
                    float detail = Mathf.PerlinNoise(seed + x * 0.05f, z * 0.05f) - 0.5f;
                    float inside = outside <= 0f ? (Mathf.PerlinNoise(x * 0.08f, z * 0.08f) - 0.5f) * 0.12f - 0.06f : 0f;
                    y[i, j] = rise * rise * (10f + 38f * noise) + rise * detail * 4f + inside;
                }
            }
            List<Vector3> l = new List<Vector3>(nx * nz * 6);
            for (int i = 0; i < nx; i++)
            {
                for (int j = 0; j < nz; j++)
                {
                    float xa = x0 + i * step;
                    float za = z0 + j * step;
                    Vector3 a = new Vector3(xa, y[i, j], za);
                    Vector3 b = new Vector3(xa + step, y[i + 1, j], za);
                    Vector3 c = new Vector3(xa + step, y[i + 1, j + 1], za + step);
                    Vector3 d = new Vector3(xa, y[i, j + 1], za + step);
                    if ((i + j) % 2 == 0) Quad(l, a, d, c, b);
                    else
                    {
                        Tri(l, a, d, b);
                        Tri(l, b, d, c);
                    }
                }
            }
            Mesh m = Faceted("Terreno", l);
            Vector3[] v = m.vertices;
            Vector2[] uv = new Vector2[v.Length];
            for (int i = 0; i < v.Length; i++) uv[i] = new Vector2(v[i].x / 9f, v[i].z / 9f);
            m.uv = uv;
            return m;
        }

        /// <summary>Prisma vertical apoyado en las cuatro alturas del núcleo. La parte superior es horizontal.</summary>
        public static Mesh Footprint(Frente.Core.World world, double x0, double y0, double x1, double y1, float bottom, float top)
        {
            Vector3[] points = new[]
            {
                Point(world, x0, y0, bottom), Point(world, x1, y0, bottom), Point(world, x1, y1, bottom), Point(world, x0, y1, bottom),
                Point(world, x0, y0, top), Point(world, x1, y0, top), Point(world, x1, y1, top), Point(world, x0, y1, top)
            };
            List<Vector3> corners = new List<Vector3>();
            corners.Add(points[4]); corners.Add(points[5]); corners.Add(points[6]); corners.Add(points[4]); corners.Add(points[6]); corners.Add(points[7]);
            corners.Add(points[0]); corners.Add(points[2]); corners.Add(points[1]); corners.Add(points[0]); corners.Add(points[3]); corners.Add(points[2]);
            for (int side = 0; side < 4; side++)
            {
                int next = (side + 1) % 4;
                corners.Add(points[side]); corners.Add(points[next]); corners.Add(points[next + 4]);
                corners.Add(points[side]); corners.Add(points[next + 4]); corners.Add(points[side + 4]);
            }
            return Faceted("Huella sobre el relieve", Outward(corners, new Vector3((float)(x0 + x1) / 2f, (bottom + top) / 2f, (float)(world.Height - (y0 + y1) / 2f))));
        }

        /// <summary>
        /// Huella nivelada: la cara superior a la cota fija 'level' + top; la inferior sigue el terreno si
        /// 'groundBottom' (muros que bajan hasta la ladera) o también a la cota. Así una casa en pendiente tiene
        /// aleros horizontales y jambas verticales, y su zócalo asoma más por el lado bajo.
        /// </summary>
        public static Mesh LevelFootprint(Frente.Core.World world, double x0, double y0, double x1, double y1, float bottom, float top, float level, bool groundBottom)
        {
            Vector3[] points = new[]
            {
                Leveled(world, x0, y0, bottom, level, groundBottom), Leveled(world, x1, y0, bottom, level, groundBottom),
                Leveled(world, x1, y1, bottom, level, groundBottom), Leveled(world, x0, y1, bottom, level, groundBottom),
                new Vector3((float)x0, level + top, (float)(world.Height - y0)), new Vector3((float)x1, level + top, (float)(world.Height - y0)),
                new Vector3((float)x1, level + top, (float)(world.Height - y1)), new Vector3((float)x0, level + top, (float)(world.Height - y1))
            };
            List<Vector3> corners = new List<Vector3>();
            corners.Add(points[4]); corners.Add(points[5]); corners.Add(points[6]); corners.Add(points[4]); corners.Add(points[6]); corners.Add(points[7]);
            corners.Add(points[0]); corners.Add(points[2]); corners.Add(points[1]); corners.Add(points[0]); corners.Add(points[3]); corners.Add(points[2]);
            for (int side = 0; side < 4; side++)
            {
                int next = (side + 1) % 4;
                corners.Add(points[side]); corners.Add(points[next]); corners.Add(points[next + 4]);
                corners.Add(points[side]); corners.Add(points[next + 4]); corners.Add(points[side + 4]);
            }
            return Faceted("Huella nivelada", Outward(corners, new Vector3((float)(x0 + x1) / 2f, level + (bottom + top) / 2f, (float)(world.Height - (y0 + y1) / 2f))));
        }

        private static Vector3 Leveled(Frente.Core.World world, double x, double y, float lift, float level, bool groundBottom)
        {
            float h = groundBottom ? (float)world.Ground(x, y) + lift : level + lift;
            return new Vector3((float)x, h, (float)(world.Height - y));
        }

        private static Vector3 Point(Frente.Core.World world, double x, double y, float lift)
        {
            return new Vector3((float)x, (float)world.Ground(x, y) + lift, (float)(world.Height - y));
        }

        /// <summary>Altura del terreno visual en un punto, para plantar árboles en las lomas.</summary>
        public static float TerrainHeight(float width, float height, float x, float z, int seed)
        {
            float dx = Mathf.Max(0f, Mathf.Max(-x, x - width));
            float dz = Mathf.Max(0f, Mathf.Max(-z, z - height));
            float outside = Mathf.Sqrt(dx * dx + dz * dz);
            float rise = Mathf.Clamp01((outside - 12f) / 140f);
            float noise = Mathf.PerlinNoise(seed + x * 0.012f, seed * 0.5f + z * 0.012f);
            float detail = Mathf.PerlinNoise(seed + x * 0.05f, z * 0.05f) - 0.5f;
            return rise * rise * (10f + 38f * noise) + rise * detail * 4f;
        }
    }
}
