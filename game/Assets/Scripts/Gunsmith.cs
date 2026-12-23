using System.Collections.Generic;
using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>Un arma montada: su raíz, las piezas que se mueven y los puntos donde van las manos.</summary>
    public sealed class GunModel
    {
        public int Model;
        public GameObject Root;
        public Transform Bolt;
        public Transform Mag;
        public Transform Clip;
        public Transform Bipod;
        /// <summary>Boca del cañón, en coordenadas del arma.</summary>
        public Vector3 Muzzle;
        /// <summary>Punto del alza por el que se apunta, en coordenadas del arma.</summary>
        public Vector3 Sight;
        /// <summary>P2-13: ventana de expulsión, en coordenadas del arma. De aquí sale la vaina en primera persona.</summary>
        public Vector3 Ejection;
        public Vector3 RightHand;
        public Vector3 LeftHand;
        /// <summary>Donde agarra la mano para cargar: cargador, peine o palanca.</summary>
        public Vector3 MagHand;
        public Vector3 BoltHand;
        public bool BoltAction;
        public bool FixedMagazine;
        /// <summary>F03-040: palanca bajo el cajón (la mano derecha la acciona tras cada disparo).</summary>
        public bool Lever;
        /// <summary>F03-040: corredera bajo el cañón (la mano izquierda la lleva atrás y adelante).</summary>
        public bool Pump;
        public Vector3 BoltHome;
        public Vector3 MagHome;
        public Vector3 BipodHome;
        /// <summary>Cargador que se quita entero, aunque el arma sea de cerrojo.</summary>
        public bool BoxMagazine;
        /// <summary>Hacia dónde sale el cargador; cero, la dirección de siempre para ese modelo.</summary>
        public Vector3 MagExit;
        /// <summary>El cierre va y viene con cada disparo (semiautomáticas y automáticas).</summary>
        public bool Cycles;
        /// <summary>Segundos entre disparos del arma en la mano, para el cierre automático (0: 0,1 s).</summary>
        public float CycleSeconds;
        /// <summary>Malla del catálogo: la palanca baja hacia delante y la mano la sigue.</summary>
        public bool Skinned;
        /// <summary>No expulsa vaina al disparar (revólver, escopetas de cañones basculantes).</summary>
        public bool KeepsCase;
    }

    /// <summary>
    /// Armas low-poly generadas por código a partir de perfiles laterales extruidos, tubos y piezas,
    /// con madera y acero pavonado. Medidas aproximadas de los modelos reales; todos PROVISIONALES
    /// hasta cerrar el catálogo histórico (data/history/catalogo.tsv). Unidades: metros.
    /// Ejes del arma: z hacia la boca, y hacia arriba, origen en el gatillo.
    /// </summary>
    public static class Gunsmith
    {
        public const int Mauser = 0, Mosin = 1, Degtyarev = 2, Zb26 = 3, Naranjero = 4, Mp28 = 5, Mosqueton = 6, Pistol = 7;
        public const int ScopedRifle = 8;
        /// <summary>F03-040: armas alternativas elegibles al desplegar.</summary>
        public const int LeverCarbine = 9, Shotgun = 10;

        public static readonly string[] Names =
        {
            "Fusil Mauser modelo 1893", "Fusil Mosin-Nagant 1891", "Fusil ametrallador Degtiariov DP",
            "Fusil ametrallador ZB vz. 26", "Subfusil «Naranjero» (copia del MP 28)", "Subfusil Bergmann MP 28", "Mosquetón del sanitario (fusil corto)", "Pistola",
            "Fusil de cerrojo con visor (provisional)",
            "Carabina de palanca (aproximación)", "Escopeta de corredera (aproximación)"
        };

        private const int Wood = 0, Steel = 1, Dark = 2, Brass = 3;

        /// <summary>Qué arma lleva cada soldado. Provisional: reparto a revisar con el catálogo histórico.</summary>
        public static int ModelFor(int side, int kind, int soldierId)
        {
            if (kind == 1) return side == 0 ? Degtyarev : Zb26;
            if (kind == 2) return side == 0 ? Naranjero : Mp28;
            if (kind == Arsenal.Sniper) return ScopedRifle;
            // Sanitario e Ingeniero: mosquetón, un fusil corto, en ambos bandos.
            if (kind == Arsenal.Medic || kind == Arsenal.Engineer || kind == Arsenal.Officer) return Mosqueton;
            // Fusileros republicanos: Mauser de los arsenales y Mosin llegados de la URSS.
            return side == 0 && soldierId % 2 == 0 ? Mosin : Mauser;
        }

        /// <summary>
        /// Modelo del arma que el soldado lleva en la mano ahora (F03-033): la pistola si la tiene sacada;
        /// si no, su arma larga. El modelo de la pistola es genérico y PROVISIONAL: la variante histórica
        /// se elegirá con fuentes (data/history/catalogo.tsv).
        /// </summary>
        public static int ModelOf(Soldier s)
        {
            return s.Slot == 1 && s.HasSidearm ? Pistol : ModelFor(s);
        }

        /// <summary>F03-040: arma larga del soldado, teniendo en cuenta la alternativa elegida.</summary>
        public static int ModelFor(Soldier s)
        {
            if (s.Primary != null && !string.IsNullOrEmpty(s.Primary.Model)) return Closest(s.Primary.Model);
            return ModelFor(s.Side, s.Kind, s.Id);
        }

        /// <summary>
        /// Modelo propio (sonido y arma en primera persona) más parecido a una malla de la galería: las armas del
        /// catálogo de Blender reutilizan el sonido y la vista de la familia que les corresponde.
        /// </summary>
        public static int Closest(string mesh)
        {
            if (mesh == "escopeta_palanca" || mesh == "carabina_tigre") return LeverCarbine;
            if (mesh.StartsWith("escopeta")) return Shotgun;
            if (mesh == "fusil_largo_visor") return ScopedRifle;
            if (mesh.StartsWith("subfusil_madera") || mesh == "subfusil_tambor") return Mp28;
            if (mesh.StartsWith("subfusil") || mesh == "carabina_pistolete") return Naranjero;
            if (mesh.StartsWith("ametralladora")) return Degtyarev;
            if (mesh == "lanzallamas" || mesh.StartsWith("mortero")) return Zb26;
            if (mesh.StartsWith("arma_apoyo") || mesh == "fusil_ametrallador") return Zb26;
            if (mesh.StartsWith("carabina") || mesh.StartsWith("mosqueton") || mesh == "fusil_cerrojo_corto") return Mosqueton;
            if (mesh.StartsWith("pistola") || mesh.StartsWith("revolver")) return Pistol;
            if (mesh == "fusil_largo_bayoneta") return Mosin;
            return Mauser;
        }

        // ---- montaje --------------------------------------------------------

        /// <summary>Geometría de una pieza, por material. Los puntos se guardan relativos a su pivote.</summary>
        private sealed class Forge
        {
            public readonly List<Vector3>[] Lists = { new List<Vector3>(), new List<Vector3>(), new List<Vector3>(), new List<Vector3>() };
            public Vector3 Pivot;
            public Mesh[] Meshes;

            public Forge(Vector3 pivot) { Pivot = pivot; }

            public void Tri(int mat, Vector3 a, Vector3 b, Vector3 c, Vector3 outward)
            {
                List<Vector3> l = Lists[mat];
                bool flip = Vector3.Dot(Vector3.Cross(b - a, c - a), outward) < 0f;
                l.Add(a - Pivot);
                l.Add((flip ? c : b) - Pivot);
                l.Add((flip ? b : c) - Pivot);
            }

            public void Quad(int mat, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward)
            {
                Tri(mat, a, b, c, outward);
                Tri(mat, a, c, d, outward);
            }

            public Mesh[] Bake(string name)
            {
                if (Meshes != null) return Meshes;
                Meshes = new Mesh[4];
                for (int i = 0; i < 4; i++)
                {
                    if (Lists[i].Count > 0) Meshes[i] = Shapes.Faceted(name + " " + i, Lists[i]);
                }
                if (Meshes[Wood] != null)
                {
                    List<Vector3> boards = Lists[Wood];
                    Vector2[] grain = new Vector2[boards.Count];
                    for (int i = 0; i < boards.Count; i += 3)
                    {
                        Vector3 normal = Vector3.Cross(boards[i + 1] - boards[i], boards[i + 2] - boards[i]);
                        bool side = Mathf.Abs(normal.x) >= Mathf.Abs(normal.y);
                        for (int j = i; j < i + 3; j++)
                        {
                            Vector3 point = boards[j] + Pivot;
                            grain[j] = new Vector2((side ? point.y : point.x) * 2.5f, point.z * 1.65f);
                        }
                    }
                    Meshes[Wood].uv = grain;
                }
                return Meshes;
            }
        }

        private sealed class Blueprint
        {
            public Forge Body = new Forge(Vector3.zero);
            public Forge Bolt;
            public Forge Mag;
            public Forge Clip;
            public Forge Bipod;
            public GunModel Points = new GunModel();
        }

        private static readonly Dictionary<int, Blueprint> plans = new Dictionary<int, Blueprint>();
        private static Mesh communityPistol;
        private static Material communityPistolMaterial;

        /// <summary>Perfil lateral (pares z, y) extruido entre x0 y x1. Admite perfiles cóncavos.</summary>
        private static void Extrude(Forge f, int mat, float x0, float x1, params float[] zy)
        {
            int n = zy.Length / 2;
            List<Vector2> p = new List<Vector2>(n);
            for (int i = 0; i < n; i++) p.Add(new Vector2(zy[i * 2], zy[i * 2 + 1]));
            float area = 0f;
            for (int i = 0; i < n; i++)
            {
                Vector2 a = p[i];
                Vector2 b = p[(i + 1) % n];
                area += a.x * b.y - b.x * a.y;
            }
            if (area < 0f) p.Reverse();
            // Caras laterales.
            for (int i = 0; i < n; i++)
            {
                Vector2 a = p[i];
                Vector2 b = p[(i + 1) % n];
                Vector3 outward = new Vector3(0f, -(b.x - a.x), b.y - a.y);
                f.Quad(mat, new Vector3(x0, a.y, a.x), new Vector3(x1, a.y, a.x), new Vector3(x1, b.y, b.x), new Vector3(x0, b.y, b.x), outward);
            }
            // Tapas: triangulación por orejas.
            List<int> left = new List<int>();
            for (int i = 0; i < n; i++) left.Add(i);
            int guard = n * n;
            while (left.Count > 3 && guard-- > 0)
            {
                bool cut = false;
                for (int k = 0; k < left.Count; k++)
                {
                    Vector2 a = p[left[(k + left.Count - 1) % left.Count]];
                    Vector2 b = p[left[k]];
                    Vector2 c = p[left[(k + 1) % left.Count]];
                    if ((b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x) <= 0f) continue;
                    bool inside = false;
                    foreach (int j in left)
                    {
                        Vector2 q = p[j];
                        if (Same(q, a) || Same(q, b) || Same(q, c)) continue;
                        if (Inside(q, a, b, c)) { inside = true; break; }
                    }
                    if (inside) continue;
                    Cap(f, mat, a, b, c, x0, x1);
                    left.RemoveAt(k);
                    cut = true;
                    break;
                }
                if (!cut) break;
            }
            if (left.Count == 3) Cap(f, mat, p[left[0]], p[left[1]], p[left[2]], x0, x1);
        }

        private static bool Same(Vector2 a, Vector2 b)
        {
            return Mathf.Abs(a.x - b.x) < 1e-6f && Mathf.Abs(a.y - b.y) < 1e-6f;
        }

        private static bool Inside(Vector2 q, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = (q.x - b.x) * (a.y - b.y) - (a.x - b.x) * (q.y - b.y);
            float d2 = (q.x - c.x) * (b.y - c.y) - (b.x - c.x) * (q.y - c.y);
            float d3 = (q.x - a.x) * (c.y - a.y) - (c.x - a.x) * (q.y - a.y);
            bool neg = d1 < 0f || d2 < 0f || d3 < 0f;
            bool pos = d1 > 0f || d2 > 0f || d3 > 0f;
            return !(neg && pos);
        }

        private static void Cap(Forge f, int mat, Vector2 a, Vector2 b, Vector2 c, float x0, float x1)
        {
            f.Tri(mat, new Vector3(x1, a.y, a.x), new Vector3(x1, b.y, b.x), new Vector3(x1, c.y, c.x), new Vector3(1f, 0f, 0f));
            f.Tri(mat, new Vector3(x0, a.y, a.x), new Vector3(x0, b.y, b.x), new Vector3(x0, c.y, c.x), new Vector3(-1f, 0f, 0f));
        }

        /// <summary>Tubo (o cono) de a a b, con tapas.</summary>
        private static void Tube(Forge f, int mat, Vector3 a, Vector3 b, float ra, float rb, int sides)
        {
            Vector3 axis = (b - a).normalized;
            Vector3 helper = Mathf.Abs(axis.y) > 0.9f ? Vector3.right : Vector3.up;
            Vector3 u = Vector3.Cross(axis, helper).normalized;
            Vector3 v = Vector3.Cross(axis, u).normalized;
            for (int i = 0; i < sides; i++)
            {
                float a0 = (i + 0.5f) * Mathf.PI * 2f / sides;
                float a1 = (i + 1.5f) * Mathf.PI * 2f / sides;
                Vector3 d0 = u * Mathf.Cos(a0) + v * Mathf.Sin(a0);
                Vector3 d1 = u * Mathf.Cos(a1) + v * Mathf.Sin(a1);
                f.Quad(mat, a + d0 * ra, a + d1 * ra, b + d1 * rb, b + d0 * rb, d0 + d1);
                f.Tri(mat, a, a + d0 * ra, a + d1 * ra, -axis);
                f.Tri(mat, b, b + d0 * rb, b + d1 * rb, axis);
            }
        }

        private static void Box(Forge f, int mat, Vector3 center, Vector3 size, Quaternion turn)
        {
            Vector3 h = size / 2f;
            Vector3[] n = { Vector3.right, -Vector3.right, Vector3.up, -Vector3.up, Vector3.forward, -Vector3.forward };
            foreach (Vector3 face in n)
            {
                Vector3 a = Mathf.Abs(face.y) > 0.5f ? Vector3.right : Vector3.up;
                Vector3 b = Vector3.Cross(face, a);
                Vector3 c = new Vector3(face.x * h.x, face.y * h.y, face.z * h.z);
                Vector3 ea = new Vector3(a.x * h.x, a.y * h.y, a.z * h.z);
                Vector3 eb = new Vector3(b.x * h.x, b.y * h.y, b.z * h.z);
                f.Quad(mat, center + turn * (c - ea - eb), center + turn * (c + ea - eb), center + turn * (c + ea + eb), center + turn * (c - ea + eb), turn * face);
            }
        }

        private static void Box(Forge f, int mat, Vector3 center, Vector3 size)
        {
            Box(f, mat, center, size, Quaternion.identity);
        }

        /// <summary>Cinco cartuchos de latón en su peine, para la recarga de los fusiles de cerrojo.</summary>
        /// <summary>
        /// P2-04: cinco cartuchos tumbados y apilados, con la bala hacia la boca, sujetos por el culote a una
        /// lámina vertical. Antes estaban de pie con la bala hacia arriba. Medidas de juego: vaina de 57 mm y
        /// cartucho de 78 mm, aproximadas; el culote queda junto a la cara del cerrojo abierto.
        /// </summary>
        private static Forge StripperClip(Vector3 at)
        {
            Forge clip = new Forge(at);
            float rim = at.z - 0.04f;
            Box(clip, Dark, new Vector3(at.x, at.y, rim - 0.002f), new Vector3(0.016f, 0.06f, 0.004f));
            for (int i = 0; i < 5; i++)
            {
                // Ligero tresbolillo, como quedan en el peine.
                Vector3 back = new Vector3(at.x + (i % 2 == 0 ? -0.0015f : 0.0015f), at.y - 0.022f + i * 0.011f, rim);
                Tube(clip, Brass, back, back + new Vector3(0f, 0f, 0.057f), 0.006f, 0.0055f, 5);
                Tube(clip, Steel, back + new Vector3(0f, 0f, 0.057f), back + new Vector3(0f, 0f, 0.078f), 0.0042f, 0.0015f, 5);
            }
            return clip;
        }

        // ---- modelos ----------------------------------------------------------

        private static Blueprint Plan(int model)
        {
            Blueprint plan;
            if (plans.TryGetValue(model, out plan)) return plan;
            plan = new Blueprint();
            switch (model)
            {
                case Mauser: Rifle(plan, false); break;
                case Mosin: Rifle(plan, true); break;
                case Mosqueton: Rifle(plan, false, true); break;
                case Degtyarev: Dp(plan); break;
                case Zb26: Zb(plan); break;
                case Pistol: Handgun(plan); break;
                case LeverCarbine: Lever(plan); break;
                case Shotgun: PumpGun(plan); break;
                case ScopedRifle:
                    Rifle(plan, true);
                    Scope(plan.Body);
                    break;
                default: Smg(plan, model == Mp28); break;
            }
            plan.Points.Model = model;
            // P2-13: los modelos sin ventana propia conservan el punto de antes, junto al alza.
            if (plan.Points.Ejection == Vector3.zero) plan.Points.Ejection = plan.Points.Sight + new Vector3(0.02f, -0.01f, 0.06f);
            plans[model] = plan;
            return plan;
        }

        private static void Scope(Forge f)
        {
            Box(f, Steel, new Vector3(0f, 0.051f, -0.035f), new Vector3(0.026f, 0.056f, 0.024f));
            Box(f, Steel, new Vector3(0f, 0.051f, 0.115f), new Vector3(0.026f, 0.056f, 0.024f));
            Tube(f, Dark, new Vector3(0f, 0.092f, -0.13f), new Vector3(0f, 0.092f, 0.20f), 0.018f, 0.018f, 14);
            Tube(f, Steel, new Vector3(0f, 0.092f, -0.16f), new Vector3(0f, 0.092f, -0.12f), 0.027f, 0.021f, 14);
            Tube(f, Steel, new Vector3(0f, 0.092f, 0.18f), new Vector3(0f, 0.092f, 0.24f), 0.021f, 0.028f, 14);
        }

        /// <summary>Fusil de cerrojo: Mauser español de 1893 o Mosin-Nagant de 1891.</summary>
        private static void Rifle(Blueprint p, bool mosin, bool carbine = false)
        {
            Forge f = p.Body;
            float butt = mosin ? -0.42f : -0.39f;
            float muzzle = mosin ? 0.88f : carbine ? 0.66f : 0.845f;
            float nose = mosin ? 0.64f : carbine ? 0.5f : 0.68f;
            if (mosin)
            {
                // Mosin: garganta recta, sin pistolete, y depósito que asoma por debajo.
                Extrude(f, Wood, -0.02f, 0.02f, butt, -0.135f, butt, 0.004f, -0.2f, 0f, -0.07f, -0.008f, 0.12f, 0.008f, nose, 0.008f, nose + 0.02f, -0.008f, nose + 0.02f, -0.028f, 0.12f, -0.036f, -0.05f, -0.04f, -0.1f, -0.05f);
                Box(f, Steel, new Vector3(0f, -0.06f, 0.05f), new Vector3(0.026f, 0.04f, 0.085f));
                Tube(f, Steel, new Vector3(0f, 0.012f, -0.07f), new Vector3(0f, 0.012f, 0.12f), 0.016f, 0.016f, 6);
            }
            else
            {
                // Mauser 1893: medio pistolete y depósito enrasado.
                Extrude(f, Wood, -0.021f, 0.021f, butt, -0.135f, butt, 0.005f, -0.2f, 0f, -0.07f, -0.006f, 0.12f, 0.008f, nose, 0.008f, nose + 0.012f, -0.008f, nose + 0.012f, -0.03f, 0.15f, -0.04f, 0.09f, -0.054f, -0.02f, -0.054f, -0.05f, -0.046f, -0.085f, -0.078f, -0.125f, -0.064f);
                Box(f, Steel, new Vector3(0f, -0.056f, 0.035f), new Vector3(0.03f, 0.006f, 0.11f));
                Tube(f, Steel, new Vector3(0f, 0.012f, -0.07f), new Vector3(0f, 0.012f, 0.13f), 0.015f, 0.015f, 8);
            }
            // P2-02: la caja sube hasta y = 0,008 y el guardamanos apoya en ella. Antes la caja acababa en
            // y = 0 (Mosin 0,002) bajo un cañón cuyo fondo está en 0,004-0,006: se veía el fondo por una
            // rendija de 2-5 mm a lo largo de la caja. El alza baja hasta el cañón (antes flotaba 4 mm).
            // Guardamanos superior (recortado en el mosquetón).
            float guard = carbine ? nose - 0.1f : 0.55f;
            Extrude(f, Wood, -0.014f, 0.014f, 0.2f, 0.008f, guard, 0.008f, guard, 0.022f, guard - 0.02f, 0.03f, 0.22f, 0.03f, 0.2f, 0.022f);
            Tube(f, Steel, new Vector3(0f, 0.014f, 0.12f), new Vector3(0f, 0.014f, muzzle), 0.011f, 0.0085f, 8);
            Tube(f, Dark, new Vector3(0f, 0.014f, muzzle - 0.001f), new Vector3(0f, 0.014f, muzzle + 0.0005f), 0.004f, 0.004f, 6);
            // Abrazaderas, cantonera, guardamonte, alza y punto de mira.
            Tube(f, Steel, new Vector3(0f, -0.002f, 0.42f), new Vector3(0f, -0.002f, 0.435f), 0.028f, 0.028f, 8);
            Tube(f, Steel, new Vector3(0f, -0.004f, nose - 0.03f), new Vector3(0f, -0.004f, nose), 0.026f, 0.025f, 8);
            Box(f, Steel, new Vector3(0f, -0.065f, butt + 0.004f), new Vector3(0.044f, 0.14f, 0.008f));
            Extrude(f, Steel, -0.004f, 0.004f, -0.065f, -0.04f, -0.06f, -0.075f, 0.02f, -0.075f, 0.03f, -0.045f, 0.022f, -0.045f, 0.012f, -0.068f, -0.052f, -0.068f, -0.056f, -0.04f);
            Box(f, Dark, new Vector3(0f, -0.055f, -0.02f), new Vector3(0.006f, 0.03f, 0.006f), Quaternion.Euler(15f, 0f, 0f));
            Box(f, Steel, new Vector3(0f, 0.027f, 0.205f), new Vector3(0.024f, 0.018f, 0.06f));
            Box(f, Dark, new Vector3(-0.007f, 0.038f, 0.18f), new Vector3(0.006f, 0.006f, 0.006f));
            Box(f, Dark, new Vector3(0.007f, 0.038f, 0.18f), new Vector3(0.006f, 0.006f, 0.006f));
            Box(f, Steel, new Vector3(0f, 0.03f, muzzle - 0.012f), new Vector3(0.004f, 0.016f, 0.01f));
            if (mosin) Tube(f, Steel, new Vector3(0f, 0.03f, muzzle - 0.02f), new Vector3(0f, 0.03f, muzzle - 0.002f), 0.011f, 0.011f, 6);
            // Cerrojo con la manilla recta a la derecha: pivota sobre su eje.
            Vector3 pivot = new Vector3(0f, 0.022f, -0.02f);
            p.Bolt = new Forge(pivot);
            Tube(p.Bolt, Steel, new Vector3(0f, 0.022f, -0.11f), new Vector3(0f, 0.022f, 0.06f), 0.0085f, 0.0085f, 6);
            Tube(p.Bolt, Steel, new Vector3(0.006f, 0.022f, -0.05f), new Vector3(0.06f, 0.004f, -0.06f), 0.0045f, 0.0045f, 5);
            Box(p.Bolt, Steel, new Vector3(0.064f, 0.002f, -0.061f), new Vector3(0.017f, 0.017f, 0.017f), Quaternion.Euler(30f, 20f, 0f));
            p.Clip = StripperClip(new Vector3(0f, 0.07f, 0.04f));
            GunModel g = p.Points;
            g.BoltAction = true;
            g.Muzzle = new Vector3(0f, 0.014f, muzzle);
            g.Sight = new Vector3(0f, 0.039f, 0.18f);
            // P2-13: la vaina sale por arriba y a la derecha del cajón, delante de la cara del cerrojo abierto
            // (z = -0,025) y detrás de la recámara. Antes salía 21 cm más adelante, sobre el alza y el guardamanos.
            g.Ejection = new Vector3(0.014f, 0.028f, 0.03f);
            g.RightHand = new Vector3(0.01f, -0.045f, -0.085f);
            g.LeftHand = new Vector3(0f, -0.03f, carbine ? 0.24f : 0.29f);
            g.BoltHand = new Vector3(0.066f, 0.002f, -0.061f);
            g.MagHand = new Vector3(0f, 0.08f, 0.04f);
        }

        /// <summary>
        /// F03-040: carabina de palanca de culata recta, depósito tubular bajo el cañón y palanca bajo el cajón.
        /// Aproximación de juego, sin modelo histórico concreto. La mira es abierta: alza en 0,16 y punto en 0,545, a la misma altura.
        /// </summary>
        private static void Lever(Blueprint p)
        {
            Forge f = p.Body;
            Extrude(f, Wood, -0.02f, 0.02f, -0.4f, -0.12f, -0.4f, 0.004f, -0.07f, 0.014f, -0.06f, -0.018f, -0.075f, -0.045f, -0.4f, -0.12f);
            Box(f, Dark, new Vector3(0f, -0.004f, 0.02f), new Vector3(0.03f, 0.058f, 0.16f));
            Tube(f, Steel, new Vector3(0f, 0.012f, 0.1f), new Vector3(0f, 0.012f, 0.56f), 0.0105f, 0.009f, 8);
            Tube(f, Dark, new Vector3(0f, 0.012f, 0.559f), new Vector3(0f, 0.012f, 0.5605f), 0.004f, 0.004f, 6);
            Tube(f, Steel, new Vector3(0f, -0.012f, 0.1f), new Vector3(0f, -0.012f, 0.52f), 0.0085f, 0.0085f, 8);
            Extrude(f, Wood, -0.015f, 0.015f, 0.1f, -0.024f, 0.1f, 0.016f, 0.33f, 0.016f, 0.33f, -0.024f);
            Tube(f, Steel, new Vector3(0f, 0f, 0.33f), new Vector3(0f, 0f, 0.345f), 0.024f, 0.024f, 8);
            Tube(f, Steel, new Vector3(0f, 0f, 0.5f), new Vector3(0f, 0f, 0.512f), 0.021f, 0.021f, 8);
            Box(f, Steel, new Vector3(0.016f, 0.005f, 0.04f), new Vector3(0.004f, 0.012f, 0.03f));
            OpenRearSight(f, 0.16f, 0.02f, 0.034f);
            Box(f, Steel, new Vector3(0f, 0.026f, 0.545f), new Vector3(0.004f, 0.016f, 0.01f));
            // Palanca: gira hacia abajo sobre su eje delantero.
            Vector3 pivot = new Vector3(0f, -0.034f, 0.06f);
            p.Bolt = new Forge(pivot);
            Box(p.Bolt, Steel, new Vector3(0f, -0.038f, 0.01f), new Vector3(0.008f, 0.008f, 0.1f));
            Box(p.Bolt, Steel, new Vector3(0f, -0.07f, -0.035f), new Vector3(0.008f, 0.008f, 0.07f));
            Box(p.Bolt, Steel, new Vector3(0f, -0.054f, -0.07f), new Vector3(0.008f, 0.04f, 0.008f));
            Box(p.Bolt, Steel, new Vector3(0f, -0.054f, 0.0f), new Vector3(0.008f, 0.04f, 0.008f));
            GunModel g = p.Points;
            g.FixedMagazine = true;
            g.Lever = true;
            g.Muzzle = new Vector3(0f, 0.012f, 0.56f);
            g.Sight = new Vector3(0f, 0.034f, 0.16f);
            // P2-13: expulsión por arriba del cajón.
            g.Ejection = new Vector3(0.006f, 0.03f, 0.03f);
            g.RightHand = new Vector3(0.01f, -0.05f, -0.075f);
            g.LeftHand = new Vector3(0f, -0.03f, 0.24f);
            g.BoltHand = new Vector3(0f, -0.068f, -0.035f);
            g.MagHand = new Vector3(0.022f, 0.004f, 0.04f);
        }

        /// <summary>
        /// F03-040: escopeta de corredera con depósito tubular. Sin alza: se apunta por la banda del cañón
        /// hasta el punto de latón de la boca, ambos a 0,033.
        /// </summary>
        private static void PumpGun(Blueprint p)
        {
            Forge f = p.Body;
            Extrude(f, Wood, -0.021f, 0.021f, -0.42f, -0.13f, -0.42f, 0.006f, -0.1f, 0.012f, -0.07f, -0.012f, -0.06f, -0.03f, -0.09f, -0.07f, -0.13f, -0.06f, -0.42f, -0.13f);
            Box(f, Dark, new Vector3(0f, 0f, 0.02f), new Vector3(0.042f, 0.062f, 0.2f));
            Tube(f, Steel, new Vector3(0f, 0.016f, 0.12f), new Vector3(0f, 0.016f, 0.74f), 0.0135f, 0.0125f, 10);
            Tube(f, Dark, new Vector3(0f, 0.016f, 0.739f), new Vector3(0f, 0.016f, 0.7405f), 0.009f, 0.009f, 8);
            Tube(f, Steel, new Vector3(0f, -0.016f, 0.12f), new Vector3(0f, -0.016f, 0.62f), 0.0115f, 0.0115f, 8);
            Box(f, Steel, new Vector3(0f, 0.0305f, 0.43f), new Vector3(0.008f, 0.003f, 0.6f));
            Box(f, Brass, new Vector3(0f, 0.0325f, 0.732f), new Vector3(0.005f, 0.005f, 0.005f));
            Box(f, Steel, new Vector3(0.021f, 0.004f, 0.03f), new Vector3(0.003f, 0.02f, 0.06f));
            Extrude(f, Steel, -0.004f, 0.004f, -0.065f, -0.03f, -0.06f, -0.07f, 0.02f, -0.07f, 0.03f, -0.03f, 0.02f, -0.03f, 0.012f, -0.062f, -0.052f, -0.062f, -0.056f, -0.03f);
            // Corredera de madera: retrocede con la mano izquierda.
            p.Bolt = new Forge(new Vector3(0f, -0.018f, 0.32f));
            Tube(p.Bolt, Wood, new Vector3(0f, -0.018f, 0.24f), new Vector3(0f, -0.018f, 0.4f), 0.022f, 0.022f, 10);
            for (int i = 0; i < 5; i++)
                Tube(p.Bolt, Dark, new Vector3(0f, -0.018f, 0.27f + i * 0.025f), new Vector3(0f, -0.018f, 0.275f + i * 0.025f), 0.0225f, 0.0225f, 10);
            GunModel g = p.Points;
            g.FixedMagazine = true;
            g.Pump = true;
            g.Muzzle = new Vector3(0f, 0.016f, 0.74f);
            g.Sight = new Vector3(0f, 0.033f, 0.1f);
            // P2-13: ventana en el costado derecho del cajón.
            g.Ejection = new Vector3(0.024f, 0.012f, 0.05f);
            g.RightHand = new Vector3(0.01f, -0.05f, -0.085f);
            g.LeftHand = new Vector3(0f, -0.04f, 0.32f);
            g.BoltHand = new Vector3(0.024f, 0.004f, 0.03f);
            g.MagHand = new Vector3(0f, -0.045f, 0.06f);
        }

        /// <summary>Degtiariov DP, con su cargador plano de disco encima. Republicano.</summary>
        private static void Dp(Blueprint p)
        {
            Forge f = p.Body;
            Extrude(f, Wood, -0.022f, 0.022f, -0.52f, -0.135f, -0.52f, 0.005f, -0.14f, 0.018f, -0.13f, -0.022f, -0.07f, -0.04f, -0.078f, -0.105f, -0.12f, -0.105f, -0.165f, -0.06f);
            Box(f, Dark, new Vector3(0f, 0f, 0.03f), new Vector3(0.046f, 0.05f, 0.34f));
            Extrude(f, Steel, -0.004f, 0.004f, -0.1f, -0.025f, -0.095f, -0.06f, -0.02f, -0.06f, -0.015f, -0.025f, -0.025f, -0.025f, -0.03f, -0.05f, -0.085f, -0.05f, -0.09f, -0.025f);
            // Camisa perforada del cañón, con las ranuras pintadas oscuras, y apagallamas cónico.
            Tube(f, Steel, new Vector3(0f, 0f, 0.2f), new Vector3(0f, 0f, 0.6f), 0.03f, 0.03f, 10);
            for (int i = 0; i < 6; i++)
            {
                float z = 0.25f + i * 0.055f;
                Box(f, Dark, new Vector3(0.0285f, 0.004f, z), new Vector3(0.004f, 0.012f, 0.03f));
                Box(f, Dark, new Vector3(-0.0285f, 0.004f, z), new Vector3(0.004f, 0.012f, 0.03f));
            }
            Tube(f, Dark, new Vector3(0f, 0f, 0.6f), new Vector3(0f, 0f, 0.72f), 0.011f, 0.011f, 8);
            Tube(f, Steel, new Vector3(0f, 0f, 0.66f), new Vector3(0f, 0f, 0.74f), 0.012f, 0.026f, 10);
            Box(f, Steel, new Vector3(0f, 0.056f, 0.6f), new Vector3(0.004f, 0.054f, 0.012f));
            Box(f, Steel, new Vector3(-0.012f, 0.052f, 0.6f), new Vector3(0.003f, 0.044f, 0.012f));
            Box(f, Steel, new Vector3(0.012f, 0.052f, 0.6f), new Vector3(0.003f, 0.044f, 0.012f));
            OpenRearSight(f, -0.11f, 0.025f, 0.083f);
            p.Mag = new Forge(new Vector3(0f, 0.045f, 0.03f));
            Tube(p.Mag, Dark, new Vector3(0f, 0.028f, 0.03f), new Vector3(0f, 0.048f, 0.03f), 0.122f, 0.13f, 20);
            Tube(p.Mag, Steel, new Vector3(0f, 0.048f, 0.03f), new Vector3(0f, 0.055f, 0.03f), 0.13f, 0.122f, 20);
            Tube(p.Mag, Dark, new Vector3(0f, 0.055f, 0.03f), new Vector3(0f, 0.06f, 0.03f), 0.12f, 0.11f, 20);
            Tube(p.Mag, Steel, new Vector3(0f, 0.06f, 0.03f), new Vector3(0f, 0.066f, 0.03f), 0.045f, 0.034f, 12);
            p.Bolt = new Forge(new Vector3(0.03f, -0.005f, 0.06f));
            Box(p.Bolt, Steel, new Vector3(0.038f, -0.005f, 0.06f), new Vector3(0.032f, 0.012f, 0.014f));
            p.Bipod = Bipod(new Vector3(0f, -0.032f, 0.55f), 0.3f);
            GunModel g = p.Points;
            g.Muzzle = new Vector3(0f, 0f, 0.74f);
            g.Sight = new Vector3(0f, 0.083f, -0.11f);
            g.RightHand = new Vector3(0.01f, -0.075f, -0.105f);
            g.LeftHand = new Vector3(0f, -0.04f, 0.16f);
            g.BoltHand = new Vector3(0.05f, -0.005f, 0.06f);
            g.MagHand = new Vector3(0.1f, 0.05f, 0.03f);
        }

        /// <summary>ZB vz. 26: cargador curvo encima, cañón con aletas y miras desplazadas a la izquierda.</summary>
        private static void Zb(Blueprint p)
        {
            Forge f = p.Body;
            Extrude(f, Wood, -0.022f, 0.022f, -0.48f, -0.125f, -0.48f, 0.004f, -0.16f, 0.012f, -0.16f, -0.03f, -0.3f, -0.06f, -0.48f, -0.125f);
            Extrude(f, Wood, -0.016f, 0.016f, -0.08f, -0.025f, -0.045f, -0.025f, -0.065f, -0.11f, -0.105f, -0.11f);
            Box(f, Dark, new Vector3(0f, -0.003f, 0f), new Vector3(0.05f, 0.055f, 0.32f));
            Extrude(f, Steel, -0.004f, 0.004f, -0.035f, -0.03f, -0.03f, -0.06f, 0.035f, -0.06f, 0.04f, -0.03f, 0.03f, -0.03f, 0.025f, -0.05f, -0.025f, -0.05f, -0.025f, -0.03f);
            Tube(f, Steel, new Vector3(0f, 0.002f, 0.16f), new Vector3(0f, 0.002f, 0.42f), 0.02f, 0.02f, 8);
            for (int i = 0; i < 6; i++)
            {
                float z = 0.18f + i * 0.04f;
                Tube(f, Steel, new Vector3(0f, 0.002f, z), new Vector3(0f, 0.002f, z + 0.012f), 0.03f, 0.03f, 8);
            }
            Tube(f, Steel, new Vector3(0f, 0.002f, 0.42f), new Vector3(0f, 0.002f, 0.62f), 0.012f, 0.011f, 8);
            Tube(f, Steel, new Vector3(0f, 0.002f, 0.6f), new Vector3(0f, 0.002f, 0.68f), 0.013f, 0.02f, 8);
            Tube(f, Dark, new Vector3(0f, -0.035f, 0.15f), new Vector3(0f, -0.035f, 0.5f), 0.01f, 0.01f, 6);
            // Asa de transporte y miras a la izquierda del cargador.
            Box(f, Steel, new Vector3(0f, 0.04f, 0.22f), new Vector3(0.01f, 0.05f, 0.012f));
            Box(f, Wood, new Vector3(0f, 0.07f, 0.22f), new Vector3(0.02f, 0.016f, 0.1f));
            Box(f, Steel, new Vector3(-0.034f, 0.04f, -0.08f), new Vector3(0.008f, 0.03f, 0.02f));
            Box(f, Steel, new Vector3(-0.026f, 0.035f, 0.6f), new Vector3(0.006f, 0.04f, 0.01f));
            p.Mag = new Forge(new Vector3(0f, 0.03f, 0.02f));
            Box(p.Mag, Dark, new Vector3(0f, 0.07f, 0.025f), new Vector3(0.022f, 0.09f, 0.06f), Quaternion.Euler(-12f, 0f, 0f));
            Box(p.Mag, Dark, new Vector3(0f, 0.125f, 0.042f), new Vector3(0.022f, 0.04f, 0.058f), Quaternion.Euler(-28f, 0f, 0f));
            p.Bolt = new Forge(new Vector3(0.03f, 0f, 0.08f));
            Box(p.Bolt, Steel, new Vector3(0.04f, 0f, 0.08f), new Vector3(0.03f, 0.01f, 0.012f));
            p.Bipod = Bipod(new Vector3(0f, -0.03f, 0.42f), 0.28f);
            GunModel g = p.Points;
            g.Muzzle = new Vector3(0f, 0.002f, 0.68f);
            g.Sight = new Vector3(-0.034f, 0.057f, -0.08f);
            g.RightHand = new Vector3(0.01f, -0.07f, -0.085f);
            g.LeftHand = new Vector3(0f, -0.045f, 0.2f);
            g.BoltHand = new Vector3(0.055f, 0f, 0.08f);
            g.MagHand = new Vector3(0f, 0.12f, 0.04f);
        }

        /// <summary>Alza abierta, con espacio entre las dos orejas para ver el punto delantero.</summary>
        private static void OpenRearSight(Forge f, float z, float baseY, float sightY)
        {
            float notchY = sightY - 0.003f;
            Box(f, Steel, new Vector3(0f, (baseY + notchY) * 0.5f, z), new Vector3(0.025f, notchY - baseY, 0.02f));
            Box(f, Dark, new Vector3(-0.009f, sightY, z), new Vector3(0.007f, 0.006f, 0.012f));
            Box(f, Dark, new Vector3(0.009f, sightY, z), new Vector3(0.007f, 0.006f, 0.012f));
        }

        /// <summary>Subfusil de culata de madera, camisa perforada y cargador a la izquierda.</summary>
        private static void Smg(Blueprint p, bool german)
        {
            Forge f = p.Body;
            Extrude(f, Wood, -0.02f, 0.02f, -0.42f, -0.11f, -0.42f, 0.002f, -0.12f, 0.002f, -0.05f, -0.008f, 0.1f, 0f, 0.1f, -0.035f, 0f, -0.04f, -0.04f, -0.04f, -0.07f, -0.042f, -0.115f, -0.058f);
            Tube(f, Steel, new Vector3(0f, 0.018f, -0.13f), new Vector3(0f, 0.018f, 0.12f), 0.018f, 0.018f, 8);
            Tube(f, Steel, new Vector3(0f, 0.018f, 0.12f), new Vector3(0f, 0.018f, 0.37f), 0.016f, 0.016f, 8);
            for (int i = 0; i < 4; i++)
            {
                float z = 0.15f + i * 0.055f;
                Box(f, Dark, new Vector3(0.015f, 0.022f, z), new Vector3(0.004f, 0.008f, 0.025f));
                Box(f, Dark, new Vector3(-0.015f, 0.022f, z), new Vector3(0.004f, 0.008f, 0.025f));
            }
            Tube(f, Dark, new Vector3(0f, 0.018f, 0.37f), new Vector3(0f, 0.018f, 0.39f), 0.007f, 0.007f, 6);
            Tube(f, Steel, new Vector3(-0.015f, 0.012f, 0.095f), new Vector3(-0.05f, 0.012f, 0.095f), 0.018f, 0.018f, 6);
            Extrude(f, Steel, -0.004f, 0.004f, -0.06f, -0.038f, -0.055f, -0.07f, 0.01f, -0.07f, 0.015f, -0.038f, 0.006f, -0.038f, 0.002f, -0.062f, -0.048f, -0.062f, -0.052f, -0.038f);
            OpenRearSight(f, -0.02f, 0.034f, 0.052f);
            Box(f, Steel, new Vector3(0f, 0.042f, 0.36f), new Vector3(0.004f, 0.02f, 0.01f));
            if (german) Box(f, Steel, new Vector3(0f, -0.05f, -0.41f), new Vector3(0.042f, 0.12f, 0.008f));
            p.Mag = new Forge(new Vector3(-0.05f, 0.012f, 0.095f));
            Box(p.Mag, Dark, new Vector3(-0.12f, 0.012f, 0.095f), new Vector3(0.15f, 0.028f, 0.034f));
            p.Bolt = new Forge(new Vector3(0.02f, 0.025f, -0.02f));
            Box(p.Bolt, Steel, new Vector3(0.028f, 0.025f, -0.02f), new Vector3(0.022f, 0.01f, 0.01f));
            GunModel g = p.Points;
            g.Muzzle = new Vector3(0f, 0.018f, 0.39f);
            g.Sight = new Vector3(0f, 0.052f, -0.02f);
            g.RightHand = new Vector3(0.008f, -0.05f, -0.075f);
            g.LeftHand = new Vector3(-0.03f, -0.005f, 0.09f);
            g.BoltHand = new Vector3(0.04f, 0.025f, -0.02f);
            g.MagHand = new Vector3(-0.15f, 0.012f, 0.095f);
        }

        /// <summary>
        /// Pistola semiautomática genérica de corredera, de unos 20 cm. Sin marca ni modelo real:
        /// proporciones aproximadas y siluetas propias. Origen en el gatillo, como las demás armas.
        /// </summary>
        private static void Handgun(Blueprint p)
        {
            Forge f = p.Body;
            // Armazón con la empuñadura inclinada hacia atrás y el guardamonte.
            Extrude(f, Dark, -0.012f, 0.012f, -0.07f, -0.005f, 0.1f, -0.005f, 0.1f, -0.03f, 0.045f, -0.03f, 0.04f, -0.055f, -0.005f, -0.055f, -0.01f, -0.03f, -0.025f, -0.03f, -0.045f, -0.14f, -0.09f, -0.14f);
            // Cachas de madera a ambos lados de la empuñadura.
            Extrude(f, Wood, -0.0135f, 0.0135f, -0.03f, -0.045f, -0.043f, -0.133f, -0.083f, -0.133f, -0.074f, -0.02f);
            Tube(f, Steel, new Vector3(0f, 0.012f, 0.1f), new Vector3(0f, 0.012f, 0.112f), 0.007f, 0.006f, 6);
            Tube(f, Dark, new Vector3(0f, 0.012f, 0.111f), new Vector3(0f, 0.012f, 0.1125f), 0.003f, 0.003f, 5);
            Box(f, Steel, new Vector3(0f, -0.03f, 0.016f), new Vector3(0.006f, 0.02f, 0.008f), Quaternion.Euler(-12f, 0f, 0f));
            Box(f, Dark, new Vector3(0f, 0.006f, -0.082f), new Vector3(0.008f, 0.014f, 0.012f));
            // Corredera: retrocede al montar el arma.
            Vector3 slide = new Vector3(0f, 0.017f, 0.015f);
            p.Bolt = new Forge(slide);
            Box(p.Bolt, Steel, slide, new Vector3(0.026f, 0.03f, 0.18f));
            Box(p.Bolt, Dark, new Vector3(0f, 0.036f, -0.068f), new Vector3(0.012f, 0.008f, 0.008f));
            Box(p.Bolt, Dark, new Vector3(0f, 0.036f, 0.098f), new Vector3(0.004f, 0.009f, 0.008f));
            for (int i = 0; i < 4; i++) Box(p.Bolt, Dark, new Vector3(0.0135f, 0.017f, -0.05f + i * 0.012f), new Vector3(0.002f, 0.022f, 0.005f));
            // Cargador: sale hacia abajo por la empuñadura.
            Vector3 magAt = new Vector3(0f, -0.14f, -0.066f);
            p.Mag = new Forge(magAt);
            Box(p.Mag, Dark, magAt, new Vector3(0.022f, 0.012f, 0.045f));
            GunModel g = p.Points;
            g.Muzzle = new Vector3(0f, 0.012f, 0.112f);
            g.Sight = new Vector3(0f, 0.04f, -0.068f);
            g.RightHand = new Vector3(0.004f, -0.065f, -0.052f);
            g.LeftHand = new Vector3(-0.026f, -0.092f, -0.05f);
            g.BoltHand = new Vector3(0.02f, 0.0f, -0.075f);
            g.MagHand = magAt;
        }

        /// <summary>Bípode plegado hacia delante bajo el cañón; se despliega al tumbarse.</summary>
        private static Forge Bipod(Vector3 hinge, float length)
        {
            Forge legs = new Forge(hinge);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 top = hinge + new Vector3(0.012f * side, 0f, 0f);
                Tube(legs, Steel, top, top + new Vector3(0.025f * side, -0.006f, -length), 0.006f, 0.005f, 5);
            }
            Tube(legs, Steel, hinge + new Vector3(-0.02f, 0f, 0f), hinge + new Vector3(0.02f, 0f, 0f), 0.012f, 0.012f, 6);
            return legs;
        }

        // ---- instancias -------------------------------------------------------

        /// <summary>Monta un arma bajo parent. Las mallas se generan una vez por modelo y se comparten.</summary>
        public static GunModel Build(int model, Transform parent, BattlefieldView view, bool shadows)
        {
            Blueprint plan = Plan(model);
            GunModel g = new GunModel();
            GunModel p = plan.Points;
            g.Model = model;
            g.Muzzle = p.Muzzle;
            g.Sight = p.Sight;
            g.Ejection = p.Ejection;
            g.RightHand = p.RightHand;
            g.LeftHand = p.LeftHand;
            g.MagHand = p.MagHand;
            g.BoltHand = p.BoltHand;
            g.BoltAction = p.BoltAction;
            g.FixedMagazine = p.FixedMagazine;
            g.Lever = p.Lever;
            g.Pump = p.Pump;
            g.Root = new GameObject(Names[model]);
            g.Root.transform.SetParent(parent, false);
            if (model == Pistol && MountCommunityPistol(g, view, shadows)) return g;
            Place(plan.Body, g.Root.transform, view, model, "cuerpo", shadows);
            if (plan.Bolt != null) { g.Bolt = Place(plan.Bolt, g.Root.transform, view, model, "cerrojo", shadows); g.BoltHome = plan.Bolt.Pivot; }
            if (plan.Mag != null) { g.Mag = Place(plan.Mag, g.Root.transform, view, model, "cargador", shadows); g.MagHome = plan.Mag.Pivot; }
            if (plan.Bipod != null) { g.Bipod = Place(plan.Bipod, g.Root.transform, view, model, "bípode", shadows); g.BipodHome = plan.Bipod.Pivot; }
            if (plan.Clip != null)
            {
                g.Clip = Place(plan.Clip, g.Root.transform, view, model, "peine", shadows);
                g.Clip.gameObject.SetActive(false);
            }
            return g;
        }

        private static bool MountCommunityPistol(GunModel g, BattlefieldView view, bool shadows)
        {
            if (communityPistol == null)
            {
                GameObject source = Resources.Load<GameObject>("MauserC96");
                MeshFilter filter = source == null ? null : source.GetComponentInChildren<MeshFilter>();
                communityPistol = filter == null ? null : filter.sharedMesh;
            }
            if (communityPistolMaterial == null)
                communityPistolMaterial = view.ImportedSurface("Mauser C96", "MauserC96Palette", Color.white);
            if (communityPistol == null || communityPistolMaterial == null) return false;
            g.Root.name = "Pistola Mauser C96";
            g.Root.AddComponent<MeshFilter>().sharedMesh = communityPistol;
            MeshRenderer renderer = g.Root.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = communityPistolMaterial;
            if (!shadows) renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            g.Muzzle = new Vector3(0f, 0.016f, 0.226f);
            g.Sight = new Vector3(0f, 0.032f, -0.07f);
            g.RightHand = new Vector3(0.004f, -0.065f, -0.066f);
            g.LeftHand = new Vector3(-0.027f, -0.087f, -0.062f);
            g.MagHand = new Vector3(-0.014f, 0.076f, 0.045f);
            g.BoltHand = new Vector3(0.017f, 0.028f, -0.043f);
            g.FixedMagazine = true;
            return true;
        }

        private static Transform Place(Forge forge, Transform parent, BattlefieldView view, int model, string part, bool shadows)
        {
            Mesh[] meshes = forge.Bake(Names[model] + ": " + part);
            GameObject holder = new GameObject(part);
            holder.transform.SetParent(parent, false);
            holder.transform.localPosition = forge.Pivot;
            for (int i = 0; i < meshes.Length; i++)
            {
                if (meshes[i] == null) continue;
                GameObject piece = new GameObject(part + " " + i);
                piece.transform.SetParent(holder.transform, false);
                piece.AddComponent<MeshFilter>().sharedMesh = meshes[i];
                MeshRenderer r = piece.AddComponent<MeshRenderer>();
                r.sharedMaterial = view.GunMaterial(i, model);
                if (!shadows) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            return holder.transform;
        }

        // ---- mecánica ---------------------------------------------------------

        /// <summary>
        /// Coloca cerrojo, cargador, peine y bípode según el momento de la recarga o del disparo, y dice
        /// dónde van las manos (coordenadas del arma). La misma función sirve en primera y tercera persona.
        /// reload: progreso de 0 a 1, o negativo si no recarga. sinceShot: segundos desde el último disparo.
        /// </summary>
        public static void Work(GunModel g, float reload, float sinceShot, bool prone, out Vector3 right, out Vector3 left, out Vector3 tilt)
        {
            right = g.RightHand;
            left = g.LeftHand;
            tilt = Vector3.zero;
            float open = 0f;
            float magOut = 0f;
            bool clip = false;
            // P2-03: cuánto ha llegado la mano derecha de la empuñadura a la bola de la manilla (fusiles de cerrojo).
            float reach = 0f;
            if (reload >= 0f)
            {
                tilt = new Vector3(-12f, 0f, 22f) * Ease(Mathf.Min(1f, Mathf.Min(reload, 1f - reload) * 6f));
                if (g.BoltAction && !g.BoxMagazine)
                {
                    // Abrir el cerrojo, peine por arriba, empujar los cartuchos y cerrar.
                    open = reload < 0.15f ? reload / 0.15f : reload < 0.8f ? 1f : Mathf.Max(0f, 1f - (reload - 0.8f) / 0.1f);
                    // La mano va a la manilla en el primer 7 % (0,21 s con 3 s de recarga) y vuelve en el último 8 %.
                    reach = Ease(Mathf.Min(reload / 0.07f, (1f - reload) / 0.08f));
                    // P2-04: la mano izquierda va del guardamanos a la cartuchera, trae el peine hasta el cajón,
                    // empuja con el pulgar (40-70 %, donde suenan los dos roces) y vuelve. Antes saltaba de un sitio
                    // a otro en un fotograma y el peine aparecía de golpe encima del arma.
                    Vector3 pouch = new Vector3(-0.12f, -0.25f, -0.1f);
                    Vector3 guide = g.MagHand + new Vector3(0f, 0.04f, -0.02f);
                    Vector3 pushed = guide + new Vector3(0f, -0.045f, 0f);
                    float push = Mathf.Clamp01((reload - 0.4f) / 0.3f);
                    if (reload < 0.1f) left = g.LeftHand;
                    else if (reload < 0.18f) left = Vector3.Lerp(g.LeftHand, pouch, Ease((reload - 0.1f) / 0.08f));
                    else if (reload < 0.27f) left = Vector3.Lerp(pouch, guide, Ease((reload - 0.18f) / 0.09f));
                    else if (reload < 0.78f) left = Vector3.Lerp(guide, pushed, push);
                    else left = Vector3.Lerp(pushed, g.LeftHand, Ease((reload - 0.78f) / 0.1f));
                    // El peine sale de la cartuchera con la mano y baja con el pulgar; desaparece al vaciarse.
                    clip = g.Clip != null && g.Model != ScopedRifle && reload > 0.19f && reload < 0.78f;
                    if (clip) g.Clip.localPosition = left - (guide - (g.MagHand - new Vector3(0f, 0.01f, 0f)));
                }
                else if (g.FixedMagazine)
                {
                    if (reload > 0.22f && reload < 0.79f)
                        left = g.MagHand + Vector3.up * ((g.MagHand.y < 0f ? -0.04f : 0.04f) * (1f - Mathf.Clamp01((reload - 0.35f) / 0.35f)));
                    if (reload < 0.2f || reload > 0.8f) right = g.BoltHand;
                }
                else
                {
                    // Fuera el cargador vacío, cargador nuevo y montar el arma.
                    magOut = reload < 0.15f ? 0f : reload < 0.35f ? (reload - 0.15f) / 0.2f : reload < 0.5f ? 1f : reload < 0.7f ? 1f - (reload - 0.5f) / 0.2f : 0f;
                    if (reload < 0.72f) left = g.MagHand + MagAway(g) * Ease(magOut);
                    if (reload > 0.72f && reload < 0.92f)
                    {
                        if (!g.BoltAction) right = g.BoltHand;
                        else reach = Ease(Mathf.Min((reload - 0.72f) / 0.05f, (0.92f - reload) / 0.05f));
                        open = Mathf.Sin((reload - 0.72f) / 0.2f * Mathf.PI);
                    }
                    if (reload > 0.33f && reload < 0.52f) left = new Vector3(-0.14f, -0.26f, -0.05f);
                }
            }
            else if (g.BoltAction && sinceShot > 0.1f && sinceShot < 0.97f)
            {
                // Tras cada disparo, la mano derecha acciona el cerrojo. P2-03: antes saltaba de la empuñadura a la
                // manilla en un fotograma (78 mm); ahora llega entre 0,10 y 0,22 s y vuelve entre 0,85 y 0,97 s.
                // El cerrojo se mueve igual que antes (0,22-0,85 s), así que los sonidos de F03-039 siguen en su sitio.
                reach = Ease(Mathf.Min((sinceShot - 0.1f) / 0.12f, (0.97f - sinceShot) / 0.12f));
                if (sinceShot > 0.22f && sinceShot < 0.85f) open = Mathf.Sin((sinceShot - 0.22f) / 0.63f * Mathf.PI);
            }
            else if ((g.Lever || g.Pump) && reload < 0f && sinceShot > 0.12f && sinceShot < 0.62f)
            {
                // F03-040: palanca o corredera, más rápidas que el cerrojo (medio segundo).
                open = Mathf.Sin((sinceShot - 0.12f) / 0.5f * Mathf.PI);
            }
            if (g.Bolt != null && g.Lever)
            {
                // La palanca baja hasta 50 grados y la mano derecha la acompaña.
                g.Bolt.localRotation = Quaternion.Euler(open * (g.Skinned ? -50f : 50f), 0f, 0f);
                if (open > 0f && g.Skinned) right = g.BoltHome + g.Bolt.localRotation * (g.BoltHand - g.BoltHome);
                else if (open > 0f) right = g.BoltHand + new Vector3(0f, -open * 0.045f, open * 0.03f);
            }
            else if (g.Bolt != null && g.Pump)
            {
                // La corredera retrocede 9 cm y la mano izquierda va con ella.
                g.Bolt.localPosition = g.BoltHome + new Vector3(0f, 0f, -open * 0.09f);
                if (open > 0f) left = g.LeftHand + new Vector3(0f, 0f, -open * 0.09f);
            }
            else if (g.Bolt != null)
            {
                if (g.BoltAction)
                {
                    float lift = Mathf.Clamp01(open * 2f);
                    float slide = Mathf.Clamp01(open * 2f - 1f);
                    g.Bolt.localRotation = Quaternion.Euler(0f, 0f, lift * 80f);
                    g.Bolt.localPosition = g.BoltHome + new Vector3(0f, 0f, -slide * 0.085f);
                    // P2-03: la mano va en la bola girada y desplazada con el cerrojo. Antes se aproximaba con un
                    // desplazamiento fijo y llegaba a separarse 29 mm de la bola con la manilla levantada.
                    Vector3 knob = g.Bolt.localPosition + g.Bolt.localRotation * (g.BoltHand - g.BoltHome);
                    right = Vector3.Lerp(right, knob, reach);
                }
                else
                {
                    float travel = g.Model == Pistol ? 0.035f : 0.07f;
                    // El cierre automático va y vuelve dentro de la cadencia del arma (a 700 por minuto, en 85 ms).
                    float window = g.CycleSeconds > 0f ? Mathf.Min(0.1f, g.CycleSeconds * 0.9f) : 0.1f;
                    float cycle = (g.Cycles || g.Model == Degtyarev) && reload < 0f && sinceShot >= 0f && sinceShot < window
                        ? Mathf.Sin(sinceShot / window * Mathf.PI) : open;
                    g.Bolt.localPosition = g.BoltHome + new Vector3(0f, 0f, -cycle * travel);
                    if (open > 0f) right = g.BoltHand + new Vector3(0f, 0f, -open * travel);
                }
            }
            if (g.Mag != null)
            {
                Vector3 away = MagAway(g) * Ease(magOut);
                g.Mag.localPosition = g.MagHome + away;
                bool gone = magOut > 0.95f;
                if (g.Mag.gameObject.activeSelf == gone) g.Mag.gameObject.SetActive(!gone);
            }
            if (g.Clip != null && g.Clip.gameObject.activeSelf != clip) g.Clip.gameObject.SetActive(clip);
            if (g.Bipod != null) g.Bipod.localRotation = Quaternion.Euler(prone ? -100f : 0f, 0f, 0f);
        }

        /// <summary>Hacia dónde sale el cargador al quitarlo.</summary>
        private static Vector3 MagAway(GunModel g)
        {
            if (g.MagExit != Vector3.zero) return g.MagExit;
            if (g.Model == Naranjero || g.Model == Mp28) return new Vector3(-0.12f, 0f, 0f);
            if (g.Model == Pistol) return new Vector3(0f, -0.1f, 0f);
            return new Vector3(0.05f, 0.14f, 0f);
        }

        private static float Ease(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        /// <summary>Codo de un brazo de dos segmentos que va del hombro a la mano, doblado hacia pole.</summary>
        public static Vector3 Elbow(Vector3 shoulder, Vector3 hand, float upper, float lower, Vector3 pole)
        {
            Vector3 d = hand - shoulder;
            float length = Mathf.Clamp(d.magnitude, 0.01f, upper + lower - 0.001f);
            Vector3 dir = d.normalized;
            float along = (upper * upper - lower * lower + length * length) / (2f * length);
            float side = Mathf.Sqrt(Mathf.Max(0f, upper * upper - along * along));
            Vector3 bend = (pole - dir * Vector3.Dot(pole, dir)).normalized;
            return shoulder + dir * along + bend * side;
        }
    }
}
