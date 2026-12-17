using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// Revisión 5, bloque B: atrezo del Fantasy Town Kit de Kenney (CC0) en el Pueblo de la Vega: mercado y faroles en
    /// la plaza, carros junto a las eras y dos árboles en el campo. Solo imagen: piezas bajas o finas para no fingir coberturas que el núcleo no
    /// tiene. Cada punto se coloca dos veces (simetría de 180°) y solo si no toca ningún obstáculo del núcleo.
    /// </summary>
    public sealed partial class BattlefieldView
    {
        private struct TownProp
        {
            public string Mesh;
            public double X, Y;
            public float Turn;
            public Vector3 Size;
            public double Clear;
        }

        private static readonly TownProp[] VegaProps =
        {
            new TownProp { Mesh = "TownStall", X = 101.5, Y = 82.5, Turn = 90f, Size = new Vector3(2.4f, 1.1f, 1.6f), Clear = 1.6 },
            new TownProp { Mesh = "TownStall", X = 98.5, Y = 79.5, Turn = 90f, Size = new Vector3(2.4f, 1.1f, 1.6f), Clear = 1.6 },
            new TownProp { Mesh = "TownStallBench", X = 103.5, Y = 84.5, Turn = 0f, Size = new Vector3(0.4f, 0.45f, 1.6f), Clear = 1.0 },
            new TownProp { Mesh = "TownLantern", X = 97.5, Y = 70.5, Turn = 0f, Size = new Vector3(0.35f, 2.6f, 0.35f), Clear = 0.6 },
            new TownProp { Mesh = "TownLantern", X = 116.5, Y = 86.5, Turn = 0f, Size = new Vector3(0.35f, 2.6f, 0.35f), Clear = 0.6 },
            new TownProp { Mesh = "TownCart", X = 56.5, Y = 22.5, Turn = 30f, Size = new Vector3(1.5f, 1.2f, 2.4f), Clear = 2.0 },
            new TownProp { Mesh = "TownCartHigh", X = 52.5, Y = 128.5, Turn = -15f, Size = new Vector3(1.5f, 1.7f, 2.5f), Clear = 2.0 },
            new TownProp { Mesh = "TownRockSmall", X = 70.5, Y = 8.5, Turn = 40f, Size = new Vector3(1.2f, 0.6f, 1.0f), Clear = 1.0 },
            new TownProp { Mesh = "TownTreeCrooked", X = 36.5, Y = 58.5, Turn = 0f, Size = new Vector3(3.2f, 4.2f, 3.2f), Clear = 2.0 },
            new TownProp { Mesh = "TownTreeRound", X = 30.5, Y = 104.5, Turn = 70f, Size = new Vector3(3.0f, 5.0f, 3.0f), Clear = 2.0 },
        };

        private void TownDressing(World world, TownProp[] props, bool mirror)
        {
            Material town = TownMaterial();
            if (town == null) return;
            foreach (TownProp p in props)
            {
                Mesh mesh = TownMesh(p.Mesh);
                if (mesh == null) continue;
                for (int copy = 0; copy < (mirror ? 2 : 1); copy++)
                {
                    double x = copy == 0 ? p.X : world.Width - p.X;
                    double y = copy == 0 ? p.Y : world.Height - p.Y;
                    if (Blocked(world, x, y, p.Clear)) continue;
                    Transform t = Part(mesh, root.transform, session.ToWorld(x, y), p.Size, town);
                    t.localRotation = Quaternion.Euler(0f, p.Turn + (copy == 0 ? 0f : 180f), 0f);
                }
            }
        }

        /// <summary>Algún obstáculo cerrado a menos de 'clear' metros: ahí no se pone atrezo.</summary>
        private static bool Blocked(World world, double x, double y, double clear)
        {
            if (x < clear || y < clear || x > world.Width - clear || y > world.Height - clear) return true;
            foreach (Obstacle o in world.Obstacles)
            {
                if (o.Open) continue;
                double dx = System.Math.Max(0.0, System.Math.Max(o.X0 - x, x - o.X1));
                double dy = System.Math.Max(0.0, System.Math.Max(o.Y0 - y, y - o.Y1));
                if (dx * dx + dy * dy < clear * clear) return true;
            }
            foreach (Breakable b in world.Breakables)
            {
                if (b.DistanceTo(x, y) < clear) return true;
            }
            return false;
        }
    }
}
