using System;

namespace Frente.Core
{
    /// <summary>
    /// Autoametralladora ligera: conductor, tirador en la torreta y un pasajero. Las balas suprimen poco y apenas la
    /// arañan; la paran las granadas y el mortero. El Ingeniero la repara y, destruida, otra sale de la base al cabo de un
    /// rato. Cifras de equilibrio del juego: no describen ningún vehículo real.
    /// </summary>
    public sealed partial class Simulation
    {
        public const int ArmorDriver = 0;
        public const int ArmorGunner = 1;
        public const int ArmorBelt = 80;
        public const int ArmorReload = 5 * TicksPerSecond;
        public const int ArmorReturn = 100 * TicksPerSecond;
        /// <summary>Lo que quita a la chapa un tiro de fusil; las armas flojas, nada.</summary>
        public const double ArmorScratch = 0.35;
        /// <summary>Lo que repara un Ingeniero por paso: entera en 20 s.</summary>
        public const double ArmorRepair = 0.25;
        public const double ArmorRepairReach = 1.6;
        /// <summary>Por debajo de esto los bots la retiran.</summary>
        public const double ArmorRetreat = 35.0;

        /// <summary>El arma de la torreta. Solo la lleva puesta quien va en ese asiento.</summary>
        public static readonly Weapon TurretGun = new Weapon("Ametralladora de torreta", ArmorBelt, ArmorReload, 3, 0.022, 34.0, 60.0, 150.0)
            .Handling(0.5, 0.5, 0.5, 0.85, 0.2).Auto(480.0).Shown("ametralladora_cinta");

        /// <summary>La autoametralladora que lleva dentro a este soldado, o null.</summary>
        public Vehicle ArmorOf(Soldier s)
        {
            return s.Riding >= 0 && World.Vehicles[s.Riding].Armored ? World.Vehicles[s.Riding] : null;
        }

        public bool Gunning(Soldier s)
        {
            return s.Alive && s.Seat == ArmorGunner && ArmorOf(s) != null;
        }

        /// <summary>Bot apartado para tripularla: no sigue las órdenes de su escuadra mientras tanto.</summary>
        private bool Crewing(Soldier s)
        {
            foreach (Vehicle v in World.Vehicles)
                if (v.Armored && (v.CrewDriver == s.Id || v.CrewGunner == s.Id)) return true;
            return false;
        }

        private void FireTurret(Soldier s, Vehicle v)
        {
            if (v.ReloadUntil > 0)
            {
                if (Tick < v.ReloadUntil) return;
                v.ReloadUntil = 0;
                v.Belt = ArmorBelt;
            }
            if (v.Belt <= 0 || s.Intent.Reload && v.Belt < ArmorBelt)
            {
                v.ReloadUntil = Tick + ArmorReload;
                s.Intent.Reload = false;
                return;
            }
            if (!s.Intent.Fire || Tick < s.NextShotTick) return;
            // El tirador dispara con el arma de la torreta sin tocar los cartuchos de la suya.
            int own = s.Rounds;
            s.Steady = 1.0;
            s.Mounted = TurretGun;
            Shoot(s);
            s.Mounted = null;
            s.Rounds = own;
            v.Belt--;
        }

        /// <summary>Un tiro da en la chapa antes que en nadie de detrás.</summary>
        private Vehicle Shielded(Soldier shooter, double ux, double uy, ref double nearest)
        {
            Vehicle hit = null;
            foreach (Vehicle v in World.Vehicles)
            {
                if (!v.Armored || v.Id == shooter.Riding) continue;
                double dx = v.X - shooter.EyeX, dy = v.Y - shooter.EyeY;
                double along = dx * ux + dy * uy;
                if (along < 0.0 || along > nearest + Vehicle.Length) continue;
                // Se entra en la caja girada por el lado más cercano.
                double fx = v.ForwardX, fy = v.ForwardY;
                double ox = -(dx * fx + dy * fy), oy = -(-dx * fy + dy * fx);
                double rx = ux * fx + uy * fy, ry = -ux * fy + uy * fx;
                double near = 0.0, far = nearest;
                if (!Slab(ox, rx, Vehicle.Length / 2.0, ref near, ref far) || !Slab(oy, ry, Vehicle.Width / 2.0, ref near, ref far)) continue;
                if (near >= nearest || !World.LineOfSight(shooter.EyeX, shooter.EyeY, v.X, v.Y)) continue;
                nearest = near;
                hit = v;
            }
            return hit;
        }

        private static bool Slab(double o, double r, double half, ref double near, ref double far)
        {
            if (Math.Abs(r) < 1e-9) return Math.Abs(o) <= half;
            double a = (-half - o) / r, b = (half - o) / r;
            near = Math.Max(near, Math.Min(a, b));
            far = Math.Min(far, Math.Max(a, b));
            return near <= far;
        }

        private void Batter(Vehicle v, double damage, int by)
        {
            if (v.Wrecked || damage <= 0.0) return;
            v.Health -= damage;
            if (v.Health > 0.0) return;
            v.Health = 0.0;
            v.WreckTick = Tick;
            v.Speed = 0.0;
            v.CrewDriver = v.CrewGunner = -1;
            Metrics.ArmorLost++;
            Events.Add(new GameEvent(Tick, GameEvent.ArmorDestroyed, by, v.Id, v.X, v.Y));
            for (int i = 0; i < Vehicle.SeatCount; i++)
            {
                if (v.Seats[i] < 0) continue;
                Soldier s = Soldiers[v.Seats[i]];
                double[] p = ExitPoint(s);
                Vacate(s);
                if (p != null)
                {
                    s.X = p[0];
                    s.Y = p[1];
                }
                // Sale malherido, no siempre muerto.
                s.PendingDamage += p == null ? 200.0 : 70.0;
                s.PendingFrom = by;
            }
        }

        private void BlastArmor(Grenade g)
        {
            foreach (Vehicle v in World.Vehicles)
            {
                if (!v.Armored || v.Wrecked) continue;
                double d = v.DistanceTo(g.X, g.Y);
                double reach = g.Shell ? 4.0 : 2.5;
                if (d >= reach) continue;
                Batter(v, (g.Shell ? 90.0 : 45.0) * (1.0 - 0.7 * d / reach), g.Owner);
            }
        }

        /// <summary>Autoametralladora propia, dañada y al alcance de este Ingeniero.</summary>
        public Vehicle ArmorToRepair(Soldier s)
        {
            if (!s.Alive || s.Kind != Arsenal.Engineer || s.Riding >= 0) return null;
            foreach (Vehicle v in World.Vehicles)
                if (v.Armored && !v.Wrecked && v.Side == s.Side && v.Health < Vehicle.FullHealth && Math.Abs(v.Speed) < 0.1 && v.DistanceTo(s.X, s.Y) < ArmorRepairReach) return v;
            return null;
        }

        private void UpdateArmor()
        {
            foreach (Vehicle v in World.Vehicles)
            {
                if (!v.Armored) continue;
                if (v.Wrecked)
                {
                    if (Tick - v.WreckTick >= ArmorReturn && HomeFree(v)) v.Restore();
                    continue;
                }
                Crew(v);
            }
        }

        private bool HomeFree(Vehicle v)
        {
            foreach (Soldier s in Soldiers) if (s.Alive && Distance(s.X, s.Y, v.HomeX, v.HomeY) < 5.0) return false;
            foreach (Vehicle o in World.Vehicles) if (o != v && Distance(o.X, o.Y, v.HomeX, v.HomeY) < 8.0) return false;
            return true;
        }

        private static bool Bot(Soldier s) { return s.Alive && !s.Surrendered && s.ControllerId == Soldier.AiController; }

        /// <summary>Dos bots cercanos la tripulan si nadie la usa. Si un jugador conduce, el bot tirador sigue con él.</summary>
        private void Crew(Vehicle v)
        {
            bool playerDrives = v.Driver >= 0 && Soldiers[v.Driver].ControllerId != Soldier.AiController;
            v.CrewDriver = Keep(v, v.CrewDriver, ArmorDriver);
            v.CrewGunner = Keep(v, v.CrewGunner, ArmorGunner);
            if (playerDrives) v.CrewDriver = -1;
            if (Tick % 40 == v.Id % 40 && Math.Abs(v.Speed) < 0.5)
            {
                if (v.CrewDriver < 0 && v.Driver < 0) v.CrewDriver = Nearest(v);
                if (v.CrewGunner < 0 && v.Seats[ArmorGunner] < 0) v.CrewGunner = Nearest(v);
            }
            Soldier driver = v.CrewDriver >= 0 ? Soldiers[v.CrewDriver] : null, gunner = v.CrewGunner >= 0 ? Soldiers[v.CrewGunner] : null;
            if (driver != null && driver.Riding != v.Id) Fetch(driver, v);
            if (gunner != null && gunner.Riding != v.Id)
            {
                // Los asientos se llenan por orden: el tirador sube cuando el volante está ocupado.
                Fetch(gunner, v);
                if (v.Driver < 0) gunner.Intent.Use = false;
            }
            if (gunner != null && Gunning(gunner)) Aim(gunner, v);
            if (driver != null && driver.Riding == v.Id && driver.Seat == ArmorDriver) Patrol(driver, gunner, v);
        }

        private int Keep(Vehicle v, int id, int seat)
        {
            if (id < 0) return -1;
            Soldier s = Soldiers[id];
            if (!Bot(s) || v.Seats[seat] >= 0 && v.Seats[seat] != id) return -1;
            if (s.Riding != v.Id && Distance(s.X, s.Y, v.X, v.Y) > 70.0) return -1;
            return id;
        }

        private int Nearest(Vehicle v)
        {
            int best = -1;
            double least = 40.0;
            foreach (Soldier s in Soldiers)
            {
                if (s.Side != v.Side || !Bot(s) || s.Riding >= 0 || s.Role == Role.Leader || s.IsMedic || s.Kind == Arsenal.Engineer || Crewing(s)) continue;
                if (SquadOf(s).TruckPhase != NoTransport || SquadOf(s).Following) continue;
                double d = Distance(s.X, s.Y, v.X, v.Y);
                if (d >= least) continue;
                least = d;
                best = s.Id;
            }
            return best;
        }

        private void Fetch(Soldier s, Vehicle v)
        {
            if (v.DistanceTo(s.X, s.Y) <= Vehicle.EnterReach - 0.2 && Math.Abs(v.Speed) < 1.0)
            {
                s.Intent.Stop();
                s.Intent.Use = true;
                s.Mind.Reason = "sube al blindado";
                return;
            }
            if ((Tick + s.Phase) % DecisionTicks != 0) return;
            double side = s.Id % 2 == 0 ? 1.0 : -1.0, reach = Vehicle.Width / 2.0 + 1.0;
            brain.TravelTo(s, World, v.X - v.ForwardY * side * reach, v.Y + v.ForwardX * side * reach, true, Tick);
            s.Mind.Reason = "va al blindado";
        }

        /// <summary>La torreta solo tira a quien el tirador ve de verdad, a ráfagas y girando a su paso.</summary>
        private void Aim(Soldier s, Vehicle v)
        {
            s.Intent.Stop();
            s.Mind.Reason = "vigila desde la torreta";
            int target = -1;
            double nearest = TurretGun.Range;
            for (int i = 0; i < Soldiers.Length; i++)
            {
                Soldier t = Soldiers[i];
                if (t.Side == s.Side || !t.Alive || t.Surrendered || !s.Knowledge.Visible[i] || ArmorOf(t) != null) continue;
                double d = Distance(s.X, s.Y, t.X, t.Y);
                if (d >= nearest) continue;
                nearest = d;
                target = i;
            }
            double lx = v.ForwardX, ly = v.ForwardY;
            if (target >= 0)
            {
                Soldier t = Soldiers[target];
                lx = (t.X - s.X) / Math.Max(0.1, nearest);
                ly = (t.Y - s.Y) / Math.Max(0.1, nearest);
                s.Mind.Reason = "dispara desde la torreta";
            }
            s.Intent.LookX = lx;
            s.Intent.LookY = ly;
            s.Intent.Fire = target >= 0 && s.LookX * lx + s.LookY * ly > 0.985 && (Tick + s.Id * 7) % 34 < 16;
        }

        /// <summary>Acompaña a la infantería: avanza al objetivo, para a tirar y se retira muy dañada.</summary>
        private void Patrol(Soldier driver, Soldier gunner, Vehicle v)
        {
            driver.Intent.Stop();
            bool manned = v.Seats[ArmorGunner] >= 0;
            bool hurt = v.Health < ArmorRetreat;
            driver.Mind.Reason = "espera al tirador";
            if (!manned && !hurt) return;
            double goalX = v.HomeX, goalY = v.HomeY;
            if (!hurt)
            {
                // El sector disputable más cercano que no es suyo; con todo ganado, defiende el más expuesto.
                double least = 1e18;
                foreach (Sector q in World.Sectors)
                {
                    if (!q.Active) continue;
                    double d = Distance(v.X, v.Y, q.X, q.Y) + (q.Owner == v.Side && Math.Abs(q.Control) > 0.95 ? 5000.0 : 0.0);
                    if (d >= least) continue;
                    least = d;
                    goalX = q.X;
                    goalY = q.Y;
                }
            }
            double left = Distance(v.X, v.Y, goalX, goalY);
            bool contact = false;
            if (gunner != null)
                for (int i = 0; i < Soldiers.Length && !contact; i++)
                    contact = Soldiers[i].Side != v.Side && Soldiers[i].Alive && gunner.Knowledge.Visible[i] && Distance(v.X, v.Y, Soldiers[i].X, Soldiers[i].Y) < 80.0;
            if (left < (hurt ? 5.0 : 28.0) || contact && !hurt)
            {
                driver.Mind.Reason = contact ? "para el blindado para que tiren" : "guarda la posición";
                driver.Intent.Drive = v.Speed > 0.3 ? -1.0 : v.Speed < -0.3 ? 1.0 : 0.0;
                v.StuckTicks = 0;
                return;
            }
            if (v.Route == null || v.RouteX != goalX || v.RouteY != goalY || Tick >= v.RouteTick)
            {
                v.RouteX = goalX;
                v.RouteY = goalY;
                v.RouteTick = Tick + 20 * TicksPerSecond;
                v.RouteIndex = 0;
                v.Route = Roads.Find(World.CellAt(v.X, v.Y), World.CellAt(goalX, goalY), v.Side == 0 ? 1 : -1);
            }
            if (v.Route.Length == 0)
            {
                driver.Mind.Reason = "no hay paso para el blindado";
                driver.Intent.Drive = v.Speed > 0.3 ? -1.0 : 0.0;
                return;
            }
            Follow(driver, v, goalX, goalY, hurt ? "retira el blindado" : "avanza con el blindado");
        }

        private void Follow(Soldier driver, Vehicle v, double goalX, double goalY, string reason)
        {
            int[] path = v.Route;
            while (v.RouteIndex < path.Length - 1 && Distance(v.X, v.Y, World.CellX(path[v.RouteIndex]), World.CellY(path[v.RouteIndex])) < 4.5) v.RouteIndex++;
            int aim = Math.Min(path.Length - 1, v.RouteIndex + 1);
            double diff = Math.Atan2(World.CellY(path[aim]) - v.Y, World.CellX(path[aim]) - v.X) - v.Heading;
            while (diff > Math.PI) diff -= 2.0 * Math.PI;
            while (diff < -Math.PI) diff += 2.0 * Math.PI;
            double turn = Math.Max(-1.0, Math.Min(1.0, diff * 2.5));
            // Al paso de la infantería, para no llegar solo.
            double wanted = Math.Abs(diff) > 0.6 ? 2.5 : 4.5;
            double drive = v.Speed < wanted - 0.5 ? 1.0 : v.Speed > wanted + 1.0 ? -1.0 : 0.15;
            if (Tick < v.BackUntil)
            {
                drive = -1.0;
                turn = -turn;
                reason = "maniobra con el blindado";
            }
            else if (Math.Abs(v.Speed) < 0.05)
            {
                if (++v.StuckTicks > 40)
                {
                    v.StuckTicks = 0;
                    v.BackUntil = Tick + 30;
                    v.RouteTick = Tick + 30;
                }
            }
            else v.StuckTicks = 0;
            driver.Intent.Drive = drive;
            driver.Intent.Turn = turn;
            driver.Mind.Reason = reason;
        }

        /// <summary>El jugador pasa del volante a la torreta y al revés sin bajarse. Un bot le cede el puesto.</summary>
        private void ChangeSeat(Soldier s)
        {
            Vehicle v = ArmorOf(s);
            if (v == null) return;
            for (int k = 1; k < v.Places; k++)
            {
                int seat = (s.Seat + k) % v.Places, other = v.Seats[seat];
                if (other >= 0 && Soldiers[other].ControllerId != Soldier.AiController) continue;
                int from = s.Seat;
                v.Seats[from] = other;
                if (other >= 0) Soldiers[other].Seat = from;
                v.Seats[seat] = s.Id;
                s.Seat = seat;
                v.CrewDriver = v.CrewGunner = -1;
                if (v.Driver >= 0 && Bot(Soldiers[v.Driver])) v.CrewDriver = v.Driver;
                if (v.Seats[ArmorGunner] >= 0 && Bot(Soldiers[v.Seats[ArmorGunner]])) v.CrewGunner = v.Seats[ArmorGunner];
                return;
            }
        }
    }
}
