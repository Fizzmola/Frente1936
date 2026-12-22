using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// L0-01 · Campo de pruebas plano. Cada pieza de medida (muro, parapeto, escalón, ventana) se dibuja con la
    /// altura de FlatRange sobre la huella exacta de su cuerpo del núcleo, sin variantes al azar; las marcas son
    /// franjas de cal en el suelo. El campo queda despejado: sin caminos, matorral, cráteres ni ropa tendida.
    /// </summary>
    public sealed partial class BattlefieldView
    {
        private bool flatRange;

        /// <summary>Un escenario es campo de pruebas si declara alguna pieza de medida o marca.</summary>
        public static bool IsFlatRange(Scenario s)
        {
            return s.Dresses.Exists(d => FlatRange.IsPiece(d.Kind) || d.Kind == "marca");
        }

        private static bool IsFlatRangeKind(string kind)
        {
            return FlatRange.IsPiece(kind) || kind == "marca";
        }

        /// <summary>El cuerpo de una pieza de medida lo dibuja FlatRangePiece, no Building ni Cover.</summary>
        private bool DrawnByFlatRange(Obstacle o)
        {
            foreach (Dressing d in session.Scenario.Dresses)
                if (FlatRange.IsPiece(d.Kind) && o.X0 == d.X0 && o.Y0 == d.Y0 && o.X1 == d.X1 && o.Y1 == d.Y1) return true;
            return false;
        }

        private void FlatRangePiece(Dressing d)
        {
            Material chalk = Paint(new Color(0.93f, 0.92f, 0.86f));
            Material concrete = Paint(new Color(0.62f, 0.61f, 0.58f));
            Material dark = Paint(new Color(0.18f, 0.17f, 0.16f));
            float wall = (float)FlatRange.WallHeight;
            switch (d.Kind)
            {
                case "marca":
                    Slab(d.X0, d.Y0, d.X1, d.Y1, 0.004f, 0.022f, chalk);
                    return;
                case "muro":
                    Slab(d.X0, d.Y0, d.X1, d.Y1, -0.1f, wall, concrete);
                    // Franjas oscuras de 2 cm a 1 y 2 m: se leen en la cámara para comparar alturas.
                    Slab(d.X0 - 0.01, d.Y0 - 0.01, d.X1 + 0.01, d.Y1 + 0.01, 0.99f, 1.01f, dark);
                    Slab(d.X0 - 0.01, d.Y0 - 0.01, d.X1 + 0.01, d.Y1 + 0.01, 1.99f, 2.01f, dark);
                    return;
                case "parapeto":
                    Slab(d.X0, d.Y0, d.X1, d.Y1, -0.1f, (float)FlatRange.LowCoverHeight, concrete);
                    Slab(d.X0 - 0.01, d.Y0 - 0.01, d.X1 + 0.01, d.Y1 + 0.01, (float)FlatRange.LowCoverHeight - 0.02f, (float)FlatRange.LowCoverHeight + 0.005f, chalk);
                    return;
                case "escalon":
                    Slab(d.X0, d.Y0, d.X1, d.Y1, -0.1f, (float)FlatRange.StepHeight, stone);
                    Slab(d.X0 - 0.01, d.Y0 - 0.01, d.X1 + 0.01, d.Y1 + 0.01, (float)FlatRange.StepHeight - 0.02f, (float)FlatRange.StepHeight + 0.005f, chalk);
                    return;
                case "ventana":
                    // Alféizar macizo hasta 0,9 m, hueco hasta 2,1 m y dintel hasta lo alto de los muros vecinos.
                    Slab(d.X0, d.Y0, d.X1, d.Y1, -0.1f, (float)FlatRange.WindowSill, concrete);
                    Slab(d.X0 - 0.03, d.Y0, d.X1 + 0.03, d.Y1, (float)FlatRange.WindowSill - 0.04f, (float)FlatRange.WindowSill, chalk);
                    Slab(d.X0, d.Y0, d.X1, d.Y1, (float)FlatRange.WindowTop, wall, concrete);
                    Slab(d.X0 - 0.01, d.Y0, d.X1 + 0.01, d.Y1, (float)FlatRange.WindowTop, (float)FlatRange.WindowTop + 0.1f, wood);
                    return;
            }
        }
    }
}
