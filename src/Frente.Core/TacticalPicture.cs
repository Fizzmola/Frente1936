using System;

namespace Frente.Core
{
    /// <summary>Estado de un sector visto por un bando.</summary>
    public enum SectorView
    {
        /// <summary>Fuera de la fase actual: no se disputa.</summary>
        Inactive,
        Neutral,
        Own,
        Enemy,
    }

    /// <summary>Estado de un paso cerrado por barricada.</summary>
    public enum PassageView
    {
        /// <summary>Barricada en pie: el paso está cerrado.</summary>
        Closed,
        /// <summary>Barricada rota: se puede pasar.</summary>
        Open,
    }

    /// <summary>
    /// F03-031: lectura del estado de la batalla que comparten el minimapa, el despliegue y el mapa táctico.
    /// Solo consulta; no cambia la simulación. Las órdenes desde el mapa usan <see cref="Simulation.OrderSquad"/>,
    /// el mismo contrato que las órdenes por mirada.
    /// </summary>
    public static class TacticalPicture
    {
        /// <summary>Estado del sector para un bando (0 o 1; con -1, el de observador: propio = bando 0).</summary>
        public static SectorView SectorFor(Sector s, int side)
        {
            if (!s.Active) return SectorView.Inactive;
            if (s.Owner < 0) return SectorView.Neutral;
            return s.Owner == Math.Max(0, side) ? SectorView.Own : SectorView.Enemy;
        }

        /// <summary>Bando hacia el que va el control: 0 si Control &lt; 0, 1 si &gt; 0, -1 en el centro.</summary>
        public static int Leaning(Sector s)
        {
            return s.Control < 0.0 ? 0 : s.Control > 0.0 ? 1 : -1;
        }

        /// <summary>
        /// Disputado: activo y con soldados vivos de los dos bandos dentro, o con el control a medio camino
        /// (ni neutral quieto ni del todo de su dueño).
        /// </summary>
        public static bool Contested(Simulation sim, Sector s)
        {
            if (!s.Active) return false;
            bool a = false;
            bool b = false;
            foreach (Soldier x in sim.Soldiers)
            {
                if (!x.Alive || x.Surrendered || x.Riding >= 0 || !s.Contains(x.X, x.Y)) continue;
                if (x.Side == 0) a = true;
                else b = true;
                if (a && b) return true;
            }
            double k = Math.Abs(s.Control);
            return k > 0.02 && k < 0.98;
        }

        public static PassageView Passage(Barricade b)
        {
            return b.Broken ? PassageView.Open : PassageView.Closed;
        }

        /// <summary>Sector activo bajo un punto del mapa, el de centro más cercano si se solapan; -1 si ninguno.</summary>
        public static int SectorAt(World world, double x, double y)
        {
            int best = -1;
            double bestDistance = double.MaxValue;
            for (int i = 0; i < world.Sectors.Length; i++)
            {
                Sector s = world.Sectors[i];
                if (!s.Active || !s.Contains(x, y)) continue;
                double d = (x - s.X) * (x - s.X) + (y - s.Y) * (y - s.Y);
                if (d < bestDistance)
                {
                    bestDistance = d;
                    best = i;
                }
            }
            return best;
        }

        /// <summary>Si la escuadra obedece ahora una orden del jugador.</summary>
        public static bool PlayerOrder(Simulation sim, Squad q)
        {
            return q.PlayerUntil > sim.Tick;
        }

        /// <summary>Segundos que le quedan a la orden del jugador, 0 si no hay.</summary>
        public static int OrderSecondsLeft(Simulation sim, Squad q)
        {
            return PlayerOrder(sim, q) ? (q.PlayerUntil - sim.Tick + Simulation.TicksPerSecond - 1) / Simulation.TicksPerSecond : 0;
        }

        /// <summary>Texto corto de la orden activa: «Orden: sector B (75 s)», «Orden: conmigo», «Plan: sector A».</summary>
        public static string OrderText(Simulation sim, Squad q)
        {
            bool mine = PlayerOrder(sim, q);
            string head = mine ? "Orden: " : "Plan: ";
            string tail = mine ? " (" + OrderSecondsLeft(sim, q) + " s)" : "";
            if (mine && q.Following) return head + "conmigo" + tail;
            if (q.SectorIndex >= 0 && q.SectorIndex < sim.World.Sectors.Length) return head + "sector " + sim.World.Sectors[q.SectorIndex].Name + tail;
            if (q.Regrouping) return head + "reagruparse";
            return head + "sin objetivo";
        }
    }
}
