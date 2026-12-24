using System;

namespace Frente.Core
{
    /// <summary>
    /// El especialista en armas pesadas y sus dos fusileros. Monta la ametralladora donde domina el terreno, dispara el
    /// mortero a lo que ven los suyos y recoge cuando ya no hace falta. El lanzallamas usa la conducta general con cuidado
    /// de no quemar a nadie de su bando. Como cualquier bot, solo sabe lo que ha visto o le han comunicado.
    /// </summary>
    public sealed partial class BotBrain
    {
        /// <summary>Con el arma pesada al hombro, la pistola se saca desde más lejos.</summary>
        public const double HeavySidearmRange = 32.0;
        /// <summary>Distancia al sector desde la que apoya cada arma en vez de entrar.</summary>
        public const double GunStandoff = 60.0;
        public const double MortarStandoff = 110.0;
        /// <summary>Más cerca que esto no se pone a montar nada.</summary>
        public const double DeployDanger = 20.0;
        /// <summary>Tiempo montado sin blancos antes de recoger para seguir a los suyos.</summary>
        public const int IdleGunTicks = 12 * Simulation.TicksPerSecond;
        /// <summary>Entre dos proyectiles de un bot: tiempo de corregir y de no gastar la reserva de golpe.</summary>
        public const int MortarPaceTicks = 5 * Simulation.TicksPerSecond;
        /// <summary>Un aviso tarda en llegar al mortero, y pasado un rato ya no vale.</summary>
        public const int ReportDelayTicks = 20;
        public const int ReportStaleTicks = 160;
        /// <summary>Compañeros más cerca que esto del punto de caída: no se dispara.</summary>
        public const double MortarSafety = 22.0;
        /// <summary>Los fusileros no se alejan más que esto de su especialista.</summary>
        public const double EscortReach = 9.0;

        /// <summary>Puesto del fusilero: a un lado y algo por delante del especialista. Falso si no hay a quién cubrir.</summary>
        private bool EscortGoal(Soldier me, Squad squad, World world, ref double goalX, ref double goalY)
        {
            Soldier gunner = squad.Members[0];
            if (me == gunner || !gunner.Alive || gunner.Riding >= 0 || gunner.Surrendered) return false;
            // El sitio que ya tenía vale mientras siga a su lado: si no, bailaría con cada paso del especialista.
            int held = me.Mind.GoalCell;
            if (held >= 0 && Distance(world.CellX(held), world.CellY(held), gunner.X, gunner.Y) < EscortReach)
            {
                goalX = world.CellX(held);
                goalY = world.CellY(held);
                return true;
            }
            double side = me.Member % 2 == 0 ? 4.5 : -4.5;
            double x = gunner.X + gunner.LookX * 2.5 - gunner.LookY * side;
            double y = gunner.Y + gunner.LookY * 2.5 + gunner.LookX * side;
            int cell = world.NearestFree(Math.Max(2.0, Math.Min(world.Width - 2.0, x)), Math.Max(2.0, Math.Min(world.Height - 2.0, y)), me.Side == 0 ? 1 : -1);
            goalX = world.CellX(cell);
            goalY = world.CellY(cell);
            return true;
        }

        /// <summary>
        /// La ametralladora que ve el sector y el mortero que lo tiene a tiro ya están en su sitio: apoyan desde ahí.
        /// </summary>
        private static bool Standoff(Soldier me, Squad squad, World world, ref double goalX, ref double goalY)
        {
            if (!me.Primary.NeedsDeploy || squad.SectorIndex < 0 || squad.Following || squad.Holding) return false;
            Sector s = world.Sectors[squad.SectorIndex];
            double d = Distance(me.X, me.Y, s.X, s.Y);
            bool there = me.Primary.Mortar
                ? d < MortarStandoff && d > Simulation.MortarMinRange + 8.0 && !world.Covered(me.X, me.Y)
                : d < GunStandoff && d > 12.0 && world.LineOfSight(me.X, me.Y, s.X, s.Y);
            if (!there) return false;
            goalX = me.X;
            goalY = me.Y;
            return true;
        }

        /// <summary>Lo propio de las armas que se montan. Verdadero si ya ha decidido qué hacer en este turno.</summary>
        private bool HeavyWork(Soldier me, BotView view, int seen, int threat, double threatDistance, double goalDistance, double arrival, bool standoff)
        {
            if (!me.Primary.NeedsDeploy) return false;
            if (Simulation.Planted(me)) return WorkGun(me, view, seen, threat, threatDistance, goalDistance, arrival, standoff);
            if (me.Slot != 0 || me.PrimaryDry || me.Mind.Shaken || me.Suppression > 0.7) return false;
            if (threat >= 0 && threatDistance < DeployDanger && view.Tick - me.Knowledge.Tick[threat] < 100) return false;
            World world = view.World;
            double x, y;
            if (me.Primary.Mortar)
            {
                if (world.Covered(me.X, me.Y) || seen >= 0 && threatDistance < Simulation.MortarMinRange) return false;
                bool called = MortarTarget(me, view, out x, out y);
                if (!called && !(standoff && !Settling(me, view))) return false;
                if (!called) FrontOf(me, view, threat, out x, out y);
            }
            else
            {
                bool useful = seen >= 0 && threatDistance <= me.Primary.Range && Clear(me, view.World, me.Knowledge.X[seen], me.Knowledge.Y[seen]);
                if (useful)
                {
                    x = me.Knowledge.X[seen];
                    y = me.Knowledge.Y[seen];
                }
                else
                {
                    if (seen >= 0 || (!standoff && goalDistance > arrival) || view.Squad.SectorIndex < 0 || Settling(me, view)) return false;
                    FrontOf(me, view, threat, out x, out y);
                    if (!Clear(me, world, x, y)) return false;
                }
            }
            LookAt(me, x, y);
            me.Mind.Reason = me.Primary.Mortar ? "monta el mortero" : "monta la ametralladora";
            // Parado y encarado: el arco de tiro queda fijo hacia donde mira al plantarla.
            if (me.Speed <= 0.3 && Facing(me, x, y) > 0.95)
            {
                me.Intent.Deploy = true;
                me.Mind.GunTick = view.Tick;
            }
            return true;
        }

        /// <summary>Acaba de recoger: antes de volver a montar por si acaso, se deja llevar por la orden que tenga.</summary>
        private static bool Settling(Soldier me, BotView view)
        {
            return view.Tick - me.Mind.GunTick < 4 * Simulation.TicksPerSecond;
        }

        private bool WorkGun(Soldier me, BotView view, int seen, int threat, double threatDistance, double goalDistance, double arrival, bool standoff)
        {
            BotMind mind = me.Mind;
            Intent intent = me.Intent;
            int tick = view.Tick;
            intent.Crouch = true;
            if (me.DeployUntil > 0)
            {
                intent.LookX = me.LookX;
                intent.LookY = me.LookY;
                if (!me.Deployed) mind.GunTick = tick;
                return true;
            }
            mind.Action = BotAction.Engage;
            if (me.Primary.Mortar)
            {
                double x, y;
                if (!me.PrimaryDry && (seen < 0 || threatDistance > Simulation.MortarMinRange) && MortarTarget(me, view, out x, out y))
                {
                    mind.GunTick = tick;
                    mind.Reason = "dispara el mortero donde avisan los suyos";
                    LookAt(me, x, y);
                    if (tick - me.LastShotTick < MortarPaceTicks) return true;
                    intent.HasTarget = true;
                    intent.TargetX = x;
                    intent.TargetY = y;
                    intent.Fire = true;
                    return true;
                }
            }
            else
            {
                int target = GunTarget(me, view);
                if (target >= 0)
                {
                    Knowledge know = me.Knowledge;
                    mind.GunTick = tick;
                    mind.Target = target;
                    mind.Reason = know.Visible[target] ? "dispara la ametralladora" : "barre la última posición conocida";
                    LookAt(me, know.X[target], know.Y[target]);
                    intent.Aim = true;
                    bool ready = !know.Visible[target] || tick - know.SeenSince[target] >= Reaction(me, view);
                    // Ráfagas de dos segundos y uno de pausa; a lo que ya no ve, ráfagas cortas.
                    bool burst = (tick + me.Id * 7) % 60 < (know.Visible[target] ? 40 : 14);
                    intent.Fire = ready && burst && Aimed(me, know.X[target], know.Y[target]) && !FriendInLine(me, view.Friends, know.X[target], know.Y[target]);
                    return true;
                }
            }
            bool overrun = threat >= 0 && threatDistance < DeployDanger && tick - me.Knowledge.Tick[threat] < 60;
            bool elsewhere = seen >= 0 && tick - mind.GunTick > 30;
            bool ordered = tick - mind.GunTick > IdleGunTicks && !standoff && goalDistance > arrival + 3.0;
            if (me.PrimaryDry || overrun || elsewhere || ordered)
            {
                intent.Deploy = true;
                mind.GunTick = tick;
                mind.Reason = me.PrimaryDry ? "recoge: no le queda munición" : overrun ? "recoge: los tiene encima" : elsewhere ? "recoge para cubrir otro lado" : "recoge para seguir a los suyos";
                return true;
            }
            mind.Action = BotAction.Hold;
            mind.Reason = me.Primary.Mortar ? "espera avisos junto al mortero" : "vigila con la ametralladora montada";
            intent.LookX = me.ArcX;
            intent.LookY = me.ArcY;
            if (seen < 0 && me.CanBandage && me.ReloadUntil == 0 && me.Suppression < 0.25) intent.Bandage = true;
            else intent.Reload = me.Rounds * 2 <= me.MagazineSize();
            return true;
        }

        /// <summary>El enemigo más cercano dentro del arco: antes quien ve que quien solo recuerda de hace poco.</summary>
        private static int GunTarget(Soldier me, BotView view)
        {
            Knowledge know = me.Knowledge;
            int best = -1;
            double nearest = 1e18;
            double cosine = Math.Cos((Simulation.GunArcDegrees - 1.0) * Math.PI / 180.0);
            for (int e = 0; e < know.Tick.Length; e++)
            {
                if (know.Tick[e] < 0 || (!know.Visible[e] && view.Tick - know.Tick[e] > 80)) continue;
                double d = Distance(me.X, me.Y, know.X[e], know.Y[e]);
                if (d < 1.0 || d > me.Primary.Range || ((know.X[e] - me.X) * me.ArcX + (know.Y[e] - me.Y) * me.ArcY) / d < cosine) continue;
                double cost = d + (know.Visible[e] ? 0.0 : 200.0) - (e == me.Mind.Target ? 10.0 : 0.0);
                if (cost >= nearest || !view.World.LineOfSight(me.X, me.Y, know.X[e], know.Y[e])) continue;
                nearest = cost;
                best = e;
            }
            return best;
        }

        /// <summary>
        /// Punto al que tirar: donde más enemigos han comunicado los suyos, a tiro y lejos de cualquier compañero.
        /// </summary>
        private static bool MortarTarget(Soldier me, BotView view, out double x, out double y)
        {
            x = y = 0.0;
            double best = 0.0;
            foreach (Soldier f in view.Friends)
            {
                if (!f.Alive) continue;
                Knowledge know = f.Knowledge;
                for (int e = 0; e < know.Tick.Length; e++)
                {
                    int age = view.Tick - know.Tick[e];
                    if (know.Tick[e] < 0 || know.Confidence[e] < 0.4 || age > ReportStaleTicks) continue;
                    if (know.Visible[e] && view.Tick - know.SeenSince[e] < ReportDelayTicks) continue;
                    double d = Distance(me.X, me.Y, know.X[e], know.Y[e]);
                    if (d < Simulation.MortarMinRange + 2.0 || d > Simulation.MortarMaxRange - 2.0) continue;
                    double worth = 1.0 - age / (2.0 * ReportStaleTicks);
                    for (int o = 0; o < know.Tick.Length; o++)
                    {
                        if (o != e && know.Tick[o] >= 0 && view.Tick - know.Tick[o] <= ReportStaleTicks && Distance(know.X[e], know.Y[e], know.X[o], know.Y[o]) < Grenade.ShellRadius) worth += 0.6;
                    }
                    if (worth <= best || FriendNear(view.Friends, know.X[e], know.Y[e])) continue;
                    best = worth;
                    x = know.X[e];
                    y = know.Y[e];
                }
            }
            return best > 0.0;
        }

        private static bool FriendNear(Soldier[] friends, double x, double y)
        {
            foreach (Soldier f in friends) if (f.Alive && Distance(f.X, f.Y, x, y) < MortarSafety) return true;
            return false;
        }

        /// <summary>Hacia dónde vigilar sin blanco: la última amenaza, el sector por tomar o el lado enemigo.</summary>
        private static void FrontOf(Soldier me, BotView view, int threat, out double x, out double y)
        {
            x = view.World.BaseX[1 - me.Side];
            y = me.Y;
            if (threat >= 0)
            {
                x = me.Knowledge.X[threat];
                y = me.Knowledge.Y[threat];
            }
            else if (view.Squad.SectorIndex >= 0)
            {
                Sector s = view.World.Sectors[view.Squad.SectorIndex];
                if (s.Owner == me.Side || Distance(me.X, me.Y, s.X, s.Y) < 5.0) return;
                x = s.X;
                y = s.Y;
            }
        }

        /// <summary>Tiene al menos quince metros despejados en esa dirección: contra una pared no se monta.</summary>
        private static bool Clear(Soldier me, World world, double x, double y)
        {
            double d = Distance(me.X, me.Y, x, y);
            return d > 0.5 && world.Reach(me.X, me.Y, (x - me.X) / d, (y - me.Y) / d, 15.0) >= Math.Min(14.5, d);
        }

        private static double Facing(Soldier me, double x, double y)
        {
            double d = Distance(me.X, me.Y, x, y);
            return d < 0.5 ? 1.0 : ((x - me.X) * me.LookX + (y - me.Y) * me.LookY) / d;
        }

        /// <summary>Un compañero dentro del chorro, que se abre con la distancia y prende el suelo donde acaba.</summary>
        private static bool FriendInFlame(Soldier me, Soldier[] friends)
        {
            foreach (Soldier f in friends)
            {
                if (f == me || !f.Alive || f.Riding >= 0) continue;
                double along = (f.X - me.X) * me.LookX + (f.Y - me.Y) * me.LookY;
                if (along < 0.0 || along > Simulation.FlameReach + 2.0) continue;
                if (Math.Abs((f.X - me.X) * me.LookY - (f.Y - me.Y) * me.LookX) < 1.4 + along * 0.12) return true;
            }
            return false;
        }
    }
}
