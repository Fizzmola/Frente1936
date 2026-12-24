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
        private bool gathering;
        private bool assaulting;
        private int phaseTick;
        private int consolidateUntil;
        private const int PressureTicks = 1500;
        private const int AssaultTicks = 2000;
        /// <summary>Plan actual: presión repartida en vez de asalto general.</summary>
        private bool pressing;
        private int planTick = -1;
        private int planOwned;
        /// <summary>Asaltos fallidos seguidos contra cada sector y por la última dirección usada.</summary>
        private readonly int[] failures;
        private int lastApproach;
        private double approachAngle;
        private double approachDistance = 82.0;
        private int failedApproach;
        /// <summary>Sectores a los que se va de expedición: no tienen ningún otro a menos de RemoteDistance.</summary>
        private readonly bool[] remote;
        /// <summary>Hay pueblos lejanos y gente bastante para tener siempre una escuadra dedicada a ellos.</summary>
        private readonly bool expeditions;
        public const double RemoteDistance = 800.0;
        /// <summary>Le toca atacar por reglamento: no le basta con conservar lo que tiene.</summary>
        private bool attacker;

        public void SetAttacker()
        {
            attacker = true;
            // Con varias escuadras, quien ataca por reglamento empieza presionando en todo el frente.
            pressing = Squads.Length > 2;
        }

        public Commander(World world, int side, Squad[] squads, int population)
        {
            this.world = world;
            Side = side;
            Squads = squads;
            foreach (Squad q in squads) q.Allies = squads;
            failures = new int[world.Sectors.Length];
            remote = new bool[world.Sectors.Length];
            for (int i = 0; i < remote.Length && remote.Length > 1; i++)
            {
                remote[i] = true;
                for (int k = 0; k < remote.Length; k++)
                {
                    double dx = world.Sectors[i].X - world.Sectors[k].X, dy = world.Sectors[i].Y - world.Sectors[k].Y;
                    if (k != i && dx * dx + dy * dy < RemoteDistance * RemoteDistance) remote[i] = false;
                }
            }
            expeditions = squads.Length > 2 && Array.IndexOf(remote, true) >= 0 && Array.IndexOf(remote, false) >= 0;
            contactX = new double[population];
            contactY = new double[population];
            contactTick = new int[population];
            homeEnemyX = side == 0 ? world.Width : 0.0;
            homeEnemyY = world.BaseMiddle(1 - side);
        }

        public void Sync(StateCodec c)
        {
            c.Reals(contactX);
            c.Reals(contactY);
            c.Wholes(contactTick);
            mainTarget = c.Whole(mainTarget);
            lastApproach = c.Whole(lastApproach);
            approachAngle = c.Real(approachAngle);
            approachDistance = c.Real(approachDistance);
            failedApproach = c.Whole(failedApproach);
            c.Wholes(failures);
            attacker = c.Flag(attacker);
            gathering = c.Flag(gathering);
            assaulting = c.Flag(assaulting);
            phaseTick = c.Whole(phaseTick);
            consolidateUntil = c.Whole(consolidateUntil);
            pressing = c.Flag(pressing);
            planTick = c.Whole(planTick);
            planOwned = c.Whole(planOwned);
            if (c.FormatVersion < 23) return;
            expeditionTicks = c.Whole(expeditionTicks);
            keptSince = c.Whole(keptSince);
        }

        public void Plan(int tick)
        {
            CollectReports(tick);
            int mine = 0;
            int theirs = 0;
            foreach (Sector s in world.Sectors)
            {
                if (!s.Active) continue;
                if (s.Owner == Side) mine++;
                else if (s.Owner >= 0) theirs++;
            }
            // Quien debe tomar terreno concentra un asalto y deja lo justo guardando lo suyo.
            bool mustAttack = theirs > mine || (attacker && theirs > 0);
            AdaptPlan(mustAttack, mine, tick);
            DirectAssault(mustAttack && !pressing, mine, tick);
            Distribute(tick);
        }

        /// <summary>
        /// Dos formas de atacar: presión repartida y continua, o asalto general concentrado.
        /// Ninguna es mejor siempre. Si la actual no gana terreno en un tiempo, prueba la otra.
        /// </summary>
        private void AdaptPlan(bool mustAttack, int owned, int tick)
        {
            if (!mustAttack || owned > planOwned || planTick < 0)
            {
                // Sin necesidad de atacar, o el plan funciona: se mantiene.
                planTick = tick;
                planOwned = owned;
                return;
            }
            planOwned = Math.Min(planOwned, owned);
            if (gathering || tick - planTick < (pressing ? PressureTicks : AssaultTicks)) return;
            pressing = !pressing;
            planTick = tick;
        }

        /// <summary>De expedición en un pueblo lejano: no se la llama para el asalto de otro sitio, que tardaría media batalla en volver.</summary>
        private bool Away(Squad q) { return q.SectorIndex >= 0 && remote[q.SectorIndex]; }

        /// <summary>
        /// Una escuadra por bando se ocupa de los pueblos lejanos. Empieza por el que tiene más a mano que el enemigo, así
        /// los dos bandos no salen siempre hacia el mismo; después va al que no sea suyo y le pille más cerca, y cuando los
        /// tiene todos se queda en el último. Las demás pelean donde están las otras banderas.
        /// </summary>
        private void Expedition(int tick)
        {
            Squad gone = null;
            foreach (Squad q in Squads)
                if (!q.Heavy && Away(q) && tick >= q.PlayerUntil && (gone == null || q.AliveCount > gone.AliveCount)) gone = q;
            if (gone != null && world.Sectors[gone.SectorIndex].Owner != Side && (gone.Regrouping || tick - gone.OrderTick < expeditionTicks)) return;
            // El pueblo recién tomado se guarda un rato antes de salir hacia el siguiente.
            if (gone == null || world.Sectors[gone.SectorIndex].Owner != Side) keptSince = -1;
            else if (keptSince < 0) keptSince = tick;
            if (keptSince >= 0 && tick - keptSince < KeepTicks) return;
            Squad chosen = null;
            int target = -1;
            double best = 1e18;
            foreach (Squad q in Squads)
            {
                if (gone != null ? q != gone : q.Heavy || tick < q.PlayerUntil || q.AliveCount == 0) continue;
                for (int i = 0; i < remote.Length; i++)
                {
                    if (!remote[i] || !world.Sectors[i].Active || world.Sectors[i].Owner == Side) continue;
                    double dx = world.Sectors[i].X - q.CenterX, dy = world.Sectors[i].Y - q.CenterY;
                    double d = Math.Sqrt(dx * dx + dy * dy);
                    // Al salir de la base cuenta la ventaja sobre el enemigo.
                    if (gone == null) d = 1e4 + FromBase(Side, i) - FromBase(1 - Side, i) + 0.01 * d;
                    // Lo que ya se ha intentado sin éxito se deja para después.
                    if (i == q.SectorIndex) d += 1e5;
                    if (d >= best) continue;
                    best = d;
                    chosen = q;
                    target = i;
                }
            }
            if (chosen == null || target == chosen.SectorIndex) return;
            chosen.Garrison = false;
            chosen.Committed = false;
            chosen.Coordinated = false;
            double wayX = world.Sectors[target].X - chosen.CenterX, wayY = world.Sectors[target].Y - chosen.CenterY;
            // Tiempo de llegar andando sin prisa y de pelear allí antes de darlo por perdido.
            expeditionTicks = 6000 + (int)(Math.Sqrt(wayX * wayX + wayY * wayY) / 1.5 * Simulation.TicksPerSecond);
            chosen.Order(world, target, tick, ThreatX(target), ThreatY(target));
        }

        private int expeditionTicks, keptSince = -1;
        private const int KeepTicks = 240 * Simulation.TicksPerSecond;

        private double FromBase(int side, int sector)
        {
            double dx = world.Sectors[sector].X - world.BaseX[side], dy = world.Sectors[sector].Y - (world.Top(side) + world.Bottom(side)) / 2.0;
            return Math.Sqrt(dx * dx + dy * dy);
        }

        /// <summary>Reparte las escuadras que no participan en un asalto general.</summary>
        private void Distribute(int tick)
        {
            bool assault = gathering || assaulting;
            if (expeditions) Expedition(tick);
            int[] assigned = new int[world.Sectors.Length];
            bool[] placed = new bool[Squads.Length];
            Squad support = null;
            for (int k = 0; k < Squads.Length; k++)
            {
                Squad q = Squads[k];
                // Las que siguen órdenes del jugador no entran en el reparto.
                placed[k] = tick < q.PlayerUntil || (expeditions ? Away(q) || assault && !q.Garrison : assault && !q.Garrison && !Away(q));
                // Las armas pesadas no van por su cuenta: apoyan a otra escuadra, y eso se decide al final.
                if (q.Heavy && !placed[k] && Squads.Length > 1)
                {
                    placed[k] = true;
                    support = q;
                }
                if (placed[k]) continue;
                bool attacking = q.SectorIndex >= 0 && world.Sectors[q.SectorIndex].Owner != Side;
                if (attacking && !(assault && Away(q)) && !q.Regrouping && (q.LossesSinceOrder >= q.Members.Length || tick - q.OrderTick > 1600))
                {
                    // El plan no funciona: descarta ese sector un tiempo y cambia de flanco.
                    q.AvoidSector = q.SectorIndex;
                    q.AvoidUntil = tick + 700;
                    q.Flanking = !q.Flanking;
                    q.SectorIndex = -1;
                }
            }
            // El valor de cada pareja no cambia durante el reparto; solo lo que ya se ha asignado.
            double[] values = new double[Squads.Length * world.Sectors.Length];
            for (int k = 0; k < Squads.Length; k++)
            {
                if (placed[k] || Squads[k].AliveCount == 0) continue;
                for (int i = 0; i < world.Sectors.Length; i++) values[k * world.Sectors.Length + i] = Value(Squads[k], i, tick);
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
                        // Durante un asalto, la guarnición no sale de lo propio.
                        if (assault && world.Sectors[i].Owner != Side && !(Away(Squads[k]) && i == Squads[k].SectorIndex)) continue;
                        // A un pueblo lejano va una escuadra; el grueso se queda donde está el combate.
                        if (remote[i] && (expeditions || !assault && assigned[i] > 0)) continue;
                        double score = values[k * world.Sectors.Length + i] - assigned[i] * 0.4;
                        if (score > bestScore)
                        {
                            bestScore = score;
                            bestSquad = k;
                            bestSector = i;
                        }
                    }
                }
                if (bestSquad < 0) break;
                placed[bestSquad] = true;
                assigned[bestSector]++;
                Squad chosen = Squads[bestSquad];
                if (bestSector != chosen.SectorIndex) chosen.Order(world, bestSector, tick, ThreatX(bestSector), ThreatY(bestSector));
            }
            if (support != null && support.AliveCount > 0) Back(support, tick);
        }

        /// <summary>Lo que dura un encargo de las armas pesadas: montar, disparar un rato y recoger lleva su tiempo.</summary>
        public const int BackTicks = 40 * Simulation.TicksPerSecond;

        /// <summary>La escuadra de armas pesadas va donde va la escuadra más cercana, primero a los sectores por tomar.</summary>
        private void Back(Squad q, int tick)
        {
            if (q.SectorIndex >= 0 && world.Sectors[q.SectorIndex].Active && tick - q.OrderTick < BackTicks) return;
            int chosen = -1;
            double best = 1e18;
            foreach (Squad other in Squads)
            {
                if (other == q || other.AliveCount == 0 || other.SectorIndex < 0 || !world.Sectors[other.SectorIndex].Active || expeditions && remote[other.SectorIndex]) continue;
                Sector s = world.Sectors[other.SectorIndex];
                double dx = s.X - q.CenterX, dy = s.Y - q.CenterY;
                double cost = Math.Sqrt(dx * dx + dy * dy) + (s.Owner == Side && KnownNear(s.X, s.Y, 60.0) == 0 ? 120.0 : 0.0)
                    - (other.SectorIndex == q.SectorIndex ? 40.0 : 0.0);
                if (cost >= best) continue;
                best = cost;
                chosen = other.SectorIndex;
            }
            if (chosen < 0 || chosen == q.SectorIndex) return;
            q.Order(world, chosen, tick, ThreatX(chosen), ThreatY(chosen));
        }

        /// <summary>
        /// Objetivo del asalto: pocos defensores conocidos, cerca y sin fracasos recientes.
        /// Después elige por dónde llegar.
        /// </summary>
        private void ChooseTarget(int tick)
        {
            mainTarget = -1;
            double best = 1e18;
            for (int n = 0; n < world.Sectors.Length; n++)
            {
                int i = Side == 0 ? n : world.Sectors.Length - 1 - n;
                if (world.Sectors[i].Owner == Side || !world.Sectors[i].Active || expeditions && remote[i]) continue;
                double cost = KnownNear(world.Sectors[i].X, world.Sectors[i].Y, 60.0) + failures[i] * 2.0;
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
            if (mainTarget >= 0) ChooseApproach(mainTarget);
        }

        /// <summary>
        /// De frente, por un flanco o desde un sector propio cercano. Evita contactos conocidos
        /// y la dirección que ya falló.
        /// </summary>
        private void ChooseApproach(int index)
        {
            Sector target = world.Sectors[index];
            double forward = Side == 0 ? -1.0 : 1.0;
            double best = 1e18;
            int chosen = 0;
            for (int option = 0; option < 3; option++)
            {
                double cost = ApproachCost(target, option == 0 ? 0.0 : option == 1 ? 0.5 : -0.5, 82.0, option);
                if (cost >= best) continue;
                best = cost;
                chosen = option;
                approachAngle = option == 0 ? 0.0 : option == 1 ? 0.5 : -0.5;
                approachDistance = 82.0;
            }
            for (int n = 0; n < world.Sectors.Length; n++)
            {
                int i = Side == 0 ? n : world.Sectors.Length - 1 - n;
                Sector own = world.Sectors[i];
                if (i == index || own.Owner != Side) continue;
                double dx = (own.X - target.X) * forward;
                double dy = (own.Y - target.Y) * forward;
                double d = Math.Sqrt(dx * dx + dy * dy);
                // Solo si no obliga a rodear el objetivo por detrás.
                if (d > 100.0 || dx < -0.3 * d) continue;
                double angle = Math.Atan2(dy, dx);
                double reach = Math.Max(58.0, d);
                double cost = ApproachCost(target, angle, reach, 3 + i) - 2.5;
                if (cost >= best) continue;
                best = cost;
                chosen = 3 + i;
                approachAngle = angle;
                approachDistance = reach;
            }
            if (chosen != lastApproach) failedApproach = 0;
            lastApproach = chosen;
        }

        private double ApproachCost(Sector target, double angle, double distance, int option)
        {
            double forward = Side == 0 ? -1.0 : 1.0;
            double x = target.X + Math.Cos(angle) * forward * distance;
            double y = target.Y + Math.Sin(angle) * forward * distance;
            // Una línea de partida fuera del mapa no sirve.
            double outside = Math.Max(0.0, Math.Max(12.0 - y, y - world.Height + 12.0)) + Math.Max(0.0, Math.Max(8.0 - x, x - world.Width + 8.0));
            return KnownNear(x, y, 45.0) + outside * 0.3 + (option == 0 ? 0.0 : 2.5) + (option == lastApproach ? failedApproach * 1.2 : 0.0);
        }

        /// <summary>
        /// Alterna reunión y asalto general. Atacar por goteo contra quien se defiende solo
        /// regala bajas: se sale cuando hay gente suficiente y se para cuando ya no la hay.
        /// </summary>
        private void DirectAssault(bool mustAttack, int owned, int tick)
        {
            if (!mustAttack || Squads.Length < 2)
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
                reinforcements = q.ReinforcementsLeft;
                if (!InForce(q, tick)) continue;
                alive += q.AliveCount;
                total += q.Members.Length;
                if (q.AtRally && q.AliveCount > 0) ready += q.AliveCount;
            }
            bool won = mainTarget >= 0 && world.Sectors[mainTarget].Owner == Side;
            if (assaulting && won)
            {
                // Objetivo tomado: primero se defiende lo ganado; el siguiente asalto, después.
                assaulting = false;
                consolidateUntil = tick + 900;
                failures[mainTarget] = 0;
                failedApproach = 0;
                mainTarget = -1;
                foreach (Squad q in Squads)
                {
                    if (InForce(q, tick)) q.Committed = false;
                }
            }
            if (!assaulting && !gathering && tick < consolidateUntil) return;
            if (assaulting)
            {
                bool spent = alive * 100 < total * 40 || tick - phaseTick > 1300;
                if (!spent || !reinforcements) return;
                assaulting = false;
                failures[mainTarget]++;
                failedApproach++;
            }
            if (!gathering)
            {
                gathering = true;
                phaseTick = tick;
                ChooseTarget(tick);
                if (mainTarget < 0)
                {
                    gathering = false;
                    return;
                }
                ChooseGarrison(owned, tick);
                int force = 0;
                foreach (Squad q in Squads)
                {
                    if (InForce(q, tick)) force++;
                }
                int k = 0;
                foreach (Squad q in Squads)
                {
                    if (tick < q.PlayerUntil || Away(q)) continue;
                    q.Committed = false;
                    q.Coordinated = !q.Garrison;
                    if (q.Garrison) continue;
                    q.Regrouping = false;
                    double place = force == 1 ? 0.0 : 2.0 * k / (force - 1) - 1.0;
                    q.LinePosition = place;
                    q.ApproachAngle = approachAngle;
                    q.ApproachDistance = approachDistance;
                    q.Order(world, mainTarget, tick, ThreatX(mainTarget), ThreatY(mainTarget));
                    k++;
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

        /// <summary>Una escuadra por sector propio, la más cercana, sin pasar de un tercio de la fuerza.</summary>
        private void ChooseGarrison(int owned, int tick)
        {
            foreach (Squad q in Squads) q.Garrison = false;
            int left = Math.Min(owned, Squads.Length / 3);
            for (int n = 0; n < world.Sectors.Length && left > 0; n++)
            {
                Sector s = world.Sectors[Side == 0 ? n : world.Sectors.Length - 1 - n];
                if (!s.Active || s.Owner != Side) continue;
                Squad nearest = null;
                double best = 1e18;
                foreach (Squad q in Squads)
                {
                    if (!InForce(q, tick) || q.AliveCount == 0) continue;
                    double dx = s.X - q.CenterX;
                    double dy = s.Y - q.CenterY;
                    if (dx * dx + dy * dy >= best) continue;
                    best = dx * dx + dy * dy;
                    nearest = q;
                }
                if (nearest == null) return;
                nearest.Garrison = true;
                nearest.SectorIndex = -1;
                left--;
            }
        }

        private bool InForce(Squad q, int tick)
        {
            return !q.Garrison && tick >= q.PlayerUntil && !Away(q);
        }

        private void Release(int tick, bool assault)
        {
            foreach (Squad q in Squads)
            {
                if (tick < q.PlayerUntil || Away(q)) continue;
                q.Coordinated = false;
                if (!assault) q.Garrison = false;
                if (q.Garrison) continue;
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

        private int KnownNear(double x, double y, double range)
        {
            int count = 0;
            for (int e = 0; e < contactTick.Length; e++)
            {
                if (contactTick[e] < 0) continue;
                double dx = contactX[e] - x;
                double dy = contactY[e] - y;
                if (dx * dx + dy * dy < range * range) count++;
            }
            return count;
        }

        /// <summary>Lo que se mantiene una orden de ataque aunque aparezca otra algo mejor.</summary>
        public const int LoyalTicks = 60 * Simulation.TicksPerSecond;

        private double Value(Squad q, int index, int tick)
        {
            Sector s = world.Sectors[index];
            if (!s.Active) return -10.0;
            int known = KnownNear(s.X, s.Y, 40.0);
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
            // Lo lejos que está algo depende del mapa: con 320 m fijos, en uno grande nadie salía a atacar.
            value -= Math.Sqrt(dx * dx + dy * dy) / Math.Max(320.0, world.Width * 1.4);
            if (index == q.SectorIndex)
            {
                value += 0.2;
                // En un pueblo grande, una orden recién dada se cumple: cambiarla a mitad de calle hacía dar media vuelta.
                if (world.Fine && s.Owner != Side && tick - q.OrderTick < LoyalTicks) value += 0.4;
            }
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
