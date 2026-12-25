using System;
using System.Threading;

namespace Frente.Core
{
    /// <summary>
    /// La IA coge el vehículo que tenga a mano cuando su objetivo está lejos: camión, coche, moto o bicicleta, en los dos bandos
    /// y con las mismas reglas que el jugador. Suben los de una misma escuadra, conduce uno por la carretera o la pista,
    /// frenan antes de llegar o en cuanto hay enemigos cerca, y siguen a pie. El vehículo se queda donde esté para el
    /// siguiente; si nadie lo usa, al rato vuelve a su sitio. Los camiones con puntos de desembarco siguen con Transport.
    /// </summary>
    public sealed partial class Simulation
    {
        public const int NoTrip = 0;
        public const int TripBoarding = 1;
        public const int TripDriving = 2;
        public const int TripStopping = 3;
        /// <summary>Los del pelotón del jugador, que suben al coche que conduce él.</summary>
        public const int TripEscort = 4;
        /// <summary>Hasta dónde se anda para coger un vehículo y qué distancia merece la pena.</summary>
        public const double RideReach = 32.0;
        public const double RideGain = 130.0;
        /// <summary>En algo de dos ruedas se sube y se baja en un momento: compensa antes.</summary>
        public const double SmallRideGain = 90.0;
        /// <summary>Metros por segundo que avanza de media quien va a pie a un objetivo, para comparar con el viaje en coche.</summary>
        private const double OnFoot = 3.2;
        private const int BoardTicks = 22 * TicksPerSecond;
        /// <summary>Lo que se espera a que un viaje acabe: cuatro minutos y, en un mapa con pueblos lejanos, lo que se tarde en llegar.</summary>
        private int TripTicks { get { return (int)Math.Max(240.0, (World.Width - 1400.0) / 4.0) * TicksPerSecond; } }
        /// <summary>Abandonado este tiempo, sin nadie a menos de 45 m, vuelve a su aparcamiento.</summary>
        public const int RecallTicks = 75 * TicksPerSecond;

        private readonly RoadField[] roadFields = new RoadField[3];

        /// <summary>Por dónde circula cada clase; se calcula una vez por partida.</summary>
        public RoadField RoadsFor(VehicleModel model)
        {
            // La moto y la bicicleta comparten el suyo: caben por los mismos callejones.
            int k = model == VehicleModel.Truck || model.Armed ? 0 : model == VehicleModel.Car ? 1 : 2;
            return roadFields[k] ?? (roadFields[k] = new RoadField(World, k == 2 ? VehicleModel.Motorcycle : k == 0 ? VehicleModel.Truck : model));
        }

        /// <summary>
        /// Calcula de antemano las carreteras hasta cada sector, una hebra por clase, para que no se note en mitad de la partida.
        /// No cambia nada del estado: sin llamarlo, se calculan cuando hagan falta.
        /// </summary>
        public void WarmRoads()
        {
            VehicleModel[] classes = { VehicleModel.Truck, VehicleModel.Car, VehicleModel.Motorcycle };
            Thread[] work = new Thread[classes.Length];
            for (int i = 0; i < classes.Length; i++)
            {
                VehicleModel model = classes[i];
                bool used = false;
                foreach (Vehicle v in World.Vehicles) used |= (v.Model.Tracked || v.Model.Turret) && i == 0 || FreeTrips(v) && (v.Model == model || i == 2 && v.Model == VehicleModel.Bicycle);
                if (!used) continue;
                bool heavy = i == 0;
                work[i] = new Thread(() =>
                {
                    foreach (Sector s in World.Sectors) RoadsFor(model).To(s.X, s.Y);
                    // Los de guerra vuelven a su plaza a municionar.
                    if (heavy) foreach (Vehicle v in World.Vehicles) if (v.Model.Tracked || v.Model.Turret) RoadsFor(model).To(v.HomeX, v.HomeY);
                    RoadsFor(model).Tidy();
                });
                work[i].Start();
            }
            foreach (Thread t in work) if (t != null) t.Join();
            Roads.Warm();
        }

        private bool FreeTrips(Vehicle v)
        {
            if (v.Model.Armed || v.Wrecked) return false;
            return v.Model != VehicleModel.Truck || World.Dropoffs.Length == 0;
        }

        /// <summary>Vehículo en el que tiene plaza pedida o en el que viaja con la IA; null si va por su cuenta.</summary>
        public Vehicle TripOf(Soldier s)
        {
            foreach (Vehicle v in World.Vehicles)
                if (v.Trip != NoTrip && v.Side == s.Side && Array.IndexOf(v.Booked, s.Id) >= 0) return v;
            return null;
        }

        private static void GoalOf(World world, Squad q, out double x, out double y)
        {
            bool sector = q.RallyReached && q.SectorIndex >= 0;
            x = sector ? world.Sectors[q.SectorIndex].X : q.RallyX;
            y = sector ? world.Sectors[q.SectorIndex].Y : q.RallyY;
        }

        /// <summary>Coste por carretera desde cada casilla hasta el sector que le toca a esa escuadra.</summary>
        private RoadRoute RouteOf(Vehicle v, Squad q)
        {
            Sector s = World.Sectors[q.SectorIndex];
            return RoadsFor(v.Model).To(s.X, s.Y);
        }

        private void PlanRides()
        {
            foreach (Vehicle v in World.Vehicles)
            {
                if (!FreeTrips(v)) continue;
                if (v.FreeSeats() < v.Seats.Length)
                {
                    v.UsedTick = Tick;
                    if (v.Trip == NoTrip) PlanEscort(v);
                    continue;
                }
                if (v.Trip != NoTrip || Math.Abs(v.Speed) > 0.3) continue;
                // Uno que acaba de quedarse atascado se deja un rato en paz.
                if (v.TripRetries > 5 && Tick - v.UsedTick < 45 * TicksPerSecond) continue;
                if (Recall(v)) continue;
                // Recién bajados no se vuelven a subir enseguida.
                if (v.UsedTick > 0 && Tick - v.UsedTick < 10 * TicksPerSecond) continue;
                PlanRide(v);
            }
        }

        /// <summary>Dónde aguarda: su plaza de la base o, si en esta fase su bando sale de otro lado, junto a ese sitio.</summary>
        private void HomeOf(Vehicle v, out double x, out double y, out double heading)
        {
            x = v.HomeX;
            y = v.HomeY;
            heading = v.HomeHeading;
            if (Offensive == null) return;
            Phase phase = Offensive.Phases[Offensive.Current];
            double sx = phase.SpawnX[v.Side], sy = phase.SpawnY[v.Side];
            if (double.IsNaN(sx) || Distance(x, y, sx, sy) < RideReach) return;
            RoadField roads = RoadsFor(v.Model);
            double nearest = 1e18;
            // Cada uno en su hueco, por el número, para que no quieran todos el mismo.
            for (int k = 0; k < 160; k++)
            {
                double a = (k + v.Id * 7) * 2.399963, r = 7.0 + 0.13 * k, px = sx + Math.Cos(a) * r, py = sy + Math.Sin(a) * r;
                if (r >= nearest || px < 6.0 || py < 6.0 || px > World.Width - 6.0 || py > World.Height - 6.0) continue;
                int cell = World.CellAt(px, py);
                if (!roads.Free(cell) || !RoomFor(v, roads.X(cell), roads.Y(cell), v.HomeHeading)) continue;
                nearest = r;
                x = roads.X(cell);
                y = roads.Y(cell);
            }
        }

        private bool RoomFor(Vehicle v, double x, double y, double heading)
        {
            if (Vehicle.Blocked(World, x, y, heading, v.Model)) return false;
            foreach (Soldier s in Soldiers)
                if (s.Alive && s.Riding != v.Id && Distance(s.X, s.Y, x, y) < v.Model.Length) return false;
            foreach (Vehicle o in World.Vehicles)
                if (o != v && Distance(o.X, o.Y, x, y) < (o.Model.Length + v.Model.Length) / 2.0) return false;
            return true;
        }

        private bool Recall(Vehicle v)
        {
            if (Tick - v.UsedTick < RecallTicks || (Tick / 20 + v.Id) % 5 != 0) return false;
            foreach (Soldier s in Soldiers)
                if (s.Alive && Distance(s.X, s.Y, v.X, v.Y) < 45.0) return false;
            double x, y, heading;
            HomeOf(v, out x, out y, out heading);
            if (Distance(v.X, v.Y, x, y) < 25.0 || !RoomFor(v, x, y, heading)) return false;
            World.SetParked(v, false);
            v.X = x;
            v.Y = y;
            v.Heading = heading;
            v.Speed = v.Steer = 0.0;
            v.UsedTick = Tick;
            return true;
        }

        /// <summary>Puede ir de pasajero o conducir: a pie, con órdenes lejos, sin jugador al mando y sin nadie enfrente.</summary>
        private bool WantsRide(Soldier s, Vehicle v)
        {
            if (!s.Alive || s.Side != v.Side || s.ControllerId != Soldier.AiController || s.Riding >= 0 || s.Surrendered || s.Suppression > 0.2) return false;
            if (Distance(s.X, s.Y, v.X, v.Y) > RideReach || Planted(s) || s.BandageProgress > 0 || s.Health < 45.0) return false;
            Squad q = SquadOf(s);
            return q.TruckPhase == NoTransport && q.SectorIndex >= 0 && !q.Following && !q.Holding && !q.Regrouping;
        }

        private void PlanRide(Vehicle v)
        {
            Soldier driver = null;
            double nearest = 1e18;
            foreach (Soldier s in Soldiers)
            {
                double d = Distance(s.X, s.Y, v.X, v.Y);
                if (d >= nearest || !WantsRide(s, v) || TripOf(s) != null) continue;
                Squad own = SquadOf(s);
                double gx, gy;
                GoalOf(World, own, out gx, out gy);
                if (Distance(v.X, v.Y, gx, gy) < (v.Model.Small ? SmallRideGain : RideGain) || own.CloseContact(Tick) || Threatened(s)) continue;
                nearest = d;
                driver = s;
            }
            if (driver == null) return;
            Squad q = SquadOf(driver);
            RoadRoute route = RouteOf(v, q);
            int from = RoadsFor(v.Model).Near(World.CellAt(v.X, v.Y), route);
            if (from < 0) return;
            // Si por carretera se da un rodeo tan largo que a pie se llega antes, se va a pie.
            double goalX, goalY;
            GoalOf(World, q, out goalX, out goalY);
            if (route[from] / 5.0 / (v.Model.MaxSpeed * 0.65) + 15.0 > Distance(v.X, v.Y, goalX, goalY) * 1.3 / OnFoot) return;
            int seat = 0;
            v.Booked[seat++] = driver.Id;
            // Los más cercanos de su escuadra ocupan el resto.
            while (seat < v.Booked.Length)
            {
                Soldier next = null;
                nearest = 1e18;
                foreach (Soldier s in q.Members)
                {
                    double d = Distance(s.X, s.Y, v.X, v.Y);
                    if (d >= nearest || Array.IndexOf(v.Booked, s.Id) >= 0 || !WantsRide(s, v) || TripOf(s) != null) continue;
                    nearest = d;
                    next = s;
                }
                if (next == null) break;
                v.Booked[seat++] = next.Id;
            }
            // Un camión no sale por dos: que se vayan en algo más pequeño.
            if (seat < (v.Model.Seats >= 8 ? 4 : v.Model.Seats >= 4 ? 2 : 1))
            {
                Unbook(v);
                return;
            }
            v.Trip = TripBoarding;
            v.TripTick = Tick;
            v.TripStuck = v.TripRetries = v.TripReverseUntil = 0;
        }

        /// <summary>El jugador al volante y su escuadra al lado: suben los que quepan.</summary>
        private void PlanEscort(Vehicle v)
        {
            if (v.Driver < 0 || Math.Abs(v.Speed) > 1.0) return;
            Soldier boss = Soldiers[v.Driver];
            Squad q = SquadOf(boss);
            if (boss.ControllerId == Soldier.AiController || q.LeaderId != boss.Id && !q.Following) return;
            int n = 0;
            foreach (Soldier s in q.Members)
            {
                if (n >= v.FreeSeats()) break;
                if (!s.Alive || s.ControllerId != Soldier.AiController || s.Riding >= 0 || s.Surrendered || Planted(s) || Distance(s.X, s.Y, v.X, v.Y) > 18.0 || TripOf(s) != null) continue;
                v.Booked[++n] = s.Id;
            }
            if (n == 0) return;
            v.Trip = TripEscort;
            v.TripTick = Tick;
        }

        private static void Unbook(Vehicle v)
        {
            for (int i = 0; i < v.Booked.Length; i++) v.Booked[i] = -1;
            v.Trip = NoTrip;
        }

        private void EndTrip(Vehicle v)
        {
            foreach (int id in v.Booked)
            {
                if (id < 0) continue;
                Soldier s = Soldiers[id];
                s.Mind.RepathTick = Tick;
                if (s.Riding < 0) s.Intent.Use = false;
            }
            v.UsedTick = Tick;
            Unbook(v);
        }

        private void UpdateRides()
        {
            foreach (Vehicle v in World.Vehicles)
            {
                if (v.Model.Armed) continue;
                if (v.Trip == TripBoarding) BoardTrip(v);
                else if (v.Trip == TripEscort) Escort(v);
                if (v.Trip == TripDriving) DriveTrip(v);
                if (v.Trip == TripStopping) StopTrip(v);
            }
        }

        /// <summary>Va a su lado del vehículo y sube cuando lo alcanza. Devuelve si ya está dentro.</summary>
        private bool Approach(Vehicle v, Soldier s, int seat, bool mayMount)
        {
            if (s.Riding == v.Id)
            {
                s.Intent.Stop();
                s.Mind.Reason = seat == 0 ? "espera al volante" : "espera en " + v.Model.Name;
                return true;
            }
            if (mayMount && s.Riding < 0 && v.FreeSeats() > 0 && Math.Abs(v.Speed) < 1.0 && v.DistanceTo(s.X, s.Y) <= Vehicle.EnterReach - 0.7)
            {
                s.Intent.Stop();
                Mount(s, v);
                return true;
            }
            double side = v.Model.SeatAcross[seat] > 0.0 || v.Model.SeatAcross[seat] == 0.0 && seat % 2 == 0 ? 1.0 : -1.0, reach = v.Model.Width / 2.0 + 0.7, along = v.Model.SeatAlong[seat];
            double x = v.X + v.ForwardX * along - v.ForwardY * side * reach, y = v.Y + v.ForwardY * along + v.ForwardX * side * reach;
            brain.TravelTo(s, World, x, y, true, Tick);
            s.Mind.Reason = "va " + v.Model.To;
            return false;
        }

        private bool StillGoing(Soldier s, Vehicle v)
        {
            return s.Alive && !s.Surrendered && s.ControllerId == Soldier.AiController && (s.Riding < 0 || s.Riding == v.Id);
        }

        private void BoardTrip(Vehicle v)
        {
            Soldier driver = Soldiers[v.Booked[0]];
            Squad q = SquadOf(driver);
            if (!StillGoing(driver, v) || q.SectorIndex < 0 || q.CloseContact(Tick) || v.Driver >= 0 && v.Driver != driver.Id)
            {
                v.Trip = v.FreeSeats() < v.Seats.Length ? TripStopping : NoTrip;
                v.TripTick = Tick;
                if (v.Trip == NoTrip) EndTrip(v);
                return;
            }
            bool everyone = true;
            for (int i = 0; i < v.Booked.Length; i++)
            {
                if (v.Booked[i] < 0) continue;
                Soldier s = Soldiers[v.Booked[i]];
                if (!StillGoing(s, v))
                {
                    v.Booked[i] = -1;
                    continue;
                }
                // El conductor, primero: así cada uno acaba en su plaza.
                if (!Approach(v, s, i, i == 0 || v.Driver == driver.Id)) everyone = false;
            }
            bool late = Tick - v.TripTick > BoardTicks;
            if (!everyone && !late) return;
            if (v.Driver != driver.Id)
            {
                EndTrip(v);
                return;
            }
            int aboard = 0;
            for (int i = 0; i < v.Booked.Length; i++)
            {
                if (v.Booked[i] < 0) continue;
                if (Soldiers[v.Booked[i]].Riding == v.Id) aboard++;
                else v.Booked[i] = -1;
            }
            v.Trip = TripDriving;
            v.TripTick = Tick;
            Metrics.RidesStarted++;
            Metrics.RiddenSoldiers += aboard;
        }

        private void Escort(Vehicle v)
        {
            bool led = v.Driver >= 0 && Soldiers[v.Driver].ControllerId != Soldier.AiController;
            if (!led)
            {
                v.Trip = TripStopping;
                v.TripTick = Tick;
                return;
            }
            int left = 0;
            for (int i = 1; i < v.Booked.Length; i++)
            {
                if (v.Booked[i] < 0) continue;
                Soldier s = Soldiers[v.Booked[i]];
                bool aboard = s.Riding == v.Id;
                // Si arranca sin él, sigue a pie.
                if (!StillGoing(s, v) || !aboard && (Math.Abs(v.Speed) > 2.5 || Distance(s.X, s.Y, v.X, v.Y) > 25.0 || Tick - v.TripTick > BoardTicks))
                {
                    v.Booked[i] = -1;
                    continue;
                }
                left++;
                if (Approach(v, s, i, true)) s.Mind.Reason = "viaja contigo";
            }
            if (left == 0) Unbook(v);
        }

        private void BeginStop(Vehicle v, bool aborted)
        {
            v.Trip = TripStopping;
            v.TripTick = Tick;
            if (aborted) Metrics.RidesAborted++;
            else Metrics.RidesCompleted++;
        }

        private void StopTrip(Vehicle v)
        {
            int aboard = 0;
            for (int i = 0; i < v.Seats.Length; i++)
            {
                if (v.Seats[i] < 0) continue;
                Soldier s = Soldiers[v.Seats[i]];
                if (s.ControllerId != Soldier.AiController) continue;
                aboard++;
                s.Intent.Stop();
                if (i == 0) s.Intent.Drive = v.Speed > 0.3 ? -1.0 : v.Speed < -0.3 ? 1.0 : 0.0;
                bool still = Math.Abs(v.Speed) <= (i == 0 ? 0.3 : 1.0);
                s.Intent.Use = still;
                s.Mind.Reason = still ? "baja " + v.Model.From : "frena para bajar";
            }
            if (aboard == 0 || Tick - v.TripTick > 10 * TicksPerSecond) EndTrip(v);
        }

        /// <summary>Enemigo visto hace poco a menos de 95 m de quien conduce: a pie se está más seguro.</summary>
        private bool Threatened(Soldier s)
        {
            if (s.Suppression > 0.25) return true;
            Knowledge know = s.Knowledge;
            for (int e = 0; e < know.Tick.Length; e++)
                if (know.Tick[e] >= 0 && Tick - know.Tick[e] < 3 * TicksPerSecond && Distance(know.X[e], know.Y[e], s.X, s.Y) < 95.0) return true;
            return false;
        }

        private void DriveTrip(Vehicle v)
        {
            Soldier driver = v.Driver >= 0 ? Soldiers[v.Driver] : null;
            if (driver == null || driver.ControllerId != Soldier.AiController)
            {
                BeginStop(v, true);
                return;
            }
            Squad q = SquadOf(driver);
            for (int i = 1; i < v.Seats.Length; i++)
            {
                if (v.Seats[i] < 0) continue;
                Soldier s = Soldiers[v.Seats[i]];
                if (s.ControllerId != Soldier.AiController) continue;
                s.Intent.Stop();
                s.Mind.Reason = "viaja en " + v.Model.Name;
            }
            if (q.SectorIndex < 0 || q.Following || q.Holding || q.Regrouping || q.CloseContact(Tick) || Threatened(driver) || Tick - v.TripTick > TripTicks || v.TripRetries > 5)
            {
                BeginStop(v, true);
                return;
            }
            double goalX, goalY;
            GoalOf(World, q, out goalX, out goalY);
            Sector sector = World.Sectors[q.SectorIndex];
            double left = Math.Min(Distance(v.X, v.Y, goalX, goalY), Distance(v.X, v.Y, sector.X, sector.Y));
            // Cada uno se queda a una distancia: si no, se amontonan todos en el mismo punto.
            double shy = (v.Model.Small ? 38.0 : 58.0) + v.Id % 5 * 5.0;
            RoadField roads = RoadsFor(v.Model);
            RoadRoute cost = RouteOf(v, q);
            int cell = roads.Near(World.CellAt(v.X, v.Y), cost);
            if (left < shy || cell < 0 || cost[cell] == 0)
            {
                BeginStop(v, cell < 0);
                return;
            }
            Follow(v, driver, roads, cost, cell, left - shy);
        }

        private void Follow(Vehicle v, Soldier driver, RoadField roads, RoadRoute cost, int cell, double remaining)
        {
            VehicleModel m = v.Model;
            double speed = Math.Abs(v.Speed);
            // Mira por delante más cuanto más corre, y algo más allá para saber si viene curva.
            int look = 2 + (int)(speed * 0.35) + (int)(m.Length / 4.0), aim = cell, far = cell;
            for (int i = 0; i < look + 5; i++)
            {
                far = roads.Next(cost, far);
                if (i >= look || far == aim) continue;
                // Sin comerse las esquinas: solo se apunta a lo que se alcanza en línea recta.
                if (i > 0 && !Straight(v, roads.X(far), roads.Y(far), m.HitRadius + 0.12)) look = i;
                else aim = far;
            }
            double tx = roads.X(aim), ty = roads.Y(aim), fx = roads.X(far) - tx, fy = roads.Y(far) - ty;
            double dx = tx - v.X, dy = ty - v.Y, d = Math.Sqrt(dx * dx + dy * dy);
            if (d < 0.1) d = 0.1;
            // Se circula por la derecha, y al acabar se arrima para no cortar el paso.
            double rx = -dy / d, ry = dx / d, right = m.Small ? 0.9 : 0.7;
            if (remaining < 14.0) right += 1.6;
            right += Dodge(v, dx / d, dy / d, speed);
            for (double r = right; Math.Abs(r) > 0.3; r *= 0.5)
            {
                if (!roads.Free(World.CellAt(tx + rx * r, ty + ry * r)) || !Straight(v, tx + rx * r, ty + ry * r, m.HitRadius + 0.25)) continue;
                tx += rx * r;
                ty += ry * r;
                break;
            }
            double diff = Angle(Math.Atan2(ty - v.Y, tx - v.X) - v.Heading);
            double turn = Math.Max(-1.0, Math.Min(1.0, diff * 2.2));
            double bend = fx * fx + fy * fy < 0.01 ? 0.0 : Math.Abs(Angle(Math.Atan2(fy, fx) - Math.Atan2(dy, dx)));
            double cruise = m.MaxSpeed * (RoadField.Paved(World, v.X, v.Y) ? 0.85 : 0.5);
            double wanted = Math.Min(cruise, 1.8 + remaining * 0.45);
            wanted = Math.Min(wanted, m.MaxSpeed / (1.0 + 2.6 * bend));
            if (Math.Abs(diff) > 0.5) wanted = Math.Min(wanted, 3.0);
            wanted = Math.Min(wanted, Ahead(v, speed));
            double drive = v.Speed < wanted * 0.85 ? 1.0 : v.Speed > wanted + 0.8 ? -1.0 : 0.1;
            if (Tick < v.TripReverseUntil)
            {
                drive = -1.0;
                turn = -turn;
            }
            else if (speed < 0.3 && wanted > 0.5)
            {
                if (++v.TripStuck > 30)
                {
                    v.TripStuck = 0;
                    v.TripRetries++;
                    v.TripReverseUntil = Tick + 34;
                    Metrics.TruckReversals++;
                }
            }
            else if (speed > 2.0) v.TripStuck = 0;
            driver.Intent.Stop();
            driver.Intent.Drive = drive;
            driver.Intent.Turn = turn;
            driver.Mind.Reason = Tick < v.TripReverseUntil ? "maniobra con " + m.Name : "conduce " + m.Name;
        }

        private bool Straight(Vehicle v, double x, double y, double room)
        {
            double dx = x - v.X, dy = y - v.Y;
            int n = 1 + (int)(Math.Sqrt(dx * dx + dy * dy) / 1.2);
            // Los primeros metros ya los ocupa él.
            for (int i = n; i > 0 && i * 1.2 > 1.0; i--)
                if (World.Touches(v.X + dx * i / n, v.Y + dy * i / n, room)) return false;
            return true;
        }

        /// <summary>Metros que se aparta (a la derecha, positivo) de quien vaya a pie por delante.</summary>
        private double Dodge(Vehicle v, double ux, double uy, double speed)
        {
            double reach = 5.0 + speed * 1.3, nearest = reach, shift = 0.0;
            foreach (Soldier s in Soldiers)
            {
                if (!s.Alive || s.Riding >= 0) continue;
                double dx = s.X - v.X, dy = s.Y - v.Y, along = dx * ux + dy * uy, across = -dx * uy + dy * ux;
                double room = v.Model.Width / 2.0 + 1.0;
                if (along < 0.5 || along > nearest || Math.Abs(across) > room) continue;
                nearest = along;
                shift = across > 0.0 ? across - room - 0.4 : across + room + 0.4;
            }
            foreach (Vehicle o in World.Vehicles)
            {
                if (o == v || o.Speed > 1.0 && o.ForwardX * ux + o.ForwardY * uy > 0.0) continue;
                double dx = o.X - v.X, dy = o.Y - v.Y, along = dx * ux + dy * uy, across = -dx * uy + dy * ux;
                double skew = Math.Abs(o.ForwardX * uy - o.ForwardY * ux), room = v.Model.Width / 2.0 + 0.5 + o.Model.Width / 2.0 + skew * (o.Model.Length - o.Model.Width) / 2.0;
                if (along < 0.5 || along - o.Model.Length / 2.0 > nearest || Math.Abs(across) > room) continue;
                nearest = along;
                shift = across > 0.0 ? across - room - 0.2 : across + room + 0.2;
            }
            return shift;
        }

        /// <summary>Velocidad a la que puede ir sin echarse encima de lo que tiene delante.</summary>
        private double Ahead(Vehicle v, double speed)
        {
            double limit = 99.0, fx = v.ForwardX, fy = v.ForwardY, reach = 4.0 + speed * 1.4;
            foreach (Vehicle o in World.Vehicles)
            {
                if (o == v) continue;
                double dx = o.X - v.X, dy = o.Y - v.Y, along = dx * fx + dy * fy;
                if (along < 0.0 || along > reach + 4.0 || Math.Abs(-dx * fy + dy * fx) > (v.Model.Width + o.Model.Width) / 2.0 + 0.2) continue;
                double gap = along - (v.Model.Length + o.Model.Length) / 2.0, same = (o.ForwardX * fx + o.ForwardY * fy) * o.Speed;
                limit = Math.Min(limit, Math.Max(o.Trip == NoTrip ? 1.8 : 0.9, Math.Max(0.0, same) + (gap - 1.5) * 0.7));
            }
            foreach (Soldier s in Soldiers)
            {
                if (!s.Alive || s.Riding >= 0) continue;
                double dx = s.X - v.X, dy = s.Y - v.Y, along = dx * fx + dy * fy;
                if (along < 0.0 || along > reach + v.Model.Length / 2.0 || Math.Abs(-dx * fy + dy * fx) > v.Model.Width / 2.0 + 0.45) continue;
                limit = Math.Min(limit, Math.Max(1.2, (along - v.Model.Length / 2.0) * 0.8));
            }
            return limit;
        }
    }
}
