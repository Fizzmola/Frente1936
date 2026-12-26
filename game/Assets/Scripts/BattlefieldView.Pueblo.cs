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
        private const float PuebloChunk = 42f, PuebloFino = 35f;
        private static readonly string[] PuebloSurfaces = { "liso", "mamposteria", "sillarejo", "caliza", "cal_blanca", "cal_ocre", "cal_tierra", "teja", "madera", "empedrado", "tierra", "tierra", "asfalto", "cristal", "hojas", "hierba", "paja", "roca", "corteza", "ladrillo_aren", "losa_aren", "adoquin_aren", "tabla_aren", "sillar_aren", "hierro", "mancha", "cal_plaza_aren", "losa_aren", "cascotes_v2", "caja_guerra", "caja_madera", "tonel", "tronco", "penasco", "yute_v2" };
        private static readonly float[] PuebloTiles = { 1f, 3f, 2.6f, 2.5f, 4f, 4f, 4f, 4.6f, 1.6f, 2.1f, 3f, 3f, 7f, 1f, 1f, 1f, 1.7f, 3.2f, 1f, 2.32f, 2f, 3.1f, 1.8f, 2.5f, 1f, 1f, 2f, 2f, 2.4f, 1f, 1f, 1f, 1f, 1f, 0.4f };
        private static readonly float[] PuebloRelieve = { 0f, 1.15f, 1.1f, 1.1f, 1f, 1f, 1f, 1.1f, 1.1f, 1.1f, 1.1f, 1.1f, 0.8f, 0f, 0f, 0f, 1f, 1.5f, 1.2f, 1f, 1.15f, 1f, 1.1f, 0.75f, 0f, 0f, 1.5f, 1.15f, 1.3f, 1f, 1f, 1f, 1f, 1.1f, 1.2f };
        /// <summary>En Arén la mampostería y el revoco son otros, hechos por tools/texturas_aren.ps1, y el adoquín es más menudo.</summary>
        private static readonly float[] ArenTiles = { 1f, 5f, 2.6f, 2.5f, 4f, 4f, 4f, 4.6f, 1.6f, 1.5f, 3f, 3f, 7f, 1f, 1f, 1f, 1.7f, 3.2f, 1f, 2.32f, 2f, 2.5f, 1.8f, 2.5f, 1f, 1f, 2f, 2f, 2.4f, 1f, 1f, 1f, 1f, 1f, 0.4f };
        /// <summary>En los mapas v2, la mampostería y el empedrado son fotos de Poly Haven, con otra medida.</summary>
        private static readonly float[] ModernoTiles = Modernas();

        private static float[] Modernas()
        {
            float[] t = (float[])ArenTiles.Clone();
            t[1] = PiedraMetros;
            t[9] = t[20] = t[21] = t[27] = 2.3f;
            return t;
        }

        private const float PiedraMetros = 2.7f;
        /// <summary>Materiales de la Plaza Mayor (tools/texturas/plaza_aren.ps1), hierro y manchas.</summary>
        private const int Losa = 20, Adoquin = 21, Tabla = 22, Sillar = 23, Forja = 24, Mancha = 25, CalPlaza = 26, LosaBorde = 27;
        /// <summary>Solo en los v2: cascotes y modelos con su propia foto (tools/recursos/descargar_polyhaven.py).</summary>
        private const int Cascote = 28, CajaGuerra = 29, CajaMadera = 30, Tonel = 31, Tronco = 32, Penasco = 33, SacoTela = 34;
        /// <summary>Hondura de las juntas, en repeticiones de la textura.</summary>
        private static readonly float[] PuebloFondo = { 0f, 0.016f, 0.02f, 0f, 0f, 0f, 0f, 0.012f, 0f, 0.022f, 0.012f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0.009f, 0.0032f, 0.004f, 0f, 0f, 0f, 0f, 0.009f, 0.014f, 0f, 0f, 0f, 0f, 0f, 0f };
        /// <summary>Capa de lo menudo (tejas sueltas, canes, barrotes): la cámara la deja de dibujar a Prefs.DetailDistance metros.</summary>
        public const int CapaDetalle = 21;
        /// <summary>Superficie de ladrillo rojo de la iglesia de Arén.</summary>
        private const int Ladrillo = 19;
        private Material[] puebloMaterials;

        private sealed class Trozo
        {
            public readonly List<Vector3> V = new List<Vector3>();
            public readonly List<Vector3> N = new List<Vector3>();
            public readonly List<Vector4> G = new List<Vector4>();
            public readonly List<Vector2> Uv = new List<Vector2>();
            /// <summary>Metros sobre el suelo y bajo el alero: de ahí salen el barro del pie y la sombra de arriba.</summary>
            public readonly List<Vector2> M = new List<Vector2>();
            public readonly List<Color> C = new List<Color>();
            public readonly List<int> T = new List<int>();
        }

        /// <summary>Malla en construcción: triángulos sueltos por material y trozo del mapa.</summary>
        private sealed class Obra
        {
            public readonly Dictionary<long, Trozo> Trozos = new Dictionary<long, Trozo>();
            /// <summary>Metros que ocupa una repetición de cada textura.</summary>
            public float[] Tiles = PuebloTiles;
            private readonly float height, chunk;

            public Obra(float height, float chunk)
            {
                this.height = height;
                this.chunk = chunk;
            }

            /// <summary>Punto del núcleo (x, y hacia el sur) a una cota.</summary>
            public Vector3 P(double x, double y, float h) { return new Vector3((float)x, h, height - (float)y); }

            /// <summary>Lo que se añada va a la capa de detalle, en trozos menores.</summary>
            public bool Fino;
            /// <summary>Tejas sueltas: van en su propia capa, de menos alcance que lo demás.</summary>
            public bool Tejas;
            /// <summary>Muebles: solo se ven por la puerta, así que basta con dibujarlos al lado.</summary>
            public bool Dentro;
            /// <summary>Versión de lejos: lo menudo no se guarda.</summary>
            public bool Sencilla;
            private readonly Trozo basura = new Trozo();
            /// <summary>Tablas a plomo, como en los portones, en vez de tumbadas.</summary>
            public bool DePie;
            /// <summary>Tablas de la plaza tumbadas: vigas y dinteles, con la veta a lo largo.</summary>
            public bool Tumbada;
            /// <summary>Las fachadas enlucidas de la plaza llevan su propia cal, con grano y a mayor definición.</summary>
            public bool Encala;
            /// <summary>Interiores: sin barro ni churretes.</summary>
            public bool Limpio;
            public float Alero = 99f;
            /// <summary>Parte del cielo que ve lo que se levanta ahora: 1 al aire libre, menos en soportales y rincones.</summary>
            public float Luz = 1f;
            /// <summary>Corrimiento de la textura, para que dos casas seguidas no enseñen las mismas piedras.</summary>
            public Vector2 Corre;
            /// <summary>Dirección de las hiladas en el suelo; cero, la del mapa.</summary>
            public Vector3 Eje;

            /// <summary>Lámina de manchas: la textura va de 0 a 1 en los dos sentidos, con b y c abajo... a y d en su orden.</summary>
            public void Parche(int m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 facing, Color color)
            {
                if (Sencilla) return;
                long key = Key(m, a);
                Trozo t;
                if (!Trozos.TryGetValue(key, out t)) Trozos[key] = t = new Trozo();
                int n = t.V.Count;
                Vector3[] v = { a, b, c, d };
                for (int k = 0; k < 4; k++)
                {
                    t.V.Add(v[k]);
                    t.N.Add(facing);
                    t.G.Add(new Vector4(1f, 0f, 0f, 1f));
                    t.Uv.Add(new Vector2(k == 0 || k == 3 ? 0f : 1f, k < 2 ? 0f : 1f));
                    t.M.Add(new Vector2(9f, 9f));
                    t.C.Add(color);
                }
                bool turned = Vector3.Dot(Vector3.Cross(b - a, c - a), facing) < 0f;
                foreach (int k in turned ? new[] { 0, 2, 1, 0, 3, 2 } : new[] { 0, 1, 2, 0, 2, 3 }) t.T.Add(n + k);
            }
            public System.Func<float, float, float> Suelo;
            /// <summary>Casilla de la lámina de hojas que usan las tarjetas.</summary>
            public int Cuadro;

            private long Key(int m, Vector3 a)
            {
                if (Tejas) return (m + 200) * 1000000L;
                if (Dentro) return (m + 300) * 1000000L;
                float side = Fino ? Mathf.Max(PuebloFino, chunk / 2f) : chunk;
                return (Fino ? m + 100 : m) * 1000000L + (int)((a.x + 8000f) / side) * 1000L + (int)((a.z + 8000f) / side);
            }

            public void Tri(int m, Vector3 a, Vector3 b, Vector3 c, Vector3 facing, Color color)
            {
                if (Encala && !Limpio && m >= 4 && m <= 6) m = CalPlaza;
                Vector3 normal = Vector3.Cross(b - a, c - a);
                lastTurned = Vector3.Dot(normal, facing) < 0f;
                if (lastTurned)
                {
                    Vector3 s = b;
                    b = c;
                    c = s;
                    normal = -normal;
                }
                Trozo t;
                if (Sencilla && Fino)
                {
                    t = basura;
                    if (t.V.Count > 3000) { t.V.Clear(); t.N.Clear(); t.G.Clear(); t.Uv.Clear(); t.M.Clear(); t.C.Clear(); t.T.Clear(); }
                }
                else
                {
                    long key = Key(m, a);
                    if (!Trozos.TryGetValue(key, out t)) Trozos[key] = t = new Trozo();
                }
                ultimo = t;
                normal = normal.normalized;
                color.a = Luz;
                int n = t.V.Count;
                t.V.Add(a);
                t.V.Add(b);
                t.V.Add(c);
                // Textura en metros: en los muros corre a lo largo de la fachada, aunque esté girada.
                float tile = Tiles[m];
                Vector3 flat = new Vector3(normal.x, 0f, normal.z);
                bool wall = flat.magnitude > Mathf.Abs(normal.y);
                Vector3 along = wall ? new Vector3(-flat.z, 0f, flat.x) / flat.magnitude : Vector3.right, up = wall ? Vector3.up : Vector3.forward;
                bool girado = !wall && Eje.sqrMagnitude > 0.5f && m != 7;
                if (girado)
                {
                    along = Eje;
                    up = new Vector3(-Eje.z, 0f, Eje.x);
                }
                Vector2 corre = m == 13 || m == 7 ? Vector2.zero : Corre;
                if (wall && (DePie && m == 8 || Tumbada && m == Tabla))
                {
                    Vector3 turned = along;
                    along = up;
                    up = turned;
                }
                bool slope = m == 7 && !wall && flat.magnitude > 0.05f;
                if (slope)
                {
                    // Las hiladas de tejas, a lo largo del alero y cayendo con la pendiente.
                    up = -flat / flat.magnitude;
                    along = new Vector3(-up.z, 0f, up.x);
                    tile *= Mathf.Max(0.5f, normal.y);
                }
                Vector4 tangent = new Vector4(along.x, along.y, along.z, Vector3.Dot(Vector3.Cross(normal, along), up) < 0f ? -1f : 1f);
                bool stained = wall && !Limpio && Suelo != null && (m >= 1 && m <= 6 || m == Ladrillo || m == Sillar || m == CalPlaza);
                for (int k = 0; k < 3; k++)
                {
                    Vector3 v = k == 0 ? a : k == 1 ? b : c;
                    t.M.Add(stained ? new Vector2(v.y - Suelo(v.x, height - v.z), Alero - v.y) : new Vector2(9f, 9f));
                    t.Uv.Add(slope ? new Vector2(Vector3.Dot(v, along) / Tiles[m], Vector3.Dot(v, up) / tile) : (wall || girado ? new Vector2(Vector3.Dot(v, along) / tile, Vector3.Dot(v, up) / tile) : new Vector2(v.x / tile, v.z / tile)) + corre);
                    t.N.Add(normal);
                    t.G.Add(tangent);
                    t.C.Add(color);
                }
                t.T.Add(n);
                t.T.Add(n + 1);
                t.T.Add(n + 2);
            }

            /// <summary>Cose un modelo entero: 'u' es su largo, 'v' su fondo y lo alto sale de los dos.</summary>
            public bool Poli(int m, Molde q, Vector3 pie, Vector3 u, Vector3 v, Vector3 e, Color color)
            {
                if (q == null) return false;
                if (Sencilla) return true;
                Vector3 up = Vector3.Cross(v, u).normalized;
                if (up.y < 0f) { v = -v; up = -up; }
                long key = Key(m, pie);
                Trozo t;
                if (!Trozos.TryGetValue(key, out t)) Trozos[key] = t = new Trozo();
                int n = t.V.Count;
                color.a = Luz;
                for (int i = 0; i < q.P.Length; i++)
                {
                    Vector3 p = q.P[i], k = q.N[i], g = q.G[i];
                    t.V.Add(pie + u * (p.x * e.x) + up * (p.y * e.y) + v * (p.z * e.z));
                    t.N.Add((u * (k.x / e.x) + up * (k.y / e.y) + v * (k.z / e.z)).normalized);
                    Vector3 largo = (u * (g.x * e.x) + up * (g.y * e.y) + v * (g.z * e.z)).normalized;
                    t.G.Add(new Vector4(largo.x, largo.y, largo.z, q.Lado[i]));
                    t.Uv.Add(q.Uv[i]);
                    t.M.Add(new Vector2(9f, 9f));
                    t.C.Add(color);
                }
                foreach (int i in q.T) t.T.Add(n + i);
                return true;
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
                if (Sencilla) return;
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
                    t.Uv.Add(new Vector2(Cuadro % 2 * 0.5f + 0.004f + (x * 0.5f + 0.5f) * 0.492f, 0.504f - Cuadro / 2 * 0.5f + (y * 0.5f + 0.5f) * 0.492f));
                    t.M.Add(new Vector2(9f, 9f));
                    t.C.Add(k < 2 ? low : high);
                }
                foreach (int k in new[] { 0, 1, 2, 0, 2, 3 }) t.T.Add(n + k);
            }

            /// <summary>Tarjeta de mies: usa la hierba seca de la lámina, con el pie en 'foot'.</summary>
            public void Espigas(Vector3 foot, Vector3 half, Vector3 up, int column, Color low, Color high)
            {
                long key = Key(15, foot);
                Trozo t;
                if (!Trozos.TryGetValue(key, out t)) Trozos[key] = t = new Trozo();
                int n = t.V.Count;
                low.a = 0f;
                high.a = 1f;
                for (int k = 0; k < 4; k++)
                {
                    float x = k == 0 || k == 3 ? -1f : 1f, y = k < 2 ? 0f : 1f;
                    t.V.Add(foot + half * x + up * y);
                    t.N.Add(Vector3.up);
                    t.G.Add(new Vector4(1f, 0f, 0f, 1f));
                    t.Uv.Add(new Vector2((column + 0.5f + x * 0.49f) * 0.25f, 0.008f + y * 0.3f));
                    t.M.Add(new Vector2(9f, 9f));
                    t.C.Add(y > 0f ? high : low);
                }
                foreach (int k in new[] { 0, 1, 2, 0, 2, 3 }) t.T.Add(n + k);
            }

            /// <summary>Cambia el color de cada punto del último triángulo.</summary>
            public void Retinta(System.Func<Vector3, Color, Color> tone)
            {
                for (int i = ultimo.V.Count - 3; i < ultimo.V.Count; i++) ultimo.C[i] = tone(ultimo.V[i], ultimo.C[i]);
            }

            /// <summary>Lo dentro que está de la calle cada punto del último triángulo; el sombreador deshace la orilla.</summary>
            public void Orilla(System.Func<Vector3, float> dentro)
            {
                for (int i = ultimo.V.Count - 3; i < ultimo.V.Count; i++) ultimo.M[i] = new Vector2(dentro(ultimo.V[i]), 9f);
            }

            private bool lastTurned;

            /// <summary>Tubo entre dos puntos cualesquiera, o media caña si 'half' da hacia dónde mira el lomo.</summary>
            public void Tubo(int m, Vector3 a, Vector3 b, float r0, float r1, int n, Color color, bool cap, Vector3 half)
            {
                if (Sencilla) return;
                Vector3 axis = (b - a).normalized;
                bool open = half.sqrMagnitude > 0.01f;
                Vector3 u = open ? half.normalized : Vector3.Cross(axis, Mathf.Abs(axis.y) > 0.8f ? Vector3.right : Vector3.up).normalized, v = Vector3.Cross(axis, u);
                for (int k = 0; k < n; k++)
                {
                    float p = open ? -Mathf.PI / 2f + Mathf.PI * k / n : k * Mathf.PI * 2f / n, q = p + (open ? Mathf.PI : Mathf.PI * 2f) / n;
                    Vector3 op = u * Mathf.Cos(p) + v * Mathf.Sin(p), oq = u * Mathf.Cos(q) + v * Mathf.Sin(q);
                    Quad(m, a + op * r0, b + op * r1, b + oq * r1, a + oq * r0, op + oq, color);
                    for (int i = ultimo.V.Count - 6; i < ultimo.V.Count; i++)
                    {
                        Vector3 o = ultimo.V[i] - a;
                        o -= axis * Vector3.Dot(o, axis);
                        if (o.sqrMagnitude > 0.000001f) ultimo.N[i] = o.normalized;
                    }
                    if (!cap) continue;
                    Tri(m, a, a + op * r0, a + oq * r0, -axis, color);
                    Tri(m, b, b + op * r1, b + oq * r1, axis, color);
                }
            }

            /// <summary>Triángulo de una piedra: la luz sale de su centro y no se ven las caras.</summary>
            public void Canto(int m, Vector3 a, Vector3 b, Vector3 c, Vector3 heart, Color color)
            {
                Tri(m, a, b, c, (a + b + c) / 3f - heart, color);
                for (int i = ultimo.V.Count - 3; i < ultimo.V.Count; i++) ultimo.N[i] = (ultimo.N[i] * 0.5f + (ultimo.V[i] - heart).normalized).normalized;
            }

            public void Quad(int m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 facing, Color color)
            {
                Tri(m, a, b, c, facing, color);
                Tri(m, a, c, d, facing, color);
            }

            /// <summary>Piedra rota: ocho esquinas descolocadas. 'talla', el lado mayor; asoma dos tercios.</summary>
            public void Canto(int m, Vector3 en, float talla, System.Random dice, Color color)
            {
                if (Sencilla && Fino) return;
                Quaternion giro = Quaternion.Euler((float)dice.NextDouble() * 50f - 25f, (float)dice.NextDouble() * 360f, (float)dice.NextDouble() * 50f - 25f);
                Vector3 lados = new Vector3(0.5f, 0.24f + 0.16f * (float)dice.NextDouble(), 0.3f + 0.14f * (float)dice.NextDouble()) * talla, medio = en + Vector3.up * lados.y * 0.35f;
                Vector3[] e = new Vector3[8];
                for (int k = 0; k < 8; k++)
                {
                    Vector3 q = new Vector3((k & 1) == 0 ? -1f : 1f, (k & 2) == 0 ? -1f : 1f, (k & 4) == 0 ? -1f : 1f);
                    for (int j = 0; j < 3; j++) q[j] *= 0.5f + 0.5f * (float)dice.NextDouble();
                    e[k] = medio + giro * Vector3.Scale(q, lados);
                }
                foreach (int[] c in caras) Quad(m, e[c[0]], e[c[1]], e[c[2]], e[c[3]], (e[c[0]] + e[c[1]] + e[c[2]] + e[c[3]]) / 4f - medio, color);
            }

            private static readonly int[][] caras = { new[] { 0, 1, 3, 2 }, new[] { 4, 5, 7, 6 }, new[] { 0, 1, 5, 4 }, new[] { 2, 3, 7, 6 }, new[] { 0, 2, 6, 4 }, new[] { 1, 3, 7, 5 } };

            /// <summary>Caja girada: 'u' a lo largo, 'v' hacia el lado, con la base y la tapa a su cota.</summary>
            public void Box(int m, Vector3 center, Vector3 u, Vector3 v, float w, float d, float from, float to, Color color)
            {
                if (Sencilla && (Fino || w < 0.9f && d < 0.9f && to - from < 1.2f)) return;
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

            /// <summary>Tabla vista de frente: solo la cara de fuera, los cantos y la tapa.</summary>
            public void Liston(int m, Vector3 center, Vector3 u, Vector3 v, float w, float d, float from, float to, Color color)
            {
                Vector3 a = u * (w / 2f), b = v * (d / 2f), lo = Vector3.up * from, hi = Vector3.up * to, o = new Vector3(center.x, 0f, center.z);
                Quad(m, o - a + b + lo, o + a + b + lo, o + a + b + hi, o - a + b + hi, v, color);
                if (w > to - from) Quad(m, o - a - b + hi, o + a - b + hi, o + a + b + hi, o - a + b + hi, Vector3.up, color);
                else
                    foreach (float e in new[] { -1f, 1f }) Quad(m, o + a * e - b + lo, o + a * e + b + lo, o + a * e + b + hi, o + a * e - b + hi, u * e, color);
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
            bool leaves = index == 14 || index == 15, glass = index == 13;
            if (leaves) return puebloMaterials[index] = Planta3D(name, 0.05f, 0f);
            if (index == Mancha)
            {
                Material s = new Material(Resources.Load<Shader>("Grafica/Mancha")) { name = "Pueblo mancha" };
                s.SetTexture("_Ruido", Resources.Load<Texture2D>("Acabados/ruido"));
                return puebloMaterials[index] = s;
            }
            Shader shader = Resources.Load<Shader>(glass ? "Grafica/Cristal" : "Grafica/Muro");
            Material m = shader != null ? new Material(shader) : new Material(Base());
            m.name = "Pueblo " + name;
            m.SetFloat("_Aren", arenTono);
            // Primero las fachadas y luego los suelos: lo que tapa una casa ya no se colorea.
            if (EsSuelo(index)) m.renderQueue = index == Adoquin ? 2017 : index == Losa ? 2018 : index == LosaBorde ? 2019 : 2020;
            if (index == 9 || index == 10 || index == 12 || index == LosaBorde) m.EnableKeyword("BORDE");
            m.mainTexture = index == 0 || index == Forja || glass ? Texture2D.whiteTexture : Resources.Load<Texture2D>("Foto/" + name) ?? Resources.Load<Texture2D>("Acabados/" + name);
            m.SetTexture("_Ruido", Resources.Load<Texture2D>("Acabados/ruido"));
            if (!glass)
            {
                VisteMuro(m, index);
                HondoMuro(m, index);
                m.SetFloat("_Manchas", index == 0 ? 0.25f : index == 7 || index == 9 ? 0.8f : index == 18 || index == Tabla || index == Forja || index > Cascote ? 0.4f : 0.7f);
                m.SetFloat("_Liso", index == 0 || index == Forja ? 1f : 0f);
                m.SetFloat("_Mojado", index >= 1 && index <= 6 || index == Ladrillo || index == Sillar || index == CalPlaza ? 1f : 0f);
                // Cada materia con su brillo: antes todas compartían la misma aspereza mínima y ninguna se distinguía.
                m.SetFloat("_Aspereza", index == Forja ? 0.62f : index == Adoquin ? 0.8f : index == Tabla ? 0.86f : 1f);
                m.SetFloat("_Minimo", index == Forja ? 0.4f : index == Adoquin ? 0.5f : index == Losa || index == LosaBorde ? 0.58f : index == Tabla || index >= CajaGuerra && index <= Tonel ? 0.55f : 0.78f);
                m.SetFloat("_Tope", index == Forja ? 2.2f : index == Adoquin || index == Losa || index == LosaBorde ? 0.7f : index == Tabla || index >= CajaGuerra && index <= Tonel ? 0.6f : 0.3f);
                m.SetFloat("_Reflejo", index == Forja ? 0.55f : index == Adoquin ? 0.6f : index == Losa || index == LosaBorde ? 0.6f : index == Tabla ? 0.8f : 0f);
            }
            puebloMaterials[index] = m;
            return m;
        }

        /// <summary>Cal lisa a brocha, mortero tosco y revoco viejo a corros: tools/texturas/nuevas_aren.ps1.</summary>
        private static readonly string[] RevocosAren = { "revoco_liso_aren", "revoco_tosco_aren", "revoco_viejo_aren" };

        /// <summary>Texturas de un muro o suelo: las de Arén en Arén y las de siempre en los demás pueblos.</summary>
        private void VisteMuro(Material m, int index)
        {
            if (index <= 0 || index >= 13 && index <= 15 || index == Forja || index == Mancha) return;
            bool aren = arenTono > 0f, cal = index >= 4 && index <= 6 || index == CalPlaza;
            string name = moderno && aren && index == 1 ? "piedra_v2" : moderno && aren && Empedrado(index) ? "canto_v2" : aren && index == 1 ? "mamposteria_aren" : aren && cal && index != CalPlaza ? RevocosAren[index - 4] : aren && index == 12 ? "asfalto_aren" : PuebloSurfaces[index];
            m.mainTexture = Resources.Load<Texture2D>("Foto/" + name) ?? Resources.Load<Texture2D>("Acabados/" + name);
            m.SetTexture("_Normales", Resources.Load<Texture2D>("Foto/n_" + name) ?? Resources.Load<Texture2D>("Acabados/n_" + name));
            m.SetTexture("_Mapas", Resources.Load<Texture2D>("Foto/m_" + name));
            m.SetFloat("_Metros", index == CalPlaza ? 2f : 4f);
            m.SetFloat("_Rompe", moderno && aren && index == 1 ? 1f : 0f);
            m.SetFloat("_Relieve", aren && cal && index != CalPlaza ? 0.85f : PuebloRelieve[index]);
            Oblicuo(m, "_MainTex", 8);
            Oblicuo(m, "_Normales", 4);
            Oblicuo(m, "_Mapas", 1);
            // Al pie, el revoco se cae y asoma la piedra de debajo.
            m.SetFloat("_Pelado", aren && cal ? 1f : 0f);
            if (!aren || !cal) return;
            m.SetTexture("_Bajo", Resources.Load<Texture2D>(moderno ? "Foto/piedra_v2" : "Foto/mamposteria_aren"));
            m.SetTexture("_BajoN", Resources.Load<Texture2D>(moderno ? "Foto/n_piedra_v2" : "Foto/n_mamposteria_aren"));
            m.SetFloat("_BajoMetros", moderno ? PiedraMetros : 5f);
        }

        /// <summary>Muestras de más al mirar de refilón: se notan en el color, apenas en el relieve y nada en la oclusión.</summary>
        private static void Oblicuo(Material m, string slot, int level)
        {
            Texture t = m.GetTexture(slot);
            if (t != null && t != Texture2D.whiteTexture) t.anisoLevel = level;
        }

        /// <summary>Lo que depende de la calidad elegida: juntas hondas y grano de cerca.</summary>
        private void HondoMuro(Material m, int index)
        {
            if (index == Forja || index == Mancha) return;
            bool aren = arenTono > 0f;
            m.SetFloat("_Fondo", Prefs.Quality < 2 ? 0f : aren && moderno && index == 1 ? 0.013f : aren && moderno && Empedrado(index) ? 0.012f : aren && index == 1 ? 0.0065f : PuebloFondo[index]);
            m.SetFloat("_Detalle", Prefs.Quality < 2 || index <= 0 ? 0f : index >= CajaGuerra ? 0.25f : aren && index == 1 ? 0.35f : index >= Losa ? 0.5f : 1f);
        }

        private static bool Empedrado(int index) { return index == 9 || index == Losa || index == Adoquin || index == LosaBorde; }

        private static bool EsSuelo(int index) { return index >= 9 && index <= 12 || index == Losa || index == Adoquin || index == LosaBorde; }

        private static Color Shade(Color c, float k) { return new Color(c.r * k, c.g * k, c.b * k); }

        private float[] Medidas(bool aren) { return !aren ? PuebloTiles : moderno ? ModernoTiles : ArenTiles; }

        private void PuebloReal(World world)
        {
            bool aren = CargaAren();
            moderno = session.Sim.Modern;
            LuzPueblo();
            TonoAren(aren);
            PonClima();
            obra = new Obra((float)world.Height, PuebloChunk) { Tiles = Medidas(aren) };
            obra.Suelo = (x, y) => Cota(world, x, y);
            PreparaVista(world);
            PreparaPlantas(world);
            PreparaCauces(world);
            CampoCerca(world);
            DibujaArroyos(world);
            world.Covered(1.0, 1.0);
            PreparaZonas(world, aren);
            if (aren) ArcoCastillo(world);
            RayasCarretera(world);
            if (aren) foreach (Sector s in world.Sectors) Pedestal(world, s);
            foreach (Mueble m in world.Muebles)
            {
                if (m.Breaks) continue;
                // Lo de dentro de las casas no se distingue de lejos: va con lo menudo.
                obra.Fino = world.Covered(m.X, m.Y) || m.Kind == "escombros" || m.Kind == "espantajo";
                PuebloMueble(world, m);
                obra.Fino = false;
            }
            int n = 0;
            foreach (double[] t in session.Scenario.Trees)
            {
                if (moderno && n % 150 == 60 && t[2] > 1.4) TroncoCaido(world, t, n);
                Planta1(world, t, 77 + n++);
                arbolDe.Add(new Arbol { En = ultimaParcela, Cual = ultimaParcela.Tipo.Count - 1 });
            }
            Levanta(true);
            PreparaSueltos(world);
            // Los alrededores, en trozos mayores: se ven de lejos y así son pocas piezas que dibujar.
            obra = new Obra((float)world.Height, 280f) { Tiles = Medidas(aren) };
            CampoLejos(world);
            if (aren) PuebloAfueras(world);
            // Fuera del mapa nadie distingue sus sombras: no se calculan.
            Levanta(false);
            obra = null;
        }

        /// <summary>Tarde despejada: sol cálido y sombra azulada.</summary>
        private void LuzPueblo()
        {
            sun.transform.rotation = Quaternion.Euler(37f, -42f, 0f);
            sun.color = new Color(1f, 0.94f, 0.83f);
            sun.intensity = 1.05f;
            sun.shadowStrength = 0.92f;
            RenderSettings.ambientSkyColor = new Color(0.52f, 0.61f, 0.76f);
            Shader.SetGlobalFloat("_LuzFigura", 1f);
            RenderSettings.ambientEquatorColor = new Color(0.52f, 0.52f, 0.52f);
            RenderSettings.ambientGroundColor = new Color(0.36f, 0.32f, 0.27f);
            RenderSettings.fogColor = new Color(0.7f, 0.77f, 0.83f);
            AplicaDetalle();
        }

        private int detalleVisto = -1, calidadVista = -1;

        /// <summary>Lleva a las cámaras y a los muros lo elegido en ajustes, también en plena partida.</summary>
        private void AplicaDetalle()
        {
            detalleVisto = Prefs.Detail;
            calidadVista = Prefs.Quality;
            foreach (Camera cam in Camera.allCameras)
            {
                float[] far = new float[32];
                far[CapaDetalle] = Prefs.DetailDistance;
                far[CapaMuebles] = 26f;
                far[CapaTejas] = Mathf.Min(Prefs.DetailDistance, Prefs.Quality >= 3 ? 74f : 24f + 6f * Prefs.Quality);
                cam.layerCullDistances = far;
                cam.layerCullSpherical = true;
            }
            for (int i = 0; puebloMaterials != null && i < puebloMaterials.Length; i++)
                if (puebloMaterials[i] != null && (i < 13 || i >= Losa))
                    HondoMuro(puebloMaterials[i], i);
            if (campoMaterial != null) campoMaterial.SetFloat("_Detalle", Prefs.Quality >= 2 ? 1f : 0f);
        }

        private float arenTono;

        /// <summary>
        /// Arén, más sobrio: verdes, maderas y cielo menos vivos, piedra en sombra sin llegar al negro y bruma algo más
        /// cálida. Los materiales se comparten con otros pueblos, así que el tono se quita al salir de Arén.
        /// </summary>
        private void TonoAren(bool aren)
        {
            arenTono = aren ? 1f : 0f;
            escalera = null;
            for (int i = 0; puebloMaterials != null && i < puebloMaterials.Length; i++)
                if (puebloMaterials[i] != null && i != Mancha)
                {
                    puebloMaterials[i].SetFloat("_Aren", arenTono);
                    VisteMuro(puebloMaterials[i], i);
                    if (i < 13 || i >= Losa) HondoMuro(puebloMaterials[i], i);
                }
            foreach (Material m in new[] { hojasInstancia, hierbaInstancia, troncoInstancia, campoMaterial, retratoInstancia })
                if (m != null) m.SetFloat("_Aren", arenTono);
            if (hojasInstancia != null) hojasInstancia.SetVector("_Granate", Ciruelos());
            if (skybox != null) skybox.SetFloat("_Aren", arenTono);
            Acabado.Cine = arenTono;
            if (!aren) return;
            // Sol más bajo y dorado contra una sombra fría: es lo que da volumen a las calles.
            sun.transform.rotation = Quaternion.Euler(29f, -42f, 0f);
            sun.color = new Color(1f, 0.905f, 0.77f);
            sun.intensity = 1.42f;
            RenderSettings.ambientSkyColor = new Color(0.54f, 0.61f, 0.74f);
            Shader.SetGlobalFloat("_LuzFigura", 1f);
            RenderSettings.ambientEquatorColor = new Color(0.60f, 0.60f, 0.61f);
            RenderSettings.ambientGroundColor = new Color(0.37f, 0.33f, 0.28f);
            RenderSettings.fogColor = new Color(0.66f, 0.72f, 0.785f);
        }

        private static Vector3Int Punto(Vector3 v) { return new Vector3Int(Mathf.RoundToInt(v.x * 20f), Mathf.RoundToInt(v.y * 20f), Mathf.RoundToInt(v.z * 20f)); }

        /// <summary>Suelos sin facetas: cada punto toma la normal media de los triángulos que lo tocan, también entre trozos.</summary>
        private void Alisa()
        {
            Dictionary<Vector3Int, Vector3>[] sums = new Dictionary<Vector3Int, Vector3>[16];
            for (int pass = 0; pass < 2; pass++)
                foreach (KeyValuePair<long, Trozo> pair in obra.Trozos)
                {
                    int m = (int)(pair.Key / 1000000L);
                    if (m != 9 && m != 10 && m != 12 && m != Losa && m != Adoquin && m != LosaBorde) continue;
                    int slot = (m == LosaBorde ? Losa : m) - 9;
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

        /// <summary>Une los vértices repetidos de triángulos seguidos: un cuadro pasa de seis a cuatro.</summary>
        private static Trozo Suelda(Trozo t)
        {
            Trozo r = new Trozo();
            int[] moved = new int[t.V.Count];
            for (int i = 0; i < moved.Length; i++) moved[i] = -1;
            for (int i = 0; i < t.T.Count; i++)
            {
                int v = t.T[i];
                if (moved[v] < 0)
                {
                    for (int back = Mathf.Max(0, v - 5); back < v && moved[v] < 0; back++)
                        if (moved[back] >= 0 && t.V[back].Equals(t.V[v]) && t.N[back].Equals(t.N[v]) && t.C[back].Equals(t.C[v]) && t.Uv[back].Equals(t.Uv[v]) && t.G[back].w == t.G[v].w) moved[v] = moved[back];
                    if (moved[v] < 0)
                    {
                        moved[v] = r.V.Count;
                        r.V.Add(t.V[v]);
                        r.N.Add(t.N[v]);
                        r.G.Add(t.G[v]);
                        r.Uv.Add(t.Uv[v]);
                        r.M.Add(t.M[v]);
                        r.C.Add(t.C[v]);
                    }
                }
                r.T.Add(moved[v]);
            }
            return r;
        }

        private void Levanta(bool shadows, List<Pieza> hechas = null)
        {
            Alisa();
            foreach (KeyValuePair<long, Trozo> pair in obra.Trozos)
            {
                Trozo t = Suelda(pair.Value);
                // El sombreador deshace este 0,8: así caben tonos algo más claros que la textura.
                Mesh mesh = Empaqueta("Pueblo", t.V, t.N, t.G, t.C, 0.8f, t.Uv, t.M, t.T);
                int index = (int)(pair.Key / 1000000L);
                bool fine = index >= 100;
                if (fine) index -= 100;
                GameObject holder = new GameObject("Pueblo: " + PuebloSurfaces[index]);
                holder.transform.SetParent(root.transform, false);
                if (fine) holder.layer = CapaDetalle;
                holder.AddComponent<MeshFilter>().sharedMesh = mesh;
                MeshRenderer drawn = holder.AddComponent<MeshRenderer>();
                drawn.sharedMaterial = PuebloMaterial(index);
                if (!shadows || index == 15 || index == 13 || index == Mancha || fine && index == 7 || EsSuelo(index)) drawn.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                Pieza p = Apunta(drawn);
                if (hechas != null) hechas.Add(p);
            }
        }

        // ---- terreno -----------------------------------------------------------

        /// <summary>Tramos (fila, desde, hasta) de esquinas que tienen calle o camino a menos de cuatro metros: fuera de ellos no hay firme que mallar.</summary>
        private static List<int[]> ConFirme(byte[] paving, int w, int h)
        {
            const int cerca = 4;
            List<int[]> tramos = new List<int[]>();
            int[] hasta = new int[w + 1];
            for (int i = 0; i <= w; i++) hasta[i] = -1;
            // hasta[x]: última fila a la que llega el firme de esa columna; antes de cada fila se mira cuatro por delante.
            for (int y = 0; y < cerca && y < h; y++)
                for (int x = 0; x < w; x++) if (paving[y * w + x] > 0) hasta[x] = y + cerca;
            for (int y = 0; y <= h; y++)
            {
                if (y + cerca < h)
                    for (int x = 0; x < w; x++) if (paving[(y + cerca) * w + x] > 0) hasta[x] = y + cerca * 2;
                int desde = -1, ultimo = -1;
                for (int x = 0; x < w; x++)
                {
                    if (hasta[x] < y) continue;
                    if (desde >= 0 && x - cerca > ultimo + cerca) { tramos.Add(new[] { y, Mathf.Max(0, desde - cerca), Mathf.Min(w, ultimo + cerca) }); desde = -1; }
                    if (desde < 0) desde = x;
                    ultimo = x;
                }
                if (desde >= 0) tramos.Add(new[] { y, Mathf.Max(0, desde - cerca), Mathf.Min(w, ultimo + cerca) });
            }
            return tramos;
        }

        /// <summary>Metros que hay de cada casilla empedrada a la orilla de la calle, hasta seis.</summary>
        private static float[] Orilla(byte[] paving, int w, int h)
        {
            float[] d = new float[w * h];
            for (int i = 0; i < d.Length; i++) d[i] = paving[i] == 0 ? 0f : 6f;
            for (int y = 1; y < h; y++)
                for (int x = 1; x + 1 < w; x++)
                {
                    int i = y * w + x;
                    d[i] = Mathf.Min(Mathf.Min(d[i], d[i - 1] + 1f), Mathf.Min(d[i - w] + 1f, Mathf.Min(d[i - w - 1], d[i - w + 1]) + 1.41f));
                }
            for (int y = h - 2; y >= 0; y--)
                for (int x = w - 2; x > 0; x--)
                {
                    int i = y * w + x;
                    d[i] = Mathf.Min(Mathf.Min(d[i], d[i + 1] + 1f), Mathf.Min(d[i + w] + 1f, Mathf.Min(d[i + w - 1], d[i + w + 1]) + 1.41f));
                }
            return d;
        }

        /// <summary>
        /// El arco de mampostería que sigue en pie en las ruinas. Se coloca en el hueco de la portada, donde ya se pasaba;
        /// su sitio exacto y sus medidas son una aproximación hecha a partir de fotografías.
        /// </summary>
        private void ArcoCastillo(World world)
        {
            Vector2 a = new Vector2(402.23f + arenOeste, 99.33f + arenNorte), b = new Vector2(403.87f + arenOeste, 96.17f + arenNorte), m = (a + b) / 2f, dir = (b - a).normalized;
            float g = Mathf.Max(Cota(world, a.x, a.y), Cota(world, b.x, b.y));
            Vector3 u = new Vector3(dir.x, 0f, -dir.y), v = new Vector3(-dir.y, 0f, -dir.x), at = obra.P(m.x, m.y, 0f);
            Color tone = new Color(0.95f, 0.8f, 0.64f);
            const float half = 1.4f, side = 0.7f;
            float spring = g + 2.1f, top = g + 4.2f;
            foreach (float e in new[] { -1f, 1f }) obra.Box(1, at + u * (e * (half + side / 2f)), u, v, side, 1f, g - 1.2f, top - 0.25f, tone);
            Arco(at + v * 0.5f, u, v, half, spring, half, top, 1f, 1, tone, false);
            // Remate roto.
            for (int k = 0; k < 7; k++)
            {
                float q = Propio(m.x + k * 1.7, m.y);
                obra.Box(1, at + u * (-1.8f + k * 0.6f), u, v, 0.58f, 0.7f + 0.25f * q, top - 0.3f, top + 0.05f + 0.55f * q, Shade(tone, 0.88f + 0.2f * q));
            }
        }

        /// <summary>Calles: contorno suavizado de la vía pública, 5 cm sobre la malla del suelo.</summary>
        private void PuebloFirme(World world, float[] levels)
        {
            int w = (int)world.Width, h = (int)world.Height;
            // Dentro de una casa con puerta manda su propio suelo.
            bool[] indoors = new bool[w * h];
            foreach (Planta p in world.Plantas)
                for (int y = Mathf.Max(0, (int)p.Y0); p.Hollow && y <= Mathf.Min(h - 1, (int)p.Y1); y++)
                    for (int x = Mathf.Max(0, (int)p.X0); x <= Mathf.Min(w - 1, (int)p.X1); x++)
                        if (p.Contains(x, y) && p.Contains(x + 1, y) && p.Contains(x, y + 1) && p.Contains(x + 1, y + 1)) indoors[y * w + x] = true;
            float[] centro = arenHoy ? Orilla(world.Paving, w, h) : null;
            // Solo se guarda lo que se pregunta después: si cada metro cae en el lomo de la pista.
            lomoCamino = centro == null ? null : new System.Collections.BitArray(centro.Length);
            for (int i = 0; centro != null && i < centro.Length; i++) lomoCamino[i] = centro[i] > 1.6f && centro[i] < 3.2f;
            orillaAncho = w;
            soportalesPlaza.Clear();
            foreach (Planta p in world.Plantas) if (p.Arcade && arenTono > 0f) soportalesPlaza.Add(p);
            List<int[]> tramos = ConFirme(world.Paving, w, h);
            for (int kind = 1; kind <= 3; kind++)
            {
                float[] field = new float[(w + 1) * (h + 1)];
                foreach (int[] t in tramos)
                    for (int y = t[0], x = t[1]; x <= t[2]; x++)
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
                        foreach (int[] t in tramos)
                            for (int y = t[0], x = t[1]; x <= t[2]; x++)
                                for (int k = 0; k < 9; k++)
                                    soft[y * (w + 1) + x] += field[Mathf.Clamp(y + k / 3 - 1, 0, h) * (w + 1) + Mathf.Clamp(x + k % 3 - 1, 0, w)] / 9f;
                        field = soft;
                    }
                }
                // Se malla algo más allá de la orilla media: el borde de verdad lo recorta el sombreador.
                const float corte = 0.12f;
                float lift = 0.03f + 0.015f * kind;
                // La orilla se ensucia de tierra poco a poco, en vez de acabar en un corte limpio.
                System.Func<Vector3, float> dentro = v =>
                {
                    float px = Mathf.Clamp(v.x, 0f, w - 0.001f), py = Mathf.Clamp(h - v.z, 0f, h - 0.001f);
                    int cx = (int)px, cy = (int)py, c = cy * (w + 1) + cx;
                    return Mathf.Lerp(Mathf.Lerp(field[c], field[c + 1], px - cx), Mathf.Lerp(field[c + w + 1], field[c + w + 2], px - cx), py - cy);
                };
                System.Func<Vector3, Color, Color> shore = (v, color) =>
                {
                    float f = dentro(v);
                    if (kind == 1 && centro != null)
                    {
                        // Hoy el centro de la calle es de losa gris y los lados, de piedra dorada.
                        float px = Mathf.Clamp(v.x - 0.5f, 0f, w - 1.001f), py = Mathf.Clamp(h - v.z - 0.5f, 0f, h - 1.001f);
                        int c = (int)py * w + (int)px;
                        float far = Mathf.Lerp(Mathf.Lerp(centro[c], centro[c + 1], px - (int)px), Mathf.Lerp(centro[c + w], centro[c + w + 1], px - (int)px), py - (int)py);
                        Color dorado = new Color(color.r * 1.38f, color.g * 1.03f, color.b * 0.8f, color.a), claro = new Color(color.r * 1.62f, color.g * 1.46f, color.b * 1.24f, color.a);
                        bool mayor = v.x > 195f + arenOeste && v.x < 219f + arenOeste && h - v.z > 192f + arenNorte && h - v.z < 214f + arenNorte;
                        color = Color.Lerp(dorado, color, mayor ? 0f : Mathf.SmoothStep(0f, 1f, (far - 1f) / 1.1f));
                        // Las plazas abiertas llevan un pavimento más claro.
                        if (!mayor) color = Color.Lerp(color, claro, Mathf.SmoothStep(0f, 1f, (far - 2.8f) / 2f));
                    }
                    // Pista de campo: dos rodadas claras y pisadas y, entre ellas, hierba.
                    if (kind == 2 && EnMediana(v.x, h - v.z)) color = new Color(color.r * 0.8f, color.g * 0.92f, color.b * 0.6f, color.a);
                    float clean = Mathf.Clamp01((f - 0.45f) / 0.5f + (Mathf.PerlinNoise(v.x * 0.9f, v.z * 0.9f) - 0.5f) * 0.9f);
                    // También el empedrado oscurece bajo los soportales de la plaza (en 1936 no hay otro suelo).
                    if (kind == 1) color.a = LuzSuelo(v.x, h - v.z);
                    return Color.Lerp(new Color(color.r * 0.86f, color.g * 0.73f, color.b * 0.57f, color.a), color, clean);
                };
                foreach (int[] t in tramos)
                    for (int y = t[0], x = t[1]; y < h && x < Mathf.Min(w, t[2] + 1); x++)
                    {
                        int i = y * (w + 1) + x;
                        int[] at = { i, i + 1, i + w + 2, i + w + 1 };
                        int[] ox = { x, x + 1, x + 1, x }, oy = { y, y, y + 1, y + 1 };
                        if (field[at[0]] < corte && field[at[1]] < corte && field[at[2]] < corte && field[at[3]] < corte) continue;
                        // Bajo el enlosado de la plaza no se dibuja otro suelo.
                        if (kind == 1 && arenHoy && x > 185 + arenOeste && x < 226 + arenOeste && y > 184 + arenNorte && y < 222 + arenNorte && EnPlazaMayor(x + 0.5f, y + 0.5f) > 2.4f) continue;
                        if (indoors[y * w + x] || kind == 1 && Covered(world, x, y, w, h)) continue;
                        List<Vector3> polygon = new List<Vector3>(8);
                        for (int k = 0; k < 4; k++)
                        {
                            int n = (k + 1) % 4;
                            float a = field[at[k]], b = field[at[n]];
                            Vector3 p = obra.P(ox[k], oy[k], levels[at[k]] + lift), q = obra.P(ox[n], oy[n], levels[at[n]] + lift);
                            if (a >= corte) polygon.Add(p);
                            if ((a >= corte) != (b >= corte)) polygon.Add(Vector3.Lerp(p, q, (corte - a) / (b - a)));
                        }
                        float worn = 0.84f + 0.3f * Mathf.PerlinNoise(x * 0.21f + 40f, y * 0.21f);
                        Color tone = kind == 1 ? Shade(new Color(1.18f, 1.18f, 1.2f), worn) : kind == 2 ? Shade(new Color(0.94f, 0.9f, 0.84f), worn) : Shade(new Color(1.2f, 1.2f, 1.22f), 0.94f + (worn - 0.84f) * 0.3f);
                        for (int k = 1; k + 1 < polygon.Count; k++)
                        {
                            obra.Tri(kind == 1 ? 9 : kind == 2 ? 10 : 12, polygon[0], polygon[k], polygon[k + 1], Vector3.up, tone);
                            if (arenTono > 0f) obra.Retinta(shore);
                            obra.Orilla(dentro);
                        }
                    }
            }
            if (centro != null && arenTono > 0f) FranjaDeLosa(world, levels, centro, tramos, w, h);
        }

        /// <summary>Las calles de hoy llevan por el centro una franja de losa gris entre dos orillas de piedra menuda. Va un centímetro sobre el empedrado.</summary>
        private void FranjaDeLosa(World world, float[] levels, float[] centro, List<int[]> tramos, int w, int h)
        {
            const float ancho = 1.65f;
            float[] far = new float[(w + 1) * (h + 1)];
            foreach (int[] t in tramos)
                for (int y = t[0], x = t[1]; x <= t[2]; x++)
                {
                    // Media de las casillas de alrededor: sin ella la franja salía dentada.
                    float sum = 0f;
                    bool street = true;
                    for (int k = 0; k < 16; k++)
                    {
                        int c = Mathf.Clamp(y - 2 + k / 4, 0, h - 1) * w + Mathf.Clamp(x - 2 + k % 4, 0, w - 1);
                        sum += centro[c] / 16f;
                        street &= world.Paving[c] < 2;
                    }
                    far[y * (w + 1) + x] = street ? Mathf.Clamp01(0.5f + (sum - ancho) * 0.9f) : 0f;
                }
            System.Func<Vector3, float> dentro = v =>
            {
                float px = Mathf.Clamp(v.x, 0f, w - 0.001f), py = Mathf.Clamp(h - v.z, 0f, h - 0.001f);
                int cx = (int)px, cy = (int)py, c = cy * (w + 1) + cx;
                return Mathf.Lerp(Mathf.Lerp(far[c], far[c + 1], px - cx), Mathf.Lerp(far[c + w + 1], far[c + w + 2], px - cx), py - cy);
            };
            foreach (int[] t in tramos)
                for (int y = t[0], x = t[1]; y < h && x < Mathf.Min(w, t[2] + 1); x++)
                {
                    int i = y * (w + 1) + x;
                    if (world.Paving[y * w + x] != 1 || Mathf.Max(Mathf.Max(far[i], far[i + 1]), Mathf.Max(far[i + w + 1], far[i + w + 2])) < 0.2f) continue;
                    if (EnPlazaMayor(x + 0.5f, y + 0.5f) > -1.2f || Covered(world, x, y, w, h)) continue;
                    Vector3[] v =
                    {
                        obra.P(x, y, levels[i] + 0.056f), obra.P(x + 1, y, levels[i + 1] + 0.056f),
                        obra.P(x + 1, y + 1, levels[i + w + 2] + 0.056f), obra.P(x, y + 1, levels[i + w + 1] + 0.056f)
                    };
                    float worn = 0.9f + 0.24f * Mathf.PerlinNoise(x * 0.21f + 40f, y * 0.21f);
                    for (int k = 1; k < 3; k++)
                    {
                        obra.Tri(Losa, v[0], v[k], v[k + 1], Vector3.up, Color.white);
                        obra.Retinta((at, c) => new Color(1.42f * worn, 1.34f * worn, 1.22f * worn, LuzSuelo(at.x, h - at.z)));
                        obra.Orilla(dentro);
                    }
                }
        }

        private System.Collections.BitArray lomoCamino;
        private int orillaAncho;

        /// <summary>El lomo de hierba entre las rodadas de una pista, solo en el monte de Sobrecastell y de Berganuy.</summary>
        private bool EnMediana(float x, float y)
        {
            if (lomoCamino == null || arenNorte + arenOeste <= 0f || y >= arenNorte - 2f && y < arenNorte + 890f && x >= arenOeste - 2f && x < arenOeste + 1130f) return false;
            int at = (int)y * orillaAncho + (int)x;
            if (at < 0 || at >= lomoCamino.Length || FirmeEn(x, y) != 2) return false;
            return lomoCamino[at] && Mathf.PerlinNoise(x * 0.17f, y * 0.17f + 50f) > 0.34f;
        }

        private int FirmeEn(float x, float y) { return session.Sim.World.Paving[(int)y * orillaAncho + (int)x]; }

        private static bool Covered(World world, int x, int y, int w, int h)
        {
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                    if (world.Paving[Mathf.Clamp(y + dy, 0, h - 1) * w + Mathf.Clamp(x + dx, 0, w - 1)] < 2) return false;
            return true;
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

            /// <summary>Más allá de lo medido se repite del revés: alargar el último valor dejaba los montes a rayas.</summary>
            private static float Espejo(float u, float most)
            {
                u = Mathf.Abs(u);
                return Mathf.Clamp(u > most ? 2f * most - u : u, 0f, most);
            }

            public int Cell(float x, float y)
            {
                return (int)V[(int)Espejo((y - Y) / Step, H - 0.001f) * W + (int)Espejo((x - X) / Step, W - 0.001f)];
            }

            public float At(float x, float y)
            {
                float u = Espejo((x - X) / Step, W - 1.001f), v = Espejo((y - Y) / Step, H - 1.001f);
                int i = (int)u, j = (int)v;
                float a = Mathf.Lerp(V[j * W + i], V[j * W + i + 1], u - i), b = Mathf.Lerp(V[(j + 1) * W + i], V[(j + 1) * W + i + 1], u - i);
                return Mathf.Lerp(a, b, v - j);
            }
        }

        private Rejilla valle, cubiertaCerca, cubiertaLejos;

        /// <summary>Árboles de hoja granate de la Plaza de la Iglesia.</summary>
        private Vector4 Ciruelos() { return arenHoy ? new Vector4(307f + arenOeste, (float)session.Sim.World.Height - 285f - arenNorte, 17f, 1f) : new Vector4(0f, 0f, 0f, 0f); }

        /// <summary>El Arén de hoy, no el de 1936: con tendido eléctrico en las fachadas y ciruelos de hoja granate en la plaza.</summary>
        private bool arenHoy;

        private bool CargaAren()
        {
            string map = GameSession.MapName(session.Scenario);
            bool grande = map == "Arén, Berganuy y Sobrecastell" || map == "Arén grande v2";
            arenHoy = grande || map == "Arén real actual" || map == "Arén pequeño v2";
            bool aren = arenHoy || map == "Arén 1936";
            // Los datos de Arén tienen su cero en la esquina noroeste del mapa del pueblo; el grande empieza más al norte y más al oeste, y 20 m más abajo.
            arenNorte = grande ? 1350f : 0f;
            arenOeste = grande ? 3100f : 0f;
            casaAmarilla = new Vector2(342f + arenOeste, 274f + arenNorte);
            valle = aren ? Rejilla.Read("valle", false) : null;
            cubiertaCerca = aren ? Rejilla.Read("cubierta_cerca", true) : null;
            cubiertaLejos = aren ? Rejilla.Read("cubierta_lejos", true) : null;
            foreach (Rejilla g in new[] { valle, cubiertaCerca, cubiertaLejos }) if (g != null) { g.X += (int)arenOeste; g.Y += (int)arenNorte; }
            for (int i = 0; grande && valle != null && i < valle.V.Length; i++) valle.V[i] += 20f;
            return aren;
        }

        /// <summary>Metros que el pueblo está más al sur y más al este que en su propio mapa.</summary>
        private float arenNorte, arenOeste;

        /// <summary>La que cierra la Plaza de la Iglesia.</summary>
        private static Vector2 casaAmarilla;

        /// <summary>Cota del suelo: la del núcleo dentro del mapa y, fuera, la del valle empalmada en 60 m.</summary>
        private float Cota(World world, double px, double py)
        {
            float x = (float)px, y = (float)py, ex = Mathf.Clamp(x, 0f, (float)world.Width), ey = Mathf.Clamp(y, 0f, (float)world.Height);
            float level = (float)world.Ground(ex, ey);
            if (valle == null || (ex == x && ey == y)) return level;
            float t = Mathf.Clamp01(Mathf.Sqrt((x - ex) * (x - ex) + (y - ey) * (y - ey)) / 60f);
            return Mathf.Lerp(level, valle.At(x, y), t * t * (3f - 2f * t));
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
                // Las coordenadas y van en los puestos impares.
                for (int i = 0; i < v.Length; i++) v[i] += i % 2 == 1 ? arenNorte : arenOeste;
                n++;
                // Lo que en el mapa grande cae dentro ya viene en su escenario.
                bool dentro = p[0] != "camino" && v[0] > 0.0 && v[0] < w && v[1] > 0.0 && v[1] < h;
                for (int i = 0; dentro && p[0] == "casa" && i < v.Length; i += 2) dentro = v[i] > 2.0 && v[i] < w - 2.0 && v[i + 1] > 2.0 && v[i + 1] < h - 2.0;
                if (dentro) continue;
                if (p[0] == "arbol")
                {
                    Planta1(world, v, 5000 + n);
                }
                else if (p[0] == "casa")
                {
                    Planta house = new Planta("solar", p[1], double.Parse(p[2], System.Globalization.CultureInfo.InvariantCulture), v, -1, 0.0);
                    // Nunca se está cerca: solo la versión sencilla, y sin sombra.
                    siluetas = new Obra(h, 100000f);
                    sencillo = obra.Sencilla = true;
                    PuebloEdificio(world, house, new System.Random(31 * n));
                    sencillo = obra.Sencilla = false;
                    siluetas = null;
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
                    obra.Quad(10, obra.P(q.x - side.x, q.y - side.y, gq), obra.P(r.x - side.x, r.y - side.y, gr), obra.P(r.x + side.x, r.y + side.y, gr), obra.P(q.x + side.x, q.y + side.y, gq), Vector3.up, new Color(1.05f, 1f, 0.92f));
                }
            }
        }

        private static bool EnSurcos(List<Mueble> near, float x, float y)
        {
            foreach (Mueble m in near)
                if (m.Crop ? EnCultivo(m, x, y) : Mathf.Abs(x - (float)m.X) < 1.6f && Mathf.Abs(y - (float)m.Y) < 1.6f) return true;
            return false;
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
                bool aren = arenTono > 0f;
                Color tone = Shade(aren ? new Color(1.12f, 0.96f, 0.78f) : new Color(1.02f, 0.97f, 0.88f), Next(dice, 0.86f, 1.04f));
                // Las dos caras de sillares y, dentro, el relleno, que queda más bajo o más alto.
                obra.Box(aren ? 1 : 2, obra.P(m.x, m.y, 0f), u, v, run, width, g - 1.2f, g + high * 0.86f, tone);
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
            int n = Mathf.CeilToInt(size / 2f);
            for (int i = 0; i <= n; i++) lines.Add(size * i / n);
            for (int i = 1; i < outward.Length; i++) lines.Add(size + outward[i]);
            return lines;
        }

        // ---- edificios ---------------------------------------------------------

        private static float Next(System.Random r, float min, float max) { return min + (float)r.NextDouble() * (max - min); }

        /// <summary>
        /// Colores de Arén tal como se ven hoy en la calle: revocos crema, blancos y salmón, piedra dorada e iglesia rojiza.
        /// El reparto casa por casa es aproximado, no el documentado.
        /// </summary>
        private static Color TonoCasa(Planta p, Color tone)
        {
            float q = Propio(p.X0 * 1.7, p.Y0 + 3.1), k = tone.r;
            switch (p.Style)
            {
                case "silleria":
                case "campanario": return new Color(0.8f, 0.74f, 0.76f);
                // De la piedra gris rosada a la dorada, según la casa.
                case "mamposteria": return Color.Lerp(new Color(0.93f, 0.92f, 0.95f), new Color(1.02f, 0.91f, 0.82f), q) * k;
                case "corral": return new Color(1.02f, 0.94f, 0.83f) * k;
                case "almagre": return new Color(0.92f, 0.5f, 0.3f) * k;
                case "escuela": return new Color(1.06f, 0.95f, 0.74f);
                case "cochera": return new Color(1.1f, 0.94f, 0.72f);
                case "blanco": return (q < 0.6f ? new Color(1.1f, 1.08f, 1.03f) : new Color(1.08f, 1.01f, 0.9f)) * k;
                // La casa amarilla que cierra la Plaza de la Iglesia.
                case "ocre" when p.Contains(casaAmarilla.x, casaAmarilla.y): return new Color(1.2f, 0.88f, 0.38f);
                case "ocre": return (q < 0.45f ? new Color(1.06f, 0.82f, 0.64f) : q < 0.8f ? new Color(1.08f, 0.96f, 0.74f) : new Color(1.02f, 0.88f, 0.62f)) * k;
                default: return (q < 0.5f ? new Color(1.02f, 0.92f, 0.78f) : q < 0.8f ? new Color(0.98f, 0.9f, 0.8f) : new Color(1.02f, 0.84f, 0.7f)) * k;
            }
        }

        private void PuebloEdificio(World world, Planta p, System.Random dice)
        {
            int n = p.Sides;
            enPlaza = arenTono > 0f;
            obra.Encala = enPlaza;
            obra.Corre = enPlaza ? new Vector2(Propio(p.X0, p.Y1), Mathf.Floor(Propio(p.X1, p.Y0) * 8f) / 8f) : Vector2.zero;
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
            if (p.Arcade)
            {
                // Los arcos se miden desde la franja que se pisa: por detrás la ladera puede subir varios metros.
                double[] s = p.Side(p.DoorEdge);
                high = float.MinValue;
                foreach (double t in new[] { 0.0, 0.5, 1.0 })
                    foreach (double q in new[] { 0.0, p.Depth })
                        high = Mathf.Max(high, Cota(world, s[0] + s[2] * s[4] * t - s[3] * q, s[1] + s[3] * s[4] * t + s[2] * q));
            }
            float eaves = low + (float)p.Eaves;
            // La iglesia es de mampostería con esquinas de sillares, como el resto del pueblo.
            int surface = p.Style == "mamposteria" || p.Style == "corral" || p.Style == "silleria" || p.Style == "campanario" ? 1
                : p.Style == "ocre" || p.Style == "almagre" || p.Style == "cochera" || p.Style == "escuela" ? 5 : p.Style == "revoco" ? 6 : p.Style == "nave" ? (Propio(p.X0, p.Y0) < 0.4f ? 1 : 6) : 4;
            Color tone = Shade(Color.white, Next(dice, 0.88f, 1.06f));
            if (p.Style == "almagre") tone = new Color(0.94f, 0.79f, 0.72f) * Next(dice, 0.92f, 1.02f);
            if (p.Style == "cochera") tone = new Color(1.2f, 1.04f, 0.86f);
            // Un punto por debajo del blanco: a pleno sol la cal no debe quemarse.
            if (arenTono > 0f) tone = Shade(Museo(p) ? new Color(1.16f, 1f, 0.8f) : TonoCasa(p, tone), 0.84f);
            // De la casa anterior no se hereda nada: las torres salen de aquí antes de elegir el suyo.
            remate = 0;
            if (p.Style == "campanario")
            {
                if (EnBerganuy(p)) TorreRural(ring, low, eaves, tone);
                else PuebloCampanario(p, ring, low, eaves, tone);
                if (sencillo) Silueta(p, ring, v => eaves + 3.5f, low - 1.5f);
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
            // La iglesia: nave central más pina y naves laterales tendidas.
            bool church = arenTono > 0f && p.Style == "silleria" && p.Hollow && !EnBerganuy(p);
            quiebros = church ? new[] { -NaveMedia, 0f, NaveMedia } : new[] { 0f };
            if (church) top = v =>
            {
                float t = Mathf.Abs(Vector2.Dot(v, across) - middle);
                return eaves + (t < NaveMedia ? Mathf.Lerp(NaveCumbre, NaveQuiebro, t / NaveMedia) : Mathf.Lerp(NaveQuiebro, 0f, (t - NaveMedia) / Mathf.Max(0.5f, half - NaveMedia)));
            };

            obra.Alero = eaves;
            huecosDentro.Clear();
            brechas.Clear();
            bool passage = p.Kind == "pasadizo";
            float under = passage ? high + 3f : low - 1.5f;
            // Casa enlucida sobre un bajo de piedra vista: muy común en el pueblo.
            bool plaster = surface > 2 && p.Style != "cochera" && p.Style != "escuela" && p.Style != "nave", plinth = plaster && !Actual(p) && p.Eaves > 5.5 && dice.NextDouble() < (arenTono > 0f ? 0.62 : 0.5);
            // La casa de al lado del museo: bajo ocre y pisos blancos.
            bool twoTone = DosColores(p);
            int lower = twoTone ? 5 : 1;
            Color lowerTone = twoTone ? tone : Color.white;
            if (twoTone)
            {
                plinth = true;
                surface = 4;
                tone = new Color(0.92f, 0.9f, 0.86f);
            }
            remate = Remate(p, surface);
            // Bajo pintado de almagre, ocre o gris y pisos claros, como la casa de la esquina de la plaza.
            if (remate == 1 && !plinth && p.Eaves > 5.5 && Propio(p.X1 * 1.9, p.Y0 * 0.7) < 0.4f)
            {
                float q = Propio(p.Y1, p.X1 * 0.3);
                plinth = true;
                lower = 5;
                lowerTone = q < 0.4f ? new Color(0.94f, 0.58f, 0.4f) : q < 0.75f ? new Color(0.92f, 0.74f, 0.52f) : new Color(0.72f, 0.69f, 0.65f);
            }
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
            if (arenTono > 0f) trim = surface == 1 || surface == 2 ? new Color(0.57f, 0.52f, 0.47f) : new Color(0.6f, 0.57f, 0.52f);
            if (Museo(p)) wood = new Color(0.34f, 0.19f, 0.13f);
            for (int i = 0; i < n; i++)
            {
                Vector2 a = ring[i], b = ring[(i + 1) % n];
                double[] s = p.Side(i);
                float length = (float)s[4];
                Vector3 outside = new Vector3((float)s[3], 0f, (float)s[2]);
                List<float> cuts = new List<float> { 0f, length };
                float da = Vector2.Dot(a, across) - middle, db = Vector2.Dot(b, across) - middle;
                foreach (float z in quiebros)
                    if ((da - z) * (db - z) < 0f) cuts.Add(length * (da - z) / (da - db));
                float d0 = -1f, d1 = -1f;
                if (p.Hollow && i == p.DoorEdge && !sencillo)
                {
                    d0 = (float)(p.DoorOffset - Planta.DoorWidth / 2.0);
                    d1 = d0 + (float)Planta.DoorWidth;
                    cuts.Add(d0);
                    cuts.Add(d1);
                }
                huecos.Clear();
                portales.Clear();
                fachadaHonda = p.Hollow ? PuebloWall : 0.2f;
                fachadaPiel = surface;
                fachadaTono = tone;
                if (p.Style != "corral") Fachada(world, p, i, i == front, high, eaves, trim, wood, dice);
                if (p.Hollow) huecosDentro.Add(huecos.ToArray());
                if (tocada && moderno && !passage && p.Style != "corral") EligeBrecha(world, p, i, d0, d1);
                foreach (float[] v in huecos)
                {
                    cuts.Add(v[0]);
                    cuts.Add(v[1]);
                }
                cuts.Sort();
                for (int k = 0; k + 1 < cuts.Count; k++)
                {
                    if (cuts[k + 1] - cuts[k] < 0.005f) continue;
                    Vector2 q = Vector2.Lerp(a, b, cuts[k] / length), r = Vector2.Lerp(a, b, cuts[k + 1] / length);
                    float mid = (cuts[k] + cuts[k + 1]) / 2f;
                    float bottom = mid > d0 && mid < d1 ? sill + PuebloDoorHeight : p.Arcade && i == p.DoorEdge ? high + PuebloArcade : under;
                    // El paño, partido por los huecos que caen en esta vertical.
                    float at = bottom;
                    while (true)
                    {
                        float[] next = null;
                        foreach (float[] v in huecos)
                            if (mid > v[0] && mid < v[1] && v[3] > at && (next == null || v[2] < next[2])) next = v;
                        float lim = next == null ? Mathf.Min(top(q), top(r)) : next[2];
                        if (plinth && at < stone && at < lim)
                        {
                            float to_ = Mathf.Min(stone, lim);
                            obra.Quad(lower, obra.P(q.x, q.y, at), obra.P(r.x, r.y, at), obra.P(r.x, r.y, to_), obra.P(q.x, q.y, to_), outside, lowerTone);
                            at = to_;
                        }
                        if (next == null) obra.Quad(surface, obra.P(q.x, q.y, at), obra.P(r.x, r.y, at), obra.P(r.x, r.y, top(r)), obra.P(q.x, q.y, top(q)), outside, tone);
                        else if (at < lim) obra.Quad(surface, obra.P(q.x, q.y, at), obra.P(r.x, r.y, at), obra.P(r.x, r.y, lim), obra.P(q.x, q.y, lim), outside, tone);
                        if (next == null) break;
                        at = next[3];
                    }
                }
            }
            if (p.Style != "silleria" && p.Style != "corral")
                for (int i = 0; i < n; i++) Remates(world, p, i, ridge, top);
            if (Actual(p)) { }
            else if (enPlaza && !passage && !p.Arcade && remate == 1) { }
            else if (enPlaza && !passage && !p.Arcade) EsquinasGruesas(ring, low - 0.5f, eaves - 0.1f, surface != 1);
            else if (p.Style == "mamposteria" && !passage && Propio(p.X0, p.Y1) < 0.6f) Esquinas(ring, low - 0.5f, eaves - 0.1f, arenTono > 0f ? new Color(0.86f, 0.78f, 0.69f) : new Color(0.74f, 0.71f, 0.66f));
            if (passage) Pasadizo(world, p, under, surface, tone);
            if (p.Arcade) Soportal(p, ring, low, high, surface, tone, wood);
            if (p.Style == "silleria" && !EnBerganuy(p)) EsquinasLadrillo(ring, low - 0.5f, eaves - 0.1f);
            if (passage)
            {
                foreach (int[] t in Triangulate(ring))
                    obra.Tri(8, obra.P(ring[t[0]].x, ring[t[0]].y, under), obra.P(ring[t[1]].x, ring[t[1]].y, under), obra.P(ring[t[2]].x, ring[t[2]].y, under), Vector3.down, new Color(0.7f, 0.65f, 0.6f));
            }
            // El interior tiene su propio azar: así la casa sencilla y la completa salen con el mismo tejado.
            if (p.Hollow && !sencillo) Interior(world, p, ring, sill, Mathf.Min(eaves - 0.15f, p.Style == "silleria" ? float.MaxValue : sill + PuebloCeiling), wood, new System.Random((int)(p.X0 * 31.0) ^ (int)(p.Y0 * 977.0)));
            if (sencillo) Silueta(p, ring, top, passage ? under : p.Arcade ? high + PuebloArcade : low - 1.5f);
            Tejado(world, p, ring, top, across, middle, dice);
            if (tocada) Averias(world, p, ring, top);
            if (p.Style != "corral" && p.Style != "silleria" && p.Style != "nave" && !passage && dice.NextDouble() < 0.6)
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
            enPlaza = obra.Encala = false;
            obra.Corre = Vector2.zero;
        }

        private int remate;

        /// <summary>La casa de al lado del museo: bajo almagre y pisos blancos.</summary>
        private bool DosColores(Planta p) { return arenTono > 0f && p.Style == "almagre" && p.Eaves < 14.0; }

        /// <summary>
        /// Cómo remata sus huecos cada casa de Arén, según se ve en las fotos: la enlucida, casi siempre lisa (sin sillares,
        /// alféizar fino); la de mampostería, a menudo con un madero por dintel. 0, con marco de piedra; 1, lisa; 2, madero.
        /// </summary>
        private int Remate(Planta p, int surface)
        {
            if (!enPlaza || Actual(p) || p.Arcade || p.Hollow && p.Style == "silleria" || p.Style == "cochera" || p.Style == "escuela" || p.Style == "nave" || p.Style == "almagre") return 0;
            float q = Propio(p.X0 * 2.7, p.Y1 * 1.3);
            return surface > 2 ? (q < 0.7f ? 1 : 0) : surface == 1 && q < 0.5f ? 2 : 0;
        }

        /// <summary>Obra de los años setenta junto a la carretera nacional: sin sillares en esquinas ni marcos, y con persianas.</summary>
        private bool Actual(Planta p) { return arenHoy && arenOeste > 0f && p.X0 > arenOeste && p.Y0 > arenNorte + 690f && p.Style != "corral"; }

        /// <summary>El edificio de los tres arcos apuntados de la Plaza Mayor.</summary>
        private bool Museo(Planta p) { return arenTono > 0f && p.Arcade && p.Shape == "apuntado"; }

        /// <summary>La casa del porche de vigas, enfrente: todas las persianas de color verde agua.</summary>
        private bool Azules(Planta p) { return arenTono > 0f && p.Arcade && p.Shape == "dintel"; }

        /// <summary>Franja acristalada bajo el alero del museo, de la reforma moderna: solo en el pueblo de hoy.</summary>
        private void Mirador(Vector3 origin, Vector3 u, Vector3 outward, float length, float eaves)
        {
            float y0 = eaves - 0.85f, y1 = eaves - 0.08f;
            Color iron = new Color(0.2f, 0.21f, 0.22f);
            Vector3 a = origin + u * 0.12f + outward * 0.03f, b = origin + u * (length - 0.12f) + outward * 0.03f;
            obra.Quad(13, a + Vector3.up * y0, b + Vector3.up * y0, b + Vector3.up * y1, a + Vector3.up * y1, outward, new Color(0.16f, 0.2f, 0.22f));
            int panes = Mathf.Max(2, Mathf.RoundToInt(length / 1.2f));
            for (int k = 0; k <= panes; k++) obra.Box(0, Vector3.Lerp(a, b, k / (float)panes), u, outward, 0.06f, 0.1f, y0, y1, iron);
            foreach (float y in new[] { y0 - 0.05f, y1 - 0.01f }) obra.Box(0, (a + b) / 2f, u, outward, length - 0.18f, 0.12f, y, y + 0.06f, iron);
        }

        /// <summary>
        /// Losas grises entre fajas de canto de la Plaza Mayor de hoy. Se ven así en la calle; el número y el tamaño exactos
        /// de los paños son aproximados.
        /// </summary>
        private void PuebloLosas(World world, float[] levels)
        {
            if (!arenHoy) return;
            int w = (int)world.Width, h = (int)world.Height;
            // La misma altura que los triángulos del empedrado, para no hundirse ni flotar.
            System.Func<Vector2, float> suelo = v =>
            {
                int cx = Mathf.Clamp((int)v.x, 0, w - 1), cy = Mathf.Clamp((int)v.y, 0, h - 1), i = cy * (w + 1) + cx;
                float fu = v.x - cx, fv = v.y - cy, a = levels[i], c = levels[i + w + 2];
                return fu > fv ? a + (levels[i + 1] - a) * fu + (c - levels[i + 1]) * fv : a + (levels[i + w + 1] - a) * fv + (c - levels[i + w + 1]) * fu;
            };
            Enlosado(world, levels, suelo);
        }

        /// <summary>Huecos del lado que se está levantando: desde, hasta, abajo y arriba.</summary>
        private readonly List<float[]> huecos = new List<float[]>();
        /// <summary>Los de cada lado de la casa con puerta, para abrirlos también por dentro.</summary>
        private readonly List<float[][]> huecosDentro = new List<float[][]>();
        private int fachadaPiel;
        private float fachadaHonda;
        private Color fachadaTono;

        /// <summary>Hueco de verdad en el muro, con sus cuatro caras de fondo.</summary>
        private void Hueco(Vector3 origin, Vector3 u, Vector3 outward, float a, float b, float y0, float y1, float deep, int m, Color tone)
        {
            if (sencillo) return;
            huecos.Add(new[] { a, b, y0, y1 });
            Vector3 p = origin + u * a, q = origin + u * b, back = -outward * deep, lo = Vector3.up * y0, hi = Vector3.up * y1;
            bool clean = obra.Limpio;
            obra.Limpio = true;
            obra.Quad(m, p + lo, p + hi, p + hi + back, p + lo + back, u, tone);
            obra.Quad(m, q + lo, q + hi, q + hi + back, q + lo + back, -u, tone);
            obra.Quad(m, p + hi, q + hi, q + hi + back, p + hi + back, Vector3.down, Shade(tone, 0.85f));
            obra.Quad(3, p + lo, q + lo, q + lo + back, p + lo + back, Vector3.up, Color.white);
            obra.Limpio = clean;
        }

        /// <summary>Delante de ese punto de la fachada hay aire: no es medianera.</summary>
        private static bool Outdoors(World world, Planta p, int side, double along)
        {
            double[] s = p.Side(side);
            double x = s[0] + s[2] * along + s[3] * 0.8, y = s[1] + s[3] * along - s[2] * 0.8;
            if (x < 0.5 || y < 0.5 || x > world.Width - 0.5 || y > world.Height - 0.5) return true;
            foreach (Planta o in world.Plantas)
                if (x > o.X0 && x < o.X1 && y > o.Y0 && y < o.Y1 && o != p && o.Kind != "pasadizo" && o.Contains(x, y)) return false;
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
                obra.Luz = enPlaza ? 0.5f : 1f;
                obra.Quad(surface, q + back, r + back, rt + back, qt + back, -outward, tone);
                obra.Luz = 1f;
                if (enPlaza) continue;
                obra.Quad(3, q, r, r + back, q + back, middle + Vector3.up * spring - (q + r) / 2f, ashlar);
                // Dovelas, un poco salidas.
                float wx = (half + 0.3f) / half, wy = (rise + 0.27f) / rise;
                Vector3 qo = middle + u * (a.x * wx) + Vector3.up * Mathf.Min(top, spring + a.y * wy), ro = middle + u * (b.x * wx) + Vector3.up * Mathf.Min(top, spring + b.y * wy);
                Color c = Shade(ashlar, 0.88f + 0.05f * (k * 5 % 4));
                obra.Quad(3, q + outward * 0.04f, r + outward * 0.04f, ro + outward * 0.04f, qo + outward * 0.04f, outward, c);
                obra.Quad(3, q + back - outward * 0.04f, r + back - outward * 0.04f, ro + back - outward * 0.04f, qo + back - outward * 0.04f, -outward, c);
            }
            if (enPlaza) Dovelas(middle, u, outward, half, spring, rise, top, thick, pointed);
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
                // Dos bocas seguidas comparten pilar en la esquina: sin sitio para él, las dovelas de un arco se metían en las del otro.
                bool esquina = mouths.Contains((mouths[k] + 1) % p.Sides) || mouths.Contains((mouths[k] + p.Sides - 1) % p.Sides);
                float length = (float)s[4], jamba = esquina && length > 2.6f ? 0.62f : 0.2f, half = length / 2f - jamba, ground = grounds[k];
                bool pointed = away > 10f && (k == first || k == second) && ground <= Mathf.Min(grounds[first], grounds[second]);
                float crown = Mathf.Min(under - 0.12f, ground + 3.05f), rise = pointed ? Mathf.Min(half * 1.25f, 2f) : Mathf.Min(half, 1.35f), spring = crown - rise;
                Arco(centers[k], u, outward, half, spring, rise, under + 0.01f, 0.55f, surface, tone, pointed);
                foreach (float e in new[] { -1f, 1f })
                {
                    Vector3 pilar = centers[k] + u * (e * (length / 2f - jamba / 2f)) - outward * 0.255f;
                    obra.Box(3, pilar, u, outward, jamba + 0.02f, 0.59f, ground - 1.2f, spring, new Color(0.9f, 0.8f, 0.69f));
                    if (jamba > 0.3f) obra.Box(surface, pilar, u, outward, jamba, 0.55f, spring, under + 0.01f, tone);
                }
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

        /// <summary>Canes de madera bajo el alero.</summary>
        private void Remates(World world, Planta p, int side, Vector2 ridge, System.Func<Vector2, float> top)
        {
            double[] s = p.Side(side);
            float length = (float)s[4];
            if (length < 1f) return;
            Vector3 u = new Vector3((float)s[2], 0f, -(float)s[3]), outward = new Vector3((float)s[3], 0f, (float)s[2]);
            Color timber = new Color(0.7f, 0.6f, 0.5f);
            obra.Fino = true;
            if (Mathf.Abs((float)s[2] * ridge.x + (float)s[3] * ridge.y) > 0.7f)
                for (float d = 0.3f; d < length; d += arenTono > 0f ? 0.5f : 0.8f)
                {
                    if (!Outdoors(world, p, side, d)) continue;
                    Vector2 at = new Vector2((float)(s[0] + s[2] * d), (float)(s[1] + s[3] * d));
                    if (arenTono > 0f) obra.Box(TablaPlaza, obra.P(at.x, at.y, 0f) + outward * 0.22f, u, outward, 0.1f, 0.46f, top(at) - 0.24f, top(at) - 0.1f, timber);
                    else obra.Box(8, obra.P(at.x, at.y, 0f) + outward * 0.14f, u, outward, 0.11f, 0.3f, top(at) - 0.2f, top(at) - 0.04f, timber);
                }
            obra.Fino = false;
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
                if (enPlaza) PilarSillares(origin + u * (pillar / 2f + bay * i) - outward * (pillar / 2f), u, outward, pillar, low - 1.5f, low, p.Shape == "dintel" ? high + 2.36f : Mathf.Max(low + 1f, spring));
                else obra.Box(1, origin + u * (pillar / 2f + bay * i) - outward * (pillar / 2f), u, outward, pillar, pillar, low - 1.5f, top, arenTono > 0f && surface == 1 ? new Color(tone.r * 1.04f, tone.g * 0.88f, tone.b * 0.82f) : tone);
            for (int i = 0; i < p.Arches; i++)
            {
                Vector3 middle = origin + u * (pillar / 2f + bay * (i + 0.5f));
                if (p.Shape == "dintel")
                {
                    // Viga de madera de pilar a pilar.
                    obra.Box(surface, middle - outward * (pillar / 2f), u, outward, half * 2f, pillar, high + 2.62f, top, tone);
                    obra.Tumbada = true;
                    obra.Box(TablaPlaza, middle - outward * (pillar / 2f - 0.03f), u, outward, half * 2f + 0.5f, pillar, high + 2.36f, high + 2.63f, enPlaza ? new Color(0.85f, 0.72f, 0.6f) : new Color(0.7f, 0.62f, 0.55f));
                    obra.Tumbada = false;
                }
                else Arco(middle, u, outward, half, spring, rise, top, pillar, surface, tone, p.Shape == "apuntado");
            }
            // Sobre los pilares sigue el muro.
            if (enPlaza)
                for (int i = 0; i <= p.Arches; i++) obra.Box(surface, origin + u * (pillar / 2f + bay * i) - outward * (pillar / 2f), u, outward, pillar, pillar - 0.002f, p.Shape == "dintel" ? high + 2.36f : Mathf.Max(low + 1f, spring), top, tone);
            obra.Luz = enPlaza ? 0.42f : 1f;
            Vector3 deep = origin - outward * depth;
            obra.Quad(surface, deep - u * 1.5f + Vector3.up * (low - 1.5f), deep + u * (length + 1.5f) + Vector3.up * (low - 1.5f), deep + u * (length + 1.5f) + Vector3.up * top, deep - u * 1.5f + Vector3.up * top, outward, tone);
            for (int i = 0; i < p.Arches; i++)
            {
                Vector3 at = deep + u * (pillar / 2f + bay * (i + 0.5f));
                if (enPlaza)
                {
                    float step = Cota(session.Sim.World, at.x, obra.P(0, 0, 0f).z - at.z);
                    obra.Luz = 0.5f;
                    Porton(at + outward * 0.02f, u, outward, 0.62f, step, high + 2.12f, new Color(1.05f, 0.82f, 0.66f));
                    obra.Luz = 0.42f;
                    continue;
                }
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
                obra.Tri(TablaPlaza, obra.P(ring[t[0]].x, ring[t[0]].y, top), obra.P(ring[t[1]].x, ring[t[1]].y, top), obra.P(ring[t[2]].x, ring[t[2]].y, top), Vector3.down, new Color(0.7f, 0.65f, 0.6f));
            if (enPlaza)
            {
                // Viguetas del techo, de los arcos al fondo.
                obra.Luz = 0.36f;
                obra.Tumbada = true;
                for (float d = 0.35f; d < length; d += 0.62f)
                    obra.Box(Tabla, origin + u * d - outward * (depth / 2f), u, outward, 0.13f + 0.03f * Propio(d, origin.x), depth - 0.1f, top - 0.17f, top + 0.01f, new Color(0.75f, 0.66f, 0.56f));
                obra.Tumbada = false;
            }
            obra.Luz = 1f;
        }

        /// <summary>Sillares en las esquinas salientes de una casa.</summary>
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

        /// <summary>Pilastras de ladrillo en las esquinas salientes de la iglesia, con el borde dentado contra la piedra.</summary>
        private void EsquinasLadrillo(Vector2[] ring, float from, float to)
        {
            for (int i = 0; i < ring.Length; i++)
            {
                Vector2 before = ring[(i + ring.Length - 1) % ring.Length], at = ring[i], after = ring[(i + 1) % ring.Length];
                Vector2 e = (at - before).normalized, f = (after - at).normalized;
                if (e.x * f.y - e.y * f.x < 0.5f || (at - before).magnitude < 2f || (after - at).magnitude < 2f) continue;
                Vector3 na = new Vector3(e.y, 0f, e.x), nb = new Vector3(f.y, 0f, f.x);
                Pilastra(obra.P(at.x, at.y, 0f) + nb * 0.05f, new Vector3(-e.x, 0f, e.y), na, 0.05f, from, to);
                Pilastra(obra.P(at.x, at.y, 0f) + na * 0.05f, new Vector3(f.x, 0f, -f.y), nb, 0.05f, from, to);
            }
        }

        /// <summary>Media pilastra: desde la arista hacia 'u', con dientes de seis hiladas.</summary>
        private void Pilastra(Vector3 edge, Vector3 u, Vector3 outward, float proud, float from, float to)
        {
            int k = 0;
            for (float y = from; y < to - 0.05f; y += 0.348f, k++)
            {
                float wide = k % 2 == 0 ? 0.92f : 0.74f, up = Mathf.Min(to, y + 0.348f);
                Vector3 o = edge + outward * proud, lo = Vector3.up * y, hi = Vector3.up * up;
                obra.Quad(Ladrillo, o + lo, o + u * wide + lo, o + u * wide + hi, o + hi, outward, Color.white);
                obra.Quad(Ladrillo, o + u * wide + lo, o + u * wide - outward * proud + lo, o + u * wide - outward * proud + hi, o + u * wide + hi, u, Color.white);
            }
        }

        /// <summary>Piedra arenisca de la portada, comida por el tiempo.</summary>
        private static readonly Color PuebloArenisca = new Color(0.86f, 0.76f, 0.64f);

        /// <summary>
        /// Fachada de la iglesia de San Martín, vista en fotografías: frontón con el canto de ladrillo, óculo, cornisa,
        /// pilastras de ladrillo y portada barroca con columnas, frontón partido y hornacina. Medidas estimadas a ojo.
        /// 'at' es el eje de la puerta, bajo la cumbrera; 'left' y 'right' cuentan desde él.
        /// </summary>
        private void Portada(Vector3 at, Vector3 u, Vector3 outward, float left, float right, float ground, float eaves)
        {
            Color stone = PuebloArenisca, pale = new Color(0.98f, 0.92f, 0.82f), white = Color.white;
            float band = eaves - CornisaIglesia, apex = eaves + NaveCumbre, rose = eaves - 0.1f, lintel = ground + PuebloDoorHeight, w = (float)Planta.DoorWidth / 2f;
            // Canto de ladrillo siguiendo las dos pendientes.
            float edge = left;
            System.Func<float, float> roof = x => Mathf.Abs(x) < NaveMedia ? Mathf.Lerp(apex, eaves + NaveQuiebro, Mathf.Abs(x) / NaveMedia) : Mathf.Lerp(eaves + NaveQuiebro, eaves, (Mathf.Abs(x) - NaveMedia) / Mathf.Max(0.5f, -left - NaveMedia));
            foreach (float next in new[] { -NaveMedia, 0f, NaveMedia, right })
            {
                if (next <= edge) continue;
                foreach (float[] q in new[] { new[] { 0.5f, 0f, 0.07f }, new[] { 0.16f, 0f, 0.16f } })
                {
                    Vector3 a = at + u * edge + outward * q[2] + Vector3.up * roof(edge), b = at + u * next + outward * q[2] + Vector3.up * roof(next), down = Vector3.up * q[0];
                    obra.Quad(Ladrillo, a - down, b - down, b, a, outward, white);
                    obra.Quad(Ladrillo, a - down, b - down, b - down - outward * q[2], a - down - outward * q[2], Vector3.down, white);
                }
                edge = next;
            }
            // Pilastras: junto a la torre, entre las dos naves y (con EsquinasLadrillo) en la esquina.
            foreach (float x in new[] { -NaveMedia - 0.1f, right - 0.42f })
                obra.Box(Ladrillo, at + u * x + outward * 0.06f, u, outward, 0.84f, 0.2f, ground - 1.4f, roof(x) - 0.45f, white);
            // Cornisa de piedra sobre una hilada de ladrillo.
            float middle = (left + right) / 2f;
            obra.Box(Ladrillo, at + u * middle + outward * 0.07f, u, outward, right - left, 0.24f, band - 0.14f, band, white);
            obra.Box(3, at + u * middle + outward * 0.13f, u, outward, right - left, 0.42f, band, band + 0.17f, pale);
            obra.Box(3, at + u * middle + outward * 0.08f, u, outward, right - left, 0.3f, band + 0.17f, band + 0.28f, pale);
            Oculo(at + Vector3.up * rose, u, outward);
            PortadaBarroca(at, u, outward, w, ground, lintel, band, stone);
        }

        /// <summary>Ventana redonda con dos roscas de ladrillo a sardinel, hundida, y vidriera de gajos.</summary>
        private void Oculo(Vector3 at, Vector3 u, Vector3 outward)
        {
            const int bricks = 44;
            const float hole = 1.25f;
            for (int ring = 0; ring < 2; ring++)
                for (int k = 0; k < bricks; k++)
                {
                    float a = (k + 0.06f + ring * 0.5f) * Mathf.PI * 2f / bricks, b = a + 0.88f * Mathf.PI * 2f / bricks, r0 = hole + ring * 0.31f, r1 = r0 + 0.29f, q = Propio(k * 1.7, ring * 5.3);
                    Vector3 da = u * Mathf.Cos(a) + Vector3.up * Mathf.Sin(a), db = u * Mathf.Cos(b) + Vector3.up * Mathf.Sin(b), o = at + outward * (ring == 0 ? 0.12f : 0.08f);
                    Color c = new Color(0.78f, 0.45f, 0.32f) * (0.78f + 0.3f * q);
                    obra.Quad(0, o + da * r0, o + db * r0, o + db * r1, o + da * r1, outward, c);
                    if (ring == 0) obra.Quad(0, o + da * r0, o + db * r0, o + db * r0 - outward * 0.1f, o + da * r0 - outward * 0.1f, -(da + db), Shade(c, 0.7f));
                }
            Disco(0, at + outward * 0.02f, u, outward, hole + 0.6f, 0f, Mathf.PI * 2f, 32, new Color(0.62f, 0.53f, 0.45f));
            Disco(0, at + outward * 0.035f, u, outward, hole, 0f, Mathf.PI * 2f, 32, new Color(0.06f, 0.06f, 0.07f));
            Color[] glass = { new Color(0.13f, 0.15f, 0.25f), new Color(0.24f, 0.25f, 0.3f), new Color(0.2f, 0.13f, 0.17f), new Color(0.27f, 0.26f, 0.22f) };
            Disco(0, at + outward * 0.05f, u, outward, 0.3f, 0f, Mathf.PI * 2f, 16, glass[3]);
            for (int k = 0; k < 8; k++)
                for (int half = 0; half < 2; half++)
                {
                    float a = (k + 0.04f) * Mathf.PI / 4f, b = (k + 0.96f) * Mathf.PI / 4f, r0 = half == 0 ? 0.34f : 0.8f, r1 = half == 0 ? 0.76f : 1.19f;
                    for (int j = 0; j < 3; j++)
                    {
                        float p = Mathf.Lerp(a, b, j / 3f), q = Mathf.Lerp(a, b, (j + 1f) / 3f);
                        Vector3 dp = u * Mathf.Cos(p) + Vector3.up * Mathf.Sin(p), dq = u * Mathf.Cos(q) + Vector3.up * Mathf.Sin(q), o = at + outward * 0.05f;
                        obra.Quad(0, o + dp * r0, o + dq * r0, o + dq * r1, o + dp * r1, outward, glass[(k + half * 2) % 4]);
                    }
                }
        }

        private void PortadaBarroca(Vector3 at, Vector3 u, Vector3 outward, float w, float ground, float lintel, float band, Color stone)
        {
            float order = lintel + 1.7f, center = w + 0.88f;
            // Paño de sillares sobre el que va todo, calado en la puerta.
            foreach (float e in new[] { -1f, 1f }) obra.Box(3, at + u * (e * (w + 0.75f)) + outward * 0.05f, u, outward, 1.5f, 0.12f, ground - 0.6f, order, stone);
            obra.Box(3, at + outward * 0.05f, u, outward, w * 2f, 0.12f, lintel, order, stone);
            // Medio punto sobre la puerta: montante de tablas, rosca moldurada y clave.
            obra.DePie = true;
            Vano(8, at + outward * 0.13f, u, outward, w, lintel, lintel + 0.02f, new Color(0.62f, 0.5f, 0.38f));
            obra.DePie = false;
            foreach (float[] q in new[] { new[] { w, w + 0.13f, 0.2f }, new[] { w + 0.13f, w + 0.27f, 0.27f } })
                for (int k = 0; k < 13; k++)
                {
                    float a = (k + 0.02f) * Mathf.PI / 13f, b = (k + 0.98f) * Mathf.PI / 13f;
                    Vector3 da = u * Mathf.Cos(a) + Vector3.up * Mathf.Sin(a), db = u * Mathf.Cos(b) + Vector3.up * Mathf.Sin(b), o = at + Vector3.up * (lintel + 0.02f) + outward * q[2], deep = outward * 0.16f;
                    Color c = Shade(stone, 0.86f + 0.16f * Propio(k * 2.3, q[0]));
                    obra.Quad(3, o + da * q[0], o + db * q[0], o + db * q[1], o + da * q[1], outward, c);
                    obra.Quad(3, o + da * q[1], o + db * q[1], o + db * q[1] - deep, o + da * q[1] - deep, da + db, c);
                    obra.Quad(3, o + da * q[0], o + db * q[0], o + db * q[0] - deep, o + da * q[0] - deep, -(da + db), Shade(c, 0.85f));
                }
            foreach (float e in new[] { -1f, 1f })
            {
                obra.Box(3, at + u * (e * (w + 0.13f)) + outward * 0.12f, u, outward, 0.26f, 0.22f, ground - 0.4f, lintel, Shade(stone, 0.95f));
                obra.Box(3, at + u * (e * (w + 0.13f)) + outward * 0.15f, u, outward, 0.34f, 0.3f, lintel - 0.08f, lintel + 0.06f, stone);
                // Columna sobre pedestal, con basa y capitel.
                Vector3 c = at + u * (e * center) + outward * 0.34f;
                obra.Box(3, c, u, outward, 0.56f, 0.56f, ground - 0.5f, ground + 0.72f, stone);
                obra.Box(3, c, u, outward, 0.64f, 0.64f, ground + 0.72f, ground + 0.82f, stone);
                obra.Drum(3, c, 14, 0.25f, 0.21f, ground + 0.82f, ground + 0.95f, stone, true);
                obra.Drum(3, c, 14, 0.19f, 0.165f, ground + 0.95f, order - 0.3f, stone, false);
                obra.Drum(3, c, 14, 0.17f, 0.26f, order - 0.3f, order - 0.1f, stone, true);
                obra.Box(3, c, u, outward, 0.54f, 0.54f, order - 0.1f, order, stone);
                // Entablamento quebrado sobre cada columna, roleo del frontón y pináculo.
                obra.Box(3, c, u, outward, 0.6f, 0.6f, order, order + 0.42f, stone);
                obra.Box(3, c + outward * 0.03f, u, outward, 0.76f, 0.74f, order + 0.42f, order + 0.56f, stone);
                Vector3 before = Vector3.zero;
                for (int k = 0; k <= 9; k++)
                {
                    float t = k / 9f, a = Mathf.Lerp(0.1f, 4.4f, t), r = Mathf.Lerp(0.95f, 0.16f, Mathf.Pow(t, 0.6f));
                    Vector3 q = at + u * (e * (center - 0.62f + Mathf.Cos(a) * r * 0.62f)) + outward * 0.3f + Vector3.up * (order + 0.72f + Mathf.Sin(a) * r * 0.62f);
                    if (k > 0) obra.Tubo(3, before, q, 0.12f, 0.11f, 7, stone, true, Vector3.zero);
                    before = q;
                }
                obra.Box(3, c, u, outward, 0.34f, 0.34f, order + 0.56f, order + 0.86f, stone);
                obra.Drum(3, c, 10, 0.1f, 0.17f, order + 0.86f, order + 1.06f, stone, true);
                obra.Drum(3, c, 10, 0.17f, 0.02f, order + 1.06f, order + 1.75f, stone, true);
            }
            obra.Box(3, at + outward * 0.14f, u, outward, center * 2f, 0.3f, order, order + 0.42f, stone);
            obra.Box(3, at + outward * 0.2f, u, outward, center * 2f, 0.46f, order + 0.42f, order + 0.56f, stone);
            // Hornacina con el santo, entre pilastras y bajo venera.
            float foot = order + 0.72f, spring = foot + 1.3f;
            obra.Box(3, at + outward * 0.08f, u, outward, 1.6f, 0.2f, order + 0.56f, spring + 0.55f, stone);
            obra.Box(3, at + outward * 0.14f, u, outward, 1.74f, 0.36f, spring + 0.55f, spring + 0.68f, stone);
            Vano(3, at + outward * 0.19f, u, outward, 0.44f, foot, spring, new Color(0.42f, 0.36f, 0.3f));
            foreach (float e in new[] { -1f, 1f }) obra.Box(3, at + u * (e * 0.6f) + outward * 0.22f, u, outward, 0.2f, 0.14f, foot - 0.1f, spring + 0.5f, stone);
            for (int k = 0; k < 7; k++)
            {
                float a = (k + 0.12f) * Mathf.PI / 7f, b = (k + 0.88f) * Mathf.PI / 7f;
                Disco(3, at + outward * 0.205f + Vector3.up * spring, u, outward, 0.4f, a, b, 1, Shade(stone, 0.85f));
            }
            obra.Box(3, at + outward * 0.3f, u, outward, 0.6f, 0.36f, foot - 0.16f, foot, stone);
            Vector3 saint = at + outward * 0.32f;
            obra.Drum(3, saint, 10, 0.21f, 0.15f, foot, foot + 0.75f, stone, true);
            obra.Drum(3, saint, 10, 0.15f, 0.07f, foot + 0.75f, foot + 0.92f, stone, true);
            obra.Drum(3, saint, 10, 0.085f, 0.09f, foot + 0.92f, foot + 1.06f, stone, true);
            obra.Drum(3, saint, 10, 0.1f, 0.03f, foot + 1.06f, foot + 1.3f, stone, true);
            // Remate en curva hasta la cornisa.
            obra.Drum(3, at + outward * 0.16f, 12, 0.5f, 0.12f, spring + 0.68f, Mathf.Min(band - 0.2f, spring + 1.15f), stone, true);
        }

        /// <summary>Escalinata levantada en este mapa: eje, dirección y hacia fuera. Null si no hay.</summary>
        private Vector3[] escalera;

        /// <summary>Entre los peldaños no nace hierba.</summary>
        private bool EnEscalinata(float x, float z)
        {
            if (escalera == null) return false;
            Vector3 q = new Vector3(x - escalera[0].x, 0f, z - escalera[0].z);
            float away = Vector3.Dot(q, escalera[2]);
            return away > -1f && away < 5f && Mathf.Abs(Vector3.Dot(q, escalera[1])) < 4.8f;
        }

        /// <summary>
        /// Rellano y cinco peldaños rojizos ante la iglesia. Se apoyan en el relieve de tools/retoques_aren.py, que es lo que
        /// se pisa; por los lados se hunden en la cuesta de la plaza.
        /// </summary>
        private void Escalinata(World world, Vector3 at, Vector3 u, Vector3 outward, float ground)
        {
            const float landing = 2.3f, tread = 0.52f, wide = 8.6f;
            const int steps = 5;
            Color brick = new Color(0.98f, 0.98f, 0.96f), edge = new Color(0.6f, 0.47f, 0.4f);
            escalera = new[] { at, u, outward };
            float above = ground + 0.07f, north = obra.P(0, 0, 0f).z;
            for (int k = 0; k < steps; k++)
            {
                float from = k == 0 ? 0f : landing + tread * (k - 1), to = landing + tread * k, level = ground + 0.07f - 0.7f * k / steps;
                // Nunca por debajo del terreno, que va de dos en dos metros.
                if (k > 0)
                    for (float x = -wide / 2f; x <= wide / 2f; x += wide / 16f)
                        foreach (float d in new[] { from, (from + to) / 2f, to })
                        {
                            Vector3 q = at + u * x + outward * d;
                            level = Mathf.Max(level, Cota(world, q.x, north - q.z) + 0.07f);
                        }
                above = level = Mathf.Min(level, above);
                Vector3 middle = at + outward * ((from + to) / 2f);
                obra.Box(Ladrillo, middle, u, outward, wide, to - from, ground - 1.6f, level, Shade(brick, 0.92f + 0.12f * Propio(k, 3.1)));
                // Bordillo de piedra en el canto de cada peldaño.
                obra.Box(0, at + outward * (to - 0.05f), u, outward, wide + 0.04f, 0.14f, level - 0.05f, level + 0.012f, Shade(edge, 0.94f + 0.1f * Propio(k, 7.7)));
            }
        }
        /// <summary>Tiesto de barro con geranios.</summary>
        private void Tiesto(Vector3 at, Vector3 u, Vector3 outward, float level, float size)
        {
            float q = Propio(at.x * 3.1, at.z);
            obra.Drum(0, at, 6, size * 0.38f, size * 0.52f, level, level + size, new Color(0.56f, 0.3f, 0.2f), true);
            bool fine = obra.Fino;
            obra.Fino = true;
            obra.Cuadro = 3;
            Vector3 heart = at + Vector3.up * (level + size * 1.1f);
            for (int k = 0; k < 6; k++)
            {
                float a = (k + q) * 1.047f;
                Vector3 d = u * Mathf.Cos(a) + outward * Mathf.Sin(a), up = (d * 0.6f + Vector3.up).normalized;
                obra.Tarjeta(14, heart + up * size * 0.62f, Vector3.Cross(up, d).normalized * size * 0.72f, up * size * 0.72f, heart, 0.4f, new Color(0.8f, 0.85f, 0.7f), new Color(1.2f, 1.25f, 1f), 0f, 0.15f);
            }
            Color flower = q < 0.6f ? new Color(0.68f, 0.13f, 0.14f) : new Color(0.82f, 0.5f, 0.56f);
            for (int k = 0; k < 6; k++)
            {
                float a = (k + q) * Mathf.PI / 3f, r = size * (k % 2 == 0 ? 0.68f : 0.35f), y = level + size * (k % 2 == 0 ? 1.5f : 1.8f);
                obra.Drum(0, at + u * (Mathf.Cos(a) * r) + outward * (Mathf.Sin(a) * r), 5, size * 0.15f, size * 0.1f, y, y + size * 0.2f, flower, true);
            }
            obra.Fino = fine;
        }

        /// <summary>Losa de piedra y barandilla de hierro.</summary>
        private void Balcon(Vector3 at, Vector3 u, Vector3 outward, float width, float level)
        {
            Color iron = enPlaza ? new Color(0.13f, 0.125f, 0.12f) : new Color(0.09f, 0.09f, 0.1f);
            float half = width / 2f - 0.02f;
            bool fina = false;
            // Tres de cada cuatro balcones con geranios, como en las fotos del pueblo.
            if (Propio(at.x, at.z + level) < (enPlaza ? 0.75f : 0.45f))
                foreach (float e in Propio(at.z, at.x) < 0.5f ? new[] { -0.72f, 0.72f } : new[] { -0.78f, 0.05f, 0.74f }) Tiesto(at + u * (half * e) + outward * 0.5f, u, outward, level + 0.03f, 0.24f);
            if (enPlaza)
            {
                fina = Propio(at.x * 0.7, at.z * 1.3) < 0.7f;
                Canteado(Sillar, at + outward * 0.35f, u, outward, width, 0.7f, level - (fina ? 0.06f : 0.12f), level + 0.03f, new Color(0.86f, 0.82f, 0.76f), fina ? 0.012f : 0.022f);
                foreach (float e in new[] { -0.85f, 0.85f }) Churrete(at + u * (half * e), u, outward, 0.17f, level - 0.05f, 0.7f + 1.1f * Propio(at.x + e, at.z), new Color(0.84f, 0.82f, 0.78f));
            }
            else obra.Box(3, at + outward * 0.35f, u, outward, width, 0.7f, level - 0.1f, level + 0.03f, Color.white);
            obra.Box(HierroPlaza, at + outward * 0.67f, u, outward, width, 0.04f, level + 0.93f, level + 0.98f, iron);
            foreach (float e in new[] { -half, half }) obra.Box(HierroPlaza, at + u * e + outward * 0.35f, u, outward, 0.04f, 0.68f, level + 0.93f, level + 0.98f, iron);
            int bars = Mathf.Max(2, Mathf.RoundToInt(width / 0.14f));
            obra.Fino = true;
            for (int bar = 0; bar <= bars; bar++)
            {
                Vector3 b = at + u * (half * (2f * bar / bars - 1f)) + outward * 0.67f;
                obra.Tubo(HierroPlaza, b + Vector3.up * level, b + Vector3.up * (level + 0.95f), 0.011f, 0.011f, 4, iron, false, Vector3.zero);
            }
            foreach (float e in new[] { -half, half })
                for (int bar = 1; bar < 5; bar++)
                {
                    Vector3 b = at + u * e + outward * (0.67f * bar / 5f);
                    obra.Tubo(HierroPlaza, b + Vector3.up * level, b + Vector3.up * (level + 0.95f), 0.011f, 0.011f, 4, iron, false, Vector3.zero);
                }
            // Ménsulas bajo la losa.
            if (fina)
                // Losa delgada sobre dos escuadras de hierro.
                foreach (float e in new[] { -0.7f, 0.7f })
                {
                    Vector3 pie = at + u * (half * e) + Vector3.up * (level - 0.06f);
                    obra.Tubo(HierroPlaza, pie + outward * 0.02f - Vector3.up * 0.4f, pie + outward * 0.3f - Vector3.up * 0.13f, 0.011f, 0.011f, 5, iron, false, Vector3.zero);
                    obra.Tubo(HierroPlaza, pie + outward * 0.3f - Vector3.up * 0.13f, pie + outward * 0.6f, 0.011f, 0.011f, 5, iron, false, Vector3.zero);
                }
            else foreach (float e in new[] { -0.7f, 0.7f }) obra.Box(SillarPlaza, at + u * (half * e) + outward * 0.25f, u, outward, 0.14f, 0.5f, level - 0.32f, level - 0.1f, Color.white);
            obra.Fino = false;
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
            {
                // De lejos no hay huecos: lo que iría hundido se pinta en la fachada.
                if (sencillo && d < 0f) d = 0.035f;
                obra.Quad(m, origin + u * a + outward * d + Vector3.up * y0, origin + u * b + outward * d + Vector3.up * y0,
                    origin + u * b + outward * d + Vector3.up * y1, origin + u * a + outward * d + Vector3.up * y1, outward, c);
            };
            Color dark = new Color(0.1f, 0.1f, 0.11f);
            // Hueco con fondo: jambas, dintel y alféizar de piedra que sobresalen, y carpintería sobre el cristal.
            System.Action<float, float, float, float, float, int, Color> window = (c, half, y0, y1, edge, m, stone) =>
            {
                if (sencillo)
                {
                    if (remate == 0) plate(m, c - half - edge, c + half + edge, y0 - 0.1f, y1 + edge * 1.3f, 0.02f, stone);
                    plate(13, c - half, c + half, y0, y1, 0.035f, dark);
                    plate(8, c - 0.04f, c + 0.04f, y0, y1, 0.045f, Shade(wood, 1.9f));
                    return;
                }
                Hueco(origin, u, outward, c - half, c + half, y0, y1, fachadaHonda, fachadaPiel, Shade(fachadaTono, 0.95f));
                // Tras algunos cristales hay visillos claros; tras los demás, la casa a oscuras.
                plate(13, c - half, c + half, y0, y1, -0.17f, arenTono > 0f && Propio(p.X0 + c * 3.3, p.Y0 + y0) < 0.35f ? new Color(0.46f, 0.44f, 0.4f) : dark);
                // Por dentro, el vidrio deja luz pero no vista: los muros del núcleo tampoco la dejan.
                if (p.Hollow)
                {
                    Vector3 l = origin + u * (c - half) - outward * 0.2f, o = origin + u * (c + half) - outward * 0.2f;
                    obra.Quad(13, l + Vector3.up * y0, o + Vector3.up * y0, o + Vector3.up * y1, l + Vector3.up * y1, -outward, Color.white);
                    foreach (float x in new[] { -half + 0.03f, 0f, half - 0.03f }) obra.Liston(8, origin + u * (c + x) - outward * 0.23f, u, -outward, 0.06f, 0.05f, y0, y1, Shade(wood, 1.9f));
                    foreach (float q in new[] { 0.36f, 0.7f }) obra.Liston(8, origin + u * c - outward * 0.23f, u, -outward, half * 2f, 0.04f, Mathf.Lerp(y0, y1, q) - 0.02f, Mathf.Lerp(y0, y1, q) + 0.02f, Shade(wood, 1.9f));
                }
                Vector3 at = origin + u * c;
                if (remate > 0)
                {
                    // Sin jambas: el revoco dobla la esquina. Alféizar de baldosa o losa fina y, en la piedra, un madero por dintel.
                    if (remate == 2) obra.Box(8, at + outward * 0.008f, u, outward, half * 2f + 0.42f, 0.05f, y1, y1 + 0.17f, new Color(0.62f, 0.5f, 0.4f) * (0.85f + 0.3f * Propio(at.x, at.z + y0)));
                    Color losa = Propio(p.X0, p.Y1 * 2.1) < 0.5f ? new Color(0.78f, 0.5f, 0.38f) : new Color(0.8f, 0.77f, 0.72f);
                    obra.Box(remate == 2 ? Sillar : 5, at + outward * 0.03f, u, outward, half * 2f + 0.14f, 0.18f, y0 - 0.05f, y0, losa);
                    float q = Propio(at.x * 1.1, y0 + at.z);
                    if (q < 0.4f) Churrete(at + u * (half * (q < 0.2f ? -1f : 1f)), u, outward, 0.12f + 0.3f * q, y0 - 0.05f, 0.4f + 2f * q, new Color(0.78f, 0.75f, 0.7f));
                }
                else if (enPlaza && m == 3)
                    foreach (float e in new[] { -1f, 1f })
                    {
                        // Jambas de piezas desiguales que entran en el muro.
                        int parts = Mathf.Max(2, Mathf.RoundToInt((y1 - y0) / 0.38f));
                        for (int k = 0; k < parts; k++)
                        {
                            float q = Propio(at.x + k * 1.7 + e, at.z + y0), wd = edge * (k % 2 == 0 ? 1.45f : 0.95f) + 0.05f * q;
                            Canteado(Sillar, at + u * (e * (half + wd / 2f)) + outward * 0.006f, u, outward, wd, 0.08f + 0.02f * q, Mathf.Lerp(y0, y1, k / (float)parts) + 0.004f, Mathf.Lerp(y0, y1, (k + 1f) / parts) - 0.004f, Shade(stone, 0.84f + 0.3f * q), 0.01f);
                        }
                    }
                else
                foreach (float e in new[] { -1f, 1f }) obra.Box(m, at + u * (e * (half + edge / 2f)), u, outward, edge, 0.08f, y0, y1, stone);
                if (remate == 0) obra.Box(m, at + outward * 0.005f, u, outward, (half + edge) * 2f, 0.09f, y1, y1 + edge * 1.3f, stone);
                if (remate > 0) { }
                else if (enPlaza)
                {
                    // Alféizar de una pieza, con goterón, y el agua que escurre por sus dos puntas.
                    Canteado(m == 3 ? Sillar : m, at + outward * 0.05f, u, outward, (half + edge) * 2f + 0.1f, 0.24f, y0 - 0.1f, y0, Shade(stone, 0.94f), 0.016f);
                    foreach (float e in new[] { -1f, 1f })
                    {
                        float q = Propio(at.x + e * 3.3, y0 + at.z);
                        if (q < 0.55f) Churrete(at + u * (e * (half + edge * 0.6f)), u, outward, 0.13f + 0.12f * q, y0 - 0.09f, 0.45f + 1.5f * q, new Color(0.74f, 0.71f, 0.66f));
                    }
                }
                else obra.Box(m, at + outward * 0.04f, u, outward, (half + edge) * 2f + 0.08f, 0.2f, y0 - 0.1f, y0, Shade(stone, 0.94f));
                // Carpintería con grueso, metida en el hueco.
                Color sash = p.Style == "escuela" ? new Color(1.1f, 1.08f, 1f) : Shade(wood, 1.9f);
                const float bar = 0.03f;
                bool fine = obra.Fino;
                obra.Fino = true;
                foreach (float x in new[] { -half + bar, 0f, half - bar }) obra.Liston(8, at + u * x - outward * 0.14f, u, outward, x == 0f ? bar * 2.6f : bar * 2f, 0.06f, y0, y1, sash);
                foreach (float q in new[] { 0f, 0.36f, 0.7f, 1f })
                {
                    float y = Mathf.Lerp(y0 + bar, y1 - bar, q), thin = q > 0f && q < 1f ? 0.5f : 1f;
                    obra.Liston(8, at - outward * 0.145f, u, outward, half * 2f, 0.045f, y - bar * thin, y + bar * thin, sash);
                }
                obra.Fino = fine;
            };
            if (p.Style == "escuela")
            {
                FachadaEscuela(world, p, side, high, eaves, plate, window, origin, u, outward, length);
                return;
            }
            if (p.Style == "nave")
            {
                FachadaNave(world, p, side, front, high, eaves, plate, window, origin, u, outward, length, wood);
                return;
            }
            if (p.Style == "silleria" && EnBerganuy(p))
            {
                // Románica: un par de aspilleras por lado, muy altas, y la puerta.
                for (float c = 3.4f; c < length - 2f && side != p.DoorEdge; c += 6.2f)
                    if (Outdoors(world, p, side, c)) window(c, 0.26f, eaves - 2.6f, eaves - 1.3f, 0.2f, 3, Color.white);
                if (side == p.DoorEdge) PortadaRural(origin + u * (float)p.DoorOffset, u, outward, high);
                return;
            }
            if (p.Style == "silleria")
            {
                // Iglesia: ventanas altas y estrechas, sin balcones.
                for (float c = 2.6f; c < length - 1.6f && side != p.DoorEdge; c += 4.6f)
                {
                    if (!Outdoors(world, p, side, c) || eaves - high < 5f) continue;
                    window(c, 0.38f, eaves - 3.05f, eaves - 1.2f, 0.24f, Ladrillo, Color.white);
                }
                if (side == p.DoorEdge)
                {
                    // Los extremos que tapan la torre o la casa de al lado no llevan imposta.
                    float left = 0f, right = length;
                    while (left < length && !Outdoors(world, p, side, left + 0.05)) left += 0.25f;
                    while (right > left && !Outdoors(world, p, side, right - 0.05)) right -= 0.25f;
                    float door = (float)p.DoorOffset;
                    float band = eaves - CornisaIglesia;
                    window(3.1f, 0.45f, eaves - 1.3f, eaves - 0.2f, 0.26f, Ladrillo, Color.white);
                    Portada(origin + u * door, u, outward, left - door, right - door, high, eaves);
                    Escalinata(world, origin + u * door, u, outward, high);
                }
                return;
            }
            if (p.Style == "cochera" && side == p.DoorEdge)
            {
                FachadaCochera(world, p, high, plate, origin, u, outward, length);
                return;
            }
            // Azul añil en la casa almagre; en la de dos colores, madera a la vista y una faja oscura entre el bajo y los pisos.
            if (p.Style == "almagre") trim = DosColores(p) ? new Color(0.36f, 0.24f, 0.17f) : new Color(0.27f, 0.32f, 0.62f);
            if (DosColores(p)) obra.Box(8, origin + u * (length / 2f), u, outward, length, 0.16f, high + 2.98f, high + 3.2f, new Color(0.62f, 0.4f, 0.3f));
            bool museo = Museo(p);
            if (museo && arenHoy && front) Mirador(origin, u, outward, length, eaves);
            if (p.Style == "cochera") wood = new Color(0.2f, 0.42f, 0.24f);
            int columns = Mathf.Max(1, Mathf.FloorToInt((length - 0.6f) / 2.7f));
            int frame = p.Style == "almagre" || Actual(p) ? 0 : 3;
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
                            if (!Actual(p) && dice.NextDouble() < (arenTono > 0f ? 0.62 : 0.45) && t + 0.6f < eaves)
                            {
                                // Portal de medio punto con dovelas.
                                float spring = t - (barn ? 0.75f : 0.35f), arch = barn ? 1.15f : 0.62f;
                                Vector3 foot = origin + u * c;
                                portales.Add(new[] { c - arch - 0.5f, c + arch + 0.5f, ground - 0.3f, spring + arch + 0.5f });
                                if (arenTono > 0f) Portal(foot, u, outward, arch, ground, spring, Propio(p.X0 + c, p.Y0) < 0.5f ? new Color(1.05f, 0.82f, 0.56f) : Shade(wood, 2.4f));
                                else
                                {
                                    Vano(3, foot + outward * 0.03f, u, outward, arch + 0.26f, ground - 0.3f, spring, Color.white);
                                    Vano(8, foot + outward * 0.06f, u, outward, arch, ground - 0.3f, spring, Shade(wood, 2.2f));
                                }
                                continue;
                            }
                            if (remate == 0) foreach (float e in new[] { -1f, 1f }) obra.Box(3, origin + u * (c + e * (w + 0.1f)), u, outward, 0.2f, 0.08f, ground - 0.3f, t, Color.white);
                            if (remate == 0) obra.Box(3, origin + u * c, u, outward, w * 2f + 0.4f, 0.1f, t, t + 0.24f, Color.white);
                            else if (remate == 2) obra.Box(8, origin + u * c + outward * 0.008f, u, outward, w * 2f + 0.5f, 0.06f, t, t + 0.22f, new Color(0.56f, 0.45f, 0.36f));
                            else
                            {
                                // Faja lisa de cal alrededor de la puerta; en alguna, de añil.
                                Color faja = Propio(p.Y0, p.X0 * 1.7) < 0.22f ? new Color(0.45f, 0.56f, 0.78f) : new Color(1.04f, 1.01f, 0.95f);
                                foreach (float e in new[] { -1f, 1f }) plate(4, c + e * (w + 0.07f) - 0.07f, c + e * (w + 0.07f) + 0.07f, ground - 0.1f, t + 0.14f, 0.012f, faja);
                                plate(4, c - w, c + w, t, t + 0.14f, 0.012f, faja);
                            }
                            Hueco(origin, u, outward, c - w, c + w, ground - 0.3f, t, 0.22f, 3, Color.white);
                            obra.DePie = arenTono > 0f;
                            plate(TablaPlaza, c - w, c + w, ground - 0.3f, t, -0.18f, Shade(wood, 2.2f));
                            obra.DePie = false;
                            obra.Fino = true;
                            // Dos hojas con cuarterones, herrajes y un escalón gastado.
                            foreach (float e in new[] { -1f, 1f })
                                foreach (float[] q in new[] { new[] { 0.12f, 0.95f }, new[] { 1.08f, t - ground - 0.14f } })
                                    obra.Box(TablaPlaza, origin + u * (c + e * w * 0.5f) - outward * 0.16f, u, outward, w * 0.74f, 0.05f, ground + q[0], ground + q[1], Shade(wood, 2.5f));
                            obra.Box(0, origin + u * (c + 0.07f) - outward * 0.12f, u, outward, 0.04f, 0.07f, ground + 1f, ground + 1.12f, new Color(0.12f, 0.11f, 0.1f));
                            obra.Fino = false;
                            obra.Box(3, origin + u * c + outward * 0.16f, u, outward, w * 2f + 0.5f, 0.42f, ground - 0.4f, ground + 0.09f, new Color(0.95f, 0.92f, 0.86f));
                            if (Propio(p.X0 + c, p.Y1) < 0.42f) Parra(origin + u * c, u, outward, w + 0.35f, ground, t + 0.55f);
                            continue;
                        }
                        if (dice.NextDouble() < 0.5 || level + 2.1f > eaves - 0.2f) continue;
                        float y = Mathf.Max(level, ground) + 1.3f;
                        if (y + 0.7f > eaves - 0.2f) continue;
                        window(c, 0.28f, y, y + 0.6f, 0.13f, frame, frame == 0 ? trim : trim * 1.5f);
                        continue;
                    }
                    if (dice.NextDouble() < 0.12 || level + 2.3f > eaves) continue;
                    bool balcony = front && (floor == 1 && wide || dice.NextDouble() < (floor == 1 ? 0.62 : 0.4)) && !museo;
                    if (museo && arenHoy && front && level + 2.3f > eaves - 0.8f) continue;
                    float from = level + (balcony || museo ? 0.05f : 0.95f), to = level + 2.15f;
                    window(c, 0.45f, from, to, 0.16f, frame, frame == 0 ? trim : trim * 1.5f);
                    if (museo)
                    {
                        // Ventana alta con antepecho de madera, sin persiana ni contras.
                        obra.Box(8, origin + u * c - outward * 0.06f, u, outward, 0.9f, 0.06f, from, from + 0.8f, new Color(0.7f, 0.45f, 0.33f));
                        obra.Box(8, origin + u * c - outward * 0.03f, u, outward, 0.9f, 0.1f, from + 0.8f, from + 0.87f, new Color(0.6f, 0.38f, 0.28f));
                    }
                    else if (arenTono > 0f && (Azules(p) || Actual(p) || Propio(p.X0 + c * 1.9, p.Y1 + floor * 7.7) < 0.62f)) Persiana(origin + u * c, u, outward, 0.45f, from, to, p);
                    else if (dice.NextDouble() < 0.6)
                    {
                        // Contraventanas abiertas contra el muro o, a la hora de la siesta, casi cerradas.
                        bool shut = dice.NextDouble() < 0.3;
                        foreach (float e in new[] { -1f, 1f })
                        {
                            float x = shut ? c + e * 0.235f : c + e * (0.45f + 0.16f + 0.23f);
                            if (x < 0.25f || x > length - 0.25f) continue;
                            Vector3 leafAt = origin + u * x + outward * (shut ? -0.07f : 0.055f);
                            obra.Box(8, leafAt, u, outward, 0.43f, 0.045f, from + 0.02f, to - 0.02f, Shade(wood, 2.1f));
                            obra.Fino = true;
                            // Lamas: cada una, una tabla inclinada.
                            Vector3 slat = u * 0.165f, face = leafAt + outward * 0.024f;
                            for (float y = from + 0.12f; y < to - 0.15f; y += 0.1f) obra.Quad(8, face - slat + outward * 0.022f + Vector3.up * y, face + slat + outward * 0.022f + Vector3.up * y, face + slat + Vector3.up * (y + 0.09f), face - slat + Vector3.up * (y + 0.09f), outward + Vector3.up * 0.3f, Shade(wood, 2.6f));
                            obra.Fino = false;
                        }
                    }
                    if (!balcony) continue;
                    if (floor == 1 && wide) opened++;
                    else Balcon(origin + u * c, u, outward, 1.7f, level);
                }
            }
            // Ventanucos del desván, bajo el alero.
            float ultimo = floors > 1 ? high + 3.3f + 2.9f * (floors - 2) + 2.15f : high + 2.4f;
            if (Desvan(p) && eaves - ultimo > 1.05f)
                for (int column = 0; column < columns; column++)
                {
                    float c = length * (column + 0.5f) / columns;
                    if (Outdoors(world, p, side, c) && Propio(p.X0 + column * 2.3, p.Y0 + side) < 0.8f) window(c, 0.27f, eaves - 0.86f, eaves - 0.4f, 0.1f, frame, frame == 0 ? trim : trim * 1.5f);
                }
            if (opened > 0) Balcon(origin + u * (length / 2f), u, outward, length - length / columns + 1.5f, high + 3.3f);
            if (enPlaza && !(p.Arcade && side == p.DoorEdge)) Pie(world, p, side, length, origin, u, outward);
            if (arenTono > 0f && p.Kind == "solar" && !p.Arcade) Pegados(world, p, s, side, front, origin, u, outward, length, high, eaves);
        }

        /// <summary>Portal de medio punto como los de Arén: jambas de sillares desiguales, dovelas grandes y hojas de tablas a plomo.</summary>
        private void Portal(Vector3 foot, Vector3 u, Vector3 outward, float half, float ground, float spring, Color wood)
        {
            Color stone = new Color(1.02f, 0.93f, 0.81f);
            float ring = half > 0.9f ? 0.46f : 0.34f;
            int blocks = Mathf.Max(3, Mathf.RoundToInt((spring - ground + 0.3f) / 0.42f));
            float tall = (spring - ground + 0.3f) / blocks;
            foreach (float e in new[] { -1f, 1f })
                for (int k = 0; k < blocks; k++)
                {
                    float q = Propio(foot.x + k * 1.3 + e, foot.z), wide = ring + (k % 2 == 0 ? 0.12f : -0.04f) + 0.08f * q;
                    if (enPlaza) Canteado(Sillar, foot + u * (e * (half + wide / 2f)) + outward * 0.02f, u, outward, wide, 0.12f + 0.03f * q, ground - 0.3f + tall * k + 0.012f, ground - 0.3f + tall * (k + 1f), Arenisca(q, 1f - q));
                    else obra.Box(3, foot + u * (e * (half + wide / 2f)) + outward * 0.02f, u, outward, wide, 0.12f + 0.02f * q, ground - 0.3f + tall * k + 0.012f, ground - 0.3f + tall * (k + 1f), Shade(stone, 0.8f + 0.24f * q));
                }
            int wedges = half > 0.9f ? 11 : 9;
            for (int k = 0; k < wedges; k++)
            {
                float a = (k + 0.035f) * Mathf.PI / wedges, b = (k + 0.965f) * Mathf.PI / wedges, q = Propio(foot.x + k * 2.1, foot.z + 5f), far = half + ring + 0.07f * q;
                Vector3 da = u * Mathf.Cos(a) + Vector3.up * Mathf.Sin(a), db = u * Mathf.Cos(b) + Vector3.up * Mathf.Sin(b), o = foot + Vector3.up * spring + outward * (0.08f + 0.02f * q), deep = outward * 0.24f;
                Color c = enPlaza ? Arenisca(q, 1f - q) : Shade(stone, 0.8f + 0.24f * q);
                obra.Quad(SillarPlaza, o + da * half, o + db * half, o + db * far, o + da * far, outward, c);
                obra.Quad(SillarPlaza, o + da * half, o + db * half, o + db * half - deep, o + da * half - deep, -(da + db), Shade(c, 0.9f));
                obra.Quad(SillarPlaza, o + da * far, o + db * far, o + db * far - deep, o + da * far - deep, da + db, c);
            }
            obra.DePie = true;
            Vano(TablaPlaza, foot + outward * 0.012f, u, outward, half + 0.02f, ground - 0.3f, spring, wood);
            obra.DePie = false;
            obra.Fino = true;
            obra.Liston(0, foot + outward * 0.02f, u, outward, 0.018f, 0.006f, ground - 0.3f, spring + half, new Color(0.08f, 0.06f, 0.05f));
            Color iron = new Color(0.1f, 0.09f, 0.09f);
            foreach (float y in new[] { 0.35f, spring - ground - 0.1f })
                foreach (float e in new[] { -1f, 1f }) obra.Liston(HierroPlaza, foot + u * (e * half * 0.6f) + outward * 0.03f, u, outward, half * 0.72f, 0.02f, ground + y, ground + y + 0.05f, iron);
            obra.Tubo(HierroPlaza, foot + u * 0.1f + outward * 0.05f + Vector3.up * (ground + 1.2f), foot + u * 0.1f + outward * 0.05f + Vector3.up * (ground + 1.06f), 0.03f, 0.03f, 6, iron, true, Vector3.zero);
            obra.Fino = false;
        }

        /// <summary>Persiana de tablillas a medio bajar, la nota de color de las calles de Arén.</summary>
        private void Persiana(Vector3 at, Vector3 u, Vector3 outward, float half, float from, float to, Planta p)
        {
            float q = Propio(at.x * 1.3, at.z), house = Propio(p.X1, p.Y0 * 1.1), down = q < 0.3f ? 1f : Mathf.Lerp(0.25f, 0.8f, Propio(at.z, at.x + from));
            // Teja, marrón, verde agua, crema y verde oscuro: los colores que se ven hoy en sus calles.
            bool agua = Azules(p) || house > 0.68f && house < 0.82f;
            int m = agua ? 0 : 8;
            Color c = Shade(agua ? new Color(0.4f, 0.58f, 0.53f) : house < 0.4f ? new Color(1.35f, 0.74f, 0.52f) : house < 0.68f ? new Color(0.9f, 0.6f, 0.43f) : house < 0.93f ? new Color(1.5f, 1.32f, 1.1f) : new Color(0.42f, 0.66f, 0.46f), 0.9f + 0.2f * q);
            float low = Mathf.Lerp(to, from, down) + 0.02f;
            Vector3 a = at - u * half - outward * (sencillo ? -0.05f : 0.09f), b = at + u * half - outward * (sencillo ? -0.05f : 0.09f);
            obra.Quad(m, a + Vector3.up * low, b + Vector3.up * low, b + Vector3.up * to, a + Vector3.up * to, outward, Shade(c, 0.62f));
            obra.Fino = true;
            for (float y = low; y < to - 0.03f; y += 0.062f)
                obra.Quad(m, a + outward * 0.022f + Vector3.up * y, b + outward * 0.022f + Vector3.up * y, b + outward * 0.006f + Vector3.up * (y + 0.05f), a + outward * 0.006f + Vector3.up * (y + 0.05f), outward + Vector3.up * 0.35f, Shade(c, 0.92f + 0.16f * Propio(y * 9.1, at.x)));
            obra.Liston(m, at - outward * 0.07f, u, outward, half * 2f, 0.04f, low - 0.03f, low + 0.01f, Shade(c, 0.8f));
            obra.Fino = false;
        }

        private bool Desvan(Planta p) { return enPlaza && !p.Hollow && !p.Arcade && !Actual(p) && p.Style != "corral" && Propio(p.X1 * 0.9, p.Y1 * 1.7) < 0.6f; }

        /// <summary>Lo que cuelga de una fachada: bajante, trepadora y, solo en el pueblo de hoy, los cables.</summary>
        private void Pegados(World world, Planta p, double[] s, int side, bool front, Vector3 origin, Vector3 u, Vector3 outward, float length, float high, float eaves)
        {
            System.Func<float, bool> libre = d => Outdoors(world, p, side, d);
            System.Func<float, float> suelo = d => Cota(world, s[0] + s[2] * d + s[3] * 0.4, s[1] + s[3] * d - s[2] * 0.4);
            float q = Propio(p.X0 + side * 3.3, p.Y1 + 1.7);
            obra.Fino = true;
            if (sencillo) { obra.Fino = false; return; }
            if (length > 3.5f && q < 0.55f)
            {
                float x = q < 0.27f ? 0.16f : length - 0.16f;
                if (libre(x))
                {
                    float g = suelo(x);
                    Vector3 at = origin + u * x + outward * 0.09f;
                    Color zinc = Propio(p.X1, p.Y1) < 0.5f ? new Color(0.3f, 0.2f, 0.16f) : new Color(0.42f, 0.42f, 0.41f);
                    obra.Tubo(0, at + Vector3.up * (g + 0.12f), at + Vector3.up * (eaves - 0.45f), 0.045f, 0.045f, 6, zinc, false, Vector3.zero);
                    obra.Tubo(0, at + Vector3.up * (eaves - 0.45f), at + outward * 0.34f + Vector3.up * (eaves - 0.12f), 0.045f, 0.045f, 6, zinc, false, Vector3.zero);
                    obra.Tubo(0, at + Vector3.up * (g + 0.12f), at + outward * 0.12f + Vector3.up * (g + 0.03f), 0.045f, 0.05f, 6, zinc, false, Vector3.zero);
                    for (float y = g + 1f; y < eaves - 0.6f; y += 2.1f) obra.Tubo(0, at + Vector3.up * y, at + Vector3.up * (y + 0.05f), 0.058f, 0.058f, 6, Shade(zinc, 0.7f), true, Vector3.zero);
                }
            }
            if (arenHoy && length > 3f && !Desvan(p) && Propio(p.X0 * 1.3, p.Y1) < 0.5f)
            {
                // Tendido grapado a la pared, con su panza entre grapa y grapa. Donde la pared deja de dar a la calle
                // no se corta en el aire: acaba en una caja de registro y baja por un tubo.
                Color rubber = new Color(0.2f, 0.185f, 0.165f);
                for (int line = 0; line < 1; line++)
                {
                    // Arrimado bajo el alero y tenso: antes cruzaba la fachada por el medio como una raya negra.
                    float y = Mathf.Max(high + 3.02f, eaves - 0.62f);
                    if (y > eaves - 0.5f) break;
                    int spans = Mathf.Max(1, Mathf.RoundToInt(length / 1.8f));
                    for (int k = 0; k < spans * 3; k++)
                    {
                        float a = length * k / (spans * 3f), b = length * (k + 1f) / (spans * 3f), pa = k % 3 / 3f, pb = pa + 1f / 3f;
                        if (!libre((a + b) / 2f)) continue;
                        Vector3 o = outward * 0.028f;
                        if (line == 0)
                            foreach (float s1 in new[] { -1f, 1f })
                            {
                                float next = (a + b) / 2f + s1 * (b - a), edge = s1 < 0f ? a : b;
                                if (next < 0f || next > length || libre(next)) continue;
                                Vector3 box = origin + u * edge + outward * 0.045f + Vector3.up * (y + 0.04f);
                                obra.Box(0, box, u, Vector3.Cross(u, Vector3.up), 0.17f, 0.09f, box.y - 0.12f, box.y + 0.12f, new Color(0.62f, 0.61f, 0.58f));
                                obra.Tubo(0, box - Vector3.up * 0.12f, box - Vector3.up * 1.35f, 0.014f, 0.014f, 5, new Color(0.5f, 0.5f, 0.48f), false, Vector3.zero);
                            }
                        obra.Tubo(0, origin + u * a + o + Vector3.up * (y - 0.07f * pa * (1f - pa)), origin + u * b + o + Vector3.up * (y - 0.07f * pb * (1f - pb)), 0.009f, 0.009f, 5, rubber, false, Vector3.zero);
                    }
                }
            }
            obra.Fino = false;
            // Macetas al pie de la fachada, a un lado de la puerta.
            if (front && length > 5f && Propio(p.X1 * 1.3, p.Y0) < 0.45f)
                for (int k = 0; k < 3; k++)
                {
                    float x = length * 0.5f + 1.75f + k * 0.42f, size = 0.26f + 0.12f * Propio(p.X0 + k * 2.1, p.Y1);
                    if (x < length - 0.3f && libre(x)) Tiesto(origin + u * x + outward * 0.26f, u, outward, suelo(x), size);
                }
            if (front && length > 4f && Propio(p.X0 * 2.3, p.Y0 * 1.9) < 0.34f)
            {
                float x = Propio(p.Y0, p.X1) < 0.5f ? 0.55f : length - 0.55f;
                if (libre(x)) Trepadora(origin + u * x, u * (x < length / 2f ? 1f : -1f), outward, suelo(x), Mathf.Min(eaves - 0.6f, high + 5.2f), Mathf.Min(length - 1.1f, 4.6f));
            }
        }

        /// <summary>Haz de mies de pie: tallos inclinados que se cruzan en la atadura y se abren en espigas.</summary>
        private void Gavilla(Vector3 c, float r, float g, Color straw)
        {
            float waist = g + 0.52f;
            obra.Drum(16, c, 9, r * 0.8f, r * 0.34f, g - 0.08f, waist, Shade(straw, 0.8f), false);
            obra.Drum(16, c, 9, r * 0.34f, r * 0.5f, waist, g + 0.86f, Shade(straw, 0.85f), true);
            obra.Drum(16, c, 9, r * 0.39f, r * 0.39f, waist - 0.03f, waist + 0.03f, Shade(straw, 0.5f), true);
            if (sencillo) return;
            obra.Fino = true;
            for (int k = 0; k < 44; k++)
            {
                float q = Propio(c.x + k * 1.7f, c.z), z = Propio(c.z + k * 0.9f, c.x), a = k * 2.39996f;
                Vector3 o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)), mid = c + o * (r * 0.33f) + Vector3.up * waist;
                Vector3 foot = c + o * (r * (0.8f + 0.25f * q)) + Vector3.up * (g - 0.04f), tip = c + o * (r * (0.35f + 0.55f * z)) + Vector3.up * (g + 0.86f + 0.2f * q);
                Color t = Shade(straw, 0.8f + 0.4f * z);
                obra.Tubo(0, foot, mid, 0.008f, 0.008f, 3, t, false, Vector3.zero);
                obra.Tubo(0, mid, tip, 0.008f, 0.006f, 3, t, false, Vector3.zero);
                obra.Tubo(0, tip, tip + (o * 0.6f + Vector3.up).normalized * 0.09f, 0.014f, 0.004f, 4, Shade(t, 0.9f), true, Vector3.zero);
            }
            obra.Fino = false;
        }

        /// <summary>Trepadora de flor: sube por la esquina y se echa sobre los balcones.</summary>
        private void Trepadora(Vector3 at, Vector3 along, Vector3 outward, float ground, float top, float reach)
        {
            float bend = Mathf.Min(ground + 3.1f, top - 0.6f);
            Vector3 foot = at + outward * 0.1f;
            obra.Tubo(18, foot + Vector3.up * (ground - 0.2f), foot + along * 0.12f + Vector3.up * bend, 0.055f, 0.035f, 6, Color.white, false, Vector3.zero);
            obra.Tubo(18, foot + along * 0.12f + Vector3.up * bend, foot + along * reach + Vector3.up * (bend + 0.35f), 0.035f, 0.012f, 5, Color.white, false, Vector3.zero);
            obra.Tubo(18, foot + along * 0.12f + Vector3.up * bend, foot + along * 0.5f + Vector3.up * top, 0.03f, 0.012f, 5, Color.white, false, Vector3.zero);
            obra.Cuadro = 1;
            int count = 70 + Mathf.RoundToInt(reach * 16f);
            for (int k = 0; k < count; k++)
            {
                float q = Propio(at.x + k * 1.13, at.z), z = Propio(at.x, at.z + k * 1.7), w = Propio(at.z + k * 0.7, at.x + 3f), run = k / (float)count;
                Vector3 heart = run < 0.22f ? foot + along * 0.1f + Vector3.up * Mathf.Lerp(ground + 0.7f, bend, run / 0.22f)
                    : run < 0.72f ? foot + along * (reach * (run - 0.22f) / 0.5f) + Vector3.up * (bend + 0.35f * (run - 0.22f) / 0.5f - 0.35f * w * w)
                    : foot + along * (0.12f + 0.38f * (run - 0.72f) / 0.28f) + Vector3.up * Mathf.Lerp(bend, top, (run - 0.72f) / 0.28f);
                heart += along * ((q - 0.5f) * 0.6f) + Vector3.up * ((z - 0.5f) * 0.6f) + outward * (0.05f + 0.3f * w);
                Vector3 up = (along * (q - 0.5f) * 1.8f + Vector3.up * (z - 0.62f) * 1.6f + outward * 0.35f).normalized, wide = Vector3.Cross(up, outward).normalized;
                float light = 0.8f + 0.5f * z;
                obra.Tarjeta(14, heart, wide * 0.31f, up * 0.31f, heart - outward * 0.4f, 0.25f, new Color(light * 0.72f, light * 0.78f, light * 0.62f), new Color(light * 0.95f, light, light * 0.8f), 0.1f, 0.35f);
                if (k % 5 != 0 || run < 0.12f) continue;
                obra.Fino = true;
                Vector3 bloom = heart + outward * 0.17f + up * 0.14f;
                for (int e = 0; e < 3; e++)
                {
                    Vector3 c = bloom + along * ((e - 1f) * 0.045f) + Vector3.up * (0.03f * (e % 2));
                    obra.Tubo(0, c, c + (outward + Vector3.up * (e - 1f) * 0.4f).normalized * 0.07f, 0.01f, 0.03f, 5, q < 0.7f ? new Color(0.86f, 0.33f, 0.14f) : new Color(0.8f, 0.24f, 0.3f), true, Vector3.zero);
                }
                obra.Fino = false;
            }
        }

        private void Tejado(World world, Planta plan, Vector2[] ring, System.Func<Vector2, float> top, Vector2 across, float middle, System.Random dice)
        {
            Vector2[] wide = Offset(ring, arenTono > 0f ? -0.5f : -0.32f);
            Color tile = Shade(new Color(1f, Next(dice, 0.95f, 1.08f), Next(dice, 0.8f, 0.98f)), Next(dice, 0.82f, 1.08f));
            // En la plaza, menos amarilla: barro cocido envejecido.
            if (enPlaza) tile = new Color(tile.r * 1.02f, tile.g * 0.9f, tile.b * 0.96f);
            List<int[]> triangles = Triangulate(wide);
            foreach (int[] t in triangles)
                for (int band = 0; band <= quiebros.Length; band++)
                {
                    // Cada faldón entre sus dos quiebros: en casi todas las casas, solo la cumbrera.
                    List<Vector2> part = new List<Vector2> { wide[t[0]], wide[t[1]], wide[t[2]] };
                    if (band > 0) part = Recorta(part, across, middle + quiebros[band - 1], 1f);
                    if (band < quiebros.Length) part = Recorta(part, across, middle + quiebros[band], -1f);
                    for (int k = 1; k + 1 < part.Count; k++)
                    {
                        Vector3 a = obra.P(part[0].x, part[0].y, top(part[0])), b = obra.P(part[k].x, part[k].y, top(part[k])), c = obra.P(part[k + 1].x, part[k + 1].y, top(part[k + 1]));
                        Vector3 thick = Vector3.up * 0.14f;
                        obra.Tri(7, a + thick, b + thick, c + thick, Vector3.up, tile);
                        if (sencillo)
                            foreach (float e in new[] { 1f, -1f }) siluetas.Tri(0, a, b, c, Vector3.up * e, Color.white);
                        obra.Tri(8, a, b, c, Vector3.down, new Color(0.6f, 0.56f, 0.52f));
                    }
                }
            for (int i = 0; i < wide.Length; i++)
            {
                Vector2 a = wide[i], b = wide[(i + 1) % wide.Length], e = b - a;
                float da = Vector2.Dot(a, across) - middle, db = Vector2.Dot(b, across) - middle;
                Vector3 outward = new Vector3(e.y, 0f, e.x);
                List<float> marks = new List<float> { 0f, 1f };
                foreach (float z in quiebros)
                    if ((da - z) * (db - z) < 0f) marks.Add((da - z) / (da - db));
                marks.Sort();
                for (int j = 0; j + 1 < marks.Count; j++)
                {
                    Vector2[] piece = { Vector2.Lerp(a, b, marks[j]), Vector2.Lerp(a, b, marks[j + 1]) };
                    Vector3 q = obra.P(piece[0].x, piece[0].y, top(piece[0])), r = obra.P(piece[1].x, piece[1].y, top(piece[1]));
                    obra.Quad(7, q, r, r + Vector3.up * 0.14f, q + Vector3.up * 0.14f, outward, Shade(tile, 0.75f));
                }
                BocasDeTeja(world, plan, a, b, top, across, middle, tile);
            }
            if (enPlaza && !sencillo) TejasSueltas(wide, top, across, middle, tile);
            Cumbrera(wide, top, across, middle, tile);
        }

        /// <summary>Distancias a la cumbrera en las que cambia la pendiente del tejado que se está levantando.</summary>
        private float[] quiebros = { 0f };
        /// <summary>Iglesia de Arén: media nave central, y altura del quiebro y de la cumbrera sobre el alero.</summary>
        private const float CornisaIglesia = 3.4f, NaveMedia = 3.9f, NaveQuiebro = 1.5f, NaveCumbre = 3.7f;

        /// <summary>Lo que queda de un polígono a un lado de una recta paralela a la cumbrera.</summary>
        private static List<Vector2> Recorta(List<Vector2> shape, Vector2 across, float at, float sign)
        {
            List<Vector2> part = new List<Vector2>();
            for (int k = 0; k < shape.Count; k++)
            {
                Vector2 a = shape[k], b = shape[(k + 1) % shape.Count];
                float da = (Vector2.Dot(a, across) - at) * sign, db = (Vector2.Dot(b, across) - at) * sign;
                if (da >= 0f) part.Add(a);
                if ((da >= 0f) != (db >= 0f)) part.Add(Vector2.Lerp(a, b, da / (da - db)));
            }
            return part;
        }

        /// <summary>Fila de tejas curvas asomando por el alero.</summary>
        private void BocasDeTeja(World world, Planta plan, Vector2 a, Vector2 b, System.Func<Vector2, float> top, Vector2 across, float middle, Color tile)
        {
            Vector2 e = b - a;
            float length = e.magnitude;
            if (length < 1f || Mathf.Abs(Vector2.Dot(e / length, across)) > 0.5f) return;
            Vector2 inward = across * (Vector2.Dot((a + b) / 2f, across) > middle ? -1f : 1f);
            obra.Fino = true;
            int count = Mathf.FloorToInt(length / 0.235f);
            for (int k = 0; k < count; k++)
            {
                Vector2 at = Vector2.Lerp(a, b, (k + 0.5f) / count), back = at + inward * 0.42f, probe = at - inward * 0.25f;
                bool hidden = false;
                foreach (Planta o in world.Plantas)
                    if (probe.x > o.X0 && probe.x < o.X1 && probe.y > o.Y0 && probe.y < o.Y1 && o != plan && o.Kind != "pasadizo") hidden = true;
                if (hidden) continue;
                float jig = Propio(at.x, at.y);
                Vector3 p = obra.P(at.x, at.y, top(at) + 0.13f) - obra.P(inward.x, inward.y, 0f) * (0.05f * jig) + obra.P(0f, 0f, 0f) * (0.05f * jig), q = obra.P(back.x, back.y, top(back) + 0.13f);
                obra.Tubo(7, p, q, 0.098f, 0.082f, 3, Shade(tile, 0.8f + 0.4f * jig), false, Vector3.up);
            }
            obra.Fino = false;
        }

        /// <summary>Caballete: tejas a lo largo de la línea más alta, solo donde hay tejado debajo.</summary>
        private void Cumbrera(Vector2[] wide, System.Func<Vector2, float> top, Vector2 across, float middle, Color tile)
        {
            Vector2 ridge = new Vector2(across.y, -across.x);
            List<float> hits = new List<float>();
            for (int i = 0; i < wide.Length; i++)
            {
                Vector2 a = wide[i], b = wide[(i + 1) % wide.Length];
                float da = Vector2.Dot(a, across) - middle, db = Vector2.Dot(b, across) - middle;
                if (da * db < 0f) hits.Add(Vector2.Dot(Vector2.Lerp(a, b, da / (da - db)), ridge));
            }
            hits.Sort();
            for (int i = 0; i + 1 < hits.Count; i += 2)
            {
                int count = Mathf.Max(1, Mathf.RoundToInt((hits[i + 1] - hits[i]) / 0.42f));
                for (int k = 0; k < count; k++)
                {
                    Vector2 a = across * middle + ridge * Mathf.Lerp(hits[i], hits[i + 1], k / (float)count), b = across * middle + ridge * (Mathf.Lerp(hits[i], hits[i + 1], (k + 1f) / count) + 0.04f);
                    obra.Tubo(7, obra.P(a.x, a.y, top(a) + 0.1f), obra.P(b.x, b.y, top(b) + 0.12f), 0.15f, 0.13f, 4, Shade(tile, 0.85f + 0.3f * Propio(a.x, a.y)), false, Vector3.up);
                }
            }
        }

        /// <summary>Parra que sube por un lado de la puerta y se echa sobre el dintel.</summary>
        private void Parra(Vector3 at, Vector3 u, Vector3 outward, float half, float ground, float top)
        {
            float side = Propio(at.x, at.z) < 0.5f ? -1f : 1f;
            Vector3 foot = at + u * (side * half) + outward * 0.12f;
            obra.Tubo(18, foot + Vector3.up * (ground - 0.2f), foot + Vector3.up * top, 0.045f, 0.03f, 6, Color.white, false, Vector3.zero);
            obra.Tubo(18, foot + Vector3.up * top, foot - u * (side * half * 2.4f) + Vector3.up * (top + 0.15f), 0.03f, 0.015f, 5, Color.white, false, Vector3.zero);
            obra.Cuadro = 1;
            for (int k = 0; k < 34; k++)
            {
                float q = Propio(at.x + k, at.z), z = Propio(at.x, at.z + k * 1.7f), run = k / 34f;
                Vector3 heart = run < 0.35f ? foot + Vector3.up * Mathf.Lerp(ground + 0.9f, top, run / 0.35f) : foot - u * (side * half * 2.5f * (run - 0.35f) / 0.65f) + Vector3.up * (top + 0.05f);
                heart += u * ((q - 0.5f) * 0.35f) + Vector3.up * ((z - 0.5f) * 0.4f);
                Vector3 up = (u * (q - 0.5f) * 1.6f + Vector3.up * (z - 0.62f) * 1.6f + outward * 0.35f).normalized, wide = Vector3.Cross(up, outward).normalized;
                float light = 0.8f + 0.45f * z;
                obra.Tarjeta(14, heart + outward * (0.08f + 0.16f * q), wide * 0.3f, up * 0.3f, heart - outward * 0.4f, 0.25f, new Color(light * 0.8f, light * 0.8f, light * 0.75f), new Color(light, light, light * 0.95f), 0.1f, 0.35f);
            }
        }

        /// <summary>Colegio: dos plantas de ventanales con recercos claros, zócalo de piedra, impostas y pórtico. Alzados inventados sobre la planta del Catastro.</summary>
        private void FachadaEscuela(World world, Planta p, int side, float high, float eaves, System.Action<int, float, float, float, float, float, Color> plate, System.Action<float, float, float, float, float, int, Color> window, Vector3 origin, Vector3 u, Vector3 outward, float length)
        {
            Color white = new Color(1.12f, 1.1f, 1.05f), stone = new Color(0.98f, 0.94f, 0.88f);
            bool entry = side == p.DoorEdge;
            float door = (float)p.DoorOffset, w = (float)Planta.DoorWidth / 2f, second = high + 3.55f;
            // Zócalo de sillarejo, imposta entre plantas y cornisa bajo el alero.
            System.Action<float, float> plinth = (a, b) => { if (b - a > 0.1f) obra.Box(2, origin + u * ((a + b) / 2f), u, outward, b - a, 0.14f, high - 1.6f, high + 0.8f, stone); };
            if (entry)
            {
                plinth(0f, door - w - 0.3f);
                plinth(door + w + 0.3f, length);
            }
            else plinth(0f, length);
            obra.Box(4, origin + u * (length / 2f), u, outward, length + 0.1f, 0.16f, second - 0.32f, second - 0.1f, white);
            obra.Box(4, origin + u * (length / 2f), u, outward, length + 0.16f, 0.3f, eaves - 0.38f, eaves - 0.12f, white);
            foreach (float e in new[] { 0.28f, length - 0.28f }) obra.Box(4, origin + u * e, u, outward, 0.56f, 0.12f, high + 0.8f, eaves - 0.38f, white);
            int columns = Mathf.Max(1, Mathf.FloorToInt((length - 1.4f) / 2.35f));
            for (int k = 0; k < columns; k++)
            {
                float c = 0.7f + (length - 1.4f) * (k + 0.5f) / columns;
                if (!Outdoors(world, p, side, c)) continue;
                if (!(entry && Mathf.Abs(c - door) < w + 1.3f)) window(c, 0.62f, high + 0.95f, high + 2.75f, 0.16f, 4, white);
                if (eaves > second + 2.6f && !(entry && Mathf.Abs(c - door) < 0.9f)) window(c, 0.62f, second + 0.7f, Mathf.Min(eaves - 0.75f, second + 2.6f), 0.16f, 4, white);
            }
            if (!entry) return;
            // Pórtico: dos pilares, losa y rótulo encima.
            Vector3 at = origin + u * door;
            foreach (float e in new[] { -1f, 1f })
            {
                obra.Box(2, at + u * (e * (w + 0.55f)) + outward * 1.35f, u, outward, 0.42f, 0.42f, high - 1.2f, high + 2.75f, stone);
                obra.Box(4, at + u * (e * (w + 0.55f)) + outward * 1.35f, u, outward, 0.54f, 0.54f, high + 2.62f, high + 2.75f, white);
                obra.Box(3, at + u * (e * (w + 0.13f)), u, outward, 0.26f, 0.2f, high - 0.4f, high + PuebloDoorHeight, stone);
            }
            obra.Box(3, at, u, outward, w * 2f + 0.52f, 0.2f, high + PuebloDoorHeight, high + PuebloDoorHeight + 0.3f, stone);
            obra.Box(4, at + outward * 0.85f, u, outward, w * 2f + 1.9f, 1.7f, high + 2.75f, high + 3f, white);
            obra.Box(7, at + outward * 0.85f, u, outward, w * 2f + 2.1f, 1.9f, high + 3f, high + 3.08f, Color.white);
            Rotulo("SchoolSign", at + outward * 0.14f + Vector3.up * (second + 0.42f), outward, 2.6f, 0.65f);
            // Mástil sobre el pórtico y campana de llamada junto a la puerta.
            Vector3 pole = at + u * (w + 0.55f) + outward * 1.35f;
            obra.Tubo(0, pole + Vector3.up * (high + 3f), pole + Vector3.up * (eaves + 2.2f), 0.045f, 0.03f, 8, new Color(0.82f, 0.8f, 0.74f), true, Vector3.zero);
            obra.Drum(0, pole, 8, 0.07f, 0.02f, eaves + 2.2f, eaves + 2.36f, new Color(0.7f, 0.55f, 0.22f), true);
            Vector3 bell = at + u * (w + 0.75f) + outward * 0.3f;
            obra.Box(0, bell - outward * 0.12f, u, outward, 0.04f, 0.4f, high + 2.42f, high + 2.46f, new Color(0.1f, 0.1f, 0.1f));
            obra.Drum(0, bell, 10, 0.13f, 0.07f, high + 2.18f, high + 2.4f, new Color(0.55f, 0.42f, 0.18f), true);
        }

        private void Rotulo(string picture, Vector3 at, Vector3 outward, float width, float height)
        {
            // Los rótulos se ponen una vez, con la casa sencilla: el hilo del detalle no puede crear objetos.
            if (!sencillo) return;
            Texture2D image = Resources.Load<Texture2D>(picture);
            if (image == null) return;
            Vector3 u = new Vector3(-outward.z, 0f, outward.x);
            Mesh mesh = new Mesh { name = "Rótulo" };
            Vector3 a = u * (width / 2f), b = Vector3.up * (height / 2f);
            mesh.vertices = new[] { at - a - b, at + a - b, at + a + b, at - a + b };
            mesh.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f) };
            mesh.normals = new[] { outward, outward, outward, outward };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3, 0, 2, 1, 0, 3, 2 };
            mesh.RecalculateBounds();
            GameObject holder = new GameObject("Rótulo");
            holder.transform.SetParent(root.transform, false);
            holder.AddComponent<MeshFilter>().sharedMesh = mesh;
            holder.AddComponent<MeshRenderer>().sharedMaterial = new Material(Base()) { mainTexture = image, color = Color.white };
        }

        /// <summary>Nave de labor: portón, ventanas altas y contrafuertes.</summary>
        private void FachadaNave(World world, Planta p, int side, bool front, float high, float eaves, System.Action<int, float, float, float, float, float, Color> plate, System.Action<float, float, float, float, float, int, Color> window, Vector3 origin, Vector3 u, Vector3 outward, float length, Color wood)
        {
            Color stone = new Color(0.9f, 0.86f, 0.8f);
            double[] s = p.Side(side);
            float mid = length / 2f, ground = Cota(world, s[0] + s[2] * mid + s[3] * 0.5, s[1] + s[3] * mid - s[2] * 0.5);
            bool gate = front && length > 5f && eaves - ground > 3f;
            if (gate)
            {
                float half = Mathf.Min(1.7f, length / 2f - 0.8f), t = Mathf.Min(ground + 3.2f, eaves - 0.45f);
                Hueco(origin, u, outward, mid - half, mid + half, ground - 0.4f, t, 0.25f, fachadaPiel, fachadaTono);
                plate(8, mid - half, mid + half, ground - 0.4f, t, -0.2f, Shade(wood, 1.9f));
                obra.Box(8, origin + u * mid, u, outward, half * 2f + 0.7f, 0.12f, t, t + 0.28f, new Color(0.75f, 0.66f, 0.56f));
                obra.Fino = true;
                foreach (float e in new[] { -1f, 1f })
                {
                    foreach (float y in new[] { 0.35f, 1.55f, t - ground - 0.35f }) obra.Box(8, origin + u * (mid + e * half * 0.5f) - outward * 0.17f, u, outward, half * 0.94f, 0.06f, ground + y - 0.08f, ground + y + 0.08f, Shade(wood, 2.5f));
                    obra.Box(0, origin + u * (mid + e * 0.12f) - outward * 0.14f, u, outward, 0.05f, 0.06f, ground + 1.1f, ground + 1.35f, new Color(0.12f, 0.11f, 0.1f));
                }
                obra.Fino = false;
            }
            for (float c = 2f; c < length - 1.2f; c += 3.8f)
            {
                if (!Outdoors(world, p, side, c)) continue;
                if (gate && Mathf.Abs(c - mid) < 2.6f || eaves - high < 2.6f) continue;
                window(c, 0.5f, eaves - 1.35f, eaves - 0.65f, 0.12f, 3, stone);
            }
            for (float c = 0.2f; c < length; c += 3.8f)
                if (Outdoors(world, p, side, c) && !(gate && Mathf.Abs(c - mid) < 2.2f)) obra.Box(fachadaPiel, origin + u * c + outward * 0.08f, u, outward, 0.4f, 0.3f, high - 1.5f, eaves - 0.5f, fachadaTono);
        }

        /// <summary>Interior de una casa con puerta: caras de dentro de los muros del núcleo, jambas, suelo y techo.</summary>
        private void Interior(World world, Planta p, Vector2[] ring, float floor, float ceiling, Color wood, System.Random dice)
        {
            Vector2[] inner = Offset(ring, PuebloWall);
            obra.Limpio = true;
            bool church = p.Style == "silleria";
            // En los v2 la nave va encalada, con pilastras y suelo de barro cocido; en penumbra, que la luz entra por puertas y ventanas.
            bool nave = church && moderno;
            if (moderno) obra.Luz = church ? 0.5f : 0.68f;
            int lining = nave ? 4 : church ? 2 : p.Style == "escuela" ? 4 : dice.NextDouble() < 0.7 ? 4 : 5;
            Color tone = Shade(Color.white, church ? 1f : Next(dice, 0.86f, 1f));
            for (int i = 0; i < p.Sides; i++)
            {
                double[] s = p.Side(i);
                Vector2 a = inner[i], b = inner[(i + 1) % inner.Length], u = new Vector2((float)s[2], (float)s[3]);
                Vector3 inward = -new Vector3((float)s[3], 0f, (float)s[2]);
                System.Action<Vector2, Vector2, float, float> face = (q, r, lo, hi) =>
                {
                    // El paño, abierto en las ventanas de este lado.
                    float sq = Vector2.Dot(q - new Vector2((float)s[0], (float)s[1]), u), sr = Vector2.Dot(r - new Vector2((float)s[0], (float)s[1]), u);
                    List<float> cuts = new List<float> { sq, sr };
                    float[][] open = i < huecosDentro.Count ? huecosDentro[i] : new float[0][];
                    foreach (float[] v in open)
                        foreach (float x in new[] { v[0], v[1] }) if (x > sq && x < sr) cuts.Add(x);
                    cuts.Sort();
                    for (int k = 0; k + 1 < cuts.Count; k++)
                    {
                        if (cuts[k + 1] - cuts[k] < 0.005f) continue;
                        Vector2 m = Vector2.Lerp(q, r, (cuts[k] - sq) / (sr - sq)), n = Vector2.Lerp(q, r, (cuts[k + 1] - sq) / (sr - sq));
                        float mid = (cuts[k] + cuts[k + 1]) / 2f, at = lo;
                        while (at < hi - 0.005f)
                        {
                            float[] next = null;
                            foreach (float[] v in open)
                                if (mid > v[0] && mid < v[1] && v[3] > at && v[2] < hi && (next == null || v[2] < next[2])) next = v;
                            float lim = next == null ? hi : Mathf.Max(at, next[2]);
                            if (lim > at) obra.Quad(lining, obra.P(m.x, m.y, at), obra.P(n.x, n.y, at), obra.P(n.x, n.y, lim), obra.P(m.x, m.y, lim), inward, tone);
                            if (next == null) break;
                            at = next[3];
                        }
                    }
                };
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
            if (nave) Pilastras(p, inner, floor, ceiling);
            int paving = nave ? Ladrillo : church ? 3 : p.Style == "escuela" ? 8 : dice.NextDouble() < 0.5 ? 9 : 8;
            foreach (int[] t in Triangulate(inner))
            {
                Vector2 a = inner[t[0]], b = inner[t[1]], c = inner[t[2]];
                obra.Tri(paving, obra.P(a.x, a.y, floor + 0.05f), obra.P(b.x, b.y, floor + 0.05f), obra.P(c.x, c.y, floor + 0.05f), Vector3.up, Color.white);
                obra.Tri(church || p.Style == "escuela" ? 4 : 8, obra.P(a.x, a.y, ceiling), obra.P(b.x, b.y, ceiling), obra.P(c.x, c.y, ceiling), Vector3.down, new Color(1.25f, 1.2f, 1.12f));
            }
            AmueblarPlanta(world, p, inner, floor, ceiling);
            obra.Limpio = false;
            obra.Luz = 1f;
        }

        /// <summary>Zócalo, pilastras y cornisa de piedra en la nave, saltando la puerta y las ventanas. Salen 15 cm: no estorban.</summary>
        private void Pilastras(Planta p, Vector2[] inner, float floor, float ceiling)
        {
            Color stone = new Color(1.25f, 1.2f, 1.1f);
            for (int i = 0; i < p.Sides; i++)
            {
                double[] s = p.Side(i);
                Vector2 a = inner[i], b = inner[(i + 1) % inner.Length], e = (b - a).normalized, start = new Vector2((float)s[0], (float)s[1]);
                Vector3 u = new Vector3(e.x, 0f, -e.y), inward = -new Vector3((float)s[3], 0f, (float)s[2]);
                float run = (b - a).magnitude, off = Vector2.Dot(a - start, e), door = i == p.DoorEdge ? (float)p.DoorOffset - off : -99f;
                float[][] open = i < huecosDentro.Count ? huecosDentro[i] : new float[0][];
                if (run < 2.5f) continue;
                Vector2 m = (a + b) / 2f;
                obra.Box(3, obra.P(m.x, m.y, 0f) + inward * 0.08f, u, inward, run, 0.2f, ceiling - 0.55f, ceiling - 0.2f, stone);
                int count = Mathf.Max(1, Mathf.RoundToInt(run / 4.5f));
                for (int k = 0; k <= count; k++)
                {
                    float x = Mathf.Lerp(0.3f, run - 0.3f, k / (float)count);
                    if (Mathf.Abs(x - door) < 1.2f) continue;
                    bool hueco = false;
                    foreach (float[] v in open) hueco |= x + off > v[0] - 0.4f && x + off < v[1] + 0.4f;
                    if (hueco) continue;
                    Vector2 q = a + e * x;
                    Vector3 at = obra.P(q.x, q.y, 0f) + inward * 0.06f;
                    obra.Box(3, at, u, inward, 0.55f, 0.18f, floor, ceiling - 0.55f, stone);
                    obra.Box(3, at, u, inward, 0.7f, 0.26f, floor, floor + 0.45f, stone);
                    obra.Box(3, at, u, inward, 0.7f, 0.26f, ceiling - 0.8f, ceiling - 0.55f, stone);
                }
            }
        }

        /// <summary>Base cuadrada con reloj y cuerpo octogonal de 3,05 m de radio, con dos pisos de campanas, remate plano y corona de hierro.</summary>
        private void PuebloCampanario(Planta p, Vector2[] ring, float low, float eaves, Color tone)
        {
            float shoulder = eaves - 5.1f, top = eaves + 4.9f, band = shoulder - 4.3f;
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
            EsquinasLadrillo(ring, low - 0.5f, shoulder);
            // Dos cornisas en la base y faldones de teja hasta el ochavo.
            for (int i = 0; i < ring.Length; i++)
            {
                Vector2 a = ring[i], b = ring[(i + 1) % ring.Length], e = (b - a).normalized, m = (a + b) / 2f;
                Vector3 u = new Vector3(e.x, 0f, -e.y), outward = new Vector3(e.y, 0f, e.x), at = obra.P(m.x, m.y, 0f);
                float wide = (b - a).magnitude + 0.3f;
                foreach (float y in new[] { band, shoulder - 0.2f })
                {
                    obra.Box(Ladrillo, at + outward * 0.02f, u, outward, wide - 0.1f, 0.24f, y - 0.14f, y, Color.white);
                    obra.Box(3, at + outward * 0.06f, u, outward, wide, 0.36f, y, y + 0.2f, stone);
                }
                Vector2 ia = Vector2.Lerp(a, c, 0.34f), ib = Vector2.Lerp(b, c, 0.34f);
                obra.Quad(7, obra.P(a.x, a.y, shoulder), obra.P(b.x, b.y, shoulder), obra.P(ib.x, ib.y, shoulder + 0.95f), obra.P(ia.x, ia.y, shoulder + 0.95f), outward + Vector3.up, Color.white);
            }
            foreach (int[] t in Triangulate(ring))
                obra.Tri(3, obra.P(ring[t[0]].x, ring[t[0]].y, shoulder), obra.P(ring[t[1]].x, ring[t[1]].y, shoulder), obra.P(ring[t[2]].x, ring[t[2]].y, shoulder), Vector3.up, Color.white);
            {
                Vector2 a = ring[plaza], b = ring[(plaza + 1) % ring.Length], m = (a + b) / 2f, e = (b - a).normalized;
                Vector3 u = new Vector3(e.x, 0f, -e.y), outward = new Vector3(e.y, 0f, e.x), at = obra.P(m.x, m.y, shoulder - 1.65f);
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
            const float r = 2.78f;
            float tier = (top - shoulder) / 2f, flat = r * Mathf.Cos(Mathf.PI / 8f);
            obra.Drum(Ladrillo, center, 8, r, r, shoulder - 0.2f, top, Color.white, true);
                        obra.Drum(Ladrillo, center, 8, r + 0.1f, r + 0.14f, shoulder + tier - 0.1f, shoulder + tier + 0.14f, Color.white, true);
            obra.Drum(Ladrillo, center, 8, r + 0.12f, r + 0.2f, top - 0.35f, top - 0.05f, Color.white, true);
            obra.Drum(3, center, 8, r + 0.34f, r + 0.34f, top - 0.05f, top + 0.2f, stone, true);
            for (int k = 0; k < 8; k++)
            {
                float a = (k + 1f) * Mathf.PI / 4f, v = (k + 0.5f) * Mathf.PI / 4f;
                Vector3 outward = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)), u = new Vector3(-outward.z, 0f, outward.x), at = center + outward * flat;
                Vector3 corner = new Vector3(Mathf.Cos(v), 0f, Mathf.Sin(v)), across = new Vector3(-corner.z, 0f, corner.x);
                // Aristas de ladrillo, merlones y varillas de la corona.
                obra.Box(Ladrillo, center + corner * (r - 0.1f), across, corner, 0.42f, 0.3f, shoulder, top, Color.white);
                obra.Box(Ladrillo, center + corner * (r - 0.05f), across, corner, 0.44f, 0.36f, top + 0.2f, top + 0.7f, Color.white);
                Vector3 q = center + corner * (r - 0.1f) + Vector3.up * (top + 0.85f), z = center + corner * 1.1f + Vector3.up * (top + 1.9f), w = center + Vector3.up * (top + 2.7f);
                foreach (Vector3[] rod in new[] { new[] { q, z }, new[] { z, w } })
                    foreach (Vector3 side in new[] { across, Vector3.up })
                        foreach (float turn in new[] { -1f, 1f })
                            obra.Quad(0, rod[0] - side * 0.03f, rod[1] - side * 0.03f, rod[1] + side * 0.03f, rod[0] + side * 0.03f, Vector3.Cross(rod[1] - rod[0], side) * turn, iron);
                for (int floor = 0; floor < 2; floor++)
                {
                    float y = shoulder + tier * floor + (floor == 0 ? 1.45f : 1f), spring = y + 1.75f, half = 0.5f;
                    // Arco de ladrillo a sardinel con el hueco oscuro y la campana dentro.
                    Vano(0, at + outward * 0.015f, u, outward, half, y, spring, dark);
                    for (int j = 0; j < 15; j++)
                    {
                        float g0 = (j + 0.06f) * Mathf.PI / 15f, g1 = (j + 0.94f) * Mathf.PI / 15f;
                        Vector3 dp = u * Mathf.Cos(g0) + Vector3.up * Mathf.Sin(g0), dq = u * Mathf.Cos(g1) + Vector3.up * Mathf.Sin(g1), o = at + outward * 0.1f + Vector3.up * spring;
                        Color brick = new Color(0.76f, 0.44f, 0.31f) * (0.8f + 0.28f * Propio(j * 1.9, k + floor * 9));
                        obra.Quad(0, o + dp * half, o + dq * half, o + dq * (half + 0.28f), o + dp * (half + 0.28f), outward, brick);
                        obra.Quad(0, o + dp * half, o + dq * half, o + dq * half - outward * 0.1f, o + dp * half - outward * 0.1f, -(dp + dq), Shade(brick, 0.7f));
                    }
                    foreach (float e in new[] { -1f, 1f }) obra.Box(Ladrillo, at + u * (e * (half + 0.11f)) + outward * 0.04f, u, outward, 0.22f, 0.14f, y, spring, Color.white);
                    obra.Box(3, at + outward * 0.08f, u, outward, half * 2f + 0.6f, 0.26f, y - 0.14f, y, stone);
                    obra.Drum(0, at - outward * 0.12f, 12, 0.36f, 0.3f, y + 0.5f, y + 0.68f, bronze, true);
                    obra.Drum(0, at - outward * 0.12f, 12, 0.28f, 0.2f, y + 0.68f, y + 1.2f, bronze, true);
                    obra.Box(8, at + outward * 0.02f, u, outward, half * 2f, 0.1f, y + 1.22f, y + 1.38f, Color.white);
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
                    // Piedras de remate, cada una a su altura.
                    obra.Fino = true;
                    float run = length / pieces;
                    int caps = Mathf.Max(1, Mathf.RoundToInt(run / 0.48f));
                    for (int j = 0; j < caps; j++)
                    {
                        Vector2 m = Vector2.Lerp(q, r, (j + 0.5f) / caps);
                        float jig = Propio(m.x, m.y), g0 = Mathf.Lerp(gq, gr, (j + 0.5f) / caps) + h;
                        LosaTendida(obra.P(m.x, m.y, g0), new Vector3(u.x, (gr - gq) / run, -u.y) * (run / caps * (0.47f + 0.025f * jig)), new Vector3(-u.y, 0f, -u.x) * ((float)Tapia.Thickness * 0.5f + 0.03f + 0.04f * jig), 0.05f + 0.05f * jig, Shade(tone, 0.82f + 0.3f * Propio(m.y, m.x)));
                    }
                    obra.Fino = false;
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

        /// <summary>Losa de remate tendida según la cuesta del muro: medio largo, medio ancho y grueso.</summary>
        private void LosaTendida(Vector3 at, Vector3 largo, Vector3 ancho, float grueso, Color color)
        {
            Vector3 alto = Vector3.up * grueso, pie = Vector3.up * -0.03f, plano = new Vector3(largo.x, 0f, largo.z);
            obra.Quad(3, at - largo - ancho + alto, at + largo - ancho + alto, at + largo + ancho + alto, at - largo + ancho + alto, Vector3.up, color);
            foreach (float s in new[] { -1f, 1f })
            {
                obra.Quad(3, at - largo + ancho * s + pie, at + largo + ancho * s + pie, at + largo + ancho * s + alto, at - largo + ancho * s + alto, ancho * s, color);
                obra.Quad(3, at + largo * s - ancho + pie, at + largo * s + ancho + pie, at + largo * s + ancho + alto, at + largo * s - ancho + alto, plano * s, color);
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

        /// <summary>Peña caliza: esfera deformada a golpes de ruido, medio enterrada.</summary>
        private void Pena(Mueble m, Vector3 c, Vector3 u, Vector3 v, float w, float d, float g)
        {
            System.Random chip = new System.Random((int)(m.X * 100.0) + (int)(m.Y * 7.0));
            const int rings = 7, around = 12;
            float peak = Mathf.Min(1.4f, (w + d) * 0.4f), ox = Next(chip, 0f, 90f), oy = Next(chip, 0f, 90f);
            Vector3 heart = c + Vector3.up * (g + peak * 0.1f);
            Vector3[,] knob = new Vector3[rings + 1, around];
            for (int j = 0; j <= rings; j++)
                for (int k = 0; k < around; k++)
                {
                    float b = Mathf.Lerp(-0.7f, Mathf.PI / 2f, j / (float)rings), a = k * Mathf.PI * 2f / around;
                    float cx = Mathf.Cos(a) * Mathf.Cos(b), cz = Mathf.Sin(a) * Mathf.Cos(b), cy = Mathf.Sin(b);
                    float bump = 0.72f + 0.42f * Mathf.PerlinNoise(ox + cx * 1.3f + cy, oy + cz * 1.3f) + 0.2f * Mathf.PerlinNoise(ox + cx * 3.7f, oy + cz * 3.7f + cy * 3f);
                    // Caras planas, como parte la caliza.
                    cy = Mathf.Min(cy, 0.72f + 0.1f * cx);
                    knob[j, k] = heart + u * (cx * w * 0.52f * bump) + v * (cz * d * 0.52f * bump) + Vector3.up * (cy * peak * bump);
                }
            Color stone = Shade(new Color(1.06f, 1.04f, 1f), Next(chip, 0.86f, 1.08f));
            for (int j = 0; j < rings; j++)
                for (int k = 0; k < around; k++)
                {
                    Vector3 a = knob[j, k], b = knob[j, (k + 1) % around], e = knob[j + 1, (k + 1) % around], f = knob[j + 1, k];
                    obra.Canto(17, a, b, e, heart, stone);
                    if (j + 1 < rings) obra.Canto(17, a, e, f, heart, stone);
                }
        }

        private void PuebloMueble(World world, Mueble m)
        {
            if (Aerodromo(world, m)) return;
            float suelo = Cota(world, m.X, m.Y) + 0.04f, giro = (float)m.Turn * Mathf.Deg2Rad;
            if (PuebloRecinto(world, m, obra.P(m.X, m.Y, 0f), new Vector3(Mathf.Cos(giro), 0f, -Mathf.Sin(giro)), new Vector3(-Mathf.Sin(giro), 0f, -Mathf.Cos(giro)), (float)m.Width, (float)m.Depth, suelo)) return;
            float g = Cota(world, m.X, m.Y) + 0.04f, w = (float)m.Width, d = (float)m.Depth, a = (float)m.Turn * Mathf.Deg2Rad;
            Vector3 u = new Vector3(Mathf.Cos(a), 0f, -Mathf.Sin(a)), v = new Vector3(-Mathf.Sin(a), 0f, -Mathf.Cos(a)), c = obra.P(m.X, m.Y, 0f);
            Color plain = Color.white, dark = new Color(0.7f, 0.62f, 0.55f);
            System.Action<int, float, float, float, float, float, float, Color> box = (s, x, y, bw, bd, from, to, color) => obra.Box(s, c + u * x + v * y, u, v, bw, bd, g + from, g + to, color);
            if (PuebloBajo(world, m, c, u, v, w, d, g) || PuebloNacional(m, c, u, v, w, d, g)) return;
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
                    if (moderno && obra.Poli(Tonel, Molde.De("tonel"), c + Vector3.up * (g - 0.04f), u, v, Vector3.one * 1.08f, Color.white)) break;
                    obra.Drum(3, c, 8, 0.28f, 0.22f, g, g + 1.6f, plain, false);
                    obra.Drum(3, c, 8, 0.36f, 0.12f, g + 1.6f, g + 1.95f, plain, true);
                    break;
                case "boveda":
                    Boveda(world, c, u, v, w);
                    break;
                case "roca":
                    if (!moderno || !PenascoReal(m, c, u, v, w, d, g)) Pena(m, c, u, v, w, d, g);
                    break;
                case "malecon":
                    // Guardarruedas encalado, con la cabeza redondeada y una franja negra.
                    obra.Drum(4, c, 10, 0.2f, 0.17f, g - 0.4f, g + 0.72f, new Color(1.08f, 1.07f, 1.03f), false);
                    obra.Drum(0, c, 10, 0.183f, 0.178f, g + 0.48f, g + 0.6f, new Color(0.08f, 0.08f, 0.08f), false);
                    obra.Drum(4, c, 10, 0.17f, 0.09f, g + 0.72f, g + 0.82f, new Color(1.08f, 1.07f, 1.03f), true);
                    break;
                case "almiar":
                    Color straw = new Color(0.74f, 0.7f, 0.62f);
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
                            float x = -w / 2f + (k + 0.5f + row % 2 * 0.5f) * w / across, tint = 0.8f + 0.4f * Propio(m.X + k, m.Y + row), r0 = 0.085f + 0.02f * tint, y0 = g + 0.09f + row * 0.165f, l = d * (0.42f + 0.07f * tint);
                            Vector3 at = c + u * x + Vector3.up * y0;
                            obra.Tubo(18, at - v * l, at + v * l, r0, r0 * 0.94f, 7, Shade(plain, tint), false, Vector3.zero);
                            foreach (float e in new[] { -1f, 1f }) Disco(8, at + v * (e * l), u, v * e, r0, 0f, Mathf.PI * 2f, 7, Shade(new Color(1.25f, 1.15f, 0.95f), tint));
                        }
                    break;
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

        /// <summary>Plano del pueblo como imagen (1 o 2 puntos por metro): dibujar mil muros girados en cada fotograma sería absurdo.</summary>
        public static Texture2D PuebloPlan(World world)
        {
            if (planWorld == world && planImage != null) return planImage;
            if (planImage != null) Destroy(planImage);
            planWorld = world;
            const int z = 2;
            int mw = (int)world.Width, mh = (int)world.Height, w = mw * z, h = mh * z;
            // Suelo y relieve, metro a metro; luego se dobla la definición para que las casas tengan el borde limpio.
            Color[] ground = new Color[mw * mh];
            Color earth = new Color(0.47f, 0.48f, 0.34f);
            Color[] firm = { earth, new Color(0.83f, 0.79f, 0.69f), new Color(0.71f, 0.62f, 0.46f), new Color(0.6f, 0.6f, 0.6f) };
            for (int y = 0; y < mh; y++)
                for (int x = 0; x < mw; x++)
                {
                    int kind = world.Paving != null ? Mathf.Min(3, world.Paving[y * mw + x]) : 0;
                    float light = 1f + (kind == 0 ? 0.4f : 0.12f) * Mathf.Clamp((float)(world.Ground(x + 1, y + 1) - world.Ground(x - 1, y - 1)), -0.9f, 0.9f);
                    Color c = firm[kind];
                    ground[y * mw + x] = new Color(c.r * light, c.g * light, c.b * light, 1f);
                }
            Color[] pixels = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++) pixels[(h - 1 - y) * w + x] = ground[y / z * mw + x / z];
            // El arroyo: grava clara y, dentro, el agua.
            if (world.Arroyos.Length > 0)
            {
                PreparaCauces(world);
                Color gravel = new Color(0.74f, 0.71f, 0.62f), water = new Color(0.27f, 0.47f, 0.58f);
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        float agua, wx = (x + 0.5f) / z, wy = (y + 0.5f) / z, d = AlCauce(wx, wy, out agua);
                        if (d > 0f && agua > 0.8f || world.Paving != null && world.Paving[(int)wy * mw + (int)wx] != 0) continue;
                        pixels[(h - 1 - y) * w + x] = agua < 0.8f ? water : gravel;
                    }
            }
            Color roof = new Color(0.55f, 0.33f, 0.24f), open = new Color(0.72f, 0.47f, 0.32f), low = new Color(0.36f, 0.31f, 0.24f);
            foreach (Obstacle o in world.Obstacles)
                if (o.Points != null && !o.Open) PlanFill(pixels, w, h, z, o, o.Tall ? roof : low);
            // Las casas en las que se entra, más claras.
            foreach (Planta p in world.Plantas)
                for (int y = Mathf.Max(0, (int)(p.Y0 * z)); p.Hollow && y <= Mathf.Min(h - 1, (int)(p.Y1 * z)); y++)
                    for (int x = Mathf.Max(0, (int)(p.X0 * z)); x <= Mathf.Min(w - 1, (int)(p.X1 * z)); x++)
                        if (p.Contains((x + 0.5) / z, (y + 0.5) / z)) pixels[(h - 1 - y) * w + x] = open;
            // Contorno oscuro de los tejados y sombra corta al sureste.
            Color[] drawn = (Color[])pixels.Clone();
            for (int y = 1; y < h - 2; y++)
                for (int x = 2; x < w - 1; x++)
                {
                    int i = y * w + x;
                    bool house = drawn[i] == roof || drawn[i] == open;
                    if (house && !(drawn[i - 1] == drawn[i] && drawn[i + 1] == drawn[i] && drawn[i - w] == drawn[i] && drawn[i + w] == drawn[i])) pixels[i] = new Color(0.2f, 0.12f, 0.09f);
                    else if (!house)
                    {
                        Color n = drawn[i + w - 1], m = drawn[i + 2 * w - 2];
                        if (n == roof || n == open || m == roof || m == open) pixels[i] = new Color(drawn[i].r * 0.62f, drawn[i].g * 0.62f, drawn[i].b * 0.62f);
                    }
                }
            planImage = new Texture2D(w, h, TextureFormat.RGB24, true);
            planImage.SetPixels(pixels);
            planImage.filterMode = FilterMode.Trilinear;
            planImage.wrapMode = TextureWrapMode.Clamp;
            planImage.Apply(true, true);
            return planImage;
        }

        private static void PlanFill(Color[] pixels, int w, int h, int z, Obstacle o, Color tone)
        {
            for (int y = Mathf.Max(0, (int)(o.Y0 * z)); y <= Mathf.Min(h - 1, (int)(o.Y1 * z)); y++)
                for (int x = Mathf.Max(0, (int)(o.X0 * z)); x <= Mathf.Min(w - 1, (int)(o.X1 * z)); x++)
                    if (o.Near((x + 0.5) / z, (y + 0.5) / z, 0.24 / z)) pixels[(h - 1 - y) * w + x] = tone;
        }
    }
}
