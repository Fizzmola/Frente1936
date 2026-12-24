using System;

namespace Frente.Core
{
    /// <summary>Escuadra: orden recibida, mando actual y puesto de cada miembro.</summary>
    public sealed class Squad
    {
        public readonly int Index;
        public readonly int Side;
        public readonly Soldier[] Members;
        /// <summary>Escuadras de su bando: se respetan los puestos. Las pone el mando; no es estado.</summary>
        public Squad[] Allies = new Squad[0];
        private readonly int mirror;
        private const double SlotReach = 21.0;
        private const int SlotSteps = (int)(2.0 * SlotReach / World.CellSize) + 1;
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
        /// <summary>El mando pide esperar en el punto de reunión para atacar junto a otras escuadras.</summary>
        public bool Coordinated;
        public bool AtRally;
        /// <summary>Asalto general en marcha: no se repliega por su cuenta.</summary>
        public bool Committed;
        public int AssaultTick;
        /// <summary>Puesto en la línea de partida de un ataque general, de -1 a 1.</summary>
        public double LinePosition;
        /// <summary>Giro de la línea de partida respecto al camino directo, en radianes.</summary>
        public double ApproachAngle;
        public double ApproachDistance = 82.0;
        /// <summary>Guarda lo conquistado mientras el resto asalta.</summary>
        public bool Garrison;
        /// <summary>Hasta cuándo obedece al jugador en vez de al mando del bando.</summary>
        public int PlayerUntil;
        /// <summary>Reunida en torno a su jefe y moviéndose con él.</summary>
        public bool Following;
        /// <summary>F03-040: se queda en un punto fijo, en los puestos con cobertura frente al enemigo.</summary>
        public bool Holding;

        public double CenterX;
        public double CenterY;
        public int AliveCount;
        public bool InContact;
        /// <summary>Mitad que avanza mientras la otra cubre.</summary>
        public int MovingHalf;
        public readonly double[] SlotX;
        public readonly double[] SlotY;
        /// <summary>Puestos protegidos del punto de reunión.</summary>
        public readonly double[] RallySlotX;
        public readonly double[] RallySlotY;
        /// <summary>F03-026: transporte en camión. Fase 0 ninguno, 1 subir, 2 conducir, 3 bajar.</summary>
        public int TruckPhase;
        public int TruckId = -1;
        public int DriverId = -1;
        public int PhaseTick;
        public double DropX;
        public double DropY;
        /// <summary>Casillas de la ruta del camión y por cuál va.</summary>
        public int[] TruckPath = new int[0];
        public int PathIndex;
        /// <summary>Tics seguidos parado queriendo avanzar, marcha atrás hasta este tic e intentos.</summary>
        public int Stuck;
        public int ReverseUntil;
        public int Retries;
        /// <summary>Si el transporte en curso se ha cortado: se baja donde esté.</summary>
        public bool Aborted;

        /// <summary>Escuadra de armas pesadas: el especialista es el primero y la manda siempre que esté en pie.</summary>
        public bool Heavy { get { return Members[0].Kind == Arsenal.Heavy; } }

        public Squad(int index, int side, Soldier[] members)
        {
            Index = index;
            Side = side;
            mirror = side == 0 ? 1 : -1;
            Members = members;
            LeaderId = members[0].Id;
            SlotX = new double[members.Length];
            SlotY = new double[members.Length];
            RallySlotX = new double[members.Length];
            RallySlotY = new double[members.Length];
        }

        public void Sync(StateCodec c)
        {
            LeaderId = c.Whole(LeaderId);
            SectorIndex = c.Whole(SectorIndex);
            OrderTick = c.Whole(OrderTick);
            ApproachTick = c.Whole(ApproachTick);
            Flanking = c.Flag(Flanking);
            RallyReached = c.Flag(RallyReached);
            RallyX = c.Real(RallyX);
            RallyY = c.Real(RallyY);
            AvoidSector = c.Whole(AvoidSector);
            AvoidUntil = c.Whole(AvoidUntil);
            LossesSinceOrder = c.Whole(LossesSinceOrder);
            Regrouping = c.Flag(Regrouping);
            RegroupTick = c.Whole(RegroupTick);
            ReinforcementsLeft = c.Flag(ReinforcementsLeft);
            Coordinated = c.Flag(Coordinated);
            AtRally = c.Flag(AtRally);
            Committed = c.Flag(Committed);
            AssaultTick = c.Whole(AssaultTick);
            LinePosition = c.Real(LinePosition);
            ApproachAngle = c.Real(ApproachAngle);
            ApproachDistance = c.Real(ApproachDistance);
            Garrison = c.Flag(Garrison);
            PlayerUntil = c.Whole(PlayerUntil);
            Following = c.Flag(Following);
            CenterX = c.Real(CenterX);
            CenterY = c.Real(CenterY);
            AliveCount = c.Whole(AliveCount);
            InContact = c.Flag(InContact);
            MovingHalf = c.Whole(MovingHalf);
            c.Reals(SlotX);
            c.Reals(SlotY);
            c.Reals(RallySlotX);
            c.Reals(RallySlotY);
            if (c.FormatVersion >= 10)
            {
                TruckPhase = c.Whole(TruckPhase);
                TruckId = c.Whole(TruckId);
                DriverId = c.Whole(DriverId);
                PhaseTick = c.Whole(PhaseTick);
                DropX = c.Real(DropX);
                DropY = c.Real(DropY);
                int length = c.Whole(TruckPath.Length);
                if (!c.Writing()) TruckPath = new int[Math.Max(0, Math.Min(length, 100000))];
                for (int i = 0; i < TruckPath.Length; i++) TruckPath[i] = c.Whole(TruckPath[i]);
                PathIndex = c.Whole(PathIndex);
                Stuck = c.Whole(Stuck);
                ReverseUntil = c.Whole(ReverseUntil);
                Retries = c.Whole(Retries);
                Aborted = c.Flag(Aborted);
            }
            if (c.FormatVersion >= 16) Holding = c.Flag(Holding);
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
            if (Heavy && Members[0].Alive && LeaderId != Members[0].Id) Appoint(Members[0]);
            else if (!leaderAlive) Promote();
            // Saltos de 5,5 s: con menos, media escuadra se levanta y se tira al suelo sin llegar a avanzar.
            MovingHalf = tick / 110 % 2;
            if (tick >= PlayerUntil)
            {
                Following = false;
                Holding = false;
            }
            if (Following)
            {
                FollowLeader(world);
                return;
            }
            if (Holding) return;
            if (SectorIndex < 0) return;
            if (Regrouping)
            {
                bool ready = AliveCount * 4 >= Members.Length * 3 && Gathered();
                if (ready || !ReinforcementsLeft || tick - RegroupTick > 400)
                {
                    Regrouping = false;
                    Approach(world, tick);
                }
                return;
            }
            if (!Coordinated && !Committed && ReinforcementsLeft && AliveCount * 3 <= Members.Length && Members.Length > 2 && tick - RegroupTick > 400)
            {
                StartRegroup(world, tick);
                return;
            }
            if (RallyReached) return;
            bool gathered = Gathered();
            AtRally = AtRally || gathered;
            // En un ataque general, la salida la da el mando.
            if (Coordinated) return;
            if (gathered || CloseContact(tick) || tick - ApproachTick > 600) RallyReached = true;
        }

        private void FollowLeader(World world)
        {
            foreach (Soldier s in Members)
            {
                if (s.Id != LeaderId || !s.Alive) continue;
                double dx = s.X - RallyX;
                double dy = s.Y - RallyY;
                // Con un paso corto del jefe no se recolocan todos.
                if (dx * dx + dy * dy < 5.0 * 5.0) return;
                SetRally(world, s.X + s.LookX * 40.0, s.Y + s.LookY * 40.0, s.X, s.Y);
                return;
            }
        }

        /// <summary>Deja el plan del bando y se reúne con su jefe.</summary>
        public void Follow(World world, int until)
        {
            LeavePlan(until);
            Following = true;
            RallyReached = false;
            RallyX = -1000.0;
            FollowLeader(world);
        }

        /// <summary>
        /// F03-040: deja el plan del bando y se cubre alrededor de un punto, mirando hacia 'front'. Los puestos
        /// prefieren las casillas que protegen de ese frente; se mantiene hasta que acaba la orden.
        /// </summary>
        public void Hold(World world, double x, double y, double frontX, double frontY, int until)
        {
            LeavePlan(until);
            Holding = true;
            RallyReached = false;
            SetRally(world, frontX, frontY, x, y);
        }

        /// <summary>Deja el plan del bando y va a un sector: lo ataca o lo defiende según de quién sea.</summary>
        public void GoTo(World world, int sector, int tick, int until)
        {
            LeavePlan(until);
            Sector s = world.Sectors[sector];
            Order(world, sector, tick, s.X + mirror * 60.0, s.Y);
        }

        private void LeavePlan(int until)
        {
            PlayerUntil = until;
            Following = false;
            Holding = false;
            Garrison = false;
            Coordinated = false;
            Committed = false;
            Regrouping = false;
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

        public bool CloseContact(int tick)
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

        /// <summary>Lo más que retrocede una escuadra diezmada para reorganizarse, en metros.</summary>
        public const double RegroupStep = 25.0;

        private void StartRegroup(World world, int tick)
        {
            Regrouping = true;
            RegroupTick = tick;
            RallyReached = false;
            double homeX = Side == 0 ? world.BaseX[0] + 14.0 : world.BaseX[1] - 14.0;
            // Un salto atrás para rehacerse, no media vuelta hasta la base.
            double back = Math.Max(-RegroupStep, Math.Min(RegroupStep, (homeX - CenterX) / 2.0));
            SetRally(world, world.Sectors[SectorIndex].X, world.Sectors[SectorIndex].Y, CenterX + back, CenterY);
        }

        /// <summary>El mando pasa al superviviente con más experiencia.</summary>
        private void Promote()
        {
            Soldier best = null;
            foreach (Soldier s in Members)
            {
                // Antes un fusilero sereno que el sanitario o quien ha perdido el ánimo.
                if (s.Alive && (best == null || Command(s) > Command(best))) best = s;
            }
            Appoint(best);
        }

        private void Appoint(Soldier boss)
        {
            foreach (Soldier s in Members) if (s.Role == Role.Leader) s.Role = Role.Rifleman;
            boss.Role = Role.Leader;
            LeaderId = boss.Id;
        }

        private static double Command(Soldier s)
        {
            return s.Experience - (s.IsMedic ? 0.4 : 0.0) - (s.Mind.Shaken ? 0.3 : 0.0) - (s.Surrendered ? 1.0 : 0.0);
        }

        public void Order(World world, int sectorIndex, int tick, double enemyX, double enemyY)
        {
            SectorIndex = sectorIndex;
            OrderTick = tick;
            LossesSinceOrder = 0;
            if (!Regrouping) Approach(world, tick);
            Sector s = world.Sectors[sectorIndex];
            bool guard = s.Owner == Side;
            AssignSlots(world, s.X, s.Y, guard ? s.Radius + OutpostReach : s.Radius, 1, enemyX, enemyY, SlotX, SlotY, guard ? s.Radius : 0.0);
        }

        /// <summary>Fija dónde se reúne la escuadra antes de entrar en el sector.</summary>
        private void Approach(World world, int tick)
        {
            ApproachTick = tick;
            AtRally = false;
            Sector target = world.Sectors[SectorIndex];
            double dx = target.X - CenterX;
            double dy = target.Y - CenterY;
            double distance = Math.Max(1.0, Math.Sqrt(dx * dx + dy * dy));
            if (Coordinated)
            {
                // Línea de partida común, fuera de la vista de los defensores.
                double ux = Math.Cos(ApproachAngle) * -mirror;
                double uy = Math.Sin(ApproachAngle) * -mirror;
                RallyReached = false;
                double lineX = target.X + ux * ApproachDistance + uy * LinePosition * 26.0, lineY = target.Y + uy * ApproachDistance - ux * LinePosition * 26.0;
                if (world.Fine) OnTheWay(world, target, ApproachDistance, ref lineX, ref lineY);
                SetRally(world, target.X, target.Y, lineX, lineY);
                return;
            }
            RallyReached = distance < 45.0;
            if (!RallyReached)
            {
                // Punto de reunión a un lado del objetivo: cada escuadra llega por un sitio distinto.
                double side = (Index % 2 == 0) == Flanking ? 1.0 : -1.0;
                double rx = target.X - dx / distance * 30.0 - dy / distance * side * 28.0;
                double ry = target.Y - dy / distance * 30.0 + dx / distance * side * 28.0;
                if (world.Fine) OnTheWay(world, target, 41.0, ref rx, ref ry);
                SetRally(world, target.X, target.Y, rx, ry);
            }
        }

        /// <summary>Lo que puede apartarse del camino, andando, el punto donde se reúne una escuadra.</summary>
        public const double RallyDetour = 24.0;

        /// <summary>
        /// Entre calles, un punto a tantos metros en línea recta puede caer al fondo de otra calle: la escuadra entraba hasta
        /// allí y volvía sobre sus pasos. Si el punto pedido no queda a mano del camino al objetivo, se toma otro sobre él,
        /// a la misma distancia. Cada escuadra tiene su propia ruta, así que siguen llegando por sitios distintos.
        /// </summary>
        private void OnTheWay(World world, Sector target, double before, ref double x, ref double y)
        {
            Pathfinder guide = world.Guia;
            int start = world.NearestFree(CenterX, CenterY, mirror), goal = world.NearestFree(target.X, target.Y, mirror);
            int[] path = guide.Find(start, goal, mirror, 1 + Index * 31 + (Flanking ? 7 : 0));
            if (path.Length == 0) return;
            guide.Survey(world.NearestFree(Math.Max(8.0, Math.Min(world.Width - 8.0, x)), Math.Max(8.0, Math.Min(world.Height - 8.0, y)), mirror), RallyDetour / World.CellSize);
            double left = 0.0;
            int at = 0;
            for (int i = path.Length - 1; i >= 0; i--)
            {
                if (guide.Walk(path[i]) >= 0.0) return;
                if (i + 1 < path.Length)
                {
                    double dx = world.CellX(path[i]) - world.CellX(path[i + 1]), dy = world.CellY(path[i]) - world.CellY(path[i + 1]);
                    left += Math.Sqrt(dx * dx + dy * dy);
                }
                if (at == 0 && left >= before && !world.IsNarrow(path[i])) at = i;
            }
            x = world.CellX(path[at]);
            y = world.CellY(path[at]);
        }

        private void SetRally(World world, double frontX, double frontY, double x, double y)
        {
            int cell = world.NearestFree(Math.Max(8.0, Math.Min(world.Width - 8.0, x)), Math.Max(8.0, Math.Min(world.Height - 8.0, y)), mirror);
            RallyX = world.CellX(cell);
            RallyY = world.CellY(cell);
            AssignSlots(world, RallyX, RallyY, 17.0, 2, frontX, frontY, RallySlotX, RallySlotY, 0.0);
        }

        /// <summary>Metros que se procura dejar entre dos puestos de la misma escuadra: juntos, caen juntos.</summary>
        public const double SlotSpacing = 6.0;
        /// <summary>Lo que se adelanta fuera del sector la mitad de una escuadra que lo defiende.</summary>
        public const double OutpostReach = 8.0;

        /// <summary>Lo cerca que cae un punto de los puestos que ya tienen otras escuadras en ese mismo sitio.</summary>
        private double AlliedCrowd(double x, double y)
        {
            double crowd = 0.0;
            foreach (Squad q in Allies)
            {
                if (q == this || q.AliveCount == 0 || q.SectorIndex < 0) continue;
                bool gathering = !q.RallyReached || q.Following || q.Holding;
                double[] qx = gathering ? q.RallySlotX : q.SlotX;
                double[] qy = gathering ? q.RallySlotY : q.SlotY;
                for (int k = 0; k < qx.Length; k++)
                {
                    double dx = qx[k] - x;
                    double dy = qy[k] - y;
                    double apart = dx * dx + dy * dy;
                    if (apart < SlotSpacing * SlotSpacing) crowd += SlotSpacing - Math.Sqrt(apart);
                }
            }
            return crowd;
        }

        /// <summary>Reparte puestos alrededor de un punto, con preferencia por los que protegen del frente.</summary>
        private void AssignSlots(World world, double centerX, double centerY, double radius, int bestCover,
            double enemyX, double enemyY, double[] slotX, double[] slotY, double inner)
        {
            int[] taken = new int[Members.Length];
            // Las casillas útiles y su cobertura son las mismas para todos: se calculan una vez.
            int[] cells = new int[SlotSteps * SlotSteps];
            bool[] protects = new bool[cells.Length];
            double[] busy = new double[cells.Length];
            double ground = world.Ground(centerX, centerY);
            double toX = enemyX - centerX, toY = enemyY - centerY, toEnemy = Math.Max(0.01, Math.Sqrt(toX * toX + toY * toY));
            int usable = 0;
            // Un puesto al otro lado de las casas está cerca en el plano y lejísimos andando: no vale.
            if (world.Fine) world.Guia.Survey(world.NearestFree(centerX, centerY, mirror), 1.7 * radius / World.CellSize);
            for (int row = 0; row < SlotSteps; row++)
            {
                for (int column = 0; column < SlotSteps; column++)
                {
                    double ox = -SlotReach + column * World.CellSize;
                    double oy = -SlotReach + row * World.CellSize;
                    int cell = world.CellAt(centerX + ox * mirror, centerY + oy * mirror);
                    double x = world.CellX(cell);
                    double y = world.CellY(cell);
                    double rx = x - centerX;
                    double ry = y - centerY;
                    if (!world.IsFree(cell) || rx * rx + ry * ry > radius * radius) continue;
                    if (world.Fine && world.Guia.Walk(cell) < 0.0) continue;
                    cells[usable] = cell;
                    // Lo que vale o estorba el sitio en sí: nadie se aposta en una puerta, dentro de una casa solo sirve
                    // lo que deja ver fuera, y la altura ayuda.
                    double place = 3.0 * AlliedCrowd(x, y) - Math.Max(-3.0, Math.Min(3.0, 1.2 * (world.Ground(x, y) - ground)));
                    if (world.IsNarrow(cell)) place += 8.0;
                    if (world.InsideHouse(x, y)) place += world.LineOfSight(x, y, x + toX / toEnemy * 14.0, y + toY / toEnemy * 14.0) ? -3.0 : 8.0;
                    busy[usable] = place;
                    protects[usable] = world.IsCoverCell(cell) && world.CoverAgainst(x, y, enemyX, enemyY) >= bestCover;
                    usable++;
                }
            }
            for (int m = 0; m < Members.Length; m++)
            {
                // Los miembros se abren en abanico alrededor del centro.
                double spread = (m - (Members.Length - 1) / 2.0) * SlotSpacing + (Index % 3 - 1) * 6.0;
                double fx = enemyX - centerX;
                double fy = enemyY - centerY;
                double f = Math.Max(0.01, Math.Sqrt(fx * fx + fy * fy));
                // Al defender, la mitad se adelanta a los accesos y la otra mitad sostiene el sector por dentro.
                // El jefe y el sanitario, en el centro y algo más atrás.
                bool behind = Members[m].IsMedic || Members[m].Id == LeaderId;
                bool outpost = inner > 0.0 && m % 2 == 1 && !behind;
                double ahead = outpost ? inner + 4.0 : behind ? -2.0 : 3.0;
                double wantX = centerX + fx / f * ahead - fy / f * spread;
                double wantY = centerY + fy / f * ahead + fx / f * spread;
                int best = -1;
                double bestScore = -1e18;
                for (int i = 0; i < usable; i++)
                {
                    int cell = cells[i];
                    bool used = false;
                    double crowd = 0.0;
                    for (int k = 0; k < m; k++)
                    {
                        if (taken[k] == cell) used = true;
                        double kx = world.CellX(taken[k]) - world.CellX(cell);
                        double ky = world.CellY(taken[k]) - world.CellY(cell);
                        double apart = Math.Sqrt(kx * kx + ky * ky);
                        if (apart < SlotSpacing) crowd += SlotSpacing - apart;
                    }
                    if (used) continue;
                    if (inner > 0.0 && !outpost)
                    {
                        double ix = world.CellX(cell) - centerX;
                        double iy = world.CellY(cell) - centerY;
                        if (ix * ix + iy * iy > inner * inner) continue;
                    }
                    double ddx = world.CellX(cell) - wantX;
                    double ddy = world.CellY(cell) - wantY;
                    double score = -Math.Sqrt(ddx * ddx + ddy * ddy) - 4.0 * crowd - busy[i];
                    if (protects[i]) score += bestCover == 1 ? 6.0 : 14.0;
                    // Mejor una fachada o una esquina que el centro de la calle.
                    if (world.IsStreet(cell)) score -= 4.0;
                    if (score > bestScore)
                    {
                        bestScore = score;
                        best = cell;
                    }
                }
                if (best < 0) best = world.NearestFree(centerX, centerY, mirror);
                taken[m] = best;
                slotX[m] = world.CellX(best);
                slotY[m] = world.CellY(best);
            }
        }
    }
}
