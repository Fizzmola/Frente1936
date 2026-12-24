using System;

namespace Frente.Core
{
    /// <summary>
    /// Alambrada: no tapa la vista ni para las balas ni impide el paso, pero cruzarla es lento y se oye. El Ingeniero
    /// la corta y una explosión pegada la abre. La IA la rodea si el rodeo compensa.
    /// </summary>
    public sealed class Wire
    {
        public const double Speed = 0.8;
        /// <summary>A qué distancia se oye a quien se mueve enredado.</summary>
        public const double Noise = 22.0;
        /// <summary>Lo que cuesta en una ruta cada casilla con alambre.</summary>
        public const double PathCost = 6.0;
        public const int CutTicks = 4 * Simulation.TicksPerSecond;
        public const double CutReach = 1.6;

        public readonly double X0, Y0, X1, Y1;
        public bool Cut;

        public Wire(double x0, double y0, double x1, double y1)
        {
            X0 = x0;
            Y0 = y0;
            X1 = x1;
            Y1 = y1;
        }

        public double DistanceTo(double x, double y)
        {
            double dx = Math.Max(0.0, Math.Max(X0 - x, x - X1)), dy = Math.Max(0.0, Math.Max(Y0 - y, y - Y1));
            return Math.Sqrt(dx * dx + dy * dy);
        }
    }

    public sealed partial class World
    {
        public Wire[] Wires { get; private set; } = new Wire[0];
        private bool[] wired;

        public void SetWires(Wire[] wires)
        {
            Wires = wires;
            wired = wires.Length == 0 ? null : new bool[Columns * Rows];
            foreach (Wire w in wires) MarkWire(w);
        }

        public void CutWire(Wire w, bool cut)
        {
            if (w.Cut == cut) return;
            w.Cut = cut;
            Array.Clear(wired, 0, wired.Length);
            foreach (Wire o in Wires) MarkWire(o);
            Version++;
        }

        private void MarkWire(Wire w)
        {
            if (w.Cut) return;
            const double half = CellSize / 2.0;
            for (int r = Math.Max(0, (int)((w.Y0 - half) / CellSize)); r <= Math.Min(Rows - 1, (int)((w.Y1 + half) / CellSize)); r++)
                for (int c = Math.Max(0, (int)((w.X0 - half) / CellSize)); c <= Math.Min(Columns - 1, (int)((w.X1 + half) / CellSize)); c++)
                    if (w.DistanceTo((c + 0.5) * CellSize, (r + 0.5) * CellSize) < half) wired[r * Columns + c] = true;
        }

        /// <summary>Casilla con alambrada en pie: se cruza, pero sale cara.</summary>
        public bool IsWired(int cell)
        {
            return wired != null && wired[cell];
        }

        /// <summary>El punto está dentro de una alambrada en pie.</summary>
        public bool InWire(double x, double y)
        {
            if (wired == null) return false;
            foreach (Wire w in Wires) if (!w.Cut && x >= w.X0 && x <= w.X1 && y >= w.Y0 && y <= w.Y1) return true;
            return false;
        }

        /// <summary>La recta cruza una alambrada en pie sin empezar dentro de ella.</summary>
        private bool CrossesWire(double ax, double ay, double bx, double by)
        {
            if (wired == null || InWire(ax, ay)) return false;
            foreach (Wire w in Wires)
                if (!w.Cut && new Obstacle(w.X0, w.Y0, w.X1, w.Y1, false).Enter(ax, ay, bx, by) <= 1.0) return true;
            return false;
        }

        /// <summary>
        /// La recta solo la corta la madera de una barricada: una bala de fusil la atraviesa perdiendo fuerza. Dos
        /// barricadas seguidas, o cualquier muro, la paran.
        /// </summary>
        public bool OnlyWoodBetween(double ax, double ay, double bx, double by)
        {
            Barricade wood = null;
            foreach (Barricade b in Barricades)
            {
                if (b.Broken || b.Body.Enter(ax, ay, bx, by) > 1.0) continue;
                if (wood != null) return false;
                wood = b;
            }
            if (wood == null) return false;
            // Se abre solo para esta consulta, sin rehacer la rejilla.
            wood.Body.Open = true;
            bool clear = LineOfSight(ax, ay, bx, by);
            wood.Body.Open = false;
            return clear;
        }
    }
}
