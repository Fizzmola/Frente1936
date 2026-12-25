using System.Collections.Generic;
using Frente.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Frente.Game
{
    /// <summary>Lo que las casas tapan no se manda a la gráfica (sus sombras sí), y las mallas del pueblo van empaquetadas.</summary>
    public sealed partial class BattlefieldView
    {
        private sealed class Pieza
        {
            public MeshRenderer Dibujo;
            public Bounds Caja;
            public bool Sombra, Tapada;
            /// <summary>Malla con menos caras y desde qué distancia no se distingue de la buena.</summary>
            public MeshFilter Malla;
            public Mesh Cerca, Lejos;
            public float Desde;
            public bool Lejana;
        }

        private readonly List<Pieza> conLejos = new List<Pieza>();

        /// <summary>Solo para comparar imágenes: con false se dibuja también lo tapado.</summary>
        public static bool Tapar = true;
        public static int Tapadas;
        /// <summary>Para medir: que las casas con puerta y los soportales también tapen.</summary>
        internal static bool TapaCasas = true;

        internal void RehazVista() { horizonte.Limpia(); PonMuros(session.Sim.World); if (valle != null) MontesQueTapan(session.Sim.World); }

        private readonly List<Pieza> piezas = new List<Pieza>();
        private readonly Horizonte horizonte = new Horizonte();
        private Vector3 haciaSombra;
        private bool tapando;
        private int vista;

        private void OnEnable() { Camera.onPreCull += AntesDeVer; }

        private void OnDisable() { Camera.onPreCull -= AntesDeVer; }

        private void PreparaVista(World world)
        {
            piezas.Clear();
            conLejos.Clear();
            horizonte.Limpia();
            tapando = false;
            PonMuros(world);
            if (valle != null) MontesQueTapan(world);
            Vector3 rayo = sun.transform.forward;
            haciaSombra = new Vector3(rayo.x, 0f, rayo.z) / Mathf.Max(0.2f, -rayo.y);
        }

        /// <summary>Los paños de casa que no dejan ver lo que hay detrás.</summary>
        private void PonMuros(World world)
        {
            for (int n = 0; n < world.Plantas.Length; n++)
            {
                Planta p = world.Plantas[n];
                if (n < world.PlantaRuined.Length && world.PlantaRuined[n]) continue;
                // Bajo un pasadizo se ve el otro lado.
                if (p.Kind == "pasadizo" || p.Style == "campanario" || p.Style == "corral") continue;
                float low = float.MaxValue;
                for (int i = 0; i < p.Sides; i++) low = Mathf.Min(low, Cota(world, p.Points[i * 2], p.Points[i * 2 + 1]));
                // De un soportal tapa lo que hay detrás de los arcos.
                double[] ring = p.Arcade ? p.BehindArcade() : p.Points;
                for (int i = 0; i < ring.Length / 2; i++)
                {
                    int j = (i + 1) % (ring.Length / 2);
                    Vector3 a = new Vector3((float)ring[i * 2], 0f, (float)(world.Height - ring[i * 2 + 1])), b = new Vector3((float)ring[j * 2], 0f, (float)(world.Height - ring[j * 2 + 1]));
                    if (!TapaCasas && p.DoorEdge >= 0) continue;
                    if (!p.Hollow || i != p.DoorEdge) { horizonte.Pon(a, b, low + (float)p.Eaves); continue; }
                    // Una casa en la que se entra tapa como las demás salvo por el hueco de la puerta: sus ventanas no dejan ver.
                    float length = (b - a).magnitude, half = (float)Planta.DoorWidth / 2f + 0.25f, from = (float)p.DoorOffset - half, to = (float)p.DoorOffset + half;
                    if (from > 0.3f) horizonte.Pon(a, Vector3.Lerp(a, b, from / length), low + (float)p.Eaves);
                    if (to < length - 0.3f) horizonte.Pon(Vector3.Lerp(a, b, to / length), b, low + (float)p.Eaves);
                }
            }
        }

        /// <summary>Terreno cada 8 m para el horizonte: detrás de una loma tampoco se dibuja nada.</summary>
        private void MontesQueTapan(World world)
        {
            const int celda = 8;
            float h = (float)world.Height;
            int nx = (int)world.Width / celda, nz = (int)world.Height / celda;
            float[] baja = new float[nx * nz], fin = new float[nx * nz];
            for (int j = 0; j < nz; j++)
                for (int i = 0; i < nx; i++)
                {
                    float low = float.MaxValue;
                    for (int b = 0; b <= celda; b += 2)
                        for (int a = 0; a <= celda; a += 2) low = Mathf.Min(low, (float)world.Ground(i * celda + a, h - j * celda - b));
                    baja[j * nx + i] = low;
                }
            for (int j = 0; j < nz; j++)
                for (int i = 0; i < nx; i++)
                {
                    float low = float.MaxValue;
                    for (int b = Mathf.Max(0, j - 1); b <= Mathf.Min(nz - 1, j + 1); b++)
                        for (int a = Mathf.Max(0, i - 1); a <= Mathf.Min(nx - 1, i + 1); a++) low = Mathf.Min(low, baja[b * nx + a]);
                    fin[j * nx + i] = low;
                }
            horizonte.PonSuelo(fin, nx, nz, celda);
        }

        private Pieza Apunta(MeshRenderer drawn, Mesh lejos = null, float desde = 0f)
        {
            Pieza p = new Pieza { Dibujo = drawn, Caja = drawn.bounds, Sombra = drawn.shadowCastingMode != ShadowCastingMode.Off };
            piezas.Add(p);
            if (lejos == null) return p;
            p.Malla = drawn.GetComponent<MeshFilter>();
            p.Cerca = p.Malla.sharedMesh;
            p.Lejos = lejos;
            p.Desde = desde;
            conLejos.Add(p);
            return p;
        }

        /// <summary>Cambia suelos y calles por su versión con menos caras donde la diferencia no llega a un punto de pantalla.</summary>
        private void EligeMallas(Camera c, bool principal)
        {
            Vector3 ojo = c.transform.position;
            // La mira acerca; una pantalla con más líneas también distingue más.
            float zoom = principal ? 1.3f * Mathf.Tan(c.fieldOfView * Mathf.Deg2Rad * 0.5f) * 1080f / Mathf.Max(720f, Screen.height) : 0f;
            foreach (Pieza p in conLejos)
            {
                float d = p.Desde * (p.Lejana ? 0.95f : 1f);
                bool lejos = Tapar && p.Caja.SqrDistance(ojo) * zoom * zoom > d * d;
                if (lejos == p.Lejana || p.Malla == null) continue;
                p.Lejana = lejos;
                p.Malla.sharedMesh = lejos ? p.Lejos : p.Cerca;
            }
        }

        private void AntesDeVer(Camera c)
        {
            if (piezas.Count == 0 || c.cullingMask == 0) return;
            bool principal = c == Camera.main, vale = Tapar && principal && !horizonte.Vacio;
            EligeMallas(c, principal);
            if (!vale && !tapando) return;
            if (vale)
            {
                horizonte.Mira(c.transform.position);
                if (tapando && vista == horizonte.Vuelta) return;
                vista = horizonte.Vuelta;
            }
            tapando = vale;
            Tapadas = 0;
            foreach (Pieza p in piezas)
            {
                if (p.Dibujo == null) continue;
                bool hide = vale && horizonte.Tapa(p.Caja);
                if (hide) Tapadas++;
                if (hide == p.Tapada) continue;
                p.Tapada = hide;
                if (p.Sombra) p.Dibujo.shadowCastingMode = hide ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
                else p.Dibujo.forceRenderingOff = hide;
            }
        }

        /// <summary>Ni la planta ni la sombra que echa en el suelo asoman por detrás de las casas.</summary>
        private bool PlantaTapada(Bounds caja, bool sombra)
        {
            if (!Tapar || horizonte.Vacio) return false;
            if (sombra)
            {
                Vector3 corre = haciaSombra * (caja.size.y + 1f);
                Vector3 min = caja.min, max = caja.max;
                caja.Encapsulate(min + corre);
                caja.Encapsulate(max + corre);
            }
            return horizonte.Tapa(caja);
        }

        // ---- mallas ------------------------------------------------------------

        private struct Sitio3 { public Vector3 P; public short Nx, Ny, Nz, Nw; }

        private struct Aspecto { public sbyte Tx, Ty, Tz, Tw; public Color32 C; public Vector2 Uv; public ushort Mx, My; }

        private static readonly VertexAttributeDescriptor[] Reparto =
        {
            new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3, 0),
            new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm16, 4, 0),
            new VertexAttributeDescriptor(VertexAttribute.Tangent, VertexAttributeFormat.SNorm8, 4, 1),
            new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4, 1),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2, 1),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.Float16, 2, 1)
        };

        /// <summary>
        /// 40 octetos por vértice en vez de 72, y la posición aparte: el paso de profundidad y los de sombra, que
        /// dibujan lo mismo otra vez, leen solo 20.
        /// </summary>
        private static void Compacta(List<Vector3> v, List<Vector3> n, List<Vector4> g, List<Color> c, float tono, List<Vector2> uv, List<Vector2> m, out Sitio3[] a, out Aspecto[] b)
        {
            a = new Sitio3[v.Count];
            b = new Aspecto[v.Count];
            for (int i = 0; i < a.Length; i++)
            {
                Vector3 e = n[i];
                a[i] = new Sitio3 { P = v[i], Nx = Corto(e.x), Ny = Corto(e.y), Nz = Corto(e.z) };
                Vector4 s = g != null ? g[i] : new Vector4(1f, 0f, 0f, -1f);
                Color k = c[i];
                b[i] = new Aspecto
                {
                    Tx = Mini(s.x), Ty = Mini(s.y), Tz = Mini(s.z), Tw = Mini(s.w),
                    C = new Color32(Octeto(k.r * tono), Octeto(k.g * tono), Octeto(k.b * tono), Octeto(k.a)),
                    Uv = uv != null && uv.Count > 0 ? uv[i] : Vector2.zero,
                    Mx = Mathf.FloatToHalf(m != null ? m[i].x : 9f), My = Mathf.FloatToHalf(m != null ? m[i].y : 9f)
                };
            }
        }

        private static Mesh Empaqueta(string name, List<Vector3> v, List<Vector3> n, List<Vector4> g, List<Color> c, float tono, List<Vector2> uv, List<Vector2> m, List<int> t)
        {
            Sitio3[] a;
            Aspecto[] b;
            Compacta(v, n, g, c, tono, uv, m, out a, out b);
            Mesh mesh = new Mesh { name = name };
            mesh.indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertexBufferParams(v.Count, Reparto);
            mesh.SetVertexBufferData(a, 0, 0, a.Length, 0);
            mesh.SetVertexBufferData(b, 0, 0, b.Length, 1);
            mesh.triangles = t.ToArray();
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);
            return mesh;
        }

        private static short Corto(float x) { return (short)Mathf.RoundToInt(Mathf.Clamp(x, -1f, 1f) * 32767f); }

        private static sbyte Mini(float x) { return (sbyte)Mathf.RoundToInt(Mathf.Clamp(x, -1f, 1f) * 127f); }

        private static byte Octeto(float x) { return (byte)Mathf.RoundToInt(Mathf.Clamp01(x) * 255f); }
    }
}