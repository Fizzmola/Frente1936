using System;

namespace Frente.Core
{
    /// <summary>Arrastre de heridos: sacar al caído del fuego antes de atenderlo. Mismas reglas para el jugador y la IA.</summary>
    public sealed partial class Simulation
    {
        public bool BotRevival { get; }
        private readonly bool footsteps;

        public const double DragReach = 1.8;
        public const double DragSpeed = 1.2;
        private const double DragGap = 0.9;
        /// <summary>Mientras lo arrastran le queda al menos esto para que lo atiendan, sin pasar nunca del límite.</summary>
        private const int DragGrace = 5 * TicksPerSecond;
        public const int DragLimit = 20 * TicksPerSecond;

        /// <summary>El compañero caído más cercano que se puede arrastrar, o null.</summary>
        public Soldier DragPatient(Soldier s)
        {
            if (!FieldKits || !s.Alive || s.Riding >= 0 || Planted(s) || CarriesHeavy(s)) return null;
            Soldier best = null;
            double nearest = DragReach * DragReach;
            foreach (Soldier p in Soldiers)
            {
                if (p.Side != s.Side || p.Alive || p.DownedAt < 0 || p.HasBeenRevived || Tick >= p.RespawnTick) continue;
                double d = DistanceSquared(s.X, s.Y, p.X, p.Y);
                if (d > nearest || DraggedByOther(p, s) || !World.LineOfSight(s.X, s.Y, p.X, p.Y)) continue;
                nearest = d;
                best = p;
            }
            return best;
        }

        private bool DraggedByOther(Soldier patient, Soldier me)
        {
            foreach (Soldier s in Soldiers)
                if (s != me && s.Alive && s.Dragging == patient.Id) return true;
            return false;
        }

        private bool UpdateDrag(Soldier s)
        {
            if (!s.Intent.Drag)
            {
                s.Dragging = -1;
                return false;
            }
            Soldier p = s.Dragging >= 0 ? Soldiers[s.Dragging] : DragPatient(s);
            if (p == null || p.Alive || p.DownedAt < 0 || Tick >= p.RespawnTick
                || DistanceSquared(s.X, s.Y, p.X, p.Y) > 4.0 * DragReach * DragReach)
            {
                s.Dragging = -1;
                return false;
            }
            s.Dragging = p.Id;
            return true;
        }

        /// <summary>El caído sigue a quien tira de él, sin atravesar muros.</summary>
        private void Pull(Soldier s)
        {
            Soldier p = Soldiers[s.Dragging];
            p.RespawnTick = Math.Max(p.RespawnTick, Math.Min(p.DownedAt + DragLimit, Tick + DragGrace));
            double dx = s.X - p.X;
            double dy = s.Y - p.Y;
            double d = Math.Sqrt(dx * dx + dy * dy);
            if (d <= DragGap) return;
            double step = Math.Min(d - DragGap, 2.0 * DragSpeed / TicksPerSecond);
            double nx = p.X + dx / d * step;
            double ny = p.Y + dy / d * step;
            double x = p.X;
            double y = p.Y;
            if (!Collides(nx, p.Y)) p.X = nx;
            if (!Collides(p.X, ny)) p.Y = ny;
            Metrics.DragMetres += Math.Sqrt(DistanceSquared(x, y, p.X, p.Y));
        }
    }
}
