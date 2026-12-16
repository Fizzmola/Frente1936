using System;

namespace Frente.Core
{
    /// <summary>
    /// Mando de un bando: reparte escuadras entre sectores con lo que su gente sabe.
    /// Ve el estado público de los sectores y a los suyos; del adversario, solo contactos comunicados.
    /// </summary>
    public sealed class Commander
    {
        public readonly int Side;
        public readonly Squad[] Squads;
        private readonly World world;
        private readonly double[] contactX;
        private readonly double[] contactY;
        private readonly int[] contactTick;
        private readonly double homeEnemyX;
        private readonly double homeEnemyY;
        /// <summary>Contraataque en marcha: sector elegido y hasta cuándo se insiste.</summary>
        private int mainTarget = -1;
        private int mainUntil;

        public Commander(World world, int side, Squad[] squads, int population)
        {
            this.world = world;
            Side = side;
            Squads = squads;
            contactX = new double[population];
            contactY = new double[population];
            contactTick = new int[population];
            homeEnemyX = side == 0 ? world.Width : 0.0;
            homeEnemyY = world.Height / 2.0;
        }

        public void Plan(int tick)
        {
            CollectReports(tick);
            int[] assigned = new int[world.Sectors.Length];
            bool[] placed = new bool[Squads.Length];
            int mine = 0;
            int theirs = 0;
            foreach (Sector s in world.Sectors)
            {
                if (s.Owner == Side) mine++;
                else if (s.Owner >= 0) theirs++;
            }
            // Por detrás en sectores, concentra: gana uno con superioridad en vez de perder en todos.
            bool behind = theirs > mine;
            double crowding = behind ? 0.1 : 0.4;
            ChooseMainTarget(behind, tick);
            ReleaseGathered(tick);
            foreach (Squad q in Squads)
            {
                bool attacking = q.SectorIndex >= 0 && world.Sectors[q.SectorIndex].Owner != Side;
                if (attacking && !q.Regrouping && (q.LossesSinceOrder >= q.Members.Length || tick - q.OrderTick > 1600))
                {
                    // El plan no funciona: descarta ese sector un tiempo y cambia de flanco.
                    q.AvoidSector = q.SectorIndex;
                    q.AvoidUntil = tick + 700;
                    q.Flanking = !q.Flanking;
                    q.SectorIndex = -1;
                }
            }
            // Se asigna siempre la pareja escuadra-sector más conveniente, para que no se crucen.
            for (int round = 0; round < Squads.Length; round++)
            {
                int bestSquad = -1;
                int bestSector = -1;
                double bestScore = -1e18;
                for (int k = 0; k < Squads.Length; k++)
                {
                    if (placed[k] || Squads[k].AliveCount == 0) continue;
                    for (int n = 0; n < world.Sectors.Length; n++)
                    {
                        // Cada bando recorre los sectores desde su propia izquierda: sin ventaja por el orden.
                        int i = Side == 0 ? n : world.Sectors.Length - 1 - n;
                        double score = Value(Squads[k], i, tick) - assigned[i] * crowding + (i == mainTarget ? 0.6 : 0.0);
                        if (score > bestScore)
                        {
                            bestScore = score;
                            bestSquad = k;
                            bestSector = i;
                        }
                    }
                }
                if (bestSquad < 0) return;
                placed[bestSquad] = true;
                assigned[bestSector]++;
                Squad chosen = Squads[bestSquad];
                bool joining = behind && Squads.Length > 1 && bestSector == mainTarget;
                bool changed = bestSector != chosen.SectorIndex || (joining && !chosen.Coordinated);
                chosen.Coordinated = joining;
                if (changed) chosen.Order(world, bestSector, tick, ThreatX(bestSector), ThreatY(bestSector));
            }
        }

        /// <summary>
        /// Elige dónde recuperar terreno: el sector con menos defensores conocidos.
        /// Lo mantiene un tiempo para que el ataque llegue a producirse.
        /// </summary>
        private void ChooseMainTarget(bool behind, int tick)
        {
            if (!behind)
            {
                mainTarget = -1;
                return;
            }
            bool won = mainTarget >= 0 && world.Sectors[mainTarget].Owner == Side;
            if (mainTarget >= 0 && !won && tick < mainUntil) return;
            int previous = mainTarget;
            mainTarget = -1;
            double best = 1e18;
            for (int n = 0; n < world.Sectors.Length; n++)
            {
                int i = Side == 0 ? n : world.Sectors.Length - 1 - n;
                if (world.Sectors[i].Owner == Side) continue;
                double cost = KnownNear(i, 60.0) + (i == previous ? 3.0 : 0.0);
                foreach (Squad q in Squads)
                {
                    if (q.AliveCount == 0) continue;
                    double dx = world.Sectors[i].X - q.CenterX;
                    double dy = world.Sectors[i].Y - q.CenterY;
                    cost += Math.Sqrt(dx * dx + dy * dy) / 40.0 / Squads.Length;
                }
                if (cost < best)
                {
                    best = cost;
                    mainTarget = i;
                }
            }
            mainUntil = tick + 1800;
        }

        /// <summary>Da la salida a las escuadras que comparten objetivo cuando están todas listas.</summary>
        private void ReleaseGathered(int tick)
        {
            foreach (Squad q in Squads)
            {
                if (!q.AtRally || q.RallyReached || q.Regrouping) continue;
                bool ready = true;
                foreach (Squad other in Squads)
                {
                    bool pending = other.AliveCount > 0 && other.SectorIndex == q.SectorIndex && !other.AtRally && !other.RallyReached && !other.Regrouping;
                    if (pending) ready = false;
                }
                if (ready || tick - q.ApproachTick > 700) q.RallyReached = true;
            }
        }

        private void CollectReports(int tick)
        {
            for (int e = 0; e < contactTick.Length; e++) contactTick[e] = -1;
            foreach (Squad q in Squads)
            {
                foreach (Soldier s in q.Members)
                {
                    if (!s.Alive) continue;
                    Knowledge k = s.Knowledge;
                    for (int e = 0; e < contactTick.Length; e++)
                    {
                        if (k.Tick[e] < 0 || k.Confidence[e] < 0.3 || tick - k.Tick[e] > 300) continue;
                        if (k.Tick[e] <= contactTick[e]) continue;
                        contactTick[e] = k.Tick[e];
                        contactX[e] = k.X[e];
                        contactY[e] = k.Y[e];
                    }
                }
            }
        }

        private int KnownNear(int sector, double range)
        {
            int count = 0;
            Sector s = world.Sectors[sector];
            for (int e = 0; e < contactTick.Length; e++)
            {
                if (contactTick[e] < 0) continue;
                double dx = contactX[e] - s.X;
                double dy = contactY[e] - s.Y;
                if (dx * dx + dy * dy < range * range) count++;
            }
            return count;
        }

        private double Value(Squad q, int index, int tick)
        {
            Sector s = world.Sectors[index];
            int known = KnownNear(index, 40.0);
            double mine = Side == 0 ? -s.Control : s.Control;
            double value;
            if (s.Owner == Side)
            {
                value = 0.3;
                if (known > 0) value = 0.85;
                if (mine < 0.95) value = 1.0;
            }
            else
            {
                value = s.Owner < 0 ? 0.95 : 0.85;
                if (known > q.AliveCount * 2) value -= 0.2;
            }
            double dx = s.X - q.CenterX;
            double dy = s.Y - q.CenterY;
            value -= Math.Sqrt(dx * dx + dy * dy) / 320.0;
            if (index == q.SectorIndex) value += 0.2;
            if (index == q.AvoidSector && tick < q.AvoidUntil) value -= 0.5;
            return value;
        }

        private double ThreatX(int sector)
        {
            int e = Nearest(sector);
            return e < 0 ? homeEnemyX : contactX[e];
        }

        private double ThreatY(int sector)
        {
            int e = Nearest(sector);
            return e < 0 ? homeEnemyY : contactY[e];
        }

        private int Nearest(int sector)
        {
            Sector s = world.Sectors[sector];
            int best = -1;
            double bestDistance = 70.0 * 70.0;
            for (int e = 0; e < contactTick.Length; e++)
            {
                if (contactTick[e] < 0) continue;
                double dx = contactX[e] - s.X;
                double dy = contactY[e] - s.Y;
                double d = dx * dx + dy * dy;
                if (d > 100.0 && d < bestDistance)
                {
                    bestDistance = d;
                    best = e;
                }
            }
            return best;
        }
    }
}
