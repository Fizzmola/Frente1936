using System;

namespace Frente.Core
{
    /// <summary>
    /// F03-026: una escuadra bot sube al camión de su base, uno de ellos conduce hasta un desembarco al borde del
    /// pueblo, frena y todos bajan para seguir su orden a pie. Usa las mismas reglas del camión que el jugador
    /// (subir, conducir, bajar) y las órdenes de escuadra que ya existen: el transporte no cambia la orden, solo
    /// acerca a la escuadra. Si el camino se bloquea o hay enemigos cerca, se baja donde esté.
    /// </summary>
    public sealed partial class Simulation
    {
        public const int NoTransport = 0;
        public const int Boarding = 1;
        public const int Driving = 2;
        public const int Unloading = 3;
        public const int Returning = 4;
        public const int Parking = 5;
        /// <summary>Plazos: subir 25 s, conducir 90 s, bajar 10 s.</summary>
        public const int BoardingTicks = 25 * TicksPerSecond;
        public const int DrivingTicks = 90 * TicksPerSecond;
        public const int UnloadingTicks = 10 * TicksPerSecond;
        /// <summary>Solo compensa si el desembarco le deja al menos 36 m más cerca de su objetivo.</summary>
        public const double TransportGain = 36.0;
        /// <summary>La escuadra tiene que estar junto al camión: en su base.</summary>
        public const double BoardingRange = 35.0;

        private Pathfinder roads;

        private Pathfinder Roads
        {
            get
            {
                if (roads == null) roads = new Pathfinder(World, true);
                return roads;
            }
        }

        /// <summary>
        /// Un camión parado y sin conductor estorba a los que van a pie; en marcha, no (lo evitan al chocar). Se
        /// decide al final del tic, con el estado que se guarda, para que una partida cargada siga igual.
        /// </summary>
        private void Park(bool announce)
        {
            foreach (Vehicle v in World.Vehicles)
            {
                // En los mapas enormes (de 4 km) rehacer la rejilla cuesta demasiado, y un coche se rodea resbalando por su
                // costado. En Arén, de 1130 × 890 m, no se nota en el tiempo por paso y evita que la gente empuje contra él.
                if (v.Model != VehicleModel.Truck || World.Columns * World.Rows > 300000) continue;
                bool parked = v.Driver < 0 && Math.Abs(v.Speed) < 0.01;
                if (parked == v.Parked) continue;
                World.SetParked(v, parked);
                if (announce) MapChanged();
            }
        }

        /// <summary>
        /// Un camión abandonado puede tapar una calle entera. El bot que lleva más de un segundo empujando contra él se
        /// cuela por su costado, como si pasara de lado o por encima de la caja, en vez de quedarse allí para siempre.
        /// </summary>
        private void SqueezePast(Soldier s, double startX, double startY, double mx, double my)
        {
            bool inside = false, touching = false;
            foreach (Vehicle v in World.Vehicles)
            {
                // En los mapas modernos también se cuela junto al que está parado con su tripulación dentro: un blindado llenaba la calle.
                bool crewed = v.Driver >= 0 && !(Modern && Soldiers[v.Driver].ControllerId == Soldier.AiController);
                if (v.Model.Small || crewed || Math.Abs(v.Speed) > 0.01) continue;
                inside |= v.Overlaps(startX, startY, World.BodyRadius);
                touching |= v.Overlaps(startX + mx, startY + my, World.BodyRadius + 0.15);
            }
            bool pinned = Tick - s.Mind.ProgressTick >= TicksPerSecond && Math.Abs(startX - s.Mind.ProgressX) + Math.Abs(startY - s.Mind.ProgressY) < 0.8;
            if (!inside && !(touching && pinned)) return;
            double x = World.Collides(startX + mx, startY) ? startX : startX + mx;
            double y = World.Collides(x, startY + my) ? startY : startY + my;
            s.X = x;
            s.Y = y;
        }

        /// <summary>
        /// Deslizar por ejes vale para los muros, que son cajas alineadas, pero contra un camión girado los dos ejes
        /// empujan hacia dentro y el soldado se queda clavado. Si no se ha movido nada y toca un camión, avanza a lo
        /// largo del costado del camión (o de su frente) en el sentido que pedía.
        /// </summary>
        private void SlideAlongTruck(Soldier s, double mx, double my)
        {
            foreach (Vehicle v in World.Vehicles)
            {
                if (v.Model.Small || v.DistanceTo(s.X, s.Y) > World.BodyRadius + 0.3) continue;
                double fx = v.ForwardX;
                double fy = v.ForwardY;
                double along = mx * fx + my * fy;
                double across = -mx * fy + my * fx;
                double step = Math.Sqrt(mx * mx + my * my);
                // Primero en la dirección del costado que más se parece a la pedida; si no, la otra.
                double[] tries = Math.Abs(along) >= Math.Abs(across)
                    ? new double[] { Math.Sign(along) * fx, Math.Sign(along) * fy, -Math.Sign(across) * fy, Math.Sign(across) * fx }
                    : new double[] { -Math.Sign(across) * fy, Math.Sign(across) * fx, Math.Sign(along) * fx, Math.Sign(along) * fy };
                for (int i = 0; i < tries.Length; i += 2)
                {
                    if (tries[i] == 0.0 && tries[i + 1] == 0.0) continue;
                    double x = s.X + tries[i] * step;
                    double y = s.Y + tries[i + 1] * step;
                    if (Collides(x, y)) continue;
                    s.X = x;
                    s.Y = y;
                    return;
                }
                return;
            }
        }

        public Squad SquadOf(Soldier s)
        {
            return Squads[ViewIndex(s)];
        }

        /// <summary>Lo maneja el transporte y no su cerebro de siempre: sube, conduce, viaja o baja.</summary>
        public bool InTransport(Soldier s)
        {
            if (s.ControllerId != Soldier.AiController) return false;
            Squad q = SquadOf(s);
            if (TripOf(s) != null) return true;
            if (q.TruckPhase == NoTransport) return false;
            return s.Riding == q.TruckId || q.TruckPhase == Boarding;
        }

        private static double Distance(double ax, double ay, double bx, double by)
        {
            double dx = bx - ax;
            double dy = by - ay;
            return Math.Sqrt(dx * dx + dy * dy);
        }

        /// <summary>Busca, para cada camión libre, una escuadra a su lado a la que le compense ir en él.</summary>
        private void PlanTransports()
        {
            if (World.Dropoffs.Length == 0) return;
            foreach (Vehicle v in World.Vehicles)
            {
                if (v.Model != VehicleModel.Truck || v.Trip != 0 || Math.Abs(v.Speed) > 0.3 || v.FreeSeats() < Vehicle.SeatCount || Reserved(v)) continue;
                foreach (Squad q in Squads)
                {
                    if (q.Side != v.Side || !CanRide(q, v)) continue;
                    if (q.Heavy && Planted(q.Members[0])) continue;
                    double goalX = q.RallyReached ? World.Sectors[q.SectorIndex].X : q.RallyX;
                    double goalY = q.RallyReached ? World.Sectors[q.SectorIndex].Y : q.RallyY;
                    double[] drop = null;
                    double best = 1e18;
                    foreach (double[] d in World.Dropoffs)
                    {
                        if ((int)d[2] != v.Side) continue;
                        double left = Distance(d[0], d[1], goalX, goalY);
                        if (left < best)
                        {
                            best = left;
                            drop = d;
                        }
                    }
                    if (drop == null || Distance(q.CenterX, q.CenterY, goalX, goalY) - best < TransportGain) continue;
                    int start = World.CellAt(v.X, v.Y);
                    int[] path = Roads.Find(start, World.CellAt(drop[0], drop[1]), v.Side == 0 ? 1 : -1);
                    if (path.Length == 0) continue;
                    Begin(q, v, drop, path);
                    break;
                }
            }
        }

        private bool Reserved(Vehicle v)
        {
            foreach (Squad q in Squads)
            {
                if (q.TruckPhase != NoTransport && q.TruckId == v.Id) return true;
            }
            return false;
        }

        /// <summary>Escuadra solo de bots, con orden, sin enemigos cerca, de tres o más y junto al camión.</summary>
        private bool CanRide(Squad q, Vehicle v)
        {
            if (q.TruckPhase != NoTransport || q.SectorIndex < 0 || q.Following || q.Regrouping || q.AliveCount < 3) return false;
            if (Distance(q.CenterX, q.CenterY, v.X, v.Y) > BoardingRange || q.CloseContact(Tick)) return false;
            // Se cuentan los vivos de ahora: AliveCount se recalcula cada 10 tics.
            int alive = 0;
            foreach (Soldier s in q.Members)
            {
                if (!s.Alive) continue;
                if (s.ControllerId != Soldier.AiController || s.Riding >= 0) return false;
                alive++;
            }
            return alive >= 3;
        }

        private void Begin(Squad q, Vehicle v, double[] drop, int[] path)
        {
            // Conduce el más cercano al camión que no sea el jefe, si hay otro.
            Soldier driver = null;
            double nearest = 1e18;
            foreach (Soldier s in q.Members)
            {
                if (!s.Alive) continue;
                double d = v.DistanceTo(s.X, s.Y) + (s.Id == q.LeaderId ? 1000.0 : 0.0);
                if (d < nearest)
                {
                    nearest = d;
                    driver = s;
                }
            }
            q.TruckPhase = Boarding;
            q.TruckId = v.Id;
            q.DriverId = driver.Id;
            q.PhaseTick = Tick;
            q.DropX = drop[0];
            q.DropY = drop[1];
            q.TruckPath = path;
            q.PathIndex = 0;
            q.Stuck = 0;
            q.ReverseUntil = 0;
            q.Retries = 0;
            q.Aborted = false;
            Metrics.TransportsPlanned++;
        }

        /// <summary>Avanza las fases y pone las intenciones de quienes van en el camión. Cada tic, antes de moverse.</summary>
        private void UpdateTransports()
        {
            foreach (Squad q in Squads)
            {
                if (q.TruckPhase == NoTransport) continue;
                Vehicle v = World.Vehicles[q.TruckId];
                Soldier driver = Soldiers[q.DriverId];
                if (q.TruckPhase == Boarding) Board(q, v, driver);
                else if (q.TruckPhase == Driving) Steer(q, v, driver);
                if (q.TruckPhase == Unloading) Unload(q, v);
                else if (q.TruckPhase == Returning) ReturnHome(q, v, driver);
                else if (q.TruckPhase == Parking) ParkAtHome(q, v, driver);
            }
        }

        private void Board(Squad q, Vehicle v, Soldier driver)
        {
            bool everyone = true;
            int aboard = 0;
            foreach (Soldier s in q.Members)
            {
                if (!s.Alive || s.ControllerId != Soldier.AiController) continue;
                if (s.Riding == v.Id)
                {
                    aboard++;
                    s.Intent.Stop();
                    s.Mind.Reason = s.Id == q.DriverId ? "espera al volante a su escuadra" : "espera en el camión";
                    continue;
                }
                everyone = false;
                // A pie hasta el costado del camión; sube cuando está a su alcance. El conductor, primero.
                bool mayBoard = s.Id == q.DriverId || v.Driver == q.DriverId;
                if (mayBoard && v.DistanceTo(s.X, s.Y) <= Vehicle.EnterReach - 0.2)
                {
                    s.Intent.Stop();
                    s.Intent.Use = true;
                    s.Mind.Reason = "sube al camión";
                }
                else
                {
                    double side = s.Member % 2 == 0 ? 1.0 : -1.0;
                    double reach = Vehicle.Width / 2.0 + 1.0;
                    double x = v.X - v.ForwardY * side * reach;
                    double y = v.Y + v.ForwardX * side * reach;
                    if (s.Id == q.DriverId)
                    {
                        x += v.ForwardX * Vehicle.SeatAlong[0];
                        y += v.ForwardY * Vehicle.SeatAlong[0];
                    }
                    brain.TravelTo(s, World, x, y, true, Tick);
                    s.Mind.Reason = "va al camión";
                }
            }
            bool late = Tick - q.PhaseTick > BoardingTicks;
            bool threat = q.CloseContact(Tick);
            if (!driver.Alive || driver.ControllerId != Soldier.AiController || threat || Math.Abs(v.Speed) > 0.3 && v.Driver != q.DriverId)
            {
                Stop(q, true);
                return;
            }
            if (everyone || late)
            {
                if (v.Driver != q.DriverId || aboard < 2)
                {
                    Stop(q, true);
                    return;
                }
                q.TruckPhase = Driving;
                q.PhaseTick = Tick;
                Metrics.TransportsStarted++;
                Metrics.TransportedSoldiers += aboard;
            }
        }

        /// <summary>
        /// Conductor de la IA: sigue la ruta de casillas con holgura, frena en las curvas y al llegar, y si se queda
        /// parado queriendo avanzar da marcha atrás un momento con el volante al revés. Tres atascos cortan el viaje.
        /// </summary>
        private void Steer(Squad q, Vehicle v, Soldier driver)
        {
            if (!driver.Alive || driver.Riding != v.Id || driver.Seat != 0 || driver.ControllerId != Soldier.AiController)
            {
                Begin_Unload(q, true);
                return;
            }
            foreach (Soldier s in q.Members)
            {
                if (s.Alive && s.Riding == v.Id && s != driver)
                {
                    s.Intent.Stop();
                    s.Mind.Reason = "viaja en el camión";
                }
            }
            double toDrop = Distance(v.X, v.Y, q.DropX, q.DropY);
            bool arrived = toDrop < 4.0;
            if (arrived || q.CloseContact(Tick) || Tick - q.PhaseTick > DrivingTicks || q.Retries > 3)
            {
                Begin_Unload(q, !arrived);
                return;
            }
            DriveRoute(q, v, driver, q.DropX, q.DropY, toDrop, "conduce el camión");
        }

        private void DriveRoute(Squad q, Vehicle v, Soldier driver, double goalX, double goalY, double distance, string reason, bool backing = false)
        {
            int[] path = q.TruckPath;
            while (q.PathIndex < path.Length - 1 && Distance(v.X, v.Y, World.CellX(path[q.PathIndex]), World.CellY(path[q.PathIndex])) < 4.5) q.PathIndex++;
            // Mira una casilla más allá para cortar menos las curvas.
            int aim = Math.Min(path.Length - 1, q.PathIndex + 1);
            double tx = aim == path.Length - 1 ? goalX : World.CellX(path[aim]);
            double ty = aim == path.Length - 1 ? goalY : World.CellY(path[aim]);
            double diff = Math.Atan2(ty - v.Y, tx - v.X) - v.Heading - (backing ? Math.PI : 0.0);
            while (diff > Math.PI) diff -= 2.0 * Math.PI;
            while (diff < -Math.PI) diff += 2.0 * Math.PI;
            double turn = Math.Max(-1.0, Math.Min(1.0, diff * 2.5));
            double remaining = (path.Length - 1 - q.PathIndex) * World.CellSize + distance;
            double wanted = Math.Min(backing ? Vehicle.MaxReverse * 0.9 : Vehicle.MaxSpeed * 0.7, 1.5 + remaining * 0.45);
            if (Math.Abs(diff) > 0.6) wanted = Math.Min(wanted, 3.0);
            double speed = backing ? -v.Speed : v.Speed;
            double drive = speed < wanted - 0.5 ? 1.0 : speed > wanted + 1.0 ? -1.0 : 0.15;
            if (Tick < q.ReverseUntil)
            {
                drive = -1.0;
                turn = -turn;
            }
            else if (drive > 0.0 && Math.Abs(v.Speed) < 0.05)
            {
                q.Stuck++;
                if (q.Stuck > 30)
                {
                    q.Stuck = 0;
                    q.Retries++;
                    q.ReverseUntil = Tick + 30;
                    Metrics.TruckReversals++;
                }
            }
            else
            {
                q.Stuck = 0;
            }
            driver.Intent.Stop();
            driver.Intent.Drive = backing ? -drive : drive;
            driver.Intent.Turn = backing ? -turn : turn;
            driver.Mind.Reason = Tick < q.ReverseUntil ? "maniobra con el camión" : reason;
        }

        private void Begin_Unload(Squad q, bool aborted)
        {
            q.TruckPhase = Unloading;
            q.PhaseTick = Tick;
            q.Aborted = aborted;
        }

        /// <summary>Frena sin meter marcha atrás y, parado, bajan todos por el sitio libre que haya.</summary>
        private void Unload(Squad q, Vehicle v)
        {
            Soldier driver = Soldiers[q.DriverId];
            bool keepDriver = !q.Aborted && IsReturnDriver(driver, v);
            int aboard = 0;
            foreach (Soldier s in q.Members)
            {
                if (!s.Alive || s.Riding != v.Id || s.ControllerId != Soldier.AiController) continue;
                aboard++;
                s.Intent.Stop();
                if (s.Seat == 0) s.Intent.Drive = v.Speed > 0.3 ? -1.0 : v.Speed < -0.3 ? 1.0 : 0.0;
                if (keepDriver && s == driver)
                {
                    s.Mind.Reason = "espera el desembarco para volver";
                    continue;
                }
                // Los de atrás saltan casi parado; el conductor, con el camión ya quieto.
                if (Math.Abs(v.Speed) <= (s.Seat == 0 ? 0.05 : 1.0))
                {
                    s.Intent.Use = true;
                    s.Mind.Reason = "baja del camión";
                }
                else
                {
                    s.Mind.Reason = "frena para bajar";
                }
            }
            if (keepDriver && aboard == 1 && v.FreeSeats() == Vehicle.SeatCount - 1 && Math.Abs(v.Speed) <= 0.05)
            {
                BeginReturn(q, v);
                return;
            }
            if (aboard > 0 && Tick - q.PhaseTick <= UnloadingTicks) return;
            Stop(q, q.Aborted);
        }

        private static bool IsReturnDriver(Soldier driver, Vehicle v)
        {
            return driver.Alive && driver.ControllerId == Soldier.AiController && driver.Riding == v.Id && v.Driver == driver.Id;
        }

        private void BeginReturn(Squad q, Vehicle v)
        {
            int[] path = Roads.Find(World.CellAt(v.X, v.Y), World.CellAt(v.HomeX, v.HomeY), v.Side == 0 ? 1 : -1);
            double middle = World.Width / 2.0;
            bool safe = path.Length > 0 && (v.Side == 0 ? v.X < middle : v.X > middle);
            foreach (int cell in path)
            {
                if (v.Side == 0 ? World.CellX(cell) >= middle : World.CellX(cell) <= middle) safe = false;
            }
            Stop(q, false);
            if (!safe) return;
            q.TruckPhase = Returning;
            q.PhaseTick = Tick;
            q.TruckPath = path;
            q.Stuck = 0;
            q.ReverseUntil = 0;
            q.Retries = 0;
        }

        /// <summary>Tiempo máximo marcha atrás al salir del punto de descarga: 6 s.</summary>
        public const int ReverseOutTicks = 6 * TicksPerSecond;

        private static double Angle(double a)
        {
            while (a > Math.PI) a -= 2.0 * Math.PI;
            while (a < -Math.PI) a += 2.0 * Math.PI;
            return a;
        }

        private void ReturnHome(Squad q, Vehicle v, Soldier driver)
        {
            if (!IsReturnDriver(driver, v))
            {
                Stop(q, true);
                return;
            }
            double distance = Distance(v.X, v.Y, v.HomeX, v.HomeY);
            if (distance < 4.0 || Tick - q.PhaseTick > DrivingTicks || q.Retries > 3 || v.FreeSeats() != Vehicle.SeatCount - 1)
            {
                q.TruckPhase = Parking;
                q.PhaseTick = Tick;
                q.Aborted = distance >= 4.0;
                ParkAtHome(q, v, driver);
                return;
            }
            // Revisión 4: sale marcha atrás del punto de descarga solo mientras la base queda a la espalda y
            // como mucho ReverseOutTicks; luego gira y vuelve de frente (antes iba marcha atrás todo el camino).
            double behind = Math.Abs(Angle(Math.Atan2(v.HomeY - v.Y, v.HomeX - v.X) - v.Heading));
            bool backing = Tick - q.PhaseTick < ReverseOutTicks && behind > Math.PI / 2.0;
            DriveRoute(q, v, driver, v.HomeX, v.HomeY, distance, backing ? "saca el camión marcha atrás" : "devuelve el camión a la base", backing);
        }

        private void ParkAtHome(Squad q, Vehicle v, Soldier driver)
        {
            if (!IsReturnDriver(driver, v) || Tick - q.PhaseTick > UnloadingTicks)
            {
                if (!q.Aborted && driver.Alive && driver.ControllerId == Soldier.AiController && v.Driver < 0
                    && Distance(v.X, v.Y, v.HomeX, v.HomeY) < 6.0) Metrics.TruckReturns++;
                Stop(q, true);
                return;
            }
            driver.Intent.Stop();
            driver.Intent.Drive = v.Speed > 0.3 ? -1.0 : v.Speed < -0.3 ? 1.0 : 0.0;
            driver.Intent.Use = Math.Abs(v.Speed) <= 0.05;
            driver.Mind.Reason = "aparca el camión";
        }

        /// <summary>Fin del transporte: la escuadra sigue su orden a pie. Quien siga montado baja en cuanto pare.</summary>
        private void Stop(Squad q, bool aborted)
        {
            int phase = q.TruckPhase;
            if (phase == Driving || phase == Unloading)
            {
                if (aborted) Metrics.TransportsAborted++;
                else Metrics.TransportsCompleted++;
            }
            else if (phase == Boarding)
            {
                Metrics.BoardingsCancelled++;
            }
            q.TruckPhase = NoTransport;
            q.TruckPath = new int[0];
            q.PathIndex = 0;
            foreach (Soldier s in q.Members)
            {
                s.Mind.RepathTick = Tick;
                if (s.Riding < 0) s.Intent.Use = false;
            }
            if (phase <= Unloading) Events.Add(new GameEvent(Tick, GameEvent.TransportEnded, q.Index, aborted ? 1 : 0, q.CenterX, q.CenterY));
        }
    }
}
