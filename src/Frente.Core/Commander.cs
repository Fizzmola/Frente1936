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
        private bool gathering;
        private bool assaulting;
        private int phaseTick;
        private int consolidateUntil;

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

        public void Sync(StateCodec c)
        {
            c.Reals(contactX);
            c.Reals(contactY);
            c.Wholes(contactTick);
            mainTarget = c.Whole(mainTarget);
            mainUntil = c.Whole(mainUntil);
            gathering = c.Flag(gathering);
            assaulting = c.Flag(assaulting);
            phaseTick = c.Whole(phaseTick);
            consolidateUntil = c.Whole(consolidateUntil);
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
                if (!s.Active) continue;
                if (s.Owner == Side) mine++;
                else if (s.Owner >= 0) theirs++;
            }
            // Por detrás en sectores, todo el bando se concentra en recuperar uno.
            bool behind = theirs > mine;
            if (!behind) mainTarget = -1;
            DirectCounterattack(behind, tick);
            if (gathering || assaulting) return;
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
                        double score = Value(Squads[k], i, tick) - assigned[i] * 0.4;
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
                if (bestSector != chosen.SectorIndex) chosen.Order(world, bestSector, tick, ThreatX(bestSector), ThreatY(bestSector));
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
                if (world.Sectors[i].Owner == Side || !world.Sectors[i].Active) continue;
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

        /// <summary>
        /// Alterna reunión y asalto general. Atacar por goteo contra quien se defiende solo
        /// regala bajas: se sale cuando hay gente suficiente y se para cuando ya no la hay.
        /// </summary>
        private void DirectCounterattack(bool behind, int tick)
        {
            if (!behind || Squads.Length < 2)
            {
                if (assaulting || gathering) Release(tick, false);
                gathering = false;
                assaulting = false;
                return;
            }
            int alive = 0;
            int total = 0;
            int ready = 0;
            bool reinforcements = true;
            foreach (Squad q in Squads)
            {
                alive += q.AliveCount;
                total += q.Members.Length;
                if (q.AtRally && q.AliveCount > 0) ready += q.AliveCount;
                reinforcements = q.ReinforcementsLeft;
            }
            bool won = mainTarget >= 0 && world.Sectors[mainTarget].Owner == Side;
            if (assaulting && won)
            {
                // Objetivo tomado: primero se defiende lo ganado; el siguiente asalto, después.
                assaulting = false;
                consolidateUntil = tick + 900;
                mainTarget = -1;
                foreach (Squad q in Squads) q.Committed = false;
            }
            if (!assaulting && !gathering && tick < consolidateUntil) return;
            if (assaulting)
            {
                bool spent = alive * 100 < total * 40 || tick - phaseTick > 1300;
                if (spent && reinforcements) assaulting = false;
                else return;
            }
            if (!gathering)
            {
                gathering = true;
                phaseTick = tick;
                mainTarget = -1;
                ChooseMainTarget(true, tick);
                for (int k = 0; k < Squads.Length; k++)
                {
                    Squad q = Squads[k];
                    q.Regrouping = false;
                    q.Committed = false;
                    q.Coordinated = true;
                    double place = Squads.Length == 1 ? 0.0 : 2.0 * k / (Squads.Length - 1) - 1.0;
                    q.LinePosition = Side == 0 ? place : -place;
                    q.Order(world, mainTarget, tick, ThreatX(mainTarget), ThreatY(mainTarget));
                }
                return;
            }
            bool strong = alive * 100 >= total * 80 && ready * 100 >= alive * 70;
            if (strong || !reinforcements || tick - phaseTick > 900)
            {
                gathering = false;
                assaulting = true;
                phaseTick = tick;
                Release(tick, true);
            }
        }

        private void Release(int tick, bool assault)
        {
            foreach (Squad q in Squads)
            {
                q.Coordinated = false;
                q.Committed = assault;
                q.RallyReached = true;
                q.AssaultTick = tick;
                if (!assault) continue;
                // Salir todos juntos da ánimo.
                foreach (Soldier s in q.Members)
                {
                    s.Morale = Math.Min(1.0, s.Morale + 0.3);
                    s.Mind.Shaken = false;
                }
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
            if (!s.Active) return -10.0;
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
