using System;

namespace Frente.Core
{
    /// <summary>Escuadra: orden recibida, mando actual y puesto de cada miembro.</summary>
    public sealed class Squad
    {
        public readonly int Index;
        public readonly int Side;
        public readonly Soldier[] Members;
        private readonly int mirror;
        public int LeaderId;

        public int SectorIndex = -1;
        public int OrderTick;
        public int ApproachTick;
        public bool Flanking;
        public bool RallyReached;
        public double RallyX;
        public double RallyY;
        /// <summary>Sector descartado tras un ataque fallido, hasta el momento indicado.</summary>
        public int AvoidSector = -1;
        public int AvoidUntil;
        public int LossesSinceOrder;
        /// <summary>Diezmada: se repliega y espera a los refuerzos en vez de atacar por goteo.</summary>
        public bool Regrouping;
        public int RegroupTick;
        /// <summary>Lo decide el mando: sin refuerzos no tiene sentido esperar.</summary>
        public bool ReinforcementsLeft = true;

        public double CenterX;
        public double CenterY;
        public int AliveCount;
        public bool InContact;
        /// <summary>Mitad que avanza mientras la otra cubre.</summary>
        public int MovingHalf;
        public readonly double[] SlotX;
        public readonly double[] SlotY;

        public Squad(int index, int side, Soldier[] members)
        {
            Index = index;
            Side = side;
            mirror = side == 0 ? 1 : -1;
            Members = members;
            LeaderId = members[0].Id;
            SlotX = new double[members.Length];
            SlotY = new double[members.Length];
        }

        public void Update(World world, int tick)
        {
            AliveCount = 0;
            CenterX = 0.0;
            CenterY = 0.0;
            InContact = false;
            bool leaderAlive = false;
            foreach (Soldier s in Members)
            {
                if (!s.Alive) continue;
                AliveCount++;
                CenterX += s.X;
                CenterY += s.Y;
                if (s.Id == LeaderId) leaderAlive = true;
                for (int e = 0; e < s.Knowledge.Tick.Length; e++)
                {
                    if (s.Knowledge.Tick[e] >= 0 && tick - s.Knowledge.Tick[e] < 60 && s.Knowledge.Confidence[e] > 0.5) InContact = true;
                }
            }
            if (AliveCount == 0) return;
            CenterX /= AliveCount;
            CenterY /= AliveCount;
            if (!leaderAlive) Promote();
            MovingHalf = tick / 80 % 2;
            if (SectorIndex < 0) return;
            if (Regrouping)
            {
                bool ready = AliveCount * 4 >= Members.Length * 3 && Gathered();
                if (ready || !ReinforcementsLeft || tick - RegroupTick > 900)
                {
                    Regrouping = false;
                    Approach(world, tick);
                }
                return;
            }
            if (ReinforcementsLeft && AliveCount * 2 <= Members.Length && Members.Length > 2 && tick - RegroupTick > 400)
            {
                StartRegroup(world, tick);
                return;
            }
            if (!RallyReached && (Gathered() || CloseContact(tick) || tick - ApproachTick > 600)) RallyReached = true;
        }

        private bool Gathered()
        {
            foreach (Soldier s in Members)
            {
                if (!s.Alive) continue;
                double dx = s.X - RallyX;
                double dy = s.Y - RallyY;
                if (dx * dx + dy * dy > 15.0 * 15.0) return false;
            }
            return true;
        }

        private bool CloseContact(int tick)
        {
            foreach (Soldier s in Members)
            {
                if (!s.Alive) continue;
                for (int e = 0; e < s.Knowledge.Tick.Length; e++)
                {
                    if (s.Knowledge.Tick[e] < 0 || tick - s.Knowledge.Tick[e] > 60) continue;
                    double dx = s.Knowledge.X[e] - s.X;
                    double dy = s.Knowledge.Y[e] - s.Y;
                    if (dx * dx + dy * dy < 45.0 * 45.0) return true;
                }
            }
            return false;
        }

        private void StartRegroup(World world, int tick)
        {
            Regrouping = true;
            RegroupTick = tick;
            RallyReached = false;
            double homeX = Side == 0 ? 24.0 : world.Width - 24.0;
            int cell = world.NearestFree((CenterX + homeX) / 2.0, CenterY, mirror);
            RallyX = world.CellX(cell);
            RallyY = world.CellY(cell);
        }

        /// <summary>El mando pasa al superviviente con más experiencia.</summary>
        private void Promote()
        {
            Soldier best = null;
            foreach (Soldier s in Members)
            {
                if (s.Alive && (best == null || s.Experience > best.Experience)) best = s;
                if (s.Role == Role.Leader) s.Role = Role.Rifleman;
            }
            best.Role = Role.Leader;
            LeaderId = best.Id;
        }

        public void Order(World world, int sectorIndex, int tick, double enemyX, double enemyY)
        {
            SectorIndex = sectorIndex;
            OrderTick = tick;
            LossesSinceOrder = 0;
            if (!Regrouping) Approach(world, tick);
            AssignSlots(world, world.Sectors[sectorIndex], enemyX, enemyY);
        }

        /// <summary>Fija dónde se reúne la escuadra antes de entrar en el sector.</summary>
        private void Approach(World world, int tick)
        {
            ApproachTick = tick;
            Sector target = world.Sectors[SectorIndex];
            double dx = target.X - CenterX;
            double dy = target.Y - CenterY;
            double distance = Math.Sqrt(dx * dx + dy * dy);
            RallyReached = distance < 45.0;
            if (!RallyReached)
            {
                // Punto de reunión a un lado del objetivo: cada escuadra llega por un sitio distinto.
                double side = (Index % 2 == 0) == Flanking ? 1.0 : -1.0;
                double rx = target.X - dx / distance * 30.0 - dy / distance * side * 20.0;
                double ry = target.Y - dy / distance * 30.0 + dx / distance * side * 20.0;
                int cell = world.NearestFree(rx, ry, mirror);
                RallyX = world.CellX(cell);
                RallyY = world.CellY(cell);
            }
        }

        /// <summary>Reparte puestos dentro del sector, con preferencia por los que protegen del frente.</summary>
        private void AssignSlots(World world, Sector target, double enemyX, double enemyY)
        {
            int[] taken = new int[Members.Length];
            for (int m = 0; m < Members.Length; m++)
            {
                // Los miembros se abren en abanico alrededor del centro.
                double spread = (m - (Members.Length - 1) / 2.0) * 4.5 + (Index % 3 - 1) * 3.0;
                double fx = enemyX - target.X;
                double fy = enemyY - target.Y;
                double f = Math.Max(0.01, Math.Sqrt(fx * fx + fy * fy));
                double wantX = target.X + fx / f * 3.0 - fy / f * spread;
                double wantY = target.Y + fy / f * 3.0 + fx / f * spread;
                int best = -1;
                double bestScore = -1e18;
                for (double oy = -13.0; oy <= 13.0; oy += World.CellSize)
                {
                    for (double ox = -13.0; ox <= 13.0; ox += World.CellSize)
                    {
                        int cell = world.CellAt(target.X + ox * mirror, target.Y + oy * mirror);
                        double x = world.CellX(cell);
                        double y = world.CellY(cell);
                        if (!world.IsFree(cell) || !target.Contains(x, y)) continue;
                        bool used = false;
                        for (int k = 0; k < m; k++)
                        {
                            if (taken[k] == cell) used = true;
                        }
                        if (used) continue;
                        double ddx = x - wantX;
                        double ddy = y - wantY;
                        double score = -Math.Sqrt(ddx * ddx + ddy * ddy);
                        if (world.IsCoverCell(cell) && world.CoverAgainst(x, y, enemyX, enemyY) == 1) score += 6.0;
                        if (score > bestScore)
                        {
                            bestScore = score;
                            best = cell;
                        }
                    }
                }
                if (best < 0) best = world.NearestFree(target.X, target.Y, mirror);
                taken[m] = best;
                SlotX[m] = world.CellX(best);
                SlotY[m] = world.CellY(best);
            }
        }
    }
}
