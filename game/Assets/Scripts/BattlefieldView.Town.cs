using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// Revisión 5, bloque B: atrezo del Fantasy Town Kit de Kenney (CC0) en el Pueblo de la Vega: mercado y faroles en
    /// la plaza, carros junto a las entradas, rocas y árboles en el campo. Solo imagen: piezas bajas o finas para no
    /// fingir coberturas que el núcleo no tiene. Con simetría se coloca dos veces; siempre, solo si no toca ningún
    /// obstáculo del núcleo.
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
            new TownProp { Mesh = "TownStall", X = 104.5, Y = 68.0, Turn = 0f, Size = new Vector3(2.2f, 1.1f, 1.4f), Clear = 0.9 },
            new TownProp { Mesh = "TownStall", X = 106.5, Y = 85.5, Turn = 180f, Size = new Vector3(2.2f, 1.1f, 1.4f), Clear = 0.9 },
            new TownProp { Mesh = "TownStallBench", X = 103.0, Y = 86.5, Turn = 90f, Size = new Vector3(0.4f, 0.45f, 1.6f), Clear = 0.65 },
            new TownProp { Mesh = "TownLantern", X = 96.0, Y = 66.0, Turn = 0f, Size = new Vector3(0.35f, 2.6f, 0.35f), Clear = 0.55 },
            new TownProp { Mesh = "TownLantern", X = 121.0, Y = 84.0, Turn = 0f, Size = new Vector3(0.35f, 2.6f, 0.35f), Clear = 0.55 },
            new TownProp { Mesh = "TownCart", X = 52.3, Y = 67.1, Turn = 30f, Size = new Vector3(1.5f, 1.2f, 2.4f), Clear = 2.0 },
            new TownProp { Mesh = "TownCartHigh", X = 168.5, Y = 91.5, Turn = -15f, Size = new Vector3(1.5f, 1.7f, 2.5f), Clear = 2.0 },
            new TownProp { Mesh = "TownCart", X = 154.0, Y = 42.0, Turn = -32f, Size = new Vector3(1.45f, 1.1f, 2.6f), Clear = 1.8 },
            new TownProp { Mesh = "TownLantern", X = 68.5, Y = 30.0, Turn = 0f, Size = new Vector3(0.35f, 2.25f, 0.35f), Clear = 0.65 },
            new TownProp { Mesh = "TownRockSmall", X = 70.5, Y = 8.5, Turn = 40f, Size = new Vector3(1.2f, 0.6f, 1.0f), Clear = 1.0 },
            new TownProp { Mesh = "TownRockLarge", X = 150.5, Y = 140.5, Turn = 10f, Size = new Vector3(2.0f, 1.2f, 1.8f), Clear = 1.5 },
            new TownProp { Mesh = "TownTreeCrooked", X = 36.5, Y = 58.5, Turn = 0f, Size = new Vector3(3.2f, 4.2f, 3.2f), Clear = 2.0 },
            new TownProp { Mesh = "TownTreeRound", X = 30.5, Y = 104.5, Turn = 70f, Size = new Vector3(3.0f, 5.0f, 3.0f), Clear = 2.0 },
            new TownProp { Mesh = "TownTreeCrooked", X = 182.5, Y = 42.5, Turn = 120f, Size = new Vector3(3.0f, 4.0f, 3.0f), Clear = 2.0 },
            new TownProp { Mesh = "TownTreeRound", X = 176.5, Y = 118.5, Turn = 200f, Size = new Vector3(3.2f, 5.2f, 3.2f), Clear = 2.0 },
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
                    // En la Vega, tampoco sobre una calle, un paso interior o una puerta declarada.
                    if (vegaPalette && VegaRouteTouches(world, x, y, p.Clear)) continue;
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
