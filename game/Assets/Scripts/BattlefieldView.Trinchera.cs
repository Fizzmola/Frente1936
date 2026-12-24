using System.Collections.Generic;
using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>Alambradas reales del escenario y marcas de bala en los muros. Solo presentación: las reglas están en el núcleo.</summary>
    public sealed partial class BattlefieldView
    {
        /// <summary>Marcas a la vez: las viejas se reutilizan, así que disparar mucho no llena la escena.</summary>
        private const int MaxMarks = 90;
        private readonly List<GameObject> marks = new List<GameObject>();
        private int nextMark;
        private GameObject[] wireStanding, wireCut;

        private void BuildWires(World world)
        {
            marks.Clear();
            nextMark = 0;
            wireStanding = new GameObject[world.Wires.Length];
            wireCut = new GameObject[world.Wires.Length];
            for (int i = 0; i < world.Wires.Length; i++)
            {
                wireStanding[i] = WireModel(world.Wires[i], i, false);
                wireCut[i] = WireModel(world.Wires[i], i, true);
                wireCut[i].SetActive(false);
            }
        }

        /// <summary>Compara con el núcleo en vez de esperar al evento: así también acierta al cargar una partida.</summary>
        private void UpdateWires(World world)
        {
            if (wireStanding == null || wireStanding.Length != world.Wires.Length) return;
            for (int i = 0; i < wireStanding.Length; i++)
            {
                bool cut = world.Wires[i].Cut;
                if (wireCut[i].activeSelf == cut) continue;
                wireStanding[i].SetActive(!cut);
                wireCut[i].SetActive(cut);
            }
        }

        /// <summary>Dos filas de estacas con espino cruzado. Cortada: estacas vencidas y el alambre por el suelo.</summary>
        private GameObject WireModel(Wire w, int seed, bool cut)
        {
            bool alongX = w.X1 - w.X0 >= w.Y1 - w.Y0;
            double length = alongX ? w.X1 - w.X0 : w.Y1 - w.Y0;
            int posts = Mathf.Max(2, Mathf.RoundToInt((float)length / 2.2f) + 1);
            List<CombineInstance> wood = new List<CombineInstance>(), metal = new List<CombineInstance>();
            Vector3[,] foot = new Vector3[2, posts];
            for (int row = 0; row < 2; row++)
                for (int p = 0; p < posts; p++)
                {
                    double t = p / (double)(posts - 1), side = row == 0 ? 0.12 : 0.88;
                    double x = alongX ? w.X0 + (w.X1 - w.X0) * t : w.X0 + (w.X1 - w.X0) * side;
                    double y = alongX ? w.Y0 + (w.Y1 - w.Y0) * side : w.Y0 + (w.Y1 - w.Y0) * t;
                    foot[row, p] = session.ToWorld(x, y);
                    float turn = (seed * 37 + p * 53 + row * 91) % 17 - 8;
                    bool down = cut && p > 0 && p < posts - 1;
                    Quaternion lean = down ? Quaternion.Euler(74f, turn * 20f, 0f) : Quaternion.Euler(turn, 0f, turn * 0.7f);
                    wood.Add(Piece(foot[row, p] + Vector3.up * (down ? 0.12f : 0.5f), lean, new Vector3(0.07f, 1.05f, 0.07f)));
                }
            for (int row = 0; row < 2; row++)
                for (int p = 1; p < posts; p++)
                    for (int k = 0; k < 3; k++)
                    {
                        float low = cut ? 0.05f : 0.22f + k * 0.32f, high = cut ? 0.07f : 0.22f + (k + 1) % 3 * 0.32f;
                        Strand(metal, foot[row, p - 1] + Vector3.up * low, foot[row, p] + Vector3.up * high);
                        // Entre las dos filas, en zigzag: es lo que enreda.
                        if (k == 0) Strand(metal, foot[row, p - 1] + Vector3.up * (cut ? 0.06f : 0.8f), foot[1 - row, p] + Vector3.up * (cut ? 0.05f : 0.35f));
                    }
            GameObject g = new GameObject(cut ? "Alambrada cortada" : "Alambrada");
            g.transform.SetParent(root.transform, false);
            Joined(g.transform, wood, Paint(new Color(0.36f, 0.28f, 0.2f)));
            Joined(g.transform, metal, Paint(new Color(0.3f, 0.29f, 0.28f)));
            return g;
        }

        private static CombineInstance Piece(Vector3 at, Quaternion turn, Vector3 scale)
        {
            return new CombineInstance { mesh = Shapes.Cube, transform = Matrix4x4.TRS(at, turn, scale) };
        }

        private static void Strand(List<CombineInstance> to, Vector3 a, Vector3 b)
        {
            to.Add(Piece((a + b) / 2f, Quaternion.LookRotation(b - a), new Vector3(0.016f, 0.016f, Vector3.Distance(a, b))));
        }

        private static void Joined(Transform parent, List<CombineInstance> pieces, Material material)
        {
            Mesh mesh = new Mesh();
            mesh.CombineMeshes(pieces.ToArray(), true, true);
            mesh.RecalculateBounds();
            GameObject g = new GameObject(material.name);
            g.transform.SetParent(parent, false);
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            g.AddComponent<MeshRenderer>().sharedMaterial = material;
        }

        /// <summary>
        /// Muro alto en el que ha dado una bala y hacia dónde mira su cara en ese punto; falso si pegó en tierra.
        /// </summary>
        private static bool WallAt(World world, double x, double y, Vector3 flat, out Vector3 normal)
        {
            normal = -flat;
            double ix = x + flat.x * 0.15, iy = y - flat.z * 0.15;
            if (ix < 0.5 || iy < 0.5 || ix > world.Width - 0.5 || iy > world.Height - 0.5) return false;
            Obstacle o = world.Blocking(ix, iy);
            if (o == null || !o.Tall || o.Distance(ix, iy) > 0.2) return false;
            // La distancia al muro crece hacia fuera: su pendiente, medida un poco antes del impacto, es la normal.
            double px = x - flat.x * 0.3, py = y + flat.z * 0.3;
            const double h = 0.05;
            float gx = (float)(o.Distance(px + h, py) - o.Distance(px - h, py)), gy = (float)(o.Distance(px, py + h) - o.Distance(px, py - h));
            Vector3 n = new Vector3(gx, 0f, -gy);
            if (n.sqrMagnitude > 1e-6f) normal = n.normalized;
            return true;
        }

        private void BulletMark(Vector3 at, Vector3 normal)
        {
            if (Prefs.Particles == 0) return;
            if (marks.Count < MaxMarks)
            {
                GameObject g = new GameObject("Marca de bala");
                g.transform.SetParent(root.transform, false);
                // Desconchón claro con el agujero oscuro encima.
                Part(Shapes.Hex, g.transform, Vector3.zero, new Vector3(0.13f, 0.004f, 0.11f), Paint(new Color(0.62f, 0.57f, 0.5f)));
                Part(Shapes.Hex, g.transform, Vector3.up * 0.004f, new Vector3(0.045f, 0.004f, 0.045f), Paint(new Color(0.12f, 0.11f, 0.1f)));
                foreach (Renderer r in g.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                marks.Add(g);
            }
            Transform t = marks[nextMark % marks.Count].transform;
            if (marks.Count == MaxMarks) nextMark = (nextMark + 1) % MaxMarks;
            else t = marks[marks.Count - 1].transform;
            t.position = at + normal * 0.02f;
            t.rotation = Quaternion.LookRotation(normal) * Quaternion.Euler(90f, 0f, 0f) * Quaternion.Euler(0f, Rand(0f, 360f), 0f);
        }
    }
}
