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

        // ---- recarga a la vista ----
        /// <summary>Segundos entre dos tiros en las armas que se accionan a mano: el cerrojo acaba justo a tiempo para el siguiente.</summary>
        public float HandCycle = 1f;
        /// <summary>Cartuchos que faltan (de ellos sale si entra un peine o van de uno en uno) y tamaño respecto al de fusil.</summary>
        public int Missing = 5;
        public float RoundScale = 1f;
        /// <summary>Boca del cajón por donde entran los cartuchos, en coordenadas del arma.</summary>
        public Vector3 Feed;
        /// <summary>Lámina del peine y sus cinco cartuchos, el de abajo primero.</summary>
        public Transform Strip;
        public Transform[] ClipRounds;
        /// <summary>Cartucho suelto que lleva la mano izquierda.</summary>
        public Transform Loose;
        /// <summary>Ya tiene su munición a la vista: se le pone una sola vez.</summary>
        public bool Stocked;
        /// <summary>Mira telescópica sobre la recámara: los cartuchos entran de uno en uno por el costado.</summary>
        public bool SideLoad;
        /// <summary>Cañones basculantes, colgados de su charnela; null si el arma no se abre.</summary>
        public Transform Barrels;
        /// <summary>La mano izquierda está ocupada con munición: se cierra sobre ella.</summary>
        public bool LeftBusy;
        /// <summary>Fotograma de la acción manual, de 0 (cerrada) a 1 (atrás): el arma se ladea un poco con el gesto.</summary>
        public float Working;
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
        /// <summary>Lanzacohetes del Ingeniero: ocupa la ranura de la pistola. Licencia de juego, no es de la época.</summary>
        public const int Launcher = 11;

        public static readonly string[] Names =
        {
            "Fusil Mauser modelo 1893", "Fusil Mosin-Nagant 1891", "Fusil ametrallador Degtiariov DP",
            "Fusil ametrallador ZB vz. 26", "Subfusil «Naranjero» (copia del MP 28)", "Subfusil Bergmann MP 28", "Mosquetón del sanitario (fusil corto)", "Pistola",
            "Fusil de cerrojo con visor (provisional)",
            "Carabina de palanca (aproximación)", "Escopeta de corredera (aproximación)",
            "Lanzacohetes"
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
            return s.Slot == 1 && s.HasSidearm ? (s.Secondary.Rocket ? Launcher : Pistol) : ModelFor(s);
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
            if (mesh == "lanzacohetes") return Launcher;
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
                case Launcher: Bazooka(plan); break;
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

        /// <summary>
        /// Lanzacohetes de tubo, abierto por los dos lados, de metro y medio: va sobre el hombro, con el gatillo delante.
        /// Diseño propio, sin marca ni modelo real.
        /// </summary>
        private static void Bazooka(Blueprint p)
        {
            Forge f = p.Body;
            const float y = 0.13f;
            Tube(f, Dark, new Vector3(0f, y, -0.72f), new Vector3(0f, y, 0.62f), 0.041f, 0.041f, 16);
            Tube(f, Steel, new Vector3(0f, y, 0.60f), new Vector3(0f, y, 0.66f), 0.043f, 0.054f, 16);
            Tube(f, Steel, new Vector3(0f, y, -0.80f), new Vector3(0f, y, -0.70f), 0.062f, 0.043f, 16);
            foreach (float z in new[] { -0.46f, -0.12f, 0.24f, 0.5f }) Tube(f, Steel, new Vector3(0f, y, z), new Vector3(0f, y, z + 0.022f), 0.046f, 0.046f, 16);
            // Hombrera y empuñaduras de madera; el gatillo, con su guardamonte.
            Extrude(f, Wood, -0.02f, 0.02f, -0.42f, 0.10f, -0.20f, 0.10f, -0.23f, 0.035f, -0.27f, 0.01f, -0.36f, 0.01f, -0.40f, 0.035f);
            Extrude(f, Wood, -0.015f, 0.015f, -0.035f, 0.09f, 0.005f, 0.09f, -0.02f, -0.07f, -0.065f, -0.07f);
            Extrude(f, Wood, -0.015f, 0.015f, 0.21f, 0.09f, 0.25f, 0.09f, 0.245f, -0.06f, 0.205f, -0.06f);
            Box(f, Steel, new Vector3(0f, 0.075f, 0.05f), new Vector3(0.012f, 0.012f, 0.10f));
            Box(f, Steel, new Vector3(0f, 0.045f, 0.095f), new Vector3(0.008f, 0.06f, 0.006f));
            Box(f, Steel, new Vector3(0f, 0.035f, 0.045f), new Vector3(0.006f, 0.005f, 0.10f));
            Box(f, Steel, new Vector3(0f, 0.058f, 0.025f), new Vector3(0.006f, 0.026f, 0.008f), Quaternion.Euler(-12f, 0f, 0f));
            // Mira a la izquierda del tubo: marco delante y ranura detrás.
            foreach (float z in new[] { -0.02f, 0.34f })
            {
                Box(f, Steel, new Vector3(-0.05f, y + 0.02f, z), new Vector3(0.03f, 0.006f, 0.008f));
                foreach (float x in new[] { -0.078f, -0.050f }) Box(f, Dark, new Vector3(x, y + 0.045f, z), new Vector3(0.004f, 0.05f, 0.004f));
                Box(f, Dark, new Vector3(-0.064f, y + 0.021f, z), new Vector3(0.030f, 0.003f, 0.004f));
            }
            Box(f, Dark, new Vector3(-0.064f, y + 0.032f, 0.34f), new Vector3(0.003f, 0.024f, 0.003f));
            // Cohete: asoma por detrás y entra al recargar.
            Vector3 cohete = new Vector3(0f, y, -0.62f);
            p.Mag = new Forge(cohete);
            Tube(p.Mag, Steel, cohete + new Vector3(0f, 0f, -0.16f), cohete + new Vector3(0f, 0f, 0.1f), 0.02f, 0.02f, 10);
            foreach (int s in new[] { -1, 1 })
            {
                Box(p.Mag, Dark, cohete + new Vector3(s * 0.022f, 0f, -0.12f), new Vector3(0.03f, 0.003f, 0.07f));
                Box(p.Mag, Dark, cohete + new Vector3(0f, s * 0.022f, -0.12f), new Vector3(0.003f, 0.03f, 0.07f));
            }
            GunModel g = p.Points;
            g.Muzzle = new Vector3(0f, y, 0.67f);
            g.Sight = new Vector3(-0.064f, y + 0.045f, -0.02f);
            g.RightHand = new Vector3(0.004f, 0.01f, -0.035f);
            g.LeftHand = new Vector3(-0.004f, 0.01f, 0.226f);
            g.BoltHand = g.RightHand;
            g.MagHand = cohete;
            g.MagExit = new Vector3(0f, -0.02f, -0.3f);
            g.KeepsCase = true;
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
            if (p.KeepsCase) { g.MagExit = p.MagExit; g.KeepsCase = true; }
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

        // ---- munición a la vista ------------------------------------------------

        private static Mesh vaina, bala, cartuchoCaza, culote;
        private static Material cobre, carton;
        private const float ClipPitch = 0.0118f;

        /// <summary>Vaina de fusil con culote, garganta y gollete; 57 mm, con el culote en z = 0.</summary>
        public static Mesh Vaina { get { return vaina != null ? vaina : vaina = Shapes.Torno("Vaina", 16, 0f, 0f, 0f, 0.0059f, 0.0012f, 0.0059f, 0.0016f, 0.0050f, 0.0030f, 0.0050f, 0.0036f, 0.0059f, 0.0450f, 0.0056f, 0.0490f, 0.0040f, 0.0570f, 0.0040f, 0.0570f, 0f); } }
        private static Mesh Bala { get { return bala != null ? bala : bala = Shapes.Torno("Bala", 14, 0.0560f, 0.0037f, 0.0620f, 0.0037f, 0.0690f, 0.0031f, 0.0740f, 0.0021f, 0.0775f, 0.0010f, 0.0785f, 0f); } }

        private static Material Metal(BattlefieldView view, ref Material m, Color color, float shine, float metal)
        {
            if (m != null) return m;
            m = new Material(view.GunMaterial(Brass, 0)) { color = color };
            m.SetFloat("_Glossiness", shine);
            m.SetFloat("_Metallic", metal);
            return m;
        }

        private static void Pieza(Transform parent, Mesh mesh, Material material)
        {
            GameObject g = new GameObject(mesh.name);
            g.transform.SetParent(parent, false);
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer r = g.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        /// <summary>Un cartucho con la bala hacia la boca y el centro en su origen: de fusil o, en las escopetas, de cartón.</summary>
        public static Transform Cartucho(Transform parent, BattlefieldView view, bool caza, float scale)
        {
            Transform t = new GameObject("Cartucho").transform;
            t.SetParent(parent, false);
            Transform body = new GameObject("Cuerpo").transform;
            body.SetParent(t, false);
            body.localPosition = new Vector3(0f, 0f, (caza ? -0.032f : -0.039f) * scale);
            body.localScale = Vector3.one * scale;
            if (caza)
            {
                if (cartuchoCaza == null) cartuchoCaza = Shapes.Torno("Cartón", 16, 0.012f, 0.0100f, 0.0610f, 0.0100f, 0.0640f, 0.0085f, 0.0632f, 0f);
                if (culote == null) culote = Shapes.Torno("Culote", 16, 0f, 0f, 0f, 0.0112f, 0.0018f, 0.0112f, 0.0018f, 0.0103f, 0.0150f, 0.0103f, 0.0150f, 0.0098f);
                Pieza(body, cartuchoCaza, Metal(view, ref carton, new Color(0.45f, 0.13f, 0.09f), 0.25f, 0f));
                Pieza(body, culote, view.GunMaterial(Brass, 0));
            }
            else
            {
                Pieza(body, Vaina, view.GunMaterial(Brass, 0));
                Pieza(body, Bala, Metal(view, ref cobre, new Color(0.66f, 0.46f, 0.34f), 0.62f, 0.85f));
            }
            return t;
        }

        /// <summary>
        /// Prepara lo que se ve al recargar: peine de cinco, cartucho suelto y los dos primeros cartuchos asomando por
        /// los labios del cargador. 'shotgun' usa cartuchos de caza.
        /// </summary>
        public static void Municiona(GunModel g, BattlefieldView view, bool shotgun, bool shells)
        {
            // Una sola vez por arma: repetido en cada fotograma apilaba cartuchos sobre el cargador en una torre sin fin.
            if (g.Stocked) return;
            g.Stocked = true;
            bool pistol = g.Model == Pistol, smg = g.Model == Naranjero || g.Model == Mp28;
            float scale = pistol || smg ? 0.42f : g.RoundScale;
            if (g.Feed == Vector3.zero) g.Feed = new Vector3(0f, g.Ejection.y, g.Ejection.z);
            if (g.BoltAction && !g.BoxMagazine)
            {
                if (g.Clip != null) g.Clip.gameObject.SetActive(false);
                g.Clip = new GameObject("Peine").transform;
                g.Clip.SetParent(g.Root.transform, false);
                g.Strip = new GameObject("Lámina").transform;
                g.Strip.SetParent(g.Clip, false);
                Transform plate = new GameObject("Chapa").transform;
                plate.SetParent(g.Strip, false);
                plate.localPosition = new Vector3(0f, ClipPitch * 2f, -0.0395f);
                plate.localScale = new Vector3(0.0125f, ClipPitch * 5.2f, 0.0012f);
                Pieza(plate, Shapes.Cube, view.GunMaterial(Steel, 0));
                foreach (float e in new[] { -1f, 1f })
                {
                    Transform lip = new GameObject("Labio").transform;
                    lip.SetParent(g.Strip, false);
                    lip.localPosition = new Vector3(e * 0.0068f, ClipPitch * 2f, -0.0375f);
                    lip.localScale = new Vector3(0.0012f, ClipPitch * 5.4f, 0.0045f);
                    Pieza(lip, Shapes.Cube, view.GunMaterial(Steel, 0));
                }
                g.ClipRounds = new Transform[5];
                for (int i = 0; i < 5; i++) g.ClipRounds[i] = Cartucho(g.Clip, view, false, 1f);
                g.Clip.gameObject.SetActive(false);
            }
            if (shells || g.BoltAction && !g.BoxMagazine)
            {
                g.Loose = Cartucho(g.Root.transform, view, shotgun, shotgun ? 1f : scale);
                g.Loose.gameObject.SetActive(false);
            }
            if (g.Mag == null) return;
            Bounds box = new Bounds();
            bool any = false;
            Matrix4x4 to = g.Mag.worldToLocalMatrix;
            foreach (MeshFilter f in g.Mag.GetComponentsInChildren<MeshFilter>(true))
            {
                Bounds b = f.sharedMesh.bounds;
                for (int k = 0; k < 8; k++)
                {
                    Vector3 p = to.MultiplyPoint3x4(f.transform.TransformPoint(b.center + Vector3.Scale(b.extents, new Vector3(k % 2 * 2 - 1, k / 2 % 2 * 2 - 1, k / 4 * 2 - 1))));
                    if (!any) box = new Bounds(p, Vector3.zero);
                    any = true;
                    box.Encapsulate(p);
                }
            }
            if (!any) return;
            // Los labios quedan en el lado contrario al de salida.
            Vector3 mouth = -MagAway(g).normalized;
            if (Mathf.Abs(mouth.x) > Mathf.Abs(mouth.y)) mouth = new Vector3(Mathf.Sign(mouth.x), 0f, 0f);
            else mouth = new Vector3(0f, Mathf.Sign(mouth.y), 0f);
            Vector3 lips = box.center + Vector3.Scale(box.extents, mouth);
            Vector3 across = mouth.x != 0f ? Vector3.up : Vector3.right;
            for (int i = 0; i < 2; i++)
            {
                Transform r = Cartucho(g.Mag, view, false, Mathf.Min(scale, box.size.z / 0.082f));
                r.localPosition = lips + mouth * (0.001f - i * 0.006f * scale) + across * ((i * 2 - 1) * 0.0022f * scale);
            }
        }

        // ---- mecánica ---------------------------------------------------------

        /// <summary>Momentos del cerrojo, en partes del tiempo entre dos tiros: los usan la imagen, la vaina y el sonido.</summary>
        public const float BoltPull = 0.36f, BoltShut = 0.68f;

        /// <summary>Tramo de 0 a 1 entre dos instantes, con entrada y salida suaves.</summary>
        private static float Span(float t, float from, float to) { return Ease((t - from) / Mathf.Max(0.0001f, to - from)); }

        /// <summary>Cerrojo por tiempos: manilla arriba, tirón seco, empujón y manilla abajo.</summary>
        private static void Bolt(float t, out float lift, out float slide)
        {
            lift = Span(t, 0.18f, 0.29f) * (1f - Span(t, 0.64f, 0.74f));
            slide = Span(t, 0.28f, 0.42f) * (1f - Span(t, 0.47f, 0.65f));
        }

        /// <summary>De dónde salen los cartuchos y cargadores: abajo a la izquierda, fuera de la vista.</summary>
        private static readonly Vector3 Pouch = new Vector3(-0.15f, -0.33f, -0.08f);

        /// <summary>
        /// Fusil abierto: entran peines de cinco y, si faltan menos, cartuchos sueltos. 'q' va de 0 a 1 mientras el
        /// cerrojo está atrás. Cada cartucho baja por su orden y desaparece al pasar la boca del cajón.
        /// </summary>
        private static Vector3 Cartuchos(GunModel g, float q)
        {
            int clips = g.ClipRounds == null || g.SideLoad ? 0 : g.Missing / 5, singles = Mathf.Max(0, g.Missing - clips * 5);
            if (clips + singles == 0) singles = 1;
            float weight = clips * 2.4f + singles, at = q * weight;
            float part;
            bool isClip = at < clips * 2.4f;
            if (isClip) part = at % 2.4f / 2.4f;
            else part = Mathf.Min(0.9999f, at - clips * 2.4f - Mathf.Floor(Mathf.Min(at - clips * 2.4f, singles - 0.0001f)));
            Vector3 hold = new Vector3(-0.012f, 0.034f, 0.052f), hand;
            if (isClip)
            {
                float push = 0f;
                for (int i = 0; i < 5; i++) push += Span(part, 0.36f + i * 0.085f, 0.36f + (i + 0.8f) * 0.085f);
                float come = Span(part, 0f, 0.27f), leave = Span(part, 0.84f, 1f);
                Vector3 clipAt = Vector3.Lerp(Pouch, g.Feed + new Vector3(0f, 0.008f + 0.03f * (1f - Span(part, 0.22f, 0.32f)), 0f), come);
                g.Clip.gameObject.SetActive(true);
                g.Clip.localPosition = clipAt;
                g.Clip.localRotation = Quaternion.Euler(Vector3.Lerp(new Vector3(-35f, 25f, 40f), Vector3.zero, come));
                for (int i = 0; i < 5; i++)
                {
                    Vector3 p = new Vector3((i % 2 * 2 - 1) * 0.0012f, (i - push) * ClipPitch, 0f);
                    g.ClipRounds[i].localPosition = p;
                    bool seen = p.y > -ClipPitch * 1.6f;
                    if (g.ClipRounds[i].gameObject.activeSelf != seen) g.ClipRounds[i].gameObject.SetActive(seen);
                }
                // La lámina vacía salta a la derecha.
                float fly = Mathf.Clamp01((part - 0.82f) / 0.18f);
                g.Strip.localPosition = new Vector3(0.22f * fly, 0.12f * fly - 0.3f * fly * fly, -0.04f * fly);
                g.Strip.localRotation = Quaternion.Euler(0f, 0f, -260f * fly);
                hand = Vector3.Lerp(clipAt + hold + Vector3.down * (push / 5f * ClipPitch * 3.4f), Pouch, leave);
            }
            else
            {
                float come = Span(part, 0f, 0.45f), push = Span(part, 0.48f, 0.72f), leave = Span(part, 0.76f, 1f);
                Vector3 p = Vector3.Lerp(Pouch, g.Feed + new Vector3(0f, 0.032f, -0.004f), come) + new Vector3(0f, -0.05f * push, 0.004f * push);
                if (g.SideLoad)
                {
                    // Llega por la izquierda, pasa por debajo de la mira y se hunde en la recámara.
                    float inward = Span(part, 0.4f, 0.6f);
                    push = Span(part, 0.58f, 0.74f);
                    p = Vector3.Lerp(Pouch, g.Feed + new Vector3(-0.05f, 0.014f, -0.004f), come) + new Vector3(0.05f * inward, -0.004f * inward - 0.026f * push, 0.004f * push);
                    g.Loose.gameObject.SetActive(push < 0.86f);
                    g.Loose.localPosition = p;
                    g.Loose.localRotation = Quaternion.Euler(Mathf.Lerp(-40f, 0f, come), Mathf.Lerp(30f, 0f, come), 0f);
                    // Los dedos se quedan fuera: empujan desde el costado.
                    return Vector3.Lerp(p + new Vector3(-0.024f - 0.012f * inward, 0.002f + 0.014f * push, 0.02f), Pouch, leave);
                }
                g.Loose.gameObject.SetActive(push < 0.86f);
                g.Loose.localPosition = p;
                g.Loose.localRotation = Quaternion.Euler(Mathf.Lerp(-40f, 8f, come) * (1f - push), Mathf.Lerp(30f, 0f, come), 0f);
                hand = Vector3.Lerp(p + new Vector3(-0.004f, 0.004f, 0.034f) + Vector3.up * (0.03f * push), Pouch, leave);
            }
            return hand;
        }

        /// <summary>Depósito fijo, tubular o basculante: un cartucho por hueco, desde el lado por el que carga cada arma.</summary>
        private static Vector3 Sueltos(GunModel g, float q)
        {
            int n = Mathf.Clamp(g.Missing, 1, 12);
            float at = Mathf.Min(q * n, n - 0.0001f), part = at - Mathf.Floor(at);
            if (g.Barrels != null)
            {
                // Abierta, cada cartucho entra por detrás de su cañón, en la dirección en que ha quedado inclinado.
                Vector3 along = g.Barrels.localRotation * Vector3.forward;
                Vector3 mouth = g.Barrels.localPosition + g.Barrels.localRotation * (new Vector3(at < 1f ? -0.0115f : 0.0115f, 0.02f, 0.012f) - g.Barrels.localPosition);
                float near = Span(part, 0f, 0.5f), inside = Span(part, 0.5f, 0.76f), away = Span(part, 0.8f, 1f);
                Vector3 shell = Vector3.Lerp(Pouch, mouth - along * 0.075f, near) + along * (0.1f * inside);
                if (g.Loose != null)
                {
                    g.Loose.gameObject.SetActive(inside < 0.92f);
                    g.Loose.localPosition = shell;
                    g.Loose.localRotation = Quaternion.Slerp(Quaternion.Euler(-30f, 25f, 0f), g.Barrels.localRotation, near);
                }
                return Vector3.Lerp(shell - along * 0.03f + new Vector3(-0.012f, 0.012f, 0f), Pouch, away);
            }
            Vector3 side = Mathf.Abs(g.MagHand.x) > 0.015f ? new Vector3(Mathf.Sign(g.MagHand.x), -0.35f, 0f).normalized : new Vector3(0f, g.MagHand.y < 0f ? -1f : 1f, 0f);
            // Con muchos cartuchos la mano no vuelve al zurrón cada vez: los lleva en la palma.
            Vector3 home = n > 3 ? g.MagHand + side * 0.1f + new Vector3(-0.03f, 0f, -0.05f) : Pouch;
            float come = Span(part, 0f, 0.5f), push = Span(part, 0.52f, 0.78f), leave = Span(part, 0.8f, 1f);
            Vector3 p = Vector3.Lerp(home, g.MagHand + side * 0.028f + Vector3.back * 0.012f, come) - side * (0.034f * push) + Vector3.forward * (0.022f * push);
            if (g.Loose != null)
            {
                g.Loose.gameObject.SetActive(push < 0.9f);
                g.Loose.localPosition = p;
                g.Loose.localRotation = Quaternion.Euler(Mathf.Lerp(-30f, 0f, come), Mathf.Lerp(25f, 0f, come), 0f);
            }
            return Vector3.Lerp(p + side * (0.004f + 0.02f * push) + Vector3.back * 0.026f, home, leave);
        }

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
            float lift = 0f, slide = 0f, gape = 0f;
            Vector3 magAt = Vector3.zero;
            bool magSeen = true;
            g.LeftBusy = false;
            if (g.Clip != null && g.Clip.gameObject.activeSelf) g.Clip.gameObject.SetActive(false);
            if (g.Loose != null && g.Loose.gameObject.activeSelf) g.Loose.gameObject.SetActive(false);
            // P2-03: cuánto ha llegado la mano derecha de la empuñadura a la bola de la manilla (fusiles de cerrojo).
            float reach = 0f;
            if (reload >= 0f)
            {
                // Cada arma enseña el lado por el que carga: arriba, el costado izquierdo o el pozo del cargador.
                Vector3 exit = g.Mag != null ? MagAway(g) : Vector3.zero;
                Vector3 show = g.Mag == null || exit.y > 0.05f ? g.BoltAction ? new Vector3(8f, -40f, 6f) : new Vector3(9f, -16f, 24f) : exit.y < -0.05f ? new Vector3(-4f, -46f, 4f) : new Vector3(-8f, 14f, 12f);
                if (g.FixedMagazine && g.MagHand.y < -0.02f) show = new Vector3(-22f, 6f, -26f);
                tilt = show * Ease(Mathf.Min(1f, Mathf.Min(reload, 1f - reload) * 7f));
                if (g.BoltAction && !g.BoxMagazine)
                {
                    // Abrir el cerrojo, cartuchos por arriba y cerrar.
                    lift = Span(reload, 0.06f, 0.1f) * (1f - Span(reload, 0.91f, 0.95f));
                    slide = Span(reload, 0.095f, 0.15f) * (1f - Span(reload, 0.84f, 0.915f));
                    // La derecha abre, vuelve a la garganta para no tapar los cartuchos y regresa a cerrar.
                    reach = Mathf.Max(Span(reload, 0f, 0.06f) * (1f - Span(reload, 0.15f, 0.21f)), Span(reload, 0.77f, 0.84f) * (1f - Span(reload, 0.95f, 1f)));
                    float q = (reload - 0.13f) / 0.7f;
                    if (q <= 0f) left = Vector3.Lerp(g.LeftHand, Pouch, Span(reload, 0.03f, 0.13f));
                    else if (q >= 1f) left = Vector3.Lerp(Pouch, g.LeftHand, Span(reload, 0.83f, 0.93f));
                    else if (g.Loose != null)
                    {
                        left = Cartuchos(g, q);
                        g.LeftBusy = true;
                    }
                }
                else if (g.FixedMagazine)
                {
                    if (g.Barrels != null)
                    {
                        // Se abre, cae hacia delante y se cierra de un golpe.
                        gape = Span(reload, 0.05f, 0.15f) * (1f - Span(reload, 0.84f, 0.91f));
                        g.Barrels.localRotation = Quaternion.Euler(gape * 34f, 0f, 0f);
                        tilt += new Vector3(-9f, 0f, -14f) * gape;
                    }
                    float q = (reload - 0.14f) / 0.66f;
                    if (q <= 0f) left = Vector3.Lerp(g.LeftHand, Pouch, Span(reload, 0.03f, 0.14f));
                    else if (q >= 1f) left = Vector3.Lerp(Pouch, g.LeftHand, Span(reload, 0.8f, 0.92f));
                    else
                    {
                        left = Sueltos(g, q);
                        g.LeftBusy = g.Loose != null;
                    }
                    // Al acabar se monta el arma.
                    if ((g.Lever || g.Pump) && reload > 0.86f) open = Mathf.Sin(Mathf.Clamp01((reload - 0.86f) / 0.13f) * Mathf.PI);
                }
                else
                {
                    // La mano coge el cargador vacío, lo saca y lo baja; trae otro lleno, lo encaja de un golpe y monta el arma.
                    Vector3 away = MagAway(g), down = Pouch - g.MagHand - away;
                    float outward = Span(reload, 0.1f, 0.2f), drop = Span(reload, 0.18f, 0.32f), bring = Span(reload, 0.36f, 0.53f), push = Span(reload, 0.54f, 0.63f);
                    if (reload < 0.34f) magAt = away * outward + down * drop;
                    else if (reload < 0.66f) magAt = away * (1f - push) + down * (1f - bring);
                    magSeen = reload < 0.32f || reload > 0.36f;
                    float knock = Mathf.Sin(Mathf.Clamp01((reload - 0.62f) / 0.06f) * Mathf.PI);
                    tilt += new Vector3(-2.5f, 0f, 0f) * knock;
                    if (reload < 0.1f) left = Vector3.Lerp(g.LeftHand, g.MagHand, Span(reload, 0.01f, 0.09f));
                    else if (reload < 0.68f) left = g.MagHand + magAt;
                    else left = Vector3.Lerp(g.MagHand, g.LeftHand, Span(reload, 0.68f, 0.78f));
                    g.LeftBusy = reload > 0.08f && reload < 0.7f;
                    if (reload > 0.72f && reload < 0.96f)
                    {
                        if (!g.BoltAction)
                        {
                            float pull = Span(reload, 0.79f, 0.86f) * (1f - Span(reload, 0.87f, 0.9f));
                            open = pull;
                            right = Vector3.Lerp(g.RightHand, g.BoltHand, Ease(Mathf.Min((reload - 0.72f) / 0.07f, (0.96f - reload) / 0.06f)));
                        }
                        else
                        {
                            reach = Ease(Mathf.Min((reload - 0.72f) / 0.05f, (0.96f - reload) / 0.05f));
                            lift = Span(reload, 0.77f, 0.8f) * (1f - Span(reload, 0.88f, 0.91f));
                            slide = Span(reload, 0.795f, 0.835f) * (1f - Span(reload, 0.845f, 0.885f));
                        }
                    }
                }
            }
            else if (g.BoltAction)
            {
                // Tras cada disparo, la mano derecha acciona el cerrojo a la cadencia del arma: acaba justo antes del tiro siguiente.
                float t = sinceShot / Mathf.Max(0.3f, g.HandCycle);
                if (t > 0.07f && t < 0.92f)
                {
                    reach = Ease(Mathf.Min((t - 0.07f) / 0.11f, (0.92f - t) / 0.16f));
                    Bolt(t, out lift, out slide);
                }
            }
            else if (g.Lever || g.Pump)
            {
                float t = sinceShot / Mathf.Max(0.3f, g.HandCycle);
                if (t > 0.16f && t < 0.9f) open = Span(t, 0.16f, 0.45f) * (1f - Span(t, 0.52f, 0.9f));
            }
            if (g.Barrels != null && gape <= 0f) g.Barrels.localRotation = Quaternion.identity;
            g.Working = reload < 0f ? Mathf.Max(open * (g.Lever || g.Pump ? 1f : 0f), Mathf.Max(lift * 0.45f, slide)) : 0f;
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
                g.Mag.localPosition = g.MagHome + magAt;
                if (g.Mag.gameObject.activeSelf != magSeen) g.Mag.gameObject.SetActive(magSeen);
            }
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
